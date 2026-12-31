using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Input;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Input;

/// <summary>
/// One keyboard for two players: a half each. Its keys are known by their place, as SDL numbers them, so that a hand falls on them
/// whatever the keyboard's language: W A S D on a QWERTY one are Z Q S D on an AZERTY one, and are named as they are written there.
/// </summary>
internal static class HalfKeys
{
    // SDL's places, in the order of the game's buttons: Up, Down, Left, Right, Select, Start, A, B, X, Y, L, R.
    private static readonly int[] kLeft = { 26, 22, 4, 7, 27, 29, 10, 9, 23, 21, 20, 8 };        // W S A D, X, Z, G, F, T, R, Q, E
    private static readonly int[] kRight = { 82, 81, 80, 79, 229, 40, 51, 15, 19, 18, 24, 12 };   // the arrows, right Shift, Enter, ;, L, P, O, U, I

    private static string s_leftText, s_rightText;
    private static int[] s_left = kLeft, s_right = kRight;

    /// <summary>The places of a half's keys, by the game's buttons (<see cref="SnesButton"/>).</summary>
    public static int[] Of(bool right)
    {
        var c = SettingsStore.General.Controls;
        string text = right ? c.KeyboardRightHalf : c.KeyboardLeftHalf;
        if (text != (right ? s_rightText : s_leftText))
        {
            int[] read = Read(text) ?? (right ? kRight : kLeft);
            if (right) (s_rightText, s_right) = (text, read);
            else (s_leftText, s_left) = (text, read);
        }
        return right ? s_right : s_left;
    }

    /// <summary>The player changed a key of one of them.</summary>
    public static bool Changed => !Of(false).AsSpan().SequenceEqual(kLeft) || !Of(true).AsSpan().SequenceEqual(kRight);

    /// <summary>A button of a half on another key, kept in the settings. The button that had that key, in either half, takes the key left.</summary>
    /// <returns>that other button; null: the key was free</returns>
    public static (bool Right, SnesButton Button)? Set(bool right, SnesButton button, int place)
    {
        int[][] halves = { (int[])Of(false).Clone(), (int[])Of(true).Clone() };
        int old = halves[right ? 1 : 0][(int)button];
        (bool, SnesButton)? other = null;
        for (int h = 0; h < 2; h++)
            for (int i = 0; i < InputBindings.Count; i++)
                if (halves[h][i] == place && (h == 1, i) != (right, (int)button))
                {
                    halves[h][i] = old;
                    other = (h == 1, (SnesButton)i);
                }
        halves[right ? 1 : 0][(int)button] = place;
        Keep(halves[0], halves[1]);
        return other;
    }

    /// <summary>Both as they come.</summary>
    public static void Reset() => Keep(kLeft, kRight);

    private static void Keep(int[] left, int[] right)
    {
        var c = SettingsStore.General.Controls;
        c.KeyboardLeftHalf = left.AsSpan().SequenceEqual(kLeft) ? "" : string.Join(",", left);
        c.KeyboardRightHalf = right.AsSpan().SequenceEqual(kRight) ? "" : string.Join(",", right);
        SettingsStore.Save();
    }

    private static int[] Read(string text)
    {
        var parts = (text ?? "").Split(',', StringSplitOptions.TrimEntries);
        var r = new int[InputBindings.Count];
        if (parts.Length != r.Length)
            return null;
        for (int i = 0; i < r.Length; i++)
            if (!int.TryParse(parts[i], out r[i]) || r[i] is < 0 or > 511)
                return null;
        return r;
    }

    /// <summary>The game's buttons held on a half.</summary>
    public static int Bits(bool right)
    {
        if (!InputBindings.WindowActive)
            return 0;
        int bits = 0;
        var keys = Of(right);
        for (int i = 0; i < keys.Length; i++)
            if (IsDown(keys[i]))
                bits |= 1 << InputBindings.BitOf((SnesButton)i);
        return bits;
    }

    /// <summary>That key is one of the two halves' (what it did for the program alone waits).</summary>
    public static bool Has(Keys key)
    {
        foreach (bool right in new[] { false, true })
            foreach (int place in Of(right))
                if (KeyAt(place) == key)
                    return true;
        return false;
    }

    private static bool IsDown(int place)
    {
        if (PlayerKeys.Scripted != null)
            return PlayerKeys.State.IsKeyDown(OnQwerty(place));
        try
        {
            IntPtr state = s_unavailable ? IntPtr.Zero : SDL_GetKeyboardState(out int n);
            return state != IntPtr.Zero && Marshal.ReadByte(state, place) != 0;
        }
        catch (Exception)
        {
            s_unavailable = true;   // no SDL (another platform of MonoGame)
            return PlayerKeys.State.IsKeyDown(OnQwerty(place));
        }
    }

    /// <summary>What is written on the key of that place, with the keyboard's language.</summary>
    public static string NameOf(int place)
    {
        string name = place switch { 79 => "→", 80 => "←", 81 => "↓", 82 => "↑", 229 => "Shift", 40 => "Enter", 44 => "Space", _ => null };
        if (name != null)
            return name;
        try
        {
            name = s_unavailable ? null : Marshal.PtrToStringUTF8(SDL_GetKeyName(SDL_GetKeyFromScancode(place)));
        }
        catch (Exception) { s_unavailable = true; }
        return string.IsNullOrEmpty(name) ? OnQwerty(place) == Keys.OemSemicolon ? ";" : OnQwerty(place).ToString() : name;
    }

    public const int Escape = 41, FirstF = 58, LastF = 69;

    /// <summary>The places of the keys held now, for a key to change.</summary>
    public static HashSet<int> HeldNow()
    {
        var held = new HashSet<int>();
        if (InputBindings.WindowActive || PlayerKeys.Scripted != null)
            for (int i = 4; i < 232; i++)
                if (i is not (227 or 231) && IsDown(i))   // (the system's own keys)
                    held.Add(i);
        return held;
    }

    // As MonoGame names the key there: by the letter it types.
    private static Keys KeyAt(int place)
    {
        try
        {
            int types = s_unavailable ? 0 : SDL_GetKeyFromScancode(place);
            if (types is >= 'a' and <= 'z')
                return Keys.A + (types - 'a');
            if (types == ';')
                return Keys.OemSemicolon;
            if (types is > 32 and < 127)
                return Keys.None;
        }
        catch (Exception) { s_unavailable = true; }
        return OnQwerty(place);
    }

    private static Keys OnQwerty(int place) => place switch
    {
        >= 4 and <= 29 => Keys.A + (place - 4),
        >= 30 and <= 38 => Keys.D1 + (place - 30),
        39 => Keys.D0, 40 => Keys.Enter, Escape => Keys.Escape, >= FirstF and <= LastF => Keys.F1 + (place - FirstF), 42 => Keys.Back, 43 => Keys.Tab, 44 => Keys.Space, 51 => Keys.OemSemicolon, 54 => Keys.OemComma, 55 => Keys.OemPeriod,
        79 => Keys.Right, 80 => Keys.Left, 81 => Keys.Down, 82 => Keys.Up, 224 => Keys.LeftControl, 225 => Keys.LeftShift, 228 => Keys.RightControl, 229 => Keys.RightShift,
        _ => Keys.None,
    };

    private static bool s_unavailable;

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetKeyboardState(out int numkeys);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_GetKeyFromScancode(int scancode);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetKeyName(int key);
}
