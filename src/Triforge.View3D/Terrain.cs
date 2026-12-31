using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Triforge.View3D;

/// <summary>
/// The 3D view: how high the land lies outdoors. The game has no heights, but it draws its cliffs from the front, with
/// their layers across the way up: which way a cliff climbs is read from its picture, a tile's worth of height for each
/// tile of it, and the heights that fit all the cliffs best are found (flat where one walks).
/// </summary>
internal sealed class Terrain
{
    private const int W = Ground.Columns, H = Ground.Rows, N = W * H;
    private const float Climb = 6.0f;      // pixels up for each tile of cliff

    /// <summary>Per tile: the height of its middle.</summary>
    public readonly float[] Height = new float[N];
    public readonly bool[] Cliff = new bool[N];

    private readonly float[] _gx = new float[N], _gz = new float[N], _solved = new float[N];
    private readonly bool[] _seen = new bool[N];
    private readonly List<int> _patch = new();
    private int _left = int.MinValue, _top;

    private static bool Slanted(byte k) => k is >= 0x10 and <= 0x1b or >= 0x28 and <= 0x2f;
    private static bool Solid(byte k) => k is 0x01 or 0x02 or 0x03 or 0x22 || Slanted(k);

    public void Solve(Ground g)
    {
        // Heights found for the window before stay the start for this one: they are the same land's.
        int dx = (g.Left - _left) / 8, dz = (g.Top - _top) / 8;
        bool near = _left != int.MinValue && Math.Abs(dx) < W && Math.Abs(dz) < H;
        var was = (float[])_solved.Clone();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                _solved[y * W + x] = near ? was[Math.Clamp(y + dz, 0, H - 1) * W + Math.Clamp(x + dx, 0, W - 1)] : 0;
        (_left, _top) = (g.Left, g.Top);

        Cliffs(g);
        Ways(g);
        // Gauss-Seidel over the tiles: each as its neighbours say, plus the climb between them.
        for (int turn = 0; turn < 260; turn++)
            for (int y = 0; y < H; y++)
                for (int x = (turn + y) & 1; x < W; x += 2)
                {
                    int i = y * W + x;
                    float sum = 0, weight = 0.0012f;   // (far from any cliff the land comes back to nothing)
                    void Ask(int o, float climb)
                    {
                        float w = Cliff[i] || Cliff[o] ? (climb != 0 ? 1.0f : 0.05f) : 3;
                        sum += w * (_solved[o] + climb);
                        weight += w;
                    }
                    if (x > 0) Ask(i - 1, (_gx[i] + _gx[i - 1]) / 2);
                    if (x < W - 1) Ask(i + 1, -(_gx[i] + _gx[i + 1]) / 2);
                    if (y > 0) Ask(i - W, (_gz[i] + _gz[i - W]) / 2);
                    if (y < H - 1) Ask(i + W, -(_gz[i] + _gz[i + W]) / 2);
                    _solved[i] += (sum / weight - _solved[i]) * 1.6f;
                }
        Array.Copy(_solved, Height, N);
    }

    // What is a cliff: solid tiles joined to one of its slanted or its ledge tiles, but not a tree's (its picture has holes).
    private void Cliffs(Ground g)
    {
        Array.Clear(_seen);
        Array.Clear(Cliff);
        for (int s = 0; s < N; s++)
        {
            if (_seen[s] || !Slanted(g.Kind[s])) continue;
            _patch.Clear();
            _patch.Add(s);
            _seen[s] = true;
            for (int p = 0; p < _patch.Count; p++)
            {
                int c = _patch[p], x = c % W, y = c / W;
                Cliff[c] = true;
                foreach (var (dx, dy) in Around)
                {
                    int nx = x + dx, ny = y + dy, o = ny * W + nx;
                    if ((uint)nx >= W || (uint)ny >= H || _seen[o] || !Solid(g.Kind[o]) || g.Holes(o)) continue;
                    _seen[o] = true;
                    _patch.Add(o);
                }
            }
        }
    }

    private static readonly (int, int)[] Around = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    // Which way each tile of a cliff climbs: across its layers, and north rather than south.
    private void Ways(Ground g)
    {
        Array.Clear(_gx);
        Array.Clear(_gz);
        var xx = new float[N];
        var zz = new float[N];
        var xz = new float[N];
        for (int t = 0; t < N; t++)
        {
            if (!Cliff[t]) continue;
            int px = t % W * 8, py = t / W * 8;
            for (int y = Math.Max(py, 1); y < Math.Min(py + 8, Ground.Height - 1); y++)
                for (int x = Math.Max(px, 1); x < Math.Min(px + 8, Ground.Width - 1); x++)
                {
                    float gx = Light(g, x + 1, y) - Light(g, x - 1, y), gz = Light(g, x, y + 1) - Light(g, x, y - 1);
                    xx[t] += gx * gx; zz[t] += gz * gz; xz[t] += gx * gz;
                }
        }
        for (int t = 0; t < N; t++)
        {
            if (!Cliff[t]) continue;
            int x = t % W, y = t / W;
            if (g.Kind[t] == 0x22) { _gz[t] = -Climb; continue; }   // (steps)
            float a = 0, b = 0, c = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((uint)nx >= W || (uint)ny >= H || !Cliff[ny * W + nx]) continue;
                    float w = 1f / (1 + dx * dx + dy * dy);
                    a += w * xx[ny * W + nx]; b += w * zz[ny * W + nx]; c += w * xz[ny * W + nx];
                }
            float angle = 0.5f * MathF.Atan2(2 * c, a - b), ux = MathF.Cos(angle), uz = MathF.Sin(angle);   // the way its picture changes most
            if (uz > 0) (ux, uz) = (-ux, -uz);
            if (g.Kind[t] is 0x28 && uz < -0.7f) { _gz[t] = Climb; continue; }                // (an edge one jumps up from the back)
            if (uz > -0.35f) continue;                                                         // a side: either way, its ends tell
            float len = MathF.Max(MathF.Abs(ux), MathF.Abs(uz));
            (_gx[t], _gz[t]) = (ux * Climb / len * 0.8f, uz * Climb / len);
        }
    }

    private static float Light(Ground g, int x, int y)
    {
        uint c = g.Pixels[y * Ground.Width + x];
        return (c & 255) * 0.35f + (c >> 8 & 255) * 0.5f + (c >> 16 & 255) * 0.15f;
    }

    /// <summary>The height at a pixel of the window, the tiles' own blended.</summary>
    public float At(float px, float pz)
    {
        float x = Math.Clamp(px / 8 - 0.5f, 0, W - 1.001f), z = Math.Clamp(pz / 8 - 0.5f, 0, H - 1.001f);
        int i = (int)z * W + (int)x;
        float fx = x - (int)x, fz = z - (int)z;
        return MathHelper.Lerp(MathHelper.Lerp(Height[i], Height[i + 1], fx), MathHelper.Lerp(Height[i + W], Height[i + W + 1], fx), fz);
    }
}
