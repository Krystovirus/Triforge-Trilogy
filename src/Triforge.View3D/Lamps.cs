using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.View3D;

/// <summary>The 3D view's lights: the flames in the room's own picture, the fires that fly, Link's lantern, and the light the
/// place has by itself (Light3D.fxh, in every effect that lights something).</summary>
internal sealed class Lamps : Part
{
    public const int Most = 10;
    public readonly Vector4[] Places = new Vector4[Most], Colors = new Vector4[Most];
    public int Count;
    public Vector3 Ambient, AmbientLow, Key;

    private readonly List<(Vector3 At, float Reach, Vector3 Color, float Near)> _all = new();
    private readonly bool[] _seen = new bool[Ground.Columns * Ground.Rows];
    private readonly byte[] _fire = new byte[Ground.Columns * Ground.Rows];
    private readonly List<(Vector3 At, float Size)> _flames = new();
    private int _read = -1;

    /// <summary>Toward the light from above.</summary>
    public Vector3 ToKey = Vector3.Normalize(new(-0.5f, 1.0f, 0.35f));
    private readonly HalfSingle[] _heights = new HalfSingle[Shape.GridW * Shape.GridH];
    private int _made = -1;

    public override void Read(Stage s) => Find(s.Ground, s.Cast, s.Shape, s.Frame);

    public override void Prepare(Stage s)
    {
        if (_made == s.Shape.Version) return;
        _made = s.Shape.Version;
        s.Heights ??= new Texture2D(s.Gd, Shape.GridW, Shape.GridH, false, SurfaceFormat.HalfSingle);
        for (int i = 0; i < _heights.Length; i++) _heights[i] = new(s.Shape.Heights[i]);
        s.Heights.SetData(_heights);
    }

    public override void Set(Stage s, EffectParameterCollection p)
    {
        p["Lights"]?.SetValue(Places);
        p["LightColors"]?.SetValue(Colors);
        p["LightCount"]?.SetValue((float)Count);
        p["Ambient"]?.SetValue(Ambient);
        p["AmbientLow"]?.SetValue(AmbientLow);
        p["KeyColor"]?.SetValue(Key);
        p["ToKey"]?.SetValue(ToKey);
        p["Outdoors"]?.SetValue(s.Ground.Indoors ? 0f : 1f);
    }

    private void Find(Ground g, Cast cast, Shape shape, uint frame)
    {
        if (_read != g.PixelVersion)
        {
            _read = g.PixelVersion;
            Flames(g, shape);
        }
        _all.Clear();
        float cx = Ram.link_x_coord - g.Left + 8, cz = Ram.link_y_coord - g.Top + 16;
        int n = 0;
        foreach (var (at, size) in _flames)
        {
            float beat = 0.94f + 0.05f * MathF.Sin(frame * 0.21f + n * 2.1f) + 0.04f * MathF.Sin(frame * 0.083f + n++ * 4.7f);
            Add(at, 100 + 60 * size, new Vector3(2.5f, 1.35f, 0.52f) * beat * (0.6f + 0.6f * size));
        }
        foreach (var c in cast.Cards)
            if (c.Fire)
                Add(new(c.Left + c.W / 2f, c.Lift + 10, c.Foot), 80, new(1.7f, 0.85f, 0.32f));
        bool dark = HdScene.InDarkRoom();
        if (dark && Ram.link_item_torch != 0)
            Add(new(cx, 20, cz + 2), 130, new(1.9f, 1.25f, 0.62f));
        _all.Sort((a, b) => a.Near.CompareTo(b.Near));
        Count = Math.Min(Most, _all.Count);
        Array.Clear(Places);
        for (int i = 0; i < Most; i++)
        {
            Places[i] = i < Count ? new(_all[i].At, _all[i].Reach) : new(-9999, 0, 0, 1);
            Colors[i] = i < Count ? new(_all[i].Color, 1) : Vector4.Zero;
        }
        if (!g.Indoors)
            (Ambient, AmbientLow, Key) = (new(0.62f, 0.72f, 0.9f), new(0.36f, 0.38f, 0.42f), new(1.75f, 1.55f, 1.2f));
        else if (dark)
            (Ambient, AmbientLow, Key) = (new(0.05f, 0.06f, 0.11f), new(0.03f, 0.03f, 0.05f), new(0.03f, 0.04f, 0.07f));
        else if (_flames.Count > 0)
            (Ambient, AmbientLow, Key) = (new(0.42f, 0.46f, 0.66f), new(0.2f, 0.2f, 0.3f), new(0.34f, 0.38f, 0.5f));
        else
            (Ambient, AmbientLow, Key) = (new(0.72f, 0.74f, 0.86f), new(0.36f, 0.35f, 0.42f), new(1.0f, 0.95f, 0.85f));

        void Add(Vector3 at, float reach, Vector3 color) => _all.Add((at, reach, color, (at.X - cx) * (at.X - cx) + (at.Z - cz) * (at.Z - cz)));
    }

    // Flames in the picture: the game's own fire colors (as the HD lights know them), side by side.
    private void Flames(Ground g, Shape shape)
    {
        _flames.Clear();
        if (!g.Indoors) return;
        for (int t = 0; t < _fire.Length; t++)
        {
            _seen[t] = false;
            _fire[t] = 0;
            if (g.Kind[t] is >= 0x58 and <= 0x5d or >= 0x70 and <= 0x7f) continue;
            int x = t % Ground.Columns * 8, y = t / Ground.Columns * 8;
            for (int i = 0; i < 64; i++)
            {
                uint c = g.Pixels[(y + (i >> 3)) * Ground.Width + x + (i & 7)];
                uint r = c & 255, gr = c >> 8 & 255, b = c >> 16 & 255;
                if (r >= 166 && gr * 10 >= r * 3 && gr * 100 <= r * 92 && b * 10 <= r * 4) _fire[t]++;
            }
        }
        var patch = new List<int>();
        for (int t = 0; t < _fire.Length; t++)
        {
            if (_seen[t] || _fire[t] < 3) continue;
            patch.Clear();
            patch.Add(t);
            _seen[t] = true;
            float sum = 0, sx = 0, sy = 0;
            for (int p = 0; p < patch.Count; p++)
            {
                int c = patch[p], x = c % Ground.Columns, y = c / Ground.Columns;
                sum += _fire[c]; sx += _fire[c] * (x * 8 + 4f); sy += _fire[c] * (y * 8 + 4f);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int o = (y + dy) * Ground.Columns + x + dx;
                        if ((uint)(x + dx) >= Ground.Columns || (uint)(y + dy) >= Ground.Rows || _seen[o] || _fire[o] < 3) continue;
                        _seen[o] = true;
                        patch.Add(o);
                    }
            }
            if (sum < 14 || patch.Count > 24) continue;
            float lx = sx / sum, lz = sy / sum + 10;
            _flames.Add((new(lx, 26, lz), Math.Clamp(sum / 70, 0.3f, 1.2f)));
        }
    }
}
