using System;
using System.Collections.Generic;
using Triforge.Modding;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>A part of the game's HUD (<see cref="HudDrawings.SetPart"/>).</summary>
public enum HudPart { MagicMeter, ItemBox, Rupees, Bombs, Arrows, Keys, Life }

/// <summary>What fills the magic meter: the game's green, or another of the HUD's colors (<see cref="HudDrawings.MagicColor"/>).</summary>
public enum MagicMeterColor { Green, Blue, Red, Yellow, Orange }

/// <summary>The color of Link's hearts (<see cref="HudDrawings.HeartColor"/>): the game's red, or another of the HUD's.</summary>
public enum HeartColor { Red, Blue, Green, Yellow }

/// <summary>The arrows' picture over their number (<see cref="HudDrawings.ArrowsPicture"/>): the game's by Link's bow, or another.</summary>
public enum HudArrows { ByBow, None, Wooden, Silver }

/// <summary>
/// Drawings in HD over the game's picture while the game runs (notifications, trackers, a compass...):
/// the function is called at every picture drawn, with a <see cref="Presentation.Ui.UiPainter"/> at the window's size
/// (<see cref="Presentation.Ui.UiPainter.GameView"/>, <see cref="Presentation.Ui.UiPainter.GamePoint"/> to place things by the game's view). Not
/// called while a screen is open. Keep the state in the mod's frame updates; the drawing only shows it (it may run
/// several times per game frame, or less). A drawing that throws is logged and taken away.
/// </summary>
public sealed partial class HudDrawings
{
    /// <summary>The one HudDrawings (<c>Game</c> gives it).</summary>
    internal static readonly HudDrawings Instance = new();

    private HudDrawings() { }

    /// <summary>
    /// Draws over the game's HUD in HD each picture (the game paused or not), as the mod draws it. The player can move it (the
    /// options' Move the HUD), under the mod's name: all it draws then shows there, by itself. With a name of its own:
    /// <see cref="Add(string, string, Action{UiPainter})"/>; never moved: <see cref="AddFixed"/>.
    /// </summary>
    public void Add(Action<UiPainter> draw) => UiScreens.AddHud(draw ?? throw new ArgumentNullException(nameof(draw)));

    /// <summary>
    /// The same under a name of its own among the parts the player moves: a drawing for each thing to be moved apart.
    /// </summary>
    /// <param name="id">Its name in the player's settings, never another one after: letters, digits, dots ("MyMod.Compass").</param>
    /// <param name="name">Its name as the player reads it.</param>
    /// <param name="draw">What draws it; it draws at the usual place, moved by the player or not (<see cref="UiPainter.Moved"/>).</param>
    public ModHudPart Add(string id, string name, Action<UiPainter> draw) => new(id, name, draw ?? throw new ArgumentNullException(nameof(draw)));

    /// <summary>
    /// The same for what is no part of the HUD, that the player does not move: a mark on something in the world, a darkness, a message in the middle.
    /// Several players on a split screen: called for each view, the painter's window being that view, and <see cref="WorldRegistry.View"/> what it shows.
    /// </summary>
    public void AddFixed(Action<UiPainter> draw) => UiScreens.AddHud(draw ?? throw new ArgumentNullException(nameof(draw)), isFixed: true);

    /// <summary>
    /// Draws in HD into the game's picture itself: over the world and all its HD effects, under the game's HUD, its texts, its
    /// menus and what the mods draw with <see cref="GraphicsRegistry.DrawHud"/>, which stay as they are. For what belongs to the
    /// place Link is in: a darkness with lights in it, a fog, a mark on the ground. It fades out and in with the game's picture,
    /// stays under the black round Link as a door closes on him, and shows while a screen is open. Not called over the maps
    /// (a dungeon's, or the world's, which it leaves softly as that map opens), and never moved by the player. Many colors at
    /// once: <see cref="UiPainter.Veil"/>. Where things are: <see cref="WorldRegistry.PointOn"/>.
    /// <code>
    /// using Microsoft.Xna.Framework;
    ///
    /// Game.Ui.Hud.AddUnder(p =&gt;   // indoors, dark but around Link
    /// {
    ///     if (!Game.World.IsIndoors) return;
    ///     int w = p.GameView.Width / 16, h = p.GameView.Height / 16;
    ///     var dark = new Color[w * h];
    ///     var (x, y) = Game.Link.ShownAt;
    ///     var light = Game.World.PointOn(p, x + 8, y + 12);
    ///     for (int i = 0; i &lt; dark.Length; i++)
    ///     {
    ///         var at = new Vector2(i % w + 0.5f, i / w + 0.5f) * 16;
    ///         dark[i] = Color.Black * Math.Clamp(Vector2.Distance(at, light) / (60 * p.GameScale) - 0.3f, 0, 0.8f);
    ///     }
    ///     p.Veil(w, h, dark, p.GameView);
    /// });
    /// </code>
    /// </summary>
    public void AddUnder(Action<UiPainter> draw) => UiScreens.AddUnder(draw ?? throw new ArgumentNullException(nameof(draw)));

    /// <summary>
    /// Where the game has a part of its HUD, in its 8-pixel tiles (32 a row, 5 rows; the magic meter a sixth). Where it shows
    /// now, moved by the player or not: <see cref="PlaceOf"/>.
    /// </summary>
    public static (int X, int Y, int Width, int Height) PartArea(HudPart part) => part switch
    {
        _ when Hud.StatusIsHigh => Hud.PieceTiles((HudPiece)part),   // (Parallel Worlds)
        HudPart.MagicMeter => (2, 0, 3, 6),
        HudPart.ItemBox => (5, 0, 3, 4),
        HudPart.Rupees => (8, 0, 3, 2),
        HudPart.Bombs => (12, 0, 2, 2),
        HudPart.Arrows => (15, 0, 2, 2),
        HudPart.Keys => (18, 0, 1, 2),
        _ => (20, 0, 10, 3),
    };

    private readonly Dictionary<HudPart, (int Dx, int Dy, bool Hidden)> _parts = new();

    /// <summary>A part of the game's HUD moved by (dx, dy) tiles (8 pixels), or hidden; (0, 0, false): where the game has it.</summary>
    public void SetPart(HudPart part, int dx, int dy, bool hidden)
    {
        if (dx == 0 && dy == 0 && !hidden) _parts.Remove(part); else _parts[part] = (dx, dy, hidden);
        LayOut();
    }

    /// <summary>Where a part of the game's HUD was put: moved by (Dx, Dy) tiles, or hidden.</summary>
    internal (int Dx, int Dy, bool Hidden) PartMoved(HudPart part) => _parts.GetValueOrDefault(part);

    private bool _away;

    /// <summary>The whole HUD, the game's and the mods' drawings the player can move, not shown (a scene).</summary>
    internal bool IsAway
    {
        get => _away;
        set
        {
            if (_away == value)
                return;
            _away = UiScreens.HudAway = value;
            LayOut();
        }
    }

    private void LayOut() => ModHost.Menus.HudLayout = !_away && _parts.Count == 0 && _blank.Count == 0 && _magic == MagicMeterColor.Green && _hearts == HeartColor.Red && _arrows == HudArrows.ByBow ? null : Layout;

    private readonly HashSet<HudPart> _blank = new();
    private MagicMeterColor _magic;

    /// <summary>
    /// The number of a counter (rupees, bombs, arrows, keys) or the word over the hearts (<see cref="HudPart.Life"/>) left
    /// blank while its picture stays: a mod draws its own there (<see cref="NumberAt"/>, <see cref="GraphicsRegistry.DrawHud"/>).
    /// </summary>
    public void HideNumber(HudPart part, bool hidden)
    {
        if (hidden ? _blank.Add(part) : _blank.Remove(part))
            LayOut();
    }

    /// <summary>The color of what fills the magic meter (the game's: green).</summary>
    public MagicMeterColor MagicColor
    {
        get => _magic;
        set
        {
            if (_magic == value)
                return;
            _magic = value;
            LayOut();
        }
    }

    private HeartColor _hearts;

    /// <summary>The color of Link's hearts at the top of the screen (the game's: red); on the file select: <see cref="FileHeartColor"/>.</summary>
    public HeartColor HeartColor
    {
        get => _hearts;
        set
        {
            if (_hearts == value)
                return;
            _hearts = value;
            LayOut();
        }
    }

    private Func<int, HeartColor> _fileHearts;

    /// <summary>The color of the hearts of game file 1-3 on the file select. Null: the game's red for all.</summary>
    public Func<int, HeartColor> FileHeartColor
    {
        get => _fileHearts;
        set
        {
            _fileHearts = value;
            ModHost.Menus.FileHeartPalette = value == null ? null : file => value(file) switch { HeartColor.Blue => 3, HeartColor.Green => 6, HeartColor.Yellow => 2, _ => -1 };
        }
    }

    private HudArrows _arrows;

    /// <summary>The arrows' picture over their number (the game's: silver with the silver bow, else wooden).</summary>
    public HudArrows ArrowsPicture
    {
        get => _arrows;
        set
        {
            if (_arrows == value)
                return;
            _arrows = value;
            LayOut();
        }
    }

    /// <summary>
    /// Where the number of a counter begins now (rupees, bombs, arrows, keys), or the word over the hearts, for
    /// <see cref="GraphicsRegistry.DrawHud"/>: 8 pixels a digit; it moves right when Link carries a thousand rupees.
    /// </summary>
    public (int X, int Y) NumberAt(HudPart part)
    {
        var (x, y, _, _) = Number(part);
        var (dx, dy, _) = _parts.GetValueOrDefault(part);
        return ((x + dx) * 8, (y + dy + 2) * 8);
    }

    // the tiles of a counter's number, or of the word over the hearts
    private static (int X, int Y, int Width, int Height) Number(HudPart part) => part switch
    {
        _ when Hud.StatusIsHigh => part switch   // (Parallel Worlds: the bombs and arrows are counted in the item's box; no word over the hearts)
        {
            HudPart.Rupees => (4, 22, 4, 2), HudPart.Keys => (4, 20, 1, 2),
            HudPart.Bombs when Ram.hud_cur_item == 4 => (26, 3, 2, 1), HudPart.Arrows when Ram.hud_cur_item == 1 => (26, 3, 2, 1),
            _ => (0, 0, 0, 0),
        },
        HudPart.Rupees => (Hud.NumberColumn(0), 1, Hud.NumberColumn(1) - Hud.NumberColumn(0) - 1, 1),
        HudPart.Bombs => (Hud.NumberColumn(1), 1, 2, 1),
        HudPart.Arrows => (Hud.NumberColumn(2), 1, 2, 1),
        HudPart.Keys => (Hud.NumberColumn(3), 1, 1, 1),
        HudPart.Life => (Hud.NumberColumn(3) + 1, 0, 32 - Hud.NumberColumn(3) - 1, 1),
        _ => (0, 0, 0, 0),
    };

    /// <summary>The game's HUD as the game lays it out again.</summary>
    public void ResetParts() { _parts.Clear(); LayOut(); }

    private void Layout(ushort[] t)
    {
        bool high = Hud.StatusIsHigh;
        bool In(int x, int y) => x >= 0 && x < 32 && y >= 0 && (y < (high ? t.Length / 32 : 5) || y == 5 && x < 5);
        if (_away)
        {
            for (int i = 0; i < t.Length; i++)
                if (In(i % 32, i / 32))
                    t[i] = 0x207f;
            return;
        }
        foreach (var part in _blank)
        {
            var (x0, y0, w, h) = Number(part);
            for (int x = x0; x < x0 + w; x++)
                for (int y = y0; y < y0 + h; y++)
                    t[y * 32 + x] = 0x207f;
        }
        if (_magic != MagicMeterColor.Green)   // (the palette of the meter's four tiles)
            for (int i = 0; i < (high ? 16 : 4); i++)
            {
                int at = high ? (2 + i / 8) * 32 + 4 + i % 8 : (1 + i) * 32 + 3;
                if (high)
                    t[at] = (ushort)(t[at] & ~0x1c00 | (_magic switch { MagicMeterColor.Blue => 3, MagicMeterColor.Red => 1, MagicMeterColor.Yellow => 2, _ => 0 }) << 10);
                else
                    t[at] = (ushort)(t[at] & (_magic switch { MagicMeterColor.Blue => 0xefff, MagicMeterColor.Red => 0xe7ff, MagicMeterColor.Yellow => 0xebff, _ => 0xe3ff }));
            }
        if (_hearts != HeartColor.Red)   // (the hearts' tiles, whole, half and empty)
            for (int i = high ? 0 : 32; i < (high ? 2 : 4) * 32; i++)
                if ((high ? i % 32 < 18 : i % 32 >= 18) && (t[i] & 0x3ff) is >= 0xa0 and <= 0xa4)
                    t[i] = (ushort)(t[i] & ~0x1c00 | (_hearts switch { HeartColor.Blue => 3, HeartColor.Green => 7, _ => 2 }) << 10);
        if (_arrows != HudArrows.ByBow && !high)   // (that display has no picture of them)
            (t[Hud.ArrowsPictureColumn], t[Hud.ArrowsPictureColumn + 1]) = _arrows switch
            {
                HudArrows.Silver => ((ushort)0x2486, (ushort)0x2487), HudArrows.Wooden => ((ushort)0x20a7, (ushort)0x20a9), _ => ((ushort)0x207f, (ushort)0x207f),
            };
        var old = (ushort[])t.Clone();
        foreach (var (part, _) in _parts)
        {
            var (x0, y0, w, h) = PartArea(part);
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    if (In(x, y)) t[y * 32 + x] = 0x207f;
        }
        foreach (var (part, (dx, dy, hidden)) in _parts)
        {
            if (hidden) continue;
            var (x0, y0, w, h) = PartArea(part);
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    if (In(x, y) && In(x + dx, y + dy)) t[(y + dy) * 32 + x + dx] = old[y * 32 + x];
        }
    }

    /// <summary>The HUD's small key icon left blank (as the game leaves it with no key), the count kept: a
    /// mod draws its own key there (Extended+'s celestial keys in the tower). Set it again each frame it is wanted.</summary>
    public bool HideGameKeyIcon { get => ModHost.Menus.HideHudKeyIcon; set => ModHost.Menus.HideHudKeyIcon = value; }

    /// <summary>The item menu's big key (the dungeon items' box, its tile (28, 27)) not drawn while set, the
    /// mod drawing its own there; it is drawn as the menu opens (set it before Start is pressed).</summary>
    public bool HideGameMenuBigKey { get => ModHost.Menus.HideMenuBigKey; set => ModHost.Menus.HideMenuBigKey = value; }
}
