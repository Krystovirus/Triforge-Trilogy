using System;
using System.Collections.Generic;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Api;

// Tiles that have the look of another place: parts of the overworld and of rooms, single pieces of a room, and tiles put anywhere.
public sealed partial class TileRegistry
{
    // By world and side: the look of each 16-pixel tile that has one, by its column and row.
    private readonly Dictionary<(ModWorld World, bool Dark), Dictionary<(int X, int Y), TileLook>> s_looks = new();
    // By room: the look of each 8-pixel tile that has one, the main layer's 4096, then the second's.
    private readonly Dictionary<int, TileLook[]> s_roomLooks = new();
    private readonly Dictionary<int, RoomPieceLooks> s_pieceLooks = new();
    private TileRecolor s_lookPainter;
    private bool s_patched;   // (a patch was put somewhere)

    /// <summary>
    /// The map's 16-pixel tiles of a rectangle shown as another area of the game shows them, whatever the look of the place they
    /// are in: its graphics, its colors, its water moving. They stay the game's tiles: what Link meets there does not change, and
    /// what is left of a bush once cut or of a rock once lifted is shown as in that area too.
    /// <code>
    /// // a pond of the Light World, six tiles by four, as the Dark World shows it (world pixels)
    /// Game.World.Tiles.SetLook(null, 0x700, 0xE00, 6 * 16, 4 * 16, AreaId.Pyramid);
    /// </code>
    /// </summary>
    /// <param name="world">A mod's world; null: the game's overworld.</param>
    /// <param name="x">World pixels, as Game.Link.X.</param>
    /// <param name="y">World pixels, as Game.Link.Y.</param>
    /// <param name="width">In pixels.</param>
    /// <param name="height">In pixels.</param>
    /// <param name="look">An area of the Light World or of the Dark World; null: the look of the place again.</param>
    /// <param name="darkWorld">The Dark World side of the game's overworld.</param>
    public void SetLook(ModWorld world, int x, int y, int width, int height, AreaId? look, bool darkWorld = false) =>
        SetLook(world, x, y, width, height, look is { } area ? TileLook.Of(area) : null, darkWorld);

    /// <summary>
    /// The same with any <see cref="TileLook"/>: an area's graphics in the colors of another, the place's own in other colors...
    /// <code>
    /// // the same pond as it is, in the colors of the Dark World
    /// Game.World.Tiles.SetLook(null, 0x700, 0xE00, 6 * 16, 4 * 16, TileLook.Here.WithColorsOf(TileLook.Of(AreaId.Pyramid)));
    /// </code>
    /// </summary>
    public void SetLook(ModWorld world, int x, int y, int width, int height, TileLook look, bool darkWorld = false)
    {
        var key = (world, world == null && darkWorld);
        if (!s_looks.TryGetValue(key, out var tiles))
        {
            if (look == null) return;
            s_looks[key] = tiles = new();
        }
        for (int ty = y >> 4; ty < y + height + 15 >> 4; ty++)
            for (int tx = x >> 4; tx < x + width + 15 >> 4; tx++)
                if (look != null) tiles[(tx, ty)] = look;
                else tiles.Remove((tx, ty));
        if (tiles.Count == 0)
            s_looks.Remove(key);
        UpdatePainter();
    }

    /// <summary>The area the map's tile at a world pixel is shown as by <see cref="SetLook(ModWorld, int, int, int, int, AreaId?, bool)"/>; null: as its place shows it.</summary>
    public AreaId? LookAt(ModWorld world, int x, int y, bool darkWorld = false) => TileLookAt(world, x, y, darkWorld)?.Area;

    /// <summary>The look the map's tile at a world pixel was given; null: its place's.</summary>
    public TileLook TileLookAt(ModWorld world, int x, int y, bool darkWorld = false) =>
        s_looks.TryGetValue((world, world == null && darkWorld), out var tiles) && tiles.TryGetValue((x >> 4, y >> 4), out var look) ? look : null;

    /// <summary>
    /// A rectangle of a room shown with the graphics, the colors or both of another place: any palette of any palace on any part of it.
    /// The tiles stay the room's: what Link meets there does not change, and a door or a chest in it opens as ever.
    /// <code>
    /// // the left half of a room in the colors of the Ice Palace, the right half with its walls and floors too
    /// var ice = TileLook.Of(RoomId.IcePalace1FEntrance);
    /// Game.World.Tiles.SetLookInRoom(RoomId.Sanctuary, 0, 0, 256, 512, TileLook.Here.WithColorsOf(ice));
    /// Game.World.Tiles.SetLookInRoom(RoomId.Sanctuary, 256, 0, 256, 512, ice);
    /// </code>
    /// </summary>
    /// <param name="room">The room.</param>
    /// <param name="x">The room's pixels (0-511), of its 8-pixel tiles.</param>
    /// <param name="y">The room's pixels (0-511).</param>
    /// <param name="width">In pixels.</param>
    /// <param name="height">In pixels.</param>
    /// <param name="look">Null: the room's own again.</param>
    /// <param name="layer">Only the ground (Ground) or only the layer over it (Upper); null: both.</param>
    public void SetLookInRoom(RoomId room, int x, int y, int width, int height, TileLook look, TileLayer? layer = null)
    {
        foreach (int r in RoomLinks.All((int)room)) SetLookInRoom(r, x, y, width, height, look, layer);
    }
    private void SetLookInRoom(int room, int x, int y, int width, int height, TileLook look, TileLayer? layer)
    {
        if (!s_roomLooks.TryGetValue(room, out var tiles))
        {
            if (look == null) return;
            s_roomLooks[room] = tiles = new TileLook[RoomPieces.Tiles];
        }
        for (int ty = Math.Max(y >> 3, 0); ty < Math.Min(y + height + 7 >> 3, 64); ty++)
            for (int tx = Math.Max(x >> 3, 0); tx < Math.Min(x + width + 7 >> 3, 64); tx++)
            {
                if (layer is null or < TileLayer.Upper) tiles[ty * 64 + tx] = look;
                if (layer is null or >= TileLayer.Upper) tiles[4096 + ty * 64 + tx] = look;
            }
        if (look == null && Array.TrueForAll(tiles, t => t == null))
            s_roomLooks.Remove(room);
        UpdatePainter();
    }

    /// <summary>The look <see cref="SetLookInRoom"/> gave a room's pixel; null: none.</summary>
    public TileLook LookInRoomAt(RoomId room, int x, int y, TileLayer layer = TileLayer.Ground) =>
        (uint)x < 512 && (uint)y < 512 && s_roomLooks.TryGetValue((int)room, out var tiles) ? tiles[(layer >= TileLayer.Upper ? 4096 : 0) + (y >> 3) * 64 + (x >> 3)] : null;

    // ---- Tiles put anywhere ----

    /// <summary>A tile of a patch: made from its look for each picture, so that its water moves and it fades with the place.</summary>
    internal sealed class LookTile : Ppu.ExtBgTile
    {
        public TileLook Look;
        public int Word;
        public bool Behaves;      // what is under it does nothing any more
        public LooseThing Thing;  // the bush, the pot... it is a part of
    }

    /// <summary>
    /// Puts tiles of any place outdoors (<see cref="TilePatch"/>): a palace's floor in a meadow, a house's wall on a cliff. With what they do
    /// there, unless <paramref name="behaves"/> is false: its bushes, rocks and pots can be cut, lifted and thrown (<see cref="TilePatch.SetLoose"/>), and what the map has under it is covered. <see cref="ClearPicture"/> takes them away (<see cref="SetOutdoors(ModWorld, int, int, int, int, TileBehavior?)"/> with null what they do).
    /// </summary>
    /// <param name="world">A mod's world; null: the game's overworld.</param>
    /// <param name="x">World pixels, as Game.Link.X (multiples of 8).</param>
    /// <param name="y">World pixels.</param>
    /// <param name="patch">The tiles.</param>
    /// <param name="layer">The ground, or over it (Upper: under Link; Top: over him).</param>
    /// <param name="behaves">They are walls, water, floors... as in their own place.</param>
    /// <param name="darkWorld">The Dark World side of the game's overworld.</param>
    public void SetPatch(ModWorld world, int x, int y, TilePatch patch, TileLayer layer = TileLayer.Ground, bool behaves = true, bool darkWorld = false)
    {
        ArgumentNullException.ThrowIfNull(patch);
        if (behaves)
            patch.Behave(false, (tx, ty, does) => SetOutdoors(world, x + tx * 8, y + ty * 8, does));
        Put(new(world, darkWorld, -1, false), OutdoorTiles(world, darkWorld), x, y, patch, layer, behaves);
    }

    /// <summary>
    /// Puts tiles of any place in a room: grass and trees, another palace's walls, with what they do there. The bushes, rocks and pots among them can
    /// be cut, lifted and thrown (<see cref="TilePatch.SetLoose"/>). <see cref="ClearPictureInRoom(RoomId, int, int, int, int)"/> takes them away.
    /// <code>
    /// // a piece of the meadow by Link's house, 8 x 6 map tiles, in the middle of a room
    /// var meadow = TilePatch.OfArea(AreaId.LinksHouse, 10, 20, 8, 6);
    /// Game.World.Tiles.SetPatchInRoom(RoomId.Sanctuary, 192, 208, meadow);
    /// </code>
    /// </summary>
    /// <param name="room">The room.</param>
    /// <param name="x">The room's pixels (0-511, multiples of 8).</param>
    /// <param name="y">The room's pixels.</param>
    /// <param name="patch">The tiles.</param>
    /// <param name="layer">The ground, or over it (Upper: under Link; Top: over him).</param>
    /// <param name="behaves">They are walls, water, floors... as in their own place.</param>
    public void SetPatchInRoom(RoomId room, int x, int y, TilePatch patch, TileLayer layer = TileLayer.Ground, bool behaves = true)
    {
        ArgumentNullException.ThrowIfNull(patch);
        foreach (int r in RoomLinks.All((int)room)) SetPatchInRoom(r, x, y, patch, layer, behaves);
    }
    private void SetPatchInRoom(int room, int x, int y, TilePatch patch, TileLayer layer, bool behaves)
    {
        if (behaves)
            patch.Behave(true, (tx, ty, does) =>
            {
                s_ground.Add((room, (x >> 3) + tx, (y >> 3) + ty, layer >= TileLayer.Upper));
                SetNow(room, (x >> 3) + tx, (y >> 3) + ty, does, layer >= TileLayer.Upper);
            });
        Put(new(null, false, room, layer >= TileLayer.Upper), RoomTiles(room), RoomRegistry.Instance.WorldX(room, x), RoomRegistry.Instance.WorldY(room, y), patch, layer, behaves);
    }

    private void Put(LoosePlace place, Dictionary<long, Ppu.ExtBgTile>[] maps, int x, int y, TilePatch patch, TileLayer layer, bool behaves)
    {
        var map = maps[layer >= TileLayer.Upper ? 0 : 1];
        for (int ty = 0; ty < patch.Height; ty++)
            for (int tx = 0; tx < patch.Width; tx++)
                if (patch[tx, ty] is >= 0 and var word)
                    map[Ppu.ExtBgKey((x >> 3) + tx, (y >> 3) + ty)] = NewTile(patch.LookAt(tx, ty), word, layer, behaves);
        if (behaves)
            PutLoose(place, map, x, y, patch, layer);
        s_patched = true;
        UpdatePainter();
    }

    // ---- The pieces of a room with a look of their own (RoomObject.Look) ----

    /// <summary>The pieces' looks in a room, by tile: while the tile is as its piece drew it or as it became, and not what was under it.</summary>
    internal sealed class RoomPieceLooks
    {
        private readonly RoomPieces _pieces = new();
        private readonly Dictionary<int, TileLook> _looks = new();

        public RoomPieceLooks(RoomDefinition d, int openSides)
        {
            ZeldaGame.Dungeon.DrawRoomApart(d.EncodeData(out _, openSides, _looks), d.TileSet, _pieces);
            if (d.Floor1Look != null) _looks[RoomPieces.kFloor1] = d.Floor1Look;
            if (d.Floor2Look != null) _looks[RoomPieces.kFloor2] = d.Floor2Look;
            if (d.LayoutLook != null) _looks[RoomPieces.kLayout] = d.LayoutLook;
            _blocks = d.Blocks.ConvertAll(b => (b.Look, PlaceOf(b.Tile))).ToArray();
            _torches = d.Torches.ConvertAll(t => (t.Look, PlaceOf(t.Tile))).ToArray();
            BlocksHome();
        }

        // The first tile of the word the game keeps for a block or a torch.
        internal static int PlaceOf(int word) => (word & 0x3fff) >> 1 & 0x1fff;

        // The blocks: where each starts, where it is, and the slot it has while Link is in the room (-1: none).
        private readonly (TileLook Look, int Home)[] _blocks, _torches;
        public int[] BlockAt { get; private set; }
        private int[] _slots;

        public void BlocksHome()
        {
            BlockAt = Array.ConvertAll(_blocks, b => b.Home);
            BlocksLoaded();
        }

        public void BlocksLoaded()
        {
            _slots = new int[_blocks.Length];
            Array.Fill(_slots, -1);
        }

        public void PutBlocks(int[] at)
        {
            if (at?.Length == _blocks.Length) BlockAt = at;
            BlocksLoaded();
        }

        // In the room Link is in, after a frame.
        public void FollowBlocks()
        {
            for (int b = 0; b < _blocks.Length; b++)
            {
                if (_blocks[b].Look == null) continue;
                for (int k = 0; _slots[b] < 0 && k < Ram.dung_index_of_torches_start >> 1; k++)
                    if (ObjectSlots.State(k) is 0 or 0xffff && PlaceOf(Ram.Get_dung_object_tilemap_pos(k)) == BlockAt[b]) _slots[b] = k;
                if (_slots[b] >= 0) BlockAt[b] = PlaceOf(Ram.Get_dung_object_tilemap_pos(_slots[b]));
            }
        }

        public TileLook BlockLook(int slot)
        {
            int b = Array.IndexOf(_slots, slot);
            return b < 0 ? null : _blocks[b].Look;
        }

        private static bool IsOver(int tile, int first) => tile >= first && (tile - first) is 0 or 1 or 64 or 65;

        public TileLook At(int tile, int word)
        {
            word &= 0xffff;
            if (_blocks.Length != 0 && IsBlock(word))
                for (int b = 0; b < _blocks.Length; b++)
                    if (_blocks[b].Look != null && IsOver(tile, BlockAt[b])) return _blocks[b].Look;
            if (_torches.Length != 0 && IsTorch(word))
                foreach (var (look, at) in _torches)
                    if (look != null && IsOver(tile, at)) return look;
            int piece = _pieces.Piece[tile];
            if (word != _pieces.Drawn[tile])
                if (word == _pieces.Under[tile]) piece = _pieces.PieceUnder[tile];   // (a pot lifted: the floor)
                else if (piece < 0 || IsBlock(word) || IsTorch(word)) return null;   // (a block or a torch over it: the room's own)
            return _looks.GetValueOrDefault(piece);
        }

        /// <summary>What the pieces drawn with another tile set do, where the room's own set makes something else of them.</summary>
        public void Behave(int tileSet, Action<int, byte, byte> set)
        {
            for (int t = 0; t < RoomPieces.Tiles; t++)
            {
                int word = _pieces.Drawn[t];
                if (_looks.GetValueOrDefault(_pieces.Piece[t]) is { IsHere: false, IsOfArea: false } look
                    && new TileLookOwn(tileSet, word).Does is var own && look.BehaviorOf(word) is { } does && (byte)does != own)
                    set(t, own, (byte)does);
            }
        }

        private readonly record struct TileLookOwn(int TileSet, int Word)
        {
            public byte Does => ZeldaGame.Dungeon.AttributeOf(TileSet, Word & 0x3ff) is var a && a is >= 0x10 and < 0x1c ? (byte)(a | Word >> 14 & 3) : a;
        }

        // the block to push, and the torch out and lit (DrawObjects_PushableBlock, DrawObjects_LightableTorch)
        private static bool IsBlock(int word) => IsOf(0xe52, word);
        private static bool IsTorch(int word) => IsOf(0xec2, word) || IsOf(0xeca, word);

        private static bool IsOf(int at, int word)
        {
            for (int i = 0; i < 4; i++)
                if (Assets.GetAssetU16(Assets.kPredefinedTileData_idx, (at >> 1) + i) == word) return true;
            return false;
        }
    }

    // A room was defined, or taken back.
    internal void PiecesChanged(int room, bool hasLooks)
    {
        s_pieceLooks.Remove(room);
        RoomThings.Forget(room);
        s_tileSets.Remove(room);
        if (hasLooks) s_pieceLooks[room] = null;   // (worked out when it is first shown)
        UpdatePainter();
    }

    internal RoomPieceLooks PiecesOf(int room)
    {
        if (!s_pieceLooks.TryGetValue(room, out var looks))
            return null;
        return looks ?? (s_pieceLooks[room] = new(RoomRegistry.Instance.Get(room), RoomRegistry.Instance.OpenSidesOf(room)));
    }

    private void ApplyPieceBehaviors(int room)
    {
        if (PiecesOf(room) is { } looks)
            looks.Behave(RoomRegistry.Instance.Get(room).TileSet, (tile, own, does) =>
            {
                if (Ram.Get_dung_bg2_attr_table(tile) == own) Ram.Set_dung_bg2_attr_table(tile, does);
            });
    }

    // ---- The picture ----

    private void UpdatePainter()
    {
        LooseThings.Here = s_looks.Count != 0 || s_roomLooks.Count != 0 || s_pieceLooks.Count != 0 || s_patched || HasEdits ? this : null;
        if (s_looks.Count == 0 && s_roomLooks.Count == 0 && s_pieceLooks.Count == 0 && !s_patched && !HasEdits)
        {
            s_lookPainter?.Remove();
            s_lookPainter = null;
        }
        else if (s_lookPainter == null)
        {
            s_lookPainter = new TileRecolor(null, PaintLook, null) { IsMeantFor = IsLookedAt };
            s_recolors.Insert(0, s_lookPainter);   // (the mods' other colors come after: on what the look shows)
        }
    }

    // Some layer of the place may have a look at a world pixel.
    private bool IsLookedAt(int x, int y)
    {
        if (s_patched && ZeldaRtl.Env.ppu.extBgTiles is { } put)
        {
            long key = Ppu.ExtBgKey(x >> 3, y >> 3);
            if (put[1].TryGetValue(key, out var tile) && tile is LookTile || put[0].TryGetValue(key, out tile) && tile is LookTile)
                return true;
        }
        if (Ram.player_is_indoors == 0)
            return s_mapEdits.Count != 0 || LookHere(x, y) != null;
        if (s_roomEdits.Count != 0)
            return true;
        if (s_roomLooks.Count == 0 && s_pieceLooks.Count == 0)
            return false;
        int room = RoomAt(x, y);
        return s_pieceLooks.ContainsKey(room) || s_roomLooks.TryGetValue(room, out var looks) && RoomTileAt(room, x, y) is >= 0 and var t && (looks[t] != null || looks[4096 + t] != null);
    }

    private TileLook LookHere(int x, int y)
    {
        var world = ModWorldRegistry.Instance.Current;
        return s_looks.TryGetValue((world, world == null && Ram.savegame_is_darkworld != 0), out var tiles) && tiles.TryGetValue((x >> 4, y >> 4), out var look) ? look : null;
    }

    private static int RoomTileAt(int room, int x, int y)
    {
        int tx = x - RoomRegistry.Instance.WorldX(room, 0) >> 3, ty = y - RoomRegistry.Instance.WorldY(room, 0) >> 3;
        return (uint)tx < 64 && (uint)ty < 64 ? ty * 64 + tx : -1;
    }

    private TileLook LookIndoors(ShownTile shown)
    {
        int room = (int)shown.Room.Value, tile = RoomTileAt(room, shown.X, shown.Y);
        if (tile < 0) return null;
        if (shown.Layer >= TileLayer.Upper) tile += 4096;
        return s_roomLooks.TryGetValue(room, out var looks) && looks[tile] is { } look ? look : PiecesOf(room)?.At(tile, shown.Read.Entry) ?? EditIndoors(room, shown.Read.Entry);
    }

    // A block, a torch or a chest of the room over a mod's ground: what the game has there.
    private (TileLook Look, int Word)? StandsOver(ShownTile shown)
    {
        if (shown.Room is not { } r || shown.Layer >= TileLayer.Upper || (int)r != Ram.dungeon_room_index || RoomTileAt((int)r, shown.X, shown.Y) is not (>= 0 and var tile))
            return null;
        if (!RoomThings.StandsOn(tile))
            return null;
        int word = BitConverter.ToUInt16(Ram.g_ram, Ram.dung_bg2_offset + tile * 2);
        return (PiecesOf((int)r)?.At(tile, word) ?? EditIndoors((int)r, word) ?? TileLook.Here, word);
    }

    // The game's own tile there now (as painted, or what is left of it), or a patch's, with the look's graphics and colors.
    private void PaintLook(ShownTile shown)
    {
        TileLook look, over = null;   // (over: a look of the place's own graphics, on a tile a mod changed)
        int word;
        if (shown.Read.Placed is LookTile && StandsOver(shown) is { } stands)
        {
            (look, word) = stands;
            Array.Fill(s_before, (ushort)1);
        }
        else if (shown.Read.Placed is LookTile put)
        {
            (look, word) = (put.Look, put.Word);
            shown.FadesWithPlace = true;
            Array.Fill(s_before, (ushort)1);   // (all of it is new)
        }
        else if (shown.Room == null && !shown.IsOverlay && ((over = LookHere(shown.X, shown.Y)) is null || over.KeepsTiles) && EditOutdoors(shown) is { } edit)
            (look, word) = edit;
        else if (shown.IsOverlay || shown.Read.Entry < 0 || (look = shown.Room != null ? LookIndoors(shown) : LookHere(shown.X, shown.Y)) is null)
            return;
        else
        {
            word = shown.Read.Entry;
            over = null;
            if (shown.Room is { } room && look.KeepsTiles && !shown.IsOverlay && EditIndoors((int)room, word) is { } changedTile && changedTile != look)
                (over, look) = (look, changedTile);
        }
        int frame = (Ram.animated_tile_data_src - 0xa680) / 0x400;   // (the picture of the water the game copied last)
        if (look.IsHere && look.IsOnlyOwn && !look.IsOwn(word))
            return;   // (another tile than those it draws)
        var square = look.Square(word, frame is 1 or 2 ? frame : 0, shown);
        ushort ground = look.Ground;
        if (over != null) ground = over.Tint(ground != 0 ? ground : shown.BehindColor);
        bool isGround = shown.Layer < TileLayer.Upper;
        // (where the map shows a picture behind its ground, the tile's own ground is drawn with it; over Link: what is behind.
        // In a room nothing is behind: an area's ground is drawn with its tiles)
        bool filled = ground != 0 && isGround && (shown.Room != null ? look.IsOfArea : shown.BehindColor == 0 && !shown.Read.High);
        bool changed = shown.FadesWithPlace || ground != 0 && shown.BehindColor != 0 && shown.BehindColor != ground;
        for (int i = 0; i < square.Length; i++)
        {
            ushort color = square[i] == 0 && filled ? ground : over != null ? over.Tint(square[i]) : square[i];
            changed |= shown.Read.Wanted[i] != color;
            shown.Read.Wanted[i] = color;
        }
        if (!changed)
            return;
        if (shown.BehindColor != 0 && ground != 0)
            (shown.BehindColor, shown.BehindAt) = (ground, ulong.MaxValue);
        shown.Changed = true;
    }
}
