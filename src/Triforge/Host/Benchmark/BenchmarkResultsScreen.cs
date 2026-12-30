using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Modding;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>
/// A benchmark's results, in pages: the figures with the time of the pictures through it, beside the last time's; what each step
/// of a picture weighs; the settings to change, tried before they are kept; the mods; the rest. They stay in the profile.
/// </summary>
internal sealed class BenchmarkResultsScreen : UiScreen
{
    private enum Page { Main, Weight, Advice, Mods, More }

    private sealed record Row(string Name, double Cpu, double Gpu, bool Within = false);   // (Within: a setting, a part of the line above)

    // the processor's and the graphics card's marks: told apart by every eye on the panels' color
    private static readonly Color s_cpu = new(0xD0, 0x8A, 0x22), s_gpu = new(0x4C, 0x93, 0xD6);

    private readonly Benchmark _what;
    private readonly BenchmarkResult _r, _then;
    private readonly bool _fresh;
    private readonly string _differs;
    private readonly List<(Rectangle At, Action Do)> _hit = new();
    private List<(string Label, Action Do)> _buttons = new();
    private Page _page;
    private int _button, _section = -1;   // -1: all of them
    private float _scroll, _most;
    private bool _kept, _copied;
    private readonly BenchmarkTarget[] _targets;
    private int _target;
    private Point _mouse;

    /// <param name="then">those to set it beside, null: none</param>
    /// <param name="fresh">just measured (else opened again)</param>
    public BenchmarkResultsScreen(Benchmark what, BenchmarkResult result, BenchmarkResult then, bool fresh)
    {
        (_what, _r, _then, _fresh) = (what, result, then, fresh);
        _differs = then == null ? "" : BenchmarkResults.Differs(result, then);
        // (after a trial, what was advised before it for a frame rate it was not for stays, when it should do: it may ask for less)
        bool trial = fresh && result.Tried.Count != 0;
        _targets = result.Targets.Select(t => trial && t.Fps != result.GoalFps && then?.Targets.FirstOrDefault(b => b.Fps == t.Fps && b.IsReached) is { } before ? before : t).ToArray();
        _target = Math.Max(0, Array.FindIndex(_targets, t => t.Fps == result.GoalFps));
        if (trial)
            _page = Page.Advice;
        if (Enum.TryParse<Page>(LaunchArgs.Get("TF_BENCHPAGE"), ignoreCase: true, out var page))   // (a test's picture)
            _page = page;
        SetButtons();
    }

    public override bool ShowsGame => false;
    internal override bool TouchSized => true;

    private BenchmarkFigures F => _section < 0 ? _r.Overall : _r.Sections[_section];

    private void SetButtons()
    {
        _buttons = new();
        if (_page == Page.Advice && _fresh && !_kept)
        {
            if (Target is { Advice.Count: > 0 } t && (t.Advice.Any(IsTried) || Ready))
                _buttons.Add((EngineTexts.BenchKeep, Keep));
            if (Target is { Advice.Count: > 0 } && !Ready)
                _buttons.Add((EngineTexts.BenchTry, () => BenchmarkMenu.PlayOrTell(_what, _r.Options, Target, _r.Tried.Count == 0 ? _r : _then)));
        }
        _buttons.Add((EngineTexts.BenchAgain, () => BenchmarkMenu.PlayOrTell(_what, _r.Options)));
        _buttons.Add((EngineTexts.BenchCopy, () => (Clipboard.Text, _copied) = (BenchmarkResults.Json(_r), true)));
        _buttons.Add((EngineTexts.BenchDone, Close));
        _button = _page == Page.Advice ? 0 : _buttons.Count - 1;
    }

    private BenchmarkTarget Target => _targets.Length == 0 ? null : _targets[_target];

    private bool IsTried(BenchmarkAdvice a) => _r.Tried.Contains(Told(a));

    // All that is advised was tried; the FPS limit needs no trial (a benchmark goes without it).
    private bool Ready => Target.Advice.All(a => a.Key == BenchmarkAdvisor.kLimit || IsTried(a));

    private static string Told(BenchmarkAdvice a) => $"{a.Setting}: {a.To}";

    private void Aim(int target)
    {
        if (_targets.Length != 0)
            _target = (target + _targets.Length) % _targets.Length;
        SetButtons();
    }

    // Those tried in this run, not what is advised after it; and the FPS limit that goes with them.
    private void Keep()
    {
        BenchmarkAdvisor.Keep(Target.Advice.Where(a => a.Key == BenchmarkAdvisor.kLimit || IsTried(a)));
        _kept = true;
        SetButtons();
    }

    private void Go(Page page)
    {
        (_page, _scroll, _copied) = (page, 0, false);
        SetButtons();
    }

    public override void Update(UiInput input)
    {
        _mouse = input.Mouse;
        if (Age < 0.4)   // (a press of the game just played)
            return;
        if (input.Back)
        {
            Close();
            return;
        }
        int pages = Enum.GetValues<Page>().Length, turn = (input.NextTab ? 1 : 0) - (input.PrevTab ? 1 : 0) - input.Swipe;
        if (turn != 0)
            Go((Page)(((int)_page + turn + pages) % pages));
        int to = (input.PageDown ? 1 : 0) - (input.PageUp ? 1 : 0), sections = _r.Sections.Count + 1;
        if (to != 0 && _page == Page.Advice)
            Aim(_target + to);
        else if (to != 0)
            _section = (_section + 1 + to + sections) % sections - 1;
        if (input.Left) _button = (_button + _buttons.Count - 1) % _buttons.Count;
        if (input.Right) _button = (_button + 1) % _buttons.Count;
        _scroll = Math.Clamp(_scroll + ((input.Down ? 1 : 0) - (input.Up ? 1 : 0) - input.Wheel) * 60 - input.Drag, 0, _most);
        if (input.Confirm)
        {
            _buttons[_button].Do();
            return;
        }
        if (input.Click)
            foreach (var (at, what) in _hit.ToArray())
                if (at.Contains(input.Mouse))
                {
                    what();
                    return;
                }
    }

    // ---------------------------------------------------------------- drawn

    private static string N(double x) => x.ToString(x >= 100 ? "0" : x >= 10 ? "0.#" : "0.##", CultureInfo.InvariantCulture);

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 40 * S, w = p.Width - 2 * M, small = p.LineHeight(UiTextSize.Small), y = 20 * S;
        p.Background();
        _hit.Clear();
        p.Text(p.Ellipsis(_r.Benchmark, w * 0.42f, UiTextSize.Title), M, y, UiTheme.Text, UiTextSize.Title);
        string how = $"{BenchmarkMenu.Picture(_r.Options.Picture)}   {(_r.Options.Unlimited ? EngineTexts.BenchRateFree : EngineTexts.BenchRateOwn).Text}   {_r.Device?.Window}   {_r.Device?.Graphics}";
        p.TextRight(p.Ellipsis(how, w * 0.55f, UiTextSize.Small), M + w, y + 6 * S, UiTheme.Dim, UiTextSize.Small);
        y += p.LineHeight(UiTextSize.Title) + 6 * S;

        // the pages
        float x = M, th = Math.Max(p.LineHeight(UiTextSize.Normal) + 12 * S, p.FingerHeight);
        foreach (var (page, name) in new[] { (Page.Main, EngineTexts.BenchTabMain.Text), (Page.Weight, EngineTexts.BenchTabWeight.Text), (Page.Advice, EngineTexts.BenchTabAdvice.Text), (Page.Mods, EngineTexts.BenchTabMods.Text), (Page.More, EngineTexts.BenchTabMore.Text) })
        {
            var r = new Rectangle((int)x, (int)y, (int)(p.Measure(name, UiTextSize.Normal).X + 32 * S), (int)th);
            if (page == _page)
            {
                p.Fill(r, UiTheme.TabOn);
                p.Fill(new Rectangle(r.X, r.Bottom - (int)Math.Max(2, 3 * S), r.Width, (int)Math.Max(2, 3 * S)), UiTheme.Gold);
            }
            p.Text(name, r.X + 16 * S, r.Y + 6 * S, page == _page ? UiTheme.Text : UiTheme.Dim);
            _hit.Add((r, () => Go(page)));
            x = r.Right + 4 * S;
        }
        if (_page != Page.Advice)
        {
            float wide = Math.Min(280 * S, p.Width * 0.24f);
            if (x > M + w - wide)   // (a phone held upright: on a line of its own)
                (wide, y) = (w, y + th + 8 * S);
            Sections(p, M + w, y, wide, th);
        }
        y += th + 12 * S;

        float bh = Math.Max(p.LineHeight(UiTextSize.Normal) + 14 * S, p.FingerHeight), foot = p.Height - (p.Touching ? 12 * S : small + 24 * S) - bh;
        var area = new Rectangle((int)M, (int)y, (int)w, (int)(foot - 12 * S - y));
        _most = 0;
        switch (_page)
        {
            case Page.Main: Main(p, area); break;
            case Page.Weight: Weight(p, area); break;
            case Page.Advice: Advice(p, area); break;
            case Page.Mods: Mods(p, area); break;
            default: More(p, area); break;
        }

        x = M;
        for (int i = 0; i < _buttons.Count; i++)
        {
            var (label, what) = _buttons[i];
            var r = new Rectangle((int)x, (int)foot, (int)(p.Measure(label, UiTextSize.Normal).X + 44 * S), (int)bh);
            p.Fill(r, i == _button ? UiTheme.Gold : UiTheme.Row);
            if (i == _button) p.Ringed(r);
            p.TextCentered(label, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, i == _button ? UiTheme.ChosenText : UiTheme.Text);
            int at = i;
            _hit.Add((r, () => { _button = at; what(); }));
            x = r.Right + 12 * S;
        }
        if (_copied || _kept)
            p.Text(_kept ? EngineTexts.BenchKept : EngineTexts.BenchCopied, x + 8 * S, foot + (bh - p.LineHeight(UiTextSize.Normal)) / 2, UiTheme.Ok);
        var hints = new List<(string, string)> { (EngineTexts.KeysTab, EngineTexts.HintPage) };
        hints.Add((EngineTexts.KeysPages, _page == Page.Advice ? EngineTexts.BenchTarget : EngineTexts.BenchSection));
        if (_most > 0) hints.Add((EngineTexts.KeysUpDown, EngineTexts.HintScroll));
        hints.Add((EngineTexts.KeysConfirm, EngineTexts.HintSelect));
        hints.Add((EngineTexts.KeysBack, EngineTexts.HintBack));
        p.Hints(M, p.Height - small - 12 * S, hints.ToArray());
    }

    // Which section the page tells of: < Kakariko >
    private void Sections(UiPainter p, float right, float y, float w, float h)
    {
        float S = p.S, cy = y + h / 2;
        var r = new Rectangle((int)(right - w), (int)y, (int)w, (int)h);
        p.Fill(r, UiTheme.Value);
        p.Arrow(new Vector2(r.X + 14 * S, cy), -1, 12 * S, UiTheme.Gold);
        p.Arrow(new Vector2(r.Right - 14 * S, cy), 1, 12 * S, UiTheme.Gold);
        string name = _section < 0 ? EngineTexts.BenchAll : F.Name;
        p.TextCentered(p.Ellipsis(name, w - 60 * S, UiTextSize.Normal), r.Center.X, cy - p.LineHeight(UiTextSize.Normal) / 2, UiTheme.Text);
        int n = _r.Sections.Count + 1;
        _hit.Add((new Rectangle(r.X, r.Y, r.Width / 2, r.Height), () => _section = (_section + n) % n - 1));
        _hit.Add((new Rectangle(r.Center.X, r.Y, r.Width / 2, r.Height), () => _section = (_section + 2) % n - 1));
    }

    private static string Limiter(string by) => by switch { "processor" => EngineTexts.BenchByProcessor, "graphics card" => EngineTexts.BenchByCard, "limit" => EngineTexts.BenchByLimit, _ => "" };

    private BenchmarkFigures Then => _then == null ? null : _section < 0 ? _then.Overall : _section < _then.Sections.Count ? _then.Sections[_section] : null;

    private void Main(UiPainter p, Rectangle a)
    {
        float S = p.S, y = a.Y, small = p.LineHeight(UiTextSize.Small), gap = 10 * S;
        var (f, then) = (F, Then);
        // the figures
        var tiles = new (string Label, string Value, double Now, double? Then, int Good)[]
        {
            (EngineTexts.BenchAverage, N(f.AverageFps), f.AverageFps, then?.AverageFps, 1), (EngineTexts.BenchLow1, N(f.Low1Fps), f.Low1Fps, then?.Low1Fps, 1),
            (EngineTexts.BenchLow01, N(f.Low01Fps), f.Low01Fps, then?.Low01Fps, 1), (EngineTexts.BenchStutters, f.Stutters.ToString(), f.Stutters, then?.Stutters, -1),
            (EngineTexts.BenchSpeed, N(f.GameSpeedPercent) + "%", f.GameSpeedPercent, then?.GameSpeedPercent, 1),
        };
        float tw = (a.Width - gap * (tiles.Length - 1)) / tiles.Length, th = 2 * small + p.LineHeight(UiTextSize.Title) + 22 * S;
        for (int i = 0; i < tiles.Length; i++)
        {
            var t = tiles[i];
            var r = new Rectangle((int)(a.X + i * (tw + gap)), (int)y, (int)tw, (int)th);
            p.Fill(r, UiTheme.Panel);
            p.Frame(r, UiTheme.PanelLine, 1);
            p.Text(t.Label, r.X + 14 * S, r.Y + 8 * S, UiTheme.Dim, UiTextSize.Small);
            p.Text(t.Value, r.X + 14 * S, r.Y + 8 * S + small, i == 0 ? UiTheme.Gold : UiTheme.Text, UiTextSize.Title);
            if (t.Then is { } was)
            {
                // (less than one in fifty is the same: no two runs are alike)
                double by = was == 0 ? t.Now : t.Now / was - 1;
                bool same = Math.Abs(t.Now - was) < Math.Max(0.02 * was, 0.05);
                string text = EngineTexts.BenchBefore.Format(N(was)) + (same || was == 0 ? "" : $"  {(by > 0 ? "+" : "")}{by * 100:0}%");
                p.Text(p.Ellipsis(text, tw - 24 * S, UiTextSize.Small), r.X + 14 * S, r.Bottom - small - 7 * S, same ? UiTheme.Faint : (by > 0) == (t.Good > 0) ? UiTheme.Ok : UiTheme.Bad, UiTextSize.Small);
            }
        }
        y += th + gap;
        if (!_r.IsComparable)
            y += p.Paragraph(EngineTexts.BenchAstray.Format(N(100 - _r.Overall.OnPathPercent)), a.X, y, a.Width, UiTheme.Warn, UiTextSize.Small, 2) + 4 * S;
        if (_differs.Length != 0)
        {
            p.Text(p.Ellipsis(EngineTexts.BenchOtherConditions.Format(_differs), a.Width, UiTextSize.Small), a.X, y, UiTheme.Dim, UiTextSize.Small);
            y += small + 6 * S;
        }
        // the sections under it, as many as there is room for (the graph keeps a third)
        float row = small + 8 * S;
        int shown = Math.Min(_r.Sections.Count, Math.Max(1, (int)((a.Bottom - y - a.Height * 0.34f) / row) - 1));
        float table = (shown + 1) * row;
        Graph(p, new Rectangle(a.X, (int)y, a.Width, (int)(a.Bottom - y - table - gap)), f);
        Table(p, new Rectangle(a.X, (int)(a.Bottom - table), a.Width, (int)table), row, shown);
    }

    // The time of each picture through the benchmark: one line, the goal's across it, the sections told apart.
    private void Graph(UiPainter p, Rectangle a, BenchmarkFigures f)
    {
        float S = p.S, small = p.LineHeight(UiTextSize.Small);
        p.Fill(a, UiTheme.Panel);
        p.Text(EngineTexts.BenchGraph, a.X + 14 * S, a.Y + 6 * S, UiTheme.Dim, UiTextSize.Small);
        if (f.Graph.Count < 2)
            return;
        double goal = 1000.0 / Math.Max(1, _r.GoalFps);
        // (a lone jolt does not flatten the rest: it goes over the top, told in Longest picture)
        double most = Math.Max(goal * 1.25, Math.Min(f.Graph.Max() * 1.08, Math.Max(f.P99Ms * 3, goal * 2)));
        double step = new[] { 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000 }.First(s => most / s <= 5 || s == 1000);
        float left = a.X + 14 * S + p.Measure(N(Math.Floor(most / step) * step), UiTextSize.Small).X + 8 * S, right = a.Right - 14 * S;
        float top = a.Y + small + 14 * S, bottom = a.Bottom - (_section < 0 && _r.Sections.Count > 1 ? small + 10 * S : 12 * S);
        float Y(double ms) => bottom - (float)(Math.Min(ms, most) / most) * (bottom - top);
        for (double v = 0; v <= most; v += step)
        {
            p.Fill(new Rectangle((int)left, (int)Y(v), (int)(right - left), 1), UiTheme.PanelLine);
            p.TextRight(N(v), left - 8 * S, Y(v) - small / 2, UiTheme.Faint, UiTextSize.Small);
        }
        // where each section is (the passes follow one another)
        if (_section < 0 && _r.Sections.Count > 1)
        {
            double all = _r.Sections.Sum(s => s.Seconds), at = 0;
            foreach (var s in _r.Sections)
            {
                float from = left + (float)(at / all) * (right - left), wide = (float)(s.Seconds / all) * (right - left);
                if (at > 0)
                    p.Fill(new Rectangle((int)from, (int)top, 1, (int)(bottom - top + 6 * S)), UiTheme.Faint);
                if (wide > 40 * S)
                    p.Text(p.Ellipsis(s.Name, wide - 10 * S, UiTextSize.Small), from + 5 * S, bottom + 4 * S, UiTheme.Dim, UiTextSize.Small);
                at += s.Seconds;
            }
        }
        float line = Math.Max(1.5f, 2 * S), dash = 6 * S;
        for (float x = left; x < right; x += dash + 4 * S)
            p.Fill(new Rectangle((int)x, (int)Y(goal), (int)Math.Min(dash, right - x), (int)Math.Max(1, 1.5f * S)), UiTheme.Teal);
        string name = EngineTexts.BenchGraphGoal.Format(_r.GoalFps);
        p.TextRight(name, right, Y(goal) - small - 1 * S, UiTheme.Teal, UiTextSize.Small);
        Vector2 Point(int i) => new(left + (right - left) * i / (f.Graph.Count - 1), Y(f.Graph[i]));
        for (int i = 1; i < f.Graph.Count; i++)
            p.Line(Point(i - 1), Point(i), line, s_cpu);
        // under the mouse: that moment's
        if (_mouse.X >= left && _mouse.X <= right && _mouse.Y >= top && _mouse.Y <= bottom && InputDevice.Style == GlyphStyle.Keyboard)
        {
            int i = (int)MathF.Round((_mouse.X - left) / (right - left) * (f.Graph.Count - 1));
            var at = Point(i);
            p.Fill(new Rectangle((int)at.X, (int)top, 1, (int)(bottom - top)), UiTheme.Dim);
            p.Disc(at, 6 * S, UiTheme.Panel);
            p.Disc(at, 4 * S, UiTheme.Text);
            string told = $"{N(f.Graph[i])} ms   {N(1000 / f.Graph[i])} FPS";
            float tw = p.Measure(told, UiTextSize.Small).X + 16 * S, bx = Math.Clamp(at.X + 10 * S, left, right - tw);
            var box = new Rectangle((int)bx, (int)top, (int)tw, (int)(small + 8 * S));
            p.Fill(box, UiTheme.Value);
            p.Text(told, box.X + 8 * S, box.Y + 4 * S, UiTheme.Text, UiTextSize.Small);
        }
    }

    private void Table(UiPainter p, Rectangle a, float row, int shown)
    {
        float S = p.S, y = a.Y;
        float[] at = { 0.42f, 0.53f, 0.64f, 0.78f, 0.87f, 1f };
        string[] heads = { EngineTexts.BenchAverage, EngineTexts.BenchLow1, EngineTexts.BenchLow01, EngineTexts.BenchWorst, EngineTexts.BenchStutters, EngineTexts.BenchLimited };
        int[] all = { 0, 1, 2, 3, 4, 5 };
        if (heads.Sum(h => p.Measure(h, UiTextSize.Small).X + 14 * S) > a.Width * 0.72f)   // (a phone held upright: the columns that tell the most)
            (all, at) = (new[] { 0, 1, 4, 5 }, new[] { 0.48f, 0.62f, 0, 0, 0.78f, 1f });
        p.Text(EngineTexts.BenchSection, a.X + 14 * S, y, UiTheme.Faint, UiTextSize.Small);
        foreach (int c in all)
            p.TextRight(heads[c], a.X + a.Width * at[c] - 14 * S, y, UiTheme.Faint, UiTextSize.Small);
        y += row;
        // (the section chosen is always among those shown)
        int first = Math.Clamp(_section - shown + 1, 0, _r.Sections.Count - shown);
        for (int i = first; i < first + shown; i++, y += row)
        {
            var s = _r.Sections[i];
            var r = new Rectangle(a.X, (int)(y - 4 * S), a.Width, (int)row - 2);
            p.Fill(r, i == _section ? UiTheme.RowSel : UiTheme.Row * 0.6f);
            int to = i;
            _hit.Add((r, () => _section = _section == to ? -1 : to));
            p.Text(p.Ellipsis(s.Name, a.Width * 0.3f, UiTextSize.Small), a.X + 14 * S, y, UiTheme.Text, UiTextSize.Small);
            string[] cells = { N(s.AverageFps), N(s.Low1Fps), N(s.Low01Fps), N(s.WorstMs) + " ms", s.Stutters.ToString(), Limiter(s.LimitedBy) };
            foreach (int c in all)
                p.TextRight(cells[c], a.X + a.Width * at[c] - 14 * S, y, UiTheme.Text, UiTextSize.Small);
        }
    }

    // ---------------------------------------------------------------- the render weight

    private string ModName(string id) => ModLoader.Loaded.FirstOrDefault(m => m.Id == id)?.Name ?? id;

    private string Step(string s)
    {
        if (s.StartsWith("mod: ", StringComparison.Ordinal))
            return ModName(s[5..]);
        if (s.StartsWith("maps: ", StringComparison.Ordinal))
            return s[6..] is "FireCells" or "CellSmooth" or "CellBlur" or "LightMap" ? EngineTexts.BenchStepMapLight : EngineTexts.BenchStepMapWater;
        if (s_effects.Contains(s))
            return EngineTexts.BenchStepEffect;
        if (!s.StartsWith("HD maps: ", StringComparison.Ordinal) && s.IndexOf(": ", StringComparison.Ordinal) is > 0 and var at)   // (a mod's shader: its mod and its file)
            return EngineTexts.BenchStepShader.Format($"{ModName(s[..at])}, {System.IO.Path.GetFileNameWithoutExtension(s[(at + 2)..])}");
        return s switch
        {
            "game frame (C port)" => EngineTexts.BenchStepGame, "mods before frame" or "mods after frame" => EngineTexts.BenchStepMods, "PPU picture" => EngineTexts.BenchStepPpu,
            "HD scene (CPU)" or "HD maps: what they are made of" => EngineTexts.BenchStepHdscene, "HD maps: light" => EngineTexts.BenchStepMapLight, "HD maps: water" => EngineTexts.BenchStepMapWater,
            "picture upload" => EngineTexts.BenchStepUpload, "over the picture" => EngineTexts.BenchStepOver, "bug log" => EngineTexts.BenchStepLog,
            "Water" => EngineTexts.BenchStepWater, "Lights" => EngineTexts.BenchStepLights, "Glow" => EngineTexts.BenchStepGlow, "Ice" => EngineTexts.BenchStepIce, "Atmosphere" => EngineTexts.BenchStepAtmosphere, "Grade" or "NightLights" => EngineTexts.BenchStepGrade,
            "Under" => EngineTexts.BenchStepUnder, "see-through pictures" => EngineTexts.BenchStepInWorld, "HUD" => EngineTexts.BenchStepHud, "Brightness" => EngineTexts.BenchStepBrightness, "to the window" or "enlarged" => EngineTexts.BenchStepWindow,
            "the picture as it is" => EngineTexts.BenchStepAsis, "the world map" or "the map's characters" => EngineTexts.BenchStepMap,
            _ => $"{EngineTexts.BenchStepFilter.Text}: {s}",
        };
    }

    private static readonly HashSet<string> s_effects = Triforge.Presentation.Shaders.EffectNames.SelectMany(e => Triforge.Presentation.Shaders.Passes("", e)).ToHashSet();

    private List<Row> Rows()
    {
        var rows = new Dictionary<string, Row>();
        void Add(string name, double cpu, double gpu)
        {
            var r = rows.GetValueOrDefault(name) ?? new(name, 0, 0);
            rows[name] = r with { Cpu = r.Cpu + cpu, Gpu = r.Gpu + gpu };
        }
        foreach (var (s, t) in F.ProcessorSteps) Add(Step(s), t.Average, 0);
        foreach (var (s, t) in F.GraphicsSteps) Add(Step(s), 0, t.Average);
        foreach (var (id, t) in F.Mods) Add(ModName(id), t.Average, 0);
        // under a step, the settings that make it, each by itself
        var within = F.Settings.Where(s => s.Step.Length != 0 && s.ProcessorMs + s.GraphicsMs >= 0.005).ToLookup(s => Step(s.Step), s => new Row(s.Setting, s.ProcessorMs, s.GraphicsMs, true));
        foreach (var step in within)
            Add(step.Key, 0, 0);
        return rows.Values.Where(r => r.Cpu + r.Gpu >= 0.005 || within.Contains(r.Name)).OrderByDescending(r => r.Cpu + r.Gpu)
            .SelectMany(r => within[r.Name].OrderByDescending(s => s.Cpu + s.Gpu).Prepend(r)).ToList();   // (a mod's settings under the mod)
    }

    private void Weight(UiPainter p, Rectangle a) => Bars(p, a, EngineTexts.BenchWeight, Rows(), F.GraphicsSteps.Count == 0 ? EngineTexts.BenchNoCard : F.Settings.Count != 0 ? EngineTexts.BenchWeightSettings : F.Mods.Count != 0 ? EngineTexts.BenchWeightMods : null);

    private void Mods(UiPainter p, Rectangle a)
    {
        var rows = F.Mods.Keys.Union(F.GraphicsSteps.Keys.Where(s => s.StartsWith("mod: ", StringComparison.Ordinal)).Select(s => s[5..]))
            .Select(id => new Row(ModName(id), F.Mods.TryGetValue(id, out var c) ? c.Average : 0, F.GraphicsSteps.TryGetValue("mod: " + id, out var g) ? g.Average : 0)).OrderByDescending(r => r.Cpu + r.Gpu).ToList();
        var set = F.Settings.Where(s => s.Step.StartsWith("mod: ", StringComparison.Ordinal) && s.ProcessorMs + s.GraphicsMs >= 0.005).ToLookup(s => Step(s.Step), s => new Row(s.Setting, s.ProcessorMs, s.GraphicsMs, true));
        rows = rows.SelectMany(r => set[r.Name].OrderByDescending(s => s.Cpu + s.Gpu).Prepend(r)).ToList();
        int own = F.Measures.Count + F.Counts.Count;
        if (own == 0)
        {
            Bars(p, a, rows.Count == 0 ? EngineTexts.BenchModNone : EngineTexts.BenchModTime, rows, null);
            return;
        }
        int half = a.Height / 2;
        Bars(p, new Rectangle(a.X, a.Y, a.Width, half), EngineTexts.BenchModTime, rows, null);
        var lines = F.Measures.Select(m => (m.Key, N(m.Value.Average) + " ms", N(m.Value.Worst) + " ms")).Concat(F.Counts.Select(c => (c.Key, N(c.Value.Average), N(c.Value.Worst)))).ToList();
        lines.Insert(0, (EngineTexts.BenchModOwn, EngineTexts.BenchModAverage, EngineTexts.BenchModMost));
        float y = a.Y + half + 10 * p.S, row = p.LineHeight(UiTextSize.Normal) + 6 * p.S;
        foreach (var (name, average, most) in lines.Take((int)((a.Bottom - y) / row)))
        {
            var color = y < a.Y + half + row ? UiTheme.Dim : UiTheme.Text;
            p.Text(p.Ellipsis(name, a.Width * 0.6f, UiTextSize.Normal), a.X + 14 * p.S, y, color);
            p.TextRight(average, a.X + a.Width * 0.8f, y, color);
            p.TextRight(most, a.Right - 14 * p.S, y, color);
            y += row;
        }
    }

    private static string Told(Row r) => r.Cpu > 0 && r.Gpu > 0 ? $"{N(r.Cpu)} + {N(r.Gpu)}" : N(r.Cpu + r.Gpu);

    // Two bars a line, the processor's and the graphics card's, all on one scale.
    private void Bars(UiPainter p, Rectangle a, string title, List<Row> rows, string note)
    {
        float S = p.S, small = p.LineHeight(UiTextSize.Small), lh = p.LineHeight(UiTextSize.Normal), pad = 14 * S;
        p.Fill(a, UiTheme.Panel);
        p.Text(title, a.X + pad, a.Y + 8 * S, UiTheme.Dim, UiTextSize.Small);
        float kx = a.Right - pad;
        foreach (var (color, name, total) in new[] { (s_gpu, EngineTexts.BenchByCard.Text, F.GraphicsMs), (s_cpu, EngineTexts.BenchByProcessor.Text, F.ProcessorSteps.Values.Sum(v => v.Average)) })
        {
            string text = $"{name}  {N(total)} ms";
            float tw = p.Measure(text, UiTextSize.Small).X;
            p.Text(text, kx - tw, a.Y + 8 * S, UiTheme.Text, UiTextSize.Small);
            p.Fill(new Rectangle((int)(kx - tw - 18 * S), (int)(a.Y + 8 * S + small / 2 - 5 * S), (int)(10 * S), (int)(10 * S)), color);
            kx -= tw + 40 * S;
        }
        float top = a.Y + small + 20 * S, bottom = a.Bottom - (note != null ? small + 16 * S : 8 * S), bar = Math.Max(5, 8 * S), row = Math.Max(lh, 2 * bar + 2) + 10 * S;
        if (note != null)
            p.Text(p.Ellipsis(note, a.Width - 2 * pad, UiTextSize.Small), a.X + pad, a.Bottom - small - 8 * S, UiTheme.Faint, UiTextSize.Small);
        if (rows.Count == 0)
            return;
        _most = Math.Max(0, rows.Count * row - (bottom - top));
        _scroll = Math.Min(_scroll, _most);
        double most = rows.Max(r => Math.Max(r.Cpu, r.Gpu));
        float x = a.X + a.Width * 0.36f, wide = a.Right - pad - x - 20 * S - rows.Max(r => p.Measure(Told(r), UiTextSize.Small).X);
        int first = (int)MathF.Ceiling(_scroll / row);
        for (int i = first; i < rows.Count && (i - first + 1) * row <= bottom - top; i++)
        {
            float y = top + (i - first) * row;
            var r = rows[i];
            float set = r.Within ? 28 * S : 0;
            if (r.Within)   // (a line down from the step it is a part of)
                p.Fill(new Rectangle((int)(a.X + pad + 10 * S), (int)y, (int)Math.Max(1, 2 * S), (int)row), UiTheme.PanelLine);
            p.Text(p.Ellipsis(r.Name, x - a.X - 2 * pad - set, UiTextSize.Normal), a.X + pad + set, y + (row - lh) / 2, r.Within ? UiTheme.Dim : UiTheme.Text);
            int n = (r.Cpu > 0 ? 1 : 0) + (r.Gpu > 0 ? 1 : 0);
            float by = y + (row - n * bar - (n - 1) * 2) / 2;
            foreach (var (ms, color) in new[] { (r.Cpu, s_cpu), (r.Gpu, s_gpu) })
            {
                if (ms <= 0)
                    continue;
                float w = Math.Max(2, (float)(ms / most) * wide);
                p.Fill(new Rectangle((int)x, (int)by, (int)w, (int)bar), color);
                by += bar + 2;
            }
            p.Text(Told(r), x + (float)(Math.Max(r.Cpu, r.Gpu) / most) * wide + 8 * S, y + (row - small) / 2, UiTheme.Text, UiTextSize.Small);
        }
        if (_most > 0)
        {
            float track = bottom - top, thumb = track * track / (rows.Count * row);
            p.Fill(new Rectangle(a.Right - (int)(8 * S), (int)top, (int)(4 * S), (int)track), UiTheme.BarBack);
            p.Fill(new Rectangle(a.Right - (int)(8 * S), (int)(top + (track - thumb) * _scroll / _most), (int)(4 * S), (int)thumb), UiTheme.Scroll);
        }
    }

    // ---------------------------------------------------------------- the settings advised

    private void Advice(UiPainter p, Rectangle a)
    {
        float S = p.S, pad = 24 * S, x = a.X + pad, w = a.Width - 2 * pad, y = a.Y + pad, lh = p.LineHeight(UiTextSize.Normal);
        p.Panel(a);
        if (Target is not { } t)
            return;
        double low = _r.Overall.Low1Fps;
        y = Targets(p, x, y, w) + 16 * S;
        bool trial = _r.Tried.Count != 0 && t.Advice.Any(IsTried);
        if (trial)
            y += p.Paragraph(_then == null ? string.Join(", ", _r.Tried) : EngineTexts.BenchAdviceTried.Format(string.Join(", ", _r.Tried), N(_then.Overall.Low1Fps), N(low)), x, y, w, UiTheme.Gold) + 12 * S;
        string text = t.Holds ? (t.Advice.Count == 0 ? EngineTexts.BenchAdviceGood : EngineTexts.BenchAdviceHeld).Format(t.Fps) + (!trial && low >= 1.5 * t.Fps ? " " + EngineTexts.BenchAdviceRoom : "")
            : (t.Advice.Count == 0 ? EngineTexts.BenchAdviceNone : t.IsReached ? EngineTexts.BenchAdviceSome : EngineTexts.BenchAdviceLess).Format(t.Fps);
        y += p.Paragraph(text, x, y, w, t.Holds ? UiTheme.Ok : UiTheme.Text) + 12 * S;
        // (many of them in a low window: closer to one another)
        float below = a.Bottom - 12 * S - y - (t.Holds ? 0 : 2 * p.LineHeight(UiTextSize.Small) + 8 * S), high = Math.Clamp(below / Math.Max(1, t.Advice.Count) - 6 * S, lh, lh + 16 * S), over = (high - lh) / 2;
        foreach (var advice in t.Advice)
        {
            var r = new Rectangle((int)x, (int)y, (int)w, (int)high);
            p.Fill(r, UiTheme.Row);
            p.Text(p.Ellipsis(advice.Setting, r.Width * (advice.From.Length != 0 ? 0.4f : 0.58f) - 14 * S, UiTextSize.Normal), r.X + 14 * S, r.Y + over, UiTheme.Text);
            float at = r.X + r.Width * 0.42f;
            if (advice.From.Length != 0)
            {
                p.Text(advice.From, at, r.Y + over, UiTheme.Dim);
                p.Arrow(new Vector2(r.X + r.Width * 0.585f, r.Center.Y), 1, 12 * S, UiTheme.Dim);
            }
            p.Text(advice.To, r.X + r.Width * 0.62f, r.Y + over, UiTheme.Gold);
            if (advice.SavesMs > 0)
                p.TextRight(EngineTexts.BenchAdviceSaves.Format(N(advice.SavesMs)), r.Right - 14 * S, r.Y + over, UiTheme.Dim);
            y += r.Height + 6 * S;
        }
        if (!t.Holds && t.Low1Fps > low + 0.1)
            p.Paragraph(EngineTexts.BenchAdviceGuess.Format(N(low), N(t.Low1Fps)), x, y + 8 * S, w, UiTheme.Dim, UiTextSize.Small, 3);
    }

    // The frame rates, side by side: held, held with some changes, or out of reach.
    private float Targets(UiPainter p, float x, float y, float w)
    {
        float S = p.S, gap = 8 * S, lh = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small), wide = (w - gap * (_targets.Length - 1)) / _targets.Length;
        for (int i = 0; i < _targets.Length; i++)
        {
            var t = _targets[i];
            var r = new Rectangle((int)(x + i * (wide + gap)), (int)y, (int)wide, (int)Math.Max(lh + small + 14 * S, p.FingerHeight));
            p.Fill(r, i == _target ? UiTheme.RowSel : UiTheme.Row);
            if (i == _target)
                p.Fill(new Rectangle(r.X, r.Bottom - (int)Math.Max(2, 3 * S), r.Width, (int)Math.Max(2, 3 * S)), UiTheme.Gold);
            p.TextCentered($"{t.Fps} FPS", r.Center.X, r.Y + 5 * S, i == _target ? UiTheme.Text : UiTheme.Dim);
            string how = t.Holds ? EngineTexts.BenchTargetHeld : t.IsReached ? EngineTexts.BenchTargetWith : EngineTexts.BenchTargetNot;
            p.TextCentered(p.Ellipsis(how, wide - 8 * S, UiTextSize.Small), r.Center.X, r.Y + 5 * S + lh, t.Holds ? UiTheme.Ok : t.IsReached ? UiTheme.Gold : UiTheme.Bad, UiTextSize.Small);
            int at = i;
            _hit.Add((r, () => Aim(at)));
        }
        return y + Math.Max(lh + small + 14 * S, p.FingerHeight);
    }

    // ---------------------------------------------------------------- the rest

    private void More(UiPainter p, Rectangle a)
    {
        float S = p.S, row = p.LineHeight(UiTextSize.Small) + 9 * S, pad = 16 * S;
        var f = F;
        var d = _r.Device;
        var left = new (string, string)[]
        {
            (Language.Say("Frames drawn"), $"{f.Pictures} in {N(f.Seconds)} s"), (Language.Say("Median"), $"{N(f.MedianMs)} ms"), (Language.Say("95th percentile"), $"{N(f.P95Ms)} ms"), (Language.Say("99th percentile"), $"{N(f.P99Ms)} ms"), (Language.Say("Longest"), $"{N(f.WorstMs)} ms"),
            (Language.Say("Time under 60 FPS"), $"{N(f.Under60Percent)}%"), (Language.Say("Game logic"), $"{N(f.GameFrameMs)} ms"), (Language.Say("Drawing, processor"), $"{N(f.DrawMs)} ms"),
            (Language.Say("Drawing, graphics card"), f.GraphicsMs == 0 ? Language.Say("not told") : $"{N(f.GraphicsMs)} ms, 99th {N(f.GraphicsP99Ms)}"), (Language.Say("Draw calls a frame"), N(f.DrawCalls)), (Language.Say("FPS of each pass"), string.Join("  ", _r.PassFps.Select(N))),
        };
        var right = new (string, string)[]
        {
            (Language.Say("Processor used"), $"{N(f.ProcessorPercent)}%"), (Language.Say("Memory"), $"{N(f.MemoryMB)} MB"), (Language.Say("Allocated"), $"{N(f.AllocatedMBPerSecond)} MB a second"), (Language.Say("Memory cleaned up"), $"{f.Collections} times, {N(f.CollectionPausesMs)} ms in all"),
            (Language.Say("On the recorded path"), $"{N(f.OnPathPercent)}%{(f.Exact ? ", " + Language.Say("exactly the same") : "")}"), (Language.Say("Game resolution"), _r.Picture), ("Triforge", _r.Triforge), (Language.Say("Processor"), d == null ? "" : $"{d.Processor}, {d.Cores} cores, {N(d.MemoryGB)} GB"),
            (Language.Say("Graphics card"), d?.Graphics), (Language.Say("System"), d?.System), (Language.Say("Mods"), _r.Mods.Count == 0 ? Language.Say("none") : string.Join(", ", _r.Mods)),
        };
        bool one = a.Width < a.Height;   // (a phone held upright: one under the other)
        float half = one ? a.Width : (a.Width - 16 * S) / 2;
        float names = Math.Min(left.Concat(right).Max(l => p.Measure(l.Item1, UiTextSize.Small).X) + pad + 14 * S, half * 0.6f);
        foreach (var (lines, x) in one ? new[] { (left.Concat(right).ToArray(), (float)a.X) } : new[] { (left, a.X), (right, a.X + half + 16 * S) })
        {
            p.Fill(new Rectangle((int)x, a.Y, (int)half, a.Height), UiTheme.Panel);
            float y = a.Y + 12 * S;
            foreach (var (name, value) in lines)
            {
                p.Text(p.Ellipsis(name, names - pad - 6 * S, UiTextSize.Small), x + pad, y, UiTheme.Dim, UiTextSize.Small);
                y += Math.Max(row, p.Paragraph(value ?? "", x + names, y, half - names - pad, UiTheme.Text, UiTextSize.Small, 3) + 9 * S);
            }
        }
    }
}
