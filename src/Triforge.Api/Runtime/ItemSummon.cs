using System;

namespace Triforge.Api;

public enum AllyAbility { Brawl, HeavyBlow, Spark, FrostBurst, Heal }

/// <summary>A monster appearance and a companion combat role. One ally per authored item.</summary>
public sealed class ItemSummon
{
    public int Monster { get; set; } = (int)EnemyId.Octorok;
    public int Variant { get; set; }
    public string Name { get; set; } = "";
    public AllyAbility Ability { get; set; } = AllyAbility.Spark;
    public int Hearts { get; set; } = 4;
    public int Power { get; set; } = 4;
    public int Rest { get; set; } = 45;
    public int Hover { get; set; }
    public bool WhileEquipped { get; set; }
    public ItemSummon Copy() => (ItemSummon)MemberwiseClone();
    public ItemSummon ForPlay()
    {
        var s = Copy();
        if (!Enum.IsDefined((EnemyId)s.Monster)) { s.Monster = (int)EnemyId.Octorok; s.Variant = 0; }
        s.Variant = Math.Max(0, s.Variant);
        s.Name = (Name ?? "").Trim();
        if (s.Name.Length > 24) s.Name = s.Name[..24];
        if (!Enum.IsDefined(Ability)) s.Ability = AllyAbility.Brawl;
        s.Hearts = Math.Clamp(Hearts, 1, 20);
        s.Power = Math.Clamp(Power, 1, 32);
        s.Rest = Math.Clamp(Rest, 12, 600);
        s.Hover = Math.Clamp(Hover, 0, 20);
        return s;
    }
    internal string DisplayName => string.IsNullOrWhiteSpace(Name) ? Game.Sprites[(SpriteId)Monster].Name : Name;
    internal CompanionAttack Attack() => Ability switch
    {
        AllyAbility.HeavyBlow => CompanionAttack.Heavy(Power, rest: Rest),
        AllyAbility.Spark => CompanionAttack.Spark(Power, rest: Rest),
        AllyAbility.FrostBurst => CompanionAttack.IceBlast(Power, charge: 30, rest: Rest),
        AllyAbility.Heal => CompanionAttack.HealingShot(Power / 8.0, rest: Rest),
        _ => CompanionAttack.Strike(Power, rest: Rest),
    };
}
