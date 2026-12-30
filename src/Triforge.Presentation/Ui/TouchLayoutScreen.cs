using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;
using Triforge.Presentation.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The touch screen's buttons as the player wants them (the options' Touch tab): each group is framed and dragged with a finger, over the game
/// as it is played; a button tapped opens the list of what it can do (<see cref="TouchActions"/>); others are added. Done keeps them, Reset
/// puts them all back.
/// </summary>
internal sealed class TouchLayoutScreen : UiScreen
{
    private TouchPad.Part? _held;
    private Point _last;
    private Rectangle _done, _reset, _add, _panel;
    private string _chosen;   // (the button whose list is open)
    private Point _down;
    private bool _moved;

    public TouchLayoutScreen() => TouchPad.Editing = true;

    internal override bool TouchSized => true;
    internal override bool TakesDrag => true;
    internal override bool Alone => true;

    public override void OnClose()
    {
        TouchPad.Editing = false;
        GameSettings.Save();
    }

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Click)
        {
            if (_done.Contains(input.Mouse)) { Close(); return; }
            if (_reset.Contains(input.Mouse)) { TouchPad.PutBack(); return; }
            if (_add.Contains(input.Mouse) && TouchPad.Added < TouchPad.MostAdded)
            {
                Choose(null, "", v => TouchPad.AddOne(v));
                return;
            }
            (_down, _moved) = (input.Mouse, false);
            // the smallest group under the finger (a small one may lie over a big one)
            _held = TouchPad.Parts().Where(p => p.Box.Contains(input.Mouse)).OrderBy(p => p.Box.Width * p.Box.Height)
                .Select(p => (TouchPad.Part?)p.Part).FirstOrDefault();
            _last = input.Mouse;
        }
        if (!input.MouseDown)
        {
            // (a tap: let go where it came down)
            if (_held is TouchPad.Part.Cross or TouchPad.Part.Menu or TouchPad.Part.Fast)
                _held = null;
            if (_held != null && !_moved && TouchPad.ButtonAt(_down.ToVector2()) is { } b)
                Choose(b.Slot, b.Act, v => TouchPad.Does(b.Slot, v));
            _held = null;
        }
        _moved |= Vector2.Distance(input.Mouse.ToVector2(), _down.ToVector2()) > 6 * TouchPad.Density;
        if (_held is { } part && _moved && input.Mouse != _last)
        {
            TouchPad.Move(part, (input.Mouse - _last).ToVector2());
            _last = input.Mouse;
        }
    }

    // What a button does, in a list in the middle (the buttons are drawn over everything); one that was added may be taken away, one of the
    // controller's not shown.
    private void Choose(string slot, string act, Action<string> take)
    {
        var all = TouchActions.All().ToList();
        if (slot != null)
            all.Add((TouchActions.Nothing, slot.StartsWith("Own", StringComparison.Ordinal) ? EngineTexts.TouchLayoutTakeAway : EngineTexts.TouchLayoutHide));
        _chosen = slot;
        var list = new ChoiceListScreen(() => _panel, all.Select((a, i) => (i, a.Name)), all.FindIndex(a => a.Act == act), v => take(all[v].Act));
        list.Closed += () => _chosen = null;
        UiScreens.Open(list);
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        foreach (var (part, box) in TouchPad.Parts())
        {
            var r = box;
            r.Inflate((int)(5 * S), (int)(5 * S));
            p.Fill(r, Color.White * (part == _held ? 0.16f : 0.06f));
            p.Frame(r, part == _held ? UiTheme.Gold : UiTheme.Gold * 0.55f, Math.Max(1, (int)(2 * S)));
        }
        if (_chosen != null && TouchPad.BoxOf(_chosen) is { Width: > 0 } its)
        {
            its.Inflate((int)(5 * S), (int)(5 * S));
            p.Fill(its, Color.White * 0.16f);
            p.Frame(its, UiTheme.Gold, Math.Max(2, (int)(3 * S)));
        }
        float w = Math.Min(p.Width * (Upright.Is(p.Width, p.Height) ? 0.8f : 0.44f), 420 * S), pad = 22 * S, bh = 46 * S;
        var lines = p.Wrap(EngineTexts.TouchLayoutText, w - 2 * pad, UiTextSize.Normal);
        float h = pad + p.LineHeight(UiTextSize.Large) + 8 * S + lines.Count * p.LineHeight(UiTextSize.Normal) + 16 * S + bh + 12 * S + bh + pad;
        var panel = _panel = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Panel(panel);
        float y = panel.Y + pad;
        p.TextCentered(EngineTexts.TouchLayoutTitle, panel.Center.X, y, UiTheme.Section, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 8 * S;
        foreach (string l in lines)
        {
            p.TextCentered(l, panel.Center.X, y, UiTheme.Text, UiTextSize.Normal);
            y += p.LineHeight(UiTextSize.Normal);
        }
        y += 16 * S;
        bool more = TouchPad.Added < TouchPad.MostAdded;
        _add = new Rectangle((int)(panel.X + pad), (int)y, (int)(w - 2 * pad), (int)bh);
        p.Fill(_add, UiTheme.Row * (more ? 1 : 0.4f));
        p.TextCentered(EngineTexts.TouchLayoutAdd, _add.Center.X, y + (bh - p.LineHeight(UiTextSize.Normal)) / 2, more ? UiTheme.Text : UiTheme.Dim, UiTextSize.Normal);
        y += bh + 12 * S;
        float bw = (w - 2 * pad - 14 * S) / 2;
        _reset = new Rectangle((int)(panel.X + pad), (int)y, (int)bw, (int)bh);
        _done = new Rectangle((int)(panel.X + pad + bw + 14 * S), (int)y, (int)bw, (int)bh);
        p.Fill(_reset, UiTheme.Row);
        p.Fill(_done, UiTheme.Gold);
        float ty = y + (bh - p.LineHeight(UiTextSize.Normal)) / 2;
        p.TextCentered(EngineTexts.TouchLayoutReset, _reset.Center.X, ty, UiTheme.Text, UiTextSize.Normal);
        p.TextCentered(EngineTexts.TouchLayoutDone, _done.Center.X, ty, UiTheme.ChosenText, UiTextSize.Normal);
    }
}
