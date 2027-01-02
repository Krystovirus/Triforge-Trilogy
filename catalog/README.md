# Triforge Trilogy's own catalogue

The launcher reads two catalogues and shows them as one, in the mod menu of every A Link to the Past profile and on the Browse page:

- **Triforge's** ([Lejiww/Triforge-mods](https://github.com/Lejiww/Triforge-mods)). Whatever is published there is here by itself, new versions too. Nothing has to be done in this repository.
- **This one** (`index.json`), for mods made for Triforge Trilogy alone. They have the mark "Triforge Trilogy only".

Both have the same form. A mod that is in both is taken from Triforge's.

## Adding a mod

1. Put its `.tfmod` in a release of this repository. Any tag will do, `mods` for example. Never replace a file: a new version is a new file.
2. `python3 catalog/add.py TheMod.tfmod https://github.com/Krystovirus/Triforge-Trilogy/releases/download/mods/TheMod.tfmod`
3. Commit `index.json` to `main`. The launchers have it within minutes, without an update of the program.

Only mods with a license that lets them be shared, and never game data.

## The mod menu's words

A new mod of Triforge's stands in the menu under its own name, in the group its tags tell. `menu` gives it a group and a few words in any language, without an update of the program:

```json
{ "id": "TheMod", "group": "Help in the game", "title": { "en": "What it does", "ru": "Что он делает" } }
```

Groups: `Living world`, `Help in the game`, `The dungeons`, `Items and menus`, `New adventures`, `Challenges`, `Sound and looks`, `Controls`. `"hidden": true` leaves it out of the menu.
