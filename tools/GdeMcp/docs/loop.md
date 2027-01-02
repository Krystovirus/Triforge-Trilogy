A MOD OR A WORLD? (ask, when the person did not say)
A mod adds to the game as it is: creatures with moves of their own, bosses, people, spells, put into the game's rooms and areas. This page is about mods.
A world is a game of one's own, or the game's world changed: maps, tiles, doors, texts (topic "world"). Both together work too: `place` with "map" (or a room of the world) puts a mod's creature there, `world_play` with "mod": true tries it; to play, the person needs the .tfgame and the .tfmod.

THE LOOP
1. project_create or project_open. 2. sprite_create: canvas, ramps, layers, animations. 3. sprite_draw, then sprite_preview, and again: most drawings need three rounds or more. sprite_info measures what eyes miss.
4. effect_set, creature_set, spell_set. 5. place (game_map shows the room with a grid). 6. validate, mod_build. 7. play: spawn it beside Link, force each move, look at the pictures. 8. When the person wants to play it or give it away: mod_build with "package": true. That one .tfmod is added in Triforge's launcher, My mods, "+ Add a .tfmod".
project_undo takes back any call but editor_export (what was there before it is kept in .gde/editor-backup). A failed call changes nothing.

RULES
- Original art only: never the game's, never another's. No ROM and no game data in the project.
- A person's own drawing comes in with sprite_import (.aseprite as it is, or a PNG sheet) and goes out with sprite_export. Art/NAME.aseprite is an ordinary Aseprite file: whoever has Aseprite can open and save it there; the tools read it again each time.
- Tags are the animations. Used by name: idle, walk, hurt, death, talk, fidget, sleep, and whatever a step's "anim" says. walk_up, walk_down, walk_side are taken by the way it goes, when they are there.
