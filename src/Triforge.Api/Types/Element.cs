using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// What a weapon or an effect is made of: fire, ice... so that a trait can be strong or weak against all of it at once
/// (<see cref="Trait.Against(Element, double)"/>). The ready ones are in <c>Game.Elements</c>; a mod adds its own (<see cref="ModContext.AddElement"/>).
/// </summary>
public sealed class Element
{
    internal Element(Mod mod, string id) => (Mod, Id, Name) = (mod, id, id);

    /// <summary>The mod that added it; null for a ready one.</summary>
    public Mod Mod { get; }
    /// <summary>Its name among the mod's.</summary>
    public string Id { get; }
    /// <summary>Its name among all: "MyMod.wind"; a ready one's is its <see cref="Id"/>.</summary>
    public string FullId => Mod == null ? Id : $"{Mod.Id}.{Id}";
    /// <summary>A word to show for it. Its id until one is given.</summary>
    public string Name { get; set; }
    /// <summary>Its symbol, for what shows it (<see cref="BarPart.Elements"/>); null: its name's first letter. The ready ones have theirs from <see cref="FightIcons"/>.</summary>
    public ModImage Icon { get; set; }
    /// <summary>The weapons that are of it; add and take away as you like.</summary>
    public IList<Weapon> Weapons { get; } = new List<Weapon>();

    /// <summary>Its full id.</summary>
    public override string ToString() => FullId;
}

/// <summary>Every element there is (<c>Game.Elements</c>).</summary>
public sealed class ElementRegistry : IEnumerable<Element>
{
    internal static ElementRegistry Instance { get; } = new();

    private readonly List<Element> _all = new();

    private ElementRegistry()
    {
        Fire = Ready("fire", "Fire", Weapon.FireRod, Weapon.Bombos);
        Ice = Ready("ice", "Ice", Weapon.IceRod, Weapon.Ether);
        Lightning = Ready("lightning", "Lightning");
        Poison = Ready("poison", "Poison");
        Magic = Ready("magic", "Magic", Weapon.Powder);
        Element Themed(string id)
        {
            var art = ItemEffectArt.Find(id);
            var element = Ready(id, art.Name);
            element.Icon = new ModImage(16, 16, ItemEffectArt.Frame(art, CastPicture.Element, 0));
            return element;
        }
        Water = Themed("water");
        Earth = Themed("earth");
        Stone = Themed("stone");
        Grass = Themed("grass");
        Gold = Themed("gold");
        Light = Themed("light");
        Darkness = Themed("darkness");
        Sand = Themed("sand");
        Wind = Themed("wind");
        Flowers = Themed("flowers");
        Mushroom = Themed("mushroom");
        Smoke = Themed("smoke");
        (Fire.Icon, Ice.Icon, Lightning.Icon, Poison.Icon, Magic.Icon) = (FightIcons.Flame, FightIcons.Snowflake, FightIcons.Bolt, FightIcons.Drop, FightIcons.Star);
    }

    private Element Ready(string id, string name, params Weapon[] weapons)
    {
        var e = new Element(null, id) { Name = name };
        foreach (var w in weapons)
            e.Weapons.Add(w);
        _all.Add(e);
        return e;
    }

    /// <summary>The fire rod, Bombos, and burning.</summary>
    public Element Fire { get; }
    /// <summary>The ice rod, Ether, being frozen or slowed.</summary>
    public Element Ice { get; }
    /// <summary>Being shocked; no weapon of the game's.</summary>
    public Element Lightning { get; }
    /// <summary>Being poisoned; no weapon of the game's.</summary>
    public Element Poison { get; }
    /// <summary>The magic powder.</summary>
    public Element Magic { get; }

    /// <summary>The water element.</summary>
    public Element Water { get; }
    /// <summary>The earth element.</summary>
    public Element Earth { get; }
    /// <summary>The stone element.</summary>
    public Element Stone { get; }
    /// <summary>The grass element.</summary>
    public Element Grass { get; }
    /// <summary>The gold element.</summary>
    public Element Gold { get; }
    /// <summary>The light element.</summary>
    public Element Light { get; }
    /// <summary>The darkness element.</summary>
    public Element Darkness { get; }
    /// <summary>The sand element.</summary>
    public Element Sand { get; }
    /// <summary>The wind element.</summary>
    public Element Wind { get; }
    /// <summary>The flowers element.</summary>
    public Element Flowers { get; }
    /// <summary>The mushroom element.</summary>
    public Element Mushroom { get; }
    /// <summary>The smoke element.</summary>
    public Element Smoke { get; }

    /// <summary>One by its full id ("MyMod.wind", "fire"), capitals or not; null: there is none.</summary>
    public Element Find(string id) => _all.FirstOrDefault(e => string.Equals(e.FullId, id, StringComparison.OrdinalIgnoreCase));

    internal Element Add(Mod mod, string id)
    {
        var e = new Element(mod, id);
        if (Find(e.FullId) != null)
            throw new ArgumentException($"the element '{e.FullId}' was already added", nameof(id));
        _all.Add(e);
        return e;
    }

    /// <summary>All of them, the ready ones first.</summary>
    public IEnumerator<Element> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
