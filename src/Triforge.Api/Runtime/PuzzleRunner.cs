using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// The puzzles at work: those of the room Link is in.
internal static class PuzzleRunner
{
    private static int s_room = -1, s_age;
    private static bool s_listens;
    private static List<Puzzle> All => PuzzleRegistry.Instance.All;
    private static ModFileData Saved => ModLoader.EventsFileData;

    public static void Recall(Puzzle p)
    {
        p.Here = false;
        s_room = -1;
    }

    public sealed class Kept
    {
        public string[] Solved { get; set; }
        public Dictionary<string, int[]> Latched { get; set; }
        public List<int[]> Doors { get; set; }
    }

    public static Kept Keep()
    {
        var doors = DoorOrders.Save();
        var here = All.Where(p => p.Here).ToList();
        return here.Count == 0 && doors == null ? null : new Kept
        {
            Doors = doors,
            Solved = here.Where(p => p.IsSolved).Select(p => p.Id).ToArray(),
            Latched = here.Where(p => p.Inputs.Any(i => i.Latches && i.IsOn))
                .ToDictionary(p => p.Id, p => p.Inputs.Select((i, n) => i.Latches && i.IsOn ? n : -1).Where(n => n >= 0).ToArray()),
        };
    }

    /// <summary>A saved moment, or none: a puzzle solved in it is still solved, and says nothing.</summary>
    public static void PutBack(Kept kept)
    {
        DoorOrders.Restore(kept?.Doors);
        s_room = kept == null ? -1 : dungeon_room_index;
        foreach (var p in All)
        {
            p.Here = kept != null && player_is_indoors != 0 && RoomLinks.IsIn((int)p.Room, dungeon_room_index);
            p.IsSolved = p.Here && kept.Solved?.Contains(p.Id) == true;
            int[] on = p.Here && kept.Latched != null && kept.Latched.TryGetValue(p.Id, out var l) ? l : Array.Empty<int>();
            for (int n = 0; n < p.Inputs.Count; n++) p.Inputs[n].IsOn = on.Contains(n);
        }
    }

    private static void Call(Puzzle p, string what, Action call)
    {
        try { call(); }
        catch (Exception ex) { ModLog.Error((Mod)null, $"api: {p} {what}", ex); }
    }

    private static void Doors(Puzzle p, bool open, bool atOnce)
    {
        if (p.OpensDoors.Count == 0) return;
        foreach (var d in RoomThings.Doors().Where(d => p.OpensDoors.Contains(d.Index)).ToArray())
            if (d.IsShutter) { if (open) d.Open(atOnce); else d.Shut(atOnce); }
            else if (d.HasLock && open) d.Open(atOnce);
    }

    public static void Turn(Puzzle p, bool solved, bool quiet)
    {
        if (p.Remembers && Saved.Get(p.SavedAs, false) != solved)
        {
            if (solved) Saved.Set(p.SavedAs, true);
            else Saved.Remove(p.SavedAs);
        }
        if (p.IsSolved == solved) return;
        p.IsSolved = solved;
        if (!solved) foreach (var i in p.Inputs) i.IsOn = false;
        if (p.Here) Doors(p, solved, false);
        if (quiet) return;
        var world = EventHub.Instance.World;
        if (!solved)
        {
            Call(p, "Undone", () => p.Undone?.Invoke(p));
            world.PuzzleUndone.Raise(new PuzzleArgs(p));
            return;
        }
        if (p.Sound is { } sound) GameSound.Instance.PlayEffect(sound);
        Call(p, "Solved", () => p.Solved?.Invoke(p));
        world.PuzzleSolved.Raise(new PuzzleArgs(p));
        if (p.StartsCommonEvent is { } name && !Game.Scripts.CallCommon(name))
            SpotRegistry.Instance.Tell($"common event {name}", p.ToString(), "the game data has no common event of that name, or it is empty");
        if (p.StartsEvent is { } id && Game.Scripts.WhyNot(id) is var why)
            SpotRegistry.Instance.Tell($"event {id}", p.ToString(), why);
    }

    public static void AfterFrame()
    {
        if (!s_listens) { s_listens = true; RoomThings.Listen(); EventHub.Instance.World.Unlocking.Subscribe(KeepLocked); }
        DoorOrders.AfterFrame();
        if (All.Count == 0) return;
        int room = RoomThings.Ready ? dungeon_room_index : -1;
        if (room >= 0 && (main_module_index != 7 || submodule_index != 0 && s_room != room)) return;   // (it still comes into the room, a text, a menu)
        if (room >= 0 && room != s_room && DungBigRoom.PartOfLink is >= 0 and int part && part != room)
            return;   // (a joined floor: the game runs another part for a moment, as when its shutters move)
        if (room != s_room)
        {
            (s_room, s_age) = (room, 0);
            foreach (var p in All.ToArray())
            {
                bool here = room >= 0 && RoomLinks.IsIn((int)p.Room, room);
                foreach (var i in p.Inputs) (i.IsOn, i.Why) = (false, "Link is not in the room");
                p.Here = here;
                p.IsSolved = p.Remembers && Saved.Get(p.SavedAs, false);
                if (!here) continue;
                Doors(p, p.IsSolved, p.IsSolved);   // (one to shut waits for Link to be out of the doorway)
                if (p.IsSolved) Call(p, "ShownSolved", () => p.ShownSolved?.Invoke(p));
            }
        }
        if (room < 0 || ++s_age < 6) return;   // (its sprites are all there)
        foreach (var p in All.ToArray())
            if (p.Here) Work(p);
    }

    private static void KeepLocked(UnlockingArgs e)
    {
        foreach (var p in All)
            if (p.Here && !p.IsSolved && p.OpensDoors.Contains(e.Door.Index))
            {
                e.Cancel = true;
                if ((ModHooks.Frame & 63) == 0) SpotRegistry.Instance.Tell(e.Door.Id, "Link's key", $"{p} is not solved");
            }
    }

    private static void Work(Puzzle p)
    {
        int was = p.On;
        string last = null;
        foreach (var i in p.Inputs)
        {
            if (i.Latches && i.IsOn) continue;
            string why = "it failed";
            Call(p, i.What, () => why = i.Read(p));
            if (i.IsOn != (why == null)) last = $"{i.What}: {why ?? "yes"}";
            (i.IsOn, i.Why) = (why == null, why);
        }
        bool enough = p.Inputs.Count != 0 && p.On >= p.Required;
        if (p.IsSolved)
        {
            if (!enough && !p.Stays && !p.Remembers) Turn(p, false, false);
            return;
        }
        if (last == null && !(enough && (ModHooks.Frame & 15) == 0)) return;   // (enough, but refused: asked again now and then)
        string refused = null;
        if (enough && p.Refuses is { } refuses) Call(p, "Refuses", () => refused = refuses(p));
        if (last != null || enough && refused == null)
            SpotRegistry.Instance.Tell(p.ToString(), last ?? "asked again", !enough ? $"{p.On} of {p.Required}" : refused);
        if (enough && refused == null) Turn(p, true, false);
    }
}
