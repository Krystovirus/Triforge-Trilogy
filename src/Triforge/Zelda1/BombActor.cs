using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class BombActor : Actor
{
	private const int Clouds = 4;

	private const int CloudFrames = 2;

	private static readonly ImmutableArray<ImmutableArray<Point>> _cloudPositions = ImmutableCollectionsMarshal.AsImmutableArray(new ImmutableArray<Point>[2]
	{
		ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
		{
			new Point(0, 0),
			new Point(-13, 0),
			new Point(7, -13),
			new Point(-7, 14)
		}),
		ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
		{
			new Point(0, 0),
			new Point(13, 0),
			new Point(-7, -13),
			new Point(7, 14)
		})
	});

	public BombState BombState;

	private readonly SpriteAnimator _animator;

	public BombActor(Game game, int x, int y)
		: base(game, ObjType.Bomb, x, y)
	{
		Facing = base.Game.Link.Facing;
		Decoration = 0;
		_animator = new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.BombItem)
		{
			Time = 0,
			DurationFrames = 1
		};
	}

	public override void Update()
	{
		ReadOnlySpan<byte> readOnlySpan = new byte[4] { 48, 24, 12, 0 };
		if (base.ObjTimer == 0)
		{
			base.ObjTimer = readOnlySpan[(int)BombState];
			BombState++;
			BombState bombState = BombState;
			if (bombState > BombState.Fading)
			{
				Delete();
				base.ObjTimer = 0;
				return;
			}
			switch (bombState)
			{
			case BombState.Blasting:
				_animator.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, AnimationId.Cloud);
				_animator.Time = 0;
				_animator.DurationFrames = _animator.Animation.Length;
				base.Game.Sound.PlayEffect(SoundEffect.Bomb);
				break;
			case BombState.Fading:
				_animator.AdvanceFrame();
				break;
			}
		}
		if (BombState == BombState.Blasting)
		{
			switch (base.ObjTimer)
			{
			case 22:
				Graphics.EnableGrayscale();
				break;
			case 18:
				Graphics.DisableGrayscale();
				break;
			case 17:
				Graphics.EnableGrayscale();
				break;
			case 13:
				Graphics.DisableGrayscale();
				break;
			}
		}
	}

	public override void Draw()
	{
		if (BombState == BombState.Ticking)
		{
			int num = (16 - _animator.Animation.Width) / 2;
			_animator.Draw(TileSheet.PlayerAndItems, base.X + num, base.Y, Palette.Blue);
			return;
		}
		ImmutableArray<Point> immutableArray = _cloudPositions[base.ObjTimer % 2];
		for (int i = 0; i < 4; i++)
		{
			_animator.Draw(TileSheet.PlayerAndItems, base.X + immutableArray[i].X, base.Y + immutableArray[i].Y, Palette.Blue);
		}
	}
}
