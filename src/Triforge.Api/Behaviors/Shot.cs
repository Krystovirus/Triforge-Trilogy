using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// What a creature shoots (<see cref="Fighter.Shoot(Shot, int, double, Action{Sprite})"/>, <see cref="Behaviors.ShootAhead"/>): any type as it is
/// (<c>Game.Projectiles[ProjectileId.Arrow]</c> goes where a Shot is asked), a ready one, or one with a set-up of the mod's own.
/// The game's own fireball and bone are not types by themselves (a Zora and a Stalfos in another state), so they are here:
/// <code>
/// Game.Enemies[EnemyId.Ropa].Behavior = new Squad(Tactics.KeepBack(88, 120, 18, Behaviors.ShootAhead(Shot.Fireball, 80, 32)));
/// </code>
/// </summary>
public sealed class Shot
{
    private readonly Func<CreatureType> _type;
    private readonly Action<Sprite> _ready;

    /// <summary>A type, and what is set on each one shot as it is made (null: nothing).</summary>
    public Shot(CreatureType type, Action<Sprite> ready = null)
    {
        ArgumentNullException.ThrowIfNull(type);
        (_type, _ready) = (() => type, ready);
    }

    private Shot(EnemyId type, Action<Sprite> ready) => (_type, _ready) = (() => Game.Enemies[type], ready);

    /// <summary>Its type.</summary>
    public CreatureType Type => _type();

    /// <summary>The game's fireball, as a Zora's: the Mirror Shield, and the Fire Shield, stop it.</summary>
    public static Shot Fireball { get; } = new(EnemyId.FireballZora, s =>
    {
        // (as Sprite_SpawnFireball makes it)
        int k = s.Slot;
        (s.X, s.Y) = (s.X + 4, s.Y + 4);
        sprite_flags3[k] = (byte)(sprite_flags3[k] & 0xfe | 0x40);
        (sprite_oam_flags[k], sprite_flags4[k], sprite_E[k], sprite_flags2[k], sprite_flags5[k], sprite_defl_bits[k]) = (6, 0x54, 0x54, 0x20, 0, 0x48);
        (sprite_delay_main[k], sprite_delay_aux1[k]) = (20, 16);
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x19);
    });

    /// <summary>The bone a Stalfos throws.</summary>
    public static Shot Bone { get; } = new(EnemyId.Stalfos, s =>
    {
        // (as Stalfos_ThrowBone makes it)
        int k = s.Slot;
        sprite_flags3[k] |= 0x40;
        (sprite_A[k], sprite_flags2[k], sprite_ignore_projectile[k], sprite_defl_bits[k], sprite_flags4[k], sprite_oam_flags[k], sprite_bump_damage[k]) =
            (1, 0x21, 33, 0x48, 0x14, 7, 32);
        sprite_delay_main[k] = 16;
        Misc.SpriteSfx_QueueSfx2WithPan(k, 2);
    });

    /// <summary>A type as it is.</summary>
    public static implicit operator Shot(CreatureType type) => type == null ? null : new Shot(type);

    internal void MakeReady(Sprite shot)
    {
        _ready?.Invoke(shot);
        Triforge.Modding.OwnGraphics.GiveShot(shot);
        // Authored arrows may fly between the native four directions, even in games with no custom looks.
        if (shot.GameType == SpriteId.Arrow) LookRunner.Install();
    }
}
