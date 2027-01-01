using System;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Diagnostics;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>Over a benchmark being played (<see cref="BenchmarkRun"/>): says where it is; Back stops it. Then its results.</summary>
internal sealed class BenchmarkScreen : UiScreen
{
    private readonly BenchmarkRun _run;
    private readonly BenchmarkResult _before;
    private readonly Action _after;

    private BenchmarkScreen(BenchmarkRun run, BenchmarkResult before, Action after) => (_run, _before, _after) = (run, before, after);

    public static void Run(BenchmarkRun run, BenchmarkResult before, Action after)
    {
        UiScreens.CloseAll();   // (the options: what was changed there is written, before the benchmark's own are tried)
        var screen = new BenchmarkScreen(run, before, after);
        UiScreens.Open(screen);
        screen.Guarded(run.Start);
    }

    public override bool RunsGame => true;
    public override bool KeepsSound => true;
    public override bool DimsGame => false;
    public override bool ShowsGame => !_run.Readying;
    internal override bool KeepsHud => true;   // (what mods draw over the game is part of what is measured)
    internal override bool TouchSized => true;

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        Guarded(_run.Step);
        if (_run.Finished)
            Close();
    }

    private void Guarded(Action step)
    {
        try { step(); }
        catch (Exception ex)
        {
            GameLog.Log($"[BENCH] the benchmark failed: {ex}");
            Close();
            if (_after == null)
                BenchmarkMenu.Tell(EngineTexts.BenchFailed, SpeedTestScreen.WhyFailed);
        }
    }

    public override void OnClose()
    {
        _run.End();
        if (_run.Result is { } result)
        {
            BenchmarkResults.Keep(result);
            GameLog.Log($"[BENCH] {result.Overall.AverageFps} FPS, 1% low {result.Overall.Low1Fps}, 0.1% low {result.Overall.Low01Fps}, {result.Overall.Stutters} stutters, on the way {result.Overall.OnPathPercent}%");
            GameBenchmarks.Instance.Finished.Raise(result);
        }
        GameBenchmarks.Instance.Ended.Raise();
        if (_run.Result != null && _run.Options.ShowsResults)
            UiScreens.Open(new BenchmarkResultsScreen(_run.Benchmark, _run.Result, _before ?? BenchmarkResults.Before(_run.Result), fresh: true));
        _after?.Invoke();
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        if (_run.Readying)
        {
            p.Background();
            float ty = (p.Height - p.LineHeight(UiTextSize.Large)) / 2;
            p.TextCentered(EngineTexts.BenchReady, p.Width / 2f, ty, UiTheme.Gold, UiTextSize.Large);
            if (_run.Progress > 0)
            {
                var far = new Rectangle((int)(p.Width / 2f - 160 * S), (int)(ty + p.LineHeight(UiTextSize.Large) + 16 * S), (int)(320 * S), (int)(6 * S));
                p.Fill(far, UiTheme.Row);
                p.Fill(new Rectangle(far.X, far.Y, (int)(far.Width * _run.Progress), far.Height), UiTheme.Gold);
            }
            return;
        }
        if (_run.Finished)
            return;
        // low in the picture: where it is, and a thin bar of how far
        string text = EngineTexts.BenchStep.Format(_run.Section + 1, _run.Sections, _run.SectionName);
        if (_run.Warming)
            text = EngineTexts.BenchWarming;
        else if (_run.Weighed is { } setting)
            text = setting == "" ? EngineTexts.BenchWeighing : $"{EngineTexts.BenchWeighing.Text}   {setting}";
        else if (_run.Options.Passes > 1)
            text = EngineTexts.BenchStepPass.Format(_run.Pass + 1, _run.Options.Passes) + "   " + text;
        var hint = (EngineTexts.KeysBack.Text, EngineTexts.BenchStopHint.Text);
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        float pad = 10 * S, lh = p.LineHeight(UiTextSize.Small), tw = p.Measure(text, UiTextSize.Small).X, hw = p.HintsWidth(hint), w = tw + (hw > 0 ? hw + 10 * S : 0) + 2 * pad;
        var box = new Rectangle((int)(view.Center.X - w / 2), (int)(view.Bottom - lh - 3.4f * pad), (int)w, (int)(lh + 1.8f * pad));
        p.Fill(box, UiTheme.Panel * 0.85f);
        p.Text(text, box.X + pad, box.Y + 0.8f * pad, UiTheme.Text, UiTextSize.Small);
        p.Hints(box.X + pad + tw + 20 * S, box.Y + 0.8f * pad, hint);
        int bar = Math.Max(2, (int)(3 * S));
        p.Fill(new Rectangle(box.X, box.Bottom - bar, box.Width, bar), UiTheme.Row);
        p.Fill(new Rectangle(box.X, box.Bottom - bar, (int)(box.Width * Math.Clamp(_run.Progress, 0, 1)), bar), UiTheme.Gold);
    }
}
