using System;
using System.IO;
using Microsoft.Xna.Framework;
using Triforge.Modding;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The game's title screen (<c>Game.Ui.Title</c>): the triforce, the logo and the sword (module 0, the intro). Once it
/// waits for the player it turns into the attract mode (the story told) after a while, and Start leaves it for the file
/// select. A mod's menu over it (a <see cref="ModScreen"/> with <see cref="ModScreen.RunsGame"/>) keeps it up with
/// <see cref="Stays"/> and leaves it with <see cref="ToFileSelect"/>.
/// </summary>
public sealed class TitleScreen
{
    /// <summary>The one TitleScreen (<c>Game.Ui</c> gives it).</summary>
    internal static readonly TitleScreen Instance = new();

    private TitleScreen() { }

    /// <summary>The intro is on: the title screen being built or shown (not the attract mode, not the file select).</summary>
    public bool IsShown => main_module_index == 0;

    /// <summary>
    /// The title is all there and waits for the player: the logo up (with its sword, or its subtitle card in the
    /// versions without one), Start taken.
    /// </summary>
    public bool IsWaiting => main_module_index == 0 && (GameCode.Has(CodeDifference.TitleWithoutSword)
        ? submodule_index == 7
        : submodule_index == 8 || submodule_index == 7 && (byte)palette_filter_countdown == 0);   // Intro_FadeInBg's fade done

    /// <summary>The attract mode is on (the story told after the title's wait).</summary>
    public bool IsAttractMode => main_module_index == 0x14;

    /// <summary>
    /// The title keeps waiting instead of turning into the attract mode (set by the mod showing a menu over it; false
    /// gives the game its own wait back). Set for every title until unset.
    /// </summary>
    public bool Stays { get; set; }

    /// <summary>
    /// Leaves the title for the file select, as Start does there (the music fades, the file select builds itself);
    /// false when the title is not on (the attract mode, a game playing).
    /// </summary>
    public bool ToFileSelect()
    {
        if (main_module_index != 0 || submodule_index < 2)
            return false;   // (its first steps clear the memory the file select needs)
        Ending.FadeMusicAndResetSRAMMirror();
        return true;
    }

    /// <summary>
    /// The number of the game file (1-3) the game goes straight into, with no title, no file select and no question where to start; null (at
    /// first): the game's own way. A new game file is made when that one is empty (<see cref="GameStory.NewFile"/> says what it
    /// begins with). For a mod that is a game of its own: set it as the mod loads. It counts each time the game would show its title, after a
    /// Reset or a Game over too. The screen stays black meanwhile, and nothing is heard.
    /// </summary>
    /// <example><code>
    /// Game.Ui.Title.StraightToFile = 1;
    /// Game.Sound.GameOff = true;       // the mod has its own music and sounds
    /// </code></example>
    public int? StraightToFile
    {
        get => _straight;
        set
        {
            if (value is < 1 or > 3)
                throw new ArgumentOutOfRangeException(nameof(value), "a game file is 1, 2 or 3");
            _straight = value;
            GameStory.Instance.Refresh();   // (where to start: not asked)
            GameSound.Instance.Refresh();
            if (value != null && !_coverAdded)
            {
                _coverAdded = true;
                HudDrawings.Instance.AddFixed(p =>
                {
                    if (IsGoingStraight)
                        p.Fill(p.GameView, Color.Black);
                });
            }
        }
    }

    /// <summary>
    /// Leaves the title, or the file select, straight for that game file (1-3), made when it is empty: "Continue" and "New game" of a title of the
    /// mod's own (<see cref="Replace"/>). False when neither shows.
    /// </summary>
    public bool ToFile(int file)
    {
        if (file is < 1 or > 3)
            throw new ArgumentOutOfRangeException(nameof(file), "a game file is 1, 2 or 3");
        if (!Engine.Play.FileStart.IsPossible)
            return false;
        _to = file;
        return true;
    }

    private int? _straight, _to;
    private bool _coverAdded, _asking, _choosing;   // (choosing: the player did not want that file, the file select is theirs)

    /// <summary>On the way straight into a game file: nothing of the title is seen nor heard.</summary>
    internal bool IsGoingStraight => _straight != null && !_choosing && !GameStarts.Making && !EditorTest.Started && main_module_index is 0 or 1 or 5 or 0x14;

    /// <summary>After a frame of the game, before anything looks at it: into the game file asked for.</summary>
    internal void AfterFrame()
    {
        if (main_module_index == 0 && submodule_index < 2)
            _choosing = false;
        if (_straight != null)
            GameSound.Instance.Refresh();
        if ((_to ?? (IsGoingStraight ? _straight : null)) is not int file || !Engine.Play.FileStart.IsPossible)
            return;
        // (a file saved with other mods: the player is asked, as on the file select, which they have if they say no)
        if (!Engine.Play.Replay.Playing)
        {
            bool allowed = SaveMods.IsAllowed(file);
            if (_asking && !allowed)
            {
                (_asking, _choosing, _to) = (false, true, null);
                if (main_module_index == 0)
                    ToFileSelect();
                return;
            }
            _asking = SaveMods.Choosing(file, 0x80) == 0;
            if (_asking)
                return;
        }
        _to = null;
        if (!GameFile.Instance.HasSave(file))
        {
            Engine.Play.FileStart.MakeNew(file);
            ModHooks.FileMadeNew(file);
        }
        Engine.Play.FileStart.Play(file);
    }

    private Action<UiPainter> s_own;
    private bool s_drawAdded;
    private static readonly Color kBack = new(22, 13, 19), kName = new(240, 196, 120), kHint = new(235, 222, 214);

    /// <summary>
    /// A title screen of one's own, drawn over the whole game view while the game's title is on (its intro and its
    /// wait); the title then waits for Start (<see cref="Stays"/>: no attract mode, the game's story not being the
    /// mod's). The painter draws in the game view (<see cref="UiPainter.GameView"/>). Null: the game's title again.
    /// </summary>
    public void Replace(Action<UiPainter> draw)
    {
        s_own = draw;
        Stays = draw != null;
        if (draw != null && !s_drawAdded)
        {
            s_drawAdded = true;
            HudDrawings.Instance.Add(p =>
            {
                if (s_own != null && (IsShown || IsAttractMode)) s_own(p);
            });
        }
    }

    /// <summary>A title of one's own: a name on a plain dark screen, "Press Start" under it once the title waits.</summary>
    public void ReplaceWithName(string name) => Replace(p => DrawOwn(p, null, name ?? ""));

    /// <summary>A title of one's own: a picture file (its full path) over the whole view, "Press Start" under it once the title waits.</summary>
    public void ReplaceWithPicture(string path) => Replace(p => DrawOwn(p, path, ""));

    /// <summary>The game's own title is replaced (<see cref="Replace"/>).</summary>
    public bool IsReplaced => s_own != null;

    private void DrawOwn(UiPainter p, string picture, string name)
    {
        var v = p.GameView;
        p.Fill(v, kBack);
        if (picture != null && File.Exists(picture)) p.Photo(picture, v);
        else p.TextCentered(name, v.Center.X, v.Y + v.Height * 0.34f, kName, UiTextSize.Title, 2.2f);
        if (IsWaiting) p.TextCentered(Language.Say("Press Start"), v.Center.X, v.Y + v.Height * 0.74f, kHint, UiTextSize.Normal);
    }

    /// <summary>Back to the title from anywhere (as the pause menu's Reset: a game playing is left unsaved).</summary>
    public void Show() => GameHost.Services.ResetToTitle();
}
