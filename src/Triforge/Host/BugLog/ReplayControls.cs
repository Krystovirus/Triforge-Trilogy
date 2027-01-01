using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Diagnostics;
using Triforge.Presentation.Hd;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>
/// The controls of a replay (<see cref="ReplayPlayer"/>), at the foot of the game, or at its top while Link is under them: the bar to go to any moment, and the
/// buttons under it, by controller, keyboard or mouse. The game under them never takes the player's buttons:
/// "Play from here" gives it to them.
/// </summary>
internal sealed class ReplayControls : UiScreen
{
    private sealed record Action(Func<string> Label, System.Action Do, Func<bool> Shown = null, Func<bool> On = null);

    // the bar, the buttons, the game's buttons to choose
    private const int kBar = 0, kActions = 1, kPad = 2, kSections = 3;   // (the last: a benchmark's, in the pad's place)

    private static readonly (string Name, int Bit)[] kButtons =
    {
        ("Up", JoypadButtons.Up), ("Down", JoypadButtons.Down), ("Left", JoypadButtons.Left), ("Right", JoypadButtons.Right),
        ("A", JoypadButtons.A), ("B", JoypadButtons.B), ("X", JoypadButtons.X), ("Y", JoypadButtons.Y),
        ("L", JoypadButtons.L), ("R", JoypadButtons.R), ("Start", JoypadButtons.Start), ("Select", JoypadButtons.Select),
    };

    private static bool s_choosing;       // the buttons are chosen (kept from one opening to the next)
    private readonly Action[] _all;
    private readonly List<(Rectangle At, Action Do)> _drawn = new();
    private readonly Rectangle[] _pads = new Rectangle[kButtons.Length];
    private Rectangle _bar, _box;
    private bool _atTop;                   // Link was under them at the foot
    private double _pointed = -9;          // when the mouse was last moved or pressed on them
    private int _row = kActions, _action = 3, _button;
    private int _chosen = -1;             // the buttons chosen, -1: the recording's
    private bool _dragging;
    private int _edgeAt;                   // where it is dragged to
    private int _edge = -1;                // the end of a section dragged: twice the section, one more for its last frame
    private readonly List<(Rectangle At, int Section)> _chips = new();
    private KeyboardState _before = PlayerKeys.State;
    private static string s_said;
    private static long s_saidUntil;
    private double _nextStep;

    public ReplayControls()
    {
        ReplayPlayer.Hold();
        BenchmarkMaker.Held();
        if (ReportBug.Closing)
            (_action, s_choosing) = (6, false);   // (report this moment)
        if (BenchmarkMaker.On)
            s_choosing = false;
        _all = new Action[]
        {
            new(() => "-10 s", () => Move(-600)),
            new(() => "+10 s", () => Move(600)),
            new(() => "-1 frame", () => Step(-1)),
            new(() => ReplayPlayer.Paused || ReplayPlayer.Target >= ReplayPlayer.Total ? Language.Say("Play") : Language.Say("Pause"), PlayOrPause),
            new(() => "+1 frame", () => Step(1)),
            new(() => $"Speed {ReplayPlayer.Speeds[ReplayPlayer.SpeedAt].ToString(System.Globalization.CultureInfo.InvariantCulture)}x", () => Speed((ReplayPlayer.SpeedAt + 1) % ReplayPlayer.Speeds.Length)),
            new(() => Language.Say("Buttons"), Choose, () => !ReportBug.Closing && !BenchmarkMaker.On, () => s_choosing),
            new(() => Language.Say("Play from here"), PlayFromHere, () => !ReportBug.Closing),
            new(() => Language.Say("Back to the recording"), Rejoin, () => ReplayPlayer.CanRejoin),
            new(() => Language.Say("Start here"), BenchmarkMaker.StartHere, () => BenchmarkMaker.On),
            new(() => Language.Say("End here"), BenchmarkMaker.EndHere, () => BenchmarkMaker.On),
            new(() => Language.Say("Split here"), BenchmarkMaker.Split, () => BenchmarkMaker.On),
            new(() => Language.Say("New section"), BenchmarkMaker.Add, () => BenchmarkMaker.On),
            new(() => Language.Say("New game here"), BenchmarkMaker.PlayNew, () => BenchmarkMaker.On),
            new(() => Language.Say("Remove"), BenchmarkMaker.Remove, () => BenchmarkMaker.On && BenchmarkMaker.Sections.Count > 0),
            new(() => Language.Say("Name"), BenchmarkMaker.Rename, () => BenchmarkMaker.On && BenchmarkMaker.Sections.Count > 0),
            new(() => Language.Say("Try it"), BenchmarkMaker.TryIt, () => BenchmarkMaker.On && BenchmarkMaker.Sections.Count > 0),
            new(() => Language.Say("Save benchmark"), BenchmarkMaker.Save, () => BenchmarkMaker.On && BenchmarkMaker.Sections.Count > 0),
            new(() => Language.Say("Close"), BenchmarkMaker.Leave, () => BenchmarkMaker.On),
            new(() => EngineTexts.ReportThis, ReportBug.SendThis, () => ReportBug.Closing),
            new(() => EngineTexts.ReportNext, ReportBug.Next, () => ReportBug.Closing && BugLog.Marks.Count > 1),
            new(() => EngineTexts.ReportQuit, ReportBug.Quit, () => ReportBug.Closing),
            new(() => Language.Say("Undo"), () => { ReplayPlayer.AsRecorded(ReplayPlayer.Done); ReplayPlayer.Paused = true; _chosen = -1; }, () => ReplayPlayer.Edited),
            new(() => Language.Say("Save"), Save, () => ReplayPlayer.Edited && !BenchmarkMaker.On),
        };
    }

    /// <summary>A line in place of the moment's, for some seconds.</summary>
    public static void Say(string what, double seconds) => (s_said, s_saidUntil) = (what, Environment.TickCount64 + (long)(seconds * 1000));

    public override bool DimsGame => false;
    internal override bool KeepsHud => true;   // (the picture as the player had it, with what mods draw over it)
    public override bool RunsGame => !ReplayPlayer.Waits;
    public override bool TakesKeyboard => true;
    internal override bool TouchSized => true;
    internal override bool TakesDrag => true;

    public override void OnClose()
    {
        // (hidden, it plays on: nothing would tell that it waits)
        if (ReplayPlayer.Active && !ReplayPlayer.Live)
        {
            if (ReplayPlayer.Paused && ReplayPlayer.Done < ReplayPlayer.Total)
                ReplayPlayer.Paused = false;
            ReplayPlayer.Hint();
        }
    }

    // ---------------------------------------------------------------- done

    private void Move(int frames) => ReplayPlayer.Seek(ReplayPlayer.Target + frames);

    private static void Speed(int at) => ReplayPlayer.SpeedAt = Math.Clamp(at, 0, ReplayPlayer.Speeds.Length - 1);

    private void PlayOrPause()
    {
        if (ReplayPlayer.Target >= ReplayPlayer.Total)
        {
            ReplayPlayer.Seek(1);   // (at the end: again from the start)
            ReplayPlayer.Paused = false;
        }
        else
            ReplayPlayer.Paused = !ReplayPlayer.Paused;
        _chosen = -1;
    }

    private void Step(int way)
    {
        ReplayPlayer.Step(way, s_choosing && way > 0 ? _chosen >= 0 ? _chosen : ReplayPlayer.Buttons : -1);
        if (way < 0)
            _chosen = -1;
    }

    private void Choose()
    {
        s_choosing = !s_choosing;
        ReplayPlayer.Paused = true;
        _chosen = -1;
        _row = s_choosing ? kPad : kActions;
    }

    private void Press(int button)
    {
        (_row, _button) = (kPad, button);
        _chosen = (_chosen >= 0 ? _chosen : ReplayPlayer.Buttons) ^ kButtons[button].Bit;
        ReplayPlayer.Paused = true;
    }

    private void PlayFromHere()
    {
        ReplayPlayer.PlayFromHere();
        Close();
    }

    private void Save()
    {
        string name = $"replay-{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.tfreplay";
        byte[] bytes = ReplayPlayer.ToBytes();
        ReplayPlayer.Paused = true;
        void Kept(string file)
        {
            GameLog.Log("[REPLAY] kept as a file");
            Say($"Saved: {file}", 5);
        }
        if (SystemFiles.Keep != null)   // (a phone: the system's own screen)
            Api.PlayerFiles.Instance.Keep(name, bytes, Kept);
        else
            UiScreens.Open(new Modding.FilesScreen(name, bytes, Kept));
    }

    // ---------------------------------------------------------------- the player's

    public override void Update(UiInput input)
    {
        if (!ReplayPlayer.Active)
        {
            Close();
            return;
        }
        ReportBug.There();
        if (BenchmarkMaker.Making)
        {
            if (input.Back)
                BenchmarkMaker.StopMaking();
            BenchmarkMaker.Step();
            _before = input.Keyboard;
            return;
        }
        bool K(Keys k) => input.Keyboard.IsKeyDown(k) && !_before.IsKeyDown(k);
        if (BenchmarkMaker.On && Age >= 0.15)
        {
            if (K(Keys.I)) BenchmarkMaker.StartHere();
            if (K(Keys.O)) BenchmarkMaker.EndHere();
            if (K(Keys.K)) BenchmarkMaker.Split();
            if (K(Keys.Delete)) BenchmarkMaker.Remove();
        }
        bool space = K(Keys.Space), back = K(Keys.OemComma), on = K(Keys.OemPeriod);
        // (held: frame after frame)
        if (back || on || !input.Keyboard.IsKeyDown(Keys.OemComma) && !input.Keyboard.IsKeyDown(Keys.OemPeriod))
            _nextStep = Age + UiScreens.RepeatDelay;
        else if (Age >= _nextStep)
        {
            _nextStep = Age + 0.05;
            back = input.Keyboard.IsKeyDown(Keys.OemComma);
            on = !back;
        }
        _before = input.Keyboard;
        if (Age < 0.15)
            return;
        if (input.Back)
        {
            Close();
            return;
        }
        if (space) PlayOrPause();
        if (back) Step(-1);
        if (on) Step(1);
        if (input.PrevTab) Move(-600);
        if (input.NextTab) Move(600);
        if (input.PageUp) Speed(ReplayPlayer.SpeedAt - 1);
        if (input.PageDown) Speed(ReplayPlayer.SpeedAt + 1);
        if (input.Wheel != 0) Move(Math.Sign(input.Wheel) * 60);
        Pointer(input);

        int[] rows = s_choosing ? new[] { kBar, kActions, kPad } : BenchmarkMaker.On && BenchmarkMaker.Sections.Count > 0 ? new[] { kBar, kSections, kActions } : new[] { kBar, kActions };
        int at = Array.IndexOf(rows, _row);
        if (at < 0) at = rows.Length - 1;
        _row = rows[(at + (input.Down ? 1 : 0) - (input.Up ? 1 : 0) + rows.Length) % rows.Length];
        var shown = Shown();
        _action = Math.Min(_action, shown.Length - 1);
        int way = (input.Right ? 1 : 0) - (input.Left ? 1 : 0);
        if (way != 0)
            switch (_row)
            {
                case kBar: Move(way * 60); break;
                case kActions: _action = (_action + way + shown.Length) % shown.Length; break;
                case kSections: BenchmarkMaker.Choose(BenchmarkMaker.Chosen + way); break;
                default: _button = (_button + way + kButtons.Length) % kButtons.Length; break;
            }
        if (!input.Confirm || space)
            return;
        switch (_row)
        {
            case kBar: PlayOrPause(); break;
            case kActions: shown[_action].Do(); break;
            case kSections: BenchmarkMaker.GoTo(BenchmarkMaker.Chosen); break;
            default: Press(_button); break;
        }
    }

    // The frame at that place of the bar.
    private int OnBar(int x) => (int)Math.Clamp((long)(x - _bar.X) * ReplayPlayer.Total / Math.Max(1, _bar.Width), 0, ReplayPlayer.Total);

    // (its button goes away: Play is chosen, as when the controls open)
    private void Rejoin()
    {
        ReplayPlayer.Rejoin();
        _action = 3;
    }

    private Action[] Shown() => _all.Where(a => a.Shown?.Invoke() != false).ToArray();

    private void Pointer(UiInput input)
    {
        if (!input.MouseDown)
        {
            // (the moment is shown once the end is let go: getting there takes a while)
            if (_edge >= 0)
                ReplayPlayer.Seek(input.MouseMoved ? BenchmarkMaker.Move(_edge, OnBar(input.Mouse.X)) : _edgeAt);
            (_dragging, _edge) = (false, -1);
        }
        if (input.Click)
        {
            var bar = _bar;
            bar.Inflate(BenchmarkMaker.On ? 8 : 0, bar.Height);
            _dragging = bar.Contains(input.Mouse);
            _edge = _dragging && BenchmarkMaker.On ? BenchmarkMaker.EdgeAt(input.Mouse.X, _bar) : -1;
            foreach (var (at, section) in _chips.ToArray())
                if (BenchmarkMaker.On && at.Contains(input.Mouse))
                {
                    _row = kSections;
                    BenchmarkMaker.GoTo(section);
                    return;
                }
            foreach (var (at, action) in _drawn)
                if (at.Contains(input.Mouse))
                {
                    (_row, _action) = (kActions, Array.IndexOf(Shown(), action));
                    action.Do();
                    return;
                }
            for (int i = 0; s_choosing && i < _pads.Length; i++)
                if (_pads[i].Contains(input.Mouse))
                    Press(i);
        }
        if ((input.Click || input.MouseMoved) && _box.Contains(input.Mouse))
            _pointed = Age;
        if (_dragging && (input.Click || input.MouseMoved) && _bar.Width > 0)
        {
            _row = kBar;
            int to = OnBar(input.Mouse.X);
            if (_edge < 0)
                ReplayPlayer.Seek(to);
            else
                _edgeAt = input.Click ? to : BenchmarkMaker.Move(_edge, to);
        }
    }

    // ---------------------------------------------------------------- drawn

    private static (string, string)[] Hints => BenchmarkMaker.On
        ? new[] { (EngineTexts.KeysTab.Text, Language.Say("10 seconds")), ("Space", Language.Say("Play")), (", .", Language.Say("1 frame")), ("I O", Language.Say("Start, end")), ("K", Language.Say("Split")), ("L3 / Tab", Language.Say("Hide")) }
        : new[] { (EngineTexts.KeysTab.Text, Language.Say("10 seconds")), ("Page Up Down / Y X", Language.Say("Speed")), ("Space", Language.Say("Play")), (", .", Language.Say("1 frame")), ("L3 / Tab", Language.Say("Hide")) };

    // At the foot of the game, or at its top: they go to the other side when Link is under them, never from under the mouse.
    private Rectangle Place(UiPainter p, int w, int h)
    {
        int x = (p.Width - w) / 2, edge = (int)(10 * p.S);
        Rectangle foot = new(x, p.Height - h - edge, w, h), top = new(x, edge, w, h);
        if (!_dragging && Age - _pointed > 2 && HdScene.LinkInPicture() is { } link)
        {
            Vector2 a = p.GamePoint(link.X - 12, link.Y - 20), b = p.GamePoint(link.X + 12, link.Y + 20);
            var body = new Rectangle((int)a.X, (int)a.Y, (int)(b.X - a.X), (int)(b.Y - a.Y));
            if ((_atTop ? top : foot).Intersects(body) && !(_atTop ? foot : top).Intersects(body))
                _atTop = !_atTop;
        }
        return _atTop ? top : foot;
    }

    public override void Draw(UiPainter p)
    {
        if (!ReplayPlayer.Active || UiScreens.Top is DescribeScreen)   // (described: the moment alone behind it)
            return;
        if (BenchmarkMaker.Making)
        {
            BenchmarkMaker.DrawMaking(p);
            return;
        }
        float S = p.S, w = Math.Min(p.Width - 24 * S, 1100 * S), pad = 14 * S, gap = 6 * S, inner = w - 2 * pad;
        float small = p.LineHeight(UiTextSize.Small), bh = Math.Max(small + 12 * S, p.FingerHeight), barH = 12 * S;
        var rows = Rows(p, Shown(), inner, gap);
        float h = 2 * pad + small + 6 * S + barH + 12 * S + rows.Length * (bh + gap) - gap + (s_choosing || BenchmarkMaker.On ? bh + gap : 0) + (p.Touching ? 0 : small + 14 * S);
        _box = Place(p, (int)w, (int)h);
        p.Fill(_box, UiTheme.Panel * 0.9f);
        float x = _box.X + pad, y = _box.Y + pad;

        // the moment: how far, the player's own clock and place, the buttons of the frame to come
        int at = ReplayPlayer.Target, total = Math.Max(1, ReplayPlayer.Total);
        string text = $"{ReplayPlayer.Clock(at)} / {ReplayPlayer.Clock(total)}   frame {at}";
        if (ReplayPlayer.Told(at) is { } told)
            text += $"   {told.Time}   {told.Place}   {told.Hearts:0.#} hearts";
        else if (ReplayPlayer.Edited)
            text += "   played here";
        if (Environment.TickCount64 < s_saidUntil)
            text = s_said;
        float left = 0;
        string right = ReplayPlayer.RightAgain is > 0 and var again ? string.Format(Language.Say("Differs from the recording until {0}"), ReplayPlayer.Clock(again))
            : ReplayPlayer.Parted ? Language.Say("Differs from the recording") : ReplayPlayer.Skipping(out _) ? Language.Say("Going there...") : JoypadButtons.Names(ReplayPlayer.Buttons);
        if (ReportBug.Count is { Length: > 0 } count)
        {
            p.Text(count, x, y, UiTheme.Gold, UiTextSize.Small);
            left = p.Measure(count, UiTextSize.Small).X + 16 * S;
        }
        float rw = p.Measure(right, UiTextSize.Small).X;
        p.Text(p.Ellipsis(text, inner - left - rw - 20 * S, UiTextSize.Small), x + left, y, UiTheme.Text, UiTextSize.Small);
        p.TextRight(right, x + inner, y, ReplayPlayer.Parted ? UiTheme.Warn : UiTheme.Dim, UiTextSize.Small);
        y += small + 6 * S;

        // the bar, its errors in red, the marks white
        _bar = new Rectangle((int)x, (int)y, (int)inner, (int)barH);
        p.Fill(_bar, UiTheme.Row);
        int done = (int)((long)_bar.Width * at / total);
        p.Fill(new Rectangle(_bar.X, _bar.Y, done, _bar.Height), UiTheme.Gold * 0.6f);
        if (BenchmarkMaker.On)
            BenchmarkMaker.DrawBar(p, _bar);
        foreach (int e in ReplayPlayer.Errors())
            p.Fill(new Rectangle(_bar.X + (int)((long)e * _bar.Width / total), _bar.Y, (int)Math.Max(2, 2 * S), _bar.Height), UiTheme.Bad);
        foreach (int m in ReplayPlayer.Marks())
            p.Fill(new Rectangle(_bar.X + (int)((long)m * _bar.Width / total), _bar.Y - (int)(3 * S), (int)Math.Max(3, 3 * S), _bar.Height + (int)(6 * S)), UiTheme.Text);
        var knob = new Rectangle(_bar.X + done - (int)(4 * S), _bar.Y - (int)(4 * S), (int)(8 * S), _bar.Height + (int)(8 * S));
        p.Fill(knob, UiTheme.Gold);
        if (_row == kBar)
            p.Ringed(knob);
        y += barH + 12 * S;

        _chips.Clear();
        if (BenchmarkMaker.On)
        {
            BenchmarkMaker.DrawSections(p, new Rectangle((int)x, (int)y, (int)inner, (int)bh), _row == kSections, _chips);
            y += bh + gap;
        }

        // the buttons, as wide as their words
        _drawn.Clear();
        foreach (var row in rows)
        {
            float side = Math.Max(4 * S, (inner - Words(p, row) - gap * (row.Length - 1)) / row.Length / 2), bx = x;
            foreach (var action in row)
            {
                float bw = p.Measure(action.Label(), UiTextSize.Small).X + 2 * side;
                var r = new Rectangle((int)bx, (int)y, (int)bw, (int)bh);
                Button(p, r, action.Label(), _row == kActions && _drawn.Count == _action, action.On?.Invoke() == true);
                _drawn.Add((r, action));
                bx += bw + gap;
            }
            y += bh + gap;
        }
        if (s_choosing)
        {
            int buttons = _chosen >= 0 ? _chosen : ReplayPlayer.Buttons;
            float bw = (inner - gap * (kButtons.Length - 1)) / kButtons.Length;
            for (int i = 0; i < kButtons.Length; i++)
            {
                _pads[i] = new Rectangle((int)(x + i * (bw + gap)), (int)y, (int)bw, (int)bh);
                Button(p, _pads[i], kButtons[i].Name, _row == kPad && i == _button, (buttons & kButtons[i].Bit) != 0);
            }
            y += bh + gap;
        }
        p.Hints(x, y + 6 * S, Hints);
    }

    // in one row, or the report's own buttons in a second one when they are too wide for it
    private static Action[][] Rows(UiPainter p, Action[] shown, float inner, float gap)
    {
        int report = ReportBug.Closing ? Array.FindIndex(shown, a => a.Label() == EngineTexts.ReportThis) : BenchmarkMaker.On ? Array.FindIndex(shown, a => a.Label() == Language.Say("Start here")) : -1;
        bool Fits(Action[] row) => Words(p, row) + row.Length * (16 * p.S + gap) <= inner;
        IEnumerable<Action[]> Cut(Action[] row) => row.Length < 2 || Fits(row) ? new[] { row } : Cut(row[..((row.Length + 1) / 2)]).Concat(Cut(row[((row.Length + 1) / 2)..]));
        // (a phone held upright: as many rows as it takes)
        return (report <= 0 || Fits(shown) ? new[] { shown } : new[] { shown[..report], shown[report..] }).SelectMany(Cut).ToArray();
    }

    private static float Words(UiPainter p, Action[] row) => row.Sum(a => p.Measure(a.Label(), UiTextSize.Small).X);

    private static void Button(UiPainter p, Rectangle r, string label, bool focused, bool on)
    {
        if (on) p.Chosen(r, ring: false);
        else p.Fill(r, UiTheme.Row);
        if (focused)
            p.Ringed(r);
        p.TextCentered(label, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Small)) / 2, on ? UiTheme.ChosenInk : UiTheme.Text, UiTextSize.Small);
    }
}
