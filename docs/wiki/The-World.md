# The world

`Game.World` ([WorldRegistry](WorldRegistry)) is the place Link is in, and every place there is: the dungeon rooms,
the overworld's areas, the entrances, the dungeons, and the worlds mods add.

## Where Link is

```csharp
var world = Game.World;
if (world.IsPlaying)
{
    string where = world.IsIndoors ? $"room {world.Room}" : $"area {world.Area}";
    context.Log($"{world.Name}: {where}, dark world: {world.IsDarkWorld}");
}
Game.Events.World.RoomEntered.Subscribe(e => context.Log($"entered {e.Room.Name}"));
Game.Events.World.AreaEntered.Subscribe(e => context.Log($"entered {e.Area.Name}"));
Game.Events.World.DungeonEntered.Subscribe(e => context.Log($"in {e.Dungeon.Name}"));
```

`IsPlaying` is true while Link walks around: not on the title screen, not in a menu. Most mods check it before
drawing or changing things each frame.

## Rooms

Every room of the game has a name ([RoomId](RoomId)) and can be read and changed: its objects, doors, sprites, chests, pots, its look. A change shows
the next time the room loads.

```csharp
var house = Game.World.Rooms[RoomId.LinksHouse];
context.Log($"{house.Name}: {house.Sprites.Count} sprites, {house.Chests.Count} chests");

house.Change(room =>
{
    room.Sprites.Add(new RoomSprite(SpriteId.Cucco, 18, 20));       // a hen in Link's house
    room.Tag1 = RoomTag.ClearRoomToOpen;
});
house.Reset();                                                       // the game's room again
```

[RoomDefinition](RoomDefinition) is what a room is made of. Its content is made with constructors:
`new RoomObject(...)`, `new RoomDoor(...)`, `new RoomSprite(...)`, `new RoomChest(...)`, `new RoomSecret(...)`. The
catalogue of room objects is `docs/MODDING-ROOM-OBJECTS.md` in the repository.

### New rooms

Rooms come in banks, each a grid 16 rooms wide and 16 high. A mod takes a bank for its rooms (2 to 15, or 17 to
127) and asks for their ids with `NewId`: the same bank at every run, since the game file keeps what Link did in a
room by its id. The room right of one is `id + 1`, the room below `id + 16`.

```csharp
var cave = Game.World.Rooms.NewId(bank: 34);                 // the first room of bank 34
var plain = Game.World.Rooms[RoomId.KakarikoElderHouseWest].Definition;   // the look of a plain room of the game

var room = new RoomDefinition();
room.CopyLookFrom(plain);
room.Layout = RoomLayout.OneRoom;
room.Floor1 = 1;
room.Floor2 = 14;
room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.Normal));
room.Doors[2].Add(new RoomDoor(Facing.Down, 7, RoomDoorType.ExitToOverworld));
room.Objects[2].Add(RoomObject.Chest(31, 30));
room.Chests.Add(new RoomChest(ReceiptId.OneHundredRupees));
room.Sprites.Add(new RoomSprite(SpriteId.Stalfos, 12, 10));
Game.World.Rooms[cave].Set(room);
```

A room is 512 x 512 pixels. A bigger one joins several, played as one: `Game.World.Rooms.SetBigRoom`. Link walks from one to the next
with no transition, and each keeps what is its own: its keys, its doors, its switches, the enemies beaten there. `Game.World.Room` is the
one he is in, and `Game.Events.World.RoomChanged` tells each time he walks into another. A room that opens once cleared waits for the enemies of all of
them, unless its rules say otherwise. What each of them holds is read and changed with `Game.World.BigRoom`: see [Joined rooms](Joined-Rooms).

A room may be defined, or changed, at any time: the next time Link enters it, he finds it as it was last given. Its blocks and its lamps are
followed even while he is in the dungeon. For a room made again at each visit, `ForgetState` first: its chests are shut again, its
enemies back.

### One of the game's rooms, made again

A mod's room may be one of the game's: drawn another way, put elsewhere, joined with others. `StandsFor` says which one:

```csharp
var game = Game.World.Rooms[RoomId.KakarikoTavernAndInn];
var mine = Game.World.Rooms[Game.World.Rooms.NewId(bank: 34)];
mine.Set(game.Original);                    // to change as you like: walls, floor, neighbors
mine.StandsFor = game.Id;
```

Its chests are then the game's: opened in one, open in the other. The same goes for its keys, its doors, its pots, the enemies beaten there and the boss. `Game.World.Room`,
the events and the items' sources name the game's room, so a randomizer or a tracker works in it with nothing to change. `Game.World.LoadedRoom` is the mod's.
Keep its chests, its sprites and its first four doors in the order of the game's room.

To share only what mods put there, and none of the chests, keys, doors and saves, link it instead:

```csharp
Game.World.Rooms[(RoomId)0x240].ShowsWhatIsPutIn = RoomId.KakarikoTavernAndInn;
```

Tiles, looks, pictures, Tiled maps, spots and puzzles that any mod puts in that room are in yours too, at the same places. `StandsFor` does this by itself.

## Hidden traps

Falling floors, Wallmasters, cannon balls, Stalfos that rise around Link: the game keeps eight places for them, `Game.World.Traps`.

```csharp
// no Wallmaster, and an ambush in the middle of Eastern Palace's first room
Game.Events.World.RoomEntered.Subscribe(e =>
{
    foreach (var trap in Game.World.Traps.Where(t => t.Kind == TrapKind.Wallmasters))
        trap.Remove();
});
Game.World.Rooms[RoomId.EasternPalace1FEntrance].Change(d => d.Sprites.Add(RoomSprite.OfTrap(TrapKind.StalfosAmbush, 15, 12)));
```

## Entrances and exits

An entrance is a way into a room; an overworld door is a tile that takes it. An exit is where Link comes out.

```csharp
// into the new room by a door on Link's house area, and out again in front of it
var cave = Game.World.Rooms.NewId(bank: 34);
var entrance = Game.World.Entrances.Add(cave, 15, 26, music: MusicTrack.Cave);
Game.World.Entrances.AddOverworldDoor(AreaId.LinksHouse, 8, 22, entrance);
Game.World.Rooms[cave].Exit = Game.World.Exits.Add(AreaId.LinksHouse, 8, 24);

// a door of the game leading somewhere else
Game.World.Entrances[EntranceId.LinksHouseIntro].Room = RoomId.SahasrahlasHouse;
```

`AddLike` makes an entrance as an existing one (its music, its dungeon), into another room.

## The overworld

An area's tiles are 16 x 16 pixels; the game draws a changed tile and handles its collisions as its own.

```csharp
var area = Game.World.Areas[AreaId.LinksHouse];
area.SetTile(20, 30, OverworldTile.Grass);
area.AddSprite(24, 30, SpriteId.Cucco);
area.SetMusic(MusicTrack.Kakariko);
context.Log($"{area.Name}: {area.Biome}, large: {area.IsLarge}");
area.ResetTile(20, 30);
```

A mod's own picture can be a tile too, with what the tile does:

```csharp
var plank = context.LoadImage("Content/plank.png", 16, 16);
Game.World.Areas[AreaId.LinksHouse].SetPicture(22, 30, plank, behavior: TileBehavior.Floor);
```

### Tiles of another area

Each area shows the tiles with its own graphics and colors: the hedges, the signs and the houses of a village are something else in the
mountains. A tile can keep the look another area gives it, its water moving. Kakariko's weathervane in front of the castle:

```csharp
var castle = Game.World.Areas[AreaId.HyruleCastle];
var village = Game.World.Areas[AreaId.Kakariko];
for (int y = 0; y < 4; y++)
    for (int x = 0; x < 3; x++)
        castle.SetTile(18 + x, 27 + y, village.OriginalTile(31 + x, 24 + y), AreaId.Kakariko);
```

What Link meets there is the tile's own, as anywhere. `Game.World.Tiles.SetLook` gives a look to tiles that are there already, in the
game's world or in a mod's, and `null` takes it back.

### Any tiles anywhere

A `TileLook` is where a tile's drawing and its colors come from: an area, a room, or a tile set and a palette by number. The drawing may be one place's and the colors another's:

```csharp
var ice = TileLook.Of(RoomId.IcePalace1FEntrance);
var lake = TileLook.Of(AreaId.LakeHylia);
var iceColors = TileLook.Here.WithColorsOf(ice);        // the place's own tiles in the Ice Palace's colors
var byNumber = TileLook.Dungeon(tileSet: 10, palette: 3, mainSet: 7);
var night = ice.WithColors(c => Recolor.Rgb(Recolor.Red(c) / 2, Recolor.Green(c) / 2, Recolor.Blue(c)));    // your own
```

A part of a room, or of the overworld, gets a look with one call. `null` takes it back:

```csharp
var tiles = Game.World.Tiles;
var iceColors = TileLook.Here.WithColorsOf(TileLook.Of(RoomId.IcePalace1FEntrance));
tiles.SetLookInRoom(RoomId.Sanctuary, x: 0, y: 0, width: 256, height: 512, iceColors);      // pixels of the room
tiles.SetLook(null, Game.Link.X, Game.Link.Y, 160, 96, iceColors);                                             // world pixels, outdoors
```

Single pieces of a room take one too: a chest, a pot, a door, a pushable block, a torch, the floors, the walls.

```csharp
var ice = TileLook.Of(RoomId.IcePalace1FEntrance);
var room = new RoomDefinition { Layout = RoomLayout.OneRoom, Floor1 = 0, Floor1Look = TileLook.Of(RoomId.Sanctuary), LayoutLook = ice };
room.Objects[0].Add(RoomObject.Pot(20, 24) with { Look = TileLook.Here.WithColorsOf(ice) });
room.Blocks.Add(new RoomBlock(26, 24) { Look = ice });
room.Torches.Add(new RoomTorch(32, 20) { Look = ice });
```

A `TilePatch` is a piece of ground made of such tiles, cut out of an area or a room, or laid tile by tile. It goes anywhere:

```csharp
var tiles = Game.World.Tiles;
var pond = TilePatch.OfArea(AreaId.LakeHylia, x: 18, y: 15, width: 14, height: 13);      // map tiles, 16 pixels each
tiles.SetPatchInRoom(RoomId.Sanctuary, 64, 208, pond);

var hall = TilePatch.OfRoom(RoomId.Sanctuary, x: 21, y: 10, width: 23, height: 24);      // tiles of 8 pixels
tiles.SetPatch(null, Game.Link.X, Game.Link.Y, hall);
```

- The ground does what the tiles do where they come from: the pond is deep, the hall's walls stop Link. `behaves: false` leaves the ground as it was. In a room this holds from the next time Link enters.
- Bushes, grass, rocks, signs, pegs and pots in a patch stay what they are, in a room as outdoors: Link cuts, lifts and throws them, and they are back when he comes again.
- A chest, a pushable block or a torch cut out this way is only a picture. To bring a piece of a room with all of them real, use `Bring`, below.
- What moves in the game, water and the like, moves in a patch as well. Fades and colors that mods give the scenery reach it too.
- A palette is made for certain tiles. With another place's colors, a few of them may come out odd: `look.Sheet(palette)` draws all 512 tiles of a look, to see beforehand.
- `look.ToString()` and `TileLook.Parse` keep a look as text ("dungeon 0a 03 07", "area 35"), for a mod's own files.

A part of one room goes into another with everything in it: its chests with what they hold, its torches, blocks and pots work, and keep their look.

```csharp
Game.World.Rooms[RoomId.Sanctuary].Bring(RoomId.IcePalace1FEntrance, x: 20, y: 20, width: 16, height: 12, toX: 24, toY: 40);      // tiles of 8 pixels
```

A room keeps six chests at the most.

Any tiles can be made such a thing, and hide something:

```csharp
var patch = new TilePatch(TileLook.Of(AreaId.Kakariko), 2, 2).Lay(0, 0, OverworldTile.Bush);
patch.Hide(0, 0, RoomSecretKind.Heart);
var crate = TilePatch.OfPicture(ModImage.Load(context.PathOf("Content/crate.png")));      // 16 x 16, drawn by you
crate.SetLoose(0, 0, LooseKind.Pot);                                                      // lifted and broken as a pot
```

### Changing a tile, or making a new one

```csharp
var tiles = Game.World.Tiles;

// everywhere: every bush of the game in the Dark World's colors
tiles.SetTile(OverworldTile.Bush, TilePatch.OfTile(AreaId.Pyramid, OverworldTile.Bush));

// in every room with this tile set: one tile in other colors, its picture as it is
var look = TileLook.Of(RoomId.Sanctuary);
int word = Game.Graphics.RoomDrawing(RoomId.Sanctuary).TileAt(24, 30);
tiles.SetTileInRooms(Game.World.Rooms[RoomId.Sanctuary].Definition.TileSet, word & 0x3ff, look.WithTileColors(word, c => c ^ 0x00202020));

// a copy, to change while the first stays as it is
var pixels = look.TilePicture(word).GetPixels();
pixels[27] = Recolor.Rgb(224, 32, 32);
var mine = look.WithTile(TileLook.FirstFreeTile, new ModImage(8, 8, pixels), TileBehavior.Floor);
var patch = new TilePatch(mine, 1, 1);
patch[0, 0] = TileLook.FirstFreeTile;

// tiles all your own, of any size and in any colors; with several frames they move
var flowers = TilePatch.OfPicture(ModImage.Load(context.PathOf("Content/flowers.png"), 16, 16), frameTime: 14);
```

- `SetTile` changes a map tile everywhere, or in one `area`. To change only some places, put a patch there. `null` gives the game's tile back.
- A look has 512 numbers free for new tiles, from `TileLook.FirstFreeTile`. `OfPicture` numbers them by itself.
- See-through pixels show the ground behind.
- There is no limit to the palettes on one screen: every tile may have a look of its own.

`Game.World.Tiles.BehaviorAt(x, y)` says what the tile at a world pixel does, the game's or a mod's, and `ShownAt(x, y)` what it shows.
`Game.World.Tiles.Recolor` gives the game's own tiles other colors: see [Graphics](Graphics#the-scenery-in-other-colors).

## Breaking grass, bushes and pots

A mod's attack breaks them as Link's sword does, at a place or everywhere a box touches (world pixels):

```csharp
if (Game.World.Break(Game.Link.X + 8, Game.Link.Y - 8) == Terrain.Bush)      // null: nothing to break there
    context.Log("one bush less");

int broken = Game.World.Break(new Box(Game.Link.X - 24, Game.Link.Y - 16, 64, 64));    // a blast around Link
```

The pieces fly, the sound plays and what was hidden there comes out: rupees, hearts, a hole, a switch.

- An actor breaks what its own body touches with `actor.BreakTerrain()`, called each frame: see
  [a shot of your own](New-Enemies-and-Bosses).
- `Game.World.BreakableAt(x, y)` only looks.
- `rocks: true` breaks the small rocks too, which the game leaves to the gloves.
- In a room with two floors, `floor` is the attack's: 0 the upper one, 1 the lower. Left out, it is Link's.
- A frame breaks ten bushes or seven pots at most, so a wide blast is called for a few frames in a row.
- `Game.Events.World.TerrainBroken` tells what breaks and where, whoever breaks it.

## Dungeons

```csharp
var palace = Game.World.Dungeons[DungeonId.EasternPalace];
palace.HasBigKey = true;
palace.HasMap = true;
context.Log($"{palace.Name}: {palace.Keys} keys, prize {palace.Prize}");
```

Once its boss is beaten, a dungeon can leave any item at all instead of its pendant or its crystal:

```csharp
bool taken = false;    // (kept in your mod's own data of the game file)
Game.World.Dungeons[DungeonId.EasternPalace].OwnPrize =
    new OwnPrize(ReceiptId.Hookshot, () => taken) { Touched = () => taken = true };
```

The item falls where the prize does. Link lifts it with the fanfare, the dungeon counts as finished, and he walks out as usual.
`Picture` shows another image for it. `null` gives the dungeon its own prize back.

A dungeon of a mod's own is made with `context.CreateDungeon`: its name, its rooms by floor, its boss room.

```csharp
var hollow = context.CreateDungeon("Hollow");
hollow.Name = "The Hollow";
var bossRoom = Game.World.Rooms.NewId(bank: 34);
hollow.AddRoom(bossRoom + 16, floor: -1);
hollow.AddRoom(bossRoom, floor: -1);
hollow.BossRoom = bossRoom;
```

`Map` ([DungeonMap](DungeonMap)) is a dungeon's map as objects, the game's and a mod's alike: its floors from the highest, the
rooms on each with their column, their row and the quarters of a room they have, what Link has seen of them, and the boss's room.
A map of a mod's own is drawn from it, and nothing has to be read in the game's tables.

```csharp
var map = Game.World.Dungeons[DungeonId.EasternPalace].Map;
foreach (var floor in map.Floors)
    foreach (var room in floor.Rooms)
        context.Log($"{floor.Name}, column {room.Column}, row {room.Row}: {room.Id}, seen {room.Seen}, has {room.Quarters}");
context.Log($"the boss is in {map.BossRoom}, beaten: {map.IsBossBeaten}");
```

- `Map.Find(roomId)` is the place that shows a room: three small rooms of the game are shown by the room next to them.
- `Shown` is what the game's own map would show now: what was seen, and all of it once the dungeon's map is found.
- `floor.Picture()` is the floor as the game draws it, 80 x 80 pixels. The game has none for a mod's dungeon.

## Worlds of your own

A [ModWorld](ModWorld) is a whole overworld of the mod's: a grid of 8 x 8 cells of 512 pixels, laid out as the
Light World. Each area starts as a copy of an area of the game, then is changed.

```csharp
var meadow = context.CreateWorld("Meadow");
meadow.Name = "Meadow";
WorldCell cell = AreaId.LinksHouse;                      // its place in the grid: the house area's
meadow.CopyArea(cell, AreaId.LinksHouse);
meadow.SetMusic(cell, MusicTrack.LightWorld);
meadow.SetTiles(cell, 8, 21, new int[,] { { 0x0DD, 0x0DD }, { 0x0DF, 0x0E0 } });

// every new game file begins there
Game.Story.NewFile.StartOutdoors(meadow, cell, 10, 25);
```

Doors and exits of a mod's world are added on the world itself (`meadow.AddDoor`, `meadow.AddExit`). The flute, the
mirror and the whirlpools lead back to the game's world. `Game.World.ModWorld` is the mod's world Link is in, or
null in the game's own.

## Worlds made in the GD Editor

`Game.World.Project` is the world of the game data played: the maps, and the rooms of the dungeons, houses and caves,
made in the [GD Editor](GD-Editor). A mod finds them by name, and puts its own creatures there.

```csharp
// slime: a sprite type of the mod's own, registered
private static void PutInTheProject(ModSpriteType slime)
{
    var hollow = Game.World.Project.Map("Misty Hollow");      // null: the game data played has no such map
    hollow?.AddSprite(20, 12, slime);                         // on a tile of the map, each time Link comes

    var hall = Game.World.Project.Place("Ember Den")?.Room("Hall");
    hall?.AddSprite(15, 14, slime);
}
```

- How to make a sprite type: [New enemies and bosses](New-Enemies-and-Bosses).
- `Maps`, `Places` and `Rooms` list them; each list is empty when the game is played without worlds of its own.
- A name is asked for as it is written in the editor, capital letters or not. When two rooms have the same name, ask the place for its own.
- `CurrentMap` and `CurrentRoom` are where Link is, null in the game's own places.
- They can be asked for as soon as the mod loads. What is put there shows the next time Link comes in.
- `map.World` and `room.Room` are the same [ModWorld](ModWorld) and [Room](Room) as anywhere else, once the game has started.

## Time, weather, biomes

`Game.Time` (the hour, the days, the seasons, the moon, the night) and `Game.Weather` are shared by all mods. One
mod drives them, the others read them; with no such mod it is 8:00 on the first day of spring under a clear sky.

```csharp
Game.Events.Time.HourChanged.Subscribe(e => context.Log($"{(int)Game.Time.Hour}:00, night: {Game.Time.IsNight}"));
Game.Events.Weather.Changed.Subscribe(e => context.Log($"{e.Previous} -> {e.Current}"));
if (Game.World.Biome == Biome.Forest && Game.Weather.Here == WeatherKind.Rain)
    context.Log("rain in the woods");
```

## Good to know

- Rooms and areas changed show the next time the place loads.
- In a room: 64 pots, blocks and torches at most, together (the game's own rooms have up to 16).
- A world bigger than 8 x 8 cells is several worlds joined by their edges.
- Lights of the world are in [Graphics](Graphics); the story's starting points in
  [Story and cutscenes](Story-and-Cutscenes).
