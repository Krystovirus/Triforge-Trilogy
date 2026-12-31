# A game that is not Zelda's

[A complete game](A-Complete-Game) is made of the game's own pieces: Link, rooms, enemies. A mod can go further and play something else
entirely, with its own rules, picture and sound: a puzzle, a card game, another adventure with its own engine. Triforge then gives it the
window, the controllers, the sound, the save states and the second screen. This page is about what such a mod asks for.

The player still needs their own copy of A Link to the Past: Triforge starts with it, and that game runs quietly behind yours.

> Never put anything from another game in your package: no ROM, no graphics, no music, no texts. A mod that plays another game reads the file
> of the player, which they put in the mod's folder themselves.

## Straight into the game

```csharp
Game.Ui.Title.StraightToFile = 1;      // no title, no file select, no question
Game.Sound.GameOff = true;             // none of the original's music and sounds
```

Set as the mod loads. The screen stays black for a moment, then game file 1 plays, made if it was empty.
[Story.NewFile](GameStory) says where a new one begins: choose a quiet room, with no enemy.

For a title of your own, with its "Continue" and "New game", replace the game's title and leave it when the player has chosen:

```csharp
Game.Ui.Title.ReplaceWithName("My own game");
Game.Events.Input.Read.Subscribe(e =>
{
    if (Game.Ui.Title.IsShown && (e.Held & ~e.Previous & Buttons.Start) != 0)
        Game.Ui.Title.ToFile(1);       // into game file 1, 2 or 3
});
```

A game file that was saved with other mods is not opened without a word: the player is asked first, as on the file select.

## The picture and the buttons

Draw over the whole game, and keep the buttons for yourself:

```csharp
using Microsoft.Xna.Framework;

var held = Buttons.None;
var ball = new Vector2(128, 112);        // the whole game, for now
Game.Events.Input.Read.Subscribe(e =>
{
    if (!Game.World.IsPlaying)
        return;
    held = e.Held;                     // yours
    e.Held = Buttons.None;             // Link gets none
});
Game.Events.Frame.Ended.Subscribe(_ =>
{
    if (Game.World.IsPlaying && (held & Buttons.Right) != 0)
        ball.X += 2;                   // one step of your game, 60 times a second
});
Game.Ui.Hud.AddFixed(p =>
{
    if (!Game.World.IsPlaying)
        return;
    p.Fill(p.GameView, new Color(18, 40, 60));       // nothing of the original is seen any more
    p.Disc(p.GamePoint((int)ball.X, (int)ball.Y), 12 * p.GameScale, Color.Gold);
});
```

`Frame.Ended` is the place for one step of your game: it stops with the pause menu, and goes on frame by frame in a replay.

## The sound

With `Game.Sound.GameOff`, nothing of the original is heard any more: its music, its effects, its thunder, and the files other mods put
in their place. What your mod plays is: `PlayMusicFile`, `PlayEffectFile`, `PlayLoop`, and the sound buses. A bus is also how a mod makes its
sound by itself, sample by sample: nothing has to be sent to it.

```csharp
var bus = Game.Sound.CreateBus(context, "my own sound");
double phase = 0;
bus.Process = block =>
{
    for (int i = 0; i + 1 < block.Output.Length; i += 2)      // left, right
    {
        block.Output[i] = block.Output[i + 1] = (float)Math.Sin(phase) * 0.1f;
        phase += 2 * Math.PI * 440 / block.SampleRate;
    }
};
```

`Process` is called about 60 times a second, on the thread of the sound: be quick there, and let it read what your step has left for it.

## Save states and going back in time

Give the whole state of your game as one block of bytes. Triforge keeps it with each save state and each moment of the rewind, and gives it
back when one is loaded.

```csharp
var state = new byte[4096];            // everything your game must remember
context.KeepState(
    save: () => (byte[])state.Clone(),
    load: bytes =>
    {
        if (bytes != null)             // null: a state made without your mod
            bytes.CopyTo(state, 0);
    });
```

The rewind asks for it ten times a second. Keep `save` quick, and the block the same length: what did not change is then kept only once.
What must stay when the game is closed belongs in the game file: `context.FileData` ([Items and the game file](Items-and-the-Game-File)).

## The lower screen

Some devices have a second screen, and a phone held upright has room under the picture. Its Items page, its Map page and its counters are
the original's until your mod draws them:

```csharp
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

var lower = Game.Ui.LowerScreen;
lower.Items.Replace(page =>
{
    var p = page.Painter;
    p.Fill(page.Place, UiTheme.Value);
    var candle = new Rectangle(page.Place.X + (int)(20 * p.S), page.Place.Y + (int)(30 * p.S), (int)(110 * p.S), (int)(110 * p.S));
    p.Fill(candle, UiTheme.Bar);
    page.OnTouch(candle, () => context.Log("the candle is chosen"));
}, "Spells");                           // the name on its tab
lower.Map.Replace(page => page.Painter.Fill(page.Place, new Color(30, 90, 50)));
lower.Status.Replace(page =>
    page.Painter.Text("Lives 3", page.Place.X, page.Place.Y, UiTheme.Text, UiTextSize.Large));
```

- `OnTouch` counts until the next drawing: say it again each time.
- A page that is dragged or zoomed, such as a map, follows the fingers itself: `page.OnFingers(f => ...)` tells where the first one is, a pinch of
  two (`f.Pinch`: this much nearer, what was at `f.PinchFrom` goes to `f.PinchTo`) and a sweep of two up or down (`f.FloorSwipe`: the next floor).
  While it still glides, `page.DrawAgain()` has it drawn with the game's next picture.
- `IsShown` tells whether there is a lower screen now. The player may keep the counters over the picture: `HasStatus` tells it, and your mod
  draws its own on one of the two.
- The third tab is the list of the mods' menus: `context.AddMenu` adds yours.

## What to try before you share it

- Start, Reset from the pause menu, then Start again.
- A save state in the middle of your game, loaded after something has changed; a few seconds back in time.
- The Music and Sound effects options off, then on.
- A controller alone, then the keyboard alone.
