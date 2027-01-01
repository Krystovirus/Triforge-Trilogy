# Multiplayer

There are two ways of playing together, and a mod may care for one, the other, both or none:

- **Several players in one file**: two to four Links in the same game, on one computer (a view each, or all on one screen) or each on
  their own device on the same network. See the next part. A mod that does nothing about it already works.
- **Each in their own file, joined to a server**: the rest of this page.

## Several players in one file

`Game.Link` is one Link at a time. In an event about Link (hurt, an item, a button...), and in what an enemy does with the Link it aims at,
it is the one it happens to. The rest of the time it is the one the game follows, usually the first player. So a mod made for one player
needs no change, unless it looks for Link by itself: a trap, an enemy of its own, a mark over his head.

```csharp
Game.Events.Frame.Ended.Subscribe(_ =>
{
    var spikes = new Box(1200, 640, 32, 32);
    foreach (var player in Game.Players.Links)                 // one player alone: a list of one
        if (!player.IsDown && player.HitBox.Overlaps(spikes))
            player.Do(link => link.Damage(8));                 // Game.Link is that one until it is over
});
```

| In `Game.Players` | What it is |
|---|---|
| `Links` | Every Link of the file ([LinkPlayer](LinkPlayer)): number, color, place, hearts, magic, whether they are down. |
| `Current` | The one `Game.Link` is now. |
| `Elsewhere` | The players who are in another place of the world, for a map or a card: number, color, name, head, hearts, magic, room or area, place on the world's map. |
| `GoTo(number)`, `CanGoTo(number)` | Takes this device's player to another one, wherever they are; whether he can now, or why not. |
| `Nearest(x, y)` | The closest one standing: who an enemy of yours should go for. |
| `StayTogether` | On several devices, the players go everywhere together, as around one screen. For a rule whose figures must be the same for all. |
| `HaveViews` | Each player of this device has a view of their own (a split screen). |

What each one has of their own: their place, hearts, magic, item in hand, color. What belongs to all: the items found, rupees, bombs, arrows,
keys, the hearts' number, the story. A player with no heart left lies there five seconds, then comes back beside another one.

### A player who is out

Your mod can decide otherwise. `Player.GettingUp` comes as one of them is about to stand again, or as somebody comes into the game:

```csharp
int lives = 3;
Game.Events.Player.GettingUp.Subscribe(e =>
{
    if (e.IsNew)
        return;                                                // somebody comes into the game
    if (lives > 1)
        lives--;                                               // they stand again, with three hearts (e.Health)
    else
        e.StaysOut = true;                                     // they watch the others until the end
});
```

Who is out becomes a spectator: no Link of theirs in the world, nothing they can touch. They follow one of those who stand (L and R: another one), look
around the whole room or area with the cross, and show a place to everybody with Y. Triforge tells them their buttons. `IsSpectator` says it, `Watch()` puts
somebody out at once, and `GetUp(health)` brings them back. When nobody stands any more, the game ends as usual.

Nobody has to give a name: around one screen `Name` is empty, and the color says who is who. On several devices it is the name the player wrote, else
their device's. Two players may have the same one, and it may change at any time: for what you show, never for what the game does.

On several devices, the players talk with small pictures, phrases and a few words over their Links
([Controls](Controls#talking-to-the-other-players)): a mod has nothing to do for it.

`Input.Read` is about the first player's buttons. The others' come one after the other in `Input.ReadOther`, and `Held` tells what one of them holds
now. In both, `MapButton` is the button that opens the map for that player: X, or Select while X uses an item. The items (`Player.ItemUsing`) come for every player already:

```csharp
Game.Events.Input.ReadOther.Subscribe(e =>
{
    if ((e.Held & ~e.Previous & Buttons.L) != 0)
    {
        e.Player.Do(link => link.Damage(8));
        e.Held &= ~Buttons.L;                                  // the game does not see that button
    }
});
```

The game's maps show every player, in their color, and so do the maps the engine draws for a mod's world or dungeon. A map your mod draws itself
can do the same with `Head` (their head, 16 x 16) and `Room` (the room they are in; null outdoors):

```csharp
void DrawPlayers(int mapX, int mapY)                          // a map at 1 pixel for 16 of the world
{
    foreach (var player in Game.Players.Links)
        Game.Graphics.DrawScreen(player.Head, 0, mapX + player.X / 16 - 8, mapY + player.Y / 16 - 8);
}
```

With one screen for all, the camera stands back as the players spread out, up to about twice as far, and comes back as they gather. A mod has
nothing to do; `Game.Camera.Zoom` says how far it is.

What a mod draws in the world shows in each player's view, at its place there; what it puts on the HUD shows in each view too. Its cards and its
screens show once, over the whole window.

On the same network, every device runs the same game at the same time, mods too: a mod must do the same thing everywhere. Use `Game.Random`,
never the clock of the computer or a file of its own, to decide what happens in the game.

## Each in their own file

Triforge plays together in the manner of Minecraft: one game is the **server**, the others join it. Every mod has
two parts, and the engine makes them talk whether the player is alone, hosting or joined.

- The **server part** (`LoadServer`) decides the mod's world: what the weather is, where a treasure lies, who won.
- The **player part** (`Load`) runs on every player's PC: it shows what the server decided and asks it for things.

Playing alone, the game is its own server and messages arrive at once: a mod written this way works alone and
together with the same code.

### The two parts

```csharp
public sealed class Tide { public bool High { get; set; } }
public sealed class RaiseTide { }

public sealed class TideMod : Mod
{
    public override string Id => "Tide";
    public override string Name => "Tide";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Me";
    public override string Description => "The tide, the same for every player.";

    // on the server: the tide is decided here
    public override void LoadServer(ModServer server)
    {
        var tide = new Tide();
        server.Share("tide", () => tide);                          // sent to every player while it changes
        server.On<RaiseTide>("raise", (player, request) => tide = new Tide { High = true });
        server.PlayerJoined.Subscribe(player => server.Print($"{player.Name} joined"));
    }

    // on every player's PC: the tide is shown and asked for
    public override void Load(ModContext context)
    {
        context.Server.OnShared<Tide>("tide", tide => Game.Graphics.Grade.Blue = tide.High ? 1.2f : 1f);
        Game.Events.Player.Died.Subscribe(e => context.Server.Send("raise", new RaiseTide()));
    }
}
```

`LoadServer` must be written by every mod. A mod with nothing to decide leaves it empty.

### Messages

A message is any class with public properties. It is named by a key, the same on both sides.

| On the server ([ModServer](ModServer)) | What it does |
|---|---|
| `Share(key, state, perSecond)` | A state sent to every player while it changes, and whole to each player who comes. |
| `Send(key, message)`, `Send(player, key, message)` | A message to every player, or to one. |
| `On<T>(key, (player, message) => ...)` | A player's request. |
| `Frame`, `PlayerJoined`, `PlayerLeft`, `Players` | The server's time and its players. |

| On a player's PC ([ServerLink](ServerLink), `context.Server`) | What it does |
|---|---|
| `OnShared<T>(key, apply)` | The server's state, each time it changes. |
| `On<T>(key, handler)` | A message from the server. |
| `Send(key, message)` | A request to the server. |
| `IsRemote` | True when the server is another PC. |

### The players

```csharp
foreach (var player in Game.Players.All)
    context.Log($"{player.Name} ({player.Color}), ping {player.Ping} ms, here: {player.IsHere}");
Game.Players.Joined.Subscribe(player => Game.Texts.Show($"{player.Name} is here!"));
Game.Players.ShowsLinks = true;          // the other players' Links drawn where they play the same place
```

`Game.Time` and `Game.Weather` are the server's: the same for everyone.

### The rules of playing together

- Nothing but messages goes over the network: never a file. Each player has the game and the mods themselves.
- Joining needs the same game and exactly the same mods at the same versions; a difference is refused, with a
  line for each.
- A player speaks only for themselves; the server checks. Never trust what a player part sends: check it in the
  server part.
- A dedicated server loads the same mods and runs their server parts with no player of its
  own: a server part must never need `Game.Link` or the screen. `server.IsDedicated` says so; `server.Command`
  adds a command to its console.

### Lower down

`Game.Net` is the session itself, for the mods that need more: typed messages between players, actors shared with
their look ([NetSession](NetSession)), the games heard on the local network, a transport of one's own.

## Good to know

- Test alone first: the two parts run in the same game and talk at once.
