# Puzzles and switches

Floor plates, switches only fire works, torches to light, blocks to push, and what happens once enough of it is done. Three things work together:

- a **puzzle** ([Puzzle](Puzzle)) belongs to a room: it asks for torches, plates, blocks or anything else, opens doors and stays solved;
- a **spot** ([SpotKind](SpotKind)) is a thing of your own that answers to Link, placed anywhere, as often as you like;
- a **blow** ([Blow](Blow)) is what strikes: a cut of the sword, an arrow in flight, a bomb going off.

## A puzzle of a room

```csharp
var puzzle = new Puzzle("mymod-two-torches", RoomId.Sanctuary) { Needs = 2, Remembers = true };
puzzle.Inputs.Add(PuzzleInput.Torch(10, 12));
puzzle.Inputs.Add(PuzzleInput.Torch(50, 12));
puzzle.Inputs.Add(PuzzleInput.BlockMoved(30, 30));
puzzle.OpensDoors.Add(0);
puzzle.Solved = p => Game.Link.Rupees += 20;
Game.World.Puzzles.Add(puzzle);
```

Places are tiles of the room, 8 pixels each, as the room has them at first: a block keeps its place's name wherever it is pushed.

| `PuzzleInput` | It counts while |
|---|---|
| `Torch(x, y)`, `Torch(x, y, burns: false)` | that torch burns, or is out |
| `Plate(x, y)` | Link or a block is on that floor plate of the game |
| `BlockMoved(x, y)` | that block is no longer where it stood |
| `BlockOn(x, y, toX, toY)` | that very block rests on a tile |
| `AnyBlockOn(toX, toY)` | any block rests on a tile |
| `EnemiesBeaten()` | the room's enemies are beaten |
| `IsSpotOn(spot)` | a spot of a mod is on |
| `When("in words", () => ...)` | your own code says so |

Some rooms have two levels, one over the other, and a plate, torch or block at the same place on each. Without more said, either one counts. A last argument names the level, 0 the upper
one and 1 the lower one: `Plate(20, 30, 1)`, `Torch(10, 12, true, 1)`, `BlockMoved(30, 30, 0)`, `BlockOn(30, 30, 30, 26, 0)`, `AnyBlockOn(30, 26, 1)`.

- `Needs`: how many are enough. Nothing: all of them; 1: any of them; 2: two of them.
- `Latches` of an input: once it was so it counts until Link leaves, even if the torch goes out.
- `Stays = false`: solved only while enough of them count, and undone otherwise (`Undone`).
- `Remembers`: it stays solved for good, in the player's game file. Another mod reads it with `Game.Scripts.SavedValues`, key `puzzle.SavedAs` ("Puzzle:" and the id).
- `Refuses`: a reason why it can't be solved yet, such as "the lamp is missing".
- `Solved` is the reward, given once. `ShownSolved` is called when Link comes back and it was solved before: show what changed, give nothing.
- `OpensDoors`: doors of the room, each by itself. Until then such a shutter stays shut and such a lock takes no key.
- `StartsCommonEvent`, `StartsEvent`: an event made in the Story Studio, a common one by name or one of the room's by its id.
- `Solve()` and `Reset()` do it by code.

## The things of a room, one by one

`Game.World.Rooms` tells what is in the room Link is in, each with an `Id` that stays the same from visit to visit:

```csharp
foreach (var block in Game.World.Rooms.Blocks)
    if (block.HasMoved && !block.IsMoving)
        context.Log($"{block.Id} is at {block.X}, {block.Y} now");
foreach (var torch in Game.World.Rooms.Torches)
    if (torch.Light()) break;       // one a frame: call it again for the next one
```

`Blocks` ([RoomBlockNow](RoomBlockNow)), `Torches` ([RoomTorchNow](RoomTorchNow)), `Plates` ([RoomPlateNow](RoomPlateNow)), `Doors` ([RoomDoorNow](RoomDoorNow)).

`Layer` is the level it is on, 0 the upper one and 1 the lower one. The `Id` of a thing on the lower one ends in `,1`, so two at the same place are never mixed up. `FindThing` gives a thing back
from its `Id`:

```csharp
if (Game.World.Rooms.FindThing("plate 12:20,30,1") is RoomPlateNow plate && plate.IsDown)
    context.Log("the lower plate is held down");
```

A door opens and shuts without the others:

```csharp
var door = Game.World.Rooms.Doors[0];
door.Open();            // a shutter slides up, a lock opens without a key
door.Shut();            // a shutter comes down
door.Release();         // the room's own rules decide again
```

`Game.Events.World.Unlocking` is raised as Link pushes against a lock: `args.Cancel = true` keeps it shut, and no key is used.

## A thing of your own

A kind of spot carries its own causes, conditions and effects, so each one placed works by itself:

```csharp
var crystal = context.AddSpot("frozen-switch", "Frozen switch");
crystal.Causes = SpotCause.Hit;
crystal.HitBy = BlowKind.AnyFire;
crystal.Remembers = SpotMemory.File;
crystal.Refuses = s => Game.Link.Magic < 16 ? "too little magic" : null;
crystal.TurnedOn = s => { if (s.Others.AllOn) Game.World.Rooms.OpenShutters(); };
crystal.Place(RoomId.Sanctuary, 200, 160, group: "gate");
crystal.Place(RoomId.Sanctuary, 296, 160, group: "gate");
crystal.Place(AreaId.Kakariko, 200, 300);
```

- **Causes** ([SpotCause](SpotCause)): Link, a block, an enemy or a companion on it (`Weight`: any of these), a blow, the A button, a torch.
- **`Mode`** ([SpotMode](SpotMode)): it stays on, is on only while held down, goes on and off in turn, or never stays on. `OffAfter`: off by itself after so many frames.
- **Looks:** `Picture` and `PictureOn`, or `Tiles` and `TilesOn` made of tiles of any place ([The world](The-World)).
- **Groups:** `s.Others`, or `Game.World.Spots.Group("gate")`: `On`, `AllOn`, `Has(2)`, and `Order` for a puzzle with a right order.

## What strikes

```csharp
Game.Events.World.Struck.Subscribe(e =>
{
    if (e.Blow.Is(BlowKind.Hammer) && e.Behavior == TileBehavior.DeepWater)
        context.Log("Splash!");
});
```

`Struck` comes once a blow for each tile of the ground, each sprite and each spot it touches, whether it did anything to it or not. All blows there are now: `Game.World.Blows`.
Also in `Game.Events.World`: `BlockPushed`, `BlockRested`, `Stepped`, `GroupChanged`, `PuzzleSolved`, `PuzzleUndone`.

## Events with commands

[Events](Events-with-Commands) start from more things too: `Hit` (with `HitBy`), `SteppedOff`, `BlockOn` and `EnemiesBeaten`. These run beside the game, so Link stays free.
`Game.Scripts.StartEvent(id)` starts any event of the map.

## Why did nothing happen?

`Game.World.Spots.Trace` keeps the last 200 things asked to start, spots, puzzles and events, each with the reason if it didn't: "not hit by Sword", "it is on already", or what your `Refuses` said.
`Game.World.Spots.LogsTrace = true` writes them to the mods' log, `Game.Events.World.Traced` gives each as it comes. `puzzle.Inputs` tells the same of a puzzle at any time:

```csharp
foreach (var puzzle in Game.World.Puzzles.Here)
    foreach (var input in puzzle.Inputs)
        context.Log(input.ToString());      // "torch 10,12 burns: no, it is out"
```

## Good to know

- The game itself keeps no more than one map event running beside another of the same id: hit twice, it starts once.
- Blocks, torches, plates and doors are those of the room Link is in, or of his part of a [joined room](Joined-Rooms).
- Ids of puzzles are in the game file: never change one once the mod is out.
