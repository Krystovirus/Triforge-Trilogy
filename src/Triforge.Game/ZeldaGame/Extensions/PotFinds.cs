using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// What comes out of a room's pot in place of what the game hides there (<see cref="IItemRules.PotGives"/>): nothing, another
/// of the game's secrets, any sprite, or a find, a thing to pick up that the layers above give. A find is the green rupee's
/// sprite, which never goes away; the pot it comes from is kept in its slot, so a saved state keeps it.
/// </summary>
public static class PotFinds
{
    /// <summary>A find, for <see cref="IItemRules.PotGives"/>; under it, a secret of the game's (0: nothing).</summary>
    public const int Find = 0x200;
    /// <summary>Any sprite, added to its type, for <see cref="IItemRules.PotGives"/>.</summary>
    public const int OfSprite = 0x100;

    private const byte Carrier = 0xd9, Mark = 0xa7;
    private const byte SecretFind = 0x7e, SecretSprite = 0x7d;

    // (between the pot taken off the floor and what comes out of it, the same frame)
    private static ushort s_at;
    private static byte s_sprite;

    /// <summary>The pot at this place of the room (as the game stores it) is opened: what is asked comes out. False: the game's own does.</summary>
    internal static bool Reveal(ushort at)
    {
        int gives = GameHost.Items.PotGives(dungeon_room_index, at);
        if (gives < 0)
            return false;
        (s_at, s_sprite) = (at, (byte)gives);
        g_ram[0xB9C] = gives == Find ? SecretFind : gives >= OfSprite ? SecretSprite : (byte)(gives <= 22 ? gives : 0);
        return true;
    }

    /// <summary>What was asked comes out of the pot <paramref name="k"/>. False: it is a secret of the game's.</summary>
    internal static bool Spawn(int k, int secret)
    {
        if (secret is not (SecretFind or SecretSprite))
            return false;
        bool find = secret == SecretFind;
        int j = Sprite.Sprite_SpawnDynamically(k, find ? Carrier : s_sprite, out Sprite.SpriteSpawnInfo info);
        if (j < 0)
            return true;
        sprite_ai_state[j] = 0;
        sprite_ignore_projectile[j] = 1;
        sprite_z_vel[j] = 16;
        Sprite.Sprite_SetX(j, (ushort)(info.r0_x + 4));
        Sprite.Sprite_SetY(j, info.r2_y);
        sprite_z[j] = info.r4_z;
        sprite_graphics[j] = 0;
        sprite_delay_aux4[j] = 32;
        sprite_delay_aux2[j] = 48;
        sprite_stunned[j] = (byte)(find ? 0 : 255);
        if (find)
            (sprite_subtype2[j], sprite_C[j], sprite_A[j]) = (Mark, (byte)s_at, (byte)(s_at >> 8));
        return true;
    }

    /// <summary>The place (as the game stores it) of the pot this sprite is the find of, -1: it is none.</summary>
    public static int At(int k) => k >= 0 && sprite_type[k] == Carrier && sprite_subtype2[k] == Mark ? sprite_C[k] | sprite_A[k] << 8 : -1;
}
