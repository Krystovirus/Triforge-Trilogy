using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>The menus' living backdrops (Content/Shaders/Card.fx): stars that twinkle (Night sky), lightning far behind the clouds (Dark World),
/// leaves in the wind and fireflies (Forest). The launcher's cards have the same (its ui/effects.js). Each box's is drawn small, a pixel for
/// each of its dots, thirty times a second, and enlarged. Its own setting: <see cref="DisplaySettings.MenuEffects"/>.</summary>
internal static class UiEffects
{
    private const double Beat = 3.7;   // seconds from one lightning to the next

    private sealed class Box { public RenderTarget2D Picture; public long Drawn = -1; public double Used; }

    private static readonly Dictionary<(Rectangle, MenuStyle), Box> s_boxes = new();
    private static ContentManager s_content;
    private static Effect s_effect;
    private static bool s_failed;

    public static void Load(ContentManager content) => s_content = content;

    private static float Chance(double a, double b)
    {
        double v = Math.Sin(a * 127.1 + b * 311.7) * 43758.5453;
        return (float)(v - Math.Floor(v));
    }

    private static bool Ready(GraphicsDevice gd)
    {
        if (s_effect == null && !s_failed && s_content != null)
            try
            {
                s_effect = s_content.Load<Effect>("Shaders/Card");
                s_effect.Parameters["NoiseTexture"]?.SetValue(Hd.EnhNoise.Texture(gd));
                s_effect.Parameters["CanopyTexture"]?.SetValue(UiStyle.Leaves("canopy"));
                s_effect.Parameters["LeavesTexture"]?.SetValue(UiStyle.Leaves("leaves"));
            }
            catch (Exception ex)
            {
                s_failed = true;
                Diagnostics.GameLog.LogOnce("card_err", $"the menus' backdrops can't be drawn, their clouds go on alone: {ex.Message}");
            }
        return s_effect != null;
    }

    /// <summary>A box's own, its dots <paramref name="px"/> wide; null: not here (nothing but the clouds of <see cref="UiStyle.Drift"/> then).
    /// Only between two batches: it is drawn into a picture of its own.</summary>
    public static Texture2D Picture(GraphicsDevice gd, SpriteBatch sb, Rectangle r, int px, int width, int height, double time)
    {
        // (what is drawn so far must still be there when its turn is over: so it is in the window's picture, not on a phone's window itself)
        var into = gd.GetRenderTargets();
        if (r.Width < px || r.Height < px || into.Length == 0 || into[0].RenderTarget is not RenderTarget2D { RenderTargetUsage: RenderTargetUsage.PreserveContents } || !Ready(gd))
            return null;
        int w = (r.Width + px - 1) / px, h = (r.Height + px - 1) / px;
        if (!s_boxes.TryGetValue((r, UiStyle.Style), out var box))
        {
            if (s_boxes.Count > 12)   // (a menu that moves asks for another box at every picture)
                Forget(time);
            s_boxes[(r, UiStyle.Style)] = box = new Box();
        }
        box.Used = time;
        long now = (long)(time * 30);
        if (box.Picture is { IsDisposed: false } && box.Drawn == now)
            return box.Picture;
        box.Drawn = now;
        if (box.Picture is not { IsDisposed: false })
            box.Picture = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

        var view = gd.Viewport;
        var cut = gd.ScissorRectangle;
        double t = time % 3600, beat = Math.Floor(t / Beat), since = t - beat * Beat - 1.2 * Chance(beat, 3);
        // (one lightning for the whole window, as its boxes are windows on one sky)
        float x = width * (.15f + .7f * Chance(beat, 9)), y = height * (.15f + .5f * Chance(beat, 5));
        float strikes = since < 0 ? 0 : (float)(Math.Exp(-since * 5) * (.72 + .28 * Math.Sin(since * 46)));
        s_effect.CurrentTechnique = s_effect.Techniques[UiStyle.Style switch { MenuStyle.DarkWorld => "DarkRealm", MenuStyle.Forest => "Forest", _ => "NightSky" }];
        s_effect.Parameters["Size"]?.SetValue(new Vector2(w, h));
        s_effect.Parameters["Seed"]?.SetValue(new Vector2(r.X / px * 7 % 509, r.Y / px * 5 % 503));
        s_effect.Parameters["Time"]?.SetValue((float)t + 40);
        s_effect.Parameters["Bolt"]?.SetValue(new Vector3((x - r.X) / px, (y - r.Y) / px, strikes));
        try
        {
            gd.SetRenderTarget(box.Picture);
            sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, s_effect);
            sb.Draw(UiTheme.Pixel, new Rectangle(0, 0, w, h), Color.White);
            sb.End();
        }
        finally
        {
            gd.SetRenderTargets(into);
            gd.Viewport = view;
            gd.ScissorRectangle = cut;
        }
        return box.Picture;
    }

    private static void Forget(double time)
    {
        foreach (var (key, box) in new List<KeyValuePair<(Rectangle, MenuStyle), Box>>(s_boxes))
            if (Math.Abs(time - box.Used) > .2)
            {
                box.Picture?.Dispose();
                s_boxes.Remove(key);
            }
    }
}
