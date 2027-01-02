using System.Numerics;
using Triforge.Classic;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1;

// The marks of the panel's map: the dungeons, the hearts, the items and the secrets outside, and in a dungeon what its rooms still hold. All of it comes
// from the cartridge's own rooms and caves; what Link has not the means to open yet is left out.
internal sealed unsafe partial class World
{
    // Where the ways down of an outside place are, and what it takes to open each.
    [Triforge.Classic.Unkept] private readonly Dictionary<(int Room, int Quest), (TileAction How, int Row, int Col)[]> _waysDown = new();
    [Triforge.Classic.Unkept] private CaveSpec[]? _caveSpecs;

    private (TileAction How, int Row, int Col)[] WaysDown(int room)
    {
        if (_waysDown.TryGetValue((room, Profile.Quest), out var known)) return known;
        var found = new List<(TileAction, int, int)>();
        var attrs = GetOWRoomAttrs(room);
        bool secrets = attrs.IsInQuest(Profile.Quest);
        var columns = _roomCols[_roomAttrs[room].GetUniqueRoomId()];
        for (int i = 0; i < _colCount / 2; i++)
        {
            byte desc = columns.ColumnDesc[i];
            var table = _colTables.GetItem((byte)(desc >> 4));
            int at = 0;
            for (int n = -1; ; at++)
                if ((table[at] & 0x80) != 0 && ++n == (desc & 15))
                    break;
            for (int r = 0; r < _rowCount; at++)
                for (int times = 1 + (table[at] >> 6 & 1); times > 0 && r < _rowCount; times--, r += 2)
                {
                    var how = TileAttr.GetAction(_tileAttrs[table[at] & 0x3F]);
                    if (how is TileAction.Cave or TileAction.Stairs || secrets && how is TileAction.Bomb or TileAction.Burn or TileAction.Push or TileAction.Headstone)
                        found.Add((how, r, i * 2));
                }
        }
        if (secrets && FindSparsePos2(Sparse.ArmosStairs, room) != null) found.Add((TileAction.Armos, 8, 14));
        if (secrets && FindSparsePos(Sparse.Recorder, room) != null) found.Add((TileAction.None, 8, 14));
        return _waysDown[(room, Profile.Quest)] = found.ToArray();
    }

    private bool Opens(TileAction how) => how switch
    {
        TileAction.Bomb => GetItem(ItemSlot.Bombs) > 0,
        TileAction.Burn => GetItem(ItemSlot.Candle) > 0,
        TileAction.Push => GetItem(ItemSlot.Bracelet) > 0,
        TileAction.None => GetItem(ItemSlot.Recorder) > 0,   // (the flute's)
        _ => true,
    };

    [Triforge.Classic.Unkept] private List<ClassicMark> _marks = [];
    [Triforge.Classic.Unkept] private int _marksOf;
    // What the game file says of the places of this map (a place it says nothing of: nothing was done there).
    [Triforge.Classic.Unkept] private readonly Dictionary<int, RoomFlags> _flagsOf = new();
    private static readonly RoomFlags s_noFlags = new();

    private RoomFlags FlagsOf(int room) => _flagsOf.GetValueOrDefault(room, s_noFlags);

    // Made again when Link has something more, or something was done somewhere.
    private List<ClassicMark> Marks()
    {
        var now = new HashCode();
        now.Add(_infoBlock.LevelNumber);
        now.Add(Profile.Quest);
        foreach (var (slot, many) in Profile.Items)
            if (slot is not (ItemSlot.Rupees or ItemSlot.RupeesToAdd or ItemSlot.RupeesToSubtract or ItemSlot.Keys)) now.Add(((int)slot, slot == ItemSlot.Bombs ? Math.Min(many, 1) : many));
        foreach (var f in Profile.RoomFlags)
            if (f.RoomMap == _currentRoomMap)
            {
                int doors = 0;
                foreach (var (way, open) in f.DoorState) if (open) doors |= (int)way;
                now.Add((f.RoomX, f.RoomY, f.ItemState, f.ShortcutState, f.SecretState, f.VisitState, doors));
            }
        int of = now.ToHashCode();
        if (of == _marksOf) return _marks;
        _marksOf = of;
        _flagsOf.Clear();
        foreach (var f in Profile.RoomFlags)
            if (f.RoomMap == _currentRoomMap) _flagsOf[f.RoomY << 4 | f.RoomX] = f;
        return _marks = IsOverworld() ? MarksOutside() : MarksBelow();
    }

    private List<ClassicMark> MarksOutside()
    {
        var marks = new List<ClassicMark>();
        _caveSpecs ??= _extraData.LoadVariableLengthData<CaveSpecListStruct, CaveSpecList>((int)Extra.Caves).Frames;
        for (int room = 0; room < WorldWidth * WorldHeight; room++)
        {
            // (a place one comes to by the raft: the dock is in the place under it)
            if (room + WorldWidth < WorldWidth * WorldHeight && FindSparseFlag(Sparse.Dock, room + WorldWidth) && GetItem(ItemSlot.Raft) == 0) continue;
            void Mark(float row, float col, ClassicMarkKind kind, string name, bool done, int number = 0) => marks.Add(new(
                ((room & 15) + (col + 1) * TileWidth / TileMapWidth) / WorldWidth, ((room >> 4) + (row + 1) * TileHeight / TileMapHeight) / WorldHeight, kind, name, done, number) { Unseen = !FlagsOf(room).VisitState });

            bool got = FlagsOf(room).ItemState;
            if (FindSparseItem(Sparse.Item, room) is { } lying && (GetItem(ItemSlot.Ladder) > 0 || !FindSparseFlag(Sparse.Ladder, room)))
                Mark(lying.y / (float)TileHeight - 8, lying.x / (float)TileWidth, KindOf(lying.AsItemId), NameOf(lying.AsItemId), got);
            if (FindSparseItem(Sparse.ArmosItem, room) is { } under)
                Mark(under.y / (float)TileHeight - 8, under.x / (float)TileWidth, KindOf(under.AsItemId), NameOf(under.AsItemId), got);

            int cave = GetOWRoomAttrs(room).GetCaveId();
            var ways = WaysDown(room);
            bool opened = FlagsOf(room).SecretState || FlagsOf(room).ShortcutState;
            int way = Array.FindIndex(ways, w => opened || Opens(w.How));
            if (way < 0) continue;
            // (several rocks of which one hides the way: the first that can be opened stands for them, an open one before it)
            int open = Array.FindIndex(ways, w => w.How is TileAction.Cave or TileAction.Stairs);
            var (_, row, col) = ways[open >= 0 ? open : way];
            if (FindSparseFlag(Sparse.Shortcut, room)) { Mark(row, col, ClassicMarkKind.Way, "A way to another place", false); continue; }
            if (cave is >= 1 and <= 9)
            {
                Mark(row, col, ClassicMarkKind.Place, "Dungeon {0}", cave == 9 ? GetItem(ItemSlot.PowerTriforce) > 0 : (GetItem(ItemSlot.TriforcePieces) >> cave - 1 & 1) != 0, cave);
                continue;
            }
            if (cave < FirstCaveIndex || cave - FirstCaveIndex >= _caveSpecs.Length) continue;
            var spec = _caveSpecs[cave - FirstCaveIndex];
            var things = Enumerable.Range(0, CaveSpec.Count).Select(spec.GetItemId).Where(i => i != ItemId.None).ToList();
            if (things.Count == 0 || spec.GetSpecial()) continue;   // (who only talks, or plays for money)
            if (spec.GetShowPrices() || spec.GetPay())
            {
                bool potions = things.Any(i => i is ItemId.BluePotion or ItemId.RedPotion);
                if (potions && GetItem(ItemSlot.Letter) == 0) continue;
                Mark(row, col, ClassicMarkKind.Shop, potions ? "Potions" : "A shop", false);
            }
            else if (things.Contains(ItemId.HeartContainer)) Mark(row, col, ClassicMarkKind.Heart, "A heart container, or a potion", got);
            else if (things.Any(i => i is ItemId.Rupee or ItemId.FiveRupees)) { if (!spec.GetShowNegative()) Mark(row, col, ClassicMarkKind.Money, "Rupees", got); }
            else Mark(row, col, KindOf(things[0]), NameOf(things[0]), got || Has(things[0]));
        }
        return marks;
    }

    private bool Has(ItemId item) => item switch
    {
        ItemId.WoodSword => GetItem(ItemSlot.Sword) >= 1, ItemId.WhiteSword => GetItem(ItemSlot.Sword) >= 2, ItemId.MagicSword => GetItem(ItemSlot.Sword) >= 3,
        ItemId.Letter => GetItem(ItemSlot.Letter) > 0, ItemId.Bracelet => GetItem(ItemSlot.Bracelet) > 0, _ => false,
    };

    private static ClassicMarkKind KindOf(ItemId item) => item switch
    {
        ItemId.HeartContainer => ClassicMarkKind.Heart,
        ItemId.Key or ItemId.MagicKey => ClassicMarkKind.Key,
        ItemId.Rupee or ItemId.FiveRupees => ClassicMarkKind.Money,
        ItemId.TriforcePiece or ItemId.PowerTriforce => ClassicMarkKind.Place,
        _ => ClassicMarkKind.Item,
    };

    private static string NameOf(ItemId item) => item switch
    {
        ItemId.HeartContainer => "A heart container", ItemId.Key => "A key", ItemId.Rupee or ItemId.FiveRupees => "Rupees", ItemId.Bomb => "Bombs",
        ItemId.Map => "The map", ItemId.Compass => "The compass", ItemId.TriforcePiece or ItemId.PowerTriforce => "The Triforce",
        ItemId.WoodSword or ItemId.WhiteSword or ItemId.MagicSword => "A sword", ItemId.Letter => "A letter", ItemId.Bracelet => "The power bracelet",
        _ => "A treasure",   // (what it is, the game tells)
    };

    // A dungeon: from where Link came in, through every door he can open, what each room holds.
    private List<ClassicMark> MarksBelow()
    {
        var marks = new List<ClassicMark>();
        bool Main(int room) => (uint)room < 128 && InDungeon(room);
        bool InDungeon(int room)
        {
            int c = (room & 15) + _infoBlock.DrawnMapOffset & 15;
            return c >= DungeonFirstColumn && c < DungeonFirstColumn + DungeonSide && (_infoBlock.DrawnMap[c] << (room >> 4) & 0x80) != 0 && IsUWMain(room);
        }
        var cellars = new List<(int Room, int Left, int Right)>();
        for (int i = 0; i < LevelInfoBlock.LevelCellarCount; i++)
        {
            int id = _infoBlock.CellarRoomIds[i];
            if (id >= 0x80) break;
            var a = GetUWRoomAttrs(id);
            cellars.Add((id, a.GetLeftCellarExitRoomId(), a.GetRightCellarExitRoomId()));
        }
        var seen = new HashSet<int>();
        var todo = new Queue<int>();
        void Go(int room) { if (Main(room) && seen.Add(room)) todo.Enqueue(room); }
        Go(_infoBlock.StartRoomId);
        if (IsUWMain(CurRoomId)) Go(CurRoomId);
        while (todo.TryDequeue(out int room))
        {
            var attrs = GetUWRoomAttrs(room);
            for (int i = 0; i < 4; i++)
            {
                var way = (Direction)(1 << i);
                var (next, back) = way switch { Direction.Right => (room + 1, Direction.Left), Direction.Left => (room - 1, Direction.Right), Direction.Down => (room + 16, Direction.Up), _ => (room - 16, Direction.Down) };
                bool open = FlagsOf(room).GetDoorState(way) || attrs.GetDoor(i) switch { DoorType.None => false, DoorType.Bombable => GetItem(ItemSlot.Bombs) > 0, _ => true };
                // (from this side shut, from the other perhaps not: a door is one way)
                if (open) Go(next);
            }
            foreach (var (_, left, right) in cellars)
                if (left == room) Go(right);
                else if (right == room) Go(left);
        }
        foreach (int room in seen)
        {
            int c = ((room & 15) + _infoBlock.DrawnMapOffset & 15) - DungeonFirstColumn;
            void Mark(float x, float y, ItemId item, bool done)
            {
                if (item != ItemId.None) marks.Add(new((c + x) / DungeonSide, ((room >> 4) + y) / DungeonSide, KindOf(item), NameOf(item), done) { Unseen = !FlagsOf(room).VisitState });
            }
            var attrs = GetUWRoomAttrs(room);
            var at = GetRoomItemPosition(_infoBlock.ShortcutPosition[attrs.GetItemPositionIndex()]);
            Mark(Math.Clamp((at.X + 8) / (float)TileMapWidth, 0.2f, 0.8f), Math.Clamp((at.Y + 8 - TileMapBaseY) / (float)TileMapHeight, 0.25f, 0.75f), attrs.GetItemId(), FlagsOf(room).ItemState);
            foreach (var (id, left, right) in cellars)
                if (left == room && right == room) Mark(0.5f, 0.5f, GetUWRoomAttrs(id).GetItemId(), FlagsOf(id).ItemState);
        }
        return marks;
    }
}
