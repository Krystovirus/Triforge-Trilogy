# Enemy traits

A trait is something added to a creature that changes what it is: flying, made of fire, huge, the elite of its kind. Any creature takes any of
them, one of the game's or a mod's own, and as many at once as you like: an Octorok can be a huge flying fire Octorok. You use the ready ones, make
your own in code or in a file, and other mods can use yours.

```csharp
Game.Enemies[EnemyId.Octorok].Spawn(Game.Link.X, Game.Link.Y - 64)?.Traits.Add(Game.Traits.Huge, Game.Traits.Flying, Game.Traits.Fire);
```

## The ready ones

In [Game.Traits](TraitRegistry). They are made like any mod's, so you may change them too.

| Trait | What it does |
|---|---|
| `Flying` | Flies above the ground, over pits and water. Walls and cliffs still stop it. |
| `Huge` | Twice the size, 2.5 times the health, a touch half as hard again, slower. |
| `Tiny` | Half the size, the health and the harm; quick. |
| `Elite` | Golden: three times the health, twice the harm, quicker, a better prize. |
| `Fire` | A harder touch that sets Link on fire, and it spits fireballs. Fire does nothing to it, ice twice as much. |
| `Ice` | Half as much again of health, and the sword does half. Its touch slows Link. Ice does nothing to it; fire and the hammer do twice as much. |
| `Magic` | Its touch takes magic from Link too, and when hurt it is suddenly elsewhere. |
| `Charging` | Gathers itself, then rushes at Link when it sees him in a line with it. |
| `Shielded` | A shield before it stops what comes from there. The hammer breaks it. |
| `Summoning` | Calls Keese to its side, three at most. They go when it dies. |
| `Splitting` | Falls into two small ones as it dies. |
| `Bursting` | Bursts as it dies, and hurts Link if he is near. |
| `Thieving` | Its touch takes ten rupees. |
| `Draining` | Its touch takes magic. |

With several, the numbers multiply, the abilities add up, the colors are laid one over the other in the order given, and each does what it does.

## Who has them

- **One sprite:** `sprite.Traits` ([TraitSet](TraitSet)): `Add`, `Remove`, `Clear`, `Has`, at any time.
- **Every one of a type:** `Game.Enemies[EnemyId.Moblin].Traits.Add(Game.Traits.Ice);`
- **A breed**, a kind of your own made of a type and traits, with a name, and a behavior and a look if you like:

```csharp
var terror = context.AddBreed("terror", Game.Enemies[EnemyId.Octorok], Game.Traits.Huge, Game.Traits.Flying, Game.Traits.Fire);
terror.Name = "Terror of the Lake";
terror.Behavior = Behaviors.Hunt(14);
terror.Spawn(Game.Link.X, Game.Link.Y - 64);
```

- **A [SpriteVariant](SpriteVariant)** has `Traits` too, on top of its numbers.

`sprite.Title` is a name to show: the breed's, or "Huge Fire Octorok". `sprite.Breed` tells its breed, `breed.Instances` those there now. What takes a
type or a breed alike takes an [ICreatureKind](ICreatureKind).

## A trait of your own

```csharp
var splitting = context.AddTrait("splitting");
splitting.Name = "Splitting";
(splitting.Health, splitting.Speed) = (1.5, 0.8);                 // how many times the creature's own
splitting.Color = Trait.Tint(0xff50e060, 0.8);                    // 0xAABBGGRR
splitting.Against(Weapon.FireRod, 2).AgainstSword(0.5);           // how many times a weapon's usual harm
splitting.Died = me =>                                            // beaten, it falls apart into three tiny ones
{
    for (int i = -1; i <= 1; i++)
        ((CreatureType)me.Type).Spawn(me.X + i * 24, me.Y)?.Traits.Add(Game.Traits.Tiny);
};
```

| Part | What it is |
|---|---|
| `Health`, `Speed`, `Damage`, `Scale` | How many times the creature's own. |
| `Hover` | It flies this many pixels up. |
| `PrizePack` | What it leaves, in place of the creature's. |
| `Shoots`, `ShootEvery`, `ShootSpeed`, `ShootRange` | What it shoots at Link when it sees him, beside its own attacks. |
| `RushSpeed`, `RushRange`, `RushWindup`, `RushRest` | How it charges at Link. |
| `Shield`, `ShieldStops`, `ShieldBreaks`, `ShieldPicture`, `ShowsShield` | The sides a shield covers, what it stops, what breaks it. |
| `Summons`, `SummonEvery`, `SummonMost`, `SummonRange`, `SummonedGoWithIt`, `SummonedCount` | Whom it calls, how often, how many. |
| `SplitsInto`, `SplitsAs` | What it falls into as it dies. |
| `BurstDamage`, `BurstRange` | The harm it does as it dies, and how far. |
| `TakesMagic`, `TakesRupees` | What its touch takes. |
| `Against`, `AgainstSword`, `AgainstHammer`, `AgainstThrown` | 0: no harm at all; 2: twice. `Against` takes a weapon, or an [element or effect](Elements-and-Effects). |
| `Inflict` | What it hurts gets an [effect](Elements-and-Effects): burning, slowed... |
| `Color` | A change of each color of its picture; `Trait.Tint` makes one. |
| `Gives`, `Takes` | What the strategies are told it can and can no longer do. |
| `Includes` | Other traits that come with it. |
| `Started`, `Updated`, `Ended` | Your code as it gets the trait, each frame, and as it loses it. |
| `Damaging`, `Damaged`, `Died` | Link's weapons are about to hurt it (change how much, or cancel), did, or beat it. |
| `HurtingLink` | It, or what it shot, is about to hurt Link: the same. |

Another mod's trait: `Game.Traits.Find("TheirMod.splitting")`, null when that mod is not there.

The ready ones are made of the same parts, so a knight whose shield only bombs break is three lines:

```csharp
var knight = context.AddTrait("knight");
(knight.Shield, knight.ShieldBreaks) = (ShieldSides.Front | ShieldSides.Left, BlowKind.Bomb);
knight.ShieldStops = BlowKind.AnySword | BlowKind.AnyShot;
```

A soldier with a sword still parries on its own: his sword stops the hammer before it reaches the shield.

## In a file

The same with no code, in a [data file](Data-Files):

```json
{
  "traits": {
    "armored": { "name": "Armored", "health": 2, "speed": 0.7, "tint": "#8890A0", "against": { "sword": 0.5, "Arrow": 0, "hammer": 3 } },
    "blazing": { "name": "Blazing", "includes": ["fire", "flying"], "speed": 1.3 }
  },
  "breeds": {
    "terror": { "name": "Terror of the Lake", "type": "Octorok", "traits": ["huge", "blazing"], "behavior": { "hunt": { "speed": 14 } } }
  },
  "types": { "Moblin": { "traits": ["armored"] } },
  "spawns": [ { "area": "LinksHouse", "type": "terror", "x": 200, "y": 300, "traits": ["ice"] } ]
}
```

## With enemies that think

A [squad](Enemies-That-Think) sees them. `me.Can(Abilities.Flies)` counts what its traits give, `me.Has(trait)` asks for one, and paths go over water
and pits for those that fly:

```csharp
var squad = new Squad(
    Tactics.KeepBack(80, 130, 18).When(me => me.Can(Abilities.Magic) || me.Has(Game.Traits.Fire)),
    Tactics.Flank(24).When(me => me.Can(Abilities.Flies)),
    Tactics.Rush(12).When(me => me.Has(Game.Traits.Huge)),
    Tactics.Surround(18, 56));
```

## Good to know

- Traits and breeds are kept in save states by their ids, so never change an id once the mod is out.
- Health is given once, when the trait is added; the other numbers hold at once when you change the trait.
- A creature holds 255 health at the most, its size goes from 0.25 to 4 and its speed up to 2.55 times.
- `Color` is asked once for each color: give the same answer each time, and give another function to change it.
- A creature of the game shows its own pictures only where the place has them loaded, traits or not. One with a [look](ILook) shows everywhere.
