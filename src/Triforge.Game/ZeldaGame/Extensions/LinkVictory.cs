using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: Link's victory at a dungeon's end (Misc, Module13_BossVictory_Pendant), its parts one by one for a mod's scene (Cutscene.Victory):
/// wherever he is, in the game's ordinary frames. Nothing here runs unless a mod asks.
/// </summary>
public static class LinkVictory
{
    // What link_force_hold_sword_up holds while a scene has the sword up (any value but 0 does): the scenes' alone to lower.
    private const byte kByScene = 0x4e;

    /// <summary>The game plays its own just now (a boss's prize taken, Agahnim beaten): 0 he fills up, 1 and 2 he turns, 3 the sword is up. -1: it does not.</summary>
    public static int OfTheGame => main_module_index switch
    {
        19 or 22 when submodule_index <= 3 => submodule_index,
        21 when submodule_index >= 9 => submodule_index - 9,
        _ => -1,
    };

    /// <summary>The game's own, its sword up: for one frame more.</summary>
    public static void HoldOn() => subsubmodule_index = 32;

    /// <summary>He stands on his feet with his hands free: he can turn with his sword.</summary>
    public static bool CanTurn =>
        link_player_handler_state == Player.kPlayerState_Ground && link_auxiliary_state == 0 && link_incapacitated_timer == 0 && link_is_running == 0 &&
        (link_state_bits | link_grabbing_wall | link_item_in_hand | link_position_mode | link_picking_throw_state) == 0 &&
        link_pose_for_item == 0 && link_is_transforming == 0 && link_unk_master_sword == 0 && player_near_pit_state == 0 && !CannotTurn;

    /// <summary>A rabbit has no sword, and nobody turns in deep water.</summary>
    public static bool CannotTurn => link_is_bunny_mirror != 0 || link_is_in_deep_water != 0;

    /// <summary>He lets go of what he does: his run, his cape. True: he carries something, that he has to put down.</summary>
    public static bool LetGo()
    {
        Player.Link_CancelDash();
        if (link_cape_mode != 0)
            Player.Link_ForceUnequipCape();
        return (link_state_bits & 0x80) != 0 && link_picking_throw_state == 0;
    }

    /// <summary>What he carried is still in his hands or in the air (a pot, a bush, an enemy).</summary>
    public static bool StillFalls
    {
        get
        {
            for (int k = 0; k < 16; k++)
                if (sprite_state[k] == 10 || sprite_type[k] == 0xEC && sprite_state[k] != 0)
                    return true;
            return false;
        }
    }

    public static void FaceUs()
    {
        link_direction_facing = 2;
        link_direction_last = 2 << 1;
    }

    /// <summary>A frame of their hearts and their magic filling up; true: they are full.</summary>
    public static bool Fill()
    {
        if (Partners.On)
            Partners.AllFull();
        bool magic = Hud.Hud_RefillMagicPower(), hearts = Hud.Hud_RefillHealth();
        return magic && hearts;
    }

    /// <summary>They turn with their swords, all of them who can.</summary>
    public static void Turn()
    {
        FaceUs();
        Player.Link_AnimateVictorySpin();
        Ancilla.Ancilla_TerminateSelectInteractives(0);
        Ancilla.AncillaAdd_VictorySpin();
        if (Partners.On)
            Partners.EachOfTheOthers(() =>
            {
                LetGo();
                if (!CanTurn)
                    return;
                FaceUs();
                Player.Link_AnimateVictorySpin();
            });
    }

    public static bool IsTurning => link_player_handler_state == Player.kPlayerState_SpinAttacking;

    /// <summary>The swords are up; to be said again each frame.</summary>
    public static void Raise()
    {
        s_up = true;
        static void Up() { if (CanTurn) link_force_hold_sword_up = kByScene; }
        Up();
        if (Partners.On)
            Partners.EachOfTheOthers(Up);
    }

    /// <summary>The sword's ring, as it goes up.</summary>
    public static void Ring()
    {
        if (link_sword_type is not 0 and not 0xff)
            sound_effect_1 = 0x2C;
    }

    private static bool s_up;

    /// <summary>The swords a scene raised come down. <paramref name="ofAState"/>: those of a saved state too, made while they were up.</summary>
    public static void Lower(bool ofAState = false)
    {
        if (!s_up && !ofAState)
            return;
        s_up = false;
        static void Down() { if (link_force_hold_sword_up == kByScene) link_force_hold_sword_up = 0; }
        Down();
        if (Partners.On)
            Partners.EachOfTheOthers(Down);
    }
}
