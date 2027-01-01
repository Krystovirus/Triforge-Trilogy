using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// One of the Links of the file being played (<see cref="GamePlayers.Links"/>). Each has their own place, hearts, magic, item in hand and
/// color; the items found, the rupees, the bombs, the arrows and the keys belong to all of them.
/// </summary>
public sealed class LinkPlayer
{
    private readonly int _index;

    internal LinkPlayer(int index) => _index = index;

    /// <summary>The player's number, from 1.</summary>
    public int Number => Player + 1;

    // (his place among all the players: some may be elsewhere)
    private int Player => IsPlaying ? Engine.Play.Worlds.PlayerOf(_index) : _index;

    /// <summary>They are in the game (a player may come and go at any time).</summary>
    public bool IsPlaying => _index < Partners.Count;

    /// <summary>The color they chose: their tunic, and their corner of the picture.</summary>
    public PlayerColor Color => (PlayerColor)Presentation.Input.Party.ColorOf(Player);

    /// <summary>
    /// The name they go by, playing on several devices of the same network: the one they wrote, else their device's. Empty when nobody is on another
    /// device: around one screen nobody gives a name, the players know each other by their <see cref="Color"/>. For what is shown, never for what the
    /// game does: a player may change it at any time.
    /// </summary>
    public string Name => IsPlaying ? Presentation.Input.Party.NameOf(Player) : "";

    /// <summary><c>Game.Link</c> is this one now.</summary>
    public bool IsCurrent => Partners.Here == _index;

    /// <summary>Their place along x in world pixels: the left of their 16 x 16 body.</summary>
    public int X => IsPlaying ? Partners.X(_index) : 0;

    /// <summary>Their place along y in world pixels: the top of their 16 x 16 body.</summary>
    public int Y => IsPlaying ? Partners.Y(_index) : 0;

    /// <summary>The room they are in: the place's, or in a big room of a mod's the part of it under their feet. Null: outdoors.</summary>
    public Room Room => WorldRegistry.Instance.IsIndoors ? WorldRegistry.Instance.Rooms[RoomNumber] : null;
    internal int RoomNumber => IsPlaying ? Partners.RoomOf(_index) : RoomStore.Here;

    /// <summary>
    /// Their head, 16 x 16, in their color: their mark on a map of the mod's own. The game's maps show every player by themselves.
    /// <code>
    /// int mapX = 40, mapY = 30;   // where the map is on the screen: a pixel for 16 of the world
    /// foreach (var player in Game.Players.Links)
    ///     Game.Graphics.DrawScreen(player.Head, 0, mapX + player.X / 16 - 8, mapY + player.Y / 16 - 8);
    /// </code>
    /// </summary>
    public ModImage Head => Modding.PartnerPictures.Head(Color);

    /// <summary>
    /// The buttons they hold, as the game has them this frame. To take a button before the game does: <see cref="EventHub.InputEvents.Read"/> and
    /// <see cref="EventHub.InputEvents.ReadOther"/>.
    /// </summary>
    public Buttons Held => !IsPlaying ? Buttons.None : _index == 0 ? Modding.ModHooks.TakenButtons : (Buttons)(Partners.Held(_index) & (0xfff | FourthItem.Button));

    /// <summary>The way they face.</summary>
    public Facing Facing => (Facing)(Value(0x2F) >> 1 & 3);

    /// <summary>The floor they are on in rooms with two levels: 0 the upper, 1 the lower.</summary>
    public int Floor => Value(0xEE);

    /// <summary>Their body, 16 x 16 at their feet.</summary>
    public Box HitBox => new(X, Y + 8, 16, 16);

    /// <summary>Their health in eighths of a heart (8: one heart), up to <see cref="PlayerCharacter.MaxHealth"/>, the same for all.</summary>
    public int Health => IsPlaying ? Partners.Health(_index) : 0;

    /// <summary>Their magic (a full meter: 128, or <c>Game.Link.Limits.MaxMagic</c>).</summary>
    public int Magic => IsPlaying ? Partners.Magic(_index) : 0;

    /// <summary>
    /// They lost their last heart: they lie there five seconds, then come back beside another one (<see cref="EventHub.PlayerEvents.GettingUp"/>),
    /// or they are out and watch (<see cref="IsSpectator"/>). The game is over when nobody stands any more.
    /// </summary>
    public bool IsDown => IsPlaying && Partners.IsDown(_index);

    /// <summary>
    /// They are out until the end of the game, and watch the others: no Link of theirs in the world, nothing they can touch. Their view goes with
    /// one of those who stand (<see cref="Watched"/>; L and R: another one) or where they look with the cross, and they can show a place to all (Y).
    /// <see cref="X"/> and <see cref="Y"/> are then the place they see. <see cref="IsDown"/> is true as well.
    /// </summary>
    public bool IsSpectator => IsPlaying && Partners.IsSpectator(_index);

    /// <summary>The one a spectator's view goes with; null when they do not watch anybody: they play, or they look around by themselves.</summary>
    public LinkPlayer Watched => IsSpectator && !Partners.LooksAround(_index) ? GamePlayers.Instance.LinkOf(Partners.Watched(_index)) : null;

    /// <summary>
    /// They are out from now on, whatever hearts they have left: a spectator until the end of the game, or until <see cref="GetUp"/>. Nothing happens
    /// when nobody else stands.
    /// </summary>
    public void Watch() => Partners.Watch(_index);

    /// <summary>They stand again at once, spectator or not, beside the nearest of the others. Nothing happens to one who stands already.</summary>
    /// <param name="health">with so much health, in eighths of a heart</param>
    public void GetUp(int health = 24) => Partners.GetUp(_index, Math.Max(health, 1));

    /// <summary>How far they are from a place of the world, in pixels, from the middle of their body.</summary>
    public double DistanceTo(int x, int y) => Math.Sqrt(Math.Pow(X + 8 - x, 2) + Math.Pow(Y + 16 - y, 2));

    /// <summary>
    /// Does something to this one: <c>Game.Link</c> is them until <paramref name="what"/> is over, with everything it can do (heal, hurt, push,
    /// move, what they hold...). Not for what takes everybody elsewhere: another room, a scene.
    /// <code>
    /// Game.Players.Nearest(1200, 640).Do(link => link.Heal(8));
    /// </code>
    /// </summary>
    public void Do(Action<PlayerCharacter> what)
    {
        if (!IsPlaying)
            return;
        int home = Partners.Turn(_index);
        try { what(PlayerCharacter.Instance); }
        finally { Partners.Turn(home); }
    }

    /// <summary>The player's number and color, for logs.</summary>
    public override string ToString() => $"Player {Number} ({Color})";

    private int Value(int address) => IsPlaying ? Partners.Of(_index, address) : 0;
}
