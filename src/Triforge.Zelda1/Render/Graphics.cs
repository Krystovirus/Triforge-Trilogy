using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Classic;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1.Render;

[Flags]
internal enum DrawingFlags
{
    None = 0,
    FlipHorizontal = 1 << 0,
    FlipVertical = 1 << 1,
    NoTransparency = 1 << 2,
}

internal enum TileSheet { Background, PlayerAndItems, Npcs, Boss, Font, Max }

internal static class Graphics
{
    /// <summary>The picture drawn now.</summary>
    [Unkept] public static ClassicPicture Picture = new();

    /// <summary>Columns more on each side of the NES's 256.</summary>
    public static int Side => Picture.Side;

    private static readonly int _paletteBmpWidth = Math.Max(Global.PaletteLength, 16);
    private static readonly int _paletteBmpHeight = Math.Max(Global.PaletteCount, 16);

    private static readonly TileImage?[] _tileSheets = new TileImage[(int)TileSheet.Max];
    private static readonly byte[] _paletteBuf;
    private static readonly int _paletteStride = _paletteBmpWidth * Unsafe.SizeOf<uint>();
    private static readonly int[] _systemPalette = new int[Global.SysPaletteLength];
    private static readonly int[] _grayscalePalette = new int[Global.SysPaletteLength];
    private static int[] _activeSystemPalette = _systemPalette;
    private static readonly byte[] _palettes = new byte[Global.PaletteCount * Global.PaletteLength];

    public static ref byte GetPalette(Palette paletteIndex, int colorIndex) => ref _palettes[(int)paletteIndex * Global.PaletteLength + colorIndex];
    public static Span<byte> GetPalette(Palette paletteIndex) => MemoryMarshal.CreateSpan(ref _palettes[(int)paletteIndex * Global.PaletteLength], Global.PaletteLength);
    private static ReadOnlySpan<uint> GetPaletteColors(Palette palette)
    {
        var paletteY = (int)palette * _paletteBmpWidth;
        return MemoryMarshal.Cast<byte, uint>(_paletteBuf.AsSpan())[paletteY..(paletteY + 4)];
    }

    private static readonly TableResource<SpriteAnimationStruct>[] _animSpecs = new TableResource<SpriteAnimationStruct>[(int)TileSheet.Max];

    /// <summary>What it has now that a state must hold.</summary>
    internal static (string, object)[] Held => [("sheets", _tileSheets), ("frames", _animSpecs), ("colours", _paletteBuf), ("palettes", _palettes)];

    /// <summary>A sheet's own points.</summary>
    public static (byte[] Points, int Stride) SheetOf(TileSheet sheet) => _tileSheets[(int)sheet]!.Sheet;

    /// <summary>What is drawn now is of the counters and the menus, or gives light.</summary>
    [Unkept] public static bool OnSigns, Burning;

    /// <summary>The new pictures rather than the original's.</summary>
    [Unkept] public static bool Modern = true;

    /// <summary>The counters are shown elsewhere (IClassicGame.CountersAway).</summary>
    [Unkept] public static bool CountersAway;

    static Graphics()
    {
        var size = _paletteBmpWidth * _paletteStride * _paletteBmpHeight;
        _paletteBuf = new byte[size];
    }

    public static TileImage CreateImage(Asset asset)
    {
        return new TileImage(asset);
    }

    public static void Begin() { }
    public static void End() { }

    public static void LoadTileSheet(TileSheet sheet, Asset file)
    {

        ref var foundRef = ref _tileSheets[(int)sheet];
        if (foundRef != null)
        {
            foundRef.Dispose();
            foundRef = null;
        }

        foundRef = new TileImage(file);
    }

    public static void LoadTileSheet(TileSheet sheet, Asset path, Asset animationFile)
    {
        LoadTileSheet(sheet, path);
        _animSpecs[(int)sheet] = TableResource<SpriteAnimationStruct>.Load(animationFile);
    }

    public static SpriteAnimation GetAnimation(TileSheet sheet, AnimationId id)
    {
        return _animSpecs[(int)sheet].LoadVariableLengthData<SpriteAnimation>((int)id);
    }

    public static void LoadSystemPalette(int[] colorsArgb8)
    {
        colorsArgb8.CopyTo(_systemPalette.AsSpan());

        for (var i = 0; i < Global.SysPaletteLength; i++)
        {
            _grayscalePalette[i] = _systemPalette[i & 0x30];
        }
    }

    public static uint GetSystemColor(int sysColor) => (uint)_activeSystemPalette[sysColor];

    // TODO: this method has to consider the picture format
    public static void SetColor(Palette paletteIndex, int colorIndex, uint colorArgb8)
    {
        var y = (int)paletteIndex;
        var x = colorIndex;

        var line = MemoryMarshal.Cast<byte, uint>(_paletteBuf.AsSpan()[(y * _paletteStride)..]);
        line[x] = colorArgb8;
    }

    public static void SetColor(Palette paletteIndex, int colorIndex, int colorArgb8) => SetColor(paletteIndex, colorIndex, (uint)colorArgb8);

    public static void SetPalette(Palette paletteIndex, ReadOnlySpan<int> colorsArgb8)
    {
        var y = (int)paletteIndex;
        var line = MemoryMarshal.Cast<byte, int>(_paletteBuf.AsSpan()[(y * _paletteStride)..]);

        for (var x = 0; x < Global.PaletteLength; x++)
        {
            line[x] = colorsArgb8[x];
        }
    }

    public static void SetColorIndexed(Palette paletteIndex, int colorIndex, int sysColor)
    {
        var colorArgb8 = 0;
        if (colorIndex != 0)
        {
            colorArgb8 = _activeSystemPalette[sysColor];
        }
        SetColor(paletteIndex, colorIndex, colorArgb8);
        GetPalette(paletteIndex, colorIndex) = (byte)sysColor;
    }

    public static void SetPaletteIndexed(Palette paletteIndex, ImmutableArray<byte> sysColors)
    {
        SetPaletteIndexed(paletteIndex, sysColors.AsSpan());
    }

    public static void SetPaletteIndexed(Palette paletteIndex, ReadOnlySpan<byte> sysColors)
    {
        ReadOnlySpan<int> colorsArgb8 =
        [
            0,
            _activeSystemPalette[sysColors[1]],
            _activeSystemPalette[sysColors[2]],
            _activeSystemPalette[sysColors[3]],
        ];

        SetPalette(paletteIndex, colorsArgb8);
        var dest = GetPalette(paletteIndex);
        sysColors[..Global.PaletteLength].CopyTo(dest);
    }

    public static void UpdatePalettes()
    {
    }

    public static void SwitchSystemPalette(int[] newSystemPalette)
    {
        if (newSystemPalette == _activeSystemPalette) return;

        _activeSystemPalette = newSystemPalette;

        for (var i = 0; i < Global.PaletteCount; i++)
        {
            var sysColors = GetPalette((Palette)i);
            ReadOnlySpan<int> colorsArgb8 =
            [
                0,
                _activeSystemPalette[sysColors[1]],
                _activeSystemPalette[sysColors[2]],
                _activeSystemPalette[sysColors[3]],
            ];
            SetPalette((Palette)i, colorsArgb8);
        }
        UpdatePalettes();
    }

    /// <summary>The colours are the game's, not the grey ones of a stopped moment.</summary>
    public static bool IsColoured => _activeSystemPalette == _systemPalette;

    public static void EnableGrayscale()
    {
        SwitchSystemPalette(_grayscalePalette);
    }

    public static void DisableGrayscale()
    {
        SwitchSystemPalette(_systemPalette);
    }

    public static SpriteAnimator GetSpriteAnimator(TileSheet sheet, AnimationId id) => new(sheet, id);
    public static SpriteImage GetSpriteImage(TileSheet sheet, AnimationId id) => new(GetAnimation(sheet, id));

    public static void DrawImage(
        TileImage? bitmap,
        int srcX,
        int srcY,
        int width,
        int height,
        int destX,
        int destY,
        Palette palette,
        DrawingFlags flags
    )
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        Picture.Into = OnSigns ? ClassicLayer.Sign : ClassicLayer.Ground;
        bitmap.Draw(srcX, srcY, width, height, destX, destY, GetPaletteColors(palette), flags);
    }

    public static void DrawSpriteTile(
        TileSheet slot,
        int srcX,
        int srcY,
        int width,
        int height,
        int destX,
        int destY,
        Palette palette,
        DrawingFlags flags
    )
    {
        DrawTile(slot, srcX, srcY, width, height, destX, destY + 1, palette, flags);
    }

    public static void DrawTile(
        TileSheet slot,
        int srcX,
        int srcY,
        int width,
        int height,
        int destX,
        int destY,
        Palette palette,
        DrawingFlags flags
    )
    {
        Debug.Assert(slot < TileSheet.Max);

        var tiles = _tileSheets[(int)slot]
            ?? throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown or unloaded tile.");
        Picture.Into = OnSigns || slot == TileSheet.Font ? ClassicLayer.Sign : slot == TileSheet.Background && !Picture.OneStands ? ClassicLayer.Ground : Burning ? ClassicLayer.Fire : ClassicLayer.Being;
        tiles.Draw(srcX, srcY, width, height, destX, destY, GetPaletteColors(palette), flags);
    }

    public static void DrawStripSprite16X16(TileSheet slot, int firstTile, int destX, int destY, Palette palette)
    {
        ReadOnlySpan<byte> offsetsX = [0, 0, 8, 8];
        ReadOnlySpan<byte> offsetsY = [0, 8, 0, 8];

        var tileRef = firstTile;

        for (var i = 0; i < 4; i++)
        {
            var srcX = (tileRef & 0x0F) * World.TileWidth;
            var srcY = ((tileRef & 0xF0) >> 4) * World.TileHeight;
            tileRef++;

            DrawTile(
                slot, srcX, srcY,
                World.TileWidth, World.TileHeight,
                destX + offsetsX[i], destY + offsetsY[i],
                palette, 0);
        }
    }

    public static void Clear(uint color) => Picture.Fill(color);

    public readonly struct UnclipScope : IDisposable
    {
        public void Dispose() => ResetClip();
    }

    [Unkept] private static bool _clipped = false;

    public static UnclipScope SetClip(int x, int y, int width, int height)
    {

        if (_clipped) throw new Exception();
        _clipped = true;

        var y2 = y + height;

        if (y2 < 0)
        {
            height = 0;
            y = 0;
        }
        else if (y > Global.StdViewHeight)
        {
            height = 0;
            y = Global.StdViewHeight;
        }
        else
        {
            if (y < 0)
            {
                height += y;
                y = 0;
            }

            if (y2 > Global.StdViewHeight)
            {
                height = Global.StdViewHeight - y;
            }
        }

        // (a part of the NES's width is the same part of the wide picture's)
        width = width * Picture.Width / Global.StdViewWidth;
        x = x * Picture.Width / Global.StdViewWidth - Side;
        Picture.Clip(x, y, width, height);
        return new UnclipScope();
    }

    public static void ResetClip()
    {
        Picture.Unclip();
        _clipped = false;
    }
}
