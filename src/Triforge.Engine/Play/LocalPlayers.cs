using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// Several players on this computer: who plays, as each frame of the game says it (<see cref="Replay.Others"/>, so that a replay has
/// them too), given to the game's other Links (<see cref="Partners"/>).
/// </summary>
public static class LocalPlayers
{
    /// <summary>In a player's word: they play, a Link of their own; the players may hurt each other; they are all in one picture.</summary>
    public const ulong Plays = 1ul << 15, Strikes = 1ul << 16, OneScreen = 1ul << 17;

    /// <summary>The game is played with other devices of the network, or is another's: it goes back to no moment, and no speed but its own.</summary>
    public static bool OnNetwork { get; set; }

    /// <summary>This device plays in another's game: every frame is given (nothing of it is saved here, nobody answers a screen that it opens).</summary>
    public static bool Follows { get; set; }

    /// <summary>The test tools' players, in place of the controllers'; null: nobody's.</summary>
    public static System.Func<OtherPlayers> Scripted;

    /// <summary>Before a frame of the game. A player whose word says nothing any more has left, those after them are one place lower at the next frame.</summary>
    public static void Give(OtherPlayers others)
    {
        int wanted = 1;
        for (int p = 2; p <= Partners.Most; p++)
            if (IsHere(others, p))
                wanted++;
        if (wanted == 1 && !Partners.On)
            return;
        if (Partners.StartsAgain)
        {
            Partners.AfterFileState();
            Hold(others);   // (any of them says where to start)
            return;
        }
        if (!Partners.FilePlayed)
        {
            Partners.Alone();   // (the title, the game files: each comes in when a file is played)
            return;
        }
        for (int p = Partners.Count; p > 1; p--)
            if (!IsHere(others, p))
                Partners.Leave(p - 1);
        while (Partners.Count < wanted && Partners.CanCome)
            Partners.Play(Partners.Count + 1);
        Hold(others);
    }

    private static void Hold(OtherPlayers others)
    {
        for (int p = 2, link = 1; p <= Partners.Most; p++)
            if (IsHere(others, p) && link < Partners.Count)
            {
                Partners.Hold(link++, (int)(others[p] & FourthItem.All));
                (Partners.HurtEachOther, Partners.OneScreen) = ((others[p] & Strikes) != 0, (others[p] & OneScreen) != 0);
            }
    }

    private static bool IsHere(OtherPlayers others, int player) => others != null && (others[player] & Plays) != 0;
}
