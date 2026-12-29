using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Name} ({Hearts})")]
internal sealed class PlayerProfile
{
	public const int MaxNameLength = 8;

	public const int DefaultHearts = 3;

	public const int DefaultBombs = 8;

	public int Version { get; set; }

	public Guid Id { get; set; }

	public string? Name { get; set; }

	public int Index { get; set; }

	public int Quest { get; set; }

	public int Deaths { get; set; }

	public ItemSlot SelectedItem { get; set; }

	[JsonIgnore]
	public int Hearts { get; set; }

	public Dictionary<ItemSlot, int> Items { get; set; }

	public PlayerStatistics Statistics { get; set; }

	public int UsedCheats { get; set; }

	public List<RoomFlags> RoomFlags { get; set; }

	public void Initialize()
	{
		if (Hearts < 3)
		{
			Hearts = 3;
		}
		if (Items == null)
		{
			Dictionary<ItemSlot, int> dictionary2 = (Items = new Dictionary<ItemSlot, int>());
		}
		if (RoomFlags == null)
		{
			List<RoomFlags> list2 = (RoomFlags = new List<RoomFlags>());
		}
		if (Statistics == null)
		{
			PlayerStatistics playerStatistics2 = (Statistics = new PlayerStatistics());
		}
		if (Id == default(Guid))
		{
			Id = Guid.NewGuid();
		}
		ItemSlot[] values = Enum.GetValues<ItemSlot>();
		foreach (ItemSlot itemSlot in values)
		{
			if (!Items.ContainsKey(itemSlot))
			{
				Dictionary<ItemSlot, int> dictionary2 = Items;
				ItemSlot key = itemSlot;
				dictionary2[key] = itemSlot switch
				{
					ItemSlot.HeartContainers => 3, 
					ItemSlot.MaxBombs => 8, 
					_ => 0, 
				};
			}
		}
		Statistics.Initialize();
	}

	public RoomFlags GetRoomFlags(RoomMap map, int roomId)
	{
		int x = roomId % 16;
		int y = roomId / 16;
		return GetRoomFlags(map, x, y);
	}

	public RoomFlags GetRoomFlags(RoomMap map, int x, int y)
	{
		x %= 16;
		y %= 8;
		RoomFlags roomFlags = RoomFlags.FirstOrDefault((RoomFlags rf) => rf.RoomMap == map && rf.RoomX == x && rf.RoomY == y);
		if (roomFlags == null)
		{
			roomFlags = new RoomFlags
			{
				RoomMap = map,
				RoomX = x,
				RoomY = y
			};
			RoomFlags.Add(roomFlags);
		}
		return roomFlags;
	}

	public void SetPlayerColor()
	{
		ReadOnlySpan<byte> readOnlySpan = new byte[3] { 41, 50, 22 };
		int index = Items[ItemSlot.Ring];
		Graphics.SetColorIndexed(Palette.Player, 1, readOnlySpan[index]);
	}

	public static PlayerProfile MakeDefault()
	{
		return new PlayerProfile();
	}

	public static List<PlayerProfile> MakeDefaults()
	{
		return new List<PlayerProfile>();
	}

	public int GetItem(ItemSlot slot)
	{
		return Items[slot];
	}

	public bool HasItem(ItemSlot slot)
	{
		return GetItem(slot) != 0;
	}

	public bool PreventDarkRooms(Game game)
	{
		if (game.Enhancements.RedCandleLightsDarkRooms)
		{
			return GetItem(ItemSlot.Candle) >= 2;
		}
		return false;
	}

	public int GetMaxHeartsValue()
	{
		return GetMaxHeartsValue(Items[ItemSlot.HeartContainers]);
	}

	public static int GetMaxHeartsValue(int heartContainers)
	{
		return (heartContainers << 8) - 1;
	}
}
