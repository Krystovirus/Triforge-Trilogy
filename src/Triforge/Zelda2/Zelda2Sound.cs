using System;
using System.Collections.Generic;
using Triforge.Classic;

namespace Triforge.Zelda2;

public sealed class Zelda2Sound : NesSound
{
	private readonly Queue<(byte Where, byte What)[]> _frames = new Queue<(byte, byte)[]>();

	private readonly List<(byte, byte)> _now = new List<(byte, byte)>();

	private readonly bool _heard;

	private bool _quiet;

	internal bool Quiet
	{
		get
		{
			return _quiet;
		}
		set
		{
			if (_quiet != value)
			{
				_quiet = value;
				lock (_frames)
				{
					_frames.Clear();
				}
				if (value)
				{
					Silence();
				}
			}
		}
	}

	public Zelda2Sound(byte[] prg, int rate)
		: base(0, Math.Max(rate, 1))
	{
		_heard = rate > 0;
		Array.Copy(prg, 114688, _m, 49152, 16384);
	}

	internal void Ask(int where, byte what)
	{
		if (_heard && !_quiet)
		{
			_now.Add(((byte)where, what));
		}
	}

	internal void EndFrame()
	{
		if (_heard && !_quiet)
		{
			lock (_frames)
			{
				_frames.Enqueue(_now.ToArray());
			}
			_now.Clear();
		}
	}

	protected override void NextFrame()
	{
		lock (_frames)
		{
			int num = ((_frames.Count <= 4) ? 1 : (_frames.Count - 2));
			for (int i = 0; i < num; i++)
			{
				if (!_frames.TryDequeue(out (byte, byte)[] result))
				{
					break;
				}
				(byte, byte)[] array = result;
				for (int j = 0; j < array.Length; j++)
				{
					var (b, v) = array[j];
					Write(16384 + b, v);
				}
			}
		}
		PlayChip();
	}
}
