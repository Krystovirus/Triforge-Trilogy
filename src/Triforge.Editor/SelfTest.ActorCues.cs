using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void ActorCuesTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        int checks = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Actor cues: " + label);
            log($"PASS Actor cues {++checks:00}: {label}");
        }
        void Settle() { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(100)); }
        T FindControl<T>(Window owner, string name) where T : Control => owner.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        LookModel Art(string name) => new()
        {
            FrameWidth = 16, FrameHeight = 16, OriginX = 0, OriginY = 0, Otherwise = name,
            Pictures = [Enumerable.Repeat(0xffc0c0c0u, 256).ToArray(), Enumerable.Repeat(0xff808080u, 256).ToArray()],
            Animations = [new() { Name = name, Frames = [0, 1], Times = [8, 8] }],
        };
        if (w.SpritesModel == null) { w.TestDatabaseWindow = win => win.Accept(); Pump(w.EditDatabase()); w.TestDatabaseWindow = null; }
        var model = w.SpritesModel;
        var original = model.Snapshot();
        int start = w.JournalAt;
        string fixture = Path.Combine(folder, "actor-cues-fixture", "zelda3_assets.dat");
        Directory.CreateDirectory(Path.GetDirectoryName(fixture));
        try
        {
            var map = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
            Pump(w.Open(map)); Pump(w.EnterMapEvents()); Settle();
            int template = Array.FindIndex(MainWindow.QuickEvents, q => q.Kind == "touchreaction") + 1;
            Check(template > 0, "New event offers a Touch reaction template");
            w.TestEventWindow = win => { win.Show(); Settle(); Snap(win, Path.Combine(folder, "touch-reaction-event.png")); Check(win.TestOk() == null, "Touch reaction opens as an editable event draft"); };
            w.BeginEventPlacement(template);
            Pump(w.Put(new(MainWindow.PlaceKind.Script, template, "Touch reaction"), new PixelPoint(12, 12))); Settle();
            w.TestEventWindow = null;
            var placed = w.BookModel.Events.Single(e => e.Name == "Touch reaction");
            var page = placed.Pages[0];
            var sample=new ScriptEvent();MainWindow.MakeQuick(sample,"smoke",false,0x2c);
            sample.Pages[0].Effects.ParticleRate=0;sample.Pages[0].Effects.OffsetX=0;
            var round=EventBook.FromJson(new EventBook{Events=[sample]}.ToJson()).Events[0].Pages[0].Effects;
            Check(!round.Additive&&round.ParticleRate==0&&round.OffsetX==0&&round.Particles==EventParticleKind.Smoke,"effect preset, false and zero settings survive JSON round trip");
            Check(MainWindow.CommonRecipes.Length>=8&&MainWindow.CommonRecipes.All(r=>r.Make().Count>0&&r.Make().All(c=>EventCommands.Kind(c.Op)!=null)),"common-event recipe library creates valid native commands");
            w.SetLayer(EditLayer.Lower);Settle();
            Check(!w.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="MapPrefabs"),"Standalone decorative Prefabs button removed from map toolbar");
            Check(!w.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="QuickSpawnPlace"&&b.IsEffectivelyVisible),"Event effects stay out of the Stamp workflow");
            w.EventMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);Settle();
            var placeButton=FindControl<Button>(w,"QuickSpawnPlace");
            Check(placeButton.IsEffectivelyVisible&&placeButton.IsEnabled,"Place Events exposes the existing placement palette");
            placeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Settle();
            var picker=w.PlacementPaletteWindow;
            var categories=FindControl<ComboBox>(picker,"SpawnCategory");
            Check((string)categories.SelectedItem=="Events & rewards"&&!categories.Items.OfType<string>().Contains("Prefabs")&&!picker.GetVisualDescendants().OfType<Button>().Any(b=>b.Tag is MainWindow.PlaceBrush {Kind:MainWindow.PlaceKind.Prefab}),"Default events stay uncluttered, with no standalone Prefabs category");
            categories.SelectedItem="Ambient effects";Settle();
            var cards=picker.GetVisualDescendants().OfType<Button>().Where(b=>b.Tag is MainWindow.PlaceBrush {Kind:MainWindow.PlaceKind.Prefab}).ToArray();
            Check(cards.Length==8&&cards.All(b=>b.IsEnabled),"event palette retains all eight optional decorative effects");
            Snap(picker,Path.Combine(folder,"map-prefab-library.png"));
            cards.Single(b=>((MainWindow.PlaceBrush)b.Tag).Name=="Lit lantern").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.QuickPlacementAction);Settle();
            Check(w.Placing?.Kind==MainWindow.PlaceKind.Prefab,"selecting a lantern arms its placement brush");
            var cell=new PixelPoint(13,12);w.MapGrid.TestPress(cell,false);w.MapGrid.TestRelease(cell);Settle();
            var prefab=w.BookModel.Events.Single(e=>e.Name=="Lit lantern");
            Check(prefab.Pages[0].Prefab=="lantern"&&prefab.Pages[0].Effects.Light&&prefab.Pages[0].Commands.Count==0&&w.Placing==null,"one map click places visible lantern and light with zero commands or dialog");
            var mark=w.OpenEvents.Single(e=>e.Title=="Lit lantern");
            w.SetLayer(EditLayer.Lower);Settle();
            Check(w.MapGrid.Prefabs.Any(p=>p.X==cell.X&&p.Y==cell.Y),"prefab artwork stays visible outside the Events workspace");
            w.SetLayer(EditLayer.Events);Settle();
            w.TestEventWindow=win=>{
                win.Show();Settle();var tabs=FindControl<TabControl>(win,"EventDetailTabs");tabs.SelectedIndex=1;Settle();
                FindControl<Button>(win,"EffectPreset_crystal").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Settle();
                Snap(win,Path.Combine(folder,"prefab-effects-inspector.png"));
                tabs=FindControl<TabControl>(win,"EventDetailTabs");tabs.SelectedIndex=0;Settle();
                Check(win.TestOk()==null,"placed prefab can be customized through its inspector later");
            };
            Pump(w.EditEvent(w.OpenEvents.Single(e=>e.Title=="Lit lantern")));Settle();w.TestEventWindow=null;
            Check(prefab.Pages[0].Prefab=="lantern"&&prefab.Pages[0].Effects.Particles==EventParticleKind.Sparkles,"editing effects leaves the placed object's art and identity intact");
            var persisted=EventBook.FromJson(w.BookModel.ToJson()).Events.Single(e=>e.Name=="Lit lantern");
            Check(persisted.Pages[0].Prefab=="lantern"&&persisted.Pages[0].Effects.Light,"prefab identity and light survive persistence");
            Check(page.Trigger == EventTrigger.Touch && page.GameBehavior && page.Commands.Select(c => c.Op).SequenceEqual(["text", "actorflash", "actorexplode"]),
                "the template links touch, dialogue, a timed color change and an explosion in order");

            var variant = model.Duplicate(model.All.Single(s => s.Id == page.Sprite));
            variant.Name = "Reaction test variant";
            variant.Look = Art("Charge up");
            variant.Look.Animations.Add(new() { Name = "Idle", Frames = [1], Times = [8] });
            page.EnemyVariant = variant.Variant;
            model.All.Single(s => s.Id == (int)SpriteId.KakarikoAdult).Look = Art("Wave");
            var effect = model.Effects.First();
            effect.Look = Art("Puff test");
            model.WriteTo(fixture, copy: true);

            var named = new EventCommand("enemyanimation", "Idle", EventCombat.ThisEvent, 0, 1);
            w.TestCommandWindow = win =>
            {
                win.Show(); Settle();
                var catalog = FindControl<ListBox>(win, "CueAnimationList");
                Check(catalog.ItemsSource.Cast<string>().SequenceEqual(["Charge up", "Idle"]), "the editor lists the selected page’s animations by name");
                catalog.SelectedItem = "Charge up"; Settle();
                var image = FindControl<Image>(win, "CuePreviewImage");
                var first = image.Source;
                FindControl<Button>(win, "CuePreviewNext").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(first != null && image.Source != null && image.Source != first, "named animation preview steps through the actual imported frames");
                Snap(win, Path.Combine(folder, "actor-animation-chooser.png"));
                Check(win.TestOk() == null, "the selected named animation can be accepted");
            };
            Pump(w.TestEditActorCue(named, placed, page));
            Check(named.T == "Charge up" && named.Arg(2) == 1, "the command retains the animation choice and wait setting");

            var native = new EventCommand("enemyanimation", "", EventCombat.ThisEvent, 0, 1, EventCues.NativeMotion, 0, 30);
            w.TestCommandWindow = win =>
            {
                win.Show();
                for (int i = 0; i < 180 && FindControl<Image>(win, "CuePreviewImage").Source == null; i++) Pump(Task.Delay(20));
                Check(FindControl<Image>(win, "CuePreviewImage").Source != null, "the actor’s captured native pictures are available beside named animations");
                for (int i=0; i<180 && !win.GetVisualDescendants().OfType<ListBox>().Any(b=>b.Name=="CueNativeClip"); i++) Pump(Task.Delay(20));
                var clips = FindControl<ListBox>(win,"CueNativeClip");
                Check(clips.ItemsSource.Cast<string>().Any(c => c.Contains("Directional stepping")), "native clip list labels available directional stepping sequences");
                clips.SelectedIndex = 1; Settle();
                Check(FindControl<Image>(win, "CuePreviewImage").Source != null, "directional native clip selection updates the preview");
                Snap(win, Path.Combine(folder, "actor-native-motion.png"));
                Check(win.TestOk() == null, "captured motion can be saved without an animation name");
            };
            Pump(w.TestEditActorCue(native, placed, page));
            Check(native.Arg(4) is >= 1 and <= 4, "native clip choice is persisted with the command");

            page.GameBehavior = false;
            w.TestEventWindow = win =>
            {
                win.Show(); Settle(); FindControl<Expander>(win, "EventAppearance").IsExpanded = true; Settle();
                var picker = FindControl<ComboBox>(win,"StandingAnimation");
                for (int i=0; i<180 && picker.ItemsSource == null; i++) Pump(Task.Delay(20));
                var labels = picker.ItemsSource.Cast<string>().ToArray();
                Check(labels.Contains("Charge up") && labels.Contains("Idle"), "event appearance lists its own standing clips by name");
                picker.SelectedIndex = Array.IndexOf(labels,"Charge up"); Settle();
                Check(FindControl<Image>(win,"CuePreviewImage").Source != null, "the standing clip has the same live preview");
                Snap(win, Path.Combine(folder,"standing-animation-chooser.png"));
                Check(win.TestOk() == null, "the standing clip can be accepted in the event window");
            };
            Pump(w.EditEvent(new MapEvent(EventKind.Script, placed.X*16+8, placed.Y*16+8, placed.Name, "") { Source = new ScriptRef(placed.Id) }));
            w.TestEventWindow = null;
            Check(EventBook.FromJson(w.BookModel.ToJson()).Events.Single(e=>e.Id==placed.Id).Pages[0].StandingAnimation == "custom:Charge up", "standing clip survives an event book round trip");
            page.GameBehavior = true;
            page.StandingAnimation = null;

            var pose = new EventCommand("enemyanimation", "", EventCombat.ThisEvent, 0, 1, EventCues.NativePose, 65535, 12);
            w.TestCommandWindow = win =>
            {
                win.Show();
                for (int i = 0; i < 180 && !win.GetVisualDescendants().OfType<ListBox>().Any(b => b.Name == "CuePose"); i++) Pump(Task.Delay(20));
                var catalog = FindControl<ListBox>(win, "CuePose");
                Check(win.TestOk() != null, "a held native pose requires an available picture");
                catalog.SelectedItem = catalog.Items[0]; Settle();
                Check(FindControl<Image>(win, "CuePreviewImage").Source != null, "the native pose picker displays and previews selectable pictures");
                Snap(win, Path.Combine(folder, "actor-native-poses.png"));
                Check(win.TestOk() == null, "a selected pose can be held for the authored duration");
            };
            Pump(w.TestEditActorCue(pose, placed, page));

            w.TestCommandWindow = win =>
            {
                win.Show(); Settle();
                var first = FindControl<TextBox>(win, "CueFirstColor");
                first.Text = "#oops"; Settle();
                Check(win.TestOk() != null, "invalid tint input is reported before Apply");
                first.Text = "#FF4000";
                FindControl<TextBox>(win, "CueSecondColor").Text = "#0060FF"; Settle();
                Check(FindControl<Image>(win, "CuePreviewImage").Source != null, "the flash dialog previews a tint on the actor’s own artwork");
                Snap(win, Path.Combine(folder, "actor-flash-colors.png"));
                Check(win.TestOk() == null, "edited tints can be accepted");
            };
            Pump(w.TestEditActorCue(page.Commands[1], placed, page));
            w.TestCommandWindow = null;
            var copy = EventBook.FromJson(w.BookModel.ToJson()).Events.Single(e => e.Id == placed.Id);
            Check(copy.Pages[0].Commands[1].Arg(1) == 0xff4000 && copy.Pages[0].Commands[1].Arg(2) == 0x0060ff,
                "custom flash colors survive saving and reopening the event book");

            var runtime = GameEngine.Run(() => PlayActorCues(folder, assets, fixture, copy, effect.Id));
            Pump(runtime);
            foreach (var (ok, label) in runtime.Result) Check(ok, label);
        }
        finally
        {
            w.TestEventWindow = null; w.TestCommandWindow = null;
            while (w.JournalAt > start) Pump(w.UndoStep(true));
            model.Restore(original);
        }
        log($"Actor cues: {checks} passed");
    }

    private static List<(bool, string)> PlayActorCues(string folder, string assets, string fixture, ScriptEvent placed, int effect)
    {
        var results = new List<(bool, string)>();
        var runner = MapEventRunner.Instance;
        var snapshot = ZeldaRtl.CaptureState();
        bool oldFlashes = ModHost.World.FlashesOff;
        Buttons previous = Buttons.None;
        void Frame(Buttons buttons = Buttons.None)
        {
            GraphicsRegistry.Instance.BeginFrame();
            ZeldaRtl.RunFrame((int)runner.Filter(buttons, previous));
            previous = buttons;
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame(); GraphicsRegistry.Instance.SortForDrawing();
        }
        void Frames(int count) { for (int i = 0; i < count; i++) Frame(); }
        uint[] Capture(string name)
        {
            int side = ZeldaRtl.Env.ppu.extraLeftRight, width = 256 + side * 2;
            var buffer = new byte[width * 240 * 4];
            ZeldaRtl.DrawPpuFrame(buffer, width * 4, Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var pixels = new uint[256 * 224];
            for (int y = 0; y < 224; y++)
            for (int x = 0; x < 256; x++)
            {
                int at = (y * width + x + side) * 4;
                int b = buffer[at], g = buffer[at + 1], r = buffer[at + 2];
                pixels[y * 256 + x] = 0xff000000u | (uint)r | (uint)g << 8 | (uint)b << 16;
            }
            Png.Write(Path.Combine(folder, name + ".png"), pixels, 256, 224);
            return pixels;
        }
        static bool IsWarm(uint color) => (color & 255) > (color >> 8 & 255) + 60 && (color & 255) > (color >> 16 & 255) + 60;
        static bool IsCool(uint color) => (color >> 16 & 255) > (color >> 8 & 255) + 60 && (color >> 16 & 255) > (color & 255) + 60;
        static int ColorChanges(uint[] warm, uint[] cool) => warm.Zip(cool).Count(pair => IsWarm(pair.First) && IsCool(pair.Second));
        void Finish()
        {
            for (int i = 0; i < 650 && runner.Busy; i++) Frame();
            if (runner.Busy) throw new InvalidOperationException("Cue did not finish. " + runner.Where());
        }
        try
        {
            runner.Use(new()); sram_progress_indicator = 2; ModHost.World.FlashesOff = false;
            Game.World.ModWorlds.Warp(null, 0x2c, 18, 12);
            for (int i = 0; i < 400 && !(main_module_index == 9 && submodule_index == 0 && i > 40); i++) Frame();
            Game.Link.MaxHealth = 160; Game.Link.Health = 160; link_player_handler_state = 0;
            foreach (var sprite in Game.Actors.Sprites.ToArray()) sprite.Remove();
            Frames(2);
            Game.Graphics.FitSprites(assets);
            GameDatabase.Apply(fixture);
            placed.Id = 1; placed.Map = "area:2C"; placed.X = 21; placed.Y = 12;
            placed.Pages[0].Commands.Add(EventCommand.SetSwitch(841, true));
            // Leave room for the neighbor's native walk to stay in view for both tint frames.
            var neighbor = new ScriptEvent { Id = 2, Map = placed.Map, X = 20, Y = 10, Pages = [new() { Sprite = placed.Pages[0].Sprite, GameBehavior = true, Trigger = EventTrigger.Call }] };
            var person = new ScriptEvent { Id = 3, Map = placed.Map, X = 19, Y = 14, Pages = [new() { Sprite = (int)SpriteId.KakarikoAdult, Trigger = EventTrigger.Call, StandingAnimation = "custom:Wave" }] };
            var control = new ScriptEvent { Id = 4, Map = placed.Map, X = 18, Y = 14, Pages = [new() { Trigger = EventTrigger.Call }] };
            runner.Use(new EventBook { Events = [placed, neighbor, person, control] });
            Frames(14);
            var actor = runner.LookOf(1);
            var other = runner.LookOf(2);
            if (actor is not { IsAlive: true } || other is not { IsAlive: true }) throw new InvalidOperationException("The native cue actors did not initialize. " + runner.Where());
            results.Add((!runner.Busy, "the Touch event waits while Link is away from its actor"));
            Game.Link.X = actor.X - 16; Game.Link.Y = actor.Y;
            for (int i = 0; i < 90 && main_module_index != 0x0e; i++) Frame();
            Frames(18);
            results.Add((main_module_index == 0x0e && runner.Busy && actor.IsAlive && runner.ActorCueColor(actor) == null,
                "contact without pressing A opens the dialogue before starting the color sequence"));
            Capture("touch-reaction-dialogue");

            for (int i = 0; i < 250 && runner.ActorCueColor(actor) == null && actor.IsAlive; i++)
                Frame(i % 16 == 0 && main_module_index == 0x0e ? Buttons.A : Buttons.None);
            results.Add((runner.ActorCueColor(actor) != null && actor.IsAlive && !runner.Switch(841), "the cue waits for dialogue and holds the remaining commands while colors change"));
            Frames(2); var warm = Capture("touch-reaction-warm");
            Frames(8); var cool = Capture("touch-reaction-cool");
            int recolored = ColorChanges(warm, cool);
            results.Add((recolored > 100 && runner.ActorCueColor(other) == null,
                $"the same {recolored} rendered pixels change from warm to cool and the neighbor keeps its colors"));
            for (int i = 0; i < 180 && actor.IsAlive; i++) Frame();
            bool explosion = Enumerable.Range(0, 16).Any(slot => sprite_state[slot] == 4 && sprite_A[slot] > 0);
            Frame(); Capture("touch-reaction-explosion");
            results.Add((explosion && !actor.IsAlive && other.IsAlive && runner.Switch(841), "the native blast removes only its actor and lets the following command run"));
            Frames(100);
            results.Add((runner.LookOf(1)?.IsAlive != true && other.IsAlive && !runner.Busy && runner.Filter(Buttons.Up, Buttons.None) == Buttons.Up,
                "the removed actor stays gone during this visit and Link gets control back"));

            void Start(params EventCommand[] commands)
            {
                control.Pages[0].Commands = commands.ToList();
                if (runner.StartEvent(4) is { } why) throw new InvalidOperationException(why);
                Frame();
            }
            var oldBehavior = other.Behavior;
            var oldLook = other.Look;
            Start(new EventCommand("actorflash", "", 2, 0xff4000, 0x0060ff, 8, 2, 1));
            Frames(2); var nativeWarm = Capture("actor-native-warm");
            Frames(8); var nativeCool = Capture("actor-native-cool");
            results.Add((ColorChanges(nativeWarm, nativeCool) > 8 && other.Look == oldLook && other.Behavior == oldBehavior,
                "the temporary tints also reach native sprite art without replacing its look or behavior"));
            Finish();
            Start(new EventCommand("enemyanimation", "", 2, 0, 1, EventCues.NativeMotion, 0, 30), EventCommand.SetSwitch(842, true));
            results.Add((other.ActiveLook is NativeAnimationPlayback && other.Behavior == oldBehavior && !runner.Switch(842),
                "captured motion changes the native actor’s pictures through its existing behavior"));
            Finish();
            results.Add((other.Look == oldLook && runner.Switch(842), "a finite native replay restores the previous look and then advances the commands"));
            var captured = Game.Sprites[other.GameType].Pictures.Shown().First();
            Start(new EventCommand("enemyanimation", "", 2, 0, 1, EventCues.NativePose, captured.Graphics << 8 | captured.Direction, 12));
            Frames(8);
            results.Add((other.Look is NativeAnimationPlayback && runner.Busy, "a chosen native pose holds across engine frames for its configured time"));
            Finish();

            Start(new EventCommand("enemyanimation", "", 2, 0, 1, EventCues.NativeMotion, (int)Facing.Left + 1, 30));
            results.Add((other.Look is NativeAnimationPlayback && runner.Busy, "selected directional stepping plays in the engine"));
            Finish();
            var npc = runner.LookOf(3);
            Frames(2); var standingA = Capture("standing-clip-a");
            Frames(8); var standingB = Capture("standing-clip-b");
            int changed = standingA.Zip(standingB).Count(pair => pair.First == 0xffc6c6c6u && pair.Second == 0xff848484u || pair.First == 0xff848484u && pair.Second == 0xffc6c6c6u);
            results.Add((npc?.Data<EventActorType.State>()?.StandingAnimation == "custom:Wave" && changed >= 100 && npc.Look == null,
                $"the authored standing animation renders {changed} changing pixels without replacing the actor's look"));
            Start(new EventCommand("enemyanimation", "Wave", 3, 0, 1), EventCommand.SetSwitch(843, true));
            results.Add((npc?.Look is DatabaseLook.Playback && !runner.Switch(843), "a normal event character can play its own named animation"));
            Finish();
            results.Add((npc?.Look == null && runner.Switch(843), "the event character returns to its ordinary look when playback ends"));
            Start(new EventCommand("visualeffect", "Puff test", 0, EventCues.CustomEffect + effect, 1), EventCommand.SetSwitch(844, true));
            Frames(3);
            results.Add((runner.Busy && !runner.Switch(844) && runner.ActorCueColor(other) == null, "a standalone Database effect has timing independent of the actor’s look"));
            Finish();
            results.Add((runner.Switch(844), "waiting for a custom effect resumes the event when its frames finish"));
            var lamp=new ScriptEvent{Id=5,Map=placed.Map,X=18,Y=12,Pages=[MapPrefabs.Page("brazier"),new(){Sprite=-1,Trigger=EventTrigger.Call,Switch1=962}]};
            runner.SetSwitch(962,false);
            runner.Use(new EventBook{Events=[lamp]});Frames(14);
            var lights=Game.World.Lights.InView(Game.Link.X-320,Game.Link.Y-320,640,640,false);
            results.Add((runner.PageEffectCount==1&&runner.PageParticleCount==1&&lights.Any(l=>l.Radius==48&&l.Flicker>0),"active command-free page registers actual native light and particle system"));
            results.Add((ZeldaRtl.Env.ppu.extObjs.Any(o=>ReferenceEquals(o.Image,MapPrefabs.Image("brazier",0).Pixels)||ReferenceEquals(o.Image,MapPrefabs.Image("brazier",1).Pixels)),"real game queues the decorative prefab art with its effect"));
            runner.SetSwitch(962,true);Frames(2);
            results.Add((runner.PageEffectCount==0&&runner.PageParticleCount==0,"switching pages removes emitter without scripts"));
            runner.SetSwitch(962,false);Frames(2);
            results.Add((runner.PageEffectCount==1&&runner.PageParticleCount==1,"returning to active page recreates its effects"));
            runner.Use(new());results.Add((runner.PageEffectCount==0&&runner.PageParticleCount==0,"changing the active book cleans up persistent effects"));
        }
        finally
        {
            runner.Use(new()); ModHost.World.FlashesOff = oldFlashes;
            GameDatabase.Apply(assets); ZeldaRtl.RestoreState(snapshot);
        }
        return results;
    }
}
