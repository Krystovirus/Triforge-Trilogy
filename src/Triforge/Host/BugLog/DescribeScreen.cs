using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>
/// What the player says of a bug before its report is made: a name if they want one, and what happened, which is needed.
/// Typed on the keyboard, or on the keys drawn under the fields with a controller or a finger, where the cursor is: the
/// directions, the mouse or a finger put it anywhere in the text. Gone back, what was typed is there again the next time.
/// </summary>
internal sealed class DescribeScreen : UiScreen
{
    private const int kName = 0, kWhat = 1, kKeys = 2;   // the rows: the two fields, the keys' rows when shown, then the buttons
    private const int kMostName = 60, kMostWhat = 1000, kLines = 4;
    private const string kShift = "Shift", kSpace = "Space", kDelete = "Delete";

    private static readonly string[][] s_keys = new[] { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.?" }
        .Select(r => r.Select(c => c.ToString()).ToArray()).Append(new[] { kShift, kSpace, kDelete }).ToArray();

    /// <summary>What it asks.</summary>
    /// <param name="What">the second field's label, null: there is only the name</param>
    /// <param name="Needs">the field that cannot stay empty (-1: none), and what is said then</param>
    /// <param name="Text">what is typed already; kept as it is typed</param>
    /// <param name="Most">the name's letters, at most</param>
    internal sealed record Words(string Title, string Name, string What, (int Field, string Missing) Needs, string Yes, string[] Text, int Most = kMostName);

    private static readonly string[] s_report = { "", "" };   // typed and not reported yet

    private readonly Words _words;
    private readonly string[] _text;
    private readonly int[] _at;   // in each field's text, where the next letter goes
    private readonly Lines[] _lines = { new(), new() };   // each field's, as drawn last
    private float? _across;   // going up or down line after line: how far from the left the cursor was
    private double _moved;   // (it stays in sight while it moves)

    private readonly Action<string, string> _done;
    private readonly List<(Rectangle At, int Row, int Column)> _hit = new();
    private int _row = kName, _column, _field = kName;
    private bool _shift, _drawn, _missing;
    private KeyboardState _before = PlayerKeys.State;
    private double _nextDelete, _nextErase;

    /// <param name="done">the name ("" when none was given) and what happened</param>
    public DescribeScreen(Action<string, string> done)
        : this(new(EngineTexts.DescribeTitle, EngineTexts.DescribeName, EngineTexts.DescribeWhat, (kWhat, EngineTexts.DescribeMissing), EngineTexts.ReportThis, s_report), done) { }

    public DescribeScreen(Words words, Action<string, string> done) => (_words, _text, _done, _at) = (words, words.Text, done, words.Text.Select(t => t.Length).ToArray());

    /// <summary>TF_OPEN=describe:N: opened alone (without TF_DESCRIBE: a name only), what is said in it written in the log.</summary>
    internal static void Try() => UiScreens.Open(new DescribeScreen(
        LaunchArgs.Get("TF_DESCRIBE") is { } typed
            ? new(EngineTexts.DescribeTitle, EngineTexts.DescribeName, EngineTexts.DescribeWhat, (kWhat, EngineTexts.DescribeMissing), EngineTexts.ReportThis, new[] { "", typed })
            : new(EngineTexts.NetMyName, EngineTexts.NetMyNameHelp, null, (-1, ""), "OK", new[] { "Link of Hyrule" }, 24),
        (name, what) => Diagnostics.GameLog.Log($"described: [{name}] [{what}]")));

    private bool Asks(int row) => row != kWhat || _words.What != null;

    public override bool TakesKeyboard => true;
    public override bool DimsGame => false;   // (the moment stays in sight while it is described)
    internal override bool TouchSized => true;

    private int Buttons => _drawn ? kKeys + s_keys.Length : kKeys;

    private int Columns(int row) => row == Buttons ? 2 : row >= kKeys ? s_keys[row - kKeys].Length : 1;

    // ---------------------------------------------------------------- the player's

    public override void Update(UiInput input)
    {
        var kb = input.Keyboard;
        bool typing = kb.GetPressedKeyCount() != 0;   // (its letters are the game's buttons too: only what it types counts)
        bool K(Keys k) => kb.IsKeyDown(k) && !_before.IsKeyDown(k);
        bool enter = K(Keys.Enter), escape = K(Keys.Escape), tab = K(Keys.Tab), paste = K(Keys.V) && (kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl));
        bool delete = K(Keys.Back);
        if (delete)
            _nextDelete = Age + UiScreens.RepeatDelay;
        else if (kb.IsKeyDown(Keys.Back) && Age >= _nextDelete)
            (delete, _nextDelete) = (true, Age + 0.04);
        bool erase = K(Keys.Delete), home = K(Keys.Home), end = K(Keys.End);
        if (erase)
            _nextErase = Age + UiScreens.RepeatDelay;
        else if (kb.IsKeyDown(Keys.Delete) && Age >= _nextErase)
            (erase, _nextErase) = (true, Age + 0.04);
        _before = kb;
        if (Age < 0.25)
            return;
        if (typing)
        {
            if (escape)
            {
                Close();
                return;
            }
            Type(paste ? Clipboard.Text : input.Text);
            if (delete)
                Delete();
            if (erase)
                Erase();
            if (home || end)
                ToEdge(end);
            if (kb.IsKeyDown(Keys.Up) && input.Up)
                UpDown(-1);
            else if (kb.IsKeyDown(Keys.Down) && input.Down)
                UpDown(1);
            else if (tab)
                Move(kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift) ? -1 : 1);
            if (kb.IsKeyDown(Keys.Left) && input.Left)
                Side(-1);
            if (kb.IsKeyDown(Keys.Right) && input.Right)
                Side(1);
            if (enter && _row == kName)
                Move(1);
            else if (enter)
                Press(_row >= kKeys ? _row : Buttons, _row >= kKeys ? _column : 0);
        }
        else
        {
            Type(input.Text);   // (a letter let go within the frame)
            if (input.Back && !input.RightClick)
            {
                Close();
                return;
            }
            if (input.PageUp) Delete();
            if (input.PageDown) Type(" ");
            if (input.Up) UpDown(-1);
            if (input.Down) UpDown(1);
            if (input.Left) Side(-1);
            if (input.Right) Side(1);
            if (input.Confirm) Press(_row, _column);
        }
        // (a text longer than its box: the wheel or a finger shows the rest of it, the cursor stays where it is)
        if (input.Wheel != 0 || input.Drag != 0)
            _lines[_words.What == null ? kName : kWhat].Scroll(-input.Wheel, -input.Drag);
        if (input.Click)
            foreach (var (at, row, column) in _hit)
                if (at.Contains(input.Mouse))
                {
                    if (row < kKeys)
                    {
                        Go(row, 0);
                        Put(row, _lines[row].Nearest(_lines[row].LineAt(input.Mouse.Y), input.Mouse.X - _lines[row].Left));
                    }
                    else
                        Press(row, column);
                    break;
                }
    }

    private void Move(int way)
    {
        int row = (_row + way + Buttons + 1) % (Buttons + 1);
        if (!Asks(row))
            row = (row + way + Buttons + 1) % (Buttons + 1);
        // (from a row of keys to a shorter or longer one: the key under it)
        Go(row, _row >= kKeys && row >= kKeys && row < Buttons ? _column * Columns(row) / Columns(_row) : 0);
    }

    private void Side(int way)
    {
        if (_row < kKeys)
            Put(_row, way < 0 ? Before(_row) : After(_row));
        else
            _column = (_column + way + Columns(_row)) % Columns(_row);
    }

    // In the text of several lines, the cursor goes from one to the next before the field is left.
    private void UpDown(int way)
    {
        var lines = _lines[_field];
        int line = lines.Of(_at[_field]) + way;
        if (_row != kWhat || line < 0 || line >= lines.Count)
        {
            Move(way);
            return;
        }
        float across = _across ?? lines.Across(_at[kWhat]);
        Put(kWhat, lines.Nearest(line, across));
        _across = across;
    }

    // ---------------------------------------------------------------- the cursor

    private void Put(int field, int at)
    {
        (_at[field], _across, _moved) = (Math.Clamp(at, 0, _text[field].Length), null, Age);
        _lines[field].Follow = true;
    }

    // The letter before the cursor and the one after it, where they begin and end (some are written with two characters).
    private int Before(int field) => Lines.Before(_text[field], _at[field]);

    private int After(int field)
    {
        string t = _text[field];
        int at = _at[field];
        return at + (at + 1 < t.Length && char.IsSurrogatePair(t, at) ? 2 : 1);
    }

    private void ToEdge(bool end)
    {
        if (_row == Buttons)
            Go(_field, 0);
        int line = _lines[_field].Of(_at[_field]);
        Put(_field, end ? _lines[_field].End(line) : _lines[_field].From(line));
    }

    private void Go(int row, int column)
    {
        (_row, _column) = (row, column);
        if (row < kKeys)
            _field = row;
    }

    private void Press(int row, int column)
    {
        if (row < kKeys)
        {
            if (_drawn)
                Go(kKeys + 1, 0);
            else
                Move(1);
            return;
        }
        if (row == Buttons)
        {
            if (column == 1)
                Close();
            else
                Done();
            return;
        }
        (_row, _column) = (row, column);
        switch (s_keys[row - kKeys][column])
        {
            case kShift: _shift = !_shift; break;
            case kSpace: Type(" "); break;
            case kDelete: Delete(); break;
            case var key:
                Type(_shift ? key.ToUpperInvariant() : key);
                _shift = false;
                break;
        }
    }

    private void Type(string typed)
    {
        if (string.IsNullOrEmpty(typed))
            return;
        if (_row == Buttons)
            Go(_field, 0);
        int room = (_field == kName ? _words.Most : kMostWhat) - _text[_field].Length;
        typed = new string(typed.Select(c => char.IsControl(c) ? ' ' : c).Take(Math.Max(0, room)).ToArray());
        _text[_field] = _text[_field].Insert(_at[_field], typed);
        Put(_field, _at[_field] + typed.Length);
        _missing = false;
    }

    private void Delete()
    {
        int from = Before(_field);
        _text[_field] = _text[_field].Remove(from, _at[_field] - from);
        Put(_field, from);
    }

    private void Erase()
    {
        if (_at[_field] == _text[_field].Length)
            return;
        _text[_field] = _text[_field].Remove(_at[_field], After(_field) - _at[_field]);
        Put(_field, _at[_field]);
    }

    private void Done()
    {
        string name = _text[kName].Trim(), what = _words.What == null ? "" : _text[kWhat].Trim();
        if (_words.Needs.Field >= 0 && _text[_words.Needs.Field].Trim().Length == 0)
        {
            _missing = true;
            Go(_words.Needs.Field, 0);
            return;
        }
        Close();
        _done(name, what);
    }

    /// <summary>The report was kept: the next one begins empty.</summary>
    public static void Forget() => (s_report[kName], s_report[kWhat]) = ("", "");

    // ---------------------------------------------------------------- drawn

    public override void Draw(UiPainter p)
    {
        bool drawn = p.Touching || InputDevice.IsController;
        if (drawn != _drawn)
        {
            _drawn = drawn;
            Go(_field, 0);
        }
        float S = p.S, pad = 24 * S, gap = 6 * S, w = Math.Min(p.Width - 24 * S, 760 * S), inner = w - 2 * pad;
        float lh = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small), title = p.LineHeight(UiTextSize.Large);
        float bh = Math.Max(lh + 14 * S, p.FingerHeight), hints = p.Touching ? 0 : small + 14 * S;
        int lines = _words.What == null ? 0 : p.Height < 600 * S ? 2 : kLines;
        float rest = 2 * pad + title + 10 * S + (small + 4 * S + lh + 22 * S) + (lines == 0 ? 0 : small + 4 * S + lines * lh + 22 * S) + 12 * S + bh + hints;
        float kh = drawn ? Math.Min(Math.Max(lh + 10 * S, p.FingerHeight), (p.Height - 16 * S - rest) / s_keys.Length - gap) : 0;
        float h = rest + (drawn ? s_keys.Length * (kh + gap) : 0);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(4 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Panel(box);
        _hit.Clear();
        float x = box.X + pad, y = box.Y + pad;
        p.Text(_words.Title, x, y, UiTheme.Section, UiTextSize.Large);
        if (_words.Text == s_report)
            p.TextRight(ReportBug.Count, x + inner, y, UiTheme.Dim, UiTextSize.Large);
        y += title + 10 * S;
        y = Field(p, kName, _words.Name, x, y, inner, 1) + 10 * S;
        if (lines != 0)
            y = Field(p, kWhat, _words.What, x, y, inner, lines) + 10 * S;
        for (int r = 0; drawn && r < s_keys.Length; r++, y += kh + gap)
        {
            float kw = (inner - gap * (s_keys[r].Length - 1)) / s_keys[r].Length;
            for (int c = 0; c < s_keys[r].Length; c++)
            {
                string key = s_keys[r][c];
                string label = key switch { kShift => EngineTexts.DescribeShift, kSpace => EngineTexts.DescribeSpace, kDelete => EngineTexts.DescribeDelete, _ => _shift ? key.ToUpperInvariant() : key };
                Button(p, new Rectangle((int)(x + c * (kw + gap)), (int)y, (int)kw, (int)kh), label, kKeys + r, c, key == kShift && _shift);
            }
        }
        y += 12 * S;
        float bw = (inner - 16 * S) / 2;
        Button(p, new Rectangle((int)x, (int)y, (int)bw, (int)bh), _words.Yes, Buttons, 0, false);
        Button(p, new Rectangle((int)(x + bw + 16 * S), (int)y, (int)bw, (int)bh), EngineTexts.PauseBack, Buttons, 1, false);
        y += bh + 10 * S;
        if (!drawn)
            p.Hints(x, y, ("Tab", EngineTexts.HintChoose), ("Enter", EngineTexts.HintSelect), ("Esc", EngineTexts.HintBack));
        else if (!p.Touching)
        {
            x += p.Hints(x, y, (EngineTexts.KeysConfirm, EngineTexts.HintSelect), (EngineTexts.KeysClear, EngineTexts.DescribeDelete));
            x += p.Glyph("PageDown", x, y) + 6 * S;   // (the button of the next page types a space)
            x += p.Text(EngineTexts.DescribeSpace, x, y, UiTheme.Dim, UiTextSize.Small) + 20 * S;
            p.Hints(x, y, (EngineTexts.KeysBack, EngineTexts.HintBack));
        }
    }

    private float Field(UiPainter p, int field, string label, float x, float y, float width, int lines)
    {
        float S = p.S, lh = p.LineHeight(UiTextSize.Normal);
        bool missing = _missing && field == _words.Needs.Field;
        p.Text(missing ? _words.Needs.Missing : label, x, y, missing ? UiTheme.Bad : UiTheme.Dim, UiTextSize.Small);
        y += p.LineHeight(UiTextSize.Small) + 4 * S;
        var r = new Rectangle((int)x, (int)y, (int)width, (int)(lines * lh + 12 * S));
        _hit.Add((r, field, 0));
        p.Fill(r, UiTheme.Value);
        p.Frame(r, _field == field ? UiTheme.Gold : UiTheme.KeyCapLine, Math.Max(1, (int)(1.5f * S)));
        if (_row == field)
            p.Ringed(r);
        var laid = _lines[field];
        laid.Lay(p, _text[field], width - 20 * S);
        int on = laid.Of(_at[field]);
        laid.Place(on, lines, x + 10 * S, y + 6 * S, lh);
        for (int i = laid.Top; i < Math.Min(laid.Count, laid.Top + lines); i++)
            p.Text(laid.Text(i), laid.Left, laid.Y(i), UiTheme.Text);
        if (_field == field && on >= laid.Top && on < laid.Top + lines && (long)((Age - _moved) * 2) % 2 == 0)
            p.Fill(new Rectangle((int)(laid.Left + Math.Min(laid.Across(_at[field]), width - 20 * S)), (int)(laid.Y(on) + 2 * S), Math.Max(2, (int)(2 * S)), (int)(lh - 4 * S)), UiTheme.Text);
        return r.Bottom;
    }

    /// <summary>A field's text in lines: where each one begins, and where each letter stands in it.</summary>
    private sealed class Lines
    {
        private readonly List<int> _from = new() { 0 };
        private readonly List<float[]> _stops = new() { new float[1] };
        private string _text = "";
        private (float Width, float Height) _in;
        private float _y, _height = 1, _slid;
        private int _seen = 1;   // the lines its box shows

        public int Count => _from.Count;
        public int Top { get; private set; }   // the first one in sight
        public float Left { get; private set; }
        public bool Follow { private get; set; } = true;   // the cursor moved: its line comes in sight

        public void Lay(UiPainter p, string text, float width)
        {
            var into = (width, p.LineHeight(UiTextSize.Normal));
            if (text == _text && into == _in)
                return;
            (_text, _in, Follow) = (text, into, true);
            _from.Clear();
            _stops.Clear();
            for (int from = 0, to; _from.Count == 0 || from < text.Length; from = to)
            {
                to = Cut(p, from);
                _from.Add(from);
                _stops.Add(p.Stops(text[from..to], UiTextSize.Normal));
            }
        }

        // Where the line that begins there ends: after the last word that fits, or in a word wider than a line.
        private int Cut(UiPainter p, int from)
        {
            bool Fits(int end) => p.Measure(_text[from..end].TrimEnd(' '), UiTextSize.Normal).X <= _in.Width;
            int to = from;
            for (int i = from + 1; i <= _text.Length; i++)
                if (i == _text.Length || UiLetters.MayCut(_text, i))
                {
                    if (!Fits(i))
                        break;
                    to = i;
                }
            if (to > from || from == _text.Length)
                return to;
            for (to = from + 1; to < _text.Length && Fits(to + 1); to++) { }
            return to < _text.Length && char.IsSurrogatePair(_text, to - 1) ? to + (to > from + 1 ? -1 : 1) : to;
        }

        public void Place(int line, int most, float left, float y, float height)
        {
            (Left, _y, _height, _seen) = (left, y, height, most);
            if (Follow)
                Top = Math.Clamp(Top, Math.Max(0, line - most + 1), line);
            Top = Math.Clamp(Top, 0, Math.Max(0, Count - most));
            Follow = false;
        }

        public void Scroll(int lines, float pixels)
        {
            _slid += pixels / _height;
            int whole = (int)_slid;
            _slid -= whole;
            Top = (int)UiScreens.Within(Top + lines + whole, Math.Max(0, Count - _seen));
        }

        public string Text(int line) => _text[_from[line]..(line + 1 < Count ? _from[line + 1] : _text.Length)];
        public float Y(int line) => _y + (line - Top) * _height;
        public int From(int line) => _from[line];
        public int LineAt(float y) => Math.Clamp(Top + (int)Math.Floor((y - _y) / _height), Top, Count - 1);

        /// <summary>The line of a place in the text (between two lines: the second).</summary>
        public int Of(int at) => Math.Max(0, _from.FindLastIndex(f => f <= at));

        /// <summary>The last place that is on that line.</summary>
        public int End(int line) => line + 1 < Count ? Before(_text, _from[line + 1]) : _text.Length;

        public float Across(int at)
        {
            int line = Of(at);
            return _stops[line][Math.Min(at - _from[line], _stops[line].Length - 1)];
        }

        public int Nearest(int line, float across)
        {
            int best = _from[line];
            for (int i = best, end = End(line); i <= end; i++)
                if (Math.Abs(_stops[line][i - _from[line]] - across) < Math.Abs(_stops[line][best - _from[line]] - across) && !(i < _text.Length && i > 0 && char.IsSurrogatePair(_text, i - 1)))
                    best = i;
            return best;
        }

        public static int Before(string text, int at) => Math.Max(0, at - (at > 1 && char.IsSurrogatePair(text, at - 2) ? 2 : 1));
    }

    private void Button(UiPainter p, Rectangle r, string label, int row, int column, bool on)
    {
        bool focused = row == _row && column == _column;
        _hit.Add((r, row, column));
        if (focused || on) p.Chosen(r, ring: focused);
        else p.Fill(r, UiTheme.Row);
        p.TextCentered(label, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, focused || on ? UiTheme.ChosenInk : UiTheme.Text);
    }
}
