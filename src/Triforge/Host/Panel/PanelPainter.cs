using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Api;
using Triforge.Engine.Settings;
using Triforge.Host.Rendering;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Host.Panel;

/// <summary>
/// What the panel beside the game shows (<see cref="SidePanel"/>), whatever its shape: the item on Y, the hearts, the magic and
/// the counters along its top; under them, where there is room, the game's own item menu, or the map chosen in the options.
/// </summary>
internal sealed partial class PanelPainter
{
    // The panel's design is this wide; the rest in the same units (p.S pixels each).
    private const float kWide = 620, kPad = 12, kStatus = 64, kTabs = 42, kLeast = 110;

    private readonly List<(Rectangle Box, Action Do)> _touch = new();

    // How near the map is: 0 the whole world, 1 as wide as the page round Link, then half as near again each time.
    private const int kNearest = 5;
    private static int Near
    {
        get => Math.Clamp(SettingsStore.General.Display.PanelMapZoom, 0, kNearest);
        set
        {
            SettingsStore.General.Display.PanelMapZoom = Math.Clamp(value, 0, kNearest);
            SettingsStore.Save();
        }
    }

    // Between two of these the map glides, in kGlide milliseconds.
    private const float kGlide = 280;
    private float _near = -1, _nearFrom, _nearTo;   // (as shown now; -1: not shown yet)
    private long _nearSince;

    /// <summary>The map is on its way to another zoom.</summary>
    public bool Zooming { get; private set; }

    private bool _pinching;   // two fingers are on the world's map

    /// <summary>Two fingers on a map: the world's goes with them, then on to the nearest of its zooms; a dungeon's goes nearer or
    /// away, or shows the next floor. False: not for them.</summary>
    public bool Take(TouchPad.FingerState finger, Gesture two)
    {
        if (!two.Two)
        {
            EndPinch();
            return _onPlan.Contains(finger.Start) && _planNear > 1 && DragPlan(finger);
        }
        if (_onPlan.Contains(finger.Start))
        {
            if (two.Floor != 0 && _nextFloor?.Invoke(two.Floor) is int floor)
                _floor = floor;
            if (two.Moves)
            {
                float near = Math.Clamp(_planNear * two.By, 1, kPlanNearest), by = near / _planNear;
                var middle = _onPlan.Center.ToVector2();
                (_planNear, _planBy) = (near, two.To - middle - (two.From - middle - _planBy) * by);
            }
            _planHeld = null;
            return true;
        }
        if (_near < 0 || PanelMaps.InDungeon != null || !_world.Contains(finger.Start))
            return false;
        if (finger.Down)
        {
            _pinching = true;
            _near = Math.Clamp(_near + MathF.Log(two.By) / MathF.Log(1.5f), 0, kNearest);
        }
        else
            EndPinch();
        return true;
    }

    public void EndPinch()
    {
        if (!_pinching)
            return;
        (_pinching, _nearTo) = (false, -1);   // (glides from where it was left)
        if (_near >= 0)
            Near = (int)MathF.Round(_near);
    }

    // The dungeon's plan: how near it is, how far it was moved, and where (empty: not shown).
    private const float kPlanNearest = 4;
    private float _planNear = 1;
    private Vector2 _planBy;
    private Vector2? _planHeld;
    private Rectangle _onPlan;
    private Func<int, int?> _nextFloor;

    private bool DragPlan(TouchPad.FingerState finger)
    {
        if (_planHeld is { } from && finger.Down && !finger.Pressed)
            _planBy += finger.At - from;
        _planHeld = finger.Down ? finger.At : null;
        return true;
    }

    private Rectangle _world;   // where the world's map is, in the panel

    private void Glide(bool shown)
    {
        if (shown && _near >= 0 && _pinching)
        {
            Zooming = true;
            return;
        }
        if (!shown || _near < 0)
            (_near, _nearFrom, _nearTo) = (shown ? Near : -1, Near, Near);
        else if (Near != _nearTo)
            (_nearFrom, _nearTo, _nearSince) = (_near, Near, Environment.TickCount64);
        float left = Math.Clamp(1 - (Environment.TickCount64 - _nearSince) / kGlide, 0, 1);
        if (shown)
            _near = _nearTo + (_nearFrom - _nearTo) * left * left * left;
        Zooming = shown && _near != _nearTo;
    }

    // The pages of the mods that follow the fingers themselves, and the one these came down on.
    private readonly List<(Rectangle Place, Action<Api.LowerScreenFingers> Does)> _pages = new();
    private bool _onPage;

    /// <summary>A mod's page asked to be drawn again at once.</summary>
    public bool PageMoves { get; private set; }

    /// <summary>The fingers on a page of a mod's that follows them; false: they are not on one, or a box there took them.</summary>
    public bool Give(TouchPad.FingerState finger, Gesture two)
    {
        if (finger.Pressed)
            _onPage = !_touch.Exists(t => t.Box.Contains(finger.At));
        if (!_onPage || !finger.Down && !finger.Released)
            return false;
        int page = _pages.FindLastIndex(x => x.Place.Contains(finger.Start));
        if (page < 0)
            return false;
        _pages[page].Does(new(finger.At, finger.Down, finger.Released && !finger.Moved, two.Two, two.By, two.From, two.To, two.Floor));
        return true;
    }

    /// <summary>The third page: a mod's menu.</summary>
    public PanelMenus Menus { get; } = new();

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

    /// <summary>Where the menu is in a panel of that size (empty: another page shows, or there is no room for one).</summary>
    public static Rectangle MenuPlace(Point size) => Shown == PanelPage.Menu ? Page(size) : Rectangle.Empty;

    /// <summary>A panel of that size shows the hearts and the counters: not when the player has them on the game's picture (Show the HUD on:
    /// Upper screen), nor where the menu needs their room (the game's picture has them then too).</summary>
    public static bool HasStatus(Point size) => SettingsStore.General.Display.HudOnPanel && (Shown != PanelPage.Menu || Page(size, kStatus + kPad) is var page && (page.IsEmpty || PanelMenus.Fits(page.Size)));

    /// <summary>The hearts and the counters fit in a panel of that size.</summary>
    public static bool Fits(Point size) => size.X > 0 && size.Y >= (kStatus + kPad) * size.X / kWide;

    /// <summary>Touched there (the panel's pixels): true when it did something.</summary>
    public bool Touch(Point at)
    {
        foreach (var (box, act) in _touch)
            if (box.Contains(at))
            {
                act();
                return true;
            }
        return false;
    }

    // The page under the tabs, in a panel of that size; empty: no room for one.
    private static Rectangle Page(Point size) => Page(size, HasStatus(size) ? kStatus + kPad : 0);

    // (over: what the hearts and the counters take, under the tabs)
    private static Rectangle Page(Point size, float over)
    {
        float S = size.X / kWide, pad = kPad * S;
        if (size.Y - kStatus * S - 3 * pad < kLeast * S)
            return Rectangle.Empty;
        float y = over * S + pad + (kTabs + kPad * 0.75f) * S;
        return new Rectangle((int)pad, (int)y, (int)(size.X - 2 * pad), (int)(size.Y - pad - y));
    }

    /// <summary>The view of the Real world map or the Parchment the next drawing wants (null: none), drawn before it.</summary>
    public PanelMapView? MapWanted(Point size, bool playing)
    {
        var page = _world = Page(size);
        bool own = Api.LowerScreen.Instance.Map.IsReplaced;
        Glide(playing && Shown == PanelPage.Map && !page.IsEmpty && !own);
        if (!playing || own || Shown != PanelPage.Map || page.IsEmpty || Config.Instance.WorldMap < 2 || PanelMaps.InDungeon != null)
            return null;
        var (dark, at) = PanelMaps.Link();
        return PanelMapView.Of(page.Size, dark, at ?? (PanelMaps.WorldSide / 2, PanelMaps.WorldSide / 2), _near);
    }

    /// <summary>Draws the panel, over <paramref name="ground"/> where it shows the map <see cref="MapWanted"/> asked for.</summary>
    public void Draw(UiPainter p, bool playing, PanelMapView? view, Texture2D ground)
    {
        _touch.Clear();
        _pages.Clear();
        PageMoves = false;
        _onPlan = Rectangle.Empty;
        p.S = p.Width / kWide;
        float S = p.S, pad = kPad * S;
        var page = Page(new Point(p.Width, p.Height));
        bool alone = page.IsEmpty, has = HasStatus(new Point(p.Width, p.Height));
        if (!playing || alone && !has)
        {
            float h = Math.Min(p.Height * 0.4f, 150 * S), wide = p.Logo(0, -2 * h, h);
            p.Logo((p.Width - wide) / 2, (p.Height - h) / 2, h);
            TrialStamp.OnPanel(p, (p.Height + h) / 2 + kPad * S);
            return;
        }
        float status = kStatus * S;
        var lower = Api.LowerScreen.Instance;
        void Touched(Rectangle box, Action act) => _touch.Add((box, act));
        void Fingers(Rectangle box, Action<Api.LowerScreenFingers> act) => _pages.Add((box, act));
        void Again() => PageMoves = true;
        if (has)
        {
            var at = new Rectangle((int)pad, (int)(alone ? (p.Height - status) / 2 : pad + (kTabs + kPad * 0.75f) * S), (int)(p.Width - 2 * pad), (int)status);
            if (!lower.Status.Draw(p, at, Touched, Fingers, Again))
                Status(p, at);
        }
        if (alone)
            return;
        // (the tabs above all, so that they stay where they are from one page to the next)
        float y = pad, tab = (p.Width - 2 * pad) * 0.28f;   // (the third one wider: a mod's name for its menu)
        Tab(p, new Rectangle((int)pad, (int)y, (int)tab, (int)(kTabs * S)), lower.Items.Title ?? EngineTexts.PanelItems, Shown == PanelPage.Items, () => Shown = PanelPage.Items);
        Tab(p, new Rectangle((int)(pad + tab), (int)y, (int)tab, (int)(kTabs * S)), lower.Map.Title ?? EngineTexts.PanelMap, Shown == PanelPage.Map, () => Shown = PanelPage.Map);
        // (touched again, the list of the menus)
        Tab(p, new Rectangle((int)(pad + 2 * tab), (int)y, (int)(p.Width - 2 * pad - 2 * tab), (int)(kTabs * S)), Menus.Title, Shown == PanelPage.Menu, () =>
        {
            if (Shown == PanelPage.Menu) Menus.Turn();
            Shown = PanelPage.Menu;
        }, more: true);
        if (Shown == PanelPage.Map && lower.Map.Draw(p, page, Touched, Fingers, Again) || Shown == PanelPage.Items && lower.Items.Draw(p, page, Touched, Fingers, Again)) return;
        if (Shown == PanelPage.Map) Map(p, page, ground != null ? view : null, ground);
        else if (Shown == PanelPage.Items) PanelItems.Draw(p, page, Icon, Equips);   // (the menu is drawn over it: SidePanel)
    }

    private void Tab(UiPainter p, Rectangle r, string name, bool on, Action open, bool more = false)
    {
        p.Fill(r, on ? UiTheme.Bar : UiTheme.Row);
        float mark = more ? 24 * p.S : 0;
        var color = on ? UiTheme.BarText : UiTheme.Dim;
        float room = r.Width - 2 * mark - 8 * p.S;
        var size = p.Measure(name, UiTextSize.Normal).X <= room ? UiTextSize.Normal : UiTextSize.Small;   // (a mod's long name)
        name = p.Ellipsis(name, room, size);
        for (int i = 0; i < (int)(mark / 4); i++)   // a small triangle: more under it
            p.Fill(new Rectangle((int)(r.Right - mark * 0.75f) - (int)(mark / 4) + i, r.Center.Y - (int)(mark / 8) + i, 2 * ((int)(mark / 4) - i), 1), color);
        p.TextCentered(name, r.Center.X, r.Y + (r.Height - p.LineHeight(size)) / 2, color, size);
        _touch.Add((r, open));
    }

    // ---------------------------------------------------------------- the hearts, the magic, the counters

    private static ItemRegistry Bag => ItemRegistry.Instance;

    // An icon of the HUD, as it was while the HUD's own graphics and colors are not there (a map is open).
    private ModImage Icon(string name, Func<ModImage> now)
    {
        if (_hudThere || !_icons.ContainsKey(name))
            _icons[name] = now();
        return _icons[name];
    }

    private readonly Dictionary<string, ModImage> _icons = new();
    private bool _hudThere;

    private void Status(UiPainter p, Rectangle r)
    {
        float S = p.S;
        var link = PlayerCharacter.Instance;
        _hudThere = HudView.HasOwnGraphics(ZeldaRtl.Env.ppu);
        var box = new Rectangle(r.X, r.Y, r.Height, r.Height);
        p.Fill(box, UiTheme.Value);
        p.Frame(box, UiTheme.Gold, Math.Max(1, (int)(2 * S)));
        var onY = Icon("Y", () => ModItemRegistry.Instance.Equipped?.Icon ?? Bag.EquippedBottle?.Icon ?? Bag.Equipped?.Icon ?? (Hud.ShovelOnY ? Bag.HudItemIcon(Ram.hud_cur_item) : null));
        p.Image(onY, 0, Within(box, 7 * S));

        // the hearts: two rows of ten, or of as many as it takes
        int hearts = Math.Max(1, link.MaxHealth / 8), row = Math.Max(10, (hearts + 1) / 2);
        int unit = Math.Max(1, (int)(Math.Min(21 * S, 210 * S / row) / 8)), side = unit * 8;
        int x0 = box.Right + (int)(12 * S);
        var color = HudDrawings.Instance.HeartColor;
        ModImage full = Icon("heart", () => Bag.HeartIcon(color)), empty = Icon("empty", () => Bag.HeartIcon(color, false));
        for (int i = 0; i < hearts; i++)
        {
            var at = new Rectangle(x0 + i % row * side, r.Y + i / row * side, side, side);
            int left = link.Health - i * 8;
            p.Image(left > 4 ? full : empty, 0, at);
            if (left is > 0 and <= 4)
                p.DrawPixels(full.Pixels, new Rectangle(0, 0, 4, 8), at with { Width = side / 2 });
        }

        int high = (int)(12 * S), wide = (int)(210 * S);
        var bar = new Rectangle(x0, r.Bottom - high, wide, high);
        p.Fill(bar, UiTheme.BarBack);
        var inside = Within(bar, 2 * S);
        p.Fill(inside with { Width = (int)(inside.Width * Math.Clamp(link.Magic / (float)Math.Max(1, link.Limits.MaxMagic), 0, 1)) }, MagicColor);
        p.Frame(bar, UiTheme.PanelLine, Math.Max(1, (int)S));

        // the counters: two by two
        float cx = x0 + wide + 16 * S, cw = (r.Right - cx) / 2, ch = r.Height / 2f;
        void Counter(int i, ModImage icon, string number)
        {
            float x = cx + i % 2 * cw, y = r.Y + i / 2 * ch, size = 26 * S;
            p.DrawPixels(icon.Pixels, Drawn(icon.Pixels), new Rectangle((int)x, (int)(y + (ch - size) / 2), (int)(size * 1.3f), (int)size));
            p.Text(number, x + size * 1.3f + 6 * S, y + (ch - p.LineHeight(UiTextSize.Large)) / 2, UiTheme.Text, UiTextSize.Large);
        }
        Counter(0, Icon("rupee", () => Bag.RupeeIcon), link.Rupees.ToString());
        Counter(1, Icon("bomb", () => Bag.BombIcon), link.Bombs.ToString());
        Counter(2, Icon("arrow", () => Bag.ArrowIcon), link.Arrows.ToString());
        if (Ram.link_num_keys != 0xff)   // (counted in the dungeons only)
            Counter(3, Icon("key", () => Bag.KeyIcon), link.Keys.ToString());
    }

    // The part of a picture that holds something: the bomb's is half as wide as its tiles, and would come out small.
    private static Rectangle Drawn(Ppu.ExtImage image)
    {
        int left = image.Width, top = image.Height, right = 0, bottom = 0;
        for (int i = 0; i < image.Pixels.Length; i++)
            if ((image.Pixels[i] & 0x8000) != 0)
            {
                int x = i % image.Width, y = i / image.Width;
                (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x + 1), Math.Max(bottom, y + 1));
            }
        return right == 0 ? new Rectangle(0, 0, image.Width, image.Height) : new Rectangle(left, top, right - left, bottom - top);
    }

    private static Color MagicColor => HudDrawings.Instance.MagicColor switch
    {
        MagicMeterColor.Blue => new Color(72, 128, 232), MagicMeterColor.Red => new Color(224, 64, 56), MagicMeterColor.Yellow => new Color(240, 208, 64),
        MagicMeterColor.Orange => new Color(240, 144, 48), _ => new Color(48, 200, 72),
    };

    private static Rectangle Within(Rectangle r, float by)
    {
        r.Inflate(-(int)by, -(int)by);
        return r;
    }

    // ---------------------------------------------------------------- the items (PanelItems)

    private void Equips(Rectangle box, Action equip) => _touch.Add((box, () =>
    {
        // as L and R do it in the game: Link free to act, the item on Y not in use
        if (!WorldRegistry.Instance.IsPlaying || (Ram.joypad1H_last & 0x40) != 0)
            return;
        equip();
        Ram.sound_effect_2 = 32;
        BugLog.Touched();
    }));

    // ---------------------------------------------------------------- the map

    private void Map(UiPainter p, Rectangle r, PanelMapView? view, Texture2D ground)
    {
        p.Fill(r, UiTheme.Value);
        if (PanelMaps.InDungeon is { } inside)
        {
            if (!inside.Equals(_inside))   // (Link took the stairs: the floor he is on again)
                (_inside, _floor, _planNear, _planBy) = (inside, inside.Floor, 1, Vector2.Zero);
            Dungeon(p, r, PanelMaps.DungeonFloor(_floor));
            return;
        }
        if (FirstQuest.WorldSession.ActiveSession is { } quest)   // (its own land: A Link to the Past's is not in it)
        {
            quest.DrawPanel(p, r, _near);
            Zooms(p, r);
            return;
        }
        var (dark, at) = PanelMaps.Link();
        bool mirrored = MirrorWorld.Here;
        if (view is { } seen)
        {
            p.Picture(ground, r, mirrored: mirrored);
            p.Clip(r);
            Marks(p, dark, at, (x, y) => seen.PointOf(x, y) is var to && mirrored ? new Vector2(r.Right - to.X, r.Y + to.Y) : to + r.Location.ToVector2());
            p.Clip(null);
            Zooms(p, r);
            return;
        }
        if (PanelMaps.World(dark) is not { } world)
            return;
        // (the page's part of the world, from a point that is not always a whole pixel: it glides with Link)
        const int kSide = PanelMaps.WorldSide;
        float all = Math.Min(r.Width, r.Height), round = Math.Max(r.Width, r.Height);
        float scale = (_near < 1 ? all * MathF.Pow(round / all, _near) : round * MathF.Pow(1.5f, _near - 1)) / kSide;
        float w = Math.Min(kSide, r.Width / scale), h = Math.Min(kSide, r.Height / scale);
        float left = Math.Clamp((at?.X ?? 128) - w / 2, 0, kSide - w), top = Math.Clamp((at?.Y ?? 128) - h / 2, 0, kSide - h);
        var shown = new Rectangle(0, 0, (int)(w * scale), (int)(h * scale));
        shown.Offset(r.Center.X - shown.Width / 2, r.Center.Y - shown.Height / 2);
        int X(float x) => (int)MathF.Round(mirrored ? shown.Right - (x - left) * scale : shown.X + (x - left) * scale);
        Rectangle Part(int fromX, int fromY, int toX, int toY) => new(Math.Min(X(fromX), X(toX)), Y(fromY), Math.Abs(X(toX) - X(fromX)), Y(toY) - Y(fromY));
        int Y(float y) => (int)MathF.Round(shown.Y + (y - top) * scale);
        int x0 = (int)left, y0 = (int)top, x1 = Math.Min(kSide, (int)MathF.Ceiling(left + w)), y1 = Math.Min(kSide, (int)MathF.Ceiling(top + h));
        p.Clip(shown);
        p.DrawPixels(world, new Rectangle(x0, y0, x1 - x0, y1 - y0), Part(x0, y0, x1, y1), mirrored, fill: true);
        if (SettingsStore.Current.MapFog)
            for (int s = 0; s < 64; s++)
                if (!GameMap.Instance.IsExplored((AreaId)(s | (dark ? 0x40 : 0))))
                    p.Fill(Part(s % 8 * 32, s / 8 * 32, s % 8 * 32 + 32, s / 8 * 32 + 32), UiTheme.BarBack);
        Marks(p, dark, at, (x, y) => new Vector2(X(x), Y(y)));
        p.Clip(null);
        Zooms(p, r);
    }

    // On the map's right: nearer, further, the whole world.
    private void Zooms(UiPainter p, Rectangle r)
    {
        float S = p.S, gap = 6 * S, side = Math.Min(46 * S, (r.Height - 4 * gap) / 3), arm = side * 0.26f, thick = Math.Max(2, 3 * S);
        float y = r.Center.Y - (3 * side + 2 * gap) / 2;
        for (int i = 0; i < 3; i++, y += side + gap)
        {
            var box = new Rectangle((int)(r.Right - gap - side), (int)y, (int)side, (int)side);
            bool works = i == 0 ? Near < kNearest : Near > 0;
            int next = i switch { 0 => Near + 1, 1 => Near - 1, _ => 0 };
            p.Fill(box, UiTheme.Row * 0.88f);
            p.Frame(box, UiTheme.NoteBar, Math.Max(1, (int)S));
            var c = box.Center.ToVector2();
            var ink = works ? UiTheme.Text : UiTheme.Dim * 0.5f;
            if (i < 2)
            {
                p.Fill(new Rectangle((int)(c.X - arm), (int)(c.Y - thick / 2), (int)(2 * arm), (int)thick), ink);
                if (i == 0)
                    p.Fill(new Rectangle((int)(c.X - thick / 2), (int)(c.Y - arm), (int)thick, (int)(2 * arm)), ink);
            }
            else
                foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })   // the four corners of a sheet
                {
                    float x = c.X + sx * arm, top = c.Y + sy * arm, leg = arm * 0.75f;
                    p.Fill(new Rectangle((int)Math.Min(x, x - sx * leg), (int)(top - thick / 2), (int)leg, (int)thick), ink);
                    p.Fill(new Rectangle((int)(x - thick / 2), (int)Math.Min(top, top - sy * leg), (int)thick, (int)leg), ink);
                }
            _touch.Add((box, () =>
            {
                if (next is >= 0 and <= kNearest && next != Near)
                    Near = next;
            }));
        }
    }

    private const double kFrame = 1000 / 60.0;   // (milliseconds: the marks blink at the game's pace)

    private readonly Dictionary<(Messaging.PanelMark, bool), Ppu.ExtImage> _marks = new();
    private uint[] _head;
    private (int Mail, int Hair, int[] Clothes) _headOf = (-1, 0, null);

    // The game's marks and Link's head, each at its place (a place on the world's picture: where it shows).
    private void Marks(UiPainter p, bool dark, (float X, float Y)? link, Func<float, float, Vector2> place)
    {
        int scale = Math.Max(1, (int)MathF.Round(1.6f * p.S));
        Rectangle Around(Vector2 at, int pixels) => new((int)at.X - pixels * scale / 2, (int)at.Y - pixels * scale / 2, pixels * scale, pixels * scale);
        foreach (var mark in Messaging.MarksOf(dark, (uint)(Environment.TickCount64 / kFrame)))
        {
            var key = (mark with { X = 0, Y = 0 }, dark);
            if (!_marks.TryGetValue(key, out var picture))
                _marks[key] = picture = Messaging.MarkPicture(mark, dark);
            if (picture != null)
                p.DrawPixels(picture, new Rectangle(0, 0, picture.Width, picture.Height), Around(place(mark.X / 16f, mark.Y / 16f), picture.Width));
        }
        GameMap.Instance.PaintPanel(p, (x, y) => place(x / 16f, y / 16f));
        Far(p, dark, place, scale);
        if (link is not var (lx, ly))
            return;
        var now = (LinkHeads.Mail, Config.Instance.LinkHairColor, Config.Instance.LinkClothes);
        if (_headOf != now)
            (_headOf, _head) = (now, LinkHeads.Head(LinkHeads.Shown[0], now.Mail, now.LinkHairColor));
        if (!Partners.On && Partners.Elsewhere.Count == 0)
        {
            p.Pixels(16, 16, _head, Around(place(lx, ly), 16));
            return;
        }
        var at = Array.ConvertAll(PanelMaps.Players((lx, ly)), l => { var to = place(l.X, l.Y); return (to.X, to.Y); });
        Partners.MoveApart(at, 13 * scale);
        for (int i = at.Length - 1; i >= 0; i--)
            p.Image(GamePlayers.Instance.Links[i].Head, 0, Around(new Vector2(at[i].Item1, at[i].Item2), 16));
    }

    private (object Dungeon, int Floor)? _inside;
    private int _floor;   // the one shown
    private Ppu.ExtImage _plan;
    private ushort[] _planTiles;
    private (Ppu.ExtImage Picture, int X, int Y) _skull;
    private int _skullOf = -1;

    private void Dungeon(UiPainter p, Rectangle r, PanelMaps.Plan plan)
    {
        // on the left the floor's name, between the two ways to another
        float S = p.S, column = 104 * S, line = p.LineHeight(UiTextSize.Large), pad = kPad * S;
        float arrow = Math.Min(76 * S, (r.Height - line - 4 * pad) / 2 / kTriforce);
        float cx = r.X + pad / 2 + column / 2, cy = r.Center.Y;
        p.TextCentered(plan.Floor >= 0 ? EngineTexts.DungeonMapFloor.Format(plan.Floor + 1) : EngineTexts.DungeonMapBasement.Format(-plan.Floor),
            cx, cy - line / 2, plan.Floor == _inside?.Floor ? UiTheme.Gold : UiTheme.Text, UiTextSize.Large);
        foreach (int way in new[] { 1, -1 })
        {
            var next = plan.Next(way);
            float high = arrow * kTriforce, y = way > 0 ? cy - line / 2 - pad - high : cy + line / 2 + pad;
            Triforce(p, new Vector2(cx, y), arrow, way > 0, next != null);
            if (next is int floor)
                _touch.Add((new Rectangle(r.X, way > 0 ? r.Y : (int)cy, (int)(column + pad), r.Height / 2), () => _floor = floor));
        }

        var part = plan.Part;
        bool mirrored = MirrorWorld.Here;
        float side = Math.Min((r.Width - 2 * (column + pad)) / part.Width, (r.Height - 2 * pad) / part.Height);
        side = Math.Min(side, (r.Height - 2 * pad) / 2);   // (a dungeon of a single room a floor)
        if (plan.Tiles != null)
            side = Math.Max(1, (int)(side / kRoom)) * kRoom;   // (its pixels all the same size)
        // (two fingers bring it nearer: then it is cut off at the ways to the other floors)
        _nextFloor = plan.Next;
        _onPlan = new Rectangle((int)(r.X + column + pad), r.Y, (int)(r.Width - column - pad), r.Height);
        side *= _planNear;
        var room0 = new Vector2(Math.Max(0, (side * part.Width - r.Width) / 2 + column + pad), Math.Max(0, (side * part.Height - r.Height) / 2 + pad));
        _planBy = _planNear > 1 ? Vector2.Clamp(_planBy, -room0, room0) : Vector2.Zero;
        float x0 = (int)(r.Center.X + _planBy.X - side * part.Width / 2), y0 = (int)(r.Center.Y + _planBy.Y - side * part.Height / 2);
        if (_planNear > 1)
            p.Clip(_onPlan);
        if (plan.Tiles != null)
        {
            if (_plan == null || !plan.Tiles.AsSpan().SequenceEqual(_planTiles))
                (_plan, _planTiles) = (Messaging.DungeonFloorPicture(plan.Tiles), plan.Tiles);
            p.DrawPixels(_plan, new Rectangle(part.X * kRoom, part.Y * kRoom, part.Width * kRoom, part.Height * kRoom),
                new Rectangle((int)x0, (int)y0, (int)(side * part.Width), (int)(side * part.Height)), mirrored, fill: true);
        }
        float Across(float x, float wide) => mirrored ? 2 * part.X + part.Width - x - wide : x;   // (in rooms)
        (x0, y0) = (x0 - part.X * side, y0 - part.Y * side);
        foreach (var room in plan.Rooms)
        {
            var box = Within(new Rectangle((int)(x0 + Across(room.X, 1) * side), (int)(y0 + room.Y * side), (int)side, (int)side), S);
            if (plan.Tiles == null)
                p.Fill(box, room.Visited ? UiTheme.Bar : UiTheme.Row);
            if (room.Boss && plan.Tiles != null)
            {
                if (_skullOf != Ram.cur_palace_index_x2)
                    (_skullOf, _skull) = (Ram.cur_palace_index_x2, Messaging.DungeonBossMark());
                float pixel = side / kRoom;
                p.DrawPixels(_skull.Picture, new Rectangle(0, 0, 8, 8), new Rectangle((int)(x0 + Across(room.X + (float)_skull.X / kRoom, 8f / kRoom) * side),
                    (int)(y0 + room.Y * side + _skull.Y * pixel), (int)(8 * pixel), (int)(8 * pixel)), fill: true);
            }
            else if (room.Boss)
                p.Disc(box.Center.ToVector2(), side * 0.22f, UiTheme.Bad);
        }
        if (plan.Players is { } players)
        {
            float round = Math.Clamp(side * 0.13f, 5 * S, 9 * S);
            var spots = Array.ConvertAll(players, l => (x0 + Across(l.X, 0) * side, y0 + l.Y * side));
            Partners.MoveApart(spots, 2 * round);
            for (int i = spots.Length - 1; i >= 0; i--)
            {
                var at = new Vector2(spots[i].Item1, spots[i].Item2);
                p.Disc(at, round, UiTheme.Value);
                p.Disc(at, round * 0.72f, PlayerColors.Of((int)plan.Colors[i]));
            }
        }
        else if (plan.Link is var (x, y1))
        {
            var at = new Vector2(x0 + Across(x, 0) * side, y0 + y1 * side);
            p.Disc(at, Math.Clamp(side * 0.13f, 4 * S, 8 * S), UiTheme.Value);
            p.Disc(at, Math.Clamp(side * 0.09f, 3 * S, 6 * S), UiTheme.RingColor);
        }
        if (_planNear > 1)
            p.Clip(null);
    }

    private const int kRoom = 16;               // a room's side on the dungeon's map, in pixels
    private const float kTriforce = 0.866f;     // a triangle's height for its side

    private static readonly Color kTriforceEdge = new(150, 98, 16), kTriforceFace = new(236, 184, 40), kTriforceLight = new(255, 226, 120);

    // One of the Triforce's three triangles, pointing up or down, its top at `at`; dark where there is no floor that way.
    private static void Triforce(UiPainter p, Vector2 at, float side, bool up, bool lit)
    {
        void Face(float inset, Color left, Color right)
        {
            // (moved in by the same width on its three sides)
            float wide = side - inset * 3.464f, high = wide * kTriforce, top = at.Y + (up ? 2 * inset : inset);
            for (int i = 0; i < (int)high; i++)
            {
                int half = (int)MathF.Round((up ? i + 1 : high - i) / high * wide / 2), x = (int)at.X, y = (int)top + i;
                p.Fill(new Rectangle(x - half, y, half, 1), left);
                p.Fill(new Rectangle(x, y, half, 1), right);
            }
        }
        Face(0, lit ? kTriforceEdge : UiTheme.PanelLine, lit ? kTriforceEdge : UiTheme.PanelLine);
        Face(Math.Max(1, side * 0.045f), lit ? kTriforceLight : UiTheme.Row, lit ? kTriforceFace : UiTheme.Row);
    }
}
