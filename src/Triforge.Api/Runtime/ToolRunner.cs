using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// The tools at work (Tool.Use): each use does what it can at once, and the rest on the next frames, for as long as something is left.
internal static class ToolRunner
{
    private const int kMostFrames = 90;
    private static readonly List<ToolUse> s_going = new();

    private static int s_place;

    private static int Place() => player_is_indoors != 0 ? 0x10000 | dungeon_room_index : overworld_area_index;

    public static ToolUse Begin(Tool tool, Box area, int? floor, IPlaced by, ToolWork works)
    {
        var use = new ToolUse(tool, area, (floor ?? by?.Floor ?? link_is_on_lower_level) != 0 ? 1 : 0, by, works);
        if (!WorldRegistry.Instance.IsPlaying || area.Width <= 0 || area.Height <= 0)
        {
            use.IsOver = true;
            return use;
        }
        var hub = EventHub.Instance.World;
        if (hub.ToolUsing.HasHandlers)
        {
            var args = new ToolUsingArgs(use);
            hub.ToolUsing.Raise(args);
            if (args.Cancel)
            {
                use.IsOver = use.Canceled = true;
                return use;
            }
        }
        if (tool.Sound is { } sound)
            GameSound.Instance.PlayEffect(sound);
        Call(tool, "Used", () => tool.Used?.Invoke(use));
        BlowRunner.Tell(use, BlowKind.Tool, use.Area, use.Floor, by, tool);
        Once(use);
        Before(use);
        if (!Ground(use))
        {
            s_place = Place();
            s_going.Add(use);
        }
        else
            use.IsOver = true;
        return use;
    }

    // What a blow does to the world: the enemies and the switches are the blow's own.
    private static ToolWork OfABlow(Tool tool) => tool.Works & ~(ToolWork.Enemies | ToolWork.Switches);

    /// <summary>An attack hit there, with this tool (null: none).</summary>
    public static void OnGround(Tool tool, int x, int y, int reach, int floor, IPlaced by)
    {
        if (tool != null)
            Begin(tool, new Box(x - reach, y - reach, reach * 2 + 1, reach * 2 + 1), floor, by, OfABlow(tool));
    }

    /// <summary>Is there something for it to do at that point?</summary>
    public static bool Meets(Tool tool, int x, int y, int floor, IPlaced by) =>
        Things(new ToolUse(tool, new Box(x - 2, y - 2, 5, 5), floor, by, OfABlow(tool))).Any();

    /// <summary>A frame of a weapon's stroke: one use for all of it, which goes where the weapon's end goes.</summary>
    public static void Along(ref ToolUse use, Tool tool, List<(double X, double Y)[]> paths, double width, int floor, IPlaced by)
    {
        int half = Math.Max(3, (int)(width / 2));
        foreach (var path in paths)
        {
            if (path.Length == 0)
                continue;
            var (x, y) = path[^1];
            var area = new Box((int)x - half, (int)y - half, half * 2 + 1, half * 2 + 1);
            if (use == null)
            {
                use = Begin(tool, area, floor, by, OfABlow(tool));
                use.Swings = !use.Canceled;
            }
            else if (use.Swings)
            {
                use.Area = area;
                BlowRunner.Tell(use, BlowKind.Tool, area, floor, by, tool);
                Once(use);
                Before(use);
                Ground(use);
            }
        }
    }

    public static void AfterFrame()
    {
        if (s_going.Count == 0)
            return;
        if (Place() != s_place)
        {
            Clear();
            return;
        }
        if (!WorldRegistry.Instance.IsPlaying)
            return;   // (a text, a menu, a wall falling in: it waits)
        foreach (var use in s_going.ToArray())
            if (Ground(use) || ++use.Frames >= kMostFrames)
            {
                use.IsOver = true;
                s_going.Remove(use);
            }
    }

    /// <summary>Another game file or moment: what was going on is over.</summary>
    public static void Clear()
    {
        foreach (var use in s_going)
            use.IsOver = true;
        s_going.Clear();
    }

    public static List<ToolHit> Find(ToolUse use)
    {
        var found = Sprites(use).ToList();
        found.AddRange(Things(use));
        return found;
    }

    private static bool May(ToolUse use, ToolHit hit)
    {
        bool may = true;
        if (use.Tool.CanDo is { } can)
            Call(use.Tool, "CanDo", () => may = can(use, hit));
        return may;
    }

    private static void Done(ToolUse use, ToolHit hit)
    {
        use.Hits.Add(hit);
        if (use.Tool.Did is { } did)
            Call(use.Tool, "Did", () => did(use, hit));
        if (EventHub.Instance.World.ToolDid.HasHandlers)
            EventHub.Instance.World.ToolDid.Raise(new ToolDidArgs(use, hit));
    }

    private static void Call(Tool tool, string what, Action call)
    {
        try { call(); }
        catch (Exception ex) { Triforge.Modding.ModLog.Error(tool.Mod, $"api: tool {tool} {what}", ex); }
    }

    // ---- sprites, once a use

    private static bool Does(ToolUse use, ToolWork work) => (use.Works & work) != 0;

    private static IEnumerable<ToolHit> Sprites(ToolUse use)
    {
        if (!Does(use, ToolWork.Enemies | ToolWork.Switches | ToolWork.Collect))
            yield break;
        int self = (use.By as Sprite)?.Slot ?? -1;
        foreach (var s in Game.Actors.OfType<Sprite>().Where(s => s.Exists && s.Slot != self && s.Floor == use.Floor).ToArray())
        {
            var work = s.ModType == null && s.GameType == SpriteId.CrystalSwitch ? ToolWork.Switches
                : s.Kind == ActorKind.Pickup ? ToolWork.Collect
                : PerkRunner.IsFoe(s) && (s.IsAlive || sprite_state[s.Slot] == 11) ? ToolWork.Enemies : ToolWork.None;
            if (Does(use, work) && use.Area.Overlaps(PerkRunner.BodyOf(s)))
                yield return new ToolHit(work, s.X, s.Y, s);
        }
    }

    private static void Once(ToolUse use)
    {
        foreach (var hit in Sprites(use))
            if (May(use, hit) && Touch(use, hit))
                Done(use, hit);
        if (use.Shaken || !Does(use, ToolWork.Shake))
            return;
        if (May(use, new ToolHit(ToolWork.Shake, use.Area.X, use.Area.Y)))
            for (int n = GroundTools.Shake(use.Area.X, use.Area.Y, use.Area.Width, use.Area.Height); n > 0; n--)
            {
                use.Shaken = true;
                Done(use, new ToolHit(ToolWork.Shake, use.Area.X + use.Area.Width / 2, use.Area.Y + use.Area.Height / 2));
            }
    }

    private static bool Touch(ToolUse use, ToolHit hit)
    {
        int k = hit.Sprite.Slot;
        switch (hit.Work)
        {
            case ToolWork.Switches:
                if (sprite_F[k] != 0)
                    return false;
                sprite_F[k] = 15;   // (as a blow of the sword leaves it)
                return true;
            case ToolWork.Collect:
                if (sprite_state[k] != 9 || sprite_delay_aux4[k] != 0)
                    return false;
                // (the game gives it to him where he touches it)
                (hit.Sprite.X, hit.Sprite.Y, hit.Sprite.Z) = (Game.Link.X, Game.Link.Y + 8, 0);
                return true;
        }
        var tool = use.Tool;
        var from = (X: use.By?.X ?? use.Area.X + use.Area.Width / 2, Y: use.By?.Y ?? use.Area.Y + use.Area.Height / 2);
        if (tool.HitsAsHammer || tool.HitsAs != null)
        {
            if (sprite_hit_timer[k] != 0 || sprite_state[k] == 10)
                return false;
            byte state = sprite_state[k], type = sprite_type[k];
            if (tool.HitsAsHammer)
            {
                if (!GroundTools.Hammer(k, from.X, from.Y))
                    return false;
            }
            else
            {
                if ((sprite_flags3[k] & 0x40) != 0)
                    return false;
                Triforge.ZeldaGame.Sprite.Sprite_Func15(k, (int)tool.HitsAs);
                if (sprite_type[k] != type)
                    return true;   // (the powder: it is another one now)
                if (sprite_give_damage[k] == 0 && sprite_state[k] == state)
                    return false;
            }
            if (sprite_give_damage[k] is > 0 and < 100)   // (more than that is no damage, but what it does to him)
            {
                sprite_give_damage[k] = (byte)Math.Clamp((int)Math.Round(sprite_give_damage[k] * tool.Power), 1, 99);
                if (tool.Push > 0)
                {
                    var pushed = Triforge.ZeldaGame.Sprite.Sprite_ProjectSpeedTowardsLocation(k, (ushort)from.X, (ushort)from.Y, (byte)Math.Clamp(tool.Push, 0, 127));
                    (sprite_x_recoil[k], sprite_y_recoil[k]) = ((byte)-(sbyte)pushed.x, (byte)-(sbyte)pushed.y);
                }
            }
        }
        else if (tool.Damage > 0 && !hit.Sprite.HurtBy((int)Math.Clamp(Math.Round(tool.Damage * tool.Power), 1, 127), use.By, tool.Push))
            return false;
        else if (tool.Damage <= 0 && tool.Gives == null)
            return false;
        if (tool.Gives is { } gives)
            hit.Sprite.Statuses.Give(gives);
        return true;
    }

    // ---- the ground and the room

    private static readonly (Terrain Kind, ToolWork Work)[] kTerrain =
    {
        (Terrain.Grass, ToolWork.Grass), (Terrain.Bush, ToolWork.Bushes), (Terrain.DarkBush, ToolWork.Bushes), (Terrain.Rock, ToolWork.Rocks), (Terrain.Pot, ToolWork.Pots),
    };

    private static IEnumerable<ToolHit> Things(ToolUse use)
    {
        var a = use.Area;
        const ToolWork tiles = ToolWork.Grass | ToolWork.Bushes | ToolWork.Pots | ToolWork.Rocks | ToolWork.BigRocks | ToolWork.RockPiles | ToolWork.Pegs | ToolWork.Dig;
        if (Does(use, ToolWork.LightTorches | ToolWork.PutOutTorches))
            for (int t = 0; t < GroundTools.Torches; t++)
                if (GroundTools.TorchAt(t, out int x, out int y, out bool burns) && OnFloor(t, use) && Does(use, burns ? ToolWork.PutOutTorches : ToolWork.LightTorches) && a.Overlaps(new Box(x, y, 16, 16)))
                    yield return new ToolHit(burns ? ToolWork.PutOutTorches : ToolWork.LightTorches, x, y);
        var walls = GroundTools.NeedsSuperBomb ? ToolWork.SuperBombWalls : ToolWork.CrackedWalls;
        if (Does(use, walls))
            foreach (var (x, y) in SecretRegistry.Instance.BombableWalls())
                if (a.Overlaps(new Box(x, y, player_is_indoors != 0 ? 32 : 32, player_is_indoors != 0 ? 32 : 16)))
                    yield return new ToolHit(walls, x, y);
        bool floors = player_is_indoors != 0 && Does(use, ToolWork.CrackedWalls);
        if (!Does(use, tiles) && !floors)
            yield break;
        int step = player_is_indoors != 0 ? 8 : 16;
        int right = Math.Min(a.Right, 0x10000), bottom = Math.Min(a.Bottom, 0x10000);
        for (int y = Math.Max(a.Y, 0) & -step; y < bottom; y += step)
            for (int x = Math.Max(a.X, 0) & -step; x < right; x += step)
            {
                if (WorldRegistry.Instance.BreakableAt(x, y, use.Floor) is { } kind)
                {
                    foreach (var (k, work) in kTerrain)
                        if (k == kind && Does(use, work))
                            yield return new ToolHit(work, x, y);
                }
                else if (Does(use, ToolWork.Pegs) && GroundTools.PegAt(x, y, use.Floor))
                    yield return new ToolHit(ToolWork.Pegs, x, y);
                else if (Does(use, ToolWork.Dig) && GroundTools.CanDig(x, y))
                    yield return new ToolHit(ToolWork.Dig, x, y);
                else if (GroundTools.BigThingAt(x, y) is not 0 and var big && Does(use, big == 1 ? ToolWork.RockPiles : ToolWork.BigRocks))
                    yield return new ToolHit(big == 1 ? ToolWork.RockPiles : ToolWork.BigRocks, x, y);
                else if (floors && GroundTools.CrackedFloorAt(x, y))
                    yield return new ToolHit(ToolWork.CrackedWalls, x, y);
            }
    }

    // (in a room whose two levels touch each other the game's own fire reaches both)
    private static bool OnFloor(int torch, ToolUse use) => dung_hdr_collision != 0 || GroundTools.TorchFloor(torch) == use.Floor;

    // What is so already, before this use does anything (ToolUse.AlreadyDone).
    private static void Before(ToolUse use)
    {
        void Is(ToolWork work, int x, int y)
        {
            if (!use.Struck.Contains((x, y)) && !use.Hits.Contains(new ToolHit(work, x, y)) && use.Seen.Add((work, x, y)))
                use.Found.Add(new ToolHit(work, x, y));
        }
        var a = use.Area;
        if (Does(use, ToolWork.LightTorches | ToolWork.PutOutTorches))
            for (int t = 0; t < GroundTools.Torches; t++)
                if (GroundTools.TorchAt(t, out int x, out int y, out bool burns) && OnFloor(t, use) && a.Overlaps(new Box(x, y, 16, 16)))
                {
                    var as_is = burns ? ToolWork.LightTorches : ToolWork.PutOutTorches;
                    // (one that does both turns it over: nothing is as it should be already)
                    if (Does(use, as_is) && !Does(use, burns ? ToolWork.PutOutTorches : ToolWork.LightTorches))
                        Is(as_is, x, y);
                }
        if (!Does(use, ToolWork.Pegs | ToolWork.Dig))
            return;
        int step = player_is_indoors != 0 ? 8 : 16;
        int right = Math.Min(a.Right, 0x10000), bottom = Math.Min(a.Bottom, 0x10000);
        for (int y = Math.Max(a.Y, 0) & -step; y < bottom; y += step)
            for (int x = Math.Max(a.X, 0) & -step; x < right; x += step)
                if (Does(use, ToolWork.Pegs) && GroundTools.PegDownAt(x, y, use.Floor))
                    Is(ToolWork.Pegs, x, y);
                else if (Does(use, ToolWork.Dig) && GroundTools.IsDug(x, y))
                    Is(ToolWork.Dig, x, y);
    }

    // One pass over it; true: nothing is left for a next frame.
    private static bool Ground(ToolUse use)
    {
        bool all = true;
        foreach (var hit in Things(use).ToArray())
        {
            // (lit by it, or put out: not again as it changes back)
            var key = (hit.X, hit.Y);
            bool torch = hit.Work is ToolWork.LightTorches or ToolWork.PutOutTorches;
            if (use.Struck.Contains(key) || !May(use, hit))
                continue;
            if (Do(use, hit))
            {
                if (torch || hit.Work == ToolWork.Dig)
                    use.Struck.Add(key);
                Done(use, hit);
                if (submodule_index != 0)
                    return false;   // (the game shows it: the rest after)
            }
            else if (StillThere(use, hit))
                all = false;
        }
        return all;
    }

    // (four tiles of one pot, one big rock: gone with the first)
    private static bool StillThere(ToolUse use, ToolHit hit) => hit.Work switch
    {
        ToolWork.Pegs => GroundTools.PegAt(hit.X, hit.Y, use.Floor),
        ToolWork.BigRocks or ToolWork.RockPiles => !OwBigArea.BufExt && GroundTools.BigThingAt(hit.X, hit.Y) != 0,
        ToolWork.Dig => GroundTools.CanDig(hit.X, hit.Y),
        ToolWork.LightTorches or ToolWork.PutOutTorches => true,
        ToolWork.CrackedWalls or ToolWork.SuperBombWalls => !GroundTools.IsReady,
        _ => WorldRegistry.Instance.BreakableAt(hit.X, hit.Y, use.Floor) != null,
    };

    private static bool Do(ToolUse use, ToolHit hit)
    {
        var (x, y) = (hit.X, hit.Y);
        switch (hit.Work)
        {
            case ToolWork.Pegs: return GroundTools.Pound(x, y, use.Floor);
            case ToolWork.Dig: return GroundTools.Dig(x, y);
            case ToolWork.BigRocks or ToolWork.RockPiles: return GroundTools.Burst(x, y);
            case ToolWork.CrackedWalls: return GroundTools.CrackedFloorAt(x, y) ? GroundTools.OpenFloor(x, y) : GroundTools.OpenWall(x, y);
            case ToolWork.SuperBombWalls: return GroundTools.OpenWall(x, y, super: true);
            case ToolWork.LightTorches or ToolWork.PutOutTorches:
                for (int t = 0; t < GroundTools.Torches; t++)
                    if (GroundTools.TorchAt(t, out int tx, out int ty, out _) && (tx, ty) == (x, y) && OnFloor(t, use))
                        return hit.Work == ToolWork.LightTorches ? GroundTools.LightTorch(t) : GroundTools.PutOutTorch(t);
                return false;
            default: return WorldRegistry.Instance.Break(x, y, use.Floor, rocks: true) != null;
        }
    }
}
