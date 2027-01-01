# What items do, from anything

The hammer drives in pegs, the fire rod lights torches, a bomb opens a cracked wall. A mod can have any of it done by anything: a companion, an enemy, a trap,
a weapon of its own, a spell. And it can have Link dash, spin or use an item, without the button and without having the item.

- [Tools](#tools): what an item does to the world, anywhere
- [Lift things and throw them](#lift-things-and-throw-them)
- [Gravestones](#gravestones)
- [Link's own actions](#links-own-actions)
- [A tool of your own](#a-tool-of-your-own)
- [On weapons and companions](#on-weapons-and-companions)
- [Change what others do](#change-what-others-do)

## Tools

A [Tool](Tool) is used at a place, and does what it can to all that is there. The game's are in `Game.Tools`:

```csharp
int x = Game.Link.X, y = Game.Link.Y;               // any place, in world pixels
Game.Tools.Hammer.Use(x, y);                        // within 6 pixels of there
Game.Tools.Bomb.Use(x, y, reach: 24);               // a wider one
Game.Tools.Fire.Use(new Box(x, y, 128, 128));       // everything in a box
Game.Tools.Shovel.UseAhead(Game.Link);              // in front of somebody
```

| Tool | What it does |
| --- | --- |
| `Sword` | cuts grass and bushes, breaks pots, turns crystal switches, hurts (2) |
| `Hammer` | the same, and drives in pegs; breaks frozen enemies, turns Terrorpins over |
| `Fire` | lights torches, burns enemies |
| `Ice` | puts torches out, freezes enemies |
| `Shovel` | digs up what is buried |
| `Bomb` | opens cracked walls, caves and floors, cuts plants, turns switches, hurts |
| `Dash` | bursts piles of rocks, opens cracked walls, shakes trees |
| `Gloves` | takes away bushes, rocks, big rocks and pots |
| `Boomerang`, `Hookshot` | stun enemies, turn switches, bring Link what lies there |
| `Powder` | lights torches, and does to enemies what the magic powder does |

It is the game's own code that does it: the peg puzzles are solved by it, a dark room gets lighter, what is hidden comes out, a wall stays open. No picture is
drawn: that is up to you ([Particles](Graphics), [Actors](Actors)).

The game cannot redraw everything in one frame, nor light two torches at once. What is left is done over the next frames by itself. `Use` returns a
[ToolUse](ToolUse) that tells what was done so far (`Done`), and when nothing is left (`IsOver`). Leaving the room or loading a state ends it.

`Finds` tells what there would be to do, without doing it:

```csharp
var near = new Box(Game.Link.X - 128, Game.Link.Y - 128, 256, 256);
bool pegsLeft = Game.Tools.Hammer.Finds(near).Any(h => h.Work == ToolWork.Pegs);
```

What was so already (a torch that burns, a peg driven in, earth dug up) is in `ToolUse.AlreadyDone`, to tell "nothing there" from "done before".

In a room with two floors a tool works on the floor of who uses it.

## Lift things and throw them

`Game.World.Lift` takes a bush, a rock, a big rock, a sign or a pot off the ground, from any distance and with no gloves. It stays in the air until you
throw it:

```csharp
var rock = Game.World.Lift(Game.Link.X + 40, Game.Link.Y);   // null: nothing to lift there
if (rock != null)
{
    rock.MoveTo(Game.Link.X, Game.Link.Y - 20, z: 24);       // every frame, as you like
    rock.Throw(40, 0);                                       // or ThrowAt(somebody), or Drop()
}
```

Thrown, it is the game's own again: it hurts enemies and breaks where it lands. `GiveToLink` puts it in his hands instead, when they are free. What was hidden
under it comes out as it is lifted. `CanLift` tells whether there is something.

`Game.Events.Player.Lifting` asks each time Link himself takes hold of something, so a mod can let him lift one heavy rock without the gloves:

```csharp
Game.Events.Player.Lifting.Subscribe(e =>
{
    if (e.Kind == Terrain.Rock && e.Needs == 1)   // 1: the Power Glove, 2: the Titan's Mitt
        e.CanLift = true;
});
```

## Gravestones

```csharp
foreach (var grave in Game.World.Graves.All)
    if (Game.World.Graves.Stands(grave.X, grave.Y) && Game.World.Graves.Push(grave.X, grave.Y))
        break;                                    // one moves at a time
```

The stone slides aside wherever Link is, without the dash some ask for, and the hole or the stairs under it open.

## Link's own actions

```csharp
Game.Link.Dash();                      // the way he faces, at once
Game.Link.Dash(Facing.Left, charge: 29);   // with the game's run on the spot first
Game.Link.StopDash();
Game.Link.SpinAttack();
Game.Link.SwingSword();
Game.Link.Use(ItemId.Hammer);          // whether he has it or not, at no cost
Game.Link.Use(ItemId.FireRod, free: false);   // only if he has it, for its magic
Game.Link.Dig();
```

They are the game's own actions, so all that belongs to them happens: the hammer hits pegs and enemies, the hookshot pulls him over. The item on Y stays there.
Each returns false when he cannot do it now (he is hurt, in the water, carrying something, a text is open); `Game.Link.CanAct` tells it before.

- A dash needs no button. It ends at a wall, when the player presses another way, or with `StopDash`.
- `SpinAttack` and `SwingSword` need a sword.
- The bottle, the cape and the Cane of Byrna cannot be used so.

For moves the game does not have, see [Moves for Link](Moves-for-Link).

## A tool of your own

```csharp
var stomp = context.AddTool("stomp", "Stomp");
stomp.Works = ToolWork.Pegs | ToolWork.Pots | ToolWork.CrackedWalls | ToolWork.Enemies;
stomp.Damage = 4;                              // or HitsAs = Weapon.Quake, or HitsAsHammer = true
stomp.Gives = Game.Statuses.Slowed;
stomp.Sound = SoundEffect.HammerPound;
stomp.CanDo = (use, hit) => hit.Work != ToolWork.CrackedWalls || Game.Items[ItemId.Hammer].Has;
stomp.Used = use => Game.Effects.Tremor();     // your own code, for what no ToolWork does
stomp.Did = (use, hit) => Game.Log.Write("Example", $"{hit.Work} at {hit.X}, {hit.Y}");

stomp.Use(Game.Link.X + 8, Game.Link.Y + 16, reach: 40, by: Game.Link);
```

`ToolWork` is a set: put together what you need. `by` is who uses it: he never hits himself, and enemies are pushed away from him.

`ToolWork.SuperBombWalls` opens what only a Super Bomb does in the game, the Pyramid's crack. None of the game's tools has it.

The game's tools can be changed the same way, for every mod's use of them: `Game.Tools.Fire.Works |= ToolWork.Grass`. The items in Link's hand stay as they are.

## On weapons and companions

A [weapon of your own](Weapons-of-Your-Own) does to the world what a tool does, wherever its strokes go. The stroke hits the enemies, not the tool:

```csharp
var maul = context.AddWeapon("maul", "Maul");
maul.Tool = Game.Tools.Hammer;                                                    // all its strokes drive in pegs
maul.Strokes.Add(WeaponStroke.Slam());
maul.Strokes.Add(new WeaponStroke(WeaponStroke.Thrust()) { Tool = Game.Tools.Fire });   // this one lights torches
```

The same for what a [companion](Companions) does, blow or shot:

```csharp
var bolt = CompanionAttack.Shoot();
bolt.Tool = Game.Tools.Fire;                   // a mage whose shots light torches
```

Or have one do it whenever you like: `Game.Tools.Fire.UseAhead(mage)`.

## Change what others do

| Event | When |
| --- | --- |
| `World.ToolUsing` | a mod is about to use a tool: change its `Works`, or cancel it |
| `World.ToolDid` | a tool did something to one thing |
| `World.PegPounded` | a peg was driven in, by Link's hammer or a tool |
| `World.TorchChanged` | a torch was lit or went out, by anything |

`Game.Tools.Find("SomeMod.stomp")` gives another mod's tool, to use it or change it.
