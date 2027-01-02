using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The own maps and rooms of the game played, when it was made with the GD Editor (<see cref="WorldRegistry.Project"/>): found by
/// name or number, and a mod's creature, boss or person put there, as in one of the game's areas or rooms. In a game without any,
/// the lists are empty and what is asked for is null.
/// <code>
/// // slime and warden: what your mod got from RegisterSprite
/// void PutThem(ModSpriteType slime, ModSpriteType warden)
/// {
///     Game.World.Project.Map("Misty Hollow")?.AddSprite(24, 30, slime);   // it appears each time Link comes in
///     Game.World.Project.Room("The Warden's hall")?.AddSprite(15, 10, warden);
/// }
/// </code>
/// All of it may be asked and done from a mod's Load on.
/// </summary>
public sealed class ProjectWorld
{
    /// <summary>The one ProjectWorld (<c>Game</c> gives it).</summary>
    internal static readonly ProjectWorld Instance = new();

    private ProjectWorld() { }

    private string _file, _name;
    private ProjectMap[] _maps = Array.Empty<ProjectMap>();
    private ProjectPlace[] _places = Array.Empty<ProjectPlace>();
    private ProjectRoom[] _rooms = Array.Empty<ProjectRoom>();

    /// <summary>The project's name; null: the game played was not made with the GD Editor.</summary>
    public string Name => Read()._name;
    /// <summary>Its own maps, those under the open sky, as the editor lists them.</summary>
    public IReadOnlyList<ProjectMap> Maps => Read()._maps;
    /// <summary>Its own dungeons, houses and caves.</summary>
    public IReadOnlyList<ProjectPlace> Places => Read()._places;
    /// <summary>The rooms of all of them.</summary>
    public IReadOnlyList<ProjectRoom> Rooms => Read()._rooms;

    /// <summary>One of its maps by its number (the editor's "map:5" is 5), which never changes; null: none has it.</summary>
    public ProjectMap Map(int id) => Maps.FirstOrDefault(m => m.Id == id);
    /// <summary>One of its maps by its name, large and small letters alike; the first, if several have it. Null: none has it.</summary>
    public ProjectMap Map(string name) => Maps.FirstOrDefault(m => Same(m.Name, name));
    /// <summary>One of its rooms by its number; null: none has it (the game's own rooms: <see cref="WorldRegistry.Rooms"/>).</summary>
    public ProjectRoom Room(RoomId id) => Rooms.FirstOrDefault(r => r.Id == id);
    /// <summary>One of its rooms by its name, large and small letters alike; the first, if several have it: then look in its place (<see cref="ProjectPlace.Room"/>). Null: none has it.</summary>
    public ProjectRoom Room(string name) => Rooms.FirstOrDefault(r => Same(r.Name, name));
    /// <summary>One of its dungeons, houses or caves by its name, large and small letters alike; the first, if several have it. Null: none has it.</summary>
    public ProjectPlace Place(string name) => Places.FirstOrDefault(p => Same(p.Name, name));

    /// <summary>The own map Link is on; null: on none.</summary>
    public ProjectMap CurrentMap => WorldRegistry.Instance.Here is Area && WorldBook.MapOf(ModWorldRegistry.Instance.Current) is > 0 and var id ? Map(id) : null;
    /// <summary>The own room Link is in; null: in none.</summary>
    public ProjectRoom CurrentRoom => WorldRegistry.Instance.Here is Room r ? Room(r.Id) : null;

    internal static bool Same(string a, string b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    // The project's files beside the game data, read once, and only if a mod asks.
    private ProjectWorld Read()
    {
        string file = GameData.Instance.AssetsFile;
        if (_file == file) return this;
        (_file, _name, _maps, _places, _rooms) = (file, null, Array.Empty<ProjectMap>(), Array.Empty<ProjectPlace>(), Array.Empty<ProjectRoom>());
        try
        {
            var book = WorldBook.Beside(file);
            _name = book.Name;
            _maps = book.Maps.Select(m => new ProjectMap(m.Id, m.Name ?? $"Map {m.Id}", m.Width, m.Height)).ToArray();
        }
        catch (Exception e) { Game.Log.Error("World", "The game data's maps could not be read: " + e.Message); }
        try
        {
            var book = RoomBook.Beside(file);
            _places = book.Places.Select(p => new ProjectPlace(p.Id, p.Name ?? $"Place {p.Id}", (ProjectPlaceKind)(int)p.Kind, p.BossRoom)).ToArray();
            _rooms = book.Rooms.Select(r => new ProjectRoom(r.Id, r.Name ?? $"Room {r.Id:X3}", r.Floor, _places.FirstOrDefault(p => p.Id == r.Place))).ToArray();
            foreach (var p in _places) p.Rooms = _rooms.Where(r => r.Place == p).ToArray();
        }
        catch (Exception e) { Game.Log.Error("Rooms", "The game data's rooms could not be read: " + e.Message); }
        return this;
    }

    // ---------------------------------------------------------------- what a mod puts there

    // The mods load before the game has the project's maps and rooms: what they put there waits for them.
    private static readonly List<Action> s_waiting = new();
    private static bool s_ready;

    internal static void Put(Action put)
    {
        if (s_ready) put();
        else s_waiting.Add(put);
    }

    /// <summary>The game has the project's maps and rooms (WorldBook.Apply, RoomBook.Apply).</summary>
    internal static void Ready()
    {
        s_ready = true;
        foreach (var put in s_waiting)
            try { put(); }
            catch (Exception e) { Game.Log.Error("World", "What a mod puts on the project's maps: " + e.Message); }
        s_waiting.Clear();
    }
}

/// <summary>What a <see cref="ProjectPlace"/> is.</summary>
public enum ProjectPlaceKind
{
    /// <summary>A dungeon: its own keys, map and compass.</summary>
    Dungeon,
    /// <summary>A house.</summary>
    House,
    /// <summary>A cave.</summary>
    Cave,
}

/// <summary>An own map of the game played (<see cref="ProjectWorld.Maps"/>), made with the GD Editor: a place under the open sky.</summary>
public sealed class ProjectMap
{
    internal ProjectMap(int id, string name, int width, int height) => (Id, Name, Width, Height) = (id, name, width, height);

    /// <summary>Its number (the editor's "map:5" is 5): never given to another map.</summary>
    public int Id { get; }
    /// <summary>Its name in the editor.</summary>
    public string Name { get; }
    /// <summary>How wide it is, in 16-pixel tiles.</summary>
    public int Width { get; }
    /// <summary>How high it is, in 16-pixel tiles.</summary>
    public int Height { get; }
    /// <summary>The map as the game plays it, a world with one area (0), for all else a world can do. Null while the mods load: there from <c>Game.Events.Program.Launched</c> on.</summary>
    public ModWorld World => WorldBook.WorldOf(Id);
    /// <summary>Link is on it now.</summary>
    public bool IsHere => ProjectWorld.Instance.CurrentMap == this;

    /// <summary>A mod's own sprite type put at tile (x, y) (16-pixel tiles from the top left, as the editor counts them): it appears each time Link comes in. One for each tile: another put there takes its place.</summary>
    public void AddSprite(int x, int y, ModSpriteType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if ((uint)x >= Width || (uint)y >= Height)
            throw new ArgumentOutOfRangeException(nameof(x), $"{Name} is {Width} x {Height} tiles");
        ProjectWorld.Put(() => World?.AddSprite(0, x, y, type));
    }

    /// <summary>Takes away the mods' sprite put at tile (x, y): it no longer comes with the map.</summary>
    public void RemoveSprite(int x, int y) => ProjectWorld.Put(() => { if (World is { } w) ModSpritePlaces.Remove(w, w.Head[0], x, y); });
}

/// <summary>An own dungeon, house or cave of the game played (<see cref="ProjectWorld.Places"/>), made with the GD Editor.</summary>
public sealed class ProjectPlace
{
    private readonly int _boss;
    internal ProjectPlace(int id, string name, ProjectPlaceKind kind, int boss) => (Id, Name, Kind, _boss) = (id, name, kind, boss);

    /// <summary>Its number: never given to another one.</summary>
    public int Id { get; }
    /// <summary>Its name in the editor.</summary>
    public string Name { get; }
    /// <summary>A dungeon, a house or a cave.</summary>
    public ProjectPlaceKind Kind { get; }
    /// <summary>Its rooms, of all its floors.</summary>
    public IReadOnlyList<ProjectRoom> Rooms { get; internal set; } = Array.Empty<ProjectRoom>();
    /// <summary>Its boss's room; null: it has none.</summary>
    public ProjectRoom BossRoom => Rooms.FirstOrDefault(r => (int)r.Id == _boss);
    /// <summary>One of its rooms by its name, large and small letters alike; null: none has it.</summary>
    public ProjectRoom Room(string name) => Rooms.FirstOrDefault(r => ProjectWorld.Same(r.Name, name));
}

/// <summary>An own room of the game played (<see cref="ProjectWorld.Rooms"/>), made with the GD Editor: 32 x 32 tiles of 16 pixels.</summary>
public sealed class ProjectRoom
{
    internal ProjectRoom(int id, string name, int floor, ProjectPlace place) => (Id, Name, Floor, Place) = ((RoomId)id, name, floor, place);

    /// <summary>Its number.</summary>
    public RoomId Id { get; }
    /// <summary>Its name in the editor.</summary>
    public string Name { get; }
    /// <summary>Its floor: 0 the ground floor, 1 the one above, -1 the first below.</summary>
    public int Floor { get; }
    /// <summary>The dungeon, house or cave it is in.</summary>
    public ProjectPlace Place { get; }
    /// <summary>The room itself, for all else a room can do. What is changed in it while the mods load is lost: change it from <c>Game.Events.Program.Launched</c> on.</summary>
    public Room Room => WorldRegistry.Instance.Rooms[Id];
    /// <summary>Link is in it now.</summary>
    public bool IsHere => ProjectWorld.Instance.CurrentRoom == this;

    /// <summary>A mod's own sprite type put at tile (x, y) (16-pixel tiles from the top left, 0 to 31): it appears each time Link comes in. One for each tile: another put there takes its place. In a room larger than the view, one that is to wait far from Link needs <see cref="ModSpriteType.StaysOffScreen"/>.</summary>
    public void AddSprite(int x, int y, ModSpriteType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if ((uint)x > 31 || (uint)y > 31)
            throw new ArgumentOutOfRangeException(nameof(x), "A room is 32 x 32 tiles");
        ProjectWorld.Put(() => Room.Change(r => { Take(r, x, y); r.ModSprites.Add(new RoomModSprite(type, x * 16, y * 16)); }));
    }

    /// <summary>Takes away the mods' sprite put at tile (x, y): it no longer comes with the room.</summary>
    public void RemoveSprite(int x, int y) => ProjectWorld.Put(() => Room.Change(r => Take(r, x, y)));

    private static void Take(RoomDefinition room, int x, int y) => room.ModSprites.RemoveAll(s => s.X / 16 == x && s.Y / 16 == y);
}
