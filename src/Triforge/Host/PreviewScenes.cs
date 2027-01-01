using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Host.Rendering;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The scenes of the options' previews (<see cref="EffectPreviews"/>): made once per profile from its own game data,
/// each by a run of the game of its own (hidden, silent, no mod, a profile of its own in saves\previews\maker: the
/// player's saves never touched) that takes Link there the way the GD Editor's Test here does (--TF_TESTHERE), lets
/// the place settle, keeps the moment (<see cref="ScenePicture"/>) in saves\previews\&lt;kind&gt;.tfscene and quits.
/// Made again for another game data or another build of the game, the one the player looks at first. While the options
/// show a setting's help, its scene is drawn here before the screens, with the settings as they are (its own renderer
/// and HD passes, the game's moment put back right after): a setting changed shows at once, the water moves. The game's
/// HUD is only in those of its own settings.
/// </summary>
internal sealed class PreviewScenes
{
    /// <summary>A scene: the place (TF_TESTHERE's way of saying it, in tiles of 16 pixels; null: no place, the opening), what Link carries
    /// (TF_TESTKIT) and what happens there (<see cref="SceneMaker"/>: TF_PREVIEWSHOW).</summary>
    private sealed record Scene(EffectPreviews.Kind Kind, string Place, string Kit = null, string Show = null);

    private static readonly Scene[] kScenes =
    {
        new(EffectPreviews.Water, "a:35:31:10:1"),                       // Lake Hylia's north shore, Link in the shallow water: his reflection
        new(EffectPreviews.Lights, "r:0C9:16:25:1"),                     // the Eastern Palace's hall, its torches
        new(EffectPreviews.Outdoors, "a:18:20:20:1"),                    // Kakariko Village by day, its houses and trees
        new(EffectPreviews.Woods, "a:00:6:52:1", "mastersword=1"),       // the Lost Woods without the game's own fog
        new(EffectPreviews.Sand, "r:075:8:8:1", null, "sand"),           // the Desert Palace, enemies out of the sand
        new(EffectPreviews.Dark, "r:032:16:18:1", "items=Lamp:1"),       // the castle's sewers, in the dark
        new(EffectPreviews.House, "r:104:23:26:1"),                       // Link's house by day
        new(EffectPreviews.Ice, "r:00E:23:24:1"),                        // the Ice Palace, between its two statues
        new(EffectPreviews.DarkWorld, "a:6A:16:14:2", "pearl=1"),        // the Haunted Grove, Agahnim beaten
        new(EffectPreviews.Hud, "a:18:20:20:1", "hearts=12;magic=88;rupees=347;bombs=18;arrows=26;items=Bow:2"),
        new(EffectPreviews.Crowd, "a:1B:32:44:1", null, "crowd"),        // the castle's courtyard, a row of soldiers
        new(EffectPreviews.Map, "a:2C:20:20:1", null, "map"),            // the world map, opened outside Link's house
        new(EffectPreviews.Story, null, null, "story"),                  // the opening's story, over Hyrule's map
    };

    // the same in Parallel Worlds, whose places are its own
    private static readonly Scene[] kParallelWorlds =
    {
        new(EffectPreviews.Water, "a:23:13:45:1"),                       // Kakariko Village's pond, Link in the shallow water: his reflection
        new(EffectPreviews.Lights, "r:019:16:24:1"),                     // a hall lit by torches
        new(EffectPreviews.Outdoors, "a:3C:8:13:1", null, "alone"),      // Link's house by day, its trees
        new(EffectPreviews.Woods, "a:35:32:32:1"),                       // the Misty Forest
        new(EffectPreviews.Sand, "a:11:14:14:1", null, "sand"),          // the Cannon Oasis, enemies out of the sand
        new(EffectPreviews.DarkWorld, "a:63:21:18:2", "pearl=1", "alone"),   // Kakariko Village in the other world
        new(EffectPreviews.Hud, "a:3C:8:13:1", "hearts=12;magic=88;rupees=347;bombs=18;arrows=26;items=Bow:2", "alone"),
        new(EffectPreviews.Crowd, "a:0B:14:51:1", null, "crowd"),        // before Hyrule Castle, a row of soldiers
        new(EffectPreviews.Map, "a:3C:8:13:1", null, "map"),
        new(EffectPreviews.Story, null, null, "story"),
    };

    private static Scene[] Scenes => ParallelWorlds.On ? kParallelWorlds : kScenes;

    private const int kMakeSeconds = 90;   // a run that takes longer is stopped
    private const int kWidest = 2048;      // a scene looked at closely is drawn no wider than that
    private const int kParchment = 3;      // Config.WorldMap's (kWorldMapNames)

    private readonly Dictionary<EffectPreviews.Kind, ScenePicture> _loaded = new();
    private readonly HashSet<EffectPreviews.Kind> _making = new();
    private readonly HashSet<EffectPreviews.Kind> _broken = new();   // could not be drawn: not tried again this session
    private Task _maker;
    private bool _tried;

    private HdLayers _hd;
    private FrameRenderer _renderer;
    private ShaderPipeline _shaders;
    private RenderTarget2D _target;
    private EffectPreviews.Kind _drawn;
    private volatile EffectPreviews.Kind _wanted;   // the one the player looks at: made first
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>While a scene is drawn: whether the game's HUD is in it (null: no scene is being drawn).</summary>
    public static bool? WithHud { get; private set; }

    public PreviewScenes()
    {
        EffectPreviews.StateOf = StateOf;
        EffectPreviews.PictureOf = k => k == _drawn ? _target : null;
    }

    private EffectPreviews.SceneState StateOf(EffectPreviews.Kind k)
    {
        if (_broken.Contains(k)) return EffectPreviews.SceneState.None;
        if (Load(k) != null) return EffectPreviews.SceneState.Ready;
        lock (_making) return _making.Contains(k) ? EffectPreviews.SceneState.Making : EffectPreviews.SceneState.None;
    }

    // ---- the files

    // What the scenes were made from: the game data (its size and time) and the build, written before the moment.
    private static string Source()
    {
        var f = new FileInfo(GameFolders.AssetsFile);
        return $"{(f.Exists ? f.Length : 0)}:{(f.Exists ? f.LastWriteTimeUtc.Ticks : 0)}";
    }

    private ScenePicture Load(EffectPreviews.Kind k)
    {
        if (_loaded.TryGetValue(k, out var s))
            return s;
        lock (_making)
            if (_making.Contains(k))
                return null;   // (its file is being written: one of another version of the game, open here, could not be replaced)
        string file = EffectPreviews.SceneFile(k);
        if (!File.Exists(file))
            return null;
        try
        {
            using var r = new BinaryReader(File.OpenRead(file));
            if (r.ReadString() != Source())
                return null;
            s = ScenePicture.FromBytes(r.ReadBytes((int)(r.BaseStream.Length - r.BaseStream.Position)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EndOfStreamException)
        {
            s = null;
        }
        if (s != null)
            _loaded[k] = s;
        return s;
    }

    // ---- making them

    /// <summary>Runs of the game are making scenes now (they take the processor).</summary>
    public bool Making => _maker is { IsCompleted: false };

    /// <summary>The scenes not there made in the background, one run after the other (once a session).</summary>
    public void MakeMissing()
    {
        if (_tried || SceneMaker.Active)
            return;
        _tried = true;
        var todo = new List<Scene>();
        foreach (var sc in Scenes)
            if (Load(sc.Kind) == null)
                todo.Add(sc);
        if (todo.Count == 0)
            return;
        lock (_making) foreach (var sc in todo) _making.Add(sc.Kind);
        string assets = GameFolders.AssetsFile, folder = EffectPreviews.Folder, source = Source(), settings = Engine.Settings.SettingsStore.SettingsPath;
        _maker = Task.Run(() =>
        {
            string maker = Path.Combine(folder, "maker");
            try
            {
                while (todo.Count != 0)
                {
                    var sc = todo.Find(s => s.Kind == _wanted) ?? todo[0];
                    todo.Remove(sc);
                    try { MakeOne(sc, maker, assets, settings, source); }
                    catch (Exception ex) { GameLog.Log($"preview scene {sc.Kind.Name} not made: {ex.Message}"); }
                    lock (_making) _making.Remove(sc.Kind);
                }
            }
            finally
            {
                try { if (Directory.Exists(maker)) Directory.Delete(maker, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        });
    }

    private static void MakeOne(Scene sc, string maker, string assets, string settings, string source)
    {
        // a profile of its own: a fresh game file each time, the player's settings with the picture's shape fixed
        if (Directory.Exists(maker)) Directory.Delete(maker, true);
        Directory.CreateDirectory(maker);
        JsonObject json;
        try { json = JsonNode.Parse(File.ReadAllText(settings)) as JsonObject ?? new JsonObject(); }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException) { json = new JsonObject(); }
        JsonObject Part(string name) => json[name] as JsonObject ?? (JsonObject)(json[name] = new JsonObject());
        var d = Part("display");
        d["resolution"] = "960x540"; d.Remove("windowScale"); d["renderLines"] = 0; d["fullscreen"] = false; d["aspectRatio"] = "16:9"; d["tallerScreen"] = false;
        d["fpsLimit"] = 60; d["vSync"] = false; d["motionSmoothing"] = false;
        Part("audio")["enabled"] = false;
        var sy = Part("system");
        sy["autosave"] = false; sy["skipIntro"] = sc.Place != null; sy["debugMode"] = false;
        File.WriteAllText(Path.Combine(maker, "settings.json"), json.ToJsonString());

        string file = EffectPreviews.SceneFile(sc.Kind), tmp = Path.Combine(maker, sc.Kind.Name + ".scene");
        var psi = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = GameFolders.Game };
        foreach (var a in new[] { "--profile", maker, "--assets", assets, "--TF_PREVIEWSCENE=" + tmp, "--TF_NOAUDIO=1", "--TF_NOTOASTS=1" })
            psi.ArgumentList.Add(a);
        if (sc.Place != null) psi.ArgumentList.Add("--TF_TESTHERE=" + sc.Place);
        if (sc.Show != null) psi.ArgumentList.Add("--TF_PREVIEWSHOW=" + sc.Show);
        if (sc.Kit != null) psi.ArgumentList.Add("--TF_TESTKIT=" + sc.Kit);
        using var p = Process.Start(psi);
        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception) { }
        if (!p.WaitForExit(kMakeSeconds * 1000))
        {
            try { p.Kill(true); } catch (Exception) { }
            throw new TimeoutException("the run took too long");
        }
        if (!File.Exists(tmp))
            throw new IOException($"the run ended without its scene (exit {p.ExitCode})");
        using (var w = new BinaryWriter(File.Create(file + ".tmp")))
        {
            w.Write(source);
            w.Write(File.ReadAllBytes(tmp));
        }
        File.Move(file + ".tmp", file, overwrite: true);
        GameLog.Log($"preview scene made: {sc.Kind.Name}");
    }

    // ---- drawing the one asked

    /// <summary>
    /// Before the screens are drawn: the scene the options ask for, drawn into its picture with the settings as they
    /// are now. True when one was drawn (the game's own picture must be drawn again: the HD state it shares was the scene's).
    /// </summary>
    public bool Draw(GraphicsDevice gd, ContentManager content, SpriteBatch sb, int renderFlags)
    {
        var view = EffectPreviews.Asked(out var size);
        if (view == null)
            return false;
        var kind = view.Scene;
        _wanted = kind;
        MakeMissing();
        var scene = _broken.Contains(kind) ? null : Load(kind);
        if (scene == null || size.X < 16 || size.Y < 16)
            return false;
        // looked at closely: drawn larger, for the part shown to be as fine as the box
        float closer = Math.Clamp(view.Closer, 1f, Math.Max(1f, kWidest / (float)size.X));
        size = new Point((int)(size.X * closer), (int)(size.Y * closer));
        // the picture as wide as the scene's shape asks (the box takes a part of it)
        float aspect = scene.Width / (float)scene.Height * (8f / 7f);   // (the Super Nintendo's pixels a little wider than tall)
        int w = Math.Max(size.X, (int)(size.Y * aspect)), h = Math.Max(size.Y, (int)(size.X / aspect));
        if (_target == null || _target.Width != w || _target.Height != h)
        {
            _target?.Dispose();
            _target = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        }
        if (_hd == null)
        {
            _hd = new HdLayers(gd, content) { IsPreview = true };
            _renderer = new FrameRenderer(gd, _hd);
            _renderer.Create(scene.Width, scene.Height, renderFlags);
            _shaders = new ShaderPipeline(gd, content, sb, _hd);
        }
        int flags = renderFlags | Snes.Ppu.kPpuRenderFlags_NewRenderer;
        flags = scene.Height > 224 ? flags | Snes.Ppu.kPpuRenderFlags_Height240 : flags & ~Snes.Ppu.kPpuRenderFlags_Height240;
        uint frame = DevTools.OptionsTour.Moment ?? (uint)(_clock.ElapsedMilliseconds * 60 / 1000);   // the HD passes move with the time
        var targets = gd.GetRenderTargets();
        ulong before = ZeldaRtl.StateHash();
        // (the world map's camera and zoom, moved by any picture drawn, and the HUD last shown: the game's own go on as they were)
        var mapState = StaticState.Take(typeof(WorldMapArt), typeof(WorldMapZoom), typeof(WorldMapCamera), typeof(HudView));
        ZeldaRtl.Env.ppu.Shrink();   // (a mod's camera farther away: not here)
        // the map's names: on the map they show on, when it is not the player's
        int map = Config.Instance.WorldMap;
        if (view.Names && (map < 2 || Engine.Settings.SettingsStore.General.Effects.MapNames != Engine.Settings.MapNamesMode.Always))
            Config.Instance.WorldMap = kParchment;
        WithHud = view.Hud && !(view.Rests && Engine.Settings.SettingsStore.General.Display.HudShown != Engine.Settings.HudShown.Always);
        try
        {
            scene.Draw(() =>
            {
                if (view.Buttons)
                    Api.ButtonItems.Example(ZeldaRtl.Env.ppu);
                else
                    ZeldaRtl.Env.ppu.hudObjs.Clear();
                _renderer.Invalidate();
                _renderer.Render(scene.Width, scene.Height, WorldMapArt.RenderFlags(flags), frame, 1);
                _shaders.Output = _target;
                _shaders.Draw(_renderer.Picture, new Rectangle(0, 0, w, h), frame, scene.Width, scene.Height, _renderer.Hud);
            });
            _drawn = kind;
            if (ZeldaRtl.StateHash() != before)   // (never: the game's memory is put back whole)
                GameLog.LogOnce("preview_scene_state", "preview scene: the game's memory differs after its drawing");
        }
        catch (Exception ex)
        {
            // (not shown again this session: the picture the game took while playing instead)
            GameLog.LogOnce("preview_scene_draw", $"preview scene not drawn: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            _broken.Add(kind);
            _drawn = null;
        }
        finally
        {
            WithHud = null;
            Config.Instance.WorldMap = map;
            mapState.PutBack();
            gd.SetRenderTargets(targets.Length == 0 ? null : targets);
        }
        return true;
    }
}

/// <summary>
/// --TF_PREVIEWSCENE=&lt;file&gt;: this run makes one of the previews' scenes (<see cref="PreviewScenes"/> starts it,
/// with --TF_TESTHERE for the place). Its window never shown, its frames run at once; once Link is there and the place
/// has settled, the moment is written to the file and the game quits. --TF_PREVIEWSHOW: "map", the world map opened
/// there and zoomed in; "crowd", a row of soldiers across the picture, more than the console draws; "sand", four enemies
/// of the sand out of it, around Link; "alone", Link with nobody of the place's (a place with enemies); "story", no place:
/// the title left alone, then its story, over the map. A test that fails, or never gets there, quits without a file.
/// </summary>
internal sealed class SceneMaker
{
    private const int kSettle = 150, kMapOpen = 90, kMapSettle = 300, kCrowdSettle = 8, kLatest = 40000;
    private const int kButtonX = 512;
    private const int kStory = 0x14, kStoryMap = 1, kStoryZoom = 150;   // (the zoom goes from 255 to 0)

    private readonly string _file;
    private readonly string _show = LaunchArgs.Get("TF_PREVIEWSHOW");
    private long _readyAt = -1, _xAt = -1, _showAt = -1;

    private SceneMaker(string file) => _file = Path.GetFullPath(file);

    /// <summary>This run makes a scene.</summary>
    public static bool Active => LaunchArgs.Get("TF_PREVIEWSCENE") is { Length: > 0 };

    /// <summary>The maker of this run, or null.</summary>
    public static SceneMaker Requested() => LaunchArgs.Get("TF_PREVIEWSCENE") is { Length: > 0 } f ? new SceneMaker(f) : null;

    /// <summary>The scene is written (or cannot be): the game may quit.</summary>
    public bool Done { get; private set; }

    /// <summary>The buttons it holds at that frame (X, to open the world map).</summary>
    public int Buttons(uint frame) => _xAt >= 0 && frame >= _xAt && frame < _xAt + 4 ? kButtonX : 0;

    /// <summary>How many frames may run at once: one at a time over the story's map, which goes by.</summary>
    public int Frames => OverMap ? 1 : 120;

    private bool OverMap => _show == "story" && Ram.main_module_index == kStory && Ram.attract_sequence == kStoryMap;

    /// <summary>After each frame of the game: the moment written once it is time.</summary>
    public void AfterFrame(uint frame, int width, int height)
    {
        if (Done)
            return;
        if (Modding.EditorTest.HasFailed || frame > kLatest)
        {
            GameLog.Log($"preview scene: not made ({(Modding.EditorTest.HasFailed ? "the place could not be reached" : "too long")})");
            Done = true;
            return;
        }
        if (!Reached(frame))
            return;
        File.WriteAllBytes(_file + ".tmp", ScenePicture.Capture(width, height).ToBytes());
        File.Move(_file + ".tmp", _file, overwrite: true);
        GameLog.Log($"preview scene written at frame {frame} ({width}x{height})");
        Done = true;
    }

    // The moment to keep is there.
    private bool Reached(uint frame)
    {
        if (_show == "story")
            return OverMap && Ram.INIDISP_copy == 15 && Ram.timer_for_mode7_zoom <= kStoryZoom;
        if (_show != null && _showAt < 0)
            Modding.EditorTest.LinkAlone();   // (from his arrival on: nobody to hurt him)
        if (!Modding.EditorTest.IsReady)
            return false;
        if (_readyAt < 0)
            _readyAt = frame;
        if (_show == "map")
        {
            if (_xAt < 0 && frame >= _readyAt + kMapOpen)
                _xAt = frame;
            return _xAt >= 0 && frame >= _xAt + kMapSettle;
        }
        if (_show is not ("crowd" or "sand"))
            return frame >= _readyAt + kSettle;
        if (_showAt < 0 && frame >= _readyAt + kSettle)
        {
            if (_show == "crowd") Modding.EditorTest.Crowd();
            else Modding.EditorTest.EnemiesOfTheSand();
            _showAt = frame;
        }
        if (_show == "sand")
            Modding.EditorTest.OutOfTheSand();
        return _showAt >= 0 && frame >= _showAt + kCrowdSettle;
    }
}
