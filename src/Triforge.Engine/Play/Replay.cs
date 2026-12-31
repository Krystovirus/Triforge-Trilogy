using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>What one game frame is given: the joypad's buttons, whether music plays (APUI00, which the game waits on) and the
/// mods' own controls held (a bit each: <see cref="Replay.Controls"/>), and the mouse once a mod reads it.</summary>
/// <param name="Others">the other players' controllers, when a mod reads them (null: none does)</param>
public readonly record struct FrameInput(ushort Buttons, bool Music, ulong Controls = 0, PointerInput Pointer = default, OtherPlayers Others = null);

/// <summary>The mouse for a frame of the game: its place in the game's picture (sixteenths of a pixel), its buttons (1 left, 2 right,
/// 4 middle; 128: it is over the picture) and the steps its wheel was turned.</summary>
public readonly record struct PointerInput(short X, short Y, byte Buttons, sbyte Wheel);

/// <summary>What players 2 to 4 hold on controllers of their own, a word each (0: no controller).</summary>
public sealed record OtherPlayers(ulong Second, ulong Third, ulong Fourth)
{
    public ulong this[int player] => player switch { 2 => Second, 3 => Third, 4 => Fourth, _ => 0 };
}

/// <summary>
/// A replay: the whole game at its start (a state in memory) and every frame's buttons after it, with the game's
/// fingerprint. The same game (code, data, options, mods) plays it again frame for frame: the game is deterministic.
/// File: <see cref="ReplayFile"/>.
/// </summary>
public sealed class ReplayData
{
    public SessionFingerprint Fingerprint { get; init; }
    public ZeldaRtl.GameSnapshot Start { get; init; }
    public List<FrameInput> Frames { get; init; } = new();

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        var part = new ReplayPart(Start.ToBytes()) { Setup = new(Fingerprint) };
        part.Frames.AddRange(Frames);
        File.WriteAllBytes(path, new ReplayRecording { Parts = { part } }.ToBytes());
    }

    /// <summary>A replay file, from its start as far as its frames lead (a bug report's may go on elsewhere: a state loaded).</summary>
    public static ReplayData Load(string path)
    {
        var parts = ReplayFile.Read(File.ReadAllBytes(path)).Parts;
        var r = new ReplayData { Fingerprint = parts[0].Setup.Same, Start = parts[0].Start() };
        r.Frames.AddRange(parts[0].Frames);
        foreach (var p in parts.Skip(1).TakeWhile(p => p.GoesOn))
            r.Frames.AddRange(p.Frames);
        return r;
    }
}

/// <summary>
/// The replay recorded or played now: every game frame's input goes through <see cref="Frame"/> before the mods and
/// the game see it. Recording keeps the player's buttons and the music heard; playing gives the recorded ones instead.
/// </summary>
public static class Replay
{
    private static ReplayData s_rec, s_play;
    private static int s_pos;

    public static bool Recording => s_rec != null;
    public static bool Playing => s_play != null;
    /// <summary>The frames recorded so far, or the frame played of the replay's.</summary>
    public static int Position => s_rec?.Frames.Count ?? s_pos;
    /// <summary>The replay's frames (0 when none is played).</summary>
    public static int Length => s_play?.Frames.Count ?? 0;

    /// <summary>The mods' own controls held for the coming frame, a bit each: the player's, set before every frame, or the
    /// replay's when one is played.</summary>
    public static ulong Controls { get; set; }

    /// <summary>The mouse for the coming frame, for the mods that read it: the player's, or the replay's when one is played.</summary>
    public static PointerInput Pointer { get; set; }

    /// <summary>The other players' controllers for the coming frame, as <see cref="Controls"/>; null: no mod reads them.</summary>
    public static OtherPlayers Others { get; set; }

    /// <summary>The recording goes on after the replay played, in a part of its own (who plays its parts says it).</summary>
    public static bool MoreAfter { get; set; }

    /// <summary>The frame being played is a replay's, and what was recorded goes on after it: nobody is there to answer a screen
    /// that it opens. (The last one's stays, to be looked at.)</summary>
    public static bool Unattended => Aside || LocalPlayers.Follows && !LocalPlayers.Apart || s_given && (s_play != null || MoreAfter);

    /// <summary>The frame being played is run by itself, for nobody to see (a benchmark's starts, its stretches played through).</summary>
    public static bool Aside { get; set; }

    private static bool s_given;   // the frame's input came from the replay

    /// <summary>The replay played came to its end (the player has the game from there).</summary>
    public static event Action Ended;

    /// <summary>Starts recording from now (a replay played stops).</summary>
    public static void Record()
    {
        StopPlaying(false);
        s_rec = new ReplayData { Fingerprint = SessionFingerprint.Current(), Start = ZeldaRtl.CaptureState() };
    }

    /// <summary>Stops recording; the replay, or null when none was recorded.</summary>
    public static ReplayData StopRecording()
    {
        var r = s_rec;
        s_rec = null;
        ZeldaRtl.MusicPlayingGiven = -1;
        return r;
    }

    /// <summary>
    /// Plays a replay from its start: the reasons it cannot (another game), or an empty list.
    /// <paramref name="anyway"/>: it plays in another game too, as near as it can (a bug report, looked at with a mod
    /// corrected since): the differences are told, and only a start this game cannot take stops it.
    /// </summary>
    public static List<string> Play(ReplayData replay, bool anyway = false)
    {
        // compared once at the replay's start: its game file's options are this profile's for that file
        StopRecording();
        var before = ZeldaRtl.CaptureState();
        bool wasForeign = ZeldaRtl.ForeignGame;
        ZeldaRtl.BeginForeignGame();   // (its saves are not the player's: not written)
        List<string> problems;
        bool taken = true;
        try
        {
            ZeldaRtl.RestoreState(replay.Start);
            problems = SessionFingerprint.Current().Differences(replay.Fingerprint, "the replay");
        }
        catch (Exception ex) when (anyway)
        {
            taken = false;
            problems = new() { $"This game cannot take the replay's start ({ex.Message})." };
        }
        if (problems.Count != 0 && !(anyway && taken))
        {
            ZeldaRtl.RestoreState(before);   // not played: the game as it was
            if (!wasForeign)
                ZeldaRtl.EndForeignGame();
            return problems;
        }
        (s_play, s_pos) = (replay, 0);
        if (replay.Frames.Count == 0)
            StopPlaying(true);
        return problems;
    }

    /// <summary>Stops the replay played (the player has the game from here).</summary>
    public static void StopPlaying() => StopPlaying(false);

    private static void StopPlaying(bool ended)
    {
        if (s_play == null)
            return;
        s_play = null;
        ZeldaRtl.MusicPlayingGiven = -1;
        if (ended)
            Ended?.Invoke();
    }

    /// <summary>A game frame's input: the recorded one when playing; when recording, the player's, kept.</summary>
    public static int Frame(int inputs)
    {
        s_given = s_play != null;
        if (s_play != null)
        {
            var f = s_play.Frames[s_pos++];
            ZeldaRtl.MusicPlayingGiven = f.Music ? 1 : 0;
            (Controls, Pointer, Others) = (f.Controls, f.Pointer, f.Others);
            if (s_pos >= s_play.Frames.Count)
            {
                s_play = null;   // the last frame is still given; the next one is the player's
                Ended?.Invoke();
            }
            return f.Buttons;
        }
        if (s_rec != null)
        {
            bool music = ZeldaRtl.MusicPlayingHeard;
            ZeldaRtl.MusicPlayingGiven = music ? 1 : 0;   // the frame takes what was kept
            s_rec.Frames.Add(new FrameInput((ushort)(inputs & 0xffff), music, Controls, Pointer, Others));
        }
        return inputs;
    }

    /// <summary>After a frame played from a replay: the music is the sound's again unless the next frame gives it.</summary>
    public static void AfterFrame()
    {
        if (s_play == null && s_rec == null)
            ZeldaRtl.MusicPlayingGiven = -1;
        // back on the title, a replay or another's game over: the player's own saves again
        if (ZeldaRtl.ForeignGame && s_play == null && !LocalPlayers.Follows && Ram.main_module_index == 0)
            ZeldaRtl.EndForeignGame();
    }
}
