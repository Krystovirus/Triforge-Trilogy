using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.View3D;

/// <summary>
/// The 3D view: from where the world is seen. The game's own camera is followed: the middle of its picture is the middle
/// of this one, and about as much of the world shows.
/// </summary>
internal sealed class Eye
{
    /// <summary>How far down it looks, and how wide (radians: 53 and 29 degrees).</summary>
    public float Pitch = 0.92f, FieldOfView = 0.50f;

    public Vector3 Position, Target, Up, Back, Right = Vector3.UnitX;
    public Matrix View, Projection, ViewProjection;
    /// <summary>From the eye to what it looks at, and the lines of the game's picture.</summary>
    public float Away;
    public int Lines = 224;

    private float _land;
    private int _place = -1;

    public void Look(Stage s, int lines)
    {
        var ppu = ZeldaRtl.Env.ppu;
        var g = s.Ground;
        Lines = lines;
        float cx = Ram.BG2HOFS_copy2 + MotionSmoothing.CamDX + ppu.viewShiftX + 128 - g.Left;
        float cy = Ram.BG2VOFS_copy2 + MotionSmoothing.CamDY - ppu.viewShiftY + lines / 2f - g.Top;
        // Outdoors it stands on the land where Link is, and follows his climbs gently.
        float land = g.Indoors ? 0 : s.Shape.FloorAt(Ram.link_x_coord - g.Left + 8, Ram.link_y_coord - g.Top + 20);
        _land = _place != g.Place || Math.Abs(land - _land) > 90 ? land : _land + (land - _land) * 0.12f;
        _place = g.Place;
        Target = new Vector3(cx, _land, cy + 4 + (g.Indoors ? 0 : _land * Shape.Slant));
        Away = lines * 0.5f * MathF.Sin(Pitch) / MathF.Tan(FieldOfView / 2) * 0.98f;
        Back = new Vector3(0, MathF.Sin(Pitch), MathF.Cos(Pitch));
        Position = Target + Back * Away;
        Up = new Vector3(0, MathF.Cos(Pitch), -MathF.Sin(Pitch));
        View = Matrix.CreateLookAt(Position, Target, Up);
        Projection = Matrix.CreatePerspectiveFieldOfView(FieldOfView, s.Width / (float)s.Height, 60, 1600);
        ViewProjection = View * Projection;
    }
}
