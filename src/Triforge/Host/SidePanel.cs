using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.Host.Panel;
using Triforge.Host.Rendering;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.Presentation;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The panel beside the game's picture: the hearts and the counters, the items (touched, they go on Y), the map, a menu of a mod's. On the
/// second screen of a device that has two (<see cref="SecondScreen"/>), else under the picture on a phone held upright
/// (<see cref="Upright"/>). It is drawn into a picture of its own a few times a second, and that picture shown. The player may want the two
/// screens the other way round: the game's picture goes on the second one, and the panel has the window.
/// </summary>
internal sealed class SidePanel
{
    private const int kEvery = 66;   // milliseconds between two drawings: nothing on it moves fast

    private readonly PanelPainter _painter = new();
    private readonly Gestures _gestures = new(), _onGame = new();
    private RenderTarget2D _picture;
    private long _drawn;
    private bool _touched, _fresh;
    private Rectangle _under;        // its place in the window, under the picture (empty: not there)

    /// <summary>The game's HUD shows on the panel, and the player wants it there only.</summary>
    public static bool HasHud { get; private set; }

    private static Point Second => SettingsStore.General.Display.SecondScreen == SecondScreenMode.Never || SecondScreen.Show == null ? Point.Zero : SecondScreen.Size;

    // Its size beside a second screen: that screen's, or the window's when the game took that screen.
    private Point Beside => _away ? _window : Second;
    private static float DensityBeside => TouchPad.Elsewhere == null && Second != Point.Zero ? SecondScreen.Density : TouchPad.Density;
    private bool _away;      // the game is on the second screen
    private Point _window;

    // The game on the second screen, the panel here: with something else than a finger to play (the pad would have no place).
    private void Swap(Viewport window, Point second)
    {
        _window = new Point(window.Width, window.Height);
        bool away = second != Point.Zero && SettingsStore.General.Display.SwapScreens && !TouchPad.Touching && !TouchPad.Editing && window.Width >= window.Height;
        if (away == _away)
            return;
        _away = away;
        SecondScreen.Note(away ? "the game goes on the second screen, the panel here" : "the game is back here");
        SecondScreen.Forget();
        TouchPad.Elsewhere = away ? SecondScreen.AsTouches : null;
        WindowPicture.Elsewhere = away ? Give : null;
        WindowPicture.Instead = null;
        _touched = true;
    }

    private void Give(GraphicsDevice gd, SpriteBatch batch, Texture2D game)
    {
        long from = Stopwatch.GetTimestamp();
        bool shown = SecondScreen.Show(gd, batch, game);
        SecondScreen.Took(Stopwatch.GetElapsedTime(from).TotalMilliseconds, shown);
    }

    /// <summary>Link is in the game (not the title, the choice of the game file, the ending), and the game is the player's (not the speed test's).</summary>
    internal static bool Playing => SpeedTest.Running == null && SettingsStore.CurrentFile != 0 && Ram.main_module_index is >= 0x06 and < 0x19 and not 0x14;

    /// <summary>Once an update, after the fingers are read: where the panel is, and what is touched on it.</summary>
    public void Update(Viewport window, int gameWidth, int gameHeight)
    {
        SecondScreen.TakeNotes();
        Swap(window, Second);
        var second = Beside;
        _under = second == Point.Zero && Upright.Is(window.Width, window.Height)
            ? Upright.Parts(window.Width, window.Height, gameWidth, gameHeight).Panel : Rectangle.Empty;
        bool shown = second != Point.Zero || PanelPainter.Fits(_under.Size);
        WorldMapArt.OnPanel = shown;
        HasHud = shown && Playing && SettingsStore.General.Display.HudOnPanel && PanelPainter.HasStatus(second != Point.Zero ? second : _under.Size);
        var lower = Api.LowerScreen.Instance;
        (lower.IsShown, lower.HasStatus) = (shown && Playing, HasHud);

        _menuPlace = shown && Playing ? PanelPainter.MenuPlace(second != Point.Zero ? second : _under.Size) : Rectangle.Empty;
        if (_menuPlace.IsEmpty)
            _painter.Menus.Leave();

        // (a replay plays by itself: nothing to touch)
        // (a screen of a mod's that is the game played, its own pages under it: they are touched too)
        bool own = Api.ModScreens.Instance.RunsGame && (lower.Items.IsReplaced || lower.Map.IsReplaced || lower.Status.IsReplaced);
        bool free = Playing && !UiScreens.IsOpen && (!Api.ModScreens.Instance.IsOpen || own) && (!ReplayPlayer.Active || ReplayPlayer.Live);
        if (_away)
        {
            if (free)
                foreach (var f in TouchPad.OnWindow)
                    Finger(f);
        }
        else
            while (SecondScreen.TakeTouch(out var finger))
                if (free && second != Point.Zero)
                    Finger(finger);
        if (free && TouchPad.Finger is { } on && (on.Down || on.Released) && _under.Contains(on.Start))
            Finger(on with { At = on.At - _under.Location.ToVector2(), Start = on.Start - _under.Location.ToVector2(), Second = on.Second - _under.Location.ToVector2() });
        else if (free)
        {
            // on the game's own map of a dungeon two fingers go to another floor, as the cross does
            int floor = _onGame.Read(TouchPad.Finger, TouchPad.Density).Floor;
            if (floor != 0 && Ram.main_module_index == 14 && Ram.submodule_index == 3)
                TouchPad.Press(floor > 0 ? SnesButton.Up : SnesButton.Down);
        }
        if (!free)
        {
            _fingers.Clear();
            _held = default;
            _painter.EndPinch();
        }
    }

    private Rectangle _menuPlace;   // the menu's, in the panel (empty: another page)
    private readonly List<TouchPad.FingerState> _fingers = new();   // on the menu, since the game's last frame
    private long _updated;

    // On the menu, it is the menu's (with the game's next frame); elsewhere what is under it as it comes down.
    private void Finger(TouchPad.FingerState finger)
    {
        if (_menuPlace.Contains(finger.Start))
        {
            var by = _menuPlace.Location.ToVector2();
            _fingers.Add(finger with { At = finger.At - by, Start = finger.Start - by, Second = finger.Second - by });
        }
        else
        {
            var two = _gestures.Read(finger, DensityBeside);
            if (_painter.Give(finger, two) || _painter.Take(finger, two))
                _touched = true;
            else if (finger.Pressed)
                _touched |= _painter.Touch(finger.At.ToPoint());
        }
    }

    /// <summary>
    /// After the game's frames, not only when a picture is due: the menu's update. A mod that opens its screen with a key sees
    /// the key in its own frame first, as without the panel.
    /// </summary>
    public void AfterFrames()
    {
        long now = Environment.TickCount64;
        double seconds = Math.Min(0.1, (now - _updated) / 1000.0);
        _updated = now;
        if (_menuPlace.IsEmpty || !Playing)
            return;
        var menus = _painter.Menus;
        float density = DensityBeside;
        for (int i = 0; i < _fingers.Count - 1; i++)
            menus.Update(0, _fingers[i], density);
        menus.Update(seconds, _fingers.Count != 0 ? _fingers[^1] : _held, density);
        menus.TakeChosen();
        _touched |= _fingers.Count != 0 || UiScreens.BesideRuns;
        if (_fingers.Count != 0)
            _held = _fingers[^1] with { Pressed = false, Released = false };
        _fingers.Clear();
    }

    private TouchPad.FingerState _held;   // where the finger was left on the menu: it may be still

    /// <summary>Before the game's picture: the panel's own drawn again when it is time.</summary>
    public void Prepare(GraphicsDevice gd, SpriteBatch batch, ShaderPipeline shaders)
    {
        var second = Beside;
        var size = second != Point.Zero ? second : _under.Size;
        if (size.X < 16 || size.Y < 16)
        {
            _picture?.Dispose();
            WindowPicture.Instead = _picture = null;
            return;
        }
        long now = Environment.TickCount64;
        bool resized = _picture == null || _picture.Width != size.X || _picture.Height != size.Y || _picture.IsContentLost;
        if (!resized && !_touched && now - _drawn < kEvery)
            return;
        // Under an open screen the game waits, and the menu keeps its last picture: the same mod's screen may be the one open,
        // and the two share what they draw (the Randomizer's tracker: one picture of the world, made again for each size).
        if (!resized && !_menuPlace.IsEmpty && UiScreens.IsOpen)
            return;
        (_drawn, _touched, _fresh) = (now, false, true);
        if (resized)
        {
            _picture?.Dispose();
            _picture = new RenderTarget2D(gd, size.X, size.Y, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        try
        {
            var view = _painter.MapWanted(size, Playing);
            _touched = _painter.Zooming;   // (drawn at each picture meanwhile)
            var ground = view is { } wanted ? shaders.PanelMap(wanted) : null;
            gd.SetRenderTarget(_picture);
            gd.Clear(UiTheme.Top);
            UiScreens.PaintPart(batch, gd, p => _painter.Draw(p, Playing, view, ground));
            _touched |= _painter.PageMoves;
            if (Playing)
                UiScreens.DrawBeside(batch, gd, _menuPlace);
        }
        catch (Exception ex) { GameLog.LogOnce("panel", $"the panel beside the game: {ex.Message}\n{ex.StackTrace}"); }
        finally { WindowPicture.Set(gd); }
        WindowPicture.Instead = _away ? _picture : null;
    }

    /// <summary>After the game's picture: the panel under it, or on the second screen.</summary>
    public void Show(GraphicsDevice gd, SpriteBatch batch)
    {
        if (_picture == null || _away)
            return;
        if (Second != Point.Zero)
        {
            if (_fresh)
            {
                long from = Stopwatch.GetTimestamp();
                _fresh = !SecondScreen.Show(gd, batch, _picture);
                SecondScreen.Took(Stopwatch.GetElapsedTime(from).TotalMilliseconds, !_fresh);
            }
            return;
        }
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        batch.Draw(_picture, _under, Color.White);
        batch.End();
    }
}
