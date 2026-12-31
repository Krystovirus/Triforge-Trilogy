using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Presentation;

/// <summary>
/// The window's picture, drawn aside and given to the screen in one go, once it is whole. Drawn on the window itself, it was
/// wiped to black at the start and filled at the very end of the work: a screen that shows it meanwhile (seen at 144
/// pictures a second on a fast screen) flashes black, or shows a picture in pieces.
/// <para>
/// So nothing is drawn on the window but this copy. Whoever drew into a target of their own comes back with
/// <see cref="Set"/> (never <c>SetRenderTarget(null)</c>), and what was drawn is read with <see cref="Read"/> (never
/// <c>GetBackBufferData</c>).
/// </para>
/// </summary>
public static class WindowPicture
{
    // (a phone's system takes each picture whole: nothing to add there)
    private static readonly bool s_always = !OperatingSystem.IsAndroid();

    /// <summary>
    /// The game is shown on another screen (a device with two, the player wants them the other way round): who gets the whole picture
    /// there. The window shows <see cref="Instead"/>. Set between two pictures.
    /// </summary>
    public static Action<GraphicsDevice, SpriteBatch, Texture2D> Elsewhere { get; set; }

    /// <summary>What the window shows while its picture is <see cref="Elsewhere"/> (null: nothing yet).</summary>
    public static Texture2D Instead { get; set; }

    private static RenderTarget2D s_picture;
    private static bool s_drawing;

    /// <summary>Before the window is made: coming back to it must not wipe it.</summary>
    public static void Prepare(GraphicsDeviceManager graphics)
    {
        if (s_always)
            graphics.PreparingDeviceSettings += (_, e) => e.GraphicsDeviceInformation.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
    }

    /// <summary>A picture starts: all that is drawn on the window goes into it.</summary>
    public static void Begin(GraphicsDevice gd)
    {
        if (!s_always && Elsewhere == null)
        {
            s_picture?.Dispose();
            s_picture = null;
            return;
        }
        int w = Math.Max(1, gd.PresentationParameters.BackBufferWidth), h = Math.Max(1, gd.PresentationParameters.BackBufferHeight);
        if (s_picture == null || s_picture.IsDisposed || s_picture.Width != w || s_picture.Height != h)
        {
            s_picture?.Dispose();
            s_picture = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        s_drawing = true;
        gd.SetRenderTarget(s_picture);
    }

    /// <summary>Draws on the window from now on, or into <paramref name="instead"/> when there is one.</summary>
    public static void Set(GraphicsDevice gd, RenderTarget2D instead = null) => gd.SetRenderTarget(instead ?? (s_drawing ? s_picture : null));

    /// <summary>What is drawn on the window so far, rows from the top (its whole size: the back buffer's).</summary>
    public static void Read<T>(GraphicsDevice gd, T[] pixels) where T : struct
    {
        if (s_drawing)
            s_picture.GetData(pixels);
        else
            gd.GetBackBufferData(pixels);
    }

    /// <summary>Who wants the next picture once it is whole (its width, height, colors): told once each.</summary>
    public static event Action<int, int, uint[]> Wanted;

    /// <summary>The picture is whole: the screen gets it.</summary>
    public static void End(GraphicsDevice gd, SpriteBatch batch)
    {
        if (Wanted is { } wanted)
        {
            Wanted = null;
            int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
            var pixels = new uint[w * h];
            Read(gd, pixels);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] |= 0xff000000;
            wanted(w, h, pixels);
        }
        if (s_picture == null)
            return;
        s_drawing = false;
        gd.SetRenderTarget(null);
        if (Elsewhere != null)
        {
            Elsewhere(gd, batch, s_picture);
            gd.Clear(Color.Black);
        }
        var shown = Elsewhere == null ? s_picture : Instead;
        if (shown is not { IsDisposed: false })
            return;
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        batch.Draw(shown, Vector2.Zero, Color.White);
        batch.End();
    }
}
