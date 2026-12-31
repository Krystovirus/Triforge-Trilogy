using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Presentation;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.View3D;

/// <summary>
/// The 3D view (a trial: --TF_3D=1): the world the game has in its memory, built and lit in three dimensions. The program
/// calls <see cref="Read"/> once the game's own picture is made, and <see cref="Draw"/> in place of showing that picture;
/// the HUD, the texts and the menus are the game's, laid over it. Anything that goes wrong and the flat picture is back.
/// </summary>
internal sealed class Scene3D : WorldView
{
    private readonly Stage _s;
    private readonly Part[] _parts;
    private readonly Finish _finish = new();
    private int _shapeMade = -1;
    private bool _failed, _ready;

    public Scene3D(GraphicsDevice gd, ContentManager content)
    {
        _s = new Stage(gd, content);
        // in the order they read, prepare and draw
        _parts = new Part[] { new Skin(), _s.Solid, _s.Models, _s.Cast, _s.Lamps, new Water() };
        _s.Has(_parts);
        OamOwners.ModsTrack = true;   // (whose each sprite piece is: Cast)
    }

    /// <inheritdoc/>
    public override bool Shows => !_failed && GameHost.PortAdditions && HdScene.InWorld() && ZeldaRtl.Env.ppu.mode == 1;

    /// <inheritdoc/>
    public override void Read(uint frame)
    {
        _ready = false;
        long t = Profiler.Begin();
        try
        {
            _s.Seconds = frame / 60f;
            _s.Frame = frame;
            _s.Ground.Read();
            if (_s.Ground.ShapeVersion != _shapeMade)
            {
                _shapeMade = _s.Ground.ShapeVersion;
                _s.Shape.Build(_s.Ground);
            }
            foreach (var part in _parts) part.Read(_s);
            _ready = _s.Shape.Solid.Count != 0;
        }
        catch (Exception ex) { Fail("read", ex); }
        Profiler.End("3D: the world read", t);
    }

    /// <inheritdoc/>
    public override bool Draw(RenderTarget2D output, Rectangle dest, int lines)
    {
        if (!_ready)
            return false;
        try
        {
            // Drawn larger and brought down: smooth edges (a multisampled target of this library holds no more than 8 bits).
            float more = Math.Clamp(2600f / dest.Width, 1, 2);
            (_s.Width, _s.Height) = ((int)(dest.Width * more), (int)(dest.Height * more));
            var gd = _s.Gd;
            for (int i = 0; i < 4; i++) gd.Textures[i] = null;   // (none of ours still bound while it is filled)
            _s.Target(ref _s.Scene, _s.Width, _s.Height, SurfaceFormat.HalfVector4, DepthFormat.Depth24);
            _s.Eye.Look(_s, lines);
            foreach (var part in _parts) part.Prepare(_s);

            gd.SetRenderTarget(_s.Scene);
            gd.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, new Vector4(0, 0, 0, _s.Eye.Away), 1, 0);
            foreach (Layer layer in Enum.GetValues<Layer>())
                foreach (var part in _parts)
                {
                    _s.For(layer);
                    part.Draw(_s, layer);
                }
            _finish.Run(_s, output, dest);
            return true;
        }
        catch (Exception ex)
        {
            Fail("drawn", ex);
            WindowPicture.Set(_s.Gd, output);
            return false;
        }
    }

    private void Fail(string what, Exception ex)
    {
        _failed = true;
        _ready = false;
        GameLog.Log($"[3D] stopped as the world was {what}: {ex}");
    }
}
