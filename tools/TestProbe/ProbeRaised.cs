using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Probe;

/// <summary>
/// PRAISED=0,1 (the option "Bug fixes" off: the original's; on; with PROBE=room:RRRR): the raised blocks of a crystal switch (tile 0x67) put under Link in patterns, at every third
/// pixel (PRAISEDCLOSE=1: at each one, among the blocks), each direction held PRAISEDFRAMES frames (40): how many places hold him whichever way he goes, and what each rule changes
/// from the original's. PRAISEDAT=X:Y: the middle of a free floor (room pixels).
/// PRAISEDPATTERN: one of them only; room, roomflipped: the room's own blocks (Ganon's Tower, PROBE=room:006b, 120:112: the player's report)
/// </summary>
internal static class ProbeRaised
{
    // 16 x 16 blocks, from the corner of the pattern
    private static readonly (string Name, (int X, int Y)[] Blocks)[] kPatterns =
    {
        ("diagonal", new[] { (0, 0), (1, 1) }), ("other diagonal", new[] { (1, 0), (0, 1) }), ("one", new[] { (0, 0) }),
        ("two in a row", new[] { (0, 0), (1, 0) }), ("corner", new[] { (0, 0), (1, 0), (0, 1) }), ("four", new[] { (0, 0), (1, 0), (0, 1), (1, 1) }),
    };

    public static void Start(ModContext ctx)
    {
        if (Game.Launch.Get("PRAISED") is not { Length: > 0 } asked)
            return;
        var at = Array.ConvertAll((Game.Launch.Get("PRAISEDAT") ?? "128:128").Split(':'), int.Parse);
        int frames = int.TryParse(Game.Launch.Get("PRAISEDFRAMES"), out int f) ? f : 40, room = Convert.ToInt32(Game.Launch.Get("PROBE")[5..], 16), waited = 0;
        var only = Game.Launch.Get("PRAISEDPATTERN");
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (!Game.World.IsPlaying || Ram.dungeon_room_index != room || waited++ != 40)
                return;
            int ox = (room & 15) * 512 + at[0], oy = (room >> 4) * 512 + at[1];
            for (int k = 0; k < 16; k++)
                Ram.sprite_state[k] = 0;
            if (only == "room" || only == "roomflipped")   // the room's own blocks, as they are or turned over
            {
                if (only == "roomflipped")
                    Triforge.ZeldaGame.Dungeon.Dungeon_FlipCrystalPegAttribute();
                byte At(int x, int y) => Ram.Get_dung_bg2_attr_table(((y & 0x1f8) << 3) + ((x & 0x1f8) >> 3));
                for (int i = 0; i < 0x1000; i++)   // (the pots broken, as in the report)
                    if ((Ram.Get_dung_bg2_attr_table(i) & 0xf0) == 0x70)
                        Ram.Set_dung_bg2_attr_table(i, 0x0d);
                var ground = Enumerable.Range(0, 0x1000).Where(i => (Ram.Get_dung_bg2_attr_table(i) & ~1) == 0x66).ToList();
                ctx.Log($"raised room {room:x}: {ground.Count} tiles of blocks, {ground.Count(i => (Ram.Get_dung_bg2_attr_table(i) & 1) != 0)} up; around the report's place "
                    + string.Join("/", Enumerable.Range(-1, 6).Select(r => string.Join(" ", Enumerable.Range(-2, 7).Select(c => At(at[0] + c * 8, at[1] + r * 8).ToString("x2"))))));
                foreach (string rule in asked.Split(','))
                {
                    var ways = Ways(ox, oy, frames, int.Parse(rule), (x, y) => new[] { (0, 8), (15, 8), (0, 23), (15, 23) }.All(c => At(x + c.Item1, y + c.Item2) is 0 or 0x0d or 0x66 or 0x67)
                        && new[] { (0, 8), (15, 8), (0, 23), (15, 23) }.Any(c => At(x + c.Item1, y + c.Item2) == 0x67));
                    var stuck = ways.Where(p => p.Value.All(d => Math.Abs(d.X) + Math.Abs(d.Y) < 12)).Select(p => p.Key).ToList();
                    s_first ??= ways;
                    var worse = ways.Where(p => !p.Value.SequenceEqual(s_first[p.Key])).ToList();
                    ctx.Log($"raised rule {rule}: {ways.Count} places on a raised block, held {stuck.Count}, changed {worse.Count}; held at {string.Join(" ", stuck.Take(16).Select(p => $"{p.X:X},{p.Y:X}"))}; the report's "
                        + (ways.TryGetValue((0x1678, 0xC70), out var w) ? string.Join(" ", w) : "not tried"));
                }
                ctx.Log("raised: done");
                return;
            }
            foreach (var (name, blocks) in kPatterns.Where(p => only == null || p.Name == only))
            {
                for (int i = 0; i < 0x2000; i++)   // a bare floor, and the pattern
                    Ram.Set_dung_bg2_attr_table(i, 0);
                foreach (var (bx, by) in blocks)
                    for (int t = 0; t < 4; t++)
                        Ram.Set_dung_bg2_attr_table((((oy + by * 16 + (t >> 1) * 8) & 0x1f8) << 3) + (((ox + bx * 16 + (t & 1) * 8) & 0x1f8) >> 3), 0x67);
                var results = asked.Split(',').Select(rule => (Rule: rule, Ways: Ways(ox, oy, frames, int.Parse(rule)))).ToList();
                var first = results[0].Ways;
                foreach (var (rule, ways) in results)
                {
                    int held = ways.Values.Count(w => w.All(d => Math.Abs(d.X) + Math.Abs(d.Y) < 12)), under = ways.Keys.Count(p => Under(p, ox, oy, blocks));
                    var changed = ways.Where(p => !p.Value.SequenceEqual(first[p.Key])).ToList();
                    int free = changed.Count(p => !first[p.Key].All(d => Math.Abs(d.X) + Math.Abs(d.Y) < 12)), outside = changed.Count(p => !Under(p.Key, ox, oy, blocks));
                    ctx.Log($"raised {name}: rule {rule}: {ways.Count} places ({under} on a block), held {held}, changed {changed.Count}, of them not held before {free}, beside the blocks {outside}");
                    var stuck = ways.Where(p => p.Value.All(d => Math.Abs(d.X) + Math.Abs(d.Y) < 12)).Select(p => $"{p.Key.X - ox},{p.Key.Y - oy}").ToList();
                    if (stuck.Count > 0)
                        ctx.Log($"raised   held at {string.Join(" ", stuck.Take(24))}");
                    if (free > 0)
                        ctx.Log("raised   " + string.Join("; ", changed.Where(p => !first[p.Key].All(d => Math.Abs(d.X) + Math.Abs(d.Y) < 12)).Take(3)
                            .Select(p => $"{p.Key.X - ox},{p.Key.Y - oy}: {string.Join(" ", first[p.Key])} now {string.Join(" ", p.Value)}")));
                }
            }
            ctx.Log("raised: done");
        });
    }

    private static bool Under((int X, int Y) link, int ox, int oy, (int X, int Y)[] blocks) => blocks.Any(b =>
        link.X + 15 >= ox + b.X * 16 && link.X <= ox + b.X * 16 + 15 && link.Y + 23 >= oy + b.Y * 16 && link.Y + 8 <= oy + b.Y * 16 + 15);

    // From each place, how far each direction (up, down, left, right) takes him.
    private static Dictionary<(int X, int Y), (int X, int Y)[]> s_first;

    private static Dictionary<(int X, int Y), (int X, int Y)[]> Ways(int ox, int oy, int frames, int rule, Func<int, int, bool> there = null)
    {
        var ways = new Dictionary<(int X, int Y), (int X, int Y)[]>();
        Ram.enhanced_features0 = Ram.enhanced_features0 & ~Features.kFeatures0_MiscBugFixes | (rule != 0 ? Features.kFeatures0_MiscBugFixes : 0);
        var ram = (byte[])Ram.g_ram.Clone();
        var (y0, y1, x0, x1, step) = Game.Launch.Get("PRAISEDCLOSE") == "1" ? there != null ? (-24, 24, -40, 40, 1) : (-10, 12, -2, 18, 1) : (-28, 28, -20, 36, 3);   // (1: every pixel, among the blocks)
        for (int y = y0; y <= y1; y += step)
            for (int x = x0; x <= x1; x += step)
            {
                if (there != null && !there(ox + x, oy + y))
                    continue;
                var went = new (int, int)[4];
                for (int d = 0; d < 4; d++)
                {
                    Array.Copy(ram, Ram.g_ram, ram.Length);
                    Ram.link_x_coord = Ram.link_x_coord_prev = (ushort)(ox + x);
                    Ram.link_y_coord = Ram.link_y_coord_prev = (ushort)(oy + y);
                    for (int n = 0; n < frames; n++)
                    {
                        Ram.joypad1H_last = (byte)(8 >> d);
                        Ram.filtered_joypad_H = 0;
                        Triforge.ZeldaGame.Player.Link_Main();
                    }
                    went[d] = ((short)(Ram.link_x_coord - (ox + x)), (short)(Ram.link_y_coord - (oy + y)));
                }
                ways[(ox + x, oy + y)] = went;
            }
        Array.Copy(ram, Ram.g_ram, ram.Length);
        return ways;
    }
}
