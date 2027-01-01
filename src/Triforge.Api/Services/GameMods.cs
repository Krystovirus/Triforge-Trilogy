using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The mods running with this one, the mod itself included. A mod that builds on another names it in its
/// <see cref="Mod.Dependencies"/>; this tells what else is there, to go along with it when it is. All of them are there from
/// <see cref="Mod.PostLoad"/> on (during <see cref="Mod.Load"/>, those loaded before).
/// </summary>
public sealed class GameMods
{
    /// <summary>The one GameMods (<c>Game</c> gives it).</summary>
    internal static readonly GameMods Instance = new();

    private GameMods() { }

    /// <summary>Every mod running, in the order they loaded.</summary>
    public IReadOnlyList<Mod> All => ModLoader.There.ToList();

    /// <summary>The mod of that id (<see cref="Mod.Id"/>), null when it does not run.</summary>
    public Mod Find(string id) => ModLoader.There.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The mod of that id runs, in that version at least when one is given.</summary>
    public bool IsRunning(string id, Version atLeast = null) => Find(id) is { } mod && (atLeast == null || mod.Version >= atLeast);

    /// <summary>
    /// What runs now, mod by mod, with a print of its code: the same everywhere for the same file of the mod, another one as soon as its
    /// code is not the same. To keep with a score, a race, a challenge: what it was played with. The game data has its own
    /// (<see cref="GameData.Fingerprint"/>), and <see cref="Game.Version"/> is the game's.
    /// <code>
    /// var mods = Game.Mods.Fingerprints;                                  // List of (Id, Name, Version, Code)
    /// context.FileData.Set("PlayedWith", mods);                           // kept with the game file...
    /// bool same = mods.SequenceEqual(context.FileData.Get&lt;List&lt;ModFingerprint>>("PlayedWith"));   // ...and compared another day
    /// </code>
    /// </summary>
    public IReadOnlyList<ModFingerprint> Fingerprints => Triforge.Engine.Play.SessionFingerprint.ModsProvider?.Invoke()
        .Select(m => new ModFingerprint(m.Id, m.Name, m.Version, m.Code)).OrderBy(m => m.Id, StringComparer.Ordinal).ToArray() ?? Array.Empty<ModFingerprint>();

    // ---- what the mods offer each other

    /// <summary>
    /// What another mod offers, as an interface of this mod's own: it names the members it wants, as the other mod has them, and needs no
    /// reference to that mod. Null when the mod does not run or lacks one of them (the log says which), so this mod goes on without.
    /// <code>
    /// public interface ITowers
    /// {
    ///     int FloorNow { get; }
    ///     void AddGift(string name, Action take);
    /// }
    /// </code>
    /// <code>
    /// var towers = Game.Mods.Get&lt;ITowers&gt;("Towers");        // from PostLoad on
    /// if (towers != null) towers.AddGift("Feather", () => Game.Link.Health = 24);
    /// </code>
    /// Things of the game, of .NET and of the API pass as they are; an enum of a mod's own passes by its value, an object of its own as
    /// another interface that names its members.
    /// </summary>
    /// <param name="id">The other mod (<see cref="Mod.Id"/>).</param>
    public T Get<T>(string id) where T : class
    {
        if (!typeof(T).IsInterface || !typeof(T).IsVisible)
            throw new ArgumentException($"{typeof(T).Name} must be a public interface");
        if (Find(id) is not { } mod)
            return null;
        var missing = ModBridge.Missing(typeof(T), mod.Id);
        if (missing.Count == 0)
            return (T)ModBridge.Make(typeof(T), mod.Id, null);
        ModLog.Write(ModLoader.OwnerOf(typeof(T).Assembly)?.Id ?? "mods", ModLogLevel.Warning, $"{mod.Id} {mod.Version} does not offer {string.Join(", ", missing.Distinct())}");
        return null;
    }

    /// <summary>
    /// Calls one thing another mod offers, by its name. False: that mod does not run, or offers nothing of that name that takes this.
    /// <code>if (Game.Mods.TryCall("Towers", "FloorNow", out int floor)) context.Log($"on floor {floor}");</code>
    /// </summary>
    public bool TryCall<T>(string id, string name, out T back, params object[] given)
    {
        back = default;
        if (Find(id) == null || ModOffers.Find(id, name, given ?? new object[] { null }, out var args) is not { } offer)
            return false;
        if (!ModBridge.Convert(offer.Call(args), typeof(T), out object made))
            return false;
        back = made is T t ? t : default;
        return true;
    }

    /// <summary>The same for one that gives nothing back, or when that does not matter.</summary>
    public bool TryCall(string id, string name, params object[] given)
    {
        if (Find(id) == null || ModOffers.Find(id, name, given ?? new object[] { null }, out var args) is not { } offer)
            return false;
        offer.Call(args);
        return true;
    }

    /// <summary>All that a mod offers, to look at.</summary>
    public IReadOnlyList<ModOffer> OfferedBy(string id) => ModOffers.Of(id).ToArray();

    /// <summary>
    /// An event of another mod's by its name, "Towers.FloorCleared" (<see cref="ModContext.OfferEvent{T}"/>). It may be subscribed to before that
    /// mod has loaded; when it does not run, the event never happens.
    /// </summary>
    public GameEvent<T> Event<T>(string name) => ModOffers.Event<T>(name);

    /// <summary>
    /// Changes a value of another mod's each time it asks for it (<see cref="ModContext.Ask{T}"/>): given the value, gives the new one back.
    /// Several mods may change the same one, one after the other. Disposing what it returns ends it.
    /// <code>Game.Mods.Change&lt;int&gt;("Towers.Price", price => price / 2);</code>
    /// </summary>
    /// <param name="name">The mod's id and the value's name: "Towers.Price".</param>
    /// <param name="change">Is given the value, gives the new one.</param>
    /// <param name="order">Before or after the other mods.</param>
    public IDisposable Change<T>(string name, Func<T, T> change, HandlerOrder order = HandlerOrder.Normal) => ModOffers.Value<T>(name).Add(change, order);
}

/// <summary>A mod that runs, and the print of its code (<see cref="GameMods.Fingerprints"/>).</summary>
/// <param name="Id">Its <see cref="Mod.Id"/>.</param>
/// <param name="Name">Its name.</param>
/// <param name="Version">Its version.</param>
/// <param name="Code">Sixteen characters of its code's SHA-256.</param>
public sealed record ModFingerprint(string Id, string Name, string Version, string Code);
