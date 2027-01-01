using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// A cutscene: steps run one after the other, one game frame at a time, while the player's buttons are ignored
/// (except to read texts): Link walks where it says with the game's own walking (walls, slopes and animations as
/// when the player walks), the camera moves, texts show, the mod's own actions run.
/// <code>
/// new Cutscene()
///     .Walk(Game.Link.X, Game.Link.Y - 48).Face(Facing.Down)
///     .CameraTo(Game.Link.X + 96, Game.Link.Y).Wait(60).Say("Look!").CameraBack()
///     .Do(() => Game.Sound.PlayEffect(SoundEffect.SwordSwing1))
///     .Start();
/// </code>
/// One cutscene runs at a time; starting one while another runs queues it after.
/// </summary>
public sealed partial class Cutscene
{
    /// <summary>A new cutscene, empty: add its steps, then play it.</summary>
    public Cutscene() { }

    private readonly List<Func<Step>> _steps = new();

    // A step: returns true when it is done; Buttons: what Link's controller holds this frame.
    private sealed class Step
    {
        public Func<int, bool> Update;   // frame of the step (0 first) -> done
        public Buttons Held;
        public bool PassButtons;          // the player's own buttons (to read a text)
        public Action Skip;               // what is left of it, done at once
        public bool Stops;                // a scene skipped goes on from here
        public bool ForAll;               // everybody's: the other players' buttons are nobody's, the enemies stand still
        public bool Stirs;                // (not yet: what Link carries or threw is still to land)
        public Action Cut;                // stopped in the middle (its boxes closed, its people let go)
    }

    /// <summary>Link walks to world point (x, y) (his top left), the game's way; he stops if he cannot go on.</summary>
    public Cutscene Walk(int x, int y)
    {
        _steps.Add(() =>
        {
            var st = new Step { Skip = () => WalkOn(x, y) };
            int stuck = 0, lastX = -1, lastY = -1;
            st.Update = f =>
            {
                st.Held = 0;
                if (!WorldRegistry.Instance.IsPlaying)
                    return false;   // still coming in through a door, in a transition...
                int dx = x - PlayerCharacter.Instance.X, dy = y - PlayerCharacter.Instance.Y;
                if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1)
                    return true;
                stuck = PlayerCharacter.Instance.X == lastX && PlayerCharacter.Instance.Y == lastY ? stuck + 1 : 0;
                (lastX, lastY) = (PlayerCharacter.Instance.X, PlayerCharacter.Instance.Y);
                if (stuck > 30)
                    return true;
                st.Held = (dx > 1 ? Buttons.Right : dx < -1 ? Buttons.Left : 0) | (dy > 1 ? Buttons.Down : dy < -1 ? Buttons.Up : 0);
                return false;
            };
            return st;
        });
        return this;
    }

    /// <summary>Link walks by (dx, dy) pixels from where he is when the step starts.</summary>
    public Cutscene WalkBy(int dx, int dy)
    {
        _steps.Add(() =>
        {
            // From where Link is once he can walk (the step may start while he still comes in through a door).
            Step inner = null;
            var st = new Step();
            st.Skip = () =>
            {
                if (inner != null) inner.Skip();
                else WalkOn(PlayerCharacter.Instance.X + dx, PlayerCharacter.Instance.Y + dy);
            };
            st.Update = f =>
            {
                if (inner == null)
                {
                    if (!WorldRegistry.Instance.IsPlaying)
                        return false;
                    inner = new Cutscene().Walk(PlayerCharacter.Instance.X + dx, PlayerCharacter.Instance.Y + dy)._steps[0]();
                }
                bool done = inner.Update(f);
                st.Held = inner.Held;
                return done;
            };
            return st;
        });
        return this;
    }

    // What is left of a walk of Link's, at once: as far as his legs would take him that way (along a wall, never through one nor out of the
    // room or the area). The camera comes after him.
    private static void WalkOn(int toX, int toY)
    {
        var link = PlayerCharacter.Instance;
        var legs = new WalkMap.Walker { Floor = link.Floor };
        bool Free(int atX, int atY) => WalkMap.CanStand(legs, atX, atY + 8);
        int x = link.X, y = link.Y, wide = toX - x, high = toY - y;
        var last = (X: x, Y: y);
        bool begun = Free(x, y);   // (in a doorway he first comes out of it)
        for (int n = 0; x != toX || y != toY; n++)
        {
            int dx = Math.Sign(toX - x), dy = Math.Sign(toY - y);
            if (Free(x + dx, y + dy)) begun = true;
            else if (!begun && n < 48) { }
            else if (dx != 0 && dy != 0 && Free(x + dx, y)) dy = 0;
            else if (dx != 0 && dy != 0 && Free(x, y + dy)) dx = 0;
            else break;
            (x, y) = (x + dx, y + dy);
            if (begun)
                last = (x, y);
        }
        if (last == (link.X, link.Y))
            return;
        bool led = GameCamera.Instance.IsLed;
        if (!led)
            GameCamera.Instance.PanTo(link.X + 8, link.Y + 12, 16);
        while (last != (link.X, link.Y))
        {
            // (a quarter of the room at a time, as the game counts them)
            int page = link.X >> 8, row = link.Y >> 8;
            (link_x_coord_safe_return_hi, link_y_coord_safe_return_hi) = ((byte)page, (byte)row);
            link.X = Math.Clamp(last.X, (page << 8) - 1, (page << 8) + 256);
            link.Y = Math.Clamp(last.Y, (row << 8) - 1, (row << 8) + 256);
            if (player_is_indoors != 0)
                ZeldaGame.Player.ApplyLinksMovementToCamera();
        }
        link.Facing = Math.Abs(wide) > Math.Abs(high) ? wide < 0 ? Facing.Left : Facing.Right : high < 0 ? Facing.Up : Facing.Down;
        if (!led)
            GameCamera.Instance.Follow(16);
    }

    /// <summary>Link turns to face a direction.</summary>
    public Cutscene Face(Facing facing) => Do(() =>
    {
        link_direction_facing = (byte)((int)facing << 1);
        link_direction_last = (byte)(facing switch { Facing.Up => 8, Facing.Down => 4, Facing.Left => 2, _ => 1 });
    });

    /// <summary>Waits <paramref name="frames"/> frames (60 a second).</summary>
    public Cutscene Wait(int frames)
    {
        _steps.Add(() => new Step { Update = f => f >= frames });
        return this;
    }

    /// <summary>Holds buttons for a few frames (B: a sword swing, A: talk or lift, Y: the item...).</summary>
    public Cutscene Press(Buttons buttons, int frames = 1)
    {
        _steps.Add(() => new Step { Held = buttons, Update = f => f >= frames });
        return this;
    }

    /// <summary>Shows a text (a game message's number or a mod's text's Id, <see cref="Message.Id"/>) and waits until the player closed it.</summary>
    public Cutscene Say(MessageId message) => Say((int)message);
    internal Cutscene Say(int message)
    {
        _steps.Add(() =>
        {
            int asked = -1;
            bool opened = false;
            return new Step
            {
                PassButtons = true,
                Update = f =>
                {
                    bool free = WorldRegistry.Instance.IsPlaying;
                    if (asked < 0)
                    {
                        if (!free)
                            return false;   // (another text is open, or he comes in through a door)
                        TextRegistry.Instance.Show(message);
                        asked = f;
                    }
                    if (main_module_index == 0x0e && submodule_index == 0x02)
                        opened = true;
                    return opened ? free && !TextRegistry.Instance.HasWaiting : f - asked > 60 * 10;
                },
            };
        });
        return this;
    }

    /// <summary>Shows a text of the mod's own (registered once) and waits until it is closed.</summary>
    public Cutscene Say(string text)
    {
        int id = TextRegistry.Instance.Register(text);
        return Say(id);
    }

    /// <summary>Moves the camera to center world point (x, y), and waits until it is there (or as far as it goes).</summary>
    public Cutscene CameraTo(int x, int y, int speed = 2)
    {
        _steps.Add(() =>
        {
            SceneStage.Watched = null;
            GameCamera.Instance.PanTo(x, y, speed);
            int lastX = -1, lastY = -1, still = 0;
            return new Step
            {
                Skip = () => GameCamera.Instance.PanTo(x, y, 16),
                Update = f =>
                {
                    // Done once the camera's point is there and the view stopped following it (it may stop
                    // earlier at an area's or room's edge).
                    still = GameCamera.Instance.X == lastX && GameCamera.Instance.Y == lastY ? still + 1 : 0;
                    (lastX, lastY) = (GameCamera.Instance.X, GameCamera.Instance.Y);
                    return GameCamera.Instance.Arrived && still >= 4 || f > 60 * 30;
                },
            };
        });
        return this;
    }

    /// <summary>Brings the camera nearer or farther away (<see cref="GameCamera.ZoomTo"/>; 1: as the game has it), and waits until it is there.</summary>
    public Cutscene Zoom(double zoom, int frames = 30)
    {
        _steps.Add(() =>
        {
            GameCamera.Instance.ZoomTo(zoom, frames);
            return new Step { Update = f => f >= frames, Skip = () => GameCamera.Instance.ZoomTo(zoom, 1) };
        });
        return this;
    }

    /// <summary>
    /// Leads the camera through shots, each with its place, time and zoom, in one smooth curve (<see cref="GameCamera.Play"/>), and
    /// waits until it is at the last one.
    /// </summary>
    public Cutscene Camera(params CameraShot[] shots)
    {
        ArgumentNullException.ThrowIfNull(shots);
        int frames = 0;
        foreach (var shot in shots)
            frames += Math.Max(1, shot.Frames);
        _steps.Add(() =>
        {
            SceneStage.Watched = null;
            GameCamera.Instance.Play(shots);
            return new Step { Update = f => GameCamera.Instance.Arrived || f > frames + 60 * 10, Skip = () => { if (shots.Length != 0) GameCamera.Instance.Play(shots[^1] with { Frames = 1 }); } };
        });
        return this;
    }

    /// <summary>The camera goes back to Link, and the step waits until it is there.</summary>
    public Cutscene CameraBack(int speed = 2)
    {
        _steps.Add(() =>
        {
            SceneStage.Watched = null;
            GameCamera.Instance.Follow(speed);
            return new Step { Update = f => !GameCamera.Instance.IsLed || f > 60 * 30, Skip = () => GameCamera.Instance.Follow(16) };
        });
        return this;
    }

    /// <summary>Runs an action of the mod (spawn a sprite, play a sound, give an item...).</summary>
    public Cutscene Do(Action action)
    {
        _steps.Add(() => new Step { Update = f => { action(); return true; }, Skip = action });
        return this;
    }

    /// <summary>Waits until a condition holds (checked every frame).</summary>
    public Cutscene WaitUntil(Func<bool> condition)
    {
        _steps.Add(() => new Step { Update = f => condition() });
        return this;
    }

    /// <summary>Runs the cutscene from its first step (after the one running, if any); it can be run again later.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void Start()
    {
        Mod = Triforge.Modding.ModLoader.OwnerOf(System.Reflection.Assembly.GetCallingAssembly()) ?? Mod;
        Rewind();
        GameCutscenes.Instance.Queue(this);
    }

    // ---- Running ----

    /// <summary>Whose it is, for the mods' log.</summary>
    internal Mod Mod { get; private set; }

    private int _index = -1, _frame, _clock;
    private Step _step;
    private Cutscene _root;                              // (a part of a scene: the scene)
    private Cutscene _host;                              // (steps chosen on the way: what they were put into, and run by)
    private readonly List<Cutscene> _side = new();       // parts that go on beside its steps

    private Cutscene Root => _root ?? this;
    private Cutscene Host => _host ?? this;

    private void Rewind()
    {
        TakeOut();
        (_index, _step, _clock, _celebrated) = (-1, null, 0, 0);
        _side.Clear();
        _cast.Clear();
    }

    private readonly List<SceneActor> _cast = new();     // those it has moved

    private void Has(SceneActor who)
    {
        if (!Root._cast.Exists(a => a.Is(who)))
            Root._cast.Add(who);
    }

    // One frame of the cutscene, after the game's frame: false once it is over.
    internal bool Advance()
    {
        if (_root == null)
            foreach (var who in _cast)
                who.Hold();
        bool on = Steps();
        foreach (var part in _side.ToArray())
            if (!part.Advance())
                _side.Remove(part);
        if (_root == null)
            _clock++;
        return on || _side.Count != 0;
    }

    private bool Steps()
    {
        while (_index < _steps.Count)
        {
            if (_step == null)
            {
                if (++_index >= _steps.Count)
                    return false;
                _step = _steps[_index]();
                _frame = 0;
            }
            bool done = _step.Update(_frame++);
            if (!done)
                return true;
            _step = null;   // the next step starts in this same frame (actions, a walk's first buttons)
        }
        return false;
    }

    // All that is left of it at once, up to a step that has to be played: true when it stands there now.
    internal bool Jump()
    {
        if (_step?.Skip == null)   // (what can be done at once is, not cut short)
            _step?.Cut?.Invoke();
        foreach (var part in _side.ToArray())
            part.Jump();
        _side.Clear();
        var step = _step;
        while (true)
        {
            if (step != null)
            {
                if (step.Stops && _root == null)
                {
                    if (step != _step)
                        (_step, _frame) = (step, 0);
                    return true;
                }
                step.Skip?.Invoke();
            }
            _step = null;
            if (_index >= _steps.Count || ++_index >= _steps.Count)
                break;
            step = _steps[_index]();
        }
        foreach (var part in _side.ToArray())   // (those it had just begun)
            part.Jump();
        _side.Clear();
        return false;
    }

    // It stops where it stands: nothing more of it comes.
    internal void Cut()
    {
        var (step, side) = (_step, _side.ToArray());
        (_step, _index) = (null, _steps.Count);
        _side.Clear();
        step?.Cut?.Invoke();
        foreach (var part in side)
            part.Cut();
    }

    internal Buttons Held
    {
        get
        {
            var held = _step?.Held ?? 0;
            foreach (var part in _side)
                held |= part.Held;
            return held;
        }
    }

    /// <summary>It stands at a step that has to be played.</summary>
    internal bool IsStopped => _step?.Stops ?? false;

    internal bool PassButtons => (_step?.PassButtons ?? false) || _side.Exists(p => p.PassButtons);

    /// <summary>It stands at a step that is everybody's (<see cref="Victory"/>).</summary>
    internal bool IsForAll => (_step?.ForAll ?? false) || _side.Exists(p => p.IsForAll);
    internal bool HoldsEnemies => (_step is { ForAll: true, Stirs: false }) || _side.Exists(p => p.HoldsEnemies);
}
