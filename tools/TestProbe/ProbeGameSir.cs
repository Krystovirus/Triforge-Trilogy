using System;
using System.Linq;
using System.Threading;
using Triforge.Api;

namespace Probe;

/// <summary>PPADKIND=gamesir: PPAD's buttons (SDL's numbers, 0 to 19) told as a GameSir of 8000 messages a second does, to the engine's own reading of it (GameSirPads; its option on).</summary>
internal static class ProbeGameSir
{
    // its own bit of SDL's buttons (11 to 14, the cross, is a number apart)
    private static readonly uint[] s_bits = { 0x1, 0x2, 0x8, 0x10, 0x400, 0x1000, 0x800, 0x2000, 0x4000, 0x40, 0x80, 0, 0, 0, 0, 0x8000, 0x800000, 0x400000, 0x2000000, 0x1000000 };
    private static volatile int s_frame;
    private static volatile bool s_asked;

    public static void Step(int frame) => s_frame = frame;

    public static void Plug(ModContext ctx, Func<int, int, bool> held)
    {
        int Read(byte[] data, int ms)
        {
            Thread.Sleep(4);
            if (!s_asked)
                return 0;   // (silent until it is asked to tell everything)
            int f = s_frame;
            Array.Clear(data);
            (data[0], data[1], data[2]) = (0x43, 0xa1, 0xc8);
            uint buttons = 0;
            for (int b = 0; b < s_bits.Length; b++)
                if (held(b, f))
                    buttons |= s_bits[b];
            buttons |= (held(11, f) ? 1u : held(14, f) ? 3u : held(12, f) ? 5u : held(13, f) ? 7u : 0u) << 16;
            BitConverter.GetBytes(buttons).CopyTo(data, 3);
            return 64;
        }
        int Write(byte[] data)
        {
            s_asked |= data[0] == 0xa2 && data[1] == 1;
            return data.Length;
        }
        var pads = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Triforge.Presentation.Input.GameSirPads")).First(t => t != null);
        pads.GetMethod("Plug").Invoke(null, new object[] { "a trial's", 0x10b8, (Func<byte[], int, int>)Read, (Func<byte[], int>)Write, (Action)(() => ctx.Log("pad: the GameSir let go")) });
        ctx.Log("pad: a GameSir of the trial's");
    }
}
