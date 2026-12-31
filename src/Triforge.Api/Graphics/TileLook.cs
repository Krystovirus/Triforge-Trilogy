using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Triforge.Modding;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Assets;

namespace Triforge.Api;

/// <summary>
/// The look of a place: the graphics its scenery is drawn with, and its colors. Any area's or room's can be given to tiles of any other
/// place, indoors and outdoors, and the graphics of one be mixed with the colors of another:
/// <see cref="TileRegistry.SetLookInRoom"/> (a part of a room), <see cref="RoomObject.Look"/> and <see cref="RoomDoor.Look"/> (one piece of
/// it), <see cref="TileRegistry.SetPatchInRoom"/> (any tiles anywhere). It never changes: each <c>With</c> gives another one.
/// <code>
/// var ice = TileLook.Of(RoomId.IcePalace1FEntrance);
/// var iceInGold = ice.WithColorsOf(TileLook.Dungeon(tileSet: 4, palette: 9));   // its walls, another palace's palette
/// var here = TileLook.Here.WithColorsOf(ice);                                   // the place's own tiles in the ice's colors
/// </code>
/// </summary>
public sealed class TileLook : IEquatable<TileLook>
{
    internal enum Kind : byte { Here, Area, Dungeon }

    // Where graphics or colors come from: an area (A), or a tile set, a palette and the main set of an entrance (A, B, C).
    internal readonly record struct Source(Kind Kind, byte A, byte B, byte C)
    {
        public override string ToString() => Kind switch
        {
            Kind.Area => $"area {A:x2}",
            Kind.Dungeon => $"dungeon {A:x2} {B:x2} {C:x2}",
            _ => "here",
        };
    }

    internal readonly Source Graphics, Colors;
    private readonly sbyte _row = -1;
    private readonly Func<uint, uint> _color;

    private static int s_version;
    private int _version;
    private readonly Dictionary<int, ushort[]> _squares = new();

    // Tiles of its own, by number (null: none).
    private sealed record Own(ushort[][] Frames, int FrameTime, TileBehavior? Does);
    private readonly Dictionary<int, Own> _own;

    private TileLook(Source graphics, Source colors, int row, Func<uint, uint> color, Dictionary<int, Own> own = null) =>
        (Graphics, Colors, _row, _color, _own) = (graphics, colors, (sbyte)row, color, own);

    /// <summary>The look the place has by itself: a start for <see cref="WithColorsOf"/>, <see cref="WithPalette"/> and <see cref="WithColors"/>.</summary>
    public static TileLook Here { get; } = new(default, default, -1, null);

    /// <summary>An area's of the Light World or of the Dark World.</summary>
    public static TileLook Of(AreaId area) => (uint)area < 0x80
        ? new(new(Kind.Area, (byte)area, 0, 0), new(Kind.Area, (byte)area, 0, 0), -1, null)
        : throw new ArgumentOutOfRangeException(nameof(area), $"{area}: only the areas of the Light World and of the Dark World have a look to give");

    /// <summary>A room's: one of the game's as its data has it, or a mod's as it is defined now.</summary>
    public static TileLook Of(RoomId room)
    {
        var rooms = RoomRegistry.Instance;
        return Of(rooms.IsNewRoomId((int)room) ? rooms.Get((int)room) : rooms.Original((int)room), MainSetOf((int)room));
    }

    /// <summary>The one a room of this definition has (its <see cref="RoomDefinition.TileSet"/> and <see cref="RoomDefinition.Palette"/>).</summary>
    /// <param name="definition">The room.</param>
    /// <param name="mainSet">The graphics all rooms of a palace share, 0-20 (<see cref="MainSetOf"/>).</param>
    public static TileLook Of(RoomDefinition definition, int mainSet = 0)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return Dungeon(definition.TileSet, definition.Palette, mainSet);
    }

    /// <summary>
    /// Any tile set of the rooms with any of their palettes, by the numbers rooms have them in (<see cref="RoomDefinition.TileSet"/>,
    /// <see cref="RoomDefinition.Palette"/>), whether a room of the game mixes them so or not.
    /// </summary>
    /// <param name="tileSet">0 to <see cref="TileSets"/> - 1.</param>
    /// <param name="palette">0 to <see cref="Palettes"/> - 1.</param>
    /// <param name="mainSet">The graphics all rooms of a palace share, 0-20 (<see cref="MainSetOf"/>).</param>
    public static TileLook Dungeon(int tileSet, int palette, int mainSet = 0)
    {
        if ((uint)tileSet >= TileSets) throw new ArgumentOutOfRangeException(nameof(tileSet), $"{tileSet}: 0 to {TileSets - 1}");
        if ((uint)palette >= Palettes) throw new ArgumentOutOfRangeException(nameof(palette), $"{palette}: 0 to {Palettes - 1}");
        if ((uint)mainSet > 20) throw new ArgumentOutOfRangeException(nameof(mainSet), $"{mainSet}: 0 to 20");
        var source = new Source(Kind.Dungeon, (byte)tileSet, (byte)palette, (byte)mainSet);
        return new(source, source, -1, null);
    }

    /// <summary>How many tile sets the rooms have to choose from.</summary>
    public static int TileSets => (int)g_asset_sizes[kDungAttrsForTile_Offs_idx] / 2;
    /// <summary>How many palettes the rooms have to choose from.</summary>
    public static int Palettes => ZeldaGame.Dungeon.PaletteCount;

    /// <summary>The graphics a room shares with its whole palace: those of the entrance that leads into it (0-20).</summary>
    public static int MainSetOf(RoomId room) => MainSetOf((int)room);
    internal static int MainSetOf(int room)
    {
        int entrance = RoomArrival.EntranceLike(room);
        if (entrance < 0 && RoomBook.IsMade(room) && RoomBook.DungeonOf(room) == null) entrance = (int)EntranceId.LinksHouse;   // (a house made: RoomArrival.MakeFor)
        int set = GetAssetU8(kEntranceData_blockset_idx, entrance >= 0 && entrance < (int)g_asset_sizes[kEntranceData_blockset_idx] ? entrance : 9);
        return set <= 20 ? set : 0;
    }

    /// <summary>The same graphics in the colors of another place.</summary>
    public TileLook WithColorsOf(TileLook other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new(Graphics, other.Colors, other._row >= 0 ? other._row : _row, other._color ?? _color, _own);
    }

    /// <summary>All of it in one of the eight palettes of its colors (0-7; the scenery's are 2 to 7), whichever the tiles ask for; null: the one each asks for.</summary>
    public TileLook WithPalette(int? palette) => palette is null or >= 0 and < 8 ? new(Graphics, Colors, palette ?? -1, _color, _own)
        : throw new ArgumentOutOfRangeException(nameof(palette), $"{palette}: 0 to 7");

    /// <summary>
    /// Its colors changed one by one: a color (0xAABBGGRR) in, the one to show out; alpha 0: not drawn. Asked once for each color of a
    /// tile. Null: as they are. Such a look can't be written as text (<see cref="ToString"/> leaves the change out).
    /// </summary>
    public TileLook WithColors(Func<uint, uint> color) => new(Graphics, Colors, _row, color, _own);

    /// <summary>The first number no tile of the game has (<see cref="WithTile"/>): 512 to 1023 are free for new ones.</summary>
    public const int FirstFreeTile = 512;

    /// <summary>
    /// The same look with one of its tiles drawn another way, or with a new one: this look alone, the game's own stays. Where the look is given
    /// (<see cref="TileRegistry.SetLookInRoom"/>, <see cref="RoomObject.Look"/>...) every tile of that number changes; at a number from
    /// <see cref="FirstFreeTile"/> it is a tile more, to lay in a <see cref="TilePatch"/>.
    /// <code>
    /// // a copy of a tile, a little changed, beside the one it was made from
    /// var look = TileLook.Of(RoomId.Sanctuary);
    /// var picture = look.TilePicture(0x41 | 2 &lt;&lt; 10);
    /// var pixels = picture.GetPixels();
    /// pixels[27] = 0xff2020e0;
    /// var mine = look.WithTile(TileLook.FirstFreeTile, new ModImage(8, 8, pixels), TileBehavior.Solid);
    /// </code>
    /// </summary>
    /// <param name="number">Which tile, 0-1023.</param>
    /// <param name="picture">8 x 8 pixels in any colors; one of several frames moves. See-through pixels show what is behind.</param>
    /// <param name="behavior">What it does; null: what the tile of that number does, a new one: a floor.</param>
    /// <param name="frameTime">Game frames each frame of the picture shows.</param>
    public TileLook WithTile(int number, ModImage picture, TileBehavior? behavior = null, int frameTime = 8)
    {
        ArgumentNullException.ThrowIfNull(picture);
        if ((uint)number >= 1024) throw new ArgumentOutOfRangeException(nameof(number), $"{number}: 0 to 1023");
        if (picture.FrameWidth != 8 || picture.FrameHeight != 8) throw new ArgumentException($"{picture.FrameWidth} x {picture.FrameHeight}: a tile is 8 x 8", nameof(picture));
        var frames = new ushort[Math.Max(1, picture.FrameCount)][];
        for (int f = 0; f < frames.Length; f++) frames[f] = Cut(picture, f, 0, 0);
        return WithOwn([(number, new Own(frames, Math.Max(1, frameTime), behavior))]);
    }

    /// <summary>The same look with one tile in other colors: a color (0xAABBGGRR) in, the one to show out. Its picture need not be drawn again.</summary>
    /// <param name="word">Which tile, as the console writes one: its number (bits 0-9) and the palette to start from (10-12).</param>
    /// <param name="color">Asked for each of its pixels; alpha 0: not drawn.</param>
    /// <param name="asNumber">The number it gets, to keep the first as it is (<see cref="FirstFreeTile"/> and up); null: its own.</param>
    public TileLook WithTileColors(int word, Func<uint, uint> color, int? asNumber = null)
    {
        ArgumentNullException.ThrowIfNull(color);
        var picture = TilePicture(word) ?? throw new InvalidOperationException("the tiles of Here are the place's: take TileLook.Of(...)");
        var px = Array.ConvertAll(picture.GetPixels(), c => c >> 24 == 0 ? c : color(c));
        return WithTile(asNumber ?? word & 0x3ff, new ModImage(8, 8, px), BehaviorOf(word & 0x3ff));
    }

    /// <summary>One of its tiles as a picture of 8 x 8 pixels, to change (<see cref="WithTile"/>); null for <see cref="Here"/> and what takes its colors from there.</summary>
    /// <param name="word">Its number (bits 0-9), its palette (10-12), how it is turned (14, 15).</param>
    public ModImage TilePicture(int word)
    {
        if (_own?.ContainsKey(word & 0x3ff) != true && (IsHere || Colors.Kind == Kind.Here)) return null;
        var px = new uint[64];
        DrawTile(word, px, 0, 8);
        return new ModImage(8, 8, px);
    }

    // New tiles from a picture, by rows (TilePatch.OfPicture).
    internal static ushort[] Cut(ModImage picture, int frame, int x, int y)
    {
        picture.FrameOrigin(frame, out int sx, out int sy);
        var px = new ushort[64];
        for (int r = 0; r < 8; r++)
            Array.Copy(picture.Pixels.Pixels, (sy + y + r) * picture.Pixels.Width + sx + x, px, r * 8, 8);
        return px;
    }

    internal TileLook WithNew(IEnumerable<(int Number, ushort[][] Frames)> tiles, TileBehavior? does, int frameTime) =>
        WithOwn(tiles.Select(t => (t.Number, new Own(t.Frames, frameTime, does))));

    private TileLook WithOwn(IEnumerable<(int, Own)> tiles)
    {
        var own = _own == null ? new Dictionary<int, Own>() : new(_own);
        foreach (var (number, tile) in tiles) own[number] = tile;
        return new(Graphics, Colors, _row, _color, own);
    }

    // It keeps the place's own graphics: a tile the mod changed there is still that tile, in this look's colors.
    internal bool KeepsTiles => Graphics.Kind == Kind.Here;
    internal ushort Tint(ushort color) => color == 0 ? color : Changed(color);

    internal bool IsOnlyOwn => _own != null && _row < 0 && _color == null && Colors.Kind == Kind.Here;

    // It has a drawing for that tile (Here: what else is as it is).
    internal bool IsOwn(int word) => _own != null && _own.ContainsKey(word & 0x3ff);

    /// <summary>The area it is, when it is one's own look and nothing else.</summary>
    public AreaId? Area => Graphics.Kind == Kind.Area && Colors == Graphics && _row < 0 && _color == null && _own == null ? (AreaId)Graphics.A : null;

    // It in a place that is known: what it leaves to the place, that place's.
    internal TileLook In(Source place) => !IsHere && Colors.Kind != Kind.Here ? this
        : new(IsHere ? place : Graphics, Colors.Kind == Kind.Here ? place : Colors, _row, _color, _own);

    internal static Source SourceOf(RoomDefinition d, int mainSet) => new(Kind.Dungeon, (byte)d.TileSet, (byte)d.Palette, (byte)mainSet);

    /// <summary>Its pictures are an area's of the overworld.</summary>
    public bool IsOfArea => Graphics.Kind == Kind.Area;
    /// <summary>Its pictures are those of the place it is in.</summary>
    public bool IsHere => Graphics.Kind == Kind.Here;

    // ---- What it shows ----

    internal static void ForgetAll() => s_version++;

    // The color seen through its tiles where they are the ground (with bit 15); 0: the place's own.
    internal ushort Ground
    {
        get
        {
            if (IsHere) return 0;
            ushort color = Colors.Kind == Kind.Area ? Game.Graphics.AreaGround(Colors.A) : (ushort)0x8000;
            return Changed(color) is not 0 and var c ? c : (ushort)0x8000;
        }
    }

    private ushort Changed(ushort color) => _color == null ? color : ShownTile.FromRgba(_color(ShownTile.ToRgba(color)));

    /// <summary>
    /// An 8 x 8 tile (its picture's number, its palette, how it is turned) in this look: 64 colors with bit 15, 0 where it is see-through.
    /// Kept: not to be written in. <paramref name="shown"/>: the tile there, for what the look leaves to the place.
    /// </summary>
    internal ushort[] Square(int word, int frame, ShownTile shown = null)
    {
        if (_own != null && _own.TryGetValue(word & 0x3ff, out var own))
        {
            var made = own.Frames[Ram.frame_counter / own.FrameTime % own.Frames.Length];
            if ((word & 0xc000) == 0 && _color == null) return made;
            var turned = s_mixed;
            for (int i = 0; i < 64; i++)
                turned[i] = made[i ^ ((word & 0x8000) != 0 ? 56 : 0) ^ ((word & 0x4000) != 0 ? 7 : 0)] is not 0 and var c ? Changed(c) : (ushort)0;
            return turned;
        }
        var from = Colors.Kind == Kind.Here ? null : Game.Graphics.LookOf(Colors).Colors;
        if (IsHere || from == null)
            return Mixed();
        if (_version != s_version)
        {
            _squares.Clear();
            _version = s_version;
        }
        int number = word & 0x3ff;
        int key = word & 0xdfff | (Game.Graphics.LookOf(Graphics).IsMoving(number) ? frame << 16 : 0);
        if (_squares.TryGetValue(key, out var known))
            return known;
        var px = new ushort[64];
        int row = _row >= 0 ? _row : word >> 10 & 7;
        for (int i = 0; i < 64; i++)
            if (Game.Graphics.LookOf(Graphics).NumberAt(word, frame, i) is not 0 and var n)
                px[i] = Changed((ushort)(from[row * 16 + n] | 0x8000));
        return _squares[key] = px;

        // the place's own graphics, or its own colors: as they are at this moment
        ushort[] Mixed()
        {
            var made = s_mixed;
            Array.Clear(made);
            if (shown == null || IsHere && shown.Read.Entry < 0)
                return made;
            int at = _row >= 0 ? _row : word >> 10 & 7;
            for (int i = 0; i < 64; i++)
            {
                int n = IsHere ? shown.Read.Indexes[i] & 15 : Game.Graphics.LookOf(Graphics).NumberAt(word, frame, i);
                if (n != 0)
                    made[i] = Changed((ushort)((from != null ? from[at * 16 + n] : shown.Ppu.WantedColor(shown.Read, at * 16 + n)) | 0x8000));
            }
            return made;
        }
    }

    private static readonly ushort[] s_mixed = new ushort[64];

    /// <summary>
    /// What a tile of this look does in its own place: a floor, a wall, water... <paramref name="tile"/> as the console writes one: its number
    /// in the graphics (bits 0-9), its palette (10-12), turned (14, 15). Null for <see cref="Here"/>, whose tiles are the place's.
    /// </summary>
    public TileBehavior? BehaviorOf(int tile)
    {
        int number = tile & 0x3ff;
        if (_own != null && _own.TryGetValue(number, out var own))
        {
            if (own.Does != null) return own.Does;
            if (number >= FirstFreeTile) return TileBehavior.Floor;
        }
        if (IsHere) return null;
        int does;
        if (IsOfArea)
        {
            does = GetAssetU8(kMap8DataToTileAttr_idx, number & 0x1ff);
            if (does is >= 0x10 and < 0x1c) does |= tile >> 14 & 1;
        }
        else
        {
            does = ZeldaGame.Dungeon.AttributeOf(Graphics.A, number);
            if (does is >= 0x10 and < 0x1c) does |= tile >> 14 & 3;
        }
        return (TileBehavior)does;
    }

    // The same as a place of the other kind has it: rooms and areas share what is walked on, and nothing else.
    internal TileBehavior? BehaviorOf(int tile, bool indoors)
    {
        if (IsOwn(tile) && _own[tile & 0x3ff].Does is { } mine) return mine;
        if (BehaviorOf(tile) is not { } own || IsOfArea != indoors)
            return BehaviorOf(tile);
        return (int)own switch
        {
            0x00 or 0x01 or 0x02 or 0x03 or 0x08 or 0x09 or 0x0d or 0x0e or 0x20 => own,
            >= 0x10 and <= 0x13 or >= 0x18 and <= 0x1b => own,
            0x04 when IsOfArea => TileBehavior.Floor,
            0x40 when IsOfArea => TileBehavior.ThickGrass,
            0x27 or (>= 0x28 and <= 0x2f) or 0x43 or 0x44 or (>= 0x50 and <= 0x57) when IsOfArea => TileBehavior.Solid,
            (>= 0x58 and <= 0x5d) or 0x62 or 0x66 or 0x67 or (>= 0x70 and <= 0x7f) when !IsOfArea => TileBehavior.Solid,
            0xb0 or (>= 0xc0 and <= 0xcf) when !IsOfArea => TileBehavior.Solid,
            _ => TileBehavior.Floor,
        };
    }

    /// <summary>
    /// All of its tiles in one of its palettes (0-7), as a picture 16 tiles across: tile <c>n</c> at column <c>n % 16</c>, row <c>n / 16</c>.
    /// For a list to choose from. Null for <see cref="Here"/> and what takes its colors from there.
    /// </summary>
    /// <param name="palette">Which of its palettes, where the look has none for all (<see cref="WithPalette"/>).</param>
    /// <param name="frame">Which of the three pictures of what moves (water, lava, flowers).</param>
    public ModImage Sheet(int palette = 2, int frame = 0)
    {
        if (IsHere || Colors.Kind == Kind.Here) return null;
        const int rows = 32;
        var px = new uint[128 * rows * 8];
        for (int n = 0; n < rows * 16; n++)
            Draw(n | (palette & 7) << 10, px, (n >> 4) * 8 * 128 + (n & 15) * 8, 128, frame);
        return new ModImage(128, rows * 8, px);
    }

    /// <summary>Draws a tile of it into pixels (0xAABBGGRR), rows <paramref name="stride"/> apart; what is see-through stays as it was.</summary>
    public void DrawTile(int tile, uint[] pixels, int at = 0, int stride = 8) => Draw(tile, pixels, at, stride, 0);

    private void Draw(int tile, uint[] pixels, int at, int stride, int frame)
    {
        var square = Square(tile, frame);
        for (int i = 0; i < 64; i++)
            if (square[i] != 0)
                pixels[at + (i >> 3) * stride + (i & 7)] = GraphicsRegistry.Rgba((ushort)(square[i] & 0x7fff));
    }

    // ---- As text ----

    /// <summary>As text, to keep in a file: <see cref="Parse"/> reads it. "area 5b", "dungeon 0a 03 07; colors area 02; palette 4".</summary>
    public override string ToString() =>
        Graphics + (Colors != Graphics ? $"; colors {Colors}" : "") + (_row >= 0 ? $"; palette {_row}" : "");

    /// <summary>Reads what <see cref="ToString"/> writes.</summary>
    public static TileLook Parse(string text) => TryParse(text, out var look) ? look : throw new FormatException($"\"{text}\" is no look of tiles");

    /// <summary>The same; false when it is none.</summary>
    public static bool TryParse(string text, out TileLook look)
    {
        look = null;
        var parts = (text ?? "").Split(';', StringSplitOptions.TrimEntries);
        if (!Read(parts[0], out var graphics)) return false;
        var colors = graphics;
        int row = -1;
        foreach (var part in parts.AsSpan(1))
            if (part.StartsWith("colors ", StringComparison.Ordinal)) { if (!Read(part[7..], out colors)) return false; }
            else if (!part.StartsWith("palette ", StringComparison.Ordinal) || !int.TryParse(part.AsSpan(8), out row) || (uint)row > 7) return false;
        look = new(graphics, colors, row, null);
        return true;

        static bool Read(string s, out Source source)
        {
            source = default;
            var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var n = new byte[3];
            for (int i = 1; i < words.Length; i++)
                if (i > 3 || !byte.TryParse(words[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out n[i - 1])) return false;
            switch (words.Length, words.Length == 0 ? "" : words[0])
            {
                case (1, "here"): return true;
                case (2, "area") when n[0] < 0x80: source = new(Kind.Area, n[0], 0, 0); return true;
                case (4, "dungeon") when n[0] < TileSets && n[1] < Palettes && n[2] <= 20: source = new(Kind.Dungeon, n[0], n[1], n[2]); return true;
                default: return false;
            }
        }
    }

    /// <inheritdoc/>
    public bool Equals(TileLook other) => other is not null && Graphics == other.Graphics && Colors == other.Colors && _row == other._row && _color == other._color && _own == other._own;
    /// <inheritdoc/>
    public override bool Equals(object obj) => Equals(obj as TileLook);
    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Graphics, Colors, _row, _color, _own);
    /// <summary>The same look.</summary>
    public static bool operator ==(TileLook a, TileLook b) => a is null ? b is null : a.Equals(b);
    /// <summary>Another look.</summary>
    public static bool operator !=(TileLook a, TileLook b) => !(a == b);
}
