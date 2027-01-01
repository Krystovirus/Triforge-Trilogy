using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Triforge.Diagnostics;

namespace Triforge.Presentation.Input;

/// <summary>What a controller read by the engine itself holds: SDL's twenty first buttons, a bit each in SDL's order, and its six axes.</summary>
internal struct PadHeld
{
    public const int Buttons = 20, Axes = 6;

    public uint Held;
    public short LeftX, LeftY, RightX, RightY, LeftTrigger, RightTrigger;

    public static readonly PadHeld Rest = new() { LeftTrigger = short.MinValue, RightTrigger = short.MinValue };

    /// <summary>SDL's bits, from the controller's own bit of each (0: it has no such button).</summary>
    public static uint BitsOf(uint own, uint[] bits)
    {
        uint held = 0;
        for (int i = 0; i < bits.Length; i++)
            if ((own & bits[i]) != 0)
                held |= 1u << i;
        return held;
    }

    public static short Short(int v) => (short)Math.Clamp(v, short.MinValue, short.MaxValue);

    public readonly short Axis(int i) => i switch { 0 => LeftX, 1 => LeftY, 2 => RightX, 3 => RightY, 4 => LeftTrigger, _ => RightTrigger };
}

/// <summary>A controller SDL 2 does not know, or not whole, given to it as a virtual one: the game, the menus and the mods then have it as any other.</summary>
internal sealed class VirtualPad
{
    private static readonly Dictionary<int, VirtualPad> s_all = new();
    private static int s_numbers;
    private static readonly RumbleCall s_rumble = OnRumble;

    private readonly string _name;
    private readonly IntPtr _sdlName;
    private readonly ushort _vendor, _product;
    private readonly int _number;
    private IntPtr _joystick;
    private int _instance;
    private bool _refused;                 // SDL does not take it
    private PadHeld _given;
    private int _shake;

    public VirtualPad(string name, ushort vendor, ushort product)
    {
        (_name, _vendor, _product) = (name, vendor, product);
        _sdlName = Marshal.StringToCoTaskMemUTF8(name);
        s_all[_number = ++s_numbers] = this;
    }

    /// <summary>SDL has it now.</summary>
    public bool Attached => _joystick != IntPtr.Zero;

    /// <summary>How it is asked to shake: the slow motor in the low half, the fast one in the high half. (Read from any thread.)</summary>
    public int Shake => Volatile.Read(ref _shake);

    /// <summary>On the program's thread: gives SDL what the controller holds now, or takes it away. True: SDL has something new to take.</summary>
    public bool Apply(bool there, in PadHeld now)
    {
        bool changed = false;
        if (there && !Attached && !_refused)
            changed = Attach();
        else if (!there && Attached)
            Detach();
        if (!Attached)
            return changed;
        for (int i = 0; i < PadHeld.Buttons; i++)
            if (((now.Held ^ _given.Held) >> i & 1) != 0)
            {
                SDL_JoystickSetVirtualButton(_joystick, i, (byte)(now.Held >> i & 1));
                changed = true;
            }
        for (int i = 0; i < PadHeld.Axes; i++)
            if (now.Axis(i) != _given.Axis(i))
            {
                SDL_JoystickSetVirtualAxis(_joystick, i, now.Axis(i));
                changed = true;
            }
        _given = now;
        return changed;
    }

    /// <summary>It is gone for good.</summary>
    public void End()
    {
        if (Attached)
            Detach();
        s_all.Remove(_number);
    }

    private bool Attach()
    {
        var asked = new Description
        {
            Version = 1, Type = 1, Axes = PadHeld.Axes, Buttons = PadHeld.Buttons, Vendor = _vendor, Product = _product,
            Name = _sdlName, User = _number, Rumble = Marshal.GetFunctionPointerForDelegate(s_rumble),
        };
        int at = SDL_JoystickAttachVirtualEx(ref asked);
        if (at < 0 || (_joystick = SDL_JoystickOpen(at)) == IntPtr.Zero)
        {
            GameLog.Log($"[INPUT] a {_name} could not be given to SDL: {Marshal.PtrToStringUTF8(SDL_GetError())}");
            _refused = true;
            return false;
        }
        _instance = SDL_JoystickInstanceID(_joystick);
        _given = PadHeld.Rest;
        GameLog.Log($"[INPUT] a {_name}: connected");
        return true;
    }

    private void Detach()
    {
        for (int i = SDL_NumJoysticks() - 1; i >= 0; i--)
            if (SDL_JoystickGetDeviceInstanceID(i) == _instance)
            {
                SDL_JoystickDetachVirtual(i);
                break;
            }
        SDL_JoystickClose(_joystick);
        _joystick = IntPtr.Zero;
        Volatile.Write(ref _shake, 0);
        GameLog.Log($"[INPUT] a {_name}: disconnected");
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int RumbleCall(IntPtr user, ushort slow, ushort fast);

    private static int OnRumble(IntPtr user, ushort slow, ushort fast)
    {
        if (s_all.TryGetValue((int)user, out var pad))
            Volatile.Write(ref pad._shake, slow | fast << 16);
        return 0;
    }

    // SDL_VirtualJoystickDesc
    [StructLayout(LayoutKind.Sequential)]
    private struct Description
    {
        public ushort Version, Type, Axes, Buttons, Hats, Vendor, Product, Padding;
        public uint ButtonMask, AxisMask;
        public IntPtr Name, User, Update, SetPlayerIndex, Rumble, RumbleTriggers, SetLed, SendEffect;
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetError();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_NumJoysticks();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickAttachVirtualEx(ref Description asked);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickDetachVirtual(int index);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickGetDeviceInstanceID(int index);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickInstanceID(IntPtr joystick);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_JoystickOpen(int index);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_JoystickClose(IntPtr joystick);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickSetVirtualButton(IntPtr joystick, int button, byte value);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickSetVirtualAxis(IntPtr joystick, int axis, short value);
}
