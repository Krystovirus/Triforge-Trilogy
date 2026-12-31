using System;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Probe;

/// <summary>
/// A walk through the game's rooms, on foot. PWALK="ROOM:X:Y;ROOM:X:Y;..." (hex; pixels of the world): in that room Link goes there, along X first, then Y, as a
/// player holds the pad ("ROOM:X:Y:y": along Y first; "ROOM:X:Y:j": put there at once, on the upper level); a place in another room than his is skipped once he is in the next one's. PWALKFROM="ROOM:X:Y:LOWER:MIRROR":
/// where he is put first, on which level; PWALKSAVED="ROOM:VV;...": what the game remembers of a room (its water let out: 80). Each change of room or level is logged;
/// PWALKLOG=1: the stairs and doors frame by frame, 2: which enemies are there, every 300 frames.
/// </summary>
internal static class ProbeWalk
{
    // The number the game has for it, of a room that a mod joins to others (Open Dungeons: 0x2836 is the game's 0x36).
    private static int Here => Ram.dungeon_room_index >= 0x2000 ? Ram.dungeon_room_index & 0x1ff : Ram.dungeon_room_index;

    /// <summary>The picture on his quarter of the room, as if he had come there on foot (a door slides it a whole quarter).</summary>
    public static void PictureOnHisQuarter()
    {
        int left = (Ram.link_x_coord & 0xff00), top = (Ram.link_y_coord & 0xfe00) + ((Ram.link_y_coord & 0x100) != 0 ? 0x110 : 0);
        Ram.BG1HOFS_copy2 = Ram.BG2HOFS_copy2 = (ushort)left;
        Ram.BG1VOFS_copy2 = Ram.BG2VOFS_copy2 = (ushort)top;
        (Ram.camera_x_coord_scroll_low, Ram.camera_x_coord_scroll_hi) = ((ushort)((left & 0x1ff) + 0x7f), (ushort)((left & 0x1ff) + 0x81));
        (Ram.camera_y_coord_scroll_low, Ram.camera_y_coord_scroll_hi) = ((ushort)((top & 0x1ff) + 0x77), (ushort)((top & 0x1ff) + 0x79));
    }

    public static void Start(ModContext ctx)
    {
        if (Game.Launch.Get("PWALK") is not { Length: > 0 } walk)
            return;
        int[][] places = walk.Split(';').Select(p => p.Split(':')).Select(p => new[] { Convert.ToInt32(p[0], 16), Convert.ToInt32(p[1], 16), Convert.ToInt32(p[2], 16), p.Length > 3 ? p[3] == "j" ? 2 : 1 : 0 }).ToArray();
        var from = Game.Launch.Get("PWALKFROM")?.Split(':').Select(v => Convert.ToInt32(v, 16)).ToArray();
        int next = 0, frame = 0, stuck = 0, frames = 0;
        bool placed = from == null;
        string last = "", at = "";
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            if (Game.World.IsPlaying)
                foreach (var s in (Game.Launch.Get("PWALKSAVED") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(':')))
                {
                    ushort r = Convert.ToUInt16(s[0], 16);
                    Ram.Set_save_dung_info(r, (ushort)(Ram.Get_save_dung_info(r) | Convert.ToByte(s[1], 16)));
                }
            if (!placed && Ram.main_module_index == 7 && Ram.submodule_index == 0 && Ram.dungeon_room_index == from[0] && ++frame > 60)
            {
                (Ram.link_x_coord, Ram.link_y_coord) = ((ushort)from[1], (ushort)from[2]);
                (Ram.link_is_on_lower_level, Ram.link_is_on_lower_level_mirror, Ram.is_standing_in_doorway) = ((byte)from[3], (byte)from[4], 0);
                if ((Ram.link_x_coord >> 8 & 1) != Ram.link_quadrant_x)
                    (Ram.link_quadrant_x == 0 ? (Action)Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_right : Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_left)();
                if ((Ram.link_y_coord >> 8 & 1) << 1 != Ram.link_quadrant_y)
                    (Ram.link_quadrant_y == 0 ? (Action)Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_down : Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_up)();
                PictureOnHisQuarter();
                placed = true;
            }
        });
        Game.Events.Input.Read.Subscribe(e =>
        {
            if (!placed || next >= places.Length || Ram.main_module_index != 7 || Ram.submodule_index != 0)
                return;
            int later = Array.FindIndex(places, next, p => p[0] == Here);
            if (later < 0)
                return;
            next = later;
            if (places[next][3] == 2)
            {
                (Ram.link_x_coord, Ram.link_y_coord, Ram.link_is_on_lower_level, Ram.link_is_on_lower_level_mirror) = ((ushort)places[next][1], (ushort)places[next][2], 0, 0);
                ctx.Log($"walk: put at place {next++}, room {Ram.dungeon_room_index:x4}");
                return;
            }
            int dx = places[next][1] - Ram.link_x_coord, dy = places[next][2] - Ram.link_y_coord;
            bool x = Math.Abs(dx) > 1, y = Math.Abs(dy) > 1;
            if (!x && !y)
            {
                ctx.Log($"walk: at place {next}, room {Ram.dungeon_room_index:x4}");
                next++;
                return;
            }
            bool alongX = places[next][3] == 0 ? x : !y;
            e.Held |= alongX ? dx > 0 ? Buttons.Right : Buttons.Left : dy > 0 ? Buttons.Down : Buttons.Up;
        });
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (!placed)
                return;
            string now = $"module {Ram.main_module_index:x}.{Ram.submodule_index:x} room {Ram.dungeon_room_index:x4} drawn {Ram.dungeon_room_index2:x2} level {Ram.link_is_on_lower_level} {Ram.link_is_on_lower_level_mirror}";
            if (now != last)
                ctx.Log($"walk: {last = now} link {Ram.link_x_coord:x4},{Ram.link_y_coord:x4} foes {Enumerable.Range(0, 16).Count(k => Ram.sprite_state[k] != 0)}");
            if (Game.Launch.Get("PWALKLOG") == "1" && Ram.submodule_index != 0)
                ctx.Log($"walk: {Ram.submodule_index:x}.{Ram.subsubmodule_index:x} link {Ram.link_x_coord:x4},{Ram.link_y_coord:x4} quarter {Ram.link_quadrant_x} {Ram.link_quadrant_y} picture {Ram.BG2HOFS_copy2:x4},{Ram.BG2VOFS_copy2:x4} direction {Ram.link_direction:x}");
            if (Game.Launch.Get("PWALKLOG") == "2" && ++frames % 300 == 0)
                ctx.Log($"walk: {frames} frames: " + string.Join(", ", Game.Actors.Sprites.Where(s => s.State != SpriteState.Inactive).GroupBy(s => (int)s.GameType).OrderBy(g => g.Key).Select(g => $"{g.Key:x2} x{g.Count()}")));
            string place = $"{Ram.link_x_coord:x4},{Ram.link_y_coord:x4}";
            stuck = place == at && Ram.submodule_index == 0 ? stuck + 1 : 0;
            at = place;
            if (stuck == 90)
                ctx.Log($"walk: does not move any more, link {place}, going to place {next}, tile {Ram.link_tile_below:x2}, state {Ram.link_player_handler_state:x2}");
        });
    }
}
