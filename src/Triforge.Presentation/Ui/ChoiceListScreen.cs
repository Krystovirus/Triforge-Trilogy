using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The choices of a line, opened over it: all of them, the one in use marked. Up / down go through them, A or a click takes
/// one; Back, or a click beside, leaves the line as it was.
/// </summary>
internal sealed class ChoiceListScreen : UiScreen
{
    private readonly Func<Rectangle> _box;
    private readonly IReadOnlyList<(int Value, string Name)> _choices;
    private readonly int _inUse;
    private readonly Action<int> _take, _look;
    private int _at, _looked;
    private double _movedAt;
    private Rectangle _list;
    private float _step = 1, _scroll;
    private bool _showAt = true, _opened;

    /// <param name="box">Where the line's value is drawn now: the list opens under it, or above.</param>
    /// <param name="choices">The choices there are now: their numbers, their names.</param>
    /// <param name="inUse">The one in use.</param>
    /// <param name="take">Run with the one taken, once the list is closed.</param>
    /// <param name="look">Run with the one the player stops on, to show what it does (and with the one in use again when none is taken); null: nothing to show.</param>
    public ChoiceListScreen(Func<Rectangle> box, IEnumerable<(int Value, string Name)> choices, int inUse, Action<int> take, Action<int> look = null)
    {
        _box = box;
        _choices = choices.ToList();
        _inUse = _looked = inUse;
        _take = take;
        _look = look;
        _at = Math.Max(0, _choices.ToList().FindIndex(c => c.Value == inUse));
    }

    /// <summary>The choice the player is on.</summary>
    public int At => _choices[_at].Value;

    internal override bool TouchSized => true;
    internal override bool Over => true;

    public override void Update(UiInput input)
    {
        int n = _choices.Count, was = _at, page = Math.Max(1, (int)(_list.Height / _step) - 1);
        if (input.Back)
        {
            Leave();
            return;
        }
        if (input.Up) _at = _at == 0 ? n - 1 : _at - 1;
        else if (input.Down) _at = _at == n - 1 ? 0 : _at + 1;
        else if (input.PageUp) _at = Math.Max(0, _at - page);
        else if (input.PageDown) _at = Math.Min(n - 1, _at + page);
        _showAt |= _at != was;
        _scroll -= input.Drag + (input.Drag == 0 ? input.Wheel * 2 * _step : 0);

        int pointed = _list.Contains(input.Mouse) ? Math.Clamp((int)((input.Mouse.Y - _list.Y + _scroll) / _step), 0, n - 1) : -1;
        if (pointed >= 0 && (input.MouseMoved || input.Click))
            _at = pointed;
        if (input.Click && pointed < 0)
            Leave();
        else if (input.Click || input.Confirm)
            Take();
        if (IsClosed)
            return;
        if (_at != was)
            _movedAt = Age;
        if (_look != null && _looked != At && Age - _movedAt > 0.12)
            _look(_looked = At);
    }

    private void Take()
    {
        Close();
        _take(At);
    }

    private void Leave()
    {
        Close();
        if (_look != null && _looked != _inUse)
            _look(_inUse);
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        var box = _box();
        int n = _choices.Count, edge = Math.Max(1, (int)(2 * S)), pad = (int)(6 * S), margin = (int)(16 * S), gap = (int)(5 * S);
        float left = 40 * S, right = 24 * S;
        _step = MathF.Round(Math.Max((p.Touching ? 48 : 38) * S, p.LineHeight(UiTextSize.Normal) + 12 * S));
        float widest = _choices.Max(c => p.Measure(c.Name, UiTextSize.Normal).X);
        int w = (int)Math.Min(p.Width - 2 * margin, Math.Max(box.Width, widest + left + right));
        int x = Math.Clamp(box.Right - w, margin, Math.Max(margin, p.Width - margin - w));

        // under the line, else above it, else where there is the most room, never over the keys' help at the foot; a long list
        // scrolls, its lines whole
        int foot = p.Height - (int)(56 * S), under = foot - box.Bottom - gap, above = box.Y - gap - margin;
        int Tall(int room) => Math.Clamp((int)((room - 2 * pad) / _step), 1, n) * (int)_step + 2 * pad;
        int whole = n * (int)_step + 2 * pad;
        bool down = whole <= under || under >= above;
        int h = Tall(down ? under : above), y = down ? box.Bottom + gap : box.Y - gap - h;
        if (h < Math.Min(whole, 5 * _step + 2 * pad))   // (no room on either side: over the line)
        {
            h = Tall(foot - margin);
            y = Math.Clamp(box.Center.Y - h / 2, margin, Math.Max(margin, foot - h));
        }
        var all = new Rectangle(x, y, w, h);
        _list = new Rectangle(all.X, all.Y + pad, all.Width, all.Height - 2 * pad);

        float last = Math.Max(0, n * _step - _list.Height);
        if (!_opened)
            _scroll = _at * _step - MathF.Floor(_list.Height / _step / 2) * _step;   // (the one in use in the middle)
        else if (_showAt)
            _scroll = Math.Clamp(_scroll, (_at + 1) * _step - _list.Height, _at * _step);
        _opened = true;
        _showAt = false;
        _scroll = UiScreens.Within(_scroll, last);

        p.Fill(new Rectangle(all.X - 3 * edge, all.Y - 3 * edge, all.Width + 6 * edge, all.Height + 6 * edge), Color.Black * 0.45f);
        p.Fill(all, UiTheme.Panel);
        p.Frame(new Rectangle(all.X - edge, all.Y - edge, all.Width + 2 * edge, all.Height + 2 * edge), UiTheme.GoldDark, edge);
        p.Clip(_list);
        int bar = last > 0 ? (int)(14 * S) : 0;
        for (int i = Math.Max(0, (int)(_scroll / _step)); i < n && i * _step < _scroll + _list.Height; i++)
        {
            var r = new Rectangle(_list.X + pad, (int)(_list.Y + i * _step - _scroll), _list.Width - 2 * pad - bar, (int)_step);
            bool on = i == _at;
            if (on) p.Chosen(r, ring: false);
            var ink = on ? UiTheme.ChosenInk : UiTheme.Text;
            if (_choices[i].Value == _inUse)
            {
                int d = Math.Max(4, (int)(8 * S));
                p.Fill(new Rectangle(r.X + (int)(14 * S), r.Center.Y - d / 2, d, d), on && UiStyle.Classic ? UiTheme.ChosenText : UiTheme.Gold);
            }
            p.Text(p.Ellipsis(_choices[i].Name, r.Width - left, UiTextSize.Normal), r.X + left - pad, r.Center.Y - p.LineHeight(UiTextSize.Normal) / 2, ink);
        }
        p.Clip(null);
        if (last > 0)
        {
            int bw = Math.Max(2, (int)(6 * S)), thumb = (int)Math.Max(24 * S, _list.Height * _list.Height / (n * _step));
            p.Fill(new Rectangle(_list.Right - pad - bw, _list.Y, bw, _list.Height), UiTheme.ScrollTrack);
            p.Fill(new Rectangle(_list.Right - pad - bw, (int)(_list.Y + (_list.Height - thumb) * _scroll / last), bw, thumb), UiTheme.Scroll);
        }
    }
}
