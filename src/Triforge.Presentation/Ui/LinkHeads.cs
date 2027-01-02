using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Link's heads as the game draws them (his graphics in use, the colors of a mail) with the hair in a chosen color, the
/// hair color picker's preview; and the whole of him, for his clothes' colors.
/// </summary>
internal static class LinkHeads
{
    /// <summary>The heads shown: facing down, to the side (the sheet's first row: 8 heads of 2 x 2 tiles).</summary>
    public static readonly int[] Shown = { 3, 0 };

    /// <summary>The mail whose colors the preview takes: Link's in the game being played, else the green one.</summary>
    public static int Mail => Ram.link_armor < 3 ? Ram.link_armor : 0;

    /// <summary>
    /// One head (16 x 16 pixels, RGBA as <see cref="UiPainter.Pixels"/> takes them), its hair in <paramref name="hair"/>
    /// (BGR555; -1: the mail's own).
    /// </summary>
    public static uint[] Head(int head, int mail, int hair)
    {
        var px = new uint[16 * 16];
        byte[] gfx = Assets.kLinkGraphics;
        if (gfx == null)
            return px;
        var colors = new uint[16];
        for (int i = 1; i < 16; i++)
        {
            int c = LinkColors.Shown(mail, i - 1, 0, LinkColors.ClothesChosen, -1);
            if (i - 1 == LinkColors.kHair && hair >= 0)
                c = hair & 0x7fff;
            colors[i] = Rgba(c);
        }
        for (int t = 0; t < 4; t++)
        {
            int tile = head * 2 + (t & 1) + (t >> 1) * 16;   // top left, top right, bottom left, bottom right
            int b = tile * 32;
            if (b + 32 > gfx.Length)
                continue;
            for (int y = 0; y < 8; y++)
            {
                int p0 = gfx[b + y * 2], p1 = gfx[b + y * 2 + 1], p2 = gfx[b + 16 + y * 2], p3 = gfx[b + 16 + y * 2 + 1];
                for (int x = 0; x < 8; x++)
                {
                    int s = 7 - x;
                    int v = (p0 >> s & 1) | (p1 >> s & 1) << 1 | (p2 >> s & 1) << 2 | (p3 >> s & 1) << 3;
                    px[((t >> 1) * 8 + y) * 16 + (t & 1) * 8 + x] = colors[v];
                }
            }
        }
        return px;
    }

    /// <summary>A BGR555 color as RGBA (0xAABBGGRR, opaque), each 5-bit channel spread over 8 bits as the screen shows it.</summary>
    public static uint Rgba(int c)
    {
        uint r = (uint)(c & 31), g = (uint)(c >> 5 & 31), b = (uint)(c >> 10 & 31);
        r = r << 3 | r >> 2; g = g << 3 | g >> 2; b = b << 3 | b >> 2;
        return 0xff000000u | b << 16 | g << 8 | r;
    }

    // ---------------------------------------------------------------- the whole Link, walking

    private const int kWidth = 24, kHeight = 28, kLeft = 4, kTop = 2;   // the picture around him, room for his longest step
    private static readonly Dictionary<(int Facing, int Step), byte[]> s_bodies = new();   // each pixel's place in his colors, 0 none

    /// <summary>The size of <see cref="Body"/>.</summary>
    public static Point BodySize => new(kWidth, kHeight);

    /// <summary>
    /// Link walking, without his sword and shield, facing 0 up, 2 down, 4 left, 6 right: his graphics in use, the colors of a mail
    /// and of the gloves he wears (0 none, 1, 2) with those chosen (<see cref="LinkColors.Shown"/>). <see cref="BodySize"/> pixels, RGBA.
    /// </summary>
    public static uint[] Body(int facing, double seconds, int mail, int gloves, int[] clothes, int hair)
    {
        var px = new uint[kWidth * kHeight];
        if (Assets.kLinkGraphics == null)
            return px;
        int step = (int)(seconds * 7.5) % PlayerOam.StepsOfPose(0);
        if (!s_bodies.TryGetValue((facing, step), out var places))
            s_bodies[(facing, step)] = places = Places(facing, step);
        var colors = new uint[16];
        for (int i = 1; i < 16; i++)
            colors[i] = Rgba(LinkColors.Shown(mail, i - 1, gloves, clothes, hair));
        for (int i = 0; i < px.Length; i++)
            if (places[i] != 0)
                px[i] = colors[places[i]];
        return px;
    }

    /// <summary>His graphics may be others now (a mod's sprite): the pictures are made again.</summary>
    public static void ForgetBodies()
    {
        s_bodies.Clear();
        s_armed.Clear();
    }

    // ---------------------------------------------------------------- Link with his sword and his shield

    // A pose of his, every step of it in the same frame: each pixel's place in his colors, or in his gear's (+ kGear); and where it
    // is on his shield's picture (from the front, from beside), -1 elsewhere.
    private const int kGear = 16;
    private sealed record Pose(int Width, int Height, byte[][] Places, short[][] OnShield, LinkGear.Seen[] Seen);
    private static readonly Dictionary<(int Row, int Facing, GearPiece? Sword, GearPiece? Shield), Pose> s_armed = new();

    /// <summary>The row of his poses where he walks, and the one where he swings his sword.</summary>
    public const int Walking = 0, Swinging = 39;

    /// <summary>
    /// Link in a pose with a sword and a shield (null: none), facing 0 up, 2 down, 4 left, 6 right, in his colors chosen, those in those
    /// colors (as <see cref="LinkGear.AllChosen"/>), the shield with that picture on it: RGBA, and its size, the same at every step.
    /// </summary>
    public static (uint[] Pixels, int Width, int Height) Armed(int row, int step, int facing, GearPiece? sword, GearPiece? shield, int[] gear, ushort[] picture)
    {
        if (Assets.kLinkGraphics == null)
            return (new uint[1], 1, 1);
        if (!s_armed.TryGetValue((row, facing, sword, shield), out var pose))
            s_armed[(row, facing, sword, shield)] = pose = ArmedPose(row, facing, sword, shield);
        step %= pose.Places.Length;
        var (places, on) = (pose.Places[step], pose.OnShield[step]);
        var colors = new uint[32];
        for (int i = 1; i < 16; i++)
            colors[i] = Rgba(LinkColors.Shown(Mail, i - 1, Ram.link_item_gloves, LinkColors.ClothesChosen, Config.Instance?.LinkHairColor ?? -1));
        for (int place = 9; place < 16; place++)
            colors[kGear + place] = Rgba(LinkGear.ColorOf(sword ?? GearPiece.FighterSword, shield ?? GearPiece.FighterShield, place, gear));
        var laid = shield is not { } held || picture == null ? null
            : pose.Seen[step] == LinkGear.Seen.Front ? picture : pose.Seen[step] == LinkGear.Seen.Side ? LinkGear.SideOf(held, picture) : null;
        var px = new uint[places.Length];
        for (int i = 0; i < px.Length; i++)
            if (places[i] != 0)
                px[i] = laid != null && on[i] >= 0 && laid[on[i]] is > 0 and var own ? Rgba(own) : colors[places[i]];
        return (px, pose.Width, pose.Height);
    }

    // The steps of the swing shown, up to the sword right before him (the others have a point of their own, the longer swords').
    private static readonly int[] kSwing = { 0, 1, 2, 5 };

    /// <summary>How many steps of a row of his poses are shown.</summary>
    public static int StepsOf(int row) => row == Swinging ? kSwing.Length : PlayerOam.StepsOfPose(row);

    private static Pose ArmedPose(int row, int facing, GearPiece? sword, GearPiece? shield)
    {
        const int side = 128, middle = 56;
        int steps = StepsOf(row);
        var (places, on, seen) = (new byte[steps][], new short[steps][], new LinkGear.Seen[steps]);
        int left = side, top = side, right = 0, bottom = 0;
        for (int step = 0; step < steps; step++)
        {
            (places[step], on[step], seen[step]) = (new byte[side * side], new short[side * side], LinkGear.Seen.None);
            foreach (var piece in PlayerOam.PiecesOf(row, row == Swinging ? kSwing[step] : step, facing, (byte)(sword + 1 ?? 0), (byte)(shield - LinkGear.kSwords + 1 ?? 0), armed: true))
                for (int y = 0; y < piece.Size; y++)
                    for (int x = 0; x < piece.Size; x++)
                    {
                        int fx = piece.FlipX ? piece.Size - 1 - x : x, fy = piece.FlipY ? piece.Size - 1 - y : y;
                        int tile = piece.Tiles[fy / 8 * 2 + fx / 8], to = piece.X + x + middle, down = piece.Y + y + middle;
                        if (tile < 0 || to is < 0 or >= side || down is < 0 or >= side)
                            continue;
                        int v = piece.IsBody ? BodyPixel(tile, fx & 7, fy & 7)
                            : LinkGear.Tile(tile, sword ?? GearPiece.FighterSword, shield ?? GearPiece.FighterShield)?[(fy & 7) * 8 + (fx & 7)] ?? 0;
                        if (v == 0)
                            continue;
                        bool ofShield = !piece.IsBody && tile >= 0x9300;
                        if (ofShield)
                            seen[step] = (LinkGear.Seen)((piece.Tiles[0] - 0x9300) / 0x40);
                        int i = down * side + to;
                        (places[step][i], on[step][i]) = ((byte)(piece.IsBody ? v : kGear + v), (short)(ofShield ? fy * LinkGear.kSide + fx : -1));
                        (left, top, right, bottom) = (Math.Min(left, to), Math.Min(top, down), Math.Max(right, to + 1), Math.Max(bottom, down + 1));
                    }
        }
        int width = Math.Max(1, right - left), height = Math.Max(1, bottom - top);
        T[] Cut<T>(T[] from)
        {
            var cut = new T[width * height];
            for (int y = 0; y < height && right > left; y++)
                Array.Copy(from, (top + y) * side + left, cut, y * width, width);
            return cut;
        }
        return new Pose(width, height, Array.ConvertAll(places, Cut), Array.ConvertAll(on, Cut), seen);
    }

    private static int BodyPixel(int tile, int x, int y)
    {
        byte[] gfx = Assets.kLinkGraphics;
        int row = tile + y * 2, bit = 7 - x;
        return row + 17 >= gfx.Length ? 0 : gfx[row] >> bit & 1 | (gfx[row + 1] >> bit & 1) << 1 | (gfx[row + 16] >> bit & 1) << 2 | (gfx[row + 17] >> bit & 1) << 3;
    }

    private static byte[] Places(int facing, int step)
    {
        var places = new byte[kWidth * kHeight];
        byte[] gfx = Assets.kLinkGraphics;
        foreach (var piece in PlayerOam.PiecesOf(0, step, facing, 0, 0))
        {
            if (!piece.IsBody)
                continue;
            for (int y = 0; y < piece.Size; y++)
                for (int x = 0; x < piece.Size; x++)
                {
                    int fx = piece.FlipX ? piece.Size - 1 - x : x, fy = piece.FlipY ? piece.Size - 1 - y : y;
                    int b = piece.Tiles[fy / 8 * 2 + fx / 8], row = b + (fy & 7) * 2, bit = 7 - (fx & 7);
                    int to = piece.X + x + kLeft, down = piece.Y + y + kTop;
                    if (b < 0 || row + 17 >= gfx.Length || to is < 0 or >= kWidth || down is < 0 or >= kHeight)
                        continue;
                    int v = gfx[row] >> bit & 1 | (gfx[row + 1] >> bit & 1) << 1 | (gfx[row + 16] >> bit & 1) << 2 | (gfx[row + 17] >> bit & 1) << 3;
                    if (v != 0)
                        places[down * kWidth + to] = (byte)v;
                }
        }
        return places;
    }
}
