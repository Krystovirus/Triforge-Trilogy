using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>What a scene has over the game's picture: bars, a color, words, the skip sign; and what it does to the camera and the ground.</summary>
internal static class SceneStage
{
    /// <summary>A number on its way to another.</summary>
    internal sealed class Slide
    {
        private double _from, _to;
        private int _frame, _frames;

        public double Now => _frames == 0 || _frame >= _frames ? _to : Ease(_frame / (double)_frames);
        public double End => _to;

        private double Ease(double t) => _from + (_to - _from) * t * t * (3 - 2 * t);

        public bool To(double to, int frames)
        {
            (_from, _to, _frame, _frames) = (Now, to, 0, Math.Max(0, frames));
            return true;
        }

        public void Step() => _frame = Math.Min(_frame + 1, _frames);
    }

    public static readonly Slide Bars = new(), Fade = new(), Skip = new();
    public static uint Color = 0xff000000;
    public static int Shaking, WatchSpeed;
    public static SceneActor Watched;
    private static string s_words;
    private static double s_seen;
    private static bool s_installed, s_used;
    public static double Held;         // how long the skip button was held, 0 to 1
    public static int Sign;            // frames the skip sign is still seen

    public static void Say(string words, double seen)
    {
        if (words != null)
            Show();
        (s_words, s_seen) = (words, seen);
    }

    /// <summary>A scene begins.</summary>
    public static void Begin() => s_used = true;

    /// <summary>It has something over the picture (one that only leads people about draws nothing: the picture is made as without it).</summary>
    public static void Show()
    {
        s_used = true;
        if (s_installed)
            return;
        s_installed = true;
        HudDrawings.Instance.AddUnder(Under);
        HudDrawings.Instance.AddFixed(Over);
    }

    /// <summary>The scene is over: all it had goes. <paramref name="shakes"/>: the ground still shakes to its end (its last step).</summary>
    public static void End(bool atOnce, bool shakes = false)
    {
        (Watched, Held, Sign) = (null, 0, 0);
        if (!shakes)
            Shaking = 0;
        Say(null, 0);
        int frames = atOnce ? 0 : 30;
        if (Bars.End > 0) Bars.To(0, frames);
        if (Fade.End > 0) Fade.To(0, frames);
        if (Skip.End > 0) Skip.To(0, frames / 2);
        if (atOnce)
            HudDrawings.Instance.IsAway = false;
    }

    public static void Frame()
    {
        if (!s_used)
            return;
        Bars.Step();
        Fade.Step();
        Skip.Step();
        if (Sign > 0)
            Sign--;
        HudDrawings.Instance.IsAway = Bars.End > 0;
        if (Watched is { IsThere: true } who)
        {
            var (x, y) = who.Middle;
            GameCamera.Instance.PanTo(x, y, WatchSpeed);
        }
        if (Shaking <= 0)
            return;
        // (the game's own tremor, kept going)
        bool going = false;
        for (int k = 0; k < 5; k++)
            going |= Ram.ancilla_type[k] == 0x1d;
        if (!going && Ram.submodule_index == 0)
            GameEffects.Instance.Tremor();
        for (int k = 0; k < 5; k++)
            if (Ram.ancilla_type[k] == 0x1d)
                Ram.ancilla_item_to_link[k] = (byte)Math.Min(Shaking, 120);
        Shaking--;
    }

    // What is seen of the game. What lies under the HUD is drawn into its whole picture, of which the camera, close by, shows a part.
    private static Rectangle Seen(UiPainter p)
    {
        var g = p.GameView;
        if (!p.Under || Presentation.Hd.Lens.View == null)
            return g;
        var v = Presentation.Hd.Lens.Part;
        int left = g.X + (int)Math.Floor(v.X * g.Width), top = g.Y + (int)Math.Floor(v.Y * g.Height);
        return new Rectangle(left, top, g.X + (int)Math.Ceiling((v.X + v.Z) * g.Width) - left, g.Y + (int)Math.Ceiling((v.Y + v.W) * g.Height) - top);
    }

    private static void Under(UiPainter p)
    {
        var view = Seen(p);
        double color = 1 - (1 - Fade.Now) * (1 - Skip.Now);
        if (color > 0)
            p.Fill(view, (Skip.Now > 0 ? Microsoft.Xna.Framework.Color.Black : new Color(Color)) * (float)color);
        int high = (int)Math.Round(view.Height * Bars.Now);
        if (high <= 0)
            return;
        p.Fill(new Rectangle(view.X, view.Y, view.Width, high), Microsoft.Xna.Framework.Color.Black);
        p.Fill(new Rectangle(view.X, view.Bottom - high, view.Width, high), Microsoft.Xna.Framework.Color.Black);
    }

    private static void Over(UiPainter p)
    {
        float u = p.GameScale;
        if (s_words != null && s_seen > 0)
        {
            float bar = Seen(p).Height * (float)Bars.Now, y = Seen(p).Bottom - Math.Max(bar, 26 * u) + (Math.Max(bar, 26 * u) - 11 * u) / 2;
            var lines = s_words.Split('\n');
            y -= (lines.Length - 1) * 6.5f * u;
            foreach (string line in lines)
            {
                FightDrawing.Written(p, line, p.GameView.Center.X, y, 11 * u, Microsoft.Xna.Framework.Color.White * (float)s_seen, 0.5f);
                y += 13 * u;
            }
        }
        if (Sign <= 0)
            return;
        float seen = Math.Min(1, Sign / 15f), right = p.GameView.Right - 10 * u, top = p.GameView.Y + 8 * u, x = right;
        // (from its end: the words, and between them the button as the player has it, a key or the controller's)
        var button = GameCutscenes.Instance.SkipButton;
        bool drawn = System.Numerics.BitOperations.IsPow2((int)button);
        string[] words = Language.Say("Hold {0} to skip").Split("{0}");
        p.Alpha = seen;
        for (int i = words.Length - 1; i >= 0; i--)
        {
            string text = i > 0 && !drawn ? button + words[i] : words[i];
            FightDrawing.Written(p, text, x, top, 8 * u, Microsoft.Xna.Framework.Color.White, 1);
            x -= FightDrawing.TextWide(p, text, 8 * u);
            if (i == 0 || !drawn)
                continue;
            x -= p.GameButton(button, 0, 0, false) + 1.5f * u;
            p.GameButton(button, x, top + 4.5f * u);
            x -= 1.5f * u;
        }
        p.Alpha = 1;
        int wide = (int)(60 * u);
        p.Fill(new Rectangle((int)right - wide, (int)(top + 11 * u), wide, (int)(2 * u)), Microsoft.Xna.Framework.Color.White * (0.25f * seen));
        p.Fill(new Rectangle((int)right - wide, (int)(top + 11 * u), (int)(wide * Held), (int)(2 * u)), UiTheme.Gold * seen);
    }
}
