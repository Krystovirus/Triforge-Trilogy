using System;
using System.Collections.Generic;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// The mods' pictures see-through, turned, resized (PictureStyle), and their particles.
public sealed partial class GraphicsRegistry
{
    private readonly List<ParticleSystem> s_particles = new();

    /// <summary>
    /// Draws a frame of a picture with its top left corner at a world position, in a style: see-through, as light, turned, resized,
    /// tinted (<see cref="PictureStyle"/>). It is turned and resized around its middle unless the style says otherwise, so its place
    /// stays that of the picture as it is. As the others, it lasts one game frame.
    /// <code>
    /// // the arrow of the HUD over Link, half seen, twice its size, turning
    /// int turn = 0;
    /// Game.Events.Frame.Ended.Subscribe(_ => Game.Graphics.DrawWorld(Game.Items.ArrowIcon, 0, Game.Link.X, Game.Link.Y - 24,
    ///     new PictureStyle { Opacity = 0.5, Scale = 2, Angle = turn++ }));
    /// </code>
    /// </summary>
    public void DrawWorld(ModImage image, int frame, double x, double y, PictureStyle style) =>
        DrawStyled(image, frame, x - Triforge.ZeldaGame.FarObjects.ViewX, y - Triforge.ZeldaGame.FarObjects.ViewY, style);

    /// <summary>The same at a position on the screen (0, 0 = top left of the game's view).</summary>
    public void DrawScreen(ModImage image, int frame, double x, double y, PictureStyle style) => DrawStyled(image, frame, x, y, style);

    /// <summary>
    /// Particles: many small pictures that appear, move and go by themselves, for smoke, sparks, magic, dust or leaves. The system is
    /// there until <see cref="ParticleSystem.Remove"/>: make one of each kind when the mod loads.
    /// <code>
    /// // sparks that rise from a point of the world
    /// var sparks = Game.Graphics.AddParticles(new ModImage(2, 2, new uint[] { 0xff40c0ff, 0xff40c0ff, 0xff40c0ff, 0xff40c0ff }));
    /// (sparks.X, sparks.Y, sparks.Rate, sparks.Spread, sparks.PullY, sparks.Adds) = (660, 2136, 20, 60, -15, true);
    /// </code>
    /// </summary>
    public ParticleSystem AddParticles(ModImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var system = new ParticleSystem(image);
        s_particles.Add(system);
        return system;
    }

    internal void Remove(ParticleSystem system) => s_particles.Remove(system);

    // Those of every mod, moved by a frame and drawn while the world is shown.
    internal void RunParticles()
    {
        if (s_particles.Count == 0 || !IsHudShown)
            return;
        bool stands = main_module_index == 0x0e;
        foreach (var system in s_particles.ToArray())   // (one may be taken away by a mod's function)
            system.Frame(stands);
    }

    internal void DrawStyled(ModImage image, int frame, double x, double y, PictureStyle style, int id = 0)
    {
        if (image == null || !double.IsFinite(x) || !double.IsFinite(y))
            return;
        style ??= new PictureStyle();
        int w = image.FrameWidth, h = image.FrameHeight;
        double wholeX = Math.Floor(x), wholeY = Math.Floor(y);
        if (Math.Abs(wholeX) > 0x10000 || Math.Abs(wholeY) > 0x10000 || style.For(w, h, x - wholeX, y - wholeY) is not { } how)
            return;
        int left = (int)wholeX, top = (int)wholeY;
        // (off the picture, the wide one and what motion smoothing moves counted: not kept)
        const int kPast = 32;
        var ppu = Triforge.ZeldaGame.ZeldaRtl.Env.ppu;
        int side = ppu.roomSide + (ppu.Grown ? ppu.extraLeftRight : 0);   // (its wide camera's shift with it)
        if (left + how.Right < -side - kPast || left + how.Left > 256 + side + kPast
            || top + how.Bottom < -ppu.moreRows - kPast - 16 || top + how.Top > ppu.roomLines + kPast + 16)
            return;
        image.FrameOrigin(frame, out int sx, out int sy);
        // its foot among the others': where the style says, or the picture's bottom once resized
        int foot = style.FootY is { } own ? (int)Math.Round(Math.Clamp(y + own, -0x10000, 0x10000)) : top + (int)Math.Round(how.PivotY + (h - how.PivotY) * how.ScaleY);
        s_queue.Add((foot, s_queue.Count, new Ppu.ExtObj
        {
            Image = image.Pixels, SrcX = sx, SrcY = sy, Width = w, Height = h, X = left, Y = top,
            Priority = (byte)Math.Clamp(style.Priority, 0, 3), HFlip = style.FlipX, VFlip = style.FlipY, Flash = style.Flash,
            Front = style.InFront, Style = how, Id = id, Blended = style.Blended || LookRunner.Blended,
            FrontRects = style.Stands && !style.InFront
                ? SpritesBehind(left + how.Left, top + how.Top, how.Right - how.Left, how.Bottom - how.Top, foot + Triforge.ZeldaGame.FarObjects.ViewY) : null,
        }));
    }
}
