using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class ItemObjActor : Actor
{
	private static readonly ImmutableArray<ObjectSlot> _weaponSlots = ImmutableCollectionsMarshal.AsImmutableArray(new ObjectSlot[3]
	{
		ObjectSlot.PlayerSword,
		ObjectSlot.Boomerang,
		ObjectSlot.Arrow
	});

	private readonly ItemId _itemId;

	private readonly bool _isRoomItem;

	private int _timer;

	public ItemObjActor(Game game, ItemId itemId, bool isRoomItem, int x, int y)
		: base(game, ObjType.Item, x, y)
	{
		Decoration = 0;
		_itemId = itemId;
		_isRoomItem = isRoomItem;
		if (!isRoomItem)
		{
			_timer = 511;
		}
	}

	private bool TouchesObject(Actor obj)
	{
		int num = Math.Abs(obj.X - base.X);
		int num2 = Math.Abs(obj.Y + 3 - base.Y);
		if (num <= 8)
		{
			return num2 <= 8;
		}
		return false;
	}

	public override void Update()
	{
		if (!_isRoomItem)
		{
			_timer--;
			if (_timer == 0)
			{
				Delete();
				return;
			}
			if (_timer >= 480)
			{
				return;
			}
		}
		bool flag = false;
		if (TouchesObject(base.Game.Link))
		{
			flag = true;
		}
		else if (!_isRoomItem)
		{
			ImmutableArray<ObjectSlot>.Enumerator enumerator = _weaponSlots.GetEnumerator();
			while (enumerator.MoveNext())
			{
				ObjectSlot current = enumerator.Current;
				Actor @object = base.Game.World.GetObject(current);
				if (@object != null && !@object.IsDeleted && TouchesObject(@object))
				{
					flag = true;
					break;
				}
			}
		}
		if (!flag)
		{
			return;
		}
		if (_isRoomItem)
		{
			base.Game.World.MarkItem();
		}
		Delete();
		if (_itemId == ItemId.PowerTriforce)
		{
			base.Game.World.OnTouchedPowerTriforce();
			base.Game.Sound.PlayEffect(SoundEffect.RoomItem);
			return;
		}
		base.Game.World.AddItem(_itemId);
		if (_itemId == ItemId.TriforcePiece)
		{
			base.Game.World.EndLevel();
			base.Game.AutoSave();
		}
		else if (base.Game.World.IsUWCellar())
		{
			base.Game.World.LiftItem(_itemId, 128);
			base.Game.Sound.PushSong(SongId.ItemLift);
			base.Game.AutoSave();
		}
	}

	public override void Draw()
	{
		if (_isRoomItem || _timer < 480 || ((uint)_timer & 2u) != 0)
		{
			GlobalFunctions.DrawItemWide(base.Game, _itemId, base.X, base.Y);
		}
	}
}
