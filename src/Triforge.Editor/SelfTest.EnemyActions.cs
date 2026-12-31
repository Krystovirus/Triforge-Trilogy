using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using ActorSprite = Triforge.Api.Sprite;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EnemyActionsTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException("Enemy actions: " + name);
            log($"PASS Enemy actions {++count:00}: {name}");
        }
        Check(EventCombat.Commands.All(k => EventCommands.Kind(k.Op) == k && EventCommands.Groups.Contains(k.Group)), "all enemy actions offered in the command library");
        var variant = w.SpritesModel.Duplicate(w.SpritesModel.All.First(s => s.Id == (int)EnemyId.Octorok));
        variant.Name = "Combat test Octorok";
        variant.Look = new LookModel
        {
            Pictures = { Enumerable.Repeat(0xff44aaeeu, 256).ToArray(), Enumerable.Repeat(0xffeeaa44u, 256).ToArray() },
            Animations = { new() { Name = "Charge", Frames = { 0, 1 }, Times = { 12, 12 } } },
        };
        try
        {
            Check(w.TestEnemyChoices(ParamKind.EnemyTemplate).Any(p => p.Item1 == EventCombat.VariantOffset + variant.Variant && p.Item2.Contains(variant.Name)), "Enemy Studio variants appear by name");
            Check(w.TestEnemyChoices(ParamKind.EnemyShot).Any(p => p.Item2.Contains("Fireball")) && w.TestEnemyChoices(ParamKind.EnemyShot).Any(p => p.Item2.Contains("Bone")), "prepared attacks and native projectiles appear");
            Check(!w.TestEnemyChoices(ParamKind.EnemyTarget).Any(p => p.Item1 == 0), "enemy target picker excludes the player");
            var saved = new List<EventCommand>();
            foreach (var k in EventCombat.Commands)
            {
                var c = EventCommands.Make(k.Op)[0];
                if (c.Op == "enemyspawn") c.N[0] = EventCombat.VariantOffset + variant.Variant;
                if (c.Op == "enemyanimation") { c.N[0] = EventCombat.Selected; c.T = "Charge"; }
                w.TestCommandWindow = win =>
                {
                    win.Show(); Dispatcher.UIThread.RunJobs();
                    if (c.Op == "enemyanimation")
                    {
                        var source = win.GetVisualDescendants().OfType<ComboBox>().Single(b => b.Name == "CueAnimationSource");
                        source.SelectedItem = variant.Name + " · variant";
                        Dispatcher.UIThread.RunJobs();
                        var picker = win.GetVisualDescendants().OfType<ListBox>().Single(b => b.Name == "CueAnimationList");
                        Check(Equals(picker.SelectedItem, "Charge"), "the saved name is selected in the chosen variant’s animation catalog");
                    }
                    if (c.Op == "enemypalette")
                    {
                        for (int tick = 0; tick < 200 && !win.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "EnemyPaletteCopy"); tick++) Pump(Task.Delay(25));
                        var copy = win.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "EnemyPaletteCopy");
                        copy.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                        var red = win.GetVisualDescendants().OfType<NumericUpDown>().Single(b => b.Name == "EnemyPaletteRed");
                        red.Value = 17;
                        Check(win.GetVisualDescendants().OfType<Button>().Count(b => b.Name?.StartsWith("EnemySwatch") == true) == 15,
                            "palette editor offers fifteen swatches and RGB editing");
                    }
                    if (c.Op is "enemyattack" or "enemyanimation" or "enemypalette" or "enemypattern" or "enemyai" or "enemyappearance") Snap(win, Path.Combine(folder, c.Op + ".png"));
                    Check(win.TestOk() == null, $"{k.Name}: settings accepted");
                };
                var edit = w.TestEditEnemyCommand(c); Pump(edit);
                Check(edit.Result && EventCommands.Describe(c, w.BookModel) != c.Op, $"{k.Name}: readable event line");
                saved.Add(c);
            }
            var book = new EventBook { Events = { new() { Id = 1, Map = "area:2C", Pages = new() { new() { Commands = saved } } } } };
            string json = book.ToJson();
            Check(EventBook.FromJson(json).ToJson() == json && saved.Single(c => c.Op == "enemyanimation").T == "Charge" && (saved.Single(c => c.Op == "enemypalette").N[4] & 31) == 17, "all command parameters and animation names survive JSON save/reload");
            File.WriteAllText(Path.Combine(folder, "enemy-actions-events.json"), json);
            var cancel = saved.Single(c => c.Op == "enemyattack");
            int[] before = cancel.N.ToArray();
            w.TestCommandWindow = win =>
            {
                win.Show(); Dispatcher.UIThread.RunJobs();
                win.GetVisualDescendants().OfType<NumericUpDown>().First().Value = 99;
                win.TestCancel();
            };
            var cancelled = w.TestEditEnemyCommand(cancel); Pump(cancelled);
            Check(!cancelled.Result && cancel.N.SequenceEqual(before), "Cancel discards enemy action edits");
            Check(EventCombat.Problem(new("enemyanimation", "Charge", -2, 1, 1)) != null, "loop plus wait rejected instead of hanging an event");
            Check(EventCombat.Problem(new("enemyattack", "", -2, 999, 32, 0)) != null, "unknown projectile rejected");

            var encounter = new ScriptEvent { Id = 991, Map = "area:2C", X = 13, Y = 12 };
            MainWindow.MakeQuick(encounter, "enemy", false, 0x2c);
            Check(MainWindow.QuickEvents.Any(q => q.Kind == "enemy") && encounter.Pages.Count == 1
                && encounter.Pages[0].GameBehavior && encounter.Pages[0].Trigger == EventTrigger.Enter
                && encounter.Pages[0].Combat == null && encounter.Pages[0].Commands.Count == 0,
                "quick Enemy encounter inherits database attacks without a conflicting setup command");
            Check(EventCombat.PatternAngles(1, 3, 60).SequenceEqual(new double[] { -30, 0, 30 })
                && EventCombat.PatternAngles(2, 4, 360).SequenceEqual(new double[] { 0, 90, 180, 270 }),
                "fan and ring preview angles match runtime launch geometry");

        }
        finally { w.TestCommandWindow = null; w.SpritesModel.Variants.Remove(variant); }

        var runtimeFolder = Path.Combine(folder, "combat-fixture");
        Directory.CreateDirectory(Path.Combine(runtimeFolder, GameDatabase.PicturesFolder));
        string fixtureAssets = Path.Combine(runtimeFolder, "zelda3_assets.dat");
        var pixels = Enumerable.Range(0, 32 * 16).Select(i => i % 32 < 16 ? 0xff44aaeeu : 0xffeeaa44u).ToArray();
        Png.Write(Path.Combine(runtimeFolder, GameDatabase.PicturesFolder, "enemy-test.png"), pixels, 32, 16);
        var db = new GameDatabase
        {
            Variants = new() { ["1"] = new()
            {
                Base = (int)EnemyId.Octorok, Name = "Combat test Octorok", Health = 77, Damage = 3, Prize = 4, Speed = 150, Size = 125,
                Colors = Enumerable.Repeat(0x1f, 15).ToArray(), Traits = new[] { "shielded" },
                Look = new() { Picture = "enemy-test.png", Otherwise = "Idle", Animations =
                {
                    new() { Name = "Idle", Frames = { 0 }, Times = { 8 } },
                    new() { Name = "Charge", Frames = { 0, 1 }, Times = { 12, 12 } },
                } },
            } },
        };
        db.Write(fixtureAssets);
        var play = GameEngine.Run(() => PlayEnemyActions(fixtureAssets)); Pump(play);
        foreach (var (name, good, detail) in play.Result) Check(good, name + (string.IsNullOrEmpty(detail) ? "" : " — " + detail));
        log($"Enemy actions: {count} passed");
    }

    private static List<(string, bool, string)> PlayEnemyActions(string fixtureAssets)
    {
        var results = new List<(string, bool, string)>();
        void Check(bool ok, string name, string detail = "") => results.Add((name, ok, detail));
        var r = MapEventRunner.Instance;
        var snapshot = ZeldaRtl.CaptureState();
        void Frame(int count = 1)
        {
            for (int i = 0; i < count; i++)
            {
                ZeldaRtl.RunFrame((int)r.Filter(Buttons.None, Buttons.None));
                r.AfterFrame(); TextRegistry.Instance.AfterFrame();
            }
        }
        EventCommand Cmd(string op, params int[] n) => new(op, "", n);
        EventCommand Select(int radius = 3) => Cmd("enemyselect", (int)EnemyId.Octorok, 13, 12, radius);
        try
        {
            r.Use(new EventBook());
            Game.World.ModWorlds.Warp(null, 0x2c, 10, 12);
            for (int i = 0; i < 400 && !(main_module_index == 9 && submodule_index == 0 && i > 30); i++) Frame();
            link_player_handler_state = 0;
            Game.Link.MaxHealth = Game.Link.Health = 160;
            foreach (var s in Game.Actors.Sprites.ToArray()) s.Remove();
            Frame(2);
            GameDatabase.Apply(fixtureAssets);
            Check(SpriteVariants.Find(1)?.Look is DatabaseLook, "saved Enemy Studio variant registered with its named animations");
            var page = new EventPage { Trigger = EventTrigger.Call };
            var nativePage = new EventPage { Trigger = EventTrigger.Call, Sprite = (int)EnemyId.Octorok, GameBehavior = true };
            var book = new EventBook { Events =
            {
                new() { Id = 1, Name = "Combat test", Map = "area:2C", X = 13, Y = 12, Pages = new() { page } },
                new() { Id = 2, Name = "Enemy actor", Map = "area:2C", X = 17, Y = 12, Pages = new() { nativePage } },
            } };
            var quick = new ScriptEvent { Id = 3, Map = "area:2C", X = 15, Y = 14 };
            MainWindow.MakeQuick(quick, "enemy", false, 0x2c);
            quick.Pages[0].Commands.Add(Cmd("enemyai", -1, 4, 16, 96, 0));
            book.Events.Add(quick);
            r.Use(book); Frame(12);
            Check(r.LookOf(3) is { IsAlive: true } encounter && Squad.MemberOf(encounter) != null,
                "map-entry enemy encounter applies its tactics to its native actor");
            void Begin(params EventCommand[] commands)
            {
                page.Commands = commands.ToList();
                if (r.StartEvent(1) is { } why) throw new InvalidOperationException(why + " " + r.Where());
                Frame();
            }
            void Finish()
            {
                for (int i = 0; i < 600 && r.Busy; i++) Frame();
                if (r.Busy) throw new InvalidOperationException("Enemy action wait did not finish: " + r.Where());
            }
            void Run(params EventCommand[] commands) { Begin(commands); Finish(); }
            Run(Cmd("enemyspawn", EventCombat.VariantOffset + 1, 13, 12), Cmd("enemybehavior", -2, 1, 16, 96));
            var enemy = Game.Actors.Sprites.FirstOrDefault(s => s.IsAlive && s.Health == 77);
            if (enemy == null) throw new InvalidOperationException("Variant did not spawn: " + r.Where());
            var native = r.LookOf(2);
            var originalBehavior = native?.Behavior;
            Check(enemy.Health == 77 && enemy.Scale == 1.25 && enemy.Traits.Has("shielded") && sprite_bump_damage[enemy.Slot] % 16 == 3
                && ModHost.Enemies.SpriteSlotSpeeds?[enemy.Slot] == 150 && sprite_flags5[enemy.Slot] % 16 == 4,
                "spawn applies variant health, scale, traits, damage, speed and prize after native setup");
            Check(native is { IsAlive: true } && native.Health != 77 && !native.Traits.Has("shielded"), "variant changes do not leak to another enemy of the same base type");
            var at = (enemy.X, enemy.Y); Frame(18);
            Check((enemy.X, enemy.Y) == at, "stand-still behavior holds the selected enemy's position");
            Run(Select(), Cmd("enemytrait", -2, 0, 3), Cmd("enemytrait", -2, 0, 4));
            Check(enemy.Traits.Has("tiny") && !enemy.Traits.Has("huge") && !native.Traits.Has("tiny"), "trait changes are per enemy and Huge/Tiny are exclusive");
            Run(Select(), Cmd("enemytrait", -2, 1, 4));
            Check(!enemy.Traits.Has("tiny") && enemy.Traits.Has("shielded"), "remove one trait preserves the variant's other traits");
            Run(Select(), Cmd("enemybehavior", -2, 4, 16, 96));
            Check(enemy.Behavior != null && native.Behavior == originalBehavior, "movement behavior assigned only to the selected enemy");
            Frame(4);
            Check((enemy.X, enemy.Y) != at, "chase behavior actually moves the enemy in engine frames");
            Run(Select(8), Cmd("enemybehavior", -2, 1, 16, 96));

            int spawned = 0;
            ActorSprite lastShot = null;
            using var shots = Game.Enemies[EnemyId.FireballZora].Spawned.Subscribe(e => { spawned++; lastShot = (ActorSprite)e.Actor; });
            Run(Select(8), Cmd("enemyattack", -2, -1, 32, 5)); Frame(2);
            Check(spawned == 1 && lastShot is { IsAlive: true } && lastShot.Floor == enemy.Floor && sprite_E[lastShot.Slot] == 0x54 && lastShot.VelocityX > 0,
                "single fireball has native projectile setup, floor and requested direction", $"spawned {spawned}");
            ActorSprite bone = null, rock = null;
            using var bones = Game.Enemies[EnemyId.Stalfos].Spawned.Subscribe(e => bone = (ActorSprite)e.Actor);
            using var rocks = Game.Projectiles[ProjectileId.OctorokRock].Spawned.Subscribe(e => rock = (ActorSprite)e.Actor);
            Run(Select(8), Cmd("enemyattack", -2, -2, 32, 2)); Frame(2);
            Check(bone is { IsAlive: true } && sprite_A[bone.Slot] == 1 && bone.VelocityY < 0, "bone attack gets its special Stalfos state and upward aim");
            // on the grass: where they are is the roof of Link's House, a stone breaks on it
            var (stoodLink, stoodEnemy) = ((Game.Link.X, Game.Link.Y), (enemy.X, enemy.Y));
            (Game.Link.X, Game.Link.Y, enemy.X, enemy.Y) = (2112, 2830, 2160, 2830);
            Run(Select(20), Cmd("enemyattack", -2, (int)ProjectileId.OctorokRock, 32, 0)); Frame(2);
            Check(rock is { IsAlive: true } && rock.VelocityX < 0, "native projectile type launches toward the player",
                rock == null ? "none" : $"alive {rock.IsAlive}, {rock.VelocityX}/{rock.VelocityY} at {rock.X},{rock.Y}");
            ((Game.Link.X, Game.Link.Y), (enemy.X, enemy.Y)) = (stoodLink, stoodEnemy);
            int before = spawned;
            Run(Select(8), Cmd("enemyshoot", -2, -1, 8, 32, 0, 5)); Frame(25);
            Check(spawned >= before + 3, "repeating projectile attack fires at its configured cadence", $"shots {spawned - before}");
            Run(Select(8), Cmd("enemyshoot", -2, -1, 0, 32, 0, 5)); Frame(2); before = spawned; var held = (enemy.X, enemy.Y); Frame(25);
            Check(spawned == before && (enemy.X, enemy.Y) == held, "stopping scripted shooting preserves the movement behavior");
            Run(Select(8), Cmd("enemyshoot", -2, -1, 4, 32, 1, 0)); Frame(20);
            Check(spawned == before, "shooting respects its range from the player");
            Run(Select(8), Cmd("enemyshoot", -2, -1, 0, 32, 0, 0));

            foreach (var result in EnemySetupRuntimeTests(Run, Frame, enemy, native)) results.Add(result);

            var look = enemy.Look;
            Begin(Select(8), new("enemyanimation", "Charge", -2, 0, 1), EventCommand.SetSwitch(731, true));
            Check(enemy.Look is DatabaseLook.Playback && !r.Switch(731), "named animation starts and holds following event commands");
            Frame(10);
            Check(enemy.Look is DatabaseLook.Playback && !r.Switch(731), "animation uses its frame durations instead of the global draw clock");
            Game.Actors.AreHeld = true; Frame(30);
            Check(enemy.Look is DatabaseLook.Playback && !r.Switch(731), "holding actors pauses the animation's playback clock");
            Game.Actors.AreHeld = false;
            Finish();
            Check(enemy.Look == look && r.Switch(731), "one-shot animation restores the original look and resumes the event");
            Run(Select(8), new("enemyanimation", "Charge", -2, 1, 0)); Frame(40);
            var loop = enemy.Look;
            Check(loop is DatabaseLook.Playback, "looping animation survives beyond one cycle without blocking");
            Run(Select(8), new("enemyanimation", "Missing", -2, 0, 1));
            Check(enemy.Look == loop, "unknown animation fails safely and preserves current playback");
            Run(Select(8), Cmd("enemyreset", -2));
            Check(enemy.Look == look && enemy.Behavior == null && enemy.Traits.Has("shielded"), "restore returns behavior and look while preserving explicit traits");

            nativePage.Commands = new() { Cmd("enemybehavior", -1, 1, 16, 96) };
            Check(r.StartEvent(2) == null, "native enemy actor event can run"); Frame(); Finish();
            Check(native.Behavior != originalBehavior, "This event targets its own living enemy");
            Run(Cmd("enemytrait", 2, 0, 2));
            Check(native.Traits.Has("shielded"), "an explicit event id targets its live enemy");
            Run(Select(8), Cmd("enemybehavior", -2, 1, 16, 96), Cmd("enemyselect", (int)EnemyId.Octorok, 0, 0, 0), Cmd("enemytrait", -2, 0, 4));
            Check(!enemy.Traits.Has("tiny") && !native.Traits.Has("tiny"), "a missed selection clears the previous target");
            Begin(Select(8), Cmd("wait", 12), Cmd("enemytrait", -2, 0, 4));
            int oldSlot = enemy.Slot, x = enemy.X, y = enemy.Y;
            enemy.Remove();
            var replacement = Game.Enemies[EnemyId.Octorok].Spawn(x, y);
            Frame(2); Finish();
            Check(!enemy.Exists && replacement is { IsAlive: true } && !replacement.Traits.Has("tiny"), "a despawned target never controls a replacement", $"slot {oldSlot} → {replacement?.Slot}");
            int enemies = Game.Actors.Sprites.Count(s => s.Kind == ActorKind.Enemy);
            Run(Cmd("enemyspawn", EventCombat.VariantOffset + 999, 13, 12), Cmd("enemytrait", -2, 0, 4));
            Check(Game.Actors.Sprites.Count(s => s.Kind == ActorKind.Enemy) == enemies && !replacement.Traits.Has("tiny"), "missing variant neither spawns a fallback nor reuses an old selection");
            var external = Behavior.From(_ => { });
            native.Behavior = external;
            Run(Cmd("enemyreset", 2));
            Check(native.Behavior == external, "restore does not overwrite behavior assigned by another system");
            GameDatabase.Apply(Path.Combine(Path.GetDirectoryName(fixtureAssets), "empty", "zelda3_assets.dat"));
            Check(SpriteVariants.Find(1) == null, "opening an empty database clears the previous project's spawn variants");
        }
        finally
        {
            r.Use(new EventBook());
            SpriteVariant.ClearAll();
            ZeldaRtl.RestoreState(snapshot);
        }
        return results;
    }
}
