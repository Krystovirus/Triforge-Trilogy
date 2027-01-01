using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.Diagnostics;
using Triforge.Engine.Play;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// A player's replay opened: what a bug report holds, the session's own bug-log.tfreplay, or a mod's. Opened from the options
/// (SYSTEM, Debug), or --bug-log FILE; <see cref="ReplayPlayer"/> plays it. The player's own game is not touched: nothing is
/// saved while another's is played, and it is his again from the title screen.
/// Tests: --TF_BUGLOG=SECONDS[,play][,fast][,paused] (before the end: watched, played, watched at the highest speed, or stopped there, at once);
/// --TF_REPLAYLOG=FOLDER writes what it does, then quits (<see cref="ReplayLog"/>).
/// </summary>
internal static class BugReport
{
    private const int kBefore = 30 * 60, kBeforeMark = 10 * 60;   // frames: where it opens, before the end, or before the moment reported

    /// <summary>A second of the session, as the log's line says it.</summary>
    internal sealed record Second(long Frame, string Time, string Place, double Hearts);

    /// <summary>What the log told: its seconds, the frames that had an error, those the player marked, what they say of a report (null: it is none).</summary>
    internal sealed record Story(List<Second> Seconds, List<long> Errors, List<long> Marks, string Report);

    /// <summary>The options' line (SYSTEM, Debug): asks for the file, the profile's folder first.</summary>
    public static void Choose()
    {
        string title = "Choose a replay";
        var kinds = new[] { ".tfreplay" };
        if (Presentation.Input.SystemFiles.Choose != null)   // (a phone: the system's own screen)
            Api.PlayerFiles.Instance.Choose(title, kinds, Open);
        else
            UiScreens.Open(new Modding.FilesScreen(title, kinds, Open, ("This profile", Path.GetFullPath(GameFolders.Profile))));
    }

    /// <summary>--bug-log FILE: opened once the game is ready.</summary>
    public static void FromCommandLine()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "--bug-log");
        if (i < 0 || i + 1 >= args.Length)
            return;
        try { Open(Path.GetFileName(args[i + 1]), File.ReadAllBytes(args[i + 1])); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Refuse(ex.Message); }
    }

    private static void Open(string name, byte[] bytes)
    {
        ReplayRecording recording;
        Story story;
        try
        {
            var time = System.Diagnostics.Stopwatch.StartNew();
            recording = ReplayFile.Read(bytes);
            recording.Parts.RemoveAll(p => p.Frames.Count == 0);
            if (recording.Parts.Count == 0)
                throw new InvalidDataException("it holds no game to play");
            story = Told(recording.Lines);
            GameLog.Log($"[REPLAY] {name}: {ReplayPlayer.Clock(recording.Parts.Sum(p => p.Frames.Count))} in {recording.Parts.Count} parts, read in {time.ElapsedMilliseconds} ms");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Refuse($"{name}: {ex.Message}.");
            return;
        }
        int frames = recording.Parts.Sum(p => p.Frames.Count);
        if (LaunchArgs.Get("TF_BUGLOG") is { } test)
        {
            var t = test.Split(',');
            ReplayLog.Begin(recording.Lines);
            ReplayPlayer.Open(name, recording, story, frames - (int)(double.Parse(t[0], System.Globalization.CultureInfo.InvariantCulture) * 60), paused: t.Contains("paused"));
            if (t.Contains("fast"))
                ReplayPlayer.SpeedAt = ReplayPlayer.Speeds.Length - 1;
            if (t.Contains("play"))
                ReplayPlayer.PlayFromHere();
            return;
        }
        void Go() => ReplayPlayer.Open(name, recording, story, story.Marks.Count == 0 ? frames - kBefore : recording.IndexOf(story.Marks[^1]) - kBeforeMark, paused: true);
        var differences = Differences(recording.Parts[^1].Setup);
        var setup = recording.Parts[^1].Setup;
        string about = story.Report == null ? "" : (story.Report.Length > 300 ? story.Report[..300] + "..." : story.Report) + "\n\n";
        about += recording.About?.Triforge is { } triforge ? $"Triforge {triforge}, started {recording.About.Started}. " : "";
        var mods = ReplayMods.Beside(setup.Same);
        var unlike = ReplayMods.Lines(mods);
        if (setup.Mods != null && unlike.Length == 0)
            about += (setup.Mods.Length == 0 ? "No mod." : "Mods: " + string.Join(", ", setup.Mods) + ".") + "\n";
        // the mods that do not match are listed one by one, under the rest
        about += differences.Count == 0 && unlike.Length == 0 ? "The same game as here: it will go just as it did."
            : "Not the same here, so it may go another way" + (differences.Count == 0 ? "." : ": " + string.Join(" ", differences));
        bool playing = Ram.main_module_index is >= 5 and not 0x14 && !ZeldaRtl.ForeignGame;   // (it goes on under the options, and is not kept)
        if (playing)
            about += "\nYour own game ends here: go back and save it first if you want to keep it.";
        if (ReplayMods.Only && unlike.Length == 0)   // (the launcher got its mods: the player already said yes)
        {
            Go();
            return;
        }
        if (!ReplayMods.Offered(mods))
        {
            UiScreens.Open(new ConfirmScreen(new Question(name, about, unlike, "Open", EngineTexts.PauseBack) { YesFirst = true, OnNo = ReplayPlayer.LeaveOnly }, Go));
            return;
        }
        about += "\nTriforge can get the right mods for it: you see them first, and your profile stays as it is.";
        UiScreens.Open(new ConfirmScreen(new Question(name, about, unlike, "Get the right mods", "Open anyway") { YesFirst = !playing, OnNo = Go, OnBack = () => { } },
            () => ReplayMods.Ask(name, bytes, mods)));
    }

    internal static void Refuse(string why)
    {
        GameLog.Log($"[REPLAY] not played: {why}");
        UiScreens.Open(new ConfirmScreen(new Question("This replay cannot be played", why, Array.Empty<(string, string)>(), null, "OK"), () => { }));
    }

    internal static Story Told(List<string> lines)
    {
        var seconds = new List<Second>();
        List<long> errors = new(), marks = new();
        string report = null;
        foreach (string line in lines)
        {
            bool second = line.StartsWith("{\"kind\":\"second\"", StringComparison.Ordinal);
            bool mark = line.StartsWith("{\"kind\":\"mark\"", StringComparison.Ordinal);
            if (!second && !mark && !(line.StartsWith("{\"kind\":\"log\"", StringComparison.Ordinal) && line.Contains("\"error\":true", StringComparison.Ordinal)))
                continue;
            try
            {
                using var doc = JsonDocument.Parse(line);
                var o = doc.RootElement;
                long frame = o.GetProperty("frame").GetInt64();
                if (second)
                    seconds.Add(new(frame, o.GetProperty("time").GetString(), PlaceOf(o), o.TryGetProperty("hearts", out var h) ? h.GetDouble() : 0));
                else
                    (mark ? marks : errors).Add(frame);
                if (mark && o.TryGetProperty("description", out var d))
                    report = $"{(o.TryGetProperty("name", out var n) && n.GetString() is { Length: > 0 } name ? name + ": " : "")}{d.GetString()}";
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { }   // (only told beside the game)
        }
        return new(seconds, errors, marks, report);
    }

    internal static readonly Story NoStory = new(new(), new(), new(), null);

    private static string PlaceOf(JsonElement o)
    {
        string place = o.TryGetProperty("place", out var p) ? p.GetString() : null;
        foreach (string at in new[] { "room", "area" })
            if (o.TryGetProperty(at, out var n))
                place = $"{(place == null ? "" : place + ", ")}{at} {n.GetString()}";
        return place ?? "";
    }

    // What is not the same here, in words (the two may part). The mods apart: ReplayMods, unless asked.
    internal static List<string> Differences(ReplaySetup setup, bool withMods = false)
    {
        // (its options are put on when it is played: not a difference)
        SessionFingerprint here = SessionFingerprint.Current(), his = setup.Same;
        return new SessionFingerprint
        {
            Code = here.Code, Language = here.Language, GameData = here.GameData, Mods = withMods ? here.Mods : his.Mods, OriginalGame = here.OriginalGame,
            Features = his.Features, ViewSides = his.ViewSides, ViewBottom = his.ViewBottom, WideCamera = his.WideCamera, FileOptions = his.FileOptions,
        }.Differences(his, "the replay");
    }
}
