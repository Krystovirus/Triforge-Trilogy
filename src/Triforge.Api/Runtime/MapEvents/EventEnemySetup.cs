using System;
using System.Linq;

namespace Triforge.Api;

internal static partial class EventCombat
{
    public static readonly string[] Tactics = { "Previous / native AI", "Rush", "Flank", "Circle the player", "Keep back", "Line up a ranged attack", "Retreat", "Hide behind cover", "Stand still", "Look around", "Wander near home", "Find a path to Link" };
    public static readonly string[] TacticHelp = {
        "Keeps this enemy's own movement, animation and attacks. Its variant speed is a percentage of its native speed.",
        "Approaches the target using the API's combat navigation.", "Approaches from the target's side or behind.",
        "Moves around the target at the preferred distance.", "Backs away when too close and approaches when too far.",
        "Keeps distance and lines up vertically or horizontally for native cardinal attacks.", "Moves away until it reaches the preferred distance.",
        "Finds nearby cover that hides it from the target.", "Keeps the native appearance and attacks while staying in place.",
        "Stays in place and looks around using the native directional poses.", "Wanders within the preferred distance of its starting position.",
        "Uses the API's pathfinding around walls, pits and water; preferred distance is its search reach."
    };
    public static readonly string[] Patterns = { "Single shot", "Fan", "Ring", "Burst" };

    private static CommandKind[] SetupCommands() => new CommandKind[]
    {
        new("enemyai", "Set enemy tactics", Group,
            "Uses the existing movement and combat API: native AI, rush, flank, circle, keep back, line up, retreat, hide, still, watch, wander or pathfind. Each enemy keeps its base type's native attacks. Distance shapes the tactic; sight applies to the combat tactics. Repeating attacks are kept.",
            new[] { Target(), new CommandParam("Tactic", ParamKind.EnemyTactic, 0, 11, 4), Speed(), new CommandParam("Distance (pixels)", ParamKind.Number, 16, 2048, 96), new CommandParam("Sight (pixels; 0: always aware)", ParamKind.Number, 0, 4096, 256) }),
        new("enemyappearance", "Change enemy appearance", Group,
            "Borrows a base enemy's walking pictures or a saved variant's custom look. The enemy keeps its native AI, health and attacks. Choose its native AI with Spawn or the event page's enemy. Restore appearance also restores palette changes made by these commands.",
            new[] { Target(), new CommandParam("Appearance", ParamKind.EnemyAppearance, -1, 99999, (int)EnemyId.Octorok), new CommandParam("Size (%)", ParamKind.Number, 25, 400, 100), new CommandParam("Copy variant palette", ParamKind.YesNo, 0, 1, 1) }),
        new("enemymaterial", "Set enemy pixel material", Group,
            "Applies non-destructive pixel effects to both native and custom artwork on this enemy only. Opacity -1 restores its previous material. Effect 0 none, 1 pulse, 2 spectral blue, 3 white silhouette.",
            new[] { Target(), new CommandParam("Opacity (%; -1: restore)",ParamKind.Number,-1,100,100),
                new CommandParam("Hue (degrees)",ParamKind.Number,-360,360,0),new CommandParam("Saturation (%)",ParamKind.Number,-100,100,0),
                new CommandParam("Contrast (%)",ParamKind.Number,-100,100,0),new CommandParam("Brightness (%)",ParamKind.Number,-100,100,0),
                new CommandParam("Effect (0-3)",ParamKind.Number,0,3,0),new CommandParam("Strength (%)",ParamKind.Number,0,100,50) }),
        new("enemygrade", "Grade enemy colors (hue / saturation)", Group,
            "Changes all palette-indexed colors of this individual enemy relative to its native or edited palette. Repeated values are absolute, not cumulative. All zeroes restore its previous grade. Does not recolor other enemies or full-color imported art.",
            new[] { Target(), new CommandParam("Hue rotation (degrees)",ParamKind.Number,-360,360,0),
                new CommandParam("Saturation change (%)",ParamKind.Number,-100,100,0),
                new CommandParam("Contrast change (%)",ParamKind.Number,-100,100,0),
                new CommandParam("Brightness change (%)",ParamKind.Number,-100,100,0) }),
        new("enemypalette", "Change enemy palette", Group,
            "Edits this enemy's indexed colors with a live picture preview. Unchecked swatches keep the current colors. The preview source helps choose colors; it does not change the target's appearance. Custom PNG looks use their own image colors instead of indexed palettes.",
            new[] { Target(), new CommandParam("Change", ParamKind.PaletteChange, 0, 1), new CommandParam("Palette (-1: appearance's main palette)", ParamKind.Number, -1, 7, -1), new CommandParam("Preview source", ParamKind.EnemyTemplate, 0, 99999, (int)EnemyId.Octorok) }
                .Concat(Enumerable.Range(1, 15).Select(i => new CommandParam($"Color {i}", ParamKind.Number, -1, 32767, -1))).ToArray()),
        new("enemypattern", "Set enemy attack pattern", Group,
            "Adds a single, fan, ring or burst attack. Interval 0 stops scripted attacks. Wind-up is before the first shot; interval is the rest after each volley or burst. Volleys 0 repeats until stopped. Range and floor gate the attack clock. Native attacks still run. The preview shows launch directions; native projectiles may curve afterwards.",
            new[] { Target(), Shot(), new CommandParam("Rest between volleys (frames; 0: stop)", ParamKind.Frames, 0, 6000, 90), Speed(32), new CommandParam("Range (pixels; 0: any)", ParamKind.Number, 0, 4096, 256), Aim(),
                new CommandParam("Pattern", ParamKind.EnemyPattern, 0, 3, 1), new CommandParam("Shots per volley / burst", ParamKind.Number, 1, 16, 3), new CommandParam("Fan width (degrees)", ParamKind.Number, 0, 360, 60),
                new CommandParam("Gap between burst shots (frames)", ParamKind.Frames, 1, 600, 8), new CommandParam("Volleys (0: repeat)", ParamKind.Number, 0, 999, 0), new CommandParam("Initial wind-up (frames)", ParamKind.Frames, 0, 6000, 30), new CommandParam("Rotate each volley (degrees)", ParamKind.Number, -360, 360, 0) }),
    };

    // Shared by the preview and runtime. Rings never repeat the first ray at 360 degrees.
    public static double[] PatternAngles(int pattern, int count, int width)
    {
        count = Math.Clamp(count, 1, 16);
        return pattern switch
        {
            1 => Enumerable.Range(0, count).Select(i => count == 1 ? 0.0 : -width / 2.0 + (double)width * i / (count - 1)).ToArray(),
            2 => Enumerable.Range(0, count).Select(i => 360.0 * i / count).ToArray(),
            _ => new[] { 0.0 },
        };
    }
}
