using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Every trait there is (<c>Game.Traits</c>): the ready ones, which are like any mod's and may be changed, and the mods' (<see cref="ModContext.AddTrait"/>).
/// </summary>
public sealed class TraitRegistry : IEnumerable<Trait>
{
    internal static TraitRegistry Instance { get; } = new();

    private readonly List<Trait> _all = new();

    private TraitRegistry()
    {
        Flying = Ready("flying", "Flying", t => t.Hover = 14);
        Huge = Ready("huge", "Huge", t => (t.Scale, t.Health, t.Damage, t.Speed) = (2, 2.5, 1.5, 0.8));
        Tiny = Ready("tiny", "Tiny", t => (t.Scale, t.Health, t.Damage, t.Speed) = (0.5, 0.5, 0.5, 1.5));
        Elite = Ready("elite", "Elite", t =>
        {
            (t.Health, t.Damage, t.Speed, t.PrizePack) = (3, 2, 1.2, 7);
            t.Color = Trait.Tint(0xff30c0f8, 0.65);
            t.Updated = s => Glitter.Around(s, Glitter.Gold, 8);
        });
        Fire = Ready("fire", "Fire", t =>
        {
            (t.Damage, t.Shoots, t.ShootEvery) = (1.5, Shot.Fireball, 150);
            t.Color = Trait.Tint(0xff2050f8, 0.8);
            t.Against(ElementRegistry.Instance.Fire, 0).Against(ElementRegistry.Instance.Ice, 2).Inflict(StatusRegistry.Instance.Burning, 135);
            t.Updated = s => Glitter.Around(s, Glitter.Embers, 3);
        });
        Ice = Ready("ice", "Ice", t =>
        {
            t.Health = 1.5;
            t.Color = Trait.Tint(0xfff8d080, 0.8);
            t.Against(ElementRegistry.Instance.Ice, 0).Against(ElementRegistry.Instance.Fire, 2).Inflict(StatusRegistry.Instance.Slowed, 150).AgainstSword(0.5).AgainstHammer(2);
            t.Updated = s => Glitter.Around(s, Glitter.Frost, 6);
        });
        Magic = Ready("magic", "Magic", t =>
        {
            t.Gives = Abilities.Magic;
            t.Color = Trait.Tint(0xfff050b0, 0.75);
            t.Updated = s => Glitter.Around(s, Glitter.Stars, 6);
            t.HurtingLink = (_, e) => Game.Link.Magic = Math.Max(0, Game.Link.Magic - 16);
            t.Damaged = (s, _) => TraitRunner.Blink(s);
        });
        Charging = Ready("charging", "Charging", t => t.RushSpeed = 44);
        Shielded = Ready("shielded", "Shielded", t => (t.Shield, t.ShieldBreaks) = (ShieldSides.Front, BlowKind.Hammer));
        Summoning = Ready("summoning", "Summoning", t => t.Summons = Game.Enemies[EnemyId.Keese]);
        Splitting = Ready("splitting", "Splitting", t => t.SplitsInto = 2);
        Bursting = Ready("bursting", "Bursting", t => t.BurstDamage = 8);
        Thieving = Ready("thieving", "Thieving", t => t.TakesRupees = 10);
        Draining = Ready("draining", "Draining", t => t.TakesMagic = 16);
        (Fire.Element, Ice.Element, Magic.Element, Elite.Icon) = (ElementRegistry.Instance.Fire, ElementRegistry.Instance.Ice, ElementRegistry.Instance.Magic, FightIcons.Crown);
    }

    private Trait Ready(string id, string name, Action<Trait> with)
    {
        var t = new Trait(null, id) { Name = name };
        with(t);
        _all.Add(t);
        return t;
    }

    /// <summary>It flies above the ground, over pits and water.</summary>
    public Trait Flying { get; }
    /// <summary>Twice the size: more health, a harder touch, slower.</summary>
    public Trait Huge { get; }
    /// <summary>Half the size: little health, a weak touch, quick.</summary>
    public Trait Tiny { get; }
    /// <summary>The best of its kind: golden, three times the health, twice the harm, quicker, and a better prize.</summary>
    public Trait Elite { get; }
    /// <summary>It burns: a harder touch that sets Link alight, and it spits fireballs. Fire does nothing to it, ice twice as much.</summary>
    public Trait Fire { get; }
    /// <summary>Of ice: hard to cut, and its touch slows Link. Ice does nothing to it; fire and the hammer do twice as much.</summary>
    public Trait Ice { get; }
    /// <summary>It works magic: its touch takes magic from Link too, and when hurt it is suddenly elsewhere.</summary>
    public Trait Magic { get; }

    /// <summary>It gathers itself and rushes at Link when it sees him in a line with it.</summary>
    public Trait Charging { get; }
    /// <summary>A shield before it stops what comes from there; the hammer breaks it.</summary>
    public Trait Shielded { get; }
    /// <summary>It calls Keese to its side, three at most; they go when it dies. Another creature: a trait of your own with <see cref="Trait.Summons"/>.</summary>
    public Trait Summoning { get; }
    /// <summary>As it dies it falls into two small ones.</summary>
    public Trait Splitting { get; }
    /// <summary>As it dies it bursts: keep away from it.</summary>
    public Trait Bursting { get; }
    /// <summary>Its touch takes ten rupees.</summary>
    public Trait Thieving { get; }
    /// <summary>Its touch takes magic.</summary>
    public Trait Draining { get; }

    /// <summary>A trait by its full id ("MyMod.ghostly", "huge"), capitals or not; null: there is none.</summary>
    public Trait Find(string id) => _all.FirstOrDefault(t => string.Equals(t.FullId, id, StringComparison.OrdinalIgnoreCase));

    internal Trait Add(Mod mod, string id)
    {
        var t = new Trait(mod, id);
        if (Find(t.FullId) != null)
            throw new ArgumentException($"the trait '{t.FullId}' was already added", nameof(id));
        _all.Add(t);
        return t;
    }

    /// <summary>All of them, the ready ones first.</summary>
    public IEnumerator<Trait> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
