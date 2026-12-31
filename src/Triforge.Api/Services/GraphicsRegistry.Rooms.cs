using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Assets;

namespace Triforge.Api;

/// <summary>An object as its room's look draws it: its 8-px tiles relative to the object's own tile (X0, Y0, W x H),
/// the picture (W*8 x H*8, see-through where it shows the room's bare floor or nothing), the tiles it draws and the
/// ones Link cannot walk on there (the room's tile attributes).</summary>
public sealed class RoomObjectPicture
{
    internal RoomObjectPicture() { }

    /// <summary>Its top left tile from the object's place, x.</summary>
    public int X0;
    /// <summary>Its top left tile from the object's place, y.</summary>
    public int Y0;
    /// <summary>Its width, in 8 x 8 tiles.</summary>
    public int W;
    /// <summary>Its height, in 8 x 8 tiles.</summary>
    public int H;
    /// <summary>The picture.</summary>
    public ModImage Image;
    /// <summary>The picture's pixels (0xAABBGGRR, row after row).</summary>
    public uint[] Rgba;   // the picture's pixels (0xAABBGGRR, row after row)
    /// <summary>The 8 x 8 tiles drawn (by tile, from X0, Y0).</summary>
    public bool[,] Drawn;
    /// <summary>The tiles Link cannot walk on.</summary>
    public bool[,] Solid;
    /// <summary>Nothing drawn.</summary>
    public bool IsEmpty => W == 0;
}

// The dungeon twin of Game.Graphics - one of the game's room objects drawn as it looks in
// one of the game's rooms (its tile set's graphics, its palette, its floor), whatever room is loaded now, as a picture
// to put elsewhere (Game.World.Tiles.SetPictureInRoom): an object of another dungeon in a mod's room, in its own
// colors. The game draws the object with its own routines into tilemaps apart (its memory put back after), the pixels
// come from that room's graphics and colors made in arrays of their own (as InitializeTilesets and
// Palette_Load_DungeonSet load them, the main tile set of entrance 9's). Made once, from the player's game data.
public sealed partial class GraphicsRegistry
{
    private const int At = 24;   // the tile the object is drawn at
    private readonly Dictionary<int, (ushort[] vram, ushort[] cgram)> s_looks = new();
    private readonly Dictionary<int, (ushort[] main, ushort[] upper, byte[] attr)> s_bare = new();
    private readonly Dictionary<(int, int, int, int, int, int), RoomObjectPicture> s_objects = new();

    /// <summary>
    /// Room object <paramref name="obj"/> (what it is and how far it stretches; its place is not used) drawn on layer
    /// <paramref name="layer"/> (0 the main one, 1 the second) of game room <paramref name="room"/>'s look.
    /// </summary>
    public RoomObjectPicture Object(RoomId room, RoomObject obj, int layer = 0) => obj.Family switch
    {
        RoomObjectFamily.Stretchable => Object((int)room, 1, (int)obj.StretchableId!.Value, obj.SizeX, obj.SizeY, layer),
        RoomObjectFamily.Single => Object((int)room, 2, (int)obj.SingleId!.Value, 0, 0, layer),
        _ => Object((int)room, 3, (int)obj.SpecialId!.Value, 0, 0, layer),
    };

    /// <summary>Stretchable object <paramref name="id"/>, stretched <paramref name="sizeX"/> x <paramref name="sizeY"/>
    /// (0-3 each way), drawn on layer <paramref name="layer"/> (0 the main one, 1 the second) of game room
    /// <paramref name="room"/>'s look.</summary>
    public RoomObjectPicture Object(RoomId room, RoomObjectId id, int sizeX = 0, int sizeY = 0, int layer = 0) =>
        Object((int)room, 1, (int)id, sizeX, sizeY, layer);

    /// <summary>Single piece <paramref name="id"/> drawn on layer <paramref name="layer"/> (0 the main one, 1 the second)
    /// of game room <paramref name="room"/>'s look.</summary>
    public RoomObjectPicture Object(RoomId room, RoomSingleObject id, int layer = 0) => Object((int)room, 2, (int)id, 0, 0, layer);

    /// <summary>Special object <paramref name="id"/> (chests, pots, stairs...) drawn on layer <paramref name="layer"/>
    /// (0 the main one, 1 the second) of game room <paramref name="room"/>'s look.</summary>
    public RoomObjectPicture Object(RoomId room, RoomSpecialObject id, int layer = 0) => Object((int)room, 3, (int)id, 0, 0, layer);

    /// <summary>
    /// A part of a game room as the game's data draws it, whatever is loaded now: its floor, its walls and its objects, no
    /// sprite. In 8 x 8 tiles from the room's top left (a room: 64 x 64).
    /// </summary>
    public ModImage RoomPicture(RoomId room, int x, int y, int width, int height)
    {
        return RoomDrawing(room).Picture(x, y, width, height);
    }

    /// <summary>
    /// A room drawn from <paramref name="definition"/> as the game would draw it, whatever is loaded now: its tiles, what they do and their
    /// pictures. The definition is a room's (<see cref="Room.Definition"/>, <see cref="Room.Original"/>), changed or not, or one made by the mod.
    /// </summary>
    public RoomDrawing RoomDrawing(RoomDefinition definition)
    {
        var loose = new List<ZeldaGame.RoomPieces.Loose>();
        return new(ZeldaGame.Dungeon.DrawRoomApart(definition.EncodeData(out _), definition.TileSet, null, loose), Look(definition), definition.HasLooks ? new(definition, 0) : null,
            TileLook.SourceOf(definition, GetAssetU8(kEntranceData_blockset_idx, 9))) { Loose = loose };
    }

    /// <summary>A game room drawn as the game's data has it, whatever is loaded now.</summary>
    public RoomDrawing RoomDrawing(RoomId room) => RoomDrawing(RoomRegistry.Instance.Original((int)room));

    // the GD Editor's form: family 1 stretchable, 2 single pieces, 3 special
    internal RoomObjectPicture Object(RoomId room, int family, int id, int sx = 0, int sy = 0, int layer = 0) => Object((int)room, family, id, sx, sy, layer);
    internal RoomObjectPicture Object(int room, int family, int id, int sx = 0, int sy = 0, int layer = 0, TileLook art = null)
    {
        if (family != 1) { sx = 0; sy = 0; }
        var key = (room, family, id, sx, sy, layer);
        if (art==null && s_objects.TryGetValue(key, out var known))
            return known;
        var result = Drawn(room, d => d.Objects[Math.Min(layer, 1)].Add(family switch
        {
            1 => RoomObject.Make(id, At, At, sx, sy),
            2 => RoomObject.MakeHigh(id, At, At),
            _ => RoomObject.MakeExtended(id, At, At),
        }), At, At,art);
        if(art==null)s_objects[key]=result;
        return result;
    }

    /// <summary>
    /// (The map editor's door pictures.) Door type <paramref name="type"/> as the game draws it in a wall of side
    /// <paramref name="side"/> (0 top, 1 bottom, 2 left, 3 right) of game room <paramref name="room"/>'s look, at its
    /// place <paramref name="position"/> (0-11): its tiles from the door place's top left tile.
    /// </summary>
    internal RoomObjectPicture Door(int room, int type, int side, int position = 1)
    {
        var key = (room, -1 - side, type, position, 0, 0);
        if (s_objects.TryGetValue(key, out var known))
            return known;
        int t = Triforge.ZeldaGame.Dungeon.DoorPlace(side & 3, position) / 2;
        return s_objects[key] = Drawn(room, d => d.Doors[0].Add(new RoomDoor((byte)(side & 3 | (position & 15) << 4), (byte)type)), t % 64, t / 64);
    }

    // the rooms whose look is not the one of the game's data: changed or made in the map editor
    private readonly Dictionary<int, (RoomDefinition Room, int MainSet)> s_roomLooks = new();

    internal void ForgetRoomPreviews()
    {
        s_roomLooks.Clear();
        s_bare.Clear();
        ForgetColors();
    }

    /// <summary>
    /// (The map editor's.) Room <paramref name="room"/> has this look from now on for <see cref="Object(int, int, int, int, int, int)"/>
    /// and <see cref="Door"/>: its header's colors and tile set, its floor (0-15). True when it changed: what was drawn in
    /// the look before is forgotten.
    /// </summary>
    internal bool UseLook(int room, byte[] header, int floor, int? mainSet = null)
    {
        var now = RoomRegistry.Instance.Empty();
        header.AsSpan(0, Math.Min(header.Length, now.Header.Length)).CopyTo(now.Header);
        now.Floor1 = floor;
        int main = mainSet ?? TileLook.MainSetOf(room);
        if (s_roomLooks.TryGetValue(room, out var was) && was.MainSet == main &&
            was.Room.Floor1 == now.Floor1 && was.Room.Header.AsSpan().SequenceEqual(now.Header))
            return false;
        s_roomLooks[room] = (now, main);
        s_bare.Remove(room);
        foreach (var key in new List<(int, int, int, int, int, int)>(s_objects.Keys))
            if (key.Item1 == room) s_objects.Remove(key);
        return true;
    }

    // what a change of the bare look draws (tiles from (atX, atY))
    private RoomObjectPicture Drawn(int room, Action<RoomDefinition> add, int atX, int atY, TileLook art=null)
    {
        // The header chooses the extra sheets. Shared tiles come from the entrance.
        var (look, mainSet) = s_roomLooks.TryGetValue(room, out var preview)
            ? preview : (RoomRegistry.Instance.Original(room), TileLook.MainSetOf(room));
        if (!s_bare.TryGetValue(room, out var bare))
            s_bare[room] = bare = Draw(Bare(look));
        var d = Bare(look);
        add(d);
        var now = Draw(d);
        var (vram, cg) = Look(look.TileSet, look.Palette, mainSet);
        int x0 = 64, y0 = 64, x1 = -1, y1 = -1;
        var drawn = new bool[64, 64];
        var solid = new bool[64, 64];
        for (int t = 0; t < 4096; t++)
        {
            int x = t & 63, y = t >> 6;
            drawn[x, y] = now.main[t] != bare.main[t] || now.upper[t] != bare.upper[t];
            solid[x, y] = now.attr[t] != bare.attr[t] && !Walkable(now.attr[t]);
            if (!drawn[x, y] && !solid[x, y]) continue;
            x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y);
        }
        var p = new RoomObjectPicture();
        if (x1 < 0)
        {
            p.Drawn = new bool[0, 0]; p.Solid = new bool[0, 0];
            return p;
        }
        p.X0 = x0 - atX; p.Y0 = y0 - atY; p.W = x1 - x0 + 1; p.H = y1 - y0 + 1;
        p.Drawn = new bool[p.W, p.H];
        p.Solid = new bool[p.W, p.H];
        var px = new uint[p.W * 8 * p.H * 8];
        var tile = new uint[64];
        var floor = new uint[64];
        for (int y = 0; y < p.H; y++)
            for (int x = 0; x < p.W; x++)
            {
                int t = (y0 + y) * 64 + x0 + x;
                p.Solid[x, y] = solid[x0 + x, y0 + y];
                if (!drawn[x0 + x, y0 + y]) continue;
                p.Drawn[x, y] = true;
                // layer 2 over the main one (the second layer shown on top), as the tool shows it; the pixels the room's
                // bare floor shows the same left out (no square of the home's floor round the object)
                Array.Clear(tile); Array.Clear(floor);
                if(art!=null && now.main[t]!=bare.main[t])art.DrawTile(now.main[t],tile);
                else Char(vram, cg, now.main[t], tile);
                if(art!=null && now.upper[t]!=bare.upper[t])art.DrawTile(now.upper[t],tile);
                else Char(vram, cg, now.upper[t], tile);
                Char(vram, cg, bare.main[t], floor);
                Char(vram, cg, bare.upper[t], floor);
                for (int py = 0; py < 8; py++)
                    for (int qx = 0; qx < 8; qx++)
                    {
                        uint c = tile[py * 8 + qx];
                        if (c == floor[py * 8 + qx]) c = 0;
                        px[(y * 8 + py) * p.W * 8 + x * 8 + qx] = c;
                    }
            }
        p.Rgba = px;
        p.Image = new ModImage(p.W * 8, p.H * 8, px);
        return p;
    }

    private bool Walkable(byte attr) => attr is 0x00 or 0x09 or 0x22 or (>= 0x1d and <= 0x1f);   // floor, shallow water, steps

    // the look of a room alone: its header and floors, layout 7, nothing in it, its layer 2's floor empty (14)
    private RoomDefinition Bare(RoomDefinition look)
    {
        var d = RoomRegistry.Instance.Empty();
        look.Header.CopyTo(d.Header, 0);
        d.Layout = RoomLayout.OneRoom;
        d.Floor1 = look.Floor1;
        d.Floor2 = 14;
        return d;
    }

    private (ushort[] main, ushort[] upper, byte[] attr) Draw(RoomDefinition d) =>
        Triforge.ZeldaGame.Dungeon.DrawRoomApart(d.EncodeData(out _), d.TileSet);

    // an 8-px tile of a tilemap word into 8 x 8 pixels (its color 0 left as it was)
    private void Char(ushort[] vram, ushort[] cg, ushort w, uint[] into) => Char(vram, cg, w, into, 0, 8);

    // the same into a larger picture: from pixel at, rows stride apart
    internal static void Char(ushort[] vram, ushort[] cg, ushort w, uint[] into, int at, int stride)
    {
        int ch = w & 0x3ff, pal = w >> 10 & 7;
        bool h = (w & 0x4000) != 0, v = (w & 0x8000) != 0;
        for (int y = 0; y < 8; y++)
        {
            int row = v ? 7 - y : y;
            ushort p01 = vram[(0x2000 + ch * 16 + row) & 0x7fff], p23 = vram[(0x2000 + ch * 16 + 8 + row) & 0x7fff];
            for (int x = 0; x < 8; x++)
            {
                int bit = h ? x : 7 - x;
                int i = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                if (i != 0) into[at + y * stride + x] = Rgba(cg[pal * 16 + i]);
            }
        }
    }

    /// <summary>The background graphics game room <paramref name="room"/> loads (its video memory's words).</summary>
    internal ushort[] BackgroundVram(int room) => Look(RoomRegistry.Instance.Original(room)).vram;

    /// <summary>The colors game room <paramref name="room"/> loads (its palette's).</summary>
    internal ushort[] BackgroundCgram(int room) => Look(RoomRegistry.Instance.Original(room)).cgram;

    // A room's background graphics (InitializeTilesets with entrance 9's main tile set and the header's aux one, the
    // animated tiles' first frame as DecompressAnimatedDungeonTiles and the NMI put them) and colors
    // (Palette_Load_HUD, Palette_Load_DungeonSet), in arrays of their own.
    private (ushort[] vram, ushort[] cgram) Look(RoomDefinition look) => Look(look.TileSet, look.Palette, GetAssetU8(kEntranceData_blockset_idx, 9));
    private (ushort[] vram, ushort[] cgram) Look(int tileSet, int palette, int mti)
    {
        int lookKey = mti << 16 | tileSet << 8 | palette;
        if (s_looks.TryGetValue(lookKey, out var known))
            return known;
        var vram = new ushort[0x8000];
        var tmp = new byte[0x1000];
        int ati = tileSet;
        int Aux(int i) => LoadGfx.kAuxTilesets[ati, i] != 0 ? LoadGfx.kAuxTilesets[ati, i] : LoadGfx.kMainTilesets[mti, 3 + i];
        (int ofs, int pack, int slot)[] sheets =
        {
            (0x2000, LoadGfx.kMainTilesets[mti, 0], 7), (0x2400, LoadGfx.kMainTilesets[mti, 1], 6), (0x2800, LoadGfx.kMainTilesets[mti, 2], 5),
            (0x2c00, Aux(0), 4), (0x3000, Aux(1), 3), (0x3400, Aux(2), 2), (0x3800, Aux(3), 1), (0x3c00, LoadGfx.kMainTilesets[mti, 7], 0),
        };
        foreach (var (ofs, pack, slot) in sheets)
        {
            Array.Clear(tmp);
            LoadGfx.Decomp_bg(tmp, 0, pack);
            ThreeToFour(vram, ofs, tmp, mti >= 0x20 ? slot == 7 || slot == 2 || slot == 3 || slot == 4 : slot >= 4);
        }
        var ram = (byte[])Ram.g_ram.Clone();
        try
        {
            LoadGfx.DecompressAnimatedDungeonTiles(Triforge.ZeldaGame.Dungeon.kDungAnimatedTiles[mti]);
            for (int i = 0; i < 0x200; i++) vram[0x3b00 + i] = (ushort)(Ram.g_ram[0xa680 + i * 2] | Ram.g_ram[0xa680 + i * 2 + 1] << 8);
            var moving = s_roomMoving[mti] = new ushort[0x600];
            Buffer.BlockCopy(Ram.g_ram, 0xa680, moving, 0, 0xc00);
        }
        finally { Array.Copy(ram, Ram.g_ram, ram.Length); }
        var cg = new ushort[256];
        for (int r = 0; r < 2; r++)
            for (int i = 0; i < 16; i++)
                cg[r * 16 + i] = GetAssetU16(kHudPalData_idx, r * 16 + i);
        int src = (Triforge.ZeldaGame.Dungeon.MainPaletteOf(palette) >> 1) * 90;
        for (int r = 0; r < 6; r++, src += 15)
            for (int i = 0; i < 15; i++)
                cg[(2 + r) * 16 + 1 + i] = GetAssetU16(kPalette_DungBgMain_idx, src + i);
        cg[0] = 0;
        return s_looks[lookKey] = (vram, cg);
    }
}
