using System;

namespace Triforge.ZeldaGame;

/// <summary>Port (modding): Link drawn in his colors changed (<see cref="IPlayerHost.LinkTint"/>), as a sprite with colors of its own.</summary>
internal static class LinkTinted
{
    private static readonly byte[] s_before = new byte[0x200];
    private static bool s_on;

    public static void Begin()
    {
        s_on = GameHost.Player.LinkTint != null && ZeldaRtl.Env.ppu != null;
        if (s_on)
            Array.Copy(Ram.g_ram, 0x800, s_before, 0, s_before.Length);
    }

    public static void End()
    {
        if (!s_on || GameHost.Player.LinkTint is not { } tint)
            return;
        s_on = false;
        var ppu = ZeldaRtl.Env.ppu;
        var rows = new ushort[8][];
        int shadow = OamOwners.LinkShadow;
        for (int e = 0; e < 128; e++)
        {
            int o = e * 4;
            if (Ram.g_ram.AsSpan(0x800 + o, 4).SequenceEqual(s_before.AsSpan(o, 4)) || shadow >= 0 && (e == shadow || e == shadow + 1))
                continue;
            int row = Ram.g_ram[0x803 + o] >> 1 & 7;
            if (ppu.oamColorsStamp[e] == ppu.oamStamp && ppu.oamColors[e] is { } chosen)   // (his sword, his shield in the player's colors)
            {
                var tinted = new ushort[16];
                for (int c = 1; c < 16; c++)
                    tinted[c] = (ushort)(tint((ushort)(chosen[c] != 0 ? chosen[c] & 0x7fff : ppu.cgram[0x80 + row * 16 + c])) | 0x8000);
                ppu.oamColors[e] = tinted;
                continue;
            }
            if (rows[row] == null)
            {
                rows[row] = new ushort[16];
                for (int c = 1; c < 16; c++)   // (from what is shown: it fades with the picture)
                    rows[row][c] = (ushort)(tint(ppu.cgram[0x80 + row * 16 + c]) | 0x8000);
            }
            (ppu.oamColors[e], ppu.oamColorsStamp[e]) = (rows[row], ppu.oamStamp);
        }
    }
}
