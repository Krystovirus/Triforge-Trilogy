using System;
using System.Collections.Generic;
using System.IO;

namespace Triforge.ZeldaGame;

using static Ram;

/// <summary>
/// Port: a room's objects past the game's 16. The game's WRAM holds 16 pots, blocks, pegs and torches together (their
/// states, places and the tiles under them at 0x500-0x5DF, the torches' timers at 0x4F0), and a tile's behavior says
/// which one is there: 0x70 + slot, 0xC0 + torch. A mod's room has up to <see cref="Max"/>: slots 16+ live here, their
/// tiles' behavior is 0x70 + (slot &amp; 15) or 0xC0 + (torch &amp; 15), with the whole number in <see cref="s_at"/>. No room of
/// the game reaches slot 16: they stay as the C. A room's objects are kept with its doors (<see cref="DoorSlots.Snapshot"/>).
/// </summary>
public static class ObjectSlots
{
    public const int Max = 64;
    private const int kGame = 16;

    // By slot: its state, its place in the room's data, its place, and the four tiles under it. By torch: its timer.
    private static readonly ushort[][] s_words = NewWords();
    private static readonly byte[] s_timers = new byte[Max];
    private static readonly Dictionary<int, int> s_at = new();   // place in the behavior table -> slot, or torch, 16+
    private static int s_used;
    private static readonly Dictionary<int, byte> s_covered = new();   // place -> the behavior a block pushed there lies on

    /// <summary>The blocks past the 16th that Link pushes against (bit = 1 &lt;&lt; slot): tiledetect_var2's.</summary>
    public static ulong Pushed;

    // The torch about to be lit or put out, when its behavior alone does not say which one (-1: it does).
    private static int s_torch = -1;

    private static ushort[][] NewWords()
    {
        var words = new ushort[7][];
        for (int i = 0; i < words.Length; i++) words[i] = new ushort[Max];
        return words;
    }

    public enum Word { State, Source, Place, UpperLeft, LowerLeft, UpperRight, LowerRight }

    public static ushort Get(Word word, int slot) => s_words[(int)word][slot];
    public static void Set(Word word, int slot, ushort value) => s_words[(int)word][slot] = value;

    /// <summary>dung_replacement_tile_state of an object of the room (the overworld uses the same memory for its own: not through here).</summary>
    public static ushort State(int slot) => slot < kGame ? Get_dung_replacement_tile_state(slot) : Get(Word.State, slot);

    public static void SetState(int slot, ushort value)
    {
        if (slot < kGame) Set_dung_replacement_tile_state(slot, value);
        else Set(Word.State, slot, value);
    }

    public static byte GetTimer(int torch) => s_timers[torch];
    public static void SetTimer(int torch, byte value) => s_timers[torch] = value;

    /// <summary>One past the last slot that may be used: 16, or more in a room with more objects.</summary>
    public static int End => Math.Max(kGame, s_used);

    /// <summary>The slot <paramref name="slot"/> is taken as the room is drawn. False: there is none left, the object is only a picture.</summary>
    public static bool Take(int slot)
    {
        if (slot >= Max)
            return false;
        s_used = Math.Max(s_used, slot + 1);
        return true;
    }

    /// <summary>A room is loaded: no object past the 16th yet.</summary>
    public static void Clear()
    {
        Pushed = 0;
        s_torch = -1;
        if (s_used > kGame)
        {
            foreach (var words in s_words) Array.Clear(words);
            Array.Clear(s_timers);
        }
        s_at.Clear();
        s_used = 0;
        s_covered.Clear();
    }

    /// <summary>A block comes to rest on the 2 x 2 tiles at a place, and its own behavior is about to take the place of theirs.</summary>
    public static void BlockCovers(int place)
    {
        foreach (int at in stackalloc[] { place, place + 1, place + 64, place + 65 })
            s_covered[at] = Get_dung_bg2_attr_table(at);
    }

    /// <summary>The behavior of the floor at a place, also under a block that was pushed there.</summary>
    public static byte FloorAt(int place)
    {
        byte now = Get_dung_bg2_attr_table(place);
        return now != 0x27 ? now : DungBigRoom.CoveredAt(place) ?? (s_covered.TryGetValue(place, out byte was) ? was : now);
    }

    /// <summary>The behavior of an object (0x70 + slot &amp; 15) or a torch (0xC0 + torch &amp; 15) written on its 2 x 2 tiles.</summary>
    public static void BehaviorWritten(int place, int number)
    {
        foreach (int at in stackalloc[] { place, place + 1, place + 64, place + 65 })
            if (number >= kGame) s_at[at] = number;
            else s_at.Remove(at);
    }

    /// <summary>The slot, or the torch, whose behavior is at a place: behavior &amp; 15, or the one past the 16th written there.</summary>
    public static int At(int place, int behavior) =>
        s_at.Count != 0 && s_at.TryGetValue(place, out int n) && (n & 15) == (behavior & 15) ? n : behavior & 15;

    /// <summary>
    /// A thing at world pixel (wx, wy) touched a torch of that behavior: which one it is, the nearest within 16 pixels, for
    /// <see cref="Torch"/> to say.
    /// </summary>
    public static void AimAtTorch(int wx, int wy, byte behavior, int lower)
    {
        s_torch = -1;
        if (s_at.Count == 0 || (behavior & 0xf0) != 0xc0)
            return;
        int best = int.MaxValue;
        for (int dy = -16; dy <= 16; dy += 8)
            for (int dx = -16; dx <= 16; dx += 8)
            {
                int place = ((wy + dy & 0x1f8) << 3) + ((wx + dx & 0x1f8) >> 3) + lower, far = dx * dx + dy * dy;
                if (far >= best || Get_dung_bg2_attr_table(place) != behavior)
                    continue;
                (best, s_torch) = (far, At(place, behavior));
            }
    }

    /// <summary>The torch <paramref name="torch"/> of the room is the one meant by byte_7E0333.</summary>
    public static void AimAtTorch(int torch) => s_torch = torch;

    /// <summary>The torch byte_7E0333 stands for (0xC0 + torch &amp; 15), once.</summary>
    public static int Torch(byte behavior)
    {
        int torch = s_torch >= 0 && (s_torch & 15) == (behavior & 15) ? s_torch : behavior & 15;
        s_torch = -1;
        return torch;
    }

    /// <summary>The torches burning.</summary>
    public static int BurningTorches()
    {
        int n = 0;
        for (int i = 0; i < End; i++)
            if ((Get_dung_object_tilemap_pos(i) & 0x8000) != 0)
                n++;
        return n;
    }

    // ---- one room's live state (after DoorSlots') ----

    internal static void Write(BinaryWriter w)
    {
        w.Write(s_used);
        for (int i = kGame; i < s_used; i++)
        {
            foreach (var words in s_words) w.Write(words[i]);
            w.Write(s_timers[i]);
        }
        w.Write(s_at.Count);
        foreach (var (k, v) in s_at) { w.Write(k); w.Write(v); }
    }

    internal static void Read(BinaryReader r)
    {
        Clear();
        s_used = r.ReadInt32();
        for (int i = kGame; i < s_used; i++)
        {
            foreach (var words in s_words) words[i] = r.ReadUInt16();
            s_timers[i] = r.ReadByte();
        }
        for (int n = r.ReadInt32(); n > 0; n--) s_at[r.ReadInt32()] = r.ReadInt32();
    }
}
