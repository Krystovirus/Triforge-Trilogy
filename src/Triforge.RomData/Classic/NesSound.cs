using System;
using System.Collections.Generic;

namespace Triforge.Classic;

public abstract class NesSound : Processor
{
	private sealed class Voice
	{
		public int Control;

		public int Sweep;

		public int Period;

		public int Timer;

		public int Step;

		public int Length;

		public int Level;

		public int Divider;

		public int SweepDivider;

		public bool Start;

		public bool SweepReload;

		public bool On;

		public bool First;

		public int Volume
		{
			get
			{
				if ((Control & 0x10) == 0)
				{
					return Level;
				}
				return Control & 0xF;
			}
		}

		public int Target
		{
			get
			{
				if (((uint)Sweep & 8u) != 0)
				{
					return Period - (Period >> (Sweep & 7)) - (First ? 1 : 0);
				}
				return Period + (Period >> (Sweep & 7));
			}
		}

		public bool Muted
		{
			get
			{
				if (Period >= 8)
				{
					if ((Sweep & 8) == 0)
					{
						return Target > 2047;
					}
					return false;
				}
				return true;
			}
		}

		public void Envelope()
		{
			if (Start)
			{
				Start = false;
				Level = 15;
				Divider = Control & 0xF;
				return;
			}
			if (Divider > 0)
			{
				Divider--;
				return;
			}
			Divider = Control & 0xF;
			if (Level > 0)
			{
				Level--;
			}
			else if (((uint)Control & 0x20u) != 0)
			{
				Level = 15;
			}
		}

		public void Half()
		{
			if ((Control & 0x20) == 0 && Length > 0)
			{
				Length--;
			}
			if (SweepDivider == 0 && ((uint)Sweep & 0x80u) != 0 && ((uint)Sweep & 7u) != 0 && !Muted)
			{
				Period = Math.Max(0, Target);
			}
			if (SweepDivider == 0 || SweepReload)
			{
				SweepDivider = (Sweep >> 4) & 7;
				SweepReload = false;
			}
			else
			{
				SweepDivider--;
			}
		}
	}

	private const double ClockRate = 1789772.727;

	private const double FramesPerSecond = 60.0;

	private readonly int _program;

	private readonly Queue<short> _made = new Queue<short>();

	private float _slow;

	private float _last;

	private readonly Voice[] _square = new Voice[2]
	{
		new Voice
		{
			First = true
		},
		new Voice()
	};

	private readonly Voice _noise = new Voice();

	private int _triControl;

	private int _triPeriod;

	private int _triTimer;

	private int _triStep;

	private int _triLength;

	private int _triLinear;

	private int _noiseBits = 1;

	private bool _triReload;

	private bool _triOn;

	private bool _noiseShort;

	private int _dmcRate = 428;

	private int _dmcTimer;

	private int _dmcLevel;

	private int _dmcStart;

	private int _dmcSize;

	private int _dmcAt;

	private int _dmcLeft;

	private int _dmcBits;

	private int _dmcBuffer;

	private bool _dmcLoop;

	private readonly float[] _pulseTable = new float[31];

	private readonly float[] _restTable = new float[203];

	private static readonly int[] s_lengths = new int[32]
	{
		10, 254, 20, 2, 40, 4, 80, 6, 160, 8,
		60, 10, 14, 12, 26, 14, 12, 16, 24, 18,
		48, 20, 96, 22, 192, 24, 72, 26, 16, 28,
		32, 30
	};

	private static readonly int[] s_noise = new int[16]
	{
		4, 8, 16, 32, 64, 96, 128, 160, 202, 254,
		380, 508, 762, 1016, 2034, 4068
	};

	private static readonly int[] s_dmc = new int[16]
	{
		428, 380, 340, 320, 286, 254, 226, 214, 190, 160,
		142, 128, 106, 84, 72, 54
	};

	private static readonly int[] s_shapes = new int[4] { 64, 96, 120, 159 };

	private double _due;

	private double _sum;

	private double _part;

	public int Rate { get; }

	protected NesSound(int program, int rate)
	{
		_program = program;
		Rate = rate;
		for (int i = 0; i < 31; i++)
		{
			_pulseTable[i] = ((i == 0) ? 0f : ((float)(95.52 / (8128.0 / (double)i + 100.0))));
		}
		for (int j = 0; j < 203; j++)
		{
			_restTable[j] = ((j == 0) ? 0f : ((float)(163.67 / (24329.0 / (double)j + 100.0))));
		}
		Chip(21, 15);
	}

	protected void PlayFrame()
	{
		Run(_program);
		Frame();
	}

	protected void PlayChip()
	{
		Frame();
	}

	public void Take(short[] to, int frames, int channels)
	{
		while (_made.Count < frames)
		{
			NextFrame();
		}
		for (int i = 0; i < frames; i++)
		{
			short num = _made.Dequeue();
			for (int j = 0; j < channels; j++)
			{
				to[i * channels + j] = num;
			}
		}
	}

	protected abstract void NextFrame();

	protected void SilentFrame()
	{
		Silence();
		Frame();
	}

	private void Heard(float v)
	{
		_slow += (v - _slow) * 0.0053f * 44100f / (float)Rate;
		_last += (v - _slow - _last) * 0.86f;
		_made.Enqueue((short)Math.Clamp(_last * 42000f, -32768f, 32767f));
	}

	protected override int Read(int at)
	{
		at &= 0xFFFF;
		if (at >= 8192)
		{
			return _m[at];
		}
		return _m[at & 0x7FF];
	}

	protected override void Write(int at, int v)
	{
		at &= 0xFFFF;
		if (at < 8192)
		{
			_m[at & 0x7FF] = (byte)v;
		}
		else if (at >= 16384 && at <= 16407)
		{
			Chip(at & 0x1F, v & 0xFF);
		}
	}

	private void Run(int at)
	{
		_s = 253;
		_m[510] = 254;
		_m[511] = byte.MaxValue;
		_pc = at;
		for (int i = 0; i < 60000; i++)
		{
			if (_pc == 65535)
			{
				break;
			}
			Step();
		}
	}

	protected void Silence()
	{
		Chip(21, 0);
		Chip(21, 15);
		_dmcBits = 0;
	}

	private void Chip(int r, int v)
	{
		if (r < 8)
		{
			Voice voice = _square[r >> 2];
			switch (r & 3)
			{
			case 0:
				voice.Control = v;
				return;
			case 1:
				voice.Sweep = v;
				voice.SweepReload = true;
				return;
			case 2:
				voice.Period = (voice.Period & 0x700) | v;
				return;
			}
			voice.Period = (voice.Period & 0xFF) | ((v & 7) << 8);
			if (voice.On)
			{
				voice.Length = s_lengths[v >> 3];
			}
			voice.Step = 0;
			voice.Start = true;
			return;
		}
		switch (r)
		{
		case 8:
			_triControl = v;
			break;
		case 10:
			_triPeriod = (_triPeriod & 0x700) | v;
			break;
		case 11:
			_triPeriod = (_triPeriod & 0xFF) | ((v & 7) << 8);
			if (_triOn)
			{
				_triLength = s_lengths[v >> 3];
			}
			_triReload = true;
			break;
		case 12:
			_noise.Control = v;
			break;
		case 14:
			_noiseShort = (v & 0x80) != 0;
			_noise.Period = s_noise[v & 0xF];
			break;
		case 15:
			if (_noise.On)
			{
				_noise.Length = s_lengths[v >> 3];
			}
			_noise.Start = true;
			break;
		case 16:
			_dmcLoop = (v & 0x40) != 0;
			_dmcRate = s_dmc[v & 0xF];
			break;
		case 17:
			_dmcLevel = v & 0x7F;
			break;
		case 18:
			_dmcStart = 49152 + v * 64;
			break;
		case 19:
			_dmcSize = v * 16 + 1;
			break;
		case 21:
		{
			_square[0].On = (v & 1) != 0;
			_square[1].On = (v & 2) != 0;
			_triOn = (v & 4) != 0;
			_noise.On = (v & 8) != 0;
			Voice[] square = _square;
			foreach (Voice voice2 in square)
			{
				if (!voice2.On)
				{
					voice2.Length = 0;
				}
			}
			if (!_triOn)
			{
				_triLength = 0;
			}
			if (!_noise.On)
			{
				_noise.Length = 0;
			}
			if ((v & 0x10) == 0)
			{
				_dmcLeft = 0;
			}
			else if (_dmcLeft == 0)
			{
				int i = _dmcStart;
				int dmcSize = _dmcSize;
				_dmcAt = i;
				_dmcLeft = dmcSize;
			}
			break;
		}
		case 23:
			if (((uint)v & 0x80u) != 0)
			{
				Quarter();
				Half();
			}
			break;
		case 9:
		case 13:
		case 20:
		case 22:
			break;
		}
	}

	private void Quarter()
	{
		_square[0].Envelope();
		_square[1].Envelope();
		_noise.Envelope();
		if (_triReload)
		{
			_triLinear = _triControl & 0x7F;
		}
		else if (_triLinear > 0)
		{
			_triLinear--;
		}
		if ((_triControl & 0x80) == 0)
		{
			_triReload = false;
		}
	}

	private void Half()
	{
		_square[0].Half();
		_square[1].Half();
		if ((_triControl & 0x80) == 0 && _triLength > 0)
		{
			_triLength--;
		}
		if ((_noise.Control & 0x20) == 0 && _noise.Length > 0)
		{
			_noise.Length--;
		}
	}

	private void Frame()
	{
		_due += 29829.545449999998;
		double num = 1789772.727 / (double)Rate;
		int num2 = 0;
		while (_due >= 2.0)
		{
			if ((num2 == 7456 || num2 == 14912 || num2 == 22370) ? true : false)
			{
				Quarter();
				if (num2 == 14912)
				{
					Half();
				}
			}
			int num3 = 0;
			Voice[] square = _square;
			foreach (Voice voice in square)
			{
				if (--voice.Timer < 0)
				{
					voice.Timer = voice.Period;
					voice.Step = (voice.Step + 1) & 7;
				}
				if (voice.Length > 0 && !voice.Muted && ((uint)(s_shapes[voice.Control >> 6] >> 7 - voice.Step) & (true ? 1u : 0u)) != 0)
				{
					num3 += voice.Volume;
				}
			}
			_triTimer -= 2;
			if (_triTimer < 0)
			{
				_triTimer += _triPeriod + 1;
				if (_triLength > 0 && _triLinear > 0 && _triPeriod > 1)
				{
					_triStep = (_triStep + 1) & 0x1F;
				}
			}
			int num4 = ((_triStep < 16) ? (15 - _triStep) : (_triStep - 16));
			_noise.Timer -= 2;
			if (_noise.Timer < 0)
			{
				_noise.Timer += Math.Max(4, _noise.Period);
				_noiseBits = (_noiseBits >> 1) | (((_noiseBits ^ (_noiseBits >> ((!_noiseShort) ? 1 : 6))) & 1) << 14);
			}
			int num5 = ((_noise.Length > 0 && (_noiseBits & 1) == 0) ? _noise.Volume : 0);
			_dmcTimer -= 2;
			if (_dmcTimer < 0)
			{
				_dmcTimer += _dmcRate;
				Sample();
			}
			float num6 = _pulseTable[num3] + _restTable[3 * num4 + 2 * num5 + _dmcLevel];
			_sum += num6 * 2f;
			_part += 2.0;
			if (!(_part < num))
			{
				double num7 = _part - num;
				Heard((float)((_sum - (double)num6 * num7) / num));
				double sum = (double)num6 * num7;
				double part = num7;
				_sum = sum;
				_part = part;
			}
			num2 += 2;
			_due -= 2.0;
		}
	}

	private void Sample()
	{
		if (_dmcBits == 0)
		{
			if (_dmcLeft == 0)
			{
				return;
			}
			_dmcBuffer = Read(_dmcAt);
			_dmcAt = ((_dmcAt == 65535) ? 32768 : (_dmcAt + 1));
			_dmcBits = 8;
			if (--_dmcLeft == 0 && _dmcLoop)
			{
				int dmcStart = _dmcStart;
				int dmcSize = _dmcSize;
				_dmcAt = dmcStart;
				_dmcLeft = dmcSize;
			}
		}
		int num = _dmcLevel + ((((uint)_dmcBuffer & (true ? 1u : 0u)) != 0) ? 2 : (-2));
		if (num >= 0 && num <= 127)
		{
			_dmcLevel = num;
		}
		_dmcBuffer >>= 1;
		_dmcBits--;
	}
}
