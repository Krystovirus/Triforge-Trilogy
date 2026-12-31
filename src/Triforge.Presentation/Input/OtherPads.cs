using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Triforge.Presentation.Input;

/// <summary>
/// The controllers of players 2 to 4, for the mods that read them by themselves. Nobody asked: none is looked for, and every
/// controller is Link's, as the engine has them. A player keeps their controller until it is unplugged; one that is a player's
/// (<see cref="Taken"/>) is no longer read for Link, nor for the mods' controls: only for the menus.
/// </summary>
internal static class OtherPads
{
    public const int Players = 4;

    // bits of a pad's word: the 12 game buttons, connected, the sticks' clicks; then a byte each: left X Y, right X Y, triggers
    public const ulong Connected = 1ul << 12, LeftClick = 1ul << 13, RightClick = 1ul << 14;

    /// <summary>Who is asked for, who has theirs taken from Link, and who gets the only one there is (bit = 1 &lt;&lt; player, 2-4).</summary>
    public static Func<(int Asked, int Used, int Alone)> Wanted { get; set; }

    private static readonly int[] s_of = { -1, -1, -1, -1 };   // by player: their device (0-3 a recognised controller, 4+ another), -1 none
    private static int s_taken;

    /// <summary>That device is another player's now: not Link's.</summary>
    public static bool Taken(int device) => Party.Several ? device != Party.First : (s_taken >> device & 1) != 0;

    /// <summary>That player's device (<see cref="InputBindings.Device"/>), -1: none.</summary>
    public static int DeviceOf(int player) => s_of[player - 1];

    /// <summary>Two players change controllers (1: Link's).</summary>
    public static void Swap(int a, int b) => (s_of[a - 1], s_of[b - 1]) = (s_of[b - 1], s_of[a - 1]);

    /// <summary>Once an update, before anything is read: who has which.</summary>
    public static void Update()
    {
        var (asked, used, alone) = Wanted?.Invoke() ?? default;
        if (asked == 0 || Party.Several)   // (several players on this computer: each has theirs, the mods' players none)
        {
            if (s_taken != 0 || s_of[1] >= 0)
                Array.Fill(s_of, -1);
            s_taken = 0;
            return;
        }
        var there = InputBindings.ConnectedDevices();
        for (int i = 0; i < Players; i++)
            if (i > 0 && (asked >> i + 1 & 1) == 0 || !there.Contains(s_of[i]))
                s_of[i] = -1;
        // a controller for each player still without one, Link first; the only one there is may be another's
        int others = Enumerable.Range(2, Players - 1).Count(p => (asked >> p & 1) != 0);
        bool linkLast = there.Count <= others && (asked & alone) != 0;
        if (linkLast)
            s_of[0] = -1;
        else if (s_of[0] < 0 && !there.Exists(d => !s_of.Contains(d)) && there.Count > 0 && there.Count <= others)
            // (Link's was the last one given: it is his again)
            for (int i = Players - 1; i > 0; i--)
                if (s_of[i] >= 0) { (s_of[0], s_of[i]) = (s_of[i], -1); break; }
        for (int i = linkLast ? 1 : 0; i < Players; i++)
            if (s_of[i] < 0 && (i == 0 || (asked >> i + 1 & 1) != 0) && there.FindIndex(d => !s_of.Contains(d)) is >= 0 and var at)
                s_of[i] = there[at];
        s_taken = 0;
        for (int i = 1; i < Players; i++)
            if (s_of[i] >= 0 && (used >> i + 1 & 1) != 0)
                s_taken |= 1 << s_of[i];
    }

    /// <summary>What a player holds, as a word: the bits above, 0 without a controller.</summary>
    public static ulong Read(int player)
    {
        int device = DeviceOf(player);
        if (device < 0)
            return 0;
        ulong word = Connected;
        if (!InputBindings.ControllersActive)
            return word;
        word |= (uint)InputBindings.DeviceBits(device);
        if (device >= InputBindings.kPads)
            return word;
        var gp = InputBindings.PadState(device);
        if (gp.Buttons.LeftStick == ButtonState.Pressed) word |= LeftClick;
        if (gp.Buttons.RightStick == ButtonState.Pressed) word |= RightClick;
        ulong Byte(float v, int at) => (ulong)(byte)(sbyte)Math.Round(Math.Clamp(v, -1, 1) * 127) << at;
        Vector2 l = gp.ThumbSticks.Left, r = gp.ThumbSticks.Right;
        return word | Byte(l.X, 16) | Byte(-l.Y, 24) | Byte(r.X, 32) | Byte(-r.Y, 40) | Byte(gp.Triggers.Left, 48) | Byte(gp.Triggers.Right, 56);
    }

    /// <summary>One of the bytes of a word, -1 to 1.</summary>
    public static float Part(ulong word, int at) => (sbyte)(byte)(word >> at) / 127f;
}
