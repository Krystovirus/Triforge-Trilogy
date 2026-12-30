using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// What strikes now, read after each frame from Link's sword and items, and told by the mods' tools, weapons and companions; and the room's blocks, and Link's steps.
internal static class BlowRunner
{
    private static readonly List<Blow> s_now = new();
    private static readonly Blow[] s_items = new Blow[64];   // by ancilla slot
    private static readonly int[] s_itemType = new int[64];
    private static Blow s_swing;
    private static int s_swingFrame;
    private static readonly Dictionary<object, Blow> s_told = new();
    private static readonly Dictionary<int, Blow> s_thrown = new();
    private static (int X, int Y)? s_step;
    private static int s_place;
    private static readonly Dictionary<int, (int X, int Y)> s_sliding = new(), s_seen = new();   // (by slot: where it slides from, where it was at rest)

    public static IReadOnlyList<Blow> Now => s_now;

    /// <summary>The feet of Link: the tile he stands on.</summary>
    public static (int X, int Y) Feet => (link_x_coord + 8, link_y_coord + 20);

    public static void Clear()
    {
        s_now.Clear();
        Array.Clear(s_items);
        (s_swing, s_step) = (null, null);
        s_told.Clear();
        s_thrown.Clear();
        s_sliding.Clear();
        s_seen.Clear();
    }

    // ---- told by the mods' own

    /// <summary>A mod's tool, weapon or companion strikes there in this frame. <paramref name="one"/>: the same object for all of one blow.</summary>
    public static void Tell(object one, BlowKind kind, Box area, int floor, IPlaced by, Tool tool = null, ModWeapon weapon = null, Func<Box, bool> exactly = null)
    {
        if (!s_told.TryGetValue(one, out var blow))
            s_told[one] = blow = new Blow(kind | OfTool(tool), by) { Tool = tool, Weapon = weapon };
        (blow.Area, blow.Floor, blow.Exactly, blow.Seen) = (area, floor, exactly, true);
    }

    private static BlowKind OfTool(Tool tool)
    {
        if (tool == null)
            return BlowKind.None;
        var all = ToolRegistry.Instance;
        var kind = tool == all.Sword ? BlowKind.Sword : tool == all.Hammer ? BlowKind.Hammer : tool == all.Shovel ? BlowKind.Shovel : tool == all.Dash ? BlowKind.Dash
            : tool.HitsAs switch
            {
                Weapon.Boomerang => BlowKind.Boomerang, Weapon.Beam => BlowKind.SwordBeam, Weapon.Arrow => BlowKind.Arrow, Weapon.Hookshot => BlowKind.Hookshot,
                Weapon.Bomb => BlowKind.Bomb, Weapon.SilverArrow => BlowKind.SilverArrow, Weapon.Powder => BlowKind.Powder, Weapon.FireRod => BlowKind.FireRod,
                Weapon.IceRod => BlowKind.IceRod, Weapon.Bombos => BlowKind.Bombos, Weapon.Ether => BlowKind.Ether, Weapon.Quake => BlowKind.Quake, _ => BlowKind.None,
            };
        return kind | BlowKind.Tool;
    }

    // ---- each frame

    public static void AfterFrame()
    {
        int place = player_is_indoors != 0 ? 0x10000 | dungeon_room_index : overworld_area_index;
        if (place != s_place || main_module_index is not (0x07 or 0x09 or 0x0b))
        {
            Clear();
            s_place = place;
        }
        Blocks();
        if (!WorldRegistry.Instance.IsPlaying)
        {
            s_now.Clear();
            return;
        }
        Steps();
        s_now.Clear();
        Swing();
        Items();
        Thrown();
        foreach (var (one, blow) in s_told.ToArray())
        {
            if (!blow.Seen)
            {
                s_told.Remove(one);
                continue;
            }
            blow.Seen = false;
            s_now.Add(blow);
        }
        foreach (var blow in s_now)
            blow.Frames++;
        if (s_now.Count != 0 && EventHub.Instance.World.Struck.HasHandlers)
            foreach (var blow in s_now.ToArray())
                Strikes(blow);
    }

    private static Blow Now_(Blow blow, Box area, int floor)
    {
        (blow.Area, blow.Floor) = (area, floor);
        s_now.Add(blow);
        return blow;
    }

    // His sword, his hammer, his dash: the box the game checks the sprites against.
    private static void Swing()
    {
        bool hammer = (link_item_in_hand & 10) != 0, net = (link_position_mode & 0x10) != 0;
        bool dash = link_is_running != 0 && link_countdown_for_dash == 0;
        bool sword = button_b_frames != 0 && link_sword_type is > 0 and < 0xff;
        var kind = net || link_is_bunny_mirror != 0 || player_oam_y_offset == 0x80 ? BlowKind.None
            : link_is_running != 0 ? dash ? BlowKind.Dash : BlowKind.None
            : hammer ? BlowKind.Hammer : !sword ? BlowKind.None : (button_b_frames & 0x80) != 0 ? BlowKind.Spin : BlowKind.Sword;
        if (kind == BlowKind.None)
        {
            s_swing = null;
            return;
        }
        // (a cut right after another: the count of its frames begins again)
        if (s_swing == null || s_swing.Kind != kind || kind == BlowKind.Sword && button_b_frames < s_swingFrame && button_b_frames < 9)
            s_swing = new Blow(kind, Game.Link);
        s_swingFrame = button_b_frames;
        var hb = new Triforge.ZeldaGame.Sprite.SpriteHitBox();
        Triforge.ZeldaGame.Sprite.Player_SetupActionHitBox(ref hb);
        if (hb.r8_xhi == 0x80 || hb.r2 == 0 || hb.r3 == 0)
            return;
        Now_(s_swing, new Box(hb.r0_xlo | hb.r8_xhi << 8, hb.r1_ylo | hb.r9_yhi << 8, hb.r2, hb.r3), link_is_on_lower_level);
    }

    private static BlowKind KindOf(int k) => (AncillaId)ancilla_type[k] switch
    {
        AncillaId.Arrow => link_item_bow >= 3 ? BlowKind.SilverArrow : BlowKind.Arrow,
        AncillaId.Boomerang => BlowKind.Boomerang,
        AncillaId.Hookshot => BlowKind.Hookshot,
        AncillaId.FireRodShot => BlowKind.FireRod,
        AncillaId.IceRodShot => BlowKind.IceRod,
        AncillaId.SwordBeam => BlowKind.SwordBeam,
        AncillaId.MagicPowder => BlowKind.Powder,
        AncillaId.LampFlame => BlowKind.Lamp,
        AncillaId.SomariaBullet => BlowKind.Somaria,
        AncillaId.ByrnaSpark => BlowKind.Byrna,
        AncillaId.Bomb => ancilla_item_to_link[k] != 0 ? BlowKind.Bomb : BlowKind.None,   // (its step: it goes off)
        AncillaId.BigBombExplosion => BlowKind.Bomb,
        AncillaId.Bombos => BlowKind.Bombos,
        AncillaId.Ether => BlowKind.Ether,
        AncillaId.Quake => BlowKind.Quake,
        _ => BlowKind.None,
    };

    private const BlowKind kSpells = BlowKind.Bombos | BlowKind.Ether | BlowKind.Quake;

    private static void Items()
    {
        int slots = Math.Min(AncillaTable.SlotCount, s_items.Length);
        for (int k = 0; k < slots; k++)
        {
            var had = s_items[k];
            var kind = ancilla_type[k] != 0 ? KindOf(k) : BlowKind.None;
            // a spell strikes all that is in the picture as it ends
            if (had != null && had.Is(kSpells) && kind != had.Kind && !s_items.Any(o => o != null && o != had && o.Kind == had.Kind))
                Now_(had, new Box(BG2HOFS_copy2, BG2VOFS_copy2, 256, 224), link_is_on_lower_level);
            if (kind == BlowKind.None)
            {
                s_items[k] = null;
                continue;
            }
            if (had == null || had.Kind != kind || s_itemType[k] != ancilla_type[k])
                (s_items[k], s_itemType[k]) = (had = new Blow(kind, Game.Link), ancilla_type[k]);
            if ((kind & kSpells) != 0 || AncillaTable.At(k) is not { } a)
                continue;
            int reach = a.Id == AncillaId.BigBombExplosion ? 48 : 24;
            var area = kind == BlowKind.Bomb ? new Box(a.X - reach, a.Y - reach, reach * 2, reach * 2)
                : kind is BlowKind.Powder or BlowKind.Lamp ? new Box(a.X, a.Y, 16, 16) : a.HitBox;
            Now_(had, area, a.Floor);
        }
    }

    // A pot, a bush, a rock in the air.
    private static void Thrown()
    {
        for (int k = 0; k < ActorTable.SlotCount; k++)
        {
            bool flies = sprite_type[k] == 0xec && sprite_state[k] != 0 && sprite_state[k] != 10 && ((sprite_x_vel[k] | sprite_y_vel[k]) != 0) && ActorTable.At(k) != null;
            if (!flies)
            {
                s_thrown.Remove(k);
                continue;
            }
            if (!s_thrown.TryGetValue(k, out var blow))
                s_thrown[k] = blow = new Blow(BlowKind.Thrown, Game.Link);
            var s = ActorTable.At(k);
            Now_(blow, s.HitBox, s.Floor);
        }
    }

    /// <summary>Link's shovel turned the earth over there.</summary>
    public static void Dug(int x, int y) => Tell(new object(), BlowKind.Shovel, new Box(x - 8, y - 8, 16, 16), link_is_on_lower_level, Game.Link);

    // Each tile and each sprite once a blow.
    private static void Strikes(Blow blow)
    {
        var struck = EventHub.Instance.World.Struck;
        foreach (var s in Game.Actors.OfType<Sprite>().Where(s => s.IsAlive && s.Floor == blow.Floor && s != blow.By).ToArray())
            if (blow.Touches(PerkRunner.BodyOf(s)) && blow.Met.Add(1L << 40 | (long)s.Slot))
                struck.Raise(new StruckArgs(blow, s.X, s.Y, null, s));
        var a = blow.Area;
        for (int y = Math.Max(0, a.Y) & ~15; y < a.Bottom; y += 16)
            for (int x = Math.Max(0, a.X) & ~15; x < a.Right; x += 16)
                if (blow.Touches(new Box(x, y, 16, 16)) && blow.Met.Add(2L << 40 | (long)x << 16 | (long)(y & 0xffff)))
                    struck.Raise(new StruckArgs(blow, x, y, TileRegistry.Instance.BehaviorAt(x + 8, y + 8, blow.Floor)));
    }

    // ---- the blocks and the steps

    /// <summary>The place of a block of the room now (world pixels).</summary>
    internal static (int X, int Y) PlaceOf(int k)
    {
        if (ObjectSlots.State(k) is 2 or 3)   // (it slides: where the game draws it)
            for (int n = 0; n < 2; n++)
                if (Get_index_of_changable_dungeon_objs(n) == k + 1)
                    return (Get_pushedblocks_x_lo(n) | Get_pushedblocks_x_hi(n) << 8, Get_pushedblocks_y_lo(n) | Get_pushedblocks_y_hi(n) << 8);
        int at = Get_dung_object_tilemap_pos(k);
        return ((at & 0x7e) << 2 | dung_loade_bgoffs_h_copy & 0xfe00, (at & 0x1f80) >> 4 | dung_loade_bgoffs_v_copy & 0xfe00);
    }

    /// <summary>The blocks of the room that rest somewhere now.</summary>
    public static IEnumerable<(int X, int Y, int Floor)> Resting()
    {
        if (player_is_indoors == 0)
            yield break;
        int n = Math.Min(dung_index_of_torches_start >> 1, ObjectSlots.Max);
        for (int k = 0; k < n; k++)
            if (ObjectSlots.State(k) is 0 or 4 or 5 or 0xffff && !IsInHole(k))   // (a pot has another state)
            {
                var (x, y) = PlaceOf(k);
                yield return (x, y, Get_dung_object_tilemap_pos(k) >> 13 & 1);
            }
    }

    internal static bool IsInHole(int k) => Get_dung_bg2_attr_table((Get_dung_object_tilemap_pos(k) & 0x3fff) >> 1) == 0x20;

    private static void Blocks()
    {
        if (player_is_indoors == 0)
            return;
        var hub = EventHub.Instance.World;
        int n = Math.Min(dung_index_of_torches_start >> 1, ObjectSlots.Max);
        for (int k = 0; k < n; k++)
        {
            int state = ObjectSlots.State(k);
            bool slides = state is 1 or 2 or 3;
            if (slides && !s_sliding.ContainsKey(k))
            {
                var (x, y) = PlaceOf(k);
                // (the game has moved its place already once it slides: where it stood is the other way)
                if (s_seen.TryGetValue(k, out var stood))
                    (x, y) = stood;
                else if (state != 1)
                    (x, y) = push_block_direction switch { 0 => (x, y + 16), 2 => (x, y - 16), 4 => (x + 16, y), _ => (x - 16, y) };
                s_sliding[k] = (x, y);
                hub.BlockPushed.Raise(new BlockArgs(x, y, x, y, false, RoomThings.BlockAt(k)));
            }
            else if (!slides && s_sliding.Remove(k, out var from))
            {
                var (x, y) = PlaceOf(k);
                TileRegistry.Instance.BlockLeft(from.X, from.Y);
                hub.BlockRested.Raise(new BlockArgs(x, y, from.X, from.Y, IsInHole(k), RoomThings.BlockAt(k)));
            }
            if (!slides && RoomThings.IsBlock(k))
                s_seen[k] = PlaceOf(k);
        }
    }

    private static void Steps()
    {
        var (fx, fy) = Feet;
        var now = (X: fx & ~15, Y: fy & ~15);
        if (s_step is { } was && was != now)
            EventHub.Instance.World.Stepped.Raise(new SteppedArgs(now.X, now.Y, was.X, was.Y));
        s_step = now;
    }
}
