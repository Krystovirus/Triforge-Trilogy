using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Talk;

/// <summary>
/// What a player can say, in a ring around their own Link while the game goes on: a direction points at one, a button sends it. L and R turn
/// its pages: two of small pictures, one of phrases. One more button writes a few words: on the keyboard at once, else on the keys drawn on the screen.
/// </summary>
internal sealed class TalkRing : UiScreen
{
    private const int kAround = 8;
    private static readonly int kPages = Emojis.All.Length / kAround + 1;   // (the last one: the phrases)
    private static int s_page;
    private static readonly int[] s_chosen = new int[8];   // on each page, what was sent last

    private readonly int _player;   // who says it: the one of this computer's players who opened it
    private readonly Action<Words> _say;
    private readonly Action _write;
    private readonly List<Rectangle> _hit = new();
    private Rectangle _pen, _before, _after;
    private Point _held;
    private bool _writing;
    private string _typed = "";
    private KeyboardState _keys = PlayerKeys.State;
    private double _nextDelete;

    /// <param name="write">opens the keys drawn on the screen</param>
    public TalkRing(int player, Action<Words> say, Action write) => (_player, _say, _write) = (player, say, write);

    public override bool TakesKeyboard => _writing;
    public override bool DimsGame => false;
    internal override bool KeepsHud => true;
    internal override bool TouchSized => true;
    internal override bool TouchBack => true;

    private static bool Phrases => s_page == kPages - 1;
    private static int At { get => s_chosen[s_page]; set => s_chosen[s_page] = value; }
    private static Words Of(int i) => new((byte)(Phrases ? Words.Phrase + i : s_page * kAround + i));

    // ---------------------------------------------------------------- the player's

    public override void Update(UiInput input)
    {
        if (!NetParty.Running)
        {
            Close();
            return;
        }
        if (Party.Several && _player < Party.Seats.Count)
            input = Theirs(input, Party.Seats[_player].Device);
        var kb = input.Keyboard;
        bool K(Keys k) => kb.IsKeyDown(k) && !_keys.IsKeyDown(k);
        if (_writing)
            Writes(input, kb, K);
        else
            Chooses(input, K);
        _keys = kb;
    }

    // Several players here: what the one who talks holds, not the others.
    private static UiInput Theirs(UiInput all, int device)
    {
        int held = Party.Held(device), pressed = Party.Pressed(device);
        bool Is(int bits, SnesButton b) => (bits & 1 << InputBindings.BitOf(b)) != 0;
        int Way(SnesButton less, SnesButton more) => (Is(held, more) ? 1 : 0) - (Is(held, less) ? 1 : 0);
        return new UiInput
        {
            Held = new Point(Way(SnesButton.Left, SnesButton.Right), Way(SnesButton.Up, SnesButton.Down)),
            Confirm = Is(pressed, SnesButton.A), Back = Is(pressed, SnesButton.B), PrevTab = Is(pressed, SnesButton.L), NextTab = Is(pressed, SnesButton.R),
            PageUp = Is(pressed, SnesButton.Y), Mouse = all.Mouse, MouseMoved = all.MouseMoved, Click = all.Click, Wheel = all.Wheel, Text = all.Text, Keyboard = all.Keyboard,
        };
    }

    private void Chooses(UiInput input, Func<Keys, bool> K)
    {
        if (Age < 0.08)
            return;
        // where the directions held point; let go one after the other, a diagonal stays
        var held = input.Held;
        if (held != _held && held != Point.Zero && (held.X != 0 && held.X != _held.X || held.Y != 0 && held.Y != _held.Y))
            At = ((int)Math.Round(Math.Atan2(held.X, -held.Y) / (Math.PI / 4)) + kAround) % kAround;
        _held = held;
        if (input.PrevTab || input.Wheel > 0 || input.Swipe > 0) Turn(-1);
        if (input.NextTab || input.Wheel < 0 || input.Swipe < 0) Turn(1);
        if (input.PageUp || InputBindings.ShortcutInputs(Shortcut.Talk, keyboard: true) is [{ Kind: BindingKind.Key } key] && K((Keys)key.Code))
        {
            Writes();
            return;
        }
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Confirm)
        {
            Send(Of(At));
            return;
        }
        for (int i = 0; i < _hit.Count; i++)
            if (_hit[i].Contains(input.Mouse) && (input.MouseMoved || input.Click))
            {
                At = i;
                if (input.Click)
                {
                    Send(Of(i));
                    return;
                }
            }
        if (!input.Click)
            return;
        if (_pen.Contains(input.Mouse)) Writes();
        else if (_before.Contains(input.Mouse)) Turn(-1);
        else if (_after.Contains(input.Mouse)) Turn(1);
    }

    private static void Turn(int way) => s_page = (s_page + way + kPages) % kPages;

    // A few words of one's own.
    private void Writes()
    {
        if (InputDevice.IsController || TouchPad.Touching)
        {
            Close();
            _write();
            return;
        }
        (_writing, _typed) = (true, "");
    }

    private void Writes(UiInput input, KeyboardState kb, Func<Keys, bool> K)
    {
        bool delete = K(Keys.Back);
        if (delete)
            _nextDelete = Age + UiScreens.RepeatDelay;
        else if (kb.IsKeyDown(Keys.Back) && Age >= _nextDelete)
            (delete, _nextDelete) = (true, Age + 0.04);
        if (K(Keys.Escape))
        {
            _writing = false;
            return;
        }
        string typed = new((input.Text ?? "").Where(c => !char.IsControl(c) && !char.IsSurrogate(c)).ToArray());
        _typed = _typed.Length + typed.Length > Words.Most ? (_typed + typed)[..Words.Most] : _typed + typed;
        if (delete && _typed.Length != 0)
            _typed = _typed[..^1];
        if (K(Keys.Enter))
            Send(new Words(Words.Typed, _typed));
    }

    private void Send(Words words)
    {
        Close();
        if (words.Clean() is { } said)
            _say(said);
    }

    // ---------------------------------------------------------------- drawn

    public override void Draw(UiPainter p)
    {
        float S = p.S, lh = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small);
        // its middle: the player's own Link, in their part of the screen
        int mine = _player, among = Math.Max(0, Party.Here.ToList().IndexOf(mine));
        var view = UiScreens.Views is { Length: > 0 } views ? views[Math.Min(among, views.Length - 1)].Part : p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        var c = ZeldaGame.ExtZoom.ShowsWorld ? UiScreens.InView(p, among, q => MyLink(q, mine)) : view.Center.ToVector2();
        int cell = Math.Max(1, (int)Math.Round(3 * S)) * Emojis.Size + (int)(16 * S), px = Math.Max(2, (int)Math.Round(p.GameScale));
        float wide = Words.Phrases.Max(t => p.Measure(t, UiTextSize.Normal).X) + 24 * S, tall = Math.Max(lh + 14 * S, p.FingerHeight);
        var (rx, ry, w, h) = Phrases ? (Math.Max(wide * 1.1f, 120 * S), (tall + 10 * S) / 0.29f, wide, tall) : (1.5f * cell, 1.5f * cell, cell, cell);
        float foot = lh + 26 * S + small + 16 * S;
        // (the whole of it stays in the picture)
        float Kept(float at, float from, float to) => from > to ? (from + to) / 2 : Math.Clamp(at, from, to);
        c.X = Kept(c.X, view.X + rx + w / 2 + 8 * S, view.Right - rx - w / 2 - 8 * S);
        c.Y = Kept(c.Y, view.Y + ry + h / 2 + 8 * S, view.Bottom - ry - h / 2 - 8 * S - foot);

        _hit.Clear();
        var color = PlayerColors.Of(Party.ColorOf(mine));
        for (int i = 0; i < kAround && !_writing; i++)   // (one's own words alone, right under their Link)
        {
            double turn = i * Math.PI / 4;
            bool on = i == At;
            float x = c.X + (float)Math.Sin(turn) * rx, y = c.Y - (float)Math.Cos(turn) * ry, bigger = on && !Phrases ? 6 * S : 0;
            var r = new Rectangle((int)(x - (w + bigger) / 2), (int)(y - (h + bigger) / 2), (int)(w + bigger), (int)(h + bigger));
            _hit.Add(r);
            TalkBubbles.Paper(p, r, px, on ? UiTheme.Gold : color, on ? new Color(255, 236, 170) : null);
            if (on)
                p.Ringed(r);
            if (Phrases)
                p.TextCentered(Words.Phrases[i], r.Center.X, r.Y + (r.Height - lh) / 2, new Color(38, 28, 44));
            else
                p.Pixels(Emojis.Size, Emojis.Size, Emojis.All[Of(i).What], new Rectangle(r.X + (int)(5 * S), r.Y + (int)(5 * S), r.Width - (int)(10 * S), r.Height - (int)(10 * S)));
        }
        Foot(p, view, c.X, _writing ? c.Y + 16 * p.GameScale + 14 * S : c.Y + ry + h / 2 + 14 * S, lh, small);
    }

    // Where their Link is on the picture, as this device's player sees it (not all the players' views together).
    private static Vector2 MyLink(UiPainter p, int mine)
    {
        int viewing = ZeldaGame.Partners.Viewing;
        ZeldaGame.Partners.Viewing = mine;
        try { return TalkBubbles.Of(p, mine).Middle; }
        finally { ZeldaGame.Partners.Viewing = viewing; }
    }

    // What writes: with the keyboard, the key that opened the ring.
    private static string PenKey => InputDevice.Style == GlyphStyle.Keyboard && InputBindings.ShortcutInputs(Shortcut.Talk, keyboard: true) is [{ Kind: BindingKind.Key } key]
        ? key.DisplayName : "PageUp";

    // Under the ring: its pages and one's own words, then the buttons.
    private void Foot(UiPainter p, Rectangle view, float cx, float y, float lh, float small)
    {
        float S = p.S, pad = 12 * S, h = Math.Max(lh + 12 * S, p.FingerHeight);
        if (_writing)
        {
            float wide = Math.Min(460 * S, view.Width - 24 * S);
            var line = new Rectangle((int)Math.Clamp(cx - wide / 2, view.X + 12 * S, Math.Max(view.X + 12 * S, view.Right - 12 * S - wide)), (int)y, (int)wide, (int)h);
            p.Fill(line, new Color(14, 11, 30) * 0.95f);
            p.Frame(line, UiTheme.Gold, Math.Max(1, (int)(1.5f * S)));
            string count = $"{_typed.Length}/{Words.Most}";
            float left = p.Measure(count, UiTextSize.Small).X + 2 * pad;
            p.Text(p.Wrap(_typed + ((long)(p.Time * 2) % 2 == 0 ? "|" : " "), wide - left - pad, UiTextSize.Normal)[^1], line.X + pad, line.Y + (h - lh) / 2, UiTheme.Text);
            p.TextRight(count, line.Right - pad, line.Y + (h - small) / 2, UiTheme.Dim, UiTextSize.Small);
            Hints(p, line.Center.X, line.Bottom + 8 * S, ("Enter", EngineTexts.TalkSend), ("Esc", EngineTexts.HintBack));
            (_pen, _before, _after) = (Rectangle.Empty, Rectangle.Empty, Rectangle.Empty);
            return;
        }
        // the pages: a dot each, L and R on both sides; then the pen
        string own = EngineTexts.TalkOwn;
        float dots = kPages * 16 * S, glyph = p.Touching ? 30 * S : Math.Max(p.Glyph("PrevTab", 0, 0, draw: false), p.Glyph("NextTab", 0, 0, draw: false)) + 8 * S;
        float pen = p.Touching ? 0 : p.Glyph(PenKey, 0, 0, draw: false) + 6 * S, words = p.Measure(own, UiTextSize.Normal).X;
        float w = pad + glyph + dots + glyph + 16 * S + pen + words + pad;
        var bar = new Rectangle((int)Math.Clamp(cx - w / 2, view.X + 8 * S, Math.Max(view.X + 8 * S, view.Right - 8 * S - w)), (int)y, (int)w, (int)h);
        p.Fill(bar, new Color(14, 11, 30) * 0.92f);
        p.Frame(bar, UiTheme.KeyCapLine, Math.Max(1, (int)S));
        float x = bar.X + pad, ty = bar.Y + (h - lh) / 2, gy = bar.Y + (h - small) / 2, my = bar.Y + h / 2;
        _before = new Rectangle(bar.X, bar.Y, (int)(pad + glyph + dots / 2), bar.Height);
        if (p.Touching) p.Triangle(new Vector2(x + 10 * S, my), -1, 11 * S, UiTheme.Text); else p.Glyph("PrevTab", x, gy);
        x += glyph;
        for (int i = 0; i < kPages; i++, x += 16 * S)
            p.Disc(new Vector2(x + 8 * S, my), (i == s_page ? 5 : 3) * S, i == s_page ? UiTheme.Gold : UiTheme.Dim);
        if (p.Touching) p.Triangle(new Vector2(x + 18 * S, my), 1, 11 * S, UiTheme.Text); else p.Glyph("NextTab", x + 8 * S, gy);
        x += glyph;
        _after = new Rectangle(_before.Right, bar.Y, (int)(x - _before.Right), bar.Height);
        x += 16 * S;
        _pen = new Rectangle((int)(x - 8 * S), bar.Y, (int)(bar.Right - x + 8 * S), bar.Height);
        if (!p.Touching) p.Glyph(PenKey, x, gy);
        p.Text(own, x + pen, ty, UiTheme.Text);
        Hints(p, bar.Center.X, bar.Bottom + 8 * S, (EngineTexts.KeysConfirm, EngineTexts.TalkSend), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    private static void Hints(UiPainter p, float cx, float y, params (string, string)[] hints)
    {
        if (p.Touching)
            return;
        float w = p.HintsWidth(hints), S = p.S;
        p.Fill(new Rectangle((int)(cx - w / 2 - 8 * S), (int)(y - 4 * S), (int)(w + 16 * S), (int)(p.LineHeight(UiTextSize.Small) + 8 * S)), new Color(14, 11, 30) * 0.8f);
        p.Hints(cx - w / 2, y, hints);
    }
}
