using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using Game = Triforge.Api.Game;

namespace StartMenuBelow;

/// <summary>
/// The game's item menu as the game lays it out: the items and what Link can do on the left; the one on Y, the pendants (then the
/// crystals; the bottles while one is on Y) and the equipment on the right. Drawn from what Link has now, each time.
/// </summary>
internal sealed class StartScreen : ModHdScreen
{
    private static readonly Color Green = new(0x18, 0xC0, 0x48), Red = new(0xE0, 0x28, 0x30), Yellow = new(0xF0, 0xA8, 0x38), Inside = new(0x10, 0x0C, 0x08);
    private static readonly Equipment[] Worn = { Equipment.Sword, Equipment.Shield, Equipment.Armor };
    private static readonly Equipment[] Skills = { Equipment.Boots, Equipment.Gloves, Equipment.Flippers, Equipment.MoonPearl };
    private const int Across = 5, Down = 4;   // the game's grid

    private readonly List<(Rectangle Place, Action Do)> _touch = new();

    public override bool MadeForTouch => true;

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (!input.Click)
            return;
        foreach (var (place, act) in _touch)
            if (place.Contains(input.Mouse))
            {
                // as the game's own L and R do it: Link free to act, the item on Y not in use
                if (Game.World.IsPlaying && !Game.Controls.IsHeld(Buttons.Y))
                {
                    act();
                    Game.Sound.PlayEffect(SoundEffect.MenuCursor);
                }
                return;
            }
    }

    public override void Draw(UiPainter p)
    {
        _touch.Clear();
        p.Background();
        // (its own scale: the design is 620 x 400, as big as the place it has)
        float foot = p.Touching && p.GameView != new Rectangle(0, 0, p.Width, p.Height) ? 60 * p.S : 0;   // (opened from the options on a phone: the Back button's)
        U = Math.Min(p.Width / 620f, (p.Height - foot) / 400f);
        float gap = 7 * U;
        var all = new Rectangle((int)gap, (int)gap, (int)(p.Width - 2 * gap), (int)(p.Height - 2 * gap - foot));
        int left = (int)(all.Width * 0.63f), right = all.Width - left - (int)gap, x = all.Right - right;
        int high = (int)(all.Height * 0.6f);
        Items(p, new Rectangle(all.X, all.Y, left, high));
        Actions(p, new Rectangle(all.X, all.Y + high + (int)gap, left, all.Height - high - (int)gap));
        int top = (int)(all.Height * 0.25f), middle = (int)(all.Height * 0.33f);
        OnY(p, new Rectangle(x, all.Y, right, top));
        var prizes = new Rectangle(x, all.Y + top + (int)gap, right, middle);
        if (Mine == null && Game.Items.EquippedBottle != null) Bottles(p, prizes);
        else Prizes(p, prizes);
        int y = prizes.Bottom + (int)gap;
        Gear(p, new Rectangle(x, y, right, all.Bottom - y));
    }

    private static float U = 1;
    private static int s_bottle;

    private static ModItemType Mine => Game.Items.Mods.Equipped;   // another mod's item, on Y

    // ---------------------------------------------------------------- the boxes

    private void Items(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Green, Words.Items);
        float letter = Letter(p, "Y", room, Green);
        room = new Rectangle((int)(room.X + letter), room.Y, (int)(room.Width - letter), room.Height);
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
                _touch.Add((cell, () => (on == null ? shown : held[(held.FindIndex(b => b.Number == on.Number) + 1) % held.Count]).Equip()));
            }
            else if (item.Has)
            {
                Cell(p, cell, Kept($"item {item.YItem}", () => item.Icon), Mine == null && Game.Items.EquippedBottle == null && Game.Items.Equipped == item);
                _touch.Add((cell, () => item.Equip()));
            }
        }
    }

    private void Actions(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Red, Words.Actions);
        float letter = Letter(p, "A", room, Red);
        room = new Rectangle((int)(room.X + letter), room.Y, (int)(room.Width - letter), room.Height);
        // the words over two lines, then his boots, gloves, flippers and pearl
        int flags = Game.Memory.link_ability_flags, gloves = Game.Items[Equipment.Gloves].Level;
        float wide = room.Width / 3f, high = room.Height * 0.3f;
        for (int i = 0; i < 6; i++)
        {
            int bit = i < 3 ? 0x80 >> i : 0x08 >> i - 3;
            if ((flags & bit) != 0 || i == 0 && gloves > 0)
                Say(p, i == 0 ? $"{Words.Can(0)} {gloves + 1}" : Words.Can(i), new Rectangle((int)(room.X + i % 3 * wide), (int)(room.Y + i / 3 * high), (int)(wide - 8 * U), (int)high), 17, UiTheme.Text, centred: false);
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
            (picture, name) = (Kept($"bottle {bottle.Number}", () => bottle.Icon), Words.Of(bottle));
        else if (Game.Items.Equipped is { } item)
            (picture, name) = (Kept($"item {item.YItem}", () => item.Icon), Words.Of(item));
        else
            (picture, name) = (null, Words.Nothing);
        int line = (int)(24 * U), side = Whole(Math.Min(room.Height - line - 2 * U, room.Width), 16);
        if (picture != null)
            p.Image(picture, 0, new Rectangle(room.Center.X - side / 2, (int)(room.Y + (room.Height - line - side) / 2), side, side));
        Say(p, name, new Rectangle(room.X, room.Bottom - line, room.Width, line), 18, picture == null ? UiTheme.Dim : UiTheme.Text);
    }

    private void Prizes(UiPainter p, Rectangle box)
    {
        bool pendants = Game.Memory.sram_progress_indicator < 3;   // (as the game chooses)
        var room = Box(p, box, Yellow, pendants ? Words.Pendants : Words.Crystals);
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

    private void Bottles(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Yellow, Words.Bottles);
        int on = Game.Items.EquippedBottle.Number;
        foreach (var b in Game.Items.Bottles)
        {
            if (b.Content == BottleContent.None)
                continue;
            int i = b.Number - 1;
            var cell = new Rectangle(room.X + i % 2 * room.Width / 2, room.Y + i / 2 * room.Height / 2, room.Width / 2, room.Height / 2);
            Cell(p, cell, Kept($"bottle {b.Number}", () => b.Icon), b.Number == on);
            _touch.Add((cell, () => b.Equip()));
        }
    }

    private void Gear(UiPainter p, Rectangle box)
    {
        var room = Box(p, box, Yellow, Words.Equipment);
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
        Say(p, dungeon != null ? Words.Dungeon : Words.Hearts, new Rectangle(room.X, y + (int)(2 * U), room.Width, line), 14, UiTheme.Dim);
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

    // ---------------------------------------------------------------- the pieces

    // The game's box: its colour, a white line inside, its title over the border; gives the room in it.
    private static Rectangle Box(UiPainter p, Rectangle r, Color color, string title)
    {
        int over = title == null ? 0 : (int)(9 * U);
        var frame = new Rectangle(r.X, r.Y + over, r.Width, r.Height - over);
        p.Round(frame, color, 8 * U);
        p.Round(Within(frame, 3.5f * U), Color.White, 6 * U);
        p.Round(Within(frame, 5.5f * U), Inside, 5 * U);
        if (title != null)
        {
            float wide = Wide(p, title, 16);
            var plate = new Rectangle((int)(frame.X + 15 * U), r.Y, (int)(wide + 12 * U), (int)(18 * U));
            p.Fill(plate, Inside);
            Say(p, title, new Rectangle((int)(plate.X + 6 * U), plate.Y, plate.Width, plate.Height), 16, UiTheme.Text, centred: false);
        }
        int under = (int)(over + 9 * U);
        return new Rectangle((int)(frame.X + 12 * U), frame.Y + under, (int)(frame.Width - 24 * U), (int)(frame.Height - under - 10 * U));
    }

    // The button's letter in the corner, as the game has it; gives the room it takes.
    private static float Letter(UiPainter p, string letter, Rectangle room, Color color)
    {
        p.Text(letter, room.X, room.Y, color, UiTextSize.Title, 30 * U / p.LineHeight(UiTextSize.Title));
        return 30 * U;
    }

    private static void Cell(UiPainter p, Rectangle cell, ModImage picture, bool on)
    {
        var c = cell.Center;
        int least = Math.Min(cell.Width, cell.Height), side = Whole(least * 0.74f, 16);
        if (on)
        {
            p.Circle(c.ToVector2(), least * 0.5f, Green);
            p.Circle(c.ToVector2(), least * 0.5f - 3 * U, new Color(0x10, 0x38, 0x1C));
        }
        p.Image(picture, 0, new Rectangle(c.X - side / 2, c.Y - side / 2, side, side));
    }

    private static Rectangle Third(Rectangle room, int i, int y, int high, int side) =>
        new(room.X + (2 * i + 1) * room.Width / 6 - side / 2, y + (high - side) / 2, side, side);

    // As many whole pixels a game's pixel as fit.
    private static int Whole(float room, int pixels) => Math.Max(1, (int)(room / pixels)) * pixels;

    // A line of text so many units high, smaller when it would not fit.
    private static void Say(UiPainter p, string text, Rectangle r, float size, Color color, bool centred = true)
    {
        float high = p.LineHeight(UiTextSize.Normal), zoom = size * 1.2f * U / high, wide = p.Measure(text, UiTextSize.Normal).X;
        zoom = Math.Min(zoom, r.Width / Math.Max(1, wide));
        p.Text(text, centred ? r.Center.X - wide * zoom / 2 : r.X, r.Y + (r.Height - high * zoom) / 2, color, UiTextSize.Normal, zoom);
    }

    private static float Wide(UiPainter p, string text, float size) => p.Measure(text, UiTextSize.Normal).X * size * 1.2f * U / p.LineHeight(UiTextSize.Normal);

    private static Rectangle Within(Rectangle r, float by)
    {
        r.Inflate(-(int)by, -(int)by);
        return r;
    }

    // The pictures are the game's own, in the colours it shows now: while it has others loaded (a map), as they were last seen.
    private static readonly Dictionary<string, ModImage> s_kept = new();

    private static ModImage Kept(string name, Func<ModImage> now)
    {
        if (Game.Graphics.IsHudShown || !s_kept.ContainsKey(name))
            s_kept[name] = now();
        return s_kept[name];
    }
}
