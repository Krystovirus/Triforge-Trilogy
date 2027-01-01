using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using static Triforge.View3D.Ground;

namespace Triforge.View3D;

/// <summary>
/// A room's shape. A wall's picture is the wall seen from the front, so it is stood up: its rows are its height. What stands
/// alone on the floor (a pot, a table, a chest) is folded the same way: the lower rows are its front, the rest its top. Holes
/// go down, a floor below lies lower.
/// </summary>
internal sealed partial class Shape
{
    public const float WallHeight = 38, WallDepth = 28, LowerFloor = -30, PitDepth = -96, WaterLevel = -5;

    private enum Cell : byte { Void, Floor, Wall, Pit, Water, Thing }
    private readonly Cell[] _cell = new Cell[Ground.Tiles];
    private readonly float[] _level = new float[Ground.Tiles], _floors = new float[Ground.Tiles];
    // for each corner of the grid: how far the wall's foot is (pixels), how high that foot is, which way it lies
    private readonly float[] _far = new float[(GridW + 1) * (GridH + 1)], _foot = new float[(GridW + 1) * (GridH + 1)];
    private readonly Vector3[] _place = new Vector3[(GridW + 1) * (GridH + 1)];

    private void Room(Ground g)
    {
        Sort(g);
        Rest(g);
        Walls();
        Surface(g);
    }

    private float RoomFloorAt(float x, float z)
    {
        int tx = (int)(x / 8), ty = (int)(z / 8);
        return Inside(tx, ty) ? Math.Max(_floors[At(tx, ty)], LowerFloor) : 0;
    }

    private static bool IsSolid(byte k) => k is 0x01 or 0x02 or 0x03 or 0x04 or 0x26 or 0x27 or 0x28 or 0x29 or 0x2a or 0x2b or 0x43 or 0x44
        or >= 0x10 and <= 0x1b or >= 0x58 and <= 0x5d or 0x63 or 0x67 or >= 0x70 and <= 0x7f or >= 0xf0;
    private static bool StandsAlone(byte k) => k is 0x27 or >= 0x58 and <= 0x5d or >= 0x70 and <= 0x7f;

    // What each tile is to the eye.
    private void Sort(Ground g)
    {
        for (int i = 0; i < Ground.Tiles; i++)
        {
            byte k = g.Kind[i];
            bool below = (g.Shown[i] & Ground.Below) != 0;
            _level[i] = below ? LowerFloor : 0;
            _cell[i] = g.Shown[i] == 0 ? Cell.Void : k is 0x20 or 0x1c ? Cell.Pit : k == 0x08 ? Cell.Water : IsSolid(k) ? Cell.Wall : Cell.Floor;
            if (_cell[i] == Cell.Pit) _level[i] = PitDepth;
            if (_cell[i] == Cell.Water) { WaterTop[i] = _level[i] + WaterLevel; _level[i] += WaterLevel * 2; }
            _floors[i] = _level[i];
        }
    }

    // What stands by itself: each patch of solid tiles that touches no wall's foot (4), no edge, and is small is no part of the walls.
    private void Rest(Ground g)
    {
        int n = Ground.Tiles;
        var seen = new bool[n];
        var patch = new List<int>();
        Pieces(g, seen);
        for (int i = 0; i < n; i++)
        {
            if (seen[i] || _cell[i] != Cell.Wall || Owner[i] != 0) continue;
            byte k = g.Kind[i];
            bool alone = StandsAlone(k), wall = false;
            patch.Clear();
            patch.Add(i);
            seen[i] = true;
            int x0 = 999, y0 = 999, x1 = 0, y1 = 0;
            for (int p = 0; p < patch.Count; p++)
            {
                int c = patch[p], x = c % Columns, y = c / Columns;
                (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
                wall |= g.Kind[c] is 0x04 or >= 0xf0 || x == 0 || y == 0 || x == Columns - 1 || y == Rows - 1;
                foreach (var (dx, dy) in Around)
                {
                    int nx = x + dx, ny = y + dy;
                    if (!Inside(nx, ny)) continue;
                    int o = At(nx, ny);
                    if (_cell[o] is Cell.Void or Cell.Pit && !alone) wall = true;
                    if (seen[o] || _cell[o] != Cell.Wall || (alone ? g.Kind[o] != k : StandsAlone(g.Kind[o]))) continue;
                    seen[o] = true;
                    patch.Add(o);
                }
            }
            if (!alone && (wall || patch.Count > 60))
                continue;
            Stand(g, new Patch(new List<int>(patch), x0, y0, x1 + 1, y1 + 1), g.What[i], FormOf(g.What[i])).On(_level[At(x0, y1)], (y1 + 1) * 8, _level[At(x0, y1)]);
        }
        foreach (var t in Things)
            foreach (int c in t.Tiles)
            {
                _cell[c] = Cell.Thing;
                if (FloorUnder[c] < 0) FloorUnder[c] = g.Bare[c] ? c : NearFloor(g, c);
            }
        for (int i = 0; i < n; i++)
            _floors[i] = _cell[i] == Cell.Wall ? 0 : _level[i];
    }

    // What the room's own pieces say stands on the floor, a bed or a table, is a thing even where it touches a wall: its patch above would be a part
    // of that wall, and rise with it. (One piece can be two chairs: only its tiles side by side are one thing.)
    private void Pieces(Ground g, bool[] seen)
    {
        for (int i = 0; i < Ground.Tiles; i++)
        {
            if (seen[i] || !Of(i, out var sheet, out int piece)) continue;
            var list = new List<int> { i };
            seen[i] = true;
            int x0 = 999, y0 = 999, x1 = 0, y1 = 0;
            for (int p = 0; p < list.Count; p++)
            {
                int c = list[p], x = c % Columns, y = c / Columns;
                (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (!Inside(nx, ny) || seen[At(nx, ny)] || !Of(At(nx, ny), out var other, out int its) || other != sheet || its != piece) continue;
                    seen[At(nx, ny)] = true;
                    list.Add(At(nx, ny));
                }
            }
            var what = sheet.What[i];
            Stand(g, new Patch(list, x0, y0, x1 + 1, y1 + 1), what, FormOf(what)).On(_level[At(x0, y1)], (y1 + 1) * 8, _level[At(x0, y1)]);
        }
        bool Of(int i, out Sheet sheet, out int piece)
        {
            sheet = (g.Shown[i] & (Above | Below)) != 0 ? g.Second : g.Main;
            piece = sheet.Piece[i];
            return _cell[i] == Cell.Wall && Owner[i] == 0 && piece >= 0 && StandsByItself(sheet.What[i]);
        }
    }

    private static bool StandsByItself(What w) => w is What.Bed or What.Table or What.Chair or What.Bench or What.Basin or What.Altar or What.Statue;
    private static Form FormOf(What w) => w is What.Pot or What.Skull or What.Rock or What.BigRock ? Form.Round : Form.Fold;

    // The nearest tile of plain floor to put under a thing.
    private int NearFloor(Ground g, int c)
    {
        int x = c % Columns, y = c / Columns, best = -1, bestD = 999;
        for (int dy = -8; dy <= 8; dy += 2)       // (two by two: the floors' pictures repeat every 16 pixels)
            for (int dx = -8; dx <= 8; dx += 2)
            {
                int nx = x + dx, ny = y + dy, d = Math.Abs(dx) + Math.Abs(dy);
                if (d == 0 || d >= bestD || !Inside(nx, ny)) continue;
                int o = At(nx, ny);
                if (IsSolid(g.Kind[o]) || g.Shown[o] == 0 || g.Kind[o] is 0x20 or 0x1c or 0x08) continue;
                (best, bestD) = (o, d);
            }
        return best;
    }

    // How high each corner of the walls is, by its distance from their foot; those seen from the front are stood up.
    private void Walls()
    {
        const int W = GridW + 1, H = GridH + 1;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float foot = float.NaN;
                bool wall = false;
                for (int dy = -1; dy <= 0; dy++)
                    for (int dx = -1; dx <= 0; dx++)
                    {
                        int cx = x + dx, cy = y + dy;
                        if ((uint)cx >= GridW || (uint)cy >= GridH) continue;
                        int t = At(cx / 2, cy / 2);
                        if (_cell[t] == Cell.Wall) wall = true;
                        else if (_cell[t] is not Cell.Void and not Cell.Pit) foot = float.IsNaN(foot) ? _level[t] : Math.Max(foot, _level[t]);
                        else if (_cell[t] == Cell.Pit && float.IsNaN(foot)) foot = 0;
                    }
                int i = y * W + x;
                _far[i] = !float.IsNaN(foot) || !wall ? 0 : 999;
                _foot[i] = float.IsNaN(foot) ? 0 : foot;
                _place[i] = Vector3.Zero;
            }
        // (the farther of the two ways counts: walls meet in a mitre, as they are drawn)
        void Take(int i, int o)
        {
            if (_far[o] + Step < _far[i]) (_far[i], _foot[i]) = (_far[o] + Step, _foot[o]);
        }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (x > 0) Take(i, i - 1);
                if (y > 0) { Take(i, i - W); if (x > 0) Take(i, i - W - 1); if (x < W - 1) Take(i, i - W + 1); }
            }
        for (int y = H - 1; y >= 0; y--)
            for (int x = W - 1; x >= 0; x--)
            {
                int i = y * W + x;
                if (x < W - 1) Take(i, i + 1);
                if (y < H - 1) { Take(i, i + W); if (x > 0) Take(i, i + W - 1); if (x < W - 1) Take(i, i + W + 1); }
            }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float d = _far[i], up = _foot[i] + Rise(d);
                float px = x * Step, pz = y * Step;
                if (d > 0 && d < 900)
                {
                    float Far(int dx, int dy) => (uint)(x + dx) < W && (uint)(y + dy) < H ? _far[(y + dy) * W + x + dx] : 999;
                    // toward the foot: straight south stands up most, east and west some, north not at all (seen from behind)
                    float n = Far(0, -1), s = Far(0, 1), e = Far(1, 0), w = Far(-1, 0);
                    float move = d - Upright(d);
                    if (s < d && n >= d) pz += move;
                    if (e < d && w >= d) px += move * 0.45f;
                    else if (w < d && e >= d) px -= move * 0.45f;
                }
                _place[i] = new Vector3(px, up, pz);
            }
    }

    private static float Rise(float d) => WallHeight * Math.Min(d / WallDepth, 1);
    // Where a wall's row of pixels stands, from its foot: all of the wall within 10 pixels, its top back in place 36 farther on.
    private static float Upright(float d) => d <= WallDepth ? d * 10 / WallDepth : d < WallDepth + 36 ? 10 + (d - WallDepth) * (WallDepth + 26) / 36f : d;

    private void Surface(Ground g)
    {
        const int W = GridW + 1;
        for (int cy = 0; cy < GridH; cy++)
            for (int cx = 0; cx < GridW; cx++)
            {
                int t = At(cx / 2, cy / 2), c = cy * W + cx;
                var cell = _cell[t];
                if (cell == Cell.Void)
                {
                    Heights[cy * GridW + cx] = -99;
                    continue;
                }
                Vector3 a, b, d, e;
                if (cell == Cell.Wall)
                    (a, b, d, e) = (_place[c], _place[c + 1], _place[c + W], _place[c + W + 1]);
                else
                {
                    float y = _level[t];
                    (a, b, d, e) = (new(cx * Step, y, cy * Step), new((cx + 1) * Step, y, cy * Step), new(cx * Step, y, (cy + 1) * Step), new((cx + 1) * Step, y, (cy + 1) * Step));
                }
                float high = cell == Cell.Wall ? (_foot[c] + Rise(_far[c]) + _foot[c + W + 1] + Rise(_far[c + W + 1])) / 2 : _level[t];
                Heights[cy * GridW + cx] = high;
                var look = Look(cell == Cell.Water ? Matter.Bed : cell == Cell.Pit ? Matter.Pit : Matter.ByPicture);
                Quad(a, b, d, e, FloorPicture(t) + new Vector2((cx & 1) * Step, (cy & 1) * Step), new Vector2(Step, 0), new Vector2(0, Step), look);
                if (cell == Cell.Wall)
                    for (int k = 0; k < 4; k++)
                    {
                        int at = Corners.Count - 4 + k;
                        var v = Corners[at];
                        v.Look.X = Math.Clamp((_far[c + (k & 1) + (k >> 1) * W] - WallDepth - 4) / 40, 0, 1);
                        Corners[at] = v;
                    }
                // the sides down to what lies lower beside it
                Side(cx, cy, 0, 1, d, e);
                Side(cx, cy, 0, -1, b, a);
                Side(cx, cy, 1, 0, e, b);
                Side(cx, cy, -1, 0, a, d);
            }
    }

    private void Side(int cx, int cy, int dx, int dy, Vector3 p, Vector3 q)
    {
        int nx = cx + dx, ny = cy + dy;
        if ((uint)nx >= GridW || (uint)ny >= GridH) return;
        int o = At(nx / 2, ny / 2);
        if (_cell[o] is Cell.Wall) return;
        float low = _cell[o] == Cell.Void ? -40 : _level[o];
        if (Math.Min(p.Y, q.Y) - low < 0.5f) return;
        // its picture: the edge's own pixels, going back from it as they go down
        var from = new Vector2(Math.Clamp(p.X, cx * Step + 0.5f, (cx + 1) * Step - 0.5f), Math.Clamp(p.Z, cy * Step + 0.5f, (cy + 1) * Step - 0.5f));
        var to = new Vector2(Math.Clamp(q.X, cx * Step + 0.5f, (cx + 1) * Step - 0.5f), Math.Clamp(q.Z, cy * Step + 0.5f, (cy + 1) * Step - 0.5f));
        float down = Math.Max(p.Y, q.Y) - low;
        var back = new Vector2(-dx, -dy) * Math.Min(down, 7);
        var normal = new Vector3(dx, 0, dy);
        var dark = Look(Matter.ByPicture, Math.Min(down / 60, 1));
        int n = Add(p, normal, from, default);
        Add(q, normal, to, default);
        Add(new(p.X, low, p.Z), normal, from + back, dark);
        Add(new(q.X, low, q.Z), normal, to + back, dark);
        Triangle(n, n + 1, n + 2);
        Triangle(n + 2, n + 1, n + 3);
    }

    // A thing on the floor: its lower rows are its front, the rest is its top.
    private void Fold(Ground g, Thing t)
    {
        int x = t.X, y = t.Y, w = t.W, h = t.H;
        float front = t.What is What.Bed ? 8 : t.What is What.Statue || t.Kind == 0x27 ? h * 0.62f : h <= 16 ? 9 : Math.Min(h * 0.45f, 13), floor = t.Foot.Y;
        float top = floor + front, z0 = y + front, z1 = y + h - 0.5f;
        var cut = Look(Matter.ByPicture, cut: true);
        var z = Vector3.UnitZ;
        Face(new(x, top, z1), new(x + w, top, z1), new(x, floor, z1), new(x + w, floor, z1), new(x, y + h - front), new(w, 0), new(0, front), z, cut);
        Face(new(x, top, z0), new(x + w, top, z0), new(x, top, z1), new(x + w, top, z1), new(x, y), new(w, 0), new(0, h - front), Vector3.Up, cut);
        // the sides: the edge's pixels, a little way in
        Face(new(x, top, z0), new(x, top, z1), new(x, floor, z0), new(x, floor, z1), new(x + 0.5f, y), new(0, h - front), new(3, front), -Vector3.UnitX, cut);
        Face(new(x + w, top, z1), new(x + w, top, z0), new(x + w, floor, z1), new(x + w, floor, z0), new(x + w - 0.5f, y + h - front), new(0, front - h), new(-3, front), Vector3.UnitX, cut);
        for (int cy = (int)(z0 / Step); cy < (y + h) / Step; cy++)
            for (int cx = x / Step; cx < (x + w) / Step; cx++)
                Heights[cy * GridW + cx] = Math.Max(Heights[cy * GridW + cx], top);
    }
}
