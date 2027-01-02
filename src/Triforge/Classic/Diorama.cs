using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Classic;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.Presentation;
using VertexBuffer = Microsoft.Xna.Framework.Graphics.VertexBuffer;

namespace Triforge.Host.Classic;

/// <summary>
/// The Diorama style of a game that says what its world is made of (<see cref="ClassicStage"/>): the place as a small model, seen from a tilted camera that
/// always has the whole room in it, with the sun's light and shadows, water that mirrors, and the creatures standing in it (Content/Shaders/Diorama.fx).
/// It only draws: the game plays as in its other styles.
/// </summary>
public sealed class Diorama : IDisposable
{
    private const float kWater = -2.6f;            // (as the places have it)
    private const int kSheet = 512, kShadows = 2048, kLamps = 8;
    private static readonly float s_tilt = MathHelper.ToRadians(53), s_open = MathHelper.ToRadians(25);

    private static readonly VertexDeclaration s_corner = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(32, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(36, VertexElementFormat.Color, VertexElementUsage.Color, 1));

    private struct CardCorner : IVertexType
    {
        public Vector3 Foot;
        public Vector2 Point;
        public Vector4 Corner;
        public static readonly VertexDeclaration Layout = new(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(20, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1));
        readonly VertexDeclaration IVertexType.VertexDeclaration => Layout;
    }

    // What the graphics card has of a place.
    private sealed class Made : IDisposable
    {
        public VertexBuffer Corners, Water;
        public IndexBuffer Indices, WaterIndices;
        public Texture2D Picture;
        public int Used;
        public void Dispose()
        {
            Corners?.Dispose(); Water?.Dispose(); Indices?.Dispose(); WaterIndices?.Dispose(); Picture?.Dispose();
        }
    }

    private readonly GraphicsDevice _gd;
    private readonly ContentManager _content;
    private readonly Dictionary<ClassicPlace, Made> _made = new();
    private sealed class Shown : IDisposable { public Texture2D Picture; public int Version = -1, Used; public void Dispose() => Picture?.Dispose(); }
    private readonly Dictionary<ClassicSheet, Shown> _sheets = new();
    private Effect _fx;
    private Texture2D _grain, _sheet;
    private RenderTarget2D _shadows, _still, _scene, _mirror, _half, _halfWork, _glow, _glowWork, _last;
    private uint[] _sheetPoints = new uint[kSheet * kSheet];
    private CardCorner[] _cards = new CardCorner[256];
    private short[] _cardIndices = Array.Empty<short>();
    private int _cardCount, _pictures;
    private bool _failed;
    private LivingWorld _world;
    private bool _weather;

    /// <summary>It can be drawn here, as far as is known.</summary>
    public bool Works => !_failed;
    private readonly VertexPositionTexture[] _flat =
    {
        new(new(-1, 1, 0), new(0, 0)), new(new(1, 1, 0), new(1, 0)), new(new(-1, -1, 0), new(0, 1)), new(new(1, -1, 0), new(1, 1)),
    };

    public Diorama(GraphicsDevice gd, ContentManager content) => (_gd, _content) = (gd, content);

    /// <summary>Draws the world at <paramref name="dest"/> of the window; false: it cannot, nothing was drawn.</summary>
    /// <param name="lines">how many lines it is drawn with (0: as many as it shows with)</param>
    /// <param name="counters">the counters are over its upper part</param>
    /// <param name="world">the hour, the season and the weather there</param>
    public bool Draw(ClassicStage stage, ClassicScene scene, IReadOnlyList<ClassicCard> cards, Rectangle dest, uint frame, int lines, bool counters, LivingWorld world)
    {
        if (_failed || !stage.Shown || dest.Width < 64 || dest.Height < 64) return false;
        try
        {
            long began = Profiler.Begin();
            Load();
            _world = world;
            // (a phone draws it a little less finely unless the player says how)
            int h = Math.Clamp(lines <= 0 ? OperatingSystem.IsAndroid() ? Math.Min(dest.Height, 810) : dest.Height : lines, 180, 2160), w = Math.Max(64, dest.Width * h / dest.Height);
            Paint(stage, scene, cards, dest, w, h, frame / 60f, counters);
            Profiler.End("diorama", began);
            return true;
        }
        catch (Exception e) when (e is ContentLoadException or NotSupportedException or InvalidOperationException or ArgumentException or NoSuitableGraphicsDeviceException)
        {
            _failed = true;
            GameLog.Log($"the Diorama is not to be had: {e.Message}");
            return false;
        }
    }

    private void Load()
    {
        if (_fx != null) return;
        _fx = _content.Load<Effect>("Shaders/Diorama");
        _grain = MakeGrain();
        _sheet = new Texture2D(_gd, kSheet, kSheet, false, SurfaceFormat.Color);
        _still = new RenderTarget2D(_gd, kShadows, kShadows, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
        _shadows = new RenderTarget2D(_gd, kShadows, kShadows, false, SurfaceFormat.Single, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
    }

    private void Target(ref RenderTarget2D rt, int w, int h, bool depth = false)
    {
        if (rt != null && rt.Width == w && rt.Height == h) return;
        rt?.Dispose();
        rt = new RenderTarget2D(_gd, w, h, false, SurfaceFormat.HalfVector4, depth ? DepthFormat.Depth24 : DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
    }

    // ---- the eye

    private Matrix _view, _sunView;
    private Vector3 _eye, _up, _ahead;

    private void Look(ClassicStage stage, float aspect, bool counters)
    {
        _ahead = new Vector3(0, -MathF.Sin(s_tilt), -MathF.Cos(s_tilt));
        _up = new Vector3(0, MathF.Cos(s_tilt), -MathF.Sin(s_tilt));
        float w = stage.RoomWidth, h = stage.RoomHeight, upper = counters ? 0.60f : 0.93f, tall = MathF.Tan(s_open / 2), wide = tall * aspect;
        // a point of the ground on the picture (-1 to 1), for an eye that looks at a line of the room from so far
        (float X, float Y) On(float x, float z, float line, float away)
        {
            float dz = z - line, deep = away - dz * MathF.Cos(s_tilt);
            return ((x - w / 2) / (deep * wide), -dz * MathF.Sin(s_tilt) / (deep * tall));
        }
        float near = 60, far = 4000, at = h / 2;
        for (int i = 0; i < 22; i++)
        {
            float away = (near + far) / 2, a = -2 * h, b = 3 * h;
            for (int j = 0; j < 20; j++) { float m = (a + b) / 2; if (On(0, h, m, away).Y < -0.95f) a = m; else b = m; }
            at = b;
            bool fits = On(0, 0, at, away).Y < upper && On(w, h, at, away).X < 1.01f;
            if (fits) far = away; else near = away;
        }
        // it turns a little after the hero: the model is seen round him
        float lean = (stage.HeroX - w / 2) / w * 14;
        var middle = new Vector3(stage.ViewX + stage.GlideX + w / 2 + lean * 0.35f, 0, stage.ViewZ + stage.GlideZ + at);
        _eye = middle - _ahead * far + new Vector3(lean, 0, 0);
        _ahead = Vector3.Normalize(middle - _eye);
        var right = Vector3.Normalize(Vector3.Cross(_ahead, Vector3.Up));
        _up = Vector3.Cross(right, _ahead);
        _view = Matrix.CreateLookAt(_eye, middle, Vector3.Up) * Matrix.CreatePerspectiveFieldOfView(s_open, aspect, Math.Max(20, far - 420), far + 1400);
        _focus = far;
    }

    private float _focus, _roomHeight, _viewX, _viewZ, _sunX, _sunZ, _water = kWater;
    private bool _side;

    // A place seen from its side: from before it, a little from above, so that one sees on what one walks.
    private void LookAtSide(ClassicStage stage, float aspect, bool counters)
    {
        float tilt = MathHelper.ToRadians(9), w = stage.RoomWidth, h = stage.RoomHeight, upper = counters ? 1 - 2 * (stage.RoomTop - 3) / 240f : 0.97f, tall = MathF.Tan(s_open / 2);
        // (the room's own height between the counters and the picture's foot)
        float away = h / ((upper + 0.97f) * tall) * MathF.Cos(tilt), at = h - (upper - 0) * away * tall;
        float lean = (stage.HeroX - w / 2) / w * 46, over = (h / 2 - stage.HeroZ) / h * 16;
        var middle = new Vector3(stage.ViewX + w / 2 + lean * 0.12f, at, 0);
        _eye = middle + new Vector3(lean, MathF.Sin(tilt) * away + over, MathF.Cos(tilt) * away);
        _ahead = Vector3.Normalize(middle - _eye);
        _up = Vector3.Cross(Vector3.Normalize(Vector3.Cross(_ahead, Vector3.Up)), _ahead);
        _view = Matrix.CreateLookAt(_eye, middle, Vector3.Up) * Matrix.CreatePerspectiveFieldOfView(s_open, aspect, Math.Max(20, away - 300), away + 500);
        _focus = away;
    }

    /// <summary>Where a point of the ground was on the picture drawn last, 0 to 1.</summary>
    public Vector2 OnPicture(float x, float z)
    {
        var c = Vector4.Transform(_side ? new Vector4(x + _viewX, _roomHeight - z, 0, 1) : new Vector4(x + _viewX, 0, z + _viewZ, 1), _view);
        return new Vector2(c.X / c.W * 0.5f + 0.5f, 0.5f - c.Y / c.W * 0.5f);
    }

    // The sun sees what the eye does: the room and what is around it, no more.
    private void LookFromSun(ClassicStage stage, Vector3 toSun, float aspect)
    {
        float half = Math.Clamp(150 + 88 * aspect, 220, 420) + (stage.ViewX != 0 || _sunX != 0 || _sunZ != 0 || stage.GlideX != 0 ? 32 : 0);
        float alongX = stage.ViewX + stage.GlideX, alongZ = stage.ViewZ + stage.GlideZ;
        if (!_side) half *= Math.Max(1, stage.RoomHeight / 176);
        // (as the place goes along, its shadows are made again only now and then)
        if (Math.Abs(alongX - _sunX) > 32) _sunX = MathF.Round(alongX / 48) * 48;
        if (Math.Abs(alongZ - _sunZ) > 32) _sunZ = MathF.Round(alongZ / 48) * 48;
        var middle = _side ? new Vector3(_sunX + stage.RoomWidth / 2, stage.RoomHeight / 2, 0) : new Vector3(_sunX + stage.RoomWidth / 2, 0, _sunZ + stage.RoomHeight / 2 - 24);
        var view = Matrix.CreateLookAt(middle + toSun * 500, middle, _side ? Vector3.Up : new Vector3(0, 0, -1));
        // (it moves by whole points of its map: the shadows' edges stay still)
        _sunView = view * Matrix.CreateOrthographic(half * 2, half * 1.5f, 10, 1100);
    }

    // ---- the picture

    private void Paint(ClassicStage stage, ClassicScene scene, IReadOnlyList<ClassicCard> cards, Rectangle dest, int w, int h, float time, bool counters)
    {
        float aspect = w / (float)h;
        bool outdoors = stage.FromSide ? stage.Air != ClassicAir.Inside && stage.Far != null : scene.Outdoors || !scene.Shown && stage.Places.Count > 2;
        float dim = stage.Far == null && stage.Places.Count > 0 && stage.Places[0].Place.Sheet != null ? 0.10f + 0.90f * scene.Ambient : 0.34f + 0.86f * scene.Ambient;
        var day = !outdoors ? new DayLight(Vector3.Normalize(new(-0.30f, 1.2f, 0.42f)), new Vector3(0.98f, 0.94f, 0.88f) * dim, new Vector3(0.44f, 0.47f, 0.58f) * dim, new Vector3(0.22f, 0.19f, 0.18f) * dim, DayClock.Still.Haze, 0)
            : stage.FromSide && stage.Air == ClassicAir.Night ? DayClock.At(22.4f) : stage.FromSide && stage.Air == ClassicAir.Wood ? DayClock.Wood
            : PicturePresets.DayAndNight(SettingsStore.General.Effects) ? DayClock.At(_world.Hour) : DayClock.Still;
        // (none of the weather under the earth)
        _weather = outdoors && _world.Shows;
        if (_weather) day = _world.Under(day);
        (_side, _roomHeight, _viewX, _viewZ, _water) = (stage.FromSide, stage.RoomHeight, stage.ViewX, stage.ViewZ, stage.WaterLevel);
        var toSun = !_side ? day.ToSun : outdoors ? Vector3.Normalize(new(day.ToSun.X * 0.9f, Math.Max(0.62f, day.ToSun.Y), 0.92f)) : Vector3.Normalize(new(-0.42f, 0.80f, 0.95f));
        if (_side) LookAtSide(stage, aspect, counters); else Look(stage, aspect, counters);
        LookFromSun(stage, toSun, aspect);
        Sheet(cards, stage);
        var output = _gd.GetRenderTargets();
        var port = _gd.Viewport;
        Target(ref _scene, w, h, depth: true);
        var p = _fx.Parameters;
        p["EyeUp"].SetValue(_up);
        p["EyeRight"]?.SetValue(Vector3.Right);
        p["Eye"].SetValue(_eye);
        p["Time"].SetValue(time);
        p["Outdoors"].SetValue(outdoors ? 1f : 0);
        p["Screen"].SetValue(new Vector2(w / 2, h / 2));
        p["ToSun"].SetValue(toSun);
        p["SunColour"].SetValue(day.Sun);
        p["SkyColour"].SetValue(day.Sky);
        p["EarthColour"].SetValue(day.Earth);
        p["HazeColour"].SetValue(day.Haze);
        p["Night"].SetValue(day.Night);
        p["Season"].SetValue(_weather ? new Vector4(_world.Spring, _world.Autumn, _world.Lying, _world.Wet) : Vector4.Zero);
        p["Fall"].SetValue(_weather ? new Vector4(stage.FromSide && stage.Air == ClassicAir.Wood ? _world.Rain * 0.45f : _world.Rain, _world.Snow, _world.Fog, _world.Clouds) : Vector4.Zero);
        p["FallAt"].SetValue(_world.FallAt);
        p["FogFrom"].SetValue(_focus - stage.RoomHeight * 0.35f);
        p["FromSide"].SetValue(_side ? 1f : 0);
        p["WaterAt"].SetValue(_water);
        p["FocusRange"].SetValue(stage.RoomHeight * 0.42f);
        p["SunView"].SetValue(_sunView);
        p["ShadowTexel"].SetValue(1f / kShadows);
        p["Grain"].SetValue(_grain);
        Lamps(stage, scene, cards, outdoors, day.Night, time);
        Vector4 Two(int i) => new(At(i).X, At(i).Y, At(i + 1).X, At(i + 1).Y);
        Vector2 At(int i) => i < stage.Among.Count ? new Vector2(stage.Among[i].X + _viewX, stage.Among[i].Z + _viewZ) : new Vector2(-9000, 0);
        p["Among"].SetValue(Two(0));
        p["Others"].SetValue(Two(2));

        _gd.RasterizerState = RasterizerState.CullNone;
        _gd.BlendState = BlendState.Opaque;
        _gd.DepthStencilState = DepthStencilState.Default;
        for (int i = 0; i < 16; i++) _gd.SamplerStates[i] = SamplerState.LinearClamp;

        // the shadows
        if (!Same(stage))   // (those of the land: made again when it is another, or moves)
        {
            _gd.SetRenderTarget(_still);
            _gd.Clear(Color.White);
            Places(stage, "WorldDepth", _sunView);
        }
        p["Shadows"].SetValue(_still);
        Pass("CopyShadows", _grain, _shadows);
        Cards("CardsDepth");
        _gd.DepthStencilState = DepthStencilState.Default;

        // what the water mirrors
        bool water = false;
        foreach (var (place, x, z, _) in stage.Places) water |= place.Water.Length != 0 && Seen(place, x, z, _view);
        bool puddles = _weather && !_side && _world.Wet > 0.03f;
        if (water || puddles)
        {
            float level = water ? _water : 0.05f;
            Target(ref _mirror, w / 2, h / 2, depth: true);
            _gd.SetRenderTarget(_mirror);
            _gd.Clear(Color.Transparent);
            var turned = Matrix.CreateReflection(new Plane(0, 1, 0, -level)) * _view;
            p["View"].SetValue(turned);
            p["Cut"].SetValue(level + 0.4f);
            Places(stage, "WorldMirror", turned);
            Cards("CardsMirror");
            p["Mirror"].SetValue(_mirror);
        }

        // the scene
        _gd.SetRenderTarget(_scene);
        var back = outdoors ? new Vector4(day.Haze, 1600) : new Vector4(0, 0, 0, _focus);
        _gd.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, back, 1, 0);
        if (stage.Far != null)
        {
            p["FarAtNight"].SetValue(Of(stage.FarAtNight ?? stage.Far));
            p["Evening"].SetValue(stage.Air == ClassicAir.Day ? day.Night : 0);
            p["FarLight"].SetValue(stage.Air == ClassicAir.Day ? Vector3.Lerp(Vector3.One, day.Sun / DayClock.Still.Sun, 0.55f * (1 - day.Night)) : Vector3.One);
            p["Focus"].SetValue(_focus);
            Pass("Far", Of(stage.Far), _scene);
            _gd.DepthStencilState = DepthStencilState.Default;
        }
        p["View"].SetValue(_view);
        p["AcrossView"].SetValue(new Vector4(_view.M11, _view.M21, _view.M31, _view.M41));
        p["UpView"].SetValue(new Vector4(_view.M12, _view.M22, _view.M32, _view.M42));
        p["DeepView"].SetValue(new Vector4(_view.M14, _view.M24, _view.M34, _view.M44));
        p["Cut"].SetValue(-500f);
        p["Shadows"].SetValue(_shadows);
        Places(stage, _weather ? "WorldWeather" : "World", _view);
        Cards("Cards");
        if (water)
        {
            _gd.BlendState = s_over;
            _gd.DepthStencilState = DepthStencilState.DepthRead;
            Places(stage, "Water", _view);
        }

        // the lens
        Target(ref _half, w / 2, h / 2);
        Target(ref _halfWork, w / 2, h / 2);
        Target(ref _glow, w / 4, h / 4);
        Target(ref _glowWork, w / 4, h / 4);
        Pass("Blur", _scene, _halfWork, Vector2.UnitX * 1.4f);
        Pass("Blur", _halfWork, _half, Vector2.UnitY * 1.4f);
        Pass("Bright", _half, _glow);
        for (int i = 0; i < 3; i++)
        {
            Pass("Blur", _glow, _glowWork, Vector2.UnitX * (1 + i * 1.3f));
            Pass("Blur", _glowWork, _glow, Vector2.UnitY * (1 + i * 1.3f));
        }
        p["Soft"].SetValue(_half);
        p["Glow"].SetValue(_glow);
        p["Focus"].SetValue(_focus);
        p["FocusRange"].SetValue(stage.RoomHeight * 0.42f);
        p["Aspect"].SetValue(aspect);
        p["Fade"].SetValue(stage.Fade);
        p["Red"].SetValue(stage.Red);
        if (_last == null || _last.Width != w || _last.Height != h)
        {
            _last?.Dispose();
            _last = new RenderTarget2D(_gd, w, h, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
        }
        Pass(_weather && _world.Rain + _world.Snow > 0.004f ? "FinalWeather" : "Final", _scene, _last);
        if (output.Length == 0) _gd.SetRenderTarget(null); else _gd.SetRenderTargets(output);
        _gd.Viewport = port;
        _gd.Clear(Color.Black);
        _gd.Viewport = new Viewport(dest);
        Pass("Smooth", _last, null);
        _gd.Viewport = port;
        for (int i = 0; i < 8; i++) _gd.Textures[i] = null;
        _gd.SetVertexBuffer(null);
        Forget();
    }

    private readonly List<(ClassicPlace, float, float)> _stood = new();
    private Matrix _stoodSun;

    // The land is where it was when its shadows were made.
    private bool Same(ClassicStage stage)
    {
        bool same = _stood.Count == stage.Places.Count && _stoodSun == _sunView && !_still.IsContentLost;
        for (int i = 0; same && i < _stood.Count; i++) same = _stood[i] == (stage.Places[i].Place, stage.Places[i].X, stage.Places[i].Z);
        if (same) return true;
        _stood.Clear();
        foreach (var (place, x, z, _) in stage.Places) _stood.Add((place, x, z));
        _stoodSun = _sunView;
        return false;
    }

    private static readonly BlendState s_over = new()
    {
        ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.InverseSourceAlpha, AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.One,
    };

    private void Pass(string technique, Texture2D from, RenderTarget2D into, Vector2 way = default)
    {
        if (into != null) _gd.SetRenderTarget(into);
        _gd.BlendState = BlendState.Opaque;
        _gd.DepthStencilState = DepthStencilState.None;
        _gd.RasterizerState = RasterizerState.CullNone;
        var p = _fx.Parameters;
        p["Picture"].SetValue(from);
        p["Texel"].SetValue(new Vector2(1f / from.Width, 1f / from.Height));
        p["Way"].SetValue(way);
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        _gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, _flat, 0, 2);
    }

    private void Places(ClassicStage stage, string technique, Matrix view)
    {
        bool water = technique == "Water";
        var p = _fx.Parameters;
        _fx.CurrentTechnique = _fx.Techniques[technique];
        foreach (var (place, x, z, light) in stage.Places)
        {
            if (water && place.Water.Length == 0 || !Seen(place, x, z, view)) continue;
            var made = Of(place);
            p["Place"].SetValue(new Vector2(x, z));
            p["World0"].SetValue(new Vector2(place.WorldX, place.WorldY));
            p["PlaceLight"].SetValue(light);
            if (stage.Lit)
            {
                // (the lamps' light is not the place's: it is as strong where that is dark)
                float more = 1 / Math.Clamp(light, 0.04f, 1);
                for (int i = 0; i < kLamps; i++) _lampsThere[i] = _lampColours[i] * more;
                p["LampColours"].SetValue(_lampsThere);
            }
            p["Picture"].SetValue(place.Sheet != null ? Of(place.Sheet) : made.Picture);
            p["PictureSize"].SetValue(new Vector2(place.PictureWidth, place.PictureHeight));
            _fx.CurrentTechnique.Passes[0].Apply();
            _gd.SetVertexBuffer(water ? made.Water : made.Corners);
            _gd.Indices = water ? made.WaterIndices : made.Indices;
            _gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, (water ? place.WaterIndices : place.Indices).Length / 3);
        }
        if (stage.Lit) p["LampColours"].SetValue(_lampColours);
    }

    // Some of it may be on the picture: not all of its corners are past the same edge.
    private static bool Seen(ClassicPlace place, float x, float z, Matrix view)
    {
        int left = 0, right = 0, under = 0, over = 0;
        var (x0, x1, y0, y1, z0, z1) = place.Right > place.Left ? (x + place.Left, x + place.Right, -60f, 320f, -80f, 20f) : place.FromSide ? (x - place.Besides, x + place.PictureWidth + place.Besides, -60f, place.PictureHeight + 100f, SideShape.Back, 20f)
            : (x, x + place.PictureWidth, -12f, 46f, z, z + place.PictureHeight);
        for (int i = 0; i < 8; i++)
        {
            var c = Vector4.Transform(new Vector4((i & 1) != 0 ? x1 : x0, (i & 2) != 0 ? y1 : y0, i >> 2 != 0 ? z1 : z0, 1), view);
            if (c.X < -c.W) left++;
            if (c.X > c.W) right++;
            if (c.Y < -c.W) under++;
            if (c.Y > c.W) over++;
        }
        return left < 8 && right < 8 && under < 8 && over < 8;
    }

    private Made Of(ClassicPlace place)
    {
        if (!_made.TryGetValue(place, out var made))
        {
            _made[place] = made = new Made();
            made.Corners = new VertexBuffer(_gd, s_corner, place.Corners.Length, BufferUsage.WriteOnly);
            made.Corners.SetData(place.Corners);
            made.Indices = new IndexBuffer(_gd, IndexElementSize.ThirtyTwoBits, place.Indices.Length, BufferUsage.WriteOnly);
            made.Indices.SetData(place.Indices);
            if (place.Water.Length != 0)
            {
                made.Water = new VertexBuffer(_gd, s_corner, place.Water.Length, BufferUsage.WriteOnly);
                made.Water.SetData(place.Water);
                made.WaterIndices = new IndexBuffer(_gd, IndexElementSize.ThirtyTwoBits, place.WaterIndices.Length, BufferUsage.WriteOnly);
                made.WaterIndices.SetData(place.WaterIndices);
            }
            if (place.Sheet == null)
            {
                made.Picture = new Texture2D(_gd, place.PictureWidth, place.PictureHeight, false, SurfaceFormat.Color);
                made.Picture.SetData(place.Picture);
            }
        }
        made.Used = _pictures;
        return made;
    }

    private Texture2D Of(ClassicSheet sheet)
    {
        if (!_sheets.TryGetValue(sheet, out var shown)) _sheets[sheet] = shown = new Shown { Picture = new Texture2D(_gd, sheet.Width, sheet.Height, false, SurfaceFormat.Color) };
        if (shown.Version != sheet.Version)
        {
            for (int i = 0; i < 16; i++) _gd.Textures[i] = null;
            shown.Picture.SetData(sheet.Points);
            shown.Version = sheet.Version;
        }
        shown.Used = _pictures;
        return shown.Picture;
    }

    // What was not seen for a while is given back.
    private void Forget()
    {
        if (++_pictures % 120 != 0) return;
        foreach (var (sheet, shown) in _sheets.ToArray()) if (_pictures - shown.Used > 600) { shown.Dispose(); _sheets.Remove(sheet); }
        if (_made.Count < 24) return;
        var old = new List<ClassicPlace>();
        foreach (var (place, made) in _made) if (_pictures - made.Used > 600) old.Add(place);
        foreach (var place in old) { _made[place].Dispose(); _made.Remove(place); }
    }

    // ---- the lights

    private readonly Vector4[] _lamps = new Vector4[kLamps], _lampColours = new Vector4[kLamps], _lampsThere = new Vector4[kLamps];

    private void Lamps(ClassicStage stage, ClassicScene scene, IReadOnlyList<ClassicCard> cards, bool outdoors, float night, float time)
    {
        int top = stage.RoomTop;
        int n = 0;
        void Add(float x, float y, float z, float reach, Vector3 colour)
        {
            if (n == kLamps) return;
            (_lamps[n], _lampColours[n]) = (new Vector4(x, y, z, reach), new Vector4(colour, 1));
            n++;
        }
        foreach (var (x, y, z, reach, r, g, b) in stage.Lamps)
            Add(x, y, z, reach, new Vector3(r, g, b));
        foreach (var card in cards)
            if (card.Burns)
                Add(card.X + _viewX + card.Width / 2f, (_side ? _roomHeight - card.FootZ + top : 0) + 10 + Math.Max(0, card.Rise), _side ? 4 : card.FootZ - top + 2 + _viewZ, 92, new Vector3(2.5f, 1.35f, 0.50f) * ((outdoors ? 0.55f + 0.9f * night : 1.25f) * (1 + 0.09f * MathF.Sin(time * 17 + card.X) + 0.06f * MathF.Sin(time * 29 + card.FootZ))));
        if (night > 0.02f)
        {
            // he has a lantern; and a fire burns in the caves
            if (_side) Add(stage.HeroX + _viewX + 5, _roomHeight - stage.HeroZ + 14, stage.Along + 17, 92, new Vector3(1.15f, 0.78f, 0.42f) * night);
            else Add(stage.HeroX + _viewX + 5, 15, stage.HeroZ + _viewZ + 7, 78, new Vector3(1.15f, 0.78f, 0.42f) * night);
            foreach (var (x, z) in stage.Hearths)
                Add(x, 7, z + 7, 52, new Vector3(2.3f, 1.15f, 0.40f) * (Math.Max(0, night * 2 - 1) * (1 + 0.08f * MathF.Sin(time * 9 + x))));
        }
        if (!outdoors)
            foreach (var (x, y, reach, strength) in scene.Lights)
                Add(x + _viewX, _side ? _roomHeight - y + top + 6 : 26, _side ? stage.Along + 16 : y - top + 6 + _viewZ, reach * 1.5f, new Vector3(1.0f, 0.86f, 0.64f) * strength * 0.85f);
        _fx.Parameters["LampCount"].SetValue((float)n);
        for (; n < kLamps; n++) (_lamps[n], _lampColours[n]) = (new Vector4(0, -1000, 0, 1), Vector4.Zero);
        _fx.Parameters["Lamps"].SetValue(_lamps);
        _fx.Parameters["LampColours"].SetValue(_lampColours);
    }

    // ---- who stands in it: their pictures on one sheet

    private void Sheet(IReadOnlyList<ClassicCard> cards, ClassicStage stage)
    {
        int top = stage.RoomTop;
        const int gap = 6;
        Array.Clear(_sheetPoints);
        _cardCount = 0;
        int x = gap, y = gap, row = 0;
        if (_cards.Length < cards.Count * 4) Array.Resize(ref _cards, cards.Count * 8);
        foreach (var card in cards)
        {
            if (card.Width + 2 * gap > kSheet) continue;
            if (x + card.Width + gap > kSheet) (x, y, row) = (gap, y + row + gap, 0);
            if (y + card.Height + gap > kSheet) break;
            for (int j = 0; j < card.Height; j++) Array.Copy(card.Pixels, j * card.Width, _sheetPoints, (y + j) * kSheet + x, card.Width);
            float mid = card.X + card.Width / 2f, line = card.FootZ - top;
            bool roof = stage.Roofed && (mid < 24 || mid > stage.RoomWidth - 24 || line < 30 || line > stage.RoomHeight - 22);
            var foot = _side ? new Vector3(card.X + _viewX, stage.RoomHeight - line, stage.Along + card.Deep) : new Vector3(card.X + _viewX, roof ? 1 : card.Up > 0 ? 10 + card.Up : 0, line + _viewZ);
            // (what hangs under his line is before him)
            float under = _side ? 0 : Math.Max(0, -card.Rise), kind = card.Lies ? 2 : card.Burns ? 1 : 0;
            for (int i = 0; i < 4; i++)
            {
                int r = i & 1, d = i >> 1;
                _cards[_cardCount * 4 + i] = new CardCorner { Foot = foot, Point = new Vector2(x + r * card.Width, y + d * card.Height), Corner = new Vector4(r * card.Width, card.Rise + (1 - d) * card.Height, under, kind) };
            }
            _cardCount++;
            x += card.Width + gap;
            row = Math.Max(row, card.Height);
        }
        int lines = Math.Min(kSheet, y + row + gap);
        for (int i = 0; i < 8; i++) _gd.Textures[i] = null;
        _sheet.SetData(0, new Rectangle(0, 0, kSheet, lines), _sheetPoints, 0, kSheet * lines);
        if (_cardIndices.Length < _cardCount * 6)
        {
            _cardIndices = new short[Math.Max(_cardCount, 64) * 6];
            for (int i = 0; i < _cardIndices.Length / 6; i++)
                (_cardIndices[i * 6], _cardIndices[i * 6 + 1], _cardIndices[i * 6 + 2], _cardIndices[i * 6 + 3], _cardIndices[i * 6 + 4], _cardIndices[i * 6 + 5]) =
                    ((short)(i * 4), (short)(i * 4 + 1), (short)(i * 4 + 2), (short)(i * 4 + 2), (short)(i * 4 + 1), (short)(i * 4 + 3));
        }
    }

    private void Cards(string technique)
    {
        if (_cardCount == 0) return;
        _fx.Parameters["Sheet"].SetValue(_sheet);
        _fx.Parameters["PictureSize"].SetValue(new Vector2(kSheet, kSheet));
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        _gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _cards, 0, _cardCount * 4, _cardIndices, 0, _cardCount * 2);
    }

    // ---- the grain of everything: soft hills and the way they lean, and small cells; the same at its two ends

    private Texture2D MakeGrain()
    {
        const int n = 256;
        var hills = new float[n * n];
        float Hill(int x, int y, int cells, int what)
        {
            float fx = x * cells / (float)n, fy = y * cells / (float)n;
            int i = (int)fx, j = (int)fy;
            float tx = fx - i, ty = fy - j;
            tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
            float P(int a, int b) => (Triforge.Classic.Paint.Chance((a % cells + cells) % cells, (b % cells + cells) % cells, what) & 0xFFFF) / 65535f;
            float u = P(i, j) + (P(i + 1, j) - P(i, j)) * tx, d = P(i, j + 1) + (P(i + 1, j + 1) - P(i, j + 1)) * tx;
            return u + (d - u) * ty;
        }
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                hills[y * n + x] = Hill(x, y, 8, 301) * 0.42f + Hill(x, y, 18, 302) * 0.28f + Hill(x, y, 40, 303) * 0.18f + Hill(x, y, 86, 304) * 0.12f;
        const int cells = 26;
        float Cell(int x, int y)
        {
            float fx = x * cells / (float)n, fy = y * cells / (float)n, best = 9;
            int i = (int)fx, j = (int)fy;
            for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                {
                    uint h = Triforge.Classic.Paint.Chance(((i + a) % cells + cells) % cells, ((j + b) % cells + cells) % cells, 305);
                    float dx = i + a + 0.15f + (h & 255) / 255f * 0.7f - fx, dy = j + b + 0.15f + (h >> 8 & 255) / 255f * 0.7f - fy;
                    best = Math.Min(best, dx * dx + dy * dy);
                }
            return Math.Clamp(1.12f - MathF.Sqrt(best) * 1.25f, 0, 1);
        }
        var level = new Vector4[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float At(int a, int b) => hills[(b & n - 1) * n + (a & n - 1)];
                float v = Math.Clamp((At(x, y) - 0.5f) * 1.9f + 0.5f, 0, 1);
                level[y * n + x] = new Vector4(v, Math.Clamp(0.5f + (At(x - 1, y) - At(x + 1, y)) * 7, 0, 1), Math.Clamp(0.5f + (At(x, y - 1) - At(x, y + 1)) * 7, 0, 1), Cell(x, y));
            }
        var texture = new Texture2D(_gd, n, n, true, SurfaceFormat.Color);
        for (int size = n, l = 0; ; l++)
        {
            var points = new Color[size * size];
            for (int i = 0; i < points.Length; i++) points[i] = new Color(level[i]);
            texture.SetData(l, null, points, 0, points.Length);
            if (size == 1) break;
            int half = size / 2;
            var next = new Vector4[half * half];
            for (int y = 0; y < half; y++)
                for (int x = 0; x < half; x++)
                    next[y * half + x] = (level[y * 2 * size + x * 2] + level[y * 2 * size + x * 2 + 1] + level[(y * 2 + 1) * size + x * 2] + level[(y * 2 + 1) * size + x * 2 + 1]) / 4;
            (level, size) = (next, half);
        }
        return texture;
    }

    public void Dispose()
    {
        foreach (var made in _made.Values) made.Dispose();
        _made.Clear();
        foreach (var shown in _sheets.Values) shown.Dispose();
        _sheets.Clear();
        foreach (var t in new Texture2D[] { _grain, _sheet, _shadows, _still, _scene, _mirror, _half, _halfWork, _glow, _glowWork, _last }) t?.Dispose();
    }
}
