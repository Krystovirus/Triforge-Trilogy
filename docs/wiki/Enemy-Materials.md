# Enemy materials

A material changes how an actor's own pictures are drawn: see-through, in another hue, glowing. It changes nothing else: no palette, no picture file, no other actor and no behavior. It works on the game's
sprites, on ancillas and on a mod's own.

```csharp
var enemy = Game.Enemies[EnemyId.Moblin].Spawn(Game.Link.X + 48, Game.Link.Y);
enemy.Material = new EntityMaterial {
    Opacity = 55, Hue = 120, Saturation = -25, Contrast = 15,
    Effect = EntityPixelEffect.Pulse, Strength = 40
};
enemy.Material = null;    // its type's again (none, as a rule)
Game.Enemies[EnemyId.Octorok].Material = new EntityMaterial { Opacity = 75 };    // every Octorok
```

The values do not add up: each is what you see.

| Value | Goes from |
|---|---|
| `Opacity` | 0 to 100 percent |
| `Hue` | -360 to 360 degrees |
| `Saturation`, `Contrast`, `Brightness` | -100 to 100 percent |
| `Strength` (of the effect) | 0 to 100 percent |

`Effect` is one of `None`, `Pulse`, `Spectral` and `Silhouette`. Only the pixels the picture has are changed; the shadow stays as it is.

## A formula for the colors

`Shader` takes a formula: `rgb(r, g, b)` (or `vec3`), sums, `min`, `max`, `clamp`, `mix`, `sin`, `cos`, `abs` and `time` (0 to 1, again and again). `rgb(b, g, r)` swaps red and blue. It is a formula and
nothing more: it runs no code. `EntityShader.Problem(text)` says what is wrong with one.

## In the GD Editor

Duplicate an enemy and use its Entity material card; the picture beside it changes as the game will. Each page of an event can have a material of its own, a plain one included, which takes an inherited one
away; without "Override" it has its enemy's. The event command "Set enemy pixel material" changes it for a while, and opacity -1 puts the one before back.

## The behavior of another enemy

A variant can look like one enemy and act like another:

```csharp
var variant = new SpriteVariant((SpriteId)EnemyId.GreenSwordSoldier) { BehaviorType = (SpriteId)EnemyId.Stalfos };
variant.Spawn(Game.Link.X + 48, Game.Link.Y);    // a soldier that jumps back from the sword
```

`Base` stays what it looks like and where it is placed, `NativeType` is the enemy the game runs. What the other enemy can do comes with it: how it is hit, which weapons hurt it, its special moves. The
variant's own health, colors, look, traits and attack plan stay. Every ordinary enemy can look so; the behaviors to take are those of enemies that stand alone, not bosses or enemies made of parts
(`SpriteVariant.CanBorrowBehavior`). `GiveTo` works only on an actor that is of the right type already.
