using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;

namespace Triforge.Zelda1.Extract;

internal class LozExtractor
{
	private delegate void Extractor(Options options);

	private enum TileAction
	{
		None,
		Push,
		Bomb,
		Burn,
		Headstone,
		Ladder,
		Raft,
		Cave,
		Stairs,
		Ghost,
		Armos
	}

	private class TileAttribute
	{
	}

	private enum TileBehavior
	{
		None = -1,
		GenericWalkable = 0,
		Sand = 1,
		SlowStairs = 2,
		Stairs = 3,
		Doorway = 4,
		Water = 5,
		GenericSolid = 6,
		Cave = 7,
		Ghost0 = 8,
		Armos0 = 24,
		Door = 40,
		Wall = 41
	}

	private class OWRoomAttrs
	{
		public byte[] monsterCounts;

		public byte[] outer;

		public byte[] inner;

		public byte[] monsterListIDs;

		public byte[] worldLayout;

		public byte[] other;
	}

	private class UWRoomAttrs
	{
		public byte[] monsterCounts;

		public byte[] outerSN;

		public byte[] innerEW;

		public byte[] monsterListIDs;

		public byte[] worldLayout;

		public byte[] items;

		public byte[] special;
	}

	private class LevelDirectory
	{
		public string LevelInfoBlock;

		public string RoomCols;

		public string ColTables;

		public string TileAttrs;

		public string TilesImage;

		public string PlayerImage;

		public string PlayerSheet;

		public string NpcImage;

		public string NpcSheet;

		public string BossImage;

		public string BossSheet;

		public string RoomAttrs;

		public string LevelInfoEx;

		public string ObjLists;

		public string Extra1;

		public string Extra2;

		public string Extra3;

		public string Extra4;
	}

	private delegate void ReadTranslateDelegate(BinaryReader reader, BinaryWriter writer);

	private const int PrimarySquareTable = 92556;

	private const int SecondarySquareTable = 92612;

	private const int SecretSquareTable = 92550;

	private const int UnderworldSquareTable = 91944;

	private const int OWTileCHR = 51531;

	private const int UWTileCHR = 49451;

	private const int Misc1CHR = 34703;

	private const int Misc2CHR = 36495;

	private const int TileSize = 16;

	private static byte[] tileBuf = new byte[16];

	private const int UWCellarPrimarySquareTable = 92556;

	private const int UWCellarSecondarySquareTable = 92612;

	private const int Walls = 90032;

	private const int WallTileCount = 78;

	private const int OWRoomCols = 87080;

	private const int OWColDir = 105759;

	private const int OWColTables = 89064;

	private const int UWRoomCols = 90350;

	private const int UWColDir = 91924;

	private const int UWColTables = 90854;

	private const int UWCellarRoomCols = 91076;

	private const int UWCellarColTables = 91108;

	private const int OWOuterRoomAttr = 99344;

	private const int OWInnerRoomAttr = 99472;

	private const int OWMonsterListID = 99600;

	private const int OWMapLayout = 99728;

	private const int OWCaves = 99856;

	private const int OWOtherRoomAttr = 99984;

	private const int OWMonsterCount = 103220;

	private const int UWOuterRoomAttr = 100112;

	private const int UWInnerRoomAttr = 100240;

	private const int UWMonsterListID = 100368;

	private const int UWMapLayout = 100496;

	private const int UWItemRoomAttr = 100624;

	private const int UWSpecialRoomAttr = 100752;

	private const int UWMonsterCount = 103472;

	private const int OWArmosStairsRoomCount = 6;

	private const int OWArmosStairsRoomId = 68803;

	private const int OWArmosStairsCol = 68810;

	private const int OWArmosStairsRow = 68853;

	private const int OWArmosItemRoomId = 68802;

	private const int OWArmosItemX = 68809;

	private const int OWArmosItemId = 68869;

	private const int OWItemRoomId = 96426;

	private const int OWItemId = 96410;

	private const int OWItemX = 96414;

	private const int OWItemY = 96416;

	private const int OWShortcutCount = 4;

	private const int OWShortcutRoomId = 103236;

	private const int OWShortcutPos = 103225;

	private const int OWInfoBlock = 103184;

	private const int InfoBlockPalettesOffset = 3;

	private const int InfoBlockStartY = 40;

	private const int InfoBlockStartRoomId = 47;

	private const int InfoBlockTriforceRoomId = 48;

	private const int InfoBlockBossRoomId = 62;

	private const int InfoBlockLevelNumber = 51;

	private const int InfoBlockDrawnMapOffset = 45;

	private const int InfoBlockCellarRoomIdArray = 52;

	private const int InfoBlockShortcutPosArray = 41;

	private const int InfoBlockDrawnMap = 63;

	private const int InfoBlockCellarPalette1 = 124;

	private const int InfoBlockCellarPalette2 = 156;

	private const int InfoBlockDarkPalette = 188;

	private const int InfoBlockDeathPalette = 220;

	private const int InfoBlockShortcutPosCount = 4;

	private const int InfoBlockCellarRoomIdCount = 10;

	private const int OWLastSpritePal = 107153;

	private const int InfoBlockSize = 252;

	private static readonly string[] bossImageFilenames = new string[10] { "", "uwBoss1257.png", "uwBoss1257.png", "uwBoss3468.png", "uwBoss3468.png", "uwBoss1257.png", "uwBoss3468.png", "uwBoss1257.png", "uwBoss3468.png", "uwBoss9.png" };

	private static readonly string[] bossSheetFilenames = new string[10] { "", "uwBossSheet1257.tab", "uwBossSheet1257.tab", "uwBossSheet3468.tab", "uwBossSheet3468.tab", "uwBossSheet1257.tab", "uwBossSheet3468.tab", "uwBossSheet1257.tab", "uwBossSheet3468.tab", "uwBossSheet9.tab" };

	private const int InfoBlockDiffPtrs = 99252;

	private const int FirstInfoBlockDiff = 98687;

	private const int InfoBlockDiffEffectiveLevelNumber = 10;

	private const int InfoBlockDiffStartRoomId = 6;

	private const int InfoBlockDiffTriforceRoomId = 7;

	private const int InfoBlockDiffBossRoomId = 21;

	private const int InfoBlockDiffDrawnMapOffset = 4;

	private const int InfoBlockDiffCellarRoomIdArray = 11;

	private const int InfoBlockDiffDrawnMap = 22;

	private const int InfoBlockDiffShortcutPosArray = 0;

	private static readonly int[] TileXOffset = new int[4] { 0, 0, 8, 8 };

	private static readonly int[] TileYOffset = new int[4] { 0, 8, 0, 8 };

	private const int LinkCHR = 32911;

	private const int Common2CHR = 19908;

	private const int CommonUWSprites = 56523;

	private const int OWMonsterCHR = 53611;

	private const int UW358SpriteCHR = 55435;

	private const int UW469SpriteCHR = 55979;

	private const int UW127SpriteCHR = 56779;

	private const int UW1257BossCHR = 57323;

	private const int UW3468BossCHR = 58347;

	private const int UW9BossCHR = 59371;

	public static Dictionary<string, byte[]> Extract(byte[] prg)
	{
		Options options = new Options(prg);
		ExtractOverworldBundle(options);
		ExtractUnderworldBundle(options);
		ExtractSpriteBundle(options);
		ExtractTextBundle(options);
		return options.Files;
	}

	private static void ExtractOverworldBundle(Options options)
	{
		ExtractOverworldTiles(options);
		ExtractOverworldTileAttrs(options);
		ExtractOverworldMap(options);
		ExtractOverworldMapAttrs(options);
		ExtractOverworldMapSparseAttrs(options);
		ExtractOverworldInfo(options);
		ExtractOverworldInfoEx(options);
		ExtractObjLists(options);
	}

	private static void ExtractUnderworldBundle(Options options)
	{
		ExtractUnderworldTiles(options);
		ExtractUnderworldTileAttrs(options);
		ExtractUnderworldMap(options);
		ExtractUnderworldMapAttrs(options);
		ExtractUnderworldInfo(options);
		ExtractUnderworldCellarMap(options);
		ExtractUnderworldCellarTiles(options);
		ExtractUnderworldCellarTileAttrs(options);
	}

	private static void ExtractSpriteBundle(Options options)
	{
		ExtractSystemPalette(options);
		ExtractSprites(options);
		ExtractOWSpriteVRAM(options);
	}

	private static void ExtractTextBundle(Options options)
	{
		ExtractFont(options);
		ExtractText(options);
		ExtractCredits(options);
	}

	private static void ExtractSystemPalette(Options options)
	{
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream("pal.dat"));
		uint[] colors = DefaultSystemPalette.Colors;
		foreach (uint value in colors)
		{
			binaryWriter.Write(value);
		}
	}

	private static void ExtractFont(Options options)
	{
		using BinaryReader binaryReader = new BinaryReader(options.OpenRom());
		Bitmap bitmap = new Bitmap(128, 128);
		Color[] paletteStandInColors = GetPaletteStandInColors();
		int num = 0;
		int num2 = 0;
		binaryReader.BaseStream.Position = 34703L;
		for (int i = 0; i < 112; i++)
		{
			DrawTile(binaryReader, bitmap, paletteStandInColors, num, num2);
			num += 8;
			if (num >= bitmap.Width)
			{
				num = 0;
				num2 += 8;
			}
		}
		SeekBgTile(binaryReader, 49451, 226);
		num = 0;
		for (int j = 0; j < 16; j++)
		{
			DrawTile(binaryReader, bitmap, paletteStandInColors, num, 104);
			num += 8;
		}
		int num3 = 229;
		num = 40;
		num2 = 112;
		for (int k = 0; k < 27; k++)
		{
			SeekBgTile(binaryReader, 51531, num3);
			DrawTile(binaryReader, bitmap, paletteStandInColors, num, num2);
			num3++;
			num += 8;
			if (num >= bitmap.Width)
			{
				num = 0;
				num2 += 8;
			}
		}
		SeekUWSpriteTile(binaryReader, 56779, 62);
		DrawTile(binaryReader, bitmap, paletteStandInColors, 0, 112);
		options.AddFile("font.png", bitmap);
	}

	private static void ExtractText(Options options)
	{
		using BinaryReader binaryReader = new BinaryReader(options.OpenRom());
		binaryReader.BaseStream.Position = 16400L;
		ushort[] array = new ushort[38];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = binaryReader.ReadUInt16();
		}
		int num = 32768 + array.Length * 2;
		byte[] buffer = binaryReader.ReadBytes(49152 - num);
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream("text.tab"));
		binaryWriter.Write((ushort)array.Length);
		for (int j = 0; j < array.Length; j++)
		{
			ushort value = (ushort)(array[j] - num);
			binaryWriter.Write(value);
		}
		binaryWriter.Write(buffer);
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static void ExtractCredits(Options options)
	{
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 44094L;
			byte[] array = binaryReader.ReadBytes(23);
			byte[] array2 = binaryReader.ReadBytes(23);
			ushort[] array3 = new ushort[23];
			for (int i = 0; i < array3.Length; i++)
			{
				array3[i] = (ushort)(array[i] | (array2[i] << 8));
			}
			int num = 44078 + array3.Length * 2;
			byte[] buffer = binaryReader.ReadBytes(49152 - num);
			using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream("credits.tab"));
			binaryWriter.Write((ushort)array3.Length);
			for (int j = 0; j < array3.Length; j++)
			{
				ushort value = (ushort)(array3[j] - num);
				binaryWriter.Write(value);
			}
			binaryWriter.Write(buffer);
			Utility.PadStream(binaryWriter.BaseStream);
		}
		using BinaryReader binaryReader2 = new BinaryReader(options.OpenRom());
		binaryReader2.BaseStream.Position = 44082L;
		byte[] data = binaryReader2.ReadBytes(12);
		options.AddFile("creditsLinesBmp.dat", data);
	}

	private static void ExtractUnderworldCellarTiles(Options options)
	{
		using BinaryReader reader = new BinaryReader(options.OpenRom());
		Bitmap bitmap = new Bitmap(256, 64);
		ExtractUnderworldCellarTilesDebug(reader, bitmap);
		options.AddFile("underworldCellarTilesDebug.png", bitmap);
		ExtractUnderworldCellarMobs(options, reader);
	}

	private static void ExtractUnderworldCellarMobs(Options options, BinaryReader reader)
	{
		reader.BaseStream.Position = 92556L;
		byte[] array = reader.ReadBytes(56);
		for (int i = 0; i < 16; i++)
		{
			array[i] = byte.MaxValue;
		}
		WriteListFile(options, "uwCellarPrimaryMobs.list", array);
		reader.BaseStream.Position = 92612L;
		byte[] items = reader.ReadBytes(64);
		WriteListFile(options, "uwCellarSecondaryMobs.list", items);
	}

	private static void ExtractUnderworldCellarTilesDebug(BinaryReader reader, Bitmap bmp)
	{
		reader.BaseStream.Position = 92556L;
		byte[] array = reader.ReadBytes(56);
		reader.BaseStream.Position = 92612L;
		byte[] array2 = reader.ReadBytes(64);
		int num = 0;
		int num2 = 0;
		Color[] paletteStandInColors = GetPaletteStandInColors();
		byte[] array3 = new byte[4];
		for (int i = 0; i < 56; i++)
		{
			if (i < 16)
			{
				int num3 = i * 4;
				for (int j = 0; j < 4; j++)
				{
					array3[j] = array2[num3 + j];
				}
				DrawBgSquare(reader, bmp, paletteStandInColors, num, num2, 49451, array3);
			}
			else
			{
				byte b = array[i];
				for (int k = 0; k < 4; k++)
				{
					array3[k] = (byte)(b + k);
				}
				DrawBgSquare(reader, bmp, paletteStandInColors, num, num2, 49451, array3);
			}
			if (i % 16 == 15)
			{
				num = 0;
				num2 += 16;
			}
			else
			{
				num += 16;
			}
		}
	}

	private static void ExtractUnderworldTiles(Options options)
	{
		using BinaryReader reader = new BinaryReader(options.OpenRom());
		Bitmap bitmap = new Bitmap(256, 64);
		ExtractUnderworldTilesDebug(reader, bitmap);
		options.AddFile("underworldTilesDebug.png", bitmap);
		bitmap.Dispose();
		bitmap = new Bitmap(128, 128);
		ExtractUnderworldTiles(reader, bitmap);
		options.AddFile("underworldTiles.png", bitmap);
		bitmap.Dispose();
		bitmap = new Bitmap(256, 176);
		ExtractUnderworldWalls(reader, bitmap);
		options.AddFile("underworldWalls.png", bitmap);
		bitmap.Dispose();
		bitmap = new Bitmap(256, 256);
		ExtractUnderworldDoors(reader, bitmap);
		options.AddFile("underworldDoors.png", bitmap);
		bitmap.Dispose();
		ExtractUnderworldMobs(options, reader);
		ExtractUnderworldTileBehaviors(options, reader);
	}

	private static void ExtractUnderworldMobs(Options options, BinaryReader reader)
	{
		reader.BaseStream.Position = 91944L;
		byte[] items = reader.ReadBytes(8);
		WriteListFile(options, "uwPrimaryMobs.list", items);
	}

	private static void ExtractUnderworldTilesDebug(BinaryReader reader, Bitmap bmp)
	{
		reader.BaseStream.Position = 91944L;
		byte[] array = reader.ReadBytes(8);
		int num = 0;
		int num2 = 0;
		Color[] paletteStandInColors = GetPaletteStandInColors();
		byte[] array2 = new byte[4];
		for (int i = 0; i < 8; i++)
		{
			byte b = array[i];
			if (b < 112 || b > 242)
			{
				for (int j = 0; j < 4; j++)
				{
					array2[j] = b;
				}
				DrawBgSquare(reader, bmp, paletteStandInColors, num, num2, 49451, array2);
			}
			else
			{
				for (int k = 0; k < 4; k++)
				{
					array2[k] = (byte)(b + k);
				}
				DrawBgSquare(reader, bmp, paletteStandInColors, num, num2, 49451, array2);
			}
			if (i % 16 == 15)
			{
				num = 0;
				num2 += 16;
			}
			else
			{
				num += 16;
			}
		}
	}

	private static void ExtractUnderworldTiles(BinaryReader reader, Bitmap bmp)
	{
		Color[] paletteStandInColors = GetPaletteStandInColors();
		for (int i = 0; i < 256; i++)
		{
			SeekBgTile(reader, 49451, i);
			DrawTile(reader, bmp, paletteStandInColors, i % 16 * 8, i / 16 * 8);
		}
	}

	private static void ExtractUnderworldWalls(BinaryReader reader, Bitmap bmp)
	{
		reader.BaseStream.Position = 90032L;
		byte[] array = reader.ReadBytes(78);
		Color[] paletteStandInColors = GetPaletteStandInColors();
		int num = 0;
		int num2 = 0;
		byte[,] array2 = new byte[22, 32];
		for (int i = 0; i < 78; i++)
		{
			if (array[i] != 0)
			{
				byte b = array[i];
				array2[num + 1, num2 + 1] = b;
				b = array[i];
				if (b != 245 && b != 222)
				{
					b++;
				}
				array2[10 - num + 10, num2 + 1] = b;
				b = array[i];
				switch (b)
				{
				case 220:
				case 222:
					b++;
					break;
				default:
					b += 2;
					break;
				case 224:
				case 245:
					break;
				}
				array2[10 - num + 10, 12 - num2 + 16 + 2] = b;
				b = array[i];
				switch (b)
				{
				case 222:
				case 224:
					b++;
					break;
				default:
					b += 3;
					break;
				case 220:
				case 245:
					break;
				}
				array2[num + 1, 12 - num2 + 16 + 2] = b;
			}
			num++;
			if (num == 10 || array[i] == 0)
			{
				num2++;
				num = 0;
			}
		}
		for (int j = 0; j < 32; j++)
		{
			array2[0, j] = 246;
			array2[21, j] = 246;
		}
		for (int k = 0; k < 20; k++)
		{
			array2[k + 1, 0] = 246;
			array2[k + 1, 31] = 246;
		}
		for (int l = 0; l < 22; l++)
		{
			for (int m = 0; m < 32; m++)
			{
				byte b2 = array2[l, m];
				if (b2 != 0)
				{
					SeekBgTile(reader, 49451, b2);
					DrawTile(reader, bmp, paletteStandInColors, m * 8, l * 8);
				}
			}
		}
		bmp.Blacken(224, 72, 32, 32);
		bmp.Blacken(0, 72, 32, 32);
		bmp.Blacken(112, 144, 32, 32);
		bmp.Blacken(112, 0, 32, 32);
	}

	private static void ExtractUnderworldDoors(BinaryReader reader, Bitmap bmp)
	{
		reader.BaseStream.Position = 90110L;
		byte[] array = reader.ReadBytes(60);
		reader.BaseStream.Position = 90170L;
		byte[] array2 = reader.ReadBytes(60);
		reader.BaseStream.Position = 90230L;
		byte[] array3 = reader.ReadBytes(60);
		reader.BaseStream.Position = 90290L;
		byte[] array4 = reader.ReadBytes(60);
		Color[] paletteStandInColors = GetPaletteStandInColors();
		int num = 0;
		bool flag = false;
		int num2 = 0;
		while (num2 < 2)
		{
			int num3 = 0;
			for (int i = 0; i < 5; i++)
			{
				int num4 = i * 32;
				int num5 = 0;
				int num6 = 0;
				int num7 = 0;
				while (num7 < 12)
				{
					int num8 = 0;
					if (!flag || num5 > 0)
					{
						num8 = array3[num3];
						SeekBgTile(reader, 49451, num8);
						DrawTile(reader, bmp, paletteStandInColors, num4 + num6 * 8, num5 * 8 + num);
					}
					if (!flag || num5 < 2)
					{
						num8 = array4[num3];
						SeekBgTile(reader, 49451, num8);
						DrawTile(reader, bmp, paletteStandInColors, num4 + num6 * 8, num5 * 8 + num + 40);
					}
					num5++;
					if (num5 == 3)
					{
						num6++;
						num5 -= 3;
					}
					num7++;
					num3++;
				}
			}
			for (int j = 0; j < 2; j++)
			{
				DrawUWBorderLineH(reader, bmp, paletteStandInColors, 0, j * 8 + num + 24, 20);
			}
			num3 = 0;
			for (int k = 0; k < 5; k++)
			{
				int num9 = k * 32;
				int num5 = 0;
				int num6 = 0;
				int num10 = 0;
				while (num10 < 12)
				{
					if (!flag || num6 > 0)
					{
						int t = array[num3];
						SeekBgTile(reader, 49451, t);
						DrawTile(reader, bmp, paletteStandInColors, num9 + num6 * 8, num5 * 8 + num + 64);
					}
					if (!flag || num6 < 2)
					{
						int t = array2[num3];
						SeekBgTile(reader, 49451, t);
						DrawTile(reader, bmp, paletteStandInColors, num9 + num6 * 8 + 8, num5 * 8 + num + 96);
					}
					num5++;
					if (num5 % 2 == 0)
					{
						num6++;
						num5 -= 2;
						if (num6 == 3)
						{
							num6 = 0;
							num5 = 2;
						}
					}
					num10++;
					num3++;
				}
				DrawUWBorderLineV(reader, bmp, paletteStandInColors, num9 + 24, num + 64, 4);
				DrawUWBorderLineV(reader, bmp, paletteStandInColors, num9, num + 96, 4);
			}
			flag = true;
			num2++;
			num += 128;
		}
	}

	private static void DrawUWBorderLineH(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int length)
	{
		for (int i = 0; i < length; i++)
		{
			SeekBgTile(reader, 49451, 246);
			DrawTile(reader, bmp, colors, x + i * 8, y);
		}
	}

	private static void DrawUWBorderLineV(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int length)
	{
		for (int i = 0; i < length; i++)
		{
			SeekBgTile(reader, 49451, 246);
			DrawTile(reader, bmp, colors, x, y + i * 8);
		}
	}

	private static void ExtractOverworldTiles(Options options)
	{
		using BinaryReader reader = new BinaryReader(options.OpenRom());
		Bitmap bitmap = new Bitmap(256, 64);
		ExtractOverworldTilesDebug(reader, bitmap);
		options.AddFile("overworldTilesDebug.png", bitmap);
		bitmap.Dispose();
		bitmap = new Bitmap(128, 128);
		ExtractOverworldTiles(reader, bitmap);
		options.AddFile("overworldTiles.png", bitmap);
		bitmap.Dispose();
		ExtractOverworldMobs(options, reader);
		ExtractOverworldTileBehaviors(options, reader);
	}

	private static void ExtractOverworldMobs(Options options, BinaryReader reader)
	{
		reader.BaseStream.Position = 92556L;
		byte[] array = reader.ReadBytes(56);
		reader.BaseStream.Position = 92550L;
		byte[] array2 = reader.ReadBytes(6);
		for (int i = 0; i < 16; i++)
		{
			array[i] = byte.MaxValue;
		}
		for (int j = 16; j < 56; j++)
		{
			int num = array[j];
			if (num >= 229 && num <= 234)
			{
				array[j] = array2[num - 229];
			}
		}
		WriteListFile(options, "owPrimaryMobs.list", array);
		reader.BaseStream.Position = 92612L;
		byte[] items = reader.ReadBytes(64);
		WriteListFile(options, "owSecondaryMobs.list", items);
	}

	private static void ExtractOverworldTilesDebug(BinaryReader reader, Bitmap bmp)
	{
		reader.BaseStream.Position = 92556L;
		byte[] primaries = reader.ReadBytes(56);
		reader.BaseStream.Position = 92612L;
		byte[] secondaries = reader.ReadBytes(64);
		reader.BaseStream.Position = 92550L;
		byte[] secrets = reader.ReadBytes(6);
		int num = 0;
		int num2 = 0;
		Color[] paletteStandInColors = GetPaletteStandInColors();
		byte[] array = new byte[4];
		for (int i = 0; i < 56; i++)
		{
			GetOverworldMobTiles(i, primaries, secondaries, secrets, array);
			DrawBgSquare(reader, bmp, paletteStandInColors, num, num2, 51531, array);
			if (i % 16 == 15)
			{
				num = 0;
				num2 += 16;
			}
			else
			{
				num += 16;
			}
		}
	}

	private static void GetOverworldMobTiles(int i, byte[] primaries, byte[] secondaries, byte[] secrets, byte[] tileIndexes)
	{
		if (i < 16)
		{
			int num = i * 4;
			for (int j = 0; j < 4; j++)
			{
				tileIndexes[j] = secondaries[num + j];
			}
			return;
		}
		byte b = primaries[i];
		if (b >= 229 && b <= 234)
		{
			b = secrets[b - 229];
		}
		for (int k = 0; k < 4; k++)
		{
			tileIndexes[k] = (byte)(b + k);
		}
	}

	private static void ExtractOverworldTiles(BinaryReader reader, Bitmap bmp)
	{
		Color[] paletteStandInColors = GetPaletteStandInColors();
		for (int i = 0; i < 256; i++)
		{
			SeekBgTile(reader, 51531, i);
			DrawTile(reader, bmp, paletteStandInColors, i % 16 * 8, i / 16 * 8);
		}
	}

	private static bool IsWalkable(int t)
	{
		switch (t)
		{
		case 141:
		case 145:
		case 156:
		case 172:
		case 173:
		case 204:
		case 210:
		case 213:
		case 223:
			return true;
		default:
			if (t < 137)
			{
				return true;
			}
			return false;
		}
	}

	private static TileAction GetAction(int t)
	{
		switch (t)
		{
		case 11:
			return TileAction.Raft;
		case 12:
		case 15:
			return TileAction.Cave;
		case 18:
			return TileAction.Stairs;
		case 20:
			return TileAction.Ghost;
		case 38:
			return TileAction.Push;
		case 39:
			return TileAction.Bomb;
		case 40:
			return TileAction.Burn;
		case 41:
			return TileAction.Headstone;
		case 42:
			return TileAction.Armos;
		case 43:
			return TileAction.Armos;
		case 44:
			return TileAction.Armos;
		default:
			if ((t >= 5 && t <= 9) || (t >= 21 && t <= 24))
			{
				return TileAction.Ladder;
			}
			return TileAction.None;
		}
	}

	private static void ExtractOverworldTileAttrs(Options options)
	{
		int[] array = new int[56];
		TileAction[] array2 = new TileAction[56];
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 92556L;
			byte[] array3 = binaryReader.ReadBytes(56);
			binaryReader.BaseStream.Position = 92612L;
			byte[] array4 = binaryReader.ReadBytes(64);
			binaryReader.BaseStream.Position = 92550L;
			byte[] array5 = binaryReader.ReadBytes(6);
			for (int i = 0; i < 56; i++)
			{
				int num = 0;
				int num2 = 1;
				if (i < 16)
				{
					int num3 = i * 4;
					for (int j = 0; j < 4; j++)
					{
						if (!IsWalkable(array4[num3 + j]))
						{
							num |= num2;
						}
						num2 <<= 1;
					}
				}
				else
				{
					byte b = array3[i];
					if (b >= 229 && b <= 234)
					{
						b = array5[b - 229];
					}
					for (int k = 0; k < 4; k++)
					{
						if (!IsWalkable((byte)(b + k)))
						{
							num |= num2;
						}
						num2 <<= 1;
					}
				}
				array[i] = num;
				array2[i] = GetAction(i);
			}
		}
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream("overworldTileAttrs.dat"));
		for (int l = 0; l < 56; l++)
		{
			byte value = (byte)(array[l] | ((int)array2[l] << 4));
			binaryWriter.Write(value);
		}
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static void ExtractOverworldTileBehaviors(Options options, BinaryReader reader)
	{
		reader.BaseStream.Position = 92556L;
		byte[] primaries = reader.ReadBytes(56);
		reader.BaseStream.Position = 92612L;
		byte[] secondaries = reader.ReadBytes(64);
		reader.BaseStream.Position = 92550L;
		byte[] secrets = reader.ReadBytes(6);
		byte[] array = new byte[256];
		for (int i = 0; i < 256; i++)
		{
			if (IsWalkable(i))
			{
				array[i] = 0;
			}
			else
			{
				array[i] = 6;
			}
		}
		byte[] array2 = new byte[4];
		for (int j = 0; j < 56; j++)
		{
			TileBehavior tileBehavior = TileBehavior.None;
			TileAction action = GetAction(j);
			GetOverworldMobTiles(j, primaries, secondaries, secrets, array2);
			if (action == TileAction.Ladder)
			{
				tileBehavior = TileBehavior.Water;
			}
			else if (action == TileAction.Cave)
			{
				tileBehavior = TileBehavior.Cave;
			}
			else if (action == TileAction.Stairs)
			{
				tileBehavior = TileBehavior.Stairs;
			}
			else if (action == TileAction.Ghost)
			{
				tileBehavior = TileBehavior.Ghost0;
			}
			else
			{
				if (action != TileAction.Armos)
				{
					continue;
				}
				tileBehavior = TileBehavior.Armos0;
			}
			bool flag = false;
			for (int k = 1; k < 4; k++)
			{
				flag = IsWalkable(array2[0]) ^ IsWalkable(array2[k]);
				if (flag)
				{
					break;
				}
			}
			for (int l = 0; l < 4; l++)
			{
				int num = array2[l];
				if (!flag || !IsWalkable(num))
				{
					array[num] = (byte)tileBehavior;
				}
			}
		}
		array[116] = 2;
		array[117] = 2;
		array[132] = 1;
		array[133] = 1;
		array[134] = 1;
		array[135] = 1;
		array[113] = 0;
		array[114] = 0;
		array[115] = 0;
		options.AddFile("owTileBehaviors.dat", array);
	}

	private static bool IsUnderworldWalkable(int t)
	{
		if (t < 120)
		{
			return true;
		}
		return false;
	}

	private static TileAction GetUnderworldAction(int t)
	{
		return t switch
		{
			4 => TileAction.Stairs, 
			6 => TileAction.Ladder, 
			_ => TileAction.None, 
		};
	}

	private static void ExtractUnderworldTileAttrs(Options options)
	{
		int[] array = new int[9];
		TileAction[] array2 = new TileAction[9];
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 91944L;
			byte[] array3 = binaryReader.ReadBytes(8);
			for (int i = 0; i < 8; i++)
			{
				int num = 0;
				int num2 = 1;
				byte b = array3[i];
				if (b < 112 || b > 242)
				{
					for (int j = 0; j < 4; j++)
					{
						if (!IsUnderworldWalkable(b))
						{
							num |= num2;
						}
						num2 <<= 1;
					}
				}
				else
				{
					for (int k = 0; k < 4; k++)
					{
						if (!IsUnderworldWalkable((byte)(b + k)))
						{
							num |= num2;
						}
						num2 <<= 1;
					}
				}
				array[i] = num;
				array2[i] = GetUnderworldAction(i);
			}
		}
		array[8] = 15;
		array2[8] = TileAction.None;
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream("underworldTileAttrs.dat"));
		for (int l = 0; l < array.Length; l++)
		{
			byte value = (byte)(array[l] | ((int)array2[l] << 4));
			binaryWriter.Write(value);
		}
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static void ExtractUnderworldCellarTileAttrs(Options options)
	{
		int[] array = new int[56];
		TileAction[] array2 = new TileAction[56];
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 92556L;
			byte[] array3 = binaryReader.ReadBytes(56);
			binaryReader.BaseStream.Position = 92612L;
			byte[] array4 = binaryReader.ReadBytes(64);
			for (int i = 0; i < 56; i++)
			{
				int num = 0;
				int num2 = 1;
				if (i < 16)
				{
					int num3 = i * 4;
					for (int j = 0; j < 4; j++)
					{
						if (!IsUnderworldWalkable(array4[num3 + j]))
						{
							num |= num2;
						}
						num2 <<= 1;
					}
				}
				else
				{
					byte b = array3[i];
					for (int k = 0; k < 4; k++)
					{
						if (!IsUnderworldWalkable((byte)(b + k)))
						{
							num |= num2;
						}
						num2 <<= 1;
					}
				}
				array[i] = num;
			}
		}
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream("underworldCellarTileAttrs.dat"));
		for (int l = 0; l < 56; l++)
		{
			byte value = (byte)(array[l] | ((int)array2[l] << 4));
			binaryWriter.Write(value);
		}
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static void ExtractUnderworldTileBehaviors(Options options, BinaryReader reader)
	{
		byte[] array = new byte[256];
		for (int i = 0; i < 256; i++)
		{
			if (IsUnderworldWalkable(i))
			{
				array[i] = 0;
			}
			else
			{
				array[i] = 6;
			}
		}
		reader.BaseStream.Position = 90032L;
		byte[] array2 = reader.ReadBytes(78);
		for (int j = 0; j < 78; j++)
		{
			int num = array2[j];
			if (num != 0)
			{
				array[num] = 41;
				num = array2[j];
				if (num != 245 && num != 222)
				{
					num++;
				}
				array[num] = 41;
				num = array2[j];
				switch (num)
				{
				case 220:
				case 222:
					num++;
					break;
				default:
					num += 2;
					break;
				case 224:
				case 245:
					break;
				}
				array[num] = 41;
				num = array2[j];
				switch (num)
				{
				case 222:
				case 224:
					num++;
					break;
				default:
					num += 3;
					break;
				case 220:
				case 245:
					break;
				}
				array[num] = 41;
			}
		}
		for (int k = 120; k < 140; k++)
		{
			array[k] = 41;
		}
		array[246] = 41;
		array[244] = 5;
		array[112] = 3;
		string name = "uwTileBehaviors.dat";
		options.AddFile(name, array);
	}

	private static void ExtractOverworldMap(Options options)
	{
		byte[] data = null;
		ushort[] array = null;
		byte[] buffer = null;
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 87080L;
			data = binaryReader.ReadBytes(1984);
			binaryReader.BaseStream.Position = 105759L;
			array = new ushort[16];
			for (int i = 0; i < 16; i++)
			{
				array[i] = (ushort)(binaryReader.ReadUInt16() - array[0]);
			}
			array[0] = 0;
			binaryReader.BaseStream.Position = 89064L;
			buffer = binaryReader.ReadBytes(964);
		}
		string name = "overworldRoomCols.dat";
		options.AddFile(name, data);
		name = "overworldCols.tab";
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		binaryWriter.Write((ushort)array.Length);
		for (int j = 0; j < array.Length; j++)
		{
			ushort value = (ushort)(array[j] - array[0]);
			binaryWriter.Write(value);
		}
		binaryWriter.Write(buffer);
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static void ExtractUnderworldMap(Options options)
	{
		byte[] buffer = null;
		ushort[] array = null;
		byte[] buffer2 = null;
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 90350L;
			buffer = binaryReader.ReadBytes(768);
			binaryReader.BaseStream.Position = 91924L;
			array = new ushort[10];
			for (int i = 0; i < 10; i++)
			{
				array[i] = (ushort)(binaryReader.ReadUInt16() - array[0]);
			}
			array[0] = 0;
			binaryReader.BaseStream.Position = 90854L;
			buffer2 = binaryReader.ReadBytes(222);
		}
		string name = "underworldRoomCols.dat";
		using (OptionsStream optionsStream = options.AddStream(name))
		{
			byte[] array2 = new byte[4];
			for (int j = 0; j < 64; j++)
			{
				optionsStream.Write(buffer, j * 12, 12);
				optionsStream.Write(array2, 0, array2.Length);
			}
		}
		name = "underworldCols.tab";
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		binaryWriter.Write((ushort)array.Length);
		for (int k = 0; k < array.Length; k++)
		{
			ushort value = (ushort)(array[k] - array[0]);
			binaryWriter.Write(value);
		}
		binaryWriter.Write(buffer2);
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static void ExtractUnderworldCellarMap(Options options)
	{
		byte[] data = null;
		ushort[] array = null;
		byte[] buffer = null;
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 91076L;
			data = binaryReader.ReadBytes(32);
			array = new ushort[1];
			binaryReader.BaseStream.Position = 91108L;
			buffer = binaryReader.ReadBytes(34);
		}
		string name = "underworldCellarRoomCols.dat";
		options.AddFile(name, data);
		name = "underworldCellarCols.tab";
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		binaryWriter.Write((ushort)array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			ushort value = (ushort)(array[i] - array[0]);
			binaryWriter.Write(value);
		}
		binaryWriter.Write(buffer);
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static OWRoomAttrs ReadOverworldRoomAttrs(BinaryReader reader)
	{
		OWRoomAttrs oWRoomAttrs = new OWRoomAttrs();
		reader.BaseStream.Position = 103220L;
		oWRoomAttrs.monsterCounts = reader.ReadBytes(4);
		reader.BaseStream.Position = 99344L;
		oWRoomAttrs.outer = reader.ReadBytes(128);
		reader.BaseStream.Position = 99472L;
		oWRoomAttrs.inner = reader.ReadBytes(128);
		reader.BaseStream.Position = 99600L;
		oWRoomAttrs.monsterListIDs = reader.ReadBytes(128);
		reader.BaseStream.Position = 99728L;
		oWRoomAttrs.worldLayout = reader.ReadBytes(128);
		reader.BaseStream.Position = 99984L;
		oWRoomAttrs.other = reader.ReadBytes(128);
		return oWRoomAttrs;
	}

	private static void WriteConvertedOWRoomAttrs(BinaryWriter writer, int index, OWRoomAttrs roomAttrs)
	{
		int num = roomAttrs.outer[index] & 3;
		int num2 = (roomAttrs.outer[index] & 4) >> 2;
		int num3 = (roomAttrs.outer[index] & 8) >> 3;
		int num4 = (roomAttrs.outer[index] & 0xF0) >> 4;
		int num5 = roomAttrs.inner[index] & 3;
		int num6 = (roomAttrs.inner[index] & 0xFC) >> 2;
		int num7 = roomAttrs.monsterListIDs[index] & 0x3F;
		int num8 = (roomAttrs.monsterListIDs[index] & 0xC0) >> 6;
		int num9 = roomAttrs.worldLayout[index] & 0x7F;
		int num10 = (roomAttrs.worldLayout[index] & 0x80) >> 7;
		int num11 = roomAttrs.other[index] & 7;
		int num12 = (roomAttrs.other[index] & 8) >> 3;
		int num13 = (roomAttrs.other[index] & 0x30) >> 4;
		int num14 = (roomAttrs.other[index] & 0xC0) >> 6;
		byte value = (byte)num9;
		writer.Write(value);
		int num15 = roomAttrs.monsterCounts[num8] & 0xF;
		value = (byte)num;
		value |= (byte)(num5 << 2);
		value |= (byte)(num15 << 4);
		writer.Write(value);
		value = (byte)num7;
		value |= (byte)(num10 << 6);
		writer.Write(value);
		value = (byte)num4;
		value |= (byte)(num11 << 4);
		writer.Write(value);
		value = (byte)num6;
		value |= (byte)(num14 << 6);
		writer.Write(value);
		value = (byte)num13;
		value |= (byte)(num3 << 2);
		value |= (byte)(num12 << 3);
		value |= (byte)(num2 << 4);
		writer.Write(value);
		writer.Write((byte)0);
	}

	private static void ExtractOverworldMapAttrs(Options options)
	{
		OWRoomAttrs roomAttrs = null;
		using (BinaryReader reader = new BinaryReader(options.OpenRom()))
		{
			roomAttrs = ReadOverworldRoomAttrs(reader);
		}
		string name = "overworldRoomAttr.dat";
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		for (int i = 0; i < 128; i++)
		{
			WriteConvertedOWRoomAttrs(binaryWriter, i, roomAttrs);
		}
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static UWRoomAttrs ReadUnderworldRoomAttrs(BinaryReader reader, int uwLevelGroup)
	{
		UWRoomAttrs uWRoomAttrs = new UWRoomAttrs();
		int num = 768 * uwLevelGroup;
		reader.BaseStream.Position = 103472L;
		uWRoomAttrs.monsterCounts = reader.ReadBytes(4);
		reader.BaseStream.Position = 100112 + num;
		uWRoomAttrs.outerSN = reader.ReadBytes(128);
		reader.BaseStream.Position = 100240 + num;
		uWRoomAttrs.innerEW = reader.ReadBytes(128);
		reader.BaseStream.Position = 100368 + num;
		uWRoomAttrs.monsterListIDs = reader.ReadBytes(128);
		reader.BaseStream.Position = 100496 + num;
		uWRoomAttrs.worldLayout = reader.ReadBytes(128);
		reader.BaseStream.Position = 100624 + num;
		uWRoomAttrs.items = reader.ReadBytes(128);
		reader.BaseStream.Position = 100752 + num;
		uWRoomAttrs.special = reader.ReadBytes(128);
		return uWRoomAttrs;
	}

	private static void WriteConvertedUWRoomAttrs(BinaryWriter writer, int index, UWRoomAttrs roomAttrs)
	{
		int num = roomAttrs.outerSN[index];
		int num2 = roomAttrs.innerEW[index];
		int num3 = roomAttrs.outerSN[index] & 3;
		int num4 = (roomAttrs.outerSN[index] >> 2) & 7;
		int num5 = (roomAttrs.outerSN[index] >> 5) & 7;
		int num6 = roomAttrs.innerEW[index] & 3;
		int num7 = (roomAttrs.innerEW[index] >> 2) & 7;
		int num8 = (roomAttrs.innerEW[index] >> 5) & 7;
		int num9 = roomAttrs.monsterListIDs[index] & 0x3F;
		int num10 = (roomAttrs.monsterListIDs[index] >> 6) & 3;
		int num11 = roomAttrs.worldLayout[index] & 0x3F;
		int num12 = (roomAttrs.worldLayout[index] >> 6) & 1;
		int num13 = (roomAttrs.worldLayout[index] >> 7) & 1;
		int num14 = roomAttrs.items[index] & 0x1F;
		int num15 = (roomAttrs.items[index] >> 5) & 3;
		int num16 = (roomAttrs.items[index] >> 7) & 1;
		int num17 = roomAttrs.special[index] & 7;
		int num18 = (roomAttrs.special[index] >> 4) & 3;
		byte value = (byte)num11;
		writer.Write(value);
		int num19 = roomAttrs.monsterCounts[num10] & 0xF;
		value = (byte)num3;
		value |= (byte)(num6 << 2);
		value |= (byte)(num19 << 4);
		writer.Write(value);
		value = (byte)num9;
		value |= (byte)(num13 << 6);
		writer.Write(value);
		if (num11 == 62 || num11 == 63)
		{
			value = (byte)num;
		}
		else
		{
			value = (byte)num4;
			value |= (byte)(num5 << 3);
		}
		writer.Write(value);
		if (num11 == 62 || num11 == 63)
		{
			value = (byte)num2;
		}
		else
		{
			value = (byte)num7;
			value |= (byte)(num8 << 3);
		}
		writer.Write(value);
		value = (byte)num14;
		value |= (byte)(num18 << 5);
		writer.Write(value);
		value = (byte)num17;
		value |= (byte)(num12 << 3);
		value |= (byte)(num16 << 4);
		value |= (byte)(num15 << 5);
		writer.Write(value);
	}

	private static void ExtractUnderworldMapAttrs(Options options)
	{
		for (int i = 0; i < 4; i++)
		{
			ExtractUnderworldMapAttrs(options, i);
		}
	}

	private static void ExtractUnderworldMapAttrs(Options options, int uwLevelGroup)
	{
		UWRoomAttrs roomAttrs = null;
		using (BinaryReader reader = new BinaryReader(options.OpenRom()))
		{
			roomAttrs = ReadUnderworldRoomAttrs(reader, uwLevelGroup);
		}
		string name = $"underworldRoomAttr{uwLevelGroup}.dat";
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		for (int i = 0; i < 128; i++)
		{
			WriteConvertedUWRoomAttrs(binaryWriter, i, roomAttrs);
		}
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static void ExtractOverworldMapSparseAttrs(Options options)
	{
		byte[] roomIds = null;
		byte[] xs = null;
		byte[] roomIds2 = new byte[2] { 63, 85 };
		byte[] roomIds3 = new byte[2] { 97, 27 };
		byte[] exitDirs = new byte[2] { 1, 2 };
		byte[][] array = new byte[2][];
		byte[] roomIds4 = new byte[1] { 31 };
		byte[] bytes = new byte[1] { 8 };
		byte[] roomIds5 = null;
		byte[] roomIds6 = new byte[2] { 57, 67 };
		byte[] array2 = null;
		byte[] array3 = null;
		byte[] roomIds7 = new byte[7] { 11, 14, 15, 34, 52, 60, 116 };
		OWRoomAttrs oWRoomAttrs = null;
		byte y;
		byte roomId;
		byte x;
		byte itemId;
		byte roomId2;
		byte x2;
		byte y2;
		byte itemId2;
		byte[] roomIds8;
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 68803L;
			roomIds = binaryReader.ReadBytes(6);
			binaryReader.BaseStream.Position = 68810L;
			xs = binaryReader.ReadBytes(6);
			binaryReader.BaseStream.Position = 68853L;
			y = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 68802L;
			roomId = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 68809L;
			x = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 68869L;
			itemId = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 96426L;
			roomId2 = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 96414L;
			x2 = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 96416L;
			y2 = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 96410L;
			itemId2 = binaryReader.ReadByte();
			binaryReader.BaseStream.Position = 103236L;
			roomIds8 = binaryReader.ReadBytes(4);
			binaryReader.BaseStream.Position = 28071L;
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = binaryReader.ReadBytes(4);
			}
			binaryReader.BaseStream.Position = 127517L;
			roomIds5 = binaryReader.ReadBytes(6);
			binaryReader.BaseStream.Position = 126838L;
			array2 = binaryReader.ReadBytes(11);
			array3 = new byte[array2.Length];
			for (int j = 0; j < array2.Length; j++)
			{
				array3[j] = 105;
			}
			oWRoomAttrs = ReadOverworldRoomAttrs(binaryReader);
			oWRoomAttrs.outer[60] = 114;
			oWRoomAttrs.outer[116] = 114;
			oWRoomAttrs.inner[14] = 123;
			oWRoomAttrs.inner[15] = 131;
			oWRoomAttrs.inner[34] = 132;
			oWRoomAttrs.inner[52] = 11;
			oWRoomAttrs.inner[60] = 15;
			oWRoomAttrs.inner[69] = 18;
			oWRoomAttrs.inner[116] = 122;
			oWRoomAttrs.monsterListIDs[11] = 47;
			oWRoomAttrs.worldLayout[11] = 123;
			oWRoomAttrs.worldLayout[60] = 123;
			oWRoomAttrs.worldLayout[116] = 90;
			oWRoomAttrs.other[60] = 1;
			oWRoomAttrs.other[116] = 0;
		}
		string name = "overworldRoomSparseAttr.tab";
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		ushort[] array4 = new ushort[11];
		int num = 0;
		int num2 = 24;
		binaryWriter.BaseStream.Position = num2;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRoomXY(binaryWriter, roomIds, xs, y);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRoomItem(binaryWriter, roomId, x, y, itemId);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRooms(binaryWriter, roomIds2);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRoomItem(binaryWriter, roomId2, x2, y2, itemId2);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRooms(binaryWriter, roomIds8);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRoomMaze(binaryWriter, roomIds3, exitDirs, array);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRoomByte(binaryWriter, roomIds4, bytes);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRooms(binaryWriter, roomIds5);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRoomPos(binaryWriter, array2, array3);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRooms(binaryWriter, roomIds6);
		num++;
		array4[num] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
		WriteRoomAttrReplacements(binaryWriter, roomIds7, oWRoomAttrs);
		num++;
		Utility.PadStream(binaryWriter.BaseStream);
		binaryWriter.BaseStream.Position = 0L;
		binaryWriter.Write((ushort)array4.Length);
		ushort[] array5 = array4;
		foreach (ushort num3 in array5)
		{
			binaryWriter.Write((ushort)(num3 - num2));
		}
	}

	private static void WriteRoomXY(BinaryWriter writer, byte[] roomIds, byte[] xs, byte y)
	{
		writer.Write((byte)roomIds.Length);
		writer.Write((byte)3);
		for (int i = 0; i < roomIds.Length; i++)
		{
			writer.Write(roomIds[i]);
			writer.Write(xs[i]);
			writer.Write(y);
		}
	}

	private static void WriteRoomItem(BinaryWriter writer, byte roomId, byte x, byte y, byte itemId)
	{
		writer.Write((byte)1);
		writer.Write((byte)4);
		writer.Write(roomId);
		writer.Write(x);
		writer.Write(y);
		writer.Write(itemId);
	}

	private static void WriteRooms(BinaryWriter writer, byte[] roomIds)
	{
		writer.Write((byte)roomIds.Length);
		writer.Write((byte)1);
		foreach (byte value in roomIds)
		{
			writer.Write(value);
		}
	}

	private static void WriteRoomPos(BinaryWriter writer, byte[] roomIds, byte[] positions)
	{
		writer.Write((byte)roomIds.Length);
		writer.Write((byte)2);
		for (int i = 0; i < roomIds.Length; i++)
		{
			writer.Write(roomIds[i]);
			writer.Write(positions[i]);
		}
	}

	private static void WriteRoomMaze(BinaryWriter writer, byte[] roomIds, byte[] exitDirs, byte[][] paths)
	{
		writer.Write((byte)roomIds.Length);
		writer.Write((byte)6);
		for (int i = 0; i < roomIds.Length; i++)
		{
			writer.Write(roomIds[i]);
			writer.Write(exitDirs[i]);
			byte[] array = paths[i];
			foreach (byte value in array)
			{
				writer.Write(value);
			}
		}
	}

	private static void WriteRoomByte(BinaryWriter writer, byte[] roomIds, byte[] bytes)
	{
		writer.Write((byte)roomIds.Length);
		writer.Write((byte)2);
		for (int i = 0; i < roomIds.Length; i++)
		{
			writer.Write(roomIds[i]);
			writer.Write(bytes[i]);
		}
	}

	private static void WriteRoomAttrReplacements(BinaryWriter writer, byte[] roomIds, OWRoomAttrs roomAttrs)
	{
		writer.Write((byte)roomIds.Length);
		writer.Write((byte)7);
		for (int i = 0; i < roomIds.Length; i++)
		{
			writer.Write(roomIds[i]);
			WriteConvertedOWRoomAttrs(writer, roomIds[i], roomAttrs);
		}
	}

	private static void WritePalettes(BinaryWriter writer, byte[] paletteBytes, int paletteByteCount)
	{
		for (int i = 0; i < paletteByteCount; i++)
		{
			byte b = paletteBytes[i];
			if (b >= DefaultSystemPalette.Colors.Length)
			{
				b = 0;
			}
			writer.Write(b);
		}
	}

	private static void ExtractOverworldInfo(Options options)
	{
		string name = "overworldInfo.dat";
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
			binaryReader.BaseStream.Position = 103187L;
			byte[] array = binaryReader.ReadBytes(32);
			binaryReader.BaseStream.Position = 107153L;
			binaryReader.Read(array, 28, 4);
			for (int i = 0; i < 32; i++)
			{
				byte value = array[i];
				binaryWriter.Write(value);
			}
			binaryReader.BaseStream.Position = 103224L;
			byte value2 = binaryReader.ReadByte();
			binaryWriter.Write(value2);
			binaryReader.BaseStream.Position = 103231L;
			byte value3 = binaryReader.ReadByte();
			binaryWriter.Write(value3);
			binaryReader.BaseStream.Position = 103232L;
			byte value4 = binaryReader.ReadByte();
			binaryWriter.Write(value4);
			binaryReader.BaseStream.Position = 103246L;
			byte value5 = binaryReader.ReadByte();
			binaryWriter.Write(value5);
			byte value6 = 2;
			binaryWriter.Write(value6);
			binaryReader.BaseStream.Position = 103235L;
			byte value7 = binaryReader.ReadByte();
			binaryWriter.Write(value7);
			binaryWriter.Write(value7);
			binaryReader.BaseStream.Position = 103229L;
			byte value8 = binaryReader.ReadByte();
			binaryWriter.Write(value8);
			binaryReader.BaseStream.Position = 103236L;
			byte[] buffer = binaryReader.ReadBytes(10);
			binaryWriter.Write(buffer);
			binaryReader.BaseStream.Position = 103225L;
			byte[] buffer2 = binaryReader.ReadBytes(4);
			binaryWriter.Write(buffer2);
			binaryReader.BaseStream.Position = 103247L;
			byte[] buffer3 = binaryReader.ReadBytes(16);
			binaryWriter.Write(buffer3);
			Utility.PadStream(binaryWriter.BaseStream);
			binaryReader.BaseStream.Position = 103308L;
			array = binaryReader.ReadBytes(32);
			WritePalettes(binaryWriter, array, 32);
			binaryReader.BaseStream.Position = 103340L;
			array = binaryReader.ReadBytes(32);
			WritePalettes(binaryWriter, array, 32);
			binaryReader.BaseStream.Position = 103372L;
			array = binaryReader.ReadBytes(32);
			WritePalettes(binaryWriter, array, 32);
			binaryReader.BaseStream.Position = 103404L;
			array = binaryReader.ReadBytes(32);
			binaryWriter.Write(array);
			Utility.PadStream(binaryWriter.BaseStream);
		}
		LevelDirectory levelDirectory = new LevelDirectory();
		levelDirectory.LevelInfoBlock = "overworldInfo.dat";
		levelDirectory.RoomCols = "overworldRoomCols.dat";
		levelDirectory.ColTables = "overworldCols.tab";
		levelDirectory.TileAttrs = "overworldTileAttrs.dat";
		levelDirectory.TilesImage = "overworldTiles.png";
		levelDirectory.PlayerImage = "playerItem.png";
		levelDirectory.PlayerSheet = "playerItemsSheet.tab";
		levelDirectory.NpcImage = "owNpcs.png";
		levelDirectory.NpcSheet = "owNpcsSheet.tab";
		levelDirectory.RoomAttrs = "overworldRoomAttr.dat";
		levelDirectory.LevelInfoEx = "overworldInfoEx.tab";
		levelDirectory.ObjLists = "objLists.tab";
		levelDirectory.Extra1 = "overworldRoomSparseAttr.tab";
		WriteLevelDir(options, 0, 0, levelDirectory);
		WriteLevelDir(options, 1, 0, levelDirectory);
	}

	private static void ExtractUnderworldInfo(Options options)
	{
		for (int i = 0; i < 2; i++)
		{
			for (int j = 1; j < 10; j++)
			{
				ExtractUnderworldInfo(options, i, j);
			}
		}
	}

	private static void ExtractUnderworldInfo(Options options, int quest, int level)
	{
		string text = $"levelInfo_{quest}_{level}.dat";
		string name = text;
		int num = level;
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
			int num2 = 0;
			if (quest == 1)
			{
				binaryReader.BaseStream.Position = 99252L;
				ushort num3 = binaryReader.ReadUInt16();
				binaryReader.BaseStream.Position = 99252 + (level - 1) * 2;
				num2 = binaryReader.ReadUInt16() - num3 + 98687;
				binaryReader.BaseStream.Position = num2 + 10;
				num = binaryReader.ReadByte();
				binaryReader.BaseStream.Position = 99252 + (num - 1) * 2;
				num2 = binaryReader.ReadUInt16() - num3 + 98687;
			}
			int num4 = 252 * num;
			binaryReader.BaseStream.Position = 103184 + num4 + 3;
			byte[] array = binaryReader.ReadBytes(32);
			for (int i = 0; i < 32; i++)
			{
				byte value = array[i];
				binaryWriter.Write(value);
			}
			binaryReader.BaseStream.Position = 103184 + num4 + 40;
			byte value2 = binaryReader.ReadByte();
			binaryWriter.Write(value2);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 47;
			}
			else
			{
				binaryReader.BaseStream.Position = num2 + 6;
			}
			byte value3 = binaryReader.ReadByte();
			binaryWriter.Write(value3);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 48;
			}
			else
			{
				binaryReader.BaseStream.Position = num2 + 7;
			}
			byte value4 = binaryReader.ReadByte();
			binaryWriter.Write(value4);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 62;
			}
			else
			{
				binaryReader.BaseStream.Position = num2 + 21;
			}
			byte value5 = binaryReader.ReadByte();
			binaryWriter.Write(value5);
			byte value6 = (byte)((level < 9) ? 3u : 7u);
			binaryWriter.Write(value6);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 51;
				byte value7 = binaryReader.ReadByte();
				binaryWriter.Write(value7);
			}
			else
			{
				binaryWriter.Write((byte)level);
			}
			binaryWriter.Write((byte)num);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 45;
			}
			else
			{
				binaryReader.BaseStream.Position = num2 + 4;
			}
			byte value8 = binaryReader.ReadByte();
			binaryWriter.Write(value8);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 52;
			}
			else
			{
				binaryReader.BaseStream.Position = num2 + 11;
			}
			byte[] array2 = binaryReader.ReadBytes(10);
			if (quest == 0 && level == 3)
			{
				array2[0] = 15;
			}
			binaryWriter.Write(array2);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 41;
			}
			else
			{
				binaryReader.BaseStream.Position = num2;
			}
			byte[] buffer = binaryReader.ReadBytes(4);
			binaryWriter.Write(buffer);
			if (quest == 0)
			{
				binaryReader.BaseStream.Position = 103184 + num4 + 63;
			}
			else
			{
				binaryReader.BaseStream.Position = num2 + 22;
			}
			byte[] buffer2 = binaryReader.ReadBytes(16);
			binaryWriter.Write(buffer2);
			Utility.PadStream(binaryWriter.BaseStream);
			binaryReader.BaseStream.Position = 103184 + num4 + 124;
			array = binaryReader.ReadBytes(32);
			WritePalettes(binaryWriter, array, 32);
			binaryReader.BaseStream.Position = 103184 + num4 + 156;
			array = binaryReader.ReadBytes(32);
			WritePalettes(binaryWriter, array, 32);
			binaryReader.BaseStream.Position = 103184 + num4 + 188;
			array = binaryReader.ReadBytes(32);
			WritePalettes(binaryWriter, array, 32);
			binaryReader.BaseStream.Position = 103184 + num4 + 220;
			array = binaryReader.ReadBytes(32);
			binaryWriter.Write(array);
			Utility.PadStream(binaryWriter.BaseStream);
		}
		int num5 = 0;
		if (level >= 7)
		{
			num5++;
		}
		if (quest == 1)
		{
			num5 += 2;
		}
		string roomAttrs = $"underworldRoomAttr{num5}.dat";
		string bossImage = bossImageFilenames[num];
		string bossSheet = bossSheetFilenames[num];
		LevelDirectory levelDirectory = new LevelDirectory();
		levelDirectory.LevelInfoBlock = text;
		levelDirectory.RoomCols = "underworldRoomCols.dat";
		levelDirectory.ColTables = "underworldCols.tab";
		levelDirectory.TileAttrs = "underworldTileAttrs.dat";
		levelDirectory.TilesImage = "underworldTiles.png";
		levelDirectory.PlayerImage = "playerItem.png";
		levelDirectory.PlayerSheet = "playerItemsSheet.tab";
		levelDirectory.NpcImage = "uwNpcs.png";
		levelDirectory.NpcSheet = "uwNpcsSheet.tab";
		levelDirectory.BossImage = bossImage;
		levelDirectory.BossSheet = bossSheet;
		levelDirectory.RoomAttrs = roomAttrs;
		levelDirectory.LevelInfoEx = "overworldInfoEx.tab";
		levelDirectory.ObjLists = "objLists.tab";
		levelDirectory.Extra1 = "overworldRoomSparseAttr.tab";
		levelDirectory.Extra2 = "underworldWalls.png";
		levelDirectory.Extra3 = "underworldDoors.png";
		WriteLevelDir(options, quest, level, levelDirectory);
	}

	private static void WriteLevelDir(Options options, int quest, int level, LevelDirectory dir)
	{
		string name = $"levelDir_{quest}_{level}.dat";
		using OptionsStream stream = options.AddStream(name);
		WriteFixedString(stream, dir.LevelInfoBlock, 32);
		WriteFixedString(stream, dir.RoomCols, 32);
		WriteFixedString(stream, dir.ColTables, 32);
		WriteFixedString(stream, dir.TileAttrs, 32);
		WriteFixedString(stream, dir.TilesImage, 32);
		WriteFixedString(stream, dir.PlayerImage, 32);
		WriteFixedString(stream, dir.PlayerSheet, 32);
		WriteFixedString(stream, dir.NpcImage, 32);
		WriteFixedString(stream, dir.NpcSheet, 32);
		WriteFixedString(stream, dir.BossImage, 32);
		WriteFixedString(stream, dir.BossSheet, 32);
		WriteFixedString(stream, dir.RoomAttrs, 32);
		WriteFixedString(stream, dir.LevelInfoEx, 32);
		WriteFixedString(stream, dir.ObjLists, 32);
		WriteFixedString(stream, dir.Extra1, 32);
		WriteFixedString(stream, dir.Extra2, 32);
		WriteFixedString(stream, dir.Extra3, 32);
		WriteFixedString(stream, dir.Extra4, 32);
	}

	private static void WriteFixedString(Stream stream, string s, int length)
	{
		if (s == null)
		{
			s = "";
		}
		if (s.Length >= length)
		{
			throw new ArgumentException("s");
		}
		byte[] bytes = Encoding.ASCII.GetBytes(s);
		stream.Write(bytes, 0, bytes.Length);
		int num = length - bytes.Length;
		for (int i = 0; i < num; i++)
		{
			stream.WriteByte(0);
		}
	}

	private static void ExtractOverworldInfoEx(Options options)
	{
		string name = "overworldInfoEx.tab";
		using BinaryReader reader = new BinaryReader(options.OpenRom());
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		ReadTranslateDelegate[] array = new ReadTranslateDelegate[8] { ReadTranslateOWPondColors, ReadTranslateSpawnSpots, ReadTranslateObjAttrs, ReadTranslateCavePalettes, ReadTranslateCaves, ReadTranslateLevelPersonStringIds, ReadTranslateHitPoints, ReadTranslatePlayerDamage };
		ushort[] array2 = new ushort[8];
		int num = 18;
		binaryWriter.BaseStream.Position = num;
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 4);
			array[i](reader, binaryWriter);
		}
		Utility.PadStream(binaryWriter.BaseStream);
		binaryWriter.BaseStream.Position = 0L;
		binaryWriter.Write((ushort)array2.Length);
		ushort[] array3 = array2;
		foreach (ushort num2 in array3)
		{
			binaryWriter.Write((ushort)(num2 - num));
		}
	}

	private static void ReadTranslateOWPondColors(BinaryReader reader, BinaryWriter writer)
	{
		reader.BaseStream.Position = 130808L;
		byte[] array = reader.ReadBytes(12);
		writer.Write(array.Length);
		writer.Write(array);
	}

	private static void ReadTranslateSpawnSpots(BinaryReader reader, BinaryWriter writer)
	{
		reader.BaseStream.Position = 83550L;
		byte[] array = reader.ReadBytes(36);
		writer.Write(array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			writer.Write(array[i]);
		}
	}

	private static void ReadTranslateObjAttrs(BinaryReader reader, BinaryWriter writer)
	{
		byte[] fieldLengths = new byte[2] { 0, 1 };
		byte[] array = LoadArray8("ObjAttrs", fieldLengths);
		ushort[] array2 = new ushort[128];
		reader.BaseStream.Position = 129791L;
		byte[] array3 = reader.ReadBytes(128);
		for (int i = 0; i < array3.Length; i++)
		{
			array2[i] |= array3[i];
		}
		for (int j = 0; j < array.Length; j++)
		{
			array2[j] |= (ushort)(array[j] << 8);
		}
		for (int k = 1; k < array2.Length; k++)
		{
			array2[k] |= 2048;
		}
		int[] array4 = new int[4] { 7, 6, 9, 9 };
		int[] array5 = new int[4] { 77867, 77874, 77880, 77889 };
		for (int l = 0; l < array5.Length; l++)
		{
			reader.BaseStream.Position = array5[l];
			byte[] array6 = reader.ReadBytes(array4[l]);
			foreach (int num in array6)
			{
				array2[num] = (ushort)(array2[num] & 0xFFFFF1FFu);
				array2[num] |= (ushort)(l << 9);
			}
		}
		for (int n = 0; n < array2.Length; n++)
		{
			writer.Write(array2[n]);
		}
	}

	private static void ReadTranslateCavePalettes(BinaryReader reader, BinaryWriter writer)
	{
		reader.BaseStream.Position = 107120L;
		byte[] array = reader.ReadBytes(8);
		writer.Write(2);
		writer.Write(2);
		WritePalettes(writer, array, array.Length);
	}

	private static void ReadTranslateCaves(BinaryReader reader, BinaryWriter writer)
	{
		reader.BaseStream.Position = 28287L;
		byte[] array = reader.ReadBytes(20);
		reader.BaseStream.Position = 17842L;
		byte[] array2 = reader.ReadBytes(20);
		reader.BaseStream.Position = 99856L;
		byte[] buffer = reader.ReadBytes(60);
		reader.BaseStream.Position = 99916L;
		byte[] buffer2 = reader.ReadBytes(60);
		writer.Write(20);
		for (int i = 0; i < 20; i++)
		{
			byte b = array2[i];
			byte value = (byte)((b & 0xC0u) | (uint)((b & 0x3F) / 2));
			writer.Write(array[i]);
			writer.Write(value);
			writer.Write(buffer, i * 3, 3);
			writer.Write(buffer2, i * 3, 3);
		}
	}

	private static void ReadTranslateLevelPersonStringIds(BinaryReader reader, BinaryWriter writer)
	{
		byte[] array = null;
		reader.BaseStream.Position = 18987L;
		array = reader.ReadBytes(8);
		for (int i = 0; i < array.Length; i++)
		{
			array[i] /= 2;
		}
		writer.Write(array);
		reader.BaseStream.Position = 19057L;
		array = reader.ReadBytes(8);
		for (int j = 0; j < array.Length; j++)
		{
			array[j] /= 2;
		}
		writer.Write(array);
		reader.BaseStream.Position = 19088L;
		array = reader.ReadBytes(4);
		for (int k = 0; k < array.Length; k++)
		{
			array[k] /= 2;
		}
		writer.Write(array);
		for (int l = 0; l < 4; l++)
		{
			writer.Write((byte)0);
		}
	}

	private static void ReadTranslateHitPoints(BinaryReader reader, BinaryWriter writer)
	{
		reader.BaseStream.Position = 129886L;
		byte[] buffer = reader.ReadBytes(128);
		writer.Write(buffer);
	}

	private static void ReadTranslatePlayerDamage(BinaryReader reader, BinaryWriter writer)
	{
		reader.BaseStream.Position = 29386L;
		byte[] buffer = reader.ReadBytes(128);
		writer.Write(buffer);
	}

	private static void ExtractObjLists(Options options)
	{
		byte[] buffer = null;
		ushort[] array = null;
		using (BinaryReader binaryReader = new BinaryReader(options.OpenRom()))
		{
			binaryReader.BaseStream.Position = 83590L;
			buffer = binaryReader.ReadBytes(201);
			binaryReader.BaseStream.Position = 83791L;
			array = new ushort[30];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = binaryReader.ReadUInt16();
			}
		}
		string name = "objLists.tab";
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(name));
		binaryWriter.Write((ushort)array.Length);
		for (int j = 0; j < array.Length; j++)
		{
			ushort value = (ushort)(array[j] - array[0]);
			binaryWriter.Write(value);
		}
		binaryWriter.Write(buffer);
		Utility.PadStream(binaryWriter.BaseStream);
	}

	private static byte[] LoadArray8(string name, byte[] fieldLengths)
	{
		using Stream stream = GetResourceStream("zelda1/" + name + ".csv");
		return DatafileReader.ReadHexArray8(stream, fieldLengths);
	}

	private static Color[] GetPaletteStandInColors()
	{
		return new Color[4]
		{
			Color.FromArgb(0, 0, 0),
			Color.FromArgb(16, 128, 0),
			Color.FromArgb(32, 0, 128),
			Color.FromArgb(48, 128, 128)
		};
	}

	private static Color[] GetPaletteContrastColors()
	{
		return new Color[4]
		{
			Color.FromArgb(0, 0, 0),
			Color.FromArgb(64, 0, 0),
			Color.FromArgb(128, 0, 0),
			Color.FromArgb(192, 0, 0)
		};
	}

	private static void ExtractSprites(Options options)
	{
		using BinaryReader reader = new BinaryReader(options.OpenRom());
		Bitmap bitmap = new Bitmap(128, 128);
		ExtractPlayerItemSprites(reader, bitmap);
		options.AddFile("playerItem.png", bitmap);
		WritePlayerItemSpecs(options);
		bitmap = new Bitmap(128, 128);
		ExtractOverworldNpcSprites(reader, bitmap);
		options.AddFile("owNpcs.png", bitmap);
		WriteOverworldNpcSpecs(options);
		bitmap = new Bitmap(128, 128);
		ExtractUnderworldNpcSprites(reader, bitmap);
		options.AddFile("uwNpcs.png", bitmap);
		WriteUnderworldNpcSpecs(options);
		bitmap = new Bitmap(128, 128);
		ExtractUnderworldBossSpriteGroup(reader, bitmap, "UWBossImage1257", 57323, 0);
		options.AddFile("uwBoss1257.png", bitmap);
		WriteUnderworldBossSpecs(options, "uwBossSheet1257.tab", "UWBossSheet1257.csv");
		bitmap = new Bitmap(128, 128);
		ExtractUnderworldBossSpriteGroup(reader, bitmap, "UWBossImage3468", 58347, 0);
		options.AddFile("uwBoss3468.png", bitmap);
		WriteUnderworldBossSpecs(options, "uwBossSheet3468.tab", "UWBossSheet3468.csv");
		bitmap = new Bitmap(128, 128);
		ExtractUnderworldBossSpriteGroup(reader, bitmap, "UWBossImage9", 59371, 0);
		options.AddFile("uwBoss9.png", bitmap);
		WriteUnderworldBossSpecs(options, "uwBossSheet9.tab", "UWBossSheet9.csv");
	}

	private static ushort[,] LoadSpriteMap(string name)
	{
		using Stream stream = GetResourceStream("zelda1/" + name + ".csv");
		return DatafileReader.ReadHexMap16(stream);
	}

	private static void ExtractPlayerItemSprites(BinaryReader reader, Bitmap bmp)
	{
		ushort[,] array = LoadSpriteMap("PlayerItemsImage");
		Color[] paletteStandInColors = GetPaletteStandInColors();
		int num = 0;
		for (int i = 0; i < 8; i++)
		{
			int num2 = 0;
			for (int j = 0; j < 16; j++)
			{
				ushort num3 = array[i, j];
				int num4 = num3 & 0xFF;
				bool flipX = (num3 & 0x100) != 0;
				bool flipY = (num3 & 0x200) != 0;
				bool flag = (num3 & 0x8000) != 0;
				bool flag2 = false;
				if ((num3 & 0xFF00) == 256 && num4 >= 98 && num4 < 108)
				{
					flag2 = true;
				}
				if (flag2)
				{
					num2--;
				}
				if (!flag)
				{
					DrawHalfSprite(reader, bmp, paletteStandInColors, num2, num, 53611, num4, false, flipX, flipY);
				}
				if (flag2)
				{
					num2++;
				}
				num2 += 8;
			}
			num += 16;
		}
		DrawHalfSprite(reader, bmp, paletteStandInColors, 88, 64, 36495, 142);
		DrawUWBossHalfSprite(reader, bmp, paletteStandInColors, 112, 80, 59371, 242);
		DrawUWBossHalfSprite(reader, bmp, paletteStandInColors, 120, 80, 59371, 244);
	}

	private static void WritePlayerItemSpecs(Options options)
	{
		string name = "playerItemsSheet.tab";
		using Stream inStream = GetResourceStream("zelda1/PlayerItemsSheet.csv");
		using OptionsStream outStream = options.AddStream(name);
		DatafileReader.ConvertSpriteAnimTable(inStream, outStream);
	}

	private static void ExtractOverworldNpcSprites(BinaryReader reader, Bitmap bmp)
	{
		ushort[,] array = LoadSpriteMap("OWNpcsImage");
		Color[] paletteStandInColors = GetPaletteStandInColors();
		int num = 0;
		for (int i = 0; i < 8; i++)
		{
			int num2 = 0;
			for (int j = 0; j < 16; j++)
			{
				ushort num3 = array[i, j];
				int index = num3 & 0xFF;
				bool flipX = (num3 & 0x100) != 0;
				bool flipY = (num3 & 0x200) != 0;
				if ((num3 & 0x8000) == 0)
				{
					DrawHalfSprite(reader, bmp, paletteStandInColors, num2, num, 53611, index, false, flipX, flipY);
				}
				num2 += 8;
			}
			num += 16;
		}
	}

	private static void ExtractUnderworldNpcSprites(BinaryReader reader, Bitmap bmp)
	{
		ExtractUnderworldNpcSpriteGroup(reader, bmp, "UWNpcsImageCommon", 56523, 0);
		ExtractUnderworldNpcSpriteGroup(reader, bmp, "UWNpcsImage127", 56779, 16);
		ExtractUnderworldNpcSpriteGroup(reader, bmp, "UWNpcsImage358", 55435, 48);
		ExtractUnderworldNpcSpriteGroup(reader, bmp, "UWNpcsImage469", 55979, 80);
		Color[] paletteStandInColors = GetPaletteStandInColors();
		DrawHalfSprite(reader, bmp, paletteStandInColors, 96, 0, 0, 68);
	}

	private static void ExtractUnderworldNpcSpriteGroup(BinaryReader reader, Bitmap bmp, string mapResName, int chrBase, int baseY)
	{
		ushort[,] array = LoadSpriteMap(mapResName);
		Color[] paletteStandInColors = GetPaletteStandInColors();
		int num = baseY;
		for (int i = 0; i < 8; i++)
		{
			int num2 = 0;
			for (int j = 0; j < 16; j++)
			{
				ushort num3 = array[i, j];
				int index = num3 & 0xFF;
				bool flipX = (num3 & 0x100) != 0;
				bool flipY = (num3 & 0x200) != 0;
				if ((num3 & 0x8000) == 0)
				{
					DrawUWHalfSprite(reader, bmp, paletteStandInColors, num2, num, chrBase, index, false, flipX, flipY);
				}
				num2 += 8;
			}
			num += 16;
		}
	}

	private static void ExtractUnderworldBossSpriteGroup(BinaryReader reader, Bitmap bmp, string mapResName, int chrBase, int baseY)
	{
		ushort[,] array = LoadSpriteMap(mapResName);
		Color[] paletteStandInColors = GetPaletteStandInColors();
		int num = baseY;
		for (int i = 0; i < 8; i++)
		{
			int num2 = 0;
			for (int j = 0; j < 16; j++)
			{
				ushort num3 = array[i, j];
				int index = num3 & 0xFF;
				bool flipX = (num3 & 0x100) != 0;
				bool flipY = (num3 & 0x200) != 0;
				if ((num3 & 0x8000) == 0)
				{
					DrawUWBossHalfSprite(reader, bmp, paletteStandInColors, num2, num, chrBase, index, false, flipX, flipY);
				}
				num2 += 8;
			}
			num += 16;
		}
	}

	private static void WriteOverworldNpcSpecs(Options options)
	{
		string name = "owNpcsSheet.tab";
		using Stream inStream = GetResourceStream("zelda1/OWNpcsSheet.csv");
		using OptionsStream outStream = options.AddStream(name);
		DatafileReader.ConvertSpriteAnimTable(inStream, outStream);
	}

	private static void WriteUnderworldNpcSpecs(Options options)
	{
		string name = "uwNpcsSheet.tab";
		using Stream inStream = GetResourceStream("zelda1/UWNpcsSheet.csv");
		using OptionsStream outStream = options.AddStream(name);
		DatafileReader.ConvertSpriteAnimTable(inStream, outStream);
	}

	private static void WriteUnderworldBossSpecs(Options options, string fileName, string resName)
	{
		using Stream inStream = GetResourceStream("zelda1/" + resName);
		using OptionsStream outStream = options.AddStream(fileName);
		DatafileReader.ConvertSpriteAnimTable(inStream, outStream);
	}

	private static void ExtractOWSpriteVRAM(Options options)
	{
		using BinaryReader reader = new BinaryReader(options.OpenRom());
		Bitmap bitmap = new Bitmap(128, 128);
		Color[] paletteContrastColors = GetPaletteContrastColors();
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 16; i++)
		{
			int num3 = 0;
			for (int j = 0; j < 16; j++)
			{
				DrawSpriteTile(reader, bitmap, paletteContrastColors, num3, num, 53611, num2);
				num2++;
				num3 += 8;
			}
			num += 8;
		}
		options.AddFile("owSpriteVRAM.png", bitmap);
	}

	private static void DrawTile(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, bool transparent = false, bool flipX = false, bool flipY = false)
	{
		reader.Read(tileBuf, 0, tileBuf.Length);
		for (int i = 0; i < 8; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				int num = (tileBuf[i] >> 7 - j) & 1;
				int num2 = (tileBuf[i + 8] >> 7 - j) & 1;
				int num3 = num | (num2 << 1);
				Color c = colors[num3];
				int num4 = (flipX ? (7 - j) : j);
				int num5 = (flipY ? (7 - i) : i);
				if (num3 != 0 || !transparent)
				{
					bmp.SetPixel(x + num4, y + num5, c);
				}
			}
		}
	}

	private static void DrawBgSquare(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int chrBase, byte[] indexes, bool transparent = false)
	{
		for (int i = 0; i < 4; i++)
		{
			int num = indexes[i];
			if (num < 112)
			{
				reader.BaseStream.Position = 34703 + num * 16;
			}
			else if (num >= 242)
			{
				reader.BaseStream.Position = 36495 + (num - 242) * 16;
			}
			else
			{
				reader.BaseStream.Position = chrBase + (num - 112) * 16;
			}
			DrawTile(reader, bmp, colors, x + TileXOffset[i], y + TileYOffset[i], transparent);
		}
	}

	private static void SeekBgTile(BinaryReader reader, int chrBase, int t)
	{
		if (t < 112)
		{
			reader.BaseStream.Position = 34703 + t * 16;
		}
		else if (t >= 242)
		{
			reader.BaseStream.Position = 36495 + (t - 242) * 16;
		}
		else
		{
			reader.BaseStream.Position = chrBase + (t - 112) * 16;
		}
	}

	private static void SeekUWSpriteTile(BinaryReader reader, int chrBase, int t)
	{
		if (t < 112)
		{
			reader.BaseStream.Position = 32911 + t * 16;
		}
		else if (t < 142)
		{
			reader.BaseStream.Position = 19908 + (t - 112) * 16;
		}
		else if (t < 158)
		{
			reader.BaseStream.Position = 56523 + (t - 142) * 16;
		}
		else
		{
			reader.BaseStream.Position = chrBase + (t - 158) * 16;
		}
	}

	private static void SeekUWBossTile(BinaryReader reader, int chrBase, int t)
	{
		if (t < 112)
		{
			reader.BaseStream.Position = 32911 + t * 16;
			return;
		}
		if (t < 142)
		{
			reader.BaseStream.Position = 19908 + (t - 112) * 16;
			return;
		}
		if (t < 158)
		{
			reader.BaseStream.Position = 56523 + (t - 142) * 16;
			return;
		}
		if (t < 192)
		{
			throw new InvalidOperationException();
		}
		reader.BaseStream.Position = chrBase + (t - 192) * 16;
	}

	private static void DrawHalfSprite(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int chrBase, int index, bool transparent = false, bool flipX = false, bool flipY = false)
	{
		if (flipY)
		{
			DrawSpriteTile(reader, bmp, colors, x, y + 8, chrBase, index, transparent, flipX, flipY);
			DrawSpriteTile(reader, bmp, colors, x, y, chrBase, index + 1, transparent, flipX, flipY);
		}
		else
		{
			DrawSpriteTile(reader, bmp, colors, x, y, chrBase, index, transparent, flipX, flipY);
			DrawSpriteTile(reader, bmp, colors, x, y + 8, chrBase, index + 1, transparent, flipX, flipY);
		}
	}

	private static void DrawSpriteTile(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int chrBase, int index, bool transparent = false, bool flipX = false, bool flipY = false)
	{
		if (index < 112)
		{
			reader.BaseStream.Position = 32911 + index * 16;
		}
		else if (index < 142)
		{
			reader.BaseStream.Position = 19908 + (index - 112) * 16;
		}
		else
		{
			reader.BaseStream.Position = chrBase + (index - 142) * 16;
		}
		DrawTile(reader, bmp, colors, x, y, transparent, flipX, flipY);
	}

	private static void DrawUWHalfSprite(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int chrBase, int index, bool transparent = false, bool flipX = false, bool flipY = false)
	{
		if (flipY)
		{
			DrawUWSpriteTile(reader, bmp, colors, x, y + 8, chrBase, index, transparent, flipX, flipY);
			DrawUWSpriteTile(reader, bmp, colors, x, y, chrBase, index + 1, transparent, flipX, flipY);
		}
		else
		{
			DrawUWSpriteTile(reader, bmp, colors, x, y, chrBase, index, transparent, flipX, flipY);
			DrawUWSpriteTile(reader, bmp, colors, x, y + 8, chrBase, index + 1, transparent, flipX, flipY);
		}
	}

	private static void DrawUWSpriteTile(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int chrBase, int index, bool transparent = false, bool flipX = false, bool flipY = false)
	{
		SeekUWSpriteTile(reader, chrBase, index);
		DrawTile(reader, bmp, colors, x, y, transparent, flipX, flipY);
	}

	private static void DrawUWBossHalfSprite(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int chrBase, int index, bool transparent = false, bool flipX = false, bool flipY = false)
	{
		if (flipY)
		{
			DrawUWBossTile(reader, bmp, colors, x, y + 8, chrBase, index, transparent, flipX, flipY);
			DrawUWBossTile(reader, bmp, colors, x, y, chrBase, index + 1, transparent, flipX, flipY);
		}
		else
		{
			DrawUWBossTile(reader, bmp, colors, x, y, chrBase, index, transparent, flipX, flipY);
			DrawUWBossTile(reader, bmp, colors, x, y + 8, chrBase, index + 1, transparent, flipX, flipY);
		}
	}

	private static void DrawUWBossTile(BinaryReader reader, Bitmap bmp, Color[] colors, int x, int y, int chrBase, int index, bool transparent = false, bool flipX = false, bool flipY = false)
	{
		SeekUWBossTile(reader, chrBase, index);
		DrawTile(reader, bmp, colors, x, y, transparent, flipX, flipY);
	}

	private static Stream GetResourceStream(string name)
	{
		return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
	}

	private static void WriteListFile(Options options, string path, byte[] items)
	{
		using BinaryWriter binaryWriter = new BinaryWriter(options.AddStream(path));
		binaryWriter.Write((ushort)items.Length);
		binaryWriter.Write(items);
	}
}
