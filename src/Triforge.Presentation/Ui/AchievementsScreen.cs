using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Achievements;
using Triforge.Retro;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The game file's achievements (the pause menu's Achievements): a tab per set (the game's own, then each mod's), its
/// count, a filter (all, earned, locked), and each achievement with its icon, name and what to do (a hidden one "???"
/// until unlocked), its state in words (earned and the day, its progress, locked), and a small Triforce when it was
/// earned clean (no state loaded, no faster game, no debug mode), explained above the list. In a profile that has RetroAchievements: the
/// site's set alone, the ones under way first, and how the connection goes.
/// </summary>
internal sealed class AchievementsScreen : UiScreen
{
    private int _tab, _top, _visible = 6, _filter;   // _filter: 0 all, 1 earned, 2 locked
    private readonly List<string> _sources;
    private readonly List<Rectangle> _tabRects = new();

    // A line of the list, whoever's achievement it is.
    private sealed record Row(string Name, string Text, bool Done, Action<UiPainter, Rectangle> Icon, string Day, bool Clean, string Count, float Part, string Worth);

    public AchievementsScreen()
    {
        _sources = RetroPlay.Chosen ? new() { null } : AchievementBook.All.Select(a => a.Source).Distinct().ToList();
        if (_sources.Count == 0)
            _sources.Add(Achievement.GameSource);
    }

    internal override bool TouchSized => true;
    internal override bool TouchBack => true;
    internal override float DragStep => _rowStep;
    private float _rowStep = 70;

    private readonly List<Rectangle> _filterRects = new();

    private List<Row> Items => (RetroPlay.Chosen ? RetroPlay.All.Select(Of) : AchievementBook.All.Where(a => a.Source == _sources[_tab]).Select(Of))
        .Where(r => _filter == 0 || (_filter == 1) == r.Done).ToList();

    private static string DayOf(DateTime? at) => at is { } day ? EngineTexts.AchEarnedOn.Format(day.ToString("d MMM yyyy", CultureInfo.InvariantCulture)) : EngineTexts.AchEarned.Text;

    private static Row Of(Achievement a)
    {
        bool secret = a.Hidden && !a.IsUnlocked;
        return new Row(secret ? EngineTexts.AchSecretName : Language.Say(a.Name), secret ? EngineTexts.AchSecretText : Language.Say(a.Description), a.IsUnlocked,
            (p, box) => AchievementArt.Icon(p, box, a), a.IsUnlocked ? DayOf(a.UnlockedAt) : null, a.Clean,
            !a.IsUnlocked && a.Goal > 0 ? $"{a.Progress}/{a.Goal}" : null, a.Goal > 0 ? a.Progress / (float)a.Goal : 0, null);
    }

    private static Row Of(RetroAchievement a) => new(a.Title, a.Description, a.Unlocked, (p, box) => RetroSigns.Badge(p, box, a, a.Unlocked), a.Unlocked ? DayOf(a.At) : null, false,
        !a.Unlocked && a.Progress is { Length: > 0 } ? a.Progress : null, a.Percent / 100, EngineTexts.RetroPoints.Format(a.Points));

    // A set's name and how many of it are earned.
    private string Tab(int i)
    {
        if (RetroPlay.Chosen)
            return RetroPlay.Game is { } g ? $"{RetroSigns.Name}  {RetroPlay.All.Count(a => a.Unlocked)}/{g.Total}" : RetroSigns.Name;
        var set = AchievementBook.All.Where(a => a.Source == _sources[i]).ToList();
        return $"{AchievementArt.NameOf(_sources[i])}  {set.Count(a => a.IsUnlocked)}/{set.Count}";
    }

    // What keeps them from being earned now; null: nothing.
    private static string Trouble => RetroPlay.Chosen ? RetroSigns.Said : AchievementBook.Active ? null : AchievementBook.File == 0 ? EngineTexts.AchNoFile : EngineTexts.AchOff;

    private static string[] Filters => new[] { EngineTexts.AchFilterAll.Text, EngineTexts.AchFilterEarned.Text, EngineTexts.AchFilterLocked.Text };

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.PrevTab || input.NextTab)
        {
            int n = _sources.Count, d = input.NextTab ? 1 : -1;
            _tab = (_tab + d + n) % n;
            _top = 0;
        }
        if (input.Left || input.Right)
        {
            _filter = (_filter + (input.Right ? 1 : 2)) % 3;
            _top = 0;
        }
        for (int i = 0; i < _filterRects.Count; i++)
            if (input.Click && _filterRects[i].Contains(input.Mouse))
            {
                _filter = i;
                _top = 0;
            }
        int count = Items.Count;
        if (input.Up) _top = Math.Max(0, _top - 1);
        if (input.Down) _top = Math.Min(Math.Max(0, count - _visible), _top + 1);
        if (input.PageUp) _top = Math.Max(0, _top - _visible);
        if (input.PageDown) _top = Math.Min(Math.Max(0, count - _visible), _top + _visible);
        if (input.Wheel != 0)
            _top = (int)UiScreens.Within(_top - input.Wheel, count - _visible);
        for (int i = 0; i < _tabRects.Count; i++)
            if (input.Click && _tabRects[i].Contains(input.Mouse))
            {
                _tab = i;
                _top = 0;
            }
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        int W = p.Width, H = p.Height;
        p.Background();
        p.Glow(new Vector2(W * 0.3f, 60 * S), 520 * S, 160 * S, UiTheme.Gold * 0.08f);
        float lw = p.Logo(M, 22 * S, 46 * S);
        // (a low screen, a phone's: the sets' names in the title's place, for one more line of the list)
        bool low = H < 560 * S;
        if (!low)
            p.Text(EngineTexts.AchTitle, M + lw + 22 * S, 26 * S, UiTheme.Text, UiTextSize.Title);

        // the tabs: the sets, each with its count
        _tabRects.Clear();
        float ty = low ? 30 * S : 92 * S;
        float left = M + (low ? lw + 22 * S : 0);
        float tx = left + p.Glyph("PrevTab", left, ty + (p.LineHeight(UiTextSize.Large) - p.LineHeight(UiTextSize.Small)) / 2) + 26 * S;
        for (int i = 0; i < _sources.Count; i++)
        {
            string name = Tab(i);
            var m = p.Measure(name, UiTextSize.Large);
            var r = new Rectangle((int)(tx - 12 * S), (int)(ty - 6 * S), (int)(m.X + 24 * S), (int)(m.Y + 14 * S));
            _tabRects.Add(r);
            bool on = i == _tab;
            if (on)
            {
                p.Fill(r, UiTheme.Selection);
                p.Fill(new Rectangle(r.X, r.Bottom - (int)(3 * S), r.Width, (int)(3 * S)), UiTheme.Gold);
            }
            p.Text(name, tx, ty, on ? UiTheme.Gold : UiTheme.Dim, UiTextSize.Large);
            tx += m.X + 36 * S;
        }
        p.Glyph("NextTab", tx - 10 * S, ty + (p.LineHeight(UiTextSize.Large) - p.LineHeight(UiTextSize.Small)) / 2);
        float lineY = ty + Math.Max(34 * S, p.LineHeight(UiTextSize.Large) + 10 * S);
        p.Fill(new Rectangle((int)M, (int)lineY, (int)(W - 2 * M), 1), UiTheme.PanelLine);

        // the filter, three cases (the one in use lit, underlined), and what the small Triforce means
        var filters = Filters;
        float fy = lineY + 14 * S, fh = Math.Max(34 * S, p.LineHeight(UiTextSize.Normal) + 10 * S);
        // the note takes what is left of the line, on two lines when it needs them
        float casesW = 0;
        foreach (var f in filters) casesW += p.Measure(f, UiTextSize.Normal).X + 40 * S;
        float glyphW = p.Glyph("LeftRight", 0, 0, draw: false);
        int ns = (int)(16 * S * p.TextZoom);
        float noteRoom = W - M - (M + casesW + 12 * S + glyphW + 28 * S) - ns - 10 * S;
        string said = !RetroPlay.Chosen ? EngineTexts.AchCleanNote : RetroPlay.Player is { } who ? EngineTexts.RetroCasual.Format(who) : "";
        var note = p.Wrap(said, Math.Max(40 * S, noteRoom), UiTextSize.Small, 2);
        float small = p.LineHeight(UiTextSize.Small);
        fh = Math.Max(fh, note.Count * small + 8 * S);
        _filterRects.Clear();
        float fx = M;
        for (int i = 0; i < filters.Length; i++)
        {
            float fw = p.Measure(filters[i], UiTextSize.Normal).X + 36 * S;
            var fr = new Rectangle((int)fx, (int)fy, (int)fw, (int)fh);
            _filterRects.Add(fr);
            bool on = i == _filter;
            p.Fill(fr, on ? UiTheme.CaseOn : UiTheme.Value);
            if (on) p.Fill(new Rectangle(fr.X, fr.Bottom - Math.Max(2, (int)(3 * S)), fr.Width, Math.Max(2, (int)(3 * S))), UiTheme.Gold);
            p.TextCentered(filters[i], fr.Center.X, fr.Y + (fh - p.LineHeight(UiTextSize.Normal)) / 2, on ? UiTheme.CaseOnText : UiTheme.Dim);
            fx = fr.Right + 4 * S;
        }
        fx += 12 * S;
        p.Glyph("LeftRight", fx, fy + (fh - p.LineHeight(UiTextSize.Small)) / 2);
        {
            float nw = 0;
            foreach (var l in note) nw = Math.Max(nw, p.Measure(l, UiTextSize.Small).X);
            float ny = fy + (fh - note.Count * small) / 2;
            if (!RetroPlay.Chosen)
                AchievementArt.Triforce(p, new Rectangle((int)(W - M - nw - 10 * S - ns), (int)(fy + (fh - ns) / 2), ns, ns), UiTheme.Gold);
            foreach (var l in note)
            {
                p.Text(l, W - M - nw, ny, UiTheme.Dim, UiTextSize.Small);
                ny += small;
            }
        }

        float listY = fy + fh + 14 * S;
        var list = new Rectangle((int)M, (int)listY, (int)(W - 2 * M), (int)(H - 64 * S - listY));
        p.Panel(list, UiMetal.Gold);
        var items = Items;
        float rowH = Math.Max(76 * S, p.LineHeight(UiTextSize.Normal) + p.LineHeight(UiTextSize.Small) + 32 * S), pad = 14 * S;
        _rowStep = rowH;
        _visible = Math.Max(1, (int)((list.Height - 2 * pad) / rowH));
        _top = Math.Clamp(_top, 0, Math.Max(0, items.Count - _visible));
        string trouble = Trouble;
        if (trouble != null)
            p.TextCentered(trouble, list.Center.X, list.Y + pad, UiTheme.Warn, UiTextSize.Small);
        float listTop = list.Y + pad + (trouble == null ? 0 : p.LineHeight(UiTextSize.Small) + 6 * S);
        if (items.Count == 0 && (trouble == null || !RetroPlay.Chosen))
            p.TextCentered(EngineTexts.AchNone, list.Center.X, listTop + 20 * S, UiTheme.Dim);
        for (int i = 0; i < _visible && _top + i < items.Count; i++)
        {
            var a = items[_top + i];
            var r = new Rectangle(list.X + (int)pad, (int)(listTop + i * rowH), list.Width - (int)(2 * pad) - (int)(12 * S), (int)(rowH - 6 * S));
            if (r.Bottom > list.Bottom - pad)
                break;
            p.Fill(r, a.Done ? UiTheme.Gold * 0.07f : UiTheme.BarBack * 0.6f);
            var icon = new Rectangle(r.X + (int)(12 * S), r.Y + (int)(10 * S), r.Height - (int)(20 * S), r.Height - (int)(20 * S));
            a.Icon(p, icon);
            float x = icon.Right + 18 * S, right = r.Right - 18 * S;
            float infoW = 250 * S * p.TextZoom;
            p.Text(p.Ellipsis(a.Name, right - infoW - x, UiTextSize.Normal), x, r.Y + 10 * S, a.Done ? UiTheme.Gold : UiTheme.Text);
            p.Text(p.Ellipsis(a.Text, right - infoW - x, UiTextSize.Small), x,
                r.Y + 14 * S + p.LineHeight(UiTextSize.Normal), UiTheme.Dim, UiTextSize.Small);

            // on the right: the day it was unlocked (a star: clean), or its progress; what it is worth on the site under it
            float iy = r.Y + (r.Height - p.LineHeight(UiTextSize.Small) * (a.Worth == null ? 1 : 2)) / 2;
            if (a.Worth != null)
                p.TextRight(a.Worth, right, iy + p.LineHeight(UiTextSize.Small), UiTheme.Dim, UiTextSize.Small);
            if (a.Done)
            {
                p.TextRight(a.Day, right, iy, UiTheme.Gold, UiTextSize.Small);
                if (a.Clean)
                {
                    int ts = (int)(16 * S * p.TextZoom);
                    AchievementArt.Triforce(p, new Rectangle((int)(right - p.Measure(a.Day, UiTextSize.Small).X - 12 * S - ts),
                        (int)(r.Center.Y - ts / 2f), ts, ts), UiTheme.Gold);
                }
            }
            else if (a.Count != null)
            {
                float bw = infoW - 70 * S;
                var bar = new Rectangle((int)(right - bw), (int)(iy + p.LineHeight(UiTextSize.Small) / 2 - 4 * S), (int)bw, (int)(8 * S));
                p.Fill(bar, UiTheme.BarBack);
                p.Fill(new Rectangle(bar.X, bar.Y, (int)(bar.Width * Math.Clamp(a.Part, 0, 1)), bar.Height), UiTheme.Teal);
                p.TextRight(a.Count, bar.X - 10 * S, iy, UiTheme.Dim, UiTextSize.Small);
            }
            else
                p.TextRight(EngineTexts.AchLocked, right, iy, UiTheme.Dim, UiTextSize.Small);
        }
        if (items.Count > _visible)
        {
            float trackH = list.Height - 2 * pad, thumbH = Math.Max(24 * S, trackH * _visible / items.Count);
            float thumbY = list.Y + pad + (trackH - thumbH) * _top / Math.Max(1, items.Count - _visible);
            p.Fill(new Rectangle(list.Right - (int)(14 * S), (int)(list.Y + pad), (int)(4 * S), (int)trackH), UiTheme.BarBack);
            p.Fill(new Rectangle(list.Right - (int)(14 * S), (int)thumbY, (int)(4 * S), (int)thumbH), UiTheme.Gold * 0.8f);
        }

        p.Hints(M, H - 42 * S, (EngineTexts.KeysUpDown, EngineTexts.HintScroll), (EngineTexts.KeysPages, EngineTexts.HintPage),
            (EngineTexts.KeysLeftRight, EngineTexts.HintFilter), (EngineTexts.KeysTab, EngineTexts.HintTab), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }
}
