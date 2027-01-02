using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using ActorEffect = Triforge.Api.Ancilla;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void ElementalItemsTest(MainWindow w, string folder, Action<string> log)
    {
        int checks = 0;
        void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Elemental items: " + message);
            log($"PASS Elemental items {++checks:00}: {message}");
        }
        static void Settle() => Pump(Task.Delay(60));
        static T FindControl<T>(Window win, string name) where T : Control =>
            win.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        static void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }

        var expected = "fire water ice earth stone lightning poison grass gold light darkness sand wind flowers mushroom smoke".Split(' ');
        Check(ItemEffectArt.All.Select(m => m.Id).SequenceEqual(expected.Append("magic")), "every requested element and the existing Magic entry have their own choice");
        foreach (var id in expected)
        {
            var art = ItemEffectArt.Find(id);
            var frames = Enumerable.Range(0, 4).Select(i => ItemEffectArt.Frame(art, CastPicture.Element, i)).ToArray();
            Check(Game.Elements.Find(id)?.Icon != null && frames.All(f => f.Any(c => c == art.Body))
                && frames.Skip(1).Any(f => !f.SequenceEqual(frames[0])), $"{art.Name} has a registered combat element, an icon and animated artwork");
        }
        Check(ItemEffectArt.All.Select(x => x.Mask).Distinct().Count() == ItemEffectArt.All.Length, "all silhouettes are distinct even without color");
        foreach (var kind in new[] { ItemCast.Projectile, ItemCast.Volley, ItemCast.Cone, ItemCast.Beam })
        {
            var effect = new ItemEffect { Shape = kind, Range = 56, Speed = 10, Spread = 70, Count = 5 };
            var motion = new ItemCastMotion(effect, 0, 0, 0.4);
            double swept = 0;
            for (int f = 0; f < 30 && !motion.Done; f++)
                motion.Step((x, y, xx, yy) => { swept = Math.Max(swept, Math.Sqrt(Math.Pow(xx - x, 2) + Math.Pow(yy - y, 2))); return xx > 24 ? CastContact.Wall : CastContact.Pass; }, null);
            Check(motion.Done && swept <= 4.001 && motion.Rays.All(r => r.Distance * r.Cos <= 24.001) &&
                (kind is ItemCast.Volley or ItemCast.Cone ? motion.Rays.Length >= 5 && motion.Rays[0].Sin != motion.Rays[^1].Sin : motion.Rays.Length == 1),
                $"{ItemEffect.ShapeName(kind)} covers its authored angles and stops at a wall without tunneling");
        }
        var ring=new ItemCastMotion(ItemEffect.Preset(6).ForPlay(),100,100,0);
        ring.Step((x,y,xx,yy)=>CastContact.Pass,null);
        Check(ring.Rays.Length==12&&ring.Rays.Any(r=>r.X<100)&&ring.Rays.Any(r=>r.Y<100)&&ring.Rays.Any(r=>r.Y>100),"radial halo fires around all sides of the caster");
        var stagger=new ItemCastMotion(ItemEffect.Preset(11).ForPlay(),0,0,0);
        stagger.Step(null,null);
        Check(stagger.Rays[0].Distance>0&&stagger.Rays.Skip(1).All(r=>r.Distance==0),"staggered barrage launches one shot before the rest");
        for(int i=0;i<15;i++)stagger.Step(null,null);
        Check(stagger.Rays.Count(r=>r.Distance>0)==4&&stagger.Rays[0].Y!=0,"wave volley bends and releases on the authored timing");
        var homing=new ItemCastMotion(ItemEffect.Preset(7).ForPlay(),0,0,0);
        for(int i=0;i<8;i++)homing.Step(null,null,(x,y)=>(30,100));
        Check(homing.Rays[0].Y>12&&homing.Rays[0].Heading>0,"seeking wisp steers toward an off-axis target");
        var returning=new ItemCastMotion(ItemEffect.Preset(9).ForPlay(),0,0,0);
        for(int i=0;i<16;i++)returning.Step(null,null);
        Check(returning.Rays[0].Returning&&returning.Rays[0].X>60,"returning crescent reverses after its authored distance");
        for(int i=0;i<50&&!returning.Done;i++)returning.Step(null,null,null,()=>(0,0));
        Check(returning.Done&&Math.Abs(returning.Rays[0].X)<7,"return path terminates at the caster");
        foreach(int index in new[]{8,10,11})
        {
            var m=new ItemCastMotion(ItemEffect.Preset(index).ForPlay(),0,0,0);double swept=0;
            for(int t=0;t<400&&!m.Done;t++)m.Step((x,y,xx,yy)=>{swept=Math.Max(swept,Math.Sqrt((xx-x)*(xx-x)+(yy-y)*(yy-y)));return xx>27?CastContact.Wall:CastContact.Pass;},null);
            Check(m.Done&&swept<=4.001&&m.Rays.All(r=>r.X<=27.001),$"{ItemEffect.PresetNames[index]} uses swept collision without tunneling");
        }
        var sanitized = new ItemEffect { Range = -1, Speed = 1000, Damage = 0, Shape = (ItemCast)91, Terrain = (ToolWork)(-1) }.ForPlay();
        Check(sanitized is { Range: 16, Speed: 12, Damage: 0, Shape: ItemCast.Projectile } && sanitized.Terrain == ItemEffect.AllowedTerrain, "invalid saved geometry is bounded and a utility item can deal zero damage");

        string[] names = ["Wind Grapple", "Stonebreaker", "Ice Barrier", "Spore Cloud", "Petal Fan"];
        int[] preset = [1, 3, 2, 4, 0];
        var ids = new List<int>();
        var authoredStrip = ItemEffectArt.Strip(new ItemEffect { Element = "flowers" });
        string stripFile = Path.Combine(folder, "petal-animation.png");
        Controls.Png.Write(stripFile, authoredStrip.Pixels, authoredStrip.Frames * 16, 16);
        int field = w.EmptyProject ? 1 : w.MakeField("Element practice", 0, 30, 30, 0x2c);
        var arena = Find(w.Maps, MapKind.Field, field);
        Pump(w.Open(arena)); Settle();
        // A real light rock doubles as a native hook anchor and a breakable beam target.
        w.TestBrush(0x20f); w.TestPaintAt(new(17, 14), PaintTool.Pencil); w.TestPaintAt(new(22, 17), PaintTool.Pencil); Settle();
        Pump(w.EnterMapEvents()); Settle();
        try
        {
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                w.TestDatabaseWindow = db =>
                {
                    db.Show(); Settle();
                    Click(FindControl<Button>(db, "NewInventoryItem"));
                    FindControl<TextBox>(db, "InventoryItemName").Text = names[index]; Settle();
                    var item = w.SpritesModel.More.OwnItems.Single(it => it.Name == names[index]);
                    ids.Add(item.Id);
                    Click(FindControl<Button>(db, "AddRecipeCast"));
                    if (index == 4) db.TestEffectSprite = stripFile;
                    db.TestEffectDesigner = win =>
                    {
                        win.Show(); Settle();
                        FindControl<ComboBox>(win, "EffectPreset").SelectedIndex = preset[index];
                        Click(FindControl<Button>(win, "ApplyEffectPreset"));
                        var current = ItemEffect.Preset(preset[index]);
                        Check(FindControl<ComboBox>(win, "EffectShape").SelectedIndex == (int)current.Shape
                            && FindControl<ComboBox>(win, "EffectElement").SelectedIndex == Array.FindIndex(ItemEffectArt.All, a => a.Id == current.Element),
                            $"loading the {names[index]} starting effect configures the visible form and element");
                        if (index == 0)
                        {
                            Check(FindControl<CheckBox>(win, "EffectReel").IsChecked == true && FindControl<NumericUpDown>(win, "EffectDamage").Value == 0,
                                "Wind Grapple starts as a utility hook that retrieves pickups");
                            Snap(win, Path.Combine(folder, "wind-hook-designer.png"));
                        }
                        if (index == 1)
                        {
                            Click(FindControl<Button>(win,"Technique_10"));
                            Check(FindControl<ComboBox>(win,"EffectFlight").SelectedIndex==(int)ItemFlight.Curve&&FindControl<ComboBox>(win,"EffectShape").SelectedIndex==(int)ItemCast.Ring,"technique card configures ringing spiral and its visible flight controls");
                            Snap(win,Path.Combine(folder,"spiral-bloom-designer.png"));
                            FindControl<ComboBox>(win,"EffectPreset").SelectedIndex=preset[index];Click(FindControl<Button>(win,"ApplyEffectPreset"));
                            Snap(win, Path.Combine(folder, "stone-beam-designer.png"));
                        }
                        if (index == 4)
                        {
                            FindControl<ComboBox>(win, "EffectElement").SelectedIndex = Array.FindIndex(ItemEffectArt.All, a => a.Id == "flowers");
                            FindControl<CheckBox>(win, "EffectParticles").IsChecked = false;
                            Click(FindControl<Button>(win, "ImportEffectSprite"));
                            FindControl<CheckBox>(win, "EffectFaceTravel").IsChecked = true;
                            FindControl<NumericUpDown>(win, "EffectFrameTicks").Value = 2;
                            FindControl<NumericUpDown>(win, "EffectTrailLength").Value = 6;
                            Check(FindControl<ComboBox>(win, "EffectPicture").SelectedIndex == (int)CastPicture.Custom,
                                "importing a horizontal PNG selects the authored animation");
                        }
                        Check(win.TestOk() == null, $"the {names[index]} design is accepted");
                    };
                    Click(FindControl<Button>(db, "DesignItemEffect"));
                    if (index == 0)
                    {
                        Pump(db.Undo()); Settle(); db.TestSelectOwnItem(ids[0]);
                        Check(w.SpritesModel.More.OwnItems.Single(it => it.Id == ids[0]).Effect?.Element == ItemEffect.Preset(0).Element, "Undo restores the cast as it was before applying the preset");
                        Pump(db.Redo()); Settle(); db.TestSelectOwnItem(ids[0]); Settle();
                        Check(w.SpritesModel.More.OwnItems.Single(it => it.Id == ids[0]).Effect?.Element == "wind", "Redo restores the wind hook");
                        db.TestEffectDesigner = win =>
                        {
                            win.Show(); Settle();
                            FindControl<ComboBox>(win, "EffectElement").SelectedIndex = Array.FindIndex(ItemEffectArt.All, a => a.Id == "smoke");
                            win.TestCancel();
                        };
                        Click(FindControl<Button>(db, "DesignItemEffect"));
                        Check(w.SpritesModel.More.OwnItems.Single(it => it.Id == ids[0]).Effect.Element == "wind", "canceling a later edit keeps the saved element");
                        FindControl<NumericUpDown>(db, "InventoryMagicCost").Value = 3; Settle();
                    }
                    Click(FindControl<Button>(db, "PlaceInventoryChest"));
                };
                Pump(w.EditDatabase("Items", 0)); Settle();
                w.TestClickKitMap(new PixelPoint(11 + i * 2, 11)); Settle();
                Check(w.BookModel.Events.Any(e => e.Name == "Chest · " + names[index] &&
                    e.Pages[0].Commands.Any(c => c.Op == "ownitem" && c.Arg(0) == ids[index])), $"a playable map chest awards {names[index]}");
            }
            int partsId = AuthorItemParts(w, folder, Check);
            w.World.Name = "Element practice";
            w.World.Map(field).Name = "Element practice";
            w.World.Start = new BookStart { Map = field, X = 15, Y = 14 };
            AuthorItemTrial(w, folder, ids[0], partsId, Check);
            AuthorAllyAndEffects(w, folder, ids[4], Check);
            w.SpritesModel.Start.Magic = 128;
            Pump(w.Put(new(MainWindow.PlaceKind.Sprite, (int)SpriteId.Octorok, "Octorok"), new PixelPoint(22, 20))); Settle();
            Check(w.Save(), "the elemental items and their map rewards save");
            var saved = GameDatabase.Read(w.DataPath).OwnItems;
            var assembled = saved.Single(i => i.Id == partsId);
            Check(assembled.Parts is { Stroke: ItemStroke.Thrust, StrokeReach: 36, Deflect: true, Hearts: 1, Magic: 5, GatherRadius: 34, WieldIcon: true } &&
                assembled.Parts.Terrain.HasFlag(ToolWork.Rocks) && assembled.Effect is { Picture: CastPicture.Custom, UseSpriteColors: true } &&
                assembled.Magic == 2 && File.Exists(Path.Combine(Path.GetDirectoryName(w.DataPath), "zelda3_database", assembled.Icon)),
                "the assembled item saves its game sprite, terrain and combat parts, cast art and one magic cost");
            Check(ids.All(id => saved.Single(it => it.Id == id) is { Does: "effect", Effect: not null }), "all five database definitions load from disk");
            var petal = saved.Single(it => it.Id == ids[4]).Effect;
            var abilities = saved.Single(it => it.Id == ids[4]).Parts;
            Check(abilities is { Summon: { Name: "Reedling", Ability: AllyAbility.Spark, Hearts: 6, Power: 5, Rest: 30 },
                Flair: { Element: "flowers", Release: ItemBurst.Petals, Impact: ItemBurst.Shards, Frames: 22, Radius: 21 } },
                "the saved item retains both independent abilities and their authored settings");
            Check(petal is { FaceTravel: true, AnimationFrames: 2, TrailLength: 6 }, "an imported shot retains its flight orientation, animation rate and trail density");
            Check(saved.Single(it => it.Id == ids[0]).Palette?.Colors.ContainsValue(0x7c1f) == true,
                "the Wind Grapple palette survives project save and reload");
            var restored = ItemEffectArt.Strip(petal);
            Check(petal.Picture == CastPicture.Custom && !petal.Particles && restored.Frames == 4 && restored.Pixels.SequenceEqual(authoredStrip.Pixels),
                "the project includes all four imported frames pixel for pixel");
            var map = WorldBook.Beside(w.DataPath).Map(field);
            Check(BookMap.GameTile(map.GetTiles()[14 * map.Width + 17]) == 0x20f, "the practice map contains a real hookable and breakable rock");
            var fresh = new MainWindow(new GameDataChoice("Element practice", "", w.DataPath)) { Width = 1400, Height = 860 };
            try
            {
                fresh.Show(); Pump(fresh.Ready);
                fresh.TestDatabaseWindow = db =>
                {
                    db.Show(); db.TestSelectOwnItem(ids[0]); Settle();
                    Check((string)FindControl<Button>(db, "DesignItemEffect").Content == "Expand cast editor…" &&
                        FindControl<NumericUpDown>(db, "InventoryMagicCost").Value == 3, "a fresh editor exposes the saved wind hook and magic cost directly on the item");
                    db.TestEffectDesigner = win =>
                    {
                        win.Show(); Settle();
                        FindControl<ComboBox>(win, "EffectPreset").SelectedIndex = ItemEffect.PresetNames.Length;
                        Click(FindControl<Button>(win, "ApplyEffectPreset"));
                        Check(FindControl<ComboBox>(win, "EffectShape").SelectedIndex == (int)ItemCast.Beam, "copying another item loads its complete form into a separate draft");
                        win.TestCancel();
                    };
                    Click(FindControl<Button>(db, "DesignItemEffect"));
                    db.TestSelectOwnItem(partsId); Settle();
                    Click(FindControl<Button>(db, "RecipeTool"));
                    bool gather = FindControl<NumericUpDown>(db, "PartGatherRadius").Value == 34;
                    Click(FindControl<Button>(db, "RecipeTerrain"));
                    Check(gather && FindControl<CheckBox>(db, "PartGroundRocks").IsChecked == true && File.Exists(fresh.SpritesModel.More.OwnItems.Single(it => it.Id == partsId).Icon),
                        "reopening the item restores editable parts and its explicitly selected inventory sprite");
                    db.Close();
                };
                Pump(fresh.EditDatabase("Items", 0)); Settle();
            }
            finally { fresh.Close(); }
            var play = GameEngine.Run(() => PlayElementalItems(w.DataPath, field, ids, partsId, folder, !w.EmptyProject)); Pump(play);
            foreach (var (ok, message) in play.Result) log($"ENGINE {(ok ? "ok" : "failed")} {message}");
            foreach (var (ok, message) in play.Result) Check(ok, message);
        }
        finally { w.TestDatabaseWindow = null; }
        log($"Elemental items: {checks} passed");
    }

    private static List<(bool Ok, string Message)> PlayElementalItems(string assets, int field, List<int> ids, int partsId, string folder, bool nativeMaps)
    {
        var snapshot = ZeldaRtl.CaptureState();
        var runner = MapEventRunner.Instance;
        var results = new List<(bool, string)>();
        Buttons previous = Buttons.None;
        void Frame(Buttons buttons = Buttons.None)
        {
            GraphicsRegistry.Instance.BeginFrame();
            LinkMoves.BeforeFrame();
            ZeldaRtl.RunFrame((int)runner.Filter(buttons, previous)); previous = buttons;
            ModItemRegistry.Instance.AfterFrame();
            WeaponRunner.AfterFrame(); ToolRunner.AfterFrame(); ItemEffectRunner.AfterFrame();
            CompanionRunner.AfterFrame();
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame(); GraphicsRegistry.Instance.SortForDrawing();
        }
        void Frames(int n) { for (int i = 0; i < n; i++) Frame(); }
        void Capture(string name)
        {
            int side = ZeldaRtl.Env.ppu.extraLeftRight, width = 256 + side * 2;
            var bgra = new byte[width * 240 * 4];
            ZeldaRtl.DrawPpuFrame(bgra, width * 4, Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var px = new uint[256 * 224];
            for (int y = 0; y < 224; y++) for (int x = 0; x < 256; x++)
            {
                int i = ((y * width) + x + side) * 4;
                px[y * 256 + x] = 0xff000000u | bgra[i + 2] | (uint)bgra[i + 1] << 8 | (uint)bgra[i] << 16;
            }
            Controls.Png.Write(Path.Combine(folder, name + ".png"), px, 256, 224);
        }
        void Equip(int id)
        {
            ProjectItems.Give(id, true);
            var item = Game.Items.Mods.Types.Values.OfType<ProjectItems.Item>().Single(it => it.Number == id);
            Game.Items.Mods.Equip(item); Frame();
        }
        try
        {
            runner.Use(new()); sram_progress_indicator = 2; link_player_handler_state = 0; ItemEffectRunner.Clear();
            WorldBook.Apply(assets); GameDatabase.Apply(assets);
            var world = WorldBook.WorldOf(field);
            Game.World.ModWorlds.Warp(world, world.AddExit(0, 12, 14), Facing.Right);
            for (int i = 0; i < 600 && !(main_module_index == 9 && submodule_index == 0 && i > 55); i++) Frame();
            link_player_handler_state = 0;
            for (int i = 0; i < 300 && main_module_index == 0x0e; i++) Frame(i % 12 == 0 ? Buttons.A : Buttons.None);
            foreach (var s in Game.Actors.Sprites.ToArray()) s.Remove();
            Frames(3); Game.Link.MaxHealth = Game.Link.Health = 160;
            int ox = Game.Link.X & ~511, oy = Game.Link.Y & ~511;
            void Stand(int tx, int ty)
            {
                Game.Link.X = ox + tx * 16; Game.Link.Y = oy + ty * 16 - 4;
                link_direction_facing = 6;
            }
            CheckPracticeInventory(ids[0], partsId, Frame, Frames, Capture, results);
            Stand(12, 14); Frames(2); Equip(ids[0]);
            Game.Link.Magic = 64;
            int start = Game.Link.X, magic = Game.Link.Magic;
            if (!Game.Link.CanAct) throw new InvalidOperationException($"Practice start cannot cast, module {main_module_index:X2}/{submodule_index:X2}, player {link_player_handler_state:X2}, map {MapEventRunner.MapNow()}");
            Frame(Buttons.Y);
            bool launched = false, caught = false, coloredNativeHook = false;
            for (int f = 0; f < 90; f++)
            {
                Frame();
                launched |= Game.Actors.OfType<ActorEffect>().Any(a => a.Id == AncillaId.Hookshot && a.Exists);
                coloredNativeHook |= Game.Actors.OfType<ActorEffect>().Any(a => a.Id == AncillaId.Hookshot && a.Exists && a.Look is Recolor);
                caught |= related_to_hookshot != 0;
                if (f == 10) Capture("wind-hook-in-game");
                if (f == 26) Capture("wind-hook-pull-in-game");
            }
            results.Add((launched && Game.Link.Magic == magic - 3, $"Y launches the native hook and charges the configured magic once (hook {launched}, magic {Game.Link.Magic})"));
            results.Add((coloredNativeHook, "the palette is applied to the native hook and chain on the active game actor"));
            results.Add((caught && Game.Link.X >= start + 32, $"the Wind hook latches onto the map rock and actually pulls Link (latched {caught}, travel {Game.Link.X - start} px)"));
            Stand(12, 17); Frame(); start = Game.Link.X;
            Frame(Buttons.Y); Frames(95);
            results.Add((Math.Abs(Game.Link.X - start) <= 2 && ItemEffectRunner.Count == 0, "shooting through empty space retracts the hook and leaves Link in place"));
            Stand(12, 16); Frame();
            var rupee = Game.Sprites[SpriteId.GreenRupee].Spawn(Game.Link.X + 58, Game.Link.Y);
            Frames(3);
            if (rupee == null) throw new InvalidOperationException("The loose pickup could not spawn.");
            rupee.X = Game.Link.X + 58; rupee.Y = Game.Link.Y; rupee.Floor = Game.Link.Floor;
            sprite_delay_aux4[rupee.Slot] = 0; Game.Link.Rupees = 0;
            Frame(Buttons.Y); Frames(85);
            results.Add((Game.Link.Rupees == 1 && !rupee.Exists, $"Wind Grapple retrieves the loose green rupee from 58 px away (rupees {Game.Link.Rupees})"));
            var wind = Game.Items.Mods.Types.Values.OfType<ProjectItems.Item>().Single(it => it.Number == ids[0]);
            var marker = new ProjectItems.Item { Label = "Anchor marker", Does = "effect", Effect = wind.Effect.Copy() };
            marker.Effect.CreateBlock = true;
            Stand(12, 14); Frame(); int origin = Game.Link.X;
            marker.Use(new ItemUse { X = origin, Y = Game.Link.Y, Facing = Facing.Right }); Frames(100);
            var markerBlock = Game.Actors.OfType<ActorEffect>().FirstOrDefault(a => a.Id == AncillaId.SomariaBlock);
            results.Add((markerBlock?.Exists == true && Math.Abs(markerBlock.X - origin) <= 3 && Game.Link.X > origin + 30,
                "combining the hook and block leaves its block at the vacated starting position after the pull"));
            markerBlock?.Remove(); Frames(3);
            Equip(ids[1]); Stand(12, 14); Frame();
            int rx = ox + 17 * 16 + 8, ry = oy + 14 * 16 + 8;
            bool wasRock = Game.World.BreakableAt(rx, ry) == Terrain.Rock;
            Frame(Buttons.Y); Frames(2); Capture("stone-beam-in-game"); Frames(35);
            results.Add((wasRock && Game.World.BreakableAt(rx, ry) == null, $"Stonebreaker breaks the actual hook rock on the map (present before cast {wasRock})"));

            Stand(12, 16); Frame(); var enemy = Game.Sprites[(SpriteId)EnemyId.Octorok].Spawn(Game.Link.X + 43, Game.Link.Y);
            Frames(3);
            if (enemy == null) throw new InvalidOperationException("The target enemy could not spawn.");
            enemy.X = Game.Link.X + 43; enemy.Y = Game.Link.Y; enemy.Floor = Game.Link.Floor; enemy.Health = 32;
            Frame(Buttons.Y); bool hit = sprite_give_damage[enemy.Slot] == 6; Frames(35);
            results.Add((hit || enemy.Health == 26, $"the saved beam delivers six points to a native enemy (health {enemy.Health})"));
            var resistant = new Trait(null, "itemtest-stone-immunity").Against(Game.Elements.Stone, 0);
            enemy.Traits.Add(resistant); enemy.X = Game.Link.X + 40; enemy.Y = Game.Link.Y; enemy.Health = 32;
            sprite_hit_timer[enemy.Slot] = 0; Frame(Buttons.Y); Frames(30);
            results.Add((enemy.Health == 32, "a native enemy with a Stone immunity takes no Stonebreaker damage"));
            enemy.Traits.Remove(resistant); enemy.Remove(); Frames(4);
            Equip(ids[2]); Stand(12, 16); Frame(); int itemX = Game.Link.X;
            Frame(Buttons.Y); Frames(32);
            var block = Game.Actors.OfType<ActorEffect>().FirstOrDefault(a => a.Id == AncillaId.SomariaBlock && a.Exists);
            results.Add((block != null && Math.Abs(block.X - itemX - 64) <= 4, $"Ice Barrier creates a native solid block at the end of its 64 px flight (delta {block?.X - itemX})"));
            Capture("ice-block-in-game");
            Frame(Buttons.Y); Frames(36);
            results.Add((block?.Exists == true && Game.Actors.OfType<ActorEffect>().Count(a => a.Exists && a.Id == AncillaId.SomariaBlock) == 1,
                "casting Ice Barrier again leaves the existing physical block intact"));
            block?.Remove(); Frames(8);
            Equip(ids[3]); Stand(12, 16); Frame();
            var sporeTarget = Game.Sprites[(SpriteId)EnemyId.Octorok].Spawn(Game.Link.X + 24, Game.Link.Y + 9);
            Frames(3); sporeTarget.Health = 40;
            int targetX = Game.Link.X + 30, targetY = Game.Link.Y + 3;
            sporeTarget.X = targetX; sporeTarget.Y = targetY;
            Frame(Buttons.Y);
            // Keep a target inside this cone for several frames to verify that intersecting rays cannot stack its poison.
            for (int f = 0; f < 28; f++)
            {
                sporeTarget.X = targetX; sporeTarget.Y = targetY; Frame();
                if (f == 18) Capture("spore-cone-in-game");
            }
            var poison = sporeTarget.Statuses[Game.Statuses.Poisoned];
            results.Add((poison is { Length: 240, Stacks: 1 },
                $"the spore cone applies its saved four-second poison once across overlapping rays (status {poison}, HP {sporeTarget.Health})"));
            results.Add((ItemEffectRunner.Count == 1, "the authored spore cone runs on its equipped inventory slot")); Frames(90);
            Equip(ids[4]); Frame(Buttons.Y); Frames(10);
            results.Add((ItemEffectRunner.Count == 1, "the imported petal spread plays from its inventory item")); Capture("petal-spread-in-game");
            Game.Link.Floor = Game.Link.Floor == 0 ? 1 : 0;
            ItemEffectRunner.AfterFrame();
            results.Add((ItemEffectRunner.Count == 0, "leaving the cast's floor clears its remaining visuals and hits"));
            Game.Link.Floor = Game.Link.Floor == 0 ? 1 : 0;
            TestItemPartsInGame(partsId, ids[0], results, Stand, Equip, Frame, Frames, Capture, ox, oy);
            CheckAlliedItem(ids[4], results, Stand, Equip, Frame, Frames, Capture);
            if (nativeMaps)
            {
                Game.World.ModWorlds.Warp(null, 0x2c, 13, 24);
                for (int i = 0; i < 600 && !(main_module_index == 9 && submodule_index == 0 && i > 55); i++) Frame();
                link_player_handler_state = 0; Frames(25); Equip(ids[4]);
                Frame(Buttons.Y); Frames(2);
                results.Add((MapEventRunner.MapNow() == "area:2C" && ItemEffectRunner.Count != 0,
                    "the same saved item also casts directly on an original game area"));
                ItemEffectRunner.Clear(); Game.World.ModWorlds.Warp(world, world.AddExit(0, 12, 14), Facing.Right);   // (back on the field of the trials)
                for (int i = 0; i < 600 && !(main_module_index == 9 && submodule_index == 0 && i > 55); i++) Frame();
                link_player_handler_state = 0; Frames(25);
            }
            ItemEffectRunner.Clear();
            var testItem=Game.Items.Mods.Types.Values.OfType<ProjectItems.Item>().Single(it=>it.Number==ids[4]);
            var oldEffect=testItem.Effect;var oldArt=testItem.CastArt;var oldParts=testItem.Parts;
            try
            {
                testItem.Effect=ItemEffect.Preset(6).ForPlay();testItem.CastArt=null;testItem.Parts=null;
                if(!nativeMaps)Stand(15,14);   // (on the game's area he stands in the picture already; the test map's place is far outside it)
                Frames(130);Equip(ids[4]);Game.Link.Magic=128;
                Frame(Buttons.Y);Frames(4);
                results.Add((ItemEffectRunner.Count==1&&ZeldaRtl.Env.ppu.extObjs.Count(o=>ReferenceEquals(o.Image,testItem.CastArt?.Pixels))>=6,"equipped radial item draws multiple real projectiles from its actual Y-button cast"));
                Capture("star-halo-ingame");Frames(160);
                results.Add((ItemEffectRunner.Count==0,"radial cast and impacts expire without leaking runtime effects"));
                foreach(var foe in Game.Actors.Sprites.ToArray())foe.Remove();
                link_player_handler_state=0;Game.Link.Health=Game.Link.MaxHealth;
                testItem.Parts=new ItemParts{Stroke=ItemStroke.Thrust,FollowUp=ItemStroke.Slash,Finisher=ItemStroke.Spin,ComboPace=75};
                if(!nativeMaps)Stand(15,14);
                Frame();Frame(Buttons.Y);Frames(2);
                var first=WeaponRunner.Swing;
                results.Add((first?.Weapon.Strokes.Count==3&&first.Stroke.Name=="thrust","runtime equips the three authored melee combo stages"));
                bool second=false,third=false;
                for(int i=0;i<100&&WeaponRunner.Swing!=null;i++)
                {Frame();second|=WeaponRunner.Swing?.Stroke.Name=="slash";third|=WeaponRunner.Swing?.Stroke.Name=="spin";}
                results.Add((second&&third&&WeaponRunner.Swing==null,"one equipped item use chains the actual second strike and finisher, then stops"));
                ItemEffectRunner.Clear();
            }
            finally{ItemEffectRunner.Clear();testItem.Effect=oldEffect;testItem.CastArt=oldArt;testItem.Parts=oldParts;}
            CheckArrowPalette(results, Frame);
        }
        finally { ItemEffectRunner.Clear(); foreach (int id in ids.Append(partsId)) ProjectItems.Give(id, false); runner.Use(new()); ZeldaRtl.RestoreState(snapshot); }
        return results;
    }
}
