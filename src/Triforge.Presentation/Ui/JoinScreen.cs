using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The games open on the other devices of the network: they come by themselves in the list, one press joins one. Nothing to type. While
/// there is none, what to do on the other device; not let in, why.
/// </summary>
internal sealed class JoinScreen : UiScreen
{
    private readonly NetParty _net = NetParty.Now;
    private readonly List<Rectangle> _rects = new();
    private List<FoundGame> _games = new();
    private string _chosen;   // a game's id; "": the player's name, under them
    private Rectangle _back, _name;

    public JoinScreen() => _net.Search(true);

    internal override bool TouchSized => true;
    internal override bool TouchBack => true;
    internal override bool Alone => true;

    private bool Listing => _net.State == NetState.Off;

    public override void OnClose()
    {
        _net.Search(false);
        if (_net.State is NetState.Joining or NetState.Refused)
            _net.Leave();
    }

    public override void Update(UiInput input)
    {
        if (!Listing)
        {
            // on its way, or not let in: back to the list
            if (input.Back || _net.State == NetState.Refused && (input.Confirm || input.Click && _back.Contains(input.Mouse)))
            {
                _net.Leave();
                _net.Search(true);
            }
            return;
        }
        if (input.Back)
        {
            Close();
            return;
        }
        _games = _net.Games.ToList();
        int cursor = Chosen(), rows = _games.Count + 1;
        if (input.Up) cursor = (cursor + rows - 1) % rows;
        if (input.Down) cursor = (cursor + 1) % rows;
        bool click = false, points = input.MouseMoved || input.Click;
        for (int i = 0; i < _rects.Count && i < _games.Count; i++)
            if (_rects[i].Contains(input.Mouse) && points)
                (cursor, click) = (i, input.Click);
        if (_name.Contains(input.Mouse) && points)
            (cursor, click) = (_games.Count, input.Click);
        if (input.Up || input.Down || points || cursor < _games.Count)
            _chosen = cursor == _games.Count ? "" : _games[cursor].Id;
        if (!(input.Confirm && Age > 0.35 || click))
            return;
        if (cursor == _games.Count)
            _net.AskName();
        else if (!_games[cursor].Full)
            _net.Join(_games[cursor]);
    }

    // The line chosen: a game, or the name under them (the only line while there is no game; the first game found is chosen by itself, unless the player went to the name).
    private int Chosen() => _chosen == "" ? _games.Count : Math.Max(0, _games.FindIndex(g => g.Id == _chosen));

    public override void Draw(UiPainter p)
    {
        float S = p.S, normal = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small), title = p.LineHeight(UiTextSize.Title);
        float w = Math.Min(p.Width - 24 * S, 820 * S), pad = Math.Min(30 * S, w * 0.04f), inner = w - 2 * pad, rowH = normal + small + 24 * S, gap = 8 * S;
        var state = _net.State;
        string head = (state == NetState.Refused ? EngineTexts.NetRefused.Format(_net.HostName) : EngineTexts.NetTitle.Text);
        var heads = p.Wrap(head, inner, UiTextSize.Title);

        // the words under the title: what is going on, what to do
        var lines = new List<(string Text, Color Color, UiTextSize Size)>();
        void Say(string text, Color color, UiTextSize size = UiTextSize.Normal)
        {
            foreach (var l in p.Wrap(text, inner, size))
                lines.Add((l, color, size));
        }
        int rows = Listing ? _games.Count : 0;
        if (state == NetState.Refused)
            foreach (var why in _net.Why)
                Say(why, UiTheme.Text);
        else if (state is NetState.Joining or NetState.Joined)
            Say(_net.IsLetIn ? EngineTexts.NetLetIn.Format(_net.HostName) : EngineTexts.NetJoining.Format(_net.HostName), UiTheme.Text);
        else
        {
            Say(EngineTexts.NetLooking.Text, rows == 0 ? UiTheme.Text : UiTheme.Dim, rows == 0 ? UiTextSize.Normal : UiTextSize.Small);
            if (rows == 0 && Age > 2.5)
            {
                Say(EngineTexts.NetHow.Format(EngineTexts.PlayersNetwork.Text), UiTheme.HelpText);
                Say(EngineTexts.NetSame.Text, UiTheme.HelpText);
            }
        }
        var end = new List<string>(rows > 0 ? p.Wrap(EngineTexts.NetOwnWaits.Text, inner, UiTextSize.Small) : new List<string>());
        float wordsH = lines.Sum(l => p.LineHeight(l.Size) + 3 * S), foot = p.Touching ? UiScreens.BackRoom * S : small + 18 * S;
        float h = 2 * pad + heads.Count * title + 12 * S + wordsH + rows * (rowH + gap) + (rows > 0 ? 10 * S + end.Count * small : 0) + (Listing ? normal + 34 * S : 0) + (state == NetState.Refused ? normal + 34 * S : 0) + 12 * S + foot;
        h = Math.Max(h, 260 * S);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(8 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.6f);
        p.Panel(box);
        float x = box.X + pad, y = box.Y + pad;
        foreach (var l in heads)
        {
            p.Text(l, x, y, UiTheme.Section, UiTextSize.Title);
            y += title;
        }
        y += 12 * S;
        foreach (var (text, color, size) in lines)
        {
            p.Text(text, x, y, color, size);
            y += p.LineHeight(size) + 3 * S;
        }
        y += 8 * S;
        _rects.Clear();
        int cursor = Chosen();
        for (int i = 0; i < rows; i++)
        {
            var g = _games[i];
            var r = new Rectangle((int)x, (int)y, (int)inner, (int)rowH);
            _rects.Add(r);
            bool on = i == cursor;
            p.Fill(r, on ? UiTheme.Gold : UiTheme.Row);
            if (on) p.Ringed(r);
            string under = g.Full ? EngineTexts.PlayersFull.Text : EngineTexts.NetPlayers.Format(g.Players);
            if (g.Version != NetParty.Version) under += "   ·   " + EngineTexts.NetOtherVersion.Format(g.Version);
            p.Text(p.Ellipsis(EngineTexts.NetGame.Format(g.Name), inner - 40 * S, UiTextSize.Normal), r.X + 20 * S, r.Y + 10 * S, on ? UiTheme.ChosenText : UiTheme.Text);
            p.Text(p.Ellipsis(under, inner - 40 * S, UiTextSize.Small), r.X + 20 * S, r.Y + 12 * S + normal, on ? UiTheme.ChosenText : UiTheme.Dim, UiTextSize.Small);
            y += rowH + gap;
        }
        if (rows > 0)
        {
            y += 2 * S;
            foreach (var l in end)
            {
                p.Text(l, x, y, UiTheme.HelpText, UiTextSize.Small);
                y += small;
            }
        }
        _name = Rectangle.Empty;
        if (Listing)
        {
            _name = new Rectangle((int)x, (int)(y + 10 * S), (int)inner, (int)(normal + 16 * S));
            bool on = cursor >= rows;
            p.Fill(_name, on ? UiTheme.RowSel : UiTheme.Row);
            if (on) p.Ringed(_name);
            float ty = _name.Y + 8 * S, nameW = p.Measure(EngineTexts.NetMyName.Text, UiTextSize.Normal).X;
            p.Text(EngineTexts.NetMyName, _name.X + 20 * S, ty, UiTheme.Text);
            p.TextRight(p.Ellipsis(_net.MyName, inner - nameW - 90 * S, UiTextSize.Normal) + "   >", _name.Right - 20 * S, ty, UiTheme.Dim);
        }
        _back = Rectangle.Empty;
        if (state == NetState.Refused)
        {
            _back = new Rectangle((int)x, (int)(y + 8 * S), (int)inner, (int)(normal + 18 * S));
            p.Fill(_back, UiTheme.Gold);
            p.Ringed(_back);
            p.TextCentered(EngineTexts.HintBack, _back.Center.X, _back.Y + 9 * S, UiTheme.ChosenText);
        }
        var hints = rows > 0 ? new[] { (EngineTexts.KeysUpDown.Text, EngineTexts.HintChoose.Text), (EngineTexts.KeysConfirm.Text, EngineTexts.HintSelect.Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) }
            : Listing ? new[] { (EngineTexts.KeysConfirm.Text, EngineTexts.HintSelect.Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) } : new[] { (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) };
        p.Hints(box.Center.X - p.HintsWidth(hints) / 2, box.Bottom - pad - small + 6 * S, hints);
    }
}
