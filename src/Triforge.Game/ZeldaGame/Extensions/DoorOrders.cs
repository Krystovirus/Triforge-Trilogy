using System;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: a mod's word on one shutter of a room: it stands open or shut whatever the room's others do (the game has one flag for all of
/// them, dung_flag_trapdoors_down). Kept until the room is loaded again. No orders: the game's own way.
/// </summary>
public static class DoorOrders
{
    private static readonly Dictionary<(int Room, int Door), bool> s_open = new();
    private static readonly List<(int Room, int Door)> s_locks = new();
    private static readonly List<int> s_show = new();   // changed at once: their tiles are to be shown
    private static void Show(int door) { if (!s_show.Contains(door)) s_show.Add(door); }
    private static bool s_moves;   // one of them is to go up or down as the game shows it

    /// <summary>May Link's key open this lock now (its door in the room)? Null: always.</summary>
    public static Func<int, bool> MayUnlock;

    /// <summary>The shutter goes, or is, down.</summary>
    internal static bool IsDown(int door) => s_open.Count != 0 && s_open.TryGetValue((dungeon_room_index, door), out bool open) ? !open : dung_flag_trapdoors_down != 0;

    /// <summary>What was asked of a shutter of the room; null: nothing, it goes with the others.</summary>
    public static bool? Of(int door) => s_open.TryGetValue((dungeon_room_index, door), out bool open) ? open : null;

    /// <summary>A shutter of the room Link is in opens or shuts by itself (null: with the others again).</summary>
    public static void Set(int door, bool? open, bool atOnce)
    {
        var key = ((int)dungeon_room_index, door);
        if (open is { } o) s_open[key] = o;
        else s_open.Remove(key);
        if (!atOnce) { s_moves = true; return; }
        Dungeon.PutShutter(door, IsDown(door));
        Show(door);
    }

    /// <summary>A lock of the room Link is in opens, no key taken.</summary>
    public static void Unlock(int door, bool atOnce)
    {
        if (atOnce) { Dungeon.BigRoom_OpenLock(door, false); Show(door); }
        else if (!s_locks.Contains((dungeon_room_index, door))) s_locks.Add((dungeon_room_index, door));
    }

    /// <summary>The room is drawn anew: what was asked of its doors is over.</summary>
    internal static void Forget(int room)
    {
        foreach (var key in s_open.Keys.Where(k => k.Room == room).ToArray()) s_open.Remove(key);
        s_locks.RemoveAll(l => l.Room == room);
        s_moves = false;
        s_show.Clear();
    }

    /// <summary>After a frame: what waits moves, one thing at a time, once the room does nothing else.</summary>
    public static void AfterFrame()
    {
        if (s_show.Count != 0 && nmi_copy_packets_flag == 0 && main_module_index == 7 && submodule_index == 0)
        {
            int to = 0;
            foreach (int door in s_show) to = Misc.Dungeon_PrepOverlayDma_nextPrep(to, Get_dung_door_tilemap_address(door));
            s_show.Clear();
            nmi_copy_packets_flag = 1;
            return;
        }
        if (!s_moves && s_locks.Count == 0 || main_module_index != 7 || submodule_index != 0 || is_standing_in_doorway != 0 || nmi_copy_packets_flag != 0)
            return;
        if (s_locks.Count != 0)
        {
            var (room, door) = s_locks[0];
            s_locks.RemoveAt(0);
            if (room == dungeon_room_index) Dungeon.BigRoom_OpenLock(door, true);
            return;
        }
        s_moves = false;
        Dungeon.MoveShutters();
    }

    public static void Clear() { s_open.Clear(); s_locks.Clear(); s_show.Clear(); s_moves = false; }

    /// <summary>For a saved moment.</summary>
    public static List<int[]> Save() => s_open.Count == 0 ? null : s_open.Select(o => new[] { o.Key.Room, o.Key.Door, o.Value ? 1 : 0 }).ToList();
    public static void Restore(List<int[]> from)
    {
        Clear();
        foreach (var o in from ?? new()) if (o.Length == 3) s_open[(o[0], o[1])] = o[2] != 0;
    }
}

public static partial class Dungeon
{
    /// <summary>Port: the shutters that aren't where they should be move, as the game moves them. Nothing when all of them are.</summary>
    internal static void MoveShutters()
    {
        for (int k = 0; k < ShutterEnd; k++)
            if (IsShutter(k) && DoorInclOpen(DoorBit(k, k)) == DoorOrders.IsDown(k))
            {
                dung_cur_door_pos = 0;
                door_animation_step_indicator = 0;
                submodule_index = 5;
                return;
            }
    }

    private static int ShutterEnd => RoomStore.AllDoors(dungeon_room_index) ? System.Math.Max(12, DoorSlots.NextTwin) : 12;
    private static bool IsShutter(int k) => (byte)(Get_door_type_and_slot(k) & 0xfe) is kDoorType_Shutter or kDoorType_ShuttersTwoWay;

    /// <summary>Port: one shutter up or down at once, no sound.</summary>
    internal static void PutShutter(int k, bool down)
    {
        if (!IsShutter(k) || DoorInclOpen(DoorBit(k, k)) != down)
            return;
        door_open_closed_counter = (byte)(down ? 0 : 4);
        if (down) ClearDoorIncl(DoorBit(k, k));
        else SetDoorIncl(DoorBit(k, k));
        DrawShutterDoorSteps(k);
        Dungeon_LoadToggleDoorAttr_OtherEntry(k);
    }

    /// <summary>Port: where a block, by what the room keeps of it (dung_object_pos_in_objdata), or where a torch comes from: its room and its tile there.</summary>
    public static (int Room, int Tile) BlockHome(int slot)
    {
        if ((slot & RoomStore.ExtSlot) != 0)
            return RoomStore.BlockHome((slot & 0x7fff) >> 2);
        var src = Assets.g_asset_ptrs[Assets.kMovableBlockDataInit_idx];
        int at = Assets.g_asset_offsets[Assets.kMovableBlockDataInit_idx] + (slot & ~3);
        return at + 3 < src.Length ? (src[at] | src[at + 1] << 8, src[at + 2] | src[at + 3] << 8) : (0, 0);
    }
}

public static partial class Dungeon
{
    /// <summary>Port: a door of the room that opens and shuts, or has a lock, is open.</summary>
    public static bool DoorIsOpen(int k) => DoorInclOpen(DoorBit(k, IsShutter(k) ? k : k & 7));
}
