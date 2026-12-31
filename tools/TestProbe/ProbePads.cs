using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Api;

namespace Probe;

/// <summary>
/// Several controllers that do not exist, as the engine reads them (never the system's): PPADS="N:FROM-TO:BUTTON;..." (N 0 to 3; frames of the
/// program; A B X Y Start Back LB RB Up Down Left Right), PPADSTHERE="N:FROM-TO;..." when each is plugged in (said for none: those with a
/// button, always). The keyboard's keys are play.sh's own (TF_KEYS). The players of this computer are logged at each change.
/// </summary>
internal static class ProbePads
{
    public static void Start(ModContext ctx)
    {
        if (Game.Launch.Get("PPADS") is not { Length: > 0 } asked)
            return;
        (int N, int From, int To, string What)[] Read(string text) => (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s =>
        {
            var p = s.Split(':');
            var f = p[1].Split('-');
            return (int.Parse(p[0]), int.Parse(f[0]), int.Parse(f[1]), p.Length > 2 ? p[2] : "");
        }).ToArray();
        var held = Read(asked);
        var there = Read(Game.Launch.Get("PPADSTHERE"));
        var types = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "Triforge.Presentation").ToArray()[0];
        var bindings = types.GetType("Triforge.Presentation.Input.InputBindings");
        var party = types.GetType("Triforge.Presentation.Input.Party");
        var screens = types.GetType("Triforge.Presentation.Ui.UiScreens");
        var updates = party.GetField("s_updates", BindingFlags.NonPublic | BindingFlags.Static);
        int next = 0, frame = 0;
        long update = -1;
        GamePadState State(int n)
        {
            // (what they hold changes between two updates, as a real one's: never between two readings of the same)
            if ((long)updates.GetValue(null) is var now && now != update)
                (update, frame) = (now, next);
            bool isThere = there.Any(t => t.N == n) ? there.Any(t => t.N == n && frame >= t.From && frame <= t.To) : held.Any(h => h.N == n);
            if (!isThere)
                return default;
            Microsoft.Xna.Framework.Input.Buttons b = 0;
            foreach (var h in held.Where(h => h.N == n && frame >= h.From && frame <= h.To))
                b |= h.What switch
                {
                    "Up" => Microsoft.Xna.Framework.Input.Buttons.DPadUp, "Down" => Microsoft.Xna.Framework.Input.Buttons.DPadDown,
                    "Left" => Microsoft.Xna.Framework.Input.Buttons.DPadLeft, "Right" => Microsoft.Xna.Framework.Input.Buttons.DPadRight,
                    "LB" => Microsoft.Xna.Framework.Input.Buttons.LeftShoulder, "RB" => Microsoft.Xna.Framework.Input.Buttons.RightShoulder,
                    _ => Enum.Parse<Microsoft.Xna.Framework.Input.Buttons>(h.What),
                };
            return new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, b);   // (connected)
        }
        bindings.GetProperty("PadState", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, (Func<int, GamePadState>)State);
        ctx.Log($"pads: {held.Length} presses of {held.Select(h => h.N).Distinct().Count()} controllers; pad 1 connected {State(0).IsConnected}");
        var seats = party.GetProperty("Seats");
        string was = "";
        void Step(string from)
        {
            int frame = ++next;
            foreach (var h in held.Where(h => frame == h.From))
                ctx.Log($"pads f{frame} ({from}): controller {h.N + 1} presses {h.What}; screen {screens.GetProperty("TopName").GetValue(null)}");
            string now = string.Join(" ", ((System.Collections.IEnumerable)seats.GetValue(null)).Cast<object>()
                .Select(s => $"{s.GetType().GetField("Device").GetValue(s)}/{s.GetType().GetField("Color").GetValue(s)}")) + $"; Links {Triforge.ZeldaGame.Partners.Count}, followed {Triforge.ZeldaGame.Partners.Here + 1}";
            if (now != was || frame % 200 == 0)
                ctx.Log($"pads f{frame} ({from}): seats {now}; " + string.Join(" | ", Enumerable.Range(0, Triforge.ZeldaGame.Partners.Count).Select(i =>
                    $"{i + 1} at {Triforge.ZeldaGame.Partners.X(i):X4},{Triforge.ZeldaGame.Partners.Y(i):X4} hearts {Triforge.ZeldaGame.Partners.Of(i, 0xF36D):X}")) + $" module {Triforge.ZeldaGame.Ram.main_module_index:X}.{Triforge.ZeldaGame.Ram.submodule_index:X}");
            was = now;
        }
        Game.Events.Frame.Ended.Subscribe(_ => Step("play"));
        Game.Events.Program.WhilePaused.Subscribe(_ => Step("screen"));
    }
}
