using System;
using System.Collections.Generic;

namespace Triforge.View3D;

/// <summary>The 3D view: what was built outside: houses, the castle, towers, gates.</summary>
internal static class Houses
{
    /// <summary>Takes its tiles (<see cref="Shape.Stand"/>) of those nobody has yet.</summary>
    public static void Find(Shape shape, Ground g)
    {
        foreach (var p in shape.Patches(g, t => Shape.Stands(g.Kind[t]) && !Flora.Alone(g.Kind[t])))
        {
            int w = p.X1 - p.X0, h = p.Y1 - p.Y0, holes = 0, trees = 0;
            foreach (int t in p.Tiles)
            {
                if (g.Holes(t)) holes++;
                if (g.Kind[t] == 0x27) trees++;
            }
            if (trees * 4 <= p.Tiles.Count && holes * 8 < p.Tiles.Count && w >= 8 && h >= 8 && p.Tiles.Count * 10 > w * h * 6)
                shape.Stand(g, p, What.HouseWall, Form.House);
        }
    }
}
