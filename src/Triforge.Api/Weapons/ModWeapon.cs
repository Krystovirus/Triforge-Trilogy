using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A weapon of a mod's own for Link: a spear, an axe, a whip (<see cref="ModContext.AddWeapon"/>). Give it a picture and strokes
/// (<see cref="WeaponStroke"/>): pressed again in time, the next one follows, and held long enough, the button lets go of <see cref="Charged"/>.
/// It is Link's in place of his sword (<see cref="Equip"/>), on another button, or as an item on Y (<see cref="WeaponItem"/>).
/// Enemies, traits, perks and fight scores know it as they know the game's weapons.
/// <code>
/// var spear = ctx.AddWeapon("spear", "Spear");
/// spear.Strokes.Add(WeaponStroke.Thrust(reach: 40));
/// spear.Strokes.Add(WeaponStroke.Thrust(reach: 40));
/// spear.Strokes.Add(WeaponStroke.Slash(reach: 34, degrees: 220));
/// spear.Charged = WeaponStroke.Spin(reach: 36, turns: 2);
/// spear.Equip();
/// </code>
/// </summary>
public sealed class ModWeapon
{
    internal ModWeapon(Mod mod, string id, string name) => (Mod, Id, Name) = (mod, id, name ?? id);

    internal LinkMove Move;

    /// <summary>The mod that added it.</summary>
    public Mod Mod { get; }
    /// <summary>Its name among the mod's.</summary>
    public string Id { get; }
    /// <summary>Its name among all: "MyMod.spear".</summary>
    public string FullId => $"{Mod.Id}.{Id}";
    /// <summary>Its name to show; a fight score counts its blows under it.</summary>
    public string Name { get; set; }

    // ---- how it looks

    /// <summary>Its picture, pointing right; several frames: they follow each other through a stroke. Null: a plain blade.</summary>
    public ModImage Image { get; set; }
    /// <summary>Optional shaft for straight strokes. Only the shaft extends to match the reach, keeping the weapon picture at its own pixel size.</summary>
    public ModImage Handle { get; set; }
    /// <summary>Draw a straight stroke at its grip and original pixel size, independent of its hit reach.</summary>
    public bool DrawAtGrip { get; set; }
    /// <summary>Where Link holds it, pixels from the picture's left (2).</summary>
    public double GripX { get; set; } = 2;
    /// <summary>Where Link holds it, pixels from the picture's top; null: its middle.</summary>
    public double? GripY { get; set; }
    /// <summary>A stroke with a <see cref="WeaponStroke.Shape"/>: the small picture it is made of, one after the other from the hand on. Null: a cord's.</summary>
    public ModImage Link { get; set; }
    /// <summary>How it is drawn besides: light, tint, size. Its angle and its place are the stroke's.</summary>
    public PictureStyle Style { get; set; }
    /// <summary>Seen in his hand while he charges it (true).</summary>
    public bool ShowsCharging { get; set; } = true;

    // ---- its strokes

    /// <summary>One after the other, as the button is pressed again in time; after the last, the first. Add, change and take away as you like.</summary>
    public IList<WeaponStroke> Strokes { get; } = new List<WeaponStroke>();
    /// <summary>How long after a stroke the next one still follows, frames (18).</summary>
    public int ComboFrames { get; set; } = 18;
    /// <summary>The stroke for a button held and let go; null: none.</summary>
    public WeaponStroke Charged { get; set; }
    /// <summary>How long the button is held for it, frames (48).</summary>
    public int ChargeFrames { get; set; } = 48;
    /// <summary>What is heard when it is charged; null: nothing.</summary>
    public SoundEffect? ChargedSound { get; set; } = SoundEffect.SwordCharged;
    /// <summary>The stroke while he runs with the boots; null: the first one.</summary>
    public WeaponStroke Dash { get; set; }
    /// <summary>Which stroke comes, by your own rules (the way the player holds, magic left...): it is given the one that would come. Null back: none.</summary>
    public Func<WeaponStroke, WeaponStroke> Choose { get; set; }

    // ---- what it does

    /// <summary>All its strokes' <see cref="WeaponStroke.Cuts"/> times this (1).</summary>
    public double Power { get; set; } = 1;
    /// <summary>What it is made of: what is weak or strong against that is so against it (<see cref="Trait.Against(Element, double)"/>).</summary>
    public Element Element { get; set; }
    /// <summary>What it puts on whom it hits; null: nothing.</summary>
    public StatusEffect Gives { get; set; }
    /// <summary>How long that lasts, frames; null: as long as the effect does.</summary>
    public int? GivesFrames { get; set; }
    /// <summary>It cuts bushes, grass and curtains, breaks pots, turns crystal switches and, once Link has the Master Sword, fells the castle's barrier (true).</summary>
    public bool Breaks { get; set; } = true;
    /// <summary>
    /// What its strokes do to the world where they go, as this tool does it: <c>Game.Tools.Hammer</c> drives in pegs, <c>Game.Tools.Fire</c>
    /// lights torches. The enemies are hit by the stroke, not by the tool. Null (default): only what <see cref="Breaks"/> says.
    /// </summary>
    public Tool Tool { get; set; }
    /// <summary>Can it hit this one? Null: every enemy.</summary>
    public Func<Sprite, bool> CanHit { get; set; }

    /// <summary>May he strike now (magic, stamina, a place without weapons)? Null: always.</summary>
    public Func<bool> CanStrike { get; set; }
    /// <summary>A stroke starts.</summary>
    public Action<WeaponSwing> Started { get; set; }
    /// <summary>It is about to hurt an enemy: change the blow, or cancel it.</summary>
    public Action<WeaponSwing, DamageArgs> Striking { get; set; }
    /// <summary>It hit an enemy.</summary>
    public Action<WeaponSwing, Sprite> Hit { get; set; }
    /// <summary>A stroke is over; true: to its end, false: something stopped it.</summary>
    public Action<WeaponSwing, bool> Ended { get; set; }

    // ---- in Link's hands

    /// <summary>
    /// Puts it on a button: B, in place of his sword, or another. The game's own use of that button waits until <see cref="PutAway"/>.
    /// It is kept in the game file. What was there of a mod's is put away. Called while the mod loads: every game file begins with it there, once.
    /// </summary>
    public void Equip(Buttons button = Buttons.B) => WeaponRunner.Equip(this, button);
    /// <summary>Takes it off its button.</summary>
    public void PutAway() => WeaponRunner.PutAway(this);
    /// <summary>The button it is on; null: on none.</summary>
    public Buttons? Button => WeaponRunner.ButtonOf(this);

    /// <summary>Strikes at the coming frame, without a button: the next stroke, or one of its own or any other's. False: he cannot now.</summary>
    public bool Strike(WeaponStroke stroke = null) => WeaponRunner.Ask(this, stroke);
    /// <summary>The stroke going on; null: none.</summary>
    public WeaponSwing Swing => WeaponRunner.SwingOf(this);
    /// <summary>How far it is charged, 0 to 1.</summary>
    public double Charge => WeaponRunner.ChargeOf(this);

    /// <summary>Its full id.</summary>
    public override string ToString() => FullId;
}

/// <summary>A stroke as it goes on (<see cref="ModWeapon.Swing"/>).</summary>
public sealed class WeaponSwing
{
    internal ToolUse ToolUse;
    internal WeaponSwing(ModWeapon weapon, WeaponStroke stroke, int index) => (Weapon, Stroke, Index) = (weapon, stroke, index);

    internal readonly Dictionary<int, int> Struck = new();   // by slot: the frame it was
    internal int Count;
    internal bool Next, WithButton;

    /// <summary>The weapon.</summary>
    public ModWeapon Weapon { get; }
    /// <summary>The stroke.</summary>
    public WeaponStroke Stroke { get; }
    /// <summary>Which of <see cref="ModWeapon.Strokes"/> it is, from 0; -1: <see cref="ModWeapon.Charged"/>, <see cref="ModWeapon.Dash"/> or another.</summary>
    public int Index { get; }
    /// <summary>How many frames it has gone on.</summary>
    public int Frame { get; internal set; }
    /// <summary>The part of it that is over, 0 to 1.</summary>
    public double Part => Math.Clamp(Frame / (double)Math.Max(1, Stroke.Frames - 1), 0, 1);
    /// <summary>The way Link faces during it.</summary>
    public Facing Facing { get; internal set; }
    /// <summary>How hard it hits, times this (1): for a stroke that grows by your own rules.</summary>
    public double Power { get; set; } = 1;
    /// <summary>How many blows it has landed.</summary>
    public int Hits => Count;
    /// <summary>It hits at this frame.</summary>
    public bool IsHitting => Frame >= Stroke.HitsFrom && Frame <= (Stroke.HitsTo ?? Stroke.Frames);

    /// <summary>Where the hand is, world pixels.</summary>
    public (double X, double Y) Hand => WeaponRunner.HandOf(this);
    /// <summary>What the weapon goes through now, world pixels, from the hand to its tip.</summary>
    public IReadOnlyList<(double X, double Y)> Path => WeaponRunner.PathOf(this, Part);
    /// <summary>Its far end, world pixels: where a shot leaves it.</summary>
    public (double X, double Y) Tip => Path[^1];

    /// <summary>The weapon's next stroke follows this one, as if the player pressed the button again.</summary>
    public void GoOn() => Next = true;
    /// <summary>Ends it with this frame.</summary>
    public void End() => Weapon.Move.End();
    /// <summary>Draws the weapon as it would be without a <see cref="WeaponStroke.Draw"/>.</summary>
    public void DrawReady() => WeaponRunner.DrawReady(this);
}

/// <summary>
/// A weapon as an item for Y or a button of the player's (<see cref="ModContext.RegisterItem"/>). Derive from it to change what it costs.
/// <code>
/// var whip = ctx.AddWeapon("whip", "Whip");
/// whip.Strokes.Add(WeaponStroke.Lash());
/// ctx.RegisterItem(new WeaponItem(whip, Game.Items.ArrowIcon, "WHIP            "));
/// </code>
/// </summary>
public class WeaponItem : ModItemType
{
    /// <summary>An item that strikes with <paramref name="weapon"/>.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <param name="icon">Its picture in the menu, 16 x 16.</param>
    /// <param name="name">Its name there: letters A-Z and spaces, two lines of 8; null: the weapon's.</param>
    public WeaponItem(ModWeapon weapon, ModImage icon, string name = null)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        (Weapon, Icon) = (weapon, icon ?? throw new ArgumentNullException(nameof(icon)));
        Name = name ?? new string(weapon.Name.ToUpperInvariant().Select(c => c is >= 'A' and <= 'Z' ? c : ' ').Take(16).ToArray()).PadRight(16);
    }

    /// <summary>The weapon.</summary>
    public ModWeapon Weapon { get; }
    /// <inheritdoc/>
    public override string Id => Weapon.Id;
    /// <inheritdoc/>
    public override string Name { get; }
    /// <inheritdoc/>
    public override ModImage Icon { get; }
    /// <inheritdoc/>
    public override int Cooldown => 0;
    /// <inheritdoc/>
    public override void Use(ItemUse use) => WeaponRunner.Press(Weapon, use?.Button ?? Buttons.Y);
}

/// <summary>The weapons of all mods, and those in Link's hands (<c>Game.Weapons</c>).</summary>
public sealed class WeaponRegistry : IEnumerable<ModWeapon>
{
    internal static WeaponRegistry Instance { get; } = new();
    private readonly List<ModWeapon> _all = new();

    private WeaponRegistry() { }

    internal ModWeapon Add(Mod mod, string id, string name)
    {
        var w = new ModWeapon(mod, id, name);
        if (Find(w.FullId) != null)
            throw new ArgumentException($"the weapon '{w.FullId}' was already added", nameof(id));
        WeaponRunner.Install(w);
        _all.Add(w);
        return w;
    }

    /// <summary>One by its full id ("MyMod.spear"), capitals or not: another mod's too, to change it. Null: there is none.</summary>
    public ModWeapon Find(string id) => _all.FirstOrDefault(w => string.Equals(w.FullId, id, StringComparison.OrdinalIgnoreCase));
    /// <summary>The one on a button; null: none.</summary>
    public ModWeapon On(Buttons button = Buttons.B) => WeaponRunner.On(button);
    /// <summary>The stroke going on, whichever weapon's; null: none.</summary>
    public WeaponSwing Swing => WeaponRunner.Swing;

    /// <summary>All of them.</summary>
    public IEnumerator<ModWeapon> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
