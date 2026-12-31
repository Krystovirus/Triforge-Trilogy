using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding, Game.Camera.ZoomTo): what stands in a picture grown wider and taller than the player's own (<see cref="ExtZoom"/>),
/// far from the console's screen. The game draws with 8 bits of height and 9 of width, and its code hides or drops what is past
/// them: such an object runs as if the view stood by it, and each entry of the OAM it writes says how far that was
/// (Ppu.oamOff). Its own place in the world is never touched. The same in the picture of a 32:9 screen; nothing at all in one of the usual size.
/// </summary>
public static class FarObjects
{
    // The view is moved by whole steps of this: a thing on its way keeps the same one for a while (motion smoothing).
    private const int kStep = 128;
    private const int kMargin = 64;

    /// <summary>How far the view is from where it stands, for the object running now.</summary>
    public static (short X, short Y) Off;

    /// <summary>Where the picture's view stands (BG2HOFS_copy2, BG2VOFS_copy2), also while an object far from it runs.</summary>
    public static int ViewX => (ushort)(BG2HOFS_copy2 - Off.X);
    public static int ViewY => (ushort)(BG2VOFS_copy2 - Off.Y);
    private static int s_depth;
    private static readonly ulong[] s_before = new ulong[128];

    private static ulong At(int e) => BitConverter.ToUInt32(g_ram, 0x800 + e * 4) | (ulong)g_ram[0xa20 + e] << 32;

    /// <summary>An object at that place of the world is about to run and draw. <see cref="End"/> after it, whatever happens.</summary>
    public static void Begin(int x, int y)
    {
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu is not { ReachesFar: true } || s_depth++ != 0)
            return;
        for (int e = 0; e < 128; e++)
            s_before[e] = At(e);
        int sx = (short)(x - BG2HOFS_copy2), sy = (short)(y - BG2VOFS_copy2);
        ViewReach.Refresh();
        if (sx < -ViewReach.Left - kMargin || sx > 256 + ViewReach.Right + kMargin || sy < -ViewReach.Top - kMargin || sy > 224 + ViewReach.Bottom + kMargin)
            return;   // (out of the picture: the game's own ways)
        Off = (sx is < 32 or > 208 ? Steps(sx - 120) : (short)0, sy is < 24 or > 180 ? Steps(sy - 100) : (short)0);
        Move(Off.X, Off.Y);

        static short Steps(int far) => (short)((int)Math.Round(far / (double)kStep) * kStep);
    }

    public static void End()
    {
        if (s_depth == 0 || --s_depth != 0)
            return;
        var ppu = ZeldaRtl.Env.ppu;
        for (int e = 0; e < 128; e++)
            if (At(e) != s_before[e])
                (ppu.oamOff[e], ppu.oamOffStamp[e]) = (Off, ppu.oamStamp);
        Move(-Off.X, -Off.Y);
        Off = default;
    }

    private static void Move(int x, int y)
    {
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + x);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + y);
        // (the arrows, the hookshot, the boomerang... are placed from the other copy)
        BG2HOFS_copy = (ushort)(BG2HOFS_copy + x);
        BG2VOFS_copy = (ushort)(BG2VOFS_copy + y);
    }
}
