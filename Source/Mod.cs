using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.World;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Movement;

namespace SurvivalNeeds;

public enum Drink { Water, Tea, Coffee, Energy }
public enum Act { Collect, Tea, Coffee, Energy }
public sealed record NeedsAct(CharacterId Who, Act What) : SimCommand;

public static class Ids
{
    public static string Of(Drink d) => "survivalneeds." + d.ToString().ToLowerInvariant();
}

public sealed class Mod : IMod, IModDataPhase
{
    static readonly (Drink, string, string)[] Drinks =
    [
        (Drink.Tea, "Tea", "Lowers fatigue."),
        (Drink.Coffee, "Coffee", "Raises fatigue."),
        (Drink.Energy, "Energy Drink", "Refills stamina."),
    ];

    static GameRecord? VanillaWater(IEnumerable<GameRecord> items) =>
        items.Where(r => r.Name == "Water").OrderBy(r => r.StringId, StringComparer.Ordinal).FirstOrDefault();

    // Each drink is a copy of the game's Water item (same model and icon).
    public void EditData(ModDataContext c)
    {
        var water = VanillaWater(c.Data.OfType(FcsRecordType.Item));
        if (water is null) { c.LogError("No 'Water' item found; drinks not added."); return; }
        var src = water.ToFcsRecord();
        foreach (var (drink, name, text) in Drinks)
        {
            var r = c.Add(Ids.Of(drink), FcsRecordType.Item, name);
            foreach (var p in src.Bools) r.Bools[p.Key] = p.Value;
            foreach (var p in src.Ints) r.Ints[p.Key] = p.Value;
            foreach (var p in src.Floats) r.Floats[p.Key] = p.Value;
            foreach (var p in src.Strings) r.Strings[p.Key] = p.Value;
            foreach (var p in src.Filenames) r.Filenames[p.Key] = p.Value;
            foreach (var p in src.Vector3S) r.Vector3S[p.Key] = p.Value;
            foreach (var p in src.Vector4S) r.Vector4S[p.Key] = p.Value;
            foreach (var p in src.References) r.References[p.Key] = [.. p.Value];
            r.Strings["description"] = text;
        }
    }

    public void Initialize(ModContext c)
    {
        var shared = new Shared();
        c.AddSettings(shared.Set);
        c.Harmony.PatchAll(typeof(Mod).Assembly);
        var meters = new[] { c.AddMedicalMeter("Water"), c.AddMedicalMeter("Fatigue") };
        var effects = Effects.Register(c);
        c.AddSystem("needs", ctx => new NeedsSystem(ctx, shared, meters, effects), SystemAnchor.End);

        foreach (var (drink, _, _) in Drinks)
            if (drink != Drink.Water)
                c.AddItemUse(Ids.Of(drink), use => shared.Consume(use, drink));
        // Drinkable: the game's Water, names listed in drinkables.txt, or a description saying "drinkable".
        var items = c.Records((int)FcsRecordType.Item).ToList();
        shared.WaterId = VanillaWater(items)?.StringId;
        string list = Path.Combine(c.Folder, "drinkables.txt");
        var names = new HashSet<string>(File.Exists(list) ? File.ReadAllLines(list).Select(l => l.Trim()) : [], StringComparer.OrdinalIgnoreCase);
        var ours = Drinks.Select(d => Ids.Of(d.Item1)).ToHashSet();
        foreach (var r in items.OrderBy(r => r.StringId, StringComparer.Ordinal))
        {
            var text = r.ToFcsRecord().Strings.FirstOrDefault(p => p.Key == "description").Value ?? "";
            bool drinkable = r.StringId == shared.WaterId || names.Contains(r.Name)
                || text.Contains("drinkable", StringComparison.OrdinalIgnoreCase);
            if (drinkable && !ours.Contains(r.StringId))
            {
                shared.Drinkables.Add(r.StringId);
                c.AddItemUse(r.StringId, use => shared.Consume(use, Drink.Water));
            }
        }

        var hud = new Hud(c.Folder, shared);
        c.AddUi(hud);
        c.AddFrame(hud.Frame);
    }
}

// The game applies a mod's speed cap only out of combat. This applies our exhausted cap in combat too.
[HarmonyPatch(typeof(MovementSystem), "PathSpeed")]
static class ExhaustedInCombat
{
    static void Postfix(CharacterCold cold, ref float __result)
    {
        if (cold.InCombat && cold.SpeedCaps.All.TryGetValue("survivalneeds.pace", out var cap))
            __result = Math.Min(__result, cap);
    }
}
