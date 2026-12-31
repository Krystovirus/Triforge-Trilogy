using Microsoft.Xna.Framework.Graphics;

namespace Triforge.View3D;

/// <summary>The 3D view: the water's surfaces (<see cref="Shape.Clear"/>), over the solid world and who stands in it (Water3D.fx).</summary>
internal sealed class Water : Part
{
    private Effect _fx;
    private IndexBuffer _indices;
    private int _made = -1;

    public override void Prepare(Stage s)
    {
        _fx ??= s.Load("Water3D");
        if (_made == s.Shape.Version) return;
        _made = s.Shape.Version;
        Solid.Fill(s.Gd, ref _indices, s.Shape.Clear);
    }

    public override void Draw(Stage s, Layer layer)
    {
        if (layer != Layer.Clear || s.Shape.Clear.Count == 0) return;
        s.Fill(_fx, s.GroundPicture);
        _fx.CurrentTechnique = _fx.Techniques["Water"];
        _fx.CurrentTechnique.Passes[0].Apply();
        s.Gd.SetVertexBuffer(s.Solid.Corners);
        s.Gd.Indices = _indices;
        s.Gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, s.Shape.Clear.Count / 3);
    }
}
