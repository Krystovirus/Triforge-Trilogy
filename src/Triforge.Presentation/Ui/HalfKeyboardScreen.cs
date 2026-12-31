using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// One keyboard for two players: which keys are whose, on a drawing of it, each half in its player's color. Any of them is chosen there
/// (the arrows, a controller, the mouse) and changed by pressing another key; one that had that key takes the one left.
/// </summary>
internal sealed class HalfKeyboardScreen : UiScreen
{
    private const double kListenFor = 6;

    private readonly int _left, _right;
    private readonly List<Spot> _spots = new();
    private (bool Right, int Button)? _chosen;   // a key; null: one of the buttons under them
    private bool _onReset;
    private double _listening = -1, _quietUntil;   // since when it waits for the new key; -1: it does not
    private HashSet<int> _before = new();
    private string _status;
    private Color _statusInk;

    // What can be chosen: a key (its half and its button), or what is under them.
    private readonly record struct Spot(Rectangle At, (bool Right, int Button)? Key, bool Reset);

    /// <param name="left">the two players' colors (<see cref="PlayerColors"/>)</param>
    public HalfKeyboardScreen(int left, int right) => (_left, _right) = (left, right);

    /// <summary>From the options: in the colors of those who play with them now.</summary>
    public static void Show()
    {
        int left = Party.Seats.FirstOrDefault(s => s.Device == Party.LeftKeys)?.Color ?? PlayerColors.InOrder[0];
        int right = Party.Seats.FirstOrDefault(s => s.Device == Party.RightKeys)?.Color ?? PlayerColors.InOrder.First(c => c != left);
        UiScreens.Open(new HalfKeyboardScreen(left, right));
    }

    internal override bool TouchSized => true;
    internal override bool Over => true;
    public override bool TakesKeyboard => _listening >= 0;

    private void Say(string text, Color ink) => (_status, _statusInk) = (text, ink);

    public override void Update(UiInput input)
    {
        if (_listening >= 0)
        {
            Listen(input);
            return;
        }
        if (Age < 0.35 || Age < _quietUntil)
            return;   // (what opened it, or the key just given, is still down)
        if (input.Back)
        {
            Close();
            return;
        }
        var way = new Point((input.Right ? 1 : 0) - (input.Left ? 1 : 0), (input.Down ? 1 : 0) - (input.Up ? 1 : 0));
        if (way != Point.Zero)
            Move(way);
        bool click = false;
        if (input.MouseMoved || input.Click)
            foreach (var s in _spots)
                if (s.At.Contains(input.Mouse))
                    (_chosen, _onReset, click) = (s.Key, s.Reset, input.Click);
        if (!input.Confirm && !click)
            return;
        if (_chosen is { } key)
        {
            _listening = Age;
            _before = HalfKeys.HeldNow();
            Say(EngineTexts.HalfPress.Format(Long((SnesButton)key.Button), (key.Right ? EngineTexts.PlayersKeysRight : EngineTexts.PlayersKeysLeft).Text), UiTheme.Section);
        }
        else if (_onReset && HalfKeys.Changed)
        {
            HalfKeys.Reset();
            _onReset = false;
            Say(EngineTexts.HalfRestored.Text, UiTheme.Ok);
        }
        else
            Close();
    }

    // The nearest one that way.
    private void Move(Point way)
    {
        int now = _spots.FindIndex(s => s.Key == _chosen && s.Reset == _onReset);
        if (now < 0)
            return;
        var from = _spots[now].At.Center;
        double best = double.MaxValue;
        foreach (var s in _spots)
        {
            var d = s.At.Center - from;
            int along = d.X * way.X + d.Y * way.Y, aside = Math.Abs(d.X * way.Y) + Math.Abs(d.Y * way.X);
            if (along <= _spots[now].At.Height / 3)
                continue;
            double far = along + aside * (way.X != 0 ? 4.0 : 1.0);
            if (far < best)
                (best, _chosen, _onReset) = (far, s.Key, s.Reset);
        }
        _status = null;
    }

    // The first key pressed now is the new one.
    private void Listen(UiInput input)
    {
        var (right, button) = _chosen.Value;
        var held = HalfKeys.HeldNow();
        _before.IntersectWith(held);
        int place = held.Where(k => !_before.Contains(k)).DefaultIfEmpty(-1).First();
        if (place == HalfKeys.Escape || place < 0 && (Age - _listening > kListenFor || input.Click))
        {
            Stop();
            Say(EngineTexts.ButtonsCancelled.Text, UiTheme.Dim);
        }
        else if (place is >= HalfKeys.FirstF and <= HalfKeys.LastF)
        {
            Stop();
            Say(EngineTexts.HalfKept.Format(HalfKeys.NameOf(place)), UiTheme.Bad);
        }
        else if (place >= 0)
        {
            int old = HalfKeys.Of(right)[button];
            var other = HalfKeys.Set(right, (SnesButton)button, place);
            Stop();
            string what = Long((SnesButton)button);
            Say(other is { } o ? EngineTexts.ButtonsSwapped.Format(what, HalfKeys.NameOf(place), Long(o.Button), HalfKeys.NameOf(old)) : EngineTexts.ButtonsSet.Format(what, HalfKeys.NameOf(place)), UiTheme.Ok);
        }
    }

    private void Stop() => (_listening, _quietUntil) = (-1, Age + 0.3);

    // The keyboard's rows by SDL's places, from the left; how far each begins, in keys.
    private static readonly (float From, int[] Places)[] kRows =
    {
        (0, new[] { 20, 26, 8, 21, 23, 28, 24, 12, 18, 19 }),
        (0.25f, new[] { 4, 22, 7, 9, 10, 11, 13, 14, 15, 51, 40 }),
        (0.75f, new[] { 29, 27, 6, 25, 5, 17, 16, 54, 55, 229 }),
    };

    private static string What(SnesButton b) => b switch
    {
        SnesButton.Up => "↑", SnesButton.Down => "↓", SnesButton.Left => "←", SnesButton.Right => "→",
        SnesButton.B => EngineTexts.PlayersSword.Text, SnesButton.A => EngineTexts.PlayersAction.Text, SnesButton.Y => EngineTexts.PlayersItem.Text,
        SnesButton.X => EngineTexts.PlayersMap.Text, SnesButton.Start => EngineTexts.PlayersMenu.Text, SnesButton.Select => "Select", _ => b.ToString(),
    };

    // The same in a sentence: the directions in words.
    private static string Long(SnesButton b) => b switch
    {
        SnesButton.Up => EngineTexts.ButtonsUp.Text, SnesButton.Down => EngineTexts.ButtonsDown.Text, SnesButton.Left => EngineTexts.ButtonsLeft.Text, SnesButton.Right => EngineTexts.ButtonsRight.Text, _ => What(b),
    };

    public override void Draw(UiPainter p)
    {
        float S = p.S, pad = 26 * S, w = Math.Min(p.Width - 24 * S, 1040 * S), small = p.LineHeight(UiTextSize.Small), normal = p.LineHeight(UiTextSize.Normal);
        const float kAcross = 15.4f;   // keys along the drawing: the letters, then the arrows
        float key = (w - 2 * pad) / kAcross, gap = Math.Max(2, key * 0.07f);
        // (keys that are not on the drawing: the numbers, the numeric pad... a row of their own under it)
        var others = HalfKeys.Of(false).Concat(HalfKeys.Of(true)).Where(k => k is not (79 or 80 or 81 or 82) && !kRows.Any(r => r.Places.Contains(k))).ToList();
        float keysH = (others.Count == 0 ? 3 : 4.15f) * key, foot = p.Touching ? 0 : small + 14 * S;
        float h = 2 * pad + p.LineHeight(UiTextSize.Large) + 16 * S + keysH + 12 * S + small + 14 * S + normal + 18 * S + foot;
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.55f);
        p.Panel(box);
        float x = box.X + pad, y = box.Y + pad;
        p.Text(EngineTexts.PlayersShared, x, y, UiTheme.Section, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 16 * S;

        _spots.Clear();
        var whose = new Dictionary<int, (int Color, string What, (bool, int) Key)>();
        foreach (bool right in new[] { false, true })
        {
            var keys = HalfKeys.Of(right);
            for (int i = 0; i < keys.Length; i++)
                whose[keys[i]] = (right ? _right : _left, What((SnesButton)i), (right, i));
        }
        void One(int place, float kx, float ky, float wide = 1)
        {
            var r = new Rectangle((int)kx, (int)ky, (int)(key * wide - gap), (int)(key - gap));
            bool used = whose.Remove(place, out var of);
            bool chosen = used && _chosen == of.Key, waits = chosen && _listening >= 0;
            if (used)
                _spots.Add(new(r, of.Key, false));
            p.Fill(r, chosen ? UiTheme.Gold : used ? UiTheme.KeyCap : UiTheme.Value);
            p.Frame(r, used ? PlayerColors.Of(of.Color) : UiTheme.SectionLine, Math.Max(1, (int)((used ? 2.5f : 1) * S)));
            if (chosen)
                p.Ringed(r);
            string name = !waits ? HalfKeys.NameOf(place) : (long)(p.Time * 2) % 2 == 0 ? "?" : " ";
            float room = r.Width - 6 * S;
            if (!used)
            {
                p.TextCentered(p.Ellipsis(name, room, UiTextSize.Small), r.Center.X, r.Center.Y - small / 2, UiTheme.Faint, UiTextSize.Small);
                return;
            }
            // the key's own name, and what it does under it, as large as the key has the room for
            float whatW = p.Measure(of.What, UiTextSize.Small).X, zoom = Math.Min(0.85f, room / Math.Max(1, whatW)), nameZoom = Math.Min(1, room / Math.Max(1, p.Measure(name, UiTextSize.Small).X));
            float both = small * (nameZoom + zoom), top = r.Center.Y - both / 2;
            p.TextCentered(name, r.Center.X, top, chosen ? UiTheme.ChosenText : UiTheme.Text, UiTextSize.Small, nameZoom);
            p.TextCentered(of.What, r.Center.X, top + small * nameZoom, chosen ? UiTheme.ChosenText : PlayerColors.Text(of.Color), UiTextSize.Small, zoom);
        }
        for (int row = 0; row < kRows.Length; row++)
            for (int i = 0; i < kRows[row].Places.Length; i++)
                One(kRows[row].Places[i], x + (kRows[row].From + i) * key, y + row * key, kRows[row].Places[i] is 40 or 229 ? 1.45f : 1);
        float ax = x + 12.4f * key;
        One(82, ax + key, y + key);
        for (int i = 0; i < 3; i++)
            One(new[] { 80, 81, 79 }[i], ax + i * key, y + 2 * key);
        for (int i = 0; i < others.Count; i++)
            One(others[i], x + i * 1.45f * key, y + 3.15f * key, 1.45f);
        y += keysH + 12 * S;
        p.TextCentered(p.Ellipsis(_status ?? EngineTexts.HalfHow.Text, w - 2 * pad, UiTextSize.Small), box.Center.X, y, _status == null ? UiTheme.HelpText : _statusInk, UiTextSize.Small);
        y += small + 14 * S;

        // under them: done, and the keys as they came once one was changed
        var under = new List<(string Text, bool Reset)> { ("OK", false) };
        if (HalfKeys.Changed)
            under.Add((EngineTexts.HalfRestore.Text, true));
        else
            _onReset = false;
        float bh = normal + 16 * S, all = under.Sum(b => p.Measure(b.Text, UiTextSize.Normal).X + 90 * S) + (under.Count - 1) * 12 * S, bx = box.Center.X - all / 2;
        foreach (var (text, reset) in under)
        {
            float bw = p.Measure(text, UiTextSize.Normal).X + 90 * S;
            var r = new Rectangle((int)bx, (int)y, (int)bw, (int)bh);
            bool on = _chosen == null && _onReset == reset;
            _spots.Add(new(r, null, reset));
            p.Fill(r, on ? UiTheme.Gold : UiTheme.Row);
            if (on)
                p.Ringed(r);
            p.TextCentered(text, r.Center.X, y + 8 * S, on ? UiTheme.ChosenText : UiTheme.Text);
            bx += bw + 12 * S;
        }
        y += bh + 14 * S;
        var hints = new[] { (EngineTexts.KeysArrows.Text, EngineTexts.HintChoose.Text), (EngineTexts.KeysConfirm.Text, (_chosen == null ? EngineTexts.HintSelect : EngineTexts.HintRebind).Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) };
        p.Hints(box.Center.X - p.HintsWidth(hints) / 2, y, hints);
    }
}
