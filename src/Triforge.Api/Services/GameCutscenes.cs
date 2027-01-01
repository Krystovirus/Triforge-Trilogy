using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>The cutscenes running (one at a time, in the order they were started).</summary>
public sealed partial class GameCutscenes
{
    /// <summary>The one GameCutscenes (<c>Game</c> gives it).</summary>
    internal static readonly GameCutscenes Instance = new();

    private GameCutscenes() { }

    private readonly Queue<Cutscene> s_queue = new();
    private Cutscene s_current;
    private int _held, _skipping;     // how long the player holds the button; frames of the picture going dark
    private bool _skipped, _letGo;

    /// <summary>The cutscene running, or null.</summary>
    public Cutscene Current => s_current;
    /// <summary>A cutscene is running (Link's buttons are its).</summary>
    public bool IsRunning => s_current != null;

    /// <summary>The button held to skip a cutscene that can be skipped (<see cref="Cutscene.CanSkip"/>).</summary>
    public Buttons SkipButton { get; set; } = Buttons.Start;
    /// <summary>How long it is held, frames (45).</summary>
    public int SkipFrames { get; set; } = 45;

    /// <summary>Ends the cutscene running and drops the queued ones; the camera goes back to Link.</summary>
    public void StopAll()
    {
        s_queue.Clear();
        Drop();
        GameCamera.Instance.Follow(4);
    }

    /// <summary>
    /// Skips the cutscene running, as when the player does: the picture goes dark, all that is left of it is done at once, and the picture
    /// comes back. It goes on from a question to the player (<see cref="Cutscene.Ask"/>), if there is one left.
    /// </summary>
    public void Skip()
    {
        if (s_current == null || _skipping > 0 || s_current.IsStopped)
            return;
        _skipping = 1;
        SceneStage.Show();
        SceneStage.Skip.To(1, 16);
    }

    private void Drop(bool atOnce = false)
    {
        var was = s_current;
        s_current = null;
        (_held, _skipping, _skipped) = (0, 0, false);
        if (was != null)
            Go(was, () => { was.Cut(); return true; });
        MakeSafe(false);
        LinkVictory.Lower(ofAState: true);
        SceneStage.End(atOnce);
    }

    internal void Queue(Cutscene c)
    {
        s_queue.Enqueue(c);
        SceneStage.Begin();
        s_current ??= s_queue.Dequeue();
    }

    // What link_disable_sprite_damage holds while a scene keeps him from harm (any value but 0 does): the scenes' alone to clear.
    private const byte kInScene = 0x4e;

    private static void MakeSafe(bool safe)
    {
        if (safe && link_disable_sprite_damage == 0)
            link_disable_sprite_damage = kInScene;
        else if (!safe && link_disable_sprite_damage == kInScene)
            link_disable_sprite_damage = 0;
    }

    // A part of a scene; false: it is over, or the mod's own code in it failed (the mods' log says why, and the scene ends there).
    private static bool Go(Cutscene scene, Func<bool> part)
    {
        try { return part(); }
        catch (Exception ex)
        {
            Triforge.Modding.ModLog.Error(scene.Mod, "a cutscene, which ends there", ex);
            try { scene.Cut(); }
            catch (Exception) { }
            return false;
        }
    }

    /// <summary>Everybody takes part in what it plays now: the other players press nothing.</summary>
    internal bool IsForAll => s_current?.IsForAll ?? false;
    /// <summary>The enemies stand still in it.</summary>
    internal bool HoldsEnemies => s_current?.HoldsEnemies ?? false;
    /// <summary>The other players' buttons do nothing in it (but to read a text).</summary>
    internal bool HoldsOthers => IsForAll && !s_current.PassButtons && main_module_index != 0x12;

    // Before a frame: Link's buttons are the cutscene's (the player's own only to read a text).
    internal int Inputs(int inputs)
    {
        if (_letGo && (inputs & (int)SkipButton) == 0)
            _letGo = false;
        else if (_letGo)   // (the button that skipped is still held: it opens no menu)
            inputs &= ~(int)SkipButton;
        if (s_current == null || main_module_index == 0x12)   // (he died in it: what comes then is the player's to choose)
            return inputs;
        if (_skipping > 0)   // (a text that is open is read on to its end, in the dark)
            return (inputs & ~0xfff) | (TextOpen && _skipping % 4 < 2 ? (int)Buttons.A : 0);
        if (s_current.CanSkip && !s_current.IsStopped && !_letGo)
        {
            var now = (Buttons)(inputs & 0xfff);
            _held = (now & SkipButton) != 0 ? _held + 1 : 0;
            if (now != 0 && (!s_current.PassButtons || _held > 0))
            {
                SceneStage.Show();
                SceneStage.Sign = 60;
            }
            SceneStage.Held = Math.Min(1, _held / (double)Math.Max(1, SkipFrames));
            if (_held >= Math.Max(1, SkipFrames))
                Skip();
        }
        if (s_current.PassButtons)
            return s_current.CanSkip ? inputs & ~(int)SkipButton : inputs;
        return (inputs & ~0xfff) | ((int)s_current.Held & 0xfff);
    }

    // After a frame: the cutscene goes on while Link is in the game (menus and transitions wait).
    internal void AfterFrame()
    {
        SceneStage.Frame();
        LinkVictory.Lower();   // (said again each frame by the step that has the sword up)
        if (s_current == null)
            return;
        int m = main_module_index;
        if (m != 0x07 && m != 0x09 && m != 0x0b && m != 0x0e && !(s_current.WillCelebrate && LinkVictory.OfTheGame >= 0))
            return;
        MakeSafe(s_current.KeepsLinkSafe || IsForAll);
        if (_skipping > 0 && Skipping() || s_current is not { } scene)
            return;
        if (Go(scene, scene.Advance) || s_current != scene)   // (what it does may have stopped it, and begun another)
            return;
        Over();
    }

    // The picture goes dark, then what is left happens: true while it waits for that.
    private bool Skipping()
    {
        if (++_skipping < 18)
            return true;
        if (!WorldRegistry.Instance.IsPlaying)   // (a text is read to its end first, a door gone through)
            return true;
        (_skipping, _held, _skipped, _letGo) = (0, 0, true, true);
        SceneStage.Sign = 0;
        SceneStage.Skip.To(0, 24);
        Go(s_current, s_current.Jump);
        return false;
    }

    private static bool TextOpen => main_module_index == 0x0e && submodule_index == 0x02;

    private void Over()
    {
        var was = s_current;
        bool skipped = _skipped;
        (_skipped, _held, _skipping) = (false, 0, 0);
        s_current = s_queue.Count != 0 ? s_queue.Dequeue() : null;
        SceneStage.End(atOnce: false, shakes: true);   // (one that waited has bars and colors of its own)
        if (was?.Ended is { } ended)
            Go(was, () => { ended(skipped); return true; });
        if (s_current == null)
            MakeSafe(false);
    }

    internal void Reset()
    {
        s_queue.Clear();
        Drop(atOnce: true);
        GameCamera.Instance.Reset();
    }
}
