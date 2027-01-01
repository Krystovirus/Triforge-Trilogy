# The save editor and your mod

The launcher can edit a game file ([Saves and backups](Saves-and-Backups#editing-a-game-file)): Link's hearts, his items, his keys. What your mod keeps in the game file (`context.FileData`) can be edited there too, on a page with your mod's name.

**You have nothing to do for that.** The numbers, the switches and the texts your mod keeps are shown by the names your code gives them. To make that page clear for players, add one file to your mod: no code, no new version of the API.

## Describe your values

Say your mod keeps these:

```csharp
context.FileData.Set("gems", 42);
context.FileData.Set("class", "mage");
context.FileData.Set("hard", true);
context.FileData.Set("shrines", new List<string> { "lake", "woods" });
```

Write `Content/save-editor.json` in your mod:

```json
{
  "note": "What Gem Hunter keeps in this game file.",
  "groups": [
    {
      "name": "Gems",
      "fields": [
        { "key": "gems", "label": "Gems", "type": "number", "min": 0, "max": 500 },
        { "key": "class", "label": "Link's class", "type": "choice",
          "choices": { "knight": "Knight", "mage": "Mage", "thief": "Thief" } },
        { "key": "hard", "label": "Hard mode", "type": "switch", "help": "Enemies hit twice as hard." }
      ]
    },
    {
      "name": "Shrines found",
      "fields": [
        { "key": "shrines", "label": "Shrines", "type": "list",
          "choices": { "lake": "Lake Hylia", "woods": "Lost Woods", "desert": "Desert" } }
      ]
    }
  ],
  "hide": [ "lastRoomSeed" ]
}
```

The launcher reads it the next time a game file is opened in the editor: change it, go back, open the file again. Notes (`//`) and a comma too many are allowed in it.

### A field

| Name | What it is |
|---|---|
| `key` | The name your code gives the value in `FileData`. Needed. |
| `type` | `number`, `switch`, `choice`, `text` or `list`. Needed. |
| `label` | Its name for the player. Without it, the `key`. |
| `help` | A line under the name. |
| `min`, `max` | For a `number`: the least and the most. For a `text`: `max` is how many letters it can have (60 without it). |
| `choices` | For a `choice` or a `list`: each value your code keeps, with its name for the player. A plain list, `[ "None", "Small", "Big" ]`, stands for 0, 1, 2. |
| `default` | What your code takes when the value was never written: `FileData.Get("gems", 10)` goes with `"default": 10`. |
| `path` | For a value inside another one: see below. |

What each type is in your code:

| Type | In your code |
|---|---|
| `number` | A whole number |
| `switch` | A `bool`, or a number that is 0 or 1 |
| `choice` | A text, a whole number, or an enum |
| `text` | A `string` |
| `list` | A `List<string>`, a `HashSet<int>`, an array...: the choices that are on are in it. Anything else it holds stays. |

An enum is written as its number, so its choices are numbers: `"choices": { "0": "Easy", "1": "Hard" }`.

### A value inside another

If you keep a class, a dictionary or an array under one key, `path` says where the value is in it: names, or places counted from 0.

```csharp
context.FileData.Set("village", new Dictionary<string, int> { ["Houses"] = 3, ["People"] = 7 });
```

```json
{ "key": "village", "path": [ "Houses" ], "label": "Houses built", "type": "number", "min": 0, "max": 12 }
```

Names are written as your code has them, capitals included. To see how a value is kept, open `Profiles\<profile>\saves\mods\<your mod's id>\file1.json`.

### What you do not describe

It is still shown, last on the page, under **By the mod's own names**: whole numbers, switches and short texts. Put in `hide` the keys a player has no use for.

## When your mod changed the game's own items

If your mod made something else of one of the game's items, the editor can say so while your mod is on. Add `game`:

```json
{
  "game": [
    { "at": "0x34D", "label": "Bug Cannon", "help": "In place of the net." },
    { "at": "0x355", "label": "Shoes", "choices": { "0": "None", "1": "Pegasus Shoes", "2": "Skates" } },
    { "at": "0x34E", "hide": true },
    { "at": "0x3F0", "bit": 2, "label": "The gate is open" }
  ]
}
```

- `at` is the place in the game file, 0x000 to 0x4FD, or the number [FileField](FileField) gives (`845` is `"0x34D"`, the net). The player's name and the mark beside it cannot be changed.
- A place the editor already shows gets your name, your help, your choices, or goes (`hide`).
- Another place becomes a field of your own page: a number from 0 to 255, `choices`, or a switch for one `bit` (0 to 7).

Keep your own progress in `context.FileData` all the same: bytes of the game file that look free may be used by another mod.

## Good to know

- The launcher never runs your mod: this file is all it knows. Your code still has to accept any value in the limits you give.
- Your mod reads the new values as the game file is opened. They are not told apart from those it wrote itself: `WasPlayedWithout` stays false.
- A mistake in the file is said at the top of your mod's page, and your values are shown by their own names until it is put right.
- A game file that comes from an emulator has nothing from any mod: your mod sees it as it sees any file it has not been played with.
- Nothing of this is needed for Parallel Worlds: the editor has its own names for it. `game` places may mean something else there.
