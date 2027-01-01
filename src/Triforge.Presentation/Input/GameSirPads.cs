using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Input;

/// <summary>
/// The buttons under GameSir's controllers of 8000 messages a second (G7 Pro 8K, Tarantula 8K; by cable or their dongle), that SDL 2 and
/// Windows do not tell: when the player asks for them (options, Controls), such a controller is read whole by the engine, and SDL's own of it is
/// left aside. This is SDL 3's driver of it (SDL_hidapi_gamesir.c, zlib license: THIRD-PARTY-NOTICES.txt), altered: written again in C#, over
/// what SDL 2 offers. Its movements and its lights are not read.
/// </summary>
internal static class GameSirPads
{
    public const int kVendor = 0x3537;
    private const int kG7Pro8K = 0x10b8, kTarantula8K = 0x103c;
    private const int kEvery = 1000;   // milliseconds between two looks

    private static readonly List<GameSirPad> s_parts = new();
    private static long s_next;
    private static uint s_changes;
    private static bool s_looked;

    /// <summary>Once per update of the program, on its thread, before anything is read of the controllers.</summary>
    public static void Update()
    {
        bool asked = SettingsStore.General.Controls.GameSirButtons && !OperatingSystem.IsAndroid();
        if (!asked && s_parts.Count == 0)
            return;
        try
        {
            long now = Environment.TickCount64;
            if (asked && now >= s_next)
            {
                s_next = now + kEvery;
                if (SDL_hid_device_change_count() is var changes && (changes != s_changes || !s_looked))
                {
                    (s_changes, s_looked) = (changes, true);
                    Look();
                }
            }
            bool any = false;
            for (int i = s_parts.Count - 1; i >= 0; i--)
            {
                if (!asked)
                    s_parts[i].Stop();
                any |= s_parts[i].Apply();
                if (s_parts[i].Ended)
                    s_parts.RemoveAt(i);
            }
            s_looked &= asked;
            if (any)
                SDL_JoystickUpdate();   // (what was just given is read in this very update)
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            s_next = long.MaxValue;   // (no SDL, or one too old)
        }
    }

    /// <summary>That controller of SDL's is one the engine reads by itself now: this one of it is left aside.</summary>
    public static bool Reads(int vendor, int product) => vendor == kVendor && product != 0 && s_parts.Exists(p => p.Product == product && p.Given);

    /// <summary>Opens every part of those that are there: the one that speaks as they do is the controller.</summary>
    private static void Look()
    {
        var found = new Dictionary<string, int>();
        IntPtr list = SDL_hid_enumerate(kVendor, 0);
        for (IntPtr at = list; at != IntPtr.Zero;)
        {
            var info = Marshal.PtrToStructure<SteamPads.HidInfo>(at);
            at = info.Next;
            if (info.Product is kG7Pro8K or kTarantula8K && !(info.UsagePage == 1 && info.Usage is 2 or 6)   // (not its mouse nor its keyboard)
                && Marshal.PtrToStringUTF8(info.Path) is { Length: > 0 } path)
                found[path] = info.Product;
        }
        SDL_hid_free_enumeration(list);
        foreach (var (path, product) in found)
        {
            if (s_parts.Exists(p => p.Path == path))
                continue;
            IntPtr pad = SDL_hid_open_path(path, 0);
            GameLog.Log($"[INPUT] a GameSir (3537:{product:x4}): {(pad == IntPtr.Zero ? "a part that cannot be opened" : "opened")}");
            if (pad != IntPtr.Zero)
                Plug(path, product, (data, ms) => SDL_hid_read_timeout(pad, data, (UIntPtr)data.Length, ms),
                    data => SDL_hid_write(pad, data, (UIntPtr)data.Length), () => SDL_hid_close(pad));
        }
    }

    /// <summary>A controller whose messages come and go by these three (the tests plug in one of their own).</summary>
    public static void Plug(string path, int product, Func<byte[], int, int> read, Func<byte[], int> write, Action close) =>
        s_parts.Add(new GameSirPad(path, product, read, write, close));

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_JoystickUpdate();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern uint SDL_hid_device_change_count();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_hid_enumerate(ushort vendor, ushort product);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_hid_free_enumeration(IntPtr list);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_hid_open_path([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int exclusive);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_hid_read_timeout(IntPtr pad, byte[] data, UIntPtr length, int milliseconds);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_hid_write(IntPtr pad, byte[] data, UIntPtr length);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_hid_close(IntPtr pad);
}

/// <summary>A part of one of them: a thread of its own listens, the program's gives SDL what it holds once it spoke.</summary>
internal sealed class GameSirPad
{
    private const int kAsks = 3, kAskEvery = 1000;   // it is asked that many times to tell everything, as long as it did not
    private const int kShakeAgain = 500;

    public readonly string Path;
    public readonly int Product;
    private readonly Func<byte[], int, int> _read;
    private readonly Func<byte[], int> _write;
    private readonly Action _close;
    private readonly object _lock = new();
    private readonly VirtualPad _given;
    private PadHeld _now = PadHeld.Rest;
    private bool _there, _over;
    private volatile bool _stop;

    // its own bit of each of SDL's buttons: A B X Y, back, guide, start, the sticks' clicks, L R, the cross (apart), Share, then under it R4 L4 R5 L5
    private static readonly uint[] kOwn =
    {
        0x1, 0x2, 0x8, 0x10, 0x400, 0x1000, 0x800, 0x2000, 0x4000, 0x40, 0x80, 0, 0, 0, 0, 0x8000, 0x800000, 0x400000, 0x2000000, 0x1000000,
    };
    // the cross, by its number (1 up, then round by the right): up 1, down 2, left 4, right 8
    private static readonly int[] kCross = { 0, 1, 9, 8, 10, 2, 6, 4, 5 };

    public GameSirPad(string path, int product, Func<byte[], int, int> read, Func<byte[], int> write, Action close)
    {
        (Path, Product, _read, _write, _close) = (path, product, read, write, close);
        _given = new VirtualPad("GameSir Controller", GameSirPads.kVendor, 0);
        new Thread(Listen) { IsBackground = true, Name = "GameSir controller" }.Start();
    }

    /// <summary>SDL has it from the engine.</summary>
    public bool Given => _given.Attached;

    /// <summary>Its device is no longer there, or no longer asked for, and SDL no longer has it.</summary>
    public bool Ended { get; private set; }

    public void Stop() => _stop = true;

    private void Listen()
    {
        var data = new byte[64];
        // ("tell everything": 0xA2, 1, 0)
        var ask = new byte[64];
        (ask[0], ask[1]) = (0xa2, 1);
        int asked = 0, shaking = 0;
        long askedAt = 0, shaken = 0;
        try
        {
            while (!_stop)
            {
                long now = Environment.TickCount64;
                bool there = Volatile.Read(ref _there);
                if (!there && asked < kAsks && now - askedAt >= kAskEvery)
                {
                    _write(ask);
                    (asked, askedAt) = (asked + 1, now);
                }
                int shake = there ? _given.Shake : 0;
                if (there && (shake != shaking || shake != 0 && now - shaken >= kShakeAgain))
                {
                    var told = new byte[64];
                    (told[0], told[1], told[2], told[3]) = (0xa2, 3, (byte)(shake >> 8), (byte)(shake >> 24));
                    _write(told);
                    shaken = now;
                }
                shaking = shake;
                int length = _read(data, there ? 20 : 250);
                if (length < 0)
                    break;
                // (a report of its own number, or none)
                int at = length > 3 && data[0] == 0x43 ? 1 : 0;
                if (length >= at + 16 && data[at] == 0xa1 && data[at + 1] == 0xc8)
                {
                    var held = Of(data.AsSpan(at + 2));
                    lock (_lock)
                        (_now, _there) = (held, true);
                }
            }
        }
        finally
        {
            _close();
            lock (_lock)
                (_there, _over) = (false, true);
        }
    }

    private static PadHeld Of(ReadOnlySpan<byte> d)
    {
        uint held = PadHeld.BitsOf((uint)(d[0] | d[1] << 8 | d[2] << 16 | d[3] << 24), kOwn);
        int cross = (d[2] & 15) < kCross.Length ? kCross[d[2] & 15] : 0;
        return new PadHeld
        {
            Held = held | (uint)cross << 11,
            LeftX = At(d, 4), LeftY = PadHeld.Short(-At(d, 6)), RightX = At(d, 8), RightY = PadHeld.Short(-At(d, 10)),
            LeftTrigger = PadHeld.Short(d[12] * 257 - 32768), RightTrigger = PadHeld.Short(d[13] * 257 - 32768),
        };

        static short At(ReadOnlySpan<byte> d, int i) => (short)(d[i] << 8 | d[i + 1]);
    }

    /// <summary>Gives SDL what it holds now. True: SDL has something new to take.</summary>
    public bool Apply()
    {
        PadHeld now;
        bool there, over;
        lock (_lock)
            (now, there, over) = (_now, _there, _over);
        bool changed = _given.Apply(there, now);
        if (over)
        {
            _given.End();
            Ended = true;
        }
        return changed;
    }
}
