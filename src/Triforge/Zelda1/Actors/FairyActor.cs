using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class FairyActor : FlyingActor
{
	private static readonly ImmutableArray<AnimationId> _fairyAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.Fairy,
		AnimationId.Fairy,
		AnimationId.Fairy,
		AnimationId.Fairy
	});

	private static readonly FlyerSpec _fairySpec = new FlyerSpec(_fairyAnimMap, TileSheet.PlayerAndItems, Palette.Red, 160);

	private int _timer;

	public FairyActor(Game game, int x, int y)
		: base(game, ObjType.Item, _fairySpec, x, y)
	{
		_timer = 255;
		Decoration = 0;
		Facing = Direction.Up;
		CurSpeed = 127;
		base.Game.Sound.PlayEffect(SoundEffect.Item);
	}

	public override void Update()
	{
		if ((base.Game.FrameCounter & 1) == 1)
		{
			_timer--;
		}
		if (_timer == 0)
		{
			Delete();
			return;
		}
		UpdateStateAndMove();
		ReadOnlySpan<ObjectSlot> readOnlySpan = ((ReadOnlySpan<ObjectSlot>)new ObjectSlot[] { (ObjectSlot)24, (ObjectSlot)14 });
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			ObjectSlot slot = readOnlySpan[i];
			Actor @object = base.Game.World.GetObject(slot);
			if (@object != null && !@object.IsDeleted && TouchesObject(@object))
			{
				base.Game.World.AddItem(ItemId.Fairy);
				Delete();
				break;
			}
		}
	}

	protected override void UpdateFullSpeedImpl()
	{
		GoToState(FlyingActorState.Turn, 6);
	}

	protected override int GetFrame()
	{
		return (MoveCounter & 4) >> 2;
	}

	private bool TouchesObject(Actor obj)
	{
		int num = Math.Abs(obj.X - base.X);
		int num2 = Math.Abs(obj.Y - base.Y);
		if (num <= 8)
		{
			return num2 <= 8;
		}
		return false;
	}
}
