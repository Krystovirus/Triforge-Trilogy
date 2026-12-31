using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// The last seconds of the player's own game, kept so that the game can go back to one of them (a mod asks for it:
/// <see cref="Keep"/>; nothing is kept otherwise). The whole state is kept every <see cref="kEvery"/> frames. Going
/// back shows those moments, last one first, then the player has the game from the one asked. Unlike a replay's start,
/// it is still the player's game: it saves and earns achievements as before.
/// </summary>
public static class Rewind
{
    /// <summary>The frames from one moment kept to the next.</summary>
    public const int kEvery = 6;
    // the frames each one shows on the way back (the game goes back three times as fast as it was played)
    private const int kShown = 2;
    private const int kDirections = 0xf0;   // (the joypad's Up, Down, Left, Right)

    private sealed record Moment(long Frame, int Buttons, byte[][][] Parts);

    private static readonly List<Moment> s_moments = new();   // the oldest first
    private static int s_keep, s_shown;
    private static long s_frame;    // the frames played since the moments are kept
    private static Moment s_to;     // going back to it

    /// <summary>The last frames to keep (0: none, as at the start).</summary>
    public static int Keep
    {
        get => s_keep;
        set
        {
            s_keep = Math.Max(0, value);
            if (s_keep == 0 && !Going)
                Forget();
        }
    }

    /// <summary>The frames the game can go back now.</summary>
    public static int Kept => s_moments.Count == 0 ? 0 : (int)(s_frame - s_moments[0].Frame);

    /// <summary>The game is going back.</summary>
    public static bool Going => s_to != null;

    /// <summary>The game is back: the player has it from here.</summary>
    public static event Action Ended;

    /// <summary>
    /// Goes back <paramref name="frames"/> frames, or as near as the moments kept allow, never further. The frames it
    /// goes back; 0 when it cannot (nothing kept, a replay played or recorded, a game that is not the player's).
    /// </summary>
    public static int Go(int frames)
    {
        if (Going || Replay.Playing || Replay.Recording || ZeldaRtl.ForeignGame || LocalPlayers.OnNetwork)
            return 0;
        var to = s_moments.Find(m => s_frame - m.Frame <= frames);
        if (to == null || to.Frame == s_frame)
            return 0;
        (s_to, s_shown) = (to, 0);
        ZeldaRtl.BeginForeignGame();   // (what is shown on the way is not played: nothing saved, earned or counted)
        AudioMix.GameOff = true;
        return (int)(s_frame - to.Frame);
    }

    /// <summary>Nothing before now to go back to (another state was loaded).</summary>
    public static void Forget()
    {
        if (!Going)
            s_moments.Clear();
    }

    /// <summary>A game frame's buttons: the player's, the moment kept when its turn comes; going back, those of the moment shown.</summary>
    public static int Frame(int inputs)
    {
        if (Going)
        {
            var last = s_moments[^1];
            if (last != s_to || s_shown < kShown)
            {
                Restore(last);   // (each frame shown anew: the picture is only right once a frame has run)
                if (++s_shown >= kShown && last != s_to)
                {
                    s_moments.RemoveAt(s_moments.Count - 1);
                    s_shown = 0;
                }
                (Replay.Controls, Replay.Others) = (0, null);
                return last.Buttons & kDirections;   // (Link walks as he did, no button is pressed again)
            }
            ZeldaRtl.EndForeignGame();
            AudioMix.GameOff = false;
            Restore(last);
            s_moments.RemoveAt(s_moments.Count - 1);   // (kept again below, with this frame's buttons)
            s_frame = last.Frame;
            s_to = null;
            Ended?.Invoke();
        }
        if (s_keep == 0 || ZeldaRtl.ForeignGame || Ram.main_module_index is <= 5 or 0x14 or 0x1b)
        {
            Forget();   // (the title, a game file chosen, loaded or starting; another's game)
            return inputs;
        }
        if (s_moments.Count == 0 || s_frame - s_moments[^1].Frame >= kEvery)
        {
            s_moments.RemoveAll(m => s_frame - m.Frame > s_keep);
            s_moments.Add(Capture(inputs));
        }
        s_frame++;
        return inputs;
    }

    // ---- a moment: most of the state is as it was a tenth of a second before, so it is cut in blocks, and those that
    // did not change are the same arrays as in the moment before ----

    private const int kBlock = 1024;

    private static Moment Capture(int inputs)
    {
        var s = ZeldaRtl.CaptureState();
        var before = s_moments.Count == 0 ? null : s_moments[^1].Parts;
        return new Moment(s_frame, inputs, new[]
        {
            Cut(s.Snes, before?[0]), Cut(s.Hdma, before?[1]), Cut(s.Port, before?[2]), Cut(s.Upper, before?[3]),
        });
    }

    private static byte[][] Cut(byte[] part, byte[][] before)
    {
        if (part == null)
            return null;
        var blocks = new byte[(part.Length + kBlock - 1) / kBlock][];
        for (int i = 0; i < blocks.Length; i++)
        {
            var now = part.AsSpan(i * kBlock, Math.Min(kBlock, part.Length - i * kBlock));
            blocks[i] = before != null && i < before.Length && now.SequenceEqual(before[i]) ? before[i] : now.ToArray();
        }
        return blocks;
    }

    private static byte[] Join(byte[][] blocks)
    {
        if (blocks == null)
            return null;
        var part = new byte[blocks.Length == 0 ? 0 : (blocks.Length - 1) * kBlock + blocks[^1].Length];
        for (int i = 0; i < blocks.Length; i++)
            blocks[i].CopyTo(part, i * kBlock);
        return part;
    }

    private static void Restore(Moment m) => ZeldaRtl.RestoreState(new ZeldaRtl.GameSnapshot
    {
        Snes = Join(m.Parts[0]), Hdma = Join(m.Parts[1]), Port = Join(m.Parts[2]), Upper = Join(m.Parts[3]),
    });
}
