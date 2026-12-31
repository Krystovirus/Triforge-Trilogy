using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Triforge.View3D;

/// <summary>A corner of the 3D world: x east, y up, z south, in the game's pixels from the window's top left.</summary>
internal struct Corner
{
    public Vector3 Position;
    public Vector3 Normal;
    /// <summary>What it shows: a place of the ground's picture (<see cref="Ground.Pixels"/>), in pixels.</summary>
    public Vector2 Texture;
    /// <summary>X: how far it lies in the dark (0-1), Y: what it is made of (<see cref="Matter"/>), Z: 1 = cut out where the
    /// picture has holes, W: free (the part that makes it and the shader that draws it agree on it).</summary>
    public Vector4 Look;
}

/// <summary>
/// The 3D view: the world's shape around the camera, made of what the game knows of its tiles (<see cref="Ground"/>), and
/// of nothing else: the same ground gives the same shape. Rooms: Shape.Rooms.cs. The land outside: Shape.Land.cs.
/// What stands in it by itself (<see cref="Things"/>) gets a model (<see cref="Put"/>) or is made of its own picture.
/// </summary>
internal sealed partial class Shape
{
    /// <summary>A cell of the shape's own grid: 4 x 4 pixels.</summary>
    public const int Step = 4, GridW = Ground.Width / Step, GridH = Ground.Height / Step;
    /// <summary>The game draws what is one pixel higher this many pixels further up its picture (<see cref="Seen"/>).</summary>
    public const float Slant = 0.9f;

    public readonly List<Corner> Corners = new();
    /// <summary>Triangles of the corners: what is solid, and the water's surfaces (seen through, drawn after everything solid).</summary>
    public readonly List<int> Solid = new(), Clear = new();
    /// <summary>How high the ground, or what stands on it, is: a grid cell each. For the shadows.</summary>
    public readonly float[] Heights = new float[GridW * GridH];
    /// <summary>What stands by itself.</summary>
    public readonly List<Thing> Things = new();
    /// <summary>Which of <see cref="Things"/> a tile belongs to (its number, from 1; 0: none).</summary>
    public readonly int[] Owner = new int[Ground.Tiles];
    /// <summary>For the tiles under something that stands: the tile of the bare picture (<see cref="Ground.BareRow"/>) whose floor shows
    /// there: its own where the ground knows what lies there, else plain floor from near by (-1: none found).</summary>
    public readonly int[] FloorUnder = new int[Ground.Tiles];
    /// <summary>How high the water stands on a tile (NaN: none there). The room or the land says it and makes the bed under it.</summary>
    public readonly float[] WaterTop = new float[Ground.Tiles];
    public bool Indoors { get; private set; }
    /// <summary>Grows with each one built.</summary>
    public int Version { get; private set; }

    private List<int> _into;   // where the triangles go: Solid or Clear

    public void Build(Ground g)
    {
        Indoors = g.Indoors;
        _into = Solid;
        Corners.Clear();
        Solid.Clear();
        Clear.Clear();
        Things.Clear();
        Models.Clear();
        Array.Clear(Owner);
        Array.Fill(FloorUnder, -1);
        Array.Fill(WaterTop, float.NaN);
        if (Indoors) Room(g);
        else Land(g);
        foreach (var t in Things)
            if (!OfAModel(t))
                OfItsPicture(g, t);
        CutOut(g);
        Waters(g);
        Version++;
    }

    /// <summary>How high one stands at a point of the window (a pixel of the game's picture).</summary>
    public float FloorAt(float x, float row) => Indoors ? RoomFloorAt(x, row) : _land.At(x, row);

    /// <summary>Where something at that pixel of the game's picture, that high over the floor there, is in the 3D world.</summary>
    public Vector3 Place(float x, float row, float over)
    {
        float h = FloorAt(x, row);
        return Indoors ? new(x, h + over, row) : new(x, h + over, row + h * Slant);
    }

    /// <summary>The pixel of the ground's picture that shows a point of something: the game's slanted view of it.
    /// <paramref name="flat"/>: the height the picture's rows are counted from there (<see cref="Thing.Flat"/>).</summary>
    public static Vector2 Seen(Vector3 p, float flat) => new(p.X, p.Z - (p.Y - flat) * Slant);

    // ---- what the parts build with

    /// <summary>A corner; its number, for <see cref="Triangle"/>.</summary>
    public int Add(Vector3 position, Vector3 normal, Vector2 texture, Vector4 look)
    {
        Corners.Add(new Corner { Position = position, Normal = normal, Texture = texture, Look = look });
        return Corners.Count - 1;
    }

    public void Triangle(int a, int b, int c)
    {
        _into.Add(a);
        _into.Add(b);
        _into.Add(c);
    }

    public static Vector4 Look(Matter matter, float dark = 0, bool cut = false) => new(dark, (float)matter, cut ? 1 : 0, 0);

    /// <summary>Four corners (a b above c d) with a part of the picture on them, its light as it lies.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, Vector2 across, Vector2 down, Vector4 look)
    {
        var normal = Vector3.Cross(c - b, d - a);
        if (normal.LengthSquared() > 1e-6f) normal.Normalize();
        else normal = Vector3.Up;
        if (normal.Y < 0) normal = -normal;
        Face(a, b, c, d, uv, across, down, normal, look);
    }

    /// <summary>The same, facing that way.</summary>
    public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, Vector2 across, Vector2 down, Vector3 normal, Vector4 look)
    {
        int n = Add(a, normal, uv, look);
        Add(b, normal, uv + across, look);
        Add(c, normal, uv + down, look);
        Add(d, normal, uv + across + down, look);
        Triangle(n, n + 1, n + 2);
        Triangle(n + 2, n + 1, n + 3);
    }

    /// <summary>Something that high stands there: the light stops at it.</summary>
    public void Stamp(float x, float z0, float z1, float high)
    {
        int cx = (int)(x / Step);
        for (int cy = (int)(z0 / Step); cy <= (int)((z1 - 0.01f) / Step); cy++)
            if ((uint)cx < GridW && (uint)cy < GridH)
                Heights[cy * GridW + cx] = Math.Max(Heights[cy * GridW + cx], high);
    }

    /// <summary>Tiles side by side that nobody owns yet and <paramref name="take"/> wants (<paramref name="same"/>: only with
    /// neighbours like them), patch by patch: the ones a patch gives to a thing are gone for the next.</summary>
    public IEnumerable<Patch> Patches(Ground g, Func<int, bool> take, Func<int, int, bool> same = null)
    {
        var seen = new bool[Ground.Tiles];
        bool Free(int t) => !seen[t] && Owner[t] == 0 && g.Shown[t] != 0 && !(!Indoors && _land.Cliff[t]) && take(t);
        for (int s = 0; s < Ground.Tiles; s++)
        {
            if (!Free(s)) continue;
            var tiles = new List<int> { s };
            seen[s] = true;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = 0, y1 = 0;
            for (int p = 0; p < tiles.Count; p++)
            {
                int c = tiles[p], x = c % Ground.Columns, y = c / Ground.Columns;
                (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x + 1), Math.Max(y1, y + 1));
                foreach (var (dx, dy) in Around)
                {
                    if (!Ground.Inside(x + dx, y + dy)) continue;
                    int o = Ground.At(x + dx, y + dy);
                    if (!Free(o) || same != null && !same(c, o)) continue;
                    seen[o] = true;
                    tiles.Add(o);
                }
            }
            yield return new Patch(tiles, x0, y0, x1, y1);
        }
    }

    /// <summary>A thing found: its tiles are its own now, and it is built once the rest is. It stands on the ground at its
    /// picture's last row (<see cref="Thing.On"/>: somewhere else).</summary>
    public Thing Stand(Ground g, Patch p, What what, Form form)
    {
        var t = new Thing(Things.Count + 1, p.X0 * 8, p.Y0 * 8, (p.X1 - p.X0) * 8, (p.Y1 - p.Y0) * 8, what, g.Kind[p.Tiles[0]], form, p.Tiles);
        float row = p.Y1 * 8, high = FloorAt((p.X0 + p.X1) * 4, row - 2);
        t.On(high, Indoors ? row : row + high * Slant, Indoors ? high : 0);
        Things.Add(t);
        foreach (int c in p.Tiles) Owner[c] = t.Id;
        return t;
    }

    private void OfItsPicture(Ground g, Thing t)
    {
        switch (t.Form)
        {
            case Form.Fold: Fold(g, t); break;
            case Form.Round: Round(g, t); break;
            case Form.House: Raised(g, t, 24, 0.42f, 200); break;
            case Form.Low: Raised(g, t, 14, 0, 14); break;
            default: Raised(g, t, 34, 0.12f, 60); break;
        }
    }

    private static readonly (int, int)[] Around = { (1, 0), (-1, 0), (0, 1), (0, -1) };
}
