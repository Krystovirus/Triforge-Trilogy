using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.Engine.Play;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using LinkIs = Triforge.ZeldaGame.Player;

namespace Triforge.Modding;

/// <summary>
/// Makes the new game a benchmark's stretch begins with (<see cref="GameStart"/>), the same every time and on every device: the
/// console is reset, the engine's and the mods' own state is that of a new file, a new game file is made in memory, Link is given
/// his items and taken onto his tile, and the place settles. Nobody plays meanwhile, and nothing of it is saved.
/// </summary>
internal static class GameStarts
{
    private const int kBoot = 60;       // frames the program runs from the reset: its tables, its palettes
    private const int kStill = 40;      // frames the place is still before it is the start
    private const int kLongest = 3000;

    /// <summary>One is being made: the game is taken there by this alone.</summary>
    public static bool Making { get; private set; }

    private static byte[] s_port;       // the engine's own state before any game was played

    /// <summary>Once, before the first frame of the game.</summary>
    public static void Remember() => s_port = PortState.Capture();

    /// <summary>The start that is like now: where Link is, what he carries. Null, and why in words for the player: none can be made from here.</summary>
    public static GameStart Here(out string why)
    {
        why = null;
        if (!(main_module_index is 7 or 9 && submodule_index == 0) || link_player_handler_state is not (LinkIs.kPlayerState_Ground or LinkIs.kPlayerState_Swimming or LinkIs.kPlayerState_StartDash or LinkIs.kPlayerState_PermaBunny or LinkIs.kPlayerState_RecoilOther))
            why = Language.Say("Link has to be standing or walking somewhere: in a room or outdoors, with no message open.");
        else if (player_is_indoors == 0 && overworld_area_index >= 0x80)
            why = Language.Say("The game cannot start in this place by itself (the Master Sword's glade, Zora's Domain). Go outside it and start there.");
        if (why != null)
            return null;
        var items = Bytes(GameStart.ItemsAt, GameStart.ItemsSize);
        var story = Bytes(GameStart.StoryAt, GameStart.StorySize);
        bool dark = savegame_is_darkworld != 0;
        if (player_is_indoors != 0)
            return new(true, dungeon_room_index, (link_x_coord & 0x1ff) / 16, ((link_y_coord & 0x1ff) + 8) / 16, dark, null, items, story);
        var world = ModWorldRegistry.Instance.Current;
        // (the area he stands in: the game's own number changes some steps after the edge)
        int x = Math.Clamp((int)link_x_coord, 0, 0xfff), y = Math.Clamp(link_y_coord + 8, 0, 0xfff), cell = y >> 9 << 3 | x >> 9;
        int area = world == null ? Overworld.GameAreaHead(cell) | overworld_area_index & 0x40 : world.Head[cell];
        return new(false, area, (x - (area & 7) * 512) / 16, (y - ((area & 0x3f) >> 3) * 512) / 16, dark, world?.FullId, items, story);
    }

    private static byte[] Bytes(int at, int size) => g_ram.AsSpan(0xf000 + at, size).ToArray();

    /// <summary>
    /// The game at that start. What plays now is lost: who calls keeps it. The options and the view's shape are to be the benchmark's
    /// already. InvalidOperationException: the place is not there, or was not reached.
    /// </summary>
    /// <param name="run">runs a frame of the game with nothing pressed</param>
    public static ZeldaRtl.GameSnapshot Make(GameStart start, Action run)
    {
        ModWorld world = null;
        if (start.World != null && (world = ModWorldRegistry.Instance.All.FirstOrDefault(w => w.FullId == start.World)) == null)
            throw new InvalidOperationException($"its place is in a mod's world that is not here ({start.World})");
        ZeldaRtl.BeginForeignGame();
        ZeldaRtl.Reset(false);
        var empty = ZeldaRtl.CaptureState();
        (empty.Port, empty.Upper) = (s_port, null);
        ZeldaRtl.RestoreState(empty);
        ModHooks.StartAfresh();
        Making = true;
        try
        {
            for (int i = 0; i < kBoot; i++)
                run();
        }
        finally { Making = false; }
        NewFile();
        Wait(run, () => main_module_index is 7 or 9, "the new game did not begin");
        start.Items.CopyTo(g_ram, 0xf000 + GameStart.ItemsAt);
        start.Story.CopyTo(g_ram, 0xf000 + GameStart.StoryAt);
        savegame_is_darkworld = (byte)(start.Dark ? 0x40 : 0);
        Hud.Hud_SearchForEquippedItem();
        Hud.Hud_Rebuild();
        Hud.Hud_UpdateEquippedItem();
        try
        {
            if (start.Indoors)
                RoomArrival.Enter(start.Place, start.X, start.Y);
            else
                Game.World.ModWorlds.Warp(world, start.Place, start.X, start.Y);
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException or IndexOutOfRangeException) { throw new InvalidOperationException("its place is not in this game: " + ex.Message, ex); }
        run();
        // (outdoors: at an area's edge he may stand in the next one already)
        Wait(run, () => start.Indoors ? main_module_index == 7 && dungeon_room_index == start.Place : main_module_index == 9, $"the place was not reached ({(start.Indoors ? "room" : "area")} {start.Place:X})");
        return ZeldaRtl.CaptureState();
    }

    private static void Wait(Action run, Func<bool> there, string otherwise)
    {
        for (int frames = 0, still = 0; still < kStill; frames++)
        {
            if (frames > kLongest)
                throw new InvalidOperationException($"{otherwise}: module {main_module_index:x2}.{submodule_index:x2}, room {dungeon_room_index:x}, area {overworld_area_index:x}");
            run();
            still = submodule_index == 0 && there() ? still + 1 : 0;
        }
    }

    // As the speed test's: loaded at once, not by the next frame, so that no game file of the player's is opened by it.
    private static void NewFile()
    {
        byte[] s = ZeldaRtl.Env.sram;
        Array.Clear(s, 0, s.Length);
        for (int i = 0; i < 6; i++)
            BitConverter.TryWriteBytes(s.AsSpan(LoadGfx.kSrmOffs_Name + i * 2), (ushort)0xa9);
        BitConverter.TryWriteBytes(s.AsSpan(0x3e5), (ushort)0x55aa);
        BitConverter.TryWriteBytes(s.AsSpan(LoadGfx.kSrmOffs_DiedCounter), (ushort)0xffff);
        s[0x36c] = s[0x36d] = 0x18;
        s[0x379] = 0xf8;
        s[0x359] = s[0x35a] = 1;
        s[0x3c5] = 2;      // Zelda saved: Link wakes up at home
        s[0x3c6] = 0x10;
        g_ram[0] = g_ram[1] = 0;
        Messaging.CopySaveToWRAM();
        Misc.Module05_LoadFile();
        // (no question where to start: at home)
        savegame_is_darkworld = 0;
        which_entrance = 1;
        death_var5 = death_var4 = 0;
        (main_module_index, submodule_index, subsubmodule_index) = (6, 0, 0);
    }
}
