using System;

namespace Triforge.RomData;

/// <summary>The parts of the game's data, as the player knows them (what a patch changes: <see cref="PatchedGame"/>).</summary>
[Flags]
public enum GameParts
{
    None = 0,
    /// <summary>The Light World and the Dark World: their maps, enemies, entrances.</summary>
    World = 1,
    /// <summary>The dungeons and the houses: rooms, chests, enemies.</summary>
    Dungeons = 2,
    /// <summary>The words: the dialogue and its letters, the end's.</summary>
    Texts = 4,
    /// <summary>The songs, the sounds.</summary>
    Music = 8,
    Pictures = 16,
    Colors = 32,
    /// <summary>What each weapon does to each enemy, speeds, delays, what an item gives.</summary>
    Rules = 64,
    /// <summary>The dungeons' maps, the title, the map screen.</summary>
    Maps = 128,
    /// <summary>The words drawn on the screens: the item menu, the file select.</summary>
    Screens = 256,
    /// <summary>The words of the end: the places' names, the credits.</summary>
    Ending = 512,
    All = 1023,
}
