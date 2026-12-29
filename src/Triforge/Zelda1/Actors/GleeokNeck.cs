using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class GleeokNeck
{
	private struct Limits
	{
		public int Value0;

		public int Value1;

		public int Value2;
	}

	public const int MaxParts = 5;

	public const int HeadIndex = 4;

	public const int ShooterIndex = 4;

	private static readonly ImmutableArray<byte> _startYs = ImmutableCollectionsMarshal.AsImmutableArray(new byte[5] { 111, 116, 121, 126, 131 });

	public int HP;

	private readonly Point[] _parts = new Point[5];

	private readonly SpriteImage _neckImage;

	private readonly SpriteImage _headImage;

	private readonly Game _game;

	private int _startHeadTimer;

	private int _xSpeed;

	private int _ySpeed;

	private int _changeXDirTimer;

	private int _changeYDirTimer;

	private int _changeDirsTimer;

	private bool _isAlive;

	public GleeokNeck(Game game, int index)
	{
		_game = game;
		for (int i = 0; i < 5; i++)
		{
			_parts[i].X = 124;
			_parts[i].Y = _startYs[i];
		}
		HP = 160;
		_isAlive = true;
		_changeXDirTimer = 6;
		_changeYDirTimer = 3;
		_xSpeed = 1;
		_ySpeed = 1;
		_changeDirsTimer = 0;
		_startHeadTimer = 0;
		if ((index == 0 || index == 2) ? true : false)
		{
			_xSpeed = -1;
		}
		else
		{
			_ySpeed = -1;
		}
		_startHeadTimer = index switch
		{
			1 => 12, 
			2 => 24, 
			3 => 36, 
			_ => _startHeadTimer, 
		};
		_neckImage = new SpriteImage(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Left);
		_headImage = new SpriteImage(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Down);
	}

	public bool IsAlive()
	{
		return _isAlive;
	}

	public void SetDead()
	{
		_isAlive = false;
	}

	public void SetHP(int value)
	{
		HP = value;
	}

	public Point GetPartLocation(int partIndex)
	{
		return new Point(_parts[partIndex].X, _parts[partIndex].Y);
	}

	public void Update()
	{
		MoveNeck();
		MoveHead();
		TryShooting();
	}

	public void Draw()
	{
		for (int i = 0; i < 4; i++)
		{
			_neckImage.Draw(TileSheet.Boss, _parts[i].X, _parts[i].Y, Palette.SeaPal);
		}
		_headImage.Draw(TileSheet.Boss, _parts[4].X, _parts[4].Y, Palette.SeaPal);
	}

	private void MoveHead()
	{
		if (_startHeadTimer != 0)
		{
			_startHeadTimer--;
			return;
		}
		_parts[4].X += _xSpeed;
		_parts[4].Y += _ySpeed;
		_changeDirsTimer++;
		if (_changeDirsTimer >= 4)
		{
			_changeDirsTimer = 0;
			_changeXDirTimer++;
			if (_changeXDirTimer >= 12)
			{
				_changeXDirTimer = 0;
				_xSpeed = -_xSpeed;
			}
			_changeYDirTimer++;
			if (_changeYDirTimer >= 6)
			{
				_changeYDirTimer = 0;
				_ySpeed = -_ySpeed;
			}
		}
	}

	private void TryShooting()
	{
		if (Dice.Now.GetByte() < 32 && _game.World.GetObject(ObjectSlot.Monster11) == null)
		{
			_game.ShootFireball(ObjType.Fireball2, _parts[4].X, _parts[4].Y);
		}
	}

	private void MoveNeck()
	{
		Limits limits = default(Limits);
		Limits limits2 = default(Limits);
		int num = (_parts[4].X - _parts[0].X) / 4;
		GetLimits(Math.Abs(num), ref limits);
		GetLimits(Math.Abs(_parts[4].Y - _parts[0].Y) / 4, ref limits2);
		for (int i = 0; i < 4; i++)
		{
			if (Math.Abs(_parts[i].X - _parts[i + 1].X) >= limits.Value2)
			{
				int x = _parts[i + 1].X;
				int num2 = x + 2;
				if (x >= _parts[i].X)
				{
					num2 -= 4;
				}
				_parts[i + 1].X = num2;
			}
			if (Math.Abs(_parts[i].Y - _parts[i + 1].Y) >= limits2.Value2)
			{
				int y = _parts[i + 1].Y;
				int num3 = y + 2;
				if (y >= _parts[i].Y)
				{
					num3 -= 4;
				}
				_parts[i + 1].Y = num3;
			}
		}
		for (int j = 0; j < 3; j++)
		{
			Stretch(j, ref limits, ref limits2);
		}
		for (int num4 = 2; num4 >= 0; num4--)
		{
			int num5 = _parts[0].X;
			for (int num6 = num4; num6 >= 0; num6--)
			{
				num5 += num;
			}
			int num7 = _parts[num4 + 1].X + 1;
			if (num5 < _parts[num4 + 1].X)
			{
				num7 -= 2;
			}
			_parts[num4 + 1].X = num7;
		}
		for (int num8 = 1; num8 >= 0; num8--)
		{
			int y2 = _parts[num8 + 2].Y;
			if (y2 < _parts[num8 + 1].Y)
			{
				if (y2 < _parts[num8 + 3].Y)
				{
					_parts[num8 + 2].Y++;
				}
			}
			else if (y2 >= _parts[num8 + 3].Y)
			{
				_parts[num8 + 2].Y--;
			}
		}
	}

	private static void GetLimits(int distance, ref Limits limits)
	{
		if (distance > 4)
		{
			distance = 4;
		}
		limits.Value0 = distance;
		distance += 4;
		if (distance > 8)
		{
			distance = 8;
		}
		limits.Value1 = distance;
		distance += 4;
		if (distance > 11)
		{
			distance = 11;
		}
		limits.Value2 = distance;
	}

	private void Stretch(int index, ref Limits xLimits, ref Limits yLimits)
	{
		int num = 0;
		int num2 = Math.Abs(_parts[index + 2].X - _parts[index + 1].X);
		if (num2 >= xLimits.Value0)
		{
			num++;
		}
		if (num2 >= xLimits.Value1)
		{
			num++;
		}
		int num3 = Math.Abs(_parts[index + 2].Y - _parts[index + 1].Y);
		if (num3 >= yLimits.Value0)
		{
			num += 3;
		}
		if (num3 >= yLimits.Value1)
		{
			num += 3;
		}
		Action<int> action = num switch
		{
			0 => CrossedNoLimits, 
			1 => CrossedLowLimit, 
			2 => CrossedMidXLimit, 
			3 => CrossedLowLimit, 
			4 => CrossedLowLimit, 
			5 => CrossedMidXLimit, 
			6 => CrossedMidYLimit, 
			7 => CrossedMidYLimit, 
			8 => CrossedBothMidLimits, 
			_ => throw new ArgumentOutOfRangeException("funcIndex", num, "Invalid funcIndex for GleeokNeck."), 
		};
		action(index);
	}

	private void CrossedNoLimits(int index)
	{
		if (Dice.Now.Next(2) == 0)
		{
			int x = _parts[index + 1].X;
			int num = x + 2;
			if (x < _parts[index + 2].X)
			{
				num -= 4;
			}
			_parts[index + 1].X = num;
		}
		else
		{
			int y = _parts[index + 1].Y;
			int num2 = y + 2;
			if (y <= _parts[index + 2].Y)
			{
				num2 -= 4;
			}
			_parts[index + 1].Y = num2;
		}
	}

	private void CrossedLowLimit(int index)
	{
	}

	private void CrossedMidYLimit(int index)
	{
		int y = _parts[index + 1].Y;
		int num = y + 2;
		if (y > _parts[index + 2].Y)
		{
			num -= 4;
		}
		_parts[index + 1].Y = num;
	}

	private void CrossedMidXLimit(int index)
	{
		int x = _parts[index + 1].X;
		int num = x + 2;
		if (x >= _parts[index + 2].X)
		{
			num -= 4;
		}
		_parts[index + 1].X = num;
	}

	private void CrossedBothMidLimits(int index)
	{
		if (Dice.Now.Next(2) == 0)
		{
			CrossedMidXLimit(index);
		}
		else
		{
			CrossedMidYLimit(index);
		}
	}
}
