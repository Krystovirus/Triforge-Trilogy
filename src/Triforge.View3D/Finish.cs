using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation;
using Triforge.ZeldaGame;

namespace Triforge.View3D;

/// <summary>The 3D view: the finished picture made of the scene: the light in the air, the glow of what is bright, what is out of focus, the film's colors, the game's fades (Finish3D.fx).</summary>
internal sealed class Finish
{
    private Effect _fx;
    private RenderTarget2D _half, _halfWork, _glow, _glowWork, _air, _airWork;

    public void Run(Stage s, RenderTarget2D output, Rectangle dest)
    {
        _fx ??= s.Load("Finish3D");
        var ppu = ZeldaRtl.Env.ppu;
        int w = s.Width, h = s.Height;
        s.Target(ref _half, w / 2, h / 2);
        s.Target(ref _halfWork, w / 2, h / 2);
        s.Target(ref _glow, w / 4, h / 4);
        s.Target(ref _glowWork, w / 4, h / 4);
        s.Fill(_fx, s.Scene);
        s.Pass(_fx, "Blur", s.Scene, _half, Vector2.UnitX);
        s.Pass(_fx, "Blur", _half, _halfWork, Vector2.UnitY);
        s.Pass(_fx, "Blur", _halfWork, _half, Vector2.UnitX);
        s.Pass(_fx, "BrightParts", _half, _glow);
        for (int i = 0; i < 4; i++)
        {
            s.Pass(_fx, "Blur", _glow, _glowWork, Vector2.UnitX * (1 + i * 0.8f));
            s.Pass(_fx, "Blur", _glowWork, _glow, Vector2.UnitY * (1 + i * 0.8f));
        }
        // the light seen in the air itself: lamps' halos, the sun between the trees
        s.Target(ref _air, w / 4, h / 4);
        s.Target(ref _airWork, w / 4, h / 4);
        s.Pass(_fx, "Air", s.Scene, _air);
        s.Pass(_fx, "Blur", _air, _airWork, Vector2.UnitX);
        s.Pass(_fx, "Blur", _airWork, _air, Vector2.UnitY);
        var p = _fx.Parameters;
        p["AirLight"]?.SetValue(_air);
        p["Soft"]?.SetValue(_half);
        p["Glow"]?.SetValue(_glow);
        p["Focus"]?.SetValue(s.Eye.Away);
        p["FocusRange"]?.SetValue(s.Eye.Lines * 0.34f);
        p["Fade"]?.SetValue(ppu.forcedBlank ? 0 : ppu.brightness / 15f);
        WindowPicture.Set(s.Gd, output);
        s.Gd.Clear(Color.Black);
        var was = s.Gd.Viewport;
        s.Gd.Viewport = new Viewport(dest);
        s.Pass(_fx, "Final", s.Scene, null);
        s.Gd.Viewport = was;
    }
}
