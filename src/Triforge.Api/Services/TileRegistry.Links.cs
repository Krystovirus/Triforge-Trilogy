using System.Collections.Generic;
using System.Linq;
using Triforge.Snes;

namespace Triforge.Api;

// What mods put in a room, in another that shows it too (RoomLinks).
public sealed partial class TileRegistry
{
    // A room begins to show what is in another: all that is there now comes along (what was put in the room itself stays over it).
    internal void Carry(int from, int to)
    {
        if (from == to) return;
        if (s_roomLooks.TryGetValue(from, out var looks))
        {
            if (!s_roomLooks.TryGetValue(to, out var mine)) s_roomLooks[to] = mine = new TileLook[looks.Length];
            for (int i = 0; i < looks.Length; i++) mine[i] ??= looks[i];
        }
        if (s_rooms.TryGetValue(from, out var does))
        {
            if (!s_rooms.TryGetValue(to, out var mine)) s_rooms[to] = mine = new();
            foreach (var (at, b) in does)
                if (mine.TryAdd(at, b) && s_ground.Contains((from, at.x, at.y, at.upper)))
                    s_ground.Add((to, at.x, at.y, at.upper));
        }
        if (s_roomPictures.TryGetValue(from, out var maps))
        {
            var rooms = RoomRegistry.Instance;
            int dx = rooms.WorldX(to, 0) - rooms.WorldX(from, 0), dy = rooms.WorldY(to, 0) - rooms.WorldY(from, 0), left = rooms.WorldX(from, 0) >> 3, top = rooms.WorldY(from, 0) >> 3;
            var mine = RoomTiles(to);
            var things = new Dictionary<LooseThing, LooseThing>();
            for (int bg = 0; bg < maps.Length; bg++)
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        if (!maps[bg].TryGetValue(Ppu.ExtBgKey(left + x, top + y), out var tile)) continue;
                        long key = Ppu.ExtBgKey(left + x + (dx >> 3), top + y + (dy >> 3));
                        if (mine[bg].ContainsKey(key)) continue;
                        mine[bg][key] = tile is LookTile { Thing: { IsGone: false } thing } whole ? CarryThing(thing, whole, key, mine[bg], to, dx, dy, things) : tile;
                    }
            // (one that has not all its tiles there is only a picture)
            foreach (var thing in things.Values.Where(t => t.Tiles.Count < t.Size * t.Size))
                foreach (var t in thing.Tiles) t.Whole.Thing = null;
        }
        UpdatePainter();
    }

    private static LookTile CarryThing(LooseThing thing, LookTile tile, long key, Dictionary<long, Ppu.ExtBgTile> map, int room, int dx, int dy, Dictionary<LooseThing, LooseThing> things)
    {
        var was = thing.Tiles.Find(t => t.Whole == tile);
        if (was.Whole == null) return tile;
        if (!things.TryGetValue(thing, out var mine))
            things[thing] = mine = new LooseThing
            {
                Place = thing.Place with { Room = room }, Kind = thing.Kind, Size = thing.Size, X = thing.X + dx, Y = thing.Y + dy, Hides = thing.Hides, Picture = thing.Picture, Map = map,
            };
        var whole = new LookTile { Look = tile.Look, Word = tile.Word, Pixels = (ushort[])tile.Pixels.Clone(), High = tile.High, Behaves = tile.Behaves, Thing = mine };
        mine.Tiles.Add((key, whole, was.Gone, was.Does, was.After));
        return whole;
    }
}
