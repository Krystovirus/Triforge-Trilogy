using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// A Tiled map put somewhere in the game (<see cref="TiledMap.PutInRoom"/>, <see cref="TiledMap.PutOutdoors"/>): its tiles are there, and each
/// time Link comes in its creatures are (the objects whose class is a type's name: a game sprite's as <c>Octorok</c>, or a mod's).
/// The other objects are the mod's to use: <see cref="LinkEntered"/>, <see cref="PlaceOf"/>.
/// </summary>
public sealed class TiledPlace
{
    private static readonly List<TiledPlace> s_all = new();
    private static int s_types = -1;   // how many types the mods had at the last look

    private readonly List<Sprite> _creatures = new();
    private readonly HashSet<int> _in = new();
    private readonly List<(int Bg, int X, int Y, Ppu.ExtBgTile Tile)> _tiles = new();
    private readonly List<(int X, int Y, bool Upper)> _behaviors = new();
    private readonly List<IDisposable> _events = new();

    internal TiledPlace(TiledMap map, RoomId room, int x, int y) : this(map, x, y) => Room = room;
    internal TiledPlace(TiledMap map, ModWorld world, int x, int y, bool darkWorld) : this(map, x, y) => (World, IsDarkWorld) = (world, darkWorld);

    private TiledPlace(TiledMap map, int x, int y)
    {
        if (x % 8 != 0 || y % 8 != 0)
            throw new ArgumentException($"({x}, {y}): a map is put on the game's grid of 8 pixels");
        (Map, X, Y) = (map, x, y);
    }

    /// <summary>The map.</summary>
    public TiledMap Map { get; }
    /// <summary>The room it is in; null: it is outdoors.</summary>
    public RoomId? Room { get; }
    /// <summary>Outdoors: the mod's world it is in; null: the game's.</summary>
    public ModWorld World { get; }
    /// <summary>Outdoors: it is on the Dark World's side.</summary>
    public bool IsDarkWorld { get; }
    /// <summary>Where its left is: a pixel of the room, or of the world.</summary>
    public int X { get; }
    /// <summary>Where its top is.</summary>
    public int Y { get; }
    /// <summary>It is still there (<see cref="Remove"/> was not called).</summary>
    public bool IsPut { get; private set; }

    /// <summary>Its creatures there now.</summary>
    public IEnumerable<Sprite> Creatures => _creatures.Where(s => s.Exists);

    /// <summary>One of the map's creatures was put, as Link came in: change it, or take it away.</summary>
    public GameEvent<TiledSpawnArgs> Spawned { get; } = new("TiledPlace.Spawned");
    /// <summary>Link came into the shape of one of its objects (his body's middle; a rectangle, an ellipse, a polygon or a tile, with a name or a class; not a creature's).</summary>
    public GameEvent<TiledObject> LinkEntered { get; } = new("TiledPlace.LinkEntered");
    /// <summary>Link left the shape of one of its objects.</summary>
    public GameEvent<TiledObject> LinkLeft { get; } = new("TiledPlace.LinkLeft");

    /// <summary>Where the middle of an object of the map is, in world pixels as Game.Link.X / Y.</summary>
    public (int X, int Y) PlaceOf(TiledObject o)
    {
        ArgumentNullException.ThrowIfNull(o);
        var (x, y) = Corner(o);
        return ToWorld((int)Math.Round(x + o.Width / 2), (int)Math.Round(y + o.Height / 2));
    }

    /// <summary>Takes the map away: its tiles and its creatures. The game's own tiles show again (their behavior: the next time Link comes in).</summary>
    public void Remove()
    {
        if (!IsPut)
            return;
        TakeAway();
        foreach (var e in _events)
            e.Dispose();
        _events.Clear();
        s_all.Remove(this);
        Map.Forget(this);
        IsPut = false;
    }

    internal void Put()
    {
        PutTiles();
        _events.Add(EventHub.Instance.World.RoomReady.Subscribe(e =>
        {
            if (Room is { } mine && SameRoom((int)mine, e.Room.Number))
                PutCreatures(_ => true);
        }));
        _events.Add(EventHub.Instance.World.AreaEntered.Subscribe(e =>
        {
            if (Room == null && e.World == World && (World != null || e.Area.IsDarkWorld == IsDarkWorld))
                PutCreatures(InArea(e.Area));
        }));
        s_all.Add(this);
        IsPut = true;
    }

    // The map was saved again: as it is now, at once if Link is there.
    internal void PutAgain()
    {
        TakeAway();
        PutTiles();
        _in.Clear();
        if (!IsHere)
            return;
        if (Room is { } room)
        {
            foreach (int r in DungBigRoom.Active ? DungBigRoom.ActiveParts : [Ram.dungeon_room_index])
                TileRegistry.Instance.ApplyRoomAttributes(r);
            PutCreatures(_ => true);
        }
        else
            PutCreatures(InArea(WorldRegistry.Instance.Areas[(AreaId)Ram.overworld_area_index]));
    }

    /// <summary>Link is where it is now: in its room, or in its world.</summary>
    public bool IsHere => WorldRegistry.Instance.IsPlaying && (Room is { } room
        ? WorldRegistry.Instance.IsIndoors && SameRoom((int)room, Ram.dungeon_room_index)
        : !WorldRegistry.Instance.IsIndoors && ModWorldRegistry.Instance.Current == World && (World != null || Ram.savegame_is_darkworld != 0 == IsDarkWorld));

    private static bool SameRoom(int a, int b) => RoomLinks.IsIn(a, b) || DungBigRoom.SameBigRoom(RoomLinks.Played(a), b);

    // Where its tiles go, with its top left there (8-pixel world tiles): the room, and those that show what is put in it.
    private IEnumerable<(Dictionary<long, Ppu.ExtBgTile>[] Maps, int Left, int Top)> Grounds()
    {
        if (Room is { } room)
            foreach (int r in RoomLinks.All((int)room))
                yield return (TileRegistry.Instance.RoomTiles(r), RoomRegistry.Instance.WorldX(r, X) >> 3, RoomRegistry.Instance.WorldY(r, Y) >> 3);
        else
            yield return (TileRegistry.Instance.OutdoorTiles(World, IsDarkWorld), X >> 3, Y >> 3);
    }

    private void PutTiles()
    {
        var cells = Map.Cells;
        bool Fits(int x, int y) => Room == null || (uint)(x + (X >> 3)) < 64 && (uint)(y + (Y >> 3)) < 64;
        var grounds = Grounds().ToList();
        for (int bg = 0; bg < 2; bg++)
        {
            foreach (var ((x, y), tile) in cells.Pictures[bg])
                if (Fits(x, y))
                {
                    foreach (var (maps, left, top) in grounds) maps[bg][Ppu.ExtBgKey(left + x, top + y)] = tile;
                    _tiles.Add((bg, x, y, tile));
                }
            foreach (var ((x, y), b) in cells.Behaviors[bg])
                if (Fits(x, y))
                    _behaviors.Add((x + (X >> 3), y + (Y >> 3), Room != null && bg == 0));
        }
        if (Room is { } r)
            for (int bg = 0; bg < 2; bg++)
                foreach (var ((x, y), b) in cells.Behaviors[bg])
                {
                    if (Fits(x, y))
                        TileRegistry.Instance.SetInRoom(r, x + (X >> 3), y + (Y >> 3), (TileBehavior)b, bg == 0);
                }
        else
            // (one level outdoors: what is over the ground says the last word)
            for (int bg = 1; bg >= 0; bg--)
                foreach (var ((x, y), b) in cells.Behaviors[bg])
                    TileRegistry.Instance.SetOutdoors(World, X + x * 8, Y + y * 8, (TileBehavior)b);
    }

    private void TakeAway()
    {
        foreach (var (maps, left, top) in Grounds())
        foreach (var (bg, x, y, tile) in _tiles)
        {
            long key = Ppu.ExtBgKey(left + x, top + y);
            if (maps[bg].TryGetValue(key, out var now) && now == tile)   // (not what was put over it since)
                maps[bg].Remove(key);
        }
        foreach (var (x, y, upper) in _behaviors)
            if (Room is { } r)
                TileRegistry.Instance.SetInRoom(r, x, y, null, upper);
            else
                TileRegistry.Instance.SetOutdoors(World, x * 8, y * 8, null);
        _tiles.Clear();
        _behaviors.Clear();
        foreach (var s in Creatures.ToArray())
            s.Remove();
        _creatures.Clear();
    }

    private Func<(int X, int Y), bool> InArea(Area area)
    {
        int id = (int)area.Id & 0x3f, wide = area.IsLarge ? 2 : 1, high = wide;
        if (World != null)
            (wide, high) = World.AreaSize(id);
        int left = (id & 7) * 512, top = (id >> 3) * 512;
        return at => at.X >= left && at.Y >= top && at.X < left + wide * 512 && at.Y < top + high * 512;
    }

    private void PutCreatures(Func<(int X, int Y), bool> here)
    {
        _creatures.RemoveAll(s => !s.Exists);
        if (ModHooks.SpritesAreBack)
        {
            // a state was loaded: those of these types that came with it are the map's
            var types = Map.Objects.Select(Map.CreatureOf).Where(t => t != null).ToHashSet();
            _creatures.Clear();
            _creatures.AddRange(Game.Actors.Sprites.Where(s => types.Contains(s.Type as CreatureType)));
            return;
        }
        foreach (var o in Map.Objects)
        {
            if (!o.IsVisible || !o.Layer.IsVisible || Map.CreatureOf(o) is not { } type)
                continue;
            var at = PlaceOf(o);
            if (!here(at))
                continue;
            var s = type.Spawn(at.X - 8, at.Y - 8, a =>
            {
                if (o.Properties.Has("health"))
                    a.Health = (int)o.Properties.Number("health");
            });
            if (s == null)
            {
                ModLog.Write("Tiled", ModLogLevel.Warning, $"{Map}: {o}: no place free for one more creature");
                continue;
            }
            if (Room is { } room && BigRoom.Instance.Of(RoomLinks.Played((int)room)) is { } part)
                s.HomePart = part;
            _creatures.Add(s);
            Spawned.Raise(new TiledSpawnArgs(o, s));
        }
    }

    private (double X, double Y) Corner(TiledObject o) =>
        (o.X + o.Layer.OffsetX - Map.Left * Map.TileWidth, o.Y + o.Layer.OffsetY - Map.Top * Map.TileHeight);

    private (int X, int Y) ToWorld(int x, int y) => Room is { } room
        ? (RoomRegistry.Instance.WorldX(RoomLinks.Played((int)room), X) + x, RoomRegistry.Instance.WorldY(RoomLinks.Played((int)room), Y) + y) : (X + x, Y + y);

    private void Watch()
    {
        if (!LinkEntered.HasHandlers && !LinkLeft.HasHandlers)
            return;
        bool here = IsHere;
        var (left, top) = ToWorld(0, 0);
        double x = Ram.link_x_coord + 8 - left, y = Ram.link_y_coord + 16 - top;
        foreach (var o in Map.Objects.ToArray())
        {
            if (o.Width <= 0 || o.Height <= 0 || o.Name.Length + o.Class.Length == 0 || Map.CreatureOf(o) != null)
                continue;
            var (cx, cy) = Corner(o);
            bool inside = here && TiledCells.IsIn(o, o.IsEllipse, x - cx + o.X, y - cy + o.Y);
            if (inside ? _in.Add(o.Id) : _in.Remove(o.Id))
                (inside ? LinkEntered : LinkLeft).Raise(o);
        }
    }

    internal static void AfterFrame()
    {
        if (s_all.Count == 0)
            return;
        if (s_types != Game.ModTypes.Count)
        {
            s_types = Game.ModTypes.Count;
            foreach (var map in s_all.Select(p => p.Map).Distinct().ToArray())
                map.KnowCreatures();
        }
        long ms = (long)ModHooks.Frame * 1000 / 60;
        foreach (var p in s_all.ToArray())
        {
            if (p.IsHere)
                p.Map.Cells.At(ms);
            if (WorldRegistry.Instance.IsPlaying)
                p.Watch();
        }
    }
}

/// <summary>What <see cref="TiledPlace.Spawned"/> tells.</summary>
/// <param name="Object">The object of the map.</param>
/// <param name="Sprite">The creature put there.</param>
public readonly record struct TiledSpawnArgs(TiledObject Object, Sprite Sprite);
