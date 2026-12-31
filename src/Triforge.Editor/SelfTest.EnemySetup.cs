using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static List<(string, bool, string)> EnemySetupRuntimeTests(Action<EventCommand[]> run, Action<int> frame, Sprite enemy, Sprite native)
    {
        var results = new List<(string, bool, string)>();
        void Check(bool ok, string name, string detail = "") => results.Add((name, ok, detail));
        EventCommand Cmd(string op, params int[] n) => new(op, "", n);
        void Run(params EventCommand[] commands) => run(commands);
        EventCommand Select() => Cmd("enemyselect", (int)EnemyId.Octorok, 13, 12, 8);
        var originalNative = native.Behavior;
        Run(Select(), Cmd("enemyai", -2, 2, 16, 64, 0)); frame(4);
        Check(Squad.MemberOf(enemy) != null && native.Behavior == originalNative, "flanking reuses the combat AI on only the selected enemy");
        Run(Select(), Cmd("enemyai", -2, 0, 16, 64, 0)); frame(2);
        Check(Squad.MemberOf(enemy) == null, "restoring native AI unregisters its tactical membership");
        Run(Select(), Cmd("enemybehavior", -2, 1, 16, 96));

        var colors = Game.Graphics.SpritePalettes;
        var oldPalette = colors.ColorsSet(native);
        var otherPalette = colors.ColorsSet(enemy);
        int[] paint = new[] { 2, 0, -1, (int)EnemyId.Octorok }.Concat(Enumerable.Repeat(0x3e0, 15)).ToArray();
        Run(Cmd("enemypalette", paint));
        Check(colors.ColorsSet(native)?.All(c => c == 0x3e0) == true && colors.ColorsSet(enemy).SequenceEqual(otherPalette), "palette edits affect only the targeted enemy");
        var type = native.GameType; int health = native.Health;
        var look = native.Look; var scale = native.Scale;
        Run(Cmd("enemyappearance", 2, (int)EnemyId.Stalfos, 150, 0));
        Check(native.Look is EnemySkinLook && native.GameType == type && native.Health == health && native.Behavior == originalNative && native.Scale == 1.5,
            "borrowed native appearance keeps the actor's type, AI and health");
        var nativeFrame = Game.Sprites[(SpriteId)EnemyId.Stalfos].Pictures.Walking(Facing.Down).FirstOrDefault();
        if (nativeFrame != null)
        {
            var changed = nativeFrame.Colours.Select((c, i) => i % 16 == 0 ? c : (ushort)0x3e0).ToArray();
            var tinted = EnemySkinLook.Recolor(nativeFrame, changed).GetPixels();
            var original = nativeFrame.Image.GetPixels();
            Check(tinted.Where(c => c >> 24 != 0).Any() && !tinted.SequenceEqual(original)
                && tinted.Select(c => c >> 24 != 0).SequenceEqual(original.Select(c => c >> 24 != 0)),
                "borrowed sprite palette changes rendered pixels and preserves transparency");
        }
        else Check(false, "borrowed sprite provides a testable picture");
        Run(Cmd("enemyappearance", 2, -1, 100, 0));
        Check(native.Look == look && native.Scale == scale && (oldPalette == null ? colors.ColorsSet(native) == null : colors.ColorsSet(native).SequenceEqual(oldPalette)),
            "restoring appearance returns its look, size and palette");
        Run(Cmd("enemyappearance", 2, EventCombat.VariantOffset + 1, 100, 1));
        Check(native.Look is DatabaseLook && native.Health == health && native.GameType == type, "variant appearance copies custom art without replacing native combat stats");
        var customPalette = colors.ColorsSet(native)?.ToArray();
        Run(Cmd("enemypalette", paint));
        Check(colors.ColorsSet(native).SequenceEqual(customPalette), "custom PNG looks reject indexed palette edits instead of silently changing hidden colors");
        Run(new EventCommand("enemyanimation", "Charge", 2, 1, 0));
        Check(native.Look is DatabaseLook.Playback, "borrowed variant exposes its named animations");
        Run(Cmd("enemyreset", 2));
        Check(native.Look == look && native.Scale == scale && native.Behavior == originalNative, "reset unwinds a borrowed look during an active animation");
        Run(Cmd("enemypalette", paint));
        colors.SetColors(native, -1, Enumerable.Repeat(0x7c00, 15).ToArray());
        Run(Cmd("enemyreset", 2));
        Check(colors.ColorsSet(native)?.All(c => c == 0x7c00) == true, "reset preserves palette changes subsequently made by another system");
        colors.SetColors(native, -1, oldPalette);

        var fired = new List<Sprite>();
        var times = new List<int>();
        using var subscribe = Game.Enemies[EnemyId.FireballZora].Spawned.Subscribe(e => { fired.Add((Sprite)e.Actor); times.Add(Game.Memory.frame_counter); });
        void ClearShots()
        {
            foreach (var shot in Game.Actors.Sprites.Where(s => s.IsShot).ToArray()) shot.Remove();
            fired.Clear(); times.Clear();
        }
        EventCommand Pattern(int shape, int count, int limit, int wait = 6, int interval = 30, int range = 0, int turn = 0)
            => Cmd("enemypattern", -2, -1, interval, 48, range, 5, shape, count, 60, 5, limit, wait, turn);
        ClearShots();
        Run(Select(), Pattern(1, 3, 1)); frame(10);
        Check(fired.Count == 3 && fired.All(p => p.VelocityX > 0) && fired.Any(p => p.VelocityY < 0) && fired.Any(p => p.VelocityY > 0),
            "fan launches three prepared projectiles in distinct requested directions", $"shots {fired.Count}");
        frame(40);
        Check(fired.Count == 3, "finite volley count stops the pattern without an event wait");
        ClearShots(); Run(Select(), Pattern(2, 4, 1)); frame(10);
        Check(fired.Count == 4 && fired.Any(p => p.VelocityX < 0) && fired.Any(p => p.VelocityX > 0) && fired.Any(p => p.VelocityY < 0) && fired.Any(p => p.VelocityY > 0),
            "ring launches around the enemy without a duplicate final ray", $"shots {fired.Count}");
        ClearShots(); Run(Select(), Pattern(3, 3, 2, 6, 12)); frame(8);
        Check(fired.Count == 1, "burst respects initial wind-up and per-shot gap", $"shots {fired.Count}");
        frame(9);
        Check(fired.Count == 3 && times.Zip(times.Skip(1), (a, b) => (b - a) & 255).All(t => t == 5), "burst emits each shot at the configured gap", $"shots {fired.Count}, frames {string.Join(",", times)}");
        frame(30);
        Check(fired.Count == 6, "burst rest and finite volley count produce two complete bursts", $"shots {fired.Count}");
        ClearShots(); Run(Select(), Pattern(1, 3, 0, 1, 8, 1)); frame(24);
        Check(fired.Count == 0, "attack pattern clock waits while player is out of range");
        Run(Select(), Pattern(0, 1, 0, 1, 8)); frame(2);
        Run(Select(), Pattern(0, 1, 0, 1, 0)); frame(2); int stopped = fired.Count; frame(24);
        Check(fired.Count == stopped && enemy.Behavior != null, "stopping a pattern cancels shooting while keeping movement");
        ClearShots();
        return results;
    }
}
