# GD Editor: Paint, Build, Generate

Draw a landscape, put up buildings, or have a whole place made for you, in the [GD Editor](GD-Editor). You choose what
you want, a lake or a village, and the editor puts the right tiles, borders included. Everything is drawn from your own
copy of the game. These tools are the work of SageAzakaela.

## The row of buttons

It is under the menus.

| Button | What it opens |
|---|---|
| **Map Editor**, **World Overview** | The map open, or all your maps side by side ([below](#world-overview)) |
| **Stamp** | The palette and its tools, tile by tile: see [Maps](GD-Editor-Maps) |
| **Paint** | Brushes that draw a landscape. The key **T** opens it too |
| **Build** | Houses, shops, castles, temples, bridges and tunnels |
| **Generate** | A terrain, a village, a dungeon, a cave or a whole world, made from a number (the *seed*) and a few settings |

They are made for the lower layer of **a map of your own**. On the game's own areas, **Paint** has only paths, lakes, cliffs,
groves, meadows, shrubs and plain ground. In a room, **T** draws floors and furniture.

**Side panel** and **Bar below**, at the right, choose where the brushes are: in a panel at the left, or in a bar under the map
that leaves it more room.

Don't want these tools? **Tools › Paint and Generate workflows** turns them off; what they made stays.

## Paint

1. Press **T**, or **Paint**.
2. Choose a brush: **Terrain** (path, lake, cliff, hills and ramps, waterfalls, crossings), **Nature** (grove, meadow, trees, flowers, ferns,
   shrubs, regions) or **Build**. **Find a brush…** searches them by name.
3. Drag on the map. **Freehand**, **Rectangle** and **Ellipse** choose the shape. The map shows the result while you drag.

- **Apply each stroke**, on, puts each stroke on the map when you let go. Off, you work on a draft: a drag adds, a drag with the
  right button takes away, **Apply** (Enter) puts it on the map, **Cancel** (Escape) forgets it.
- **Pin brush** keeps a brush in the bar below.
- **Hills / ramps** makes hills on several levels, with ramps to climb them. A path drawn from one hill to another becomes a bridge.
- **Crossings** makes a wooden bridge, or a tunnel through a hill: Link can walk through it, and over it.
- **Biome** plants what grows in one kind of land, one thing at a time or all together: birches, cherry trees, giant mushrooms, crystals,
  swamp water, lava. Lava burns Link; the magenta spring poisons him: it takes his magic, then his hearts.
- **Regions** paints the ground of a land: mountain, swamp, desert, forest, the Dark World's grounds, basalt. Where two of them meet, they blend.

## Build

Choose **House**, **Shop**, **Hut**, **Castle**, **Temple** or **Block** (a group of houses), then click for the usual size or drag for another one.

- **Roof**, **Finish** and **Height** change a building, now or later.
- **Generate interiors** makes a furnished room for each floor, with its stairs and its door. **Open interior** goes in to change it.
- **Add villagers and shops** puts people at home and outside, and things to sell in the shops.
- **Clear site** takes away the trees and rocks in the way. Off, a building is refused where there is something.
- **Pieces** builds with walls, roofs, doors and arches one at a time.
- **Bridge** and **Tunnel** are the crossings of Paint.

## Generate

Choose what to make: a window opens with its settings and a picture of the result. **Nothing changes in your project before you press the
last button** (**Apply terrain**, **Create world**…), and one Ctrl+Z takes it all back.

| Choice | What it makes |
|---|---|
| **Terrain** | The landscape of the whole map: ground, hills, water, plants, rocks, paths. A part you like can be locked while you change the others |
| **Wilderness** | A wild landscape inside the shape you draw |
| **Village** | Streets and houses, with their rooms, people and shops if you ask for them |
| **Encounters** | Octoroks on the open ground, up to twelve. Each one is an ordinary event you can move or change |
| **World** | Several maps joined by roads and rivers (below) |
| **Polish field** | The borders of the lakes, paths and cliffs already painted, made again |
| **Dungeon** | Floors, rooms, doors, keys and stairs. Draw the rooms yourself, or let it do so |
| **Cave** | The same for a cave |

A dungeon or a cave starts empty: no enemy, no treasure, no locked door until you ask for them.

### A whole world

1. **World › New world**: its name, how many maps wide and tall, the size of its maps, and its seed. **Shuffle** takes another one;
   **Compare seeds** shows several at once.
2. **Terrain**, **Height**, **Scenery** and **Biomes** change the land; **Presets** has some ready, and keeps your own.
3. **Population** adds villages, caves, dungeons and enemies, for each kind of land. All are at zero at first.
4. **Inspect & paint** draws on the whole world before it is made.
5. **Create world** adds the maps to your project. The maps you had stay as they are.

- **Open borders**: Link walks from a map to the next anywhere on dry land. Off, only by the roads.
- **Also create Dark World**: a second world under the first one, with portals between them.
- **Start new games here**: Link begins his game in this world.

## World Overview

It shows your maps side by side, as they join each other, to check a world at a glance.

- **Fit World** shows all of it; **Connections**, **Boundaries**, **Names**, **Entrances** and **Collision** choose what is written over it.
- Click a map to see its neighbors and its warnings, such as a way out that leads nowhere. Double click it to edit it.
- For a world made by **Generate**, you can draw across the borders of its maps.

### Put your maps side by side

Link walks from one of your maps to the next over the side they share, wherever both have open ground there. The blue marks
show where.

1. Open **World Overview**. **Move maps** is on by itself when you placed your maps by hand; press it for a generated world.
2. Drag a map to a side of another one: its place shows in blue, with the name of the map it goes beside. Let go.
3. Away from every other map, it is on its own again. **Escape** gives up the drag, **Ctrl+Z** takes back the last move.

Without dragging: click a map, and under **Neighbors** choose the map on each of its four sides. **Nothing** takes it away.

- **New map** asks for it too: **Place**, then a side and a map. The new map is made as large as the one it goes beside.
- **Map › Put maps side by side...**, or a right click on a map in the tree and **Put beside another map…**, brings you there.
- The picture follows Link from one map to the next when both have 32 × 32 tiles or more and their shared sides are as long.
  Otherwise it closes and opens again between them. **Make them match**, under **Neighbors**, gives both the right size.
- In the Map Editor, **Ctrl** and an arrow opens the map beside; its name is on the edge too.

## Good to know

- Make a copy of your project before trying these tools on it: the GD Editor is a demo, not a finished program.
- A project that uses them needs Triforge 1.0.9 or later.
- **Test play** (F9) shows the place as Link will see it.
- The grounds they blend are kept as changes to your own copy of the game, never as pictures of its tiles. They go with
  [**Share my game**](GD-Editor-Testing-and-Sharing), like the rest.
