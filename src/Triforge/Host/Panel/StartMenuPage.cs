using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Game = Triforge.Api.Game;

namespace Triforge.Host.Panel;

/// <summary>
/// A Link to the Past's item menu as the game lays it out: the items and what Link can do on the left; the one on Y, the pendants (then the
/// crystals; the bottles while one is on Y; the Triforce in The Legend of Zelda's remake) and the equipment on the right.
/// </summary>
internal sealed class StartMenuPage : StartPage
{
    private static readonly Equipment[] Worn = { Equipment.Sword, Equipment.Shield, Equipment.Armor };
    private static readonly Equipment[] Skills = { Equipment.Boots, Equipment.Gloves, Equipment.Flippers, Equipment.MoonPearl };
    private const int Across = 5, Down = 4;   // the game's grid

    // as the game's own L and R do it: Link free to act, the item on Y not in use
    protected override bool Free => Game.World.IsPlaying && !Game.Controls.IsHeld(Buttons.Y);
    protected override void Chosen() => Game.Sound.PlayEffect(SoundEffect.MenuCursor);

    protected override void DrawIn(UiPainter p, Rectangle all, int gap)
    {
        int left = (int)(all.Width * 0.63f), right = all.Width - left - gap, x = all.Right - right;
        int high = (int)(all.Height * 0.6f);
        Items(p, new Rectangle(all.X, all.Y, left, high));
        Actions(p, new Rectangle(all.X, all.Y + high + gap, left, all.Height - high - gap));
        int top = (int)(all.Height * 0.25f), middle = (int)(all.Height * 0.33f);
        OnY(p, new Rectangle(x, all.Y, right, top));
        var prizes = new Rectangle(x, all.Y + top + gap, right, middle);
        if (Mine == null && Game.Items.EquippedBottle != null) Bottles(p, prizes);
        else Prizes(p, prizes);
        int y = prizes.Bottom + gap;
        Gear(p, new Rectangle(x, y, right, all.Bottom - y));
    }

    private static int s_bottle;

    private static ModItemType Mine => Game.Items.Mods.Equipped;   // another mod's item, on Y

    private void Items(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Green, EngineTexts.StartItems);
        room = Letter(p, "Y", room, Green);
        float wide = room.Width / (float)Across, high = room.Height / (float)Down;
        var items = Game.Items.YItems;
        for (int i = 0; i < items.Count && i < Across * Down; i++)
        {
            var item = items[i];
            var cell = new Rectangle((int)(room.X + i % Across * wide), (int)(room.Y + i / Across * high), (int)wide, (int)high);
            if (item.YItem == ItemId.Bottle)
            {
                var held = Game.Items.Bottles.Where(b => b.Content != BottleContent.None).ToList();
                if (held.Count == 0)
                    continue;
                var on = Mine == null ? Game.Items.EquippedBottle : null;
                if (on != null)
                    s_bottle = on.Number;   // (the last one stays in the grid, as in the game)
                var shown = held.FirstOrDefault(b => b.Number == s_bottle) ?? held[0];
                Cell(p, cell, Kept($"bottle {shown.Number}", () => shown.Icon), on != null);
                // (touched again, the next one)
                Touch(cell, () => (on == null ? shown : held[(held.FindIndex(b => b.Number == on.Number) + 1) % held.Count]).Equip());
            }
            else if (item.Has)
            {
                Cell(p, cell, Kept($"item {item.YItem}", () => item.Icon), Mine == null && Game.Items.EquippedBottle == null && Game.Items.Equipped == item);
                Touch(cell, () => item.Equip());
            }
        }
    }

    private void Actions(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Red, EngineTexts.StartActions);
        room = Letter(p, "A", room, Red);
        // the words over two lines, then his boots, gloves, flippers and pearl
        int flags = Game.Memory.link_ability_flags, gloves = Game.Items[Equipment.Gloves].Level;
        float wide = room.Width / 3f, high = room.Height * 0.3f;
        for (int i = 0; i < 6; i++)
        {
            int bit = i < 3 ? 0x80 >> i : 0x08 >> i - 3;
            if ((flags & bit) != 0 || i == 0 && gloves > 0)
                Say(p, i == 0 ? $"{EngineTexts.StartCan(0)} {gloves + 1}" : EngineTexts.StartCan(i), new Rectangle((int)(room.X + i % 3 * wide), (int)(room.Y + i / 3 * high), (int)(wide - 8 * U), (int)high), 17, UiTheme.Text, centred: false);
        }
        int y = (int)(room.Y + 2 * high), left = room.Bottom - y, side = Whole(Math.Min(left, room.Width / 4f), 16);
        for (int i = 0; i < Skills.Length; i++)
        {
            var e = Game.Items[Skills[i]];
            if (e.Has)
                p.Image(Kept($"gear {e.Equipment} {e.Level}", () => e.Icon), 0, new Rectangle((int)(room.X + i * room.Width / 4f), y + (left - side) / 2, side, side));
        }
    }

    private void OnY(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Green, null);
        ModImage picture;
        string name;
        if (Mine is { } mine)
            (picture, name) = (mine.Icon, mine.Name);
        else if (Game.Items.EquippedBottle is { } bottle)
            (picture, name) = (Kept($"bottle {bottle.Number}", () => bottle.Icon), NameOf(bottle));
        else if (Game.Items.Equipped is { } item)
            (picture, name) = (Kept($"item {item.YItem}", () => item.Icon), NameOf(item));
        else
            (picture, name) = (null, EngineTexts.StartNothing);
        int line = (int)(24 * U), side = Whole(Math.Min(room.Height - line - 2 * U, room.Width), 16);
        if (picture != null)
            p.Image(picture, 0, new Rectangle(room.Center.X - side / 2, (int)(room.Y + (room.Height - line - side) / 2), side, side));
        Say(p, name, new Rectangle(room.X, room.Bottom - line, room.Width, line), 18, picture == null ? UiTheme.Dim : UiTheme.Text);
    }

    private void Prizes(UiPainter p, Rectangle box)
    {
        if (FirstQuest.WorldSession.ActiveSession is { } quest)
        {
            Pieces(p, Box(p, box, Yellow, EngineTexts.StartTriforce), quest.TriforceMask);
            return;
        }
        if (Game.Items.Inventory.PrizesTogether)
        {
            AllPrizes(p, Box(p, box, Yellow, null));
            return;
        }
        bool pendants = Game.Memory.sram_progress_indicator < 3;   // (as the game chooses)
        var room = Box(p, box, Yellow, pendants ? EngineTexts.StartPendants : EngineTexts.StartCrystals);
        if (pendants)
        {
            // one at the top, two under it (as the game places them)
            int side = Whole(Math.Min(room.Height / 2f - 2 * U, room.Width / 3f), 16);
            var at = new[] { (0f, 0), (-1f, 1), (1f, 1) };
            var three = Game.Items.Pendants.OrderBy(d => d.Bit).ToList();
            for (int i = 0; i < three.Count && i < 3; i++)
            {
                var d = three[i];
                var (dx, row) = at[i];
                p.Image(Kept($"pendant {d.Number} {d.Has}", () => d.Icon), 0,
                    new Rectangle((int)(room.Center.X + dx * side * 0.95f - side / 2f), room.Y + row * (room.Height / 2) + (room.Height / 2 - side) / 2, side, side));
            }
            return;
        }
        // 2, 3 and 2 in a row, a crystal being 16 x 8
        var crystals = Game.Items.Crystals.OrderBy(d => d.Bit).ToList();   // (as the game places them)
        int scale = Math.Max(1, (int)Math.Min(room.Height / 3f / 9, room.Width / 3f / 18)), w = 16 * scale, h = 8 * scale;
        int[] rows = { 2, 3, 2 };
        for (int row = 0, n = 0; row < 3; row++)
            for (int i = 0; i < rows[row] && n < crystals.Count; i++, n++)
            {
                var d = crystals[n];
                p.Image(Kept($"crystal {d.Number} {d.Has}", () => d.Icon), 0,
                    new Rectangle((int)(room.Center.X + (i - rows[row] / 2f) * w * 1.15f), room.Y + room.Height * (2 * row + 1) / 6 - h / 2, w, h));
            }
    }

    // A game where they come in any order (a randomizer's): the pendants on a line, the crystals on two under it.
    private static void AllPrizes(UiPainter p, Rectangle room)
    {
        int high = room.Height * 45 / 100, side = Whole(Math.Min(high, room.Width / 3f), 16);
        var three = Game.Items.Pendants.OrderBy(d => d.Bit).ToList();
        for (int i = 0; i < three.Count && i < 3; i++)
        {
            var d = three[i];
            p.Image(Kept($"pendant {d.Number} {d.Has}", () => d.Icon), 0, Third(room, i, room.Y, high, side));
        }
        var crystals = Game.Items.Crystals.OrderBy(d => d.Bit).ToList();
        int line = (room.Height - high) / 2, scale = Math.Max(1, (int)Math.Min(line / 9f, room.Width / 4f / 18)), w = 16 * scale, h = 8 * scale;
        for (int i = 0; i < crystals.Count; i++)
        {
            var d = crystals[i];
            bool under = i >= 4;
            p.Image(Kept($"crystal {d.Number} {d.Has}", () => d.Icon), 0,
                new Rectangle((int)(room.Center.X + (i % 4 - (under ? 1.5f : 2f)) * w * 1.12f), room.Y + high + (under ? line : 0) + (line - h) / 2, w, h));
        }
    }

    private void Bottles(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Yellow, EngineTexts.StartBottles);
        int on = Game.Items.EquippedBottle.Number;
        foreach (var b in Game.Items.Bottles)
        {
            if (b.Content == BottleContent.None)
                continue;
            int i = b.Number - 1;
            var cell = new Rectangle(room.X + i % 2 * room.Width / 2, room.Y + i / 2 * room.Height / 2, room.Width / 2, room.Height / 2);
            Cell(p, cell, Kept($"bottle {b.Number}", () => b.Icon), b.Number == on);
            Touch(cell, () => b.Equip());
        }
    }

    private void Gear(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Yellow, EngineTexts.StartEquipment);
        int line = (int)(17 * U);
        var dungeon = Game.World.CurrentDungeon;
        // two rows of pictures, the second one's title between them
        int high = (int)((room.Height - line - 4 * U) / 2), side = Whole(Math.Min(high, room.Width / 3f), 16);
        for (int i = 0; i < 3; i++)
        {
            var e = Game.Items[Worn[i]];
            if (e.Has || e.Equipment == Equipment.Armor)
                p.Image(Kept($"gear {e.Equipment} {e.Level}", () => e.Icon), 0, Third(room, i, room.Y, high, side));
        }
        int y = room.Y + high;
        p.Fill(new Rectangle(room.X, y, room.Width, Math.Max(1, (int)U)), Yellow * 0.6f);
        Say(p, dungeon != null ? EngineTexts.StartDungeon : EngineTexts.StartHearts, new Rectangle(room.X, y + (int)(2 * U), room.Width, line), 14, UiTheme.Dim);
        y = room.Bottom - high;
        if (dungeon == null)
        {
            int pieces = Game.Link.HeartPieces;
            p.Image(Kept($"heart {pieces}", () => Game.Items.HeartPieceIcon), 0, Third(room, 1, y, high, side));
            return;
        }
        if (dungeon.HasMap) p.Image(Game.Items.MenuIcon(MenuPicture.Map), 0, Third(room, 0, y, high, side));
        if (dungeon.HasCompass) p.Image(Game.Items.MenuIcon(MenuPicture.Compass), 0, Third(room, 1, y, high, side));
        if (dungeon.HasBigKey) p.Image(Game.Items.MenuIcon(MenuPicture.BigKey), 0, Third(room, 2, y, high, side));
    }

    private void Cell(UiPainter p, Rectangle cell, ModImage picture, bool on)
    {
        if (on)
            Held(p, cell);
        p.Image(picture, 0, Square(cell.Center, Whole(Math.Min(cell.Width, cell.Height) * 0.74f, 16)));
    }

    private static Rectangle Third(Rectangle room, int i, int y, int high, int side) =>
        new(room.X + (2 * i + 1) * room.Width / 6 - side / 2, y + (high - side) / 2, side, side);

    // The pictures are the game's own, in the colours it shows now: while it has others loaded (a map), as they were last seen.
    private static readonly Dictionary<string, ModImage> s_kept = new();

    private static ModImage Kept(string name, Func<ModImage> now)
    {
        if (Game.Graphics.IsHudShown || !s_kept.ContainsKey(name))
            s_kept[name] = now();
        return s_kept[name];
    }

    // The items' names, for the player's language (the API's are its mods').
    private static string NameOf(Item item) => (item.YItem, item.Level) switch
    {
        (ItemId.Bow, 1 or 3) => Language.Say("Bow"), (ItemId.Bow, 2) => Language.Say("Bow and arrows"), (ItemId.Bow, _) => Language.Say("Bow and silver arrows"),
        (ItemId.Boomerang, 1) => Language.Say("Boomerang"), (ItemId.Boomerang, _) => Language.Say("Magical boomerang"),
        (ItemId.Hookshot, _) => Language.Say("Hookshot"), (ItemId.Bombs, _) => Language.Say("Bombs"),
        (ItemId.Mushroom, 1) => Language.Say("Mushroom"), (ItemId.Mushroom, _) => Language.Say("Magic powder"),
        (ItemId.FireRod, _) => Language.Say("Fire rod"), (ItemId.IceRod, _) => Language.Say("Ice rod"),
        (ItemId.Bombos, _) => Language.Say("Bombos"), (ItemId.Ether, _) => Language.Say("Ether"), (ItemId.Quake, _) => Language.Say("Quake"),
        (ItemId.Lamp, _) => Language.Say("Lamp"), (ItemId.Hammer, _) => Language.Say("Magic hammer"),
        (ItemId.Flute, 1) => Language.Say("Shovel"), (ItemId.Flute, _) => Language.Say("Flute"),
        (ItemId.BugNet, _) => Language.Say("Bug net"), (ItemId.Book, _) => Language.Say("Book of Mudora"),
        (ItemId.CaneOfSomaria, _) => Language.Say("Cane of Somaria"), (ItemId.CaneOfByrna, _) => Language.Say("Cane of Byrna"),
        (ItemId.Cape, _) => Language.Say("Magic cape"), (ItemId.Mirror, _) => Language.Say("Magic mirror"), _ => item.Name,
    };

    private static string NameOf(Bottle bottle) => bottle.Content switch
    {
        BottleContent.Mushroom => Language.Say("Mushroom"), BottleContent.Empty => Language.Say("Empty bottle"), BottleContent.RedPotion => Language.Say("Red potion"),
        BottleContent.GreenPotion => Language.Say("Green potion"), BottleContent.BluePotion => Language.Say("Blue potion"), BottleContent.Fairy => Language.Say("Fairy"),
        BottleContent.Bee => Language.Say("Bee"), BottleContent.GoodBee => Language.Say("Good bee"), _ => bottle.Name,
    };
}
