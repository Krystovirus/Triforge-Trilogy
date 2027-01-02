# gde-mcp

With this, your own AI app, any one that takes an MCP server, uses the GD Editor for you. You say what you want in your own words; it draws, builds, tries it in the
real game and looks at the pictures. "MCP" is the plug between an AI app and another program.

## Setup on Windows, once

It is not in the normal download: you build it from the source code. Linux and Mac have not been tried.

**1. Get .NET.** Open Command Prompt (not PowerShell) and type:

    winget install Microsoft.DotNet.SDK.10

**2. Get Triforge twice** from its [releases](https://github.com/Lejiww/Triforge/releases), both of the same version: `Source code (zip)` and `Triforge-...-win-x64.zip`.
Unzip them and name the folders so that you have:

    C:\TriforgeAI\source\tools          the source code
    C:\TriforgeAI\game\Triforge.exe     a second Triforge, only for tests
    C:\TriforgeAI\projects              an empty folder: what you make goes here

**3. Build it.** In a new Command Prompt:

    dotnet build C:\TriforgeAI\source\tools\GdeMcp -c Release -o C:\TriforgeAI\source\mcp

**4. Write the settings.** Save this as `C:\TriforgeAI\config.json` (in Notepad: Save as, "All files"). Write every path with `/`, not `\`.

    {
      "root": "C:/TriforgeAI/projects",
      "assets": "C:/Users/YOU/AppData/Local/Programs/Triforge/LauncherData/roms/LONG-NAME/zelda3_assets.dat",
      "game": "C:/TriforgeAI/game"
    }

`assets` is the game data the launcher made from your ROM. It is in the Triforge you play with, not in the second one: in `LauncherData\roms`, in the folder that also has
`rom.sfc`. Leave the file where it is, and never give it to anybody.

**5. Check it.**

    C:\TriforgeAI\source\mcp\gde-mcp.exe --check --config C:\TriforgeAI\config.json

Each line says `ok` or `WRONG`, and what to do. (Leave `assets` out and it tells you where the file is.) Go on when it says "All is right".

**6. Connect your AI app**, again in Command Prompt. Most of those that run there have a command for it; put the app's own in place of `APP`:

    APP mcp add gde -- C:/TriforgeAI/source/mcp/gde-mcp.exe --config C:/TriforgeAI/config.json

(If it asks for a transport, it is `stdio`.) Some apps give up on a tool after 60 seconds, and a test in the game can take longer: look for that time in the app's settings. In one that
keeps them in a `config.toml`, add the last line:

    [mcp_servers.gde]
    command = ...          (is there already)
    args = ...             (is there already)
    tool_timeout_sec = 900

Start the app again and type `/mcp`: `gde` is in the list. In another app, look for "add a local (stdio) MCP server" in its help. Whenever you change `config.json`, start the app again.

## A mod or a world?

A **mod** adds things to the game as it is: monsters and bosses with moves of their own, people, spells. A **world** is a game of your own made of maps, or the game's world changed.
Both work together: a mod's boss can stand on a map of your own world. Then share both files, the `.tfmod` and the `.tfgame`.

Then ask, for example: "Use the gde tools and read their guide first. Make a mod with a fat green frog that jumps at Link, put two near Link's House, try it and show me."

## Play what you made

- **A mod:** ask for it "as one file". In the launcher: My mods, **+ Add a .tfmod**, then **Install...** into a profile.
- **A world:** ask for it "as a .tfgame". In the launcher: Game data, **Add a shared game...**, then choose it as a profile's game data. From then on it also opens in the GD Editor (Tools).
- To share, give away that one file, never a world's folder: the folder holds data of your game.

**To let the AI work on a project you made in the GD Editor,** add the folder it is in to `config.json`:

    "folders": ["C:/Users/YOU/AppData/Local/Programs/Triforge/LauncherData/roms"]

Only projects can be opened there, never the game as your ROM makes it, and nothing new is made there. Each save keeps the one before in the project's `backups`.
Close the project in the GD Editor first, and open it there again only when the AI has closed it (`world_close`).

## All settings

| | |
|---|---|
| `root` | The folder all projects lie in. What is new is only made here. |
| `assets` | The game data made from your own ROM (read only). |
| `game` | A built Triforge, a copy of its own: one copy per folder runs at a time, so with that game open `play` cannot start. |
| `folders` | Optional. More folders whose projects may be opened, and changed, where they are. |
| `tools` | Optional. `"mod"` or `"world"` loads only that half of the tools, for small or local models that get lost in all of them. `"all"` is the default. |
| `repo` | Optional. Triforge's source code, when the server was not built into a folder inside it. |
| `build` | Optional. Words put before a build's command (a queue). |
| `play` | Optional. The whole command that runs the game, with `{exe}` `{profile}` `{assets}` `{seconds}` (a hidden desktop). |

Each can also be given as an argument (`--root FOLDER`, `--tools mod`, `--folders "A;B"`), but `build` and `play`. Comments (`//`) are allowed in the file: see `config.sample.json`.
With settings that are wrong the server starts all the same, and its tools tell the AI what `--check` says.

To build it, the .NET SDK 9 or a newer one is needed. To run, .NET 9 or a newer one. `mod_build` and `play` build a mod and need the SDK too; worlds do not.

While a `play` or a build runs, the server answers nothing else; an app that asks for progress is told every 5 seconds that the work goes on.

## How it goes

No package is needed: it speaks the protocol itself (both the 2025 and the 2026-07-28 one). `guide` tells the program all of this.
`project_create` → `sprite_create`, `sprite_draw`, `sprite_preview` (look, correct, look again) →
`creature_set`, `effect_set`, `spell_set` → `game_map`, `place` → `validate` → `play` (pictures and a GIF of the real game) → `mod_build` with `package`.
Every call that writes can be taken back (`project_undo`, 60 steps), but `editor_export`: what was there before it is kept in `.gde/editor-backup`.

A project is a normal mod (`gde.json`, C#, Content). Drawings are real Aseprite files in `Art/`: a pixel artist opens them, changes them,
saves, and the next build has the change; new ones come in by `sprite_import` (.aseprite, or a PNG sheet).
What no tool names is written in C#: `code_get` and `code_set` work in the project's `Code/` folder, `mod_build` tells the compiler's errors by file and line.
`editor_export` puts a creature's looks into a GD Editor project as an enemy of its own; talk, phases and shots only exist in the mod.

## Whole worlds

`world_create` or `world_open` starts the real GD Editor in the background, without a window and with settings of its own (never those of the person's
editor). The `world_…`, `map_…`, `tileset_…`, `tiles_…`, `depth_set`, `event_…`, `look_set`, `area_…`, `room_…`, `place_…`, `data_…`, `text_set`, `table_set` and `share` tools
work on it; `world_picture` shows a map as the game draws it and `world_play` tries it in the real game. What none of them names is done as a person
would: `editor_look` shows the window, `editor_read` lists its buttons, `editor_do` presses them. `generate` runs the
editor's generators and smart brushes (terrain, villages, dungeons, caves, enemies, whole worlds; called with nothing it explains them, `docs/build.md`) and `file_add`
brings in music, sounds and pictures of one's own. `guide` has a topic `world`. A world needs no mod project, but for drawings of its own.

## Where what is

- `Bridge/EditorBridge.cs`: what mods and drawings take from the editor and the API. `Bridge/WorldHost.cs` runs the editor for the world tools; what they call in it is
  in one file of the editor, `src/Triforge.Editor/Views/MainWindow.Remote.cs`. When the editor changes, these are what to look at.
- `Runtime/`: the C# put into each mod (`GdeKit.cs` plays Content/gde.json; `GdeProbe.cs` only in `play`'s build). API 14.19 or later.
- `Art/`, `Tools/`, `Rpc.cs`, `Project.cs`: drawing, tools, protocol, safe files. `Setup.cs`: the settings looked at (`--check`, and the same words in a tool's error).
- `client/gde.py`: a small client for scripts. `client/check.py`: the check (`python check.py EXE CONFIG`; it needs Pillow; `--setup` for the settings alone).
- `demo/make_demo.py`: makes the demo mod "Haunted Pantry" from nothing. All its art is original.
