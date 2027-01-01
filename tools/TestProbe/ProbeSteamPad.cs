using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Triforge.Api;

namespace Probe;

/// <summary>
/// PPAD's controller as a Steam Controller of 2026: the engine's own reading of it (SteamPads) is given the messages such a one would
/// send, through its dongle, and the game has it the way it has the real one.
/// <list type="bullet">
/// <item>PPADKIND=steam: PPAD's buttons go this way (SU, SD, SL, SR beside them: its left stick, all the way)</item>
/// <item>PPADGONE="FROM-TO": switched off between these frames; PPADUNPLUG=FRAME: its dongle taken out for good</item>
/// <item>PPADSHAKE=FRAME: it is asked to shake for 60 frames; what it is told is logged</item>
/// </list>
/// </summary>
internal static class ProbeSteamPad
{
    public const int Stick = 200;   // SU SD SL SR: 200 to 203

    // its own bit of SDL's buttons
    private static readonly uint[] s_bits = { 0x1, 0x2, 0x4, 0x8, 0x4000, 0x10000, 0x40, 0x8000, 0x20, 0x80000, 0x200, 0x2000, 0x400, 0x1000, 0x800, 0x10, 0x80, 0x20000, 0x100, 0x40000 };
    private static readonly List<string> s_told = new();
    private static volatile int s_frame;

    public static void Plug(ModContext ctx, Func<int, int, bool> held)
    {
        int[] gone = Array.ConvertAll((Game.Launch.Get("PPADGONE") ?? "0-0").Split('-'), int.Parse);
        int unplug = int.TryParse(Game.Launch.Get("PPADUNPLUG"), out int u) ? u : int.MaxValue;
        byte number = 0;
        bool off = false;
        int Read(byte[] data, int ms)
        {
            Thread.Sleep(4);   // (it speaks 250 times a second)
            int f = s_frame;
            if (f >= unplug)
                return -1;
            if (gone[1] > 0 && f >= gone[0] && f < gone[1])
            {
                if (off)
                    return 0;
                off = true;
                data[0] = 0x79;
                data[1] = 1;
                return 2;
            }
            off = false;
            Array.Clear(data);
            data[0] = 0x42;
            data[1] = number++;
            uint buttons = 0;
            for (int b = 0; b < s_bits.Length; b++)
                if (held(b, f))
                    buttons |= s_bits[b];
            BitConverter.GetBytes(buttons).CopyTo(data, 2);
            void Axis(int at, bool full, bool other = false) => BitConverter.GetBytes((short)(full ? short.MaxValue : other ? short.MinValue : 0)).CopyTo(data, at);
            Axis(6, held(104, f));
            Axis(8, held(105, f));
            Axis(10, held(Stick + 3, f), held(Stick + 2, f));
            Axis(12, held(Stick, f), held(Stick + 1, f));
            return 64;
        }
        int Told(string what, byte[] data)
        {
            lock (s_told)
                s_told.Add($"{what} {data.Length}: {Convert.ToHexString(data.AsSpan(0, 10))}");
            return data.Length;
        }
        var pads = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Triforge.Presentation.Input.SteamPads")).First(t => t != null);
        pads.GetMethod("Plug").Invoke(null, new object[]
        {
            "a trial's", 0x1304, (Func<byte[], int, int>)Read, (Func<byte[], int>)(d => Told("feature", d)), (Func<byte[], int>)(d => Told("write", d)),
            (Action)(() => Told("closed", new byte[10])),
        });
        ctx.Log("pad: a Steam Controller of the trial's");
    }

    public static void Step(ModContext ctx, int frame)
    {
        s_frame = frame;
        if (int.TryParse(Game.Launch.Get("PPADSHAKE"), out int shake) && (frame == shake || frame == shake + 60))
            ctx.Log($"pad f{frame}: shake {(frame == shake ? "on" : "off")}: {Microsoft.Xna.Framework.Input.GamePad.SetVibration(0, frame == shake ? 0.5f : 0, frame == shake ? 0.25f : 0)}");
        lock (s_told)
            if (s_told.Count > 0 && frame % 10 == 0)
            {
                foreach (var g in s_told.GroupBy(t => t))
                    ctx.Log($"pad f{frame} told {g.Key} x{g.Count()}");
                s_told.Clear();
            }
    }
}
