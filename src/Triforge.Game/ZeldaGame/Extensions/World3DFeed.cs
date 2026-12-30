using System;
using System.Collections.Generic;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (presentation): what the world drawn in 3D (Host/World3D) must know of a frame beside the game's memory: who drew each of the
/// 128 sprite pieces, Link's pieces the magic cape hides, the marks put on the world map, the boulders just made. Kept apart from the RAM,
/// filled only while <see cref="On"/>: the game runs the same. The kinds are those of native/hd2d (scene.h).
/// </summary>
public static class World3DFeed
{
    public const int Link = 1, Sprite = 2, Ancilla = 3, Follower = 4, Garnish = 5, Story = 6;
    private const int kCapePieces = 12;

    /// <summary>Set by the presentation while it draws the world in 3D.</summary>
    public static bool On;

    /// <summary>For each piece: its owner's kind (0: none) and number.</summary>
    public static readonly byte[] Owners = new byte[256];

    /// <summary>Link's pieces as they would be without the cape, and the first of them; -1: he does not wear it.</summary>
    public static readonly byte[] CapeOam = new byte[4 * kCapePieces], CapeExt = new byte[kCapePieces];
    public static int CapeFirst = -1;

    /// <summary>The world map's marks: slot, size, flags, tile, x and y on the map, each.</summary>
    public static readonly List<short> Marks = new();

    /// <summary>The slots of the boulders made this frame.</summary>
    public static readonly List<int> Boulders = new();

    private static readonly byte[] s_before = new byte[0x200];
    private static int s_depth, s_kind, s_index;

    /// <summary>A frame of the game is about to run.</summary>
    public static void NewFrame()
    {
        if (!On)
            return;
        Array.Clear(Owners);
        Marks.Clear();
        Boulders.Clear();
        s_depth = 0;
    }

    // An object about to run: the pieces it writes are its, those of what it runs in turn too.
    internal static void Begin(int kind, int index)
    {
        if (!On || s_depth++ != 0)
            return;
        if (kind == Link)
            CapeFirst = -1;
        (s_kind, s_index) = (kind, index);
        Array.Copy(Ram.g_ram, 0x800, s_before, 0, 0x200);
    }

    internal static void End()
    {
        if (!On || s_depth == 0 || --s_depth != 0)
            return;
        var now = Ram.g_ram.AsSpan(0x800, 0x200);
        for (int e = 0; e < 128; e++)
            if (!now.Slice(e * 4, 4).SequenceEqual(s_before.AsSpan(e * 4, 4)))
                (Owners[2 * e], Owners[2 * e + 1]) = ((byte)s_kind, (byte)s_index);
        for (int i = 0; i < kCapePieces && s_kind == Link && CapeFirst >= 0 && CapeFirst + i < 128; i++)
            (Owners[2 * (CapeFirst + i)], Owners[2 * (CapeFirst + i) + 1]) = (Link, 0);
    }

    // Link's pieces from that one on, about to be hidden by the cape.
    internal static void KeepLink(int first)
    {
        if (!On || first < 0 || first + kCapePieces > 128)
            return;
        CapeFirst = first;
        Array.Copy(Ram.g_ram, 0x800 + 4 * first, CapeOam, 0, CapeOam.Length);
        for (int i = 0; i < kCapePieces; i++)
            CapeExt[i] = Ram.Get_bytewise_extended_oam(first + i);
    }

    internal static void Mark(int slot, int big, int flags, int tile)
    {
        if (On)
            Marks.AddRange(new[] { (short)slot, (short)big, (short)flags, (short)tile, (short)Ram.link_x_coord_spexit, (short)Ram.link_y_coord_spexit });
    }

    internal static void Boulder(int slot)
    {
        if (On)
            Boulders.Add(slot);
    }
}
