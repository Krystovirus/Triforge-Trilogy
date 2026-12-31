using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Engine.Play;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host.Panel;

/// <summary>
/// The players' map: a page for the dungeon Link is in, one for each world (left and right), with everybody's head; beside it a card for each player.
/// A card chosen (up and down) turns to the page where that player is; A takes this device's player there.
/// </summary>
internal sealed class PlayersMapScreen : UiScreen
{
    private enum Page { Dungeon, Light, Dark }

    private sealed record Shown(int Number, PlayerColor Color, string Name, ModImage Head, int Health, int Magic, bool Dark, string Where, int? Room, bool SameDungeon);

    private readonly PanelPainter _maps = new();
    private readonly List<(Rectangle Box, Action Do)> _touch = new();
    private Rectangle _mapBox;
    private Page _page;
    private int _chosen, _floor;   // (_chosen: a player's number)
    private object _dungeon;

    public PlayersMapScreen()
    {
        _chosen = Party.Asking + 1;
        _page = PanelMaps.InDungeon is { } d ? Page.Dungeon : PanelMaps.Link().Dark ? Page.Dark : Page.Light;
        (_dungeon, _floor) = PanelMaps.InDungeon ?? (null, 0);
    }

    /// <summary>Once an update: A was pressed on one of the game's maps by a player of this device.</summary>
    public static void OpenAsked()
    {
        if (Messaging.PlayersMapAsked is >= 0 and var link)
        {
            Messaging.PlayersMapAsked = -1;
            int player = Worlds.PlayerOf(link);
            if (!UiScreens.IsOpen && player < Party.Seats.Count && Party.Seats[player].IsHere)
                UiScreens.Open(new PlayersMapScreen());
        }
    }

    private static int s_leaves;   // frames

    // The game's own map is still open under this one: he leaves it first, and goes then.
    private static void LeaveTheMap(int player)
    {
        if (Party.Far)
            s_leaves = 120;
        else
            Worlds.In(player, link => { if (link == Partners.Here || !Partners.On) Messaging.LeaveMap(); });
    }

    /// <summary>On the network only what a player holds is told to the others: B, pressed again and again, until he is out of it.</summary>
    public static int Holds()
    {
        if (s_leaves <= 0)
            return 0;
        s_leaves = Messaging.MapIsOpen ? s_leaves - 1 : 0;
        return s_leaves % 16 >= 10 ? 1 : 0;
    }

    internal override bool TouchSized => true;
    internal override bool TouchBack => true;
    internal override bool Alone => true;

    private static List<Shown> Everybody()
    {
        bool dark = PanelMaps.Link().Dark;
        string Here(bool d) => (d ? EngineTexts.MapDark : EngineTexts.MapLight).Text;
        var links = GamePlayers.Instance.Links.Select(l => new Shown(l.Number, l.Color, Party.TitleOf(l.Number - 1), l.Head, l.Health, l.Magic, dark,
            EngineTexts.MapHere.Text, l.Room?.Number, PanelMaps.InDungeon != null));
        var far = GamePlayers.Instance.Elsewhere.Select(f => new Shown(f.Number, f.Color, Party.TitleOf(f.Number - 1), f.Head, f.Health, f.Magic, f.IsDarkWorld,
            f.Dungeon?.ToString() ?? f.ModDungeon?.Name ?? (f.IsIndoors ? EngineTexts.MapIndoors.Text : Here(f.IsDarkWorld)), f.Room?.Number,
            f.Room != null && PanelMaps.InDungeon != null && f.Palace == (byte)Ram.cur_palace_index_x2));
        return links.Concat(far).OrderBy(s => s.Number).ToList();
    }

    private List<Page> Pages => PanelMaps.InDungeon != null ? new() { Page.Dungeon, Page.Light, Page.Dark } : new() { Page.Light, Page.Dark };

    private void Choose(Shown who)
    {
        _chosen = who.Number;
        if (who.SameDungeon && who.Room is int room && PanelMaps.FloorOf(room) is int floor)
            (_page, _floor) = (Page.Dungeon, floor);
        else
            _page = who.Dark ? Page.Dark : Page.Light;
    }

    private void GoThere()
    {
        int who = Party.Asking, to = _chosen - 1;
        if (Party.CanGoTo(who, to) == CanGo.NotPlaying)
            return;
        UiScreens.CloseAll();
        if (Party.GoTo(who, to))
            LeaveTheMap(who);
    }

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        var all = Everybody();
        var pages = Pages;
        if (PanelMaps.InDungeon?.Dungeon is var inside && !Equals(inside, _dungeon))
            (_dungeon, _floor) = (inside, PanelMaps.InDungeon?.Floor ?? 0);
        int at = Math.Max(0, all.FindIndex(s => s.Number == _chosen)), page = Math.Max(0, pages.IndexOf(_page));
        if (input.Left || input.PrevTab) page = (page + pages.Count - 1) % pages.Count;
        if (input.Right || input.NextTab) page = (page + 1) % pages.Count;
        _page = pages[page];
        if (all.Count != 0 && (input.Up || input.Down))
            Choose(all[(at + (input.Up ? all.Count - 1 : 1)) % all.Count]);
        if (_page == Page.Dungeon && (input.PageUp || input.PageDown || input.Wheel != 0)
            && PanelMaps.DungeonFloor(_floor).Next(input.PageUp || input.Wheel > 0 ? 1 : -1) is int next)
            _floor = next;
        if (input.Click)
        {
            foreach (var (box, go) in _touch.ToArray())
                if (box.Contains(input.Mouse))
                {
                    go();
                    return;
                }
            if (_page == Page.Dungeon && _mapBox.Contains(input.Mouse) && _maps.FloorAt(input.Mouse) is int floor)
                _floor = floor;
        }
        else if (input.Confirm && Age > 0.35)
            GoThere();
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, pad = 20 * S, normal = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small), foot = p.Touching ? UiScreens.BackRoom * S - 20 * S : small + 14 * S;
        var box = new Rectangle((int)(10 * S), (int)(10 * S), (int)(p.Width - 20 * S), (int)(p.Height - 20 * S));
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.6f);
        p.Panel(box);
        _touch.Clear();
        var all = Everybody();
        float x = box.X + pad, y = box.Y + pad, inner = box.Width - 2 * pad, tabH = normal + 14 * S, bottom = box.Bottom - pad - foot;
        bool upright = p.Height > p.Width;
        float side = upright ? inner : Math.Clamp(inner * 0.3f, 210 * S, 330 * S), left = upright ? inner : inner - side - pad;

        // the pages
        var pages = Pages;
        float tabW = (left - (pages.Count - 1) * 6 * S) / pages.Count;
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            var r = new Rectangle((int)(x + i * (tabW + 6 * S)), (int)y, (int)tabW, (int)tabH);
            p.Fill(r, page == _page ? UiTheme.Gold : UiTheme.Row);
            p.TextCentered(p.Ellipsis((page == Page.Dungeon ? EngineTexts.MapDungeon : page == Page.Dark ? EngineTexts.MapDark : EngineTexts.MapLight).Text, tabW - 12 * S, UiTextSize.Normal),
                r.Center.X, r.Y + (tabH - normal) / 2, page == _page ? UiTheme.ChosenText : UiTheme.Text);
            _touch.Add((r, () => _page = page));
        }

        // the map
        float cardH = upright ? 74 * S : Math.Min(74 * S, (bottom - y) / all.Count - 8 * S), cardsH = all.Count * (cardH + 8 * S), top = y + tabH + 10 * S;
        _mapBox = new Rectangle((int)x, (int)top, (int)left, (int)((upright ? bottom - cardsH - 10 * S : bottom) - top));
        p.Fill(_mapBox, UiTheme.Value);
        if (_page == Page.Dungeon && PanelMaps.InDungeon != null)
            _maps.WholeFloor(p, _mapBox, _floor);
        else
            _maps.WholeWorld(p, _mapBox, _page == Page.Dark);

        // the players
        float cx = upright ? x : x + left + pad, cy = upright ? _mapBox.Bottom + 10 * S : y;
        foreach (var who in all)
        {
            var r = new Rectangle((int)cx, (int)cy, (int)side, (int)cardH);
            Card(p, r, who);
            var chosen = who;
            _touch.Add((r, () => { if (_chosen == chosen.Number) GoThere(); else Choose(chosen); }));
            cy += cardH + 8 * S;
        }
        bool may = Party.CanGoTo(Party.Asking, _chosen - 1) != CanGo.NotPlaying;
        if (p.Touching)
        {
            // (its Back is drawn at the left: UiScreens)
            if (may)
            {
                float w = p.Measure(EngineTexts.MapGoThere, UiTextSize.Normal).X + 60 * S, h = 46 * S;
                var go = new Rectangle((int)(box.Right - pad - w), (int)(p.Height - UiScreens.BackRoom * S), (int)w, (int)h);
                p.Fill(go, UiTheme.Gold);
                p.TextCentered(EngineTexts.MapGoThere, go.Center.X, go.Y + (h - normal) / 2, UiTheme.ChosenText);
                _touch.Add((go, GoThere));
            }
            return;
        }
        var hints = new List<(string, string)> { (EngineTexts.KeysLeftRight.Text, EngineTexts.PanelMap.Text), (EngineTexts.KeysUpDown.Text, EngineTexts.HintChoose.Text) };
        if (may)
            hints.Add((EngineTexts.KeysConfirm.Text, EngineTexts.MapGoThere.Text));
        hints.Add((EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text));
        p.Hints(box.Center.X - p.HintsWidth(hints.ToArray()) / 2, box.Bottom - pad - small + 4 * S, hints.ToArray());
    }

    private void Card(UiPainter p, Rectangle r, Shown who)
    {
        float S = p.S, small = p.LineHeight(UiTextSize.Small);
        var color = PlayerColors.Of((int)who.Color);
        bool chosen = who.Number == _chosen;
        p.Fill(r, chosen ? UiTheme.RowSel : UiTheme.Row);
        p.Fill(new Rectangle(r.X, r.Y, (int)(5 * S), r.Height), color);
        if (chosen) p.Ringed(r);
        int head = (int)(44 * S);
        p.Image(who.Head, 0, new Rectangle((int)(r.X + 12 * S), r.Center.Y - head / 2, head, head));
        float x = r.X + 66 * S, wide = r.Right - x - 10 * S, y = r.Y + 6 * S;
        p.Text(p.Ellipsis(who.Name, wide, UiTextSize.Small), x, y, PlayerColors.Text((int)who.Color), UiTextSize.Small);
        y += small + 1 * S;
        p.Text(p.Ellipsis(who.Where, wide, UiTextSize.Small), x, y, UiTheme.HelpText, UiTextSize.Small);
        y = r.Bottom - 17 * S;
        // the hearts (eighths), then the magic under them
        int most = Math.Max(1, (Ram.link_health_capacity + 7) / 8);
        float each = Math.Min(12 * S, wide / most), pixel = Math.Max(1, (int)(each / 8));
        for (int i = 0; i < most; i++)
            Heart(p, x + i * each, y - 1 * S, pixel, Math.Clamp((who.Health - i * 8) / 8f, 0, 1));
        p.Fill(new Rectangle((int)x, (int)(r.Bottom - 7 * S), (int)(wide * 0.6f), (int)(3 * S)), UiTheme.Value);
        p.Fill(new Rectangle((int)x, (int)(r.Bottom - 7 * S), (int)(wide * 0.6f * Math.Clamp(who.Magic / 128f, 0, 1)), (int)(3 * S)), new Color(80, 200, 90));
    }

    private static readonly string[] kHeart = { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." };

    private static void Heart(UiPainter p, float x, float y, float pixel, float full)
    {
        for (int j = 0; j < kHeart.Length; j++)
            for (int i = 0; i < 7; i++)
                if (kHeart[j][i] == '#')
                    p.Fill(new Rectangle((int)(x + i * pixel), (int)(y + j * pixel), (int)pixel, (int)pixel), i < full * 7 ? new Color(232, 56, 56) : UiTheme.Value);
    }
}
