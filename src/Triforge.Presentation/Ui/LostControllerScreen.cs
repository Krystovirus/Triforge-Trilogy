using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// A player's controller is not there any more: the game waits. Plugged in again, it is theirs; a button on another one that nobody has,
/// and that one is. Or the others go on without them, or see who plays.
/// </summary>
internal sealed class LostControllerScreen : UiScreen
{
    private int _player = Party.Missing, _cursor;
    private readonly HashSet<int> _there = new(Enumerable.Range(0, Party.Touch).Where(Party.IsThere));
    private readonly List<Rectangle> _rects = new();

    internal override bool TouchSized => true;

    private static string[] Items(int player) => new[] { EngineTexts.PlayersWithout.Format(player + 1), EngineTexts.PlayersTitle.Text };

    public override void Update(UiInput input)
    {
        _player = Party.Missing;
        if (_player < 0)
        {
            Party.ScreenOpen();
            Close();   // (it is back)
            return;
        }
        var seats = Party.Seats;
        for (int d = 0; d < Party.Touch; d++)
        {
            bool there = Party.IsThere(d), came = there && _there.Add(d);
            if (!there)
                _there.Remove(d);
            if (!there || seats.Any(s => s.Device == d) || !came && !Party.Touched(d))
                continue;
            seats[_player].Device = d;
            if (Party.Missing < 0)
                Party.Set(seats.ToArray());
            return;
        }
        if (Age < 0.35)
            return;
        if (input.Up || input.Down) _cursor = 1 - _cursor;
        bool click = false;
        for (int i = 0; i < _rects.Count; i++)
            if (_rects[i].Contains(input.Mouse) && (input.MouseMoved || input.Click))
                (_cursor, click) = (i, input.Click);
        if (!input.Confirm && !click)
            return;
        Close();
        if (_cursor == 0)
            Party.Set(seats.Where((_, i) => i != _player).ToArray());
        else
            UiScreens.Open(new PlayersScreen());
    }

    public override void Draw(UiPainter p)
    {
        int player = Math.Max(0, _player);
        float S = p.S, pad = 30 * S, w = Math.Min(p.Width - 32 * S, 620 * S), normal = p.LineHeight(UiTextSize.Normal), rowH = normal + 18 * S;
        string title = EngineTexts.PlayersLostTitle.Format(player + 1);
        w = Math.Min(p.Width - 32 * S, Math.Max(w, p.Measure(title, UiTextSize.Title).X + 2 * pad));
        var lines = p.Wrap(EngineTexts.PlayersLostText.Text, w - 2 * pad, UiTextSize.Normal);
        var items = Items(player);
        float h = 2 * pad + p.LineHeight(UiTextSize.Title) + 12 * S + lines.Count * normal + 20 * S + items.Length * (rowH + 6 * S) - 6 * S;
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(8 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Panel(box);
        float y = box.Y + pad;
        p.TextCentered(p.Ellipsis(title, w - 2 * pad, UiTextSize.Title), box.Center.X, y,
            player < Party.Seats.Count ? PlayerColors.Text(Party.Seats[player].Color) : UiTheme.Section, UiTextSize.Title);
        y += p.LineHeight(UiTextSize.Title) + 12 * S;
        foreach (var l in lines)
        {
            p.TextCentered(l, box.Center.X, y, UiTheme.Text);
            y += normal;
        }
        y += 20 * S;
        _rects.Clear();
        for (int i = 0; i < items.Length; i++)
        {
            var r = new Rectangle((int)(box.X + pad), (int)y, (int)(w - 2 * pad), (int)rowH);
            _rects.Add(r);
            p.Fill(r, i == _cursor ? UiTheme.Gold : UiTheme.Row);
            if (i == _cursor) p.Ringed(r);
            p.TextCentered(p.Ellipsis(items[i], r.Width - 30 * S, UiTextSize.Normal), r.Center.X, y + 9 * S, i == _cursor ? UiTheme.ChosenText : UiTheme.Text);
            y += rowH + 6 * S;
        }
    }
}
