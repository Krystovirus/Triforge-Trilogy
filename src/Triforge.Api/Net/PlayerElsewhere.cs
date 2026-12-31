using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>Whether a player can go to another one now, or why not (<see cref="GamePlayers.CanGoTo"/>).</summary>
public enum PlayerReach
{
    /// <summary>He can.</summary>
    Yes,
    /// <summary>Nobody of that number plays, or it is the player himself.</summary>
    NotPlaying,
    /// <summary>He is doing something: in the air, fighting, carrying, at a door, in a scene.</summary>
    YouAreBusy,
    /// <summary>The other one is, or is on the way somewhere.</summary>
    TheyAreBusy,
}

/// <summary>A player who is somewhere else in the world (<see cref="GamePlayers.Elsewhere"/>), as last heard of: a few times a second.</summary>
public sealed class PlayerElsewhere
{
    private readonly FarLink _far;

    internal PlayerElsewhere(FarLink far) => _far = far;

    /// <summary>The player's number, from 1, the same wherever they are.</summary>
    public int Number => _far.Player + 1;

    /// <summary>The color they chose.</summary>
    public PlayerColor Color => (PlayerColor)Presentation.Input.Party.ColorOf(_far.Player);

    /// <summary>The name they go by on the network; empty around one screen (<see cref="LinkPlayer.Name"/>).</summary>
    public string Name => Presentation.Input.Party.NameOf(_far.Player);

    /// <summary>Their head, 16 x 16, in their color.</summary>
    public ModImage Head => Modding.PartnerPictures.Head(Color);

    /// <summary>Their health in eighths of a heart.</summary>
    public int Health => _far.Health;

    /// <summary>Their magic.</summary>
    public int Magic => _far.Magic;

    /// <summary>They go through a door or a scene just now: <see cref="Place"/> is not known.</summary>
    public bool IsOnTheWay => _far.Place < 0;

    /// <summary>The room or the area they are in; null on the way.</summary>
    public IPlace Place => _far.Place < 0 ? null : _far.Place < 0x10000 ? Room : WorldRegistry.Instance.Areas[(AreaId)(_far.Place & 0xffff)];

    /// <summary>The room they are in; null outdoors.</summary>
    public Room Room => _far.Place is >= 0 and < 0x10000 ? WorldRegistry.Instance.Rooms[_far.Place] : null;

    /// <summary>They are in a house, a cave or a dungeon.</summary>
    public bool IsIndoors => _far.Place is >= 0 and < 0x10000;

    /// <summary>They are in the Dark World, or in a dungeon of it.</summary>
    public bool IsDarkWorld => _far.Dark;

    internal int Palace => _far.Palace;

    /// <summary>The game's dungeon they are in; null: none, or a mod's (<see cref="ModDungeon"/>).</summary>
    public Dungeon Dungeon => _far.Palace != 0xff && _far.Palace >> 1 < 14 ? DungeonRegistry.Instance[(DungeonId)(_far.Palace >> 1)] : null;

    /// <summary>The mod's dungeon they are in; null: none.</summary>
    public ModDungeon ModDungeon => _far.Palace == 0xff ? null : DungeonRegistry.Instance.Mods.FirstOrDefault(d => d.Number == _far.Palace >> 1);

    /// <summary>Their place along x in world pixels, in the room or the area they are in.</summary>
    public int X => _far.X;

    /// <summary>Their place along y in world pixels.</summary>
    public int Y => _far.Y;

    /// <summary>Their place on the world's map along x, in world pixels: indoors, the door they went in by.</summary>
    public int MapX => _far.MapX;

    /// <summary>Their place on the world's map along y, in world pixels.</summary>
    public int MapY => _far.MapY;

    /// <summary>The player's number and color, for logs.</summary>
    public override string ToString() => $"Player {Number} ({Color}), elsewhere";
}
