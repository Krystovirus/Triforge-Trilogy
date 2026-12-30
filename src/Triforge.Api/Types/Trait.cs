using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>The sides of a creature, as it faces (<see cref="Trait.Shield"/>).</summary>
[Flags]
public enum ShieldSides
{
    /// <summary>None.</summary>
    None = 0,
    /// <summary>Before it.</summary>
    Front = 1,
    /// <summary>Behind it.</summary>
    Back = 2,
    /// <summary>At its left hand.</summary>
    Left = 4,
    /// <summary>At its right hand.</summary>
    Right = 8,
    /// <summary>All round it.</summary>
    All = 15,
}

/// <summary>
/// Something added to a creature that changes what it is: flying, made of fire, huge, the elite of its kind. Traits go on any sprite
/// (<see cref="Sprite.Traits"/>), on every one of a type (<see cref="CreatureType.Traits"/>) or into a <see cref="Breed"/>, as many at once as one
/// likes: their numbers multiply, their abilities and colors add up, and each does what it does. The ready ones are in <c>Game.Traits</c>;
/// a mod makes its own (<see cref="ModContext.AddTrait"/>), or writes them in its data file.
/// <code>
/// var ghostly = ctx.AddTrait("ghostly");
/// ghostly.Name = "Ghostly";
/// (ghostly.Health, ghostly.Speed, ghostly.Hover) = (0.5, 1.3, 6);
/// ghostly.Color = Trait.Tint(0xffffc8a0, 0.6);              // 0xAABBGGRR
/// ghostly.Against(Weapon.SilverArrow, 4).AgainstSword(0.5);
/// ghostly.Damaged = (me, amount) =&gt; me.PlaySound(SoundEffect.HeavyPush);
///
/// Game.Enemies[EnemyId.Octorok].Spawn(Game.Link.X, Game.Link.Y - 64)?.Traits.Add(ghostly, Game.Traits.Huge);
/// </code>
/// What is changed on a trait holds at once for the sprites that have it, but for their health, which is given once.
/// </summary>
public sealed class Trait
{
    private double _health = 1, _speed = 1, _damage = 1, _scale = 1;
    private int _hover, _shootEvery = 120;
    private readonly List<Trait> _includes = new();

    internal Trait(Mod mod, string id) => (Mod, Id, Name) = (mod, id, id);

    /// <summary>The mod that added it; null for a ready one.</summary>
    public Mod Mod { get; }
    /// <summary>Its name among the mod's traits.</summary>
    public string Id { get; }
    /// <summary>Its name among all: "MyMod.ghostly"; a ready one's is its <see cref="Id"/>.</summary>
    public string FullId => Mod == null ? Id : $"{Mod.Id}.{Id}";
    /// <summary>A word to show before its creature's name (<see cref="Sprite.Title"/>): "Huge". Its id until one is given; empty: none.</summary>
    public string Name { get; set; }

    // ---- its numbers: how many times the creature's own, those of all its traits multiplied

    /// <summary>Hit points: 2 for twice as many. A creature holds 255 at the most.</summary>
    public double Health { get => _health; set => _health = Factor(value); }
    /// <summary>How fast it goes: 1.5 for half as fast again. All together, 2.55 at the most.</summary>
    public double Speed { get => _speed; set => _speed = Factor(value); }
    /// <summary>What Link loses by its touch, and by what it shoots or throws.</summary>
    public double Damage { get => _damage; set => _damage = Factor(value); }
    /// <summary>Its size, picture and hit box. All together, 0.25 to 4.</summary>
    public double Scale { get => _scale; set => _scale = Factor(value); }

    private static double Factor(double v) => double.IsFinite(v) && v >= 0 ? v : throw new ArgumentOutOfRangeException(nameof(v), "how many times: 0 or more");

    /// <summary>Its prize pack in place of the creature's (0 to 7); null: none in its place. The last trait that gives one counts.</summary>
    public int? PrizePack { get; set; }

    // ---- what it can do

    /// <summary>It flies this many pixels above the ground, over pits and water; walls still stop it. 0: it does not fly. The highest of its traits' counts.</summary>
    public int Hover { get => _hover; set => _hover = Math.Clamp(value, 0, 96); }

    /// <summary>What it lets its creature do, for the strategies that go by it (<see cref="Fighter.Can"/>). Flying and shooting are told by <see cref="Hover"/> and <see cref="Shoots"/>.</summary>
    public Abilities Gives { get; set; }
    /// <summary>What its creature can no longer do, as far as the strategies are told.</summary>
    public Abilities Takes { get; set; }

    /// <summary>What it shoots at Link, beside its creature's own attacks: a ready shot, or any type; null: nothing. Only when it sees him.</summary>
    public Shot Shoots { get; set; }
    /// <summary>Frames between two shots (60 a second).</summary>
    public int ShootEvery { get => _shootEvery; set => _shootEvery = Math.Max(1, value); }
    /// <summary>How fast they go, 1/16 pixel a frame.</summary>
    public int ShootSpeed { get; set; } = 24;
    /// <summary>No shot when Link is farther, pixels.</summary>
    public int ShootRange { get; set; } = 160;

    // ---- what hurts it

    // by class of damage as the game counts them (Weapon); the sword, the hammer and thrown things past them
    internal const int kSword = 16, kHammer = 17, kThrown = 18;
    internal readonly double?[] Resists = new double?[19];

    /// <summary>How many times its usual harm a weapon does to it: 0 none (nor does it stun, freeze or burn), 0.5 half, 2 twice.</summary>
    public Trait Against(Weapon weapon, double times)
    {
        if ((int)weapon is < 0 or > 15)
            throw new ArgumentOutOfRangeException(nameof(weapon));
        Resists[(int)weapon] = Factor(times);
        return this;
    }

    /// <summary>The same for the sword (its beam: <see cref="Weapon.Beam"/>).</summary>
    public Trait AgainstSword(double times) { Resists[kSword] = Factor(times); return this; }
    /// <summary>The same for the hammer.</summary>
    public Trait AgainstHammer(double times) { Resists[kHammer] = Factor(times); return this; }
    /// <summary>The same for what Link throws.</summary>
    public Trait AgainstThrown(double times) { Resists[kThrown] = Factor(times); return this; }

    private readonly Dictionary<object, double> _against = new();   // by element or effect
    private readonly List<(StatusEffect Effect, int? Frames, double Chance)> _inflicts = new();
    internal IReadOnlyList<(StatusEffect Effect, int? Frames, double Chance)> Inflicts => _inflicts;

    /// <summary>The same for all of an element: its weapons, and how long its effects last and how much they hurt. With one of its weapons named too, both count.</summary>
    public Trait Against(Element element, double times)
    {
        ArgumentNullException.ThrowIfNull(element);
        _against[element] = Factor(times);
        return this;
    }

    /// <summary>The same for one effect: 0 it never gets it, 0.5 half as long and half the hurt.</summary>
    public Trait Against(StatusEffect effect, double times)
    {
        ArgumentNullException.ThrowIfNull(effect);
        _against[effect] = Factor(times);
        return this;
    }

    /// <summary>
    /// What its creature hurts, by its touch or by what it shoots, gets this effect: Link, or a creature it has a feud with.
    /// <code>Game.Traits.Magic.Inflict(Game.Statuses.Slowed, 120);</code>
    /// </summary>
    /// <param name="effect">Which.</param>
    /// <param name="frames">How long; null: as long as it lasts by itself; 0: no longer that effect.</param>
    /// <param name="chance">How often: 1 always, 0.25 one time in four.</param>
    public Trait Inflict(StatusEffect effect, int? frames = null, double chance = 1)
    {
        ArgumentNullException.ThrowIfNull(effect);
        _inflicts.RemoveAll(g => g.Effect == effect);
        if (frames is not 0)
            _inflicts.Add((effect, frames, chance));
        return this;
    }

    internal void ForgetEffects()
    {
        _against.Clear();
        _inflicts.Clear();
    }

    internal double TimesOf(int what)
    {
        double times = (uint)what < (uint)Resists.Length ? Resists[what] ?? 1 : 1;
        foreach (var (of, much) in _against)
            if (what < kSword && of is Element e && e.Weapons.Contains((Weapon)what))
                times *= much;
        return times;
    }

    internal double TimesOf(Element element) => _against.TryGetValue(element, out double times) ? times : 1;

    internal double TimesOf(StatusEffect effect) =>
        (_against.TryGetValue(effect, out double own) ? own : 1) * (effect.Element != null && _against.TryGetValue(effect.Element, out double of) ? of : 1);

    // ---- how it looks

    /// <summary>
    /// Changes each color of its picture (0xAABBGGRR in and out), whether that is the game's or a look; with several traits one after the other.
    /// Null: none. It is asked once for each color, so it must give the same answer each time: give another function to change it.
    /// </summary>
    public Func<uint, uint> Color { get; set; }

    /// <summary>
    /// For <see cref="Color"/>: every color turned toward <paramref name="color"/> (0xAABBGGRR), dark ones staying dark and light ones light, so that
    /// its lines and its shadow still read. <paramref name="strength"/>: 0 not at all, 1 altogether.
    /// </summary>
    public static Func<uint, uint> Tint(uint color, double strength = 1)
    {
        strength = Math.Clamp(strength, 0, 1);
        int r = Recolor.Red(color), g = Recolor.Green(color), b = Recolor.Blue(color);
        return c =>
        {
            int cr = Recolor.Red(c), cg = Recolor.Green(c), cb = Recolor.Blue(c);
            double light = Math.Max(cr, Math.Max(cg, cb)) / 255.0;
            int To(int from, int to)
            {
                double at = light < 0.5 ? to * light / 0.5 : to + (255 - to) * (light - 0.5) / 0.5 * 0.7;
                return (int)Math.Round(from + (at - from) * strength);
            }
            return Recolor.Rgb(To(cr, r), To(cg, g), To(cb, b));
        };
    }

    // ---- made of others

    /// <summary>Other traits that come with it: a creature that has this one has them too.</summary>
    public IList<Trait> Includes => _includes;

    // ---- its own code

    /// <summary>A creature got it: once set up, or at once. Also when a saved moment comes back with it, so it is for what is not kept there.</summary>
    public Action<Sprite> Started { get; set; }
    /// <summary>Each frame its creature acts, after it did.</summary>
    public Action<Sprite> Updated { get; set; }
    /// <summary>It is taken from its creature, or the creature is gone.</summary>
    public Action<Sprite> Ended { get; set; }
    /// <summary>Its creature is about to lose health by Link's weapons: change how much, or cancel it.</summary>
    public Action<Sprite, DamageArgs> Damaging { get; set; }
    /// <summary>Its creature lost health.</summary>
    public Action<Sprite, int> Damaged { get; set; }
    /// <summary>Its creature, or what it shot, is about to hurt Link: change how much, or cancel it.</summary>
    public Action<Sprite, DamageArgs> HurtingLink { get; set; }
    /// <summary>Its creature begins to die.</summary>
    public Action<Sprite> Died { get; set; }

    // ---- what an enemy is known for

    /// <summary>It rushes at Link when it sees him straight ahead of it or beside it, at this speed (1/16 pixel per frame; 0: it doesn't). It stops at a wall.</summary>
    public int RushSpeed { get => _rushSpeed; set => _rushSpeed = Math.Clamp(value, 0, 96); }
    private int _rushSpeed;
    /// <summary>From how near it rushes, pixels.</summary>
    public int RushRange { get; set; } = 112;
    /// <summary>How long it gathers itself first, frames: the time to step aside.</summary>
    public int RushWindup { get; set; } = 18;
    /// <summary>How long it rests before the next, frames.</summary>
    public int RushRest { get; set; } = 90;

    /// <summary>The sides a shield covers, as it faces: a blow from there does nothing.</summary>
    public ShieldSides Shield { get; set; }
    /// <summary>What the shield stops (default: all but bombs, powder, and the medallions).</summary>
    public BlowKind ShieldStops { get; set; } = BlowKind.Any & ~(BlowKind.Bomb | BlowKind.Powder | BlowKind.Bombos | BlowKind.Ether | BlowKind.Quake);
    /// <summary>What breaks the shield of the one it hits (default: nothing). That blow does no other harm.</summary>
    public BlowKind ShieldBreaks { get; set; }
    /// <summary>A shield is drawn at each side it covers (default: yes; no for one whose picture has one already).</summary>
    public bool ShowsShield { get; set; } = true;
    /// <summary>The picture of the shield in front as it faces down, turned for the other sides; null: a plain one.</summary>
    public ModImage ShieldPicture { get; set; }

    /// <summary>What it calls to its side; null: nothing.</summary>
    public ICreatureKind Summons { get; set; }
    /// <summary>How often it calls one, frames.</summary>
    public int SummonEvery { get => _summonEvery; set => _summonEvery = Math.Max(1, value); }
    private int _summonEvery = 240;
    /// <summary>How many of those it called may be there at once.</summary>
    public int SummonMost { get; set; } = 3;
    /// <summary>Only with Link this near, pixels.</summary>
    public int SummonRange { get; set; } = 160;
    /// <summary>Those it called go when it dies (default: yes).</summary>
    public bool SummonedGoWithIt { get; set; } = true;
    /// <summary>Those it called count where all enemies must be beaten, for a door or a chest (default: no). They leave no prize then.</summary>
    public bool SummonedCount { get; set; }

    /// <summary>As it dies it falls into so many smaller ones, which do not split again (0: it doesn't).</summary>
    public int SplitsInto { get => _splitsInto; set => _splitsInto = Math.Clamp(value, 0, 8); }
    private int _splitsInto;
    /// <summary>What it falls into; null: its own kind, tiny.</summary>
    public ICreatureKind SplitsAs { get; set; }

    /// <summary>As it dies it bursts and hurts Link this much if he is within <see cref="BurstRange"/> (health units, 8 a heart; 0: it doesn't).</summary>
    public int BurstDamage { get; set; }
    /// <summary>How far the burst reaches, pixels.</summary>
    public int BurstRange { get; set; } = 40;

    /// <summary>Its touch takes so much of Link's magic (0 to 128).</summary>
    public int TakesMagic { get; set; }
    /// <summary>Its touch takes so many of Link's rupees.</summary>
    public int TakesRupees { get; set; }

    // This one and all it includes, each once.
    internal void Collect(List<Trait> into)
    {
        if (into.Contains(this))
            return;
        into.Add(this);
        foreach (var t in _includes)
            t?.Collect(into);
    }

    /// <summary>What it is made of, only to show it (<see cref="BarPart.Elements"/>): what hurts it is <see cref="Against(Element, double)"/>'s. Null: nothing in particular.</summary>
    public Element Element { get; set; }
    /// <summary>A picture for it, for what shows it (<see cref="BarPart.TraitIcons"/>); null: none.</summary>
    public ModImage Icon { get; set; }

    /// <summary>Its full id.</summary>
    public override string ToString() => FullId;
}
