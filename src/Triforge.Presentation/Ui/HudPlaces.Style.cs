using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The HUD laid out in another way (the options' HUD layout), with the game's own pictures: the hearts at the left without
/// their word, the magic's bar lying under them (<see cref="HudView"/>), the item at the right; the counters between them, or
/// at the picture's foot. The mods' additions go where the part they were made for went.
/// </summary>
internal static partial class HudPlaces
{
    private const int kFoot = 16, kApartTop = 8;   // from the picture's foot to the counters; between what is side by side at the top
    private static readonly Rectangle kBar = new(5, 5, 41, 15);   // what is seen of the lying bar in its tiles

    /// <summary>The layout in force: Parallel Worlds has its own.</summary>
    internal static HudStyle Style => Hud.StatusIsHigh ? HudStyle.Original : Set.HudStyle;

    /// <summary>The HUD is laid out in another way than the game's.</summary>
    internal static bool IsStyled => Style != HudStyle.Original;

    private enum Group { Hearts, Bar, Item, Counters, Floor, Middle, UnderHearts }

    private static readonly HudSpot[] s_styled = new HudSpot[Enum.GetValues<Group>().Length];
    private static (HudStyle, float, (Rectangle, int, int), int, bool Edges, bool Touch, int Rows, Rectangle, Rectangle, Rectangle) s_styledFor;

    private static Rectangle Hearts => BoxOf(HudPiece.Life) is { IsEmpty: false } b ? new Rectangle(b.X + 1, b.Y, Math.Clamp(HeartCount, 1, b.Width / 8) * 8 - 1, HeartRows * 8) : Rectangle.Empty;

    private static int HeartCount => ExtStats.On ? (ExtStats.MaxHealth + 7) / 8 : Ram.link_health_capacity / 8;

    // (past the game's twenty, more rows of them: the engine's own pictures)
    private static int HeartRows => BoxOf(HudPiece.Life) is { IsEmpty: false } b ? Math.Clamp((HeartCount + b.Width / 8 - 1) / (b.Width / 8), 1, 10) : 0;

    private static Rectangle Counters => Ram.link_num_keys != 0xff
        ? SeenOf(HudPiece.Rupees, HudPiece.Bombs, HudPiece.Arrows, HudPiece.Keys) : SeenOf(HudPiece.Rupees, HudPiece.Bombs, HudPiece.Arrows);

    // What is side by side at the picture's top, as wide as the game has it; not what the player put elsewhere.
    private static int TopWidth()
    {
        int wide = 0;
        void Add(HudPiece of, Rectangle box)
        {
            if (!box.IsEmpty && !Own.ContainsKey(of.ToString()))
                wide += box.Width + (wide != 0 ? kApartTop : 0);
        }
        Add(HudPiece.Life, Hearts);
        Add(HudPiece.ItemBox, SeenOf(HudPiece.ItemBox));
        if (Style == HudStyle.HeartsLeft)
            Add(HudPiece.Rupees, Counters);
        return wide;
    }

    private static float StyledSize(float asked) => Math.Clamp((256 + 2 * Math.Min(Side, (View.Width - 256) / 2) - 2 * kLeast) / (float)Math.Max(1, TopWidth()), 1, asked);

    private static HudSpot Styled(HudPiece piece) => Styled(piece switch
    {
        HudPiece.Life => Group.Hearts, HudPiece.Magic => Group.Bar, HudPiece.ItemBox => Group.Item, HudPiece.Floor => Group.Floor, _ => Group.Counters,
    });

    private static HudSpot Styled(Group group)
    {
        float size = Size;
        bool touch = TouchPad.Shown && TouchPad.Column == 0;
        Rectangle hearts = Hearts, item = SeenOf(HudPiece.ItemBox), counters = Counters;
        var now = (Style, size, View, Side, Set.HudAtEdges, touch, HeartRows, hearts, item, counters);
        if (s_buttonsMoved || s_styledFor != now)
        {
            s_buttonsMoved = false;
            s_styledFor = now;
            LayOut(size, hearts, item, counters, touch ? TouchPad.Parts().Select(p => p.Box).ToList() : new List<Rectangle>());
        }
        return s_styled[(int)group];
    }

    private static void LayOut(float size, Rectangle hearts, Rectangle item, Rectangle counters, List<Rectangle> buttons)
    {
        var pic = Picture;
        float wide = Set.HudAtEdges ? pic.Width : Math.Clamp(256 * size, 256, pic.Width);
        float left = 128 - wide / 2, right = 128 + wide / 2, top = kTop * Math.Min(1, size);
        float margin = Math.Clamp((wide - TopWidth() * size) / 2, Math.Min(kLeast, kMargin * size), kMargin * Math.Min(1, size));
        float Even(float v) => size == 1 ? MathF.Round(v) : v;
        HudSpot At(float x, float y, Rectangle seen) => new(size, Even(x) - seen.X * size, Even(y) - seen.Y * size);
        // (a touch screen's buttons: further into the picture, never under one)
        HudSpot Clear(HudSpot spot, Rectangle seen, int step)
        {
            for (int n = 0; n < pic.Width / 2 && OnButton(buttons, seen, spot); n++)
                spot = spot with { X = spot.X + step };
            return spot;
        }

        var bar = BoxOf(HudPiece.Magic) is { IsEmpty: false } b ? new Rectangle(b.X + kBar.X, b.Y + kBar.Y, kBar.Width + b.Width - 48, kBar.Height) : Rectangle.Empty;
        var atHearts = Clear(At(left + margin, top, hearts), hearts, 1);
        float under = top + (hearts.IsEmpty ? 0 : hearts.Height * size + 3 * size);
        var atBar = Clear(At(left + margin, under, bar), bar, 1);
        if (!bar.IsEmpty)
            under += (bar.Height + 2) * size;
        var atItem = Clear(At(right - margin - item.Width * size, top, item), item, -1);

        // between the hearts and the item, as far from the one as from the other
        float from = hearts.IsEmpty ? left + margin : hearts.Right * size + atHearts.X, to = item.IsEmpty ? right - margin : item.X * size + atItem.X;
        var between = At(from + (to - from - counters.Width * size) / 2, top, counters);
        var atCounters = Style == HudStyle.HeartsLeft ? between
            : Clear(At(left + margin, pic.Bottom - kFoot * Math.Min(1, size) - counters.Height * size, counters), counters, 1);
        var floor = BoxOf(HudPiece.Floor);

        s_styled[(int)Group.Hearts] = atHearts;
        s_styled[(int)Group.Bar] = atBar;
        s_styled[(int)Group.Item] = atItem;
        s_styled[(int)Group.Counters] = atCounters;
        s_styled[(int)Group.Floor] = At(to - (floor.Width + 2) * size, top + 17 * size, floor);
        s_styled[(int)Group.Middle] = between;
        s_styled[(int)Group.UnderHearts] = new(size, atHearts.X, under - 39 * size);   // (39: where the game's two rows of hearts end)
    }

    // What a mod draws, made for the game's own layout: under the item it goes with it, under the counters in the middle still,
    // under the hearts below the bar that lies there now. It stays in the picture.
    private static HudSpot Styled(Rectangle usual, float size)
    {
        if (usual.IsEmpty)
            return Styled(Group.Middle);
        bool left = usual.Center.X < kCounters, middle = usual.Center.X < Math.Max(kHearts, BoxOf(HudPiece.Life).X);
        var spot = Styled(left ? Group.Item : middle ? Group.Middle : Group.UnderHearts);
        var pic = Picture;
        return spot with { X = Within(usual.X, usual.Right, size, spot.X, pic.X + kLeast, pic.Right - kLeast) };
    }
}
