using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void InventoryDungeonTest(MainWindow w, string folder, Action<string> log)
    {
        int checks = 0;
        void Check(bool ok, string title)
        {
            if (!ok) throw new InvalidOperationException("Inventory and dungeon: " + title);
            log($"PASS Inventory and dungeon {++checks:00}: {title}");
        }
        void Settle() => Pump(Task.Delay(100));
        T Named<T>(Window window, string name) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        var field = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
        Pump(w.Open(field));
        Pump(w.EnterMapEvents()); Settle();
        int itemId = 0;
        try
        {
            TrapPlacementTest(w, folder, Check);
            w.TestDatabaseWindow = db =>
            {
                db.Show(); Settle();
                Click(Named<Button>(db, "NewInventoryItem"));
                Named<TextBox>(db, "InventoryItemName").Text = "Moon Charm";
                Settle();
                var model = w.SpritesModel.More.OwnItems.Single(i => i.Name == "Moon Charm");
                itemId = model.Id;
                Check(Named<Button>(db, "AddRecipeCommands").IsEnabled && model.Does == "" && model.Parts == null, "the new item is an optional-use inventory definition");
                Check(db.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Moon Charm  ●") && Named<TextBox>(db, "InventoryItemName").Text == "Moon Charm",
                    "typing the name refreshes the item preview and selected list row");
                InventoryAuthoringTest(w, db, itemId, folder, Check);
                Snap(db, Path.Combine(folder, "inventory-item.png"));
                Click(Named<Button>(db, "PlaceInventoryChest"));
            };
            Pump(w.EditDatabase("Items", 0)); Settle();
            Check(w.EventPlacementActive && itemId > 0 && w.ChosenEventTitle != "Chest · Moon Charm", "Place in a chest arms one placement on the current map");
            var tile = Enumerable.Range(15, 8).Select(x => new PixelPoint(x, 14)).First(t => !w.OpenEvents.Any(e => e.X == t.X && e.Y == t.Y));
            w.TestClickKitMap(tile); Settle();
            var chest = w.BookModel.Events.Single(e => e.X == tile.X && e.Y == tile.Y && e.Name == "Chest · Moon Charm");
            Check(!w.EventPlacementActive && chest.Pages[0].Commands.Any(c => c.Op == "ownitem" && c.Arg(0) == itemId && c.Arg(1) == 1)
                && chest.Pages[1].SelfSwitch == "A", "a map click places an editable one-time chest with the selected inventory reward");
            Pump(w.UndoStep(true)); Settle();
            Check(!w.BookModel.Events.Any(e => e.Id == chest.Id) && w.SpritesModel.More.OwnItems.Any(i => i.Id == itemId), "chest placement has its own undo step");
            Pump(w.UndoStep(false)); Settle();
            Check(w.BookModel.Events.Any(e => e.Id == chest.Id), "redo restores the placed chest");

            int room = w.TestMakePlace("Kit test room", 0, w.TestLooks(0).First().Room);
            Settle();
            var node = Find(w.Maps, MapKind.Room, room);
            Pump(w.Open(node)); Pump(w.EnterMapEvents()); Settle();
            Named<ToggleButton>(w, "MapTrapCatalog").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Check(Named<Button>(w, "DungeonKitDungeonTrap3").IsEnabled, "the room Traps tab also offers its rolling-ball and cannon mechanisms");
            Named<ToggleButton>(w, "MapEventBrowse").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Check(Named<Button>(w, "DungeonKitRewardChest").IsEnabled && Named<Button>(w, "DungeonKitDungeonTrap3").IsEnabled,
                "the room palette exposes a treasure chest and real dungeon traps");
            Snap(w, Path.Combine(folder, "dungeon-kit.png"));
            var trapTile = new PixelPoint(11, 10);
            var drop = w.TestDropPlacement(new(MainWindow.PlaceKind.DungeonTrap, (int)TrapKind.RollingBalls, "Rolling balls"), trapTile);
            Settle();
            Check(drop == (DragDropEffects.Copy, DragDropEffects.Copy)
                && w.RoomEventsModel.Sprites(room).Any(s => s.IsOverlord && s.Type == (int)TrapKind.RollingBalls && s.X == trapTile.X && s.Y == trapTile.Y),
                "dropping a trap on the map creates the native room trap at that tile");
            var occupied = w.TestDropPlacement(new(MainWindow.PlaceKind.DungeonTrap, (int)TrapKind.RoomCannons, "Room cannons"), trapTile);
            Check(occupied == (DragDropEffects.None, DragDropEffects.None) && w.RoomEventsModel.Sprites(room).Count(s => s.IsOverlord) == 1,
                "the drag target refuses a tile that already contains an event");
            Pump(w.UndoStep(true)); Settle();
            Check(!w.RoomEventsModel.Sprites(room).Any(s => s.IsOverlord), "drag placement can be undone like the existing room objects");
            Pump(w.UndoStep(false)); Settle();
            var before = w.RoomModel.Get(room);
            Check(Named<Button>(w, "DungeonKitBlock").IsEnabled && Named<Button>(w, "DungeonKitTorch").IsEnabled,
                "a project room can add obstacles even when the game's shared tables are full");
            var block = w.TestDropPlacement(new(MainWindow.PlaceKind.Block, 0, "Push block"), new PixelPoint(13, 12));
            for (int i = 0; i < 15 && w.RoomModel.Get(room).Blocks.Count == before.Blocks.Count; i++) Settle();
            Check(block.Drop == DragDropEffects.Copy && w.RoomModel.Get(room).Blocks.Count == before.Blocks.Count + 1,
                "dropping a push block uses the existing physical room object");
            Settle();
            Click(Named<Button>(w, "DungeonKitTorch"));
            w.TestClickKitMap(new PixelPoint(17, 12));
            for (int i = 0; i < 15 && w.RoomModel.Get(room).Torches.Count == before.Torches.Count; i++) Settle();
            Check(w.RoomModel.Get(room).Torches.Count == before.Torches.Count + 1, "click placement adds a lightable torch");
            Settle();
            w.TestChestRewardWindow = win =>
            {
                win.Show(); Settle();
                Check(Named<ComboBox>(win, "ChestInventoryReward").SelectedIndex >= 0, "the chest picker offers inventory item definitions by name");
                Snap(win, Path.Combine(folder, "chest-reward.png"));
                Check(win.TestOk() == null, "a chest can be accepted with its selected reward");
            };
            Click(Named<Button>(w, "DungeonKitRewardChest"));
            w.TestClickKitMap(new PixelPoint(15, 16)); Settle();
            var chestRoom = w.BookModel.Events.Single(e => e.Map == EventBook.MapKey(true, room) && e.Name == "Chest · Moon Charm");
            Check(chestRoom.Pages[0].Commands.Any(c => c.Op == "ownitem" && c.Arg(0) == itemId),
                "the room palette can place the same reusable item in another chest");
            Snap(w, Path.Combine(folder, "dungeon-kit-placed.png"));
            w.TestChestRewardWindow = null;

            w.TestDatabaseWindow = db =>
            {
                db.Show(); db.TestSelectOwnItem(itemId); Settle();
                Check(!Named<Button>(db, "RemoveInventoryItem").IsEnabled, "reward items referenced by chests cannot be removed accidentally");
                db.Close();
            };
            Pump(w.EditDatabase("Items", 0)); Settle();
            int boulderField = w.EmptyProject ? field.Id : w.MakeField("Boulder graphics test", 0, 30, 30, 0x2c);
            Pump(w.Open(Find(w.Maps, MapKind.Field, boulderField)));
            var boulderTile = new PixelPoint(15, 10);
            Pump(w.Put(new(MainWindow.PlaceKind.Sprite, (int)SpriteId.Boulder, "Boulder"), boulderTile));
            int boulderId = w.BookModel.Events.Single(e => e.Map == EventBook.FieldKey(boulderField) && e.X == boulderTile.X
                && e.Y == boulderTile.Y && e.Pages[0].Sprite == (int)SpriteId.Boulder).Id;

            Check(w.Save(), "the room kit, boulder and inventory item save together");
            var savedDb = GameDatabase.Read(w.DataPath);
            var savedChest = EventBook.Beside(w.DataPath).Events.Single(e => e.Id == chest.Id);
            var savedItem = savedDb.OwnItems.Single(i => i.Id == itemId);
            var savedUse = EventBook.Beside(w.DataPath).Common.Single(e => e.Id == savedItem.Common);
            Check(savedItem.Name == "Moon Charm" && savedChest.Pages.Count == 2 && savedItem.Does == "common" && savedItem.Magic == 6
                && savedUse.Commands.Count == 1 && savedUse.Commands[0].Op == "hearts",
                "the item, its use commands and the chest reference survive writing the project");
            var savedIcon = Path.Combine(Path.GetDirectoryName(w.DataPath), GameDatabase.PicturesFolder, savedItem.Icon);
            Check(Controls.Png.Read(savedIcon).Px[0] == 0xff39b7ed, "the edited 16 × 16 icon is saved with the project");
            var savedRoom = RoomBook.Beside(w.DataPath).Room(room);
            byte[] sprites = Convert.FromHexString(savedRoom.Sprites);
            bool savedTrap = Enumerable.Range(0, (sprites.Length - 2) / 3).Any(i =>
                sprites[1 + i * 3] == trapTile.Y && sprites[2 + i * 3] == (0xe0 | trapTile.X) && sprites[3 + i * 3] == (int)TrapKind.RollingBalls);
            Check(savedRoom.Blocks.Count == before.Blocks.Count + 1 && savedRoom.Torches.Count == before.Torches.Count + 1
                && savedTrap, "the new room stores its push block, torch and trap in its own data");
            var reopened = new MainWindow(new GameDataChoice("Reopen inventory authoring", "", w.DataPath)) { Width = 1400, Height = 860 };
            try
            {
                reopened.Show(); Pump(reopened.Ready);
                reopened.TestDatabaseWindow = db =>
                {
                    db.Show(); Settle();
                    Check(Named<TextBox>(db, "InventoryItemName").Text == "Moon Charm"
                        && (string)Named<Button>(db, "EditInventoryBehavior").Content == "Edit commands…"
                        && Named<NumericUpDown>(db, "InventoryMagicCost").Value == 6,
                        "a fresh editor opens the saved inventory item, editable commands and magic cost");
                    db.Close();
                };
                Pump(reopened.EditDatabase("Items", 0)); Settle();
            }
            finally { reopened.Close(); }
            var runtime = GameEngine.Run(() => PlayInventoryChest(w.DataPath, savedChest, itemId, savedUse));
            Pump(runtime);
            foreach (var (ok, title) in runtime.Result) Check(ok, title);

            var boulder = EventBook.Beside(w.DataPath).Events.Single(e => e.Id == boulderId);
            Check(boulder.Pages[0].Sprite == (int)SpriteId.Boulder && boulder.Pages[0].GameBehavior,
                "the trap palette writes a native Boulder event on the custom field");
            var rock = GameEngine.Run(() => PlayBoulder(w.DataPath, boulderField, boulder, folder));
            Pump(rock);
            foreach (var (ok, title) in rock.Result) Check(ok, title);
        }
        finally
        {
            w.TestDatabaseWindow = null; w.TestChestRewardWindow = null;
            w.TestInventoryCommandsWindow = null; w.TestFindWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null;
        }
        log($"Inventory and dungeon: {checks} passed");
    }


    private static void TrapPlacementTest(MainWindow w, string folder, Action<bool, string> check)
    {
        const int antiFairy = (int)SpriteId.AntiFairy;
        bool blank = w.EmptyProject;
        w.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Name == "MapTrapCatalog").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(Task.Delay(200));
        check(w.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "MapTrap_15" && b.IsEffectivelyVisible),
            "Events has a visible Traps tab with an Anti Fairy card");
        var tiles = Enumerable.Range(15, 10).Select(x => new PixelPoint(x, 13))
            .Where(t => !w.OpenEvents.Any(e => e.X == t.X && e.Y == t.Y)).Take(2).ToArray();
        bool AtTrap(PixelPoint tile) => w.OpenEvents.Where(e => e.X == tile.X && e.Y == tile.Y).Any(e => blank
            ? w.BookModel.Events.Any(s => s.X == tile.X && s.Y == tile.Y && s.Pages[0].Sprite == antiFairy && s.Pages[0].GameBehavior)
            : e.Source is OverworldSprite { Type: antiFairy });
        var brush = new MainWindow.PlaceBrush(MainWindow.PlaceKind.Sprite, antiFairy, "Anti Fairy");
        var drop = w.TestDropPlacement(brush, tiles[0]);
        Pump(Task.Delay(125));
        check(drop == (DragDropEffects.Copy, DragDropEffects.Copy) && AtTrap(tiles[0]), "dropping a trap card adds the correct native sprite at the chosen map tile");
        check(w.TestDropPlacement(brush, tiles[0]) == (DragDropEffects.None, DragDropEffects.None), "a trap drop cannot overlap an existing map event");
        Pump(w.UndoStep(true));
        check(!AtTrap(tiles[0]), "a trap card drop can be undone");
        Pump(w.UndoStep(false));
        check(AtTrap(tiles[0]), "redo restores the dropped trap");
        Snap(w, Path.Combine(folder, "trap-palette.png"));
        w.TestDatabaseWindow = db =>
        {
            db.Show();
            Pump(db.ChooseSprite(w.SpritesModel.All.Single(s => s.Id == antiFairy)));
            var place = db.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PlaceTrapOnMap");
            check(place.IsEnabled && place.IsEffectivelyVisible, "a selected trap in Database has a visible Place on map shortcut");
            place.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        Pump(w.EditDatabase("Traps", 0));
        check(w.EventPlacementActive, "the Database shortcut returns to the map with the selected trap armed");
        w.TestClickKitMap(tiles[1]); Pump(Task.Delay(125));
        check(AtTrap(tiles[1]), "one map click places the exact trap chosen from Database");
        Pump(w.EnterMapEvents());
    }

    private static void InventoryAuthoringTest(MainWindow w, DatabaseWindow db, int itemId, string folder, Action<bool, string> check)
    {
        GameSprites.OwnItem Item() => w.SpritesModel.More.OwnItems.Single(i => i.Id == itemId);
        Button Button(string name) => db.GetVisualDescendants().OfType<Button>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        void Tap(Button button) { button.RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent)); Pump(Task.Delay(100)); }

        w.TestFindWindow = picker =>
        {
            picker.Show(); Pump(Task.Delay(50));
            picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "ChoiceSearch").Text = "Anti Fairy";
            Pump(Task.Delay(100));
            var list = picker.GetVisualDescendants().OfType<ListBox>().Single();
            var sprite = list.Items.OfType<ListBoxItem>().First(row => row.Tag is (int)SpriteId.AntiFairy);
            list.SelectedItem = sprite;
            var image = ((StackPanel)sprite.Content).Children.OfType<Border>().Select(b => b.Child).OfType<Image>().Single();
            for (int i = 0; image.Source == null && i < 15; i++) Pump(Task.Delay(100));
            check(image.Source != null, "the sprite picker shows a native actor picture in search results");
            Snap(picker, Path.Combine(folder, "inventory-sprite-picker.png"));
            check(picker.TestOk() == null, "the sprite picker accepts the selected actor art");
        };
        Tap(Button("ItemAppearance"));
        Tap(Button("ChooseInventorySprite"));
        w.TestFindWindow = null;
        var spritePath = Item().Icon;
        var (pixels, width, height) = Controls.Png.Read(spritePath);
        check(width == 16 && height == 16 && pixels.Any(c => c >> 24 != 0) && pixels.Any(c => c >> 24 == 0), "choosing a sprite makes a 16 × 16 icon with transparency");

        Tap(Button("DrawInventoryIcon"));
        var studio = db.StudioShown;
        studio.TestColour(0xff39b7ed);
        studio.Canvas.TestPress(new PixelPoint(0, 0)); studio.Canvas.TestRelease();
        Pump(studio.TestFinish(false));
        check(Item().Icon == spritePath, "cancelling Pixel Studio preserves the chosen sprite");

        Tap(Button("DrawInventoryIcon"));
        studio = db.StudioShown;
        studio.TestColour(0xff39b7ed);
        studio.Canvas.TestPress(new PixelPoint(0, 0)); studio.Canvas.TestRelease();
        Pump(studio.TestFinish(true));
        Pump(Task.Delay(100));
        check(Item().Icon != spritePath && Controls.Png.Read(Item().Icon).Px[0] == 0xff39b7ed, "Pixel Studio applies a real change to the inventory sprite");

        string editedPath = Item().Icon;
        var importPath = Path.Combine(folder, "inventory-import.png");
        Controls.Png.Write(importPath, Enumerable.Repeat(0xff5b68acu, 32 * 16).ToArray(), 32, 16);
        db.TestOwnIcon = importPath;
        Tap(Button("ImportInventoryIcon"));
        db.TestOwnIcon = null;
        var imported = Controls.Png.Read(Item().Icon);
        check(imported.W == 16 && imported.H == 16 && imported.Px[0] == 0 && imported.Px[8 * 16 + 8] == 0xff5b68ac,
            "Import PNG fits a larger image without cropping and preserves transparent padding");
        Pump(db.Undo());
        check(Item().Icon == editedPath, "undo restores the sprite artwork after a PNG import");

        int commonBefore = w.BookModel.Common.Count;
        w.TestPickCommand = () => "hearts";
        w.TestCommandWindow = command => check(command.TestOk() == null, "the standard Change health settings accept one heart");
        w.TestInventoryCommandsWindow = behavior =>
        {
            behavior.Show(); Pump(Task.Delay(75));
            Tap(behavior.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AddEventCommand"));
            check(w.BookModel.Common.Count == commonBefore, "use commands are a draft until accepted");
            Snap(behavior, Path.Combine(folder, "inventory-use-commands.png"));
            check(behavior.TestOk() == null, "the item use command list can be accepted directly");
        };
        Tap(Button("AddRecipePart")); Tap(Button("AddRecipeCommands"));
        Tap(Button("EditInventoryBehavior"));
        int id = Item().Common;
        check(Item().Does == "common" && w.BookModel.Common.Count == commonBefore + 1
            && w.BookModel.Common.Single(c => c.Id == id).Commands.Single().Op == "hearts", "writing item commands creates a callable event and assigns it in one step");

        Pump(db.Undo());
        check(Item().Does == "common" && Item().Common != id && w.BookModel.Common.Count == commonBefore, "Database Undo removes both the use event and its assignment");
        Pump(db.Redo());
        check(Item().Common == id && w.BookModel.Common.Count == commonBefore + 1, "Database Redo restores the item and its event together");

        w.TestPickCommand = () => "wait";
        w.TestCommandWindow = command => command.TestOk();
        w.TestInventoryCommandsWindow = behavior =>
        {
            behavior.Show(); Pump(Task.Delay(75));
            Tap(behavior.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AddEventCommand"));
            behavior.Close();
        };
        Tap(Button("EditInventoryBehavior"));
        check(w.BookModel.Common.Single(c => c.Id == id).Commands.Count == 1, "cancelling a later command edit preserves the saved use behavior");
        w.TestInventoryCommandsWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null;
        db.GetVisualDescendants().OfType<NumericUpDown>().Single(c => c.Name == "InventoryMagicCost").Value = 6;
        Pump(Task.Delay(75));
    }

    private static List<(bool, string)> PlayBoulder(string path, int field, ScriptEvent boulder, string output)
    {
        var snapshot = ZeldaRtl.CaptureState();
        var runner = MapEventRunner.Instance;
        var results = new List<(bool, string)>();
        void Frame()
        {
            GraphicsRegistry.Instance.BeginFrame();
            ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None, Buttons.None));
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame();
            GraphicsRegistry.Instance.SortForDrawing();
        }
        void Capture(string name)
        {
            int side = ZeldaRtl.Env.ppu.extraLeftRight, width = 256 + side * 2;
            var buffer = new byte[width * 240 * 4];
            ZeldaRtl.DrawPpuFrame(buffer, width * 4, Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var pixels = new uint[256 * 224];
            for (int y = 0; y < 224; y++)
                for (int x = 0; x < 256; x++)
                {
                    int at = (y * width + x + side) * 4;
                    pixels[y * 256 + x] = 0xff000000u | (uint)buffer[at + 2] | (uint)buffer[at + 1] << 8 | (uint)buffer[at] << 16;
                }
            Controls.Png.Write(Path.Combine(output, name), pixels, 256, 224);
        }
        try
        {
            runner.Use(new());
            sram_progress_indicator = 2;
            WorldBook.Apply(path);
            var world = WorldBook.WorldOf(field);
            Game.World.ModWorlds.Warp(world, world.AddExit(0, 15, 14), Facing.Up);
            for (int i = 0; i < 600 && !(main_module_index == 9 && submodule_index == 0 && i > 50); i++) Frame();
            foreach (var sprite in Game.Actors.Sprites.ToArray()) sprite.Remove();

            var source = Game.Sprites[SpriteId.Boulder].Pictures.In(AreaId.DeathMountainWest).Frame(0);
            var preview = DatabaseWindow.CardPixels((int)SpriteId.Boulder);
            if (source?.SpriteVram == null || preview == null) throw new InvalidOperationException("The Boulder reference could not be captured.");
            var (previewWidth, previewHeight, previewPixels) = preview.Value;
            Controls.Png.Write(Path.Combine(output, "boulder-card.png"), previewPixels, previewWidth, previewHeight);
            results.Add((source.Image.GetPixels().SequenceEqual(previewPixels), "the Boulder card shows the original outdoor rock"));

            runner.Use(new EventBook { Events = [boulder] });
            for (int i = 0; i < 8; i++) Frame();
            var actor = runner.LookOf(boulder.Id);
            var bank = actor == null ? null : Triforge.ZeldaGame.Sprite.BankOf(actor.Slot);
            Capture("boulder-field.png");
            results.Add((actor is { GameType: SpriteId.Boulder, IsAlive: true } && MapEventRunner.MapNow() == EventBook.FieldKey(field),
                "the native Boulder spawns on the saved custom field"));
            int offset = Triforge.Snes.Ppu.AreaBank.ObjFirst - Triforge.Snes.Ppu.AreaBank.LowFirst;
            bool MatchesRock(Triforge.Snes.Ppu.AreaBank art) =>
                art != null && art.ObjChars.SequenceEqual(source.SpriteVram.Skip(offset).Take(art.ObjChars.Length))
                && art.Colors.Skip(128).Take(128).SequenceEqual(source.Colours.Take(128));
            results.Add((MatchesRock(bank),
                $"the field Boulder uses the mountain rock's graphics and palette (bank {(bank == null ? "missing" : "present")})"));
            var positions = new HashSet<(int X, int Y, int Z)>();
            for (int i = 0; i < 25 && actor?.IsAlive == true; i++) { positions.Add((actor.X, actor.Y, actor.Z)); Frame(); }
            results.Add((positions.Count > 5 && positions.Select(p => p.Z).Distinct().Count() > 3,
                "the Boulder still moves and bounces with native behavior"));

            runner.Use(new());
            Game.World.ModWorlds.Warp(null, 0x2c, 18, 12);
            for (int i = 0; i < 600 && !(main_module_index == 9 && submodule_index == 0 && i > 50); i++) Frame();
            var outdoor = Game.Sprites[SpriteId.Boulder].Spawn(Game.Link.X + 48, Game.Link.Y - 32);
            for (int i = 0; i < 5; i++) Frame();
            // GameEngine runs the emulated frames without the game host's end-of-frame event dispatch.
            if (outdoor is { IsAlive: true }) EventHub.Instance.Sprites.Spawned.Raise(new SpriteArgs(outdoor));
            var outdoorBank = outdoor?.IsAlive == true ? Triforge.ZeldaGame.Sprite.BankOf(outdoor.Slot) : null;
            results.Add((MatchesRock(outdoorBank), $"the native outdoor spawn handler also binds the right rock art (bank {(outdoorBank == null ? "missing" : "present")})"));
        }
        finally { runner.Use(new()); ZeldaRtl.RestoreState(snapshot); }
        return results;
    }

    private static List<(bool, string)> PlayInventoryChest(string assets, ScriptEvent chest, int itemId, CommonEvent use)
    {
        var results = new List<(bool, string)>();
        var snapshot = ZeldaRtl.CaptureState();
        var runner = MapEventRunner.Instance;
        Buttons previous = Buttons.None;
        void Frame(Buttons buttons = Buttons.None)
        {
            ZeldaRtl.RunFrame((int)runner.Filter(buttons, previous));
            previous = buttons;
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame();
        }
        void Dismiss()
        {
            for (int f = 0; f < 400 && runner.Busy; f++) Frame(main_module_index == 0x0e && f % 18 == 0 ? Buttons.A : Buttons.None);
            Frame();
        }
        try
        {
            runner.Use(new()); sram_progress_indicator = 2;
            Game.World.ModWorlds.Warp(null, 0x2c, 18, 12);
            for (int f = 0; f < 400 && !(f > 44 && main_module_index == 9 && submodule_index == 0); f++) Frame();
            Game.Link.MaxHealth = Game.Link.Health = 160; link_player_handler_state = 0;
            foreach (var sprite in Game.Actors.Sprites.ToArray()) sprite.Remove();
            Frame(); Frame();
            GameDatabase.Apply(assets);
            ProjectItems.Give(itemId, false);
            chest.Map = "area:2C"; chest.X = 21; chest.Y = 12;
            var book = new EventBook { Events = [chest], Common = [use] };
            runner.Use(book);
            for (int i = 0; i < 12; i++) Frame();
            var box = runner.LookOf(chest.Id);
            if (box is not { IsAlive: true }) throw new InvalidOperationException("The chest event actor was not drawn.");
            void OpenChest()
            {
                Game.Link.X = box.X - 19; Game.Link.Y = box.Y;
                link_direction_facing = 6;
                Frame(); Frame(Buttons.A); Dismiss();
            }
            OpenChest();
            results.Add((ProjectItems.Has(itemId) && runner.SelfSwitch(chest.Map, chest.Id, 0) && !runner.Busy,
                "pressing A at the chest grants the actual inventory item, displays the reward, and records it as opened"));
            var held = Game.Items.Mods.Equipped;
            if (held is not ProjectItems.Item equipped || equipped.Number != itemId)
            {
                held = Game.Items.Mods.Types.Values.FirstOrDefault(i => i is ProjectItems.Item own && own.Number == itemId);
            }
            // The saved PNG retains its RGB values. The game's icon uses its normal 5-bit channels.
            uint expected = new ModImage(1, 1, [0xff39b7edu]).GetPixel(0, 0);
            uint shown = held?.Icon?.GetPixel(0, 0) ?? 0;
            results.Add((shown == expected, $"the game loads the edited inventory sprite (pixel {shown:X8}, expected {expected:X8})"));
            Game.Items.Mods.Equip(held);
            Game.Link.Health = 32; Game.Link.Magic = 64;
            Frame(); Frame(Buttons.Y);
            for (int i = 0; i < 50; i++) Frame();
            results.Add((Game.Link.Health == 40 && Game.Link.Magic == 58,
                $"pressing Y executes the authored healing and charges magic (health {Game.Link.Health}, magic {Game.Link.Magic})"));
            ProjectItems.Give(itemId, false);
            box = runner.LookOf(chest.Id);
            OpenChest();
            results.Add((!ProjectItems.Has(itemId) && runner.SelfSwitch(chest.Map, chest.Id, 0),
                "opening the same chest a second time does not pay its reward again"));
            return results;
        }
        finally { ProjectItems.Give(itemId, false); runner.Use(new()); ZeldaRtl.RestoreState(snapshot); }
    }
}
