using System;
using Microsoft.Xna.Framework;
using Triforge.Retro;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// RetroAchievements over the game: the small pictures of the achievements being tried now, at the bottom right (one goes as soon as it is
/// missed or earned), and the count of the one that just went up. With the pictures of the site, and how it goes in words.
/// </summary>
internal static class RetroSigns
{
    public const string Name = "RetroAchievements";

    /// <summary>How it goes, in a sentence for the player; null: all is well.</summary>
    public static string Said => RetroPlay.Now switch
    {
        RetroPlay.Stage.Connecting => EngineTexts.RetroConnecting,
        RetroPlay.Stage.NoGame => EngineTexts.RetroNoGame,
        RetroPlay.Stage.LogIn => EngineTexts.RetroLogIn,
        RetroPlay.Stage.NoConnection => EngineTexts.RetroNoConnection,
        RetroPlay.Stage.Mods => EngineTexts.RetroMods,
        RetroPlay.Stage.Edited => EngineTexts.RetroEdited,
        RetroPlay.Stage.Broken => EngineTexts.RetroBroken,
        _ => RetroPlay.Paused ? EngineTexts.RetroPaused : null,
    };

    /// <summary>One of the site's pictures in a box; until it is there, the Triforce.</summary>
    public static void Picture(UiPainter p, Rectangle box, string url)
    {
        if (RetroPlay.PictureOf(url) is not { } file || p.Photo(file, box) == Point.Zero)
            AchievementArt.Triforce(p, box, UiTheme.Gold);
    }

    public static void Badge(UiPainter p, Rectangle box, RetroAchievement a, bool earned) => Picture(p, box, earned ? a.Badge : a.LockedBadge ?? a.Badge);

    public static void Install() => UiScreens.AddHud(Draw);

    private static void Draw(UiPainter p)
    {
        if (RetroPlay.Now != RetroPlay.Stage.Playing || RetroPlay.Paused || Ram.main_module_index == 0x0e)
            return;   // (a text box or the game's menu: the place is theirs)
        float S = p.S;
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        float keep = p.Alpha, x = view.Right - 10 * S, y = view.Bottom - 10 * S;
        int size = (int)(30 * S);
        p.Alpha = keep * 0.85f;
        foreach (var a in RetroPlay.Challenges)
        {
            x -= size;
            Badge(p, new Rectangle((int)x, (int)(y - size), size, size), a, true);
            x -= 6 * S;
        }
        p.Alpha = keep;
        if (RetroPlay.Counting is not { Progress.Length: > 0 } c)
            return;
        float pad = 6 * S, line = p.LineHeight(UiTextSize.Small), icon = 22 * S, w = p.Measure(c.Progress, UiTextSize.Small).X + icon + pad * 3, h = Math.Max(icon, line) + pad * 2;
        var box = new Rectangle((int)(view.Right - 10 * S - w), (int)(y - (RetroPlay.Challenges.Count > 0 ? size + 8 * S : 0) - h), (int)w, (int)h);
        p.Alpha = keep * 0.92f;
        if (UiStyle.Classic)
            p.Fill(box, UiTheme.Panel);
        else
            p.Panel(box, UiMetal.Gold);
        p.Alpha = keep;
        Badge(p, new Rectangle((int)(box.X + pad), (int)(box.Y + (h - icon) / 2), (int)icon, (int)icon), c, false);
        p.Text(c.Progress, box.X + pad * 2 + icon, box.Y + (h - line) / 2, UiTheme.Text, UiTextSize.Small);
    }
}
