using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;
using Triforge.Presentation;

namespace Triforge.Host.Rendering;

/// <summary>
/// The HUD at another size (<see cref="HudLayer"/>) over the picture: after the filter and the HD passes, which it takes no part
/// in, before the screen effect and the brightness. Its own pixels go through the player's filter at the size they show at.
/// </summary>
public sealed partial class ShaderPipeline
{
    /// <summary>The HUD made for this picture: its texture (premultiplied), how many of its pixels there are to one of the cells', the cells.</summary>
    private readonly record struct ReadyHud(HudLayer Layer, Texture2D Texture, Vector2 Pixels, List<HudLayer.Cell> Cells, bool Even);

    private RenderTarget2D _hudColors, _hudCover, _hudJoined;
    private readonly RenderTarget2D[] _hudChain = new RenderTarget2D[8];
    private (HudLayer Layer, int Version, Point Size, string Filter) _hudMade;
    private BasicEffect _hudEffect;
    private VertexPositionColorTexture[] _hudQuads = new VertexPositionColorTexture[6 * 8];
    private int _hudCorners;

    // Before the picture's passes (it draws in targets of its own). `after`: those that come after the HUD.
    private ReadyHud? MakeHud(HudLayer layer, int width, int height, List<string> after)
    {
        if (layer is not { Shown: true })
            return null;
        string filter = Config.Instance.Filter;
        bool filtered = Shaders.FilterIndex(filter) > 0;
        if (after.Contains("Crt") || after.Contains("CrtLottes") || !filtered && (after.Contains("Ntsc") || after.Contains("Vhs")))
        {
            var (even, cells) = layer.Even();
            return new ReadyHud(layer, even, Vector2.One, cells, true);
        }
        var (colors, cover) = layer.Textures();
        var pixels = new Vector2(width / (float)_ownWidth, height / (float)_ownHeight) * layer.Size;
        var size = new Point(Math.Max(1, (int)MathF.Round(colors.Width * pixels.X)), Math.Max(1, (int)MathF.Round(colors.Height * pixels.Y)));
        pixels = new Vector2(size.X / (float)colors.Width, size.Y / (float)colors.Height);
        var made = (layer, layer.Version, size, filter);
        if (_hudMade != made || _hudJoined == null || _hudJoined.IsContentLost)
        {
            _hudMade = made;
            var (w, h) = (_snesWidth, _snesHeight);
            (_snesWidth, _snesHeight) = (colors.Width, colors.Height);   // (the filters' own picture, now)
            Filter(colors, ref _hudColors, size.X, size.Y, _hudChain, "Sharp");
            Filter(cover, ref _hudCover, size.X, size.Y, _hudChain, "Sharp");
            (_snesWidth, _snesHeight) = (w, h);
            if (Pass("HudJoin", _hudColors, size.X, size.Y, true) is { } join)
            {
                join.Parameters["OrigTexture"]?.SetValue(_hudCover);
                _gd.SetRenderTarget(PassTarget(ref _hudJoined, size.X, size.Y));
                DrawQuad(join, new Rectangle(Point.Zero, size), size.X, size.Y);
            }
        }
        if (_screenEffectFailed)
            return new ReadyHud(layer, colors, Vector2.One, layer.Cells, false);   // (no shader at all: its pixels as they are)
        return new ReadyHud(layer, _hudJoined, pixels, layer.Cells, false);
    }

    // Over the picture just drawn at `at` in this target, of that size.
    private void DrawHud(ReadyHud hud, Rectangle at, int targetWidth, int targetHeight)
    {
        var layer = hud.Layer;
        var scale = new Vector2(at.Width / (float)_ownWidth, at.Height / (float)_ownHeight);
        _hudCorners = 0;
        foreach (var cell in hud.Cells)
        {
            // where the cell's first pixel shows, in the target's pixels; one of the texture's pixels on one of these, whole
            var to = new Vector2((cell.X * cell.Spot.Size + cell.Spot.X - layer.SlidX + layer.Side) * scale.X, (cell.Y * cell.Spot.Size + cell.Spot.Y - layer.SlidY) * scale.Y);
            var from = cell.In.Location.ToVector2() * hud.Pixels;
            var shown = cell.Spot.Size * scale / hud.Pixels;   // (the target's pixels to one of the texture's: 1, or the console's to the screen's)
            if (!hud.Even)
                to = new Vector2(MathF.Round(to.X - from.X) + from.X, MathF.Round(to.Y - from.Y) + from.Y);
            var size = cell.In.Size.ToVector2() * hud.Pixels * shown;
            if (!layer.Cut)
                Quad(to, to + size);
            foreach (var open in layer.Open)
            {
                var low = Vector2.Max(to, new Vector2((open.X + layer.Side) * scale.X, open.Y * scale.Y));
                var high = Vector2.Min(to + size, new Vector2((open.Right + layer.Side) * scale.X, open.Bottom * scale.Y));
                if (high.X > low.X && high.Y > low.Y)
                    Quad(low, high);
            }

            void Quad(Vector2 low, Vector2 high)
            {
                var texture = new Vector2(1f / hud.Texture.Width, 1f / hud.Texture.Height);
                Vector2 first = (from + (low - to) / shown) * texture, last = (from + (high - to) / shown) * texture;
                // (never past the picture: an item box half out of it, a slide, stays in its frame)
                Vector2 a = Vector2.Max(low, Vector2.Zero), b = Vector2.Min(high, at.Size.ToVector2());
                if (b.X <= a.X || b.Y <= a.Y)
                    return;
                var each = (last - first) / (high - low);
                (first, last) = (first + (a - low) * each, last - (high - b) * each);
                a += at.Location.ToVector2();
                b += at.Location.ToVector2();
                if (_hudCorners + 6 > _hudQuads.Length)
                    Array.Resize(ref _hudQuads, _hudQuads.Length * 2);
                float there = 1 - cell.Faint;   // (premultiplied)
                var light = new Color(layer.Light * there, layer.Light * there, layer.Light * there, there);
                Corner(a.X, a.Y, first.X, first.Y);
                Corner(b.X, a.Y, last.X, first.Y);
                Corner(a.X, b.Y, first.X, last.Y);
                Corner(a.X, b.Y, first.X, last.Y);
                Corner(b.X, a.Y, last.X, first.Y);
                Corner(b.X, b.Y, last.X, last.Y);
                void Corner(float x, float y, float u, float v) =>
                    _hudQuads[_hudCorners++] = new VertexPositionColorTexture(new Vector3(x, y, 0), light, new Vector2(u, v));
            }
        }
        if (_hudCorners == 0)
            return;
        _hudEffect ??= new BasicEffect(_gd) { TextureEnabled = true, VertexColorEnabled = true };
        _hudEffect.Texture = hud.Texture;
        _hudEffect.Projection = Matrix.CreateOrthographicOffCenter(0, targetWidth, targetHeight, 0, 0, 1);
        _gd.BlendState = BlendState.AlphaBlend;
        _gd.DepthStencilState = DepthStencilState.None;
        _gd.RasterizerState = RasterizerState.CullNone;
        _hudEffect.CurrentTechnique.Passes[0].Apply();
        _gd.SamplerStates[0] = _screenEffectFailed ? SamplerState.PointClamp : SamplerState.LinearClamp;
        _gd.DrawUserPrimitives(PrimitiveType.TriangleList, _hudQuads, 0, _hudCorners / 3);
    }

    // The game's picture at the screen's size, for the HUD to go over it before the first pass `next`, which then reads it as it would
    // have read the game's: its pixels one by one, or smoothed between two of them (null: it is at that size already).
    private Texture2D AsShown(Texture2D picture, string next, RenderTarget2D target)
    {
        _gd.SetRenderTarget(target);
        bool smooth = next is "Crt" or "CrtLottes" or "Ntsc" or "Vhs", point = next is null or "Lcd" or "Brightness";
        var fx = smooth || point ? null : Pass("Sharp", picture, target.Width, target.Height, false);
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, point ? SamplerState.PointClamp : SamplerState.LinearClamp, null, null, fx, null);
        _spriteBatch.Draw(picture, target.Bounds, Color.White);
        _spriteBatch.End();
        return target;
    }
}
