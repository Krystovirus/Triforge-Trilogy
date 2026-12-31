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

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static int AuthorItemParts(MainWindow w, string folder, Action<bool, string> check)
    {
        static T Find<T>(Window window, string id) where T : Control
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var control = window.GetVisualDescendants().OfType<T>().SingleOrDefault(c => c.Name == id && c.IsEffectivelyVisible);
                if (control != null) return control;
                Pump(Task.Delay(30));
            }
            throw new InvalidOperationException($"{window.Title} did not show {id}.");
        }
        static void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(Task.Delay(100)); }
        int id = 0;
        var bounded = new ItemParts { Stroke = (ItemStroke)300, Terrain = (ToolWork)(-1), GatherRadius = 90, Hearts = -3 }.ForPlay();
        check(bounded.Stroke == ItemStroke.None && bounded.Terrain == ItemParts.SupportedTerrain && bounded.GatherRadius == 64 && bounded.Hearts == 0,
            "unsupported part values are bounded when loading a project");
        w.TestDatabaseWindow = db =>
        {
            db.Show(); Pump(Task.Delay(80));
            Click(Find<Button>(db, "NewInventoryItem"));
            Find<TextBox>(db, "InventoryItemName").Text = "Briar Rake";
            Pump(Task.Delay(80));
            id = w.SpritesModel.More.OwnItems.Single(i => i.Name == "Briar Rake").Id;
            GameSprites.OwnItem Item() => w.SpritesModel.More.OwnItems.Single(i => i.Id == id);
            db.TestItemParts = win =>
            {
                win.Show(); Pump(Task.Delay(80));
                foreach (string group in new[] { "Practical", "Weapon", "Combat", "Terrain", "Tool" })
                    Click(Find<Button>(win, "AddItemPart" + group));
                check(Find<CheckBox>(win, "PartWieldIcon").IsChecked == false, "new weapon parts start with the game’s in-hand sprite");
                Find<NumericUpDown>(win, "PartStrokeReach").Value = 36;
                Find<NumericUpDown>(win, "PartGatherRadius").Value = 34;
                Find<NumericUpDown>(win, "PartRestoreMagic").Value = 5;
                Find<CheckBox>(win, "PartWieldIcon").IsChecked = true;
                Find<CheckBox>(win, "PartGroundRocks").IsChecked = true;
                check(Find<CheckBox>(win, "UsePartGameSprite").IsChecked == false, "a picture of the game goes in the project only when asked for");
                Find<ComboBox>(win, "PartGameSprite").SelectedIndex = 2;
                Find<CheckBox>(win, "UsePartGameSprite").IsChecked = true;
                check(Find<ComboBox>(win, "PartStroke").SelectedItem is ItemStroke.Thrust &&
                    Find<CheckBox>(win, "PartDeflect").IsChecked == true && Find<CheckBox>(win, "UsePartGameSprite").IsChecked == true,
                    "all five part groups combine while preserving the chosen weapon motion and suggested game art");
                Snap(win, Path.Combine(folder, "item-parts-builder.png"));
                check(win.TestOk() == null, "the combined parts draft is accepted");
            };
            Click(Find<Button>(db, "EditItemParts"));
            Pump(db.PendingItemParts);
            check(Item().Parts is { GatherRadius: 34, Stroke: ItemStroke.Thrust, Deflect: true } && File.Exists(Item().Icon),
                "accepting the parts stages a game sprite and enables items made entirely from parts");
            Pump(db.Undo()); db.TestSelectOwnItem(id);
            check(Item().Parts == null && Item().Icon == null, "undo removes parts and suggested art in the same edit");
            Pump(db.Redo()); db.TestSelectOwnItem(id);
            check(Item().Parts?.Hearts == 1 && File.Exists(Item().Icon), "redo restores both the item parts and the game sprite");
            var originalArt = Controls.Png.Read(Item().Icon).Px;
            var nativeArt = GameEngine.Run(() => Game.Items.IconFromData(ItemId.Hammer, 1).GetPixels()); Pump(nativeArt);
            check(originalArt.Any(c => c != 0) && originalArt.SequenceEqual(nativeArt.Result),
                "the suggested inventory pixels come from the hammer in the loaded game data");
            db.TestItemParts = win =>
            {
                win.Show(); Pump(Task.Delay(50));
                Click(Find<Button>(win, "RemovePartGather"));
                Find<NumericUpDown>(win, "PartStrokeReach").Value = 64;
                win.TestCancel();
            };
            Click(Find<Button>(db, "EditItemParts"));
            Pump(db.PendingItemParts);
            check(Item().Parts is { GatherRadius: 34, StrokeReach: 36 }, "Cancel discards removed and changed parts");
            Find<NumericUpDown>(db, "InventoryMagicCost").Value = 2;
            db.TestEffectDesigner = win =>
            {
                win.Show(); Pump(Task.Delay(60));
                Find<ComboBox>(win, "EffectShape").SelectedIndex = (int)ItemCast.Projectile;
                Find<NumericUpDown>(win, "EffectDamage").Value = 0;
                Find<ComboBox>(win, "EffectStatus").SelectedIndex = 0;
                Click(Find<Button>(win, "EffectInventorySprite"));
                check(Find<CheckBox>(win, "EffectSpriteColors").IsChecked == true, "using inventory art sets its trail palette in the rehearsal");
                w.TestFindWindow = picker =>
                {
                    picker.Show(); Pump(Task.Delay(70));
                    Find<TextBox>(picker, "ChoiceSearch").Text = "Anti Fairy"; Pump(Task.Delay(90));
                    var list = picker.GetVisualDescendants().OfType<ListBox>().Single();
                    list.SelectedItem = list.Items.OfType<ListBoxItem>().Single(row => row.Tag is (int)SpriteId.AntiFairy);
                    picker.TestOk();
                };
                Click(Find<Button>(win, "EffectProjectSprite"));
                w.TestFindWindow = null;
                Snap(win, Path.Combine(folder, "item-project-sprite.png"));
                win.TestOk();
            };
            Click(Find<Button>(db, "DesignItemEffect"));
            check(Item().Does == "effect" && Item().Parts?.GatherRadius == 34 &&
                ItemEffectArt.TryStrip(Item().Effect.SpriteStrip, out var cast) && cast.Any(c => c >> 24 > 0) && !cast.SequenceEqual(originalArt),
                "the project picker assigns a separate cast sprite without replacing the inventory picture or the parts");
            var colors = ItemEffectArt.Colors(Item().Effect);
            var ink = ItemEffectArt.InventoryFrame(Item().Effect).Where(c => c >> 24 >= 128).ToHashSet();
            check(ink.Contains(colors.Body) && ink.Contains(colors.Spark) && ink.Contains(colors.Ink), "trail shadows, midtones and highlights all come from the selected sprite");
            Click(db.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Duplicate") && b.IsEffectivelyVisible));
            var copy = w.SpritesModel.More.OwnItems.Single(i => i.Name.EndsWith(" copy", StringComparison.Ordinal));
            check(copy.Parts != Item().Parts && copy.Parts?.Terrain == Item().Parts.Terrain && copy.Effect != Item().Effect, "duplicating an item copies its parts and cast into independent definitions");
            Click(Find<Button>(db, "RemoveInventoryItem")); db.TestSelectOwnItem(id);
            Click(Find<Button>(db, "PlaceInventoryChest"));
        };
        try { Pump(w.EditDatabase("Items", 0)); w.TestClickKitMap(new PixelPoint(21, 11)); }
        finally { w.TestFindWindow = null; w.TestDatabaseWindow = null; }
        return id;
    }

    private static void TestItemPartsInGame(int id, int hookId, List<(bool, string)> results,
        Action<int, int> stand, Action<int> equip, Action<Buttons> frame, Action<int> frames, Action<string> capture, int ox, int oy)
    {
        equip(id); stand(21, 17); frames(24);
        var item = Game.Items.Mods.Types.Values.OfType<ProjectItems.Item>().Single(i => i.Number == id);
        var near = Game.Sprites[SpriteId.GreenRupee].Spawn(Game.Link.X - 24, Game.Link.Y);
        var far = Game.Sprites[SpriteId.GreenRupee].Spawn(Game.Link.X - 84, Game.Link.Y);
        frames(3);
        if (near == null || far == null) throw new InvalidOperationException("The gathering targets could not spawn.");
        foreach (var drop in new[] { near, far }) { drop.Floor = Game.Link.Floor; sprite_delay_aux4[drop.Slot] = 0; }
        Game.Link.Rupees = 0; Game.Link.Magic = 24; Game.Link.Health = Game.Link.MaxHealth - 24;
        int oldHealth = Game.Link.Health, rockX = ox + 22 * 16 + 8, rockY = oy + 17 * 16 + 8;
        bool rock = Game.World.BreakableAt(rockX, rockY) == Terrain.Rock;
        frame(Buttons.Y); frames(3);
        var swing = WeaponRunner.Swing;
        results.Add((swing?.Stroke.Name == "thrust" && swing.Stroke.Deflects && swing.Weapon.Image == item.Icon && ItemEffectRunner.Count == 1,
            "a single press casts the project sprite and starts the configured deflecting thrust using the inventory artwork"));
        var weapon = swing?.Weapon;
        results.Add((weapon?.Handle is { Width: 1, Height: 3 } && weapon.Image.GetPixels()[(int)weapon.GripY.Value * weapon.Image.Width + (int)weapon.GripX] >> 24 >= 128,
            "the stroke extends a palette-matched handle from an opaque grip pixel and preserves the source sprite's dimensions"));
        capture("item-parts-in-game");
        results.Add((!near.Exists && far.Exists && Game.Link.Rupees == 1, "the gathering part collects a loose rupee inside its radius and leaves the distant one in place"));
        results.Add((Game.Link.Magic == 27, $"recovery applies after a single magic cost (24 - 2 + 5 = {Game.Link.Magic})"));
        frames(67);
        results.Add((rock && Game.World.BreakableAt(rockX, rockY) == null, "the same press breaks the real map rock directly in front of Link"));
        results.Add((Game.Link.Health == oldHealth + 8, $"the recovery part refills exactly one heart ({Game.Link.Health - oldHealth} eighths)"));
        far.Remove();

        // The cast in this recipe deals zero damage. Only the native weapon stroke can hit this foe.
        stand(13, 16); frames(3);
        var enemy = Game.Sprites[(SpriteId)EnemyId.Octorok].Spawn(Game.Link.X + 25, Game.Link.Y);
        var shot = Game.Sprites[SpriteId.OctorokRock].Spawn(Game.Link.X + 32, Game.Link.Y);
        var distantShot = Game.Sprites[SpriteId.OctorokRock].Spawn(Game.Link.X + 80, Game.Link.Y);
        if (enemy == null || shot == null || distantShot == null) throw new InvalidOperationException("The melee targets could not spawn.");
        frames(3);
        int spot = Game.Link.X, top = Game.Link.Y;
        enemy.X = spot + 25; enemy.Y = top; enemy.Floor = Game.Link.Floor; enemy.Health = 32; sprite_hit_timer[enemy.Slot] = 0;
        foreach (var projectile in new[] { shot, distantShot })
        {
            projectile.X = spot + (projectile == shot ? 32 : 80); projectile.Y = top; projectile.Floor = Game.Link.Floor;
            var box = PerkRunner.BodyOf(projectile);
            projectile.Y += (int)WeaponRunner.HandAt(Facing.Right, spot, top).Y - (box.Y + box.Height / 2);
            sprite_x_vel[projectile.Slot] = sprite_y_vel[projectile.Slot] = 0;
        }
        bool nearBefore = shot.Exists, farBefore = distantShot.Exists;
        frame(Buttons.Y);
        bool hurt = false;
        for (int i = 0; i < 20; i++)
        {
            frame(Buttons.None);
            hurt |= sprite_hit_timer[enemy.Slot] != 0 || enemy.Health < 32;
        }
        results.Add((hurt, "the thrust hits a native enemy even when the paired projectile deals zero damage"));
        results.Add((nearBefore && farBefore && !shot.Exists && distantShot.Exists,
            "shot deflection removes the projectile inside the stroke and leaves one beyond its reach"));
        enemy.Remove(); if (shot.Exists) shot.Remove(); if (distantShot.Exists) distantShot.Remove();
        frames(30);

        // A physical grapple occupies his hands. The extra stroke must wait until the hook has retracted.
        var grappler = Game.Items.Mods.Types.Values.OfType<ProjectItems.Item>().Single(i => i.Number == hookId);
        var combo = new ProjectItems.Item { Number = 1001, Label = "Hook follow-up", Does = "effect", Effect = grappler.Effect.Copy(),
            Parts = new ItemParts { Stroke = ItemStroke.Slash } };
        stand(13, 18); frames(3);
        combo.Use(new ItemUse { X = Game.Link.X, Y = Game.Link.Y, Facing = Facing.Right });
        bool sawHook = false, overlapped = false, sawSlash = false, stockBlade = false;
        var originalBlade = new ItemGameArt().Blade.GetPixels();
        for (int i = 0; i < 110; i++)
        {
            frame(Buttons.None);
            bool hook = Game.Actors.OfType<Triforge.Api.Ancilla>().Any(a => a.Exists && a.Id == AncillaId.Hookshot);
            bool slash = WeaponRunner.Swing?.Stroke.Name == "slash";
            if (slash) stockBlade |= WeaponRunner.Swing.Weapon.DrawAtGrip && WeaponRunner.Swing.Weapon.Handle == null &&
                WeaponRunner.Swing.Weapon.Image.GetPixels().SequenceEqual(originalBlade);
            sawHook |= hook; overlapped |= hook && slash; sawSlash |= sawHook && slash;
        }
        results.Add((sawHook && sawSlash && !overlapped, "an authored melee follow-up waits until the native hook finishes"));
        results.Add((stockBlade, "a new weapon stroke draws the loaded game’s blade in hand"));
    }
}
