using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;
using Triforge.Presentation.Input;

namespace Triforge.Host;

/// <summary>
/// The other screen of a device that has two, as the system's side gives it (the Android app's SecondDisplay): its size,
/// where a picture of it is shown, and where it is touched. The panel is drawn for it (<see cref="SidePanel"/>).
/// </summary>
public static class SecondScreen
{
    private static readonly ConcurrentQueue<(TouchStep Step, Vector2 At, Vector2? Second)> s_touches = new();
    private static TouchPad.FingerState s_finger;   // (the game's thread only)
    private static long s_size;   // (written by the system's thread, read by the game's: both numbers at once)

    /// <summary>Its size in pixels; (0, 0): there is none to draw on now.</summary>
    public static Point Size
    {
        get { long s = System.Threading.Volatile.Read(ref s_size); return new Point((int)(s >> 32), (int)s); }
        set => System.Threading.Volatile.Write(ref s_size, (long)value.X << 32 | (uint)value.Y);
    }

    /// <summary>Where a picture shows on it: as large as it can be, its shape kept, in the middle.</summary>
    public static Rectangle Place(int width, int height)
    {
        var size = Size;
        float by = Math.Min(size.X / (float)Math.Max(1, width), size.Y / (float)Math.Max(1, height));
        int w = (int)MathF.Round(width * by), h = (int)MathF.Round(height * by);
        return new Rectangle((size.X - w) / 2, (size.Y - h) / 2, w, h);
    }

    /// <summary>Shows a picture on it (<see cref="Place"/>), called on the game's thread. False: it could not.</summary>
    public static Func<GraphicsDevice, SpriteBatch, Texture2D, bool> Show { get; set; }

    /// <summary>Its pixels per point (<see cref="TouchPad.Density"/>).</summary>
    public static float Density { get; set; } = 1;

    /// <summary>A finger came down there, moved or was lifted: 0 to 1 across it and down it (any thread).</summary>
    public static void Touch(TouchStep step, float x, float y) => s_touches.Enqueue((step, new Vector2(x, y), null));

    /// <summary>Two fingers are down there, the first and a second one, or moved (any thread).</summary>
    public static void Pinch(float x, float y, float x2, float y2) => s_touches.Enqueue((TouchStep.Move, new Vector2(x, y), new Vector2(x2, y2)));

    // ---------------------------------------------------------------- what is known of it, for a bug report

    private const int kNotes = 40;

    private static readonly ConcurrentQueue<string> s_said = new();   // (by any thread, not in the log yet)
    private static readonly List<string> s_notes = new();             // (the game's thread only, as all that follows)
    private static int s_shown, s_failed, s_touched;
    private static double s_time, s_most;

    /// <summary>
    /// The screens the system has, a line each: its size, and whether the panel is there or why it is not. Given by the
    /// system's side; null: a system where a game has one screen.
    /// </summary>
    public static Func<IReadOnlyList<string>> Screens { get; set; }

    /// <summary>Something happened to it: a screen came or went, its window has a size, an error (any thread).</summary>
    public static void Note(string what) => s_said.Enqueue($"{DateTime.Now:HH:mm:ss} {what}");

    /// <summary>What was noted since, put in the log; the last ones are kept for the report.</summary>
    internal static void TakeNotes()
    {
        while (s_said.TryDequeue(out string note))
        {
            Diagnostics.GameLog.Log("[SCREEN] " + note);
            if (s_notes.Count == kNotes)
                s_notes.RemoveAt(kNotes / 4);   // (the first ones say how it began)
            s_notes.Add(note);
        }
    }

    /// <summary>A picture was given to it, in that many milliseconds; not <paramref name="shown"/>: it was refused.</summary>
    internal static void Took(double ms, bool shown)
    {
        if (!shown) s_failed++;
        else (s_shown, s_time, s_most) = (s_shown + 1, s_time + ms, s_shown < 5 ? 0 : Math.Max(s_most, ms));   // (the first ones make the surface)
    }

    /// <summary>Its size and its pace, in a few words.</summary>
    internal static string Pace => s_shown == 0 ? "nothing shown there" :
        $"{Size.X}x{Size.Y}, {s_shown} pictures, {(s_time / s_shown).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} ms each, {s_most.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} at most";

    /// <summary>Its touches: how many, and where the last one was, in hundredths of its sides.</summary>
    internal static string Touches => s_touched == 0 ? "none" : $"{s_touched}, the last at {s_finger.At.X * 100 / Math.Max(1, Size.X):0}, {s_finger.At.Y * 100 / Math.Max(1, Size.Y):0}";

    /// <summary>All that is known of it, line by line; none: this system has no such thing.</summary>
    internal static IEnumerable<string> Report()
    {
        if (Screens == null)
            yield break;
        TakeNotes();
        foreach (string screen in Screens())
            yield return "screen " + screen;
        yield return "shown: " + Pace + (s_failed == 0 ? "" : $", {s_failed} refused");
        yield return "touches: " + Touches;
        foreach (string note in s_notes)
            yield return note;
    }

    private static int s_id;
    private static bool s_down;

    /// <summary>What touched it before is forgotten: another reader takes its fingers from now on.</summary>
    internal static void Forget()
    {
        s_touches.Clear();
        (s_down, s_finger) = (false, default);
    }

    /// <summary>
    /// The game's own picture is on it: its finger as the window's touches are told, in the pixels of that picture (the window's size). One
    /// step at a time, so that a tap shorter than an update is still a finger down, then up.
    /// </summary>
    internal static TouchCollection AsTouches(int width, int height)
    {
        var at = s_finger.At;
        var step = TouchStep.Move;
        if (s_touches.TryDequeue(out var t))
        {
            while (t.Step == TouchStep.Move && s_touches.TryPeek(out var next) && next.Step == TouchStep.Move)
                s_touches.TryDequeue(out t);
            var place = Place(width, height);
            at = (t.At * Size.ToVector2() - place.Location.ToVector2()) * new Vector2(width / (float)Math.Max(1, place.Width), height / (float)Math.Max(1, place.Height));
            step = t.Step;
        }
        if (step == TouchStep.Down)
        {
            s_touched++;
            s_id++;
        }
        else if (!s_down)
            return new TouchCollection(Array.Empty<TouchLocation>());
        s_down = step != TouchStep.Up;
        s_finger = s_finger with { At = at };
        return new TouchCollection(new[] { new TouchLocation(s_id, step switch
        {
            TouchStep.Down => TouchLocationState.Pressed, TouchStep.Up => TouchLocationState.Released, _ => TouchLocationState.Moved,
        }, at) });
    }

    /// <summary>What its finger did next, not dealt with yet, in its pixels.</summary>
    internal static bool TakeTouch(out TouchPad.FingerState finger)
    {
        finger = s_finger with { Pressed = false, Released = false };
        if (!s_touches.TryDequeue(out var t))
            return false;
        if (t.Step == TouchStep.Down)
            s_touched++;
        var at = t.At * Size.ToVector2();
        finger = t.Step switch
        {
            TouchStep.Down => new(true, true, false, at, at, false),
            TouchStep.Move => finger with { At = at, Moved = finger.Moved || t.Second != null || Vector2.Distance(at, finger.Start) > 10 * Density, Second = t.Second * Size.ToVector2() },
            _ => finger with { At = at, Down = false, Released = finger.Down, Second = null },
        };
        s_finger = finger;
        return true;
    }
}

/// <summary>What a finger did on the second screen.</summary>
public enum TouchStep { Down, Move, Up }
