using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Classic;
using Triforge.Diagnostics;
using Triforge.Engine.Achievements;
using Triforge.Host.DevTools;
using Triforge.Host.Rendering;
using Triforge.Presentation;
using Triforge.Presentation.Input;
using Triforge.Presentation.Settings;
using Triforge.Presentation.Ui;
using Triforge.RomData;
using Triforge.ZeldaGame;

namespace Triforge.Host.Classic;

/// <summary>
/// The engine of the two NES games: the same window, pace, sound output, controls, menus, filters, touch buttons and second screen as
/// A Link to the Past's (<see cref="TriforgeEngine"/>), around a game that draws its picture itself (<see cref="IClassicGame"/>).
/// What is written for A Link to the Past's memory (the mods, the HD effects) is not there; its achievements are the game's own.
/// </summary>
public sealed class ClassicEngine : Game
{
    // The settings these games have; the others are A Link to the Past's.
    private static readonly HashSet<string> s_settings = new()
    {
        "TouchButtons", "TouchOpacity", "TouchSize", "TouchLayout", "TouchFollow", "TouchVibration", "TouchFast",
        "Fullscreen", "WindowSize", "Orientation", "SecondScreen", "HudOnPanel", "FillScreen", "RenderLines", "FpsLimit", "VSync",
        "ExtendedAspectRatio", "Filter", "ScreenEffect", "Brightness", "MenuStyle", "MovingMenus", "MenuEffects", "MenuLetters", "MenuTextSize", "ShowFps", "ShowUps",
        "Quality", "GraphicsStyle", "OriginalPictures", "UhdRelief", "DioramaFocus", "FogOfWar", "EnhWater", "EnhWaterSurface", "EnhWaterStyle", "EnhWaterFoam", "EnhWaterMist", "EnhReflections", "EnhSkyReflection",
        "EnhWaterGlints", "EnhCaustics", "EnhLights", "LightStrength", "EnhAmbience", "EnhGlow", "EnhCloudShadows", "EnhShadows",
        "Volume", "AudioFrequency", "Buttons", "GameSpeed", "TurboKey", "TurboSpeed",
        "PadLayout", "SwapButtons", "StickAsDpad", "Deadzone", "ControllerInBackground", "Vibration",
        "Seasons", "Weather", "WeatherSound", "WorldClock", "MapMarks", "HitsTake", "HeartsBack", "StrongSword", "EndlessKeys", "Diorama", "DayAndNight",
    };

    /// <summary>The options menu is that game's: its settings alone, and its mod menu; null: A Link to the Past's again (a phone's launcher reads one after the other).</summary>
    internal static void UseSettings(ZeldaGameId? game)
    {
        bool second = game == ZeldaGameId.Zelda2, nes = game is ZeldaGameId.Zelda1 or ZeldaGameId.Zelda2;
        GameSettings.Only = nes ? new HashSet<string>(s_settings.Concat<string>(second ? ["MagicBack", "Experience", "EndlessMagic", "EndlessLives"] : ["OpenDungeons", "EndlessBombs", "EndlessRupees", "FastTexts", "LitRooms"])) : null;
        Engine.Settings.PicturePresets.NewPictures = Engine.Settings.PicturePresets.HasDiorama = nes;
        Engine.Settings.PicturePresets.NesGame = !nes ? 0 : second ? 2 : 1;
    }

    // What the player has made easier goes to the game; what is achieved so does not count as without it.
    private void GiveHelp()
    {
        var (to, of) = (_game.Help, Engine.Settings.SettingsStore.General.Extras);
        (to.Damage, to.HeartsBack, to.MagicBack, to.Experience) = (of.Damage, of.HeartsBack, of.MagicBack, Math.Clamp(of.Experience, 1, 4));
        (to.EndlessMagic, to.EndlessBombs, to.EndlessRupees, to.EndlessKeys, to.EndlessLives) = (of.EndlessMagic, of.EndlessBombs, of.EndlessRupees, of.EndlessKeys, of.EndlessLives);
        (to.StrongSword, to.FastTexts, to.LitRooms) = (of.StrongSword, of.FastTexts, of.LitRooms);
        _game.WantsMarks = of.MapMarks != 0;
    }

    // --TF_PLACE=frame:place;...  (tests; places in hexadecimal)
    private static readonly (uint At, int Place)[] s_visits = (LaunchArgs.Get("TF_PLACE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Select(v => v.Split(':')).Select(v => (uint.Parse(v[0]), Convert.ToInt32(v[1], 16))).ToArray();

    // --TF_STATE=frame:save:slot;frame:load:slot;frame:back:frames  (tests)
    private static readonly (uint At, string What, int Slot)[] s_states = (LaunchArgs.Get("TF_STATE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Select(v => v.Split(':')).Select(v => (uint.Parse(v[0]), v[1], int.Parse(v[2]))).ToArray();

    private readonly GraphicsDeviceManager _graphics;
    private readonly IClassicGame _game;
    private readonly Display _display;
    private readonly FrameClock _clock = new();
    private readonly AudioOutput _audio;
    private readonly InputRouter _input;
    private readonly TestRun _testRun = new();
    private readonly ClassicSidePanel _sidePanel;
    private readonly ClassicPicture _picture = new();
    private readonly ClassicRewind _rewind;
    private readonly LivingWorld _world = new();
    private readonly WeatherSound _weatherSound;
    private uint _worldFrame;

    private SpriteBatch _spriteBatch;
    private Texture2D _pixel, _texture;
    private HudLayer _noHud;
    private ShaderPipeline _shaders;
    private HdLayers _hd;
    private Diorama _diorama;
    private Texture2D _signs;
    private uint[] _signPoints;
    private uint _drawnFrame;
    private Overlays _overlays;
    private uint _frame;
    private bool _drawn, _exitConfirmed, _over;

    /// <summary>The Android app's way out, as <see cref="TriforgeEngine.Ended"/>.</summary>
    public static Action Ended { get => TriforgeEngine.Ended; set => TriforgeEngine.Ended = value; }

    public ClassicEngine()
    {
        _graphics = new GraphicsDeviceManager(this);
        WindowPicture.Prepare(_graphics);
        Content.RootDirectory = OperatingSystem.IsAndroid() ? "Content" : System.IO.Path.Combine(AppContext.BaseDirectory, "Content");
        IsMouseVisible = false;
        IsFixedTimeStep = false;

        GameLog.Initialize();
        // (the filters ask A Link to the Past's picture chip whether the HUD is drawn apart: one at rest says it is not)
        ZeldaRtl.Env = new ZeldaEnv { ppu = new Snes.Ppu() };
        ZeldaRtl.Env.ppu.Reset();
        ClassicStart.OwnSaves(GameFolders.AssetsFile);
        var cfg = GameStartup.LoadSettings();
        int rate = cfg.AudioFreq is >= 11025 and <= 48000 ? cfg.AudioFreq : 44100;
        _game = ClassicStart.Make(GameFolders.AssetsFile, GameFolders.Saves, rate);
        _display = new Display(_graphics, Window) { Title = _game.Name };
        _weatherSound = new WeatherSound(rate);
        _world.Thunders += _weatherSound.Thunder;
        _audio = new AudioOutput { Source = (to, frames, channels) => { _game.Sound(to, frames, channels); _weatherSound.Mix(to, frames, channels); } };
        _input = new InputRouter(OpenPauseMenu, SaveAndQuit, () => { }, () => { }, (_, _) => { }) { OtherStates = StateSlot };
        _rewind = new ClassicRewind(_game);
        _sidePanel = new ClassicSidePanel(_game);
        UseSettings(_game is Triforge.Zelda2.Zelda2Game ? ZeldaGameId.Zelda2 : ZeldaGameId.Zelda1);
        GiveHelp();
        PauseScreen.OtherGame = AboutFile;
        AchievementArt.OtherGame = _game.Name;
        AchievementBook.DefaultSound = UnlockSound.None;   // (the game's own: Cheer)
        AchievementBook.PlayOther(_game.Feats.Select(f => new Achievement(Achievement.GameSource, f.Id, f.Name, f.Description)
        {
            Hidden = f.Hidden, Goal = f.Goal > 1 ? f.Goal : 0, Measure = f.Goal > 1 ? f.Now : null, Condition = f.Goal > 1 ? null : () => f.Now() >= 1,
        }).ToList());
        AchievementBook.Unlocked += (_, quiet) =>
        {
            if (!quiet)
                _game.Cheer();
        };
        _game.Erased += AchievementBook.FileRemoved;
    }

    // The states: a file for each slot (F1 to F10's, the player's own) in the profile's saves, with the game's own name: a profile's ROM may be another one later.
    private static string StateFile(string game, int slot) => System.IO.Path.Combine(GameFolders.Saves, $"{game}-state{slot}.sav");
    private string StateName => _game is Zelda2.Zelda2Game ? "zelda2" : "zelda1";

    private bool StateSlot(int kind, int slot)
    {
        string file = StateFile(StateName, slot);
        try
        {
            if (kind == ZeldaRtl.kSaveLoad_Save)
            {
                if (_game.TakeState() is not { } state)
                    return false;
                System.IO.Directory.CreateDirectory(GameFolders.Saves);
                using (var to = new System.IO.Compression.DeflateStream(System.IO.File.Create(file + ".new"), System.IO.Compression.CompressionLevel.Fastest))
                    to.Write(state);
                System.IO.File.Move(file + ".new", file, true);
                return true;
            }
            if (!System.IO.File.Exists(file))
                return false;
            var all = new System.IO.MemoryStream();
            using (var from = new System.IO.Compression.DeflateStream(System.IO.File.OpenRead(file), System.IO.Compression.CompressionMode.Decompress))
                from.CopyTo(all);
            if (!_game.GiveState(all.ToArray(), back: false))
                return false;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or System.IO.InvalidDataException)
        {
            GameLog.Log($"state {slot}: {e.Message}");
            return false;
        }
        _rewind.Forget();
        AchievementBook.StateLoaded();
        _drawn = false;
        return true;
    }

    // The game and the time played on the game file, under the pause menu's title.
    private string AboutFile()
    {
        var (frames, fromStart) = AchievementBook.PlayTimeOf(_game.File);
        return frames < 0 ? _game.Name : $"{_game.Name}   ·   {AchievementBook.FormatTime(frames)}{(fromStart ? "" : "+")}";
    }

    protected override void Initialize()
    {
        HiddenRun.BeforeShown(Window);
        GameStartup.FineTimer();
        GameSettings.Changed += ApplyLiveSettings;
        UiScreens.Host = new Modding.ModUiHost();
        QuickNote.Install();
        AchievementToast.Install();
        ApplyShape();
        _display.ApplyMode();
        _display.UpdateTitle(false);
        Window.AllowUserResizing = true;
#if !ANDROID
        Window.TextInput += (_, e) => UiScreens.Typed(e.Character);
#endif
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1, false, SurfaceFormat.Color);
        _pixel.SetData(new[] { Color.White });
        _noHud = new HudLayer(GraphicsDevice);
        _hd = new HdLayers(GraphicsDevice, Content);
        _shaders = new ShaderPipeline(GraphicsDevice, Content, _spriteBatch, _hd);
        _diorama = new Diorama(GraphicsDevice, Content);
        _overlays = new Overlays(GraphicsDevice, _spriteBatch, _pixel);
        _audio.Start(Config.Instance);
        UiTheme.Load(GraphicsDevice, Content);
        _testRun.Start(() => _frame);
        switch (_testRun.TakeOpenAtStart())
        {
            case "pause": OpenPauseMenu(null); break;
            case "quit": OpenPauseMenu("Quit"); break;
            case "options": UiScreens.Open(new OptionsScreen()); break;
        }
    }

    // The picture is the NES's 240 lines, as wide as the player's aspect ratio makes it.
    private void ApplyShape()
    {
        var cfg = Config.Instance;
        cfg.ExtendedAspectRatio = 0;
        cfg.AutoAspect = false;
        Config.Apply(new[] { Engine.Settings.ConfigTranslation.PictureShape(Engine.Settings.SettingsStore.General) });
        double ratio = (cfg.ExtendedAspectRatio * 2 + 256) / (cfg.ExtendY ? 240.0 : 224.0);
        cfg.ExtendY = true;
        bool wide = cfg.AutoAspect || cfg.ExtendedAspectRatio != 0;
        Display.ResolveAutoAspect(cfg);
        if (!cfg.AutoAspect)
            cfg.ExtendedAspectRatio = wide ? Math.Max(0, (int)Math.Round((ratio * ClassicPicture.NesHeight - ClassicPicture.NesWidth) / 2)) : 0;
        _display.SetPictureSize(cfg);
        _picture.Shape(cfg.ExtendedAspectRatio);
        _drawn = false;
    }

    private void ApplyLiveSettings()
    {
        Presentation.Ui.UiStyle.Apply();
        GiveHelp();
        ApplyShape();
        _display.ApplyLiveChanges(GraphicsDevice);
    }

    private void OpenPauseMenu(string ask) => UiScreens.Open(new PauseScreen(() => _game.CanSave, () => _game.CanSave,
        save: _game.Save, reset: () => { _game.Reset(); _rewind.Forget(); _drawn = false; }, quit: Leave, ask));

    // The inputs that save and quit: saved, then the choice of the game file.
    private bool SaveAndQuit(bool lastTime)
    {
        if (!_game.Playing || UiScreens.IsOpen && !UiScreens.OnlyMenus)
            return true;
        UiScreens.CloseAll();
        _game.Save();
        _game.Reset();
        _input.ScreenOpen();
        _clock.Hold();
        return true;
    }

    // The SNES's buttons the player set, for the NES's: B and A strike as in A Link to the Past, Y and X use the item, L and R change it.
    private static ClassicButtons ButtonsOf(int snes)
    {
        var b = ClassicButtons.None;
        void On(int from, ClassicButtons to) { if ((snes & from) != 0) b |= to; }
        On(JoypadButtons.B | JoypadButtons.A, ClassicButtons.A);
        On(JoypadButtons.Y | JoypadButtons.X, ClassicButtons.B);
        On(JoypadButtons.Start, ClassicButtons.Start);
        On(JoypadButtons.Select, ClassicButtons.Select);
        On(JoypadButtons.L, ClassicButtons.ItemBefore);
        On(JoypadButtons.R, ClassicButtons.ItemAfter);
        On(JoypadButtons.Up, ClassicButtons.Up);
        On(JoypadButtons.Down, ClassicButtons.Down);
        On(JoypadButtons.Left, ClassicButtons.Left);
        On(JoypadButtons.Right, ClassicButtons.Right);
        return b;
    }

    protected override void Update(GameTime gameTime)
    {
        if (_over)
            return;
        bool scriptedKeys = _testRun.HoldKeys(_frame);
        PlayerKeys.Update();
        TouchPad.Update(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height, needed: false);
        if (_display.Turned(GraphicsDevice.Viewport))
            ApplyLiveSettings();
        _sidePanel.Update(GraphicsDevice.Viewport, _display.SnesWidth, _display.SnesHeight);
        if (_testRun.OpenDue(_frame, UiScreens.IsOpen, out string ask))
            OpenPauseMenu(ask);
        _input.Update(IsActive || scriptedKeys, _testRun.Active ? _testRun.HeldButtons(_frame) : 0);
        if (!_testRun.Active && !HiddenRun.Active || LaunchArgs.Has("TF_PADASK"))
            PadLayoutScreen.AskOnce();
        IsMouseVisible = UiScreens.IsOpen;

        if (UiScreens.IsOpen)
            UpdateScreens(gameTime);
        else
            UpdateGame();
        Rumble.Update(false);
        PadsAwake.Update();
        base.Update(gameTime);
    }

    private void UpdateScreens(GameTime gameTime)
    {
        int scripted = 0;
        if (_testRun.Active)
        {
            scripted = _testRun.HeldButtons(_frame);
            _testRun.InjectPresses(_frame);
            _frame++;   // (a test's frames count under a screen too)
        }
        UiScreens.Update(gameTime.ElapsedGameTime.TotalSeconds, IsActive || PlayerKeys.Scripted != null, scripted);
        _input.ScreenOpen();
        _clock.Hold();
        _clock.Speed = 1;
    }

    // The frames due by the clock, then whether a picture is due.
    private void UpdateGame()
    {
        if (_display.TitleOutOfDate(PerfCounter.Tick()))
            _display.UpdateTitle(false);
        if (_input.Paused)
        {
            _clock.Hold();
            Thread.Sleep(10);
            return;
        }
        var cfg = Config.Instance;
        _clock.WaitToBegin(cfg.FpsLimit);
        if (_testRun.Active)
            _testRun.InjectPresses(_frame);
        int buttons = _input.GameButtons(_testRun.HeldButtons(_frame));
        double now = _clock.Now;
        int speed = _input.Turbo ? Math.Max(2, (int)cfg.TurboSpeed) : cfg.GameSpeed >= 2 ? 2 : 1;
        if (speed > 1)
            AchievementBook.MarkUnclean(_input.Turbo ? "turbo" : "game speed");
        if (_game.Help.Eases)
            AchievementBook.MarkUnclean("help");
        _clock.Behind(!IsActive);
        _display.FollowScreen(GraphicsDevice, byClock: _testRun.Active || _clock.GaveUp);
        _clock.FollowScreen(_display.FollowedRate, now);
        _clock.Advance(now, speed, false);
        int most = 4 * speed, ran = 0;
        _rewind.Wanted = InputRouter.CanRewind || s_states.Any(s => s.What == "back");
        bool back = _input.Rewinds || s_states.Any(s => s.What == "back" && _frame >= s.At && _frame < s.At + s.Slot);
        if (!back) _rewind.End();
        while (_clock.GameFrames >= 1 && ran < most)
        {
            _clock.GameFrames -= 1;
            ran++;
            if (ran > 1 && _testRun.Active)
                buttons = _input.GameButtons(_testRun.HeldButtons(_frame));
            foreach (var (at, place) in s_visits)
                if (at == _frame) _game.Visit(place);
            foreach (var (at, what, slot) in s_states)
                if (at == _frame && what != "back") GameLog.Log($"test: {what} {slot}: {StateSlot(what == "save" ? ZeldaRtl.kSaveLoad_Save : ZeldaRtl.kSaveLoad_Load, slot)}");
            if (back)
                _rewind.Back();
            else
            {
                _rewind.BeforeFrame(ButtonsOf(buttons));
                _game.Frame(ButtonsOf(buttons));
            }
            _frame++;
            if (!back)
                AchievementBook.AfterOtherFrame(_game.File, counts: true, _game.Begun);
            _audio.AfterGameFrame(speed);
        }
        if (ran == most && _clock.GameFrames > 1)
            _clock.GameFrames = 1;   // too slow to keep up: the rest is dropped
        if (ran != 0)
        {
            _drawn = false;
            LiveOn();
            _sidePanel.AfterFrames();
        }
        if (!_clock.PictureDue(now, cfg.FpsLimit, false))
            SuppressDraw();
    }

    // The hour, the season and the weather go on with the game, where they are to be seen.
    private void LiveOn()
    {
        var wanted = Engine.Settings.SettingsStore.General.Extras;
        bool there = _diorama.Works && Engine.Settings.PicturePresets.ShowsDiorama(Engine.Settings.SettingsStore.General) && _game.Playing;
        if (there) _world.Run(Math.Min(_frame - _worldFrame, 12) / 60f, wanted);
        _worldFrame = _frame;
        bool inside = !_game.Scene.Outdoors;
        bool heard = there && wanted.WeatherSound && _game.Stage is { Shown: true };
        // (in a house one hears it through the walls; under the earth there is none of it)
        float much = !heard ? 0 : !inside ? 1 : _game.Stage is { FromSide: true, Far: null } or { FromSide: false } ? 0 : 0.5f;
        _weatherSound.Ask(_world.Rain * much, _world.Wind * much, inside);
    }

    // The clock of the living world, in the picture's lower corner.
    private void DrawClock(Rectangle picture, int w, int h)
    {
        var wanted = Engine.Settings.SettingsStore.General.Extras;
        if (!wanted.Clock || UiScreens.IsOpen || !_game.Playing || _game.Stage is not { Shown: true }) return;
        UiScreens.Paint(_spriteBatch, GraphicsDevice, picture, w, h, p =>
        {
            string said = _world.Said(wanted);
            float tall = p.LineHeight(UiTextSize.Small), wide = p.Measure(said, UiTextSize.Small).X, pad = 7 * p.S;
            var box = new Rectangle((int)(picture.X + 14 * p.S), (int)(picture.Bottom - tall - 2 * pad - 12 * p.S), (int)(wide + 3 * pad), (int)(tall + 1.4f * pad));
            p.Fill(box, Color.Black * 0.45f);
            p.Text(said, box.X + 1.5f * pad, box.Y + 0.7f * pad, UiTheme.Text, UiTextSize.Small);
        });
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_over)
            return;
        WindowPicture.Begin(GraphicsDevice);
        try
        {
            int w = _display.SnesWidth, h = _display.SnesHeight;
            _sidePanel.Prepare(GraphicsDevice, _spriteBatch);
            var picture = _display.PictureRect(GraphicsDevice.Viewport, out _);
            var shown = Picture();
            if (!DrawDiorama(picture, w, h))
                _shaders.Draw(shown, picture, _frame, w, h, _noHud);
            _sidePanel.Show(GraphicsDevice, _spriteBatch);
            DrawClock(picture, w, h);
            _overlays.Draw(picture, w, h, _testRun.Active ? 1 : _clock.Speed, _input.Paused);
            _overlays.DrawTouchPad();
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("draw_crash", $"Draw CRASH: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            try { _spriteBatch.End(); }   // the next pictures start clean
            catch (Exception) { }
            WindowPicture.Set(GraphicsDevice);
        }
        if (_input.PictureWanted)
        {
            _input.PictureWanted = false;
            ScreenPicture.Take(GraphicsDevice);
        }
        if (_testRun.SaveShot(GraphicsDevice, _frame))
        {
            _exitConfirmed = true;
            Exit();
        }
        base.Draw(gameTime);
    }

    // The place as a small model, in the Diorama style; the counters, the texts and the menu over it.
    private bool DrawDiorama(Rectangle dest, int w, int h)
    {
        if (!_picture.KeepCards || _game.Stage is not { Shown: true } stage)
            return false;
        if (!_diorama.Draw(stage, _game.Scene, _picture.Cards, dest, _frame, Engine.Settings.SettingsStore.General.Display.RenderLines, !_game.CountersAway && !stage.Bare, _world))
            return false;
        if (_signs == null || _signs.Width != _picture.Width || _signs.Height != _picture.Height)
        {
            _signs?.Dispose();
            _signs = new Texture2D(GraphicsDevice, _picture.Width, _picture.Height, false, SurfaceFormat.Color);
            _signPoints = new uint[_picture.Width * _picture.Height];
        }
        _picture.OverWorld(_signPoints, stage.Curtain);
        _signs.SetData(_signPoints);
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp);
        if (!_game.CountersAway && !stage.Bare && stage.Curtain == 0)   // (the counters' place, a little dark)
            for (int i = 0, n = 24, tall = dest.Height * (stage.RoomTop + 8) / _picture.Height; i < n; i++)
                _spriteBatch.Draw(_pixel, new Rectangle(dest.X, dest.Y + tall * i / n, dest.Width, tall * (i + 1) / n - tall * i / n), new Color(0, 0, 0, (int)(118 * Math.Min(1, (n - i) / (n * 0.45f)))));
        if (stage.Curtain > 0) _spriteBatch.Draw(_signs, dest, Color.White);
        else
        {
            // the counters as they are; a text in the place stands where it is said
            int side = _picture.Side;
            Rectangle At(int y0, int y1) => new(0, y0, _picture.Width, y1 - y0);
            int top = _game.Scene.FromAbove ? stage.RoomTop - 1 : stage.RoomTop + 2;   // (the shade under the counters is theirs)
            _spriteBatch.Draw(_signs, new Rectangle(dest.X, dest.Y, dest.Width, dest.Height * top / _picture.Height), At(0, top), Color.White);
            for (int y = top; y < _picture.Height; y++)
            {
                if (!HasSign(y)) continue;
                int end = y + 1;
                while (end < _picture.Height && (HasSign(end) || end + 1 < _picture.Height && HasSign(end + 1))) end++;
                var (from, till) = (_diorama.OnPicture(0, end - stage.RoomTop), _diorama.OnPicture(stage.RoomWidth, end - stage.RoomTop));
                float scale = (till.X - from.X) * dest.Width / stage.RoomWidth;
                _spriteBatch.Draw(_signs, new Vector2(dest.X + from.X * dest.Width - side * scale, dest.Y + from.Y * dest.Height - (9 + end - y) * scale), At(y, end), Color.White, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
                y = end;
            }
        }
        _spriteBatch.End();
        return true;

        bool HasSign(int y) => _signPoints.AsSpan(y * _picture.Width, _picture.Width).ContainsAnyExcept(0u);
    }

    private Texture2D Picture()
    {
        if (_texture == null || _texture.Width != _picture.Width || _texture.Height != _picture.Height)
        {
            _texture?.Dispose();
            _texture = new Texture2D(GraphicsDevice, _picture.Width, _picture.Height, false, SurfaceFormat.Color);
            _drawn = false;
        }
        if (!_drawn)
        {
            _game.Modern = !Engine.Settings.SettingsStore.General.Effects.OriginalPictures;
            _picture.KeepCards = _game.Stage != null && _diorama.Works && Engine.Settings.PicturePresets.ShowsDiorama(Engine.Settings.SettingsStore.General);
            _game.OpenDungeons = _picture.KeepCards && Engine.Settings.SettingsStore.General.Extras.OpenDungeons;
            _game.Draw(_picture);
            if (_picture.KeepCards && _game.Stage is { Shown: true })   // (the Diorama draws it: no layer of the flat picture is needed)
            {
                _drawnFrame = _frame;
                _drawn = true;
                return _texture;
            }
            _hd.Choose();
            ClassicHd.Give(_game.Scene, _picture, _frame);
            _hd.Made(_frame, _frame != _drawnFrame);
            _drawnFrame = _frame;
            for (int i = 0; i < 8; i++)
                GraphicsDevice.Textures[i] = null;   // (a texture in use cannot be written)
            _texture.SetData(_picture.Pixels);
            _hd.Prepare(_texture, 1);
            _drawn = true;
        }
        return _texture;
    }

    protected override void EndDraw()
    {
        WindowPicture.End(GraphicsDevice, _spriteBatch);
        _clock.WaitToShow(Config.Instance.FpsLimit);
        base.EndDraw();
        _clock.Shown(UiScreens.IsOpen || _input.Paused ? -1 : Config.Instance.FpsLimit);
    }

    // ---------------------------------------------------------------- leaving

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        if (!_exitConfirmed && !_testRun.Active && _game.Playing && UiScreens.TopName != nameof(PauseScreen))
        {
            args.Cancel = true;
            OpenPauseMenu("Quit");
            return;
        }
        End();
        base.OnExiting(sender, args);
    }

    private void Leave()
    {
        _exitConfirmed = true;
        if (Ended == null)
        {
            Exit();
            return;
        }
        if (_over)
            return;
        End();
        Ended();
    }

    /// <summary>The player left for another app, which may be stopped there without a word: what changed is written.</summary>
    public void SaveNow()
    {
        _sidePanel.Save();
        GameSettings.SaveIfChanged();
        AchievementBook.Flush();
    }

    private void End()
    {
        if (_over)
            return;
        _over = true;
        SaveNow();
        GameLog.Close();
        _audio.Dispose();
        _pixel?.Dispose();
        _texture?.Dispose();
        _signs?.Dispose();
        _diorama?.Dispose();
    }
}
