using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The traits of the sprites there now, by slot: given their numbers as the sprite is set up (or at once), run each frame it acts, and taken back
/// when they or the sprite go.
/// </summary>
internal static class TraitRunner
{
    internal sealed class Held
    {
        public readonly List<Trait> Own = new();     // as they were given
        public Trait[] All = Array.Empty<Trait>();   // with those they include
        public Breed Breed;
        public bool Applied;                         // (not before the game has set the sprite up)
        public double Health = 1, Speed = 1, Damage = 1, Scale = 1;   // of all together
        public int Hover, Time;
        public readonly StatusRunner.Had Statuses = new();
        public byte SpeedBefore, FlagsBefore, Flags3Before, Flags5Before, HeightBefore;   // the sprite's own, from before the first trait (the flags and the height: from before it flew)
        public readonly KnownFor Known = new();
        public bool Flies, Prizes;                   // its traits hold these now
    }

    private static readonly Held[] s_slot = new Held[ExtSpriteSlots.Most];
    // A saved moment is being put back: its sprites have what they had, nothing is given again.
    private static bool s_restoring;

    /// <summary>A sprite had a trait since the game was started.</summary>
    public static bool Any { get; private set; }

    public static Held At(int k) => k < s_slot.Length ? s_slot[k] : null;

    public static void Install()
    {
        if (Any)
            return;
        Any = true;
        ModHost.Enemies.SpriteSlotSpeeds ??= new byte[ExtSpriteSlots.Most];
        ModHost.Enemies.SpriteFlies = k => At(k) is { Applied: true, Hover: > 0 };
        ModHost.Enemies.SpriteResists = Resisted;
        StatusRunner.Install();
        LookRunner.Install();
    }

    /// <summary>A place for what is put on the sprite, a trait or not.</summary>
    public static void Hold(Sprite s)
    {
        if (At(s.Slot) == null)
            Change(s, _ => { });
    }

    /// <summary>Its numbers again: an effect on it changed.</summary>
    public static void Renumber(int k)
    {
        if (At(k) is { Applied: true } h)
            Numbers(k, h);
    }

    private static Held Hold(int k)
    {
        Install();
        return s_slot[k] ??= new Held();
    }

    // ---- given and taken

    public static void SetBreed(Sprite s, Breed breed)
    {
        Hold(s.Slot).Breed = breed;
        if (breed.Behavior != null) s.Behavior = breed.Behavior;
        if (breed.Look != null) s.Look = breed.Look;
    }

    public static void Change(Sprite s, Action<List<Trait>> change)
    {
        var h = Hold(s.Slot);
        change(h.Own);
        if (h.Applied)
            Apply(s, h);
        else if (!ActorTable.IsPending(s.Slot))
            Begin(s, h);
    }

    /// <summary>The game has set the sprite up: the traits of its type, and those asked for since it was put there.</summary>
    public static void Ready(Sprite s)
    {
        if (s_restoring)
            return;
        var ofType = s.CreatureType.HasTraits && !s.IsShot && !s.IsScout ? s.CreatureType.Traits : null;
        if (ofType is not { Count: > 0 } && At(s.Slot) == null)
            return;
        var h = Hold(s.Slot);
        if (ofType != null)
            h.Own.InsertRange(0, ofType.Where(t => t != null && !h.Own.Contains(t)).Distinct().ToList());
        Begin(s, h);
    }

    private static void Begin(Sprite s, Held h)
    {
        int k = s.Slot;
        h.Applied = true;
        (h.SpeedBefore, h.FlagsBefore, h.Flags3Before, h.Flags5Before) = (ModHost.Enemies.SpriteSlotSpeeds[k], sprite_flags[k], sprite_flags3[k], sprite_flags5[k]);
        Apply(s, h);
    }

    // Its numbers from all its traits; those new to it start, those it no longer has end.
    private static void Apply(Sprite s, Held h)
    {
        int k = s.Slot;
        var before = h.All;
        double health = h.Health;
        Sum(h);
        // (a Gibo's body keeps the health of its nucleus, a sprite it sends out again and again)
        bool gibo = sprite_type[k] == 0xc3 && s.ModType == null, nucleus = gibo && sprite_B[k] != 0;
        if (h.Health != health && !nucleus)
        {
            double times = h.Health / Math.Max(health, 1 / 255.0);
            byte Times(byte n) => n == 0 ? n : (byte)Math.Clamp((int)Math.Round(n * times), 1, 255);
            sprite_health[k] = Times(sprite_health[k]);
            if (gibo)
                sprite_G[k] = Times(sprite_G[k]);
            HealthRunner.Times(k, times);
        }
        Numbers(k, h);
        foreach (var t in before)
            if (Array.IndexOf(h.All, t) < 0)
                Call(t, s, "Ended", t.Ended);
        foreach (var t in h.All)
            if (Array.IndexOf(before, t) < 0)
                Call(t, s, "Started", t.Started);
    }

    private static void Sum(Held h)
    {
        var all = new List<Trait>();
        foreach (var t in h.Own)
            t.Collect(all);
        h.All = all.ToArray();
        h.Health = 1;
        foreach (var t in h.All)
            h.Health *= t.Health;
        Refresh(h);
    }

    // What may change on a trait while a sprite has it.
    private static void Refresh(Held h)
    {
        (h.Speed, h.Damage, h.Scale, h.Hover) = (1, 1, 1, 0);
        foreach (var t in h.All)
        {
            h.Speed *= t.Speed;
            h.Damage *= t.Damage;
            h.Scale *= t.Scale;
            h.Hover = Math.Max(h.Hover, t.Hover);
        }
    }

    private static void Numbers(int k, Held h)
    {
        int own = h.SpeedBefore != 0 ? h.SpeedBefore : ModHost.Enemies.SpriteSpeeds is { } types && types[sprite_type[k]] != 0 ? types[sprite_type[k]] : 100;
        double speed = h.Speed * h.Statuses.Speed;
        ModHost.Enemies.SpriteSlotSpeeds[k] = speed == 1 ? h.SpeedBefore : (byte)Math.Clamp((int)Math.Round(own * speed), 1, 255);
        // a flier: the ground does nothing to it, and it has a shadow. While it flies only: else they are its own, and its mod's to change
        if (h.Hover > 0)
        {
            if (!h.Flies)
                (h.Flies, h.FlagsBefore, h.Flags3Before, h.Flags5Before, h.HeightBefore) =
                    (true, sprite_flags[k], sprite_flags3[k], (byte)(h.Flags5Before & 0x0f | sprite_flags5[k] & 0x80), sprite_z[k]);
            Bits(sprite_flags, k, 0x01, 0);
            Bits(sprite_flags3, k, 0x10, 0x10);
            Bits(sprite_flags5, k, 0x80, 0x80);
        }
        else if (h.Flies)
        {
            h.Flies = false;
            Bits(sprite_flags, k, 0x01, h.FlagsBefore);
            Bits(sprite_flags3, k, 0x10, h.Flags3Before);
            Bits(sprite_flags5, k, 0x80, h.Flags5Before);
            (sprite_z[k], sprite_z_vel[k], sprite_z_subpos[k]) = (h.HeightBefore, 0, 0);
        }
        if (h.All.LastOrDefault(t => t.PrizePack != null)?.PrizePack is int prize)
        {
            if (!h.Prizes)
                (h.Prizes, h.Flags5Before) = (true, (byte)(h.Flags5Before & 0x80 | sprite_flags5[k] & 0x0f));
            Bits(sprite_flags5, k, 0x0f, (byte)Math.Clamp(prize, 0, 7));
        }
        else if (h.Prizes)
        {
            h.Prizes = false;
            Bits(sprite_flags5, k, 0x0f, h.Flags5Before);
        }
    }

    private static void Bits(SpriteByteArray flags, int k, int bits, byte value) => flags[k] = (byte)(flags[k] & ~bits | value & bits);

    /// <summary>The sprite of a slot is gone (its actor as it was; null: nobody asked for it).</summary>
    public static void Gone(int k, Sprite before)
    {
        if (At(k) is not { } h)
            return;
        s_slot[k] = null;
        TraitWorks.Gone(before, h);
        if (h.Applied)
            ModHost.Enemies.SpriteSlotSpeeds[k] = 0;
        if (before != null && h.Applied)
            foreach (var t in h.All)
                Call(t, before, "Ended", t.Ended);
        StatusRunner.Gone(before, h.Statuses);
    }

    public static void SlotsSwapped(int a, int b) => (s_slot[a], s_slot[b]) = (s_slot[b], s_slot[a]);

    // ---- each frame

    /// <summary>After the game's frame: what each trait does, for the sprites that acted.</summary>
    public static void AfterFrame()
    {
        if (!Any || main_module_index is not (0x07 or 0x09 or 0x0b) || submodule_index != 0 || ModHost.Enemies.AllHeld)
            return;
        StatusRunner.AfterFrame();
        for (int k = 0; k < ActorTable.SlotCount; k++)
        {
            if (At(k) is not { Applied: true } h || ModHost.Enemies.IsHeld(k) || DungBigRoom.Asleep(k) || h.All.Length == 0 || ActorTable.At(k) is not { } s || At(k) != h || sprite_state[k] != 9 || sprite_pause[k] != 0)
                continue;
            Refresh(h);
            Numbers(k, h);
            if (h.Hover > 0)
                Fly(k, h);
            h.Time++;
            foreach (var t in h.All)
            {
                if (t.Shoots is { } shot && (h.Time + k * 37) % t.ShootEvery == 0)
                    Shoot(s, t, shot);
                TraitWorks.Update(s, h, t);
                Call(t, s, "Updated", t.Updated);
                if (!s.Exists || At(s.Slot) != h)
                    break;
            }
        }
    }

    // Up to its height and there, a little up and down.
    private static void Fly(int k, Held h)
    {
        int at = h.Hover + (int)Math.Round(2 * Math.Sin((h.Time + k * 11) * 0.09));
        int z = (sbyte)sprite_z[k];
        if (z > at + 3)
            return;   // (in a leap of its own)
        sprite_z[k] = (byte)(z < at - 3 ? Math.Max(z, 0) + 1 : at);
        (sprite_z_vel[k], sprite_z_subpos[k]) = (0, 0);
    }

    private static void Shoot(Sprite s, Trait t, Shot shot)
    {
        var link = Game.Link;
        if (s.DistanceTo(link) > t.ShootRange || !s.CanSee(link))
            return;
        int floor = s.Floor;
        shot.Type.Spawn(s.X, s.Y, p =>
        {
            p.Floor = floor;
            if (s.Exists)
                SpriteMakers.Set(p.Slot, s.Slot);
            shot.MakeReady(p);
            p.SetVelocityToward(link.X, link.Y + 8, t.ShootSpeed);
            p.FaceMovement();
        });
    }

    // ---- hurting and hurt

    private static byte Resisted(int k, int damageClass, bool hammer, bool thrown, byte damage)
    {
        if (damage == 0)
            return damage;
        int what = thrown ? Trait.kThrown : damageClass is >= 1 and <= 5 ? hammer ? Trait.kHammer : Trait.kSword : damageClass;
        var gives = (uint)what < (uint)StatusRegistry.Instance.ByWeapon.Length ? StatusRegistry.Instance.ByWeapon[what] : null;
        double times = 1;
        if (At(k) is { Applied: true } h)
        {
            if (TraitWorks.Stopped(k, h, damageClass, hammer, thrown))
                return 0;
            foreach (var t in h.All)
                times *= t.TimesOf(what);
        }
        if (times == 0)
            return 0;
        if (gives is { } g)
        {
            ActorTable.At(k)?.Statuses.Give(g.Effect, g.Frames, Game.Link);
            damage = (byte)(g.Damage ?? damage);
        }
        // (249 and up are no numbers: a stun, a freeze, a burn, a spell)
        return times == 1 || damage >= 249 ? damage : (byte)Math.Clamp((int)Math.Round(damage * times), 1, 248);
    }

    /// <summary>How long an effect lasts on a sprite and how much it hurts it, by its traits: 0 not at all.</summary>
    public static double TimesAgainst(int k, StatusEffect effect)
    {
        double times = 1;
        if (At(k) is { } h)
            foreach (var t in h.All)
                times *= t.TimesOf(effect);
        return times;
    }

    /// <summary>How much a weapon made of an element hurts a sprite, by its traits.</summary>
    public static double TimesAgainst(int k, Element element)
    {
        double times = 1;
        if (At(k) is { } h)
            foreach (var t in h.All)
                times *= t.TimesOf(element);
        return times;
    }

    /// <summary>What a sprite's traits, or those of the one that shot it, put on whom it hurts.</summary>
    public static void Inflict(Sprite by, Creature whom)
    {
        if (!Any || by == null || whom == null)
            return;
        if (At(by.Slot) is not { Applied: true } && by.Maker is { } maker)
            by = maker;
        if (At(by.Slot) is not { Applied: true } h)
            return;
        foreach (var t in h.All)
            foreach (var g in t.Inflicts)
                // (not the game's chance: a replay goes the same way)
                if (g.Chance >= 1 || (ModHooks.Frame * 61 + by.Slot * 17) % 100 < g.Chance * 100)
                    whom.Statuses.Give(g.Effect, g.Frames, by);
    }

    public static bool Damaging(Sprite s, DamageArgs e)
    {
        if (!Any || s == null || At(s.Slot) is not { Applied: true } h)
            return false;
        TraitWorks.Shielded(s, h, e);
        foreach (var t in h.All)
            Call(t, s, "Damaging", t.Damaging == null ? null : me => t.Damaging(me, e));
        return true;
    }

    /// <summary>Link is about to be hurt by a sprite, or by what one shot.</summary>
    public static bool HurtingLink(DamageArgs e)
    {
        if (!Any || (e.Attacker ?? e.Shooter) is not { } by)
            return false;
        if (At(by.Slot) is not { Applied: true } && by.Maker is { } maker)
            by = maker;
        if (At(by.Slot) is not { Applied: true } h)
            return false;
        if (h.Damage != 1 && e.Amount > 0)
            e.Amount = h.Damage == 0 ? 0 : Math.Max(1, (int)Math.Round(e.Amount * h.Damage));
        if (e.Amount > 0 && !e.Cancel)
            foreach (var t in h.All)
                TraitWorks.Takes(t);
        foreach (var t in h.All)
            Call(t, by, "HurtingLink", t.HurtingLink == null ? null : me => t.HurtingLink(me, e));
        return true;
    }

    public static void Damaged(Sprite s, int amount)
    {
        if (At(s.Slot) is { Applied: true } h)
            foreach (var t in h.All)
                Call(t, s, "Damaged", t.Damaged == null ? null : me => t.Damaged(me, amount));
    }

    public static void Died(Sprite s)
    {
        if (At(s.Slot) is { Applied: true } h)
            foreach (var t in h.All)
            {
                TraitWorks.Died(s, h, t);
                Call(t, s, "Died", t.Died);
            }
    }

    private static readonly HashSet<(Trait, string)> s_told = new();

    // The mod's code; an error is told once, the trait goes on.
    private static void Call(Trait t, Sprite s, string what, Action<Sprite> code)
    {
        if (code == null)
            return;
        try { code(s); }
        catch (Exception ex)
        {
            if (s_told.Add((t, what)))
                ModLog.Error(t.Mod, $"api: trait {t.FullId} {what} on {s} (told once)", ex);
        }
    }

    // ---- asked

    public static Abilities AbilitiesOf(int k, Abilities own)
    {
        if (At(k) is not { } h)
            return own;
        foreach (var t in h.All)
        {
            own = own & ~t.Takes | t.Gives;
            if (t.Shoots != null) own |= Abilities.Shoots;
            if (t.Hover > 0) own |= Abilities.Flies;
        }
        return own;
    }

    /// <summary>Its traits change its colors.</summary>
    public static bool Colors(int k) => Any && (At(k) is { Applied: true } h && Array.Exists(h.All, t => t.Color != null) || At(k) is { } on && on.Statuses.List.Exists(s => s.Effect.Color != null));

    /// <summary>What was drawn of it since the mark, in its traits' colors.</summary>
    public static void Paint(int k, int mark)
    {
        foreach (var t in At(k).All)
            if (t.Color is { } color)
                GraphicsRegistry.Instance.RecolorSince(mark, color);
        foreach (var s in At(k).Statuses.List)
            if (s.Effect.Color is { } color)
                GraphicsRegistry.Instance.RecolorSince(mark, color);
    }

    /// <summary>Suddenly at another place around Link, one it can stand on and see him from (the ready magic trait).</summary>
    public static void Blink(Sprite s)
    {
        if (!s.IsAlive || s.Kind == ActorKind.Boss)
            return;
        var link = Game.Link;
        int first = (int)(ModHooks.Frame * 7 % 8);   // (not the game's chance: a replay goes the same way)
        for (int i = 0; i < 8; i++)
        {
            double way = (first + i * 3) % 8 * Math.PI / 4;
            int x = link.X + (int)Math.Round(Math.Cos(way) * 64), y = link.Y + 8 + (int)Math.Round(Math.Sin(way) * 64);
            if (s.DistanceTo(x, y) < 32 || !s.CanStandAt(x, y))
                continue;
            Glitter.Burst(s, Glitter.Stars);
            (s.X, s.Y, s.VelocityX, s.VelocityY) = (x, y, 0, 0);
            Glitter.Burst(s, Glitter.Stars);
            return;
        }
    }

    // ---- saved moments

    internal sealed record Kept(int Slot, string[] Own, string Breed, bool Applied, double Health, int Time, byte[] Before, StatusRunner.KeptAll Statuses = null,
                                 bool Broken = false, int[] Called = null, bool IsCalled = false, bool IsPart = false);

    public static List<Kept> Keep()
    {
        if (!Any)
            return null;
        var list = new List<Kept>();
        for (int k = 0; k < ActorTable.SlotCount; k++)
            if (At(k) is { } h && sprite_state[k] != 0)
                list.Add(new Kept(k, h.Own.Select(t => t.FullId).ToArray(), h.Breed?.FullId, h.Applied, h.Health, h.Time,
                                  new[] { h.SpeedBefore, h.FlagsBefore, h.Flags3Before, h.Flags5Before, h.HeightBefore }, StatusRunner.Keep(h.Statuses),
                                  h.Known.Broken, h.Known.Called.Where(c => c.Exists).Select(c => c.Slot).ToArray(), h.Known.IsCalled, h.Known.IsPart));
        return list.Count == 0 ? null : list;
    }

    /// <summary>The sprites of a saved moment are back: their traits with them (null: it has none).</summary>
    public static void PutBack(List<Kept> kept)
    {
        if (!Any && kept == null)
            return;
        s_restoring = true;
        try
        {
            for (int k = 0; k < s_slot.Length; k++)
                Gone(k, null);
            ActorTable.LookAgain();
        }
        finally { s_restoring = false; }
        foreach (var o in kept ?? new())
        {
            if (o.Slot >= ActorTable.SlotCount || ActorTable.At(o.Slot) is not { } s)
                continue;
            var h = Hold(o.Slot);
            foreach (var id in o.Own)
            {
                if (TraitRegistry.Instance.Find(id) is { } t) h.Own.Add(t);
                else ModLog.Write("states", $"the trait {id} is gone: {s} is without it");
            }
            if (o.Breed != null && BreedRegistry.Instance.Find(o.Breed) is { } breed)
                SetBreed(s, breed);
            h.Time = o.Time;
            (h.Known.Broken, h.Known.IsCalled, h.Known.IsPart) = (o.Broken, o.IsCalled, o.IsPart);
            foreach (int c in o.Called ?? Array.Empty<int>())
                if (c < ActorTable.SlotCount && ActorTable.At(c) is { } called)
                    h.Known.Called.Add(called);
            if (!o.Applied)
            {
                StatusRunner.PutBack(s, h.Statuses, o.Statuses);
                continue;
            }
            (h.Applied, h.SpeedBefore, h.FlagsBefore, h.Flags3Before, h.Flags5Before) = (true, o.Before[0], o.Before[1], o.Before[2], o.Before[3]);
            h.HeightBefore = o.Before.Length > 4 ? o.Before[4] : (byte)0;
            Sum(h);
            (h.Flies, h.Prizes) = (h.Hover > 0, Array.Exists(h.All, t => t.PrizePack != null));
            h.Health = o.Health;   // (as it was given: its health is already so)
            Numbers(o.Slot, h);
            foreach (var t in h.All)
                Call(t, s, "Started", t.Started);
            StatusRunner.PutBack(s, h.Statuses, o.Statuses);
        }
    }
}
