using System;
using Microsoft.Xna.Framework.Input;
using Triforge.Engine.Play;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The mouse over the game being played: where it points, in the world and in the picture, its buttons and its wheel, as they
/// are for the coming frame. For a mod played with the mouse; most players use a controller, so what it does needs buttons too.
/// Kept in the replays and the bug reports as the game's buttons are, from the first time a mod reads it: what it changes in the
/// game happens again the same. A mod's own screens have theirs (<see cref="ScreenInput"/>).
/// </summary>
public sealed class GameMouse
{
    /// <summary>The one GameMouse (<c>Game</c> gives it).</summary>
    internal static readonly GameMouse Instance = new();

    private GameMouse() { }

    private const float kPart = 16;   // the pointer is kept by sixteenths of a game pixel

    private readonly GameMouseButton _left = new(), _right = new(), _middle = new();
    private bool _used, _waits;
    private int? _wheelAt;
    private PointerInput _now;
    private int _x, _y;

    // what is read is read from the next frame on: nothing is asked of the system nor kept in the replays before
    private PointerInput Now { get { _used = true; return _now; } }

    /// <summary>It is over the game's picture, and the game's window is in front: else its place is where it was last.</summary>
    public bool IsOver => (Now.Buttons & 128) != 0;

    /// <summary>Where it points in the world, x: world pixels, as <see cref="Actor.X"/> (the wide picture's sides too).</summary>
    public int X { get { _ = Now; return _x; } }
    /// <summary>Where it points in the world, y: world pixels, as <see cref="Actor.Y"/>.</summary>
    public int Y { get { _ = Now; return _y; } }

    /// <summary>Where it points in the game's picture, x: game pixels from the left of the 256-wide view (the wide sides are
    /// negative / past 256), by parts of a pixel. <see cref="UiPainter.GamePoint"/> takes it, to draw there.</summary>
    public float PictureX => Now.X / kPart;
    /// <summary>Where it points in the game's picture, y: game pixels from its top.</summary>
    public float PictureY => Now.Y / kPart;

    /// <summary>Its left button.</summary>
    public GameMouseButton Left { get { _ = Now; return _left; } }
    /// <summary>Its right button.</summary>
    public GameMouseButton Right { get { _ = Now; return _right; } }
    /// <summary>Its middle button (the wheel pressed).</summary>
    public GameMouseButton Middle { get { _ = Now; return _middle; } }

    /// <summary>The steps its wheel was turned since the frame before: above 0 away from the player, below 0 toward them.</summary>
    public int Wheel => Now.Wheel;

    /// <summary>
    /// The system's pointer shows over the game too (false at first: only over the menus). A mod that draws its own leaves it off.
    /// </summary>
    public bool ShowsPointer { get; set; }

    /// <summary>
    /// The way from an actor to where it points: 0 to the right, a quarter turn (π/2) downward, π or -π to the left, -π/2 upward.
    /// From the actor's middle.
    /// </summary>
    public float AngleFrom(Actor actor)
    {
        var (x, y) = From(actor);
        return MathF.Atan2(y, x);
    }

    /// <summary>The way an actor looks to face where it points, among the game's four.</summary>
    public Facing FacingFrom(Actor actor)
    {
        var (x, y) = From(actor);
        return Math.Abs(x) > Math.Abs(y) ? x < 0 ? Facing.Left : Facing.Right : y < 0 ? Facing.Up : Facing.Down;
    }

    /// <summary>
    /// The directions to hold to go from an actor toward where it points, among the game's eight; None when it is nearer than
    /// <paramref name="near"/> pixels. For <see cref="InputArgs.Held"/>: one key and the mouse are enough to walk.
    /// </summary>
    public Buttons WayFrom(Actor actor, int near = 6)
    {
        var (x, y) = From(actor);
        if (x * x + y * y < near * near)
            return Buttons.None;
        // eight equal parts of the turn: a direction counts from 22.5 degrees on
        const float kSlope = 0.41421356f;
        var way = Buttons.None;
        if (Math.Abs(x) > Math.Abs(y) * kSlope) way |= x < 0 ? Buttons.Left : Buttons.Right;
        if (Math.Abs(y) > Math.Abs(x) * kSlope) way |= y < 0 ? Buttons.Up : Buttons.Down;
        return way;
    }

    private (float X, float Y) From(Actor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        _ = Now;
        var (cx, cy) = actor.Center;
        return (_x - cx, _y - cy);
    }

    // ---------------------------------------------------------------- the engine

    /// <summary>A screen is open over the game: a button still down as it closes is not for the game.</summary>
    internal void ScreenOpen() => _waits = true;

    /// <summary>What the player does with it, before a frame of the game; nothing until a mod has read it.</summary>
    internal PointerInput OfPlayer()
    {
        if (!_used)
            return default;
        var scripted = InputDevice.ScriptedMouse?.Invoke();
        if (scripted == null && !InputBindings.WindowActive)
        {
            _wheelAt = null;
            return _now with { Buttons = 0, Wheel = 0 };
        }
        var m = scripted ?? Presentation.WindowPicture.OnPicture(Mouse.GetState());
        var (window, width, height) = HudPlaces.View;
        bool over = window.Contains(m.Position) && !UiScreens.TakesKeyboard;
        int down = (m.LeftButton == ButtonState.Pressed ? 1 : 0) | (m.RightButton == ButtonState.Pressed ? 2 : 0) | (m.MiddleButton == ButtonState.Pressed ? 4 : 0);
        _waits &= down != 0;
        int steps = Math.Clamp((m.ScrollWheelValue - (_wheelAt ?? m.ScrollWheelValue)) / 120, -100, 100);
        _wheelAt = (_wheelAt ?? m.ScrollWheelValue) + steps * 120;
        var at = HudPlaces.InGame(m.Position);
        static short Kept(float v) => (short)Math.Clamp(MathF.Round(v * kPart), short.MinValue, short.MaxValue);
        return new PointerInput(Kept(at.X), Kept(at.Y), (byte)((_waits || !over ? Held(down) : down) | (over ? 128 : 0) | (MirrorWorld.World ? 64 : 0)), (sbyte)(over ? steps : 0));
    }

    // off the picture a button is not pressed anew; the ones already held stay so (something dragged out of it)
    private int Held(int down) => _waits ? 0 : down & _now.Buttons & 7;

    /// <summary>A frame of the game begins: the mouse as it is for it (the player's, or the replay's).</summary>
    internal void BeforeFrame()
    {
        _now = Replay.Pointer;
        if (!_used)
            return;
        _left.Frame((_now.Buttons & 1) != 0);
        _right.Frame((_now.Buttons & 2) != 0);
        _middle.Frame((_now.Buttons & 4) != 0);
        // in the world: as the last frame's picture shows it (the wide camera moves the world in it, never the HUD)
        ZeldaRtl.ComputeSideSpace(false, out _, out _, out _, out int shiftX, out int shiftY);
        float across = (_now.Buttons & 64) != 0 ? 256 - _now.X / kPart : _now.X / kPart;   // (the world mirrored)
        _x = (int)MathF.Floor(across) + GameCamera.Instance.X + shiftX;
        _y = (int)MathF.Floor(_now.Y / kPart) + GameCamera.Instance.Y - shiftY;
    }
}

/// <summary>A button of the mouse, for the coming frame of the game (<see cref="GameMouse"/>).</summary>
public sealed class GameMouseButton
{
    internal GameMouseButton() { }

    /// <summary>It is held.</summary>
    public bool IsHeld { get; private set; }
    /// <summary>It was not held at the frame before, and is now.</summary>
    public bool IsPressed { get; private set; }
    /// <summary>It was held at the frame before, and is no longer.</summary>
    public bool IsReleased { get; private set; }

    internal void Frame(bool held) => (IsPressed, IsReleased, IsHeld) = (held && !IsHeld, !held && IsHeld, held);
}
