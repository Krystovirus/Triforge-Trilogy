using System;
using System.Runtime.InteropServices;

namespace Triforge.Retro;

/// <summary>rcheevos, by the plain functions of tools/retro/triforge_retro.c (the structures are its own, field by field).</summary>
internal static unsafe class RetroNative
{
    private const string Lib = "triforge_retro";

    [StructLayout(LayoutKind.Sequential)]
    internal struct Achievement
    {
        public long UnlockTime;
        public IntPtr Title, Description, BadgeUrl, BadgeLockedUrl, Progress, Label;
        public uint Id, Points;
        public int Unlocked, Category, Type, Bucket;
        public float Percent, Rarity;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Event
    {
        public IntPtr Text, Api;
        public Achievement Achievement;
        public uint Type, HasAchievement;
        public int Result;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Game
    {
        public IntPtr Title, BadgeUrl, Hash;
        public uint Id, Total, Unlocked, Unsupported, Points, PointsUnlocked;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate uint Read(uint address, byte* buffer, uint count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate void Call(IntPtr url, IntPtr post, IntPtr type, IntPtr answer, IntPtr data);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate void Told(Event* e);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate void Log(IntPtr message);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate void Done(int result, IntPtr error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate void Visit(Achievement* a);

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern IntPtr tfra_version();
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern int tfra_size(int which);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern IntPtr tfra_create(Read read, Call call, Told told, Log log);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_destroy(IntPtr client);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_host(IntPtr client, [MarshalAs(UnmanagedType.LPUTF8Str)] string host);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_answer(IntPtr answer, IntPtr data, int status, byte* body, int length);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_login(IntPtr client, [MarshalAs(UnmanagedType.LPUTF8Str)] string user, [MarshalAs(UnmanagedType.LPUTF8Str)] string token, Done told);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_load(IntPtr client, [MarshalAs(UnmanagedType.LPUTF8Str)] string hash, Done told);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_unload(IntPtr client);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern int tfra_loaded(IntPtr client);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_frame(IntPtr client);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_idle(IntPtr client);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_reset(IntPtr client);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern int tfra_progress_size(IntPtr client);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern int tfra_progress_save(IntPtr client, byte* buffer, int size);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern int tfra_progress_load(IntPtr client, byte* buffer, int size);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern int tfra_game(IntPtr client, Game* to);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern void tfra_list(IntPtr client, Visit visit);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] internal static extern int tfra_presence(IntPtr client, byte* buffer, int size);

    internal static string Text(IntPtr p) => p == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(p);

    /// <summary>The library is there and is the one this program was written for; else why not.</summary>
    internal static string Trouble()
    {
        try
        {
            string version = Text(tfra_version());
            if (version != RetroSite.Library)
                return $"rcheevos {version} is there, {RetroSite.Library} is expected";
            return tfra_size(0) == sizeof(Achievement) && tfra_size(1) == sizeof(Event) && tfra_size(2) == sizeof(Game) ? null : "its structures are not those expected";
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { return ex.Message; }
    }
}
