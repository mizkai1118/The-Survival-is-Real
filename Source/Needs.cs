using System.Collections.Concurrent;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.World;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Items;

namespace SurvivalNeeds;

public struct Needs
{
    public float Water, Stamina, Fatigue, Athletics, Soreness, Pending, DryHours;
    public bool Exhausted;
    public static Needs Fresh => new() { Water = 100, Stamina = 100 };
}

public sealed class Shared
{
    public readonly ConcurrentDictionary<CharacterId, Needs> View = new();   // for the UI
    public NeedsSystem? System;
    public readonly Settings Set = new();
    public readonly HashSet<string> Drinkables = new(StringComparer.Ordinal);
    public string? WaterId;
    public bool Consume(ItemUse use, Drink d) => System?.Consume(use, d) ?? false;
}

public sealed record Effects(StatusEffect Tired, StatusEffect Parched, StatusEffect Exhausted)
{
    public static Effects Register(ModContext c)
    {
        var all = Enum.GetValues<StatsEnumerated>().Where(s => s is not (StatsEnumerated.None or StatsEnumerated.Weapons
            or StatsEnumerated.Survival or StatsEnumerated.Vet or StatsEnumerated.HiveMedic or StatsEnumerated.End));
        StatusEffect Add(string id, string name, float perTier, IEnumerable<StatsEnumerated> stats) =>
            c.AddStatusEffect(new StatusEffect("survivalneeds." + id, name)
            {
                Tone = StatusEffectTone.Bad, MaxStacks = 5, Tags = ["derived"],
                Terms = [.. stats.Select(s => new StatusEffectTerm(ModifierTarget.Of(s), ModifierOp.Scale, -perTier))],
            });
        StatsEnumerated[] legs = [StatsEnumerated.Athletics, StatsEnumerated.Dexterity];
        return new(Add("tired", "Fatigued", 0.10f, all), Add("parched", "Thirsty", 0.08f, legs),
            c.AddStatusEffect(new StatusEffect("survivalneeds.exhausted", "Exhausted")
            {
                Tone = StatusEffectTone.Bad, Tags = ["derived"],
                // Exhausted characters can still swing and block: only attack and dexterity are halved.
                Terms = [.. new[] { StatsEnumerated.MeleeAttack, StatsEnumerated.MartialArts, StatsEnumerated.Dexterity }
                    .Select(x => new StatusEffectTerm(ModifierTarget.Of(x), ModifierOp.Scale, -0.5f))],
            }));
    }
}

public sealed class NeedsSystem : IStateHashed, IModSaveData, IExperienceFilter, ICombatHitObserver, ICombatDefenceObserver
{
    readonly Shared _shared;
    readonly ModMeter[] _meters;
    readonly Effects _fx;
    readonly ItemFactory? _items;
    readonly GameConstants _constants;
    readonly SortedDictionary<ulong, Needs> _needs = new();
    double _last = -1;
    // Snapshots swapped in the serial step and read by the parallel filters.
    Dictionary<CharacterId, float> _gain = new();
    // Everyone who is not yours has stamina only. Not saved: they start fresh after a load.
    readonly Dictionary<CharacterId, Needs> _others = new();

    public NeedsSystem(SystemBuildContext ctx, Shared shared, ModMeter[] meters, Effects fx)
    {
        _shared = shared; _meters = meters; _fx = fx;
        _items = ctx.Find<FeedSystem>()?.Items;
        _constants = GameConstants.FromDatabase(ctx.Data.Db);
        shared.System = this;
        shared.View.Clear();
    }

    static bool Robot(CharacterCold c) => c.Race?.HealStat == StatsEnumerated.Robotics;
    static bool Sapient(CharacterCold c) => !Robot(c) && c.Fighter?.IsAnimal != true;

    static float Load(GameConstants constants, CharacterCold cold, CharacterStats stats) => cold.Inventory is { } inv
        ? Math.Clamp(1 - Encumbrance.Factor(inv.ContentWeight(),
            Encumbrance.Capacity(constants, stats.Strength, 1, stats.CarryModifiers)), 0, 1)
        : 0;

    public void SlowWorld(World world)
    {
        if (_last < 0) { _last = world.GameHours; return; }
        float h = (float)(world.GameHours - _last);
        if (h < 0.0003f) return;
        _last = world.GameHours;
        var set = _shared.Set;
        var gain = new Dictionary<CharacterId, float>();

        var table = world.Characters;
        for (int i = 0; i < table.Next.Length; i++)
        {
            var hot = table.Next[i];
            if (!hot.Alive || table.Cold(i) is not { Stats: { } stats } cold) continue;
            var id = table.IdOf(i);
            bool mine = cold.IsPlayer;
            ulong key = mine ? world.LastingIds.GetOrGive(id).Value : 0;
            var n = mine ? _needs.GetValueOrDefault(key, Needs.Fresh) : _others.GetValueOrDefault(id, Needs.Fresh);

            float load = Load(_constants, cold, stats);
            bool inBed = cold.InSomething == Meitou.Simulation.Locks.HeldState.Bed;
            bool asleep = inBed || cold.Medical?.Unconscious == true;
            float speed = hot.Velocity.Length();
            float walk = cold.Race?.WalkSpeed ?? 15;
            bool fighting = cold.InCombat, running = !asleep && speed > walk * 1.15f;

            // Stamina, in real seconds at normal game speed. Swings are charged in Swing().
            float athletics = 1 + Math.Max(0, stats.Athletics - 1) / 10;
            float drain = !running ? 0 : PerHour((hot.Mode >= 2 ? set.SprintSeconds : set.JogSeconds) * athletics);
            float spent = Math.Min(n.Stamina, drain * (1 + load) * h);
            float recovery = (1 - n.Fatigue / 150) * (n.Water < 25 ? 0.5f : 1);
            float refill = running ? 0
                : speed <= 1 || asleep ? PerHour(fighting ? 20 : set.RestSeconds)
                : PerHour(set.WalkSeconds);
            n.Stamina = Math.Clamp(n.Stamina - spent + refill * recovery * h, 0, 100);
            if (n.Stamina <= 0.5f) n.Exhausted = true;
            else if (n.Stamina >= set.RunAgain) n.Exhausted = false;

            if (n.Exhausted) cold.SpeedCaps.Set("survivalneeds.pace", walk);
            else cold.SpeedCaps.Remove("survivalneeds.pace");
            Set(world, id, _fx.Exhausted, n.Exhausted ? 1 : 0);
            n.Athletics = stats.Athletics;

            if (!mine)
            {
                _others[id] = n;
                _shared.View[id] = n;
                continue;
            }

            // Thirst. Robots need none.
            if (Robot(cold)) { n.Water = 100; n.DryHours = 0; }
            else
            {
                n.Water = Math.Clamp(n.Water - (set.Thirst * (running || fighting ? 2.5f : 1) + 3 * load) * h, 0, 100);
                if (n.Water < set.AutoDrink) TryAutoDrink(world, cold, ref n);
                n.DryHours = n.Water <= 0 ? n.DryHours + h : 0;
                if (n.DryHours >= 12 && cold.Medical is { Dead: false } medical)
                {
                    medical.KnockOut(30);
                    medical.Blood -= 2 * h;
                    if (n.DryHours >= 48 && set.ThirstKills)
                    {
                        medical.Kill();
                        world.Post($"{cold.Name} died of dehydration.");
                    }
                }
            }

            // Fatigue: sleep clears it quickly down to 30, then more slowly.
            float tire = asleep ? -(n.Fatigue > 30 ? set.Sleep : set.Sleep * 0.43f) * (inBed ? 1 : 0.6f)
                : (speed > 1 || fighting ? set.Fatigue : -1) + 4 * load + (n.Water < 25 ? 6 : 0);
            n.Fatigue = Math.Clamp(n.Fatigue + tire * h + spent * 0.02f, 0, 100);

            // Soreness: half at once, the rest over the next hours.
            if (set.Soreness && Sapient(cold))
            {
                Ache(ref n, ((running ? 4 * (1 + load) : 0) + (speed > 1 && load > 0.25f ? 6 * load : 0)) * h);
                float release = n.Pending * Math.Min(1, h / 6);
                n.Pending -= release;
                n.Soreness = Math.Clamp(n.Soreness + release, 0, 100);
                if (n.Pending < 0.5f) n.Soreness = Math.Max(0, n.Soreness - (inBed ? 6 : 1) * h);
                gain[id] = set.GainFresh + (set.GainSore - set.GainFresh) * n.Soreness / 100;
            }
            else n.Soreness = n.Pending = 0;

            _needs[key] = n;

            Set(world, id, _fx.Tired, (int)(n.Fatigue / 20));
            Set(world, id, _fx.Parched, n.Water < 50 ? (int)((50 - n.Water) / 10) : 0);
            Show(cold, id, n);
        }
        _gain = gain;
    }

    static float PerHour(float seconds) => (float)(100 * World.SecondsPerGameHour / seconds);

    void Ache(ref Needs n, float amount)
    {
        amount *= _shared.Set.SorenessRate;
        n.Soreness = Math.Clamp(n.Soreness + amount / 2, 0, 100);
        n.Pending += amount / 2;
    }

    // A swing that lands, is blocked or is dodged costs stamina. Clean misses are not reported by the game.
    void Swing(World world, CharacterId who)
    {
        var table = world.Characters;
        if (!table.TryResolveNext(who, out int slot) || table.Cold(slot) is not { Stats: { } stats } cold) return;
        bool mine = cold.IsPlayer;
        ulong key = mine ? world.LastingIds.GetOrGive(who).Value : 0;
        var n = mine ? _needs.GetValueOrDefault(key, Needs.Fresh) : _others.GetValueOrDefault(who, Needs.Fresh);
        float kg = cold.Fighter?.Weapon?.Data.WeightKg ?? 0;
        float cost = (0.5f + 0.08f * kg) * Math.Max(0.5f, 1.5f - stats.Strength / 100)
            * (1 + Load(_constants, cold, stats)) / (1 + stats.Athletics / 100) * _shared.Set.SwingCost;
        cost = Math.Min(cost, n.Stamina);
        n.Stamina -= cost;
        n.Fatigue = Math.Min(100, n.Fatigue + cost * 0.15f);
        if (mine && _shared.Set.Soreness && Sapient(cold)) Ache(ref n, cost * 0.2f);
        if (mine) _needs[key] = n;
        else _others[who] = n;
        _shared.View[who] = n;
    }

    public void HitResolved(World world, in CombatHit hit)
    {
        if (hit.Source == CombatHitSource.Melee) Swing(world, hit.Attacker);
    }

    public void Defended(World world, in CombatDefence defence) => Swing(world, defence.Attacker);

    public float Gain(World world, in ExperienceGain gain) =>
        gain.Skill is StatsEnumerated.Strength or StatsEnumerated.Athletics or StatsEnumerated.Dexterity
        && _gain.TryGetValue(gain.Character, out float rate) ? gain.Amount * rate : gain.Amount;

    void TryAutoDrink(World world, CharacterCold cold, ref Needs n)
    {
        if (cold.Medical?.Unconscious == true || cold.Inventory is not { } inv) return;
        var item = inv.Items.Find(x => _shared.Drinkables.Contains(x.Record));
        if (item is not null && inv.RemoveOne(item)) n.Water = Math.Min(100, n.Water + _shared.Set.PerDrink);
    }

    static void Set(World world, CharacterId id, StatusEffect e, int tier)
    {
        var on = e.On(world, id);
        if (on is { } a && a.Stacks != tier) e.Remove(world, id);
        if (tier > 0) e.Apply(world, id, 1.0, Math.Min(tier, 5));
    }

    void Show(CharacterCold cold, CharacterId id, Needs n)
    {
        _meters[0].Set(cold, new MeterReading(n.Water / 100, $"{n.Water:0}"));
        _meters[1].Set(cold, new MeterReading(n.Fatigue / 100, $"{n.Fatigue:0}"));
        _shared.View[id] = n;
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
        {
            if (command is not NeedsAct a || _items is null) continue;
            var table = world.Characters;
            if (!table.TryResolveNext(a.Who, out int slot) || table.Cold(slot) is not { IsPlayer: true, Inventory: { } inv } cold)
                continue;
            if (cold.InCombat || cold.Medical?.Unconscious == true) { world.Post($"{cold.Name} can't do that now."); continue; }

            if (a.What == Act.Collect)
            {
                if (table.Next[slot].Position.Y > WorldWater.Height + 2) { world.Post("Stand in water first."); continue; }
                Give(world, inv, _shared.WaterId);
                continue;
            }
            var item = inv.Items.Find(x => x.Record == _shared.WaterId);
            if (item is null) { world.Post("Needs Water in the main inventory."); continue; }
            var to = a.What switch { Act.Tea => Drink.Tea, Act.Coffee => Drink.Coffee, _ => Drink.Energy };
            if (inv.RemoveOne(item)) Give(world, inv, Ids.Of(to));
        }
    }

    void Give(World world, Inventory inv, string? record)
    {
        if (record is null || _items?.Create(record) is not { } item || !inv.Add(item)) world.Post("No room in the inventory.");
    }

    public bool Consume(ItemUse use, Drink d)
    {
        ulong key = use.World.LastingIds.GetOrGive(use.User).Value;
        var n = _needs.GetValueOrDefault(key, Needs.Fresh);
        if (!use.Inventory.RemoveOne(use.Item)) return true;
        switch (d)
        {
            case Drink.Water: n.Water += _shared.Set.PerDrink; break;
            case Drink.Tea: n.Water += 30; n.Fatigue -= 25; break;
            case Drink.Coffee: n.Water += 15; n.Fatigue += 20; break;
            case Drink.Energy: n.Water += 15; n.Stamina = 100; break;
        }
        n.Water = Math.Clamp(n.Water, 0, 100);
        n.Fatigue = Math.Clamp(n.Fatigue, 0, 100);
        _needs[key] = n;
        _shared.View[use.User] = n;
        return true;
    }

    public void Hash(ref StateHasher h)
    {
        h.Add(_last);
        float others = 0;
        foreach (var o in _others.Values) others += o.Stamina;
        h.Add(others);
        foreach (var (key, n) in _needs)
        {
            h.Add(key); h.Add(n.Water); h.Add(n.Stamina); h.Add(n.Fatigue);
            h.Add(n.Soreness); h.Add(n.Pending); h.Add(n.DryHours); h.Add(n.Exhausted ? 1 : 0);
        }
    }

    public void Write(Stream s)
    {
        using var w = new BinaryWriter(s, System.Text.Encoding.UTF8, leaveOpen: true);
        w.Write(_last); w.Write(_needs.Count);
        foreach (var (key, n) in _needs)
        {
            w.Write(key); w.Write(n.Water); w.Write(n.Stamina); w.Write(n.Fatigue);
            w.Write(n.Soreness); w.Write(n.Pending); w.Write(n.DryHours); w.Write(n.Exhausted);
        }
    }

    public void Read(Stream s)
    {
        using var r = new BinaryReader(s, System.Text.Encoding.UTF8, leaveOpen: true);
        _last = r.ReadDouble();
        for (int i = r.ReadInt32(); i > 0; i--)
            _needs[r.ReadUInt64()] = new Needs
            {
                Water = r.ReadSingle(), Stamina = r.ReadSingle(), Fatigue = r.ReadSingle(),
                Soreness = r.ReadSingle(), Pending = r.ReadSingle(), DryHours = r.ReadSingle(), Exhausted = r.ReadBoolean(),
            };
    }
}
