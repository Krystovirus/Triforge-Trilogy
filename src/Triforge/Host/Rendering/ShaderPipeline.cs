using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;
using Triforge.Presentation;
using Triforge.Presentation.Hd;
using Triforge.Diagnostics;

namespace Triforge.Host.Rendering;

/// <summary>
/// The game's picture to the screen through the chosen filter, the HD passes and the screen effect (Shaders,
/// Content/Shaders/Screen.fx; the HQx filters in their own Shaders/Hqx.fx). Every pass but the last draws into a
/// picture-sized render target; the last one draws on the screen. Without any pass the pixels are drawn as they are.
/// </summary>
public sealed partial class ShaderPipeline
{
    private readonly GraphicsDevice _gd;
    private readonly ContentManager _content;
    private readonly SpriteBatch _spriteBatch;
    private readonly HdLayers _hd;

    private Effect _screenEffect;
    private bool _screenEffectFailed;

    /// <summary>Where the last pass draws: the window (null), or a picture of its own (TitleClip's).</summary>
    public RenderTarget2D Output { get; set; }
    private RenderTarget2D _passTarget0, _passTarget1;
    private RenderTarget2D _nightLights;   // the night's lights, small (Screen.fx, NightLights), for the Grade pass
    private RenderTarget2D _underTarget;   // what the mods draw under the HUD, for the Under pass
    private readonly RenderTarget2D[] _chainTargets = new RenderTarget2D[8];
    private bool _noHighPrecision;   // the graphics card or its driver has no such targets: the picture without those filters
    private RenderTarget2D _stillTarget;   // the world's last picture before the X map (WorldMapZoom)
    private RenderTarget2D _worldMapTarget, _spritesSnes, _spritesMaskSnes, _spritesShown, _spritesMaskShown;
    private Effect _worldMapEffect;
    private bool _worldMapFailed;
    private Effect _hqxEffect;
    private readonly Texture2D[] _hqxTables = new Texture2D[5];
    private Texture2D _mapProps;
    private bool _mapPropsFailed;
    private bool _hqxFailed;

    // A pass drawn without SpriteBatch (the HD passes: several textures, bound only through the effect).
    private readonly VertexPositionColorTexture[] _quad = new VertexPositionColorTexture[4];
    private static readonly short[] kQuadIndices = { 0, 1, 2, 2, 1, 3 };

    // The picture being drawn: its frame and the game's picture size.
    private uint _frame;
    private int _snesWidth, _snesHeight;
    private int _ownWidth, _ownHeight;   // the player's own (the game's is larger while a mod has the camera farther away)
    private RenderTarget2D _farTarget0, _farTarget1;   // the passes' then, before what shows of it is taken

    // The game's picture's size, for the player's own.
    private static (int, int) Drawn(int width, int height) => ZeldaRtl.Env.ppu is { Grown: true } ppu && !WorldMapArt.Drawn
        ? (256 + 2 * ppu.extraLeftRight, 224 + ppu.extraBottomMax) : (width, height);

    // The size the whole of it is drawn at for a part of it to show at that one, no less sharp than usual (no more than most cards take).
    private Point WholeSize(Point shown, int width, int height)
    {
        var (w, h) = Drawn(width, height);
        if (w == width && h == height)
            return shown;
        double most = Math.Max(1, 4096.0 / shown.X), much = Math.Min(Math.Max(w / (double)width, h / (double)height), most);
        return new Point((int)Math.Round(shown.X * much), (int)Math.Round(shown.Y * much));
    }

    public ShaderPipeline(GraphicsDevice gd, ContentManager content, SpriteBatch spriteBatch, HdLayers hd)
    {
        _gd = gd;
        _content = content;
        _spriteBatch = spriteBatch;
        _hd = hd;
    }

    /// <summary>While the game loads: the effects this player's settings use read and drawn once, else the first picture
    /// with each of them (coming out of a house, opening the map) waited for the driver to make it.</summary>
    public void Warm()
    {
        if (!GameHost.PortAdditions)
            return;
        try
        {
            _hd.Warm();
            _screenEffect ??= _content.Load<Effect>("Shaders/Screen");
            var cfg = Config.Instance;
            var used = Shaders.Passes(cfg.Filter, cfg.ScreenEffect);
            used.AddRange(new[] { "Water", "Lights", "Atmosphere", "NightLights", "NightFewLights", "Grade", "UhdRelief", "DioramaFocus", "Brightness" });
            if (Presentation.Ui.UiScreens.HasUnder)
                used.Add("Under");
            if (Engine.Settings.SettingsStore.General.Effects.Glow != Engine.Settings.SoftGlow.Off)
                used.AddRange(new[] { "GlowBright", "GlowBlur", "Glow" });
            if (Engine.Settings.SettingsStore.General.Effects.Ice)
                used.Add("Ice");
            EffectWarmup.Draw(_gd, _screenEffect, used);
            if (cfg.WorldMap >= 2)
            {
                _worldMapEffect ??= _content.Load<Effect>("Shaders/WorldMap");
                EffectWarmup.Draw(_gd, _worldMapEffect);
                WorldMapArt.Reserve(_gd);
            }
        }
        catch (Exception ex) { GameLog.LogOnce("warm_err", $"the effects' warm-up stopped: {ex.Message}"); }   // (each is read at its first use then)
    }

    private long _began;

    // A step of the picture is asked for: its time to the graphics card's table, and to the processor's.
    private void Done(string step)
    {
        GpuTimes.Mark(step);
        Profiler.End(step, _began);
        _began = Profiler.Begin();
    }

    private const int kMostPixels = 4096;
    private RenderTarget2D _fewerTarget;   // the picture drawn with fewer lines than it shows with
    private HudLayer _hudAfter;            // its HUD, drawn over it once enlarged

    // The size the picture is drawn at to show at that one, where the player says so (Render resolution): with fewer lines, a whole
    // multiple of the game's; with more, larger and brought down (smoother). As it is with no filter and no effect: its pixels cost nothing.
    private Point DrawnSize(Point shown, int snesWidth, int snesHeight)
    {
        int lines = Engine.Settings.SettingsStore.General.Display.RenderLines;
        if (lines <= 0 || Math.Abs(shown.Y - lines) < 8 || _screenEffectFailed || !GameHost.PortAdditions)
            return shown;
        var cfg = Config.Instance;
        if (Shaders.Passes(cfg.Filter, cfg.ScreenEffect).Count == 0 && !_hd.Mods.Any && WorldMapArt.Texture == null && !_hd.UnderOn
            && !(_hd.WaterOn && _hd.HasWater) && !(_hd.IceOn && _hd.HasIce) && !((_hd.LightsOn || _hd.AtmosphereOn || _hd.GradeOn || _hd.GlowOn || _hd.UhdReliefOn || _hd.DioramaOn) && _hd.HasLightMap))
            return shown;
        if (lines < shown.Y)
        {
            int scale = Math.Max(1, lines / snesHeight);
            return new Point(snesWidth * scale, snesHeight * scale);
        }
        double larger = Math.Min((double)lines / shown.Y, (double)kMostPixels / Math.Max(shown.X, shown.Y));   // (every card takes a picture that big)
        return larger <= 1 ? shown : new Point((int)Math.Round(shown.X * larger), (int)Math.Round(shown.Y * larger));
    }

    /// <summary>Draws <paramref name="picture"/> (the game's, at the PPU's scale) at <paramref name="dest"/> on the screen, its HUD
    /// over it when it is at another size than the game's (<paramref name="layer"/>).</summary>
    public void Draw(Texture2D picture, Rectangle dest, uint frame, int snesWidth, int snesHeight, HudLayer layer)
    {
        _began = Profiler.Begin();
        if (_hd.OtherWorld && DrawOtherWorld(dest, frame, snesWidth, snesHeight, layer))
            return;
        var size = DrawnSize(dest.Size, snesWidth, snesHeight);
        if (size == dest.Size)
        {
            DrawAt(picture, dest, frame, snesWidth, snesHeight, layer, false);
            return;
        }
        RenderTarget2D target;
        try { target = PassTarget(ref _fewerTarget, size.X, size.Y); }
        catch (Exception ex) when (ex is OutOfMemoryException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            GameLog.LogOnce("larger", $"no room to draw at {size.X} x {size.Y}: {dest.Width} x {dest.Height} instead ({ex.Message})");
            DrawAt(picture, dest, frame, snesWidth, snesHeight, layer, false);
            return;
        }
        var output = Output;
        Output = target;
        _hudAfter = null;
        try { DrawAt(picture, new Rectangle(Point.Zero, size), frame, snesWidth, snesHeight, layer, true); }
        catch (Exception ex) when (ex is OutOfMemoryException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            Output = output;
            GameLog.LogOnce("larger", $"no room to draw at {size.X} x {size.Y}: {dest.Width} x {dest.Height} instead ({ex.Message})");
            DrawAt(picture, dest, frame, snesWidth, snesHeight, layer, false);
            return;
        }
        finally { Output = output; }
        var hud = _hudAfter != null ? MakeHud(_hudAfter, dest.Width, dest.Height, new()) : null;
        WindowPicture.Set(_gd, Output);
        _gd.Clear(Color.Black);
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        _spriteBatch.Draw(_fewerTarget, dest, Color.White);
        _spriteBatch.End();
        if (hud != null)
            DrawHud(hud.Value, dest, _gd.Viewport.Width, _gd.Viewport.Height);
        Done("enlarged");
    }

    // The world as another view shows it (WorldView), the game's HUD and texts over it. False: it could not.
    private bool DrawOtherWorld(Rectangle dest, uint frame, int snesWidth, int snesHeight, HudLayer layer)
    {
        (_frame, _ownWidth, _ownHeight, _snesWidth, _snesHeight) = (frame, snesWidth, snesHeight, snesWidth, snesHeight);
        var hud = MakeHud(layer, dest.Width, dest.Height, new());
        if (WorldView.Current?.Draw(Output, dest, snesHeight) != true)
            return false;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_hd.Apart, dest, new Rectangle((_hd.Apart.Width - snesWidth) / 2, 0, snesWidth, snesHeight), Color.White);
        _spriteBatch.End();
        if (hud != null)
            DrawHud(hud.Value, dest, _gd.Viewport.Width, _gd.Viewport.Height);
        Done("another view of the world");
        return true;
    }

    // (enlarged: shown larger once drawn; its HUD is left for then where nothing goes over it)
    private void DrawAt(Texture2D picture, Rectangle dest, uint frame, int snesWidth, int snesHeight, HudLayer layer, bool enlarged)
    {
        (_frame, _ownWidth, _ownHeight) = (frame, snesWidth, snesHeight);
        (_snesWidth, _snesHeight) = Drawn(snesWidth, snesHeight);
        var whole = _hd.IsPreview ? dest.Size : WholeSize(dest.Size, snesWidth, snesHeight);
        var cfg = Config.Instance;
        var passes = Shaders.Passes(cfg.Filter, cfg.ScreenEffect);
        int at = Shaders.FilterIndex(cfg.Filter) > 0 ? 1 : 0;   // enhancements go after the filter
        var mods = _hd.Mods;
        // the mods' shaders before a step, in its place or after it (what they draw before the filter: BeforeFilter)
        bool modFilter = mods.Takes(FxStep.Filter) && !_screenEffectFailed;
        if (modFilter)
        {
            passes.RemoveRange(0, at);
            at = 0;
            Add(mods.At(FxStep.Filter, FxPlace.Instead));
        }
        int filters = at;   // (the first passes: the filter's)
        Add(mods.At(FxStep.Filter, FxPlace.After));
        if (_hd.UhdReliefOn && _hd.HasLightMap)
            passes.Insert(at++, "UhdRelief");   // (before the water and the lights: their soft edges are no slopes)
        int before = at;
        Step(FxStep.Water, "Water", _hd.WaterOn && _hd.HasWater);
        string water = _hd.HasOver && at > before ? passes[at - 1] : null;   // (the mods' see-through pictures go over it)
        if (_hd.IceOn && _hd.HasIce)
            passes.Insert(at++, "Ice");
        Step(FxStep.Lights, "Lights", _hd.LightsOn && _hd.HasLightMap);
        Step(FxStep.Atmosphere, "Atmosphere", _hd.AtmosphereOn && _hd.HasLightMap);
        Step(FxStep.Grade, "Grade", _hd.GradeOn && _hd.HasLightMap);
        if (_hd.GlowOn && _hd.HasLightMap)
            passes.Insert(at++, "Glow");
        if (_hd.DioramaOn && _hd.HasLightMap)
            passes.Insert(at++, "DioramaFocus");
        if (_underPainted != dest.Size)
            PaintUnder(dest.Size, snesWidth, snesHeight);
        _underPainted = Point.Zero;
        if (_underAmount > 0f)
            passes.Insert(at++, "Under");
        Add(mods.At(FxStep.Hud, FxPlace.Before));
        bool apart = ZeldaRtl.Env.ppu.hudApart && !WorldMapArt.Drawn && !_hd.IsPreview;
        bool mirrored = !apart && !_hd.IsPreview && (WorldMapArt.Drawn && MirrorWorld.Here || MirrorWorld.Map);
        bool raw = apart && at == 0;
        if (apart)
            passes.Insert(at++, kZoom);   // (the world only: the HUD and the texts go over it)
        else if (mirrored)
            passes.Insert(at++, kMirror);   // (the world's map)
        var over = new List<string>(mods.At(FxStep.Hud, FxPlace.After));   // (over the HUD: from `at` on)
        over.AddRange(mods.At(FxStep.Screen, FxPlace.Before));
        if (mods.At(FxStep.Screen, FxPlace.Instead) is { Count: > 0 } screen)
        {
            passes.RemoveRange(at, passes.Count - at);
            passes.AddRange(screen);
        }
        passes.InsertRange(at, over);
        passes.AddRange(mods.At(FxStep.Screen, FxPlace.After));
        if (Brightness != 100 && GameHost.PortAdditions)
            passes.Add("Brightness");   // the whole picture, once, after everything
        if (_screenEffectFailed)
        {
            passes.Clear();
            at = 0;
            if (apart)
                passes.Insert(at++, kZoom);
            else if (mirrored)
                passes.Insert(at++, kMirror);
            raw = apart;
        }

        void Add(IReadOnlyList<string> some)
        {
            passes.InsertRange(at, some);
            at += some.Count;
        }

        void Step(FxStep step, string engine, bool on)
        {
            Add(mods.At(step, FxPlace.Before));
            if (mods.At(step, FxPlace.Instead) is { Count: > 0 } instead)
                Add(instead);
            else if (on)
                passes.Insert(at++, engine);
            Add(mods.At(step, FxPlace.After));
        }

        Texture2D src = BeforeFilter(picture), plain = src;
        bool filtered = false;
        _hasEdges = false;
        if (WorldMapArt.Texture != null && WorldMap(picture, dest.Width, dest.Height) is { } map)
        {
            // the real world map, drawn at the screen's size: no filter over it (it has no pixels to smooth), only the
            // screen effect
            src = map;
            filtered = true;
            filters = 0;
            if (Shaders.FilterIndex(cfg.Filter) > 0 && passes.Count != 0 && !modFilter)
            {
                passes.RemoveAt(0);
                at--;
            }
            var onMap = _screenEffectFailed || !WorldMapView.Drawn ? Array.Empty<string>() : mods.At(FxStep.Map, FxPlace.After);
            passes.InsertRange(0, onMap);   // the mods' own over it, before all else
            at += onMap.Count;
        }
        else if (!_screenEffectFailed && !modFilter && Shaders.Chain(cfg.Filter) is { } chain)
            src = RunChain(chain, src, _chainTargets);
        if (_hd.Night && passes.Contains("Grade") && Pass("NightLights", picture, _snesWidth * 2, _snesHeight * 2, false) is { } night)
        {
            var rt = PassTarget(ref _nightLights, _snesWidth * 2, _snesHeight * 2);
            _gd.SetRenderTarget(rt);
            DrawQuad(night, rt.Bounds, rt.Width, rt.Height);
            Done("NightLights");
        }
        if (enlarged && at == passes.Count && !WorldMapZoom.KeepsStill)
            (_hudAfter, layer) = (layer, null);
        var hud = MakeHud(layer, dest.Width, dest.Height, passes.GetRange(at, passes.Count - at));   // (over the first `at` passes)
        int drawn = 0;
        if (raw)
        {
            src = AsShown(src, null, whole == dest.Size ? PassTarget(ref _passTarget0, dest.Width, dest.Height) : PassTarget(ref _farTarget0, whole.X, whole.Y));
            filtered = true;
            drawn++;
        }
        if (hud != null && at == 0 && passes.Count != 0)
        {
            var rt = PassTarget(ref _passTarget0, dest.Width, dest.Height);
            src = AsShown(src, filtered ? null : passes[0], rt);
            filtered = true;
            DrawHud(hud.Value, rt.Bounds, rt.Width, rt.Height);
            drawn++;
        }
        int zoomed = apart ? passes.IndexOf(kZoom) : -1;   // (before it: the whole picture)
        for (int i = 0; i < passes.Count - 1; i++)
        {
            bool isWhole = i < zoomed && whole != dest.Size;
            var size = isWhole ? whole : dest.Size;
            var rt = isWhole ? PassTarget(ref (drawn++ % 2 == 0 ? ref _farTarget0 : ref _farTarget1), size.X, size.Y)
                : PassTarget(ref (drawn++ % 2 == 0 ? ref _passTarget0 : ref _passTarget1), size.X, size.Y);
            if (passes[i] == "Glow")
                MakeGlow(src, filtered);
            _gd.SetRenderTarget(rt);
            var fx = IsOwn(passes[i]) ? null : Pass(passes[i], src, size.X, size.Y, filtered);
            if (passes[i] == kMirror)
                DrawMirrored(src, rt.Bounds);
            else if (passes[i] == kZoom)
            {
                DrawZoomed(src, rt.Bounds);
                (_snesWidth, _snesHeight) = (_ownWidth, _ownHeight);   // (what comes after sees the player's picture)
            }
            else if (ModShaders.IsMods(passes[i]) && fx != null)
                mods.DrawPass(passes[i], fx, rt.Bounds, size.X, size.Y);
            else if (IsHdPass(passes[i]))
                DrawQuad(fx, rt.Bounds, size.X, size.Y);
            else
            {
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, null, null, fx, null);
                _spriteBatch.Draw(src, rt.Bounds, Color.White);
                _spriteBatch.End();
            }
            src = rt;
            filtered = true;
            Done(mods.NameOf(passes[i]));
            if (i == filters - 1 && _hd.HasLightMap && !apart && passes.FindIndex(filters, ReadsLayers) >= 0)
                MakeEdges(src, plain);
            if (water != null && passes[i] == water)
                DrawOver(rt.Bounds);
            if (hud != null && i == at - 1)
            {
                DrawHud(hud.Value, rt.Bounds, rt.Width, rt.Height);
                Done("HUD");
            }
        }
        // the last pass: on the screen, or first into the kept picture of the world (the X map pulls back from it)
        bool keep = WorldMapZoom.KeepsStill;
        var target = keep ? PassTarget(ref _stillTarget, dest.Width, dest.Height) : Output;
        var into = keep ? new Rectangle(0, 0, dest.Width, dest.Height) : dest;
        if (passes.Count != 0 && passes[^1] == "Glow")
            MakeGlow(src, filtered);
        WindowPicture.Set(_gd, target);
        _gd.Clear(Color.Black);
        Effect last = passes.Count != 0 && !IsOwn(passes[^1]) ? Pass(passes[^1], src, dest.Width, dest.Height, filtered) : null;
        if (passes.Count != 0 && passes[^1] == kMirror)
            DrawMirrored(src, into);
        else if (passes.Count != 0 && passes[^1] == kZoom)
            DrawZoomed(src, into);
        else if (last != null && ModShaders.IsMods(passes[^1]))
            mods.DrawPass(passes[^1], last, into, keep ? dest.Width : _gd.Viewport.Width, keep ? dest.Height : _gd.Viewport.Height);
        else if (passes.Count != 0 && IsHdPass(passes[^1]))
            DrawQuad(last, into, keep ? dest.Width : _gd.Viewport.Width, keep ? dest.Height : _gd.Viewport.Height);
        else
        {
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque,
                last != null && passes[^1] != "Brightness" ? SamplerState.LinearClamp : SamplerState.PointClamp, null, null, last, null);
            _spriteBatch.Draw(src, into, Color.White);
            _spriteBatch.End();
        }
        Done(passes.Count != 0 ? mods.NameOf(passes[^1]) : "the picture as it is");
        if (water != null && passes.Count != 0 && passes[^1] == water)
            DrawOver(into);
        if (hud != null && at == passes.Count)
        {
            DrawHud(hud.Value, into, keep ? dest.Width : _gd.Viewport.Width, keep ? dest.Height : _gd.Viewport.Height);
            Done("HUD");
        }
        if (keep)
        {
            WindowPicture.Set(_gd, Output);
            _gd.Clear(Color.Black);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
            _spriteBatch.Draw(_stillTarget, dest, Color.White);
            _spriteBatch.End();
            var (width, height) = Drawn(_ownWidth, _ownHeight);
            WorldMapZoom.StillKept(width, height);
        }
        else if (WorldMapZoom.StillAlpha > 0f && _stillTarget != null)
        {
            // the kept picture over the map (the start of the pull back, the end of the way down) or over the dark game
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, _stillTarget.Height == dest.Height ? SamplerState.PointClamp : SamplerState.LinearClamp);
            _spriteBatch.Draw(_stillTarget, dest, new Color(1f, 1f, 1f, WorldMapZoom.StillAlpha));
            _spriteBatch.End();
        }
    }

    private RenderTarget2D _glowNear, _glowWide, _glowWork;   // the soft light around what is bright (Screen.fx, Glow): close to it, and farther

    // What is bright in the picture, at half the Super Nintendo's size, blurred a little then far more.
    private void MakeGlow(Texture2D picture, bool filtered)
    {
        int w = Math.Max(1, _snesWidth / 2), h = Math.Max(1, _snesHeight / 2);
        Draw("GlowBright", picture, ref _glowNear, filtered, 0, 0);
        Draw("GlowBlur", _glowNear, ref _glowWork, true, 1, 0);
        Draw("GlowBlur", _glowWork, ref _glowNear, true, 0, 1);
        Draw("GlowBlur", _glowNear, ref _glowWork, true, 2.4f, 0);
        Draw("GlowBlur", _glowWork, ref _glowWide, true, 0, 2.4f);
        Draw("GlowBlur", _glowWide, ref _glowWork, true, 5, 0);
        Draw("GlowBlur", _glowWork, ref _glowWide, true, 0, 5);
        Done("Glow");

        void Draw(string technique, Texture2D from, ref RenderTarget2D into, bool smooth, float x, float y)
        {
            var rt = PassTarget(ref into, w, h);
            _gd.SetRenderTarget(rt);
            var fx = Pass(technique, from, w, h, smooth);
            fx.Parameters["GlowStep"]?.SetValue(new Vector2(x / w, y / h));
            DrawQuad(fx, rt.Bounds, w, h);
        }
    }

    // What each point of the filtered picture shows, the HUD or the world: for the passes that leave the HUD as it is (Screen.fx: LayerAt).
    private RenderTarget2D _edges;
    private bool _hasEdges;
    private static readonly Predicate<string> ReadsLayers = pass => pass is "Lights" or "Atmosphere" or "Grade" or "Glow" or "Under";

    private void MakeEdges(Texture2D filtered, Texture2D plain)
    {
        var (w, h) = (filtered.Width, filtered.Height);
        var rt = PassTarget(ref _edges, w, h);
        if (Pass("Edges", filtered, w, h, true) is not { } fx)
            return;
        fx.Parameters["OrigTexture"]?.SetValue(plain);
        fx.Parameters["OrigSize"]?.SetValue(new Vector2(plain.Width, plain.Height));
        _gd.SetRenderTarget(rt);
        DrawQuad(fx, rt.Bounds, w, h);
        _hasEdges = true;
        Done("the HUD's edges");
    }

    private const string kZoom = "Zoom", kMirror = "Mirror";
    private static bool IsOwn(string pass) => pass is kZoom or kMirror;   // (no effect of Screen.fx)
    private static readonly RasterizerState kInside = new() { CullMode = CullMode.None, ScissorTestEnable = true };

    // What shows of the world's picture with the camera nearer or farther away (Hd.Lens), then the HUD's layer and the texts at their own size.
    private void DrawZoomed(Texture2D picture, Rectangle at)
    {
        var v = Lens.Part;
        bool mirrored = Lens.IsMirrored;
        float left = mirrored ? 1 - v.X - v.Z : v.X;   // (of the picture turned around)
        var scissor = _gd.ScissorRectangle;
        _gd.ScissorRectangle = at;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, v.Z == 1 && v.W == 1 ? SamplerState.PointClamp : SamplerState.LinearClamp, null, kInside);
        _spriteBatch.Draw(picture, new Vector2(at.X - left / v.Z * at.Width, at.Y - v.Y / v.W * at.Height), null, Color.White, 0f, Vector2.Zero,
            new Vector2(at.Width / (picture.Width * v.Z), at.Height / (picture.Height * v.W)), mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        _spriteBatch.End();
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_hd.Apart, at, new Rectangle((_hd.Apart.Width - _ownWidth) / 2, 0, _ownWidth, _ownHeight), Color.White);
        _spriteBatch.End();
        _gd.ScissorRectangle = scissor;
    }

    // The world's map as in a mirror (MirrorWorld).
    private void DrawMirrored(Texture2D picture, Rectangle at)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        _spriteBatch.Draw(picture, at, null, Color.White, 0f, Vector2.Zero, SpriteEffects.FlipHorizontally, 0f);
        _spriteBatch.End();
    }

    // The mods' see-through pictures over the water just drawn, each of the game's pixels as it is.
    private void DrawOver(Rectangle at)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_hd.Over, at, new Rectangle((_hd.Over.Width - _snesWidth) / 2, 0, _snesWidth, _snesHeight), Color.White);
        _spriteBatch.End();
        Done("see-through pictures");
    }

    private readonly RenderTarget2D[] _beforeTargets = new RenderTarget2D[2];

    // The game's picture after the mods' shaders that go before the filter, at its own size.
    private Texture2D BeforeFilter(Texture2D picture)
    {
        if (_screenEffectFailed)
            return picture;
        int drawn = 0;
        foreach (string pass in _hd.Mods.At(FxStep.Filter, FxPlace.Before))
        {
            if (Pass(pass, picture, picture.Width, picture.Height, false) is not { } fx)
                continue;
            var rt = PassTarget(ref _beforeTargets[drawn++ % 2], picture.Width, picture.Height);
            _gd.SetRenderTarget(rt);
            _hd.Mods.DrawPass(pass, fx, rt.Bounds, rt.Width, rt.Height);
            Done(_hd.Mods.NameOf(pass));
            picture = rt;
        }
        return picture;
    }

    private Point _underPainted;   // the size of what the next Draw finds painted, zero: nothing painted for it
    private bool _underDrawn;      // the world's last picture has such a drawing
    private float _underAmount;    // how much of it shows

    /// <summary>
    /// What the mods draw under the HUD (Game.Ui.Hud.AddUnder), for the Under pass to put over the picture just made, which shows at
    /// that size on the screen. Called before <see cref="Draw"/> to know whether the picture is to be made again first
    /// (<see cref="HdLayers.Incomplete"/>), which it does by itself otherwise.
    /// </summary>
    public void PaintUnder(Point size, int snesWidth, int snesHeight)
    {
        size = DrawnSize(size, snesWidth, snesHeight);
        _underPainted = size;
        size = WholeSize(size, snesWidth, snesHeight);
        (snesWidth, snesHeight) = Drawn(snesWidth, snesHeight);
        _underAmount = 0f;
        if (WorldMapArt.Drawn)
        {
            // (the map pulling back from the place, or coming down to it: what was drawn over the place goes and comes back)
            _underAmount = _underDrawn ? 1f - MathHelper.SmoothStep(0f, 1f, Math.Clamp(WorldMapZoom.Amount / 0.6f, 0f, 1f)) : 0f;
            return;
        }
        _underDrawn = false;
        if (!_hd.UnderOn || _screenEffectFailed)
            return;
        _gd.SetRenderTarget(PassTarget(ref _underTarget, size.X, size.Y));
        _gd.Clear(Color.Transparent);
        _underDrawn = Presentation.Ui.UiScreens.DrawUnder(_spriteBatch, _gd, snesWidth, snesHeight);
        WindowPicture.Set(_gd);
        if (!_underDrawn)
            return;
        _underAmount = 1f;
        _hd.UnderDrawn();
    }

    // The options' Brightness, in percent.
    private static int Brightness => Math.Clamp(Engine.Settings.SettingsStore.General.Display.Brightness, 50, 150);

    private static bool IsHdPass(string technique) => technique is "Water" or "Ice" or "Lights" or "Atmosphere" or "Grade" or "Glow" or "UhdRelief" or "DioramaFocus" or "Under";

    // Sets the screen effect's technique and sizes for one pass, reading `input`.
    private Effect Pass(string technique, Texture2D input, int outW, int outH, bool filtered)
    {
        if (ModShaders.IsMods(technique))
            return _hd.Mods.Pass(technique, input, outW, outH, filtered, _frame, _snesWidth, _snesHeight);
        if (_screenEffectFailed)
            return null;
        if (_screenEffect == null)
        {
            try { _screenEffect = _content.Load<Effect>("Shaders/Screen"); }
            catch (Exception ex)
            {
                _screenEffectFailed = true;
                GameLog.LogOnce("shader_err", $"Shader load failed: {ex.Message}");
                return null;
            }
        }
        if (technique.StartsWith("Hqx"))
            return HqxPass(technique, input);
        var fx = _screenEffect;
        fx.CurrentTechnique = fx.Techniques[technique == "Water" && _hd.RealWater ? "WaterReal" : technique];
        fx.Parameters["SourceSize"]?.SetValue(new Vector2(_snesWidth, _snesHeight));
        fx.Parameters["TextureSize"]?.SetValue(new Vector2(input.Width, input.Height));
        // Bound by name: with several textures the shader compiler picks the sampler slots, not SpriteBatch.
        fx.Parameters["SpriteTexture"]?.SetValue(input);
        fx.Parameters["OutputSize"]?.SetValue(new Vector2(outW, outH));
        fx.Parameters["Filtered"]?.SetValue(filtered ? 1f : 0f);
        fx.Parameters["EdgeTexture"]?.SetValue(_hasEdges ? _edges : input);
        fx.Parameters["HasEdges"]?.SetValue(_hasEdges ? 1f : 0f);
        fx.Parameters["Time"]?.SetValue((float)(_frame / 60.0 % 3600.0));   // (the VHS effect's noise)
        fx.Parameters["Brightness"]?.SetValue(Brightness / 100f);
        fx.Parameters["Fade"]?.SetValue(ZeldaRtl.Env.ppu.enhFade);   // the HD passes fade to black with the game
        // and leave with a picture that goes to white (not in a dark room: the picture under them has none of its darkness)
        fx.Parameters["White"]?.SetValue(HdScene.DarkRoom ? 0f : ZeldaRtl.Env.ppu.enhWhite);
        if (technique == "Grade")
            fx.Parameters["NightTexture"]?.SetValue(_nightLights);
        if (technique == "Glow")
        {
            fx.Parameters["GlowTexture"]?.SetValue(_glowNear);
            fx.Parameters["GlowWideTexture"]?.SetValue(_glowWide);
        }
        if (technique == "Under")
        {
            fx.Parameters["UnderTexture"]?.SetValue(_underTarget);
            fx.Parameters["UnderAmount"]?.SetValue(_underAmount);
        }
        _hd.SetParameters(fx, technique, _frame, _snesWidth, _snesHeight);
        return fx;
    }

    // The real world map (Content/Shaders/WorldMap.fx, Host/Rendering/WorldMapArt) at the picture's size on the screen,
    // the game's picture giving only its sprites. Null if its effect cannot load.
    private Texture2D _linkTexture;
    private int _linkVersion = -1;

    private Texture2D WorldMap(Texture2D picture, int w, int h)
    {
        if (!LoadWorldMap())
            return null;
        var ppu = ZeldaRtl.Env.ppu;
        var m = WorldMapZoom.KeepMap ? WorldMapZoom.Mode7 : ppu.m7Frame;   // (the map closing: its plane as it was)
        var fx = _worldMapEffect;
        // the sprites alone, at the SNES's size (one texel each of the PPU's 4 x 4 squares), their colors and their
        // mask, each through the chosen filter to the screen's size, as the game's picture is anywhere else
        fx.Parameters["SpriteTexture"]?.SetValue(picture);
        fx.Parameters["PictureSize"]?.SetValue(new Vector2(_snesWidth, _snesHeight));
        SpriteLayer(fx, "SpriteColors", ref _spritesSnes, ref _spritesShown, w, h);
        SpriteLayer(fx, "SpriteMask", ref _spritesMaskSnes, ref _spritesMaskShown, w, h);
        Done("the map's characters");
        var labels = MapLook(fx, WorldMapArt.DarkWorld, WorldMapArt.Texture, WorldMapArt.Shore, WorldMapArt.FogOn);
        fx.Parameters["SpriteTexture"]?.SetValue(_spritesShown);
        fx.Parameters["SpriteMaskTexture"]?.SetValue(_spritesMaskShown);
        fx.Parameters["MapZoom"]?.SetValue(WorldMapZoom.Amount);
        fx.Parameters["GameView"]?.SetValue(WorldMapZoom.GameView);
        if (!WorldMapZoom.KeepMap && (m[0] != 0 || m[7] != 0))   // (once the map is drawn)
            WorldMapCamera.KeepOverWorld(m, _snesWidth, _snesHeight, ppu.extraLeftRight);
        float camZoom = WorldMapZoom.KeepMap ? WorldMapZoom.CameraZoom : WorldMapCamera.Zoom;
        var camPan = WorldMapZoom.KeepMap ? WorldMapZoom.CameraPan : WorldMapCamera.Pan;
        fx.Parameters["CameraZoom"]?.SetValue(camZoom);
        fx.Parameters["CameraPan"]?.SetValue(camPan);
        fx.Parameters["MarkBoxes"]?.SetValue(WorldMapArt.MarkBoxes);
        fx.Parameters["MarkShifts"]?.SetValue(WorldMapArt.MarkShifts);
        fx.Parameters["MarkCount"]?.SetValue((float)WorldMapArt.MarkCount);
        fx.Parameters["MarksOver"]?.SetValue(ZeldaRtl.FluteMapShown ? 1f : 0f);
        // the little events (birds, a boat, a fish, a ladybug), around the plane's point in the middle of the view
        if (m[0] != 0 || m[7] != 0)   // (once the map is drawn)
        {
            var eye = WorldMapCamera.Eye(m, _snesWidth, _snesHeight, ppu.extraLeftRight, camPan, out float a0);
            float eyeX = eye.X, eyeY = eye.Y;
            // the game's whole world (its zoom out) fitted to the view: the world's 256 pixels and a band of sea as high as it
            if (!WorldMapZoom.KeepMap)
                WorldMapCamera.Fit(_snesHeight * a0 * 1.3f / (256 + 24));
            // the plane's pixels from the view's middle to its sides and to its top and bottom (the tilt shows more at the top)
            float halfW = _snesWidth * 0.5f * a0 / camZoom, halfH = _snesHeight * 0.5f * a0 / camZoom * 1.3f;
            if (!WorldMapArt.Parchment)
                WorldMapEvents.Update(WorldMapArt.Seconds, eyeX, eyeY, halfW, halfH, WorldMapArt.DarkWorld);
        }
        bool events = !WorldMapArt.Parchment;   // (the Parchment has none: the time and the world's life are the Real world map's)
        fx.Parameters["EventNow"]?.SetValue(WorldMapEvents.Now);
        fx.Parameters["EventBirds"]?.SetValue(events ? WorldMapEvents.Birds : new Vector4(0, 0, 0, -1000));
        fx.Parameters["EventBirdsLook"]?.SetValue(WorldMapEvents.BirdsLook);
        fx.Parameters["EventBirdsMove"]?.SetValue(WorldMapEvents.BirdsMove);
        fx.Parameters["EventBoat"]?.SetValue(events ? WorldMapEvents.Boat : new Vector4(0, 0, 1, -1000));
        fx.Parameters["EventBoatLook"]?.SetValue(WorldMapEvents.BoatLook);
        fx.Parameters["EventFish"]?.SetValue(events ? WorldMapEvents.Fish : new Vector4(0, 0, 0, -1000));
        fx.Parameters["EventMonster"]?.SetValue(events ? WorldMapEvents.Monster : new Vector4(0, 0, 1, -1000));
        fx.Parameters["EventMonsterLook"]?.SetValue(WorldMapEvents.MonsterLook);
        fx.Parameters["Mode7"]?.SetValue(new Vector3(m[0], m[1], m[2]));
        fx.Parameters["Mode7Origin"]?.SetValue(new Vector4(m[3], m[4], m[5], m[6]));
        fx.Parameters["Mode7Perspective"]?.SetValue(new Vector2(m[7], m[8]));
        fx.Parameters["SideSpace"]?.SetValue((float)ppu.extraLeftRight);
        float fade = WorldMapZoom.Running ? 1f : ppu.enhFade;   // (the camera moving: the map in full light)
        fx.Parameters["Fade"]?.SetValue(fade);
        WorldMapView.Tell(m, new Vector2(_snesWidth, _snesHeight), ppu.extraLeftRight, camZoom, camPan, WorldMapZoom.GameView, WorldMapZoom.Amount, fade);
        // Link as the game drew him, kept on the map while the camera pulls back, goes through the names' texture (all
        // of the shader's 8 are taken; the names are not drawn until the camera is far up)
        bool still = WorldMapZoom.StillMix > 0f;
        if (still && (_linkTexture == null || _linkVersion != WorldMapZoom.LinkVersion))
        {
            _linkTexture ??= new Texture2D(_gd, WorldMapZoom.LinkSize, WorldMapZoom.LinkSize);
            _linkTexture.SetData(WorldMapZoom.LinkPixels);
            _linkVersion = WorldMapZoom.LinkVersion;
        }
        fx.Parameters["LabelTexture"]?.SetValue(still ? _linkTexture : labels);
        fx.Parameters["LabelsOn"]?.SetValue(labels != null && !still ? 1f : 0f);
        fx.Parameters["StillMix"]?.SetValue(still ? WorldMapZoom.StillMix : 0f);
        fx.Parameters["LinkAt"]?.SetValue(WorldMapZoom.LinkAt);
        var rt = PassTarget(ref _worldMapTarget, w, h);
        _gd.SetRenderTarget(rt);
        DrawQuad(fx, new Rectangle(0, 0, w, h), w, h, SamplerState.AnisotropicClamp);   // (the world's mipmaps, seen tilted)
        Done("the world map");
        return rt;
    }

    private bool LoadWorldMap()
    {
        if (_worldMapFailed)
            return false;
        try { _worldMapEffect ??= _content.Load<Effect>("Shaders/WorldMap"); }
        catch (Exception ex)
        {
            _worldMapFailed = true;
            GameLog.LogOnce("worldmap_err", $"World map shader load failed: {ex.Message}");
        }
        return !_worldMapFailed;
    }

    // The map of a world, wherever it is drawn: its style, the land, the sky, the weather. Gives the places' names (null: none shown).
    private Texture2D MapLook(Effect fx, bool dark, Texture2D world, Texture2D shore, bool fog)
    {
        fx.CurrentTechnique = fx.Techniques[WorldMapArt.Parchment ? "Parchment" : "WorldMap"];
        fx.Parameters["WorldTexture"]?.SetValue(world);
        fx.Parameters["ShoreTexture"]?.SetValue(shore);
        fx.Parameters["FogTexture"]?.SetValue(WorldMapArt.Fog);
        fx.Parameters["PropsTexture"]?.SetValue(Props());
        var look = Api.Game.World.Map.Look;   // (a mod's: the hour, the season, the weather)
        fx.Parameters["MapNight"]?.SetValue(Math.Clamp(look.Night, 0f, 1f));
        fx.Parameters["MapClouds"]?.SetValue(Math.Min(look.Clouds, 1f) - Math.Max(0f, 0.05f - look.Clouds) * 80f);   // (its scale leaves some at 0: far below it, none)
        fx.Parameters["MapOvercast"]?.SetValue(Math.Clamp(look.Overcast, 0f, 1f));
        fx.Parameters["MapRain"]?.SetValue(Math.Clamp(look.Rain, 0f, 1f));
        fx.Parameters["MapSnow"]?.SetValue(Math.Clamp(look.Snow, 0f, 1f));
        fx.Parameters["MapAutumn"]?.SetValue(Math.Clamp(look.Autumn, 0f, 1f));
        fx.Parameters["MapTint"]?.SetValue(new Vector4(look.Red, look.Green, look.Blue, look.Saturation));
        fx.Parameters["FogOn"]?.SetValue(fog && WorldMapArt.Fog != null ? 1f : 0f);
        fx.Parameters["NoiseTexture"]?.SetValue(_hd.NoiseTexture());
        fx.Parameters["CloudTime"]?.SetValue(_hd.CloudTime);
        fx.Parameters["DarkWorld"]?.SetValue(dark ? 1f : 0f);
        fx.Parameters["AreaWeather"]?.SetValue(look.AreaWeather ? new Vector2(WorldMapArt.HasWoodsFog ? 1f : 0f, WorldMapArt.HasSwampRain ? 1f : 0f) : Vector2.Zero);
        fx.Parameters["WorldTexels"]?.SetValue((float)world.Width);
        fx.Parameters["WorldMargin"]?.SetValue((float)WorldMapArt.Margin / WorldMapArt.TextureSize);
        fx.Parameters["Units"]?.SetValue(new Vector2(1f / WorldMapArt.TextureSize, 1f / 256));
        var names = Engine.Settings.SettingsStore.General.Effects.MapNames;
        bool named = names == Engine.Settings.MapNamesMode.Always || names == Engine.Settings.MapNamesMode.Parchment && WorldMapArt.Parchment;
        return named ? WorldMapLabels.For(dark ? 1 : 0, _gd, _content, _spriteBatch) : null;
    }

    // The world map's own pixel art (Content/Map/props.png: the ships, the sea serpent), read the first time.
    private Texture2D Props()
    {
        if (_mapProps == null && !_mapPropsFailed)
        {
            try { _mapProps = Texture2D.FromFile(_gd, Path.Combine(AppContext.BaseDirectory, "Content", "Map", "props.png")); }
            catch (Exception ex)
            {
                _mapPropsFailed = true;
                GameLog.LogOnce("mapprops_err", $"The world map's pictures: {ex.Message}");
            }
        }
        return _mapProps;
    }

    // One layer of the world map's sprites (technique: their colors or their mask) taken to the SNES's size, then
    // through the filter's chain and technique (none: its pixels as they are) to the screen's size in `shown`.
    private void SpriteLayer(Effect fx, string technique, ref RenderTarget2D snes, ref RenderTarget2D shown, int w, int h)
    {
        var small = PassTarget(ref snes, _snesWidth, _snesHeight);
        _gd.SetRenderTarget(small);
        fx.CurrentTechnique = fx.Techniques[technique];
        DrawQuad(fx, new Rectangle(0, 0, _snesWidth, _snesHeight), _snesWidth, _snesHeight);
        Filter(small, ref shown, w, h, _chainTargets, null);
    }

    // A layer of the picture through the player's filter to that size in `shown`; with no filter, through `none` (null: its pixels as they are).
    private void Filter(Texture2D src, ref RenderTarget2D shown, int w, int h, RenderTarget2D[] chainTargets, string none)
    {
        var cfg = Config.Instance;
        if (!_screenEffectFailed && Shaders.Chain(cfg.Filter) is { } chain)
            src = RunChain(chain, src, chainTargets);
        var passes = Shaders.FilterIndex(cfg.Filter) > 0 ? Shaders.Passes(cfg.Filter, "") : null;
        var target = PassTarget(ref shown, w, h);
        _gd.SetRenderTarget(target);
        string last = passes is { Count: > 0 } ? passes[0] : none;
        Effect filter = last != null ? Pass(last, src, w, h, false) : null;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque,
            filter != null ? SamplerState.LinearClamp : SamplerState.PointClamp, null, null, filter, null);
        _spriteBatch.Draw(src, new Rectangle(0, 0, w, h), Color.White);
        _spriteBatch.End();
    }

    // The HQx filters' passes: their own effect (Shaders/Hqx.fx, LGPL, apart from Screen.fx) and tables
    // (Content/Shaders/Hqx/hqNx.png, read as they are).
    private Effect HqxPass(string technique, Texture2D input)
    {
        if (_hqxFailed)
            return null;
        int scale = technique[^1] - '0';
        try
        {
            _hqxEffect ??= _content.Load<Effect>("Shaders/Hqx");
            if (scale is >= 2 and <= 4 && _hqxTables[scale] == null)
                _hqxTables[scale] = Texture2D.FromFile(_gd, Path.Combine(AppContext.BaseDirectory, "Content", "Shaders", "Hqx", $"hq{scale}x.png"), null);   // (no color processing: the 4 channels are weights)
        }
        catch (Exception ex)
        {
            _hqxFailed = true;
            GameLog.LogOnce("hqx_err", $"HQx load failed: {ex.Message}");
            return null;
        }
        _hqxEffect.CurrentTechnique = _hqxEffect.Techniques[technique];
        _hqxEffect.Parameters["TextureSize"]?.SetValue(new Vector2(input.Width, input.Height));
        _hqxEffect.Parameters["SpriteTexture"]?.SetValue(input);
        if (scale is >= 2 and <= 4)
            _hqxEffect.Parameters["LutTexture"]?.SetValue(_hqxTables[scale]);
        return _hqxEffect;
    }

    // A filter's own passes (Shaders.Chain), each in its own target (of `targets`): a pass may read the chain's first pass
    // (Pass0Texture) and the game's picture (OrigTexture) besides the pass before.
    private Texture2D RunChain(Shaders.ChainPass[] chain, Texture2D orig, RenderTarget2D[] targets)
    {
        if (_noHighPrecision && Array.Exists(chain, c => c.Float))
            return orig;
        Texture2D src = orig, first = null;
        int w = orig.Width, h = orig.Height;
        for (int i = 0; i < chain.Length; i++)
        {
            w *= chain[i].Scale;
            h *= chain[i].Scale;
            var format = chain[i].Float ? SurfaceFormat.HalfVector4 : SurfaceFormat.Color;
            ref var rt = ref targets[i];
            if (rt == null || rt.Width != w || rt.Height != h || rt.Format != format)
            {
                rt?.Dispose();
                rt = null;
                try { rt = new RenderTarget2D(_gd, w, h, false, format, DepthFormat.None); }
                catch (NotSupportedException ex)
                {
                    _noHighPrecision = true;
                    GameLog.LogOnce("chain_format", $"The filter {Config.Instance.Filter} is not drawn: {ex.Message}");
                    return orig;
                }
            }
            _gd.SetRenderTarget(rt);
            var fx = Pass(chain[i].Technique, src, w, h, false);
            if (fx == null)
                return orig;
            if (!chain[i].Quad)
            {
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, null, null, fx, null);
                _spriteBatch.Draw(src, new Rectangle(0, 0, w, h), Color.White);
                _spriteBatch.End();
                Done(chain[i].Technique);
                first ??= rt;
                src = rt;
                continue;
            }
            fx.Parameters["OrigTexture"]?.SetValue(orig);
            fx.Parameters["OrigSize"]?.SetValue(new Vector2(orig.Width, orig.Height));
            if (first != null)
            {
                fx.Parameters["Pass0Texture"]?.SetValue(first);
                fx.Parameters["Pass0Size"]?.SetValue(new Vector2(first.Width, first.Height));
            }
            DrawQuad(fx, new Rectangle(0, 0, w, h), w, h);
            Done(chain[i].Technique);
            first ??= rt;
            src = rt;
        }
        return src;
    }

    private void DrawQuad(Effect fx, Rectangle dest, int targetW, int targetH, SamplerState sampler1 = null)
    {
        _quad[0] = new VertexPositionColorTexture(new Vector3(dest.Left, dest.Top, 0), Color.White, new Vector2(0, 0));
        _quad[1] = new VertexPositionColorTexture(new Vector3(dest.Right, dest.Top, 0), Color.White, new Vector2(1, 0));
        _quad[2] = new VertexPositionColorTexture(new Vector3(dest.Left, dest.Bottom, 0), Color.White, new Vector2(0, 1));
        _quad[3] = new VertexPositionColorTexture(new Vector3(dest.Right, dest.Bottom, 0), Color.White, new Vector2(1, 1));
        fx.Parameters["MatrixTransform"].SetValue(Matrix.CreateOrthographicOffCenter(0, targetW, targetH, 0, 0, 1));
        _gd.BlendState = BlendState.Opaque;
        _gd.DepthStencilState = DepthStencilState.None;
        _gd.RasterizerState = RasterizerState.CullNone;
        foreach (var pass in fx.CurrentTechnique.Passes)
        {
            pass.Apply();
            _gd.SamplerStates[0] = SamplerState.LinearClamp;
            _gd.SamplerStates[1] = sampler1 ?? SamplerState.LinearClamp;
            _gd.SamplerStates[2] = SamplerState.LinearClamp;
            _gd.SamplerStates[3] = SamplerState.LinearClamp;   // (the water's reflection and tint)
            _gd.SamplerStates[4] = SamplerState.LinearClamp;
            _gd.SamplerStates[5] = SamplerState.LinearClamp;   // (the world map's fog)
            _gd.SamplerStates[6] = SamplerState.LinearClamp;   // (the world map's names)
            _gd.SamplerStates[7] = fx.CurrentTechnique.Name == "WaterReal" ? SamplerState.LinearClamp : SamplerState.PointClamp;    // (the shallows' color; the world map's pixel art)
            _gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _quad, 0, 4, kQuadIndices, 0, 2);
        }
    }

    private RenderTarget2D PassTarget(ref RenderTarget2D rt, int w, int h)
    {
        if (rt == null || rt.Width != w || rt.Height != h)
        {
            rt?.Dispose();
            rt = new RenderTarget2D(_gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        }
        return rt;
    }
}
