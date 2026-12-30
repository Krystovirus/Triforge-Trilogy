# Graphics

A mod draws its own pictures, in any colors and any number, and can read, replace and put back every graphic of
the game. Everything is under `Game.Graphics` ([GraphicsRegistry](GraphicsRegistry)).

## Your pictures

A [ModImage](ModImage) is a picture cut in frames of one size: a PNG of the mod's `Content` folder, or pixels made
in code.

```csharp
var coin = context.LoadImage("Content/coin.png", 16, 16);          // frames of 16 x 16, left to right, top to bottom
var red = new ModImage(8, 8, Enumerable.Repeat(0xFF0000FFu, 64).ToArray());   // 8 x 8, colors as 0xAABBGGRR
var grey = coin.Recolor(c => c & 0xFF808080);
var left = coin.Crop(0, 0, 8, 16);
```

## Drawing

What a mod draws lasts one frame: draw each frame, from `Game.Events.Frame.Ended` or from a sprite type's `Draw`.

```csharp
var coin = context.LoadImage("Content/coin.png", 16, 16);
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (!Game.World.IsPlaying) return;
    int frame = (int)(e.Frame / 6 % coin.FrameCount);
    Game.Graphics.DrawWorld(coin, frame, Game.Link.X, Game.Link.Y - 20);   // in the world: it scrolls with it
    Game.Graphics.DrawScreen(coin, 0, 8, 8);                               // on the screen: it stays there
    if (Game.Graphics.IsHudShown)
        Game.Graphics.DrawHud(coin, 0, 120, 20);                           // with the game's HUD
});
```

| Method | Where it draws |
|---|---|
| `DrawWorld` | At a world position, among the game's sprites. `priority` puts it under or over them. |
| `DrawWorld`, `DrawScreen` with a `PictureStyle` | The same see-through, turned, resized or as light: see [below](#see-through-turned-resized). |
| `DrawWorldStanding` | The same, sorted as something standing on the ground: Link walks behind it and in front of it. |
| `DrawWorldInFront` | At a world position, over everything of the world. |
| `DrawScreen`, `DrawScreenInFront` | At a screen position. |
| `DrawHud` | With the game's HUD, hidden when it is. |
| `DrawBackdrop`, `DrawBackdropTiled`, `DrawBackdropWorld`, `DrawBackdropStill` | Behind the game's picture. |
| `DrawWindowInFront` | A window in the room onto a picture that stays still. |
| `DrawShadow` | The game's small shadow, at a world position. |

## See-through, turned, resized

`DrawWorld` and `DrawScreen` take a [PictureStyle](PictureStyle) in place of a priority:

```csharp
var ghost = context.LoadImage("Content/ghost.png");
var style = new PictureStyle();
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (!Game.World.IsPlaying) return;
    double time = e.Frame / 60.0;
    style.Opacity = 0.5 + 0.2 * Math.Sin(time * 2);      // half seen, more and less
    style.Angle = 10 * Math.Sin(time * 3);               // it sways (degrees, clockwise)
    style.Scale = 2;                                     // twice its size
    Game.Graphics.DrawWorld(ghost, 0, Game.Link.X, Game.Link.Y - 40, style);
});
```

| Property | What it does |
|---|---|
| `Opacity` | 1 as it is, 0.5 half seen, 0 not at all. |
| `Adds` | Its colors are added to what is under it, as light: a flame, a spark, magic. |
| `Angle`, `Scale`, `ScaleX`, `ScaleY` | Turned and resized around its middle, or around `PivotX`, `PivotY` (pixels from its top left corner). |
| `FootY` | Where it stands, in pixels under the place it is drawn at. What stands lower is in front. For a thing in the air: the ground under it. |
| `Stands` | It stands among Link and the enemies too, not only among the pictures of mods. |
| `Blended` | The rain, the mist and a dark room's darkness cover it, as they do Link. Without it, it keeps its own colors under them. |
| `Tint` | Its colors multiplied by this one: one white picture gives sparks of every color. |
| `Priority`, `InFront`, `FlipX`, `FlipY`, `Flash` | As for the other ways of drawing. |

- With a style, a PNG's half-transparent pixels are half seen: soft edges, a glow. Without one, a pixel is drawn or not.
- The place given is that of the picture's top left corner as it is, before it is turned or resized.
- The pixels stay the game's: what is turned or resized is made of the same squares as the rest of the picture.
- The dark of a dungeon and the game's rain do not darken these pictures, nor any other a mod draws: a spark shines there, and
  so does smoke, unless its `Tint` or its `Opacity` says less.

## Particles

Smoke, sparks, leaves, dust, magic: a [ParticleSystem](ParticleSystem) makes many small pictures that appear, move, change and go by
themselves. Make one of each kind when the mod loads, set it, and it runs.

```csharp
var smoke = Game.Graphics.AddParticles(context.LoadImage("Content/puff.png"));
smoke.X = 660; smoke.Y = 2136;                           // where they appear: a chimney in Kakariko (world pixels)
smoke.Rate = 7;                                          // so many a second
smoke.Life = 3; smoke.Speed = 14;                        // seconds; pixels a second
smoke.Direction = 270; smoke.Spread = 25;                // up, a little to each side
smoke.PullX = 5;                                         // a light wind
smoke.StartOpacity = 0.7; smoke.EndOpacity = 0;
smoke.StartScale = 0.5; smoke.EndScale = 2;
smoke.AnyAngle = true; smoke.Priority = 3;
```

For a burst, leave `Rate` at 0 and call `Emit(20)`, or `Emit(20, x, y)` for another place. `Width` and `Height` spread them over a
box, `OnScreen` keeps them on the screen, `Adds` makes them light, and `PlaysFrames` plays the picture's frames over their life.

`Appearing` and `Moving` are called with each [Particle](Particle), to move it any other way:

```csharp
var leaves = Game.Graphics.AddParticles(context.LoadImage("Content/leaves.png", 8, 8));
leaves.Moving = p => p.SpeedX += Math.Cos((p.Age + p.Luck * 6) * 2.4);    // each sways in its own time
```

They stand still behind the game's menus and go when Link enters or leaves a building. There are 300 at most in a system unless `Max`
says more: a cloud over all the screen takes time to draw, a few chimneys hardly any.

## The look of an actor

A [Look](Look) is a picture drawn in place of the game's, on a type or on one actor. The game still makes it act,
touch and hurt.

```csharp
var slime = context.LoadImage("Content/slime.png", 16, 16);
Game.Enemies[EnemyId.Octorok].Look = new Look(slime) { FrameTime = 10, MirrorWhenFacingLeft = true };
Game.Ancillas[AncillaId.Arrow].Look = new Look(context.LoadImage("Content/dart.png", 8, 8));
Game.Enemies[EnemyId.Octorok].Look = null;       // the game's own again
```

A [Recolor](Recolor) keeps the game's picture and changes its colors, or the squares it is made of ([GamePiece](GamePiece)): one moved, one
turned, one left out. A look written by the mod does the same with `Game.Graphics.DrawGamePicture(piece => ...)`.

```csharp
Game.Ancillas[AncillaId.Arrow].Look = new Recolor(c => Recolor.Blue(c) > Recolor.Red(c) + 40 ? 0xFFF8D8A8 : c);
Game.Bosses[BossId.Agahnim].Look = new Recolor(c => c) { Piece = piece => piece.Tile == 0x6C ? null : piece };   // without his shadow
```

## The game's sprites, by name

A bird, a bee, a soldier drawn by a mod anywhere, made by the game's own code from the player's data. No sheet,
tile or palette number in the mod: it works with every version of the game. Ask for them between two frames of
the game (an event, a mod's update), never in `Load`.

```csharp
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (!Game.World.IsPlaying) return;
    var bird = Game.Sprites[SpriteId.LostWoodsBird].Pictures;
    bird.Frame(1).Draw(Game.Link.X + 24, Game.Link.Y, z: 12, flipX: true);   // 12 pixels above the ground
});
```

`Frame(n).SpriteChars(tile, size, palette)` gives any other square of the graphics the picture was made from: a boss's arm, a flame, to be put
together by the mod at places of its own.

## The scenery in other colors

A palette's color changes everything that uses it. `Game.World.Tiles` gives other colors to the tiles a mod chooses, and to nothing else:
the player's own graphics are drawn, animated as they are, in any of the 32768 colors the game can show, whatever is in their palette.

```csharp
// every bush red, the grass around it as it is
var bushes = Game.World.Tiles.Recolor(
    c => Recolor.Green(c) > Recolor.Red(c) && Recolor.Green(c) < 140 ? Recolor.Rgb(Recolor.Green(c) + 60, Recolor.Red(c), 40) : c,   // (the grass is brighter)
    t => t.MapTile == OverworldTile.Bush);

// an area in autumn; a corner of a room in blue
Game.World.Tiles.Recolor(c => Recolor.Rgb(Recolor.Green(c), Recolor.Green(c) / 2, 20), t => t.Area == AreaId.LinksHouse);
Game.World.Tiles.RecolorInRoom(RoomId.EasternPalace1FEntrance, 0, 0, 128, 128, c => Recolor.Rgb(0, 0, Recolor.Red(c)));

bushes.On = false;       // the game's again; Remove() takes it away for good
```

| Method | What it changes |
|---|---|
| `Recolor(color, where)` | Each tile `where` says yes to ([ShownTile](ShownTile): its place, area, room, map tile, graphics, palette). |
| `RecolorOutdoors(world, x, y, width, height, color)` | A rectangle of a world, to the pixel. |
| `RecolorInRoom(room, x, y, width, height, color)` | A rectangle of a room, to the pixel. |
| `RecolorTiles(paint, where)` | Each pixel by itself: `paint` sets those it wants. |

- `color` is asked once for each color and its answer kept. When it would answer something else, call `Refresh()`.
- `where` is asked for each tile of each picture, about two thousand times: keep it short.
- The colors a mod sees are those before the game's fades (a door, a hole), and its answers fade as the game's do.
- Several changes of one tile follow each other, in the order they were made.
- The fog, the rain and the canopy over the land are left alone unless `Overlays` is set.
- Through the transparent pixels of a tile outdoors the plain ground is seen (the grass around a tree): `Recolor` changes it as any
  other color, `RecolorTiles` with `ShownTile.Behind`.
- The world map keeps the game's colors.

`RecolorTiles` works with the pixels' numbers in their palette too, when the colors do not tell enough:

```csharp
// where the palette of a tile's picture holds its color 5, its color 6 instead
Game.World.Tiles.RecolorTiles(t =>
{
    for (int y = 0; y < ShownTile.Size; y++)
        for (int x = 0; x < ShownTile.Size; x++)
            if (t.NumberAt(x, y) == 5)
                t[x, y] = t.PaletteColor(6);
}, t => t.Palette == 2);
```

To read the scenery without changing it, ask for a tile: its colors now, what it shows, where it comes from.

```csharp
if (Game.World.Tiles.ShownAt(Game.Link.X + 8, Game.Link.Y + 12) is { } under)
    context.Log($"Link stands on {under}, its first pixel is {under[0, 0]:x8}");
```

## A room as a picture

`Game.Graphics.RoomDrawing` ([RoomDrawing](RoomDrawing)) draws a room with the game's own code, whatever is on the screen: a room of the game,
or a definition the mod made or changed. It gives the whole room or a part as a picture, one layer alone, each tile and what it does. It is
made between two frames of the game, and can then be read on another thread.

```csharp
var drawing = Game.Graphics.RoomDrawing(RoomId.EasternPalace1FEntrance);
ModImage hall = drawing.Picture(0, 32, 64, 32);                       // the lower half, 512 x 256 pixels
bool wall = drawing.BehaviorAt(12, 40) == TileBehavior.Solid;
```

## The game's graphics

The tile sheets of the sprites and the scenery, the palettes, the colors on the screen, the font, the buttons'
pictures: each can be read, replaced and reset. The sheets and the palettes have names
([SpriteSheetId](SpriteSheetId), [BackgroundSheetId](BackgroundSheetId), [PaletteId](PaletteId)).

```csharp
var sheet = Game.Graphics.SpriteSheets[SpriteSheetId.Moldorm];
ModImage picture = sheet.Picture();                                   // in greys, or in the colors given
context.Log($"{sheet.Name}: {picture.Width} x {picture.Height}, {sheet.Bits} bits");

Game.Graphics.Palettes[PaletteId.MainSprites][3] = Colors.Rgb(255, 0, 0);
Game.Graphics.ScreenColors[0] = Colors.Rgb(0, 0, 64);                 // on the screen at once
Game.Graphics.Palettes[PaletteId.MainSprites].Reset();
```

Sheets and palettes changed show the next time a place loads (a room, an area). The words drawn as pictures (the
item names of the menu, PENDANTS, CRYSTALS) are in the sprite sheets 0x67 to 0x6B.

## Link's look

`Game.Graphics.Link` ([LinkGraphics](LinkGraphics)) takes the community's `.zspr` files, or recolors.

```csharp
Game.Graphics.Link.Load(context.PathOf("Content/hero.zspr"));
Game.Graphics.Link.SetGloveColors(Colors.Rgb(200, 160, 40), null);
Game.Graphics.Link.Reset();
```

A `.zspr` holding the original game's sheet is the original game's data: never put one in a mod
([Rules and limits](Rules-and-Limits)).

### Drawn whole, in any size

`Game.Link.Body` shows one whole picture for each pose. There is no head apart from a body, the cells are as tall as you like, and a pose has as many frames as you like.

```csharp
Game.Link.Body = context.LoadLinkBody("Content/hero.aseprite");
```

**From Aseprite:** every tag is a pose, named in words, and each frame is shown as long as it is in Aseprite. Save the drawing while the game runs and Link changes at once.

| Tag | When it is shown |
|---|---|
| `standing down`, `walking left` | that pose, facing there; without a direction: all four |
| `running right` | with the Pegasus Boots |
| `walking shield down`, `walking no shield down` | with a shield, without one |
| `swinging sword up game` | `game`: the frames keep step with the game's own swing, however many there are |

The names are those of [BodyPose](BodyPose) in words (`holding up one hand`, `falling into hole`), with `standing` and `running` added. A pose you haven't drawn stays the game's, so you can start with walking.
A slice named `feet` tells where the ground under him is. Without it, that is the bottom of the drawing.

**From a PNG:** a `.json` file beside it tells which cells are which pose.

```json
{
  "image": "hero.png", "width": 32, "height": 48, "footX": 16, "footY": 44,
  "pictures": [
    { "pose": "standing down", "cells": 0 },
    { "pose": "walking down", "cells": "1-8", "times": 4 },
    { "pose": "swinging sword down", "cells": [9, 10, 11], "hides": "Held" }
  ]
}
```

`times` is in frames of the game, 60 a second: one number, or one for each cell. Without it the pictures keep step with the game's. `hides` leaves out the game's sword (`Held`) or `Shield`, for pictures that have
their own. `mails` names other pictures for the blue and the red mail: `{ "Blue": "hero-blue.png" }`.

**A sheet to start from:** `LinkBody.SaveTemplate("link.png")` writes every pose of Link's put together, a row for each, with its name before it, and the `.json` file that goes with it. Paint over it and load it.
It holds the original game's Link, so never put it in a mod as it is ([Rules and limits](Rules-and-Limits)).

**In code:** a [LinkBody](LinkBody) with [PosePictures](PosePictures), which can also ask for anything else (`When`).

### A part of him

`Game.Link.BodyPicture` is the same frame by frame: a function that gives the body to draw. His sword and his shield stay the game's, before or behind it as they should be. It is asked once a frame, with what the game shows:

```csharp
var walk = new ActorPicture(ModImage.Load("Content/walk.png"), OffsetX: -4, OffsetY: -8);
Game.Link.BodyPicture = shown => shown.Pose == BodyPose.Walking ? walk : null;     // null: the game's body
```

`shown.Pose` tells walking from swimming or a swing, `shown.Step` which picture of it, `shown.Facing` where he looks.

`Game.Link.HiddenParts` leaves out some of him and draws nothing instead: `LinkParts.Shield` is a shield nobody sees, and it still blocks. With `LinkParts.Body` in it there is no body at all,
`BodyPicture`'s neither.

## Sky, colors and light

`Game.Graphics.Sky` and `Game.Graphics.Grade` change the whole picture of the game, never the HUD or the text box.
They stay as set until changed.

```csharp
var sky = Game.Graphics.Sky;
sky.CloudCover = 0.9f;                          // 0 clear, 1 overcast
sky.SetFall(Precipitation.Rain, 0.6f);
sky.Flash();                                    // lightning

var grade = Game.Graphics.Grade;
grade.Darkness = 0.7f;                          // the night, with a light around Link
grade.LightRadius = 56;
grade.Saturation = 0.8f;
grade.Fog = 0.3f;
```

Lights placed in the world light the night around them ([LightRegistry](LightRegistry)):

```csharp
var lamp = Game.World.Lights.Outdoors(1200, 900, 44, LightColor.Lantern, flicker: 0.4f);
Game.Events.Frame.Ended.Subscribe(e => lamp.On = Game.Time.IsNight);
Game.World.Lights.GameFires = true;             // the game's own fires light the night too
```

The daylight that comes into the houses by their windows (the HD effects *Lights* and *Room ambience*) can follow a mod's sun:

```csharp
var windows = Game.Graphics.HouseWindows;
windows.Color = new LightColor(1.2f, 0.85f, 0.6f);   // a low sun
windows.Lean = -40;                             // degrees, from straight into the room
windows.Strength = 0.6f;                        // 0 none, 1 full day; null: as the hour says
windows.Share = w => w.Wall == Facing.Left ? 1 : 0.3f;   // most of it by the windows of the west
```

`Sky.Reset()`, `Grade.Reset()` and `HouseWindows.Reset()` give the engine's own back.

## Beside the HUD

On a wide screen the HUD stands in the middle. `DrawBesideHud` counts from the HUD's left edge, so an `x` below 0 is left of it and one from 256 on right of it.
`HudSide` is how many pixels there are on each side: 0 on a narrow screen.

```csharp
ModImage badge = ModImage.Load("Content/badge.png");
if (Game.Graphics.HudSide >= 24)
    Game.Graphics.DrawBesideHud(badge, 0, -20, 20);
```

## Reading the picture

`ReadGamePicture` is the game's own picture of the frame before, `ReadWindow` the finished window with the lights and the HD effects in it. It comes a moment later:

```csharp
uint sky = Game.Graphics.ReadGamePicture().Average(0, 0, 64, 32);
Game.Graphics.ReadWindow(copy => { using var to = File.Create("photo.png"); copy.SavePng(to); });
```

Reading a whole window takes time. Do it now and then, not every frame.

## Good to know

- Colors are RGBA as `0xAABBGGRR`; [Colors](Colors) converts from red, green, blue and from the game's 15-bit
  colors.
- To work on the finished picture itself, pixel by pixel, a mod adds [shaders](Shaders).
- Never ship graphics taken out of the game: make them at run time from the game the player has.
