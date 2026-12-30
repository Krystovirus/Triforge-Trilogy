using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation;

namespace Triforge.Host.Rendering;

/// <summary>
/// What is drawn over the game's picture, in this order: the FPS counters, the sound and turbo badges, the HD
/// screens' HUD and screens (Presentation.Ui.UiScreens), a mod's screen (its canvas over the dimmed game), the pause key's sign.
/// </summary>
public sealed class Overlays
{
    private readonly GraphicsDevice _gd;
    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private Api.Canvas _modCanvas;
    private Texture2D _modCanvasTexture;

    public Overlays(GraphicsDevice gd, SpriteBatch spriteBatch, Texture2D pixel)
    {
        _gd = gd;
        _spriteBatch = spriteBatch;
        _pixel = pixel;
    }

    /// <param name="speed">the game's speed for the turbo badge</param>
    public void Draw(Rectangle picture, int snesWidth, int snesHeight, int speed, bool paused)
    {
        PerfCounter.OnDraw();
        // (the signs of the corner, about 56 x 30 game pixels, beside the touch screen's buttons)
        float px = (float)picture.Width / snesWidth;
        var corner = Presentation.Input.TouchPad.ClearCorner(picture, (int)(56 * px), (int)(30 * px));
        PerfCounter.Draw(_spriteBatch, _gd, corner, snesWidth, AudioIcons.Margin);
        int perfH = PerfCounter.ScreenHeight;
        if (!Recorder.Active)   // a trailer's rush is recorded with the music off: no crossed-out note on it
            AudioIcons.Draw(_spriteBatch, _gd, corner, snesWidth, perfH != 0 ? perfH + 2 : 0, speed);
        Presentation.Ui.UiScreens.DrawHud(_spriteBatch, _gd, picture, snesWidth, snesHeight);
        DrawMapHints(picture, snesWidth, snesHeight);
        Presentation.Ui.UiScreens.Draw(_spriteBatch, _gd, picture, snesWidth, snesHeight);
        DrawModScreen(picture, snesWidth, snesHeight);
        if (paused)
            Presentation.Ui.UiScreens.DrawPaused(_spriteBatch, _gd, picture, snesWidth, snesHeight);
    }

    /// <summary>The touch screen's controller (Android), over everything; its letters in the UI's font.</summary>
    public void DrawTouchPad()
    {
        if (!Presentation.Input.TouchPad.Shown)
            return;
        Presentation.Input.TouchPad.Draw(_spriteBatch, _pixel);
        var font = Presentation.Ui.UiTheme.TitleFont;
        if (font == null)
            return;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        foreach (var (name, center, height, width) in Presentation.Input.TouchPad.Labels())
        {
            string[] lines = name.Split('\n').Select(l => Presentation.Ui.UiLetters.Safe(font, l)).ToArray();
            float wide = lines.Max(l => font.MeasureString(l).X), line = font.LineSpacing, scale = Math.Min(height / line, Math.Min(width / wide, width / (line * lines.Length)));
            for (int i = 0; i < lines.Length; i++)
                _spriteBatch.DrawString(font, lines[i], center + new Vector2(0, (i - (lines.Length - 1) / 2f) * line * scale), Color.White * Presentation.Input.TouchPad.LetterAlpha, 0,
                    new Vector2(font.MeasureString(lines[i]).X / 2, line / 2), scale, SpriteEffects.None, 0);
        }
        _spriteBatch.End();
    }

    // The HD map's controls, with the player's own buttons, along the bottom of the picture while its view is free.
    private void DrawMapHints(Rectangle picture, int snesWidth, int snesHeight)
    {
        if (!WorldMapCamera.Active)
            return;
        Presentation.Ui.UiScreens.Paint(_spriteBatch, _gd, picture, snesWidth, snesHeight, p =>
        {
            float lh = p.LineHeight(Presentation.Ui.UiTextSize.Small), pad = 10 * p.S;
            int bandH = (int)(lh + 2 * pad);
            var band = new Rectangle(picture.X, picture.Bottom - bandH, picture.Width, bandH);
            p.Fill(band, Color.Black * 0.55f);
            if (p.Touching)
                return;
            float x = picture.X + 24 * p.S, y = band.Y + pad, middle = y + lh / 2;
            Hint(Language.Say("Zoom in"), Button(Api.Buttons.R));
            Hint(Language.Say("Zoom out"), Button(Api.Buttons.L));
            Hint(Language.Say("Move"), p.GameWays(x, middle));
            Hint(WorldMapCamera.Moved ? Language.Say("Whole map") : Language.Say("Close"), Button((Api.Buttons)WorldMapCamera.MapButton));

            // what the button just drawn does, after it
            void Hint(string what, float width)
            {
                x += width + 7 * p.S;
                x += p.Text(what, x, y, Presentation.Ui.UiTheme.Dim, Presentation.Ui.UiTextSize.Small) + 18 * p.S;
            }

            // the game's own picture where the player has nothing on this device for it, a mod's where one gave its own
            float Button(Api.Buttons b)
            {
                var pictures = Api.ButtonGraphics.Instance;
                if (Presentation.Ui.UiPainter.HasGameButton(Api.GameControls.Snes(b)) && !pictures.IsReplaced(b))
                    return Api.ModPainting.GameButton(p, b, x, middle);
                var picture = pictures.Of(b);
                int k = Math.Max(1, (int)Math.Round((lh + 2 * p.S) / 11f)), w = picture.FrameWidth * k, h = picture.FrameHeight * k;
                Api.ModPainting.Image(p, picture, 0, new Rectangle((int)x, (int)(middle - h / 2f), w, h));
                return w;
            }
        });
    }

    private void DrawModScreen(Rectangle picture, int snesWidth, int snesHeight)
    {
        if (!Api.ModScreens.Instance.IsOpen)
            return;
        if (_modCanvas == null || _modCanvas.Width != snesWidth || _modCanvas.Height != snesHeight)
        {
            _modCanvas = Api.ModScreens.Instance.NewCanvas(snesWidth, snesHeight);
            _modCanvasTexture?.Dispose();
            _modCanvasTexture = new Texture2D(_gd, snesWidth, snesHeight, false, SurfaceFormat.Color);
        }
        if (!Api.ModScreens.Instance.Draw(_modCanvas))
            return;
        _modCanvasTexture.SetData(Api.ModScreens.Instance.PixelsOf(_modCanvas));
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, null);
        if (Api.ModScreens.Instance.DimsGame)
            _spriteBatch.Draw(_pixel, picture, new Color(0, 0, 0, 150));   // dim the paused game
        _spriteBatch.Draw(_modCanvasTexture, picture, Color.White);
        _spriteBatch.End();
    }
}
