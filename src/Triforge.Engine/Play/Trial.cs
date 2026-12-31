using System;
using Triforge.Engine.Achievements;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// The player's own game put aside while a mod plays something else in it (a test tried again and again), and put back at the end as it
/// was, nothing of what went on between saved, earned or counted. What is asked is done between two frames.
/// </summary>
internal static class Trial
{
    private static ZeldaRtl.GameSnapshot s_own;
    private static (bool, bool) s_clean;
    private static ZeldaRtl.GameSnapshot s_next;
    private static Action s_put;
    private static bool s_ending;

    /// <summary>One goes on.</summary>
    public static bool Running => s_own != null;

    /// <summary>The player's game is back.</summary>
    public static event Action Ended;

    /// <summary>The game can be put aside now.</summary>
    public static bool Can => !Running && !LocalPlayers.OnNetwork && !ZeldaRtl.ForeignGame && !Replay.Playing && !Rewind.Going && Ram.main_module_index is > 5 and not 0x14 and not 0x1b;

    public static ZeldaRtl.GameSnapshot Begin()
    {
        Replay.StopRecording();
        s_own = ZeldaRtl.CaptureState();
        s_clean = AchievementBook.Cleanness;
        s_ending = false;
        ZeldaRtl.BeginForeignGame();
        return s_own;
    }

    /// <summary>Before the next frame the game is at that moment.</summary>
    public static void Put(ZeldaRtl.GameSnapshot moment, Action then)
    {
        if (Running)
            (s_next, s_put) = (moment, then);
    }

    /// <summary>Before the next frame the player's game is back.</summary>
    public static void End() => s_ending = Running;

    /// <summary>Before a frame: what was asked.</summary>
    public static void Before()
    {
        if (!Running)
            return;
        if (s_ending || Ram.main_module_index == 0)   // (its end was asked, or it came to the title)
        {
            EndNow();
            return;
        }
        if (s_next is not { } next)
            return;
        var then = s_put;
        (s_next, s_put) = (null, null);
        Replay.StopRecording();
        Replay.StopPlaying();
        ZeldaRtl.BeginForeignGame();
        ZeldaRtl.RestoreState(next);
        then?.Invoke();
    }

    /// <summary>The player's game is back at once (the program closes).</summary>
    public static void EndNow()
    {
        if (!Running)
            return;
        var own = s_own;
        (s_own, s_next, s_put, s_ending) = (null, null, null, false);
        Replay.StopRecording();
        Replay.StopPlaying();
        ZeldaRtl.EndForeignGame();
        ZeldaRtl.RestoreState(own);
        AchievementBook.Cleanness = s_clean;
        Ended?.Invoke();
    }
}
