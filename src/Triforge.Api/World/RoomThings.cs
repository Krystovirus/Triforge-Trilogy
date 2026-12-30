using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// One of the things of the room Link is in, told apart from the others of its kind: a block, a torch, a floor plate, a door. Its
/// <see cref="Id"/> stays the same each time Link comes, whatever became of it.
/// </summary>
public abstract class RoomThing
{
    // (tile: 0-8191, of the lower level from 4096)
    private protected RoomThing(int room, int tile) => (RoomNumber, HomeX, HomeY, Layer) = (room, tile & 63, tile >> 6 & 63, tile >> 12 & 1);
    internal int RoomNumber { get; }

    /// <summary>The room it belongs to: the one that room is, when another mod plays it under a number of its own (<see cref="Api.Room.ShowsWhatIsPutIn"/>).</summary>
    public RoomId Room => (RoomId)RoomLinks.SourceOf(RoomNumber);
    /// <summary>The tile of the room it is on as the room has it (8 pixels a tile, 0-63), x.</summary>
    public int HomeX { get; }
    /// <summary>The tile it is on as the room has it, y.</summary>
    public int HomeY { get; }
    /// <summary>The level it is on in a room with two, one over the other: 0 the upper one, 1 the lower one (as <see cref="IPlaced.Floor"/>).</summary>
    public int Layer { get; }
    private protected abstract string Word { get; }
    /// <summary>
    /// Its id, for good: its kind, its room and its place there ("block 12:20,30"), on the lower level with ",1" after it ("plate 12:20,30,1").
    /// <see cref="RoomRegistry.FindThing"/> finds it again.
    /// </summary>
    public string Id => Layer == 0 ? PlaceId : $"{PlaceId},{Layer}";
    // (before 14.39 the id said no level)
    internal string PlaceId => $"{Word} {(int)Room:x}:{HomeX},{HomeY}";
    /// <summary>Where it is now, x (world pixels, its top left).</summary>
    public virtual int X => RoomRegistry.Instance.WorldX(RoomNumber, HomeX * 8);
    /// <summary>Where it is now, y.</summary>
    public virtual int Y => RoomRegistry.Instance.WorldY(RoomNumber, HomeY * 8);
    /// <summary>It is in the room Link is in now.</summary>
    public bool IsHere => RoomThings.Ready && dungeon_room_index == RoomNumber && Found;
    private protected virtual bool Found => true;

    /// <summary>The same thing of the same room.</summary>
    public override bool Equals(object other) => other is RoomThing o && o.Id == Id;
    /// <summary>By its id.</summary>
    public override int GetHashCode() => Id.GetHashCode(StringComparison.Ordinal);
    /// <summary>Its id.</summary>
    public override string ToString() => Id;
}

/// <summary>A block of the room that can be pushed (<see cref="RoomRegistry.Blocks"/>).</summary>
public sealed class RoomBlockNow : RoomThing
{
    private readonly int _slot, _source;
    internal RoomBlockNow(int room, int tile, int slot, int source) : base(room, tile) => (_slot, _source) = (slot, source);
    private protected override string Word => "block";
    // (one that came through a hole belongs to the room over this one)
    private int Slot => RoomThings.IsBlock(_slot) && Get_dung_object_pos_in_objdata(_slot) == _source ? _slot : -1;
    private protected override bool Found => Slot >= 0;
    /// <summary>It is in the room Link is in now.</summary>
    public new bool IsHere => RoomThings.Ready && Slot >= 0;

    /// <summary>Where it is now, x (world pixels): also as it slides.</summary>
    public override int X => Slot < 0 ? base.X : BlowRunner.PlaceOf(_slot).X;
    /// <summary>Where it is now, y.</summary>
    public override int Y => Slot < 0 ? base.Y : BlowRunner.PlaceOf(_slot).Y;
    /// <summary>It slides now.</summary>
    public bool IsMoving => Slot >= 0 && ObjectSlots.State(_slot) is 1 or 2 or 3;
    /// <summary>It fell into a hole.</summary>
    public bool Fell => Slot >= 0 && BlowRunner.IsInHole(_slot);
    /// <summary>It isn't where the room has it.</summary>
    public bool HasMoved => Slot >= 0 && (Fell || IsMoving || (Get_dung_object_tilemap_pos(_slot) & 0x3fff) >> 1 != (Layer * 64 + HomeY) * 64 + HomeX);
    /// <summary>It rests over that place (world pixels).</summary>
    public bool RestsOn(int x, int y) => Slot >= 0 && !IsMoving && !Fell && new Box(X, Y, 16, 16).Contains(x, y);
}

/// <summary>A torch of the room that can be lit (<see cref="RoomRegistry.Torches"/>).</summary>
public sealed class RoomTorchNow : RoomThing
{
    private readonly int _torch;
    internal RoomTorchNow(int room, int tile, int torch) : base(room, tile) => _torch = torch;
    private protected override string Word => "torch";
    /// <summary>It burns.</summary>
    public bool Burns => IsHere && GroundTools.TorchAt(_torch, out _, out _, out bool burns) && burns;
    /// <summary>It is lit, as with the lamp. False: it burns, or the game does something else at the moment: it lights one torch a frame.</summary>
    public bool Light() => IsHere && GroundTools.LightTorch(_torch);
    /// <summary>It goes out. False: it doesn't burn, or the game does something else at the moment.</summary>
    public bool PutOut() => IsHere && GroundTools.PutOutTorch(_torch);
}

/// <summary>A floor plate of the room, the game's own (<see cref="RoomRegistry.Plates"/>).</summary>
public sealed class RoomPlateNow : RoomThing
{
    internal RoomPlateNow(int room, int tile, TileBehavior kind) : base(room, tile) => Kind = kind;
    private protected override string Word => "plate";
    /// <summary>What it is to the game.</summary>
    public TileBehavior Kind { get; }
    /// <summary>What is on it now, on its own level: Link, a block (one of Somaria's too), or nothing.</summary>
    public SpotCause Under => IsHere ? SpotRunner.Heavy(new Box(X, Y, 16, 16), Layer) : SpotCause.None;
    /// <summary>Something is on it.</summary>
    public bool IsDown => Under != SpotCause.None;
}

/// <summary>A door of the room (<see cref="RoomRegistry.Doors"/>).</summary>
public sealed class RoomDoorNow : RoomThing
{
    internal RoomDoorNow(int room, int tile, int index) : base(room, tile) => Index = index;
    private protected override string Word => "door";
    /// <summary>Its place in the room's list of doors.</summary>
    public int Index { get; }
    /// <summary>The way through it, from inside the room.</summary>
    public Facing Side => (Facing)(Get_dung_door_direction(Index) & 3);
    /// <summary>What kind of door.</summary>
    public RoomDoorType Type => (RoomDoorType)(Get_door_type_and_slot(Index) & 0xfe);
    /// <summary>It takes a key, small or big.</summary>
    public bool HasLock => Type is >= RoomDoorType.SmallKey and <= RoomDoorType.SmallKeyStairs4;
    /// <summary>A shutter: it goes up and down.</summary>
    public bool IsShutter => Type is RoomDoorType.Shutter or RoomDoorType.Shutters;
    /// <summary>A door that opens and shuts, or has a lock, is open.</summary>
    public bool IsOpen => IsHere && Triforge.ZeldaGame.Dungeon.DoorIsOpen(Index);
    /// <summary>What <see cref="Open"/> or <see cref="Shut"/> asked of the shutter; null: it goes with the room's others.</summary>
    public bool? Order => IsHere ? DoorOrders.Of(Index) : null;

    private void Need()
    {
        if (!IsHere) throw new InvalidOperationException($"Link is not in the room of {Id}");
        if (!IsShutter && !HasLock) throw new InvalidOperationException($"{Id} is no shutter and has no lock ({Type})");
    }

    /// <summary>
    /// This door alone opens, as the game shows it or <paramref name="atOnce"/>: a shutter stays open whatever the room's others do, until Link comes back; a lock
    /// takes no key and stays open in the game file. One that is to move waits for the game to be ready (Link out of a doorway, no other door moving).
    /// </summary>
    public void Open(bool atOnce = false)
    {
        Need();
        if (IsShutter) DoorOrders.Set(Index, true, atOnce);
        else if (!IsOpen) DoorOrders.Unlock(Index, atOnce);
    }

    /// <summary>This shutter alone goes down, and stays down whatever the room's others do, until Link comes back. A lock doesn't shut again.</summary>
    public void Shut(bool atOnce = false)
    {
        Need();
        if (!IsShutter) throw new InvalidOperationException($"{Id} is no shutter: once open it stays open");
        DoorOrders.Set(Index, false, atOnce);
    }

    /// <summary>The shutter goes with the room's others again.</summary>
    public void Release(bool atOnce = false)
    {
        Need();
        if (IsShutter) DoorOrders.Set(Index, null, atOnce);
    }
}

/// <summary>Link has the key for a lock and pushes against it (<see cref="EventHub.WorldEvents.Unlocking"/>).</summary>
public sealed class UnlockingArgs
{
    internal UnlockingArgs(RoomDoorNow door) => Door = door;
    /// <summary>The door.</summary>
    public RoomDoorNow Door { get; }
    /// <summary>Set: it stays locked, the key is kept.</summary>
    public bool Cancel { get; set; }
}

internal static class RoomThings
{
    /// <summary>A block, a torch or a chest of the room Link is in stands on that tile (0-8191, its lower layer from 4096): its tiles show over a mod's ground.</summary>
    public static bool StandsOn(int tile)
    {
        static bool Over(int tile, int first, int w, int h) => (tile - first) is >= 0 and var d && (d & 63) < w && d >> 6 < h;
        for (int k = 0; k < BlockEnd; k++)
            if (ObjectSlots.State(k) is 0 or 1 or 4 or 5 or 0xffff && Over(tile, (Get_dung_object_tilemap_pos(k) & 0x3fff) >> 1, 2, 2) && Get_dung_object_tilemap_pos(k) != 0 && !BlowRunner.IsInHole(k))
                return true;
        for (int k = dung_index_of_torches_start >> 1; k < ObjectSlots.End; k++)
            if ((Get_dung_object_tilemap_pos(k) & 0x3fff) is var at and not 0 && Over(tile, at >> 1, 2, 2))
                return true;
        foreach (var (at, big) in Chests(dungeon_room_index))   // (the game forgets where an open one stands)
            if (Over(tile & 0xfff, at, big ? 4 : 2, big ? 3 : 2))
                return true;
        return false;
    }

    private static readonly Dictionary<int, (int At, bool Big)[]> s_chests = new();
    public static void Forget(int room) => s_chests.Remove(room);

    private static (int At, bool Big)[] Chests(int room)
    {
        if (!s_chests.TryGetValue(room, out var all))
            s_chests[room] = all = RoomRegistry.Instance.Get(room).Objects.SelectMany(l => l).Where(o => o.SpecialId is { } id && (int)id is 0x19 or 0x1a or 0x31 or 0x32)
                .Select(o => (o.Y * 64 + o.X, (int)o.SpecialId >= 0x31)).ToArray();
        return all;
    }

    public static bool Ready => player_is_indoors != 0 && main_module_index is not (<= 0x05 or 0x14 or 0x1a);
    private static int BlockEnd => Math.Min(dung_index_of_torches_start >> 1, ObjectSlots.Max);

    // (a pot has another state; 5: a block come to rest on a plate)
    public static bool IsBlock(int k) => k < BlockEnd && ObjectSlots.State(k) is <= 5 or 0xffff;

    public static RoomBlockNow BlockAt(int k)
    {
        int source = Get_dung_object_pos_in_objdata(k);
        var (room, tile) = Triforge.ZeldaGame.Dungeon.BlockHome(source);
        return new RoomBlockNow(room, (tile & 0x3fff) >> 1, k, source);
    }

    public static IEnumerable<RoomBlockNow> Blocks()
    {
        for (int k = 0; Ready && k < BlockEnd; k++)
            if (IsBlock(k) && Get_dung_object_tilemap_pos(k) != 0)
                yield return BlockAt(k);
    }

    public static IEnumerable<RoomTorchNow> Torches()
    {
        int start = dung_index_of_torches_start >> 1;
        for (int t = 0; Ready && t < ObjectSlots.End - start; t++)
            if ((Get_dung_object_tilemap_pos(start + t) & 0x3fff) is var at and not 0)
                yield return new RoomTorchNow(dungeon_room_index, at >> 1, t);
    }

    public static IEnumerable<RoomPlateNow> Plates()
    {
        for (int at = 0; Ready && at < 0x2000 - 65; at++)
        {
            int kind = ObjectSlots.FloorAt(at);
            if (kind is not (0x23 or 0x24 or 0x3a) || (at & 63) == 63 || ObjectSlots.FloorAt(at + 1) != kind || ObjectSlots.FloorAt(at + 64) != kind || ObjectSlots.FloorAt(at + 65) != kind)
                continue;
            // (its top left: none of the same kind before it, but every second one of a row of them)
            int left = 0, up = 0;
            while ((at - left & 63) != 0 && ObjectSlots.FloorAt(at - left - 1) == kind) left++;
            while (at - (up + 1) * 64 >= (at & 0x1000) && ObjectSlots.FloorAt(at - (up + 1) * 64) == kind) up++;
            if ((left & 1) == 0 && (up & 1) == 0)
                yield return new RoomPlateNow(dungeon_room_index, at, (TileBehavior)kind);
        }
    }

    public static IEnumerable<RoomDoorNow> Doors()
    {
        int n = RoomStore.AllDoors(dungeon_room_index) ? Math.Max(16, DoorSlots.NextTwin) : 16;
        for (int k = 0; Ready && k < n; k++)
            if ((Get_dung_door_tilemap_address(k) & 0x1fff) is var at and not 0)
                yield return new RoomDoorNow(dungeon_room_index, at >> 1, k);
    }

    public static void Listen() => DoorOrders.MayUnlock = door =>
    {
        var e = EventHub.Instance.World.Unlocking;
        if (!e.HasHandlers || Doors().FirstOrDefault(d => d.Index == door) is not { } d) return true;
        var args = new UnlockingArgs(d);
        e.Raise(args);
        return !args.Cancel;
    };
}

// Game.World.Rooms: the things of the room Link is in.
public sealed partial class RoomRegistry
{
    /// <summary>
    /// The blocks to push of the room Link is in (in a joined room: of the part he is in), each told apart (<see cref="RoomThing.Id"/>).
    /// <code>
    /// foreach (var block in Game.World.Rooms.Blocks)
    ///     if (block.HasMoved)
    ///         Game.Log.Write("MyMod", $"{block.Id} is at {block.X}, {block.Y} now");
    /// </code>
    /// </summary>
    public IReadOnlyList<RoomBlockNow> Blocks => RoomThings.Blocks().ToList();
    internal RoomDefinition AsMade(RoomId room) => IsNewRoomId((int)room) ? Get((int)room) : Original((int)room);
    /// <summary>The torches of the room Link is in that can be lit.</summary>
    public IReadOnlyList<RoomTorchNow> Torches => RoomThings.Torches().ToList();
    /// <summary>The game's floor plates of the room Link is in.</summary>
    public IReadOnlyList<RoomPlateNow> Plates => RoomThings.Plates().ToList();
    /// <summary>
    /// The doors of the room Link is in. One shutter or one lock opens by itself:
    /// <code>
    /// Game.World.Rooms.Doors.FirstOrDefault(d => d.IsShutter &amp;&amp; d.Side == Facing.Up)?.Open();
    /// </code>
    /// </summary>
    public IReadOnlyList<RoomDoorNow> Doors => RoomThings.Doors().ToList();
    /// <summary>
    /// The block, torch, plate or door with this <see cref="RoomThing.Id"/>, if it is in the room Link is in; null: it isn't. An id that says no level means the thing on
    /// the upper one, or, with none there, the one below: ids kept from before 14.39 are still found.
    /// </summary>
    public RoomThing FindThing(string id)
    {
        var all = RoomThings.Blocks().Concat<RoomThing>(RoomThings.Torches()).Concat(RoomThings.Plates()).Concat(RoomThings.Doors()).ToList();
        return all.Find(t => t.Id == id) ?? all.Find(t => t.PlaceId == id);
    }
}
