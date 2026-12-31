using System.IO;
using Triforge.ZeldaGame;

namespace Triforge.Host.Lan;

/// <summary>
/// The trials (--TF_LANTRACE=FOLDER): the game's memory as it was before each of the last frames, on both devices; written when the two are
/// not the same any more, to find where.
/// </summary>
internal static class LanTrace
{
    private static readonly string s_folder = LaunchArgs.Get("TF_LANTRACE");
    private static bool s_done;

    /// <summary>Before a frame, on the device whose game it is: every frame's memory is kept there (the last 600).</summary>
    public static void Keep(uint frame)
    {
        if (s_folder == null)
            return;
        Directory.CreateDirectory(s_folder);
        File.WriteAllBytes(Path.Combine(s_folder, $"open_{frame % 600}.bin"), Memory(frame));
    }

    private static byte[] s_after;

    /// <summary>After a frame, on the device whose game it is.</summary>
    public static void After()
    {
        if (s_folder != null)
            s_after = Memory(0);
    }

    /// <summary>What changed since, and not by a frame, is told in the log.</summary>
    public static void Changed(uint frame, bool loaded)
    {
        if (s_folder == null || s_after == null)
            return;
        var now = Memory(0);
        var at = new System.Collections.Generic.List<string>();
        for (int i = 4; i < now.Length && at.Count < 24; i++)
            if (now[i] != s_after[i])
                at.Add($"{i - 4:X5}:{s_after[i]:X2}>{now[i]:X2}");
        Triforge.Diagnostics.GameLog.Log($"[LAN] frame {frame}: changed between two frames{(loaded ? " (a state was loaded)" : "")}: {string.Join(" ", at)}");
    }

    public static void Differs(uint frame)
    {
        if (s_folder == null || s_done)
            return;
        s_done = true;
        Directory.CreateDirectory(s_folder);
        File.WriteAllBytes(Path.Combine(s_folder, "joined.bin"), Memory(frame));
    }

    private static byte[] Memory(uint frame)
    {
        var o = new MemoryStream();
        var w = new BinaryWriter(o);
        w.Write(frame);
        w.Write(Ram.g_ram, 0, 0x20000);
        w.Write(ZeldaRtl.Env.sram, 0, 0x2000);
        return o.ToArray();
    }
}
