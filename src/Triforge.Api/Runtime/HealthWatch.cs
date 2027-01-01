using System;
using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

/// <summary>
/// Link's health, whoever changes it: <see cref="EventHub.PlayerEvents.HealthChanging"/>. A hit and a fall are told before they are
/// dealt. All the rest is what his hearts and those on their way (the game fills them one by one) became since last seen: looked at
/// once the game's frame is over, before the mods hear of it, then after each of their turns. What a mod writes straight into the
/// game's memory is seen like the rest. Nothing is read nor written while no mod listens.
/// </summary>
internal static class HealthWatch
{
    private struct One
    {
        public bool Known, Full;
        public int Health, Due, Most;
        public int Filler;     // the game's own count of what is on its way
        public int Told;       // what the hits of this frame took, already said
        public int NewHearts;  // what new containers bring, not given yet
        public int? Lent;      // the hearts he goes on with, once a scene that waits for full ones is over
    }

    private static readonly One[] s_of = new One[Partners.Most];
    private static bool s_any, s_raising;

    private static GameEvent<HealthChangingArgs> Changing => EventHub.Instance.Player.HealthChanging;

    // From the file's start to its end, but the scenes where he falls or leaves: there his hearts are the game's to set.
    private static bool InPlay => main_module_index is >= 0x06 and <= 0x18 and not (0x12 or 0x14 or 0x17);

    // The scenes that go on only once his hearts are full: a boss beaten, Agahnim's end, a potion drunk, the great fairy.
    private static bool Waits => main_module_index is not (0x07 or 0x09 or 0x0b) || player_is_indoors != 0 && FairyIsThere();

    private static bool FairyIsThere()
    {
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] != 0 && sprite_type[k] == (byte)SpriteId.BigFairy)
                return true;
        return false;
    }

    private static bool Listens()
    {
        if (Changing.HasHandlers && InPlay)
            return s_any = true;
        if (s_any)
            Forget();
        return false;
    }

    /// <summary>Another game, or another moment of it: what he has now is no news.</summary>
    public static void Forget()
    {
        Array.Clear(s_of);
        s_any = false;
    }

    // ---- what is told before it happens -----------------------------------------------------------------------------
    /// <summary>A hit or a fall is about to take <paramref name="amount"/> from the Link whose turn it is: what it takes.</summary>
    public static int Hurting(int amount)
    {
        if (amount <= 0 || s_raising || !Listens())
            return amount;
        ref var him = ref s_of[Partners.Here];
        int health = PlayerCharacter.Instance.Health;
        var a = Raise(health, -Math.Min(amount, health), false, 0, false, false);
        int taken = Math.Clamp(-a, 0, health);
        him.Told -= taken;
        if (him.Lent is { } lent)
            him.Lent = Math.Max(1, lent - taken);
        return taken;
    }

    // ---- what is seen once it has -----------------------------------------------------------------------------------
    /// <summary>What his hearts became since the last time: the game did it, or a mod (<paramref name="byMod"/>).</summary>
    public static void Look(bool byMod)
    {
        if (s_raising || !Listens())
            return;
        if (!Partners.On)
        {
            Look(ref s_of[0], byMod);
            return;
        }
        int home = Partners.Here;
        try
        {
            for (int i = 0; i < Partners.Most; i++)
                if (i >= Partners.Count)
                    s_of[i] = default;   // (gone: whoever comes next has his own)
                else
                {
                    Partners.Turn(i);
                    Look(ref s_of[i], byMod);
                }
        }
        finally { Partners.Turn(home); }
    }

    private static void Look(ref One him, bool byMod)
    {
        var was = him;
        var now = Read(was);
        him = now;
        if (!was.Known)
            return;
        if (now.Most > was.Most)
            him.NewHearts += now.Most - was.Most;
        int health = was.Health + was.Told, change = now.Health - health, gain = Math.Max(0, change) + now.Due - was.Due;
        if (was.Health <= 0 || now.Health <= 0)
        {
            him.Lent = null;   // he fell, or is back on his feet
            return;
        }
        bool waits = Waits;
        if (!waits && was.Lent is { } lent)
        {
            // the scene is over: he goes on with his own
            Write(Math.Min(now.Health, lent), 0, false);
            him = Read(him) with { Lent = null };
            return;
        }
        if (gain > 0)
        {
            int kept = Math.Max(0, Raise(health, gain, byMod, Math.Min(him.NewHearts, gain), now.Full && !was.Full, waits));
            him.NewHearts = 0;
            if (waits && (kept != gain || was.Lent != null))
                him.Lent = Math.Min(now.Most, (was.Lent ?? health + was.Due) + kept);   // (the scene needs them full: they are taken back after it)
            else if (kept != gain)
            {
                // (the game fills whole hearts: less than one is given at once)
                int part = kept % 8, due = was.Due + kept - part;
                Write(Math.Min(now.Most, Math.Min(now.Health, health) + part), due, was.Full);
                him = Read(him);
            }
        }
        else if (change < 0)
        {
            int kept = Math.Min(0, Raise(health, change, byMod, 0, false, waits));
            if (kept != change)
            {
                Write(Math.Clamp(health + kept, 1, now.Most), now.Due, now.Full);
                him = Read(him);
            }
            if (him.Lent is { } own)
                him.Lent = Math.Max(1, own + kept);
        }
    }

    private static int Raise(int health, int change, bool byMod, int newHearts, bool all, bool waits)
    {
        var a = new HealthChangingArgs(health, change, byMod, newHearts, all, waits);
        s_raising = true;
        try { Changing.Raise(a); }
        finally { s_raising = false; }
        return a.Cancel ? 0 : a.Change;
    }

    // His hearts, and those on their way: with the game's limits lifted, the real ones. The game asks for all of them with a number that is
    // more than he can have, again at every frame for a potion: what is on its way is then what he misses, until nothing comes any more.
    private static One Read(One kept)
    {
        var link = PlayerCharacter.Instance;
        int health = link.Health, most = link.MaxHealth, due = link_hearts_filler;
        // (asked for in this very frame, the first heart may be in already)
        bool full = due >= 0xa0 || due > 0 && (kept.Full || kept.Known && health + due - kept.Health - kept.Told - kept.Filler >= 0x90);
        int filler = due;
        if (ExtStats.On)
        {
            full |= ExtStats.FullHeal;
            due += ExtStats.PendingHeal;
        }
        if (full)
            due = most - health;
        return kept with { Known = true, Health = health, Due = due, Most = most, Full = full, Filler = filler, Told = 0 };
    }

    private static void Write(int health, int due, bool full)
    {
        if (ExtStats.On)
        {
            ExtStats.FullHeal = full;
            if (full)
                due = 0;
            link_hearts_filler = (byte)Math.Min(due, 0x98);
            ExtStats.PendingHeal = due - link_hearts_filler;
        }
        else
            link_hearts_filler = (byte)(full ? 0xa0 : Math.Min(due, 0x98));
        PlayerCharacter.Instance.Health = health;
    }

    // ---- kept with a state ------------------------------------------------------------------------------------------
    /// <summary>What a state must hold of it, by player: what new containers still bring, the hearts he had before a scene (-1: none); null: nothing.</summary>
    public static int[] Keep()
    {
        if (!Array.Exists(s_of, o => o.NewHearts != 0 || o.Lent != null))
            return null;
        var kept = new int[2 * s_of.Length];
        for (int i = 0; i < s_of.Length; i++)
            (kept[2 * i], kept[2 * i + 1]) = (s_of[i].NewHearts, s_of[i].Lent ?? -1);
        return kept;
    }

    /// <summary>A state was loaded: his hearts are those of that moment.</summary>
    public static void PutBack(int[] kept)
    {
        Forget();
        for (int i = 0; kept?.Length == 2 * s_of.Length && i < s_of.Length; i++)
            (s_of[i].NewHearts, s_of[i].Lent) = (kept[2 * i], kept[2 * i + 1] is >= 0 and var lent ? lent : null);
        s_any = true;
    }
}
