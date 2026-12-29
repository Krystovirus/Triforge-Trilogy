using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Classic;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1.Render;

internal static class Graphics
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public readonly struct UnclipScope : IDisposable
	{
		public void Dispose()
		{
			ResetClip();
		}
	}

	[Unkept]
	public static ClassicPicture Picture;

	private static readonly int _paletteBmpWidth;

	private static readonly int _paletteBmpHeight;

	private static readonly TileImage?[] _tileSheets;

	private static readonly byte[] _paletteBuf;

	private static readonly int _paletteStride;

	private static readonly int[] _systemPalette;

	private static readonly int[] _grayscalePalette;

	private static int[] _activeSystemPalette;

	private static readonly byte[] _palettes;

	private static readonly TableResource<SpriteAnimationStruct>[] _animSpecs;

	[Unkept]
	public static bool OnSigns;

	[Unkept]
	public static bool Burning;

	[Unkept]
	public static bool Modern;

	[Unkept]
	private static bool _clipped;

	public static int Side => Picture.Side;

	internal static (string, object)[] Held => new(string, object)[4]
	{
		("sheets", _tileSheets),
		("frames", _animSpecs),
		("colours", _paletteBuf),
		("palettes", _palettes)
	};

	public static bool IsColoured => _activeSystemPalette == _systemPalette;

	public static ref byte GetPalette(Palette paletteIndex, int colorIndex)
	{
		return ref _palettes[(int)paletteIndex * 4 + colorIndex];
	}

	public static Span<byte> GetPalette(Palette paletteIndex)
	{
		return MemoryMarshal.CreateSpan(ref _palettes[(int)paletteIndex * 4], 4);
	}

	private static ReadOnlySpan<uint> GetPaletteColors(Palette palette)
	{
		int num = (int)palette * _paletteBmpWidth;
		Span<uint> span = MemoryMarshal.Cast<byte, uint>(_paletteBuf.AsSpan());
		int num2 = num;
		return span.Slice(num2, num + 4 - num2);
	}

	public static (byte[] Points, int Stride) SheetOf(TileSheet sheet)
	{
		return _tileSheets[(int)sheet].Sheet;
	}

	static Graphics()
	{
		Picture = new ClassicPicture();
		_paletteBmpWidth = Math.Max(4, 16);
		_paletteBmpHeight = Math.Max(8, 16);
		_tileSheets = new TileImage[5];
		_paletteStride = _paletteBmpWidth * Unsafe.SizeOf<uint>();
		_systemPalette = new int[64];
		_grayscalePalette = new int[64];
		_activeSystemPalette = _systemPalette;
		_palettes = new byte[32];
		_animSpecs = new TableResource<SpriteAnimationStruct>[5];
		Modern = true;
		_clipped = false;
		_paletteBuf = new byte[_paletteBmpWidth * _paletteStride * _paletteBmpHeight];
	}

	public static TileImage CreateImage(Asset asset)
	{
		return new TileImage(asset);
	}

	public static void Begin()
	{
	}

	public static void End()
	{
	}

	public static void LoadTileSheet(TileSheet sheet, Asset file)
	{
		ref TileImage reference = ref _tileSheets[(int)sheet];
		if (reference != null)
		{
			reference.Dispose();
			reference = null;
		}
		reference = new TileImage(file);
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
		for (int i = 0; i < 64; i++)
		{
			_grayscalePalette[i] = _systemPalette[i & 0x30];
		}
	}

	public static uint GetSystemColor(int sysColor)
	{
		return (uint)_activeSystemPalette[sysColor];
	}

	public static void SetColor(Palette paletteIndex, int colorIndex, uint colorArgb8)
	{
		Span<byte> span = _paletteBuf.AsSpan();
		int num = (int)paletteIndex * _paletteStride;
		MemoryMarshal.Cast<byte, uint>(span.Slice(num, span.Length - num))[colorIndex] = colorArgb8;
	}

	public static void SetColor(Palette paletteIndex, int colorIndex, int colorArgb8)
	{
		SetColor(paletteIndex, colorIndex, (uint)colorArgb8);
	}

	public static void SetPalette(Palette paletteIndex, ReadOnlySpan<int> colorsArgb8)
	{
		Span<byte> span = _paletteBuf.AsSpan();
		int num = (int)paletteIndex * _paletteStride;
		Span<int> span2 = MemoryMarshal.Cast<byte, int>(span.Slice(num, span.Length - num));
		for (int i = 0; i < 4; i++)
		{
			span2[i] = colorsArgb8[i];
		}
	}

	public static void SetColorIndexed(Palette paletteIndex, int colorIndex, int sysColor)
	{
		int colorArgb = 0;
		if (colorIndex != 0)
		{
			colorArgb = _activeSystemPalette[sysColor];
		}
		SetColor(paletteIndex, colorIndex, colorArgb);
		GetPalette(paletteIndex, colorIndex) = (byte)sysColor;
	}

	public static void SetPaletteIndexed(Palette paletteIndex, ImmutableArray<byte> sysColors)
	{
		SetPaletteIndexed(paletteIndex, sysColors.AsSpan());
	}

	public static void SetPaletteIndexed(Palette paletteIndex, ReadOnlySpan<byte> sysColors)
	{
		ReadOnlySpan<int> colorsArgb = new int[4] { 0, _activeSystemPalette[sysColors[1]], _activeSystemPalette[sysColors[2]], _activeSystemPalette[sysColors[3]] };
		SetPalette(paletteIndex, colorsArgb);
		Span<byte> palette = GetPalette(paletteIndex);
		sysColors.Slice(0, 4).CopyTo(palette);
	}

	public static void UpdatePalettes()
	{
	}

	public static void SwitchSystemPalette(int[] newSystemPalette)
	{
		if (newSystemPalette != _activeSystemPalette)
		{
			_activeSystemPalette = newSystemPalette;
			for (int i = 0; i < 8; i++)
			{
				Span<byte> palette = GetPalette((Palette)i);
				ReadOnlySpan<int> colorsArgb = new int[4] { 0, _activeSystemPalette[palette[1]], _activeSystemPalette[palette[2]], _activeSystemPalette[palette[3]] };
				SetPalette((Palette)i, colorsArgb);
			}
			UpdatePalettes();
		}
	}

	public static void EnableGrayscale()
	{
		SwitchSystemPalette(_grayscalePalette);
	}

	public static void DisableGrayscale()
	{
		SwitchSystemPalette(_systemPalette);
	}

	public static SpriteAnimator GetSpriteAnimator(TileSheet sheet, AnimationId id)
	{
		return new SpriteAnimator(sheet, id);
	}

	public static SpriteImage GetSpriteImage(TileSheet sheet, AnimationId id)
	{
		return new SpriteImage(GetAnimation(sheet, id));
	}

	public static void DrawImage(TileImage? bitmap, int srcX, int srcY, int width, int height, int destX, int destY, Palette palette, DrawingFlags flags)
	{
		ArgumentNullException.ThrowIfNull(bitmap, "bitmap");
		Picture.Into = ((!OnSigns) ? ClassicLayer.Ground : ClassicLayer.Sign);
		bitmap.Draw(srcX, srcY, width, height, destX, destY, GetPaletteColors(palette), flags);
	}

	public static void DrawSpriteTile(TileSheet slot, int srcX, int srcY, int width, int height, int destX, int destY, Palette palette, DrawingFlags flags)
	{
		DrawTile(slot, srcX, srcY, width, height, destX, destY + 1, palette, flags);
	}

	public static void DrawTile(TileSheet slot, int srcX, int srcY, int width, int height, int destX, int destY, Palette palette, DrawingFlags flags)
	{
		TileImage? obj = _tileSheets[(int)slot] ?? throw new ArgumentOutOfRangeException("slot", slot, "Unknown or unloaded tile.");
		Picture.Into = ((OnSigns || slot == TileSheet.Font) ? ClassicLayer.Sign : ((slot == TileSheet.Background) ? ClassicLayer.Ground : (Burning ? ClassicLayer.Fire : ClassicLayer.Being)));
		obj.Draw(srcX, srcY, width, height, destX, destY, GetPaletteColors(palette), flags);
	}

	public static void DrawStripSprite16X16(TileSheet slot, int firstTile, int destX, int destY, Palette palette)
	{
		ReadOnlySpan<byte> readOnlySpan = new byte[4] { 0, 0, 8, 8 };
		ReadOnlySpan<byte> readOnlySpan2 = new byte[4] { 0, 8, 0, 8 };
		int num = firstTile;
		for (int i = 0; i < 4; i++)
		{
			int srcX = (num & 0xF) * 8;
			int srcY = ((num & 0xF0) >> 4) * 8;
			num++;
			DrawTile(slot, srcX, srcY, 8, 8, destX + readOnlySpan[i], destY + readOnlySpan2[i], palette, DrawingFlags.None);
		}
	}

	public static void Clear(uint color)
	{
		Picture.Fill(color);
	}

	public static UnclipScope SetClip(int x, int y, int width, int height)
	{
		if (_clipped)
		{
			throw new Exception();
		}
		_clipped = true;
		int num = y + height;
		if (num < 0)
		{
			height = 0;
			y = 0;
		}
		else if (y > 240)
		{
			height = 0;
			y = 240;
		}
		else
		{
			if (y < 0)
			{
				height += y;
				y = 0;
			}
			if (num > 240)
			{
				height = 240 - y;
			}
		}
		width = width * Picture.Width / 256;
		x = x * Picture.Width / 256 - Side;
		Picture.Clip(x, y, width, height);
		return default(UnclipScope);
	}

	public static void ResetClip()
	{
		Picture.Unclip();
		_clipped = false;
	}
}
