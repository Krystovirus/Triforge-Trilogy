using System;
using Triforge.Classic;

namespace Triforge.Zelda1;

internal sealed class Sound
{
	private sealed class Program : NesSound
	{
		private readonly Sound _sound;

		private const int Begin = 38949;

		private const int Asked = 1536;

		private static readonly int[] s_plays = new int[5] { 1545, 1544, 1543, 1542, 1541 };

		public Program(Sound sound, byte[] prg, int rate)
			: base(38949, rate)
		{
			_sound = sound;
			Array.Copy(prg, 0, _m, 32768, 16384);
			Array.Copy(prg, 114688, _m, 49152, 16384);
		}

		protected override void NextFrame()
		{
			_sound.MakeFrame(this);
		}

		public new void PlayFrame()
		{
			base.PlayFrame();
		}

		public void Ask(int where, int what)
		{
			_m[1536 + where] = (byte)what;
		}

		public bool Plays(int where)
		{
			if (_m[s_plays[where]] == 0)
			{
				return _m[1536 + where] != 0;
			}
			return true;
		}

		public void StopSong()
		{
			_m[s_plays[0]] = 0;
		}

		public void StopAmbient()
		{
			_m[s_plays[1]] = 0;
			if ((_m[s_plays[3]] & 0x20u) != 0)
			{
				_m[s_plays[3]] = 0;
			}
			Write(16405, 15);
		}

		public void StopEffects()
		{
			for (int i = 1; i <= 4; i++)
			{
				_m[1536 + i] = (_m[s_plays[i]] = 0);
			}
			Silence();
		}

		public void StopAll()
		{
			StopEffects();
			_m[1536] = (_m[s_plays[0]] = 0);
		}

		public void PlaySilence()
		{
			SilentFrame();
		}
	}

	public const int AmbientInstance = 4;

	private const int Songs = 0;

	private const int Samples = 1;

	private const int Tunes = 2;

	private const int Noises = 3;

	private const int ShortTunes = 4;

	private static readonly (int Where, int What)[] s_songs = new(int, int)[12]
	{
		(0, 128),
		(0, 16),
		(0, 1),
		(0, 64),
		(0, 8),
		(0, 4),
		(0, 2),
		(0, 32),
		(2, 64),
		(2, 128),
		(2, 16),
		(0, 6)
	};

	private static readonly (int Where, int What)[] s_effects = new(int, int)[25]
	{
		(3, 32),
		(1, 1),
		(1, 2),
		(1, 4),
		(1, 8),
		(1, 16),
		(1, 32),
		(1, 64),
		(2, 1),
		(2, 2),
		(2, 4),
		(2, 8),
		(2, 32),
		(3, 1),
		(3, 2),
		(3, 4),
		(3, 8),
		(3, 16),
		(4, 1),
		(4, 2),
		(4, 4),
		(4, 8),
		(4, 16),
		(4, 32),
		(4, 64)
	};

	[Unkept]
	private Program? _program;

	private SongId? _main;

	private bool _mainLoops;

	[Unkept]
	private SongId? _event;

	private SoundEffect? _ambient;

	private bool _paused;

	[Unkept]
	public bool Quiet;

	public void Start(byte[] prg, int rate)
	{
		_program = new Program(this, prg, rate);
	}

	public void Take(short[] to, int frames, int channels)
	{
		if (_program == null)
		{
			Array.Clear(to);
		}
		else
		{
			_program.Take(to, frames, channels);
		}
	}

	public void PlayEffect(SoundEffect id, bool loop = false, int instance = -1)
	{
		if (loop && instance == 4)
		{
			_ambient = id;
		}
		Ask(s_effects[(int)id]);
	}

	public void PlaySong(SongId song, SongStream stream, bool loop)
	{
		if (stream == SongStream.MainSong)
		{
			SongId? main = song;
			bool mainLoops = loop;
			_main = main;
			_mainLoops = mainLoops;
			_event = null;
		}
		else
		{
			_event = song;
		}
		Ask(s_songs[(int)song]);
	}

	public void PushSong(SongId song)
	{
		_event = song;
		_program?.StopSong();
		Ask(s_songs[(int)song]);
	}

	public void StopEffect(StopEffect effect)
	{
		_ambient = null;
		_program?.StopAmbient();
	}

	public void StopEffects()
	{
		_ambient = null;
		_program?.StopEffects();
	}

	public void StopAll()
	{
		_main = (_event = null);
		_ambient = null;
		_program?.StopAll();
	}

	public void Pause()
	{
		_paused = true;
	}

	public void Unpause()
	{
		_paused = false;
	}

	private void MakeFrame(Program program)
	{
		if (_paused || Quiet)
		{
			program.PlaySilence();
			return;
		}
		SoundEffect? ambient = _ambient;
		if (ambient.HasValue)
		{
			SoundEffect valueOrDefault = ambient.GetValueOrDefault();
			if (!program.Plays(s_effects[(int)valueOrDefault].Where))
			{
				Ask(s_effects[(int)valueOrDefault]);
			}
		}
		SongId? @event = _event;
		if (@event.HasValue)
		{
			SongId valueOrDefault2 = @event.GetValueOrDefault();
			if (!program.Plays(s_songs[(int)valueOrDefault2].Where))
			{
				_event = null;
				@event = _main;
				if (@event.HasValue)
				{
					SongId valueOrDefault3 = @event.GetValueOrDefault();
					Ask(s_songs[(int)valueOrDefault3]);
				}
				goto IL_011a;
			}
		}
		if (!_event.HasValue && _mainLoops)
		{
			@event = _main;
			if (@event.HasValue)
			{
				SongId valueOrDefault4 = @event.GetValueOrDefault();
				if (!program.Plays(s_songs[(int)valueOrDefault4].Where))
				{
					Ask(s_songs[(int)valueOrDefault4]);
				}
			}
		}
		goto IL_011a;
		IL_011a:
		program.PlayFrame();
	}

	private void Ask((int Where, int What) sound)
	{
		if (!Quiet)
		{
			_program?.Ask(sound.Where, sound.What);
		}
	}

	public void TakenUp()
	{
		_program?.StopAll();
		_event = null;
		SongId? main = _main;
		if (main.HasValue)
		{
			SongId valueOrDefault = main.GetValueOrDefault();
			Ask(s_songs[(int)valueOrDefault]);
		}
	}
}
