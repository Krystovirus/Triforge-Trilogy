using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using static Triforge.View3D.Ground;

namespace Triforge.View3D;

internal sealed partial class Shape
{
    /// <summary>The models that stand in it (<see cref="Put"/>).</summary>
    public readonly List<(Model Model, Standing At)> Models = new();
    /// <summary>The things' own pictures, cut out of the ground's (<see cref="CutOut"/>): the pixel each one takes its color from
    /// (-1: no thing there). They lie in the fifth picture of the ground's texture: <see cref="CutRow"/> rows below the first.</summary>
    public readonly int[] From = new int[Width * Height];
    public const int CutRow = Height * 4;

    /// <summary>The picture of the ground on a tile, whatever stands on it: its top left in the ground's texture.</summary>
    public Vector2 FloorPicture(int tile)
    {
        if (Owner[tile] == 0) return new(tile % Columns * 8, tile / Columns * 8);
        int from = FloorUnder[tile] >= 0 ? FloorUnder[tile] : tile;
        return new(from % Columns * 8, BareRow + from / Columns * 8);
    }

    // The model there is for such a thing, set in its place: the light stops at it too. False: there is none.
    private bool OfAModel(Thing t)
    {
        if (Model.Of(t.What.ToString()) is not { } m) return false;
        Put(m, t);
        return true;
    }

    /// <summary>A model set where that thing stands. Its corners that name a pixel of the thing's picture (<see cref="ModelCorner.Pick"/>)
    /// are of that color; the others show the picture as the game's slanted view sees the world (<see cref="Seen"/>).</summary>
    public void Put(Model m, Thing thing)
    {
        var at = thing.Foot;
        Models.Add((m, new Standing
        {
            X = new(1, 0, 0, at.X), Y = new(0, 1, 0, at.Y), Z = new(0, 0, 1, at.Z),
            Shown = new(0, CutRow + thing.Flat * Slant, 1, Slant), Own = new(thing.X, CutRow + thing.Y),
        }));
        foreach (var p in m.Tops) Stamp(at.X + p.X, at.Z + p.Z, at.Z + p.Z + 0.1f, at.Y + p.Y);
    }

    // The things' pictures by themselves: a pixel that is the floor's (or a hole) takes the color of the nearest that is the
    // thing's, so that whatever lies on a model's edge is of its color.
    private void CutOut(Ground g)
    {
        Array.Fill(From, -1);
        var at = new List<int>();
        foreach (var t in Things)
        {
            at.Clear();
            int own = 0;
            foreach (int tile in t.Tiles)
            {
                int first = tile / Columns * 8 * Width + tile % Columns * 8, floor = FloorUnder[tile] is >= 0 and var f ? (BareRow + f / Columns * 8) * Width + f % Columns * 8 : -1;
                for (int i = 0; i < 64; i++)
                {
                    int p = first + (i >> 3) * Width + (i & 7);
                    uint c = g.Pixels[p];
                    if (c == 0 || floor >= 0 && c == g.Pixels[floor + (i >> 3) * Width + (i & 7)]) continue;
                    From[p] = p;
                    at.Add(p);
                    own++;
                }
            }
            if (own < t.Tiles.Count * 8)   // (nothing tells it from its floor: all of it is its own)
                foreach (int tile in t.Tiles)
                    for (int i = 0; i < 64; i++)
                    {
                        int p = (tile / Columns * 8 + (i >> 3)) * Width + tile % Columns * 8 + (i & 7);
                        From[p] = p;
                    }
            for (int n = 0; n < at.Count; n++)
            {
                int p = at[n], x = p % Width, y = p / Width;
                foreach (var (dx, dy) in Around)
                {
                    int o = p + dx + dy * Width;
                    if ((uint)(x + dx) >= Width || (uint)(y + dy) >= Height || From[o] >= 0 || Owner[At((x + dx) / 8, (y + dy) / 8)] != t.Id) continue;
                    From[o] = From[p];
                    at.Add(o);
                }
            }
        }
    }
}
