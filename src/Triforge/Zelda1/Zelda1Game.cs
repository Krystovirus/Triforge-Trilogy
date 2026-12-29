using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Triforge.Classic;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;
using Triforge.Zelda1.UI;

namespace Triforge.Zelda1;

public sealed class Zelda1Game : IClassicGame
{
	private readonly Game _game;

	private readonly ClassicPicture _own = new ClassicPicture();

	private TitleScreen? _title;

	private StateKeeper? _keeper;

	private IReadOnlyList<ClassicFeat>? _feats;

	public string Name => "The Legend of Zelda";

	internal Game Game => _game;

	private StateKeeper Keeper
	{
		get
		{
			StateKeeper stateKeeper = _keeper;
			if (stateKeeper == null)
			{
				Assembly assembly = typeof(Zelda1Game).Assembly;
				(string, object)[] roots = new(string, object)[1] { ("game", _game) };
				Func<Type, string, object> named = (Type type, string name) => new TileImage(new Asset(name));
				(string, object)[] held = Graphics.Held;
				int num = 0;
				(string, object)[] array = new(string, object)[1 + held.Length];
				(string, object)[] array2 = held;
				foreach ((string, object) tuple in array2)
				{
					array[num] = tuple;
					num++;
				}
				array[num] = ("statues", Statues.Held);
				stateKeeper = (_keeper = new StateKeeper(assembly, "Triforge.Zelda1", roots, named, array));
			}
			return stateKeeper;
		}
	}

	public bool Again
	{
		get
		{
			return SaveFolder.Quiet;
		}
		set
		{
			if (SaveFolder.Quiet != value)
			{
				SaveFolder.Quiet = (_game.Sound.Quiet = value);
				if (!value)
				{
					_game.Sound.TakenUp();
				}
			}
		}
	}

	public ClassicScene Scene { get; } = new ClassicScene();


	public bool Modern
	{
		get
		{
			return Graphics.Modern;
		}
		set
		{
			Graphics.Modern = value;
		}
	}

	public bool Playing => _game.World.IsPlayed;

	public bool CanSave => Playing;

	public int File
	{
		get
		{
			int num = (Playing ? (SaveFolder.Profiles.Profiles.IndexOf(_game.World.Profile) + 1) : 0);
			if (num > 3)
			{
				return 0;
			}
			return num;
		}
	}

	public bool Begun
	{
		get
		{
			PlayerProfile profile = _game.World.Profile;
			if (profile != null && profile.GetItem(ItemSlot.Sword) == 0 && profile.GetItem(ItemSlot.HeartContainers) == 3)
			{
				return _game.World.PlacesSeen <= 1;
			}
			return false;
		}
	}

	public IReadOnlyList<ClassicFeat> Feats => _feats ?? (_feats = Zelda1Feats.Of(_game));

	public static IReadOnlyList<ClassicFeat> FeatTexts => Zelda1Feats.Of(null);

	public ClassicPanel? Panel
	{
		get
		{
			if (!Playing)
			{
				return null;
			}
			return _game.World.MakePanel();
		}
	}

	public event Action<int>? Erased
	{
		add
		{
			SaveFolder.Erased += value;
		}
		remove
		{
			SaveFolder.Erased -= value;
		}
	}

	public Zelda1Game(byte[] prg, string language, string? saves, int soundRate)
	{
		Words.Use(language);
		SaveFolder.Use(saves);
		Asset.Load(prg);
		Graphics.Picture = _own;
		_game = new Game();
		if (soundRate > 0)
		{
			_game.Sound.Start(prg, soundRate);
		}
		if (TitleScreen.IsIn(prg))
		{
			_title = new TitleScreen(_game, prg);
		}
	}

	public void Frame(ClassicButtons buttons)
	{
		_game.Input.Set((int)buttons);
		if (_title != null)
		{
			_title.Frame();
			_game.Pass();
			if (_title.Over)
			{
				_title = null;
				_game.World.LeaveToFiles();
			}
		}
		else
		{
			_game.Update();
		}
	}

	public void Draw(ClassicPicture picture)
	{
		Graphics.Picture = picture;
		picture.Unclip();
		picture.Into = ClassicLayer.Ground;
		picture.Modern = Graphics.Modern;
		(picture.WorldX, picture.WorldY) = _game.World.Origin;
		picture.Fill(4278190080u);
		if (_title != null)
		{
			picture.WorldX = 0;
			picture.WorldY = 0;
		}
		if (_title != null)
		{
			_title.Draw(picture);
		}
		else
		{
			_game.Draw();
		}
		picture.Finish();
		if (_title != null)
		{
			Scene.Clear();
		}
		else
		{
			_game.World.Describe(Scene);
		}
		Graphics.Picture = _own;
	}

	public byte[]? TakeState()
	{
		if (Playing && _game.World.Profile != null)
		{
			byte b = 49;
			byte[] array = Keeper.Take();
			int num = 0;
			byte[] array2 = new byte[1 + array.Length];
			array2[num] = b;
			num++;
			ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array);
			readOnlySpan.CopyTo(new Span<byte>(array2).Slice(num, readOnlySpan.Length));
			num += readOnlySpan.Length;
			return array2;
		}
		return null;
	}

	public bool GiveState(byte[] state, bool back)
	{
		List<PlayerProfile> profiles = SaveFolder.Profiles.Profiles;
		if (state.Length < 10 || state[0] != 49)
		{
			return false;
		}
		byte[] array = (back ? null : Keeper.Take());
		try
		{
			Keeper.Give(state[1..]);
		}
		catch (Exception ex) when (((Func<bool>)delegate
		{
			// Could not convert BlockContainer to single expression
			bool flag = array != null;
			if (flag)
			{
				flag = ((ex is InvalidDataException || ex is IOException || ex is ArgumentException || ex is KeyNotFoundException || ex is InvalidCastException || ex is NullReferenceException) ? true : false);
			}
			return flag;
		}).Invoke())
		{
			Keeper.Give(array);
			return false;
		}
		PlayerProfile played = _game.World.Profile;
		int num = profiles.FindIndex((PlayerProfile p) => p.Id == played.Id);
		if (num >= 0)
		{
			profiles[num] = played;
		}
		else if (profiles.Count < 3)
		{
			profiles.Add(played);
		}
		else if (array != null)
		{
			Keeper.Give(array);
			return false;
		}
		_title = null;
		_game.World.TakenUp();
		if (!back)
		{
			_game.Sound.TakenUp();
		}
		return true;
	}

	public void Sound(short[] to, int frames, int channels)
	{
		_game.Sound.Take(to, frames, channels);
	}

	public void Save()
	{
		SaveFolder.SaveProfiles();
	}

	public void Reset()
	{
		_game.World.LeaveToFiles();
	}

	public void Cheer()
	{
		_game.Sound.PlayEffect(SoundEffect.Secret);
	}

	public void Visit(int place)
	{
		if (Playing)
		{
			_game.World.Visit(place);
		}
	}

	public void Choose(int item)
	{
		if (Playing)
		{
			_game.World.Menu.SelectItem((ItemSlot)item);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
	}
}
