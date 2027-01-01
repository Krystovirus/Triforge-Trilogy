using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.View3D;

/// <summary>What the parts of the 3D view share: the world as it was read, and the picture being made.</summary>
internal sealed class Stage
{
    public readonly GraphicsDevice Gd;
    public readonly ContentManager Content;
    /// <summary>The world as it was read, and the shape made of it: the same two, filled anew in place (<see cref="Shape.Version"/>
    /// tells when the shape is another).</summary>
    public readonly Ground Ground = new();
    public readonly Shape Shape = new();
    public readonly Cast Cast = new();
    public readonly Lamps Lamps = new();
    public readonly Solid Solid = new();
    public readonly Models Models = new();
    /// <summary>From where it is seen.</summary>
    public readonly Eye Eye = new();

    /// <summary>The game's frame, and the time in seconds for what moves by itself (never the clock's: a film of the game comes out the same).</summary>
    public uint Frame;
    public float Seconds;
    /// <summary>How many pixels the wind bends what is light (x east, y south).</summary>
    public Vector2 Wind = new(2.2f, 0.8f);
    /// <summary>The scene's size in pixels (larger than the window's part where it is brought down after).</summary>
    public int Width, Height;
    /// <summary>The scene: light as it is (more than 1 where it is bright), A how far from the eye. Its part of the window is made of it.</summary>
    public RenderTarget2D Scene;
    /// <summary>The ground's picture (<see cref="Ground.Pixels"/>) and the heights (<see cref="Lamps"/>) as textures.</summary>
    public Texture2D GroundPicture, Heights;

    private readonly List<Part> _parts = new();
    private readonly VertexPositionTexture[] _flat =
    {
        new(new(-1, 1, 0), new(0, 0)), new(new(1, 1, 0), new(1, 0)), new(new(-1, -1, 0), new(0, 1)), new(new(1, -1, 0), new(1, 1)),
    };

    /// <summary>What is see-through over the scene: colors with their alpha multiplied in, the distance (A) of what is behind kept.</summary>
    public static readonly BlendState Over = new()
    {
        ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.InverseSourceAlpha, AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.One,
        ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue,
    };
    public Stage(GraphicsDevice gd, ContentManager content) => (Gd, Content) = (gd, content);

    internal void Has(IEnumerable<Part> parts) => _parts.AddRange(parts);

    public Effect Load(string name) => Content.Load<Effect>("Shaders/" + name);

    /// <summary>What every effect of the view knows (Common3D.fxh), and what each part gives to all of them (the lights...).</summary>
    public void Fill(Effect fx, Texture2D picture)
    {
        var p = fx.Parameters;
        p["ViewProjection"]?.SetValue(Eye.ViewProjection);
        p["EyeAt"]?.SetValue(Eye.Position);
        p["CameraUp"]?.SetValue(Eye.Up);
        p["CameraRight"]?.SetValue(Eye.Right);
        p["WorldSize"]?.SetValue(new Vector2(Ground.Width, Ground.Height));
        p["Origin"]?.SetValue(new Vector2(Ground.Left & 1023, Ground.Top & 1023));
        p["Rays"]?.SetValue(new Vector2(Eye.Projection.M11 == 0 ? 1 : 1 / Eye.Projection.M11, Eye.Projection.M22 == 0 ? 1 : 1 / Eye.Projection.M22));
        p["Time"]?.SetValue(Seconds);
        p["Wind"]?.SetValue(Wind);
        p["HeightMap"]?.SetValue(Heights);
        p["Picture"]?.SetValue(picture);
        if (picture != null)
            p["PictureSize"]?.SetValue(new Vector2(picture.Width, picture.Height));
        foreach (var part in _parts)
            part.Set(this, p);
    }

    /// <summary>One technique of an effect over a whole target (null: the one set), what it reads given as Picture.</summary>
    public void Pass(Effect fx, string technique, Texture2D from, RenderTarget2D into, Vector2 way = default)
    {
        if (into != null) Gd.SetRenderTarget(into);
        Gd.BlendState = BlendState.Opaque;
        Gd.DepthStencilState = DepthStencilState.None;
        Gd.RasterizerState = RasterizerState.CullNone;
        fx.Parameters["Picture"]?.SetValue(from);
        if (from != null)
            fx.Parameters["Texel"]?.SetValue(new Vector2(1f / from.Width, 1f / from.Height));
        fx.Parameters["Way"]?.SetValue(way);
        fx.CurrentTechnique = fx.Techniques[technique];
        fx.CurrentTechnique.Passes[0].Apply();
        Gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, _flat, 0, 2);
    }

    /// <summary>How the scene's layers are drawn.</summary>
    public void For(Layer layer)
    {
        Gd.BlendState = layer switch { Layer.Clear => Over, _ => BlendState.Opaque };
        Gd.DepthStencilState = layer is Layer.Solid or Layer.Cards ? DepthStencilState.Default : DepthStencilState.DepthRead;
        Gd.RasterizerState = RasterizerState.CullNone;
    }

    /// <summary>A target of that size, made again when it changes.</summary>
    public void Target(ref RenderTarget2D rt, int w, int h, SurfaceFormat format = SurfaceFormat.HalfVector4, DepthFormat depth = DepthFormat.None)
    {
        if (rt != null && rt.Width == w && rt.Height == h) return;
        rt?.Dispose();
        rt = new RenderTarget2D(Gd, w, h, false, format, depth, 0, RenderTargetUsage.PreserveContents);
    }
}

/// <summary>When a part draws: what is solid, then who stands in it, then what one sees through.</summary>
internal enum Layer { Solid, Cards, Clear }

/// <summary>A part of the 3D view: its own file, its own effect, its own buffers.</summary>
internal abstract class Part
{
    /// <summary>After the game drew its picture: what the part needs of the game's memory is read here, and only here.</summary>
    public virtual void Read(Stage s) { }
    /// <summary>Before the scene: buffers filled, targets of its own drawn.</summary>
    public virtual void Prepare(Stage s) { }
    /// <summary>What it gives to every effect (each parameter may be missing there: ?.SetValue).</summary>
    public virtual void Set(Stage s, EffectParameterCollection p) { }
    /// <summary>Its share of the scene, layer by layer. The scene is the target, with its depth.</summary>
    public virtual void Draw(Stage s, Layer layer) { }
}
