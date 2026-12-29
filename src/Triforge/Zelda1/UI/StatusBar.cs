using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal sealed class StatusBar
{
	public const int StatusBarHeight = 64;

	public const int StatusBarWidth = 256;

	public const int LevelNameX = 16;

	public const int LevelNameY = 16;

	public const int MiniMapX = 16;

	public const int MiniMapY = 24;

	public const int MiniMapColumnOffset = 4;

	public const int OWMapTileWidth = 4;

	public const int OWMapTileHeight = 4;

	public const int UWMapTileWidth = 8;

	public const int UWMapTileHeight = 4;

	public const int CountersX = 96;

	public const int EquipmentY = 32;

	public const int HeartsX = 184;

	public const int HeartsY = 48;

	public const int Tile_FullHeart = 242;

	public const int Tile_HalfHeart = 101;

	public const int Tile_EmptyHeart = 102;

	private static readonly ImmutableArray<TileInst> _uiTiles = ImmutableCollectionsMarshal.AsImmutableArray(new TileInst[23]
	{
		new TileInst(247, 88, 24, 1),
		new TileInst(249, 88, 40, 1),
		new TileInst(97, 88, 48, 0),
		new TileInst(105, 120, 24, 0),
		new TileInst(11, 128, 24, 0),
		new TileInst(107, 136, 24, 0),
		new TileInst(108, 120, 32, 0),
		new TileInst(108, 136, 32, 0),
		new TileInst(108, 120, 40, 0),
		new TileInst(108, 136, 40, 0),
		new TileInst(110, 120, 48, 0),
		new TileInst(106, 128, 48, 0),
		new TileInst(109, 136, 48, 0),
		new TileInst(105, 144, 24, 0),
		new TileInst(10, 152, 24, 0),
		new TileInst(107, 160, 24, 0),
		new TileInst(108, 144, 32, 0),
		new TileInst(108, 160, 32, 0),
		new TileInst(108, 144, 40, 0),
		new TileInst(108, 160, 40, 0),
		new TileInst(110, 144, 48, 0),
		new TileInst(106, 152, 48, 0),
		new TileInst(109, 160, 48, 0)
	});

	private readonly World _world;

	private StatusBarFeatures _features;

	public StatusBar(World world)
	{
		_world = world;
		_features = StatusBarFeatures.All;
	}

	public void EnableFeatures(StatusBarFeatures features, bool enable)
	{
		_features = (enable ? (_features | features) : (_features ^ features));
	}

	public void Draw(int baseY)
	{
		Draw(baseY, 4278190080u);
	}

	public void Draw(int baseY, uint backColor)
	{
		using (Graphics.SetClip(0, baseY, 256, 64))
		{
			if (!_world.DrawAbove(baseY))
			{
				Graphics.Clear(backColor);
			}
			Graphics.OnSigns = true;
			ImmutableArray<TileInst>.Enumerator enumerator = _uiTiles.GetEnumerator();
			while (enumerator.MoveNext())
			{
				TileInst current = enumerator.Current;
				DrawTile(current.Id, current.X, current.Y + baseY, current.Palette);
			}
			GlobalFunctions.DrawString(Words.Say("-life-"), 184, 24 + baseY, Palette.RedBgPalette);
			DrawMiniMap(baseY);
			DrawItems(baseY);
			Graphics.OnSigns = false;
		}
	}

	private void DrawMiniMap(int baseY)
	{
		int curRoomId = _world.CurRoomId;
		int num = (curRoomId >> 4) & 0xF;
		int num2 = curRoomId & 0xF;
		int num3 = 16;
		int num4 = 24 + baseY;
		bool flag = true;
		if (_world.IsOverworld())
		{
			DrawOWMiniMap(baseY);
			num3 += num2 * 4;
			num4 += num * 4;
		}
		else
		{
			LevelInfoBlock levelInfo = _world.GetLevelInfo();
			GlobalFunctions.DrawString(Words.Say("level-") + levelInfo.LevelNumber, 16, baseY + 16, Palette.WhiteBgPalette);
			DrawUWMiniMap(baseY);
			num2 = (num2 + levelInfo.DrawnMapOffset) & 0xF;
			num2 -= 4;
			num3 += num2 * 8 + 2;
			num4 += num * 4;
			if (!_world.IsUWMain(curRoomId))
			{
				flag = false;
			}
			if (_features.HasFlag(StatusBarFeatures.MapCursors) && _world.HasCurrentCompass())
			{
				int triforceRoomId = levelInfo.TriforceRoomId;
				int num5 = (triforceRoomId >> 4) & 0xF;
				num2 = ((triforceRoomId & 0xF) + levelInfo.DrawnMapOffset) & 0xF;
				num2 -= 4;
				int x = 16 + num2 * 8 + 2;
				int y = 24 + baseY + num5 * 4;
				Palette palette = Palette.SeaPal;
				if (!_world.GotItem(triforceRoomId) && (_world.Game.FrameCounter & 0x10) == 0)
				{
					palette = Palette.Red;
				}
				DrawTile(224, x, y, palette);
			}
		}
		if (_features.HasFlag(StatusBarFeatures.MapCursors) && flag)
		{
			DrawTile(224, num3, num4, Palette.Player);
		}
	}

	private static void DrawTile(int tile, int x, int y, Palette palette)
	{
		GlobalFunctions.DrawChar((byte)tile, x, y, palette);
	}

	private void DrawOWMiniMap(int baseY)
	{
		if (Graphics.Modern)
		{
			_world.DrawSmallMap(16, 24 + baseY);
			return;
		}
		int num = 24 + baseY;
		int num2 = 0;
		while (num2 < 4)
		{
			int num3 = 16;
			int num4 = 0;
			while (num4 < 8)
			{
				DrawTile(245, num3, num, Palette.WhiteBgPalette);
				num4++;
				num3 += 8;
			}
			num2++;
			num += 8;
		}
	}

	private unsafe void DrawUWMiniMap(int baseY)
	{
		if (!_world.HasCurrentMap())
		{
			return;
		}
		LevelInfoBlock levelInfo = _world.GetLevelInfo();
		int num = 16;
		int num2 = 0;
		while (num2 < 8)
		{
			int num3 = baseY + 24;
			int num4 = 0;
			while (num4 < 8)
			{
				if (((uint)(levelInfo.DrawnMap[num2 + 4] << num4) & 0x80u) != 0)
				{
					Graphics.DrawTile(TileSheet.Font, 56, 48, 8, 4, num, num3, Palette.WhiteBgPalette, DrawingFlags.None);
				}
				num4++;
				num3 += 4;
			}
			num2++;
			num += 8;
		}
	}

	private void DrawCount(ItemSlot itemSlot, int x, int y)
	{
		Span<byte> charBuf = new byte[4].AsSpan();
		int item = _world.GetItem(itemSlot);
		byte[] array = GlobalFunctions.NumberToStringR((byte)item, NumberSign.None, ref charBuf);
		if (item < 100)
		{
			byte[] array2 = new byte[array.Length + 1];
			array2[0] = 33;
			Array.Copy(array, 0, array2, 1, array.Length);
			array = array2;
		}
		GlobalFunctions.DrawString(array, x, y, Palette.WhiteBgPalette);
	}

	private void DrawItems(int baseY)
	{
		if (_features.HasFlag(StatusBarFeatures.Counters))
		{
			if (_world.GetItem(ItemSlot.MagicKey) != 0)
			{
				GlobalFunctions.DrawString(new byte[2] { 33, 10 }, 96, 40 + baseY, Palette.WhiteBgPalette);
			}
			else
			{
				DrawCount(ItemSlot.Keys, 96, 40 + baseY);
			}
			DrawCount(ItemSlot.Bombs, 96, 48 + baseY);
			DrawCount(ItemSlot.Rupees, 96, 24 + baseY);
			DrawHearts(baseY);
		}
		if (_features.HasFlag(StatusBarFeatures.Equipment))
		{
			DrawSword(baseY);
			DrawItemB(baseY);
		}
	}

	private void DrawSword(int baseY)
	{
		int item = _world.GetItem(ItemSlot.Sword);
		if (item != 0)
		{
			ItemId itemId = GlobalFunctions.ItemValueToItemId(ItemSlot.Sword, item);
			GlobalFunctions.DrawItemNarrow(_world.Game, itemId, 152, 32 + baseY);
		}
	}

	private void DrawItemB(int baseY)
	{
		PlayerProfile profile = _world.Profile;
		if (profile.SelectedItem != 0)
		{
			int num = profile.Items[profile.SelectedItem];
			if (num != 0)
			{
				ItemId itemId = GlobalFunctions.ItemValueToItemId(profile.SelectedItem, num);
				GlobalFunctions.DrawItemNarrow(_world.Game, itemId, 128, 32 + baseY);
			}
		}
	}

	private void DrawHearts(int baseY)
	{
		int item = _world.GetItem(ItemSlot.HeartContainers);
		int hearts = _world.Profile.Hearts;
		int top = 48 + baseY;
		GlobalFunctions.DrawHearts(hearts, item, 184, top);
	}
}
