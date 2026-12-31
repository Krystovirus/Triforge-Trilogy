using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Triforge.Api;

// Test Here is a separate process. Only its disposable profile gets a snapshot.
// A stopped game never leaves a live feed, and an unchanged room produces no writes.
internal sealed record PuzzleMonitor(int Room, int Loaded, PuzzleMonitor.Group[] Groups, string Last)
{
    internal const string FileName = "story-puzzles.json";
    internal sealed record Group(string Id, int Active, int Required, bool Solved, string Door, string[] Inputs);

    private static string _last, _profile;
    internal static void Publish(string profile)
    {
        try
        {
            var book = Modding.MapEventRunner.Instance.Book;
            if (book.DoorGroups is not { Count: > 0 }) return;
            var doors = Game.World.Rooms.Doors;
            var list = Game.World.Puzzles.Here.Select(p =>
            {
                var g = book.DoorGroups.FirstOrDefault(g => g is { Valid: true } && g.PuzzleId == p.Id);
                if (g == null) return null;
                var door = doors.FirstOrDefault(d => Modding.MapEventRunner.MatchesDoor(g,d));
                var state = door == null ? "Door no longer matches" :
                    door.IsOpen ? (p.IsSolved || door.HasLock ? "Open" : "Waiting to close") :
                    !p.IsSolved ? "Closed" : g.KeyType == 0 ? "Opening when the doorway clears" :
                    g.KeyType == 0x1c ? "Ready for a small key" : "Ready for the big key";
                return new Group(p.Id, p.On, p.Required, p.IsSolved, state,
                    p.Inputs.Select(i => (i.IsOn ? "✓ " : "○ ") + i.What +
                        (!i.IsOn && i.Why != null && i.Why != "not so" ? " · " + i.Why : "")).ToArray());
            }).Where(g=>g!=null).ToArray();
            var entry = Game.World.Spots.Trace.LastOrDefault();
            var msg = string.IsNullOrEmpty(entry.What) ? "" :
                entry.What + " · " + entry.Cause + (entry.Why == null ? "" : " · " + entry.Why);
            string json = JsonSerializer.Serialize(new PuzzleMonitor((int?)Game.World.Room ?? -1,
                (int?)Game.World.LoadedRoom ?? -1, list, msg));
            if (_profile == profile && _last == json) return;
            string path = Path.Combine(profile, FileName);
            File.WriteAllText(path + ".tmp", json);
            File.Move(path + ".tmp", path, true);
            _last = json; _profile = profile;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
