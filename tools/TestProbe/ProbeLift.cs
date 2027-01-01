using System;
using System.Linq;
using Triforge.Api;

namespace Probe;

/// <summary>
/// Things a mod lifts from anywhere (Game.World.Lift, Game.World.Graves.Push).
/// PLIFT="FRAME:WHAT;..." (frames of play). WHAT: "near" the nearest thing of the picture is lifted and follows Link, above him; "throw,DX,DY"; "at" thrown at
/// the nearest enemy; "give" into Link's hands; "drop"; "grave" the nearest stone that stands is pushed; "heavy" from then on Link lifts anything, whatever he
/// wears; "nailed" nothing any more. Each thing Link takes hold of is told.
/// </summary>
internal static class ProbeLift
{
    public static void Start(ModContext ctx)
    {
        if (Game.Launch.Get("PLIFT") is not { Length: > 0 } asked)
            return;
        var at = asked.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(':', 2)).ToLookup(s => int.Parse(s[0]), s => s[1].Split(','));
        int t = 0;
        bool? lifts = null;
        LiftedThing held = null;
        Game.Events.Player.Lifting.Subscribe(e =>
        {
            ctx.Log($"lift t{t}: Link on {e.Kind?.ToString() ?? "a sign"} at {e.X:x},{e.Y:x}, needs {e.Needs}, can {e.CanLift}{(lifts is { } l ? $" -> {l}" : "")}");
            e.CanLift = lifts ?? e.CanLift;
        });
        Game.Events.World.TerrainBroken.Subscribe(e => ctx.Log($"lift t{t}: off the ground or broken: {e.Kind} at {e.X:x},{e.Y:x}"));
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (!Game.World.IsPlaying) return;
            t++;
            if (held is { IsHeld: true })
                held.MoveTo(Game.Link.X, Game.Link.Y + 4, 28);
            foreach (var what in at[t])
            {
                string said = what[0];
                switch (what[0])
                {
                    case "near":
                        var v = Game.World.View;
                        var all = from y in Enumerable.Range(v.Y / 8, v.Height / 8) from x in Enumerable.Range(v.X / 8, v.Width / 8)
                                  where Game.World.CanLift(x * 8 + 4, y * 8 + 4)
                                  orderby Math.Abs(x * 8 + 4 - Game.Link.X - 8) + Math.Abs(y * 8 + 4 - Game.Link.Y - 12) select (X: x * 8 + 4, Y: y * 8 + 4);
                        var first = all.FirstOrDefault();
                        held = first == default ? null : Game.World.Lift(first.X, first.Y);
                        said += held == null ? $": nothing ({first})" : $": {held.Kind?.ToString() ?? "a sign"} from {first.X:x},{first.Y:x}, Link at {Game.Link.X:x},{Game.Link.Y:x}";
                        break;
                    case "throw": said += $" {held?.Throw(int.Parse(what[1]), int.Parse(what[2]))}"; break;
                    case "at": said += $" {(Game.Actors.Enemies.Alive.OrderBy(e => Math.Abs(e.X - Game.Link.X) + Math.Abs(e.Y - Game.Link.Y)).FirstOrDefault() is { } foe ? $"{foe.Name} {foe.Health} {held?.ThrowAt(foe)}" : "nobody")}"; break;
                    case "give": said += $" {held?.GiveToLink()}"; break;
                    case "drop": said += $" {held?.Drop()}"; break;
                    case "heavy": lifts = true; break;
                    case "nailed": lifts = false; break;
                    case "grave":
                        var grave = Game.World.Graves.All.Where(g => Game.World.Graves.Stands(g.X, g.Y)).OrderBy(g => Math.Abs(g.X - Game.Link.X) + Math.Abs(g.Y - Game.Link.Y)).FirstOrDefault();
                        said += grave == default ? ": none stands" : $": {grave} pushed {Game.World.Graves.Push(grave.X, grave.Y)}";
                        break;
                    case "graves": said += $": {Game.World.Graves.All.Count(g => Game.World.Graves.Stands(g.X, g.Y))} stand"; break;
                }
                ctx.Log($"lift t{t}: {said}");
            }
        });
    }
}
