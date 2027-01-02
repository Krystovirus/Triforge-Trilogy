using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Api;
using Triforge.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.Host.Rendering;
using Triforge.Presentation.Settings;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// A benchmark played: each section from its own state, with the buttons recorded, while the pictures come as fast as they can.
/// The game runs at its own speed whatever their number, so every device plays the same thing. As in the speed test, the player's
/// game is kept in memory and put back, options and replay too; nothing of the one played is saved.
/// <para>
/// The recording's game may not be this one any more (another version of Triforge, of a mod): every second Link is looked for where
/// he was then. When he is not there the results say so, and the game is put right at the next state of the recording.
/// </para>
/// <see cref="BenchmarkScreen"/> is over it and drives it (<see cref="Step"/>), the engine tells it its frames and pictures.
/// </summary>
internal sealed class BenchmarkRun
{
    // Settling: the first picture after a state is loaded stays a moment (what is loaded for it is not its speed); Weighing: each setting on its own; Closing: the last times of the graphics card are waited for
    private enum Stage { Readying, Settling, Playing, Weighing, Closing, Done }

    private const double kSettle = 0.8;   // seconds
    private const int kWarm = 5 * 60;     // frames played first, measured by nobody: the program's code is compiled as it runs, the effects are loaded
    private const int kRunIn = 30;        // frames played after a state is loaded, before anything is measured
    private const int kClosing = 10;      // pictures
    private const int kAstray = 24;       // pixels from the recorded way

    /// <summary>The one going on, or null.</summary>
    public static BenchmarkRun Running { get; private set; }

    private readonly GraphicsDevice _gd;
    private readonly Display _display;
    private readonly object _sound;
    private readonly Action _apply;
    private readonly Func<bool> _alone;   // nothing else of the program's takes the processor
    private BenchmarkRecording _what;       // (one that can be given: with the states made here, once they are)
    private readonly BenchmarkTarget _tried;
    private readonly BenchmarkMeter[] _meters;
    private readonly List<double> _passes = new();
    private readonly List<(int Pictures, double Ms)> _before = new();

    private Task _reading;
    private IEnumerator<float> _playing;   // its stretches are played through first
    private BenchmarkSection[] _made;
    private bool _given;
    private ReplayPlayer.Aside _aside;
    private ZeldaRtl.GameSnapshot _own;
    private ulong _ownHash;
    private bool _ownForeign;
    private (bool, bool) _clean;
    private GameFileOptions _ownImposed;
    private (int, bool, bool)? _ownShape;

    private Stage _stage;
    private int _section, _pass, _frames, _closing;
    private int _next;             // the state of the section that comes next, and its frame
    private int _nextAt;
    private bool _warming = true;
    private bool _measuring, _astray, _putRight;
    private int _from;             // the frame it is measured from
    private int _settled;          // frames run since a state was loaded
    private BenchmarkWeigher _weigher;
    private bool _still;           // the moment to weigh is on the screen
    private BenchmarkWeigher.Moment _at;
    private List<(Setting Line, int Own)> _modsOwn = new();   // the mods' settings that can be weighed, as the player has them
    private long _since, _ownTime;

    public BenchmarkRun(Api.Benchmark benchmark, BenchmarkOptions options, GraphicsDevice gd, Display display, object sound, Action apply, Func<bool> alone, BenchmarkTarget tried = null)
    {
        (Benchmark, Options, _what, _gd, _display, _sound, _apply, _alone) = (benchmark, options with { Passes = Math.Clamp(options.Passes, 1, 5) }, benchmark.Recording, gd, display, sound, apply, alone);
        _tried = tried;
        _meters = new BenchmarkMeter[_what.Sections.Count];
    }

    public Api.Benchmark Benchmark { get; }
    public BenchmarkOptions Options { get; }
    public BenchmarkResult Result { get; private set; }

    public bool Finished => _stage == Stage.Done;
    /// <summary>Nothing of it can be shown yet.</summary>
    public bool Readying => _stage == Stage.Readying;
    /// <summary>It is played a moment before anything is measured.</summary>
    public bool Warming => _warming;
    public int Section => _section;
    public int Sections => _what.Sections.Count;
    public int Pass => _pass;
    public string SectionName => _what.Sections[_section].Name;

    /// <summary>The setting being weighed, null: none is.</summary>
    public string Weighed => _stage == Stage.Weighing ? _weigher.Setting : null;
    /// <summary>One moment is drawn again and again: every picture is to be made anew.</summary>
    public bool Weighing => _stage == Stage.Weighing;

    /// <summary>How far it is, 0 to 1.</summary>
    public float Progress => _playing != null ? _playing.Current : _stage == Stage.Weighing ? _weigher.Progress : _warming ? 0 : (float)((double)_pass * _what.Measured + _what.Sections.Take(_section).Sum(s => s.Measured) + Math.Max(0, _frames - _what.Sections[_section].Lead)) / (_what.Measured * Options.Passes);

    /// <summary>The game waits: the next section's start is made ready, or its first picture stays.</summary>
    public bool Waits => _stage switch
    {
        Stage.Settling => _settled > 0,
        Stage.Weighing => _settled > 0 && !(_still && _at.Playing && _settled < _at.Room),
        Stage.Playing => _putRight || _warming && _frames >= kWarm || _frames >= _what.Sections[_section].Frames,
        _ => true,
    };

    // ---------------------------------------------------------------- begun and ended

    /// <summary>Why none can be played now, in words for the player; null: one can.</summary>
    public static string Refusal() =>
        Running != null || SpeedTest.Running != null ? Language.Say("A test is running already.")
        : GameNet.Instance.Sessions.Any(s => s.IsConnected) ? Language.Say("Leave the game played together first.")
        : Replay.Recording || Replay.Playing && !ReplayPlayer.Active ? Language.Say("A mod is recording or playing a replay: end it first.") : null;

    /// <summary>The player's game is put aside, the benchmark's begins.</summary>
    public void Start()
    {
        _ownImposed = SettingsStore.Imposed;
        WeighedSettings.Forget();
        _modsOwn = GameBenchmarks.Instance.Weighable.Select(w => (w.Line, w.Line.Current)).ToList();
        ModSettings.Hold(true);
        _ownShape = GameStartup.ImposedShape;
        lock (_sound)
        {
            _aside = ReplayPlayer.PutAside();
            _own = ZeldaRtl.CaptureState();
            _ownHash = ZeldaRtl.StateHash();
            _ownForeign = ZeldaRtl.ForeignGame;
            _clean = AchievementBook.Cleanness;
            Running = this;
            GameBenchmarks.Instance.Running = Benchmark;
            ZeldaRtl.BeginForeignGame();
        }
        Set();
        for (int i = 0; i < _meters.Length; i++)
            _meters[i] = new BenchmarkMeter { Name = _what.Sections[i].Name, Limit = Limit };
        // (opening the states takes the processor a while: before anything is measured)
        if (_given = _what.CanBeGiven)
            _playing = BenchmarkStretches.Play(_what, _made = new BenchmarkSection[_what.Sections.Count], takeWay: false).GetEnumerator();
        _reading = _playing != null ? Task.CompletedTask : Task.Run(() =>
        {
            foreach (var p in _what.Sections.SelectMany(s => s.Parts))
                p.State();
        });
        GameLog.Log($"[BENCH] {Benchmark.Name} begins: {_what.Sections.Count} sections, {_what.Measured / 60} s, picture {Options.Picture}, {(Options.Unlimited ? "no limit" : "the player's limit")}, {Options.Passes} pass(es)");
        GameBenchmarks.Instance.Started.Raise(Benchmark);
    }

    /// <summary>The player's game, options and replay as they were (done, given up or failed).</summary>
    public void End()
    {
        if (Running != this)
            return;
        Measure(false);
        Running = null;
        GpuTimes.For = null;
        lock (_sound)
        {
            Replay.StopPlaying();
            Replay.MoreAfter = false;
        }
        SettingsStore.Try(null);
        Own();
        ModSettings.Hold(false);
        SettingsStore.Impose(_aside == null ? _ownImposed : null);
        GameHost.Services.ImposeViewShape(_aside == null ? _ownShape : null);
        lock (_sound)
        {
            if (!_ownForeign || _aside != null)
                ZeldaRtl.EndForeignGame();
            ZeldaRtl.RestoreState(_own);
            AchievementBook.Cleanness = _clean;
        }
        _apply();
        GameLog.Log($"[BENCH] {Benchmark.Name} {(Result == null ? "is stopped" : "ends")}; the player's game is back, {(ZeldaRtl.StateHash() == _ownHash ? "the same" : "NOT the same")}");
        if (_aside != null)
            lock (_sound)
                ReplayPlayer.Back(_aside);
        GameBenchmarks.Instance.Running = null;
    }

    // The picture asked for; the shape and what changes play are the recording's (Restore).
    // (without: a setting turned off to weigh it, weighed at no limit)
    private void Set(BenchmarkWeigher.Effect without = null)
    {
        var s = SettingsStore.CopyOfOwn();
        s.Controls.GameSpeed = 1;
        if (Options.Unlimited || Weighing)
            (s.Display.FpsLimit, s.Display.VSync, s.Display.MotionSmoothing) = (0, false, true);
        if (Options.Picture != BenchmarkPicture.Own)
        {
            var map = s.Effects.WorldMap;   // (another map would be made while it is measured)
            PicturePresets.Choose(s, Options.Picture switch { BenchmarkPicture.Fast => PicturePreset.Fast, BenchmarkPicture.Balanced => PicturePreset.Balanced, _ => PicturePreset.Beautiful });
            s.Effects.WorldMap = map;
        }
        SettingsStore.Try(s);
        Own(Tried, without);
        foreach (var a in Tried)
            if (!a.Key.StartsWith("mod:", StringComparison.Ordinal) && BenchmarkAdvisor.Line(a.Key) is { } line && (!(Options.Unlimited || Weighing) || a.Key != BenchmarkAdvisor.kLimit))
                line.Set(a.Choice);
        if (without is { IsMod: false })
            BenchmarkAdvisor.Line(without.Key).Set(without.Off);
        SettingsStore.ApplyLive();
        _apply();
    }

    // The mods' settings as the player has them, but for those tried and the one weighed; each changed once at most.
    private void Own(IReadOnlyList<BenchmarkAdvice> tried = null, BenchmarkWeigher.Effect without = null)
    {
        foreach (var (line, own) in _modsOwn)
        {
            int to = line.Key == without?.Key ? without.Off : tried?.FirstOrDefault(a => a.Key == line.Key)?.Choice ?? own;
            if (line.Current != to)
                line.Set(to);
        }
    }

    private IReadOnlyList<BenchmarkAdvice> Tried => _tried?.Advice ?? Array.Empty<BenchmarkAdvice>();

    // The pictures a second that cannot be passed, 0: none.
    private double Limit
    {
        get
        {
            if (Options.Unlimited)
                return 0;
            var d = SettingsStore.General.Display;
            return _display.FollowedRate is > 0 and var screen ? screen : d.FpsLimit;
        }
    }

    // ---------------------------------------------------------------- the sections

    private void Go(int section)
    {
        _section = section;
        Restore(0);
        (_frames, _astray) = (0, false);
        var s = _what.Sections[section];
        // (of a very short one, three quarters are measured all the same)
        Settle(Math.Max(s.Lead, Math.Min(kRunIn, s.Lead + s.Measured / 4)));
        if (!_warming)
            GameBenchmarks.Instance.SectionStarted.Raise(new(SectionName, _section, _pass));
    }

    // A state was loaded: its picture stays, then the game is played up to that frame, and only then is it measured again.
    private void Settle(int from)
    {
        (_stage, _settled, _from) = (Stage.Settling, 0, from);
        _since = Stopwatch.GetTimestamp();
    }

    // The game as the recording has it at one of the section's states, and the buttons from there. Throws when it cannot be had.
    private void Restore(int part)
    {
        var parts = _what.Sections[_section].Parts;
        var p = parts[part];
        lock (_sound)
        {
            ZeldaRtl.BeginForeignGame();
            // (how much of the game is seen changes which enemies are awake; the game file's options, how it plays)
            BenchmarkStretches.Impose(p.Setup);
            var replay = new ReplayData { Fingerprint = p.Setup.Same, Start = p.Start() };
            foreach (var on in parts.Skip(part))
                replay.Frames.AddRange(on.Frames);
            Replay.MoreAfter = true;   // (nobody answers a screen that opens)
            var problems = Replay.Play(replay, anyway: true);
            if (!Replay.Playing)
                throw new InvalidOperationException(string.Join(" ", problems));
            foreach (string d in problems)
                GameLog.LogOnce("bench " + d, $"[BENCH] not the same as when it was made: {d}");
        }
        _next = part + 1;
        _nextAt = parts.Take(_next).Sum(x => x.Frames.Count);
    }

    private void Measure(bool on)
    {
        if (on == _measuring)
            return;
        _measuring = on;
        GpuTimes.For = on ? _meters[_section] : null;
        GameBenchmarks.Instance.Measuring(on);
        if (on)
        {
            ModTimes.Start();
            Profiler.Told = _meters[_section].Worked;
            UiScreens.Drew = d => GpuTimes.Mark(d == null || Modding.ModLoader.OwnerOf(d.Method.Module.Assembly) is not { } mod ? "over the picture" : "mod: " + mod.Id);
            _meters[_section].Begin();
        }
        else
        {
            _meters[_section].End();
            ModTimes.Stop();
            Profiler.Told = null;
            UiScreens.Drew = null;
        }
        _ownTime = 0;
    }

    // ---------------------------------------------------------------- once a picture, and what the engine tells

    /// <summary>On to what comes next when it is time. Throws when a section cannot be played.</summary>
    public void Step()
    {
        switch (_stage)
        {
            case Stage.Readying when _playing != null:
                if (!BenchmarkStretches.Some(_playing))
                    (_playing, _what) = (null, _what.With(_made));
                break;
            case Stage.Readying when _reading.IsCompleted && _alone():
                _reading.GetAwaiter().GetResult();   // (its failure is told here)
                Go(0);
                break;
            case Stage.Settling when _settled > 0 && Stopwatch.GetElapsedTime(_since).TotalSeconds >= kSettle:
                GC.Collect();   // (what was thrown away before it is not the section's)
                _stage = Stage.Playing;
                break;
            case Stage.Playing when _putRight:
                Measure(false);
                _putRight = _astray = false;
                Restore(_next);
                Settle(_frames + kRunIn);
                break;
            case Stage.Playing when Waits && _warming:
                _warming = false;
                Go(0);
                break;
            case Stage.Playing when Waits:
                Measure(false);
                if (_section + 1 < _what.Sections.Count)
                {
                    Go(_section + 1);
                    break;
                }
                Passed();
                if (++_pass < Options.Passes)
                    Go(0);
                else
                {
                    _pass--;
                    _weigher = Options.WeighsSettings ? BenchmarkWeigher.For(_what) : null;
                    _stage = _weigher == null ? Stage.Closing : Stage.Weighing;
                    Moment();
                }
                break;
            case Stage.Weighing when _settled > 0 && !_still && Stopwatch.GetElapsedTime(_since).TotalSeconds >= kSettle:
                GC.Collect();
                _still = true;
                _weigher.Begin();
                Set();
                break;
            case Stage.Weighing when _still && _at.Playing && _settled >= _at.Room:
                if (_weigher.Again())
                    Show();
                else
                    Moment();
                break;
            case Stage.Weighing when _still && _weigher.Turn():
                if (_weigher.MomentDone)
                    Moment();
                else
                    Set(_weigher.Without);
                break;
            case Stage.Closing when _closing >= kClosing:
                Result = Told();
                _stage = Stage.Done;
                break;
        }
    }

    // The next moment to weigh the settings at; when there is no more, the end.
    private void Moment()
    {
        if (_weigher == null)
            return;
        if (_weigher.Next() is not { } at)
        {
            _stage = Stage.Closing;
            return;
        }
        _at = at;
        Show();
    }

    private void Show()
    {
        Set();
        var at = _at;
        _section = at.Section;
        Restore(at.Part);
        (_settled, _still) = (0, false);
        _since = Stopwatch.GetTimestamp();
    }

    private void Passed()
    {
        var (pictures, ms) = (_meters.Sum(m => m.Pictures), _meters.Sum(m => m.Milliseconds));
        var (p, t) = _before.Count == 0 ? (0, 0) : _before[^1];
        _before.Add((pictures, ms));
        _passes.Add(Math.Round(1000 * (pictures - p) / Math.Max(1, ms - t), 1));
    }

    /// <summary>A game frame was run, begun at that time.</summary>
    public void FrameRun(long began)
    {
        _settled++;
        if (_still && Weighing)
            _weigher.GameFrame(Ms(Stopwatch.GetTimestamp() - began));
        if (_stage is not (Stage.Settling or Stage.Playing))
            return;
        long now = Stopwatch.GetTimestamp();
        var s = _what.Sections[_section];
        _frames++;
        if (_measuring)
            _meters[_section].GameFrame(Ms(now - began));
        if (_frames % ReplayFile.HashEvery == 0)
            Compare(s);
        if (_stage == Stage.Playing && !_measuring && !_warming && _frames >= _from)
            Measure(true);
        else
            _ownTime += Stopwatch.GetTimestamp() - now;   // (its own time is not the game's)
        if (_frames == _nextAt && _next < s.Parts.Count && (_astray || !s.Parts[_next].GoesOn))   // (or a state was loaded there)
            _putRight = true;
        else if (_frames == _nextAt && _next < s.Parts.Count)
            _nextAt += s.Parts[_next++].Frames.Count;
    }

    private void Compare(BenchmarkSection s)
    {
        int at = _frames / ReplayFile.HashEvery - 1;
        if (at < s.Track.Count)
        {
            bool near = s.Track[at].Near(TrackPoint.Now, kAstray);
            if (!near && !_astray)
                GameLog.Log($"[BENCH] {s.Name}: Link is not on the recorded way at {ReplayPlayer.Clock(_frames)} ({TrackPoint.Now} for {s.Track[at]})");
            _astray |= !near;   // (he may come by it again: the game is another one until it is put right)
            if (_measuring)
                _meters[_section].Path(!_astray);
        }
        // the same frame of its part
        int part = _next - 1, frame = _frames - (_nextAt - s.Parts[part].Frames.Count);
        // (not the very last one: the music it is told of is the sound's own again)
        if (_measuring && Replay.Playing && frame % ReplayFile.HashEvery == 0 && frame / ReplayFile.HashEvery - 1 is var i && i < s.Parts[part].Hashes.Count)
        {
            bool same = !_astray && (_given ? SessionReplay.HashOfPlay() : SessionReplay.Hash()) == s.Parts[part].Hashes[i];
            if (!same)
                GameLog.LogOnce($"bench {s.Name}", $"[BENCH] {s.Name}: not the recorded game to the last detail from {ReplayPlayer.Clock(_frames)} (frame {_frames})");
            _meters[_section].Check(same);
        }
    }

    /// <summary>A picture was drawn, begun at that time, and given to the window, not shown yet.</summary>
    public void Drawn(long began)
    {
        if (_measuring)
            _meters[_section].Drawn(Ms(Stopwatch.GetTimestamp() - began), _gd.Metrics.DrawCount);
        else if (_still && Weighing)
            _weigher.Drawn(Ms(Stopwatch.GetTimestamp() - began));
    }

    /// <summary>The picture is on the screen.</summary>
    public void Shown()
    {
        if (_stage == Stage.Closing)
            _closing++;
        if (!_measuring)
            return;
        _meters[_section].Shown(_ownTime);
        _ownTime = 0;
    }

    private BenchmarkResult Told()
    {
        var d = DeviceInfo.Read(_gd, _display);
        var sections = _meters.Select((m, i) => m.Figures() with { Settings = _weigher?.Of(i) ?? Array.Empty<BenchmarkSetting>() }).ToArray();
        var all = BenchmarkMeter.All(_meters).Figures() with { Settings = _weigher?.Of(-1) ?? Array.Empty<BenchmarkSetting>() };
        int limit = SettingsStore.CopyOfOwn().Display.FpsLimit, own = BenchmarkAdvisor.Goal(limit, _display.Refreshes), goal = _tried?.Fps ?? own;
        var targets = BenchmarkAdvisor.Targets.Append(goal).Distinct().Order().Where(t => Options.Unlimited || t <= own);
        return new()
        {
            Benchmark = Benchmark.Name, BenchmarkId = _what.Id ?? "", Time = DateTime.Now, Options = Options, Triforge = CrashReport.Version,
            Mods = Modding.ModLoader.Loaded.Select(m => $"{m.Name} {m.Version}").ToArray(),
            Device = new(d.System, d.Device == "" ? d.Processor : $"{d.Device}, {d.Processor}", d.Cores, d.MemoryGB, d.Graphics, d.Window),
            Picture = $"{_display.SnesWidth} x {_display.SnesHeight}",
            Overall = all, Sections = sections, PassFps = _passes,
            GoalFps = goal, Targets = targets.Select(t => BenchmarkAdvisor.For(all, Options, t, own, limit, Presentation.WindowPicture.Size(_gd).Y, Tried)).ToArray(),
            Tried = Tried.Where(a => !Options.Unlimited || a.Key != BenchmarkAdvisor.kLimit).Select(a => $"{a.Setting}: {a.To}").ToArray(),
        };
    }

    private static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
}
