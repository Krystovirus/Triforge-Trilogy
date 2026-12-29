using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Classic;
using Triforge.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.Engine.Settings;
using Triforge.Host.DevTools;
using Triforge.Host.Rendering;
using Triforge.Modding;
using Triforge.Presentation;
using Triforge.Presentation.Input;
using Triforge.Presentation.Settings;
using Triforge.Presentation.Ui;
using Triforge.Snes;
using Triforge.Zelda2;
using Triforge.ZeldaGame;

namespace Triforge.Host.Classic;

public sealed class ClassicEngine : Game
{
	private static readonly HashSet<string> s_settings = new HashSet<string>
	{
		"TouchButtons", "TouchOpacity", "TouchSize", "TouchLayout", "TouchFollow", "TouchVibration", "TouchFast", "Fullscreen", "WindowSize", "Orientation",
		"SecondScreen", "FillScreen", "RenderLines", "FpsLimit", "VSync", "ExtendedAspectRatio", "Filter", "ScreenEffect", "Brightness", "MenuTextSize",
		"ShowFps", "ShowUps", "Quality", "GraphicsStyle", "OriginalPictures", "UhdRelief", "DioramaFocus", "FogOfWar", "EnhWater", "EnhWaterSurface", "EnhWaterStyle", "EnhWaterFoam", "EnhWaterMist", "EnhReflections", "EnhSkyReflection",
		"EnhWaterGlints", "EnhCaustics", "EnhLights", "LightStrength", "EnhAmbience", "EnhCloudShadows", "EnhShadows", "Volume", "AudioFrequency", "Buttons",
		"GameSpeed", "TurboKey", "TurboSpeed", "PadLayout", "SwapButtons", "StickAsDpad", "Deadzone", "ControllerInBackground", "Vibration"
	};

	private static readonly (uint At, int Place)[] s_visits = (from v in (LaunchArgs.Get("TF_PLACE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
		select v.Split(':') into v
		select (uint.Parse(v[0]), Convert.ToInt32(v[1], 16))).ToArray();

	private static readonly (uint At, string What, int Slot)[] s_states = (from v in (LaunchArgs.Get("TF_STATE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
		select v.Split(':') into v
		select (uint.Parse(v[0]), v[1], int.Parse(v[2]))).ToArray();

	private readonly GraphicsDeviceManager _graphics;

	private readonly IClassicGame _game;

	private readonly Display _display;

	private readonly FrameClock _clock = new FrameClock();

	private readonly AudioOutput _audio;

	private readonly InputRouter _input;

	private readonly TestRun _testRun = new TestRun();

	private readonly ClassicSidePanel _sidePanel;

	private readonly ClassicPicture _picture = new ClassicPicture();

	private readonly ClassicRewind _rewind;

	private SpriteBatch _spriteBatch;

	private Texture2D _pixel;

	private Texture2D _texture;

	private HudLayer _noHud;

	private ShaderPipeline _shaders;

	private HdLayers _hd;

	private uint _drawnFrame;

	private Overlays _overlays;

	private uint _frame;

	private bool _drawn;

	private bool _exitConfirmed;

	private bool _over;

	public static Action Ended
	{
		get
		{
			return TriforgeEngine.Ended;
		}
		set
		{
			TriforgeEngine.Ended = value;
		}
	}

	private string StateName
	{
		get
		{
			if (!(_game is Zelda2Game))
			{
				return "zelda1";
			}
			return "zelda2";
		}
	}

	public ClassicEngine()
	{
		_graphics = new GraphicsDeviceManager(this);
		WindowPicture.Prepare(_graphics);
		base.Content.RootDirectory = (OperatingSystem.IsAndroid() ? "Content" : Path.Combine(AppContext.BaseDirectory, "Content"));
		base.IsMouseVisible = false;
		base.IsFixedTimeStep = false;
		GameLog.Initialize();
		ZeldaRtl.Env = new ZeldaEnv
		{
			ppu = new Ppu()
		};
		ZeldaRtl.Env.ppu.Reset();
		Config config = GameStartup.LoadSettings();
		ushort audioFreq = config.AudioFreq;
		int soundRate = ((audioFreq >= 11025 && audioFreq <= 48000) ? config.AudioFreq : 44100);
		ClassicStart.EnsureSaveFolder(GameFolders.AssetsFile);
		_game = ClassicStart.Make(GameFolders.AssetsFile, GameFolders.Saves, soundRate);
		_display = new Display(_graphics, base.Window)
		{
			Title = _game.Name
		};
		_audio = new AudioOutput
		{
			Source = _game.Sound
		};
		_input = new InputRouter(OpenPauseMenu, SaveAndQuit, delegate
		{
		}, delegate
		{
		}, delegate
		{
		})
		{
			OtherStates = StateSlot
		};
		_rewind = new ClassicRewind(_game);
		_sidePanel = new ClassicSidePanel(_game);
		GameSettings.Only = s_settings;
		PauseScreen.OtherGame = AboutFile;
		AchievementArt.OtherGame = _game.Name;
		AchievementBook.DefaultSound = UnlockSound.None;
		AchievementBook.PlayOther(_game.Feats.Select((ClassicFeat f) => new Achievement("game", f.Id, f.Name, f.Description)
		{
			Hidden = f.Hidden,
			Goal = ((f.Goal > 1) ? f.Goal : 0),
			Measure = ((f.Goal > 1) ? f.Now : null),
			Condition = ((f.Goal > 1) ? null : ((Func<bool>)(() => f.Now() >= 1)))
		}).ToList());
		AchievementBook.Unlocked += delegate(Achievement _, bool quiet)
		{
			if (!quiet)
			{
				_game.Cheer();
			}
		};
		_game.Erased += AchievementBook.FileRemoved;
	}

	private static string StateFile(string game, int slot)
	{
		return Path.Combine(GameFolders.Saves, $"{game}-state{slot}.sav");
	}

	private bool StateSlot(int kind, int slot)
	{
		string text = StateFile(StateName, slot);
		try
		{
			if (kind == 0)
			{
				byte[] array = _game.TakeState();
				if (array == null)
				{
					return false;
				}
				Directory.CreateDirectory(GameFolders.Saves);
				using (DeflateStream deflateStream = new DeflateStream(File.Create(text + ".new"), CompressionLevel.Fastest))
				{
					deflateStream.Write(array);
				}
				File.Move(text + ".new", text, true);
				return true;
			}
			if (!File.Exists(text))
			{
				return false;
			}
			MemoryStream memoryStream = new MemoryStream();
			using (DeflateStream deflateStream2 = new DeflateStream(File.OpenRead(text), CompressionMode.Decompress))
			{
				deflateStream2.CopyTo(memoryStream);
			}
			if (!_game.GiveState(memoryStream.ToArray(), false))
			{
				return false;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException) ? 1 : 0) != 0)
		{
			GameLog.Log($"state {slot}: {ex.Message}");
			return false;
		}
		_rewind.Forget();
		AchievementBook.StateLoaded();
		_drawn = false;
		return true;
	}

	private string AboutFile()
	{
		var (num, flag) = AchievementBook.PlayTimeOf(_game.File);
		if (num >= 0)
		{
			return _game.Name + "   ·   " + AchievementBook.FormatTime(num) + (flag ? "" : "+");
		}
		return _game.Name;
	}

	protected override void Initialize()
	{
		HiddenRun.BeforeShown(base.Window);
		GameStartup.FineTimer();
		GameSettings.Changed += ApplyLiveSettings;
		UiScreens.Host = new ModUiHost();
		QuickNote.Install();
		AchievementToast.Install();
		ApplyShape();
		_display.ApplyMode();
		_display.UpdateTitle(false);
		base.Window.AllowUserResizing = true;
		base.Initialize();
	}

	protected override void LoadContent()
	{
		_spriteBatch = new SpriteBatch(base.GraphicsDevice);
		_pixel = new Texture2D(base.GraphicsDevice, 1, 1, false, SurfaceFormat.Color);
		_pixel.SetData(new Color[1] { Color.White });
		_noHud = new HudLayer(base.GraphicsDevice);
		_hd = new HdLayers(base.GraphicsDevice, base.Content);
		_shaders = new ShaderPipeline(base.GraphicsDevice, base.Content, _spriteBatch, _hd);
		_overlays = new Overlays(base.GraphicsDevice, _spriteBatch, _pixel);
		_audio.Start(Config.Instance);
		UiTheme.Load(base.GraphicsDevice, base.Content);
		_testRun.Start(() => _frame);
		switch (_testRun.TakeOpenAtStart())
		{
		case "pause":
			OpenPauseMenu(null);
			break;
		case "quit":
			OpenPauseMenu("Quit");
			break;
		case "options":
			UiScreens.Open(new OptionsScreen());
			break;
		}
	}

	private void ApplyShape()
	{
		Config instance = Config.Instance;
		instance.ExtendedAspectRatio = 0;
		instance.AutoAspect = false;
		Config.Apply(new(string, string, string)[1] { ConfigTranslation.PictureShape(SettingsStore.General) });
		double num = (double)(instance.ExtendedAspectRatio * 2 + 256) / (instance.ExtendY ? 240.0 : 224.0);
		instance.ExtendY = true;
		bool flag = instance.AutoAspect || instance.ExtendedAspectRatio != 0;
		Display.ResolveAutoAspect(instance);
		if (!instance.AutoAspect)
		{
			instance.ExtendedAspectRatio = (flag ? Math.Max(0, (int)Math.Round((num * 240.0 - 256.0) / 2.0)) : 0);
		}
		_display.SetPictureSize(instance);
		_picture.Shape(instance.ExtendedAspectRatio);
		_drawn = false;
	}

	private void ApplyLiveSettings()
	{
		ApplyShape();
		_display.ApplyLiveChanges(base.GraphicsDevice);
	}

	private void OpenPauseMenu(string ask)
	{
		UiScreens.Open(new PauseScreen(() => _game.CanSave, () => _game.CanSave, _game.Save, delegate
		{
			_game.Reset();
			_rewind.Forget();
			_drawn = false;
		}, Leave, ask));
	}

	private bool SaveAndQuit(bool lastTime)
	{
		if (!_game.Playing || (UiScreens.IsOpen && !UiScreens.OnlyMenus))
		{
			return true;
		}
		UiScreens.CloseAll();
		_game.Save();
		_game.Reset();
		_input.ScreenOpen();
		_clock.Hold();
		return true;
	}

	private static ClassicButtons ButtonsOf(int snes)
	{
		ClassicButtons b = ClassicButtons.None;
		On(257, ClassicButtons.A);
		On(514, ClassicButtons.B);
		On(8, ClassicButtons.Start);
		On(4, ClassicButtons.Select);
		On(1024, ClassicButtons.ItemBefore);
		On(2048, ClassicButtons.ItemAfter);
		On(16, ClassicButtons.Up);
		On(32, ClassicButtons.Down);
		On(64, ClassicButtons.Left);
		On(128, ClassicButtons.Right);
		return b;
		void On(int from, ClassicButtons to)
		{
			if ((snes & from) != 0)
			{
				b |= to;
			}
		}
	}

	protected override void Update(GameTime gameTime)
	{
		if (!_over)
		{
			bool flag = _testRun.HoldKeys(_frame);
			PlayerKeys.Update();
			TouchPad.Update(base.GraphicsDevice.Viewport.Width, base.GraphicsDevice.Viewport.Height);
			if (_display.Turned(base.GraphicsDevice.Viewport))
			{
				ApplyLiveSettings();
			}
			_sidePanel.Update(base.GraphicsDevice.Viewport, _display.SnesWidth, _display.SnesHeight);
			if (_testRun.OpenDue(_frame, UiScreens.IsOpen, out var ask))
			{
				OpenPauseMenu(ask);
			}
			_input.Update(base.IsActive || flag, _testRun.Active ? _testRun.HeldButtons(_frame) : 0);
			if ((!_testRun.Active && !HiddenRun.Active) || LaunchArgs.Has("TF_PADASK"))
			{
				PadLayoutScreen.AskOnce();
			}
			base.IsMouseVisible = UiScreens.IsOpen;
			if (UiScreens.IsOpen)
			{
				UpdateScreens(gameTime);
			}
			else
			{
				UpdateGame();
			}
			Rumble.Update(false);
			PadsAwake.Update();
			base.Update(gameTime);
		}
	}

	private void UpdateScreens(GameTime gameTime)
	{
		int scripted = 0;
		if (_testRun.Active)
		{
			scripted = _testRun.HeldButtons(_frame);
			_testRun.InjectPresses(_frame);
			_frame++;
		}
		UiScreens.Update(gameTime.ElapsedGameTime.TotalSeconds, base.IsActive || PlayerKeys.Scripted != null, scripted);
		_input.ScreenOpen();
		_clock.Hold();
		_clock.Speed = 1;
	}

	private void UpdateGame()
	{
		if (_display.TitleOutOfDate(PerfCounter.Tick()))
		{
			_display.UpdateTitle(false);
		}
		if (_input.Paused)
		{
			_clock.Hold();
			Thread.Sleep(10);
			return;
		}
		Config instance = Config.Instance;
		_clock.WaitToBegin(instance.FpsLimit);
		if (_testRun.Active)
		{
			_testRun.InjectPresses(_frame);
		}
		int snes = _input.GameButtons(_testRun.HeldButtons(_frame));
		double now = _clock.Now;
		int num = (_input.Turbo ? Math.Max(2, (int)instance.TurboSpeed) : ((instance.GameSpeed < 2) ? 1 : 2));
		if (num > 1)
		{
			AchievementBook.MarkUnclean(_input.Turbo ? "turbo" : "game speed");
		}
		_clock.Behind(!base.IsActive);
		_display.FollowScreen(base.GraphicsDevice, _testRun.Active || _clock.GaveUp);
		_clock.FollowScreen(_display.FollowedRate, now);
		_clock.Advance(now, num, false);
		int num2 = 4 * num;
		int num3 = 0;
		_rewind.Wanted = InputRouter.CanRewind || s_states.Any(((uint At, string What, int Slot) s) => s.What == "back");
		bool flag = _input.Rewinds || s_states.Any(((uint At, string What, int Slot) s) => s.What == "back" && _frame >= s.At && _frame < s.At + s.Slot);
		if (!flag)
		{
			_rewind.End();
		}
		while (_clock.GameFrames >= 1.0 && num3 < num2)
		{
			_clock.GameFrames -= 1.0;
			num3++;
			if (num3 > 1 && _testRun.Active)
			{
				snes = _input.GameButtons(_testRun.HeldButtons(_frame));
			}
			(uint, int)[] array = s_visits;
			for (int i = 0; i < array.Length; i++)
			{
				var (num4, place) = array[i];
				if (num4 == _frame)
				{
					_game.Visit(place);
				}
			}
			(uint, string, int)[] array2 = s_states;
			for (int i = 0; i < array2.Length; i++)
			{
				var (num5, text, num6) = array2[i];
				if (num5 == _frame && text != "back")
				{
					GameLog.Log($"test: {text} {num6}: {StateSlot((!(text == "save")) ? 1 : 0, num6)}");
				}
			}
			if (flag)
			{
				_rewind.Back();
			}
			else
			{
				_rewind.BeforeFrame(ButtonsOf(snes));
				_game.Frame(ButtonsOf(snes));
			}
			_frame++;
			if (!flag)
			{
				AchievementBook.AfterOtherFrame(_game.File, true, _game.Begun);
			}
			_audio.AfterGameFrame(num);
		}
		if (num3 == num2 && _clock.GameFrames > 1.0)
		{
			_clock.GameFrames = 1.0;
		}
		if (num3 != 0)
		{
			_drawn = false;
			_sidePanel.AfterFrames();
		}
		if (!_clock.PictureDue(now, instance.FpsLimit, false))
		{
			SuppressDraw();
		}
	}

	protected override void Draw(GameTime gameTime)
	{
		if (_over)
		{
			return;
		}
		WindowPicture.Begin(base.GraphicsDevice);
		try
		{
			int snesWidth = _display.SnesWidth;
			int snesHeight = _display.SnesHeight;
			_sidePanel.Prepare(base.GraphicsDevice, _spriteBatch);
			int scale;
			Rectangle rectangle = _display.PictureRect(base.GraphicsDevice.Viewport, out scale);
			_shaders.Draw(Picture(), rectangle, _frame, snesWidth, snesHeight, _noHud);
			_sidePanel.Show(base.GraphicsDevice, _spriteBatch);
			_overlays.Draw(rectangle, snesWidth, snesHeight, _testRun.Active ? 1 : _clock.Speed, _input.Paused);
			_overlays.DrawTouchPad();
		}
		catch (Exception ex)
		{
			GameLog.LogOnce("draw_crash", $"Draw CRASH: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
			try
			{
				_spriteBatch.End();
			}
			catch (Exception)
			{
			}
			WindowPicture.Set(base.GraphicsDevice);
		}
		if (_input.PictureWanted)
		{
			_input.PictureWanted = false;
			ScreenPicture.Take(base.GraphicsDevice);
		}
		if (_testRun.SaveShot(base.GraphicsDevice, _frame))
		{
			_exitConfirmed = true;
			Exit();
		}
		base.Draw(gameTime);
	}

	private Texture2D Picture()
	{
		if (_texture == null || _texture.Width != _picture.Width || _texture.Height != _picture.Height)
		{
			_texture?.Dispose();
			_texture = new Texture2D(base.GraphicsDevice, _picture.Width, _picture.Height, false, SurfaceFormat.Color);
			_drawn = false;
		}
		if (!_drawn)
		{
			_game.Modern = !SettingsStore.General.Effects.OriginalPictures;
			_game.Draw(_picture);
			_hd.Choose();
			ClassicHd.Give(_game.Scene, _picture, _frame);
			_hd.Made(_frame, _frame != _drawnFrame);
			_drawnFrame = _frame;
			for (int i = 0; i < 8; i++)
			{
				base.GraphicsDevice.Textures[i] = null;
			}
			_texture.SetData(_picture.Pixels);
			_hd.Prepare(_texture, 1);
			_drawn = true;
		}
		return _texture;
	}

	protected override void EndDraw()
	{
		WindowPicture.End(base.GraphicsDevice, _spriteBatch);
		_clock.WaitToShow(Config.Instance.FpsLimit);
		base.EndDraw();
		_clock.Shown((UiScreens.IsOpen || _input.Paused) ? (-1) : Config.Instance.FpsLimit);
	}

	protected override void OnExiting(object sender, ExitingEventArgs args)
	{
		if (!_exitConfirmed && !_testRun.Active && _game.Playing && UiScreens.TopName != "PauseScreen")
		{
			args.Cancel = true;
			OpenPauseMenu("Quit");
		}
		else
		{
			End();
			base.OnExiting(sender, args);
		}
	}

	private void Leave()
	{
		_exitConfirmed = true;
		if (Ended == null)
		{
			Exit();
		}
		else if (!_over)
		{
			End();
			Ended();
		}
	}

	public void SaveNow()
	{
		_sidePanel?.SaveFog();
		GameSettings.SaveIfChanged();
		AchievementBook.Flush();
	}

	private void End()
	{
		if (!_over)
		{
			_over = true;
			GameSettings.SaveIfChanged();
			AchievementBook.Flush();
			GameLog.Close();
			_audio.Dispose();
			_pixel?.Dispose();
			_texture?.Dispose();
		}
	}
}
