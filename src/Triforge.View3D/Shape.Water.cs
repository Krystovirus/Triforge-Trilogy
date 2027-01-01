using System;
using Microsoft.Xna.Framework;
using static Triforge.View3D.Ground;

namespace Triforge.View3D;

internal sealed partial class Shape
{
    // The water's surfaces, over the beds the room or the land has made (WaterTop: how high it stands on each tile).
    private void Waters(Ground g)
    {
        _into = Clear;
        // (a corner is as high as the water on the tiles around it is: no gap where one of them lies lower)
        float High(int cx, int cy, float own)
        {
            float sum = 0;
            int n = 0;
            for (int k = 0; k < 4; k++)
            {
                int tx = cx - (k & 1), ty = cy - (k >> 1);
                if (!Inside(tx, ty) || float.IsNaN(WaterTop[At(tx, ty)]) || Math.Abs(WaterTop[At(tx, ty)] - own) > 12) continue;
                sum += WaterTop[At(tx, ty)];
                n++;
            }
            return n == 0 ? own : sum / n;
        }
        Vector3 Corner(int cx, int cy, float own)
        {
            float y = High(cx, cy, own);
            return new(cx * 8, y, cy * 8 + (Indoors ? 0 : y * Slant));
        }
        for (int t = 0; t < Ground.Tiles; t++)
        {
            float y = WaterTop[t];
            if (float.IsNaN(y)) continue;
            int x = t % Columns, row = t / Columns;
            Face(Corner(x, row, y), Corner(x + 1, row, y), Corner(x, row + 1, y), Corner(x + 1, row + 1, y), new(x * 8, row * 8), new(8, 0), new(0, 8), Vector3.Up, Look(Matter.Water));
        }
        _into = Solid;
    }
}
