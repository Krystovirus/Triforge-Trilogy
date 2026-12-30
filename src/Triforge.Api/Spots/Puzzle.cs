using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// One thing a <see cref="Puzzle"/> asks for: a torch lit, a plate held down, a block moved. Places are tiles of the puzzle's room (8 pixels a tile, 0-63).
/// </summary>
public sealed class PuzzleInput
{
    private readonly Func<Puzzle, string> _why;
    private PuzzleInput(string what, Func<Puzzle, string> why) => (What, _why) = (what, why);

    /// <summary>What it is, in words.</summary>
    public string What { get; }
    /// <summary>Once it was so, it counts until Link leaves the room (a torch that went out again, a plate stepped off).</summary>
    public bool Latches { get; set; }
    /// <summary>Anything of the mod's own.</summary>
    public object Tag { get; set; }
    /// <summary>It counts now.</summary>
    public bool IsOn { get; internal set; }
    /// <summary>Why it doesn't count now; null: it does.</summary>
    public string Why { get; internal set; } = "Link is not in the room";
    internal string Read(Puzzle p) => _why(p);

    // Those of the place, on one level or (null) on both: it counts as soon as one of them does.
    private static string At<T>(IEnumerable<T> all, int x, int y, int? layer, string word, Func<T, string> why) where T : RoomThing
    {
        string first = null;
        foreach (var t in all)
            if (t.HomeX == x && t.HomeY == y && (layer == null || t.Layer == layer))
            {
                if (why(t) is not { } no) return null;
                first ??= no;
            }
        return first ?? $"there is no such {word}";
    }

    private static string Level(int? layer) => layer switch { null => "", 0 => " (upper level)", _ => " (lower level)" };
    private static int Checked(int layer) => layer is 0 or 1 ? layer : throw new ArgumentOutOfRangeException(nameof(layer), "0: the upper level, 1: the lower one");
    private static IEnumerable<RoomBlockNow> BlocksOf(Puzzle p) => RoomThings.Blocks().Where(b => RoomLinks.IsIn((int)p.Room, b.RoomNumber));

    /// <summary>The torch there burns, or with <paramref name="burns"/> false is out.</summary>
    public static PuzzleInput Torch(int x, int y, bool burns = true) => Torch(x, y, burns, (int?)null);
    /// <summary>The same in a room with two levels, one over the other: the torch on <paramref name="layer"/> (0 the upper one, 1 the lower one).</summary>
    public static PuzzleInput Torch(int x, int y, bool burns, int layer) => Torch(x, y, burns, (int?)Checked(layer));
    private static PuzzleInput Torch(int x, int y, bool burns, int? layer) => new($"torch {x},{y}{Level(layer)} {(burns ? "burns" : "is out")}", _ =>
        At(RoomThings.Torches(), x, y, layer, "torch", t => t.Burns == burns ? null : burns ? "it is out" : "it burns"));

    /// <summary>Something is on the game's floor plate there: Link, a block. With a plate on each of two levels at that place, either counts.</summary>
    public static PuzzleInput Plate(int x, int y) => Plate(x, y, (int?)null);
    /// <summary>The same in a room with two levels, one over the other: the plate on <paramref name="layer"/> alone (0 the upper one, 1 the lower one).</summary>
    public static PuzzleInput Plate(int x, int y, int layer) => Plate(x, y, (int?)Checked(layer));
    private static PuzzleInput Plate(int x, int y, int? layer) => new($"plate {x},{y}{Level(layer)} is held down", _ =>
        At(RoomThings.Plates(), x, y, layer, "plate", t => t.IsDown ? null : "nothing is on it"));

    /// <summary>The block that stands there as the room has it was moved, wherever to.</summary>
    public static PuzzleInput BlockMoved(int x, int y) => BlockMoved(x, y, (int?)null);
    /// <summary>The same in a room with two levels, one over the other: the block on <paramref name="layer"/> (0 the upper one, 1 the lower one).</summary>
    public static PuzzleInput BlockMoved(int x, int y, int layer) => BlockMoved(x, y, (int?)Checked(layer));
    private static PuzzleInput BlockMoved(int x, int y, int? layer) => new($"block {x},{y}{Level(layer)} is moved", p =>
        At(BlocksOf(p), x, y, layer, "block", b => b.IsMoving ? "it still slides" : b.HasMoved ? null : "it is where it was"));

    /// <summary>The block that stands there as the room has it rests on the tile (<paramref name="toX"/>, <paramref name="toY"/>).</summary>
    public static PuzzleInput BlockOn(int x, int y, int toX, int toY) => BlockOn(x, y, toX, toY, (int?)null);
    /// <summary>The same in a room with two levels, one over the other: the block on <paramref name="layer"/> (0 the upper one, 1 the lower one). It stays on its level.</summary>
    public static PuzzleInput BlockOn(int x, int y, int toX, int toY, int layer) => BlockOn(x, y, toX, toY, (int?)Checked(layer));
    private static PuzzleInput BlockOn(int x, int y, int toX, int toY, int? layer) => new($"block {x},{y}{Level(layer)} is on {toX},{toY}", p =>
        At(BlocksOf(p), x, y, layer, "block", b => On(p, b, toX, toY) ? null : b.IsMoving ? "it still slides" : "it is elsewhere"));

    /// <summary>Any of the room's blocks rests on the tile.</summary>
    public static PuzzleInput AnyBlockOn(int toX, int toY) => AnyBlockOn(toX, toY, (int?)null);
    /// <summary>The same in a room with two levels, one over the other: on <paramref name="layer"/> alone (0 the upper one, 1 the lower one).</summary>
    public static PuzzleInput AnyBlockOn(int toX, int toY, int layer) => AnyBlockOn(toX, toY, (int?)Checked(layer));
    private static PuzzleInput AnyBlockOn(int toX, int toY, int? layer) => new($"a block is on {toX},{toY}{Level(layer)}", p =>
        RoomThings.Blocks().Any(b => (layer == null || b.Layer == layer) && On(p, b, toX, toY)) ? null : "no block is on it");

    private static bool On(Puzzle p, RoomBlockNow b, int x, int y) =>
        b.RestsOn(RoomRegistry.Instance.WorldX(b.RoomNumber, x * 8 + 4), RoomRegistry.Instance.WorldY(b.RoomNumber, y * 8 + 4));

    /// <summary>The room's enemies are beaten.</summary>
    public static PuzzleInput EnemiesBeaten() => new("the enemies are beaten", _ => PerkRunner.Foes(f => f.IsAlive).Any() ? "there are enemies left" : null);

    /// <summary>A spot of a mod is on.</summary>
    public static PuzzleInput IsSpotOn(Spot spot)
    {
        ArgumentNullException.ThrowIfNull(spot);
        return new($"{spot} is on", _ => spot.IsOn ? null : "it is off");
    }

    /// <summary>Anything else: <paramref name="isSo"/> answers, each frame while Link is in the room.</summary>
    public static PuzzleInput When(string what, Func<bool> isSo)
    {
        ArgumentNullException.ThrowIfNull(isSo);
        return new(what, _ => isSo() ? null : "not so");
    }

    /// <summary>What it is, and whether it counts.</summary>
    public override string ToString() => $"{What}: {(IsOn ? "yes" : "no, " + Why)}";
}

/// <summary>
/// A puzzle of a room (<see cref="PuzzleRegistry.Add"/>): what it asks for, how many of them are enough, and what happens then. It can open single doors, start an event of the
/// Story Studio, and stay solved in the game file.
/// <code>
/// var puzzle = Game.World.Puzzles.Add(new Puzzle("two-of-three", RoomId.Sanctuary) { Needs = 2, Remembers = true });
/// puzzle.Inputs.Add(PuzzleInput.Torch(10, 12));
/// puzzle.Inputs.Add(PuzzleInput.Torch(50, 12));
/// puzzle.Inputs.Add(PuzzleInput.BlockMoved(30, 30));
/// puzzle.OpensDoors.Add(0);
/// puzzle.StartsCommonEvent = "The gate opens";
/// </code>
/// </summary>
public sealed class Puzzle
{
    /// <summary>A puzzle of a room. <paramref name="id"/>: its own among all, for good (a GUID, a name).</summary>
    public Puzzle(string id, RoomId room)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        (Id, Room) = (id, room);
    }

    internal bool Here;

    /// <summary>Its id.</summary>
    public string Id { get; }
    /// <summary>Its room.</summary>
    public RoomId Room { get; }
    /// <summary>Its name, for the log; null: its id.</summary>
    public string Name { get; set; }
    /// <summary>What it asks for.</summary>
    public List<PuzzleInput> Inputs { get; } = new();
    /// <summary>How many of them are enough: 1 is any of them; null: all.</summary>
    public int? Needs { get; set; }
    /// <summary>Once solved it stays so until Link leaves (default). False: only while enough of them count.</summary>
    public bool Stays { get; set; } = true;
    /// <summary>It stays solved for good, in the game file: in <see cref="GameScripts.SavedValues"/>, under <see cref="SavedAs"/>.</summary>
    public bool Remembers { get; set; }
    /// <summary>The key it is saved under, true once solved ("Puzzle:" and its id).</summary>
    public string SavedAs => "Puzzle:" + Id;
    /// <summary>Why it can't be solved now, or null: it can. Asked when enough of its inputs count.</summary>
    public Func<Puzzle, string> Refuses { get; set; }

    /// <summary>The doors of the room it opens, each by itself (<see cref="RoomDoorNow.Index"/>): shutters, locks. Until then a shutter is kept shut and a lock takes no key.</summary>
    public List<int> OpensDoors { get; } = new();
    /// <summary>A common event of the game data it starts, by name; null: none.</summary>
    public string StartsCommonEvent { get; set; }
    /// <summary>An event of the room's map it starts, by its id, whatever starts its page otherwise; null: none.</summary>
    public int? StartsEvent { get; set; }
    /// <summary>The sound as it is solved; null: none.</summary>
    public SoundEffect? Sound { get; set; } = SoundEffect.Secret;
    /// <summary>It is solved, just now: its reward.</summary>
    public Action<Puzzle> Solved { get; set; }
    /// <summary>It is no longer solved (<see cref="Stays"/> false).</summary>
    public Action<Puzzle> Undone { get; set; }
    /// <summary>Link comes into the room and it was solved before: show what it changed, without its reward.</summary>
    public Action<Puzzle> ShownSolved { get; set; }

    /// <summary>It is solved.</summary>
    public bool IsSolved { get; internal set; }
    /// <summary>Link is in its room: it works.</summary>
    public bool IsHere => Here;
    /// <summary>How many of its inputs count now.</summary>
    public int On => Inputs.Count(i => i.IsOn);
    /// <summary>How many have to.</summary>
    public int Required => Math.Clamp(Needs ?? Inputs.Count, 1, Math.Max(1, Inputs.Count));

    /// <summary>Solved at once, nothing asked; <paramref name="quiet"/>: no sound, no reward, no event.</summary>
    public void Solve(bool quiet = false) => PuzzleRunner.Turn(this, true, quiet);
    /// <summary>Not solved any more, in the game file too: it can be solved again.</summary>
    public void Reset(bool quiet = false) => PuzzleRunner.Turn(this, false, quiet);

    /// <summary>Its name or id, and where it stands.</summary>
    public override string ToString() => $"puzzle {Name ?? Id}";
}

/// <summary>A puzzle was solved, or is no longer (<see cref="EventHub.WorldEvents.PuzzleSolved"/>, <see cref="EventHub.WorldEvents.PuzzleUndone"/>).</summary>
/// <param name="Puzzle">The puzzle.</param>
public readonly record struct PuzzleArgs(Puzzle Puzzle);

/// <summary>The puzzles of all mods and of the game data (<c>Game.World.Puzzles</c>).</summary>
public sealed class PuzzleRegistry : IEnumerable<Puzzle>
{
    internal static PuzzleRegistry Instance { get; } = new();
    internal readonly List<Puzzle> All = new();
    private PuzzleRegistry() { }

    /// <summary>The puzzle works from now on. Another one of the same id gives way to it.</summary>
    public Puzzle Add(Puzzle puzzle)
    {
        ArgumentNullException.ThrowIfNull(puzzle);
        All.RemoveAll(p => p.Id == puzzle.Id);
        All.Add(puzzle);
        PuzzleRunner.Recall(puzzle);
        return puzzle;
    }

    /// <summary>The puzzle is gone; what the game file says of it stays.</summary>
    public bool Remove(Puzzle puzzle) => All.Remove(puzzle);
    /// <summary>The puzzle of that id; null: there is none.</summary>
    public Puzzle Find(string id) => All.Find(p => p.Id == id);
    /// <summary>Those of the room Link is in.</summary>
    public IEnumerable<Puzzle> Here => All.Where(p => p.Here);
    /// <summary>Each of them.</summary>
    public IEnumerator<Puzzle> GetEnumerator() => All.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
