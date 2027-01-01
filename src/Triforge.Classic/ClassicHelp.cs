namespace Triforge.Classic;

/// <summary>What the player has made easier in an NES game (its mod menu); all as it is here: the game as it was.</summary>
public sealed class ClassicHelp
{
    /// <summary>What a hit takes: 0 as in the game, 1 half of it, 2 nothing.</summary>
    public int Damage;
    /// <summary>Life, magic that come back by themselves: 0 no, 1 slowly, 2, 3 fast.</summary>
    public int HeartsBack, MagicBack;
    public bool EndlessMagic, EndlessBombs, EndlessRupees, EndlessKeys, EndlessLives, StrongSword, FastTexts, LitRooms;
    /// <summary>The experience gained, times that.</summary>
    public int Experience = 1;

    /// <summary>The game is easier than it was made: what is achieved so does not count as without it.</summary>
    public bool Eases => Damage != 0 || HeartsBack != 0 || MagicBack != 0 || EndlessMagic || EndlessBombs || EndlessRupees || EndlessKeys || EndlessLives || StrongSword || Experience > 1;

    /// <summary>How many frames go by between two times a little of it comes back.</summary>
    public static int Pace(int how) => how switch { 1 => 1200, 2 => 480, _ => 180 };
}
