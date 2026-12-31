using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.View3D;

/// <summary>
/// One of the objects a room is made of. Family 1-3 and Id: as docs/MODDING-ROOM-OBJECTS.md numbers them; family 0: the room's
/// own floor (Id 1 the main layer's, 2 the second's); family 4: a door (Id its type).
/// </summary>
internal readonly record struct Piece(int Family, int Id)
{
    public What What => Atlas.OfPiece(Family, Id);
}

/// <summary>
/// The 3D view: which object of a room drew each of its tiles. The room is laid once more from the game's (or a mod's) data,
/// piece by piece on empty tilemaps, apart from the game: its memory is as it was afterwards.
/// </summary>
internal sealed class Pieces
{
    public const int Size = 64 * 64, None = -1;
    public readonly List<Piece> All = new();
    /// <summary>For each tile of the main layer, then of the second: the last piece that drew it, and the one before that (None).</summary>
    public readonly int[] Of = new int[Size * 2], Under = new int[Size * 2];
    /// <summary>The tilemap's words they drew there (0xffff: none).</summary>
    public readonly ushort[] Word = new ushort[Size * 2], WordUnder = new ushort[Size * 2];
    /// <summary>The words there would be if nothing stood in the room (<see cref="Atlas.Stands"/>): the floor under a table, the plate under a pot (0xffff: nobody knows).</summary>
    public readonly ushort[] Bare = new ushort[Size * 2];

    private const ushort Empty = 0xffff;
    private readonly byte[] _ram = new byte[g_ram.Length];
    private readonly ushort[] _map = new ushort[Size * 2];

    public void Read(int room)
    {
        All.Clear();
        Array.Fill(Of, None);
        Array.Fill(Under, None);
        Array.Fill(Word, Empty);
        Array.Fill(WordUnder, Empty);
        Array.Fill(Bare, Empty);
        Buffer.BlockCopy(g_ram, 0, _ram, 0, _ram.Length);
        byte[] slots = DoorSlots.Snapshot();   // (the doors and objects a mod's room has past the game's sixteen)
        try
        {
            Lay(room);
            Lifted();
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentException)
        {
            // data nobody can lay: the tiles are told by what they do (Atlas.Name)
        }
        finally
        {
            Buffer.BlockCopy(_ram, 0, g_ram, 0, _ram.Length);
            DoorSlots.Restore(slots);
        }
    }

    // As Dungeon.Dungeon_LoadRoom goes: the floors, the layout's pieces, the three lists (the second one's on the second layer).
    private void Lay(int room)
    {
        int data = RoomStore.RoomData(room);
        byte[] rooms = Assets.g_asset_ptrs[Assets.kDungeonRoom_idx];
        int first = Assets.g_asset_offsets[Assets.kDungeonRoom_idx] + data;
        Array.Copy(Dungeon.kDungeon_DrawObjectOffsets_BG1, 0, g_ram, 0xBF, 33);
        dung_load_ptr_offs = dung_misc_objs_index = 0;
        dung_cur_door_idx = dung_num_chests_x2 = dung_num_bigkey_locks_x2 = 0;
        dung_exit_door_count = 0;
        Draw(0, 1, () => Dungeon.RoomDraw_DrawFloors(data));
        ushort lists = (ushort)(dung_load_ptr_offs + 1);
        int layout = Assets.GetAssetU16(Assets.kDungeonRoomDefaultOffs_idx, rooms[first + dung_load_ptr_offs] >> 2);
        dung_load_ptr_offs = 0;
        List(Assets.g_asset_ptrs[Assets.kDungeonRoomDefault_idx], Assets.g_asset_offsets[Assets.kDungeonRoomDefault_idx] + layout, d => Dungeon.RoomData_DrawObject_Default(d, layout));
        dung_load_ptr_offs = lists;
        for (int list = 0; list < 3; list++)
        {
            if (list != 0) dung_load_ptr_offs += 2;
            Array.Copy(list == 1 ? Dungeon.kDungeon_DrawObjectOffsets_BG2 : Dungeon.kDungeon_DrawObjectOffsets_BG1, 0, g_ram, 0xBF, 33);
            List(rooms, first, d => Dungeon.RoomData_DrawObject(d, data));
        }
    }

    // What shows once a pot, a block, a stone is lifted or pushed away: the room keeps it with each of them.
    private void Lifted()
    {
        for (int i = 0; i < dung_misc_objs_index >> 1; i++)
        {
            int at = (Get_dung_object_tilemap_pos(i) & 0x3fff) >> 1;
            void Say(int t, ushort word) { if (t < Bare.Length && word != Empty) Bare[t] = word; }
            Say(at, Get_replacement_tilemap_UL(i));
            Say(at + 1, Get_replacement_tilemap_UR(i));
            Say(at + 64, Get_replacement_tilemap_LL(i));
            Say(at + 65, Get_replacement_tilemap_LR(i));
        }
    }

    private void List(byte[] from, int first, Action<ushort> draw)
    {
        ushort Next() => BitConverter.ToUInt16(from, first + dung_load_ptr_offs);
        for (; ; )
        {
            dung_draw_width_indicator = dung_draw_height_indicator = 0;
            ushort d = Next();
            if (d == 0xffff) return;
            if (d == 0xfff0) break;
            byte last = from[first + dung_load_ptr_offs + 2];
            var (family, id) = (d & 0xfc) == 0xfc ? (2, last & 0x3f) : last < 0xf8 ? (1, last) : (3, (last & 7) << 4 | (d >> 8 & 3) << 2 | d & 3);
            Draw(family, id, () => draw(d));
        }
        for (; ; )
        {
            dung_load_ptr_offs += 2;
            ushort d = Next();
            if (d == 0xffff) return;
            Draw(4, d >> 8, () => Dungeon.RoomData_DrawObject_Door(d));
        }
    }

    // A piece drawn where nothing is: what is there afterwards is its own.
    private void Draw(int family, int id, Action draw)
    {
        Array.Fill(g_ram, (byte)0xff, dung_bg2_offset, Size * 4);
        draw();
        Buffer.BlockCopy(g_ram, dung_bg2_offset, _map, 0, Size * 4);
        int n = All.Count;
        bool any = false, stands = Atlas.Stands(Atlas.OfPiece(family, id));
        for (int t = 0; t < _map.Length; t++)
        {
            if (_map[t] == Empty) continue;
            (Under[t], WordUnder[t], Of[t], Word[t]) = (Of[t], Word[t], n, _map[t]);
            if (!stands) Bare[t] = _map[t];
            if (family == 0 && t >= Size) Of[t] = n + 1;
            any = true;
        }
        if (family == 0)   // (both layers' floors at once)
        {
            All.Add(new(0, 1));
            All.Add(new(0, 2));
        }
        else if (any)
            All.Add(new(family, id));
    }

    /// <summary>The piece that shows on a tile whose word is that now (None: something that came later, a block pushed there).</summary>
    public int At(int tile, int word)
    {
        if (word < 0 || word == Word[tile]) return Of[tile];
        if (word == WordUnder[tile]) return Under[tile];   // (a pot lifted: the floor)
        return Of[tile] is >= 0 and var p && All[p].Family != 0 ? p : None;   // (a chest opened, a torch lit: itself)
    }
}
