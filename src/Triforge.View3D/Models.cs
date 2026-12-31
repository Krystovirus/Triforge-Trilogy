using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;

namespace Triforge.View3D;

/// <summary>A corner of a model. Paint: X how dark its folds keep it (0-1), Y its <see cref="Matter"/>, Z how far the wind bends it (0-1).
/// Pick: which pixel of the thing's own picture it has its color from, from that picture's top left (X under 0: it shows the picture as it is laid on the whole thing, <see cref="Standing.Shown"/>).</summary>
internal struct ModelCorner
{
    public Vector3 Position, Normal;
    public Vector3 Paint;
    public Vector2 Pick;
}

/// <summary>A model standing somewhere (an instance: a row of the second buffer, World3D.fx).</summary>
internal struct Standing
{
    /// <summary>Where: each row times (x, y, z, 1) of the model's corner gives x, y, z in the world.</summary>
    public Vector4 X, Y, Z;
    /// <summary>What it shows: the ground's picture at u = world x + X, row = Y + world z * Z - world y * W (<see cref="Shape.Put"/>).</summary>
    public Vector4 Shown;
    /// <summary>For the corners that pick their color: the top left of the thing's own picture in the ground's texture.</summary>
    public Vector2 Own;
}

/// <summary>
/// A model: its shape and what it is made of (Models/NAME.mdl; NAME: a <see cref="What"/>; the file: docs/dev/3d-view.md).
/// Its colors are the player's own game's: of the picture of the very thing it stands for, pixel by pixel as the model says
/// (<see cref="ModelCorner.Pick"/>), or that picture laid on it as it is drawn. A unit is one of the game's pixels; x right,
/// y up, z toward the eye; the origin is the middle of its foot at the front, so it lies at z under 0.
/// </summary>
internal sealed class Model
{
    public readonly ModelCorner[] Corners;
    public readonly ushort[] Indices;
    /// <summary>Its highest points, one for every 3 x 3 pixels it stands on (the shadows' <see cref="Shape.Heights"/>).</summary>
    public readonly Vector3[] Tops;

    private static readonly Dictionary<string, Model> _all = new();

    /// <summary>The model of that name (null: there is none).</summary>
    public static Model Of(string name)
    {
        lock (_all)
        {
            if (_all.TryGetValue(name, out var m)) return m;
            using var from = typeof(Model).Assembly.GetManifestResourceStream("Triforge.View3D.Models." + name + ".mdl");
            try { return _all[name] = from == null ? null : new Model(from); }
            catch (Exception e) when (e is IOException or InvalidDataException or OverflowException)
            {
                GameLog.Log($"[3D] the model {name}.mdl is not used: {e.Message}");
                return _all[name] = null;
            }
        }
    }

    private Model(Stream from)
    {
        using var r = new BinaryReader(new ZLibStream(from, CompressionMode.Decompress));
        int corners = r.ReadInt32(), indices = r.ReadInt32();
        if (corners is < 3 or > 65536 || indices is < 3 or > 1 << 20 || indices % 3 != 0) throw new InvalidDataException("its numbers of corners or indices cannot be");
        (Corners, Indices) = (new ModelCorner[corners], new ushort[indices]);
        var tops = new Dictionary<(int, int), Vector3>();
        for (int i = 0; i < Corners.Length; i++)
        {
            Vector3 p = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), n = new(r.ReadSByte(), r.ReadSByte(), r.ReadSByte());
            if (n == Vector3.Zero) n = Vector3.Up;
            n.Normalize();
            byte matter = r.ReadByte(), dark = r.ReadByte(), sway = r.ReadByte();
            r.ReadUInt16();   // (free)
            ushort px = r.ReadUInt16(), py = r.ReadUInt16();
            Corners[i] = new() { Position = p, Normal = n, Paint = new(dark / 255f, matter, sway / 255f), Pick = px == 0xffff ? new(-1) : new(px / 256f, py / 256f) };
            var cell = ((int)MathF.Floor(p.X / 3), (int)MathF.Floor(p.Z / 3));
            if (!tops.TryGetValue(cell, out var top) || top.Y < p.Y) tops[cell] = p;
        }
        for (int i = 0; i < Indices.Length; i++)
            if ((Indices[i] = r.ReadUInt16()) >= corners) throw new InvalidDataException("an index has no corner");
        Tops = new Vector3[tops.Count];
        tops.Values.CopyTo(Tops, 0);
    }
}

/// <summary>The 3D view: the models drawn, each kind at once however many of it stand there (<see cref="Shape.Put"/>; World3D.fx, technique Model).</summary>
internal sealed class Models : Part
{
    private static readonly VertexDeclaration ModelLayout = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(36, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));
    private static readonly VertexDeclaration StandingLayout = new(
        new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
        new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3),
        new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4),
        new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 5),
        new VertexElement(64, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 6));

    private sealed class Buffers { public VertexBuffer Corners; public IndexBuffer Indices; }
    private readonly Dictionary<Model, Buffers> _buffers = new();
    private readonly List<(Model Model, int First, int Count)> _runs = new();
    private Standing[] _all = new Standing[256];
    private DynamicVertexBuffer _standing;
    private Effect _fx;
    private int _made = -1;

    public override void Prepare(Stage s)
    {
        _fx ??= s.Load("World3D");
        if (_made == s.Shape.Version) return;
        _made = s.Shape.Version;
        var kinds = new Dictionary<Model, List<Standing>>();
        foreach (var (m, at) in s.Shape.Models)
        {
            if (!kinds.TryGetValue(m, out var list)) kinds[m] = list = new();
            list.Add(at);
        }
        _runs.Clear();
        int n = 0;
        foreach (var (m, list) in kinds)
        {
            if (n + list.Count > _all.Length) Array.Resize(ref _all, (n + list.Count) * 2);
            list.CopyTo(_all, n);
            _runs.Add((m, n, list.Count));
            n += list.Count;
            if (_buffers.ContainsKey(m)) continue;
            var b = _buffers[m] = new Buffers { Corners = new(s.Gd, ModelLayout, m.Corners.Length, BufferUsage.WriteOnly), Indices = new(s.Gd, IndexElementSize.SixteenBits, m.Indices.Length, BufferUsage.WriteOnly) };
            b.Corners.SetData(m.Corners);
            b.Indices.SetData(m.Indices);
        }
        if (n == 0) return;
        if (_standing == null || _standing.VertexCount < n)
        {
            _standing?.Dispose();
            _standing = new DynamicVertexBuffer(s.Gd, StandingLayout, _all.Length, BufferUsage.WriteOnly);
        }
        _standing.SetData(_all, 0, n, SetDataOptions.Discard);
    }

    public override void Draw(Stage s, Layer layer)
    {
        if (layer != Layer.Solid || _runs.Count == 0) return;
        s.Fill(_fx, s.GroundPicture);
        DrawWith(s, "Model");
    }

    private void DrawWith(Stage s, string technique)
    {
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        foreach (var (m, first, count) in _runs)
        {
            var b = _buffers[m];
            s.Gd.SetVertexBuffers(new VertexBufferBinding(b.Corners), new VertexBufferBinding(_standing, first, 1));
            s.Gd.Indices = b.Indices;
            s.Gd.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, m.Indices.Length / 3, count);
        }
    }
}
