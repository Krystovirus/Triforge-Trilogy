using System;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Input;

/// <summary>What two fingers did since they were last looked at.</summary>
/// <param name="Two">Two are on the screen, or were since the first of them came down: no tap and no drag of one.</param>
/// <param name="By">They pinch: this much nearer (more than 1) or further (less); 1 while they don't.</param>
/// <param name="From">The middle between them, as it was: what is under it goes to <paramref name="To"/>.</param>
/// <param name="To">The middle between them now.</param>
/// <param name="Floor">They swept up (1) or down (-1) together: a floor of a dungeon's map; 0: they did not.</param>
internal readonly record struct Gesture(bool Two, float By, Vector2 From, Vector2 To, int Floor)
{
    /// <summary>The picture under them goes with them.</summary>
    public bool Moves => By != 1 || From != To;
}

/// <summary>
/// Reads two fingers on a map: a pinch (which may also move it) or a sweep up or down, whichever they do first, until both are
/// lifted. The same for every map: Triforge's own and the mods'.
/// </summary>
internal sealed class Gestures
{
    private const float kPinch = 16, kSweep = 40;   // how far before it is one or the other, times the density

    private enum Does { Nothing, Unsure, Pinch, Swept }
    private Does _does;
    private float _apart, _apartAtFirst;
    private Vector2 _middle, _middleAtFirst;

    public Gesture Read(TouchPad.FingerState finger, float density)
    {
        if (finger.Pressed || !finger.Down && !finger.Released)
            _does = Does.Nothing;
        if (!finger.Down || finger.Second is not { } second)
        {
            // (one of the two is still there: were the other to come back, it begins anew)
            bool did = _does != Does.Nothing;
            if (_does == Does.Pinch)
                _does = Does.Unsure;
            _apart = 0;
            return new(did, 1, default, default, 0);
        }
        float apart = Math.Max(1, Vector2.Distance(finger.At, second));
        var middle = (finger.At + second) / 2;
        var gesture = new Gesture(true, 1, middle, middle, 0);
        if (_does == Does.Nothing || _does == Does.Unsure && _apart == 0)
            (_does, _apartAtFirst, _middleAtFirst) = (Does.Unsure, apart, middle);
        else if (_does == Does.Pinch)
            gesture = gesture with { By = apart / _apart, From = _middle };
        else if (_does == Does.Unsure)
        {
            float parted = Math.Abs(apart - _apartAtFirst);
            var went = middle - _middleAtFirst;
            if (Math.Abs(went.Y) > kSweep * density && Math.Abs(went.Y) > 1.5f * Math.Max(parted, Math.Abs(went.X)))
            {
                _does = Does.Swept;
                gesture = gesture with { Floor = went.Y < 0 ? 1 : -1 };
            }
            else if (parted > kPinch * density)
                _does = Does.Pinch;   // (from here on: nothing jumps)
        }
        (_apart, _middle) = (apart, middle);
        return gesture;
    }
}
