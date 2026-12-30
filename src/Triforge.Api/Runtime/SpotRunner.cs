using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// The spots at work: which are where Link is, what is on them, what hits them.
internal static class SpotRunner
{
    private const string kFile = "Spots";
    private static HashSet<string> s_kept = new(StringComparer.Ordinal);
    private static bool s_held;   // A, in the frame before
    private static (bool Indoors, int Place, ModWorld World) s_place;
    private static bool s_out = true;

    private static SpotRegistry All => SpotRegistry.Instance;

    // ---- the game file and the saved moments

    public static bool Remembered(Spot s) => s_kept.Contains(s.Key);

    public static void ToFileData()
    {
        if (s_kept.Count == 0) ModLoader.CoreFileData.Remove(kFile);
        else ModLoader.CoreFileData.Set(kFile, s_kept.Order(StringComparer.Ordinal).ToArray());
    }

    public static void FromFileData()
    {
        s_kept = new(ModLoader.CoreFileData.Get<string[]>(kFile, null) ?? Array.Empty<string>(), StringComparer.Ordinal);
        PutOn(s => s.Kind.Remembers == SpotMemory.File && Remembered(s));
    }

    public sealed class Kept
    {
        public string[] On { get; set; }
        public Dictionary<string, int> Left { get; set; }
    }

    public static Kept Keep() => All.All.Any(s => s.IsOn)
        ? new Kept { On = All.All.Where(s => s.IsOn).Select(s => s.Key).ToArray(), Left = All.All.Where(s => s.IsOn && s.Left > 0).GroupBy(s => s.Key).ToDictionary(g => g.Key, g => g.First().Left) } : null;

    /// <summary>A saved moment: what was on in it (after <see cref="FromFileData"/>).</summary>
    public static void PutBack(Kept kept)
    {
        var on = new HashSet<string>(kept?.On ?? Array.Empty<string>(), StringComparer.Ordinal);
        PutOn(s => on.Contains(s.Key));
        foreach (var s in All.All)
            s.Left = kept?.Left != null && kept.Left.TryGetValue(s.Key, out int left) ? left : 0;
    }

    private static void PutOn(Func<Spot, bool> on)
    {
        All.Orders.Clear();
        foreach (var s in All.All)
        {
            (s.IsOn, s.Left, s.By, s.Held) = (on(s), 0, SpotCause.None, true);   // (what stands on it stood on it before)
            if (s.IsOn)
                All.OrderOf(s.GroupName)?.Add(s);
        }
        s_out = true;
    }

    // ---- on and off

    private static void Call(Spot s, string what, Action call)
    {
        try { call(); }
        catch (Exception ex) { ModLog.Error(s.Kind.Mod, $"api: spot {s.Kind} {what}", ex); }
    }

    private static string Refusal(Spot s)
    {
        if (s.Kind.Needs is { } item && !Game.Items[item].Has)
            return $"Link has no {item}";
        string why = null;
        if (s.Kind.Refuses is { } refuses)
            Call(s, "Refuses", () => why = refuses(s));
        return why;
    }

    public static bool Start(Spot s, SpotCause cause, Blow blow = null)
    {
        string by = blow != null ? $"hit by {blow.Kind}" : cause.ToString();
        string why = s.Kind.Mode is SpotMode.Stays or SpotMode.WhileHeld && s.IsOn ? "it is on already" : Refusal(s);
        All.Tell(s.ToString(), by, why, s);
        if (why != null)
            return false;
        (s.LastCause, s.LastBlow) = (cause, blow);
        Call(s, "Started", () => s.Kind.Started?.Invoke(s, cause));
        if (s.Kind.Mode == SpotMode.Repeats)
        {
            if (s.Kind.SoundOn is { } sound)
                GameSound.Instance.PlayEffect(sound);
        }
        else
            Turn(s, !s.IsOn, false);
        return true;
    }

    public static void Turn(Spot s, bool on, bool quiet)
    {
        s.Left = on ? s.Kind.OffAfter ?? 0 : 0;
        if (s.IsOn == on)
            return;
        s.IsOn = on;
        if (s.Kind.Remembers == SpotMemory.File)
            _ = on ? s_kept.Add(s.Key) : s_kept.Remove(s.Key);
        if (All.OrderOf(s.GroupName) is { } order)
        {
            order.Remove(s);
            if (on)
                order.Add(s);
        }
        Lay(s);
        if (quiet)
            return;
        if ((on ? s.Kind.SoundOn : s.Kind.SoundOff) is { } sound && s.Here)
            GameSound.Instance.PlayEffect(sound);
        Call(s, on ? "TurnedOn" : "TurnedOff", () => (on ? s.Kind.TurnedOn : s.Kind.TurnedOff)?.Invoke(s));
        if (s.GroupName != null && EventHub.Instance.World.GroupChanged.HasHandlers)
            EventHub.Instance.World.GroupChanged.Raise(new GroupArgs(All.GroupOf(s), s));
    }

    // Its ground, made of tiles.
    private static void Lay(Spot s)
    {
        if (s.Kind.Tiles == null && s.Kind.TilesOn == null)
            return;
        bool on = s.IsOn && s.Kind.TilesOn != null;
        if (s.Laid == on || (on ? s.Kind.TilesOn : s.Kind.Tiles) is not { } patch)
            return;
        s.Laid = on;
        var tiles = TileRegistry.Instance;
        if (s.Room is { } room)
            tiles.SetPatchInRoom(room, s.PlaceX, s.PlaceY, patch);
        else
            tiles.SetPatch(s.World, s.PlaceX, s.PlaceY, patch, darkWorld: s.DarkWorld);
    }

    public static void Leave(Spot s) => s.Here = false;

    // ---- each frame

    private static bool IsHere(Spot s)
    {
        var w = WorldRegistry.Instance;
        if (s.Room is { } room)
            return w.IsIndoors && (w.Room == room || RoomLinks.IsIn((int)room, w.LoadedRoomNumber) || w.BigRoom is { } big && big.Parts.Any(p => RoomLinks.IsIn((int)room, p.Room.Number)));
        return !w.IsIndoors && w.ModWorld == s.World && (s.World != null || s.DarkWorld == ((overworld_screen_index & 0x40) != 0));
    }

    public static void AfterFrame()
    {
        if (All.All.Count == 0 || main_module_index is not (0x07 or 0x09 or 0x0b))
            return;
        var w = WorldRegistry.Instance;
        var place = (w.IsIndoors, w.IsIndoors ? dungeon_room_index : overworld_screen_index, w.ModWorld);
        if (s_out || place != s_place)
        {
            (s_place, s_out) = (place, false);
            foreach (var s in All.All.ToArray())
            {
                bool here = IsHere(s);
                Arrive(s, here);
                s.Held &= here;
            }
        }
        bool plays = w.IsPlaying, a = (joypad1L_last & 0x80) != 0, pressed = a && !s_held;
        s_held = a;
        foreach (var s in All.All.ToArray())
        {
            if (!s.Here)
                continue;
            if (plays)
                Work(s, pressed);
            var picture = s.IsOn ? s.Kind.PictureOn ?? s.Kind.Picture : s.Kind.Picture;
            if (picture != null)
                GraphicsRegistry.Instance.DrawWorld(picture, 0, s.X, s.Y, new PictureStyle { FootY = s.Y - 16, Priority = 2 });
        }
    }

    private static void Arrive(Spot s, bool here)
    {
        if (here == s.Here)
            return;
        s.Here = here;
        if (!here)
            return;
        if (s.Kind.Remembers == SpotMemory.Visit && s.IsOn && !s.Held)
            Turn(s, false, true);
        s.Held = false;
        s.By = SpotCause.None;
        Lay(s);
        if (s.IsOn)
            Call(s, "ShownOn", () => s.Kind.ShownOn?.Invoke(s));
    }

    // What is on it now.
    private static SpotCause On(Spot s)
    {
        var c = s.Kind.Causes;
        var on = SpotCause.None;
        var area = s.Area;
        bool Floor(int f) => s.OnFloor is not { } own || own == f;
        if ((c & SpotCause.Link) != 0 && Floor(link_is_on_lower_level) && link_z_coord is 0 or >= 0x80 && link_auxiliary_state == 0)
        {
            var (x, y) = BlowRunner.Feet;
            if (area.Contains(x, y))
                on |= SpotCause.Link;
        }
        if ((c & SpotCause.Block) != 0)
        {
            foreach (var (x, y, floor) in BlowRunner.Resting())
                if (Floor(floor) && area.Contains(x + 8, y + 8))
                    on |= SpotCause.Block;
            for (int k = 0; k < AncillaTable.SlotCount; k++)
                if (ancilla_type[k] == (byte)AncillaId.SomariaBlock && AncillaTable.At(k) is { } b && b.Z <= 0 && Floor(b.Floor) && area.Contains(b.X, b.Y))
                    on |= SpotCause.Block;
        }
        if ((c & SpotCause.Enemy) != 0)
            foreach (var foe in PerkRunner.Foes(f => f.IsAlive && f.Z <= 0 && Floor(f.Floor)))
                if (PerkRunner.BodyOf(foe) is var b && area.Contains(b.X + b.Width / 2, b.Bottom - 2))
                {
                    on |= SpotCause.Enemy;
                    break;
                }
        if ((c & SpotCause.Companion) != 0)
            foreach (var o in Game.Companions.WithLink)
                if (area.Contains(o.X + 8, o.Y + 12))
                    on |= SpotCause.Companion;
        if ((c & SpotCause.Torch) != 0 && player_is_indoors != 0)
            for (int t = 0; t < GroundTools.Torches; t++)
                if (GroundTools.TorchAt(t, out int x, out int y, out bool burns) && burns && Floor(GroundTools.TorchFloor(t)) && area.Overlaps(new Box(x, y, 16, 16)))
                    on |= SpotCause.Torch;
        return on;
    }

    /// <summary>What is on a plate of the game: Link, a block.</summary>
    public static SpotCause Heavy(Box area, int layer)
    {
        var on = SpotCause.None;
        if (link_is_on_lower_level == layer && link_z_coord is 0 or >= 0x80 && link_auxiliary_state == 0 && BlowRunner.Feet is var (x, y) && area.Contains(x, y))
            on |= SpotCause.Link;
        if (BlowRunner.Resting().Any(b => b.Floor == layer && area.Contains(b.X + 8, b.Y + 8)))
            on |= SpotCause.Block;
        for (int k = 0; k < AncillaTable.SlotCount; k++)
            if (ancilla_type[k] == (byte)AncillaId.SomariaBlock && AncillaTable.At(k) is { } b && b.Z <= 0 && b.Floor == layer && area.Contains(b.X, b.Y))
                on |= SpotCause.Block;
        return on;
    }

    private static readonly SpotCause[] kEach = { SpotCause.Link, SpotCause.Block, SpotCause.Enemy, SpotCause.Companion, SpotCause.Torch };

    private static void Work(Spot s, bool pressed)
    {
        var kind = s.Kind;
        if (s.IsOn && s.Left > 0 && --s.Left == 0)
            Turn(s, false, false);
        var on = On(s);
        if (kind.Mode == SpotMode.WhileHeld && (kind.Causes & (SpotCause.Weight | SpotCause.Torch)) != 0)
        {
            if (on != 0 && s.By == 0 || on != 0 && !s.IsOn && (ModHooks.Frame & 15) == 0 && Refusal(s) == null)   // (what it refused for is over)
                Start(s, kEach.First(c => (on & c) != 0));
            else if (on == 0 && s.IsOn)
                Turn(s, false, false);
        }
        else
            foreach (var c in kEach)
                if ((on & c) != 0 && (s.By & c) == 0)
                {
                    Start(s, c);
                    break;   // (two at once: one start)
                }
        s.By = on;
        if ((kind.Causes & SpotCause.Action) != 0 && pressed)
        {
            var (x, y) = BlowRunner.Feet;
            var (dx, dy) = link_direction_facing switch { 0 => (0, -1), 2 => (0, 1), 4 => (-1, 0), _ => (1, 0) };
            if (s.Area.Contains(x, y) || s.Area.Contains(x + dx * 14, y + dy * 14))
                Start(s, SpotCause.Action);
        }
        if ((kind.Causes & SpotCause.Hit) != 0)
            foreach (var blow in BlowRunner.Now)
            {
                if (s.OnFloor is { } f && f != blow.Floor || !blow.Touches(s.Area) || !blow.Met.Add(3L << 40 | (uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(s)))
                    continue;
                bool may = true;
                if (!blow.Is(kind.HitBy))
                    may = false;
                else if (kind.CanHit is { } can)
                    Call(s, "CanHit", () => may = can(s, blow));
                if (!may)
                {
                    All.Tell(s.ToString(), $"hit by {blow.Kind}", blow.Is(kind.HitBy) ? "CanHit says no" : $"it answers to {kind.HitBy}", s);
                    continue;
                }
                if (EventHub.Instance.World.Struck.HasHandlers)
                    EventHub.Instance.World.Struck.Raise(new StruckArgs(blow, s.X, s.Y, null, null, s));
                Start(s, SpotCause.Hit, blow);
            }
        if (kind.Updated is { } updated)
            Call(s, "Updated", () => updated(s));
    }
}
