using System;
using System.Collections.Generic;

namespace Triforge.Presentation.Input;

/// <summary>A game found on the local network.</summary>
/// <param name="Id">the same as long as it is that device's</param>
/// <param name="Name">whose it is: the name they chose, or their device's</param>
/// <param name="Players">how many play</param>
/// <param name="Version">its Triforge</param>
/// <param name="Where">its address, for the program</param>
internal sealed record FoundGame(string Id, string Name, int Players, string Version, object Where)
{
    public bool Full => Players >= Party.Most;
}

/// <summary>Where this device is with the others of its network.</summary>
internal enum NetState
{
    /// <summary>It plays for itself.</summary>
    Off,
    /// <summary>The others may join the game played here.</summary>
    Open,
    /// <summary>A game was chosen: on its way.</summary>
    Joining,
    /// <summary>It was not let in (<see cref="NetParty.Why"/>).</summary>
    Refused,
    /// <summary>It plays in another device's game.</summary>
    Joined,
    /// <summary>It was in a game, and the network is lost: it tries again by itself.</summary>
    Lost,
    /// <summary>The game it was in is over for it (<see cref="NetParty.Why"/>).</summary>
    Over,
}

/// <summary>Whether a player can go to another one now, or why not (the API's PlayerReach, in the same order).</summary>
internal enum CanGo { Yes, NotPlaying, YouAreBusy, TheyAreBusy }

/// <summary>What is said to everybody of a player of another device.</summary>
internal enum NetNews : byte { Joined, Back, Left, Lost }

/// <summary>
/// Playing together, each on a device of their own, on the same network: what the screens see of it and ask of it. The program does it
/// (<see cref="Now"/>).
/// </summary>
internal abstract class NetParty
{
    /// <summary>The program's; null: it has none (the tools).</summary>
    public static NetParty Now { get; protected set; }

    /// <summary>The game goes on under every screen: others play in it.</summary>
    public static bool Running => Now is { State: NetState.Joined or NetState.Lost or NetState.Over } or { State: NetState.Open, HasGuests: true };
    /// <summary>Another device plays in the game open here.</summary>
    protected abstract bool HasGuests { get; }
    /// <summary>On its way, and let in: the game begins as soon as it goes on there (a menu is open: its players come in one by one).</summary>
    public bool IsLetIn { get; protected set; }
    /// <summary>This device plays in another's game.</summary>
    public static bool IsGuest => Now is { State: NetState.Joined or NetState.Lost or NetState.Over };
    /// <summary>The others may join the game played here.</summary>
    public static bool IsOpen => Now is { State: NetState.Open };

    /// <summary>This Triforge's version, as a game found has its own.</summary>
    public static string Version { get; protected set; } = "";

    public NetState State { get; protected set; }

    /// <summary>What the others call this player: the name they chose, or their device's.</summary>
    public abstract string MyName { get; }
    /// <summary>Asks the player for it; an empty one: the device's again.</summary>
    public abstract void AskName();

    /// <summary>The one whose game is joined.</summary>
    public string HostName { get; protected set; } = "";

    /// <summary>Why it was not let in, or is out, in lines for the player.</summary>
    public IReadOnlyList<string> Why { get; protected set; } = Array.Empty<string>();

    /// <summary>Lets the others of the network join the game played here; false: it cannot (<see cref="Why"/>).</summary>
    public abstract bool Open();
    /// <summary>No longer: those who joined are told.</summary>
    public abstract void Close();

    /// <summary>The games found, while <see cref="Search"/> is on.</summary>
    public abstract IReadOnlyList<FoundGame> Games { get; }
    public abstract void Search(bool on);
    public abstract void Join(FoundGame game);
    /// <summary>Out of the game joined (or on its way), back to the player's own.</summary>
    public abstract void Leave();

    /// <summary>This device's player goes to that one (0: the first), wherever they are, as soon as both have a hand free. False: not now.</summary>
    public abstract bool GoTo(int player);
    /// <summary>Whether he could now.</summary>
    public abstract CanGo CanGoTo(int player);

    /// <summary>Opens what can be said to the players of the other devices.</summary>
    public abstract void Talk();

    /// <summary>In another's game: the next color, or the one before.</summary>
    public abstract void ChangeColor(int way);
}
