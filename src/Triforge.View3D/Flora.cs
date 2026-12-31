using System;
using System.Collections.Generic;

namespace Triforge.View3D;

/// <summary>The 3D view: what grows and stands: trees, bushes, hedges, forests.</summary>
internal static class Flora
{
    internal static bool Alone(byte k) => k is >= 0x50 and <= 0x57;

    /// <summary>Takes its tiles (<see cref="Shape.Stand"/>) of those nobody has yet.</summary>
    public static void Find(Shape shape, Ground g)
    {
        foreach (var p in shape.Patches(g, t => Alone(g.Kind[t]), (a, b) => g.Kind[a] == g.Kind[b] && g.BlockOf(a) == g.BlockOf(b)))
            shape.Stand(g, p, g.What[p.Tiles[0]], Form.Round);
        foreach (var p in shape.Patches(g, t => Shape.Stands(g.Kind[t])))
        {
            int w = p.X1 - p.X0, h = p.Y1 - p.Y0, holes = 0, trees = 0;
            foreach (int t in p.Tiles)
            {
                if (g.Holes(t)) holes++;
                if (g.Kind[t] == 0x27) trees++;
            }
            bool round = w <= 12 && h <= 14 && (holes * 12 > p.Tiles.Count || w <= 4 && h <= 5);
            shape.Stand(g, p, What.Tree, round ? Form.Round : trees * 4 > p.Tiles.Count ? Form.Mass : Form.Low);
        }
    }
}
