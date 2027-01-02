# GD Editor: Maps

How to change a map in the [GD Editor](GD-Editor): its tiles on two layers, your own maps and tilesets, dungeon
rooms, and the doors between them. The third layer, the events, has its own page: [Events](GD-Editor-Events).

To draw a landscape without choosing tiles one by one, or to have a village or a whole world made for you, see
[Paint, Build, Generate](GD-Editor-Paint-and-Generate).

## The kinds of maps

| Kind | What it is |
|---|---|
| Area | A place of the game's overworld (Light World, Dark World, special areas), made of tiles of 16 × 16 pixels. An area is one screen, or a large one of 2 × 2 screens |
| Map of your own | A map of tiles made in a project, of any size from 16 × 15 to 256 × 256 tiles |
| Room | An indoor place: a dungeon's room, a house, a cave. A room is not painted tile by tile: it is built from pieces (walls, floors, stairs) |

## The three layers

A map is edited one layer at a time. The layer chosen decides what the chipset shows and what the mouse does.

| Layer | Key | What it holds |
|---|---|---|
| **Lower layer** | F5 or 1 | The ground, painted with the chipset's tiles |
| **Upper layer** | F6 or 2 | Tiles drawn over Link: a tree top, a roof, an arch |
| **Events** | F7 or 3 | Doors, people, enemies, chests, secrets, events with commands |

The events stay visible, faint, on the two tile layers (**View › Events on the tile layers**, H).

## Painting

### The chipset

On a tile layer the chipset is the library under the map, **Stamp assets**, as wide as the window. Drag its upper edge to give it
more or less room (a double click: its usual height). **Jump to assets** goes to a family; scroll sideways for the others. It shows
the tiles of the map's look, in this order: your own tileset if the map has one,
the game's objects whole (trees, houses, rocks, sorted by kind), then every tile by what it does. **My objects**
holds the blocks you kept with **Edit › Keep the tiles chosen as my object...**. A search field filters by name
("tree", "door", "chest"). The brush's settings are in the bar over the map.

**All-game tile library…**, in that bar, shows the tiles and the whole objects of every place of the game, page by page, with a search.
What you choose there keeps its own picture on your map.

**Tiles: Vanilla** or **Expanded**, over the map, says whether you draw with the game's own tiles only: see
[Vanilla, Native+ or Expanded](GD-Editor-Paint-and-Generate#vanilla-native-or-expanded).

A click on a tile, or a rectangle dragged over several, makes it the brush. The brush shows under the mouse on the
map, see-through, before you click.

### Tiles of another place

On a map of your own, **Tiles from**, in the bar over the map, shows the tiles of any other place of the game: Kakariko's houses and its
weathervane, the castle's walls, the water of the Dark World. What you take there keeps its own picture and its own colors on your map,
whatever the map looks like, and its water moves. A part of another map copied and pasted does the same.

- The map's own look does not change: choose the map again in the list to be back to its own tiles.
- The plain ground of the other place becomes your map's own ground, so that no square of another green is left around a tree.
- **Give the whole map this look**, beside the list, turns the map itself: every tile that is its own is shown with that place's pictures.
  The tiles taken elsewhere stay as they are.
- Link walks on them, cuts them and lifts them as in the place they come from; what is left of a bush once cut keeps that place's colors.

### The tools

| Tool | Key | What it does |
|---|---|---|
| **Select** | S | A click shows what is on a tile; a drag takes a rectangle of the map to copy, cut, paste or move; in a room, its pieces. It never paints |
| **Pencil** | B | Puts the brush where you click and drag. Shift + click draws a straight line from the last tile |
| **Rectangle** | R | Drag to fill a rectangle with the brush |
| **Ellipse** | O | Drag to fill an ellipse with the brush |
| **Fill** | G | Replaces the tiles alike that touch the one clicked |
| **Terrain brush** | | Lower layer: drag to grow a patch of ground with its borders, from a sample of 3 x 3 tiles, or 5 x 3 with the inward corners (below) |
| **Blend surfaces** | | A map of your own, lower layer: drag to paint sand, mud, gravel and others, blended into the ground and into each other (below) |
| **Eraser** | E | Lower layer: puts the ground back (the map's most common tile). Upper layer: takes the tiles away. In a room: deletes the pieces under the mouse |

### Right click and right drag

A **right click** opens a menu: what can be done on this tile (open, place something here, copy, paste, go through a door). A **right
drag** with a drawing tool takes the block of tiles under it as the brush. **Alt + click** and a middle click take one tile, or a room's piece.

When the tile is a door that leads somewhere, or a house made by the editor, the menu has **Enter** or **Exit to** with the name of the
place: the editor opens it where Link arrives. Nothing changes in your project, and Alt + Left comes back.

### The scratch canvas

A board beside the map where you put tiles together before using them. Nothing you do on it changes the map.

1. On an outdoor map, press **Scratch canvas** in the library. The board opens at the right, up to 64 × 64 tiles. **Pop out** puts it in
   a window of its own.
2. Draw on it with the tiles of the library; a right drag erases. **From map** brings the rectangle chosen on the map, or the brush.
   It has its own undo and redo.
3. **Use brush** makes the board, or the part selected, your brush. **Keep object** keeps it in **My objects** under the name you give it.

It takes the game's own outdoor tiles only. With **Random tiles** on, in the bar over the map, the pencil, the rectangle, the ellipse and the
fill put one tile of the brush at random each time: good for grass or flowers.

### The construction kit

It makes a wall, a fence or a building you can stretch later.

1. Right drag over 3 × 3, 3 × 1 or 1 × 3 tiles of the game: two ends and the part between them.
2. With **Select**, drag the place it must fill, then choose **Construction kit** and **Place stretchable piece**. The ends stay as they are,
   the part between them is repeated.
3. Click it later to drag its handles. **Remove piece** puts the ground back; **Detach to tiles** makes it ordinary tiles again.

### The terrain brush

It draws a patch of ground (dirt, sand, tall grass, water) and puts its borders by itself.

1. Take a sample: right drag over 3 x 3 tiles of the map that show a whole small patch, its four corners, its borders and
   its middle.
2. Choose **Terrain brush**, beside **Fill**, and drag. The patch grows, its borders follow.

A later stroke with the same sample joins the first one where they touch, even after the project was closed. One drag is
one step to undo. The game gets ordinary tiles: you can go over them with any other tool.

**The inward corners too.** Where a patch turns, the corner inside the turn has a tile of its own. To have it put as well,
take a sample of 5 x 3 tiles: the 3 x 3 patch on the left, and at its right a square of 2 x 2 with the four inward corners
(top left, top right, bottom left, bottom right). The two tiles left under that square do not count. The brush still
paints 3 x 3 tiles, and going over an older patch with this sample mends its corners.

### Blend surfaces

It paints a surface on a map of your own, with edges that blend into what is beside it: the ground, or another surface.

1. Choose **Blend surfaces**, beside **Terrain brush** (with **Tiles** on **Expanded**). A list of surfaces appears.
2. Pick a surface in it: dirty grass, dry dirt, rocky ground, gravel, sand or mud, or a regional floor such as mountain stone, marsh grass, desert sand, shaded forest, Dark World shale or volcanic basalt.
3. Drag over the ground. The brush paints 3 x 3 tiles, and the edges are made again as you go.

**Restore local ground** puts the plain ground back. One drag is one step to undo.

**A surface of your choice.** With **Sampled ground and surface**, the first of the list, click a tile of the palette (one that is
not animated): it is painted with a shaded edge into the ground. To choose the ground too, right drag over two tiles side by side:
the ground on the left, the surface on the right.

The brush only changes the plain ground Link walks on, the most common tile of the area the map takes its look from. Water,
cliffs, trees, events, the start and what lies under the upper layer stay as they are. A map whose area is mostly water has no
such ground: nothing is painted there.

The surfaces are drawn from the player's own game, in the colors of the map's look: change the look, they follow. They
are kept with the map as numbers, never as pictures, and go with **Share my game**. A map with a tileset of its own (a PNG)
cannot have them, a map has one or the other.

### Select

With **Select**, drag a rectangle over the map. The tiles chosen are moved with the mouse or the arrows (Shift:
four tiles), copied (Ctrl+C), cut (Ctrl+X), pasted where the mouse is (Ctrl+V, on another map too), duplicated
(Ctrl+D) and deleted (Delete). Each of these is one step to undo.

**From a window to another.** What is copied can be pasted in another window of the editor:

- The game's tiles keep the look of the place they come from.
- Tiles of a tileset of your own, events and pieces of a room are pasted only into the same project.
- The whole rectangle must fit on the map. Tiles of the upper layer are pasted on the upper layer.
- What cannot be copied, such as a way out of a house, is named in the status bar. **Cut** asks you to take it out of the
  selection first.

### The upper layer's passage

A tile of the upper layer is drawn over Link. By default Link passes under it (★). A tile can instead stop him (■).

1. Choose the upper layer (F6). The lower layer is dimmed while you paint.
2. Choose tiles in the chipset.
3. Press **★ / ■  Passage of the tiles chosen** in the chipset, or **Mode › Upper layer: the brush's
   tiles stop Link / Link passes under (★)**. The command switches those tiles between ★ and ■.

The map marks the tiles that stop Link in red. The status bar says which the brush is: "★ Link passes under" or
"■ stops Link".

A map with no upper layer says so and stays on the lower layer.

### Shift map

**Map › Shift map...** moves every tile of the map, and its upper layer, by a number of tiles. Type two numbers,
right then down (negative: left, up), as `3 -2`. What goes out on one side comes back on the other. One step to
undo.

### Views that help

| View | Key | What it shows |
|---|---|---|
| **Grid** | Ctrl+G | The tiles' grid |
| **Tile types (what Link meets)** | C | Each square's type in colour: wall, water, grass, ledge... |
| **Full neighboring maps** | N | The maps around this one, whole, at their places. With the **Pencil**, the brush paints on them too: a path or a river goes on across the edge. With **Select**, a click opens the map. A right click has **Fit full neighborhood**. The list **Neighbors**, in the bar over the map, can show their edges only. For the game's areas and for your own maps placed side by side |
| **The maps beside, named on the edges** | | A label on each edge names the map there; a click opens it |
| **After its event** | | An area as it is once its event has happened (a hole opened, water drained, a grave pushed), its changed tiles marked; the brushes paint those tiles |
| **The mirror's places** | | Where the mirror puts Link in the Light World; a click marks or unmarks a place |

## New maps and the map tree

The map tree lists your project's maps in its own folder (named after the project), then the game's maps in their
folders. The dungeons, houses and caves you make are in your project's folder too, beside your maps. In an empty
project, only these are listed.

### Making a map

1. Press **+ New map** under the tree, or **Map › New map...**, or right click a folder and choose **New map…**.
2. Fill in the window:
   - **Name**, and the folder it goes **In**.
   - **Kind**: **Outside** (tiles, any size), **House** (rooms of a house or cave) or **Dungeon** (rooms and
     floors). House and Dungeon open the window of a new place instead: see [A dungeon of your own](#a-dungeon-of-your-own).
   - **Size** in tiles, from 16 × 15 to 256 × 256, with ready sizes: **One screen 16×15**, **30×30**,
     **Like the game 32×32**, **Big 64×64**, **Huge 128×128**.
   - **Place**: beside one of your maps, so that Link walks from one to the other, or **Nowhere yet**. You can change it
     later: see [Put your maps side by side](GD-Editor-Paint-and-Generate#put-your-maps-side-by-side).
   - **Tiles**: the game area whose tiles, colours and animated water the map has. The most used areas are shown
     as cards; **or any area** lists them all.
   - **Own tileset**: one of your tilesets, or **None (the game's tiles only)**.
   - **Music**: **The music of the tiles' area**, or any track of the game.
   - **Weather**: **None**, **Rain** or **Snow**.
3. Press **Create**.

### The tree's right click

| On | Commands |
|---|---|
| A map of your own | Open, Map properties…, Shift map…, New map…, New folder, Rename…, Copy, Delete |
| A dungeon, house or cave of your own | New map…, Rename…, Delete; dragged into another folder as a map is |
| A folder of your own | New map…, New folder, Rename… (the top folder: Rename the project…), Delete |
| A map of the game | Open, Map properties…, Map details…, Shift map… (an area), **Copy into my maps** (an area of the Light or Dark World), New map… |

A map or a folder of your own is dragged into another folder. Deleting a map deletes its events with it; Ctrl+Z
brings both back. **Copy into my maps** makes a map of your own from a game area, with its tiles, its look and what its bushes and rocks
hide: the game's area stays as it is.

## Map properties

**Map › Map properties...** (Ctrl+P) opens the properties of the map open.

| Map | Its properties |
|---|---|
| A map of your own | The same window as a new map: name, folder, size, tiles, own tileset, music, weather. With another size its tiles are kept from the top left: a smaller map loses what is past its new edge, a bigger one gets its ground |
| An area of the game | Its size (one screen, or **Large: 2 x 2 screens**), the message its signs show, its music and ambient sound at each step of the story, its tile graphics and colours, its sprites' graphics and colours |
| A room | Its frame of walls and floor, its second layer, **Dark (Link needs the lamp)**, its sprites' graphics, **What happens** in it (the game's rules for that room) |

Two limits the properties window states:

- The map's tiles were drawn for its graphics: other graphics show them differently.
- A sprite shows only where the map's sprite graphics hold its pictures. **Check my game** finds the rooms where
  this goes wrong and can fix them: see [Testing and sharing](GD-Editor-Testing-and-Sharing#check-my-game).

## Your own tilesets

A *tileset* is a picture holding tiles of your own, used beside the game's tiles. Tilesets belong to a project: a
game data opened without a project has none.

1. Draw a PNG picture of tiles of 16 × 16 pixels, side by side. Its width and height are multiples of 16, and any
   colours are allowed. A transparent pixel shows the map's backdrop colour.
2. Open the database (F8) on **Tilesets**, choose **New tileset from a PNG...**, then **Choose a PNG...**.
3. Give each tile its type: choose a type in **Type to give**, then click the tiles that have it. The type is what
   Link meets on the tile. A tile with no type is ground.
4. In the map's properties, choose the tileset under **Own tileset**.
5. Paint with its tiles: they are the chipset's first section.

The types offered:

| Type | Type |
|---|---|
| Ground | Tall grass (Link wades, cut by the sword) |
| Soft ground (the shovel digs it) | Wall |
| Deep water (Link swims) | Shallow water (Link wades) |
| Hole (Link falls) | Ledge (Link jumps down over it) |
| Slanted wall (Link slides along) | Slanted ledge |
| Stairs | Stairs into the water |
| Bush (lifted, cut, dashed through) | Lifted (a rock, a sign...) |
| Dashed through (a pile of rocks) | Hurts Link (a cactus) |
| Hurts Link, a wall | Spikes on the floor |
| Ice | Ice (very slippery) |
| Warp (to the other world) | Deep water (the whirlpool's) |
| Doorway | |

**Re-import...** takes its picture again, from the PNG you have drawn further: the tileset keeps its number, its tiles'
types, and the maps that have it follow. Keep the same width and draw the new tiles below: tiles are counted row by
row, so another width would change those already painted (you are asked first). Importing a PNG whose name a tileset
has already asks which one you want: that tileset again, or another one.

The editor keeps a copy of the PNG as soon as you import it: you can move it or delete it afterwards. If a project has
lost the picture of a tileset, the save and **Check my game** say so; **Re-import...** puts it back.

**Remove** takes a tileset away: the maps that had it keep their ground where its tiles were.

## Dungeon rooms

A room is made of the game's room pieces, drawn by the game one after the other, then its doors, pushable blocks
and torches. Its grid is 8 pixels.

### The room's layers

| Editor's layer | Room's layer | What it holds |
|---|---|---|
| **Lower layer** (F5) | Layer 1, **Floor & walls** | The main layer: floor and walls |
| **Lower layer**, button **Layer 2** | Layer 2 | The room's second background: the floor seen through the main one, or a layer drawn with it, depending on the room |
| **Upper layer** (F6) | Layer 3 | What is drawn on top |
| **Events** (F7) | | Its sprites, chests, pots and events with commands |

In the chipset, two buttons switch the lower layer between **Floor & walls** and **Layer 2**.
**View › Hide the room's layer 1 / 2 / 3** hides a layer's pieces; nothing is changed by it.

### Pieces

- **Putting a piece**: choose it in the chipset (titled "Room pieces"), then click the room. The pieces of this
  room's style come first, under their headings.
- **Choosing**: with **Select**, click a piece or drag a rectangle. A double click opens its settings in the
  Inspector (a door's type, a chest's content).
- **Moving**: drag it, or use the arrows.
- **Handles**: a piece that stretches (a wall, a rail, a floor) shows handles on the sides it grows. Drag a handle,
  or press Shift + arrows; the Inspector has a slider of its sizes.
- **Pots**: a pot put hides nothing. A double click on it, in the lower layer or in **Events** (F7), chooses what it hides: see
  [Secrets](GD-Editor-Events#secrets-bushes-rocks-and-pots).
- **Deleting**: Delete, or the **Eraser**.

A piece that would keep the game from loading the room (some stairs, ladders and switches) is refused, and the
status bar says why.

### Seeing a room

| View | Key | What it shows |
|---|---|---|
| **Tile types (what Link meets)** | C | Walls, holes, water, stairs, ledges, doorways, chests and pots, in colour |
| **A room's upper and lower floors** | L | ▲ on the sprites and entrances of the upper floor, ▼ on the lower |
| **Floor plan of the dungeon** | Tab | The **Dungeon Overview** (below) |

### The Dungeon Overview

It shows a whole dungeon: its rooms at their places, the doors between them, its stairs and its floors. Press **Tab** in a dungeon's room, or
the tab **Dungeon Overview** under the menus.

- Choose the dungeon in the list, then a floor, or **All floors**.
- Click a room to edit it. Click an empty place to make a room there.
- At the right, **Exterior links** lists the dungeon's entrances: **Enter room** goes in, **View exterior** opens the map outside.
- **Tab**, **Escape** or **Back to map** comes back to the map.

A house or a cave has no floor plan.

### Its shape

A room is four quarters, each the size of the screen. Its *shape* says which quarters scroll together: the game
draws the walls of the shape chosen and keeps the camera inside one part.

1. Press **M** (**Map › Map details...**).
2. Under **Its shape**, choose one of the eight shapes.

| Shape | Shape |
|---|---|
| One big room | Two halves, side by side |
| Two halves, one over the other | Four small rooms |
| Left quarters, right half | Left half, right quarters |
| Top quarters, bottom half | Top half, bottom quarters |

### Templates

A *template* is a ready-made part of a room, in this room's style.

1. Press **M**.
2. Under **Templates**, choose one: **Empty room**, **Corridor (up-down)**, **Corridor (across)**,
   **Pit in the middle** or **Four columns**.
3. Click a part of the room. That part's pieces are replaced; its chests and pots are kept. Escape lets go.

One step to undo.

## A dungeon of your own

A dungeon, a house or a cave of your own has as many floors and rooms as you want, beside the game's rooms. A
dungeon has its own small keys, big key, map and compass, and its floors show on the game's map screen; a house or
a cave has no keys and no map.

1. Open **Map › Go to a map...** (Ctrl+O), tab **Dungeons**, and press **+ New dungeon** (tab **Houses & Caves**:
   **+ New house or cave**). **New map…** with the kind **Dungeon** or **House** opens the same window, and puts the
   place in the folder you chose.
2. Give its name, its kind and its look (the walls, floors and colours of one of the game's dungeons), and choose
   what its first room starts as.
3. The first room opens. Press **Tab** for the [Dungeon Overview](#the-dungeon-overview).
4. There, click an empty place to make a room there. Choose what it starts as (a template, or a copy of
   a room beside), with **Doors to the rooms beside (in the middle of the walls they share)** if you want them.
5. Add floors with the plan's buttons: a floor over the top one or under the lowest one, each with a first room.

In the map's details (M) of a room you made: its name, **The boss's room (the compass shows it)**, **Delete this
room**, and where its stairs and holes lead.

## Doors and entrances

### Between two rooms

In a room, the **Door** brush puts a door on a wall: click near a wall and the door goes to the nearest of the
game's door places there (12 on each wall). A door leads to the room beyond that wall on the floor plan, or to the
other half of its own room. Its settings in the Inspector give its type, in pictures.

### From outside into a room

An *entrance* is a door, a cave mouth or stairs of an area that leads into a room.

1. In the event layer of one of the game's areas (**Events**, F7), open the tab **Objects** at the left, choose **Entrance (a door, a
   cave, stairs)** under **Doors & ways**, and click the map. **Hole (Link falls into a room)** is put the same way.
2. The wizard "Where does it lead?" opens over the map:
   - **① Where to?** Choose the room, shown as in Go to a map, with a search field. On the tab
     **Houses & Caves**, **New house or cave** makes a room of its own with a door out.
   - **② Where Link arrives.** Click the place in the room. In front of a door out, Link comes in by that door.
     A room with no door out gets one in its bottom wall.
   - **③ The way back.** The wizard makes it: going out of the room, Link comes out in front of this door.
     A hole has no way back.

The game holds 255 entrances; when all are used, the editor says so.

**On a map of your own**, there is no **Doors & ways**: a door there is an event. In the event layer, press **Travel** at the top left, click the
place on the map, then **Edit destination…** in the event's window to choose the map and the tile where Link arrives. Put another one there to bring him back.

### The links view

**View › Links: where each door leads** (K) shows every door, hole and way of the map and where it leads:

| Colour | Meaning |
|---|---|
| Green | Goes there and comes back |
| Amber | Comes back out elsewhere |
| Red | Broken: it leads nowhere |

A click on a label goes there. Ctrl + click on a door, or Ctrl+Enter with it chosen, goes where it leads; Alt +
Left comes back.
