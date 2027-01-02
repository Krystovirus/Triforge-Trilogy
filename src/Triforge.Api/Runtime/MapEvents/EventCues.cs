using System;
using System.Linq;

namespace Triforge.Api;

/// <summary>Timed appearance changes and visual effects for event actors.</summary>
internal static class EventCues
{
    internal const string Group = "Animation & effects";
    internal const int Named = 0, NativeMotion = 1, NativePose = 2, Restore = 3;
    internal const int CustomEffect = 0x100;

    private static CommandParam Actor(int first = EventCombat.ThisEvent) =>
        new("Actor", ParamKind.CueTarget, EventCombat.Selected, 99999, first);

    internal static CommandKind Animation() => new("enemyanimation", "Play an actor animation", Group,
        "Play an animation on an enemy or another event actor. Pick a named custom animation, captured native motion, or a pose.",
        new[] { Actor(), new CommandParam("Loop", ParamKind.YesNo), new CommandParam("Wait until finished", ParamKind.YesNo, 0, 1, 1),
            new CommandParam("Animation source", ParamKind.Number, Named, Restore), new CommandParam("Native pose", ParamKind.Number, 0, 65535),
            new CommandParam("Hold pose (frames)", ParamKind.Frames, 1, 600, 30) }, "Animation name");

    internal static readonly string[] EffectNames = { "Sparkles", "Sparks", "Dust" };
    internal static readonly CommandKind[] Commands =
    {
        new("actorflash", "Flash an actor’s colors", Group,
            "Alternates two temporary tints on an enemy or another event actor, including imported artwork. Use it for a charge-up or reaction.",
            new[] { Actor(), new CommandParam("First color", ParamKind.Number, 0, 0xffffff, 0xff7838),
                new CommandParam("Second color", ParamKind.Number, 0, 0xffffff, 0x60d8ff),
                new CommandParam("Frames per color", ParamKind.Frames, 3, 60, 8), new CommandParam("Repeats", ParamKind.Number, 1, 30, 4),
                new CommandParam("Wait until finished", ParamKind.YesNo, 0, 1, 1) }),
        new("actorexplode", "Explode an actor", Group,
            "Shows the game's explosion and sound at an enemy or another event actor. Choose whether the actor stays or disappears for this visit. The explosion is a visual effect.",
            new[] { Actor(), new CommandParam("After the explosion", ParamKind.Number, 0, 1, 1) }),
        new("visualeffect", "Play a visual effect", Group,
            "Put sparkles, sparks, dust or a named Database effect animation at an actor or the event's tile.",
            new[] { Actor(), new CommandParam("Effect", ParamKind.Number, 0, CustomEffect + 255),
                new CommandParam("Wait until finished", ParamKind.YesNo, 0, 1) }, "Effect animation"),
    };

    internal static bool IsCommand(string op) => op is "actorflash" or "actorexplode" or "visualeffect";

    internal static Func<uint, uint> Tint(int rgb) =>
        Trait.Tint(0xff000000u | (uint)(rgb & 255) << 16 | (uint)(rgb & 0xff00) | (uint)(rgb >> 16));

    internal static bool StopsAnimation(EventCommand c) => c.Arg(3) == Restore || c.Arg(3) == Named && string.IsNullOrWhiteSpace(c.T);

    internal static string Problem(EventCommand c)
    {
        var kind = Commands.FirstOrDefault(k => k.Op == c.Op);
        if (kind == null) return null;
        for (int i = 0; i < kind.Params.Length; i++)
        {
            var param = kind.Params[i];
            int value = c.Arg(i, param.Default);
            if (value < param.Min || value > param.Max || i == 0 && value == 0 && c.Op != "visualeffect")
                return $"{param.Label} is outside the supported range";
        }
        int effect = c.Arg(1);
        if (c.Op == "visualeffect" && effect >= EffectNames.Length)
        {
            if (effect < CustomEffect) return "Choose an existing visual effect";
            if (string.IsNullOrWhiteSpace(c.T)) return "Choose an animation for this effect";
        }
        return null;
    }

    internal static string ActorName(EventBook book, int id) => id switch
    {
        EventCombat.Selected => "selected enemy", EventCombat.ThisEvent => "this event", 0 => "Link",
        _ => book.Events.FirstOrDefault(e => e.Id == id)?.Name ?? $"event {id}",
    };

    internal static string Describe(EventCommand c, EventBook book)
    {
        string who = ActorName(book, c.Arg(0, EventCombat.ThisEvent));
        return c.Op switch
        {
            "actorflash" => $"Flash {who}'s colors for {c.Arg(3, 8) * c.Arg(4, 4) * 2} frames" + (c.Arg(5, 1) != 0 ? " (wait)" : ""),
            "actorexplode" => $"Explode {who}" + (c.Arg(1, 1) != 0 ? " (remove for this visit)" : " (effect only)"),
            "visualeffect" => $"Play {(c.Arg(1) >= CustomEffect ? c.T : c.Arg(1) is >= 0 and <= 2 ? EffectNames[c.Arg(1)] : "effect")} at {who}" + (c.Arg(2) != 0 ? " (wait)" : ""),
            _ => null,
        };
    }

    internal static string DescribeAnimation(EventCommand c, EventBook book)
    {
        string who = ActorName(book, c.Arg(0, EventCombat.Selected));
        if (StopsAnimation(c)) return $"Restore {who}'s animation";
        string animation = c.Arg(3) switch
        {
            NativeMotion => c.Arg(4) is >= 1 and <= 4 ? $"directional stepping ({(Facing)(c.Arg(4) - 1)})" : "captured native motion",
            NativePose => $"native pose {c.Arg(4) >> 8} (direction {c.Arg(4) & 255})",
            _ => $"‘{c.T}’",
        };
        return $"Play {animation} on {who}" + (c.Arg(1) != 0 ? " (loop)" : c.Arg(2, 1) != 0 ? " (wait)" : " (once)");
    }
}
