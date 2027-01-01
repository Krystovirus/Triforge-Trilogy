using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: a bush, a rock, a sign, a pot taken off the ground by a mod, anywhere on the area or in the room, by the game's own code for
/// Link's hands (Game.World.Lift): the ground under it, what was hidden there, and the thing itself, a sprite that stays in the air
/// until it is thrown.
/// </summary>
public static class Lifting
{
    private const byte kThrownItem = 0xec;
    // (sprite_ai_state, which the game's own thrown things leave at 0: in the saved states and the replays as all of theirs)
    private const byte kHeld = 0x4d;

    /// <summary>The sprite is such a thing, in the air until it is thrown.</summary>
    public static bool IsHeld(int k) => sprite_type[k] == kThrownItem && sprite_state[k] == 9 && sprite_ai_state[k] == kHeld && !ExtSpriteSlots.IsMods(k);

    /// <summary>What can be lifted there: a <see cref="Breakables"/> kind, 6 a big rock, 7 a sign; 0: nothing.</summary>
    public static int At(int x, int y, int level)
    {
        int kind = Breakables.At(x, y, level);
        if (kind != 0)
            return kind == Breakables.Grass ? 0 : kind;
        return GroundTools.BigThingAt(x, y) == 2 && !OwBigArea.BufExt ? 6 : GroundTools.Map16(x, y) == 0x101 ? 7 : 0;
    }

    /// <summary>The thing there is lifted: its sprite, -1 when there is none, or no room for it now.</summary>
    public static int Lift(int x, int y, int level, out int kind)
    {
        kind = At(x, y, level);
        if (kind == 0 || !GroundTools.IsReady || !HasPlace())
            return -1;
        int lifted = -1;
        bool loose = LooseThings.Here != null && LooseThings.Here.Covers(x, y, level);
        // (the event tells where Link stands, and a room's things are looked for in the part he is in)
        var (lx, ly) = player_is_indoors != 0 ? (link_x_coord, link_y_coord) : ((ushort)(x - 8), (ushort)(y - 12));
        GroundTools.With(0, 0, level, lx, ly, () =>
        {
            var pt = new Point16U { x = (ushort)x, y = (ushort)y };
            int tile = loose ? LooseThings.Here.Lift(x, y, level, ref pt)
                : player_is_indoors != 0 ? Dungeon.LiftPot(x, y, ref pt) : FromTheArea(x, y, ref pt);
            int what = tile <= 0 ? -1 : Util.FindInByteArray(Player.kLink_Lift_tab, (byte)tile, 9);
            if (what < 0)
                return;
            var (held, other) = (flag_is_sprite_to_pick_up, byte_7E0FB2);
            sound_effect_1 = (byte)(Misc.Link_CalculateSfxPan() | 29);
            lifted = Sprite.Sprite_SpawnThrowableTerrain_silently((byte)what, pt.x, pt.y);
            (flag_is_sprite_to_pick_up, byte_7E0FB2) = (held, other);
        });
        if (lifted >= 0)
            Hold(lifted);
        return lifted;
    }

    private static int FromTheArea(int x, int y, ref Point16U pt)
    {
        ushort a = (ushort)GroundTools.Map16(x, y), pos = GroundTools.AreaPlace(x, y);
        LooseThings.Here?.GameLifted(x, y, 0);
        (pt.x, pt.y) = ((ushort)(x & ~15), (ushort)(y & ~15));
        if (GroundTools.BigThingAt(x, y) == 2)
        {
            int part = a switch { 0x36d => 0, 0x36e => 1, 0x374 => 2, 0x375 => 3, _ => a - 0x23b };
            int rock = Overworld.SmashRockPile_fromLift(a, pos, (ushort)part, pt);
            (pt.x, pt.y) = ((ushort)(pt.x - (part & 1) * 16), (ushort)(pt.y - (part >> 1) * 16));
            return rock;
        }
        bool far = OwBigArea.FarBegin(x >> 3, y, pos, 1, 1);
        int tile = Overworld.Overworld_LiftingSmallObj(a, pos, (ushort)(a switch { 0x36 => 0xdc7, 0x72a => 0xdc8, 0x101 => 0xdc6, _ => 0xdca }), pt);
        if (far)
            OwBigArea.FarEnd();
        return tile;
    }

    // one for it, one for what was under it
    private static bool HasPlace()
    {
        int free = 0;
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] == 0)
                free++;
        return free >= 2;
    }

    private static void Hold(int k)
    {
        sprite_state[k] = 9;
        sprite_ai_state[k] = kHeld;
        (sprite_x_vel[k], sprite_y_vel[k], sprite_z_vel[k]) = (0, 0, 0);
        sprite_delay_main[k] = sprite_delay_aux4[k] = 0;
    }

    /// <summary>It flies off with these speeds (1/16 pixel a frame), falls, and breaks where it lands or on whom it hits.</summary>
    public static bool Throw(int k, int dx, int dy, int dz)
    {
        if (!IsHeld(k))
            return false;
        sprite_ai_state[k] = 0;
        (sprite_x_vel[k], sprite_y_vel[k], sprite_z_vel[k]) = ((byte)dx, (byte)dy, (byte)dz);
        sprite_delay_aux4[k] = 0;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x13);
        return true;
    }

    /// <summary>Link has it over his head, as if he had lifted it. False: his hands are not free.</summary>
    public static bool ToLink(int k)
    {
        if (!IsHeld(k) || submodule_index != 0 || link_state_bits != 0 || link_picking_throw_state != 0 || link_is_running != 0 || link_is_bunny_mirror != 0
            || link_player_handler_state != 0 || (flag_is_sprite_to_pick_up | flag_is_ancilla_to_pick_up) != 0 || link_is_in_deep_water != 0)
            return false;
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)
            if (sprite_state[j] == 10)
                return false;
        Player.Link_ResetSwordAndItemUsage();
        sprite_state[k] = 10;
        sprite_ai_state[k] = 0;
        sprite_unk3[k] = 3;
        sprite_floor[k] = link_is_on_lower_level;
        flag_is_sprite_to_pick_up = byte_7E0FB2 = (byte)(k + 1);
        bitfield_for_a_button = button_mask_b_y = player_handler_timer = 0;
        tile_action_index = 1;   // (what A does from now on: LiftCarryThrow, at the step where the thing is up)
        (some_animation_timer, some_animation_timer_steps) = (5, 3);
        link_state_bits = 0x80;
        link_speed_setting = 12;
        filtered_joypad_L &= 0x7f;
        return true;
    }
}
