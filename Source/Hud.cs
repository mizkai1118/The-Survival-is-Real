using System.Numerics;
using Meitou.Modding;
using Meitou.Game.Ui;
using Meitou.Simulation;

namespace SurvivalNeeds;

public sealed record Mark(Vector2 At, float Height, string Image);

// Our stamina gauge, pinned beside each character and scaled with their on-screen size, plus the stat panel.
public sealed class Hud(string folder, Shared shared) : IUiExtension
{
    CharacterId _shown = CharacterId.None;
    Mark[] _marks = [];
    public string Id => "survivalneeds";

    // Runs once per drawn frame: work out where every gauge goes.
    public void Frame(ModFrame f)
    {
        var set = shared.Set;
        if (!set.Arc || !f.UiVisible) { _marks = []; return; }
        var view = Vector3.Normalize(f.CameraTarget - f.CameraEye);
        var right = Vector3.Cross(view, Vector3.UnitY);
        if (right.LengthSquared() < 1e-4f) right = Vector3.UnitX;
        right = Vector3.Normalize(right);
        var before = f.PreviousSnapshot.Characters.ToDictionary(c => c.Id, c => c.Position);
        bool all = f.Highlight;
        var marks = new List<Mark>();
        foreach (var c in f.Snapshot.Characters)
        {
            if (!shared.View.TryGetValue(c.Id, out var n)) continue;
            if (!all && !(c.IsPlayer && n.Stamina < 99.5f)) continue;
            var at = before.TryGetValue(c.Id, out var old) ? Vector3.Lerp(old, c.Position, f.Alpha) : c.Position;
            var chest = at + new Vector3(0, 11, 0);
            if (f.Project(chest) is not { } centre || f.Project(chest + right * 18) is not { } edge) continue;
            float body = Vector2.Distance(centre, edge);      // the character's height on screen
            float height = Math.Min(body * 0.6f * set.ArcSize, 260);
            if (height < 8) continue;
            var pos = centre + new Vector2(body * 0.28f, -height / 2) + new Vector2(set.ArcX, set.ArcY);
            if (pos.X < 0 || pos.Y < -height || pos.X > f.ScreenSize.X || pos.Y > f.ScreenSize.Y) continue;
            string image = $"stamina_{Math.Clamp((int)(n.Athletics / 20), 0, 4)}_{(int)Math.Ceiling(n.Stamina / 5):00}.png";
            marks.Add(new Mark(pos, height, Path.Combine(folder, "textures", image)));
            if (marks.Count >= 80) break;
        }
        _marks = [.. marks];
    }

    public void Register(UiRegistration r)
    {
        r.AddCharacterPanelLines(c => { _shown = c.Id; return []; });

        r.AddCharacterMenuVerbs(m =>
        {
            if (!m.Target.IsPlayer) return [];
            UiMenuVerb Verb(string text, Act act) =>
                new(text, () => m.Enqueue(new NeedsAct(m.Target.Id, act) { Tick = m.Tick }));
            return [Verb("Collect water", Act.Collect), Verb("Brew tea", Act.Tea),
                    Verb("Brew coffee", Act.Coffee), Verb("Mix energy drink", Act.Energy)];
        });

        r.Contribute(UiSlots.Overlay, context =>
        {
            var root = new UiNode(r.Key("gauges")) { Placement = UiPlacement.Fill, Pickable = false, Animated = true, Layer = UiOverlayLayer.Back };
            var marks = _marks;
            for (int i = 0; i < marks.Length; i++)
                root.Children.Add(new UiNode(r.Key("g" + i), UiNodeKind.Image)
                {
                    Image = marks[i].Image,
                    Placement = new(marks[i].Height * 0.3f, marks[i].Height, Left: marks[i].At.X, Top: marks[i].At.Y),
                });
            return root;
        });

        r.Contribute(UiSlots.Overlay, _ =>
        {
            var root = new UiNode(r.Key("panel")) { Placement = new(240, 96, Left: 12, Top: 220) };
            if (!shared.View.TryGetValue(_shown, out var n) || !shared.Set.Panel)
                return new UiNode(r.Key("panel")) { Placement = new(0, 0) };
            string art = Path.Combine(folder, "textures", "ui.png");
            if (File.Exists(art))
                root.Children.Add(new UiNode(r.Key("art"), UiNodeKind.Image) { Image = art, Placement = UiPlacement.Fill });
            (string, float)[] rows = [("Water", n.Water), ("Fatigue", n.Fatigue), ("Soreness", n.Soreness)];
            for (int i = 0; i < rows.Length; i++)
                root.Children.Add(new UiNode(r.Key("row" + i), UiNodeKind.Label)
                {
                    Text = $"{rows[i].Item1}: {rows[i].Item2:0}",
                    Tooltip = i == 0 ? "Water: falls over time, faster when running or loaded. At 0 you collapse, then die."
                        : i == 1 ? "Fatigue: higher is worse. Lowers skills and slows stamina recovery. Sleep to clear it."
                        : "Soreness: slows Strength, Athletics and Dexterity gains. Rest to clear it.",
                    Pickable = true,
                    Placement = new(216, 24, Left: 12, Top: 10 + i * 26),
                });
            return root;
        });
    }
}
