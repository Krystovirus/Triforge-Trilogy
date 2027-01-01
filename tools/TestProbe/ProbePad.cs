using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Triforge.Api;

namespace Probe;

/// <summary>
/// A controller that does not exist, plugged into SDL itself (its virtual joysticks): the game reads it as a real one, the
/// way the system gives it, the window in front or not.
/// <list type="bullet">
/// <item>PPAD="FROM-TO:BUTTON;..." (frames of the program; SDL's buttons: 0 A, 1 B, 2 X, 3 Y, 4 Back, 6 Start, 7 left stick,
/// 11 Up, 12 Down, 13 Left, 14 Right; LT, RT: the triggers)</item>
/// <item>PPADEVERY=N: every N frames, whether the window is in front, Link's place and the screen open are logged</item>
/// <item>PPADLETTERS=1: its table gives its buttons by the letters on them, as SDL has it for a Nintendo controller and many
/// Super Nintendo-style ones (the right button is their A, the bottom one their B); 2: only the table, no press asked</item>
/// <item>PPADFOCUS=1: the game's window told it is in front from the start (its keyboard is read then)</item>
/// <item>PPADBEHIND="FROM-TO": another window in front of the game's between these frames, as SDL tells it (its events; on
/// the hidden desktop of the trials no window has SDL's own focus: the controller is heard there as it is behind another window)</item>
/// </list>
/// </summary>
internal static class ProbePad
{
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickAttachVirtual(int type, int axes, int buttons, int hats);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_JoystickOpen(int index);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickSetVirtualButton(IntPtr joystick, int button, byte value);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_JoystickSetVirtualAxis(IntPtr joystick, int axis, short value);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetError();

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetKeyboardFocus();
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetWindowFromID(uint id);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_PushEvent(byte[] e);

    private const int Trigger = 100;   // (LT 104, RT 105: 100 and SDL's axis)
    private static IntPtr s_pad;
    private static int s_frame;

    /// <summary>The controller, once plugged in.</summary>
    public static IntPtr Pad => s_pad;

    [StructLayout(LayoutKind.Sequential)] private struct Guid16 { public ulong A, B; }
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern Guid16 SDL_JoystickGetDeviceGUID(int index);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_GameControllerAddMapping([MarshalAs(UnmanagedType.LPUTF8Str)] string mapping);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GameControllerMappingForDeviceIndex(int index);

    // SDL's own entry for a controller with a Nintendo's letters: the same buttons named by the letters, or by their places.
    private static void Letters(ModContext ctx, int at)
    {
        var g = SDL_JoystickGetDeviceGUID(at);
        string id = Convert.ToHexString(BitConverter.GetBytes(g.A).Concat(BitConverter.GetBytes(g.B)).ToArray()).ToLowerInvariant();
        const string rest = "back:b4,guide:b5,start:b6,leftstick:b7,rightstick:b8,leftshoulder:b9,rightshoulder:b10,dpup:b11,dpdown:b12,dpleft:b13,dpright:b14,"
            + "leftx:a0,lefty:a1,rightx:a2,righty:a3,lefttrigger:a4,righttrigger:a5,";
        int byLetters = SDL_GameControllerAddMapping($"{id},8BitDo SN30 Pro,a:b1,b:b0,x:b3,y:b2,{rest}hint:SDL_GAMECONTROLLER_USE_BUTTON_LABELS:=1,");
        int byPlaces = SDL_GameControllerAddMapping($"{id},8BitDo SN30 Pro,a:b0,b:b1,x:b2,y:b3,{rest}hint:!SDL_GAMECONTROLLER_USE_BUTTON_LABELS:=1,");
        ctx.Log($"pad: letters {id}: by letters {byLetters}, by places {byPlaces}; {Marshal.PtrToStringUTF8(SDL_GameControllerMappingForDeviceIndex(at))}");
    }

    private static void TellFocus(bool gained)
    {
        for (uint id = 1; id < 20; id++)
            if (SDL_GetWindowFromID(id) != IntPtr.Zero)
            {
                var ev = new byte[56];
                BitConverter.GetBytes(0x200).CopyTo(ev, 0);   // SDL_WINDOWEVENT
                BitConverter.GetBytes(id).CopyTo(ev, 8);
                ev[12] = (byte)(gained ? 12 : 13);
                SDL_PushEvent(ev);
            }
    }

    public static void Start(ModContext ctx)
    {
        ProbeTaps.Start(ctx);
        if (Game.Launch.Get("PPAD") is not { Length: > 0 } asked)
            return;
        bool letters = Game.Launch.Get("PPADLETTERS") is "1" or "2", focus = Game.Launch.Get("PPADFOCUS") == "1";
        string taps = Game.Launch.Get("PTAPS") ?? "";
        var held = asked.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(h =>
        {
            var p = h.Split(':');
            var f = p[0].Split('-');
            return (From: int.Parse(f[0]), To: int.Parse(f[1]), Button: p[1] switch { "LT" => Trigger + 4, "RT" => Trigger + 5, "SU" or "SD" or "SL" or "SR" => ProbeSteamPad.Stick + "UDLR".IndexOf(p[1][1]), _ => int.Parse(p[1]) });
        }).ToArray();
        var behind = Array.ConvertAll((Game.Launch.Get("PPADBEHIND") ?? "0-0").Split('-'), int.Parse);
        bool gameSir = Game.Launch.Get("PPADKIND") == "gamesir", steam = gameSir || Game.Launch.Get("PPADKIND") == "steam";   // (ProbeGameSir, ProbeSteamPad)
        int every = int.TryParse(Game.Launch.Get("PPADEVERY"), out int e) ? e : 30;
        var bindings = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Triforge.Presentation.Input.InputBindings")).First(t => t != null);
        var front = bindings.GetField("WindowActive", BindingFlags.Public | BindingFlags.Static);
        void Step(string from)
        {
            if (gameSir && s_frame == 0)
                ProbeGameSir.Plug(ctx, (b, f) => held.Any(h => h.Button == b && f >= h.From && f <= h.To));
            else if (steam && s_frame == 0)
                ProbeSteamPad.Plug(ctx, (b, f) => held.Any(h => h.Button == b && f >= h.From && f <= h.To));
            else if (s_pad == IntPtr.Zero && s_frame == 0)
            {
                int at = SDL_JoystickAttachVirtual(1, 6, 21, 0);
                if (letters && at >= 0)
                    Letters(ctx, at);
                s_pad = at < 0 ? IntPtr.Zero : SDL_JoystickOpen(at);
                ctx.Log($"pad: plugged in at {at} {(s_pad == IntPtr.Zero ? Marshal.PtrToStringUTF8(SDL_GetError()) : "")}");
            }
            s_frame++;
            if (focus && s_frame == 30)
                TellFocus(true);
            if (s_frame == behind[0] || s_frame == behind[1])
            {
                bool lost = s_frame == behind[0];
                TellFocus(!lost);
                ctx.Log($"pad: {(lost ? "another window in front" : "the game's window in front again")} (SDL's own focus: {SDL_GetKeyboardFocus() != IntPtr.Zero})");
            }
            if (gameSir)
                ProbeGameSir.Step(s_frame);
            else if (steam)
                ProbeSteamPad.Step(ctx, s_frame);
            else if (s_pad == IntPtr.Zero)
                return;
            bool Held(int b) => held.Any(h => h.Button == b && s_frame >= h.From && s_frame <= h.To);
            for (int b = 0; b < 21 && !steam; b++)
                if (!taps.Contains($":{b}"))   // (ProbeTaps presses that one)
                    SDL_JoystickSetVirtualButton(s_pad, b, (byte)(Held(b) ? 1 : 0));
            for (int axis = 4; axis <= 5 && !steam; axis++)   // (a trigger at rest is its axis at the lowest)
                SDL_JoystickSetVirtualAxis(s_pad, axis, Held(Trigger + axis) ? short.MaxValue : short.MinValue);
            if (s_frame % every == 0)
                ctx.Log($"pad f{s_frame} {from} in front {front.GetValue(null)} link {Game.Memory.link_x_coord:x},{Game.Memory.link_y_coord:x} held {string.Join(",", held.Where(h => s_frame >= h.From && s_frame <= h.To).Select(h => h.Button))} read {Microsoft.Xna.Framework.Input.GamePad.GetState(0).Buttons}");
        }
        Game.Events.Frame.Ended.Subscribe(_ => Step("play"));
        Game.Events.Program.WhilePaused.Subscribe(_ => Step("screen"));
    }
}
