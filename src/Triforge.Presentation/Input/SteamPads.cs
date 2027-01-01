using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Triforge.Diagnostics;

namespace Triforge.Presentation.Input;

/// <summary>
/// Valve's Steam Controller of 2026, by its cable, over Bluetooth or through its dongle, without Steam. SDL 2 does not know it, and
/// alone it types keys as a keyboard does (Enter for A, Escape for B). This is SDL 3's driver of it (SDL_hidapi_steam_triton.c, zlib
/// license: THIRD-PARTY-NOTICES.txt), altered: written again in C#, over what SDL 2 offers. It speaks to the controller by SDL's own
/// access to such devices, and gives it to SDL as a virtual controller: from there on, the game, the menus and the mods have it as any other.
/// Its touchpads and its movements are not read. Started by Steam, the game leaves it to Steam.
/// </summary>
internal static class SteamPads
{
    private const int kValve = 0x28de, kCable = 0x1302, kBluetooth = 0x1303, kDongle = 0x1304, kDongle2 = 0x1305;
    private const int kEvery = 1000, kAgain = 3;   // milliseconds between two looks; how many times one that cannot be opened is tried again

    private static readonly List<SteamPad> s_pads = new();
    private static readonly HashSet<string> s_refused = new();
    private static long s_next;
    private static uint s_changes;
    private static int s_again;
    private static bool s_kept;

    /// <summary>Once per update of the program, on its thread, before anything is read of the controllers.</summary>
    public static void Update()
    {
        try
        {
            long now = Environment.TickCount64;
            if (now >= s_next)
            {
                s_next = now + kEvery;
                if (OperatingSystem.IsAndroid())
                    s_next = long.MaxValue;   // (no SDL there)
                else if (SDL_hid_device_change_count() is var changes && (changes != s_changes || s_again > 0))
                {
                    if (changes != s_changes)
                        s_again = kAgain;
                    s_changes = changes;
                    s_again = Look() ? s_again - 1 : 0;
                }
            }
            bool any = false;
            for (int i = s_pads.Count - 1; i >= 0; i--)
            {
                any |= s_pads[i].Apply();
                if (!s_pads[i].Ended)
                    continue;
                GameLog.Log("[INPUT] a Steam Controller is gone");
                s_pads.RemoveAt(i);
                s_again = kAgain;   // (gone for a moment only, perhaps)
            }
            if (any)
                SDL_JoystickUpdate();   // (what was just given is read in this very update)
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            s_next = long.MaxValue;   // (no SDL, or one too old)
        }
    }

    /// <summary>Opens those that are there and not opened yet. True: one could not be, it is worth another try.</summary>
    private static bool Look()
    {
        var found = new Dictionary<string, HidInfo>();
        IntPtr list = SDL_hid_enumerate(kValve, 0);
        for (IntPtr at = list; at != IntPtr.Zero;)
        {
            var info = Marshal.PtrToStructure<HidInfo>(at);
            at = info.Next;
            if (IsOne(info.Product, info.UsagePage, info.Usage, info.Interface) && Marshal.PtrToStringUTF8(info.Path) is { Length: > 0 } path)
                found[path] = info;
        }
        SDL_hid_free_enumeration(list);

        bool refused = false;
        foreach (var (path, info) in found)
        {
            if (s_pads.Any(p => p.Path == path) || LeftToSteam(info.Product))
                continue;
            IntPtr pad = SDL_hid_open_path(path, 0);
            if (pad == IntPtr.Zero)
            {
                refused = true;
                if (s_refused.Add(path))
                    GameLog.Log($"[INPUT] a Steam Controller (28de:{info.Product:x4}) could not be opened: {Marshal.PtrToStringUTF8(SDL_GetError())}");
                continue;
            }
            if (!s_kept)
                s_kept = SDL_hid_init() == 0;   // (SDL's access to them stays when SDL itself is closed, before the program ends)
            GameLog.Log($"[INPUT] a Steam Controller (28de:{info.Product:x4}, interface {info.Interface}, {info.UsagePage:x4}:{info.Usage:x4}): opened");
            Plug(path, info.Product, (data, ms) => SDL_hid_read_timeout(pad, data, (UIntPtr)data.Length, ms),
                data => SDL_hid_send_feature_report(pad, data, (UIntPtr)data.Length), data => SDL_hid_write(pad, data, (UIntPtr)data.Length), () => SDL_hid_close(pad));
        }
        return refused;
    }

    /// <summary>The part of the device that says its buttons: not its keyboard nor its mouse; of a dongle, one of its four places.</summary>
    private static bool IsOne(int product, int usagePage, int usage, int at) =>
        product is >= kCable and <= kDongle2 && !(usagePage == 1 && usage is 2 or 6) && (product < kDongle || at is -1 or >= 2 and <= 5);

    /// <summary>The game was started by Steam, which gives it that controller itself (SDL's own two lists of what a game must not read).</summary>
    private static bool LeftToSteam(int product)
    {
        string only = Hint("SDL_GAMECONTROLLER_IGNORE_DEVICES_EXCEPT");
        return only.Length > 0 ? !Has(only) : Has(Hint("SDL_GAMECONTROLLER_IGNORE_DEVICES"));

        static string Hint(string name) => Marshal.PtrToStringUTF8(SDL_GetHint(name)) ?? "";
        bool Has(string all) => Regex.Matches(all, "0x([0-9a-f]+)/0x([0-9a-f]+)", RegexOptions.IgnoreCase)
            .Any(m => Convert.ToInt32(m.Groups[1].Value, 16) == kValve && Convert.ToInt32(m.Groups[2].Value, 16) == product);
    }

    /// <summary>A controller whose messages come and go by these four (the tests plug in one of their own).</summary>
    public static void Plug(string path, int product, Func<byte[], int, int> read, Func<byte[], int> feature, Func<byte[], int> write, Action close) =>
        s_pads.Add(new SteamPad(path, product, product >= kDongle, read, feature, write, close));

    // hid_device_info
    [StructLayout(LayoutKind.Sequential)]
    internal struct HidInfo
    {
        public IntPtr Path;
        public ushort Vendor, Product;
        public IntPtr Serial;
        public ushort Release;
        public IntPtr Maker, Name;
        public ushort UsagePage, Usage;
        public int Interface, Class, Subclass, Protocol;
        public IntPtr Next;
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetHint([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetError();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_JoystickUpdate();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_hid_init();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern uint SDL_hid_device_change_count();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_hid_enumerate(ushort vendor, ushort product);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_hid_free_enumeration(IntPtr list);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_hid_open_path([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int exclusive);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_hid_read_timeout(IntPtr pad, byte[] data, UIntPtr length, int ms);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_hid_send_feature_report(IntPtr pad, byte[] data, UIntPtr length);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_hid_write(IntPtr pad, byte[] data, UIntPtr length);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_hid_close(IntPtr pad);
}

/// <summary>One of them: a thread of its own listens and answers, the program's gives SDL what it holds.</summary>
internal sealed class SteamPad
{
    private const int kState = 0x42, kStateBluetooth = 0x45, kStateTimed = 0x47, kWireless = 0x79, kWirelessX = 0x46, kGone = 1, kThere = 2;
    private const int kStateSize = 46;     // the smallest whole message of what it holds
    private const int kKeysOff = 3000;     // it types keys again by itself unless told not to every few seconds
    private const int kShakeAgain = 40;    // it stops shaking by itself after 50 milliseconds

    public readonly string Path;
    private readonly bool _dongle;
    private readonly Func<byte[], int, int> _read;
    private readonly Func<byte[], int> _feature, _write;
    private readonly Action _close;
    private readonly object _lock = new();
    private readonly VirtualPad _given;
    private PadHeld _now = PadHeld.Rest;
    private bool _there, _over;

    // its own bit of each of SDL's buttons: A B X Y, back, guide, start, the sticks' clicks, L R, up down left right, "...", then under it R4 L4 R5 L5
    private static readonly uint[] kOwn =
    {
        0x1, 0x2, 0x4, 0x8, 0x4000, 0x10000, 0x40, 0x8000, 0x20, 0x80000, 0x200, 0x2000, 0x400, 0x1000, 0x800, 0x10, 0x80, 0x20000, 0x100, 0x40000,
    };

    /// <summary>One message of the controller (its first byte: 0x42, 0x45 or 0x47, the rest the same up to the sticks).</summary>
    private static PadHeld Of(ReadOnlySpan<byte> data)
    {
        return new PadHeld
        {
            Held = PadHeld.BitsOf(MemoryMarshal.Read<uint>(data[2..]), kOwn),
            LeftTrigger = PadHeld.Short(At(data, 6) * 2 - 32768), RightTrigger = PadHeld.Short(At(data, 8) * 2 - 32768),
            LeftX = At(data, 10), LeftY = PadHeld.Short(-At(data, 12)), RightX = At(data, 14), RightY = PadHeld.Short(-At(data, 16)),
        };

        static short At(ReadOnlySpan<byte> d, int i) => MemoryMarshal.Read<short>(d[i..]);
    }

    public SteamPad(string path, int product, bool dongle, Func<byte[], int, int> read, Func<byte[], int> feature, Func<byte[], int> write, Action close)
    {
        (Path, _dongle, _read, _feature, _write, _close) = (path, dongle, read, feature, write, close);
        _given = new VirtualPad("Steam Controller", 0x28de, (ushort)product);
        new Thread(Listen) { IsBackground = true, Name = "Steam Controller" }.Start();
    }

    // ---- the thread that listens ----

    private void Listen()
    {
        var data = new byte[64];
        // (report 1; "set these settings" 0x87, one of 3 bytes: number 9, the keys it types alone, to 0)
        var keysOff = new byte[64];
        new byte[] { 1, 0x87, 3, 9, 0, 0 }.CopyTo(keysOff, 0);
        var clock = Stopwatch.StartNew();
        long told = -kKeysOff, shaken = 0;
        int shaking = 0;
        try
        {
            while (true)
            {
                bool there = Volatile.Read(ref _there);
                long now = clock.ElapsedMilliseconds;
                if ((there || !_dongle) && now - told >= kKeysOff)
                {
                    _feature(keysOff);
                    told = now;
                }
                int shake = there ? _given.Shake : 0;
                if (there && (shake != shaking || shake != 0 && now - shaken >= kShakeAgain))
                {
                    _write(new byte[] { 0x80, 0, 0, 0, (byte)shake, (byte)(shake >> 8), 0, (byte)(shake >> 16), (byte)(shake >> 24), 0 });
                    shaken = now;
                }
                shaking = shake;
                int length = _read(data, there ? 20 : 250);
                if (length < 0)
                    break;
                if (length > 0)
                    Hear(data, length);
            }
        }
        finally
        {
            _close();
            lock (_lock)
                (_there, _over) = (false, true);
        }
    }

    private void Hear(byte[] data, int length)
    {
        switch (data[0])
        {
            case kState or kStateBluetooth or kStateTimed when length >= kStateSize:
                var held = Of(data);
                lock (_lock)
                    (_now, _there) = (held, true);
                break;
            case kWireless or kWirelessX when length >= 2 && data[1] is kGone or kThere:
                lock (_lock)
                {
                    if (_there != (data[1] == kThere))
                        _now = PadHeld.Rest;
                    _there = data[1] == kThere;
                }
                break;
        }
    }

    // ---- the program's thread ----

    /// <summary>Its device is no longer there, and SDL no longer has it.</summary>
    public bool Ended { get; private set; }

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
