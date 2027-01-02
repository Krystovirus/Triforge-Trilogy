using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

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
/// <para>
/// It is the window's size, or the one chosen for a full screen of another shape (<see cref="Shape"/>): whoever wants its size asks
/// <see cref="Size"/>, never the back buffer's; whoever reads the mouse or the fingers passes them through <c>OnPicture</c>.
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

    /// <summary>
    /// The picture's own size when it has not the window's shape (null: the window's size): 2560 x 1440 chosen for the full screen of a
    /// 3440 x 1440 one. Shown in the middle, as large as it fits, black around it.
    /// </summary>
    public static Point? Shape { get; set; }

    /// <summary>The picture's size, in pixels.</summary>
    public static Point Size(GraphicsDevice gd) => s_always && Shape is { X: > 0, Y: > 0 } shape ? shape
        : new(Math.Max(1, gd.PresentationParameters.BackBufferWidth), Math.Max(1, gd.PresentationParameters.BackBufferHeight));

    // Where it is shown in the window, when it has a shape of its own (empty: the whole window).
    private static Rectangle s_place;
    private static Point s_size;

    /// <summary>The largest <paramref name="picture"/> that fits in <paramref name="window"/> with its own shape, in its middle.</summary>
    public static Rectangle Middle(Point picture, Point window)
    {
        double by = Math.Min((double)window.X / picture.X, (double)window.Y / picture.Y);
        int w = Math.Min(window.X, (int)Math.Round(picture.X * by)), h = Math.Min(window.Y, (int)Math.Round(picture.Y * by));
        return new((window.X - w) / 2, (window.Y - h) / 2, w, h);
    }

    private static Vector2 OnPicture(Vector2 at) => new((at.X - s_place.X) * s_size.X / s_place.Width, (at.Y - s_place.Y) * s_size.Y / s_place.Height);

    /// <summary>The mouse as the system gives it, at its place on the picture.</summary>
    public static MouseState OnPicture(MouseState m)
    {
        if (s_place.IsEmpty)
            return m;
        var at = OnPicture(m.Position.ToVector2());
        return new((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y), m.ScrollWheelValue, m.LeftButton, m.MiddleButton, m.RightButton, m.XButton1, m.XButton2, m.HorizontalScrollWheelValue);
    }

    /// <summary>The fingers as the system gives them, at their places on the picture.</summary>
    public static TouchCollection OnPicture(TouchCollection touches)
    {
        if (s_place.IsEmpty || touches.Count == 0)
            return touches;
        var moved = new TouchLocation[touches.Count];
        for (int i = 0; i < moved.Length; i++)
            moved[i] = new(touches[i].Id, touches[i].State, OnPicture(touches[i].Position));
        return new(moved);
    }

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
        (s_size, s_place) = (Size(gd), default);
        if (s_always && Shape != null)
            s_place = Middle(s_size, new(gd.PresentationParameters.BackBufferWidth, gd.PresentationParameters.BackBufferHeight));
        if (!s_always && Elsewhere == null)
        {
            s_picture?.Dispose();
            s_picture = null;
            return;
        }
        var (w, h) = s_size;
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

    /// <summary>What is drawn on the window so far, rows from the top (its whole size: <see cref="Size"/>).</summary>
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
            var (w, h) = Size(gd);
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
        if (shown == s_picture && !s_place.IsEmpty)
        {
            gd.Clear(Color.Black);
            batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, s_place.Width % s_size.X == 0 && s_place.Height % s_size.Y == 0 ? SamplerState.PointClamp : SamplerState.LinearClamp);
            batch.Draw(shown, s_place, Color.White);
            batch.End();
            gd.Viewport = new Viewport(0, 0, s_size.X, s_size.Y);   // (who asks for the window's size between two pictures: the picture's)
            return;
        }
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        batch.Draw(shown, Vector2.Zero, Color.White);
        batch.End();
    }
}
