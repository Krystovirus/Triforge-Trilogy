using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The mods' rooms that show what mods put in another one (<see cref="Room.ShowsWhatIsPutIn"/>), those that stand for one of the game's included
/// (<see cref="Room.StandsFor"/>): a room of a joined floor is the same room under another number.
/// </summary>
internal static class RoomLinks
{
    private static readonly Dictionary<int, int> s_shows = new();

    /// <summary>The room whose tiles, looks, puzzles... a room shows: the one it is linked to, else itself.</summary>
    public static int SourceOf(int room) => s_shows.Count != 0 && s_shows.TryGetValue(room, out int r) ? r : RoomStore.PlayedAs(room);

    /// <summary>What is put in <paramref name="put"/> is in <paramref name="room"/> (the number of a loaded one).</summary>
    public static bool IsIn(int put, int room) => put == room || room >= 0 && SourceOf(room) == put;

    /// <summary>The room, and each one linked to it.</summary>
    public static IEnumerable<int> All(int room)
    {
        yield return room;
        if (s_shows.Count == 0 && RoomStore.StandFor.Count == 0)
            yield break;
        foreach (int r in s_shows.Keys.Concat(RoomStore.StandFor.Keys).Distinct().Where(r => r != room && SourceOf(r) == room).ToArray())
            yield return r;
    }

    /// <summary>The room loaded now that shows what is put in <paramref name="room"/> (of a big room: the part that does), itself when none does.</summary>
    public static int Played(int room)
    {
        if (s_shows.Count == 0 && RoomStore.StandFor.Count == 0 || Ram.player_is_indoors == 0 || room == Ram.dungeon_room_index)
            return room;
        foreach (int part in DungBigRoom.ActiveParts)
            if (part == room || SourceOf(part) == room)
                return part;
        return SourceOf(Ram.dungeon_room_index) == room ? Ram.dungeon_room_index : room;
    }

    public static int? Get(int room) => s_shows.TryGetValue(room, out int r) ? r : null;

    public static void Set(int room, int? source)
    {
        if (source is { } s) s_shows[room] = s;
        else s_shows.Remove(room);
    }
}
