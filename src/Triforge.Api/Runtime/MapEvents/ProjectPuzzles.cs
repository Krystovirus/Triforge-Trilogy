using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

// The event book owns definitions, not door states. Only resolve live slots once the
// loaded part is ready. Open Dungeons can play another room in place of the authored one.
internal sealed partial class MapEventRunner
{
    private readonly List<(Puzzle Puzzle, int Slot, bool Key)> _bindings = new();
    private IDisposable _keyAttempts;
    private RoomId? _puzzlePart, _puzzleSource;

    private void BindPuzzleDoors()
    {
        if (_puzzlePart is { } part && Game.World.LoadedRoom == part)
            foreach (var door in Game.World.Rooms.Doors)
                if (door.IsShutter && _bindings.Any(b => !b.Key && b.Slot == door.Index &&
                    Game.World.Puzzles.Find(b.Puzzle.Id) == b.Puzzle))
                    door.Release(atOnce: true);

        foreach (var link in _bindings) Game.World.Puzzles.Remove(link.Puzzle);
        _bindings.Clear();
        _puzzlePart = _puzzleSource = null;
        _keyAttempts?.Dispose();
        _keyAttempts = null;
    }

    // Called immediately before the API evaluates inputs. Never replace a mod's puzzle.
    internal void SyncPuzzleRoom()
    {
        if (_book.DoorGroups is not { Count: > 0 } groups) return;
        var loaded = Game.World.LoadedRoom;
        var source = Game.World.Room;
        if (_puzzlePart == loaded && _puzzleSource == source) return;
        if (loaded != null && !Game.World.IsPlaying) return;
        BindPuzzleDoors();
        _puzzlePart = loaded;
        _puzzleSource = source;
        if (loaded is not { } part || source is not { } room) return;
        var candidates = groups.Where(g => g is { Valid: true } && g.Room == (int)room).ToArray();
        if (room != part && groups.Any(g => g is { Valid: true } && g.Room == (int)part))
            candidates = groups.Where(g => g is { Valid: true } && g.Room == (int)part).ToArray();
        if (candidates.Length == 0) return;
        var doors = Game.World.Rooms.Doors;
        foreach (var g in candidates)
        {
            var target = doors.FirstOrDefault(d => MatchesDoor(g, d));
            var id = g.PuzzleId;
            if (target == null || candidates.Count(o => o.Side == g.Side && o.Position == g.Position) != 1 ||
                (g.CompletionId != Guid.Empty && groups.Count(o => o?.CompletionId == g.CompletionId) != 1) ||
                Game.World.Puzzles.Find(id) != null ||
                Game.World.Puzzles.Any(p => p.Room == part && p.OpensDoors.Contains(target.Index)))
            {
                Game.World.Spots.Tell(g.Name ?? id, "Story Studio", target == null
                    ? "Door missing or type changed" : "Duplicate door or puzzle identity");
                continue;
            }
            bool remember = g.CompletionId != Guid.Empty;
            var puzzle = new Puzzle(id, part) { Name = g.Name, Needs = g.Required,
                Remembers = remember, Stays = remember, Sound = null };
            foreach (int key in g.Inputs) puzzle.Inputs.Add(ProjectInput(key, g.WeightedPlates));
            // OpensDoors unlocks for free. A puzzle-gated key door must still
            // run the game's own inventory, animation and save checks.
            if (g.KeyType == 0) puzzle.OpensDoors.Add(target.Index);
            else _keyAttempts ??= Game.Events.World.Unlocking.Subscribe(CheckKeyAttempt);
            Game.World.Puzzles.Add(puzzle);
            _bindings.Add((puzzle, target.Index, g.KeyType != 0));
        }
    }

    private void CheckKeyAttempt(UnlockingArgs e)
    {
        foreach (var (p, slot, key) in _bindings)
            if (key && slot == e.Door.Index && p.Room == e.Door.Room && !p.IsSolved &&
                Game.World.Puzzles.Find(p.Id) == p)
            {
                e.Cancel = true;
                Game.World.Spots.Tell(e.Door.Id, "Key", $"{p.Name} needs {p.Required} inputs, {p.On} active");
                return;
            }
    }

    // Room format positions are wall, third, inset and inner/outer wall, in 8px cells.
    internal static bool MatchesDoor(DoorGroup g, RoomDoorNow door)
    {
        if ((int)door.Side != g.Side || (g.KeyType == 0 ? !door.IsShutter : (int)door.Type != g.KeyType)) return false;
        int third = g.Position % 3, inset = g.Position % 6 / 3, inner = g.Position / 6;
        int at = g.Side switch
        {
            0 => 0x10e + third * 16 + inset * 192 + inner * 2048,
            1 => 0x68e + third * 16 - inset * 192 + inner * 2048,
            2 => 0x3c2 + third * 1024 + inset * 3 + inner * 32,
            _ => 0x3da + third * 1024 - inset * 3 + inner * 32
        };
        return at == door.HomeY * 64 + door.HomeX;
    }

    private static PuzzleInput ProjectInput(int key, bool weighted)
    {
        int x = key & 63, y = (key >> 6) & 63, layer = (key >> 12) & 1;
        if ((key & 16384) != 0)
        {
            var block = PuzzleInput.BlockMoved(x, y, layer);
            block.Latches = true;
            return block;
        }
        if ((key & 8192) == 0) return PuzzleInput.Torch(x, y, true, layer);
        if (weighted) return PuzzleInput.Plate(x, y, layer);
        // Old groups required Link himself, even if a block happened to rest on the tile.
        return PuzzleInput.When($"Stand on plate at {x},{y} on the {(layer == 0 ? "upper" : "lower")} floor", () =>
            Game.World.Rooms.Plates.Any(p => p.HomeX == x && p.HomeY == y && p.Layer == layer &&
                (int)p.Kind is 0x23 or 0x24 && (p.Under & SpotCause.Link) != 0));
    }
}
