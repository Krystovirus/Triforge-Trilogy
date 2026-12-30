using System;
using System.Numerics;
using Triforge.Snes;

namespace Triforge.Api;

/// <summary>
/// How <see cref="GraphicsRegistry.DrawWorld(ModImage, int, double, double, PictureStyle)"/> draws a picture: see-through, as light, turned,
/// resized, tinted. A picture drawn with one shows its half-transparent pixels as they are too (soft edges, smoke, a glow), which
/// the other ways of drawing do not. Keep one and change it from frame to frame, or make another from it (<c>style with { Angle = 90 }</c>).
/// </summary>
public sealed record PictureStyle
{
    /// <summary>How much of it is seen: 0 (nothing) to 1 (all, the default).</summary>
    public double Opacity { get; set; } = 1;
    /// <summary>
    /// Its colors are added to what is under it, as light does (a flame, a spark, magic): black adds nothing, and what is bright
    /// under it gets brighter.
    /// </summary>
    public bool Adds { get; set; }
    /// <summary>Turned by so many degrees, clockwise.</summary>
    public double Angle { get; set; }
    /// <summary>Its size: 1 as it is, 2 twice as wide and as high, 0.5 half. The game's pixels stay whole.</summary>
    public double Scale { get; set; } = 1;
    /// <summary>Its width alone, multiplied by <see cref="Scale"/> (a picture stretched, a coin that spins).</summary>
    public double ScaleX { get; set; } = 1;
    /// <summary>Its height alone, multiplied by <see cref="Scale"/>.</summary>
    public double ScaleY { get; set; } = 1;
    /// <summary>The point it is turned and resized around, which stays where it is: pixels from its left. Null: its middle.</summary>
    public double? PivotX { get; set; }
    /// <summary>The same from its top. Null: its middle (its height: a thing that grows from the ground).</summary>
    public double? PivotY { get; set; }
    /// <summary>
    /// Where it stands, in pixels of the screen under the place it is drawn at: what stands lower on the screen is in front of it, what stands
    /// higher is behind. A thing in the air stands on the ground under it (a leap, a bird: its height and the picture's), the parts of one body can
    /// stand one before the other. Its size and turn do not change it. Null: at the picture's bottom, resized with it.
    /// </summary>
    public double? FootY { get; set; }
    /// <summary>
    /// It stands among the game's sprites too (Link, people, enemies): in front of those whose feet are above its foot, behind those below, as
    /// <see cref="GraphicsRegistry.DrawWorldStanding"/>. False: the foot counts among the mods' pictures only.
    /// </summary>
    public bool Stands { get; set; }
    /// <summary>Its colors multiplied by this one (0xAABBGGRR, alpha left out): white, the default, leaves them as they are.</summary>
    public uint Tint { get; set; } = 0xffffffff;
    /// <summary>0-3 as the game's sprites: 2 in front of most scenery (the default), 3 of all of it, 0-1 behind some walls and roofs.</summary>
    public int Priority { get; set; } = 2;
    /// <summary>In front of the game's own sprites, Link included, where both are.</summary>
    public bool InFront { get; set; }
    /// <summary>
    /// The rain, the mist and a dark room's darkness cover it, as they do Link and most of the game's creatures. False (the default): it keeps its
    /// own colors under them, as a light does. A look (<see cref="ILook"/>) follows the game's picture it stands for, without this. What is half
    /// transparent of a picture keeps its colors in any case.
    /// </summary>
    public bool Blended { get; set; }
    /// <summary>Mirrored from left to right, before it is turned.</summary>
    public bool FlipX { get; set; }
    /// <summary>Mirrored from top to bottom, before it is turned.</summary>
    public bool FlipY { get; set; }
    /// <summary>Drawn lighter, as a sprite that is hit.</summary>
    public bool Flash { get; set; }

    // The PPU's, for a picture of this size at a place with that part of a pixel; null: nothing of it is seen.
    internal Ppu.ExtStyle For(int width, int height, double partX, double partY)
    {
        double x = Scale * ScaleX, y = Scale * ScaleY;
        if (!(Opacity > 0 && x > 0 && y > 0))
            return null;
        // (a whole turn is none: 360 degrees must give the picture as it is, to the pixel)
        double angle = Math.IEEERemainder(Angle, 360) * Math.PI / 180;
        var tint = (Tint & 0xffffff) == 0xffffff ? Vector3.One : new Vector3(Tint & 0xff, Tint >> 8 & 0xff, Tint >> 16 & 0xff) / 255f;
        var style = new Ppu.ExtStyle(width, height, (float)Math.Min(Opacity, 1), Adds, tint, (float)(PivotX ?? width / 2.0), (float)(PivotY ?? height / 2.0),
            (float)angle, (float)x, (float)y, (float)partX, (float)partY);
        return style.Right > style.Left ? style : null;
    }
}
