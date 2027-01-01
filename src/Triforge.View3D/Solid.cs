using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.View3D;

/// <summary>The 3D view: the world's solid shape (<see cref="Shape"/>) drawn, with the ground's own picture on it (World3D.fx).</summary>
internal sealed class Solid : Part
{
    /// <summary>A corner's layout in the buffers (<see cref="Corner"/>).</summary>
    public static readonly VertexDeclaration Layout = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1));

    private Effect _fx;
    private VertexBuffer _corners;
    private IndexBuffer _indices;
    private int _made = -1;

    /// <summary>The shape's corners, for the other parts that draw some of it (the water).</summary>
    public VertexBuffer Corners => _corners;
    /// <summary>Its triangles (the puddles lie on them).</summary>
    public IndexBuffer Indices => _indices;

    public override void Prepare(Stage s)
    {
        _fx ??= s.Load("World3D");
        if (_made != s.Shape.Version && s.Shape.Solid.Count != 0)
        {
            _made = s.Shape.Version;
            Fill(s.Gd, ref _corners, s.Shape);
            Fill(s.Gd, ref _indices, s.Shape.Solid);
        }
    }

    public override void Draw(Stage s, Layer layer)
    {
        if (layer != Layer.Solid) return;
        s.Fill(_fx, s.GroundPicture);
        DrawWith(s, "World");
    }

    private void DrawWith(Stage s, string technique)
    {
        if (_corners == null || _indices == null) return;
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        s.Gd.SetVertexBuffer(_corners);
        s.Gd.Indices = _indices;
        s.Gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, s.Shape.Solid.Count / 3);
    }

    private static void Fill(GraphicsDevice gd, ref VertexBuffer buffer, Shape shape)
    {
        if (buffer == null || buffer.VertexCount < shape.Corners.Count)
        {
            buffer?.Dispose();
            buffer = new VertexBuffer(gd, Layout, shape.Corners.Count * 5 / 4, BufferUsage.WriteOnly);
        }
        buffer.SetData(CollectionsMarshal.AsSpan(shape.Corners).ToArray());
    }

    public static void Fill(GraphicsDevice gd, ref IndexBuffer buffer, System.Collections.Generic.List<int> indices)
    {
        if (indices.Count == 0) return;
        if (buffer == null || buffer.IndexCount < indices.Count)
        {
            buffer?.Dispose();
            buffer = new IndexBuffer(gd, IndexElementSize.ThirtyTwoBits, indices.Count * 5 / 4, BufferUsage.WriteOnly);
        }
        buffer.SetData(CollectionsMarshal.AsSpan(indices).ToArray());
    }
}
