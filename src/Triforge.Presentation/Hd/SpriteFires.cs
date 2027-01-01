using System;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Presentation.Hd;

/// <summary>
/// The game's fires that are sprites: the fire rod's shot, the lamp's flame, the explosions, Bombos, the burning Skull Woods, the enemies'
/// fireballs, fire bars, fire snakes and Ganon's fire bats. The light map finds the flames by their color and leaves the sprites out (a red
/// soldier has it too): these pieces are told to the PPU (Ppu.oamFire), which tells them apart in what the effects read of the picture.
/// </summary>
internal static class SpriteFires
{
    private static readonly byte[] s_owners = new byte[128];

    /// <summary>Before the PPU draws: which pieces of this picture are a fire.</summary>
    public static void Mark(Ppu ppu, bool lights)
    {
        ppu.oamHasFire = false;
        if (!lights || !OamOwners.Track)
            return;
        bool any = false;
        for (int k = 0; k < 16 && !any; k++)
            any = IsFireSprite(k);
        for (int k = 0; k < 10 && !any; k++)
            any = IsFireAncilla(k);
        if (!any)
            return;
        Array.Copy(OamOwners.Of, s_owners, 128);
        OamOverflow.ShownOwners(s_owners);
        for (int e = 0; e < 128; e++)   // (an owner: its object + 1, the sprites from 1, the ancillae from 17)
            ppu.oamFire[e] = s_owners[e] switch
            {
                >= 2 and <= 17 => IsFireSprite(s_owners[e] - 2),
                >= 18 and <= 27 => IsFireAncilla(s_owners[e] - 18),
                _ => false,
            };
        ppu.oamHasFire = true;
    }

    /// <summary>Whether sprite <paramref name="k"/> gives light, off the ground: a fire, an antifairy, a spark along the walls. No soft shadow under it.</summary>
    public static bool IsGlowing(int k) => IsFireSprite(k) || sprite_type[k] is 0x15 or 0x5B or 0x5C;

    private static bool IsFireSprite(int k) => sprite_state[k] == 9 && !ExtSpriteSlots.IsMods(k) && sprite_type[k] switch
    {
        0x55 => (sprite_flags3[k] & 0x40) != 0,   // what a zora spits (Sprite_SpawnFireball), not the zora
        0x70 or 0x7E or 0x7F or 0x80 or 0x87 => true,   // Helmasaur King's, the fire bars, the fire snake, Kodongo's
        0xC9 => sprite_anim_clock[k] is 3 or 4 or 5,   // Ganon's fire bats (the tektite's number)
        _ => false,
    };

    private static bool IsFireAncilla(int k) => ancilla_type[k] switch
    {
        0x07 => ancilla_item_to_link[k] != 0,   // a bomb, once it explodes
        0x02 or 0x19 or 0x2F or 0x32 or 0x33 or 0x34 or 0x37 or 0x3A => true,
        _ => false,
    };
}
