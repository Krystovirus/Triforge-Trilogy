using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>What a mod reads and changes in the parts of its big room, and the rules it may give them (<see cref="Rules"/>).</summary>
public static partial class DungBigRoom
{
    /// <summary>The rules of a big room, by its first room: what the game does as it loads a room anew, done as Link goes to another part.</summary>
    [Flags]
    public enum Rules { None = 0, BlocksReturn = 1, FloorsReturn = 2, EnemiesReturn = 4, EnemiesWait = 8, OwnEnemies = 16, LocksOpenBothSides = 32, OwnPictures = 64, OwnColors = 128 }

    // The rules given, by big room (not state: the mods' definitions).
    private static readonly Dictionary<int, Rules> s_rules = new();

    public static void SetRules(int head, Rules rules) => s_rules[head] = rules;
    public static Rules RulesOf(int head) => s_rules.GetValueOrDefault(head);

    private static bool Has(Rules rule) => s_active && s_rules.Count != 0 && (RulesOf(s_head) & rule) != 0;

    // The blocks pushed to where they are: the part and the place in its list of movable things, the part and the tile it was put
    // at, then the four tiles that were there and what they did.
    private static readonly List<int[]> s_pushed = new();
    // The tiles of floors that fell away: the part, the tile, what it was and what it did.
    private static readonly List<int[]> s_fallen = new();
    // Parts a mod put to sleep.
    private static readonly HashSet<int> s_sleeping = new();
    // What mods asked for, done at the start of the next frame of play: the part, what (Order), its argument.
    private static readonly List<int[]> s_orders = new();
    // The part Link was in at the last frame.
    private static int s_linkWas = -1;

    private enum Order { OpenShutters, ShutShutters, OpenShuttersNow, ShutShuttersNow, OpenLock, OpenLockNow, ResetSprites, ReviveSprites }

    private const int kTiles = 0x2000, kKinds = 0x12000, kObjects = 0x500, kBlockPushed = 0x641;
    private const int kTag1 = 0xAE, kTrapdoors = 0x468, kGameBlocks = 0xf940;
    private const byte kBlockKind = 0x70, kBlockAtRest = 0x27;
    private const ushort kUpperBlock = 0x4000, kPlace = 0x3fff;
    private static readonly int[] kSquare = { 0, 64, 1, 65 };
    private static readonly ushort[] kBlockTiles = { 0x922, 0x932, 0x923, 0x933 };

    // ---- A part's memory ----

    /// <summary>The room is a part of the big room Link is in.</summary>
    public static bool IsPart(int room) => s_active && s_defs.TryGetValue(room, out var d) && d.head == s_head;

    /// <summary>The part Link is in, -1 outside a big room.</summary>
    public static int PartOfLink => s_active ? LinkPart() : -1;
    public static int PartOfPlace(int wx, int wy) => s_active && PartAt(wx, wy) is >= 0 and int i ? IndexRoom(i) : -1;
    public static (int x, int y) PlaceOfPart(int room) => (PartX(room), PartY(room));
    public static bool WasVisited(int room) => PartIndex(room) is var i && i < s_visited.Length && s_visited[i];

    /// <summary>The address is one that each part has its own value of.</summary>
    public static bool IsKept(int adr) => In(kPartRam, adr);

    // Where a part's value of an address is now: WRAM for the current part's, unless another's is lent there (BeginSprite).
    private static byte[] Where(int room, int adr)
    {
        int i = PartIndex(room);
        bool own = s_ownPart >= 0 && In(kSpriteOwn, adr), place = s_placePart >= 0 && In(Places(s_placeKind), adr);
        if (own || place)
            return (own ? s_ownPart : s_placePart) == i ? g_ram : s_ram[i];
        return room == s_cur ? g_ram : s_ram[i];
    }

    /// <summary>A byte of a part's live state is changed (an address of <see cref="IsKept"/>).</summary>
    public static void SetPartRam(int room, int adr, byte value)
    {
        Where(room, adr)[adr] = value;
        if (room == s_cur && (adr >= kTiles && adr < kTiles + 0x4000 || adr == 0x4BC))
            s_uploadPending = true;
    }

    private static int WordIn(int room, int adr) => PartRam(room, adr) | PartRam(room, adr + 1) << 8;

    private static void SetWordIn(int room, int adr, int value)
    {
        SetPartRam(room, adr, (byte)value);
        SetPartRam(room, adr + 1, (byte)(value >> 8));
    }

    // A word of one of a part's objects: the game's 16 in its WRAM, those past them in its ObjectSlots (kept with DoorSlots').
    private static int ObjectWord(int part, int slot, ObjectSlots.Word word)
    {
        if (slot < 16)
            return WordIn(part, kObjects + (int)word * 0x20 + slot * 2);
        int value = 0;
        WithSlots(part, () => value = ObjectSlots.Get(word, slot));
        return value;
    }

    private static void SetObjectWord(int part, int slot, ObjectSlots.Word word, int value)
    {
        if (slot < 16)
            SetWordIn(part, kObjects + (int)word * 0x20 + slot * 2, value);
        else
            WithSlots(part, () => ObjectSlots.Set(word, slot, (ushort)value));
    }

    private static void WithSlots(int part, Action what)
    {
        if (part == s_cur)
        {
            what();
            return;
        }
        var here = DoorSlots.Snapshot();
        DoorSlots.Restore(s_doorSlots[PartIndex(part)]);
        what();
        s_doorSlots[PartIndex(part)] = DoorSlots.Snapshot();
        DoorSlots.Restore(here);
    }

    /// <summary>A tile of a part (0-0xFFF its lower tilemap, 0x1000-0x1FFF the other), and what it does.</summary>
    public static (ushort word, byte kind) GetTile(int room, int at) => ((ushort)WordIn(room, kTiles + at * 2), (byte)PartRam(room, kKinds + at));
    public static void SetTile(int room, int at, ushort word, byte kind)
    {
        SetWordIn(room, kTiles + at * 2, word);
        SetPartRam(room, kKinds + at, kind);
    }

    /// <summary>Where a part's hole (0) and stairs (1-4) lead, the whole room number.</summary>
    public static int GetWay(int room, int way)
    {
        int low = PartRam(room, 0xC000 + way), high = room == s_cur ? RoomStore.CurTravelHi[way] : s_travelHi[PartIndex(room)][way];
        return high >= 0 ? high << 8 | low : room & 0xff00 | low;
    }

    public static void SetWay(int room, int way, int to)
    {
        SetPartRam(room, 0xC000 + way, (byte)to);
        (room == s_cur ? RoomStore.CurTravelHi : s_travelHi[PartIndex(room)])[way] = to >> 8;
    }

    // ---- Blocks pushed, floors fallen ----

    // A block of the current part comes to rest at a tile of part room.
    internal static void BlockRests(int slot, int room, int at)
    {
        if (!s_active)
            return;
        var was = new int[4 + 8];
        (was[0], was[1], was[2], was[3]) = (s_cur, slot, room, at);
        for (int n = 0; n < 4; n++)
        {
            var (word, kind) = GetTile(room, at + kSquare[n] & 0x1fff);
            (was[4 + n], was[8 + n]) = (word, kind);
        }
        s_pushed.RemoveAll(b => b[0] == s_cur && b[1] == slot);
        s_pushed.Add(was);
    }

    /// <summary>What a block that was pushed there lies on, at a place of the part Link is in (null: no such block).</summary>
    internal static byte? CoveredAt(int place)
    {
        if (s_active)
            foreach (var b in s_pushed)
                for (int n = 0; n < 4 && b[0] == s_cur && b[2] == dungeon_room_index; n++)
                    if ((b[3] + kSquare[n] & 0x1fff) == place)
                        return (byte)b[8 + n];
        return null;
    }

    /// <summary>The floor falls away at a world place (its 2 x 2 tiles): what it was is kept.</summary>
    internal static void FloorFalls(int wx, int wy)
    {
        if (!s_active)
            return;
        for (int n = 0; n < 4; n++)
        {
            int x = wx + (n >> 1) * 8, y = wy + (n & 1) * 8, part = PartOfPlace(x, y);
            int at = ((y & 0x1f8) << 3) + ((x & 0x1f8) >> 3);
            if (part < 0 || s_fallen.Exists(f => f[0] == part && f[1] == at))
                continue;
            var (word, kind) = GetTile(part, at);
            s_fallen.Add(new[] { part, at, word, kind });
        }
    }

    /// <summary>The blocks of a part pushed and at rest: where they came from (null: no longer known) and where they are (part, tile).</summary>
    public static IEnumerable<(int slot, int? home, int room, int at)> Pushed(int part)
    {
        foreach (var b in s_pushed.ToArray())
            if (b[0] == part)
                yield return (b[1], HomeOfBlock(part, b[1]), b[2], b[3]);
    }

    public static bool HasFallen(int part) => s_fallen.Exists(f => f[0] == part);

    // The place in its room a block had as the room was loaded, null when it is another room's by now (it fell).
    private static int? HomeOfBlock(int part, int slot)
    {
        int source = ObjectWord(part, slot, ObjectSlots.Word.Source), entry = (source & 0x7fff) >> 2;
        int room, at;
        if ((source & RoomStore.ExtSlot) != 0)
        {
            if (entry >= RoomStore.Blocks.Count)
                return null;
            (room, at) = RoomStore.Blocks[entry];
        }
        else
            (room, at) = (BitConverter.ToUInt16(g_ram, kGameBlocks + entry * 4), BitConverter.ToUInt16(g_ram, kGameBlocks + entry * 4 + 2));
        return room == part && at != 0 ? at : null;
    }

    /// <summary>
    /// The blocks pushed in a part go back to where they were as Link came, to be pushed again. Unless
    /// <paramref name="all"/>, they stay in a room whose tag asked for a block to be moved: it did its work. False: none moved.
    /// </summary>
    public static bool PutBlocksBack(int part, bool all)
    {
        static bool Asks(int tag) => tag is >= 11 and <= 19 or 60;   // the tags that open a door or show a chest for a block moved
        bool solved = !all && (Asks(PartRam(part, kTag1)) || Asks(PartRam(part, kTag1 + 1))) && PartRam(part, kBlockPushed) != 0;
        bool any = false, left = false;
        foreach (var b in s_pushed.ToArray())
        {
            if (b[0] != part)
                continue;
            int slot = b[1];
            if (HomeOfBlock(part, slot) is not { } home || solved && (home & kUpperBlock) == 0)
            {
                left = true;
                continue;
            }
            for (int n = 0; n < 4; n++)
            {
                int at = b[3] + kSquare[n] & 0x1fff;
                if (GetTile(b[2], at).kind == kBlockAtRest)
                    SetTile(b[2], at, (ushort)b[4 + n], (byte)b[8 + n]);
            }
            for (int n = 0; n < 4; n++)
                SetTile(part, ((home & kPlace) >> 1) + kSquare[n] & 0x1fff, kBlockTiles[n], (byte)(kBlockKind + (slot & 15)));
            SetObjectWord(part, slot, ObjectSlots.Word.State, 0);
            SetObjectWord(part, slot, ObjectSlots.Word.Place, home);
            s_pushed.Remove(b);
            any = true;
        }
        if (any && !left)
            SetPartRam(part, kBlockPushed, 0);
        return any;
    }

    /// <summary>The floor of a part that fell away is whole again. False: none had.</summary>
    public static bool MendFloors(int part)
    {
        foreach (var f in s_fallen)
            if (f[0] == part)
                SetTile(part, f[1], (ushort)f[2], (byte)f[3]);
        return s_fallen.RemoveAll(f => f[0] == part) != 0;
    }

    // ---- Sprites ----

    /// <summary>The part a sprite belongs to, -1: none.</summary>
    public static int PartOfSprite(int k) => sprite_state[k] != 0 ? HomeOf(k) : -1;

    public static void SetPartOfSprite(int k, int room)
    {
        if (!s_active)
            return;
        s_slotRoom.Remove(k);
        s_born.Remove(k);
        if (room >= 0)
            s_born[k] = room;
    }

    /// <summary>The part whose pictures sprite <paramref name="k"/> draws with, by the rules, -1: what is loaded; <paramref name="colors"/>: its colors too.</summary>
    internal static int LooksAsIn(int k, out bool colors)
    {
        colors = Has(Rules.OwnColors);
        return colors || Has(Rules.OwnPictures) ? HomeOf(k) : -1;
    }

    public static bool IsSleeping(int room) => s_sleeping.Contains(room);
    public static void Sleep(int room, bool asleep)
    {
        if (asleep)
            s_sleeping.Add(room);
        else
            s_sleeping.Remove(room);
    }

    // The part's sprites wait: a mod put it to sleep, or by the rules till Link is in it.
    private static bool PartSleeps(int room) => s_sleeping.Contains(room) && !(Partners.On && AnyIn(room)) || Has(Rules.EnemiesWait) && !AnyIn(room);

    /// <summary>No enemy of this part is left (what counts for the game's tags), nor one that its spawners still bring.</summary>
    public static bool IsCleared(int part, bool onScreen = false)
    {
        for (int k = ExtSpriteSlots.Last; k >= 0; k--)
            if (sprite_state[k] != 0 && (sprite_flags4[k] & 0x40) == 0 && (k < ExtSpriteSlots.First || HomeOf(k) >= 0) && RoomOf(k) == part && (!onScreen || OnScreen(k)))
                return false;
        for (int o = 0; o < s_overlordRoom.Length; o++)
            if (overlord_type[o] is 0x14 or 0x18 && (s_overlordRoom[o] < 0 || s_overlordRoom[o] == part))
                return false;
        return WaitingClear(part);
    }

    /// <summary>Sprite_CheckIfRoomIsClear / ScreenIsClear by the rule that a part's own enemies count for its tags, no other's.</summary>
    internal static bool OwnEnemiesOnly => Has(Rules.OwnEnemies);
    // (the part of the sprite that asks, else the one whose tags run)
    internal static int PartAsking => s_home >= 0 ? s_home : s_cur;

    /// <summary>Sprite <paramref name="k"/> is among those the current tag's check looks at (Sprite_CheckIfRoomIsClear / ScreenIsClear).</summary>
    internal static bool HoldsTag(int k, bool onScreen) =>
        (k < ExtSpriteSlots.First || s_active && !ExtSpriteSlots.IsMods(k) && HomeOf(k) >= 0)
        && (!OwnEnemiesOnly || RoomOf(k) == PartAsking) && (!onScreen || OnScreen(k));

    private static void ResetSprites(int part, bool revive)
    {
        for (int k = ExtSpriteSlots.Last; k >= 0; k--)
            if (sprite_state[k] is not (0 or 10) && HomeOf(k) == part)   // (10: Link carries it)
            {
                sprite_state[k] = 0;
                s_slotRoom.Remove(k);
                s_born.Remove(k);
            }
        for (int o = 0; o < s_overlordRoom.Length; o++)
            if (s_overlordRoom[o] == part)
                (overlord_type[o], s_overlordRoom[o]) = (0, -1);
        s_waiting.RemoveAll(w => w[0] == part);
        if (revive)
            sprite_where_in_room[part] = 0;
        if (AllocExtSlot != null)
            Sprite.BigRoom_LoadPartSprites(part, PartX(part), PartY(part), AllocExtSlot, s_slotRoom, s_overlordRoom);
        OverlordsRan();
    }

    // ---- What takes the game's own code ----

    public static void OrderShutters(int part, bool down, bool atOnce) => Ask(part, down ? atOnce ? Order.ShutShuttersNow : Order.ShutShutters : atOnce ? Order.OpenShuttersNow : Order.OpenShutters);
    public static void OrderLock(int part, int door, bool atOnce) => Ask(part, atOnce ? Order.OpenLockNow : Order.OpenLock, door);
    public static void OrderSprites(int part, bool revive) => Ask(part, revive ? Order.ReviveSprites : Order.ResetSprites);

    private static void Ask(int part, Order what, int arg = 0)
    {
        if (!s_orders.Exists(o => o[0] == part && o[1] == (int)what && o[2] == arg))
            s_orders.Add(new[] { part, (int)what, arg });
    }

    // Start of a frame of play, the part Link is in or faces the current one: what the rules ask for as he goes from one part to
    // another, then what mods asked for. One at a time where the game shows it (doors moving).
    private static void FollowRules()
    {
        int link = LinkPart();
        if (link != s_linkWas && s_linkWas >= 0)
        {
            if (Has(Rules.EnemiesReturn) && !AnyIn(s_linkWas))
                Ask(s_linkWas, Order.ResetSprites);
        }
        s_linkWas = link;
        if (s_pushed.Count != 0 && Has(Rules.BlocksReturn) && !Locked())
            foreach (int part in PartsOf(s_head, s_w, s_h))
                if (!AnyIn(part))
                    PutBlocksBack(part, false);
        if (s_fallen.Count != 0 && Has(Rules.FloorsReturn))
            foreach (int part in PartsOf(s_head, s_w, s_h))
                if (!AnyIn(part))
                    MendFloors(part);
        for (int n = 0; n < s_orders.Count && submodule_index == 0 && !Locked();)
        {
            var o = s_orders[n];
            s_orders.RemoveAt(n);
            Do(o[0], (Order)o[1], o[2]);
        }
    }

    private static void Do(int part, Order what, int arg)
    {
        if (what is Order.ResetSprites or Order.ReviveSprites)
        {
            ResetSprites(part, what == Order.ReviveSprites);
            return;
        }
        int home = s_cur;
        bool shown = what is Order.OpenShutters or Order.ShutShutters or Order.OpenLock;
        if (part != home)
            Swap(part, false);
        if (what is Order.OpenLock or Order.OpenLockNow)
            Dungeon.BigRoom_OpenLock(arg, shown);
        else
            Dungeon.BigRoom_MoveShutters(what is Order.ShutShutters or Order.ShutShuttersNow, shown);
        if (submodule_index != 0)
        {
            // It moves in this part, the current one till then (as RunOtherParts).
            UploadTilemaps();
            s_uploadPending = true;
            return;
        }
        if (part != home)
            Swap(home, false);
        else
            s_uploadPending = true;
    }

    /// <summary>A lock of the current part has just been opened: by the rules the one that faces it, past the seam, is open too.</summary>
    internal static void LockOpened(int door)
    {
        if (!Has(Rules.LocksOpenBothSides))
            return;
        if (OtherSide(s_cur, door) is { } other)
            Ask(other.room, Order.OpenLockNow, other.door);
    }

    /// <summary>The door of the next part that faces a door on this one's inner side, null with none.</summary>
    public static (int room, int door)? OtherSide(int part, int door)
    {
        var (dir, x, y) = DoorPlace(part, door);
        if (dir < 0)
            return null;
        int next = PartOfPlace(PartX(part) + 256 + (dir == 2 ? -512 : dir == 3 ? 512 : 0), PartY(part) + 256 + (dir == 0 ? -512 : dir == 1 ? 512 : 0));
        if (next < 0 || (dir switch { 0 => y >= 32, 1 => y < 32, 2 => x >= 32, _ => x < 32 }))   // (one through a wall inside the part)
            return null;
        for (int d = 0; d < 16; d++)
            if (DoorPlace(next, d) is var (side, ox, oy) && side == (dir ^ 1) && (dir < 2 ? ox == x && oy < 32 != y < 32 : oy == y && ox < 32 != x < 32))
                return (next, d);
        return null;
    }

    /// <summary>A door of a part, by its place in the room's list (0-15): its side (0 up, 1 down, 2 left, 3 right; -1: none) and tile.</summary>
    public static (int dir, int x, int y) DoorPlace(int part, int door)
    {
        int at = WordIn(part, 0x19A0 + door * 2) & 0x1fff;
        return at == 0 ? (-1, 0, 0) : (WordIn(part, 0x19C0 + door * 2) & 3, at / 2 % 64, at / 128);
    }

    public static int DoorType(int part, int door) => PartRam(part, 0x1980 + door * 2) & 0xfe;

    /// <summary>A door that opens and shuts, or has a lock, is open (the game's 16 of a room).</summary>
    public static bool IsDoorOpen(int part, int door) => (WordIn(part, 0x68C) & 0x8000 >> door) != 0;

    public static bool ShuttersDown(int part) => WordIn(part, kTrapdoors) != 0;

    // ---- States ----

    private static void ClearMods()
    {
        s_pushed.Clear();
        s_fallen.Clear();
        s_sleeping.Clear();
        s_orders.Clear();
        s_linkWas = -1;
    }

    private static IEnumerable<List<int[]>> Lists => new[] { s_pushed, s_fallen, s_orders };

    private static void SaveMods(System.IO.BinaryWriter to)
    {
        foreach (var list in Lists)
        {
            to.Write(list.Count);
            foreach (var row in list)
            {
                to.Write(row.Length);
                foreach (int v in row) to.Write(v);
            }
        }
        to.Write(s_sleeping.Count);
        foreach (int r in s_sleeping) to.Write(r);
        to.Write(s_linkWas);
    }

    private static void LoadMods(System.IO.BinaryReader from)
    {
        foreach (var list in Lists)
            for (int c = from.ReadInt32(); c > 0; c--)
            {
                var row = new int[from.ReadInt32()];
                for (int i = 0; i < row.Length; i++) row[i] = from.ReadInt32();
                list.Add(row);
            }
        for (int c = from.ReadInt32(); c > 0; c--)
            s_sleeping.Add(from.ReadInt32());
        s_linkWas = from.ReadInt32();
    }
}
