using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>What Link's perks do, frame by frame, the choice of cards, and all of it in saved states and the game file.</summary>
internal static class PerkRunner
{
    private sealed class Ring { public HeldPerk Held; public BlastPart Part; public int X, Y, Floor, Wait, Age; public HashSet<int> Struck = new(); }
    private sealed class Copy { public HeldPerk Held; public DecoyPart Part; public int X, Y, Floor, Left; public ModImage Image; public int OffsetX, OffsetY; }
    private readonly record struct Shade(ModImage Image, int X, int Y, long From);
    private readonly record struct Blow(HeldPerk Held, PerkPart Part, double Cuts);

    private static readonly List<Ring> s_rings = new();
    private static readonly List<Copy> s_copies = new();
    private static readonly List<Shade> s_shades = new();                // (only for the eye)
    private static readonly Dictionary<int, Blow> s_own = new();         // a perk's blows on their way, by slot
    private static readonly Dictionary<int, Blow> s_last = new();        // the last blow of each slot, if a perk's
    private static double s_rest, s_restOnLink, s_magic, s_healing, s_spin;   // parts of a point, for the next time
    private static int s_swing = -1, s_pace = 100;
    private static bool s_unhurt, s_unhurtBefore, s_installed;
    private static Buttons s_pressed;   // (by any of the players: the cards answer to everybody)
    private static readonly Buttons[] s_held = new Buttons[ZeldaGame.Partners.Most], s_mute = new Buttons[ZeldaGame.Partners.Most];   // each player's (s_mute: held since the cards; nothing for the game until they are let go)

    private static IReadOnlyList<PerkSet> Sets => PerkRegistry.Instance.Sets;
    private static List<PerkSet> s_on = new();   // the sets that run

    /// <summary>Link has perks.</summary>
    public static bool Any { get; private set; }

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        TraitRunner.Install();   // (what holds Link)
        HudDrawings.Instance.AddFixed(PerkDrawing.Cards);
        EventHub.Instance.Sprites.Died.Subscribe(e => { if (Any && IsFoe(e.Sprite)) Beaten(e.Sprite); });
        EventHub.Instance.World.RoomEntered.Subscribe(_ => Entered());
        EventHub.Instance.World.AreaEntered.Subscribe(_ => Entered());
    }

    private static void Changed()
    {
        s_on = Sets.Where(s => s.IsRunning).ToList();
        Any = s_on.Exists(s => s.Mine.Count > 0);
    }

    // ---- what he has

    private static IEnumerable<(HeldPerk Held, PerkPart Part)> Live()
    {
        if (!Any)
            return Array.Empty<(HeldPerk, PerkPart)>();
        var all = new List<(HeldPerk, PerkPart)>();
        foreach (var set in s_on)
            foreach (var held in set.Mine)
                foreach (var part in held.Perk.Parts)
                    if (held.Live.Contains(part))
                        all.Add((held, part));
        return all;
    }

    private static bool Counts(HeldPerk held, PerkPart part)
    {
        if (part == null || !part.On)
            return false;
        bool yes = true;
        if (part.When != null)
            Call(held, part, "When", () => yes = part.When(held));
        return yes;
    }

    // What began and what ended to count: parts come, go and are turned on and off as mods like.
    private static void Look(HeldPerk held)
    {
        foreach (var part in held.Live.Where(q => !held.Perk.Parts.Contains(q) || !Counts(held, q)).ToArray())
            Stop(held, part);
        foreach (var part in held.Perk.Parts.ToArray())
            if (!held.Live.Contains(part) && Counts(held, part) && held.Live.Add(part))
            {
                Call(held, part, "Started", () => part.OnStarted(held));
                Call(held, part, "Started", part.Started == null ? null : () => part.Started(held));
            }
    }

    private static void Stop(HeldPerk held, PerkPart part)
    {
        if (!held.Live.Remove(part))
            return;
        Call(held, part, "Ended", () => part.OnEnded(held));
        Call(held, part, "Ended", part.Ended == null ? null : () => part.Ended(held));
    }

    public static HeldPerk Give(PerkSet set, Perk perk, int times, string tag)
    {
        var held = set.Held(perk);
        if (held == null)
            set.Mine.Add(held = new HeldPerk(set, perk, 0));
        held.Count += times;
        Changed();
        Look(held);
        foreach (var part in held.Live.ToArray())
        {
            Call(held, part, "Taken", () => part.OnTaken(held));
            Call(held, part, "Taken", part.Taken == null ? null : () => part.Taken(held));
        }
        Rules();
        PerkRegistry.Instance.Taken.Raise(new PerkArgs(held, tag));
        return held;
    }

    public static bool Take(HeldPerk held, int times)
    {
        if (times <= 0 || !held.Set.Mine.Contains(held))
            return false;
        if ((held.Count -= times) > 0)
            return true;
        held.Count = 0;
        Gone(held);
        Changed();
        if (Any) Rules();
        else Nothing();
        return true;
    }

    private static void Gone(HeldPerk held)
    {
        held.Set.Mine.Remove(held);
        foreach (var part in held.Live.ToArray())
            Stop(held, part);
        s_rings.RemoveAll(r => r.Held == held);
        s_copies.RemoveAll(c => c.Held == held);
        foreach (var of in new[] { s_own, s_last })
            foreach (int k in of.Where(b => b.Value.Held == held).Select(b => b.Key).ToArray())
                of.Remove(k);
    }

    public static void Start(PerkSet set)
    {
        Install();
        set.IsRunning = true;
        Changed();
    }

    public static void End(PerkSet set)
    {
        set.CallOff();
        foreach (var held in set.Mine.ToArray())
            Gone(held);
        set.IsRunning = false;
        Changed();
        if (Any)
            Rules();
        else
            Nothing();
    }

    // No perk is left: the game as it is without them.
    private static void Nothing()
    {
        (s_rest, s_restOnLink, s_magic, s_healing, s_spin, s_swing) = (0, 0, 0, 0, 0, -1);
        s_rings.Clear();
        s_copies.Clear();
        s_shades.Clear();
        s_own.Clear();
        s_last.Clear();
        if (s_unhurt || s_unhurtBefore)
            link_disable_sprite_damage = 0;
        s_unhurt = s_unhurtBefore = false;
        if (s_flying > 0)
            Landed();
        s_safe = null;
        Rules();
    }

    // ---- the numbers

    public static double Value(PerkNumber number, DamageArgs blow)
    {
        double all = number.Base, times = 1;
        foreach (var (held, part) in Live())
            if (part is NumberPart n && n.Number == number)
                Call(held, part, "number", () =>
                {
                    if (n.Which != null && (blow == null || !n.Which(blow)))
                        return;
                    if (n.Adds != null) all += n.Adds(held.Count);
                    if (n.Multiplies != null) times *= n.Multiplies(held.Count);
                });
        all *= times;
        return double.IsFinite(all) ? all : number.Base;
    }

    // The game's rules the parts turn, beside what mods set there (ModHost asks for both): nobody's setting is lost.
    /// <summary>He can dash without the boots, for a perk.</summary>
    public static bool NoBoots { get; private set; }
    /// <summary>The first sword with a beam at any health, for a perk; 0: none has.</summary>
    public static int BeamFrom { get; private set; }

    private static void Rules()
    {
        (NoBoots, BeamFrom) = (false, 0);
        foreach (var (_, part) in Live())
        {
            NoBoots |= part is DashPart { NoBoots: true };
            if (part is BeamPart b && (BeamFrom == 0 || b.FromSword < BeamFrom))
                BeamFrom = Math.Clamp(b.FromSword, 1, 4);
        }
        var numbers = PerkRegistry.Instance;
        int pace = (int)Math.Clamp(Math.Round(numbers.Speed.Now * 100), 1, 400);
        if (pace != s_pace)
        {
            s_pace = pace;
            StatusRunner.ShowLink();
        }
        ModHost.Player.SpinPace = (int)Math.Clamp(Math.Round(numbers.SpinSpeed.Now * 100), 0, 400);
    }

    /// <summary>How fast his perks let him walk, 1 as without.</summary>
    public static double Pace => s_pace / 100.0;

    // ---- blows

    // (what neither hurts nor can be hurt is no enemy: a light, a thing of a mod's)
    public static bool IsFoe(Sprite s) => s != null && s.Kind is ActorKind.Enemy or ActorKind.Boss && !s.IsShot && !s.IsScout && !s.IsFightProp
        && !(s.Untouchable && s.Harmless) && s.ModType is not { Untouchable: true, ContactDamage: 0 };

    public static IEnumerable<Sprite> Foes(Func<Sprite, bool> which) =>
        Game.Actors.OfType<Sprite>().Where(s => s.Exists && s.IsAlive && IsFoe(s) && !s.IsEnding && (which == null || which(s))).ToArray();

    public static Box BodyOf(Sprite s) => s.HitBox is { Width: > 0, Height: > 0 } box ? box : new Box(s.X, s.Y, 16, 16);

    private static double SwordPower => link_sword_type switch { 2 => 4, 3 => 8, 4 => 16, _ => 2 };

    public static bool Strike(HeldPerk held, PerkPart part, Sprite foe, double cuts, IPlaced from)
    {
        double much = cuts * SwordPower;
        if (much <= 0 || sprite_hit_timer[foe.Slot] != 0 || !foe.HurtBy(Math.Max(1, (int)Math.Round(much)), from, 48))
            return false;
        s_own[foe.Slot] = new Blow(held, part, cuts);
        return true;
    }

    /// <summary>The part whose blow was the last this one took; null: another's.</summary>
    public static PerkPart BeatenBy(Sprite s) => s != null && s_last.TryGetValue(s.Slot, out var b) ? b.Part : null;

    /// <summary>Times so much, what is less than a point remembered.</summary>
    public static void Scale(DamageArgs a, double by)
    {
        if (by == 1 || a.Amount <= 0)
            return;
        double exact = Math.Max(0, (a.Amount + a.Part) * by);
        a.Amount = (int)exact;
        a.Part = exact - a.Amount;
        a.Scaled = true;
    }

    // The parts of points left over add up from blow to blow; a blow that takes anything takes one at least.
    private static void Settle(DamageArgs a, ref double rest)
    {
        if (!a.Scaled)
            return;
        double all = a.Amount + a.Part + rest;
        bool some = a.Amount + a.Part > 0;
        a.Amount = some ? Math.Max(1, (int)all) : 0;
        rest = some ? Math.Clamp(all - a.Amount, 0, 1) : rest;
        a.Part = 0;
    }

    /// <summary>A blow is about to hurt a sprite: a weapon of Link's or a perk's own.</summary>
    public static void Striking(DamageArgs a)
    {
        int k = a.Sprite?.Slot ?? -1;
        if (k < 0)
            return;
        bool own = a.DamageClass < 0 && a.Status == null && s_own.Remove(k, out var mine) && Mark(a, mine);
        s_own.Remove(k);
        if (own) s_last[k] = new Blow(a.Perk, a.PerkPart, a.Cuts);
        else s_last.Remove(k);
        if (!Any || !own && a.DamageClass < 0 && a.OwnWeapon == null || !IsFoe(a.Sprite))
            return;
        var numbers = PerkRegistry.Instance;
        if (a.Amount < 249)   // (from there on it is no wound but a stun, a fire...)
        {
            Scale(a, numbers.Damage.For(a));
            double luck = numbers.Luck.For(a);
            if (luck > 0 && GameRandom.Instance.NextDouble() < luck)
            {
                a.IsLucky = true;
                Scale(a, numbers.LuckyDamage.For(a));
            }
        }
        Each("Striking", (h, q) => { q.OnStriking(h, a); q.Striking?.Invoke(h, a); });
        Settle(a, ref s_rest);
        double push = numbers.Push.For(a);
        if (push != 1 && sprite_F[k] is > 0 and < 128)
            sprite_F[k] = (byte)Math.Clamp(sprite_F[k] * push, 1, 127);
    }

    private static bool Mark(DamageArgs a, Blow b)
    {
        (a.Perk, a.PerkPart, a.Cuts) = (b.Held, b.Part, b.Cuts);
        return true;
    }

    /// <summary>The blow is what it is, mods' changes too.</summary>
    public static void Struck(DamageArgs a)
    {
        if (Any && !a.Cancel && a.Amount > 0 && (a.DamageClass >= 0 || a.OwnWeapon != null) && IsFoe(a.Sprite))
            Tell(PerkMoment.Strike, a.Sprite, a);
    }

    public static void Hurting(DamageArgs a)
    {
        if (!Any)
            return;
        Scale(a, PerkRegistry.Instance.DamageTaken.For(a));
        Each("Hurting", (h, q) => { q.OnHurting(h, a); q.Hurting?.Invoke(h, a); });
        if (!a.Cancel)
            Settle(a, ref s_restOnLink);
    }

    public static void Hurt(DamageArgs a)
    {
        if (Any && !a.Cancel && a.Amount > 0)
            Tell(PerkMoment.Hurt, null, a);
    }

    // ---- the moments

    private static void Tell(PerkMoment moment, Sprite who, DamageArgs blow)
    {
        int x = Game.Link.X + 8, y = Game.Link.Y + 14;
        if (who != null)
        {
            var box = BodyOf(who);
            (x, y) = (box.X + box.Width / 2, box.Y + box.Height / 2);
        }
        var e = new PerkEvent(moment, who, x, y, blow);
        Each(moment.ToString(), (h, q) => { q.OnHappened(h, e); q.Happened?.Invoke(h, e); });
    }

    private static void Beaten(Sprite s)
    {
        Each("Beaten", (h, q) => q.Beaten?.Invoke(h, s));
        Tell(PerkMoment.Beaten, s, null);
        s_last.Remove(s.Slot);
        s_own.Remove(s.Slot);
    }

    private static void Entered()
    {
        if (!Any || ModHooks.SpritesAreBack)   // (a state loaded: no new place)
            return;
        s_rings.Clear();
        s_copies.Clear();
        s_shades.Clear();
        s_safe = null;
        Tell(PerkMoment.Entered, null, null);
    }

    private static void Each(string what, Action<HeldPerk, PerkPart> with)
    {
        foreach (var (held, part) in Live())
            if (held.Live.Contains(part))
                Call(held, part, what, () => with(held, part));
    }

    private static readonly HashSet<(PerkPart, string)> s_told = new();

    // The mod's code; an error is told once, the perk goes on.
    private static void Call(HeldPerk held, PerkPart part, string what, Action code)
    {
        if (code == null)
            return;
        try { code(); }
        catch (Exception ex)
        {
            if (s_told.Add((part, what)))
                ModLog.Error(held.Perk.Mod, $"api: perk {held.Perk.FullId}, part {part.Id} {what} (told once)", ex);
        }
    }

    private static void Safe(PerkSet set, string what, Action code)
    {
        try { code(); }
        catch (Exception ex) { ModLog.Error(set.Mod, $"api: perks {set.FullId} {what}", ex); }
    }

    // ---- each frame

    private static bool Playing => main_module_index is 7 or 9 or 0x0b && submodule_index == 0;

    /// <summary>A player's buttons of the coming frame, the <paramref name="first"/> of them or another: none for the game while the cards are there, or as he flies.</summary>
    public static int Inputs(int inputs, int player, bool first)
    {
        var now = (Buttons)(inputs & 0xfff);
        s_pressed = (first ? 0 : s_pressed) | now & ~s_held[player];
        s_held[player] = now;
        s_mute[player] = s_choosing != null ? now & ~(Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right) : s_mute[player] & now;   // (he may walk on at once)
        return s_choosing != null || s_flying > 0 && Playing ? inputs & ~FourthItem.All : inputs & ~(int)s_mute[player];   // (a text over his flight is read)
    }

    /// <summary>Everything stands still for the cards.</summary>
    public static bool IsChoosing => s_choosing != null;
    /// <summary>Link neither walks nor is walked: for the cards, or as he flies back.</summary>
    public static bool IsHolding => s_choosing != null || s_flying > 0;

    public static void AfterFrame()
    {
        if (s_on.Count == 0)
            return;
        if (main_module_index is 0 or 1)
        {
            foreach (var set in s_on.ToArray())
                End(set);
            return;
        }
        if (s_choosing != null)
        {
            Choose();
            Draw();
            return;
        }
        foreach (var set in s_on)
            foreach (var held in set.Mine.ToArray())
                Look(held);
        if (Playing && !ModHost.Enemies.AllHeld)
        {
            if (Any)
                Play();
            NextChoice();
        }
        else if (Any)
            Calm();
        Rules();
        Draw();
    }

    /// <summary>A stroke of a mod's weapon begins.</summary>
    public static void Swung()
    {
        if (Any)
            Tell(PerkMoment.Swing, null, null);
    }

    private static void Play()
    {
        int swing = (button_mask_b_y & 0x80) != 0 && link_sword_type is not (0 or 0xff) ? button_b_frames : -1;
        if (swing >= 0 && swing < 9 && (s_swing < 0 || swing < s_swing && swing <= 1))
            Tell(PerkMoment.Swing, null, null);
        s_swing = swing;
        var link = Game.Link;
        var numbers = PerkRegistry.Instance;
        if (link.IsAlive)
        {
            int magic = Whole(ref s_magic, link.Magic < 128 ? numbers.Magic.Now / 60 : 0), health = Whole(ref s_healing, link.Health < link.MaxHealth ? numbers.Healing.Now / 60 : 0);
            if (magic != 0) link.Magic = Math.Clamp(link.Magic + magic, 0, 128);
            if (health != 0) link.Health = Math.Clamp(link.Health + health, 1, link.MaxHealth);
        }
        // (the last step to the spin is the game's own, with its sound and its spark)
        if (swing >= 9 && link.SpinCharge is > 0 and < 47 && Whole(ref s_spin, numbers.SpinCharge.Now - 1) is var more and > 0)
            link.SpinCharge = Math.Min(47, link.SpinCharge + more);
        Pull(numbers.Reach.Now, numbers.ReachSpeed.Now);
        Fly();
        Each("Updated", (h, q) => { q.OnUpdated(h); q.Updated?.Invoke(h); });
        Calm();
        KnowGround();
        RunRings();
        RunCopies();
    }

    private static int Whole(ref double rest, double more)
    {
        rest += more;
        int whole = (int)rest;
        rest -= whole;
        return whole;
    }

    /// <summary>Nothing an enemy does touches him in the coming frame.</summary>
    public static void Unhurt()
    {
        link_disable_sprite_damage = 1;
        s_unhurt = true;
    }

    // What kept him unhurt is over.
    private static void Calm()
    {
        if (s_unhurtBefore && !s_unhurt)
            link_disable_sprite_damage = 0;
        (s_unhurtBefore, s_unhurt) = (s_unhurt, false);
    }

    // What enemies leave and pots hide: hearts, rupees, bombs, magic, arrows, fairies. Not what a room or a chest has.
    private static void Pull(double far, double speed)
    {
        if (far <= 0 || speed <= 0)
            return;
        var link = Game.Link;
        foreach (var s in Game.Actors.OfType<Sprite>().Where(s => s.Exists && s.ModType == null && (int)s.GameType is >= 0xd8 and <= 0xe3 && s.Floor == link.Floor).ToArray())
        {
            double dx = link.X - s.X, dy = link.Y + 6 - s.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 1 || d > far)
                continue;
            double step = Math.Min(speed, d);
            s.X += (int)Math.Round(dx / d * step);
            s.Y += (int)Math.Round(dy / d * step);
        }
    }

    // ---- the ready parts' things

    public static void Blast(HeldPerk held, BlastPart part, int x, int y, Sprite from)
    {
        if (s_rings.Count >= 24)
            return;
        var ring = new Ring { Held = held, Part = part, X = x, Y = y, Floor = from?.Floor ?? Game.Link.Floor, Wait = Math.Max(0, part.Delay) };
        if (from != null && part.At == PerkMoment.Beaten)
            ring.Struck.Add(from.Slot);
        s_rings.Add(ring);
    }

    private static double ReachOf(Ring r)
    {
        double t = Math.Clamp((r.Age + 1.0) / Math.Max(1, r.Part.Frames), 0, 1);
        return Math.Clamp(r.Part.Radius(r.Held.Count), 4, 200) * (0.3 + 0.7 * (1 - (1 - t) * (1 - t)));
    }

    private static void RunRings()
    {
        foreach (var r in s_rings.ToArray())
            Call(r.Held, r.Part, "blast", () =>
            {
                if (r.Wait-- > 0)
                    return;
                if (r.Age == 0 && r.Part.Sound is { } sound)
                    GameSound.Instance.PlayEffect(sound);
                double reach = ReachOf(r);
                r.Age++;
                foreach (var foe in Foes(r.Part.Which))
                {
                    var box = BodyOf(foe);
                    double dx = Math.Clamp(r.X, box.X, box.X + box.Width) - r.X, dy = Math.Clamp(r.Y, box.Y, box.Y + box.Height) - r.Y;
                    if (foe.Floor != r.Floor || dx * dx + dy * dy > reach * reach || r.Struck.Contains(foe.Slot))
                        continue;
                    if (!Strike(r.Held, r.Part, foe, r.Part.Damage(r.Held.Count), new Spot(r.X - 8, r.Y - 8, r.Floor)))
                        continue;
                    r.Struck.Add(foe.Slot);
                    if (r.Part.Gives != null)
                        foe.Statuses.Give(r.Part.Gives, null, Game.Link);
                }
            });
        s_rings.RemoveAll(r => r.Age >= r.Part.Frames);
    }

    private sealed class Spot : IPlaced
    {
        public Spot(int x, int y, int floor) => (X, Y, Floor) = (x, y, floor);
        public int X { get; set; }
        public int Y { get; set; }
        public int Z { get; set; }
        public int Floor { get; set; }
    }

    public static bool HasDecoy(DecoyPart part) => s_copies.Exists(c => c.Part == part);

    public static void LeaveDecoy(HeldPerk held, DecoyPart part)
    {
        var copy = new Copy { Held = held, Part = part, X = Game.Link.X, Y = Game.Link.Y, Floor = Game.Link.Floor, Left = Math.Max(1, (int)part.Frames(held.Count)) };
        Dress(copy);
        s_copies.Add(copy);
    }

    private static void Dress(Copy c)
    {
        if (c.Part.Image is { } own)
            (c.Image, c.OffsetX, c.OffsetY) = (own, 8 - own.FrameWidth / 2, 24 - own.FrameHeight);
        else if (Game.Link.Picture() is { } look)
            (c.Image, c.OffsetX, c.OffsetY) = (PerkPictures.Tinted(look.Image, c.Part.Color, 0.45), look.OffsetX, look.OffsetY);
    }

    private static void RunCopies()
    {
        foreach (var c in s_copies)
        {
            c.Left--;
            foreach (var foe in Foes(null))
            {
                if (foe.Kind != ActorKind.Enemy || foe.Floor != c.Floor)
                    continue;
                int dx = c.X - foe.X, dy = c.Y + 6 - foe.Y, far = dx * dx + dy * dy;
                if (far > c.Part.Lures * c.Part.Lures)
                    continue;
                foe.LoseLink(2);
                if (ModHooks.Frame % 2 == 0 && foe.RecoilTimer == 0 && far > 20 * 20 && !foe.Statuses.IsHeld)
                    foe.Push(Math.Abs(dx) > 3 ? Math.Sign(dx) : 0, Math.Abs(dy) > 3 ? Math.Sign(dy) : 0, false);
            }
        }
        s_copies.RemoveAll(c => c.Left <= 0);
    }

    public static void LeaveTrail(uint color)
    {
        if (Game.Link.Picture() is { } look && s_shades.Count < 16)
            s_shades.Add(new Shade(PerkPictures.Tinted(look.Image, color, 0.55, net: true), Game.Link.X + look.OffsetX, Game.Link.Y - Game.Link.Z + look.OffsetY, ModHooks.Frame));
    }

    // ---- a fall that does not count

    private const int kFlight = 30;
    private static (int X, int Y)? s_safe;
    private static (int X, int Y) s_from, s_to;
    private static int s_flying;

    // Where he last stood by himself: not pushed, not at a pit's edge.
    private static void KnowGround()
    {
        var link = Game.Link;
        if (s_flying == 0 && player_near_pit_state == 0 && link.State == LinkState.Ground && link.StunFrames == 0 && link.Z == 0 && link.CurrentMove == null)
            s_safe = (link.X, link.Y);
    }

    /// <summary>He falls just now, and can be put back: he is on his way.</summary>
    public static bool CatchFall()
    {
        if (s_flying > 0 || player_near_pit_state != 2 || link_this_controls_sprite_oam is < 2 or > 5 || s_safe is not { } safe)
            return false;
        (s_from, s_to, s_flying) = ((Game.Link.X, Game.Link.Y), safe, kFlight);
        GameSound.Instance.PlayEffect(SoundEffect.Fairy);
        Fly();
        return true;
    }

    private static void Fly()
    {
        if (s_flying == 0)
            return;
        Awake();
        Unhurt();
        double t = 1 - --s_flying / (double)kFlight;
        var link = Game.Link;
        link.X = (int)Math.Round(s_from.X + (s_to.X - s_from.X) * t);
        link.Y = (int)Math.Round(s_from.Y + (s_to.Y - s_from.Y) * t - 20 * Math.Sin(Math.PI * t));
        link.Facing = (s_flying / 4 % 4) switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right };
        if (s_flying == 0)
            Landed();
    }

    // The game had begun the fall: no control, smaller and smaller.
    private static void Awake()
    {
        player_near_pit_state = 0;
        link_visibility_status = 0;
        tagalong_var5 = 0;   // (who follows him shows again)
        link_player_handler_state = ZeldaGame.Player.kPlayerState_Ground;
        link_this_controls_sprite_oam = 0;
        link_speed_modifier = 0;
        link_speed_setting = 0;
        fallhole_var1 = 0;
    }

    private static void Landed()
    {
        s_flying = 0;
        Awake();
        (Game.Link.X, Game.Link.Y) = s_to;
        countdown_for_blink = 45;
        GameSound.Instance.PlayEffect(SoundEffect.Land);
    }

    // ---- drawn with the game

    private static void Draw()
    {
        if (!Playing)
            return;
        var g = GraphicsRegistry.Instance;
        foreach (var s in s_shades)
            g.DrawWorldStanding(s.Image, 0, s.X, s.Y, s.Y);
        s_shades.RemoveAll(s => ModHooks.Frame - s.From > 12);
        foreach (var c in s_copies)
        {
            if (c.Image == null)
                Dress(c);
            if (c.Image != null && (c.Left > 40 || c.Left % 4 < 2))
                g.DrawWorldStanding(c.Image, 0, c.X + c.OffsetX, c.Y + c.OffsetY, c.Y + 24);
        }
        foreach (var r in s_rings)
            if (r.Age > 0)
            {
                var image = PerkPictures.Ring((int)ReachOf(r), r.Age / (double)Math.Max(1, r.Part.Frames), r.Part.Color);
                g.DrawWorldInFront(image, 0, r.X - image.Width / 2, r.Y - image.Height / 2);
            }
    }

    // ---- the choice

    private static PerkSet s_choosing;

    // Link stands by himself, and nothing he threw or shot is still on its way.
    private static bool IsQuiet
    {
        get
        {
            var link = Game.Link;
            if (GameCutscenes.Instance.IsRunning || link.State != LinkState.Ground || link.SwordFrames != 0 || link.IsDashing || link.Z != 0 || player_near_pit_state != 0 || link.StunFrames != 0 || s_flying > 0 ||
                link.CurrentMove != null || link_item_in_hand != 0 || link_auxiliary_state != 0 || !link.IsAlive)
                return false;
            for (int i = 0; i < 10; i++)
                if (ancilla_type[i] is 0x02 or 0x05 or 0x07 or 0x09 or 0x0b or 0x0c or 0x18 or 0x19 or 0x1a or 0x1c or 0x1f)
                    return false;
            return s_rings.Count == 0;
        }
    }

    private static void NextChoice()
    {
        if (!s_on.Exists(s => s.Waiting.Count > 0) || !IsQuiet)
            return;
        var set = s_on.Find(s => s.Waiting.Count > 0);
        var o = set.Waiting[0];
        set.Waiting.RemoveAt(0);
        var cards = o.Cards;
        if (cards == null)
        {
            cards = new List<Perk>();
            var dice = o.Seed is { } seed ? new GameRandom((long)seed) : GameRandom.Instance;
            Safe(set, "Pick", () => cards = (set.Pick?.Invoke(set, o.Count, dice) ?? ByChance(set, o.Count, dice)).Where(c => c != null).Take(12).ToList());
        }
        var e = new PerkOfferArgs(set, cards.ToList(), o.Tag);
        PerkRegistry.Instance.Offering.Raise(e);
        if (e.Cancel || !set.IsRunning)
            return;
        if (e.Cards.Count(c => c != null) == 0)
        {
            Safe(set, "NothingLeft", () => set.NothingLeft?.Invoke(o.Tag));
            return;
        }
        set.Now = new PerkSet.Choice { Cards = e.Cards.Where(c => c != null).ToList(), Tag = o.Tag };
        set.Now.At = (set.Now.Cards.Count - 1) / 2;
        s_choosing = set;
    }

    private static List<Perk> ByChance(PerkSet set, int count, GameRandom dice)
    {
        var left = set.Available.Where(c => c.Weight > 0).ToList();
        var cards = new List<Perk>();
        while (cards.Count < count && left.Count > 0)
        {
            var from = left;
            if (set.Stronger is { } stronger)
            {
                bool again = count - cards.Count <= stronger;
                from = left.Where(c => set.Has(c) == again).ToList();
                if (from.Count == 0)
                    from = left;
            }
            double at = dice.NextDouble() * from.Sum(c => c.Weight);
            var card = from.FirstOrDefault(c => (at -= c.Weight) < 0) ?? from[^1];
            left.Remove(card);
            cards.Add(card);
        }
        return cards;
    }

    private static void Choose()
    {
        var set = s_choosing;
        var c = set.Now;
        c.Age++;
        if (c.Taken >= 0)
        {
            if (++c.Taken < PerkDrawing.kTakenFor)
                return;
            EndChoice(set);
            var held = Give(set, c.Cards[c.At], 1, c.Tag);
            Safe(set, "Chosen", () => set.Chosen?.Invoke(held, c.Tag));
            return;
        }
        if (c.Age < 24)
            return;   // (still on their way up: a button held from the fight takes none)
        int step = (s_pressed & Buttons.Right) != 0 ? 1 : (s_pressed & Buttons.Left) != 0 ? -1 : 0;
        if (step != 0 && c.Cards.Count > 1)
        {
            c.At = (c.At + step + c.Cards.Count) % c.Cards.Count;
            if (set.Look.StepSound is { } sound)
                GameSound.Instance.PlayEffect(sound);
        }
        if ((s_pressed & Buttons.A) != 0)
        {
            c.Taken = 0;
            if (set.Look.TakeSound is { } sound)
                GameSound.Instance.PlayEffect(sound);
        }
        else if (set.CanSkip && (s_pressed & Buttons.B) != 0)
        {
            EndChoice(set);
            Safe(set, "Skipped", () => set.Skipped?.Invoke(c.Tag));
        }
    }

    public static void EndChoice(PerkSet set)
    {
        if (set.Now == null)
            return;
        set.Now = null;
        if (s_choosing != set)
            return;
        s_choosing = null;
    }

    // ---- saved moments, and the game file

    internal sealed record KeptPerk(string Perk, int Count, Dictionary<string, double> Numbers);
    internal sealed record KeptOffer(string[] Cards, int Count, ulong? Seed, string Tag);
    internal sealed record KeptChoice(string[] Cards, string Tag, int At, int Age, int Taken);
    internal sealed record KeptSet(string Set, KeptPerk[] Perks, KeptOffer[] Offers = null, KeptChoice Choice = null);
    internal sealed record KeptThing(string Set, string Perk, string Part, int X, int Y, int Floor, int Wait, int Age, int[] Struck, double Cuts = 0);
    internal sealed record KeptAll(KeptSet[] Sets, double[] Rests, int Swing, bool Unhurt, int Held, KeptThing[] Rings, KeptThing[] Copies, KeptThing[] Own, KeptThing[] Last, int[] Flight, int[] OthersHeld = null);

    private static KeptSet Keep(PerkSet set, bool now) => new(set.FullId,
        set.Mine.Select(h => new KeptPerk(h.Perk.FullId, h.Count, h.Kept.Count == 0 ? null : new(h.Kept))).ToArray(),
        set.Waiting.Count == 0 ? null : set.Waiting.Select(o => new KeptOffer(o.Cards?.Select(c => c.FullId).ToArray(), o.Count, o.Seed, o.Tag)).ToArray(),
        !now || set.Now is not { } c ? null : new KeptChoice(c.Cards.Select(q => q.FullId).ToArray(), c.Tag, c.At, c.Age, c.Taken));

    private static KeptThing Thing(HeldPerk h, PerkPart part, int x = 0, int y = 0, int floor = 0, int wait = 0, int age = 0, int[] struck = null, double cuts = 0) =>
        new(h.Set.FullId, h.Perk.FullId, part.Id, x, y, floor, wait, age, struck, cuts);

    private static KeptThing[] Blows(Dictionary<int, Blow> of) => of.Count == 0 ? null : of.OrderBy(b => b.Key).Select(b => Thing(b.Value.Held, b.Value.Part, b.Key, cuts: b.Value.Cuts)).ToArray();

    public static KeptAll Keep() => s_on.Count == 0 ? null : new KeptAll(s_on.Select(s => Keep(s, true)).ToArray(), new[] { s_rest, s_restOnLink, s_magic, s_healing, s_spin },
        s_swing, s_unhurtBefore, (int)s_held[0] | (int)s_mute[0] << 12,
        s_rings.Count == 0 ? null : s_rings.Select(r => Thing(r.Held, r.Part, r.X, r.Y, r.Floor, r.Wait, r.Age, r.Struck.Order().ToArray())).ToArray(),
        s_copies.Count == 0 ? null : s_copies.Select(c => Thing(c.Held, c.Part, c.X, c.Y, c.Floor, c.Left)).ToArray(),
        Blows(s_own), Blows(s_last),
        s_safe is { } safe ? new[] { s_flying, safe.X, safe.Y, s_from.X, s_from.Y, s_to.X, s_to.Y } : null)
    {
        OthersHeld = Array.TrueForAll(s_held[1..], h => h == 0) && Array.TrueForAll(s_mute[1..], m => m == 0) ? null : s_held[1..].Zip(s_mute[1..], (h, m) => (int)h | (int)m << 12).ToArray(),
    };

    private static Perk Known(string id, PerkSet set)
    {
        var perk = PerkRegistry.Instance.Find(id);
        if (perk == null)
            ModLog.Write("states", $"the perk {id} is gone: {set} is without it");
        return perk;
    }

    private static void Fill(IEnumerable<KeptSet> kept)
    {
        foreach (var k in kept)
        {
            if (PerkRegistry.Instance.FindSet(k.Set) is not { } set)
            {
                ModLog.Write("states", $"the perk set {k.Set} is gone");
                continue;
            }
            Install();
            set.IsRunning = true;
            foreach (var p in k.Perks)
                if (Known(p.Perk, set) is { } perk)
                {
                    var held = new HeldPerk(set, perk, p.Count);
                    foreach (var (name, n) in p.Numbers ?? new())
                        held.Kept[name] = n;
                    set.Mine.Add(held);
                }
            foreach (var o in k.Offers ?? Array.Empty<KeptOffer>())
                set.Waiting.Add(new PerkSet.Offered { Cards = o.Cards?.Select(c => Known(c, set)).Where(c => c != null).ToList(), Count = o.Count, Seed = o.Seed, Tag = o.Tag });
            if (k.Choice is not { } c)
                continue;
            var cards = c.Cards.Select(q => Known(q, set)).Where(q => q != null).ToList();
            if (cards.Count == 0)
                continue;
            set.Now = new PerkSet.Choice { Cards = cards, Tag = c.Tag, At = Math.Clamp(c.At, 0, cards.Count - 1), Age = c.Age, Taken = c.Taken };
            s_choosing = set;
        }
        Changed();
        foreach (var set in s_on)
            foreach (var held in set.Mine.ToArray())
                Look(held);
        Rules();
    }

    private static void Clear()
    {
        foreach (var set in Sets.Where(s => s.IsRunning).ToArray())
            End(set);
    }

    /// <summary>Another moment: what he had then (null: nothing).</summary>
    public static void PutBack(KeptAll kept)
    {
        // (what the game itself holds came back with the state: ending what was before must not touch it)
        var (noHarm, blink, x, y) = (link_disable_sprite_damage, countdown_for_blink, link_x_coord, link_y_coord);
        s_flying = 0;
        s_unhurt = s_unhurtBefore = false;
        Clear();
        s_choosing = null;
        Array.Clear(s_mute);
        (link_disable_sprite_damage, countdown_for_blink, link_x_coord, link_y_coord) = (noHarm, blink, x, y);
        Array.Clear(s_held);
        if (kept == null)
            return;
        Fill(kept.Sets);
        if (s_on.Count == 0)
            return;
        (s_rest, s_restOnLink, s_magic, s_healing, s_spin) = (kept.Rests[0], kept.Rests[1], kept.Rests[2], kept.Rests[3], kept.Rests[4]);
        (s_swing, s_unhurtBefore) = (kept.Swing, kept.Unhurt);
        for (int i = 0; i < s_held.Length; i++)
        {
            int held = i == 0 ? kept.Held : kept.OthersHeld?.ElementAtOrDefault(i - 1) ?? 0;
            (s_held[i], s_mute[i]) = ((Buttons)(held & 0xfff), (Buttons)(held >> 12));
        }
        foreach (var t in kept.Rings ?? Array.Empty<KeptThing>())
            if (Of(t) is ({ } h, BlastPart part))
                s_rings.Add(new Ring { Held = h, Part = part, X = t.X, Y = t.Y, Floor = t.Floor, Wait = t.Wait, Age = t.Age, Struck = new(t.Struck) });
        foreach (var t in kept.Copies ?? Array.Empty<KeptThing>())
            if (Of(t) is ({ } h, DecoyPart part))
                s_copies.Add(new Copy { Held = h, Part = part, X = t.X, Y = t.Y, Floor = t.Floor, Left = t.Wait });
        foreach (var (list, into) in new[] { (kept.Own, s_own), (kept.Last, s_last) })
            foreach (var t in list ?? Array.Empty<KeptThing>())
                if (Of(t) is ({ } h, { } part))
                    into[t.X] = new Blow(h, part, t.Cuts);
        if (kept.Flight is { Length: 7 } f)
            (s_flying, s_safe, s_from, s_to) = (f[0], (f[1], f[2]), (f[3], f[4]), (f[5], f[6]));

        static (HeldPerk, PerkPart) Of(KeptThing t) =>
            PerkRegistry.Instance.FindSet(t.Set)?.Mine.Find(h => h.Perk.FullId == t.Perk) is { } h ? (h, h.Perk.Part(t.Part)) : (null, null);
    }

    private const string kFile = "Perks";
    private static KeptSet[] s_away = Array.Empty<KeptSet>();   // those of the game file whose mod is off now: kept for when it is back

    public static void ToFileData()
    {
        var sets = s_on.Where(s => s.KeepInFile).Select(s =>
        {
            var kept = Keep(s, false);
            // (cards that were up come again)
            return s.Now is { Taken: < 0 } c ? kept with { Offers = new[] { new KeptOffer(c.Cards.Select(q => q.FullId).ToArray(), 0, null, c.Tag) }.Concat(kept.Offers ?? Array.Empty<KeptOffer>()).ToArray() }
                : s.Now is { } taken ? kept with { Perks = With(kept.Perks, taken.Cards[taken.At].FullId) } : kept;
        }).Concat(s_away).ToArray();
        if (sets.Length == 0)
            ModLoader.CoreFileData.Remove(kFile);
        else
            ModLoader.CoreFileData.Set(kFile, sets);

        // One already taken, only its card still shows.
        static KeptPerk[] With(KeptPerk[] had, string id) => had.Any(p => p.Perk == id)
            ? had.Select(p => p.Perk == id ? p with { Count = p.Count + 1 } : p).ToArray() : had.Append(new KeptPerk(id, 1, null)).ToArray();
    }

    /// <summary>A game file starts: what he had as it was saved.</summary>
    public static void FromFileData()
    {
        PutBack(null);
        var sets = ModLoader.CoreFileData.Get<KeptSet[]>(kFile, null) ?? Array.Empty<KeptSet>();
        s_away = sets.Where(k => PerkRegistry.Instance.FindSet(k.Set) == null).ToArray();
        if (sets.Length > s_away.Length)
            Fill(sets.Except(s_away));
    }
}
