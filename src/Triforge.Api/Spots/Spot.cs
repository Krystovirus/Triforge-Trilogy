using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>What starts a <see cref="Spot"/>. Several together: any of them does.</summary>
[Flags]
public enum SpotCause
{
    /// <summary>Only a mod's own call (<see cref="Spot.Start"/>, <see cref="Spot.Set"/>).</summary>
    None = 0,
    /// <summary>Link stands on it.</summary>
    Link = 1 << 0,
    /// <summary>A block rests on it, one of the room's or one of the Cane of Somaria.</summary>
    Block = 1 << 1,
    /// <summary>An enemy stands on it.</summary>
    Enemy = 1 << 2,
    /// <summary>A companion stands on it.</summary>
    Companion = 1 << 3,
    /// <summary>A weapon hits it (<see cref="SpotKind.HitBy"/>).</summary>
    Hit = 1 << 4,
    /// <summary>Link, facing it or on it, presses A.</summary>
    Action = 1 << 5,
    /// <summary>One of the room's torches there burns.</summary>
    Torch = 1 << 6,
    /// <summary>A mod started it.</summary>
    Mod = 1 << 7,

    /// <summary>Anything heavy: Link, a block, an enemy, a companion.</summary>
    Weight = Link | Block | Enemy | Companion,
}

/// <summary>How a <see cref="Spot"/> goes on and off (<see cref="SpotKind.Mode"/>).</summary>
public enum SpotMode
{
    /// <summary>On once started, and it stays on (<see cref="SpotKind.OffAfter"/>: for a time).</summary>
    Stays,
    /// <summary>On only while something is on it: a plate to be held down.</summary>
    WhileHeld,
    /// <summary>On, off, on: the other way each time.</summary>
    Toggles,
    /// <summary>It never stays on: <see cref="SpotKind.Started"/> each time.</summary>
    Repeats,
}

/// <summary>How long a <see cref="Spot"/> stays as it is (<see cref="SpotKind.Remembers"/>).</summary>
public enum SpotMemory
{
    /// <summary>Until Link comes back into the room or the area: then it is off again.</summary>
    Visit,
    /// <summary>For good, in the game file.</summary>
    File,
}

/// <summary>
/// A kind of thing that answers to Link (<see cref="ModContext.AddSpot"/>): a floor plate, a switch only fire works, a stone to push something onto. It carries its own
/// causes (<see cref="Causes"/>), conditions (<see cref="Refuses"/>) and effects (<see cref="TurnedOn"/>...), so each one placed (<see cref="Place(RoomId, int, int, string)"/>)
/// works by itself, wherever it is.
/// <code>
/// var plate = context.AddSpot("plate");
/// plate.Causes = SpotCause.Weight;
/// plate.Mode = SpotMode.WhileHeld;
/// plate.TurnedOn = s => { if (s.Others.AllOn) Game.World.Rooms.OpenShutters(); };
/// plate.Place(RoomId.Sanctuary, 200, 160, group: "gate");
/// plate.Place(RoomId.Sanctuary, 296, 160, group: "gate");
/// </code>
/// </summary>
public sealed class SpotKind
{
    internal SpotKind(Mod mod, string id, string name) => (Mod, Id, Name) = (mod, id, name ?? id);

    /// <summary>The mod it is from.</summary>
    public Mod Mod { get; }
    /// <summary>Its id in the mod.</summary>
    public string Id { get; }
    /// <summary>Its id among all mods' ("MyMod.plate").</summary>
    public string FullId => Mod == null ? Id : $"{Mod.Id}.{Id}";
    /// <summary>Its name, for the log.</summary>
    public string Name { get; set; }

    /// <summary>Its size, pixels.</summary>
    public int Width { get; set; } = 16;
    /// <summary>Its height, pixels.</summary>
    public int Height { get; set; } = 16;

    // ---- causes

    /// <summary>What starts it (default: Link stepping on it).</summary>
    public SpotCause Causes { get; set; } = SpotCause.Link;
    /// <summary>With <see cref="SpotCause.Hit"/>: what must hit it (default: anything).</summary>
    public BlowKind HitBy { get; set; } = BlowKind.Any;
    /// <summary>With <see cref="SpotCause.Hit"/>: does this very blow count? Null: each of <see cref="HitBy"/>.</summary>
    public Func<Spot, Blow, bool> CanHit { get; set; }

    // ---- conditions

    /// <summary>Why it does not start now ("the lamp is missing"), or null: it does. The answer shows in <see cref="SpotRegistry.Trace"/>.</summary>
    public Func<Spot, string> Refuses { get; set; }
    /// <summary>It answers only when Link has this item.</summary>
    public ItemId? Needs { get; set; }

    // ---- effects

    /// <summary>How it goes on and off.</summary>
    public SpotMode Mode { get; set; }
    /// <summary>It goes off by itself after so many frames (60 a second); null: it doesn't.</summary>
    public int? OffAfter { get; set; }
    /// <summary>How long it stays as it is.</summary>
    public SpotMemory Remembers { get; set; }
    /// <summary>It is started, by what: each time, also when it is on already or never stays on.</summary>
    public Action<Spot, SpotCause> Started { get; set; }
    /// <summary>It goes on.</summary>
    public Action<Spot> TurnedOn { get; set; }
    /// <summary>It goes off.</summary>
    public Action<Spot> TurnedOff { get; set; }
    /// <summary>
    /// Link comes to where it is, and it is on still (<see cref="SpotMemory.File"/>): show what it changed, such as an open way, without giving its reward again.
    /// </summary>
    public Action<Spot> ShownOn { get; set; }
    /// <summary>Each frame while Link is where it is.</summary>
    public Action<Spot> Updated { get; set; }
    /// <summary>The sound as it goes on.</summary>
    public SoundEffect? SoundOn { get; set; }
    /// <summary>The sound as it goes off.</summary>
    public SoundEffect? SoundOff { get; set; }

    // ---- looks

    /// <summary>Its picture on the ground, under Link; null: none.</summary>
    public ModImage Picture { get; set; }
    /// <summary>Its picture while it is on; null: <see cref="Picture"/>.</summary>
    public ModImage PictureOn { get; set; }
    /// <summary>The ground there made of tiles, of any place (<see cref="TilePatch"/>); null: as it is.</summary>
    public TilePatch Tiles { get; set; }
    /// <summary>The ground while it is on; null: <see cref="Tiles"/>.</summary>
    public TilePatch TilesOn { get; set; }

    /// <summary>
    /// One of them in a room, at a place in it (pixels, 0-511). <paramref name="group"/>: a name it shares with others of any kind, to count them
    /// (<see cref="Spot.Others"/>, <see cref="SpotRegistry.Group"/>). It is there from now on, each time Link comes.
    /// </summary>
    public Spot Place(RoomId room, int x, int y, string group = null) => SpotRegistry.Instance.Add(new Spot(this, room, null, null, x, y, group));

    /// <summary>The same outdoors, in an area of the game (pixels from its top left corner).</summary>
    public Spot Place(AreaId area, int x, int y, string group = null)
    {
        int n = (int)area;
        return PlaceOutdoors(null, (n & 7) * 512 + x, (n >> 3 & 7) * 512 + y, group, (n & 0x40) != 0);
    }

    /// <summary>The same outdoors at a world position, in a mod's world (null: the game's).</summary>
    public Spot PlaceOutdoors(ModWorld world, int x, int y, string group = null, bool darkWorld = false) =>
        SpotRegistry.Instance.Add(new Spot(this, null, world, darkWorld, x, y, group));

    /// <summary>Its full id.</summary>
    public override string ToString() => FullId;
}

/// <summary>One thing placed that answers to Link (<see cref="SpotKind"/>).</summary>
public sealed class Spot : IPlaced
{
    internal bool Here, Held, Shows;
    internal int Left;
    internal SpotCause By;
    internal bool? Laid;

    internal Spot(SpotKind kind, RoomId? room, ModWorld world, bool? dark, int x, int y, string group) =>
        (Kind, Room, World, DarkWorld, PlaceX, PlaceY, GroupName, HomeX, HomeY) = (kind, room, world, dark == true, x, y, group, x, y);
    internal int HomeX { get; }
    internal int HomeY { get; }

    /// <summary>Its kind.</summary>
    public SpotKind Kind { get; }
    /// <summary>The room it is in; null: outdoors.</summary>
    public RoomId? Room { get; }
    /// <summary>Outdoors: the mod's world it is in; null: the game's.</summary>
    public ModWorld World { get; }
    /// <summary>Outdoors: it is in the game's Dark World.</summary>
    public bool DarkWorld { get; }
    internal int PlaceX { get; private set; }
    internal int PlaceY { get; private set; }
    /// <summary>The name it shares with others; null: none.</summary>
    public string GroupName { get; }
    /// <summary>On which floor of the room (0 the upper one); null: on both.</summary>
    public int? OnFloor
    {
        get => _onFloor;
        set
        {
            string was = Key;
            _onFloor = value;
            if (!Here && Key != was)
                SpotRegistry.Instance.Recall(this);
        }
    }
    private int? _onFloor;
    /// <summary>Anything of the mod's own.</summary>
    public object Tag { get; set; }

    /// <summary>Where it is, x (world pixels, its top left). Set: it is moved there.</summary>
    public int X
    {
        get => Room is { } r ? RoomRegistry.Instance.WorldX(RoomLinks.Played((int)r), PlaceX) : PlaceX;
        set => PlaceX += value - X;
    }
    /// <summary>Where it is, y.</summary>
    public int Y
    {
        get => Room is { } r ? RoomRegistry.Instance.WorldY(RoomLinks.Played((int)r), PlaceY) : PlaceY;
        set => PlaceY += value - Y;
    }
    /// <summary>Its height above the ground: none.</summary>
    public int Z { get => 0; set { } }
    /// <summary>Its floor: <see cref="OnFloor"/>, or Link's.</summary>
    public int Floor { get => OnFloor ?? ZeldaGame.Ram.link_is_on_lower_level; set => OnFloor = value; }
    /// <summary>Its place and size (world pixels).</summary>
    public Box Area => new(X, Y, Kind.Width, Kind.Height);

    /// <summary>It is on.</summary>
    public bool IsOn { get; internal set; }
    /// <summary>Link is where it is: it works.</summary>
    public bool IsHere => Here;
    /// <summary>What started it last.</summary>
    public SpotCause LastCause { get; internal set; }
    /// <summary>The blow that hit it last (<see cref="SpotCause.Hit"/>); null: none.</summary>
    public Blow LastBlow { get; internal set; }

    /// <summary>All of its group, itself too (alone when it has none).</summary>
    public SpotGroup Others => SpotRegistry.Instance.GroupOf(this);

    /// <summary>Starts it, its conditions asked. False: it refuses (<see cref="SpotRegistry.Trace"/> tells why).</summary>
    public bool Start() => SpotRunner.Start(this, SpotCause.Mod);

    /// <summary>On or off at once, no conditions asked; <paramref name="quiet"/>: nothing else happens, no sound, no effects.</summary>
    public void Set(bool on, bool quiet = false) => SpotRunner.Turn(this, on, quiet);

    /// <summary>Gone for good.</summary>
    public void Remove() => SpotRegistry.Instance.Remove(this);

    internal string Key => $"{Kind.FullId}@{(Room is { } r ? $"room {(int)r:x}" : $"{World?.Id ?? (DarkWorld ? "dark" : "light")}")},{HomeX},{HomeY}{(OnFloor == 1 ? ",1" : "")}";
    /// <summary>Its kind and place, for a log.</summary>
    public override string ToString() => $"{Kind.Name} at {PlaceX},{PlaceY}{(Room is { } r ? $" of {r}" : "")}";
}

/// <summary>Spots that share a name (<see cref="SpotRegistry.Group"/>), counted.</summary>
public sealed class SpotGroup : IEnumerable<Spot>
{
    private readonly List<Spot> _all;
    internal SpotGroup(string name, List<Spot> all, List<Spot> order) => (Name, _all, Order) = (name, all, order);

    /// <summary>The name.</summary>
    public string Name { get; }
    /// <summary>How many there are.</summary>
    public int Count => _all.Count;
    /// <summary>How many are on.</summary>
    public int On => _all.Count(s => s.IsOn);
    /// <summary>All of them are on.</summary>
    public bool AllOn => _all.Count != 0 && _all.All(s => s.IsOn);
    /// <summary>At least so many of them are on (1: any of them).</summary>
    public bool Has(int needed) => On >= needed;
    /// <summary>Those that are on, in the order they went on: for a puzzle with a right order.</summary>
    public IReadOnlyList<Spot> Order { get; }

    /// <summary>All of them off, or on.</summary>
    public void Set(bool on, bool quiet = false)
    {
        foreach (var s in _all.ToArray())
            s.Set(on, quiet);
    }

    /// <summary>Each of them.</summary>
    public IEnumerator<Spot> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A group's count changed (<see cref="EventHub.WorldEvents.GroupChanged"/>).</summary>
/// <param name="Group">The group: how many are on now.</param>
/// <param name="Spot">The one that went on or off.</param>
public readonly record struct GroupArgs(SpotGroup Group, Spot Spot);

/// <summary>Something was asked to start (<see cref="SpotRegistry.Trace"/>): it did, or why not.</summary>
/// <param name="Frame">When (the count of frames).</param>
/// <param name="What">What: a spot, or an event of the game data and its page.</param>
/// <param name="Cause">What asked it.</param>
/// <param name="Started">It started.</param>
/// <param name="Why">Why it did not; null: it did.</param>
/// <param name="Spot">The spot; null: an event.</param>
public readonly record struct TraceEntry(long Frame, string What, string Cause, bool Started, string Why, Spot Spot = null)
{
    /// <summary>In words, as in the log.</summary>
    public override string ToString() => $"{What}: {Cause}, {(Started ? "started" : "did not start: " + Why)}";
}

/// <summary>The things that answer to Link, of all mods (<c>Game.World.Spots</c>).</summary>
public sealed class SpotRegistry : IEnumerable<Spot>
{
    internal static SpotRegistry Instance { get; } = new();
    private readonly List<SpotKind> _kinds = new();
    internal readonly List<Spot> All = new();
    internal readonly Dictionary<string, List<Spot>> Orders = new(StringComparer.Ordinal);
    private const int kMost = 200;
    private readonly Queue<TraceEntry> _trace = new();

    private SpotRegistry() { }

    internal SpotKind Add(Mod mod, string id, string name)
    {
        var kind = new SpotKind(mod, id, name);
        if (_kinds.Any(k => string.Equals(k.FullId, kind.FullId, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"the spot '{kind.FullId}' was already added", nameof(id));
        _kinds.Add(kind);
        return kind;
    }

    internal Spot Add(Spot s)
    {
        All.Add(s);
        s.IsOn = s.Kind.Remembers == SpotMemory.File && SpotRunner.Remembered(s);
        if (s.IsOn)
            OrderOf(s.GroupName)?.Add(s);
        return s;
    }

    // It is another one than its place alone said: what the game file knows of that one.
    internal void Recall(Spot s)
    {
        bool on = s.Kind.Remembers == SpotMemory.File && SpotRunner.Remembered(s);
        if (on == s.IsOn || !All.Contains(s))
            return;
        s.IsOn = on;
        if (on) OrderOf(s.GroupName)?.Add(s);
        else OrderOf(s.GroupName)?.Remove(s);
    }

    internal void Remove(Spot s)
    {
        if (!All.Remove(s))
            return;
        OrderOf(s.GroupName)?.Remove(s);
        SpotRunner.Leave(s);
    }

    internal List<Spot> OrderOf(string group) => group == null ? null : Orders.TryGetValue(group, out var o) ? o : Orders[group] = new();

    internal SpotGroup GroupOf(Spot s) => s.GroupName is { } name ? Group(name) : new SpotGroup(null, new() { s }, s.IsOn ? new() { s } : new());

    /// <summary>The kinds the mods made.</summary>
    public IReadOnlyList<SpotKind> Kinds => _kinds;
    /// <summary>A kind by its full id ("MyMod.plate"); null: there is none.</summary>
    public SpotKind Find(string id) => _kinds.FirstOrDefault(k => string.Equals(k.FullId, id, StringComparison.OrdinalIgnoreCase));
    /// <summary>Those where Link is now.</summary>
    public IEnumerable<Spot> Here => All.Where(s => s.Here);
    /// <summary>The spots of this name, any mod's (none: an empty group).</summary>
    public SpotGroup Group(string name) => new(name, All.Where(s => s.GroupName == name).ToList(), OrderOf(name).ToList());

    /// <summary>
    /// What was asked to start lately, the newest last: spots, and the events of a game data. For each that didn't, why: "it is on already", "not hit by Sword", what
    /// <see cref="SpotKind.Refuses"/> said.
    /// </summary>
    public IReadOnlyCollection<TraceEntry> Trace => _trace;
    /// <summary>Each new entry of <see cref="Trace"/> goes to the mods' log too (default: no).</summary>
    public bool LogsTrace { get; set; }

    /// <summary>The same live foes as the enemies-beaten puzzle input.</summary>
    public bool EnemiesRemain => PerkRunner.Foes(null).Any();

    /// <summary>What stands on that place now: Link, a block (of the room, or of the Cane of Somaria), both or nothing.</summary>
    /// <param name="area">The place (world pixels).</param>
    /// <param name="floor">On which floor of the room: 0 the upper one, 1 the lower one.</param>
    public SpotCause WhatIsOn(Box area, int floor) => SpotRunner.Heavy(area, floor);

    /// <summary>Adds an entry to <see cref="Trace"/>: for what a mod starts in a way of its own.</summary>
    /// <param name="what">What was asked to start.</param>
    /// <param name="cause">What asked it.</param>
    /// <param name="why">Why it did not start; null: it did.</param>
    /// <param name="spot">The spot; null: something else.</param>
    public void Tell(string what, string cause, string why, Spot spot = null)
    {
        var e = new TraceEntry(Triforge.Modding.ModHooks.Frame, what, cause, why == null, why, spot);
        while (_trace.Count >= kMost)
            _trace.Dequeue();
        _trace.Enqueue(e);
        if (LogsTrace)
            Triforge.Modding.ModLog.Write("Trace", e.ToString());
        if (EventHub.Instance.World.Traced.HasHandlers)
            EventHub.Instance.World.Traced.Raise(e);
    }

    /// <summary>All of them, wherever they are.</summary>
    public IEnumerator<Spot> GetEnumerator() => All.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
