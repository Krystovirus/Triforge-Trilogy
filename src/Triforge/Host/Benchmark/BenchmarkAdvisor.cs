using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.Presentation;
using Triforge.Presentation.Settings;

namespace Triforge.Host;

/// <summary>
/// The settings to change so that the device holds the pictures a second the player wants, from what each step of the drawing
/// took in a benchmark. What is saved is an estimate: the results' screen has it measured before anything is kept.
/// </summary>
internal static class BenchmarkAdvisor
{
    public const string kLimit = "FpsLimit";
    private const string kLines = "RenderLines", kQuality = "Quality";
    private static readonly int[] s_lines = { 0, 2160, 1440, 1080, 720, 540 };         // the choices of "RenderLines"
    private static readonly int[] s_limits = { 30, 50, 60, 90, 120, 144, 160, 0 };      // the choices of "FpsLimit"

    // the options' lines that make a step of the drawing, all turned off to be rid of it
    private static readonly (string Name, string[] Steps, string[] Keys)[] s_effects =
    {
        ("Atmosphere", new[] { "Atmosphere" }, new[] { "EnhAtmosphere", "EnhShadows", "EnhCloudShadows", "EnhDarkMiasma" }),
        ("Water", new[] { "Water" }, new[] { "EnhWater" }),
        ("Lights", new[] { "Lights" }, new[] { "EnhLights" }),
        ("Ice", new[] { "Ice" }, new[] { "EnhIce" }),
        ("Glow", new[] { "Glow" }, new[] { "EnhGlow" }),
        ("Relief", new[] { "UhdRelief", "DioramaFocus" }, new[] { "UhdRelief", "DioramaFocus" }),
    };

    /// <summary>The steps drawn at the picture's own size: fewer lines, less work.</summary>
    private static bool ByPixel(string step) => !step.StartsWith("maps: ", StringComparison.Ordinal) && !step.StartsWith("mod: ", StringComparison.Ordinal)
                                               && step is not ("picture upload" or "over the picture" or "to the window" or "HUD" or "enlarged" or "NightLights");

    /// <summary>The steps of the drawing a filter is made of.</summary>
    public static string[] FilterSteps(string filter) =>
        Shaders.Passes(filter ?? "", "").Concat(Shaders.Chain(filter ?? "")?.Select(c => c.Technique) ?? Array.Empty<string>()).Distinct().ToArray();

    public static Setting Line(string key) => GameSettings.All.Find(s => s.Key == key) ?? Api.GameBenchmarks.Instance.Weighable.Find(w => w.Line.Key == key).Line;

    public static int Goal(int limit, int screen) => Math.Max(30, limit <= 0 ? screen > 0 ? screen : 60 : screen > 0 ? Math.Min(limit, screen) : limit);

    /// <summary>The frame rates a player may want: the screens there are.</summary>
    public static readonly int[] Targets = { 30, 60, 90, 120, 144 };

    /// <summary>What to change to hold a frame rate.</summary>
    /// <param name="own">the one the player's settings ask for</param>
    /// <param name="limit">the player's own FPS limit</param>
    /// <param name="lines">the window's height</param>
    /// <param name="tried">what was advised before and is in effect in these figures: part of the advice still</param>
    public static BenchmarkTarget For(BenchmarkFigures f, BenchmarkOptions options, int goal, int own, int limit, int lines, IReadOnlyList<BenchmarkAdvice> tried)
    {
        var advice = tried.Where(a => a.Key != kLimit).ToList();
        if (f.Pictures == 0)
            return new(goal, false, advice, 0);
        double slow = 1000 / f.Low1Fps, most = 1000.0 / goal;
        bool holds = f.Low1Fps >= BenchmarkTarget.Near(goal);
        if (!holds && f.LimitedBy != "limit")
        {
            // (a driver that draws as it is asked takes both: the card's steps tell which effect it is)
            if (f.LimitedBy == "graphics card" || f.GraphicsMs > 0.6 * (f.DrawMs + f.GameFrameMs))
                Lighter(f, lines, advice, ref slow, most);
            else if (f.Settings.Count != 0)
                Weighed(f, false, 1, Math.Max(1, f.AverageFps / f.Low1Fps), advice, ref slow, most);
            else if (Line("EnhWater").Current + Line("EnhLights").Current + Line("EnhAtmosphere").Current != 0)
            {
                // the processor: every HD effect asks it to look at the whole picture first
                double saves = f.ProcessorSteps.Where(s => s.Key is "Water" or "Lights" or "Atmosphere" || s.Key.StartsWith("HD ", StringComparison.Ordinal)).Sum(s => s.Value.Average);
                if (saves > 0.1 * slow)
                    Add(advice, kQuality, 0, saves, ref slow);
            }
        }
        // the FPS limit that goes with it: the player's own when it is what they have, else the frame rate itself; one that is not
        // reached makes way for the highest that is (a steady rate is smoother than a higher one that is not held)
        double low = 1000 / slow;
        int wanted = low >= BenchmarkTarget.Near(goal) ? goal == own ? limit : goal
            : options.Unlimited ? s_limits.Where(l => l != 0 && l <= low && l < goal).DefaultIfEmpty(30).Max() : limit;
        if (wanted != limit && Array.IndexOf(s_limits, wanted) is >= 0 and var choice && Line(kLimit) is { } line)
            advice.Add(new(line.Label, Array.IndexOf(s_limits, limit) is >= 0 and var had ? line.Choices[had] : limit.ToString(), line.Choices[choice], 0, kLimit, choice));
        // the ready picture it was measured with, when it is what is advised or it is lightened
        if (options.Picture != BenchmarkPicture.Own && advice.Count != 0 && !advice.Exists(a => a.Key == kQuality) && Line(kQuality) is { } quality)
            advice.Insert(0, new(quality.Label, "", quality.Choices[(int)options.Picture - 1], 0, kQuality, (int)options.Picture - 1));
        return new(goal, holds, advice, Math.Round(low, 1));
    }

    private static void Lighter(BenchmarkFigures f, int lines, List<BenchmarkAdvice> advice, ref double slow, double most)
    {
        // (the slowest pictures are heavier than most by as much in each step)
        double by = f.GraphicsMs > 0 ? Math.Max(1, f.GraphicsP99Ms / f.GraphicsMs) : 1, size = 1;
        double Of(string step) => f.GraphicsSteps.TryGetValue(step, out var t) ? t.Average * by : 0;
        double byPixel = f.GraphicsSteps.Where(s => ByPixel(s.Key)).Sum(s => s.Value.Average) * by;
        int now = s_lines[Line(kLines).Current] is > 0 and var set ? set : lines;   // (above the screen: all drawn larger)

        // first what is seen the least: a big screen's picture made a little smaller
        void Fewer(int to, ref double slow)
        {
            if (now <= to || byPixel <= 0)
                return;
            double part = (double)to * to / ((double)now * now), saves = byPixel * size * (1 - part);
            if (saves < 0.05 * slow)
                return;
            Add(advice, kLines, Array.IndexOf(s_lines, to), saves, ref slow);
            (size, now) = (size * part, to);
        }

        foreach (int to in new[] { 1440, 1080 })
            if (slow > most)
                Fewer(to, ref slow);
        // then the effects: each as it was weighed, else by the step they make, the heaviest first
        if (f.Settings.Count != 0)
        {
            Weighed(f, true, size, by, advice, ref slow, most);
            if (slow > most)
                Fewer(720, ref slow);
            return;
        }
        var d = Engine.Settings.SettingsStore.General.Display;
        IEnumerable<(string Name, string[] Steps, string[] Keys)> steps = s_effects.Append((Name: "ScreenEffect", Steps: Shaders.Passes("", d.ScreenEffect ?? "").ToArray(), Keys: new[] { "ScreenEffect" })).Append(("Filter", FilterSteps(d.Filter), new[] { "Filter" }));
        var effects = steps.Select(e => (Ms: e.Steps.Sum(Of), Keys: e.Keys.Where(k => Line(k) is { } l && l.Current != 0).ToArray(), To: 0))
            .Where(e => e.Ms > 0 && e.Keys.Length != 0).OrderByDescending(e => e.Ms).ToList();
        foreach (var (ms, keys, to) in effects)
        {
            if (slow <= most || ms * size < 0.04 * slow)
                break;
            for (int i = 0; i < keys.Length; i++)   // (one step, several lines: the first says what they all save)
                Add(advice, keys[i], to, i == 0 ? ms * size : 0, ref slow);
        }
        if (slow > most)
            Fewer(720, ref slow);
    }

    // The settings weighed on their own: the lightest that is enough alone, else the heaviest and on; those that others are a part of
    // (all of the HD water) only once their parts are not enough.
    private static void Weighed(BenchmarkFigures f, bool card, double size, double by, List<BenchmarkAdvice> advice, ref double slow, double most)
    {
        var off = new List<BenchmarkWeigher.Effect>();
        double Of(BenchmarkWeigher.Effect e) => f.Settings.FirstOrDefault(s => s.Key == e.Key) is not { } s ? 0
            // (the processor is waited for and the card nearly as long: a setting may spare either)
            : card ? Math.Max(s.GraphicsMs * size, f.LimitedBy == "processor" ? s.ProcessorMs : 0) * by : s.ProcessorMs * by;
        foreach (bool whole in new[] { false, true })
            while (slow > most)
            {
                double over = slow - most, least = 0.02 * slow;
                // (what its parts save already is not saved twice)
                var left = BenchmarkWeigher.All.Where(e => BenchmarkWeigher.IsWhole(e) == whole && !off.Contains(e) && !e.Within.Any(k => off.Exists(o => o.Key == k)))
                    .Select(e => (Effect: e, Saves: Of(e) - off.Where(o => o.Within.Contains(e.Key)).Sum(Of))).Where(e => e.Saves >= least).OrderBy(e => e.Saves).ToList();
                if (left.Count == 0)
                    break;
                var (effect, saves) = left.Find(e => e.Saves >= over) is { Effect: not null } enough ? enough : left[^1];
                double all = Of(effect);
                foreach (var part in off.Where(o => o.Within.Contains(effect.Key)).ToArray())
                {
                    off.Remove(part);
                    advice.RemoveAll(a => a.Key == part.Key);
                    slow += Of(part);
                }
                off.Add(effect);
                Add(advice, effect.Key, effect.Off, all, ref slow);
            }
        // one that a heavier one after it made needless stays on
        foreach (var e in off.OrderByDescending(Of).ToArray())
            if (slow + Of(e) <= most)
            {
                slow += Of(e);
                advice.RemoveAll(a => a.Key == e.Key);
            }
    }

    private static void Add(List<BenchmarkAdvice> advice, string key, int choice, double saves, ref double slow)
    {
        var line = Line(key);
        if (line == null || line.Current == choice)
            return;
        Put(advice, new(key.StartsWith("mod:", StringComparison.Ordinal) ? $"{line.Label} ({line.Group})" : line.Label, line.Choices[line.Current], line.Choices[choice], Math.Round(saves, 2), key, choice));
        slow = Math.Max(0.5, slow - saves);
    }

    private static void Put(List<BenchmarkAdvice> advice, BenchmarkAdvice a)
    {
        advice.RemoveAll(x => x.Key == a.Key);
        advice.Add(a);
    }

    /// <summary>They become the player's own settings.</summary>
    public static void Keep(IEnumerable<BenchmarkAdvice> advice)
    {
        foreach (var a in advice)
            if (Line(a.Key) is { } line)
                GameSettings.Choose(line, a.Choice);
        GameSettings.Save();
    }
}
