# Story and cutscenes

`Game.Story` ([GameStory](GameStory)) holds the main story's rules: where it stands, how a new game file starts,
what each step of it allows, and how it ends.

## Where the story stands

```csharp
if (Game.Story.Progress >= StoryProgress.ZeldaRescued)
    context.Log("Zelda is safe");
Game.Story.Progress = StoryProgress.AgahnimBeaten;
```

## A new game file

`Game.Story.NewFile` ([NewGameFile](NewGameFile)) is what a new file begins with.

```csharp
var start = Game.Story.NewFile;
start.Hearts = 5;
start.Rupees = 100;
start.SetEquipment(Equipment.Sword, 1);
start.SetEquipment(Equipment.Shield, 1);
start.SetItem(ItemId.Lamp, 1);
start.SetBottle(0, BottleContent.Fairy);
start.Progress = StoryProgress.UncleGaveSword;     // past the rainy night
```

A file can begin outdoors in a world of the mod (`StartOutdoors`, see [The world](The-World)), or at one of the
game's starting points.

## The story's rules

Each rule of the story ([StoryRule](StoryRule)) is a condition a mod may replace: when it rains, when the Master
Sword can be pulled, when Ganon's Tower opens.

```csharp
Game.Story.SetRule(StoryRule.Rain, () => false);                              // never the rainy night
Game.Story.SetRule(StoryRule.GanonsTower, () => Game.Items.Crystals.Count(c => c.Has) >= 5);
bool raining = Game.Story.RuleHolds(StoryRule.Rain);
```

Scenes of the story can be taken over (`TakeOver`: the game no longer plays them, the mod does) and the story's
people hidden (`HideNpc`).

## The ending

```csharp
Game.Story.EndGame();                    // the ending, now
```

`Game.Story.Ending` replaces the game's ending with a screen of the mod's own
([Screens and menus](Screens-and-Menus)); `Game.Story.Credits` changes the game's credits, scene by scene.

```csharp
Game.Story.Credits.SkipScene(CreditsScene.BugCatchingKid);
Game.Story.Credits.SetStaffLine(0, "A MOD BY ME", CreditsStyle.Big);
```

## Cutscenes

A [Cutscene](Cutscene) is a list of steps played one after the other, Link led by the mod: walk, face, speak,
wait, move the camera, do anything.

```csharp
var done = Game.Texts.Add("So this is where it was hidden...");
Game.Events.World.RoomEntered.Subscribe(e =>
{
    if (e.Room.Id != RoomId.LinksHouse || context.FileData.Get("seen", false)) return;
    context.FileData.Set("seen", true);
    new Cutscene()
        .Wait(30)
        .WalkBy(0, -32)
        .Face(Facing.Left)
        .CameraTo(Game.Link.X - 96, Game.Link.Y, speed: 2)
        .Say("So this is where it was hidden...")
        .CameraBack()
        .Do(() => Game.Sound.PlayEffect(SoundEffect.Secret))
        .Start();
});
```

While a cutscene runs, the player's buttons are ignored, except to read texts (`Game.Cutscenes.IsRunning`).

### Several at once, and to the music

`SceneActor` is anyone who can act: `SceneActor.Link`, a person, a companion, an enemy, or something of your own (`SceneActor.Own`).

```csharp
var anna = context.AddCompanion("anna", "Anna");
var bert = context.AddCompanion("bert", "Bert");
new Cutscene()
     .Bars().Skippable().Safe()
     .Together(a => a.Walk(anna, 1200, 900), b => b.Walk(bert, 1260, 900).Face(bert, anna))
     .Music(MusicTrack.Kakariko, beatsPerMinute: 120)
     .AtBeat(8).Jump(anna)
     .Ask("Shall we dance?", ("Yes", yes => yes.Emote(anna, SceneEmote.Heart)), ("No", no => no.Caption("Another time, then.")))
     .Start();
```

- `Together` waits for the longest part, `Meanwhile` lets a part run beside what follows.
- `At(frame)` and `AtBeat(beat)` wait for a moment. After `Release`, an actor goes his own way again.
- `Skippable`: the player holds a button (`Game.Cutscenes.SkipButton`) to skip. All that is left is done at once, up to the next question.
- `Safe`: nothing hurts Link while it runs. `Over(frames, part => ...)` runs your own code from 0 to 1.

### A victory

`Victory` is the end of a dungeon, wherever Link is: the tune, his hearts filled up, his turn with the sword, then the sword held up. With several
players, all the Links do it.

```csharp
new Cutscene()
    .Victory()
    .Do(() => Game.Sound.PlayMusicAfter(MusicTrack.CrystalMaiden))   // once the tune has ended
    .Say("The island is safe again.")
    .Start();
```

If a boss's prize was taken just then, the game's own victory is the one played: there are never two.

## The camera

```csharp
Game.Camera.PanTo(Game.Link.X + 128, Game.Link.Y, speed: 3);      // led by the mod
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (Game.Camera.IsLed && Game.Camera.Arrived)
        Game.Camera.Follow();                                      // back on Link
});
```

### Shots

A scene's camera moves planned one by one: each shot is a place, how many frames it takes to get there, and a zoom.

```csharp
new Cutscene()
    .Camera(new CameraShot(2200, 2560, 120, Zoom: 0.55),    // up over the land, in two seconds
            new CameraShot(2040, 2290, 120, Zoom: 1.8),     // down to the castle's gate
            new CameraShot(2040, 2290, 60))                 // there for a second
    .Say("The castle's gate is still guarded...")
    .Camera(CameraShot.OnLink(130, zoom: 1))                // and back to Link
    .Start();
```

- The camera goes through all the places in one smooth curve. It starts and stops gently, does not stop on the way and never goes past a
  place it turns back from. Two shots of the same place keep it there.
- Without a `Zoom`, a shot keeps the one before it.
- `Game.Camera.Play(...)` does the same outside a cutscene. It stays at the last shot until `Game.Camera.Follow()`, or goes on
  following Link when that is `CameraShot.OnLink`.
- The camera stays in the area or the room Link is in. With the player's *Open world* option it can go anywhere on the land around
  it, and the enemies there are awake as it passes.

### Nearer and farther away

```csharp
Game.Camera.ZoomTo(2, frames: 45);      // everything twice as large, in three quarters of a second
Game.Camera.ZoomTo(0.6, frames: 60);    // far away
Game.Camera.ZoomTo(1);                  // and back
Game.Camera.ZoomOn(1200, 2040);         // the zoom looks at this place; ZoomOnFollowed() goes back to Link
new Cutscene().Zoom(2.5, frames: 60).Say("Who is there?").Zoom(1, frames: 60).Start();
```

- From 8 (nearest) to 0.5 (twice as much of the world each way). The HUD, the texts and the item menu keep their size, and go over it.
- Nearer, only the picture changes: what moves, what is on the screen for the game and what a replay plays are as without it.
- Farther away, the game itself sees a larger picture: what is in it is awake, as with a wide screen.
- It goes no farther than there is something to see (`Game.Camera.FarthestZoom`). Outdoors it stops where the area fills the picture,
  so a small area can't be seen from far away unless the player has *Open world* on. In a room it stops once the whole room shows, with
  black around it.
- Farther away costs more: at 0.5 the game draws four times as many pixels. Come back to 1 when the scene is over.
- It stays until it is changed, through doors and areas, or until the game goes back to its title. The world map and the dungeon map
  have none.
- `Game.World.PointOn` counts it. What is drawn there is as large as the world with `p.GameScale * Game.Camera.ShownZoom`. Drawings of
  `Hud.AddUnder` lie in the world's picture and follow by themselves.
- In a shader, the steps up to `ShaderStep.Hud` with `Before` draw the whole picture, before the zoom. After it, `BeforeZoom(uv)` says
  where a pixel was.

### A mod's own way of following Link

`FollowWith` is asked each game frame where to look: ahead of Link, between him and an enemy, at the middle of a place.

```csharp
// between Link and the nearest enemy, as long as one is near
Game.Camera.FollowWith(() =>
{
    var link = Game.Link;
    var foe = Game.Actors.Enemies.OrderBy(e => e.DistanceTo(link)).FirstOrDefault();
    if (foe == null || foe.DistanceTo(link) > 200)
        return null;                                               // Link himself
    return ((link.X + foe.X) / 2 + 8, (link.Y + foe.Y) / 2 + 12);
}, speed: 2);

Game.Camera.FollowWith(null);                                      // the game's own way again
```

- `speed` is how many pixels a frame the view may gain or lose on Link: 1 or 2 is calm, 8 is quick.
- Link always stays in the picture, and the view stays in the area or the room part he is in. Close to an edge it comes back to him, for
  the next place to scroll in as always.
- It lasts through doors and areas. Set it once; one at a time, the last one counts. `PanTo` and cutscenes go before it.
- Unlike the zoom, it moves the game's own view: enemies wake and sleep by it, as they do when Link walks.

## Good to know

- Stories written as lists of commands, with switches and variables, are in
  [Events with commands](Events-with-Commands).
- `Game.Story.Reset()` gives the game's own story back.
