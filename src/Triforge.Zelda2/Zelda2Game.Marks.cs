using Triforge.Classic;
using Triforge.Zelda2.Art;

namespace Triforge.Zelda2;

// The marks of the panel's map: the palaces, the towns and their spells, and what lies in the fields and the caves. Where each way in is, which rooms are
// behind it and what they hold is read from the cartridge; whether it was taken, from the game's own memory. Only what Link can walk to with what he has.
public sealed partial class Zelda2Game
{
    private const int Ways = 63, FirstTown = 0x2C, FirstPalace = 0x34, Raft = 2, Boots = 3, Flute = 4, Hammer = 6, PalacesDone = 0x78C, Saria = 0x31, Letter = 0x796;

    // A way into a place: the square of its map, which of its group's (up to four ways into the same rooms) it is, the room and the screen of it one comes to.
    private readonly record struct WayIn(int X, int Y, int Of, int Room, int Page, int World, int To, bool Far);
    // A thing lying in a room, and the bit that says it is still there.
    private readonly record struct Thing(int Kind, int At, int Bit);

    private sealed class MapData
    {
        public WayIn[] Ways = [];
        /// <summary>What is in the rooms behind each way, those nearest it alone, and the other ways out of them.</summary>
        public List<Thing>[] Things = [];
        public List<int>[] Outs = [];
    }

    private readonly MapData?[] _mapData = new MapData?[4];

    public bool WantsMarks { get; set; }

    private MapData DataOf(int id) => _mapData[id] ??= ReadMap(id);

    private MapData ReadMap(int id)
    {
        int bank = id < 2 ? 1 : 2, last = _prg.Length - 0x4000, row = (id & 1) != 0 ? 4 : 0;
        int B(int at) => _prg[at >= 0xC000 ? last + at - 0xC000 : bank << 14 | at & 0x3FFF];
        int W(int at) => B(at) | B(at + 1) << 8;
        int layouts = W(0xC4C3 + B(0xC4BD + row)), data = W(0xCD23 + B(0xC4BD + row)), bits = W(0xC265 + 2 * (5 * (id is 1 or 3 ? 1 : id)));
        var made = new MapData { Ways = new WayIn[Ways], Things = new List<Thing>[Ways], Outs = new List<int>[Ways] };
        for (int i = 0; i < Ways; i++)
        {
            int y = B(data + i), x = B(data + 0x3F + i), room = B(data + 0x7E + i), world = B(data + 0xBD + i);
            made.Ways[i] = new WayIn(x & 63, (y & 127) - 30, x >> 6, room & 63, room >> 6, world >> 2 & 7, world & 3, y >= 128);
        }
        // the things of a room: among the pieces it is built of, one whose kind is 15 has the thing's number after it
        List<Thing> Lying(int room)
        {
            var list = new List<Thing>();
            int at = W(layouts + 2 * room), size = B(at), screen = 0;
            for (int i = 4, x = 0; i + 1 < size;)
            {
                int where = B(at + i);
                if (where >> 4 == 14) { x = (where & 3) * 16; i += 2; where = B(at + i); }
                int what = B(at + i + 1);
                i += 2;
                x += where & 15;
                screen = Math.Min(3, x >> 4);
                if (where >> 4 == 13 || what != 15) continue;
                list.Add(new Thing(B(at + i++), bits + (room >> 1), B(((room & 1) != 0 ? 0xC28D : 0xC291) + screen)));
            }
            return list;
        }
        for (int i = 0; i < Ways; i++)
        {
            (made.Things[i], made.Outs[i]) = ([], []);
            var way = made.Ways[i];
            if (way.Far || way.World != 0) continue;
            var seen = new Dictionary<int, int> { [way.Room] = 0 };
            var todo = new Queue<int>([way.Room]);
            while (todo.TryDequeue(out int room))
            {
                foreach (var thing in Lying(room))
                {
                    // (two ways into the same rooms: the thing is marked at the one nearer to it)
                    int others = -1;
                    for (int k = 0; k < i; k++) if (made.Things[k].Contains(thing)) others = k;
                    if (others < 0) made.Things[i].Add(thing);
                }
                for (int side = 0; side < 4; side++)
                {
                    int link = B(data + 0xFC + (room < 0x1D ? room : 0) * 4 + side);
                    if (link >= 0xFC)
                    {
                        // (a wall at the room's end may have such a number too: then the way it names is not one of this group)
                        int to = i - way.Of + (link & 3);
                        if (to != i && (uint)to < Ways && made.Ways[to].Of == (link & 3) && !made.Outs[i].Contains(to)) made.Outs[i].Add(to);
                    }
                    else if (link != 0 && seen.TryAdd(link >> 2, seen[room] + 1)) todo.Enqueue(link >> 2);
                }
            }
        }
        return made;
    }

    // ---- as far as Link can walk

    private int MapIdNow => (Region == 2 || Region == 1 && R[0x70A] == 2 ? 2 : 0) + (Region == 1 ? 1 : 0);

    // (the mountain of the south and the island of the maze are one list of ways: the island's are on the right of it)
    private static bool IsOf(int id, WayIn way) => way.Y >= 0 && way.Y < WorldArt.Down && (id != 1 || way.X < 32) && (id != 3 || way.X >= 32);

    private bool Walks(Land land) => land switch
    {
        Land.Mountain or Land.Water => false,
        Land.Shallows => R[Found + Boots] != 0, Land.Rock => R[Found + Hammer] != 0, Land.Spider => R[Found + Flute] != 0,
        _ => true,
    };

    private readonly bool[]?[] _reached = new bool[]?[4];
    private (int Of, int Version, int Keeps) _marksOf;
    private List<ClassicMark> _marks = [];

    // Made again when something was found, or Link came to where he could not be.
    private IReadOnlyList<ClassicMark> Marks()
    {
        var keeps = new HashCode();
        keeps.AddBytes(R.AsSpan(0x600, 0xE0));         // (what lies where)
        keeps.AddBytes(R.AsSpan(SpellsKnown, 0x25));   // (spells, things, palaces, what the towns owe)
        var now = (Map.Id, Map.Version, keeps.ToHashCode());
        if (now != _marksOf || _reached[MapIdNow]?[_lastOnMap.Y * WorldArt.Across + _lastOnMap.X] != true) (_marksOf, _marks) = (now, MakeMarks());
        return _marks;
    }

    private List<ClassicMark> MakeMarks()
    {
        var reached = _reached;
        Array.Clear(reached);
        var todo = new Queue<(int Id, int X, int Y)>();
        void Go(int id, int x, int y)
        {
            if ((uint)x >= WorldArt.Across || (uint)y >= WorldArt.Down) return;
            reached[id] ??= new bool[WorldArt.Across * WorldArt.Down];
            ref bool was = ref reached[id][y * WorldArt.Across + x];
            if (was) return;
            was = true;
            todo.Enqueue((id, x, y));
        }
        Go(0, 23, 22);   // (where every game begins again)
        Go(MapIdNow, _lastOnMap.X, _lastOnMap.Y);
        while (todo.TryDequeue(out var at))
        {
            var land = at.Id == MapIdNow ? Map : MapOf(at.Id);
            foreach (var (dx, dy) in s_steps)
                if ((uint)(at.X + dx) < WorldArt.Across && (uint)(at.Y + dy) < WorldArt.Down && Walks(land.LandOf(at.X + dx, at.Y + dy))) Go(at.Id, at.X + dx, at.Y + dy);
            var data = DataOf(at.Id);
            for (int i = 0; i < Ways; i++)
            {
                var way = data.Ways[i];
                if (way.X != at.X || way.Y != at.Y || !IsOf(at.Id, way)) continue;
                foreach (int o in data.Outs[i])
                    if (IsOf(at.Id, data.Ways[o])) Go(at.Id, data.Ways[o].X, data.Ways[o].Y);
                // from one land to another: the same way of the other's list; through a town, to its other side
                if (i is >= 0x28 and < FirstTown && way.Far && (i != 0x29 || R[Found + Raft] != 0))
                {
                    int to = way.To == 1 ? at.Id == 2 ? 3 : 1 : way.To;
                    if (DataOf(to).Ways[i] is { Y: >= 0 } there) Go(to, there.X, there.Y);
                }
                // (Saria's river: its man lets by who has the letter)
                else if (i is >= FirstTown and < FirstPalace && ((i | 1) != Saria || at.Id != 0 || (R[Letter] & 1) != 0) && data.Ways[i ^ 1] is { Y: >= 0 } side && Math.Abs(side.X - at.X) + Math.Abs(side.Y - at.Y) < 5) Go(at.Id, side.X, side.Y);
            }
        }

        int id = Map.Id;
        var marks = new List<ClassicMark>();
        if (reached[id] == null) return marks;
        var of = DataOf(id);
        bool There(WayIn way) => IsOf(id, way) && reached[id][way.Y * WorldArt.Across + way.X];
        void Mark(WayIn way, ClassicMarkKind kind, string name, bool done, int number = 0) => marks.Add(new((way.X + 0.5f) / WorldArt.Across, (way.Y + 0.5f) / WorldArt.Down, kind, name, done, number));
        for (int i = 0; i < Ways; i++)
        {
            var way = of.Ways[i];
            // (the two hidden ones of the east have no height until they are found: then their roof stands in their column)
            if (way.Y < 0 && way.Far | way.World != 0)
                for (int y = 0; y < WorldArt.Down; y++)
                    if (Map.LandOf(way.X, y) == (way.World < 3 ? Land.Town : Land.Palace) && !of.Ways.Any(w => w.X == way.X && w.Y == y)) way = way with { Y = y };
            if (!There(way)) continue;
            if (i >= FirstPalace && i < FirstPalace + 3 && way.World >= 3)
            {
                int palace = (id == 0 ? 1 : id == 2 ? 5 : 4) + i - FirstPalace;
                // (a palace done is a stone: no place to go to, but one to be proud of)
                Mark(way, ClassicMarkKind.Place, palace == 7 ? "The Great Palace" : "Palace {0}", palace < 7 && R[PalacesDone + palace] != 0, palace == 7 ? 0 : palace);
            }
            else if (i >= FirstTown && i < FirstPalace && Map.LandOf(way.X, way.Y) == Land.Town)
            {
                int town = (i - FirstTown >> 1) + (id == 2 ? 4 : 0);
                // (a town with two gates: one mark)
                if (i % 2 == 0 || of.Ways[i - 1] is var gate && !(There(gate) && Math.Abs(gate.Y - way.Y) < 5 && gate.X == way.X))
                    Mark(way, ClassicMarkKind.Town, s_towns[town], R[SpellsKnown + town] != 0);
            }
            foreach (var thing in of.Things[i])
                if (Said(thing.Kind) is { } said) Mark(way, said.Kind, said.Name, (R[thing.At] & thing.Bit) == 0);
        }
        return marks;
    }

    private static readonly (int X, int Y)[] s_steps = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private static readonly string[] s_towns = ["Rauru, a town", "Ruto, a town", "Saria, a town", "Mido, a town", "Nabooru, a town", "Darunia, a town", "New Kasuto, a town", "Old Kasuto, a town"];

    private static (ClassicMarkKind Kind, string Name)? Said(int thing) => thing switch
    {
        < 8 => (ClassicMarkKind.Item, "A treasure"),
        >= 10 and <= 13 => (ClassicMarkKind.Money, "A bag of experience"),
        14 => (ClassicMarkKind.Magic, "A magic container"), 15 => (ClassicMarkKind.Heart, "A heart container"),
        18 => (ClassicMarkKind.Life, "A Link doll: one more life"), 19 => (ClassicMarkKind.Item, "The lost child"),
        20 => (ClassicMarkKind.Item, "The stolen statue"), 21 => (ClassicMarkKind.Item, "The water of life"),
        _ => null,   // (a jar of magic, a key: nothing to go for)
    };
}
