using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// The bushes, the grass, the pots, the rocks... of the patches: cut, lifted, thrown, broken and dug as at home (LooseThings asks here).
public sealed partial class TileRegistry : ILooseThings
{
    /// <summary>Where it is: outdoors of a world and a side, or a room (and its level).</summary>
    internal readonly record struct LoosePlace(ModWorld World, bool Dark, int Room, bool Upper);

    /// <summary>One of them, put somewhere.</summary>
    internal sealed class LooseThing
    {
        public LoosePlace Place;
        public LooseKind Kind;
        public int X, Y, Size;       // world pixels; tiles
        public RoomSecretKind Hides;
        public ModImage Picture;     // what Link carries
        public Dictionary<long, Ppu.ExtBgTile> Map;
        public readonly List<(long Key, LookTile Whole, LookTile Gone, TileBehavior? Does, TileBehavior After)> Tiles = new();
        public bool IsGone;

        // (a mod may have put something else there since)
        public bool IsThere => !IsGone && Tiles.TrueForAll(t => Map.TryGetValue(t.Key, out var now) && now == t.Whole);

        public string Name => $"{(Place.Room >= 0 ? $"room {Place.Room:x}{(Place.Upper ? "+" : "")}" : $"{Place.World?.FullId} {(Place.Dark ? 1 : 0)}")} {X},{Y}";
    }

    private readonly Dictionary<string, LooseThing> s_gone = new();   // by name: those cut, lifted, broken
    private readonly Dictionary<int, LooseThing> s_carried = new();   // by sprite
    private (LooseThing Thing, ModImage Picture)? s_lifting;
    private int s_looseHead = -1;
    private bool s_restored;   // (a state is loaded: its place is not entered)

    private static LookTile NewTile(TileLook look, int word, TileLayer layer, bool behaves) => new()
    {
        Look = look, Word = word, Pixels = (ushort[])look.Square(word, 0).Clone(), High = layer is TileLayer.GroundHigh or TileLayer.Top || (word & 0x2000) != 0, Behaves = behaves,
    };

    // The behavior a kind has for the game: what Link needs to lift it (0x50 nothing, 0x52 the glove...).
    private static byte Number(LooseKind kind) => kind switch
    {
        LooseKind.Grass => 0x40, LooseKind.Bush or LooseKind.Pot => 0x50, LooseKind.DarkBush => 0x51, LooseKind.Rock => 0x52, LooseKind.DarkRock => 0x53,
        LooseKind.Sign => 0x54, LooseKind.BigRock => 0x55, LooseKind.DarkBigRock => 0x56, LooseKind.RockPile => 0x57, LooseKind.Peg => 0x27, _ => 0,
    };

    private static int Terrain(LooseKind kind) => kind switch
    {
        LooseKind.Grass => Breakables.Grass, LooseKind.Bush => Breakables.Bush, LooseKind.DarkBush => Breakables.DarkBush, LooseKind.Rock or LooseKind.DarkRock => Breakables.Rock,
        LooseKind.Pot => Breakables.Pot, LooseKind.BigRock or LooseKind.DarkBigRock or LooseKind.RockPile => 6, _ => 0,
    };

    private void PutLoose(LoosePlace place, Dictionary<long, Ppu.ExtBgTile> map, int x, int y, TilePatch patch, TileLayer layer)
    {
        foreach (var l in patch.LooseOnes)
        {
            var thing = new LooseThing { Place = place, Kind = l.Kind, Size = l.Size, X = (x >> 3) + l.X << 3, Y = (y >> 3) + l.Y << 3, Hides = l.Hides, Map = map };
            byte number = Number(l.Kind);
            for (int ty = 0; ty < l.Size; ty++)
                for (int tx = 0; tx < l.Size; tx++)
                {
                    long key = Ppu.ExtBgKey((thing.X >> 3) + tx, (thing.Y >> 3) + ty);
                    if (!map.TryGetValue(key, out var tile) || tile is not LookTile whole) continue;
                    int word = -1;
                    TileLook look = null;
                    if (l.Under != null && tx < l.Under.Width && ty < l.Under.Height)
                        (word, look) = (l.Under[tx, ty], l.Under.LookAt(tx, ty));
                    var gone = word >= 0 ? NewTile(look, word, layer, true) : null;
                    whole.Thing = thing;
                    var after = word >= 0 ? look.BehaviorOf(word, place.Room >= 0) ?? TileBehavior.Floor : TileBehavior.Floor;
                    thing.Tiles.Add((key, whole, gone, l.Kind == LooseKind.Soil ? null : (TileBehavior)number, after));
                    if (l.Kind != LooseKind.Soil)
                        Does(thing, key, (TileBehavior)number);
                }
            s_gone.Remove(thing.Name);
            thing.Picture = PictureOf(thing.Tiles.Select(t => (t.Whole.Look, t.Whole.Word)).ToArray(), l.Size);
            if (l.Kind == LooseKind.Pot) thing.Picture = OffItsPlate(thing.Picture);
        }
    }

    // A pot stands on a stone plate that is part of its picture: that stays on the ground.
    private static ModImage OffItsPlate(ModImage pot)
    {
        if (pot is not { FrameWidth: 16, FrameHeight: 16 }) return pot;
        var px = pot.GetPixels();
        uint line = px[0];
        for (int i = 0; i < 16; i++)
            if (line == 0 || px[i] != line || px[240 + i] != line || px[i * 16] != line || px[i * 16 + 15] != line) return pot;
        var next = new Stack<int>([17, 30, 225, 238]);
        while (next.TryPop(out int at))
            if (at >> 4 is > 0 and < 15 && (at & 15) is > 0 and < 15 && px[at] != line && px[at] != 0)
            {
                px[at] = 0;
                foreach (int step in new[] { -16, -1, 1, 16 }) next.Push(at + step);
            }
        if (px[8 * 16 + 8] == 0) return pot;   // (no plate: a crate with a border, say)
        for (int i = 0; i < 16; i++)
            px[i] = px[240 + i] = px[i * 16] = px[i * 16 + 15] = 0;
        return new ModImage(16, 16, px);
    }

    private static ModImage PictureOf((TileLook Look, int Word)[] whole, int size)
    {
        if (whole.Length != size * size) return null;
        int w = size * 8;
        var px = new uint[w * w];
        for (int t = 0; t < whole.Length; t++)
        {
            var square = (ushort[])whole[t].Look.Square(whole[t].Word, 0).Clone();
            for (int i = 0; i < 64; i++)
                if (square[i] != 0)
                    px[(t / size * 8 + (i >> 3)) * w + t % size * 8 + (i & 7)] = ShownTile.ToRgba(square[i]) | 0xff000000;
        }
        return new ModImage(w, w, px);
    }

    // What a tile of it does from now on.
    private void Does(LooseThing thing, long key, TileBehavior does)
    {
        int at = thing.Tiles.FindIndex(t => t.Key == key), tx = at < 0 ? thing.Tiles.Count : at;
        var (x, y) = Spot(thing, tx);
        if (thing.Place.Room < 0) SetOutdoors(thing.Place.World, x, y, does);
        else SetNow(thing.Place.Room, x - RoomRegistry.Instance.WorldX(thing.Place.Room, 0) >> 3, y - RoomRegistry.Instance.WorldY(thing.Place.Room, 0) >> 3, does, thing.Place.Upper);
    }

    private static (int X, int Y) Spot(LooseThing thing, int tile) => (thing.X + tile % thing.Size * 8, thing.Y + tile / thing.Size * 8);

    // What a tile of a room does, now when Link is there, and each time he comes in.
    private void SetNow(int room, int x, int y, TileBehavior does, bool upper)
    {
        SetInRoom(room, x, y, does, upper);
        if (dungeon_room_index == room && s_pendingRoom != room && WorldRegistry.Instance.IsPlaying && WorldRegistry.Instance.IsIndoors
            && !(s_ground.Contains((room, x, y, upper)) && RoomThings.StandsOn((y & 63) * 64 + (x & 63) + (upper ? 0x1000 : 0))))
            Set_dung_bg2_attr_table((y & 63) * 64 + (x & 63) + (upper ? 0x1000 : 0), (byte)does);
    }

    private void Swap(LooseThing thing, bool gone)
    {
        thing.IsGone = gone;
        for (int i = 0; i < thing.Tiles.Count; i++)
        {
            var (key, whole, left, does, after) = thing.Tiles[i];
            if (gone && left == null) thing.Map.Remove(key);
            else thing.Map[key] = gone ? left : whole;
            if (does is { } d)
                Does(thing, key, gone ? after : d);
        }
        s_bigHead = -1;
        if (gone) s_gone[thing.Name] = thing;
        else s_gone.Remove(thing.Name);
    }

    private void PutBack(LooseThing thing)
    {
        // (only where nothing was put since)
        if (thing.Tiles.TrueForAll(t => (thing.Map.TryGetValue(t.Key, out var now) ? now : null) == t.Gone)) Swap(thing, false);
        else s_gone.Remove(thing.Name);
    }

    // ---- What the game asks ----

    private LookTile TileThere(int x, int y, int level)
    {
        if (x < 0 || y < 0) return null;
        Dictionary<long, Ppu.ExtBgTile>[] maps;
        if (player_is_indoors != 0)
        {
            if (!s_roomPictures.TryGetValue(RoomAt(x, y), out maps)) return null;
        }
        else if (!s_outPictures.TryGetValue((ModWorldRegistry.Instance.Current, savegame_is_darkworld != 0), out maps))
            return null;
        long key = Ppu.ExtBgKey(x >> 3, y >> 3);
        // (what lies on the upper layer is on the lower level's ground)
        if (maps[0].TryGetValue(key, out var tile) && tile is LookTile { Behaves: true } up && (player_is_indoors == 0 || level != 0)) return up;
        return maps[1].TryGetValue(key, out tile) && tile is LookTile { Behaves: true } low && (player_is_indoors == 0 || level == 0) ? low : null;
    }

    private LooseThing ThingAt(int x, int y, int level) => TileThere(x, y, level)?.Thing is { IsThere: true } thing ? thing : null;

    bool ILooseThings.Covers(int x, int y, int level) => TileThere(x, y, level) != null;

    int ILooseThings.KindAt(int x, int y, int level) => ThingAt(x, y, level) is { } thing ? Terrain(thing.Kind) : 0;

    int ILooseThings.Tool(int x, int y, int level)
    {
        if (TileThere(x, y, level) is not { } tile) return -1;
        int does = (int)(player_is_indoors != 0 ? BehaviorAt(x, y, level) ?? 0 : BehaviorAt(x, y) ?? 0);
        if (tile.Thing is not { IsThere: true } thing) return does;
        bool hammer = (link_item_in_hand & 2) != 0, powder = (link_item_in_hand & 0x40) != 0, shovel = !hammer && link_position_mode == 1;
        bool cut = !hammer && !shovel;
        switch (thing.Kind)
        {
            case LooseKind.Bush or LooseKind.DarkBush when cut:
            case LooseKind.Grass when cut && !powder:
            case LooseKind.Pot when hammer || cut && !powder && button_b_frames != 0 && (enhanced_features0 & Features.kFeatures0_BreakPotsWithSword) != 0
                && (GearStory.Sword != 1 || (enhanced_features0 & Features.kFeatures0_PotsWithFirstSword) != 0):
                Smash(thing, poof: true);
                break;
            case LooseKind.Peg when hammer:
                Swap(thing, true);
                sound_effect_1 = 0x11;
                GameHost.Events.OnPegPounded(thing.X + 8, thing.Y + 8);
                break;
            case LooseKind.Soil when shovel:
                Swap(thing, true);
                break;
        }
        return does;
    }

    int ILooseThings.LiftableAt(int x, int y, int level) => TileThere(x, y, level) is not { } tile ? -1
        : tile.Thing is { IsThere: true } thing && Number(thing.Kind) is >= 0x50 and <= 0x56 and var number ? number : 0;

    int ILooseThings.Lift(int x, int y, int level, ref Point16U pt)
    {
        int number = ((ILooseThings)this).LiftableAt(x, y, level);
        if (number <= 0) return number;
        var thing = ThingAt(x, y, level);
        s_lifting = (thing, thing.Picture);
        g_ram[0xB9C] = (byte)thing.Hides;
        (pt.x, pt.y) = ((ushort)(thing.X + (thing.Size - 2) * 4), (ushort)(thing.Y + (thing.Size - 2) * 4));
        Swap(thing, true);
        if (Terrain(thing.Kind) is not 0 and var kind)
            GameHost.Events.OnTerrainBroken(kind, thing.X, thing.Y);
        return number;
    }

    int ILooseThings.Dash(int x, int y, int level, ref Point16U pt)
    {
        if (TileThere(x, y, level) is not { } tile) return -1;
        if (tile.Thing is not { IsThere: true } thing || thing.Kind is not (LooseKind.Bush or LooseKind.DarkBush or LooseKind.RockPile)) return 0;
        g_ram[0xB9C] = (byte)thing.Hides;
        (pt.x, pt.y) = ((ushort)(thing.X + (thing.Size - 2) * 4), (ushort)(thing.Y + (thing.Size - 2) * 4));
        Swap(thing, true);
        GameHost.Events.OnTerrainBroken(Terrain(thing.Kind), thing.X, thing.Y);
        return Number(thing.Kind);
    }

    void ILooseThings.Blast(int x, int y, int level)
    {
        if (ThingAt(x, y, level) is { Kind: LooseKind.Bush or LooseKind.DarkBush or LooseKind.Grass } thing)
            Smash(thing, poof: false);
    }

    bool ILooseThings.Break(int x, int y, int level, bool rocks)
    {
        if (ThingAt(x, y, level) is not { } thing || Terrain(thing.Kind) == 0 || !rocks && thing.Kind is LooseKind.Rock or LooseKind.DarkRock || thing.Size > 2) return false;
        Smash(thing, poof: thing.Kind is not (LooseKind.Rock or LooseKind.DarkRock));
        return true;
    }

    // In pieces at once.
    private void Smash(LooseThing thing, bool poof)
    {
        byte what = thing.Kind switch { LooseKind.Bush => 2, LooseKind.DarkBush => 4, LooseKind.Grass => 3, LooseKind.DarkRock => 5, _ => 1 };
        Swap(thing, true);
        g_ram[0xB9C] = (byte)thing.Hides;
        if (thing.Kind == LooseKind.Pot) g_ram[0xB9C] |= 0x80;
        s_lifting = (thing, null);
        ZeldaGame.Sprite.Sprite_SpawnImmediatelySmashedTerrain(what, (ushort)thing.X, (ushort)thing.Y);
        if (poof)
            ZeldaGame.Ancilla.AncillaAdd_BushPoof((ushort)thing.X, (ushort)thing.Y);
        GameHost.Events.OnTerrainBroken(Terrain(thing.Kind), thing.X, thing.Y);
    }

    // A pot or a bush of the game's, with a look from somewhere else: he carries it as it lay there.
    void ILooseThings.GameLifted(int x, int y, int level)
    {
        s_lifting = null;
        ModImage picture = null;
        if (player_is_indoors != 0)
        {
            int at = (y & 0x1f8) * 8 + ((x & 0x1f8) >> 3) + (level != 0 ? 0x1000 : 0), room = dungeon_room_index;
            int first = RoomPieceLooks.PlaceOf(Get_dung_object_tilemap_pos(ObjectSlots.At(at, Get_dung_bg2_attr_table(at))));
            var tiles = Four(q => first + (q & 1) + (q >> 1) * 64, room);
            if (tiles != null) picture = OffItsPlate(PictureOf(tiles, 2));
        }
        else if (LookHere(x, y) is { } look)
        {
            // (the map tiles round it: a big rock has four)
            var patch = new TilePatch(look.In(new(TileLook.Kind.Area, (byte)overworld_screen_index, 0, 0)), 6, 6);
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    if (OwExtTilemap.Map16At(x + (i - 1) * 16, y + (j - 1) * 16) is >= 0 and var tile)
                        patch.Lay(i * 2, j * 2, (OverworldTile)tile);
            if (patch.LooseOver(2, 2) is { } l)
                picture = PictureOf(Enumerable.Range(0, l.Size * l.Size).Select(t => (patch.Look, patch[l.X + t % l.Size, l.Y + t / l.Size])).ToArray(), l.Size);
        }
        if (picture != null) s_lifting = (null, picture);
    }

    // Four tiles of the room as they are now, each in its look; null when none has another than the room's.
    private (TileLook Look, int Word)[] Four(Func<int, int> place, int room, Func<int, int> word = null, TileLook given = null)
    {
        var tiles = new (TileLook Look, int Word)[4];
        TileLook.Source? own = null;
        bool any = false;
        for (int q = 0; q < 4; q++)
        {
            int at = place(q), w = word?.Invoke(q) ?? Get_dung_bg2(at);
            var look = given ?? (s_roomLooks.TryGetValue(room, out var looks) && looks[at] is { } there ? there : PiecesOf(room)?.At(at, w));
            any |= look != null;
            tiles[q] = (look, w);
        }
        if (!any) return null;
        own ??= TileLook.SourceOf(RoomRegistry.Instance.Get(room), TileLook.MainSetOf((RoomId)room));
        for (int q = 0; q < 4; q++)
            tiles[q].Look = (tiles[q].Look ?? TileLook.Here).In(own.Value);
        return tiles;
    }

    void ILooseThings.Lifted(int sprite)
    {
        s_carried.Remove(sprite);
        if (s_lifting is not { } lifting) return;
        s_lifting = null;
        s_carried[sprite] = lifting.Thing;
        if (lifting.Thing is { } thing && sprite_C[sprite] == 2)
            sprite_oam_flags[sprite] = thing.Kind == LooseKind.Pot ? (byte)0x50 : SpriteMain.kThrowableScenery_Flags[2];
        if (lifting.Picture == null) return;
        LookAsCarried(sprite, lifting.Picture);
    }

    bool? ILooseThings.CameFromRoom(int sprite) => s_carried.GetValueOrDefault(sprite) is { } thing ? thing.Kind == LooseKind.Pot : null;

    private static void LookAsCarried(int sprite, ModImage picture)
    {
        int middle = (16 - picture.FrameWidth) / 2;
        ActorTable.At(sprite).Look = new Look(picture) { OffsetX = middle, OffsetY = middle };
    }

    private readonly Dictionary<(int Slot, int At, int Room), ModImage> s_blockPictures = new();

    bool ILooseThings.DrawBlock(int which, int x, int y)
    {
        int slot = Get_index_of_changable_dungeon_objs(which) - 1, room = dungeon_room_index;
        if (slot < 0) return false;
        int first = RoomPieceLooks.PlaceOf(Get_dung_object_tilemap_pos(slot));
        if (!s_blockPictures.TryGetValue((slot, first, room), out var picture))
        {
            // (its tiles go down first, as the game's data has them)
            var tiles = Four(q => first + (q & 1) + (q >> 1) * 64 & 0x1fff, room,
                q => Assets.GetAssetU16(Assets.kPredefinedTileData_idx, (0xe52 >> 1) + (q & 1) * 2 + (q >> 1)), PiecesOf(room)?.BlockLook(slot));
            if (s_blockPictures.Count > 64) s_blockPictures.Clear();
            s_blockPictures[(slot, first, room)] = picture = tiles == null ? null : PictureOf(tiles, 2);
        }
        if (picture == null) return false;
        if (pushedblocks_some_index < 3)
            Game.Graphics.DrawWorld(picture, 0, x + BG2HOFS_copy2, y + BG2VOFS_copy2);
        return true;
    }

    // After each frame: the blocks of the room Link is in, where they are now.
    private void FollowBlocks()
    {
        if (s_pieceLooks.Count != 0 && player_is_indoors != 0 && WorldRegistry.Instance.IsPlaying && s_pendingRoom < 0)
            PiecesOf(dungeon_room_index)?.FollowBlocks();
    }

    // ---- Back again ----

    // Link comes into a room: what was cut in it is back, and outdoors. Not from a room of a joined floor to the next: there all stays as it is.
    private void LooseEntered(int room)
    {
        int head = DungBigRoom.Active ? DungBigRoom.Head : -1;
        bool sameFloor = head >= 0 && head == s_looseHead || s_restored;
        s_looseHead = head;
        s_restored = false;
        s_blockPictures.Clear();
        foreach (var (at, looks) in s_pieceLooks)
            if (sameFloor) looks?.BlocksLoaded();
            else looks?.BlocksHome();
        if (s_gone.Count != 0 && !sameFloor)
            foreach (var thing in s_gone.Values.ToArray())
                PutBack(thing);
    }

    // The room's behaviors were written again: not those of what is gone.
    private void LooseGoneIn(int room)
    {
        foreach (var thing in s_gone.Values)
            if (thing.Place.Room == room)
                foreach (var t in thing.Tiles)
                    if (t.Does != null) Does(thing, t.Key, t.After);
    }

    // Link comes into an area: what was cut far from there is back, and in every room.
    internal void AreaEntered()
    {
        s_looseHead = -1;
        bool restored = s_restored;
        s_restored = false;
        if (s_gone.Count == 0 || restored) return;
        foreach (var thing in s_gone.Values.ToArray())
            if (thing.Place.Room >= 0 || Math.Abs(thing.X - Game.Link.X) > 512 || Math.Abs(thing.Y - Game.Link.Y) > 512
                || thing.Place.World != ModWorldRegistry.Instance.Current || thing.Place.Dark != (savegame_is_darkworld != 0))
                PutBack(thing);
    }

    // ---- States ----

    internal sealed record LooseKept(string[] Gone, Dictionary<string, string> Carried, int Head, Dictionary<string, int[]> Blocks);

    internal LooseKept KeepLoose() => s_gone.Count == 0 && s_carried.Count == 0 && s_pieceLooks.Count == 0 ? null
        : new([.. s_gone.Keys], s_carried.ToDictionary(c => c.Key.ToString(), c => c.Value?.Name), s_looseHead,
            s_pieceLooks.Where(p => p.Value?.BlockAt.Length > 0).ToDictionary(p => p.Key.ToString(), p => (int[])p.Value.BlockAt.Clone()));

    internal void PutBackLoose(LooseKept kept)
    {
        foreach (var thing in s_gone.Values.ToArray()) PutBack(thing);
        s_carried.Clear();
        s_lifting = null;
        s_looseHead = kept?.Head ?? -1;
        s_restored = true;
        foreach (var (room, looks) in s_pieceLooks)
            if (kept?.Blocks != null && kept.Blocks.TryGetValue(room.ToString(), out var at)) looks?.PutBlocks(at);
            else looks?.BlocksHome();
        if (kept == null) return;
        var known = new Dictionary<string, LooseThing>();
        foreach (var maps in s_outPictures.Values.Concat(s_roomPictures.Values))
            foreach (var map in maps)
                foreach (var tile in map.Values)
                    if (tile is LookTile { Thing: { } thing }) known[thing.Name] = thing;
        foreach (string name in kept.Gone)
            if (known.TryGetValue(name, out var thing)) Swap(thing, true);
        foreach (var (slot, name) in kept.Carried ?? new())
            if (int.TryParse(slot, out int k) && name != null && known.TryGetValue(name, out var thing) && sprite_type[k] == 0xec && thing.Picture != null)
            {
                s_carried[k] = thing;
                LookAsCarried(k, thing.Picture);
            }
    }
}
