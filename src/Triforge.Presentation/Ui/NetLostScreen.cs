using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// On a device that was in another's game: the network is lost (it tries again by itself, and this closes as it is back in), or that game
/// is over for it. One button: back to the player's own game.
/// </summary>
internal sealed class NetLostScreen : UiScreen
{
    private readonly NetParty _net = NetParty.Now;
    private Rectangle _home;

    internal override bool TouchSized => true;
    internal override bool Alone => true;

    public override void Update(UiInput input)
    {
        if (_net.State is not (NetState.Lost or NetState.Over))
        {
            Close();
            return;
        }
        // (what is held as it comes is for the game: not an answer)
        if (Age < 0.8 || !input.Confirm && !(input.Click && _home.Contains(input.Mouse)))
            return;
        Close();
        _net.Leave();
    }

    public override void Draw(UiPainter p)
    {
        bool lost = _net.State == NetState.Lost;
        float S = p.S, pad = 30 * S, normal = p.LineHeight(UiTextSize.Normal), titleH = p.LineHeight(UiTextSize.Title), rowH = normal + 20 * S;
        string title = (lost ? EngineTexts.NetLostTitle : EngineTexts.NetOverTitle).Text;
        float w = Math.Min(p.Width - 32 * S, Math.Max(660 * S, p.Measure(title, UiTextSize.Title).X + 2 * pad));
        var lines = p.Wrap(lost ? EngineTexts.NetLostText.Format(_net.HostName) : string.Join("\n", _net.Why), w - 2 * pad, UiTextSize.Normal);
        float h = 2 * pad + titleH + 14 * S + lines.Count * normal + (lost ? 12 * S + normal : 0) + 22 * S + rowH;
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(8 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.5f);
        p.Panel(box);
        float y = box.Y + pad;
        p.TextCentered(p.Ellipsis(title, w - 2 * pad, UiTextSize.Title), box.Center.X, y, UiTheme.Section, UiTextSize.Title);
        y += titleH + 14 * S;
        foreach (var l in lines)
        {
            p.TextCentered(l, box.Center.X, y, UiTheme.Text);
            y += normal;
        }
        if (lost)
        {
            p.TextCentered(EngineTexts.NetTrying, box.Center.X, y + 12 * S, UiTheme.Dim);
            y += 12 * S + normal;
        }
        y += 22 * S;
        _home = new Rectangle((int)(box.X + pad), (int)y, (int)(w - 2 * pad), (int)rowH);
        p.Fill(_home, UiTheme.Gold);
        p.Ringed(_home);
        p.TextCentered(p.Ellipsis(EngineTexts.NetHome.Text, _home.Width - 30 * S, UiTextSize.Normal), _home.Center.X, y + 10 * S, UiTheme.ChosenText);
    }
}
