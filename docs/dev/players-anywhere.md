# Players anywhere in the world

Notes for whoever reviews or goes on with this change: what it does, how, why it is made this way, what was tried, and what was not.
It is made on 1.13.0 (d658c6a). It changes the core of playing together, so nothing here is meant as settled: what you would rather have
another way is in [Choices you may want to change](#choices-you-may-want-to-change).

## In short

In 1.13.0 the game's memory holds one place, so whoever takes a door takes everybody along. With this change:

- **Several devices of the same network**: each player goes wherever he likes: another area, another dungeon, the other world. While apart, each
  device plays only its own player's place, by itself, and only small messages go over the network. When players are in the same place again,
  their devices run in step frame by frame, as in 1.13.0.
- **It works without the host too**: two who joined can meet anywhere, with the host elsewhere.
- **Go to a player**: in the Players menu, or from the players' map.
- **The players' map**: pages for the dungeon, the Light World and the Dark World, with a card for each player.
- **Split screen on one device is as in 1.13.0**: those players go through doors together. The code can take them apart, but it is not switched on
  (see [Split screen](#split-screen-in-the-code-not-switched-on)).
- **One player alone** goes the way he did: `Worlds.Run` is only used with several players of a network.

## How it works on several devices

### Going apart

1. All who are together run the same game in step, as before. In a frame in which somebody takes a way out, `Worlds.Run` plays that frame again
   from its beginning in two games: one with him, one with those who stay (`Worlds.Part`). To do so, a copy of the game is made before each frame
   while two or more are together (`PortState.Aside`).
2. As it follows from the frame alone, every device sees it at the same frame. Nothing has to be sent or agreed on.
3. Each device keeps the game its own player is in and drops the other (`Worlds.GoApart`).

A menu, a map or a potion does not take anybody away: both devices run both games until it is closed, so nothing is sent then either.

### While apart

- Ten times a second, may be lost: where each player is, hearts, magic, dungeon (`LanMessage.Where`, `LanWhere`). The game's maps show them from it.
- When it changes, never lost: the game file they share (`LanMessage.File`). Rupees, bombs, arrows, heart containers and keys go as "so many more or
  less", so that two who find something at once both count. Items, chests and the story go as they are. The host numbers these changes, so that
  none is lost or counted twice when somebody meets, leaves or takes the lead.
- The weather, the clock and all else a mod does belong to each place, and may differ until the players meet.

### Leaders

Every place has a **leader**. His device plays it, and the devices of those who are there follow it as they follow the host in 1.13.0.

- The host leads wherever it is. Elsewhere, whoever was there first does.
- When a leader walks off, the first of those who stayed goes on from that frame. All of them know it from the frame itself.
- Two devices that are not the host's talk through it: it only passes their messages on (`LanMessage.Pass`). So there are no new connections
  between devices: each still talks to the host only.
- A leader who is not heard for 3 seconds: each who followed goes on alone, and they meet again if they are in the same place.

### Meeting

1. A leader sees from `Where` that another leader is in the same place. The host has the others come to it; between two others, the one who was
   there first does.
2. `Come` asks for the other one's Link, `Here` brings it. When the one who comes to the host was there first, the whole place comes with it.
3. At a frame of the leader's, the Link is let in and the state of the place goes to his device, with `LanChange.Met`. This is the same path as for
   somebody who joins. It is about 80 KB.
4. From that frame on they run in step, the mods' data, the clock and the weather included.

Who was there first keeps the place: its enemies, what lies on the ground, its puzzles. `Stay` is the answer when they missed each other (one of them
walked on in the meantime).

### Two players on one device, others on theirs

Only the host's device can have two or more players, as in 1.13.0. One device plays one place, so they go together: where one of them takes a door,
the other comes along, and the players of the other devices stay where they are. Their word of each frame says so (`LocalPlayers.WithFirst`), so
every device does the same with it. They cannot use "Go to a player" (others can go to them), and an item menu opens for both.

### Go to a player

- He asks the leader of the place the other one is in (`Go`, with his own Link). The leader lets him in beside that player as soon as both stand free,
  and sends the place as at any meeting. When he was there already, `Went` says it is done.
- The host does not follow anybody, so it takes the place over instead (`Come` with the place -1).
- It is tried for five seconds, then a note says that the player cannot be reached.
- He keeps his own hearts, magic and item in hand. A leader who goes tells those who followed him his last frame (`Goes`).

## Split screen: in the code, not switched on

`Worlds` can hold one whole game for each place somebody of one device is in, and run them all each frame. This works, but only a test tool of mine
switched it on (`Worlds.Allowed`, which the network alone sets here). It is off because:

- a mod keeps one state for all places, so its weather or its rooms get mixed up between them;
- each more place costs one more game a frame;
- bits of the wrong room can show at the edge of a view while somebody walks from room to room.

## For mods (API 14.44, additions only)

14.43 is left for pull request 161 (two fingers on every map).

- `Game.Players.Links` holds the players who are where `Current` is. **New: `Game.Players.Elsewhere`**, the others (`PlayerElsewhere`), for maps and cards.
- `LinkPlayer.Number` is the player's own number wherever the others are. It is no longer the same as the place in `Links`.
- `Game.Players.GoTo(number)` and `CanGoTo(number)` (`PlayerReach`).
- What a mod may rely on: in one place, all devices compute the same, as in 1.13.0. In different places they do not, and a mod's file data
  (`ModContext.FileData`) comes from the place's leader when players meet. What is to be shared by all of the file at any time belongs in the game file.

## Where in the code

| File | What |
|---|---|
| `Triforge.Engine/Play/Worlds.cs` (new) | The games of the places: parting, meeting, the shared game file, one player to another. |
| `Triforge.Game/.../PortState.Aside.cs` (new) | A whole game kept aside in memory: copied each frame, or exchanged with the one that plays. |
| `Triforge.Game/.../Partners.Worlds.cs` (new) | A Link taken out of a game, or let into one. |
| `Triforge.Engine/Play/LocalPlayers.cs` | Who is elsewhere, in each player's word of the frame (`Elsewhere`, `FirstElsewhere`, `WithFirst`). |
| `Triforge/Host/Lan/LanPlay.Apart.cs` (new) | Leaders, meeting, where everybody is, the game file, going to a player. |
| `Triforge/Host/Lan/LanMessages.cs`, `LanPlay.Open.cs`, `LanPlay.Guest.cs` | The new messages; a guest who leads does what the host does. |
| `Triforge/Host/GameRunner.cs` | `Worlds.Run` in place of `RunFrame` while several play on a network. |
| `Triforge/Host/Panel/PlayersMapScreen.cs`, `PanelPainter.Players.cs` (new) | The players' map. |
| `Triforge.Presentation/Ui/PlayersScreen.cs` | "Go to a player" and "Everyone on the map". |
| `Triforge.Api/Net/PlayerElsewhere.cs` (new), `GamePlayers.cs` | The API. |

A good order to read it: `Worlds.Run` and `Part`, then `LanPlay.Apart.cs` from `AfterFrameApart` on, then the rest.

**The network's messages have changed.** A device with this change and one with 1.13.0 must not play together. The check that both have the same
version does that, provided that the version number goes up with the release.

## What it costs

Measured on a cloud PC, without drawing:

- apart: nothing more than playing alone, but for the messages;
- together: the copy of the game before each frame, 0.15 ms. All of it is about 0.2 ms a frame.

Not measured on a phone, a Fire Stick or any other weak device.

## What was tried

All with scripted players, on **one computer**: two to four copies of the real game, talking over its own network.

- Out of a dungeon and back in, as the host and as one who joined; one in the Dark World, one in Hyrule Castle, meeting in the Light World.
- Three and four devices: two meet without the host; the leader leaves and comes back; the host comes to a place another one leads; two pairs meet.
- A bad connection: 20 to 60 ms of delay and 5 of 100 packets lost.
- A leader's device killed (the one who followed plays on after about 3 seconds); a leader who leaves the game (the others are together again after
  about a second).
- Rupees, bombs, a sword and a chest changed on several devices at once while apart: the same on all of them afterwards.
- The item menu open on one while another plays or walks out; death while apart.
- Going to a player as a follower, a leader and the host, also with the bad connection; from an open dungeon map.
- The host with two players and two more devices: three places at once, then all four together again.
- With mods: Immersive Hyrule on two and three devices (the same clock and weather seed from the meeting on), Open Dungeons on two.

## What was not tried, or is known to be missing

- **Real devices**: Wi-Fi between two machines, Android, a Fire Stick.
- **Real people.** Nobody has played it for longer than a scripted trial.
- Bosses and story scenes while apart, and followers (Zelda, the thief's chest) while going to a player.
- The delay two devices feel when their messages go through the host.
- The network lost while apart, and "save and quit" while apart (it leaves the game; written, not tried).
- Small keys used by two players in different rooms of one dungeon (written, not tried).
- Saved states, the rewind and replays of a game in which players were apart.
- A sword, shield or tunic another player found shows its new color only after the next door.
- After my test tool warped a leading player and the one who followed him, on one device only and between two frames, the follower asked for the state
  about five times within 4 seconds before both were in step again. Doors did not do this. A mod that warps Link in the same way on one device only
  would probably see it too.

## Choices you may want to change

- **What is shared while apart.** Now the whole game file, as if they were together. A key found in one dungeon helps whoever is there.
- **Who keeps a place** where two meet: whoever was there first, not the host.
- **Going to a player** is always allowed, also into a dungeon the other one has not been in. An option of the host's, or a price, would be easy to add
  in `LanPlay.CanGoTo`.
- **The host passes on** what two others say to each other. It is simple and needs no connection between them, but costs them its delay. If you are
  working on play over the internet, this and `LanPlay.Apart.cs` are where it touches your work: nothing was done for it here.
- **Split screen** stays together until mods can keep a state for each place.
- **No option** turns this off: on a network the players are always free to go. If you want the old way as a choice, setting `Worlds.Allowed` to false in
  `LanPlay.WhoIsAway` should do it (not tried).
