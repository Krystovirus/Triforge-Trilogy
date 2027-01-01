# Weapons of your own

A weapon is a picture and a list of strokes. Link strikes with them one after another, from the sword button or as an item in the menu.

```csharp
var spear = context.AddWeapon("spear", "Spear");
spear.Image = ModImage.Load(context.PathOf("spear.png"));   // pointing right
spear.Strokes.Add(WeaponStroke.Thrust(reach: 40));
spear.Strokes.Add(WeaponStroke.Slash(reach: 34, degrees: 220));
spear.Charged = WeaponStroke.Spin(reach: 36, turns: 2);
spear.Power = 1.5;
spear.Equip();                                                // on the sword button

context.RegisterItem(new WeaponItem(spear, context.LoadImage("spear-icon.png")));         // or in the item menu
```

Called while your mod loads, `Equip` gives the spear to every game file, once: a player who puts it away does not get it back. Called later, from a chest or a person, it is for the game being played.

`WeaponStroke.Slash`, `Thrust`, `Slam`, `Spin` and `Lash` are ready. Each has numbers of its own to set: `Frames`, `HitsFrom`, `HitsTo`, `Width`, `Cuts` (how hard), `Push`, `Gives` (an effect),
`Deflects`, `Untouchable`, `Pose`, `Sound`, `Trail`.

## A stroke of your own

`Angle` and `Reach` say where the weapon is, from 0 (the stroke begins) to 1 (it is over). `Shape` gives any path at all, such as a chain:

```csharp
var hook = new WeaponStroke
{
    Name = "hook", Frames = 24,
    Angle = t => 90 - 180 * t,
    Reach = t => 20 + 24 * Math.Sin(Math.PI * t),
};
```

## Rules and events

`Choose` picks the next stroke, `ComboFrames` is how long the player has for it. `CanStrike` and `CanHit` are rules. `Started`, `Striking`, `Hit` and `Ended` run your code, and `Striking` can change the damage.

With several players, each one has their own stroke, charge and combo. In your code, `Game.Link` is the Link who strikes.

Companions can use the same weapons: `CompanionAttack.With(spear)`. See [Companions](Companions).
