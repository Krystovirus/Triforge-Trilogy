namespace Triforge.Classic;

/// <summary>What a mark of the map stands for.</summary>
public enum ClassicMarkKind { Place, Town, Shop, Heart, Magic, Item, Key, Money, Life, Way }

/// <summary>
/// A place of the panel's map worth the way: what is there, whether it is done (taken, learned, won). Read from the game's own data and from the game
/// file played, so it is true to every version of the cartridge. Only what Link can come to with what he has is given.
/// </summary>
/// <param name="X">where it is on the map, 0 to 1</param>
/// <param name="Name">what it is, in English (the panel says it in the player's language); its {0} is <paramref name="Number"/></param>
public readonly record struct ClassicMark(float X, float Y, ClassicMarkKind Kind, string Name, bool Done, int Number = 0)
{
    /// <summary>Link has not been there yet (said where the game keeps it itself).</summary>
    public bool Unseen { get; init; }
}
