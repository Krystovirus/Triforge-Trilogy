using System;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class ZeldaActor : Actor
{
	private const int ZeldaX = 120;

	private const int ZeldaLineX1 = 112;

	private const int ZeldaLineX2 = 128;

	private const int ZeldaY = 136;

	private const int ZeldaLineY = 149;

	private const int LinkX = 136;

	private const int LinkY = 136;

	private int _state;

	private readonly SpriteImage _image;

	public override bool IsReoccuring => false;

	private ZeldaActor(Game game, int x = 120, int y = 136)
		: base(game, ObjType.Zelda, x, y)
	{
		_image = new SpriteImage(TileSheet.Boss, AnimationId.LinkWalk_LittleShield_Up);
	}

	public static ZeldaActor Make(Game game)
	{
		ReadOnlySpan<byte> readOnlySpan = new byte[4] { 96, 112, 128, 144 };
		ReadOnlySpan<byte> readOnlySpan2 = new byte[4] { 181, 157, 157, 181 };
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			GuardFireActor obj = new GuardFireActor(game, readOnlySpan[i], readOnlySpan2[i]);
			game.World.SetObject((ObjectSlot)(1 + i), obj);
		}
		return new ZeldaActor(game);
	}

	public override void Update()
	{
		Link link = base.Game.Link;
		if (_state == 0)
		{
			int x = link.X;
			int y = link.Y;
			if (x >= 112 && x <= 128 && y <= 149)
			{
				_state = 1;
				link.SetState(PlayerState.Paused);
				link.X = 136;
				link.Y = 136;
				link.Facing = Direction.Left;
				base.Game.Sound.PlaySong(SongId.Zelda, SongStream.MainSong, false);
				base.ObjTimer = 128;
			}
		}
		else if (base.ObjTimer == 0)
		{
			link.SetState(PlayerState.Idle);
			base.Game.World.WinGame();
		}
	}

	public override void Draw()
	{
		_image.Draw(TileSheet.Boss, base.X, base.Y, Palette.Player);
	}
}
