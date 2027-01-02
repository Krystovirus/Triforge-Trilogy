using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The player's own picture on a shield: drawn pixel by pixel on the shield as the game draws it (a pencil, a fill, an eraser
/// that gives back the shield's own pixels), or a picture of theirs made to fit (<see cref="ShieldFitScreen"/>), with Link holding it
/// beside. The controller's cursor walks on the shield, and out of it to the colors and the buttons; A draws, held it draws a line.
/// Everything is kept when the screen closes.
/// </summary>
internal sealed class ShieldPaintScreen : UiScreen
{
    private const int Side = LinkGear.kSide;
    private enum Tool { Pencil, Fill, Eraser }
    private static readonly string[] kKinds = { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };

    private readonly GearPiece _shield;
    private readonly Rectangle _window;                       // what is shown of its sprite: the shield, and a little around
    private readonly Action<ushort[][]> _done;
    private ushort[] _picture;                                // what is drawn over the shield (LinkGear.Picture)
    private readonly Stack<ushort[]> _undo = new();
    private readonly List<int> _colors = new();               // BGR555: the shield's own, the ready ones, then the player's
    private readonly int _given;                              // how many of them are not the player's
    private int _color;
    private Tool _tool;
    private int _x = 7, _y = 8;                               // the cursor on the shield
    private int _last = -1;                                   // the pixel the stroke was on, -1 without one
    private bool _byHand, _undoHeld = true;
    private string _told;
    private double _toldAt;

    private sealed record Item(Rectangle Box, Action Do, Action<UiPainter, Rectangle, bool> Draw);
    private readonly List<Item> _items = new();
    private int _item = -1;                                   // the button the cursor is on, -1: on the shield
    private Rectangle _canvas;
    private float _cell = 1;

    /// <param name="shield">The shield drawn on.</param>
    /// <param name="done">Run with all the shields' pictures when the screen closes (<see cref="LinkGear.AllPictures"/>).</param>
    public ShieldPaintScreen(GearPiece shield, Action<ushort[][]> done)
    {
        (_shield, _done, _window) = (shield, done, WindowOf(shield));
        _picture = (ushort[])LinkGear.Picture(shield)?.Clone() ?? new ushort[Side * Side];
        foreach (int c in new[] { 12, 15, 14, 13 }.Select(Own).Concat(LinkLookScreen.ReadyColors))
            if (!_colors.Contains(c))
                _colors.Add(c);
        _given = _colors.Count;
        _color = Math.Min(4, _given - 1);
    }

    private int Own(int place) => LinkGear.ColorOf(GearPiece.FighterSword, _shield, place, LinkGear.AllChosen);

    /// <summary>The square of a shield's sprite that is shown: the shield and, where there is room, a pixel around it.</summary>
    internal static Rectangle WindowOf(GearPiece shield)
    {
        var (left, top, right, bottom) = (Side, Side, 0, 0);
        for (int i = 0; i < Side * Side; i++)
            if (LinkGear.Front(shield)[i] != 0)
                (left, top, right, bottom) = (Math.Min(left, i % Side), Math.Min(top, i / Side), Math.Max(right, i % Side + 1), Math.Max(bottom, i / Side + 1));
        int size = Math.Min(Side - 1, Math.Max(right - left, bottom - top) + 2);
        return new Rectangle(Math.Clamp((left + right - size) / 2, 0, Side - size), Math.Clamp((top + bottom - size) / 2, 0, Side - size), size, size);
    }

    internal override bool TouchSized => true;
    internal override bool TakesDrag => true;

    public override void OnClose()
    {
        var all = (ushort[][])LinkGear.AllPictures.Clone();
        all[(int)_shield - LinkGear.kSwords] = Array.TrueForAll(_picture, c => c == 0) ? null : _picture;
        _done(all);
    }

    // ---------------------------------------------------------------- drawing

    private bool OnShield(int i) => LinkGear.Front(_shield)[i] != 0;
    private ushort[] Whole => LinkGear.Whole(_shield, _picture, LinkGear.AllChosen);

    private void Keep() => _undo.Push((ushort[])_picture.Clone());

    private void Undo()
    {
        if (_undo.TryPop(out var was))
            _picture = was;
    }

    private void Put(int i)
    {
        if (OnShield(i))
            _picture[i] = _tool == Tool.Eraser ? (ushort)0 : (ushort)(_colors[_color] | 0x8000);
    }

    // The tool at a pixel: the stroke's first, or the line from the last one.
    private void Use(int x, int y)
    {
        int to = y * Side + x;
        if (_last < 0)
        {
            Keep();
            if (_tool == Tool.Fill)
            {
                if (OnShield(to))
                {
                    var whole = Whole;
                    var reached = new bool[Side * Side];
                    LinkGear.Reach(reached, to, i => OnShield(i) && whole[i] == whole[to]);
                    for (int i = 0; i < reached.Length; i++)
                        if (reached[i])
                            Put(i);
                }
            }
            else
                Put(to);
        }
        else if (_tool != Tool.Fill)
        {
            int fx = _last % Side, fy = _last / Side, n = Math.Max(Math.Abs(x - fx), Math.Abs(y - fy));
            for (int k = 1; k <= n; k++)
                Put((int)MathF.Round(fy + (y - fy) * k / (float)n) * Side + (int)MathF.Round(fx + (x - fx) * k / (float)n));
        }
        _last = to;
    }

    private void Lift()
    {
        if (_last >= 0 && _undo.TryPeek(out var was) && was.AsSpan().SequenceEqual(_picture))
            _undo.Pop();   // (nothing was changed)
        _last = -1;
    }

    private void Take(int x, int y)
    {
        if (OnShield(y * Side + x))
            Choose(Whole[y * Side + x] & 0x7fff);
    }

    // A color to draw with: one of those shown, or the player's, in the first place left (two of them).
    private void Choose(int c)
    {
        int at = _colors.IndexOf(c);
        if (at < 0)
        {
            if (_colors.Count >= _given + 2)
                _colors.RemoveAt(_given);
            _colors.Add(c);
            at = _colors.Count - 1;
        }
        _color = at;
        if (_tool == Tool.Eraser)
            _tool = Tool.Pencil;
    }

    // ---------------------------------------------------------------- a picture of theirs

    private void Import() => SystemFiles.Ask?.Invoke(EngineTexts.PaintImport, kKinds, (_, bytes) => Given(bytes));

    private void Given(byte[] bytes)
    {
        (int W, int H, uint[] Pixels) read;
        try { read = SystemFiles.ReadPicture(bytes); }
        catch (Exception)
        {
            Tell(EngineTexts.PaintNotAPicture);
            return;
        }
        if (read.W == Side && read.H == Side)   // (made for it, as the one "Save as a PNG" gives)
            Lay(Fitted(read.Pixels, read.W, read.H, null));
        else
            UiScreens.Open(new ShieldFitScreen(_shield, Fitted(read.Pixels, read.W, read.H, LinkGear.Room(_shield, false)), Fitted(read.Pixels, read.W, read.H, LinkGear.Room(_shield, true)), Lay));
    }

    private void Lay(ushort[] picture) => Lay(picture, stay: false);

    private void Lay(ushort[] picture, bool stay)
    {
        Keep();
        _picture = picture;
        if (!stay) _item = -1;   // (the cursor on the shield)
    }

    /// <summary>A file was dropped on the window while this screen is the one in front: a picture for the shield.</summary>
    public static bool Dropped(IEnumerable<string> files)
    {
        if (UiScreens.Top is not ShieldPaintScreen screen || files.FirstOrDefault(f => kKinds.Contains(Path.GetExtension(f).ToLowerInvariant())) is not { } file)
            return false;
        try { screen.Given(File.ReadAllBytes(file)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { screen.Tell(EngineTexts.PaintNotAPicture); }
        return true;
    }

    /// <summary>
    /// A picture (RGBA) laid over that room of the shield, its middle when it is wider or higher, each pixel the mean of those it covers;
    /// what is see-through leaves the shield. Null: pixel for pixel, a picture of the shield's size.
    /// </summary>
    private ushort[] Fitted(uint[] px, int w, int h, bool[] room)
    {
        var laid = new ushort[Side * Side];
        if (room == null)
        {
            var own = LinkGear.Whole(_shield, null, LinkGear.AllChosen);
            for (int i = 0; i < laid.Length; i++)
                if (OnShield(i) && px[i] >> 24 >= 128 && Snes(px[i] & 0xff, px[i] >> 8 & 0xff, px[i] >> 16 & 0xff) is var c && c != own[i])
                    laid[i] = c;
            return laid;
        }
        int left = Side, top = Side, right = 0, bottom = 0;
        for (int i = 0; i < room.Length; i++)
            if (room[i])
                (left, top, right, bottom) = (Math.Min(left, i % Side), Math.Min(top, i / Side), Math.Max(right, i % Side + 1), Math.Max(bottom, i / Side + 1));
        int across = right - left, down = bottom - top;
        float scale = Math.Min(w / (float)across, h / (float)down), ox = (w - across * scale) / 2, oy = (h - down * scale) / 2;
        for (int i = 0; i < room.Length; i++)
        {
            if (!room[i])
                continue;
            int x0 = Math.Clamp((int)(ox + (i % Side - left) * scale), 0, w - 1), x1 = Math.Clamp((int)MathF.Ceiling(ox + (i % Side - left + 1) * scale), x0 + 1, w);
            int y0 = Math.Clamp((int)(oy + (i / Side - top) * scale), 0, h - 1), y1 = Math.Clamp((int)MathF.Ceiling(oy + (i / Side - top + 1) * scale), y0 + 1, h);
            double r = 0, g = 0, b = 0, a = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    uint c = px[y * w + x], seen = c >> 24;
                    (r, g, b, a) = (r + (c & 0xff) * seen, g + (c >> 8 & 0xff) * seen, b + (c >> 16 & 0xff) * seen, a + seen);
                }
            if (a >= 128.0 * (x1 - x0) * (y1 - y0))
                laid[i] = Snes((uint)Math.Round(r / a), (uint)Math.Round(g / a), (uint)Math.Round(b / a));
        }
        return laid;
    }

    private static ushort Snes(uint r, uint g, uint b) => (ushort)(0x8000 | (r * 31 + 127) / 255 | (g * 31 + 127) / 255 << 5 | (b * 31 + 127) / 255 << 10);

    // Something at random (ShieldSigns), never the same twice.
    private void AtRandom() => Lay(ShieldSigns.AtRandom(_shield), stay: true);

    private void Save() => SystemFiles.Save?.Invoke(_shield switch { GearPiece.FighterShield => "My Fighter's Shield.png", GearPiece.RedShield => "My Red Shield.png", _ => "My Mirror Shield.png" },
        SystemFiles.WritePng(Array.ConvertAll(Whole, c => c == 0 ? 0u : LinkHeads.Rgba(c)), Side, Side), name => Tell(string.Format(EngineTexts.PaintSaved, name)));

    private void Tell(string what) => (_told, _toldAt) = (what, Age);

    private void Clear()
    {
        if (Array.TrueForAll(_picture, c => c == 0))
            return;
        Keep();
        _picture = new ushort[Side * Side];
    }

    private void MoreColors() => UiScreens.Open(new ColorPickerScreen(EngineTexts.PaintColor, EngineTexts.HairHelp, _colors[_color], _colors[_color],
        (int[])LinkLookScreen.ReadyColors.Clone(), c => Choose(c >= 0 ? c : _colors[_color]), (p, box, c) => p.Fill(box, new Color(LinkHeads.Rgba(c)))));

    // ---------------------------------------------------------------- the player

    private bool AtPixel(Point at, out int x, out int y)
    {
        (x, y) = (_window.X + (int)MathF.Floor((at.X - _canvas.X) / _cell), _window.Y + (int)MathF.Floor((at.Y - _canvas.Y) / _cell));
        return _canvas.Contains(at) && _window.Contains(x, y);
    }

    public override void Update(UiInput input)
    {
        bool undo = input.Keyboard.IsKeyDown(Keys.Z) && (input.Keyboard.IsKeyDown(Keys.LeftControl) || input.Keyboard.IsKeyDown(Keys.RightControl)), undone = undo && !_undoHeld;
        _undoHeld = undo;
        if (Age < 0.25)
            return;   // the press that opened the screen draws nothing
        bool over = AtPixel(input.Mouse, out int mx, out int my);
        if (input.RightClick && over)   // (a right click on the shield takes its color; elsewhere it goes back, as everywhere)
            Take(mx, my);
        else if (input.Back)
        {
            Close();
            return;
        }

        // the mouse or a finger: draws on the shield as long as it is down, presses a button
        if (input.Click && over)
            (_byHand, _item) = (true, -1);
        if (_byHand)
        {
            if (input.MouseDown && over)
            {
                (_x, _y) = (mx, my);
                Use(mx, my);
            }
            if (!input.MouseDown)
            {
                _byHand = false;
                Lift();
            }
            return;
        }
        if (input.MouseMoved || input.Click)
        {
            int on = _items.FindIndex(i => i.Box.Contains(input.Mouse));
            if (on >= 0)
                _item = on;
            if (input.Click && on >= 0)
            {
                _items[on].Do();
                return;
            }
        }

        if (input.PrevTab) _color = (_color + _colors.Count - 1) % _colors.Count;
        if (input.NextTab) _color = (_color + 1) % _colors.Count;
        if (input.PageDown || undone) Undo();
        if (input.PageUp && _item < 0) Take(_x, _y);

        int dx = (input.Right ? 1 : 0) - (input.Left ? 1 : 0), dy = (input.Down ? 1 : 0) - (input.Up ? 1 : 0);
        if (_item < 0)
        {
            bool draws = input.HoldsConfirm && (input.Confirm || _last >= 0);
            if (!draws)
                Lift();
            int x = _x + dx, y = _y + dy;
            if (!_window.Contains(x, y))
            {
                if (!draws)
                    Walk(dx, dy);
                (x, y) = (_x, _y);
            }
            (_x, _y) = (x, y);
            if (draws && (_last < 0 || _last != _y * Side + _x))
                Use(_x, _y);
            return;
        }
        if (dx != 0 || dy != 0)
            Walk(dx, dy);
        else if (input.Confirm && _item < _items.Count)
            _items[_item].Do();
    }

    // From a button, or from the shield, to the nearest thing that way: a button, or the shield (-1).
    private void Walk(int dx, int dy)
    {
        var from = _item < 0 ? CellAt(_x, _y) : _items[_item].Box;
        float best = float.MaxValue;
        int to = _item;
        for (int i = -1; i < _items.Count; i++)
        {
            if (i == _item)
                continue;
            var box = i < 0 ? _canvas : _items[i].Box;
            float away = dx > 0 ? box.Left - from.Right : dx < 0 ? from.Left - box.Right : dy > 0 ? box.Top - from.Bottom : from.Top - box.Bottom;
            float aside = dx != 0 ? Math.Max(0, Math.Max(box.Top - from.Bottom, from.Top - box.Bottom)) : Math.Max(0, Math.Max(box.Left - from.Right, from.Left - box.Right));
            float off = dx != 0 ? Math.Abs(box.Center.Y - from.Center.Y) : Math.Abs(box.Center.X - from.Center.X);
            if (away >= -2 && away + aside * 4 + off * 0.1f is var far && far < best)
                (best, to) = (far, i);
        }
        if (to == -1 && _item >= 0)   // (back on the shield, beside where it was left)
        {
            if (dx < 0) (_x, _y) = (_window.Right - 2, Math.Clamp(_window.Y + (int)((from.Center.Y - _canvas.Y) / _cell), _window.Y, _window.Bottom - 1));
            if (dy < 0) (_x, _y) = (Math.Clamp(_window.X + (int)((from.Center.X - _canvas.X) / _cell), _window.X, _window.Right - 1), _window.Bottom - 1);
        }
        _item = to;
    }

    private Rectangle CellAt(int x, int y) => new((int)(_canvas.X + (x - _window.X) * _cell), (int)(_canvas.Y + (y - _window.Y) * _cell), (int)_cell, (int)_cell);

    // ---------------------------------------------------------------- the picture

    /// <summary>The shield's pixels, big, what is around it checkered.</summary>
    internal static void DrawShield(UiPainter p, Rectangle box, ushort[] whole, Rectangle window)
    {
        float cell = box.Width / (float)window.Width;
        for (int y = 0; y < window.Height; y++)
            for (int x = 0; x < window.Width; x++)
            {
                int l = (int)(box.X + x * cell), t = (int)(box.Y + y * cell);
                var r = new Rectangle(l, t, (int)(box.X + (x + 1) * cell) - l, (int)(box.Y + (y + 1) * cell) - t);
                ushort c = whole[(window.Y + y) * Side + window.X + x];
                p.Fill(r, c != 0 ? new Color(LinkHeads.Rgba(c)) : (x + y) % 2 == 0 ? LinkLookScreen.Meadow : Color.Lerp(LinkLookScreen.Meadow, Color.Black, 0.06f));
            }
    }

    public override void Draw(UiPainter p)
    {
        var box = LinkLookScreen.Box(p);
        float S = p.S, pad = 28 * S, gap = 12 * S;
        float x = box.X + pad, y = box.Y + 18 * S, inner = box.Width - 2 * pad;
        bool low = box.Height < 560 * S;
        float high = (low ? 36 : 42) * S, small = p.LineHeight(UiTextSize.Small);
        p.Text(string.Format(EngineTexts.PaintTitle, LinkLookScreen.NameOf(_shield)), x, y, UiTheme.Gold, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 6 * S;
        bool tells = _told != null && Age - _toldAt < 5;
        y += p.Paragraph(tells ? _told : EngineTexts.PaintHelp.Text, x, y, inner, tells ? UiTheme.Gold : UiTheme.Dim, UiTextSize.Small, low ? 1 : 2) + 10 * S;

        float hints = box.Bottom - 14 * S - (p.Touching ? -12 * S : small), foot = hints - 12 * S - high;
        float side = Math.Min(foot - 14 * S - y, inner * 0.52f);
        int across = _window.Width;
        _cell = MathF.Floor(side / across);
        side = _cell * across;
        _canvas = new Rectangle((int)x, (int)y, (int)side, (int)side);
        var whole = Whole;
        DrawShield(p, _canvas, whole, _window);
        int line = Math.Max(1, (int)(2 * S));
        for (int k = 1; k < across; k++)
        {
            p.Fill(new Rectangle(_canvas.X, (int)(_canvas.Y + k * _cell), _canvas.Width, 1), Color.Black * 0.16f);
            p.Fill(new Rectangle((int)(_canvas.X + k * _cell), _canvas.Y, 1, _canvas.Height), Color.Black * 0.16f);
        }
        p.Frame(_canvas, UiTheme.PanelLine, 1);
        if (_item < 0)
        {
            var at = CellAt(_x, _y);
            p.Frame(new Rectangle(at.X - line, at.Y - line, at.Width + 2 * line, at.Height + 2 * line), Color.Black, line);
            p.Frame(at, Color.White, line);
        }

        // on its right: Link, the colors, the tools
        int on = _item;
        _items.Clear();
        float rx = _canvas.Right + 24 * S, rw = box.Right - pad - rx;
        void Add(Rectangle r, Action act, Action<UiPainter, Rectangle, bool> draw) => _items.Add(new Item(r, act, draw));
        void Button(float bx, float by, float bw, string text, Action act, bool used = false, bool live = true) =>
            Add(new Rectangle((int)bx, (int)by, (int)bw, (int)high), act, (q, r, chosen) =>
            {
                ValueCell.Button(q, r, text, chosen, live);
                if (used)
                    q.Frame(r, UiTheme.Gold, line);
            });

        int perRow = 9, rows = (_given + 2 + perRow - 1) / perRow;
        float sw = (rw - (perRow - 1) * 6 * S) / perRow, colorsHigh = rows * (sw + 6 * S) - 6 * S;
        float tools = foot - 14 * S - high, more = tools - 8 * S - high, colors = more - 10 * S - colorsHigh;
        var stage = new Rectangle((int)rx, (int)y, (int)rw, (int)(colors - 12 * S - y));
        p.Fill(stage, LinkLookScreen.Meadow);
        p.Frame(stage, UiTheme.PanelLine, 1);
        LinkLookScreen.DrawArmed(p, stage, _shield, LinkGear.AllChosen, _picture);
        for (int i = 0; i < _colors.Count; i++)
        {
            int c = i;
            Add(new Rectangle((int)(rx + i % perRow * (sw + 6 * S)), (int)(colors + i / perRow * (sw + 6 * S)), (int)sw, (int)sw), () => Choose(_colors[c]), (q, r, chosen) =>
            {
                q.Fill(r, new Color(LinkHeads.Rgba(_colors[c])));
                q.Frame(r, chosen ? Color.White : c == _color ? UiTheme.Gold : UiTheme.PanelLine, chosen || c == _color ? Math.Max(2, (int)(3 * S)) : 1);
            });
        }
        float half = (rw - gap) / 2, third = (rw - 2 * 8 * S) / 3;
        Button(rx, more, half, EngineTexts.PaintMoreColors, MoreColors);
        Button(rx + half + gap, more, half, EngineTexts.PaintUndo, Undo, live: _undo.Count > 0);
        EngineText[] names = { EngineTexts.PaintPencil, EngineTexts.PaintFill, EngineTexts.PaintEraser };
        for (int i = 0; i < 3; i++)
        {
            var tool = (Tool)i;
            Button(rx + i * (third + 8 * S), tools, third, names[i], () => _tool = tool, _tool == tool);
        }
        // the foot: as wide as what they say, and all that is left shared between them
        (EngineText Name, Action Do, bool Live)[] last =
        {
            (EngineTexts.PaintRandom, AtRandom, true), (EngineTexts.PaintImport, Import, true), (EngineTexts.PaintSave, Save, true),
            (EngineTexts.PaintClear, Clear, !Array.TrueForAll(_picture, c => c == 0)), (EngineTexts.ClothesDone, Close, true),
        };
        float said = last.Sum(l => p.Measure(l.Name, UiTextSize.Normal).X), spare = (inner - (last.Length - 1) * gap - said) / last.Length, fx = x;
        foreach (var (name, act, live) in last)
        {
            float w = spare > 0 ? p.Measure(name, UiTextSize.Normal).X + spare : (inner - (last.Length - 1) * gap) / last.Length;
            Button(fx, foot, w, name, act, live: live);
            fx += w + gap;
        }
        for (int i = 0; i < _items.Count; i++)
            _items[i].Draw(p, _items[i].Box, i == on);

        p.Hints(x, hints, (EngineTexts.KeysConfirm, EngineTexts.PaintHintDraw), (EngineTexts.KeysTab, EngineTexts.PaintHintColor),
            (EngineTexts.KeysPageUp, EngineTexts.PaintHintTake), (EngineTexts.KeysPageDown, EngineTexts.PaintUndo), (EngineTexts.KeysBack, EngineTexts.ClothesDone));
    }
}

/// <summary>How a picture of the player's goes on a shield: inside its frame, or over the whole of it; both are seen, one is chosen.</summary>
internal sealed class ShieldFitScreen : UiScreen
{
    private readonly GearPiece _shield;
    private readonly ushort[][] _ways;
    private readonly Action<ushort[]> _chosen;
    private readonly Rectangle[] _boxes = new Rectangle[2];
    private int _at;

    public ShieldFitScreen(GearPiece shield, ushort[] inside, ushort[] whole, Action<ushort[]> chosen) => (_shield, _ways, _chosen) = (shield, new[] { inside, whole }, chosen);

    internal override bool TouchSized => true;

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Left || input.Right) _at = 1 - _at;
        bool pointed = false;
        for (int i = 0; i < 2; i++)
            if ((input.MouseMoved || input.Click) && _boxes[i].Contains(input.Mouse))
                (_at, pointed) = (i, true);
        if (Age < 0.25 || !input.Confirm && !(input.Click && pointed))
            return;
        Close();
        _chosen(_ways[_at]);
    }

    public override void Draw(UiPainter p)
    {
        var box = LinkLookScreen.Box(p);
        float S = p.S, pad = 28 * S, gap = 24 * S, x = box.X + pad, y = box.Y + 18 * S, inner = box.Width - 2 * pad, small = p.LineHeight(UiTextSize.Small);
        p.Text(EngineTexts.PaintFit, x, y, UiTheme.Gold, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 14 * S;
        float hints = box.Bottom - 14 * S - (p.Touching ? -12 * S : small), w = (inner - gap) / 2, high = hints - 14 * S - y, name = p.LineHeight(UiTextSize.Normal) + 24 * S;
        for (int i = 0; i < 2; i++)
        {
            var r = _boxes[i] = new Rectangle((int)(x + i * (w + gap)), (int)y, (int)w, (int)high);
            p.Fill(r, UiTheme.Value);
            p.Frame(r, i == _at ? UiTheme.Gold : UiTheme.PanelLine, i == _at ? Math.Max(2, (int)(3 * S)) : 1);
            int side = (int)Math.Min(w - 24 * S, high - name - 12 * S);
            ShieldPaintScreen.DrawShield(p, new Rectangle(r.Center.X - side / 2, (int)(y + 12 * S + (high - name - 12 * S - side) / 2), side, side),
                LinkGear.Whole(_shield, _ways[i], LinkGear.AllChosen), ShieldPaintScreen.WindowOf(_shield));
            p.TextCentered(p.Ellipsis(i == 0 ? EngineTexts.PaintInside : EngineTexts.PaintWhole, w - 20 * S, UiTextSize.Normal), r.Center.X, r.Bottom - name + 12 * S, i == _at ? UiTheme.Gold : UiTheme.Text);
        }
        p.Hints(x, hints, (EngineTexts.KeysArrows, EngineTexts.HintChoose), (EngineTexts.KeysConfirm, EngineTexts.HintSelect), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }
}
