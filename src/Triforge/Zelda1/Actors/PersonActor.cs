using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class PersonActor : Actor
{
	private enum PersonState
	{
		Idle,
		PickedUp,
		WaitingForLetter,
		WaitingForFood,
		WaitingForStairs
	}

	private enum PersonType
	{
		Shop,
		Grumble,
		MoneyOrLife,
		DoorRepair,
		Gambling,
		EnterLevel9,
		CaveShortcut,
		MoreBombs
	}

	public const int PersonWallY = 142;

	private const int ItemY = 152;

	private const int PriceY = 176;

	private const int MaxItemCount = 3;

	private const int PriceLength = 4;

	private static readonly ImmutableArray<byte> _itemXs = ImmutableCollectionsMarshal.AsImmutableArray(new byte[3] { 88, 120, 152 });

	private static readonly ImmutableArray<byte> _priceXs = ImmutableCollectionsMarshal.AsImmutableArray(new byte[3] { 72, 104, 136 });

	private static readonly ImmutableArray<ItemGraphics> _personGraphics = ImmutableCollectionsMarshal.AsImmutableArray(new ItemGraphics[4]
	{
		new ItemGraphics(AnimationId.OldMan, Palette.Red),
		new ItemGraphics(AnimationId.OldWoman, Palette.Red),
		new ItemGraphics(AnimationId.Merchant, Palette.Player),
		new ItemGraphics(AnimationId.Moblin, Palette.Red)
	});

	private PersonState _state;

	private readonly SpriteImage? _image;

	public CaveSpec Spec;

	public readonly TextBox? TextBox;

	public int ChosenIndex;

	public bool ShowNumbers;

	private readonly byte[] _priceStrs = new byte[12];

	public readonly byte[] GamblingAmounts = new byte[3];

	public readonly byte[] GamblingIndexes = new byte[3];

	private readonly PersonType _personType;

	public override bool ShouldStopAtPersonWall => true;

	public override bool IsUnderworldPerson => true;

	private Span<byte> GetPrice(int index)
	{
		return _priceStrs.AsSpan(index * 4, 4);
	}

	public PersonActor(Game game, ObjType type, CaveSpec spec, int x, int y)
		: base(game, type, x, y)
	{
		Spec = spec;
		HP = 0;
		base.Game.World.SetPersonWallY(141);
		if (!base.Game.World.IsOverworld())
		{
			base.Game.Sound.PlayEffect(SoundEffect.Item);
		}
		_personType = GetPersonType();
		StringId stringId = Spec.GetStringId();
		if (base.Game.World.GotItem())
		{
			switch (_personType)
			{
			case PersonType.DoorRepair:
				Delete();
				return;
			case PersonType.MoneyOrLife:
				base.Game.World.OpenShutters();
				base.Game.World.SetPersonWallY(0);
				Delete();
				return;
			case PersonType.Grumble:
				base.Game.World.SetPersonWallY(0);
				Delete();
				return;
			}
		}
		if (_personType == PersonType.EnterLevel9 && base.Game.World.GetItem(ItemSlot.TriforcePieces) == 255)
		{
			base.Game.World.OpenShutters();
			base.Game.World.SetPersonWallY(0);
			Delete();
			return;
		}
		if (spec.GetPickUp() && !spec.GetShowPrices() && base.Game.World.GotItem())
		{
			Delete();
			return;
		}
		int index = (int)(spec.DwellerType - 88);
		AnimationId animId = _personGraphics[index].AnimId;
		_image = new SpriteImage(TileSheet.PlayerAndItems, animId);
		TextBox = new TextBox(base.Game, base.Game.World.GetString(stringId).ToArray());
		Array.Fill(_priceStrs, (byte)36);
		if (Spec.GetShowPrices() || Spec.GetSpecial())
		{
			NumberSign sign = (Spec.GetShowNegative() ? NumberSign.Negative : NumberSign.None);
			for (int i = 0; i < 3; i++)
			{
				Span<byte> charBuf = GetPrice(i);
				GlobalFunctions.NumberToStringR(Spec.GetPrice(i), sign, ref charBuf);
			}
		}
		if (_personType == PersonType.Gambling)
		{
			InitGambling();
		}
		if (type == ObjType.Cave11MedicineShop)
		{
			int item = base.Game.World.GetItem(ItemSlot.Letter);
			_state = ((item != 2) ? PersonState.WaitingForLetter : PersonState.Idle);
		}
		ShowNumbers = ((stringId == StringId.MoreBombs || stringId == StringId.MoneyOrLife) ? true : false);
		if (_state == PersonState.Idle)
		{
			base.Game.Link.SetState(PlayerState.Paused);
		}
	}

	private PersonType GetPersonType()
	{
		if (IsGambling())
		{
			return PersonType.Gambling;
		}
		return Spec.GetStringId() switch
		{
			StringId.DoorRepair => PersonType.DoorRepair, 
			StringId.MoneyOrLife => PersonType.MoneyOrLife, 
			StringId.EnterLevel9 => PersonType.EnterLevel9, 
			StringId.MoreBombs => PersonType.MoreBombs, 
			_ => base.ObjType switch
			{
				ObjType.Cave5Shortcut => PersonType.CaveShortcut, 
				ObjType.Grumble => PersonType.Grumble, 
				_ => PersonType.Shop, 
			}, 
		};
	}

	public override void Update()
	{
		switch (_state)
		{
		case PersonState.Idle:
			UpdateDialog();
			CheckPlayerHit();
			if (!base.Game.World.IsOverworld())
			{
				CheckCollisions();
				if (Decoration != 0)
				{
					Decoration = 0;
					base.Game.World.EnablePersonFireballs = true;
				}
			}
			break;
		case PersonState.PickedUp:
			UpdatePickUp();
			break;
		case PersonState.WaitingForLetter:
			UpdateWaitForLetter();
			break;
		case PersonState.WaitingForFood:
			UpdateWaitForFood();
			break;
		case PersonState.WaitingForStairs:
			CheckStairsHit();
			break;
		default:
			throw new Exception($"Invalid state: {_state}");
		}
	}

	private void UpdateDialog()
	{
		if (TextBox == null)
		{
			throw new Exception();
		}
		if (TextBox.IsDone())
		{
			return;
		}
		TextBox.Update();
		if (TextBox.IsDone())
		{
			switch (_personType)
			{
			case PersonType.DoorRepair:
				base.Game.World.PostRupeeLoss(20);
				base.Game.World.MarkItem();
				break;
			case PersonType.Grumble:
				_state = PersonState.WaitingForFood;
				break;
			case PersonType.CaveShortcut:
				_state = PersonState.WaitingForStairs;
				break;
			}
			Link link = base.Game.Link;
			if (link.GetState() == PlayerState.Paused)
			{
				link.SetState(PlayerState.Idle);
			}
		}
	}

	private void CheckPlayerHit()
	{
		if (!Spec.GetPickUp())
		{
			return;
		}
		Link link = base.Game.Link;
		if (Math.Abs(152 - link.Y) >= 6)
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			if (Spec.GetItemId(i) != ItemId.MAX && link.X == _itemXs[i])
			{
				HandlePlayerHit(i);
				break;
			}
		}
	}

	private void HandlePlayerHit(int index)
	{
		if (Spec.GetCheckHearts())
		{
			int num = base.ObjType switch
			{
				ObjType.Cave3WhiteSword => 5, 
				ObjType.Cave4MagicSword => 12, 
				_ => throw new Exception(), 
			};
			if (base.Game.World.GetItem(ItemSlot.HeartContainers) < num)
			{
				return;
			}
		}
		if (Spec.GetPay())
		{
			byte price = Spec.GetPrice(index);
			if (price > base.Game.World.GetItem(ItemSlot.Rupees))
			{
				return;
			}
			base.Game.World.PostRupeeLoss(price);
		}
		if (!Spec.GetShowPrices())
		{
			base.Game.World.MarkItem();
		}
		if (Spec.GetHint())
		{
			HandlePickUpHint(index);
		}
		else if (Spec.GetSpecial())
		{
			HandlePickUpSpecial(index);
		}
		else
		{
			HandlePickUpItem(index);
		}
	}

	private void HandlePickUpItem(int index)
	{
		ItemId itemId = Spec.GetItemId(index);
		base.Game.World.AddItem(itemId);
		ChosenIndex = index;
		_state = PersonState.PickedUp;
		base.ObjTimer = 64;
		base.Game.World.LiftItem(itemId, 128);
		base.Game.Sound.PushSong(SongId.ItemLift);
		Spec.ClearShowPrices();
		base.Game.AutoSave();
	}

	private void HandlePickUpHint(int index)
	{
		if (TextBox == null)
		{
			throw new Exception();
		}
		ObjType objType = base.ObjType;
		StringId stringId = ((index != 2) ? StringId.AintEnough : (objType switch
		{
			ObjType.Cave12LostHillsHint => StringId.LostHillsHint, 
			ObjType.Cave13LostWoodsHint => StringId.LostWoodsHint, 
			_ => throw new Exception(), 
		}));
		StringId stringId2 = stringId;
		TextBox.Reset(base.Game.World.GetString(stringId2).ToArray());
		Spec.ClearShowPrices();
		Spec.ClearPickUp();
	}

	private void HandlePickUpSpecial(int index)
	{
		if (_personType == PersonType.Gambling)
		{
			if (Spec.GetPrice(index) <= base.Game.World.GetItem(ItemSlot.Rupees))
			{
				int num;
				for (int i = 0; i < 3; i++)
				{
					num = GamblingIndexes[i];
					NumberSign sign = ((num != 2) ? NumberSign.Negative : NumberSign.Positive);
					Span<byte> charBuf = GetPrice(i);
					GlobalFunctions.NumberToStringR(GamblingAmounts[num], sign, ref charBuf);
				}
				Spec.ClearPickUp();
				num = GamblingIndexes[index];
				if (num == 2)
				{
					base.Game.World.PostRupeeWin(GamblingAmounts[num]);
				}
				else
				{
					base.Game.World.PostRupeeLoss(GamblingAmounts[num]);
				}
			}
		}
		else if (_personType == PersonType.MoreBombs)
		{
			byte price = Spec.GetPrice(index);
			if (price <= base.Game.World.GetItem(ItemSlot.Rupees))
			{
				base.Game.World.PostRupeeLoss(price);
				PlayerProfile profile = base.Game.World.Profile;
				profile.Items[ItemSlot.MaxBombs] += 4;
				profile.Items[ItemSlot.Bombs] = profile.Items[ItemSlot.MaxBombs];
				ShowNumbers = false;
				_state = PersonState.PickedUp;
				base.ObjTimer = 64;
			}
		}
		else if (_personType == PersonType.MoneyOrLife)
		{
			byte price2 = Spec.GetPrice(index);
			switch (Spec.GetItemId(index))
			{
			case ItemId.Rupee:
				if (price2 > base.Game.World.GetItem(ItemSlot.Rupees))
				{
					return;
				}
				base.Game.World.PostRupeeLoss(price2);
				break;
			case ItemId.HeartContainer:
			{
				if (price2 > base.Game.World.GetItem(ItemSlot.HeartContainers))
				{
					return;
				}
				PlayerProfile profile2 = base.Game.World.Profile;
				if (profile2.Items[ItemSlot.HeartContainers] <= 3)
				{
					profile2.Hearts = 0;
					break;
				}
				profile2.Items[ItemSlot.HeartContainers]--;
				if (profile2.Hearts > 256)
				{
					profile2.Hearts -= 256;
				}
				base.Game.Sound.PlayEffect(SoundEffect.KeyHeart);
				break;
			}
			default:
				return;
			}
			base.Game.World.MarkItem();
			base.Game.World.OpenShutters();
			ShowNumbers = false;
			_state = PersonState.PickedUp;
			base.ObjTimer = 64;
		}
		else
		{
			byte price3 = Spec.GetPrice(index);
			base.Game.World.PostRupeeWin(price3);
			base.Game.World.MarkItem();
			Spec.ClearPickUp();
			ShowNumbers = true;
		}
	}

	private bool IsGambling()
	{
		if (Spec.GetSpecial() && base.ObjType >= ObjType.Cave1)
		{
			return base.ObjType < ObjType.Cave18;
		}
		return false;
	}

	private void InitGambling()
	{
		for (int i = 0; i < GamblingIndexes.Length; i++)
		{
			GamblingIndexes[i] = (byte)i;
		}
		GamblingAmounts[0] = (byte)((Dice.Now.Next(2) == 0) ? 10u : 40u);
		GamblingAmounts[1] = 10;
		GamblingAmounts[2] = (byte)((Dice.Now.Next(2) == 0) ? 20u : 50u);
		GamblingIndexes.Shuffle();
	}

	private void UpdatePickUp()
	{
		if (base.ObjTimer != 0)
		{
			return;
		}
		Delete();
		if (base.ObjType == ObjType.Grumble)
		{
			base.Game.World.MarkItem();
			base.Game.World.SetItem(ItemSlot.Food, 0);
			base.Game.World.SetPersonWallY(0);
			Actor @object = base.Game.World.GetObject(ObjectSlot.Food);
			if (@object is FoodActor)
			{
				@object.Delete();
			}
		}
	}

	private void UpdateWaitForLetter()
	{
		if (base.Game.World.GetItem(ItemSlot.Letter) == 2)
		{
			_state = PersonState.Idle;
			base.Game.Sound.PlayEffect(SoundEffect.Secret);
		}
	}

	private void UpdateWaitForFood()
	{
		if (base.Game.World.GetObject(ObjectSlot.Food) is FoodActor)
		{
			_state = PersonState.PickedUp;
			base.ObjTimer = 64;
			base.Game.Sound.PlayEffect(SoundEffect.Secret);
		}
	}

	private void CheckStairsHit()
	{
		ReadOnlySpan<byte> readOnlySpan = new byte[3] { 80, 128, 176 };
		if (base.Game.Link.Y != 157)
		{
			return;
		}
		ReadOnlySpan<byte> shortcutRooms = base.Game.World.GetShortcutRooms();
		int x = base.Game.Link.X;
		int num = -1;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (x == readOnlySpan[i])
			{
				num = i;
				break;
			}
		}
		if (num < 0)
		{
			return;
		}
		for (int j = 0; j < shortcutRooms.Length; j++)
		{
			if (shortcutRooms[j] == base.Game.World.CurRoomId)
			{
				int num2 = j + 1 + num;
				if (num2 >= shortcutRooms.Length)
				{
					num2 -= shortcutRooms.Length;
				}
				base.Game.World.LeaveCellarByShortcut(shortcutRooms[num2]);
				return;
			}
		}
		throw new Exception($"CheckStairsHit: Unable to locate {base.Game.World.CurRoomId} in {string.Join(", ", shortcutRooms.ToArray())}");
	}

	public override void Draw()
	{
		switch (_state)
		{
		case PersonState.PickedUp:
			if ((base.Game.FrameCounter & 1) == 0)
			{
				return;
			}
			break;
		case PersonState.Idle:
		case PersonState.WaitingForFood:
		case PersonState.WaitingForStairs:
			DrawDialog();
			break;
		}
		if (_image == null)
		{
			throw new NullReferenceException("_image is null.");
		}
		int index = (int)(Spec.DwellerType - 88);
		Palette palette = _personGraphics[index].Palette;
		palette = CalcPalette(palette);
		_image.Draw(TileSheet.PlayerAndItems, base.X, base.Y, palette);
		if (_state == PersonState.WaitingForLetter)
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			ItemId itemId = Spec.GetItemId(i);
			if (itemId < ItemId.MAX && (_state != PersonState.PickedUp || i != ChosenIndex))
			{
				if (Spec.GetShowItems())
				{
					GlobalFunctions.DrawItemWide(base.Game, itemId, _itemXs[i], 152);
				}
				if (Spec.GetShowPrices() || ShowNumbers)
				{
					GlobalFunctions.DrawString(GetPrice(i), _priceXs[i], 176, Palette.WhiteBgPalette);
				}
			}
		}
		if (Spec.GetShowPrices())
		{
			GlobalFunctions.DrawItemWide(base.Game, ItemId.Rupee, 48, 172);
			GlobalFunctions.DrawChar(Char.X, 64, 176, Palette.WhiteBgPalette);
		}
	}

	private void DrawDialog()
	{
		if (TextBox == null)
		{
			throw new Exception();
		}
		TextBox.Draw();
	}
}
