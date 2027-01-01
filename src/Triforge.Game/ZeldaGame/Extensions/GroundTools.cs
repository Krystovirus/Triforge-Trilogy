using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: what the game's tools do to the ground, done at any place by a mod (Game.Tools): pegs driven in, torches lit and put
/// out, earth dug, cracked walls and floors blown open, piles of rocks burst, trees shaken; and the hammer's blow to an enemy.
/// All of it by the game's own code. The plants, pots and small rocks are <see cref="Breakables"/>'.
/// </summary>
public static class GroundTools
{
    // (as Breakables: past this no more is redrawn in one frame)
    private const int kBegunBefore = 0xa0;

    /// <summary>The game can change the ground now: the rest waits for a next frame.</summary>
    public static bool IsReady => submodule_index == 0 && vram_upload_offset < kBegunBefore && !OwBigArea.FarOpen &&
        (player_is_indoors != 0 ? main_module_index == 7 : OwExtTilemap.IsOverworld(main_module_index));

    /// <summary>A place on the map of the area, or in the part of the room that is loaded.</summary>
    private static bool IsHere(int x, int y) => x >= 0 && y >= 0 &&
        (player_is_indoors == 0 || (x ^ link_x_coord) >> 9 == 0 && (y ^ link_y_coord) >> 9 == 0);

    /// <summary>The 16 x 16 tile's number outdoors; -1: none there.</summary>
    internal static int Map16(int x, int y) => player_is_indoors != 0 || !IsHere(x, y) || !OwExtTilemap.IsOverworld(main_module_index) ? -1
        : !OwBigArea.BufExt ? OwExtTilemap.Map16At(x, y) : OwBigArea.TryReadWorld(x, y, out ushort big) ? big : -1;

    private static int RoomPlace(int x, int y, int level) => (y & 0x1f8) * 8 + (x >> 3 & 0x3f) + (level != 0 ? 0x1000 : 0);

    internal static ushort AreaPlace(int x, int y) =>
        (ushort)(((y - overworld_offset_base_y) & overworld_offset_mask_y) * 8 + (((x >> 3) - overworld_offset_base_x) & overworld_offset_mask_x));

    // The game's code run with a tool in Link's hand and him elsewhere; what it reads and writes of him is put back.
    internal static void With(byte hand, byte stance, int level, int lx, int ly, System.Action run)
    {
        var (h, s, l, x, y) = (link_item_in_hand, link_position_mode, link_is_on_lower_level, link_x_coord, link_y_coord);
        var (tile, dug, s0, s1) = (index_of_interacting_tile, word_7E04B2, scratch_0, scratch_1);
        (link_item_in_hand, link_position_mode, link_is_on_lower_level) = (hand, stance, (byte)(level != 0 ? 1 : 0));
        (link_x_coord, link_y_coord) = ((ushort)lx, (ushort)ly);
        try { run(); }
        finally
        {
            (link_item_in_hand, link_position_mode, link_is_on_lower_level, link_x_coord, link_y_coord) = (h, s, l, x, y);
            (index_of_interacting_tile, word_7E04B2, scratch_0, scratch_1) = (tile, dug, s0, s1);
        }
    }

    // ---- the hammer

    /// <summary>A peg stands there, not yet driven in.</summary>
    public static bool PegAt(int x, int y, int level)
    {
        if (player_is_indoors == 0)
            return Map16(x, y) == 0x21b;
        if (main_module_index != 7 || !IsHere(x, y))
            return false;
        int at = RoomPlace(x, y, level);
        byte tile = Get_dung_bg2_attr_table(at);
        return (tile & 0xf0) == 0x70 && (ObjectSlots.State(ObjectSlots.At(at, tile)) & 0xf0f0) == 0x4040;
    }

    /// <summary>A peg driven in already is there.</summary>
    public static bool PegDownAt(int x, int y, int level)
    {
        if (player_is_indoors == 0)
            return Map16(x, y) == 0xdcb;
        if (main_module_index != 7 || !IsHere(x, y))
            return false;
        for (int k = 0; k < ObjectSlots.End; k++)
        {
            ushort pos = Get_dung_object_tilemap_pos(k);
            int at = (pos & 0x1fff) >> 1, px = (pos & 0x7e) << 2, py = (pos & 0x1f80) >> 4;
            if (ObjectSlots.State(k) == 0x4040 && pos != 0 && (pos >> 13 & 1) == (level != 0 ? 1 : 0) && (x & 0x1f8) - px is 0 or 8 && (y & 0x1f8) - py is 0 or 8
                && (Get_dung_bg2_attr_table(at + (level != 0 ? 0x1000 : 0)) & 0xf0) != 0x70)
                return true;
        }
        return false;
    }

    /// <summary>The peg there is driven in, as with the hammer.</summary>
    public static bool Pound(int x, int y, int level)
    {
        if (!IsReady || !PegAt(x, y, level))
            return false;
        With(2, 0, level, link_x_coord, link_y_coord, () =>
        {
            if (player_is_indoors != 0)
            {
                Dungeon.HandleItemTileAction_Dungeon((ushort)(x >> 3 & 0x3f), (ushort)y);
                return;
            }
            bool far = OwBigArea.FarBegin(x >> 3, y, AreaPlace(x, y), 1, 1);
            Overworld.Overworld_ToolAndTileInteraction((ushort)(x >> 3), (ushort)y);
            if (far)
                OwBigArea.FarEnd();
        });
        return true;
    }

    /// <summary>
    /// The hammer's blow to sprite k from (x, y): a frozen one breaks, a Terrorpin turns over, Helmasaur King's mask cracks;
    /// the others are hurt as by the hammer in Link's hand. False: it did nothing to it.
    /// </summary>
    public static bool Hammer(int k, int x, int y)
    {
        if (sprite_state[k] < 9 || sprite_state[k] == 10 || sprite_hit_timer[k] != 0 || GameHost.Enemies.IsUntouchable(k))
            return false;
        byte type = sprite_type[k];
        if (type >= 0xd6 && !(GameHost.Items.HammerHurtsGanon && type == 0xd6))
            return false;
        bool own = ExtSpriteSlots.IsMods(k);
        if (sprite_state[k] == 11 && sprite_unk5[k] != 0)
        {
            sprite_state[k] = 2;
            sprite_delay_main[k] = 32;
            sprite_flags2[k] = (byte)((sprite_flags2[k] & 0xe0) | 3);
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
            return true;
        }
        if (!own && type == 0x8e && (sprite_z[k] | sprite_delay_aux2[k]) == 0)
        {
            SpriteMain.Terrorpin_TurnOver(k);
            return true;
        }
        if (!own && type == 0x92 && sprite_C[k] < 3)
        {
            sprite_health[k]--;
            sprite_hit_timer[k] = 0x20;
            sound_effect_2 = 0x21;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 5);
            return true;
        }
        if ((sprite_defl_bits[k] & 4) != 0 || (sprite_flags3[k] & 0x40) != 0)
        {
            Misc.SpriteSfx_QueueSfx2WithPan(k, 5);
            return false;
        }
        byte hand = link_item_in_hand;
        link_item_in_hand = 2;
        damage_type_determiner = 3;
        Sprite.Sprite_ApplyCalculatedDamage(k, 0x20);
        link_item_in_hand = hand;
        return sprite_give_damage[k] != 0;
    }

    // ---- the shovel

    /// <summary>The ground there can be dug.</summary>
    public static bool CanDig(int x, int y) => Map16(x, y) is 0x34 or 0x71 or 0x35 or 0x10d or 0x10f or 0xe1 or 0xe2 or 0xda or 0xf8 or 0x10e;

    /// <summary>The ground there was dug before.</summary>
    public static bool IsDug(int x, int y) => Map16(x, y) == 0xdc9;

    /// <summary>The ground there is dug, as with the shovel: what is buried there comes out.</summary>
    public static bool Dig(int x, int y)
    {
        if (!IsReady || !CanDig(x, y))
            return false;
        (x, y) = (x & ~15 | 8, y & ~15 | 8);
        With(0, 1, 0, x - 8, y - 20, () =>
        {
            bool far = OwBigArea.FarBegin(x >> 3, y, AreaPlace(x, y), 1, 1);
            Overworld.Overworld_ToolAndTileInteraction((ushort)(x >> 3), (ushort)y);
            if (far)
                OwBigArea.FarEnd();
            if ((byte)word_7E04B2 != 0)
            {
                Misc.Ancilla_Sfx3_Near(27);
                Player.AncillaAdd_DugUpFlute(54, 0);
            }
            Player.AncillaAdd_ShovelDirt(23, 0);
            if (is_archer_or_shovel_game != 0 || ParallelWorlds.Of123)   // (as Link's own shovel: the digging game's prizes)
                Player.DiggingGameGuy_AttemptPrizeSpawn();
            Misc.Ancilla_Sfx2_Near(18);
        });
        GameHost.Events.OnGroundDug(x, y);
        return true;
    }

    // ---- fire and ice

    /// <summary>How many torches the room has (the part of it that is loaded).</summary>
    public static int Torches => player_is_indoors != 0 && main_module_index == 7 ? System.Math.Max(0, ObjectSlots.End - (dung_index_of_torches_start >> 1)) : 0;

    /// <summary>Where torch <paramref name="torch"/> stands (world pixels, its top left) and whether it burns. False: there is none.</summary>
    public static bool TorchAt(int torch, out int x, out int y, out bool burns)
    {
        ushort at = Get_dung_object_tilemap_pos(torch + (dung_index_of_torches_start >> 1));
        x = (link_x_coord & 0xfe00) + ((at & 0x7e) << 2);
        y = (link_y_coord & 0xfe00) + ((at & 0x1f80) >> 4);
        burns = (at & 0x8000) != 0;
        return (at & 0x3fff) != 0;
    }

    /// <summary>The level a torch is on, in a room with two: 0 the upper one, 1 the lower one.</summary>
    public static int TorchFloor(int torch) => Get_dung_object_tilemap_pos(torch + (dung_index_of_torches_start >> 1)) >> 13 & 1;

    // (a torch's picture takes the start of the frame's list: one a frame, and with nothing else)
    private static bool CanTurnTorch => IsReady && vram_upload_offset == 0 && nmi_copy_packets_flag == 0 && byte_7E0333 == 0;

    /// <summary>The torch burns, as from the lamp: for a while, or for good where the room has it so.</summary>
    public static bool LightTorch(int torch)
    {
        if (!CanTurnTorch || !TorchAt(torch, out _, out _, out bool burns) || burns)
            return false;
        byte_7E0333 = (byte)(0xc0 | torch & 15);
        ObjectSlots.AimAtTorch(torch);
        Misc.Dungeon_LightTorch();
        return true;
    }

    /// <summary>The torch goes out.</summary>
    public static bool PutOutTorch(int torch)
    {
        if (!CanTurnTorch || !TorchAt(torch, out _, out _, out bool burns) || !burns)
            return false;
        Dungeon.PutOutTorch(torch);
        return true;
    }

    // ---- the bomb

    /// <summary>The crack of this area opens only to a Super Bomb (the Pyramid's).</summary>
    public static bool NeedsSuperBomb => player_is_indoors == 0 && overworld_screen_index == (ParallelWorlds.On ? 0x61 : 0x5b) && GameHost.InModWorld == null;

    /// <summary>The cracked wall whose top left is there (SecretRegistry.BombableWalls) is open, as after a bomb.</summary>
    /// <param name="super">With the Super Bomb's strength: the Pyramid's crack too.</param>
    public static bool OpenWall(int x, int y, bool super = false)
    {
        if (!IsReady)
            return false;
        if (player_is_indoors == 0)
        {
            int before = Map16(x, y);
            byte follower = follower_indicator;
            if (super)
                follower_indicator = 13;   // (what the game asks for: the Super Bomb with Link)
            Overworld.Overworld_BombTile(x, y);
            follower_indicator = follower;
            return Map16(x, y) != before;
        }
        int cell = RoomPlace(x, y, 0);
        foreach (int level in stackalloc[] { 0, 0x1000 })
            foreach (int d in stackalloc[] { 0, 1, 64, 65 })
            {
                int at = (cell + d & 0xfff) + level;
                byte attr = Get_dung_bg2_attr_table(at);
                if ((attr & 0xf0) != 0xf0)
                    continue;
                int door = DoorSlots.SlotAt(at, attr);
                if ((Get_door_type_and_slot(door) & 0xfe) is not (Dungeon.kDoorType_BreakableWall or 0x2a or 0x2e))
                    continue;
                int k = Ancilla.AncillaAdd_DoorDebris();
                if (k < 0)
                    return false;
                Set_door_debris_direction(k, (byte)(Get_dung_door_direction(door) & 3));
                Set_door_debris_x(k, (ushort)(dung_loade_bgoffs_h_copy + (Get_dung_door_tilemap_address(door) & 0x7e) * 4));
                Set_door_debris_y(k, (ushort)(dung_loade_bgoffs_v_copy + ((Get_dung_door_tilemap_address(door) & 0x1f80) >> 4)));
                dung_cur_door_pos = (ushort)at;
                sound_effect_2 = 27;
                submodule_index = 9;
                return true;
            }
        return false;
    }

    /// <summary>A cracked floor is there (the Thieves' Town attic's, or a mod's).</summary>
    public static bool CrackedFloorAt(int x, int y) =>
        player_is_indoors != 0 && main_module_index == 7 && IsHere(x, y) && Get_dung_bg2_attr_table(RoomPlace(x, y, 0)) == 0x62;

    /// <summary>The cracked floor there falls in, as after a bomb.</summary>
    public static bool OpenFloor(int x, int y) => IsReady && CrackedFloorAt(x, y) && Dungeon.Bomb_OpensTile(RoomPlace(x, y, 0), 0);

    // ---- running into things, and the gloves

    /// <summary>1: a pile of rocks is there, which a dash bursts; 2: a big rock, which the gloves lift; 0: neither.</summary>
    public static int BigThingAt(int x, int y) => Map16(x, y) switch
    {
        >= 0x226 and <= 0x229 => 1,
        0x36d or 0x36e or 0x374 or 0x375 or >= 0x23b and <= 0x23e => 2,
        _ => 0,
    };

    /// <summary>The pile of rocks or the big rock there bursts: its pieces, and what is under it.</summary>
    public static bool Burst(int x, int y)
    {
        // (it is looked for by its place in the loaded window: not past it, in a mod's area of any size)
        if (!IsReady || OwBigArea.BufExt || BigThingAt(x, y) == 0)
            return false;
        (x, y) = (x & ~15, y & ~15);
        ushort a = (ushort)Map16(x, y), part = a switch { 0x36d => 0, 0x36e => 1, 0x374 => 2, 0x375 => 3, >= 0x23b => (ushort)(a - 0x23b), _ => (ushort)(a - 0x226) };
        With(0, 0, 0, x, y, () =>
        {
            byte tile = Overworld.SmashRockPile_fromLift(a, AreaPlace(x, y), part, new Point16U { x = (ushort)x, y = (ushort)y });
            int pieces = Util.FindInByteArray(Player.kLink_Lift_tab, tile, 9);
            if (pieces < 0)
                return;
            if (pieces is 2 or 4)
                Misc.Ancilla_Sfx3_Near(0x32);
            Sprite.Sprite_SpawnImmediatelySmashedTerrain((byte)pieces, (ushort)(x - (part & 1) * 16), (ushort)(y - (part >> 1) * 16));
        });
        return true;
    }

    /// <summary>What hangs or hides in a box (a tree's apples, a key on a shelf...) falls, as when Link runs into it. How many did.</summary>
    public static int Shake(int x, int y, int width, int height)
    {
        int before = Waiting();
        if (before == 0)
            return 0;
        Sprite.SpriteHitBox hb = default;
        (hb.r0_xlo, hb.r8_xhi) = ((byte)x, (byte)(x >> 8));
        (hb.r1_ylo, hb.r9_yhi) = ((byte)y, (byte)(y >> 8));
        (hb.r2, hb.r3) = ((byte)System.Math.Clamp(width, 1, 255), (byte)System.Math.Clamp(height, 1, 255));
        Sprite.Entity_ApplyRumbleToSprites(ref hb);
        return before - Waiting();
    }

    private static int Waiting()
    {
        int n = 0;
        for (int k = 0; k <= ExtSpriteSlots.Last; k++)
            if (sprite_state[k] != 0 && (sprite_defl_bits[k] & 2) != 0 && sprite_E[k] != 0 && !ExtSpriteSlots.IsMods(k))
                n++;
        return n;
    }
}
