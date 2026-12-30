using System;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// An 8 x 8 tile of the scenery as it is on the screen now: where it is, which of the game's graphics it shows, and the
/// color of each of its pixels (<see cref="TileRegistry.ShownAt"/>, <see cref="TileRegistry.Recolor"/>). Its colors are
/// those before the fades the game plays (a door, a hole), so that what is decided by them holds through a fade.
/// </summary>
public sealed class ShownTile
{
    /// <summary>A tile's width and height, in pixels.</summary>
    public const int Size = 8;

    internal readonly Ppu.TileReading Read = new();
    internal Ppu Ppu;
    internal bool Changed;
    internal bool FadesWithPlace;   // (a mod's tile that is of the game's graphics: TilePatch)
    private AreaId? _area;
    private bool _areaKnown;

    internal ShownTile() { }

    /// <summary>Its left side, in world pixels (as Game.Link.X).</summary>
    public int X { get; internal set; }
    /// <summary>Its top, in world pixels.</summary>
    public int Y { get; internal set; }
    /// <summary>The layer it is on, and whether that is over Link.</summary>
    public TileLayer Layer { get; internal set; }
    /// <summary>The mod's world it is in; null in the game's own, and in a room.</summary>
    public ModWorld World { get; internal set; }
    /// <summary>It is outdoors in the Dark World.</summary>
    public bool IsDarkWorld { get; internal set; }
    /// <summary>The room it is in; null outdoors.</summary>
    public RoomId? Room { get; internal set; }
    /// <summary>
    /// It is of a picture the game lays over the land or behind it (the woods' fog and canopy, the rain, the clouds): its place
    /// is that picture's own, not the land's under it.
    /// </summary>
    public bool IsOverlay { get; internal set; }

    /// <summary>The area of the game's overworld it is in; null in a room and in a mod's world.</summary>
    public AreaId? Area
    {
        get
        {
            if (!_areaKnown)
            {
                _areaKnown = true;
                int cell = (Y >> 9) * 8 + (X >> 9), here = Ram.overworld_area_index;
                _area = Room != null || World != null ? null
                    : here >= 0x80 ? (AreaId)here
                    : (uint)(X >> 9) < 8 && (uint)(Y >> 9) < 8 ? (AreaId)(Overworld.GameAreaHead(cell) | (IsDarkWorld ? 0x40 : 0)) : null;
            }
            return _area;
        }
    }

    /// <summary>The 16 x 16 tile of the overworld's map it is a quarter of; null in a room and where the map is not known.</summary>
    public OverworldTile? MapTile =>
        Room != null || IsOverlay ? null
        : OpenWorld.TryReadPicture(X, Y, out ushort at) ? (OverworldTile)at
        : OwExtTilemap.Map16At(X, Y) is >= 0 and var known ? (OverworldTile)known : null;

    /// <summary>
    /// The number of its picture among the scenery's graphics loaded for its place (0-1023); -1 when it is not the game's
    /// (<see cref="IsPicture"/>, <see cref="IsLaid"/>). Places with other graphics loaded show another picture for the same number.
    /// </summary>
    public int Graphics => Read.Entry < 0 ? -1 : Read.Entry & 0x3ff;
    /// <summary>Which of the scenery's eight palettes it takes its colors from; -1 when it is not the game's.</summary>
    public int Palette => Read.Entry < 0 ? -1 : Read.Entry >> 10 & 7;
    /// <summary>The game shows its picture turned left to right.</summary>
    public bool FlipX => Read.Entry >= 0 && (Read.Entry & 0x4000) != 0;
    /// <summary>The game shows its picture upside down.</summary>
    public bool FlipY => Read.Entry >= 0 && (Read.Entry & 0x8000) != 0;
    /// <summary>A mod put this picture there (<see cref="TileRegistry.SetPicture"/>).</summary>
    public bool IsPicture => Read.Source == Ppu.TileOrigin.Picture;
    /// <summary>The open world laid it over the game's map (trees where two areas meet): it is in no map of the game.</summary>
    public bool IsLaid => Read.Source == Ppu.TileOrigin.Laid;

    /// <summary>
    /// The color of a pixel (0-7 across, 0-7 down) as RGBA (0xAABBGGRR), 0 where the tile is transparent. Setting it changes the
    /// picture only inside <see cref="TileRegistry.RecolorTiles"/>; the nearest color the game can show is taken (5 bits a channel).
    /// </summary>
    public uint this[int x, int y]
    {
        get => ToRgba(Read.Wanted[At(x, y)]);
        set
        {
            Read.Wanted[At(x, y)] = FromRgba(value);
            Changed = true;
        }
    }

    /// <summary>
    /// The plain ground's color (0xAABBGGRR), seen wherever the tile is transparent: the grass around a tree. 0 where there is
    /// none (a room, a layer over the ground, the pyramid with its sky). Setting it changes the picture only inside <see cref="TileRegistry.RecolorTiles"/>;
    /// <see cref="TileRegistry.Recolor"/> gives it its color as any other.
    /// </summary>
    public uint Behind
    {
        get => ToRgba(BehindColor);
        set
        {
            if (BehindColor == 0 || FromRgba(value) is not (not 0 and var color))
                return;
            (BehindColor, BehindAt) = (color, ulong.MaxValue);
            Changed = true;
        }
    }
    internal ushort BehindColor;
    internal ulong BehindAt;   // the pixels where a mod's color is meant

    /// <summary>A pixel's number in its palette (1-15, 0: transparent), as the game's graphics hold it; -1 when the tile is not the game's.</summary>
    public int NumberAt(int x, int y) => Read.Entry < 0 ? -1 : Read.Indexes[At(x, y)] & 15;

    /// <summary>Another color of the palette it is drawn with (1-15), as this place has it now; 0 when the tile is not the game's.</summary>
    public uint PaletteColor(int number) =>
        Read.Entry < 0 || (number & 15) == 0 ? 0 : ToRgba((ushort)(Ppu.WantedColor(Read, Palette * 16 + (number & 15)) | 0x8000));

    /// <summary>The same picture of the game's in the same palette, flipped or not.</summary>
    public bool LooksLike(ShownTile other) => other != null && Graphics >= 0 && Graphics == other.Graphics && Palette == other.Palette;

    /// <summary>Where it is and what it shows, for logs.</summary>
    public override string ToString() => $"({X}, {Y}) {Layer}, " + (IsPicture ? "a mod's picture" : IsLaid ? "laid by the open world" : $"graphics 0x{Graphics:x3}, palette {Palette}");

    private static int At(int x, int y) =>
        (uint)x < Size && (uint)y < Size ? y * Size + x : throw new ArgumentOutOfRangeException(nameof(x), $"({x}, {y}): a tile is 8 x 8 pixels");

    internal static uint ToRgba(ushort c) => (c & 0x8000) == 0 ? 0 : Colors.FromSnes(c & 0x7fff);
    internal static ushort FromRgba(uint c) => c >> 24 < 128 ? (ushort)0 : (ushort)(Colors.ToSnes(c) | 0x8000);

    internal void MoveTo(Ppu ppu, int x, int y)
    {
        (Ppu, X, Y, _areaKnown, Changed) = (ppu, x, y, false, false);
        (BehindColor, BehindAt) = (0, 0);
        World = null;
        Room = null;
        IsDarkWorld = IsOverlay = FadesWithPlace = false;
    }
}
