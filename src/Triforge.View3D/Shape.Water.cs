using Microsoft.Xna.Framework;
using static Triforge.View3D.Ground;

namespace Triforge.View3D;

internal sealed partial class Shape
{
    // The water's surfaces, over the beds the room or the land has made (WaterTop: how high it stands on each tile).
    private void Waters(Ground g)
    {
        _into = Clear;
        for (int t = 0; t < Ground.Tiles; t++)
        {
            float y = WaterTop[t];
            if (float.IsNaN(y)) continue;
            float x = t % Columns * 8, row = t / Columns * 8, z = Indoors ? row : row + y * Slant;
            Face(new(x, y, z), new(x + 8, y, z), new(x, y, z + 8), new(x + 8, y, z + 8), new(x, row), new(8, 0), new(0, 8), Vector3.Up, Look(Matter.Water));
        }
        _into = Solid;
    }
}
