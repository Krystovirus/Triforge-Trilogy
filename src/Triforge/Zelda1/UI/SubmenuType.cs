using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Classic;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal sealed class SubmenuType
{
	private readonly record struct PassiveItemSpec(ItemSlot ItemSlot, byte X);

	private readonly record struct TriforcePieceSpec(byte X, byte Y, byte[][] OffTiles, byte[][] OnTiles);

	public const int Width = 256;

	public const int Height = 174;

	public const int ActiveItems = 8;

	public const int PassiveItems = 6;

	public const int YScrollSpeed = 3;

	private const int CurItemX = 64;

	private const int CurItemY = 40;

	private const int PassiveItemX = 128;

	private const int PassiveItemY = 16;

	private const int ActiveItemX = 128;

	private const int ActiveItemY = 40;

	private const int ActiveItemStrideX = 24;

	private const int ActiveItemStrideY = 16;

	private const int ActiveMapX = 128;

	private const int ActiveMapY = 88;

	private const int ItemsPerRow = 4;

	private static readonly ImmutableArray<byte> _equippedUISlots = ImmutableCollectionsMarshal.AsImmutableArray(new byte[28]
	{
		0, 1, 2, 0, 3, 4, 5, 6, 7, 0,
		0, 0, 0, 0, 0, 6, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0
	});

	private static readonly ImmutableArray<TileInst> _uiTiles = ImmutableCollectionsMarshal.AsImmutableArray(new TileInst[46]
	{
		new TileInst(105, 56, 32, 0),
		new TileInst(106, 64, 32, 0),
		new TileInst(106, 72, 32, 0),
		new TileInst(107, 80, 32, 0),
		new TileInst(108, 56, 40, 0),
		new TileInst(108, 80, 40, 0),
		new TileInst(108, 56, 48, 0),
		new TileInst(108, 80, 48, 0),
		new TileInst(110, 56, 56, 0),
		new TileInst(106, 64, 56, 0),
		new TileInst(106, 72, 56, 0),
		new TileInst(109, 80, 56, 0),
		new TileInst(105, 120, 32, 0),
		new TileInst(106, 128, 32, 0),
		new TileInst(106, 136, 32, 0),
		new TileInst(106, 144, 32, 0),
		new TileInst(106, 152, 32, 0),
		new TileInst(106, 160, 32, 0),
		new TileInst(106, 168, 32, 0),
		new TileInst(106, 176, 32, 0),
		new TileInst(106, 184, 32, 0),
		new TileInst(106, 192, 32, 0),
		new TileInst(106, 200, 32, 0),
		new TileInst(106, 208, 32, 0),
		new TileInst(107, 216, 32, 0),
		new TileInst(108, 120, 40, 0),
		new TileInst(108, 216, 40, 0),
		new TileInst(108, 120, 48, 0),
		new TileInst(108, 216, 48, 0),
		new TileInst(108, 120, 56, 0),
		new TileInst(108, 216, 56, 0),
		new TileInst(108, 120, 64, 0),
		new TileInst(108, 216, 64, 0),
		new TileInst(110, 120, 72, 0),
		new TileInst(106, 128, 72, 0),
		new TileInst(106, 136, 72, 0),
		new TileInst(106, 144, 72, 0),
		new TileInst(106, 152, 72, 0),
		new TileInst(106, 160, 72, 0),
		new TileInst(106, 168, 72, 0),
		new TileInst(106, 176, 72, 0),
		new TileInst(106, 184, 72, 0),
		new TileInst(106, 192, 72, 0),
		new TileInst(106, 200, 72, 0),
		new TileInst(106, 208, 72, 0),
		new TileInst(109, 216, 72, 0)
	});

	private static readonly ImmutableArray<PassiveItemSpec> _passiveItems = ImmutableCollectionsMarshal.AsImmutableArray(new PassiveItemSpec[6]
	{
		new PassiveItemSpec(ItemSlot.Raft, 128),
		new PassiveItemSpec(ItemSlot.Book, 152),
		new PassiveItemSpec(ItemSlot.Ring, 164),
		new PassiveItemSpec(ItemSlot.Ladder, 176),
		new PassiveItemSpec(ItemSlot.MagicKey, 196),
		new PassiveItemSpec(ItemSlot.Bracelet, 208)
	});

	private static readonly ImmutableArray<ItemSlot> _inventoryOrder = ImmutableCollectionsMarshal.AsImmutableArray(new ItemSlot[8]
	{
		ItemSlot.Boomerang,
		ItemSlot.Bombs,
		ItemSlot.Arrow,
		ItemSlot.Candle,
		ItemSlot.Recorder,
		ItemSlot.Food,
		ItemSlot.Letter,
		ItemSlot.Rod
	});

	private static readonly int _arrowBowUISlot = _inventoryOrder.IndexOf(ItemSlot.Arrow);

	private readonly Game _game;

	private bool _enabled;

	private bool _activated;

	private int _activeUISlot;

	private readonly ItemSlot[] _activeSlots = new ItemSlot[8];

	private readonly ItemId[] _activeItems = new ItemId[8];

	private readonly SpriteImage _cursor = new SpriteImage();

	private static readonly ImmutableArray<TriforcePieceSpec> _pieceSpecs = ImmutableCollectionsMarshal.AsImmutableArray(new TriforcePieceSpec[8]
	{
		new TriforcePieceSpec(112, 112, new byte[2][]
		{
			new byte[2] { 237, 233 },
			new byte[2] { 233, 36 }
		}, new byte[2][]
		{
			new byte[2] { 237, 231 },
			new byte[2] { 231, 245 }
		}),
		new TriforcePieceSpec(128, 112, new byte[2][]
		{
			new byte[2] { 234, 238 },
			new byte[2] { 36, 234 }
		}, new byte[2][]
		{
			new byte[2] { 232, 238 },
			new byte[2] { 245, 232 }
		}),
		new TriforcePieceSpec(96, 128, new byte[2][]
		{
			new byte[2] { 237, 233 },
			new byte[2] { 233, 36 }
		}, new byte[2][]
		{
			new byte[2] { 237, 231 },
			new byte[2] { 231, 245 }
		}),
		new TriforcePieceSpec(144, 128, new byte[2][]
		{
			new byte[2] { 234, 238 },
			new byte[2] { 36, 234 }
		}, new byte[2][]
		{
			new byte[2] { 232, 238 },
			new byte[2] { 245, 232 }
		}),
		new TriforcePieceSpec(112, 128, new byte[2][]
		{
			new byte[2] { 36, 36 },
			new byte[2] { 36, 36 }
		}, new byte[2][]
		{
			new byte[2] { 229, 245 },
			new byte[2] { 36, 229 }
		}),
		new TriforcePieceSpec(112, 128, new byte[2][]
		{
			new byte[2] { 36, 36 },
			new byte[2] { 36, 36 }
		}, new byte[2][]
		{
			new byte[2] { 232, 36 },
			new byte[2] { 245, 232 }
		}),
		new TriforcePieceSpec(128, 128, new byte[2][]
		{
			new byte[2] { 36, 36 },
			new byte[2] { 36, 36 }
		}, new byte[2][]
		{
			new byte[2] { 245, 230 },
			new byte[2] { 230, 36 }
		}),
		new TriforcePieceSpec(128, 128, new byte[2][]
		{
			new byte[2] { 36, 36 },
			new byte[2] { 36, 36 }
		}, new byte[2][]
		{
			new byte[2] { 36, 231 },
			new byte[2] { 231, 245 }
		})
	});

	private static readonly ImmutableArray<byte> _topMapLine = ImmutableCollectionsMarshal.AsImmutableArray(new byte[16]
	{
		245, 245, 253, 245, 245, 253, 245, 245, 253, 245,
		245, 245, 253, 245, 245, 245
	});

	private static readonly ImmutableArray<byte> _bottomMapLine = ImmutableCollectionsMarshal.AsImmutableArray(new byte[16]
	{
		245, 254, 245, 245, 245, 254, 245, 245, 245, 245,
		254, 245, 245, 245, 254, 245
	});

	public SubmenuType(Game game)
	{
		_game = game;
	}

	private ItemId GetItemIdForUISlot(int uiSlot, ref ItemSlot itemSlot)
	{
		PlayerProfile profile = _game.World.Profile;
		itemSlot = _inventoryOrder[uiSlot];
		if (itemSlot == ItemSlot.Arrow)
		{
			if (profile.Items[ItemSlot.Arrow] != 0 && profile.Items[ItemSlot.Bow] != 0)
			{
				return GlobalFunctions.ItemValueToItemId(_game.World, ItemSlot.Arrow);
			}
		}
		else
		{
			if (itemSlot == ItemSlot.Letter && profile.Items[ItemSlot.Potion] != 0)
			{
				itemSlot = ItemSlot.Potion;
			}
			int num = profile.Items[itemSlot];
			if (num != 0)
			{
				return GlobalFunctions.ItemValueToItemId(itemSlot, num);
			}
		}
		itemSlot = ItemSlot.Sword;
		return ItemId.MAX;
	}

	private void UpdateActiveItems()
	{
		for (int i = 0; i < 8; i++)
		{
			_activeItems[i] = GetItemIdForUISlot(i, ref _activeSlots[i]);
		}
	}

	public void Enable()
	{
		UpdateActiveItems();
		_cursor.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, AnimationId.Cursor);
		PlayerProfile profile = _game.World.Profile;
		_activeUISlot = _equippedUISlots[(int)profile.SelectedItem];
		_enabled = true;
	}

	public void Disable()
	{
		_enabled = false;
	}

	public void Activate()
	{
		_activated = true;
	}

	public void Deactivate()
	{
		_activated = false;
	}

	public void Update()
	{
		if (!_activated)
		{
			return;
		}
		Direction directionPressing = _game.Input.GetDirectionPressing();
		int num;
		switch (directionPressing)
		{
		case Direction.None:
			return;
		case Direction.Left:
			num = -1;
			break;
		case Direction.Right:
			num = 1;
			break;
		default:
			num = 0;
			break;
		}
		int xdir = num;
		int num2 = directionPressing switch
		{
			Direction.Up => -1, 
			Direction.Down => 1, 
			_ => 0, 
		};
		_game.World.Game.Sound.PlayEffect(SoundEffect.Cursor);
		if (num2 != 0)
		{
			int num3 = 4 * num2;
			int num4 = (_activeUISlot + num3) % 8;
			if (num4 < 0)
			{
				num4 = _activeUISlot - num3;
			}
			if (_activeItems[num4] != ItemId.MAX)
			{
				_activeUISlot = num4;
			}
		}
		else
		{
			SelectNextItem(xdir);
		}
		_game.World.Profile.SelectedItem = _activeSlots[_activeUISlot];
	}

	public IEnumerable<ClassicItem> PanelItems()
	{
		PlayerProfile profile = _game.World.Profile;
		for (int i = 0; i < 8; i++)
		{
			ItemSlot itemSlot = ItemSlot.Sword;
			ItemId itemIdForUISlot = GetItemIdForUISlot(i, ref itemSlot);
			if (itemIdForUISlot == ItemId.MAX)
			{
				yield return new ClassicItem((int)_inventoryOrder[i], null, null, false, false);
			}
			else
			{
				yield return new ClassicItem((int)_inventoryOrder[i], _game.World.ItemPicture(itemIdForUISlot), (itemSlot == ItemSlot.Bombs) ? new int?(profile.Items[itemSlot]) : null, profile.SelectedItem == itemSlot, itemSlot != ItemSlot.Letter || profile.Items[itemSlot] == 1);
			}
		}
	}

	public void SelectItem(ItemSlot slot)
	{
		UpdateActiveItems();
		int num = _inventoryOrder.IndexOf(slot);
		if (num != -1 && _activeItems[num] != ItemId.MAX)
		{
			_activeUISlot = num;
			_game.World.Profile.SelectedItem = _activeSlots[_activeUISlot];
		}
	}

	public void SelectPreviousItem()
	{
		SelectNextItem(-1);
	}

	public void SelectNextItem(int xdir = 1)
	{
		UpdateActiveItems();
		for (int i = 0; i < 8; i++)
		{
			_activeUISlot += xdir;
			int activeUISlot = _activeUISlot;
			int activeUISlot2 = _activeUISlot;
			int num = ((activeUISlot2 < 0) ? 8 : ((activeUISlot2 >= 8) ? (-8) : 0));
			_activeUISlot = activeUISlot + num;
			if (_activeItems[_activeUISlot] != ItemId.MAX)
			{
				break;
			}
		}
		_game.World.Profile.SelectedItem = _activeSlots[_activeUISlot];
	}

	public void Draw(int bottom)
	{
		if (!_enabled)
		{
			return;
		}
		using (Graphics.SetClip(0, 0, 256, bottom))
		{
			int top = bottom - 174;
			DrawBackground(top);
			DrawPassiveInventory(top);
			DrawActiveInventory(top);
			DrawCurrentSelection(top);
			if (_game.World.IsOverworld())
			{
				DrawTriforce(top);
			}
			else
			{
				DrawMap(top);
			}
		}
	}

	private static void DrawBackground(int top)
	{
		Graphics.Clear(4278190080u);
		ImmutableArray<TileInst>.Enumerator enumerator = _uiTiles.GetEnumerator();
		while (enumerator.MoveNext())
		{
			TileInst current = enumerator.Current;
			GlobalFunctions.DrawChar(current.Id, current.X, current.Y + top, current.Palette);
		}
		GlobalFunctions.DrawString(Words.Say("inventory"), 32, 16 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawString(Words.Say("use b button"), 16, 64 + top, Palette.WhiteBgPalette);
		GlobalFunctions.DrawString(Words.Say("for this"), 32, 72 + top, Palette.WhiteBgPalette);
	}

	private void DrawActiveInventory(int top)
	{
		PlayerProfile profile = _game.World.Profile;
		int num = 128;
		int num2 = 40 + top;
		for (int i = 0; i < 8; i++)
		{
			ItemId itemId = _activeItems[i];
			if (i == _arrowBowUISlot)
			{
				if (profile.Items[ItemSlot.Arrow] != 0)
				{
					itemId = GlobalFunctions.ItemValueToItemId(_game.World, ItemSlot.Arrow);
					GlobalFunctions.DrawItemNarrow(_game.World.Game, itemId, num, num2);
				}
				if (profile.Items[ItemSlot.Bow] != 0)
				{
					GlobalFunctions.DrawItemNarrow(_game.World.Game, ItemId.Bow, num + 8, num2);
				}
			}
			else if (itemId != ItemId.MAX)
			{
				GlobalFunctions.DrawItemWide(_game.World.Game, itemId, num, num2);
			}
			num += 24;
			if (i % 4 == 3)
			{
				num = 128;
				num2 += 16;
			}
		}
		num = 128 + _activeUISlot % 4 * 24;
		num2 = 40 + _activeUISlot / 4 * 16 + top;
		Palette palette = (new Palette[2]
		{
			Palette.Blue,
			Palette.Red
		})[(_game.World.Game.FrameCounter >> 3) & 1];
		_cursor.Draw(TileSheet.PlayerAndItems, num, num2, palette);
	}

	private void DrawPassiveInventory(int top)
	{
		PlayerProfile profile = _game.World.Profile;
		for (int i = 0; i < 6; i++)
		{
			ItemSlot itemSlot = _passiveItems[i].ItemSlot;
			int num = profile.Items[itemSlot];
			if (num != 0)
			{
				ItemId itemId = GlobalFunctions.ItemValueToItemId(itemSlot, num);
				GlobalFunctions.DrawItem(_game.World.Game, itemId, _passiveItems[i].X, 16 + top, 0);
			}
		}
	}

	private void DrawCurrentSelection(int top)
	{
		ItemSlot selectedItem = _game.World.Profile.SelectedItem;
		if (selectedItem != 0)
		{
			ItemId itemId = GlobalFunctions.ItemValueToItemId(_game.World, selectedItem);
			GlobalFunctions.DrawItemWide(_game.World.Game, itemId, 64, 40 + top);
		}
	}

	private void DrawTriforce(int top)
	{
		GlobalFunctions.DrawChar(237, 120, 104 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(238, 128, 104 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(237, 104, 120 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(238, 144, 120 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(237, 88, 136 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(238, 160, 136 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(235, 80, 144 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(239, 88, 144 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(240, 160, 144 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawChar(236, 168, 144 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawString(Words.Say("triforce"), 96, 160 + top, Palette.RedBgPalette);
		int num = 96;
		int num2 = 0;
		while (num2 < 8)
		{
			GlobalFunctions.DrawChar(241, num, 144 + top, Palette.RedBgPalette);
			num2++;
			num += 8;
		}
		int item = _game.World.GetItem(ItemSlot.TriforcePieces);
		int num3 = item;
		int num4 = 0;
		while (num4 < 8)
		{
			byte[][] array = ((((uint)num3 & (true ? 1u : 0u)) != 0) ? _pieceSpecs[num4].OnTiles : _pieceSpecs[num4].OffTiles);
			int num5 = 0;
			for (int i = 0; i < 2; i++)
			{
				int num6 = 0;
				while (num6 < 2)
				{
					int x = _pieceSpecs[num4].X + num6 * 8;
					int y = _pieceSpecs[num4].Y + i * 8 + top;
					GlobalFunctions.DrawChar(array[num5 / array.Length][num5 % array.Length], x, y, Palette.RedBgPalette);
					num6++;
					num5++;
				}
			}
			num4++;
			num3 >>= 1;
		}
		if ((item & 0x30) == 48)
		{
			GlobalFunctions.DrawChar(245, 112, 128 + top, Palette.RedBgPalette);
			GlobalFunctions.DrawChar(245, 120, 136 + top, Palette.RedBgPalette);
		}
		if ((item & 0xC0) == 192)
		{
			GlobalFunctions.DrawChar(245, 136, 128 + top, Palette.RedBgPalette);
			GlobalFunctions.DrawChar(245, 128, 136 + top, Palette.RedBgPalette);
		}
	}

	private unsafe void DrawMap(int top)
	{
		GlobalFunctions.DrawString(Words.Say("map"), 40, 88 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawString(Words.Say("compass"), 24, 128 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawString(_topMapLine.AsSpan(), 96, 80 + top, Palette.RedBgPalette);
		GlobalFunctions.DrawString(_bottomMapLine.AsSpan(), 96, 152 + top, Palette.RedBgPalette);
		int num = 88 + top;
		int num2 = 0;
		while (num2 < 8)
		{
			int num3 = 0;
			int num4 = 0;
			while (num4 < 4)
			{
				GlobalFunctions.DrawChar(245, 96 + num3, num, Palette.RedBgPalette);
				GlobalFunctions.DrawChar(245, 192 + num3, num, Palette.RedBgPalette);
				num4++;
				num3 += 8;
			}
			num2++;
			num += 8;
		}
		LevelInfoBlock levelInfo = _game.World.GetLevelInfo();
		bool num5 = _game.World.HasCurrentMap();
		bool flag = _game.World.HasCurrentCompass();
		bool flag2 = _game.World.IsUWCellar();
		if (num5)
		{
			GlobalFunctions.DrawItemNarrow(_game.World.Game, ItemId.Map, 48, 104 + top);
		}
		if (flag)
		{
			GlobalFunctions.DrawItemNarrow(_game.World.Game, ItemId.Compass, 48, 144 + top);
		}
		int num6 = 128;
		int num7 = 0;
		while (num7 < 8)
		{
			uint num8 = levelInfo.DrawnMap[num7 + 4];
			num = 88 + top;
			int num9 = 0;
			while (num9 < 8)
			{
				int roomId = (num9 << 4) | ((num7 - levelInfo.DrawnMapOffset + 16 + 4) & 0xF);
				RoomFlags roomFlags = _game.World.GetRoomFlags(roomId);
				byte ch = 245;
				if ((num8 & 0x80) == 128 && roomFlags.VisitState)
				{
					int num10 = 0;
					for (int num11 = 8; num11 != 0; num11 >>= 1)
					{
						DoorType doorType = _game.World.GetDoorType(roomId, (Direction)num11);
						if (doorType == DoorType.Open)
						{
							num10 |= num11;
						}
						else
						{
							bool flag3 = roomFlags.GetDoorState((Direction)num11);
							if (flag3)
							{
								bool flag4 = (uint)(doorType - 4) <= 2u;
								flag3 = flag4;
							}
							if (flag3)
							{
								num10 |= num11;
							}
						}
					}
					ch = (byte)(208 + num10);
				}
				GlobalFunctions.DrawChar(ch, num6, num, Palette.RedBgPalette);
				num9++;
				num += 8;
				num8 <<= 1;
			}
			num7++;
			num6 += 8;
		}
		if (!flag2)
		{
			int curRoomId = _game.World.CurRoomId;
			int num12 = (curRoomId >> 4) & 0xF;
			int num13 = curRoomId & 0xF;
			num13 = (num13 + levelInfo.DrawnMapOffset) & 0xF;
			num13 -= 4;
			num = 88 + top + num12 * 8 + 3;
			num6 = 128 + num13 * 8 + 2;
			GlobalFunctions.DrawChar(224, num6, num, Palette.Player);
		}
	}
}
