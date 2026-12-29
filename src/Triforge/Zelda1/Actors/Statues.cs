using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Classic;

namespace Triforge.Zelda1.Actors;

internal static class Statues
{
	private const int Patterns = 3;

	private const int MaxStatues = 4;

	private static readonly ImmutableArray<byte> _statueCounts = ImmutableCollectionsMarshal.AsImmutableArray(new byte[3] { 4, 2, 2 });

	private static readonly ImmutableArray<byte> _startTimers = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 80, 128, 240, 96 });

	private static readonly ImmutableArray<byte> _patternOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new byte[3] { 0, 4, 6 });

	private static readonly ImmutableArray<byte> _xs = ImmutableCollectionsMarshal.AsImmutableArray(new byte[8] { 36, 200, 36, 200, 100, 136, 72, 168 });

	private static readonly ImmutableArray<byte> _ys = ImmutableCollectionsMarshal.AsImmutableArray(new byte[8] { 192, 188, 100, 92, 148, 140, 130, 134 });

	[Unkept]
	private static readonly byte[] _timers = new byte[4];

	internal static object Held => _timers;

	public static void Init()
	{
		Array.Fill(_timers, (byte)0);
	}

	public static void Update(Game game, int pattern)
	{
		if ((pattern < 0 || pattern >= 3) ? true : false)
		{
			throw new ArgumentOutOfRangeException("pattern", pattern, "Pattern is out of range.");
		}
		if (game.World.FindEmptyMonsterSlot() < ObjectSlot.Monster6)
		{
			return;
		}
		Link link = game.Link;
		byte b = _statueCounts[pattern];
		for (int i = 0; i < b; i++)
		{
			byte num = _timers[i];
			_timers[i]--;
			if (num != 0)
			{
				continue;
			}
			byte @byte = Dice.Now.GetByte();
			if (@byte < 240)
			{
				int index = @byte & 3;
				_timers[i] = _startTimers[index];
				int index2 = i + _patternOffsets[pattern];
				byte b2 = _xs[index2];
				byte b3 = _ys[index2];
				if (Math.Abs(b2 - link.X) >= 24 || Math.Abs(b3 - link.Y) >= 24)
				{
					game.ShootFireball(ObjType.Fireball, b2, b3);
				}
			}
		}
	}
}
