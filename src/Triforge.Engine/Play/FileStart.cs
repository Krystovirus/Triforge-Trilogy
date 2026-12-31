using System;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Play;

/// <summary>
/// A game file played without the file select: made if there is none, then loaded as the file select loads the one chosen. Between
/// two frames of the game only, from its title or its file select.
/// </summary>
public static class FileStart
{
    private const int kSize = 0x500;

    /// <summary>The title is far enough (its first steps clear the memory), or the file select shows, or the story told after the title.</summary>
    public static bool IsPossible => Ram.main_module_index switch
    {
        0x00 => Ram.submodule_index >= 2,
        0x01 => Ram.submodule_index == 5,
        0x14 => true,
        _ => false,
    };

    /// <summary>A new game file there (1-3), as the name screen makes one, without a name.</summary>
    public static void MakeNew(int file)
    {
        byte[] sram = ZeldaRtl.Env.sram;
        int at = (file - 1) * kSize;
        Array.Clear(sram, at, kSize);
        for (int i = 0; i < 6; i++)
            BitConverter.TryWriteBytes(sram.AsSpan(at + LoadGfx.kSrmOffs_Name + i * 2), (ushort)0xa9);
        SelectFile.BeginFile(sram, at);
        SelectFile.Intro_FixCksum(sram, at);
        ZeldaRtl.ZeldaWriteSram();
        NameLanguages.Written(file - 1);
        if (!ZeldaRtl.ForeignGame)
            SettingsStore.FileNamed(file);
        GameFileWatch.Seen = (GameFileWatch.Seen.Module, file);
        GameLog.Log($"game file {file} made without the name screen");
    }

    /// <summary>The game loads that file (1-3): its next frame does it.</summary>
    public static void Play(int file)
    {
        Ending.FadeMusicAndResetSRAMMirror();
        Ram.is_nmi_thread_active = 0;           // (the title's turning triforce, as the file select stops it)
        Ram.nmi_flag_update_polyhedral = 0;
        Ram.srm_var1 = (ushort)(file * 2);
        BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0), (ushort)((file - 1) * kSize));
        Messaging.CopySaveToWRAM();
    }
}
