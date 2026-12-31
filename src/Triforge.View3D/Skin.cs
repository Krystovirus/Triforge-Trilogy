using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.View3D;

/// <summary>The 3D view: the ground's picture as the texture of its surface, which gives it its relief (Skin3D.fxh,
/// in every effect that shows some of it).</summary>
internal sealed class Skin : Part
{
    private int _pixels = -1, _shape = -1;
    private readonly uint[] _cut = new uint[Ground.Width * Ground.Height];

    public override void Prepare(Stage s)
    {
        if (_pixels == s.Ground.PixelVersion && _shape == s.Shape.Version) return;
        (_pixels, _shape) = (s.Ground.PixelVersion, s.Shape.Version);
        var (g, rows, from) = (s.Ground, s.Ground.Changed, s.Shape.From);
        s.GroundPicture ??= new Texture2D(s.Gd, Ground.Width, rows.Length * 8 + Ground.Height);
        // the things' own pictures (Shape.CutOut)
        for (int i = 0; i < _cut.Length; i++) _cut[i] = from[i] < 0 ? g.Pixels[i] : g.Pixels[from[i]];
        s.GroundPicture.SetData(0, new Rectangle(0, Shape.CutRow, Ground.Width, Ground.Height), _cut, 0, _cut.Length);
        for (int y = 0; y < rows.Length; y++)
        {
            int first = y;
            while (y < rows.Length && rows[y]) rows[y++] = false;
            if (y > first)
                s.GroundPicture.SetData(0, new Rectangle(0, first * 8, Ground.Width, (y - first) * 8), g.Pixels, first * 8 * Ground.Width, (y - first) * 8 * Ground.Width);
        }
    }
}
