using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Classic;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.Host.Panel;
using Triforge.Presentation;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Classic;

/// <summary>
/// The panel beside an NES game's picture, as <see cref="SidePanel"/> beside A Link to the Past's: on the second screen of a device
/// that has two, else under the picture on a phone held upright. The hearts and the counters, the items (touched, they go on B), the map, or
/// the menu the game opens with Start and the achievements (<see cref="PanelMenus"/>).
/// </summary>
internal sealed class ClassicSidePanel
{
    private const int kEvery = 66;                                          // milliseconds between two drawings
    private const float kWide = 620, kPad = 12, kStatus = 64, kTabs = 42;   // (the design's units, as PanelPainter's)

    private readonly IClassicGame _game;
    private readonly List<(Rectangle Box, Action Do)> _touch = new();
    private RenderTarget2D _picture;
    private Texture2D _map;
    private int _mapVersion = -1;
    private readonly MapClouds _clouds = new();
    private readonly MapMarks _marks = new();
    private int _closer = 1;                                                // the map: 1, 2 or 4 times as large as fills the page
    private Vector2 _moved;                                                 // by the finger, from where Link is in the middle
    private Vector2? _drag;
    private Rectangle _mapBox;
    private long _drawn;
    private bool _touched, _fresh;
    private Rectangle _under;

    private readonly PanelMenus _menus;
    private readonly List<TouchPad.FingerState> _fingers = new();   // on the menu, since the game's last frame
    private TouchPad.FingerState _held;
    private Rectangle _menuPlace;                                   // the menu's, in the panel (empty: another page)
    private long _updated;

    public ClassicSidePanel(IClassicGame game)
    {
        _game = game;
        _menus = new PanelMenus(() => new[] { PanelMenus.Start(() => new ClassicStartPage(game)), PanelMenus.Achievements });
    }

    private static Point Second => SettingsStore.General.Display.SecondScreen == SecondScreenMode.Never || SecondScreen.Show == null ? Point.Zero : SecondScreen.Size;

    private static PanelPage Shown
    {
        get => SettingsStore.General.Display.PanelPage;
        set
        {
            if (Shown == value)
                return;
            SettingsStore.General.Display.PanelPage = value;
            SettingsStore.Save();
        }
    }

    // The hearts and the counters are on a panel of that size (as PanelPainter.HasStatus): on every page, but for a menu that needs their room.
    private static bool HasStatus(Point size) => SettingsStore.General.Display.HudOnPanel && (Shown != PanelPage.Menu || Page(size, kStatus + kPad) is var page && (page.IsEmpty || PanelMenus.Fits(page.Size)));

    // Where the page is in a panel of that size, under the tabs and what it has of the hearts and the counters; empty: no room for one.
    private static Rectangle Page(Point size) => Page(size, HasStatus(size) ? kStatus + kPad : 0);

    private static Rectangle Page(Point size, float over)
    {
        float S = size.X / kWide, pad = kPad * S, y = 2 * pad + (kTabs + over) * S;
        return size.Y < (kStatus + kTabs + 160) * S ? Rectangle.Empty : new Rectangle((int)pad, (int)y, (int)(size.X - 2 * pad), (int)(size.Y - pad - y));
    }

    /// <summary>Once an update, after the fingers are read: where the panel is, and what is touched on it.</summary>
    public void Update(Viewport window, int gameWidth, int gameHeight)
    {
        SecondScreen.TakeNotes();
        var second = Second;
        _under = second == Point.Zero && Upright.Is(window.Width, window.Height)
            ? Upright.Parts(window.Width, window.Height, gameWidth, gameHeight).Panel : Rectangle.Empty;
        _menuPlace = _game.Playing && Shown == PanelPage.Menu && _picture != null ? Page(second != Point.Zero ? second : _under.Size) : Rectangle.Empty;
        if (_menuPlace.IsEmpty)
            _menus.Leave();
        bool free = !UiScreens.IsOpen;
        while (SecondScreen.TakeTouch(out var finger))
            if (free && second != Point.Zero)
                Finger(finger);
        if (free && TouchPad.Finger is { } on && (on.Down || on.Released) && _under.Contains(on.Start))
            Finger(on with { At = on.At - _under.Location.ToVector2(), Start = on.Start - _under.Location.ToVector2() });
        if (!free)
        {
            _fingers.Clear();
            _held = default;
        }
    }

    // On the menu, it is the menu's (with the game's next frame); elsewhere what is under it as it comes down.
    private void Finger(TouchPad.FingerState finger)
    {
        if (_menuPlace.Contains(finger.Start))
        {
            var by = _menuPlace.Location.ToVector2();
            _fingers.Add(finger with { At = finger.At - by, Start = finger.Start - by });
        }
        else if (finger.Pressed)
            _drag = !Touch(finger.At.ToPoint()) && Shown == PanelPage.Map && _mapBox.Contains(finger.Start) ? finger.At : null;
        else if (_drag is { } from)
        {
            _moved += finger.At - from;
            _drag = finger.Released ? null : finger.At;
            _touched = true;
        }
    }

    /// <summary>After the game's frames: the menu's update, with the fingers on it.</summary>
    public void AfterFrames()
    {
        long now = Environment.TickCount64;
        double seconds = Math.Min(0.1, (now - _updated) / 1000.0);
        _updated = now;
        if (_menuPlace.IsEmpty)
            return;
        float density = Second != Point.Zero ? SecondScreen.Density : TouchPad.Density;
        for (int i = 0; i < _fingers.Count - 1; i++)
            _menus.Update(0, _fingers[i], density);
        _menus.Update(seconds, _fingers.Count != 0 ? _fingers[^1] : _held, density);
        _menus.TakeChosen();
        _touched |= _fingers.Count != 0 || UiScreens.BesideRuns;
        if (_fingers.Count != 0)
            _held = _fingers[^1] with { Pressed = false, Released = false };
        _fingers.Clear();
    }

    private bool Touch(Point at)
    {
        foreach (var (box, act) in _touch)
            if (box.Contains(at))
            {
                act();
                _touched = true;
                return true;
            }
        return false;
    }

    /// <summary>What it keeps is written.</summary>
    public void Save() => _clouds.Save();

    /// <summary>Before the game's picture: the panel's own drawn again when it is time.</summary>
    public void Prepare(GraphicsDevice gd, SpriteBatch batch)
    {
        var second = Second;
        var size = second != Point.Zero ? second : _under.Size;
        // (one of the two has the hearts and the counters, never both)
        _game.CountersAway = size.X >= 16 && size.Y >= 16 && _game.Playing && HasStatus(size);
        if (size.X < 16 || size.Y < 16)
        {
            _picture?.Dispose();
            _picture = null;
            return;
        }
        long now = Environment.TickCount64;
        bool resized = _picture == null || _picture.Width != size.X || _picture.Height != size.Y || _picture.IsContentLost;
        if (!resized && !_touched && now - _drawn < kEvery)
            return;
        if (!resized && !_menuPlace.IsEmpty && UiScreens.IsOpen)
            return;   // (the same screen may be the one open: the two share what they draw)
        (_drawn, _touched, _fresh) = (now, false, true);
        if (resized)
        {
            _picture?.Dispose();
            _picture = new RenderTarget2D(gd, size.X, size.Y, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        var panel = _game.Panel;
        if (panel?.Map is { } map && (panel.MapVersion != _mapVersion || _map == null))
        {
            if (_map == null || _map.Width != map.Width || _map.Height != map.Height)
            {
                _map?.Dispose();
                _map = new Texture2D(gd, map.Width, map.Height, false, SurfaceFormat.Color);
            }
            _map.SetData(map.Pixels);
            _mapVersion = panel.MapVersion;
        }
        if (Cloudy(panel) || MapMarks.Shown == 1 && panel is { Level: 0, MapX: >= 0 })
            _clouds.Follow(gd, _game, panel);
        try
        {
            gd.SetRenderTarget(_picture);
            gd.Clear(UiTheme.Top);
            UiScreens.PaintPart(batch, gd, p => Draw(p, panel));
            if (panel != null && !_menuPlace.IsEmpty)
                UiScreens.DrawBeside(batch, gd, _menuPlace);
        }
        catch (Exception ex) { GameLog.LogOnce("panel", $"the panel beside the game: {ex.Message}\n{ex.StackTrace}"); }
        finally { WindowPicture.Set(gd); }
    }

    /// <summary>After the game's picture: the panel under it, or on the second screen.</summary>
    public void Show(GraphicsDevice gd, SpriteBatch batch)
    {
        if (_picture == null)
            return;
        if (Second != Point.Zero)
        {
            if (_fresh)
            {
                long from = System.Diagnostics.Stopwatch.GetTimestamp();
                _fresh = !SecondScreen.Show(gd, batch, _picture);
                SecondScreen.Took(System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds, !_fresh);
            }
            return;
        }
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        batch.Draw(_picture, _under, Color.White);
        batch.End();
    }

    // ---------------------------------------------------------------- what it shows

    private void Draw(UiPainter p, ClassicPanel panel)
    {
        _touch.Clear();
        p.S = p.Width / kWide;
        float S = p.S, pad = kPad * S;
        if (panel == null)
        {
            float h = Math.Min(p.Height * 0.4f, 150 * S), wide = p.Logo(0, -2 * h, h);
            p.Logo((p.Width - wide) / 2, (p.Height - h) / 2, h);
            return;
        }
        float status = kStatus * S, y = pad;
        var page = Page(new Point(p.Width, p.Height));
        if (page.IsEmpty)   // (room for the counters only)
        {
            Status(p, new Rectangle((int)pad, (int)((p.Height - status) / 2), (int)(p.Width - 2 * pad), (int)status), panel);
            return;
        }
        float tab = (p.Width - 2 * pad) * 0.28f;   // (the third one wider: a menu's name)
        Tab(p, new Rectangle((int)pad, (int)y, (int)tab, (int)(kTabs * S)), EngineTexts.PanelItems, Shown == PanelPage.Items, () => Shown = PanelPage.Items);
        Tab(p, new Rectangle((int)(pad + tab), (int)y, (int)tab, (int)(kTabs * S)), EngineTexts.PanelMap, Shown == PanelPage.Map, () => Shown = PanelPage.Map);
        Tab(p, new Rectangle((int)(pad + 2 * tab), (int)y, (int)(p.Width - 2 * pad - 2 * tab), (int)(kTabs * S)), _menus.Title, Shown == PanelPage.Menu, () =>
        {
            if (Shown == PanelPage.Menu) _menus.Turn();   // (touched again, the list of the menus)
            Shown = PanelPage.Menu;
        }, more: true);
        if (HasStatus(new Point(p.Width, p.Height)))
            Status(p, new Rectangle((int)pad, (int)(page.Y - pad - status), (int)(p.Width - 2 * pad), (int)status), panel);
        if (Shown == PanelPage.Map) Map(p, page, panel);
        else if (Shown == PanelPage.Items) Items(p, page, panel);   // (a menu is drawn over it: Prepare)
    }

    private void Tab(UiPainter p, Rectangle r, string name, bool on, Action open, bool more = false)
    {
        p.Fill(r, on ? UiTheme.Bar : UiTheme.Row);
        p.TextCentered(name, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, on ? UiTheme.BarText : UiTheme.Dim, UiTextSize.Normal);
        int mark = more ? (int)(6 * p.S) : 0;
        for (int i = 0; i < mark; i++)   // a small triangle: more under it
            p.Fill(new Rectangle((int)(r.Right - 18 * p.S) - mark + i, r.Center.Y - mark / 2 + i, 2 * (mark - i), 1), on ? UiTheme.BarText : UiTheme.Dim);
        _touch.Add((r, open));
    }

    private static readonly Color kHeart = new(228, 60, 48), kNoHeart = new(92, 60, 56), kMagic = new(56, 176, 80), kNoMagic = new(44, 72, 52);

    // A heart of the panel's own, 7 x 6 points: how much of it is full, by halves.
    private static readonly string[] kHeartShape = { ".XX.XX.", "XXXXXXX", "XXXXXXX", ".XXXXX.", "..XXX..", "...X..." };

    private static void Heart(UiPainter p, int x, int y, int point, int halves)
    {
        for (int j = 0; j < kHeartShape.Length; j++)
            for (int i = 0; i < 7; i++)
                if (kHeartShape[j][i] == 'X')
                    p.Fill(new Rectangle(x + i * point, y + j * point, point, point), halves == 2 || halves == 1 && i < 4 ? kHeart : kNoHeart);
    }

    private static void Status(UiPainter p, Rectangle r, ClassicPanel panel)
    {
        float S = p.S;
        var box = new Rectangle(r.X, r.Y, r.Height, r.Height);
        p.Fill(box, UiTheme.Value);
        p.Frame(box, UiTheme.Gold, Math.Max(1, (int)(2 * S)));
        if (panel.Items.FirstOrDefault(i => i.Chosen)?.Picture is { } onB)
            Picture(p, onB, box, 0.72f);

        const int kRow = 8;
        int x0 = box.Right + (int)(14 * S), point = Math.Max(1, (int)(3 * S)), rows = (panel.MostHearts + kRow - 1) / kRow;
        int high = r.Height / 2, top = r.Y + (rows < 2 && panel.MostMagic == 0 ? (r.Height - 6 * point) / 2 : (high - 6 * point) / 2);
        for (int i = 0; i < panel.MostHearts; i++)
        {
            int left = panel.Hearts - i * 256;
            Heart(p, x0 + i % kRow * 8 * point, top + i / kRow * high, point, left >= 128 ? 2 : left > 0 ? 1 : 0);
        }

        if (panel.MostMagic > 0)
        {
            // the magic under the hearts, a bar with a mark at each of its wells
            int wide = kRow * 8 * point - point, tall = 4 * point, by = r.Y + high + (high - tall) / 2, one = wide / kRow;
            p.Fill(new Rectangle(x0, by, one * panel.MostMagic, tall), kNoMagic);
            p.Fill(new Rectangle(x0, by, one * panel.Magic / 256, tall), kMagic);
            for (int i = 1; i < panel.MostMagic; i++)
                p.Fill(new Rectangle(x0 + i * one, by, Math.Max(1, point / 2), tall), UiTheme.Top);
        }

        float cx = x0 + kRow * 8 * point + 18 * S, cw = (r.Right - cx) / 3, line = p.LineHeight(UiTextSize.Large);
        void Counter(int i, ClassicImage mark, string number)
        {
            float x = cx + i * cw, size = 32 * S;
            if (mark != null)
                Picture(p, mark, new Rectangle((int)(x - size / 4), (int)(r.Center.Y - size / 2), (int)size, (int)size), 1);
            p.Text(number, x + size * 0.8f, r.Center.Y - line / 2, UiTheme.Text, UiTextSize.Large);
        }
        Counter(0, panel.RupeePicture, panel.Rupees.ToString());
        Counter(1, panel.BombPicture, panel.Bombs.ToString());
        Counter(2, panel.KeyPicture, panel.AnyKey ? "A" : panel.Keys.ToString());
    }

    internal static void Picture(UiPainter p, ClassicImage image, Rectangle box, float part)
    {
        int times = Math.Max(1, (int)(Math.Min(box.Width, box.Height) * part / image.Height));
        int w = image.Width * times, h = image.Height * times;
        p.Pixels(image.Width, image.Height, image.Pixels, new Rectangle(box.Center.X - w / 2, box.Center.Y - h / 2, w, h));
    }

    private void Items(UiPainter p, Rectangle r, ClassicPanel panel)
    {
        const int kAcross = 4;
        float S = p.S, gap = 6 * S;
        int down = (panel.Items.Count + kAcross - 1) / kAcross;
        float foot = 56 * S, cw = r.Width / (float)kAcross, ch = Math.Min((r.Height - foot) / down, cw);
        float y0 = r.Y + (r.Height - foot - ch * down) / 2;
        for (int i = 0; i < panel.Items.Count; i++)
        {
            var item = panel.Items[i];
            var cell = new Rectangle((int)(r.X + i % kAcross * cw + gap / 2), (int)(y0 + i / kAcross * ch + gap / 2), (int)(cw - gap), (int)(ch - gap));
            p.Fill(cell, item.Chosen ? UiTheme.RowSel : UiTheme.Value);
            p.Frame(cell, item.Chosen ? UiTheme.Gold : UiTheme.PanelLine, Math.Max(1, (int)((item.Chosen ? 3 : 1) * S)));
            if (item.Picture == null)
                continue;
            Picture(p, item.Picture, cell, 0.66f);
            if (item.Count is { } n)
                p.Text(n.ToString(), cell.X + 8 * S, cell.Bottom - p.LineHeight(UiTextSize.Normal) - 4 * S, UiTheme.Text, UiTextSize.Normal);
            if (item.Usable)
                _touch.Add((cell, () => _game.Choose(item.Id)));
        }
        // what is worn or always carried, along the foot, then the pieces of the Triforce
        float size = foot * 0.8f, x = r.X;
        foreach (var g in panel.Gear)
        {
            if (g.Picture != null)
                Picture(p, g.Picture, new Rectangle((int)x, (int)(r.Bottom - size), (int)size, (int)size), 1);
            x += size;
        }
        if (panel.MostCrystals > 0)
        {
            Crystals(p, new Rectangle((int)(r.Right - panel.MostCrystals * 22 * S), (int)(r.Bottom - size), (int)(panel.MostCrystals * 22 * S), (int)size), panel);
            return;
        }
        const int kPieces = 8;
        float side = 22 * S;
        for (int i = 0; i < kPieces; i++)
            Piece(p, r.Right - (kPieces - i - 0.5f) * side, r.Bottom - size * 0.7f, side * 0.86f, i < panel.Triforce ? UiTheme.Gold : UiTheme.PanelLine);
    }

    /// <summary>The palaces' crystals, those set in their statues in colour.</summary>
    internal static void Crystals(UiPainter p, Rectangle r, ClassicPanel panel)
    {
        float one = r.Width / (float)panel.MostCrystals, high = Math.Min(r.Height * 0.8f, one * 1.3f), half = high * 0.32f;
        for (int i = 0; i < panel.MostCrystals; i++)
        {
            bool set = i < panel.Crystals;
            float x = r.X + (i + 0.5f) * one, y = r.Center.Y - high / 2;
            for (int j = 0; j < (int)high; j++)
            {
                float at = j / high, w = half * (at < 0.3f ? at / 0.3f : at > 0.7f ? (1 - at) / 0.3f : 1);
                p.Fill(new Rectangle((int)(x - w), (int)y + j, Math.Max(1, (int)w), 1), set ? new Color(232, 112, 96) : UiTheme.PanelLine);
                p.Fill(new Rectangle((int)x, (int)y + j, Math.Max(1, (int)w), 1), set ? new Color(184, 48, 56) : UiTheme.PanelLine);
            }
        }
    }

    // One of the Triforce's pieces: a triangle, its top at (x, y).
    private static void Piece(UiPainter p, float x, float y, float side, Color color)
    {
        int high = (int)(side * 0.866f);
        for (int i = 0; i < high; i++)
        {
            int half = (int)MathF.Round((i + 1f) / high * side / 2);
            p.Fill(new Rectangle((int)x - half, (int)y + i, 2 * half, 1), color);
        }
    }

    private static bool Cloudy(ClassicPanel panel) => SettingsStore.General.Effects.FogOfWar && panel is { Level: 0, MapX: >= 0 };

    private void Map(UiPainter p, Rectangle r, ClassicPanel panel)
    {
        p.Fill(r, UiTheme.BarBack);
        _mapBox = r;
        if (_map == null)
            return;
        // (outside, as large as fills the page or larger: what is longer than it follows the player, or the finger)
        float scale = panel.Level != 0 ? Math.Min(r.Width / (float)_map.Width, r.Height / (float)_map.Height)
            : Math.Max(r.Width / (float)_map.Width, r.Height / (float)_map.Height) * _closer;
        var shown = new Rectangle(0, 0, (int)(_map.Width * scale), (int)(_map.Height * scale));
        // (how far the finger moved it stops at the map's edge)
        int Along(int all, int room, float at, ref float moved)
        {
            if (all <= room)
                return (room - all) / 2;
            float link = Math.Clamp(room / 2f - at * all, room - all, 0), there = Math.Clamp(link + moved, room - all, 0);
            moved = there - link;
            return (int)there;
        }
        shown.Offset(r.X + Along(shown.Width, r.Width, panel.MapX, ref _moved.X), r.Y + Along(shown.Height, r.Height, panel.MapY, ref _moved.Y));
        p.Clip(r);
        p.Picture(_map, shown);
        if (Cloudy(panel) && _clouds.Texture != null)
            p.Picture(_clouds.Texture, shown, over: true);
        p.Frame(shown, UiTheme.PanelLine, Math.Max(1, (int)p.S));
        _marks.Draw(p, r, shown, panel, _clouds, _touch);
        if (panel.MapX < 0)
        {
            p.Clip(null);
            return;
        }
        var at = new Vector2(shown.X + panel.MapX * shown.Width, shown.Y + panel.MapY * shown.Height);
        p.Disc(at, 9 * p.S, UiTheme.Value);
        p.Disc(at, 6 * p.S, UiTheme.RingColor);
        p.Clip(null);
        if (panel.Level != 0)
            return;
        var closer = new Rectangle((int)(r.Right - 62 * p.S), (int)(r.Y + 8 * p.S), (int)(54 * p.S), (int)(32 * p.S));
        p.Fill(closer, UiTheme.Bar);
        p.TextCentered($"{_closer}x", closer.Center.X, closer.Y + (closer.Height - p.LineHeight(UiTextSize.Normal)) / 2, UiTheme.BarText, UiTextSize.Normal);
        _touch.Add((closer, () => (_closer, _moved) = (_closer == 4 ? 1 : _closer * 2, Vector2.Zero)));
    }
}
