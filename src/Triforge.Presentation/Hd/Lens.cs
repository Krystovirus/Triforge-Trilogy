using System;
using Microsoft.Xna.Framework;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Hd;

/// <summary>
/// The camera brought nearer or taken farther away by a mod (Game.Camera.ZoomTo; how much: <see cref="ExtZoom"/>): of the finished
/// world's picture only a part shows, as large as the player's own picture, before the HUD and the texts go over it at their own size.
/// Nearer, it is a part of the picture the game always draws; farther away, of a larger one. A picture between two frames has it
/// part of the way.
/// </summary>
internal static class Lens
{
    /// <summary>
    /// The part of the picture that shows, 0 to 1 across and down; null: all of it. Seen in a mirror (<see cref="MirrorWorld"/>), it
    /// goes from its right side to its left one: its width is negative.
    /// </summary>
    public static Vector4? View { get; private set; }

    /// <summary>The same part from its left side, mirrored or not.</summary>
    public static Vector4 Part => View is not { } v ? new Vector4(0, 0, 1, 1) : v.Z < 0 ? new Vector4(v.X + v.Z, v.Y, -v.Z, v.W) : v;

    /// <summary>It is seen in a mirror.</summary>
    public static bool IsMirrored => View is { Z: < 0 };

    /// <summary>How near the picture being shown is.</summary>
    public static float ShownZoom { get; private set; } = 1;

    /// <summary>The next picture is to be drawn so (its HUD and texts apart): the world is shown, and not as near as usual.</summary>
    public static bool Wanted => (ZeldaRtl.Env.ppu.Grown || Changed(ExtZoom.Zoom) || Changed(ExtZoom.Before)) && ZeldaRtl.Env.ppu.mode == 1 && ExtZoom.ShowsWorld
        || MirrorWorld.World;

    private static bool Changed(double zoom) => Math.Abs(zoom - 1) > 0.0005;

    /// <summary>
    /// The picture was drawn, <paramref name="part"/> of the way to this frame: what shows of it. The size: the player's own picture's.
    /// </summary>
    public static void Take(bool on, int width, int height, double part)
    {
        TakeNear(on, width, height, part);
        if (on && MirrorWorld.World && Part is var v)
            View = new Vector4(v.X + v.Z, v.Y, -v.Z, v.W);
    }

    private static void TakeNear(bool on, int width, int height, double part)
    {
        View = null;
        ShownZoom = 1;
        var ppu = ZeldaRtl.Env.ppu;
        double zoom = ExtZoom.Before + (ExtZoom.Zoom - ExtZoom.Before) * part;
        if (!on || !ppu.Grown && !Changed(zoom))
            return;
        var (now, before) = (ExtZoom.LooksAt, ExtZoom.LookedAt);
        bool jumped = Math.Abs(now.X - before.X) > 64 || Math.Abs(now.Y - before.Y) > 64;
        var aim = jumped ? now : ExtZoom.Aim.Between(before, now, part);
        int left = Ram.BG2HOFS_copy2 + MotionSmoothing.CamDX + ppu.viewShiftX - ppu.extraLeftRight, top = Ram.BG2VOFS_copy2 + MotionSmoothing.CamDY - ppu.viewShiftY;
        int z = Ram.link_z_coord < 0x8000 && Ram.allow_scroll_z != 0 ? Ram.link_z_coord : 0;
        double x = aim.X + aim.OfLink * (Ram.link_x_coord + MotionSmoothing.LinkDX) - left;
        double y = aim.Y + aim.OfLink * (Ram.link_y_coord - z + MotionSmoothing.LinkDY) - top;
        // where the player's own picture is in the one drawn (the same, but farther away)
        double ownX = 0, ownY = 0;
        int drawnWidth = width, drawnHeight = height, from = 0, to = width, first = 0, last = height;
        if (ppu.Grown)
        {
            (drawnWidth, drawnHeight) = (256 + 2 * ppu.extraLeftRight, 224 + ppu.extraBottomMax);
            ownX = ppu.ownShiftWasX + (ppu.ownShiftX - ppu.ownShiftWasX) * part - ppu.viewShiftX + ppu.extraLeftRight - ppu.ownLeftRight;
            ownY = ppu.viewShiftY - (ppu.ownShiftWasY + (ppu.ownShiftY - ppu.ownShiftWasY) * part);
            (from, to) = (ppu.extraLeftRight - ppu.extraLeftCur, ppu.extraLeftRight + 256 + ppu.extraRightCur);
            (first, last) = (ppu.blankTop, 224 + ppu.extraBottomCur);
        }
        double across = Math.Min(width / zoom, drawnWidth), down = Math.Min(height / zoom, drawnHeight);
        x = Place(x - across / 2, across, ownX, width, from, to, drawnWidth);
        y = Place(y - down / 2, down, ownY, height, first, last, drawnHeight);
        View = new Vector4((float)(x / drawnWidth), (float)(y / drawnHeight), (float)(across / drawnWidth), (float)(down / drawnHeight));
        ShownZoom = (float)(width / across);
    }

    // Where what shows begins, of that size: nearer, inside the player's own picture (`own`); farther, all of it shows, and where
    // there is a choice nothing black does (what is drawn: `from`, `to`). The same place from both sides of a zoom of 1.
    private static double Place(double at, double size, double own, double ownSize, double from, double to, double drawn)
    {
        if (size <= ownSize)
            at = Math.Clamp(at, own, own + ownSize - size);
        else
        {
            at = to - from >= size ? Math.Clamp(at, from, to - size) : (from + to - size) / 2;
            at = Math.Clamp(at, own + ownSize - size, own);
        }
        return Math.Clamp(at, 0, Math.Max(drawn - size, 0));
    }

    /// <summary>Where a point of the whole picture (0 to 1) shows.</summary>
    public static Vector2 Through(Vector2 part) => View is { } v ? new Vector2((part.X - v.X) / v.Z, (part.Y - v.Y) / v.W) : part;
}
