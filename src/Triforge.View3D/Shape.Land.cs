using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using static Triforge.View3D.Ground;

namespace Triforge.View3D;

/// <summary>
/// The land outdoors. The game looks down on it at a slant: a thing's height is drawn upward on the picture. So what is
/// H high and drawn on row y lies on row y + H: seen from the game's own angle nothing moves, and from any other the
/// cliffs stand upright, with the trees, hedges and houses on them.
/// </summary>
internal sealed partial class Shape
{
    private readonly Terrain _land = new();

    internal static bool Stands(byte k) => k is 0x01 or 0x02 or 0x03 or 0x27 or 0x43 or 0x44 or 0x42 or 0x26 or >= 0x50 and <= 0x57;

    private void Land(Ground g)
    {
        _land.Solve(g);
        Houses.Find(this, g);
        Flora.Find(this, g);
        foreach (var o in Things)
            foreach (int t in o.Tiles)
                FloorUnder[t] = g.Bare[t] ? t : PlainNear(g, t);
        Array.Fill(Heights, -99);
        // the land itself, with the ground's own look under what stands on it
        for (int cy = 0; cy < GridH; cy++)
            for (int cx = 0; cx < GridW; cx++)
            {
                int t = At(cx / 2, cy / 2);
                if (g.Shown[t] == 0) continue;
                float x = cx * Step, z = cy * Step;
                bool water = g.Kind[t] is 0x08 or 0x09;
                float dip = water ? -6 : 0;
                if (water && (cx & cy & 1) != 0) WaterTop[t] = _land.At(x, z) - 3;
                Vector3 a = Place(x, z, dip), b = Place(x + Step, z, dip), c = Place(x, z + Step, dip), d = Place(x + Step, z + Step, dip);
                if (g.Kind[t] == 0x20) { a.Y -= 40; b.Y -= 40; c.Y -= 40; d.Y -= 40; }
                Quad(a, b, c, d, FloorPicture(t) + new Vector2((cx & 1) * Step, (cy & 1) * Step), new(Step, 0), new(0, Step), Look(water ? Matter.Bed : g.Kind[t] == 0x20 ? Matter.Pit : Matter.ByPicture));
                Stamp((a.X + b.X) / 2, Math.Min(a.Z, c.Z), Math.Max(a.Z, c.Z), Math.Max(a.Y, c.Y));
            }
        for (int i = 0; i < Heights.Length; i++)
            if (Heights[i] < -90) Heights[i] = _land.At((i % GridW + 0.5f) * Step, (i / GridW + 0.5f) * Step);
    }

    // Plain ground near: what shows under a tree.
    private int PlainNear(Ground g, int c)
    {
        int x = c % Columns, y = c / Columns, best = -1, bestD = 9999;
        for (int r = 2; r <= 14 && best < 0; r += 2)
            for (int dy = -r; dy <= r; dy += 2)
                for (int dx = -r; dx <= r; dx += 2)
                {
                    int nx = x + dx, ny = y + dy, o = At(nx, ny), d = dx * dx + dy * dy;
                    if (d >= bestD || !Inside(nx, ny) || g.Shown[o] == 0) continue;
                    if (g.Kind[o] is not 0x48 and not 0 || Owner[o] != 0) continue;
                    (best, bestD) = (o, d);
                }
        return best;
    }

    // One thing alone, as round as its outline: its picture stands upright at its foot and swells toward the eye.
    private void Round(Ground g, Thing o)
    {
        const int S = 2;
        int w = o.W / S, h = o.H / S, x0 = o.X, y0 = o.Y;
        var inside = new float[(w + 2) * (h + 2)];
        int low = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int px = x0 + x * S, py = y0 + y * S;
                bool on = Owner[At(px / 8, py / 8)] == o.Id && g.Pixels[(py + 1) * Ground.Width + px] != 0;
                if (!on) continue;
                inside[(y + 1) * (w + 2) + x + 1] = 999;
                low = Math.Max(low, y + 1);
            }
        int row = w + 2;
        for (int y = 1; y <= h; y++)
            for (int x = 1; x <= w; x++)
            {
                int i = y * row + x;
                inside[i] = Math.Min(inside[i], Math.Min(Math.Min(inside[i - 1], inside[i - row]) + S, Math.Min(inside[i - row - 1], inside[i - row + 1]) + S * 1.4f));
            }
        for (int y = h; y >= 1; y--)
            for (int x = w; x >= 1; x--)
            {
                int i = y * row + x;
                inside[i] = Math.Min(inside[i], Math.Min(Math.Min(inside[i + 1], inside[i + row]) + S, Math.Min(inside[i + row - 1], inside[i + row + 1]) + S * 1.4f));
            }
        float foot = y0 + low * S, mid = x0 + w * S / 2f, ground = _land.At(mid, foot - 2), radius = Math.Min(w * S / 2f, 26);
        // (a corner's own depth: the least of the four squares around it, so that the outline stays thin)
        float Deep(int x, int y)
        {
            float d = Math.Min(Math.Min(inside[y * row + x], inside[y * row + x + 1]), Math.Min(inside[(y + 1) * row + x], inside[(y + 1) * row + x + 1]));
            float r = Math.Max(radius - d, 0) / radius;
            return radius * MathF.Sqrt(Math.Max(1 - r * r, 0));
        }
        Vector3 Corner(int x, int y)
        {
            float up = foot - (y0 + y * S), t = Deep(x, y);
            // the middle of a round thing stands behind its foot
            return new(x0 + x * S, ground + up * 0.92f + t * 0.25f, foot + ground * Slant - radius * 0.55f + t * 0.75f);
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (inside[(y + 1) * row + x + 1] <= 0) continue;
                Quad(Corner(x, y), Corner(x + 1, y), Corner(x, y + 1), Corner(x + 1, y + 1), new(x0 + x * S, y0 + y * S), new(S, 0), new(0, S), Look(Matter.Leaves, cut: true));
            }
        // what keeps the light away: a round pillar as high as it is
        float top = ground + low * S * 0.9f, cz = foot + ground * Slant - radius * 0.5f;
        for (float z = -radius; z <= radius; z += Step)
            for (float x = -w * S / 2f; x <= w * S / 2f; x += Step)
            {
                float r = x * x / (w * S * w * S / 4f) + z * z / (radius * radius);
                if (r < 1) Stamp(mid + x, cz + z, cz + z + 0.1f, ground + (top - ground) * (0.45f + 0.55f * MathF.Sqrt(1 - r)));
            }
    }

    // A wide thing: each column of its picture stands up from its own foot, then goes back as its top.
    private void Raised(Ground g, Thing o, float front, float slope, float most)
    {
        int x0 = o.X / Step, y0 = o.Y / Step, w = o.W / Step, h = o.H / Step;
        var up = new float[(w + 1) * (h + 1)];
        var foot = new float[(w + 1) * (h + 1)];
        var cut = Look(o.Form == Form.House ? Matter.ByPicture : Matter.Leaves, cut: true);
        bool Mine(int x, int y) => (uint)x < w && (uint)y < h && Owner[At((x0 + x) / 2, (y0 + y) / 2)] == o.Id;
        for (int x = 0; x <= w; x++)
        {
            int from = -1;
            for (int y = h; y >= 0; y--)
            {
                bool here = Mine(x, y - 1) || Mine(x - 1, y - 1);
                if (from < 0) { if (here) from = y; else continue; }
                int i = y * (w + 1) + x;
                float rows = (from - y) * Step;
                up[i] = rows <= front ? rows : Math.Min(front + (rows - front) * slope, most);
                foot[i] = (y0 + from) * Step;
                if (!here) from = -1;
            }
        }
        Vector3 Corner(int x, int y)
        {
            int i = y * (w + 1) + x;
            float px = (x0 + x) * Step, py = (y0 + y) * Step, ground = _land.At(px, Math.Max(foot[i] - 2, py));
            return new(px, ground + up[i], py + up[i] * 0.94f + ground * Slant);
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!Mine(x, y)) continue;
                Vector3 a = Corner(x, y), b = Corner(x + 1, y), c = Corner(x, y + 1), d = Corner(x + 1, y + 1);
                Quad(a, b, c, d, new((x0 + x) * Step, (y0 + y) * Step), new(Step, 0), new(0, Step), cut);
                Stamp((a.X + b.X) / 2, Math.Min(a.Z, c.Z), Math.Max(a.Z, c.Z), Math.Max(a.Y, c.Y));
                if (!Mine(x - 1, y)) Drop(a, c, -1, x, y);
                if (!Mine(x + 1, y)) Drop(d, b, 1, x, y);
            }
        void Drop(Vector3 p, Vector3 q, int side, int x, int y)
        {
            float g0 = _land.At(p.X, (y0 + y) * Step), low = Math.Min(Math.Min(p.Y, q.Y), g0);
            if (Math.Max(p.Y, q.Y) - low < 1) return;
            float u = (x0 + x) * Step + (side < 0 ? 0.6f : Step - 0.6f), v = (y0 + y) * Step;
            Face(p, q, new(p.X, low, p.Z), new(q.X, low, q.Z), new(u, v), new(0, Step), new(-side * 3, 0), new(side, 0, 0), cut);
        }
    }
}
