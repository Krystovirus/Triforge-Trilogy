using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.View3D;

/// <summary>
/// The 3D view: the water's surfaces (<see cref="Shape.Clear"/>), over the solid world and who stands in it, and the puddles the rain
/// leaves on flat ground (Water3D.fx). Both mirror what stands behind them: they look for it in the scene as it is so far.
/// </summary>
internal sealed class Water : Part
{
    private Effect _fx;
    private IndexBuffer _indices;
    private RenderTarget2D _behind;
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
        bool puddles = s.Lamps.Rain > 0.02f, water = s.Shape.Clear.Count != 0;
        if (layer != Layer.Clear || !water && !puddles) return;
        // the scene so far, to be read while more of it is drawn
        s.Fill(_fx, s.GroundPicture);
        s.Target(ref _behind, s.Width / 2, s.Height / 2);
        s.Pass(_fx, "Copy", s.Scene, _behind);
        s.Gd.Textures[0] = null;
        s.Gd.SetRenderTarget(s.Scene);
        s.For(layer);
        _fx.Parameters["Picture"]?.SetValue(s.GroundPicture);
        _fx.Parameters["Behind"]?.SetValue(_behind);
        s.Gd.SetVertexBuffer(s.Solid.Corners);
        if (puddles) Draw(s, "Puddles", s.Solid.Indices, s.Shape.Solid.Count);
        if (water) Draw(s, "Water", _indices, s.Shape.Clear.Count);
        for (int i = 0; i < 4; i++) s.Gd.Textures[i] = null;   // (the copy is filled again next time)
    }

    private void Draw(Stage s, string technique, IndexBuffer indices, int count)
    {
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        s.Gd.Indices = indices;
        s.Gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, count / 3);
    }
}
