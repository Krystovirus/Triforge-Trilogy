using System;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Probe;

/// <summary>
/// PSHUFFLE=CASE with PROBE=room:RRRR (PENEMIES=1 PGOD=1 PSCRIPT="20-135:32"): what a boss put in another room by a mod meets.
/// doors (006c): Arrghus and his puffs in place of the room's own; the puffs go at 200, he at 900; the shut doors and the room's tags logged;
/// shell (0016): Kholdstare in the room above, Link goes there through its door's place; the shell's "out of the picture" mark after the slide;
/// colors (any): a sprite palette loaded again right after a boss; the HUD's tiles before and after;
/// fish (0036, 0046, 0066, 0076): the most Pirogusu at once in PFRAMES frames (3000), Link standing still. 'shuffle' lines.
/// </summary>
internal static class ProbeShuffle
{
    public static void Start(ModContext ctx, string what, int room)
    {
        int n = 0, most = 0;
        bool slid = false;
        void Sprites(int to, int from)
        {
            var a = Game.World.Rooms[(RoomId)to];
            var d = a.Definition;
            d.Sprites.Clear();
            d.Sprites.AddRange(Game.World.Rooms[(RoomId)from].Definition.Sprites);
            d.SpriteGraphics = Game.World.Rooms[(RoomId)from].Definition.SpriteGraphics;
            a.Set(d);
        }
        if (what == "doors") Sprites(room, 0x06);
        if (what == "shell") Sprites(room - 0x10, 0xde);
        string All() => string.Join(" ", Enumerable.Range(0, 16).Where(k => Ram.sprite_state[k] != 0).Select(k => $"{k}:{Ram.sprite_type[k]:x2}/{Ram.sprite_state[k]}{(Ram.sprite_pause[k] != 0 ? "P" : "")}"));
        void Kill(byte type) { for (int k = 0; k <= ExtSpriteSlots.Last; k++) if (Ram.sprite_type[k] == type) Ram.sprite_state[k] = 0; }
        string Doors() => $"doors {(Ram.dung_flag_trapdoors_down != 0 ? "SHUT" : "open")} tags {Ram.Get_dung_hdr_tag(0):x2} {Ram.Get_dung_hdr_tag(1):x2}";
        Game.Events.Input.Read.Subscribe(e => { if (what == "shell" && n > 60 && !slid) e.Held = Buttons.Up; });
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            var m = Game.Memory;
            if (m.main_module_index != 7 || n == 0 && (RoomNumbers.Now != room || m.submodule_index != 0)) return;
            n++;
            if (what == "doors")
            {
                if (n == 200) Kill(0x8d);
                if (n == 900) Kill(0x8c);
                if (n is 1 or 60 or 199 or 210 or 899 or 910 or 960 or 1100) ctx.Log($"shuffle doors {n}: {Doors()} | {All()}");
            }
            else if (what == "shell")
            {
                if (n == 40) { m.cheatWalkThroughWalls = 1; Game.Link.X = Game.World.Rooms[(RoomId)room].WorldX(0) + int.Parse(Game.Launch.Get("PDOORX") ?? "120"); Game.Link.Y = Game.World.Rooms[(RoomId)room].WorldY(0) + 40; }
                if (n is 41 or 80 or 160 or 400) ctx.Log($"shuffle shell {n}: Link {Game.Link.X & 511},{Game.Link.Y & 511} state {m.link_player_handler_state} sub {m.submodule_index} room {RoomNumbers.Now:x}, doors {string.Join(" ", Game.World.Rooms[(RoomId)room].Definition.Doors.SelectMany(l => l).Select(x => $"{x.Side}{x.Position}:{x.Type}"))}");
                if (RoomNumbers.Now != room && m.submodule_index == 0 && !slid) { slid = true; n = 1000; ctx.Log($"shuffle shell: in {RoomNumbers.Now:x} | {All()}"); }
                if (n is 1060 or 1200) ctx.Log($"shuffle shell {n}: {All()} | hit marks {string.Join(" ", Enumerable.Range(0, 16).Where(k => Ram.sprite_type[k] is 0xa2 or 0xa3 && Ram.sprite_state[k] != 0).Select(k => $"{k} pause {Ram.sprite_pause[k]} health {Ram.sprite_health[k]}"))}");
            }
            else if (what == "colors" && n == 60)
            {
                string Hud() => string.Join(" ", Enumerable.Range(0x81, 7).Select(i => m.Get_hud_tile_indices_buffer(i).ToString("x4")));
                string before = Hud();
                Ram.overworld_palette_aux_or_main = 0x200;
                typeof(LoadGfx).GetMethod("ReloadSpriteAuxPalettes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, null);
                ctx.Log($"shuffle colors: {(before == Hud() ? "the HUD is whole" : "THE HUD CHANGED")}: {before} -> {Hud()}; the place asked for {Ram.overworld_palette_aux_or_main:x}");
                Ram.overworld_palette_aux_or_main = 0;
            }
            else if (what == "fish")
            {
                int last = int.Parse(Game.Launch.Get("PFRAMES") ?? "3000");
                most = Math.Max(most, Enumerable.Range(0, ExtSpriteSlots.Last + 1).Count(k => Ram.sprite_state[k] != 0 && Ram.sprite_type[k] == 0x94));
                if (n == last) ctx.Log($"shuffle fish: room {room:x}, at most {most} at once in {last} frames, bug fixes {((Ram.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 ? "on" : "off")}");
            }
        });
    }
}
