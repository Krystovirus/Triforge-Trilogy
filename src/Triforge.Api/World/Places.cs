using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>What kind of place Link can be in.</summary>
public enum PlaceKind
{
    /// <summary>An area of the overworld (Light World 0x00-0x3F, Dark World 0x40-0x7F, the special ones from 0x80).</summary>
    Area,
    /// <summary>A room of a building, a cave or a dungeon (0x000-0x127, and the mods' new ones).</summary>
    Room,
}

/// <summary>A place of the world: an overworld area or a room. Each carries the mods' data (<see cref="IGameObject.Properties"/>).</summary>
public interface IPlace : IGameObject
{
    /// <summary>A room or an overworld area.</summary>
    PlaceKind Kind { get; }

    /// <summary>The game's number of it (an area's, a room's).</summary>
    int Id { get; }

    /// <summary>Link is there now.</summary>
    bool IsHere { get; }
}

/// <summary>
/// The world as objects (<see cref="Game.World"/>): the place Link is in, the rooms, the overworld's areas, the
/// entrances, the dungeons, and the events of coming into a place and leaving it.
/// <code>
/// Game.Events.World.RoomEntered.Subscribe(e => { if (e.Room.Id == RoomId.LinksHouse) Game.Texts.Show("Home!"); });
/// Game.World.Rooms[RoomId.LinksHouse].Change(r => r.Sprites.Add(new RoomSprite(SpriteId.Cucco, 10, 12)));   // a cucco at home
/// Game.World.Areas[AreaId.LinksHouse].SetTile(10, 20, OverworldTile.Grass);
/// </code>
/// </summary>
public sealed partial class WorldRegistry
{
    /// <summary>The one WorldRegistry (<c>Game</c> gives it).</summary>
    internal static readonly WorldRegistry Instance = new();

    /// <summary>Exits: where Link lands when he leaves a room outdoors, or a warp puts him.</summary>
    public ExitRegistry Exits => ExitRegistry.Instance;

    /// <summary>The overworld's secrets and the rooms' bombable walls.</summary>
    public SecretRegistry Secrets => SecretRegistry.Instance;

    /// <summary>The things of the mods that answer to Link: plates, switches... (<see cref="SpotKind"/>).</summary>
    public SpotRegistry Spots => SpotRegistry.Instance;
    /// <summary>The puzzles of rooms: what they ask for, and what they do once solved.</summary>
    public PuzzleRegistry Puzzles => PuzzleRegistry.Instance;

    /// <summary>What strikes now: the swing of the sword, arrows in flight, a bomb going off... (<see cref="Blow"/>).</summary>
    public System.Collections.Generic.IReadOnlyList<Blow> Blows => BlowRunner.Now;

    /// <summary>The mods' tiles: behaviors and pictures.</summary>
    public TileRegistry Tiles => TileRegistry.Instance;

    /// <summary>The overworld's map: its areas' tiles, its sprites.</summary>
    public OverworldMap Overworld => OverworldMap.Instance;

    /// <summary>The mods' worlds: creating them, warps to them, the one Link is in.</summary>
    public ModWorldRegistry ModWorlds => ModWorldRegistry.Instance;

    /// <summary>The own maps and rooms of the game played, when it was made with the GD Editor: found by name or number, a mod's creature put there.</summary>
    public ProjectWorld Project => ProjectWorld.Instance;

    /// <summary>Lights placed in the world.</summary>
    public LightRegistry Lights => LightRegistry.Instance;

    /// <summary>Places where no fight should start.</summary>
    public SafeZoneRegistry SafeZones => SafeZoneRegistry.Instance;

    /// <summary>The game's map of the world (X outdoors), and the mods' marks on it.</summary>
    public GameMap Map => GameMap.Instance;

    /// <summary>The gravestones Link can move.</summary>
    public GraveRegistry Graves => GraveRegistry.Instance;

    /// <summary>The hidden traps where Link is: floors that fall away, Wallmasters, cannon balls...</summary>
    public TrapRegistry Traps => TrapRegistry.Instance;

    private WorldRegistry() { }

    /// <summary>The place Link is in now, in a game file (null on the title, the file select, the story's demo, the credits).</summary>
    public IPlace Here => main_module_index is <= 0x05 or 0x14 or 0x1A ? null
        : IsIndoors ? Rooms[RoomNumber] : Areas[(AreaId)overworld_area_index];


    /// <summary>The rooms, by number (the game's 0x000-0x127 and the mods' new ones): read, change and add them.</summary>
    public RoomRegistry Rooms => RoomRegistry.Instance;

    /// <summary>The overworld's areas, by number.</summary>
    public AreaRegistry Areas { get; } = new();

    /// <summary>The entrances (the game's 0x00-0x84 and the mods'): where each leads, adding and leading doors elsewhere.</summary>
    public EntranceRegistry Entrances => EntranceRegistry.Instance;

    /// <summary>The game's dungeons (<see cref="DungeonId"/>), their prizes and keys, and the mods' dungeons.</summary>
    public DungeonRegistry Dungeons => DungeonRegistry.Instance;

    /// <summary>The dungeon Link is in now, or null.</summary>
    public Dungeon CurrentDungeon => PlayerCharacter.Instance.Dungeon is int d and >= 0 and < 14 ? Dungeons[(DungeonId)d] : null;

    private static int EntranceCount() => GameData.Instance.Assets.Get("kEntranceData_rooms").Length / 2;
}

/// <summary>
/// A room of a building, a cave or a dungeon: what the game loads for it (its <see cref="RoomDefinition"/>: header,
/// objects, doors, sprites, chests, secrets...), to read and change. A change shows the next time the room loads.
/// </summary>
public sealed class Room : IPlace
{
    internal Room(int id) => Number = id;

    /// <summary>Its number in the game (the engine's own use).</summary>
    internal int Number { get; }
    int IPlace.Id => Number;

    /// <summary>Always <see cref="PlaceKind.Room"/>.</summary>
    public PlaceKind Kind => PlaceKind.Room;
    /// <summary>Which room it is: one of the game's by its name, or a mod's (<see cref="RoomRegistry.NewId"/>).</summary>
    public RoomId Id => (RoomId)Number;
    /// <summary>Its <see cref="RoomId"/>'s name for a room that has one; else "room" and its number.</summary>
    public string Name => Enum.IsDefined(Id) && !ZeldaGame.ParallelWorlds.On ? Id.ToString() : $"room 0x{Number:X3}";   // (a hack's rooms are other ones)
    /// <summary>Always true: a room is never removed.</summary>
    public bool Exists => true;
    /// <inheritdoc/>
    public PropertyBag Properties { get; } = new();
    /// <summary>Link is in this room now (or in a mod's that is this one: <see cref="StandsFor"/>).</summary>
    public bool IsHere => WorldRegistry.Instance is var w && w.IsIndoors && (w.RoomNumber == Number || w.LoadedRoomNumber == Number);

    /// <summary>
    /// The pots, and the blocks that are lifted (a big one counts once), still standing in the room while Link is in it: what he lifted,
    /// broke or blew up since he came in is not there any more. Empty for a room he is not in.
    /// </summary>
    public IReadOnlyList<RoomPot> Pots
    {
        get
        {
            var standing = new List<RoomPot>();
            if (!IsHere)
                return standing;
            for (int slot = 0; slot < ZeldaGame.ObjectSlots.End; slot++)
            {
                int at = Get_dung_object_tilemap_pos(slot), tile = (at & 0x3fff) >> 1, kind = ZeldaGame.ObjectSlots.State(slot) & 0xf0f;
                int family = ZeldaGame.ObjectSlots.State(slot) & 0xf0f0;
                if ((family == 0x1010 || family == 0x2020 && kind == 0) && Get_dung_bg2_attr_table(tile) is var does && (does & 0xf0) == 0x70
                    && ZeldaGame.ObjectSlots.At(tile, (byte)does) == slot)
                    standing.Add(RoomPot.Of(Number, at));
            }
            return standing;
        }
    }

    /// <summary>One of the game's rooms (else a mod's new id).</summary>
    public bool IsGame => !RoomRegistry.Instance.IsNewRoomId(Number);

    /// <summary>
    /// The game's room this mod's room is: the same one drawn another way, put elsewhere or joined with others. Null: a room of its own.
    /// Everything takes it for that one. What is done in it is done in that room, both ways: chests, keys, doors, pots, enemies beaten,
    /// the boss, what the map shows. What the game does by a room's number happens in it too: its people, its way out, its special places.
    /// And <see cref="WorldRegistry.Room"/>, the events, the items' sources, the shops and the sprites' colors name that room: a randomizer
    /// or a tracker works in it with nothing to change. The room itself is <see cref="WorldRegistry.LoadedRoom"/>.
    /// Its chests, its sprites and its first four doors go in the order the game's room has them.
    /// <code>
    /// // Kakariko's tavern a second time, its walls and floor to change as one likes: its chest is the same one
    /// var game = Game.World.Rooms[RoomId.KakarikoTavernAndInn];
    /// var mine = Game.World.Rooms[(RoomId)0x240];
    /// mine.Set(game.Original);
    /// mine.StandsFor = game.Id;
    /// </code>
    /// </summary>
    public RoomId? StandsFor
    {
        get => ZeldaGame.RoomStore.StandFor.TryGetValue(Number, out int r) ? (RoomId)r : null;
        set
        {
            if (value is not { } room)
            {
                ZeldaGame.RoomStore.StandFor.Remove(Number);
                return;
            }
            if (IsGame)
                throw new InvalidOperationException("one of the game's rooms is itself: a mod's new room stands for one (RoomRegistry.IsNewRoomId)");
            if ((int)room is < 0 or >= 0x128)
                throw new ArgumentOutOfRangeException(nameof(value), "one of the game's rooms");
            bool isNew = StandsFor != value;
            ZeldaGame.RoomStore.StandFor[Number] = (int)room;
            if (isNew) TileRegistry.Instance.Carry(RoomLinks.SourceOf(Number), Number);
        }
    }

    /// <summary>
    /// The room whose things put there by mods show in this mod's room too, for a room that is another one under a number of its own, such as a
    /// copy of it in a joined floor: the tiles, looks and pictures of <see cref="WorldRegistry.Tiles"/>, the Tiled maps, the spots and the puzzles, at the same places. What is there
    /// already comes along, and so does what is put there later. Only that: chests, keys, doors, flags and saves stay this room's own.
    /// <see cref="StandsFor"/> does this by itself, and shares those too. Null: only its own.
    /// <code>
    /// var mine = Game.World.Rooms[(RoomId)0x240];
    /// mine.Set(Game.World.Rooms[RoomId.Sanctuary].Original);
    /// mine.ShowsWhatIsPutIn = RoomId.Sanctuary;
    /// </code>
    /// </summary>
    public RoomId? ShowsWhatIsPutIn
    {
        get => RoomLinks.Get(Number) is { } r ? (RoomId)r : StandsFor;
        set
        {
            if (value is { } room)
            {
                if (IsGame)
                    throw new InvalidOperationException("one of the game's rooms is itself: a mod's new room shows what is put in another (RoomRegistry.IsNewRoomId)");
                if ((int)room == Number || RoomLinks.SourceOf((int)room) != (int)room)
                    throw new ArgumentException("another room, and one that is not linked itself", nameof(value));
            }
            bool isNew = RoomLinks.Get(Number) != (int?)value;
            RoomLinks.Set(Number, (int?)value);
            if (isNew && value != null) TileRegistry.Instance.Carry((int)value, Number);
        }
    }

    /// <summary>What the game loads for it now (a copy; <see cref="Change"/> or <see cref="Set"/> to change it).</summary>
    public RoomDefinition Definition => RoomRegistry.Instance.Get(Number);

    /// <summary>The game's own room (a copy).</summary>
    public RoomDefinition Original => RoomRegistry.Instance.Original(Number);

    /// <summary>Changes it: its definition given to <paramref name="change"/>, then the game loads that.</summary>
    public void Change(Action<RoomDefinition> change)
    {
        var d = Definition;
        change(d);
        Set(d);
    }

    /// <summary>
    /// A part of another room brought into this one, with what is in it: its chests with what they hold, its torches, its blocks and its pots are real here too, and all of it
    /// keeps the look of the room it is from. In tiles of 8 pixels (a room: 64 x 64).
    /// <code>
    /// Game.World.Rooms[RoomId.Sanctuary].Bring(RoomId.IcePalace1FEntrance, 20, 20, 16, 12, 24, 40);
    /// </code>
    /// </summary>
    /// <param name="from">The room it is cut from, as the game has it (a mod's: as it is defined now).</param>
    /// <param name="x">Tiles from that room's left.</param>
    /// <param name="y">Tiles from its top.</param>
    /// <param name="width">In tiles.</param>
    /// <param name="height">In tiles.</param>
    /// <param name="toX">Where it goes in this room, tiles from the left.</param>
    /// <param name="toY">Tiles from the top.</param>
    /// <returns>The ground of it, as it was laid.</returns>
    /// <exception cref="InvalidOperationException">The room would have more chests than the game can keep (6).</exception>
    public TilePatch Bring(RoomId from, int x, int y, int width, int height, int toX, int toY)
    {
        if (x < 0 || y < 0 || width < 1 || height < 1 || x + width > 64 || y + height > 64)
            throw new ArgumentOutOfRangeException(nameof(width), "a part of the room's 64 x 64 tiles");
        if (toX < 0 || toY < 0 || toX + width > 64 || toY + height > 64)
            throw new ArgumentOutOfRangeException(nameof(toX), "it has to fit into the room's 64 x 64 tiles");
        var source = RoomRegistry.Instance.AsMade(from);
        var look = TileLook.Of(from);
        bool In(int tx, int ty) => tx >= x && ty >= y && tx < x + width && ty < y + height;
        static bool IsChest(RoomObject o) => o.SpecialId is { } id && (int)id is 0x19 or 0x1a or 0x31 or 0x32;
        static bool Holds(RoomObject o) => o.SpecialId is { } id && (int)id is 0x19 or 0x31;
        // what it is made of without them: the ground under them
        var bare = source.Clone();
        bare.Blocks.RemoveAll(b => In(b.X, b.Y & 63));
        bare.Torches.RemoveAll(t => In(t.X, t.Y & 63));
        var chests = new List<(int Layer, RoomObject Chest, RoomChest What)>();
        int n = 0;
        for (int layer = 0; layer < source.Objects.Length; layer++)
            foreach (var o in source.Objects[layer])
                if (Holds(o))
                {
                    if (n < source.Chests.Count && In(o.X, o.Y)) chests.Add((layer, o, source.Chests[n]));
                    n++;
                }
        foreach (var list in bare.Objects)
            list.RemoveAll(o => IsChest(o) && In(o.X, o.Y));
        Change(d =>
        {
            if (d.Chests.Count + chests.Count > 6)
                throw new InvalidOperationException($"{this} would have {d.Chests.Count + chests.Count} chests: the game keeps 6 of a room");
            foreach (var b in source.Blocks.Where(b => In(b.X, b.Y & 63)))
                d.Blocks.Add(new RoomBlock(b.X - x + toX, b.Y - y + toY, b.IsUpper) { Look = b.Look ?? look });
            foreach (var t in source.Torches.Where(t => In(t.X, t.Y & 63)))
                d.Torches.Add(new RoomTorch(t.X - x + toX, t.Y - y + toY, t.IsLit, t.IsUpper) { Look = t.Look ?? look });
            foreach (var (layer, chest, what) in chests)
            {
                // (what the chests hold is listed in the order they are drawn)
                int at = 0;
                for (int l = 0; l <= layer; l++) at += d.Objects[l].Count(Holds);
                d.Objects[layer].Add(new RoomObject((RoomSpecialObject)chest.SpecialId, chest.X - x + toX, chest.Y - y + toY) { Look = chest.Look ?? look });
                d.Chests.Insert(Math.Min(at, d.Chests.Count), what);
            }
        });
        var ground = TilePatch.OfRoom(from, bare, x, y, width, height, false);
        TileRegistry.Instance.SetPatchInRoom((RoomId)Number, toX * 8, toY * 8, ground);
        return ground;
    }

    /// <summary>The game loads this for it from now on.</summary>
    public void Set(RoomDefinition definition)
    {
        RoomRegistry.Instance.Set(Number, definition);
        IsChanged = true;
    }

    /// <summary>A mod set it (<see cref="Set"/>, <see cref="Change"/>).</summary>
    public bool IsChanged { get; private set; }

    /// <summary>The game's own room back (a mod's new room: forgotten).</summary>
    public void Reset()
    {
        RoomRegistry.Instance.Reset(Number);
        IsChanged = false;
    }

    /// <summary>What kind of room it is, one type or several mixed (<c>Game.RoomTypes</c>, <see cref="ModContext.AddRoomType"/>); of rooms joined into one, the top left one's.</summary>
    public RoomTypeList Types => _types ??= new();
    private RoomTypeList _types;

    /// <summary>How the room is scored, one with <see cref="Types"/>: counted from its start until it is won; null: it is not.</summary>
    public Scoring Scoring { get; set; }

    /// <summary>The sprites the room starts with (a copy).</summary>
    public IReadOnlyList<RoomSprite> Sprites => Definition.Sprites;

    /// <summary>Its chests and what they hold (a copy).</summary>
    public IReadOnlyList<RoomChest> Chests => Definition.Chests;

    /// <summary>The world x of the room's pixel column <paramref name="x"/> (what actors' X are indoors); while Link is in a mod's room that is this one (<see cref="StandsFor"/>), there.</summary>
    public int WorldX(int x) => RoomRegistry.Instance.WorldX(ZeldaGame.RoomStore.Played(Number), x);

    /// <summary>The world y of the room's pixel row <paramref name="y"/> (what actors' Y are indoors), as <see cref="WorldX"/>.</summary>
    public int WorldY(int y) => RoomRegistry.Instance.WorldY(ZeldaGame.RoomStore.Played(Number), y);

    /// <summary>
    /// Where leaving this new room outdoors puts Link: an exit (one of the game's, or one made with
    /// <see cref="ExitRegistry.Add"/>), instead of the overworld door he came in by; null: that door.
    /// </summary>
    public Exit Exit
    {
        get => RoomRegistry.Instance.ExitOf(Number) is int e ? ExitRegistry.Instance[e] : null;
        set => RoomRegistry.Instance.SetExit(Number, value?.Number ?? -1);
    }

    /// <summary>The room's flags in the game file played (16 bits: chests, doors, keys, the boss, the quadrants seen).</summary>
    public int Flags
    {
        get => Get_save_dung_info(Number);
        set
        {
            Set_save_dung_info(Number, (ushort)value);
            ZeldaGame.DungBigRoom.FlagsGiven(Number, value & 0xffff);
        }
    }

    /// <summary>A chest of the room (0-5, in the room's order) was opened (the game file played).</summary>
    public bool IsChestOpened(int chest) => (Flags >> (4 + chest) & 1) != 0;

    /// <summary>Marks a chest of the room (0-5) opened or closed in the game file played. While Link is in the room, its picture changes when he comes back.</summary>
    public void SetChestOpened(int chest, bool opened)
    {
        int m = 1 << (4 + chest);
        Flags = opened ? Flags | m : Flags & ~m;
    }

    /// <summary>
    /// A tile of the room's lower layer (BG2) just drawn, in <see cref="EventHub.WorldEvents.RoomDrawn"/> (before the game
    /// works out where Link can walk from its tiles): 8-pixel tiles from the top left of the room's 64 x 64 tile map,
    /// the tile word as the game stores it (tile number, palette, flips).
    /// </summary>
    public void SetDrawnTile(int tileX, int tileY, int tile)
    {
        if (tileX < 0 || tileX >= 64 || tileY < 0 || tileY >= 64)
            throw new ArgumentOutOfRangeException(nameof(tileX));
        Set_dung_bg2(tileY * 64 + tileX, (ushort)tile);
    }

    /// <summary>
    /// Forgets what the game keeps of this new room (doors and chests opened, keys taken, pots lifted, enemies beaten,
    /// blocks pushed, torches lit, visited for the map): for rooms a mod builds again (a floor made anew each visit).
    /// </summary>
    public void ForgetState() => RoomRegistry.Instance.ForgetState(Number);

    /// <summary>
    /// The blocks to push and the torches that its <see cref="Definition"/> gives it are where it has them again, one that fell to another room
    /// too; the doors, chests and keys stay as they are. In a big room Link is in, the pushed blocks go back at once (<see cref="BigRoomPart.PutBlocksBack"/>);
    /// else he finds it so when he next comes in. For a room that a mod made or gave blocks or torches of its own.
    /// </summary>
    public void PutObjectsBack()
    {
        if (ZeldaGame.DungBigRoom.IsPart(Number)) ZeldaGame.DungBigRoom.PutBlocksBack(Number, true);
        ZeldaGame.RoomStore.ForgetObjects(Number);
    }

    /// <summary>The big room (several rooms seen as one) it is part of: its top left room and size in rooms, or null.</summary>
    public (RoomId TopLeftRoom, int WidthRooms, int HeightRooms)? BigRoom => RoomRegistry.Instance.BigRoomOf(Number) is { } b ? ((RoomId)b.TopLeftRoom, b.WidthRooms, b.HeightRooms) : null;

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}

// The rooms by number (the rest: Services/RoomRegistry.cs).
public sealed partial class RoomRegistry : IEnumerable<Room>
{
    private readonly Dictionary<int, Room> _all = new();

    /// <summary>A room: one of the game's by its name (<c>Game.World.Rooms[RoomId.LinksHouse]</c>), or a mod's own (<see cref="NewId"/>).</summary>
    public Room this[RoomId id] => this[(int)id];
    internal Room this[int id] => id >= 0 && (id < 0x128 || RoomRegistry.Instance.IsNewRoomId(id))
        ? _all.TryGetValue(id, out var r) ? r : _all[id] = new Room(id)
        : throw new ArgumentOutOfRangeException(nameof(id), $"no room 0x{id:X}");

    /// <summary>How many rooms the game has (0x000-0x127).</summary>
    public int GameCount => 0x128;

    /// <summary>The game's rooms.</summary>
    public IEnumerator<Room> GetEnumerator()
    {
        for (int i = 0; i < 0x128; i++)
            yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// An overworld area (its top left one when it is large: four screens): its map16 tiles, the sprites placed on it.
/// A change shows the next time the area loads. Positions are in 16 x 16 tiles from its top left (0-31, 0-63 large).
/// </summary>
public sealed partial class Area : IPlace
{
    private readonly int _id;

    internal Area(AreaId id) { Id = id; _id = (int)id; }

    /// <summary>Always <see cref="PlaceKind.Area"/>.</summary>
    public PlaceKind Kind => PlaceKind.Area;
    /// <summary>Which area it is.</summary>
    public AreaId Id { get; }
    int IPlace.Id => _id;
    /// <summary>Its name in the API ("LinksHouse"; "area 0x83" for one with none).</summary>
    public string Name => ZeldaGame.ParallelWorlds.On ? ZeldaGame.PwMapNames.OfArea(_id) ?? $"area 0x{_id:X2}"   // (a hack's areas are other ones)
        : Enum.IsDefined(Id) ? Id.ToString() : $"area 0x{_id:X2}";
    /// <summary>Always true: an area is never removed.</summary>
    public bool Exists => true;
    /// <inheritdoc/>
    public PropertyBag Properties { get; } = new();
    /// <summary>Link is outdoors in this area now (false while no game is being played).</summary>
    public bool IsHere => !WorldRegistry.Instance.IsIndoors && WorldRegistry.Instance.IsPlaying && overworld_area_index == _id;

    /// <summary>In the Dark World.</summary>
    public bool IsDarkWorld => (_id & 0x40) != 0 && _id < 0x80;

    /// <summary>What kind of land it is (a forest, a lake, a village...): the game's, or the one a mod gave it (its own
    /// lands). A large area has the biome of its first, top left, area.</summary>
    public Biome Biome { get => Biomes.Of(Id); set => Biomes.Set(Id, value); }

    /// <summary>The area's own biome in the game (<see cref="Biome"/> before a mod changed it).</summary>
    public Biome OriginalBiome => Biomes.Game(Id);

    /// <summary>The game's biome again for this area.</summary>
    public void ResetBiome() => Biomes.Reset(Id);

    /// <summary>The area's flags in the game file played (8 bits: its secrets, its overlays: an opened door, a moved rock...).</summary>
    public int Flags
    {
        get => GameFile.Instance.Byte(0x280 + _id);
        set => GameFile.Instance.SetByte(0x280 + _id, value);
    }

    /// <summary>Four screens (else one).</summary>
    public bool IsLarge => OverworldMap.IsLarge(Id);

    /// <summary>The map16 tile at (x, y), a mod's included.</summary>
    public int Tile(int x, int y) => OverworldMap.Instance.PatchedTile(_id, x, y) is int t and >= 0 ? t : OriginalTile(x, y);

    /// <summary>The game's own map16 tile at (x, y).</summary>
    public int OriginalTile(int x, int y) => OverworldMap.Instance.KnownAreaMap(Id)[y, x];

    /// <summary>Puts a map16 tile at (x, y) (16-pixel tiles from the area's top left); shown the next time the area loads.</summary>
    public void SetTile(int x, int y, int tile)
    {
        OverworldMap.Instance.SetTile(Id, x, y, tile);
        IsChanged = true;
    }

    /// <summary>Puts one of the game's named tiles at (x, y).</summary>
    public void SetTile(int x, int y, OverworldTile tile) => SetTile(x, y, (int)tile);

    /// <summary>
    /// Puts a map16 tile at (x, y), shown as another area of the game shows it (<see cref="TileRegistry.SetLook"/>): Kakariko's
    /// weathervane in front of the castle.
    /// </summary>
    public void SetTile(int x, int y, int tile, AreaId look)
    {
        SetTile(x, y, tile);
        Game.World.Tiles.SetLook(null, (_id & 7) * 512 + x * 16, (_id >> 3 & 7) * 512 + y * 16, 16, 16, look, (_id & 0x40) != 0);
    }

    /// <summary>The game's own tile back at (x, y).</summary>
    public void ResetTile(int x, int y) => OverworldMap.Instance.ResetTile(Id, x, y);

    /// <summary>One of the game's sprites placed at tile (x, y), loaded with the area's own as Link comes near.</summary>
    public void AddSprite(int x, int y, SpriteId type)
    {
        OverworldMap.Instance.AddSprite(Id, x, y, type);
        IsChanged = true;
    }

    /// <summary>Takes away a sprite a mod added at tile (x, y) (<see cref="AddSprite"/>).</summary>
    public void RemoveSprite(int x, int y)
    {
        Triforge.Modding.ModSpritePlaces.Remove(null, HeadId, x, y);
        OverworldMap.Instance.RemoveSprite(Id, x, y);
    }

    /// <summary>A mod's own sprite type put at tile (x, y) (16-pixel tiles from the area's top left): spawned each time Link comes into the area.</summary>
    public void AddSprite(int x, int y, ModSpriteType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        Triforge.Modding.ModSpritePlaces.Add(null, HeadId, x, y, type);
        IsChanged = true;
    }

    // the area's top left cell, with its world's bit
    private int HeadId => (int)Id >= 0x80 ? (int)Id : OverworldPlaces.AreaHead(GameData.Instance.Assets, (int)Id & 0x3f) | (int)Id & 0x40;

    /// <summary>The game's own sprite at tile (x, y) kept away (<see cref="ShowGameSprite"/> gives it back).</summary>
    public void HideGameSprite(int x, int y)
    {
        OverworldMap.Instance.HideGameSprite(Id, x, y);
        IsChanged = true;
    }

    /// <summary>A game sprite hidden by <see cref="HideGameSprite"/> at tile (x, y) comes back.</summary>
    public void ShowGameSprite(int x, int y) => OverworldMap.Instance.ShowGameSprite(Id, x, y);

    /// <summary>
    /// The tiles the area shows once its event happened (a door opened, a moved rock, the castle's gate...): each
    /// (x, y, map16 tile), 16-pixel tiles from its top left, instead of the game's. Null: the game's.
    /// </summary>
    public IReadOnlyList<(int X, int Y, int Tile)> EventTiles
    {
        get => Triforge.ZeldaGame.Overworld.EventOverlays?.GetValueOrDefault(_id) is { } t ? t.Select(c => (c[0], c[1], c[2])).ToList() : null;
        set
        {
            var all = Triforge.ZeldaGame.Overworld.EventOverlays ??= new();
            if (value == null) all.Remove(_id);
            else all[_id] = value.Select(c => new[] { c.X, c.Y, c.Tile }).ToArray();
            IsChanged = true;
        }
    }

    /// <summary>Something here was changed through this object.</summary>
    public bool IsChanged { get; private set; }

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}

/// <summary>The overworld's areas: <c>Game.World.Areas[AreaId.Kakariko]</c>.</summary>
public sealed class AreaRegistry : IEnumerable<Area>
{
    private readonly Dictionary<AreaId, Area> _all = new();

    internal AreaRegistry() { }

    /// <summary>An area: the Light World's, the Dark World's, the special ones (0x00-0x9F).</summary>
    public Area this[AreaId id] => (int)id is >= 0 and < 0xA0
        ? _all.TryGetValue(id, out var a) ? a : _all[id] = new Area(id)
        : throw new ArgumentOutOfRangeException(nameof(id), $"no area 0x{(int)id:X}");

    /// <summary>Walks every area by its number: the Light World's, the Dark World's, then the special ones.</summary>
    public IEnumerator<Area> GetEnumerator()
    {
        for (int i = 0; i < 0xA0; i++)
            yield return this[(AreaId)i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>An entrance: a door of the overworld and the room it leads to (the game's kEntranceData).</summary>
public sealed class Entrance
{
    private readonly int _id;

    internal Entrance(EntranceId id) { Id = id; _id = (int)id; }

    /// <summary>Which entrance it is (the game's, or a mod's numbered past them).</summary>
    public EntranceId Id { get; }
    /// <summary>Its name in the API ("Sanctuary"; "entrance 0x92" for a mod's).</summary>
    public string Name => Enum.IsDefined(Id) ? Id.ToString() : $"entrance 0x{_id:X2}";

    /// <summary>The room it leads to; set: another (from the next time Link goes in).</summary>
    public RoomId Room
    {
        get => (RoomId)Word("kEntranceData_rooms");
        set => SetWord("kEntranceData_rooms", (int)value);
    }

    /// <summary>Where Link comes in, in world pixels.</summary>
    public int PlayerX
    {
        get => Word("kEntranceData_playerX");
        set => SetWord("kEntranceData_playerX", value);
    }

    /// <summary>Where Link stands as he comes in, y (room pixels).</summary>
    public int PlayerY
    {
        get => Word("kEntranceData_playerY");
        set => SetWord("kEntranceData_playerY", value);
    }

    /// <summary>The music it starts (the game's track; <see cref="MusicTrack"/>).</summary>
    public MusicTrack Music
    {
        get => (MusicTrack)Byte("kEntranceData_musicTrack");
        set => SetByte("kEntranceData_musicTrack", (int)value);
    }

    /// <summary>The dungeon Link is in once through it (<see cref="DungeonId.None"/>: none; a mod's: its <see cref="ModDungeon.DungeonId"/>).</summary>
    public DungeonId Dungeon
    {
        get => Byte("kEntranceData_palace") is var p && p == 0xff ? DungeonId.None : (DungeonId)(p >> 1);
        set => SetByte("kEntranceData_palace", value == DungeonId.None ? 0xff : (int)value * 2);
    }

    /// <summary>The floor Link is on once through it (the dungeon map's: 0 the first floor, -1 the first basement...).</summary>
    public int Floor
    {
        get => (sbyte)Byte("kEntranceData_floor");
        set => SetByte("kEntranceData_floor", value & 0xff);
    }

    private int Byte(string asset) => GameData.Instance.Assets.Get(asset)[_id];

    private void SetByte(string asset, int value)
    {
        if (!_original.ContainsKey("b:" + asset))
            _original["b:" + asset] = Byte(asset);
        var b = GameData.Instance.Assets.Get(asset);
        b[_id] = (byte)value;
        GameData.Instance.Assets.Replace(asset, b);
    }

    private readonly Dictionary<string, int> _original = new();

    /// <summary>A mod changed it.</summary>
    public bool IsChanged => _original.Count != 0;

    /// <summary>The game's own back.</summary>
    public void Reset()
    {
        foreach (var (asset, v) in _original.ToList())
        {
            if (asset.StartsWith("b:"))
            {
                var b = GameData.Instance.Assets.Get(asset[2..]);
                b[_id] = (byte)v;
                GameData.Instance.Assets.Replace(asset[2..], b);
            }
            else Write(asset, v);
        }
        _original.Clear();
    }

    private int Word(string asset)
    {
        var b = GameData.Instance.Assets.Get(asset);
        return b[_id * 2] | b[_id * 2 + 1] << 8;
    }

    private void SetWord(string asset, int value)
    {
        if (!_original.ContainsKey(asset))
            _original[asset] = Word(asset);
        Write(asset, value);
    }

    private void Write(string asset, int value)
    {
        var b = GameData.Instance.Assets.Get(asset);
        b[_id * 2] = (byte)value;
        b[_id * 2 + 1] = (byte)(value >> 8);
        GameData.Instance.Assets.Replace(asset, b);
    }

    /// <summary>Its name and the room it leads into, for logs.</summary>
    public override string ToString() => $"{Name} -> room 0x{Room:X3}";
}

/// <summary>
/// One of the game's dungeons: its name, its prize, and what the game file holds of it (small keys, big key, map,
/// compass), to read and change.
/// </summary>
public sealed class Dungeon
{
    private static readonly string[] kNames =
    {
        "Hyrule Castle sewers", "Hyrule Castle", "Eastern Palace", "Desert Palace", "Agahnim's Tower", "Swamp Palace",
        "Palace of Darkness", "Misery Mire", "Skull Woods", "Ice Palace", "Tower of Hera", "Thieves' Town",
        "Turtle Rock", "Ganon's Tower",
    };

    private readonly int _id;

    internal Dungeon(DungeonId id) { Id = id; _id = (int)id; }

    /// <summary>Which dungeon it is.</summary>
    public DungeonId Id { get; }

    /// <summary>Its name ("Eastern Palace"); set: one of its own (null: the game's again).</summary>
    public string Name
    {
        get => OwnNames != null && _id < OwnNames.Length && OwnNames[_id] != null ? OwnNames[_id] : OriginalName;
        set
        {
            OwnNames ??= new string[16];
            if (_id < OwnNames.Length) OwnNames[_id] = string.IsNullOrWhiteSpace(value) ? null : value;
        }
    }

    /// <summary>Its name in the game.</summary>
    public string OriginalName => ZeldaGame.ParallelWorlds.On ? s_hackNames[_id] ??= ZeldaGame.PwMapNames.OfDungeon(_id) ?? $"dungeon {_id}" : kNames[_id];

    private static readonly string[] s_hackNames = new string[16];   // (a hack's: as its own menu writes them)

    // the game data's own names (the editor's database), null each: the game's
    internal static string[] OwnNames;

    /// <summary>Link is in it.</summary>
    public bool IsHere => PlayerCharacter.Instance.Dungeon == _id;

    /// <summary>
    /// What it gives once its boss is beaten (2, 3, 5-12 have one, null for the others); set: another, for every game
    /// file (<see cref="DungeonRegistry.ResetPrizes"/> puts the game's back).
    /// </summary>
    public DungeonPrize? Prize
    {
        get => _id is 2 or 3 or (>= 5 and <= 12) ? DungeonRegistry.Instance.Prize(_id) : null;
        set
        {
            if (value is { } p)
                DungeonRegistry.Instance.SetPrize(_id, p);
        }
    }

    /// <summary>
    /// Any item as its prize, in place of its pendant or crystal, for every game file; null (and set to null): <see cref="Prize"/>
    /// falls (<see cref="DungeonRegistry.ResetPrizes"/> takes it away too).
    /// </summary>
    public OwnPrize OwnPrize
    {
        get => DungeonRegistry.Instance.GetOwnPrize(_id);
        set
        {
            if (value != null && !(_id is 2 or 3 or (>= 5 and <= 12)))
                throw new InvalidOperationException("a dungeon with a prize: 2, 3, 5-12");
            DungeonRegistry.Instance.SetOwnPrize(_id, value);
        }
    }

    /// <summary>The game's own prize of it (null for a dungeon with none).</summary>
    public DungeonPrize? OriginalPrize => _id is 2 or 3 or (>= 5 and <= 12) ? DungeonRegistry.Instance.OriginalPrize(_id) : null;

    private DungeonMap _map;
    private object _mapOf;

    /// <summary>
    /// Its map: its floors, their rooms where the game's map has them, what Link has seen of them, and its boss's place. The same one
    /// each time; what it tells of the game file is read as it is asked.
    /// </summary>
    public DungeonMap Map
    {
        get
        {
            object layout = ZeldaGame.Assets.kDungMap_FloorLayout(_id).ptr;   // (another one once a mod replaced it: GameData.Assets)
            if (_map == null || _mapOf != layout)
                (_map, _mapOf) = (ReadMap(), layout);
            return _map;
        }
    }

    private DungeonMap ReadMap()
    {
        var rooms = new List<(int, int, int, int, RoomQuarters)>();
        var (low, high) = ZeldaGame.Messaging.DungeonsHaveMaps ? ZeldaGame.Messaging.DungeonFloors(_id) : (0, -1);   // (a hack's without: no floors)
        for (int floor = low; floor <= high; floor++)
        {
            var on = ZeldaGame.Messaging.DungeonFloorRooms(_id, floor);
            for (int i = 0; i < on.Length; i++)
                if (on[i] != ZeldaGame.Messaging.NoRoom)
                    rooms.Add((floor, on[i], i % 5, i / 5, (RoomQuarters)ZeldaGame.Messaging.DungeonRoomQuarters(_id, on[i])));
        }
        var boss = ZeldaGame.Messaging.BossOfDungeon(_id);
        // (on the map a room is 16 pixels for its 512, the skull's picture 8)
        return new DungeonMap(new DungeonMap.Source(() => IsHere, () => HasMap, ZeldaGame.Messaging.DungeonMapRoom,
                room => (RoomQuarters)ZeldaGame.Messaging.DungeonRoomSeen(_id, room),
                floor => new ModImage(ZeldaGame.Messaging.DungeonFloorPicture(_id, ZeldaGame.Messaging.DungeonFloorTiles(_id, floor)))),
            5, 5, rooms, boss?.Room ?? -1, boss is var (_, _, x, y) ? (x * 32 + 128, y * 32 + 128) : (0, 0));
    }

    /// <summary>Small keys of it in the game file (the HUD's count while inside).</summary>
    public int Keys
    {
        get => GameFile.Instance.Byte(0x37C + _id);
        set => GameFile.Instance.SetByte(0x37C + _id, Math.Clamp(value, 0, 99));
    }

    /// <summary>Link has its big key (the game file played).</summary>
    public bool HasBigKey { get => Bit(0x366); set => SetBit(0x366, value); }
    /// <summary>Link has its map (the game file played).</summary>
    public bool HasMap { get => Bit(0x368); set => SetBit(0x368, value); }
    /// <summary>Link has its compass (the game file played).</summary>
    public bool HasCompass { get => Bit(0x364); set => SetBit(0x364, value); }

    // a bit per dungeon in a word of the game file: the sewers the highest
    private bool Bit(int offset) => (GameFile.Instance.Word(offset) >> (15 - _id) & 1) != 0;

    private void SetBit(int offset, bool on)
    {
        int w = GameFile.Instance.Word(offset), m = 1 << (15 - _id);
        GameFile.Instance.SetWord(offset, on ? w | m : w & ~m);
    }

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}
