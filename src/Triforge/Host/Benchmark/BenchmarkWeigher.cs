using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Triforge.Api;
using Triforge.Engine.Play;
using Triforge.Host.Rendering;

namespace Triforge.Host;

/// <summary>
/// What each effect's setting costs by itself: a few moments of a benchmark stay on the screen, drawn with all of the settings, without
/// one, with all, without the next... Each is set beside the pictures drawn just before and just after it, so that a card that warms up
/// or changes its speed meanwhile weighs on none of them. The mods' settings are weighed the same way with the game playing on: most of
/// what a mod does is at each frame of the game. <see cref="BenchmarkRun"/> loads the moments and changes the settings.
/// </summary>
internal sealed class BenchmarkWeigher
{
    /// <summary>A setting that can be weighed.</summary>
    /// <param name="Step">the drawing step it is a part of, "": it makes its own</param>
    /// <param name="Off">its choice without it</param>
    /// <param name="Within">the settings it does nothing without</param>
    public sealed record Effect(string Key, string Step, int Off, params string[] Within)
    {
        public bool IsMod => Key.StartsWith("mod:", StringComparison.Ordinal);
    }

    /// <summary>All of them, the mods' too.</summary>
    public static IEnumerable<Effect> All => Effects.Concat(OfMods);
    private static IEnumerable<Effect> OfMods => GameBenchmarks.Instance.Weighable.Select(w => new Effect(w.Line.Key, "mod: " + w.Mod.Id, w.Off));

    private static readonly Effect[] Effects =
    {
        new("Filter", "", 0), new("ScreenEffect", "", 0), new("Brightness", "", 5), new("EnhancedMode7", "PPU picture", 0),
        new("EnhWater", "", 0), new("EnhWaterSurface", "Water", 0, "EnhWater"), new("EnhWaterStyle", "Water", 0, "EnhWater", "EnhWaterSurface"),
        new("EnhWaterFoam", "Water", 0, "EnhWater", "EnhWaterSurface"), new("EnhWaterMist", "Water", 0, "EnhWater"), new("EnhReflections", "Water", 0, "EnhWater"),
        new("EnhSkyReflection", "Water", 0, "EnhWater"), new("EnhWaterGlints", "Water", 0, "EnhWater"), new("EnhCaustics", "Water", 0, "EnhWater"),
        new("EnhLights", "", 0), new("EnhAmbience", "Lights", 0, "EnhLights"), new("EnhGlow", "Glow", 0), new("EnhIce", "Ice", 0),
        new("EnhAtmosphere", "Atmosphere", 0), new("EnhCloudShadows", "Atmosphere", 0), new("EnhShadows", "Atmosphere", 0), new("EnhDarkMiasma", "Atmosphere", 0),
    };

    /// <summary>Others are a part of it.</summary>
    public static bool IsWhole(Effect e) => Effects.Any(o => o.Within.Contains(e.Key));

    private const int kMoments = 4, kMostMoments = 8;
    private const int kPass = 5;         // pictures after a change that count for nothing: what it loads, what was asked before it
    private const int kPictures = 8;     // the least drawn with a setting,
    private const double kTime = 90;     // and for how long (ms)

    private const int kRounds = 8;       // each setting so many times, all the moments together,
    private const double kMost = 60;     // unless that takes longer (seconds): once at each moment then
    private const double kSure = 2.5;
    private const double kPlayed = 250, kPlayedPass = 100;   // with the game playing: for how long, and what counts for nothing first (ms)
    private const int kRoom = 300;       // the frames there should be to play from a moment

    // The pictures drawn one way.
    private sealed class Sample : GpuTimes.IReader
    {
        private readonly List<double> _card = new();
        public readonly List<double> Processor = new();
        public double Frames;   // of the game, run meanwhile (ms)

        void GpuTimes.IReader.Took(string pass, double ms)
        {
            if (pass == null)
                _card.Add(ms);
        }

        public double Of(bool card, bool playing) => playing ? Mean(card ? _card : Processor) + (card || Processor.Count == 0 ? 0 : Frames / Processor.Count)
            : (card ? _card : Processor) is { Count: > 0 } times ? times.Order().ElementAt(times.Count / 4) : 0;   // (what else the device does only makes some of them longer)

        // (what a mod does every few frames counts; the longest tenth, chance)
        private static double Mean(List<double> times) => times.Count == 0 ? 0 : times.Order().Take(Math.Max(1, times.Count * 9 / 10)).Average();
    }

    /// <summary>A moment: a state of a section's; Playing: the mods' settings are weighed there, so many frames can be played from it.</summary>
    public readonly record struct Moment(int Section, int Part, bool Playing, int Room);

    private readonly List<Moment> _moments;
    private readonly List<Effect> _still, _mods;
    private readonly List<(Moment At, Sample[] Samples)> _weighed = new();   // with all, without the first, with all, without the second... with all
    private Sample[] _samples;
    private int _moment = -1, _turn, _drawn, _round;
    private long _since, _began, _changed;
    private int _short;   // the times the game came to the end of what is recorded before a setting was weighed

    private BenchmarkWeigher(List<Moment> moments, List<Effect> still, List<Effect> mods) => (_moments, _still, _mods) = (moments, still, mods);

    private Moment Here => _moments[Math.Clamp(_moment, 0, _moments.Count - 1)];
    private List<Effect> On => Here.Playing ? _mods : _still;
    private int Alike => _moments.Count(m => m.Playing == Here.Playing);

    /// <summary>For the settings in use now, at moments all through that benchmark; null: no effect is on.</summary>
    public static BenchmarkWeigher For(BenchmarkRecording what)
    {
        static List<Effect> Used(IEnumerable<Effect> of) => of.Where(e => BenchmarkAdvisor.Line(e.Key) is { } line && line.Available && line.Current != e.Off).ToList();
        var (still, mods) = (Used(Effects), Used(OfMods));
        if (still.Count + mods.Count == 0)
            return null;
        var moments = new List<(int Section, int Part)>();
        int n = what.Sections.Count, each = Math.Max(1, (kMoments + n - 1) / n);
        for (int i = 0; i < Math.Min(n, kMostMoments); i++)
        {
            int s = i * n / Math.Min(n, kMostMoments), parts = what.Sections[s].Parts.Count;
            for (int k = 0; k < each; k++)
                moments.Add((s, (2 * k + 1) * parts / (2 * each)));
        }
        var all = new List<Moment>();
        if (still.Count != 0)
            all.AddRange(moments.Distinct().Select(m => new Moment(m.Section, m.Part, false, 0)));
        if (mods.Count != 0)
            all.AddRange(moments.Select(m =>
            {
                int part = m.Part;
                while (part > 0 && Room(what.Sections[m.Section], part) < kRoom)
                    part--;
                return new Moment(m.Section, part, true, Room(what.Sections[m.Section], part));
            }).Distinct());
        return new(all, still, mods);
    }

    // The frames recorded from there on, one after the other.
    private static int Room(BenchmarkSection s, int part) => s.Parts[part].Frames.Count + s.Parts.Skip(part + 1).TakeWhile(p => p.GoesOn).Sum(p => p.Frames.Count);

    /// <summary>The setting whose turn it is, "" while a moment is loaded.</summary>
    public string Setting => _samples == null || MomentDone ? "" : BenchmarkAdvisor.Line(On[Math.Min(_turn / 2, On.Count - 1)].Key).Label;
    public Effect Without => _samples != null && _turn % 2 == 1 && !MomentDone ? On[_turn / 2] : null;
    public bool MomentDone => _samples != null && _turn == _samples.Length;
    public float Progress => (Math.Max(0, _moment) + (_samples == null ? 0 : (_round + (float)_turn / _samples.Length) / Rounds)) / _moments.Count;
    private int Rounds => Math.Max(1, kRounds / Alike);

    /// <summary>The next moment to load, null: that was the last.</summary>
    public Moment? Next()
    {
        _samples = null;
        _turn = _round = _short = 0;
        GpuTimes.For = null;
        return ++_moment < _moments.Count ? _moments[_moment] : null;
    }

    /// <summary>The moment is on the screen: from now on, all the settings on.</summary>
    public void Begin()
    {
        if (_samples != null)   // (loaded again)
        {
            Ready();
            return;
        }
        _began = Stopwatch.GetTimestamp();
        Round();
    }

    /// <summary>
    /// The game has played all there is from this moment: it is to be loaded again, and the setting under way weighed again from the start.
    /// False: too little is played there for this device, on to the next moment.
    /// </summary>
    public bool Again()
    {
        _turn -= _turn % 2;
        _samples[_turn] = new();
        if (_turn + 1 < _samples.Length)
            _samples[_turn + 1] = new();
        GpuTimes.For = null;
        if (++_short < 3)
            return true;
        _weighed.RemoveAt(_weighed.Count - 1);
        return false;
    }

    private void Round()
    {
        _turn = 0;
        _samples = Enumerable.Range(0, 2 * On.Count + 1).Select(_ => new Sample()).ToArray();
        _weighed.Add((Here, _samples));
        Ready();
    }

    private void Ready()
    {
        _drawn = 0;
        _since = 0;
        _changed = Stopwatch.GetTimestamp();
        GpuTimes.For = new Sample();   // (read by nobody: the pictures after a change)
    }

    /// <summary>A picture was drawn, in so many milliseconds of the processor's.</summary>
    public void Drawn(double ms)
    {
        if (_samples == null || MomentDone || _since == 0 && (_drawn < kPass || Here.Playing && Stopwatch.GetElapsedTime(_changed).TotalMilliseconds < kPlayedPass))
        {
            _drawn++;
            return;
        }
        if (_since == 0)
        {
            _drawn = 0;
            _since = Stopwatch.GetTimestamp();
            GpuTimes.For = _samples[_turn];
        }
        _drawn++;
        _samples[_turn].Processor.Add(ms);
    }

    /// <summary>A frame of the game was run, in so many milliseconds.</summary>
    public void GameFrame(double ms)
    {
        if (_since != 0 && _samples != null && !MomentDone)
            _samples[_turn].Frames += ms;
    }

    /// <summary>Enough were drawn this way: on to the next (true).</summary>
    public bool Turn()
    {
        if (_since == 0 || _drawn < kPictures || Stopwatch.GetElapsedTime(_since).TotalMilliseconds < (Here.Playing ? kPlayed : kTime))
            return false;
        _turn++;
        if (_turn % 2 == 0)
            _short = 0;
        if (MomentDone && _round + 1 < Rounds && Stopwatch.GetElapsedTime(_began).TotalSeconds * (_round + 2) / (_round + 1) < kMost / Alike)
        {
            _round++;
            Round();
        }
        else
            Ready();
        return true;
    }

    /// <summary>What each setting weighs in a section, -1: in all of them, a section for as much as another.</summary>
    public BenchmarkSetting[] Of(int section)
    {
        return Of(section, false, _still).Concat(Of(section, true, _mods)).OrderByDescending(s => s.ProcessorMs + s.GraphicsMs).ToArray();
    }

    private IEnumerable<BenchmarkSetting> Of(int section, bool playing, List<Effect> on)
    {
        var at = _weighed.Where(w => w.At.Playing == playing && (section < 0 || w.At.Section == section)).ToList();
        if (at.Count == 0)
            return Array.Empty<BenchmarkSetting>();
        return on.Select((e, i) => new BenchmarkSetting(e.Key, BenchmarkAdvisor.Line(e.Key).Label, BenchmarkAdvisor.Line(e.Key).Choices[BenchmarkAdvisor.Line(e.Key).Current], e.Step, Weight(at, i, false), Weight(at, i, true)));
    }

    private static double Weight(List<(Moment At, Sample[] Samples)> at, int i, bool card) =>
        Math.Round(at.GroupBy(w => w.At.Section).Average(s => OfSection(s.ToList(), i, card)), 3);

    private static double OfSection(List<(Moment At, Sample[] Samples)> at, int i, bool card)
    {
        double weight = at.Average(w => (w.Samples[2 * i].Of(card, w.At.Playing) + w.Samples[2 * i + 2].Of(card, w.At.Playing)) / 2 - w.Samples[2 * i + 1].Of(card, w.At.Playing));
        // what the same picture differs by from one time to the next: what is not well over it is nothing
        var chance = at.SelectMany(w => Enumerable.Range(0, w.Samples.Length / 2).Select(k => Math.Abs(w.Samples[2 * k].Of(card, w.At.Playing) - w.Samples[2 * k + 2].Of(card, w.At.Playing)))).Order().ToArray();
        return weight <= kSure * chance[chance.Length / 2] / Math.Sqrt(at.Count) ? 0 : weight;
    }
}
