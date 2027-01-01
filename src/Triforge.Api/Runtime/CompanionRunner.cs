using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using Triforge.Modding;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>A companion's sprite: only his body in the room; what is his own is in <see cref="CompanionRunner.State"/>.</summary>
internal sealed class CompanionBody : ModSpriteType
{
    private readonly Companion _of;
    public CompanionBody(Companion of) => _of = of;
    public override string Id => "Companion_" + _of.Id;
    public override ActorKind Kind => ActorKind.Npc;
    public override int Health => 255;
    public override int ContactDamage => 0;
    public override bool StaysOffScreen => true;
    public override bool Untouchable => true;
    public override void Update(Sprite s) => CompanionRunner.Update(_of, s);
    public override void Draw(Sprite s) => CompanionRunner.Draw(_of);
}

/// <summary>Those who go with Link: their way, their fights, their health, their orders.</summary>
internal static class CompanionRunner
{
    private const string kFile = "Companions", kGiven = "CompanionsGiven";
    private const int kUnit = 16;   // (lengths of the trail: 1/16 pixel)

    /// <summary>What is a companion's own, all of it kept in save states.</summary>
    internal sealed class State
    {
        [JsonInclude] public bool With, Down, Walking, OnTrail, Seen, Swims;
        [JsonInclude] public int X, Y, Floor, Facing = (int)Api.Facing.Down, Health, Raised, DownFor, Safe, Age;
        [JsonInclude] public int PlaceX, PlaceY, Where = -1;      // (where he was told to stay: an area, a room)
        [JsonInclude] public int Gone;                            // how much of the trail he has gone (its lengths)
        internal ToolUse ToolUse;
        [JsonInclude] public int Foe = -1, Think, Attack = -1, AttackFrame, PushX, PushY, Pushed, Lost, Led;
        [JsonInclude] public int Aside = -1;             // (he made room for Link: where the trail ended then)
        [JsonInclude] public int[] Rests = Array.Empty<int>();
        [JsonInclude] public List<int> Struck = new();   // (whom this stroke of his weapon has hit)
        [JsonInclude] public int Seeing = -1, Doing, DoingFor, Back, WentX, WentY, ShotSeen = -1, ShotFor, Paced, Charged, Calm = 1000, Looked = (int)Api.Facing.Down, LookedFor = 1000, Clears, MovedX, MovedY, MovedAt = -1000;
        [JsonInclude] public Dictionary<string, double> Own = new();   // (his numbers by name)   // (what he makes of a foe, a shot)
        [JsonInclude] public bool Slipped, ShotSlipped;
        [JsonInclude] public double SwimX, SwimY, SwimVX, SwimVY, HeadX, HeadY;   // (in the water he glides: his place and his way in pixels)
        [JsonInclude] public int Hop, HopX, HopY, HopToX, HopToY, HopZ;   // (on his way down a ledge)
        [JsonInclude] public int Idle = -1, IdleFrame, IdleFrames, IdleRest, StillAt, StillFor, SpotX, SpotY;   // (what he does while there is nothing to do)
        [JsonInclude] public bool Strayed, HasSpot;
        [JsonInclude] public int Stroke, Held, Turning;                      // (for how long he has made strokes or kept still; how long the shore has held him up)
    }

    internal sealed record Kept(string Id, string Order, State S);
    internal sealed record Shot(string Who, int Attack, double X, double Y, double VX, double VY, int Floor, int Left, string For = null);
    internal sealed record KeptAll(List<Kept> All, List<int[]> Trail, List<Shot> Shots, List<CompanionAim.Aim> Aims = null, int Held = 0, int Where = -1, int[] OthersHeld = null);
    private sealed record InFile(int Health, bool Down, string Order, int X, int Y, int Where, Dictionary<string, double> Own = null);
    private sealed record FileAll(List<string> With, Dictionary<string, InFile> All);

    private static readonly List<Companion> s_with = new();
    private static readonly List<Companion> s_first = new();     // those who joined as the mods loaded: every game file begins with them
    private static readonly HashSet<string> s_given = new();     // (those this game file began with already: who left does not come back)
    private static readonly List<(int X, int Y, int Floor, int Gone, bool Water)> s_trail = new();   // where Link went, the newest last
    private static readonly List<Shot> s_shots = new();
    private static FileAll s_unknown;   // of mods that are not here now
    private static bool s_installed;
    private static int s_where = -1, s_told;   // (s_told: how long the order is still shown)
    private static readonly Buttons[] s_held = new Buttons[Partners.Most];   // (each player's)

    public static IReadOnlyList<Companion> With => s_with;
    public static bool Any => s_with.Count > 0;

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        ModHost.Enemies.SpriteAims = CompanionAim.Place;
        HudDrawings.Instance.Add("Triforge.Companions", "Companions", OnHud);
    }

    public static void Call(Companion c, string what, Action call)
    {
        try { call(); }
        catch (Exception ex) { ModLog.Error(c.Mod, $"api: companion {c} {what}", ex); }
    }

    // ---- with Link or not

    public static void Join(Companion c, IPlaced from)
    {
        if (ModLoader.IsBeforeFiles)
        {
            if (!s_first.Contains(c))
                s_first.Add(c);
            return;
        }
        if (c.S.With)
            return;
        Reset(c);
        s_with.Add(c);
        c.S.With = true;
        c.S.Health = c.MaxHealth;
        Beside(c);
        if (from != null)
        {
            Put(c, from.X, from.Y);
            (c.S.Floor, c.S.Seen) = (from.Floor, true);
        }
        CompanionRegistry.Instance.Joined.Raise(c);
    }

    public static void Leave(Companion c)
    {
        if (ModLoader.IsBeforeFiles)
            s_first.Remove(c);
        if (!c.S.With)
            return;
        SpriteOf(c)?.Remove();
        c.S.With = false;
        s_with.Remove(c);
        s_shots.RemoveAll(s => s.Who == c.FullId);
        CompanionRegistry.Instance.Left.Raise(c);
    }

    private static void Reset(Companion c)
    {
        Copy(new State(), c.S);
        c.Order = CompanionOrder.Follow;
    }

    private static void Copy(State from, State to)
    {
        foreach (var f in typeof(State).GetFields())
            f.SetValue(to, f.GetValue(from));
    }

    public static Sprite SpriteOf(Companion c) => c.S.With ? Game.Actors.Sprites.FirstOrDefault(s => s.ModType == c.Body) : null;

    public static void Put(Companion c, int x, int y)
    {
        CompanionIdles.Stop(c);
        (c.S.X, c.S.Y, c.S.OnTrail) = (x, y, false);
        if (SpriteOf(c) is { } s)
            (s.X, s.Y) = (x, y);
    }

    // Beside Link again: under him, and out from behind him as he goes on.
    private static void Beside(Companion c)
    {
        var s = c.S;
        Put(c, Game.Link.X, Game.Link.Y + 8);
        (s.Floor, s.OnTrail, s.Gone, s.Seen, s.Lost, s.Foe) = (link_is_on_lower_level, true, s_trail.Count > 0 ? s_trail[^1].Gone : 0, false, 0, -1);
        EndAttack(s);
    }

    private static int Where() => player_is_indoors != 0 ? 0x10000 | RoomStore.PlayedAs(dungeon_room_index) : overworld_area_index;

    // The place Link is in, or one he walks into without a door: a room joined with his, an area of the open world.
    private static bool IsHere(int place)
    {
        int here = Where();
        if (place == here)
            return true;
        if (place < 0 || (place ^ here) >= 0x10000)
            return false;
        if (place < 0x10000)
            return OpenWorld.Active && place < 0x80 && here < 0x80 && ((place ^ here) & 0x40) == 0;
        if (DungBigRoom.Of(dungeon_room_index) is not { } big)
            return false;
        for (int i = 0; i < big.w * big.h; i++)
            if (RoomStore.PlayedAs(big.head + i % big.w + i / big.w * 16) == (place & 0xffff))
                return true;
        return false;
    }

    // ---- orders

    public static void Give(Companion c, CompanionOrder order)
    {
        if (!c.S.With)
            return;
        var s = c.S;
        CompanionIdles.Stop(c);
        c.Order = order;
        s.Foe = -1;
        EndAttack(s);
        if (order == CompanionOrder.Stay)
            (s.PlaceX, s.PlaceY) = (s.X, s.Y);
        s.Where = order == CompanionOrder.Stay || order == CompanionOrder.GoTo ? Where() : -1;
        CompanionRegistry.Instance.Told.Raise(c);
    }

    /// <summary>The buttons of a player for the coming frame, without the companions' order button: any of the players may press it.</summary>
    public static int Inputs(int inputs, int player)
    {
        var now = (Buttons)(inputs & 0xfff);
        var pressed = now & ~s_held[player];
        s_held[player] = now;
        if (CompanionRegistry.Instance.OrderButton is not { } button || !Any || !WorldRegistry.Instance.IsPlaying)
            return inputs;
        if ((pressed & button) != 0)
        {
            // (all the same one, by its name: that after the first one's)
            var lead = s_with[0];
            if (lead.Orders.Count > 0)
            {
                var next = lead.Orders[(lead.Orders.IndexOf(lead.Order) + 1) % lead.Orders.Count];
                foreach (var c in s_with.ToArray())
                    if (c.Orders.FirstOrDefault(o => o.Id == next.Id) is { } his)
                        Give(c, his);
                s_told = 90;
                GameSound.Instance.PlayEffect(SoundEffect.MenuCursor);
            }
        }
        return inputs & ~(int)button;
    }

    // ---- health

    public static void SetHealth(Companion c, int value)
    {
        c.S.Health = Math.Clamp(value, 0, Math.Max(0, c.MaxHealth));
        if (c.MaxHealth > 0 && c.S.Health == 0 && !c.S.Down)
            Fall(c);
        else if (c.S.Health > 0 && c.S.Down)
            Revive(c, c.S.Health);
    }

    private static void Fall(Companion c)
    {
        var s = c.S;
        (s.Down, s.Health, s.Raised, s.DownFor, s.Walking, s.Foe, s.OnTrail) = (true, 0, 0, 0, false, -1, false);
        EndAttack(s);
        Call(c, "Fell", () => c.Fell?.Invoke(c));
        CompanionRegistry.Instance.Fell.Raise(c);
    }

    public static void Revive(Companion c, int? health)
    {
        var s = c.S;
        if (!s.Down)
            return;
        s.Down = false;
        s.Health = Math.Clamp(health ?? (int)Math.Ceiling(c.MaxHealth * c.ReviveHealth), 1, Math.Max(1, c.MaxHealth));
        (s.Raised, s.Safe) = (0, c.SafeFrames);
        Call(c, "Revived", () => c.Revived?.Invoke(c));
        CompanionRegistry.Instance.Revived.Raise(c);
    }

    private static void HurtBy(Companion c, Sprite by)
    {
        var s = c.S;
        int amount = Triforge.ZeldaGame.Sprite.PlayerDamage(sprite_bump_damage[by.Slot] & 0xf, 0);
        if (c.Defense > 0)
            amount = c.Defense >= 1 ? 0 : Math.Max(1, (int)Math.Round(amount * (1 - c.Defense)));
        if (c.Hurting is { } own)
            Call(c, "Hurting", () => amount = own(c, by, amount));
        if (amount <= 0)
            return;
        s.Safe = Math.Max(1, c.SafeFrames);
        Break(c);
        int dx = s.X - by.X, dy = s.Y - by.Y, far = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
        if (!IsSwimming(c))   // (in the water he keeps to Link's way: the shore would hold him)
            (s.PushX, s.PushY, s.Pushed, s.OnTrail) = (dx * 3 / far, dy * 3 / far, 6, false);
        GameSound.Instance.PlayEffect(SoundEffect.LinkHurt);
        s.Health = Math.Max(0, s.Health - amount);
        Call(c, "Hurt", () => c.Hurt?.Invoke(c, amount));
        if (s.Health == 0 && !s.Down)
            Fall(c);
    }

    // ---- each frame of the game, playing or not

    public static void AfterFrame()
    {
        if (s_told > 0)
            s_told--;
        if (s_first.Count != 0 && WorldRegistry.Instance.IsPlaying && link_player_handler_state != 0x16)   // (once Link is out of bed)
            foreach (var c in s_first)
                if (s_given.Add(c.FullId))
                    Join(c, null);
        if (!Any)
        {
            s_trail.Clear();
            return;
        }
        if (FightDrawing.Hidden)
            return;
        bool playing = WorldRegistry.Instance.IsPlaying && !ModHost.Enemies.AllHeld;
        if (playing)
        {
            if (!IsHere(s_where))
                Arrived(s_where < 0);
            s_where = Where();
        }
        bool moved = Track();
        foreach (var c in s_with.ToArray())
        {
            var s = c.S;
            if (!s.With || IsAway(c))
                continue;
            // (the open world has no other place to arrive in: whom Link leaves far behind there)
            if (playing && (s.Down || s.Where >= 0) && !c.StaysBehind && player_is_indoors == 0 && OpenWorld.Active && c.DistanceTo(Game.Link) > kLeftBehind)
            {
                CatchUp(c);
                if (!s.With)
                    continue;
            }
            // (between two rooms the game holds its sprites, while Link goes on: he goes with him)
            if (!playing && moved && s.OnTrail && !s.Down && !(IsSwimming(c) && Swim(c, free: true)))
                AlongTrail(c);
            if (playing && SpriteOf(c) == null && c.Body.Spawn(s.X, s.Y) == null)
                continue;
            if (SpriteOf(c) is { } body)
                (body.X, body.Y, body.Floor) = (s.X, s.Y, s.Floor);
            if (!playing)
                continue;
            if (!s.Down && s.Safe == 0 && c.MaxHealth > 0 && Touching(c) is { } by)
            {
                HurtBy(c, by);
                if (by.IsShot)
                    Feuds.Spend(by);
            }
            if (!s.Down && c.Talked != null && !GameCutscenes.Instance.IsRunning && IsAsked(c))
            {
                GamePeople.Asked = SpriteOf(c);
                if ((filtered_joypad_L & 0x80) != 0)
                    Call(c, "Talked", () => c.Talked(c));
            }
        }
        if (playing)
        {
            Fly();
            CompanionAim.AfterFrame();
        }
        DrawShots();
    }

    private const int kLeftBehind = 640;

    private static bool IsAway(Companion c) => c.StaysBehind && c.S.Where >= 0 && !IsHere(c.S.Where);

    // Another room or area.
    private static void Arrived(bool first)
    {
        s_shots.Clear();
        foreach (var c in s_with.ToArray())
        {
            var s = c.S;
            s.Foe = -1;
            EndAttack(s);
            if (IsAway(c))
            {
                SpriteOf(c)?.Remove();
                continue;
            }
            if (c.StaysBehind && s.Where >= 0)
            {
                (s.X, s.Y, s.OnTrail, s.Seen) = (s.PlaceX, s.PlaceY, false, true);
                continue;
            }
            if (!first)
                CatchUp(c);
            else if (!s.OnTrail)
                Beside(c);
        }
    }

    // Link went on without him: he follows again, whatever he was told, and gets up if he lay there (or stays there for good).
    private static void CatchUp(Companion c)
    {
        var s = c.S;
        if (s.Where >= 0)
            Give(c, CompanionOrder.Follow);
        if (s.Down)
        {
            if (!c.CatchesUp)
            {
                Leave(c);
                return;
            }
            Revive(c, null);
        }
        if (s.With && !s.OnTrail)
            Beside(c);
    }

    // Link's way: true when he went on.
    private static bool Track()
    {
        int x = Game.Link.X, y = Game.Link.Y + 8, floor = link_is_on_lower_level;
        bool water = link_player_handler_state == 4;
        if (s_trail.Count == 0)
        {
            s_trail.Add((x, y, floor, 0, water));
            foreach (var c in s_with)
                Beside(c);
            return false;
        }
        var last = s_trail[^1];
        int dx = Math.Abs(x - last.X), dy = Math.Abs(y - last.Y);
        if (dx + dy == 0 && floor == last.Floor)
            return false;
        if (Math.Max(dx, dy) is > 12 and < kFarthestHop && IsHop())   // (down a ledge: he is at its foot at once, his height does the rest)
        {
            s_trail.Add((x, y, floor, last.Gone + kUnit * 8, water));
            return true;
        }
        if (Math.Max(dx, dy) > 32)   // (put somewhere else: a door, stairs, a warp)
        {
            s_trail.Clear();
            s_trail.Add((x, y, floor, last.Gone, water));
            foreach (var c in s_with)
                if (c.S.Where < 0 && !c.S.Down)
                    Beside(c);
            return false;
        }
        s_trail.Add((x, y, floor, last.Gone + kUnit * Math.Max(dx, dy) + kUnit * 3 / 8 * Math.Min(dx, dy), water));
        if (s_trail.Count > 400)
            s_trail.RemoveRange(0, 100);
        return true;
    }

    private const int kFarthestHop = 176, kHop = 24;
    private static bool IsHop() => submodule_index == 0 && link_player_handler_state is 6 or 11 or 12 or 13 or 14;

    // Down a ledge as Link went: through the air, one after the other.
    private static void Hop(State s)
    {
        int gone = kHop + 1 - s.Hop;
        double part = gone / (double)kHop;
        (s.X, s.Y) = ((int)Math.Round(s.HopX + (s.HopToX - s.HopX) * part), (int)Math.Round(s.HopY + (s.HopToY - s.HopY) * part));
        s.HopZ = (int)Math.Round(4 * 14 * part * (1 - part));
        s.Walking = false;
        if (--s.Hop > 0)
            return;
        s.HopZ = 0;
        (s.Walking, s.Stroke) = (true, 0);
        if (IsWaterAt(s))
            GameSound.Instance.PlayEffect(SoundEffect.SmallSplash);
    }

    private const int kFollower = 26;   // (so far behind Link the game's own follower walks)
    // How far behind Link he goes: those before him each take their room.
    private static int Gap(Companion c)
    {
        int gap = CompanionRegistry.Instance.BehindFollower && FollowerPlace.Now is { IsLeft: false } ? kFollower : 0;
        foreach (var other in s_with)
        {
            if (other != c && (other.S.Down || other.S.Where >= 0))
                continue;
            gap += Math.Max(4, other.Distance);
            if (other == c)
                break;
        }
        return gap * kUnit;
    }

    private static void AlongTrail(Companion c)
    {
        var s = c.S;
        int end = s_trail[^1].Gone - Gap(c);
        if (s.Gone >= end)
        {
            s.Walking = false;
            return;
        }
        // (he keeps up with a Link who runs, as far as he can)
        int step = c.Speed * (end - s.Gone > 24 * kUnit ? 2 : 1), to = Math.Min(end, s.Gone + step);
        var at = s_trail[0];
        foreach (var p in s_trail)
        {
            if (p.Gone > to)
                break;
            if (p.Gone > s.Gone && Math.Max(Math.Abs(p.X - at.X), Math.Abs(p.Y - at.Y)) > 12)
            {
                (s.Hop, s.HopX, s.HopY, s.HopToX, s.HopToY, s.Gone, s.Floor, s.Swims) = (kHop, at.X, at.Y, p.X, p.Y, p.Gone, p.Floor, false);
                Turn(s, p.X - at.X, p.Y - at.Y);
                Hop(s);
                return;
            }
            at = p;
        }
        Turn(s, at.X - s.X, at.Y - s.Y);
        (s.X, s.Y, s.Floor, s.Gone, s.Walking) = (at.X, at.Y, at.Floor, to, true);
        s.Seen = true;
    }

    private static void Turn(State s, int dx, int dy)
    {
        if (dx == 0 && dy == 0)
            return;
        s.Facing = (int)Toward((Facing)s.Facing, dx, dy);
    }

    /// <summary>Which way somebody looks to see something there: aslant he stays as he is, when that is one of the two ways.</summary>
    public static Facing Toward(Facing now, int dx, int dy)
    {
        int ahead = now switch { Facing.Up => -dy, Facing.Down => dy, Facing.Left => -dx, _ => dx }, beside = now is Facing.Up or Facing.Down ? Math.Abs(dx) : Math.Abs(dy);
        if (ahead > 0 && ahead * 3 >= beside * 2)
            return now;
        return Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? Facing.Left : Facing.Right : dy < 0 ? Facing.Up : Facing.Down;
    }

    // (nobody looks one way and back again at once: only a blow of his turns him sooner)
    private const int kLooks = 24;
    private static void Steady(State s, int before)
    {
        s.LookedFor = Math.Min(s.LookedFor + 1, 1000);
        if (s.Facing == before)
            return;
        if (s.Attack < 0 && s.Facing == s.Looked && s.LookedFor < kLooks)
        {
            s.Facing = before;
            return;
        }
        (s.Looked, s.LookedFor) = (before, 0);
    }

    // ---- in his turn among the sprites

    public static void Update(Companion c, Sprite body)
    {
        var s = c.S;
        if (!s.With || IsAway(c))
        {
            body.Remove();
            return;
        }
        (body.X, body.Y, body.Floor) = (s.X, s.Y, s.Floor);
        s.Age++;
        if (s.Led > 0)   // (a scene has him)
        {
            s.Walking = --s.Led > 0;
            return;
        }
        int looked = s.Facing;
        if (s.Hop > 0 && !s.Down)
        {
            Hop(s);
            (body.X, body.Y) = (s.X, s.Y);
            return;
        }
        (s.Hop, s.HopZ) = (0, 0);
        s.Swims = s.OnTrail && InWater(s) || IsWaterAt(s);   // (where Link jumped in, too)
        if (IsSwimming(c) && s.Attack >= 0)
            EndAttack(s);
        Live(c, body);
        Steady(s, looked);
    }

    private static void Live(Companion c, Sprite body)
    {
        var s = c.S;
        if (s.Safe > 0)
            s.Safe--;
        for (int i = 0; i < s.Rests.Length; i++)
            if (s.Rests[i] > 0)
                s.Rests[i]--;
        if (s.Pushed > 0)
        {
            s.Pushed--;
            body.Push(s.PushX, s.PushY, intoPits: false);
            (s.X, s.Y) = (body.X, body.Y);
            return;
        }
        if (s.Down)
        {
            CompanionIdles.Stop(c);
            Lying(c);
            return;
        }
        if (Bodies.Out(c, body))
        {
            (s.X, s.Y, s.OnTrail) = (body.X, body.Y, false);
            Break(c);
        }
        if (s.Attack >= 0)
        {
            Attacking(c);
            return;
        }
        if (c.Class.Updating is { } always && !s.Down)
            Call(c, "class Updating", () => always(c));
        bool own = false;
        if (c.Updating is { } updating)
            Call(c, "Updating", () => own = updating(c));
        if (own || !s.With || s.Down || s.Attack >= 0)
            return;
        if (c.Order.Fights && !IsSwimming(c) && (CompanionFight.Careful(c, FoeOf(c)) || Fight(c, body)))
        {
            s.Calm = 0;
            CompanionIdles.Stop(c);
            if (s.Attack < 0)
                Apart(c, Math.Min(18, c.Spreads), 10);
            return;
        }
        if (c.Order.Does is { } does)
        {
            Call(c, "order " + c.Order, () => does(c));
            return;
        }
        if (c.Order == CompanionOrder.Attack && s.Foe < 0)
            Give(c, CompanionOrder.Follow);
        if (CompanionIdles.Run(c, s_trail.Count > 0 ? s_trail[^1].Gone : 0))
            return;
        if (s.Where >= 0)
        {
            if (WalkTo(c, s.PlaceX, s.PlaceY, c.Speed) == WalkState.Arrived)
                s.Walking = false;
        }
        else
            Return(c);
    }

    private static void Lying(Companion c)
    {
        var s = c.S;
        s.DownFor++;
        if (c.WakesAfter is { } after && s.DownFor >= after)
        {
            Revive(c, null);
            return;
        }
        bool near = c.ReviveFrames > 0 && c.DistanceTo(Game.Link) < 22 && s.Floor == link_is_on_lower_level;
        s.Raised = near ? s.Raised + 1 : Math.Max(0, s.Raised - 1);
        if (near && s.Raised >= c.ReviveFrames)
        {
            GameSound.Instance.PlayEffect(SoundEffect.Fairy);
            Revive(c, null);
        }
    }

    // After Link again: straight onto his trail where it is near, along it from there.
    private static void Return(Companion c)
    {
        var s = c.S;
        if (IsSwimming(c) && Swim(c, free: false))
        {
            s.Aside = -1;
            return;
        }
        if (s.Aside >= 0)
        {
            if (s_trail[^1].Gone - s.Aside < 10 * kUnit)
            {
                MakeRoom(c);
                return;
            }
            s.Aside = -1;
        }
        if (s.OnTrail)
        {
            AlongTrail(c);
            if (!s.Walking && s.Seen && Crowd(c) != null)
                s.Aside = s_trail[^1].Gone;
            return;
        }
        // just after a fight they stay as they are, a little apart, and do not all run to Link at once
        if (s.Calm < 150 && c.Order.Fights && s.Floor == link_is_on_lower_level && c.DistanceTo(Game.Link) < 96)
        {
            s.Calm++;
            if (!Apart(c, Math.Min(28, c.Spreads), 12))
                s.Walking = false;
            return;
        }
        int end = s_trail[^1].Gone - Gap(c), step = c.Speed / kUnit + 2;
        for (int i = s_trail.Count - 1; i >= 0; i--)
        {
            var p = s_trail[i];
            if (p.Floor == s.Floor && Math.Abs(p.X - s.X) <= step && Math.Abs(p.Y - s.Y) <= step)
            {
                (s.OnTrail, s.Gone, s.Lost) = (true, p.Gone, 0);
                AlongTrail(c);
                return;
            }
        }
        var to = s_trail[0];
        foreach (var p in s_trail)
        {
            if (p.Gone > end)
                break;
            to = p;
        }
        bool noWay = WalkTo(c, to.X, to.Y, c.DistanceTo(Game.Link) > 64 ? c.Speed * 3 / 2 : c.Speed) == WalkState.NoWay || to.Floor != s.Floor;
        s.Lost = noWay ? s.Lost + 1 : 0;
        if (s.Lost > 60 || c.DistanceTo(Game.Link) > c.LostAt)
            Beside(c);
    }

    // Not in one heap: he goes a little way from Link or another of them who is as near as that.
    private static bool Apart(Companion c, int room, int speed)
    {
        var s = c.S;
        IPlaced who = null;
        int near = room;
        if (s.Floor == link_is_on_lower_level && c.DistanceTo(Game.Link) is var l && l < near)
            (who, near) = (Game.Link, l);
        foreach (var other in s_with)
            if (other != c && !other.S.Down && other.S.Floor == s.Floor && c.DistanceTo(other) is var d && d < near)
                (who, near) = (other, d);
        if (who == null || SpriteOf(c) is not { } body)
            return false;
        int dx = s.X - who.X, dy = s.Y - who.Y - (who is PlayerCharacter ? 8 : 0);
        if (dx == 0 && dy == 0)
            dx = s_with.IndexOf(c) % 2 == 0 ? -1 : 1;
        int far = Math.Max(Math.Abs(dx), Math.Abs(dy)), vx = dx * 8 / far, vy = dy * 8 / far;
        if (!body.CanStandAt(s.X + vx, s.Y + vy))
            (vx, vy) = s_with.IndexOf(c) % 2 == 0 ? (vy, -vx) : (-vy, vx);
        if (!body.CanStandAt(s.X + vx, s.Y + vy))
            return false;
        int facing = s.Facing;
        Go(c, vx * speed / 8, vy * speed / 8);
        s.Facing = facing;
        return true;
    }

    // Where Link was when his way was so long.
    private static (int X, int Y, int Floor, int Gone, bool Water) TrailAt(int gone)
    {
        int low = 0, high = s_trail.Count - 1;
        while (low < high)
        {
            int half = (low + high + 1) / 2;
            if (s_trail[half].Gone <= gone) low = half; else high = half - 1;
        }
        return s_trail[low];
    }

    // In the water: near Link's way, not on it to the pixel. He glides, takes his turns wide, and leaves Link and those before him their room.
    // False: there is no way of Link's in the water here to swim along.
    private static bool Swim(Companion c, bool free)
    {
        const double near = 14;     // (he aims so far ahead)
        var s = c.S;
        double wide = Math.Clamp(c.Distance * 0.9, 12, 22), high = wide * 0.85;   // (the room of one who swims)
        if (Math.Abs(s.SwimX - s.X) > 1 || Math.Abs(s.SwimY - s.Y) > 1)
            (s.SwimX, s.SwimY, s.SwimVX, s.SwimVY, s.Held) = (s.X, s.Y, 0, 0, 0);
        double Far((int X, int Y, int Floor, int Gone, bool Water) p) => Math.Sqrt((p.X - s.SwimX) * (p.X - s.SwimX) + (p.Y - s.SwimY) * (p.Y - s.SwimY));
        if (!s.OnTrail)
        {
            var best = s_trail[^1];
            foreach (var p in s_trail)
                if (p.Water && Far(p) < Far(best))
                    best = p;
            if (!best.Water || best.Floor != s.Floor || Far(best) > 48)
                return false;
            (s.OnTrail, s.Gone, s.Lost) = (true, best.Gone, 0);
        }
        var at = TrailAt(s.Gone);
        if (!at.Water)
            return false;
        int end = s_trail[^1].Gone - Gap(c);
        bool ashore = false;
        while (s.Gone < end)
        {
            var next = TrailAt(Math.Min(end, s.Gone + kUnit));
            if (!next.Water)
            {
                ashore = true;
                break;
            }
            if (Far(next) > near)
                break;
            (s.Gone, at) = (Math.Min(end, s.Gone + kUnit), next);
        }
        double dx = at.X - s.SwimX, dy = at.Y - s.SwimY, far = Math.Sqrt(dx * dx + dy * dy), fastest = c.Speed / (double)kUnit * (end - s.Gone > 24 * kUnit ? 1.6 : 1);
        if (ashore && far <= 2.5)   // (Link got out here: after him, on his very way)
        {
            (s.X, s.Y) = (at.X, at.Y);
            return false;
        }
        double pull = Math.Min(fastest, Math.Max(0, far - (ashore ? 0 : 3)) * 0.15), wx = far > 0 ? dx / far * pull : 0, wy = far > 0 ? dy / far * pull : 0;
        if (ashore)
            (wx, wy) = far > 0 ? (dx / far * Math.Max(pull, 1), dy / far * Math.Max(pull, 1)) : (0, 0);
        else
        {
            int side = s_with.IndexOf(c) % 2 == 0 ? 1 : -1;
            void Room(double x, double y)
            {
                double ex = (s.SwimX - x) / wide, ey = (s.SwimY - y) / high, d = Math.Sqrt(ex * ex + ey * ey);
                if (d >= 1)
                    return;
                (ex, ey) = d < 0.05 ? (side * 0.7, 0.7) : (ex / d, ey / d);
                wx += ex * (1 - d) * 3;
                wy += ey * (1 - d) * 3;
            }
            Room(Game.Link.X, Game.Link.Y + 8);
            foreach (var other in s_with)
            {
                if (other == c)
                    break;
                if (IsSwimming(other) && !IsAway(other) && other.S.Floor == s.Floor)
                    Room(other.S.SwimX, other.S.SwimY);
            }
        }
        double fast = Math.Sqrt(wx * wx + wy * wy);
        if (fast > fastest * 1.1)
            (wx, wy) = (wx * fastest * 1.1 / fast, wy * fastest * 1.1 / fast);
        s.SwimVX += (wx - s.SwimVX) * 0.25;
        s.SwimVY += (wy - s.SwimVY) * 0.25;
        bool Wet(double x, double y) => WalkMap.GroundAt(s.Floor, (int)x + 3, (int)y + 12) == (byte)TileBehavior.DeepWater && WalkMap.GroundAt(s.Floor, (int)x + 12, (int)y + 12) == (byte)TileBehavior.DeepWater;
        if (!free && !ashore && s.Held < 40 && Wet(s.SwimX, s.SwimY) && !Wet(s.SwimX + s.SwimVX, s.SwimY + s.SwimVY))
        {
            s.Held = far > near ? s.Held + 1 : 0;
            if (Wet(s.SwimX + s.SwimVX, s.SwimY)) s.SwimVY = 0;
            else if (Wet(s.SwimX, s.SwimY + s.SwimVY)) s.SwimVX = 0;
            else (s.SwimVX, s.SwimVY) = (0, 0);
        }
        else if (far < 4 || s.Held < 40)
            s.Held = 0;
        s.SwimX += s.SwimVX;
        s.SwimY += s.SwimVY;
        (s.X, s.Y, s.Floor, s.Seen) = ((int)Math.Round(s.SwimX), (int)Math.Round(s.SwimY), at.Floor, true);
        // strokes while he gets on, a few of them at least; he looks where he glides to, not at each pixel
        double speed = Math.Sqrt(s.SwimVX * s.SwimVX + s.SwimVY * s.SwimVY);
        s.Stroke++;
        if (s.Stroke >= 32 && s.Walking != speed > (s.Walking ? 0.25 : 0.5))
            (s.Walking, s.Stroke) = (!s.Walking, 0);
        s.HeadX += (s.SwimVX - s.HeadX) * 0.08;
        s.HeadY += (s.SwimVY - s.HeadY) * 0.08;
        var ahead = s.HeadX * s.HeadX + s.HeadY * s.HeadY > 0.12 ? Toward((Facing)s.Facing, (int)(s.HeadX * 64), (int)(s.HeadY * 64)) : (Facing)s.Facing;
        s.Turning = (int)ahead == s.Facing ? 0 : s.Turning + 1;
        if (s.Turning > 10)
            (s.Facing, s.Turning) = ((int)ahead, 0);
        return true;
    }

    // Who stands where he does: Link, or a companion before him.
    private static IPlaced Crowd(Companion c)
    {
        if (c.DistanceTo(Game.Link) < 15)
            return Game.Link;
        foreach (var other in s_with)
        {
            if (other == c)
                return null;
            if (c.DistanceTo(other) < 13)
                return other;
        }
        return null;
    }

    private static bool IsWaterAt(State s) => WalkMap.GroundAt(s.Floor, s.X + 8, s.Y + 12) == (byte)TileBehavior.DeepWater;

    private static void MakeRoom(Companion c)
    {
        var s = c.S;
        if (Crowd(c) is not { } who || SpriteOf(c) is not { } body)
        {
            s.Walking = false;
            return;
        }
        int dx = s.X - who.X, dy = s.Y - who.Y - (who is PlayerCharacter ? 8 : 0);
        if (dx == 0 && dy == 0)
            dx = s_with.IndexOf(c) % 2 == 0 ? -1 : 1;
        int far = Math.Max(Math.Abs(dx), Math.Abs(dy)), x = s.X + dx * 8 / far, y = s.Y + dy * 8 / far;
        if (!body.CanStandAt(x, y))
            (x, y) = (s.X + dy * 8 / far, s.Y - dx * 8 / far);
        if (body.CanStandAt(x, y))
            WalkTo(c, x, y, 16);
        else
            s.Walking = false;
    }

    public static WalkState WalkTo(Companion c, int x, int y, int speed)
    {
        var s = c.S;
        s.OnTrail = false;
        s.Seen = true;
        if (Math.Max(Math.Abs(x - s.X), Math.Abs(y - s.Y)) <= 1)
        {
            s.Walking = false;
            return WalkState.Arrived;
        }
        if (SpriteOf(c) is not { } body)
            return WalkState.NoWay;
        int far = Math.Max(Math.Abs(x - s.X), Math.Abs(y - s.Y)) * kUnit;
        var state = body.SteerTo(x, y, Math.Clamp(Math.Min(speed, far), 1, 100));
        Turn(s, body.VelocityX, body.VelocityY);
        Bodies.Step(c, body);
        s.Walking = body.X != s.X || body.Y != s.Y || state == WalkState.Walking;
        (s.X, s.Y) = (body.X, body.Y);
        return state;
    }

    // ---- fighting

    public static Sprite FoeOf(Companion c) => c.S.Foe >= 0 && ActorTable.At(c.S.Foe) is { IsAlive: true } s && PerkRunner.IsFoe(s) ? s : null;

    /// <summary>His attacks are others now: what he was doing with the old ones is over.</summary>
    public static void Forget(Companion c)
    {
        s_shots.RemoveAll(s => s.Who == c.FullId);
        EndAttack(c.S);
        c.S.Rests = Array.Empty<int>();
    }

    private static void EndAttack(State s) => (s.Attack, s.AttackFrame) = (-1, 0);

    private static bool May(Companion c, CompanionAttack a)
    {
        bool may = a.Heals <= 0 || a.HealsAround > 0 || Hurt(c, a) != null;
        if (may && a.Charge > 0)
            may = !PerkRunner.Foes(f => f.IsActive && f.Floor == c.S.Floor && (CompanionFight.Gap(Bodies.Of(f), c.S.X, c.S.Y) is var gap && (gap < a.ChargeRoom || gap < a.ChargeRoom * 3 / 2 && CompanionAim.Of(f.Slot) == c))).Any();
        if (!may)
            return false;
        Call(c, "When", () => may = a.When?.Invoke(c) != false);
        return may;
    }

    private static bool Fight(Companion c, Sprite body)
    {
        var s = c.S;
        if (c.Attacks.Count == 0)
            return false;
        if (s.Rests.Length != c.Attacks.Count)
            Array.Resize(ref s.Rests, c.Attacks.Count);
        for (int i = 0; i < c.Attacks.Count; i++)
            if (!c.Attacks[i].NeedsFoe && s.Rests[i] == 0 && May(c, c.Attacks[i]))
                return Begin(c, i);
        bool told = c.Order == CompanionOrder.Attack;
        var foe = FoeOf(c);
        if (!told && (foe == null || --s.Think <= 0 || !InSight(c, foe)))
        {
            s.Think = 16;
            foe = Choose(c, body);
        }
        s.Foe = foe?.Slot ?? -1;
        if (foe == null)
            return false;
        if (c.KeepsClear > 0)
            return CompanionFight.StepAway(c, Bodies.Of(foe), c.KeepsClear, c.Speed);
        var now = CompanionFight.Watch(c, foe);
        bool done = false;
        if (c.Scripts.TryGetValue(foe.GameType, out var script) && foe.ModType == null || (script = CompanionFight.GuideOf(foe)?.Script ?? c.Script) != null)
            Call(c, "Script", () => done = script(c, now));
        if (!done && s.Attack < 0)
            CompanionFight.Ready(c, now);
        return true;
    }

    /// <summary>What a foe bigger than most adds to a blow's range: from its middle to its edge.</summary>
    public static int EdgeOf(int width, int height) => Math.Max(0, Math.Min(width, height) / 2 - 8);

    private static void Look(State s, Sprite foe)
    {
        bool walking = s.Walking;
        s.Walking = false;
        Turn(s, foe.X - s.X, foe.Y - s.Y);
        s.Walking = walking;
    }

    private static bool InSight(Companion c, Sprite foe)
    {
        int x = c.S.Where >= 0 ? c.S.PlaceX : Game.Link.X, y = c.S.Where >= 0 ? c.S.PlaceY : Game.Link.Y + 8;
        return foe.Floor == c.S.Floor && CompanionFight.Gap(Bodies.Of(foe), x, y) <= c.Sight;
    }

    private static Sprite Choose(Companion c, Sprite body)
    {
        var there = PerkRunner.Foes(f => InSight(c, f) && f.IsActive && (c.Class.Guards is not { } near || c.S.Where >= 0 || CompanionFight.Gap(Bodies.Of(f), Game.Link.X, Game.Link.Y + 8) <= near)).OrderBy(f => (c.Class.Guards != null ? f.DistanceTo(Game.Link) : c.DistanceTo(f)) + 40 * s_with.Count(o => o != c && !o.S.Down && o.S.Foe == f.Slot)
            - (CompanionAim.Of(f.Slot) == c ? 24 : 0)).ThenBy(f => f.Slot).ToList();
        if (there.Count == 0)
            return null;
        if (c.ChooseFoe is not { } choose)
            return there.FirstOrDefault(f => body.CanSee(f)) ?? there[0];
        Sprite chosen = null;
        Call(c, "ChooseFoe", () => chosen = choose(c, there));
        return chosen;
    }

    private static bool Begin(Companion c, int i)
    {
        (c.S.Attack, c.S.AttackFrame, c.S.Walking, c.S.Paced, c.S.Charged) = (i, 0, false, 0, 0);
        Call(c, "attack Started", () => c.Attacks[i].Started?.Invoke(c));
        return true;
    }

    // ---- for a brain

    public static bool IsBody(Sprite s) => s.ModType != null && s_with.Exists(c => c.Body == s.ModType);

    /// <summary>This one can be done: now, or once he has rested.</summary>
    public static bool IsReady(Companion c, int i, bool resting) => (resting || i >= c.S.Rests.Length || c.S.Rests[i] == 0) && May(c, c.Attacks[i]);

    /// <summary>He does what needs no foe, when it is time for it.</summary>
    public static bool DoFree(Companion c)
    {
        if (c.S.Attack >= 0 || c.S.Down)
            return false;
        for (int i = 0; i < c.Attacks.Count; i++)
            if (!c.Attacks[i].NeedsFoe && IsReady(c, i, false))
                return Use(c, c.Attacks[i], null);
        return false;
    }

    /// <summary>One step that way, 1/16 pixels, as far as the walls let him.</summary>
    public static void Go(Companion c, int vx, int vy)
    {
        var s = c.S;
        if (SpriteOf(c) is not { } body)
            return;
        (s.OnTrail, s.Seen) = (false, true);
        (body.VelocityX, body.VelocityY) = (vx, vy);
        Turn(s, vx, vy);
        Bodies.Step(c, body);
        s.Walking = body.X != s.X || body.Y != s.Y || body.VelocityX * body.VelocityX + body.VelocityY * body.VelocityY is > 0 and < 256;
        (s.X, s.Y) = (body.X, body.Y);
    }

    // (two attacks may be alike in everything: the very one first)
    private static int NumberOf(Companion c, CompanionAttack a)
    {
        for (int i = 0; i < c.Attacks.Count; i++)
            if (ReferenceEquals(c.Attacks[i], a))
                return i;
        return c.Attacks.IndexOf(a);
    }

    public static bool Use(Companion c, CompanionAttack a, Sprite foe)
    {
        var s = c.S;
        int i = NumberOf(c, a);
        if (i < 0 || s.Attack >= 0 || s.Down || !s.With)
            return false;
        if (s.Rests.Length != c.Attacks.Count)
            Array.Resize(ref s.Rests, c.Attacks.Count);
        if (foe != null)
        {
            s.Foe = foe.Slot;
            Look(s, foe);
        }
        return Begin(c, i);
    }

    // The charge is broken: nothing comes of it.
    private static void Break(Companion c)
    {
        var s = c.S;
        if (c.Attacking is not { Charge: > 0 } a || s.Charged >= a.Charge)
            return;
        if (s.Attack < s.Rests.Length)
            s.Rests[s.Attack] = Math.Max(s.Rests[s.Attack], a.ChargeRest);
        EndAttack(s);
    }

    /// <summary>How many of Link and the companions within reach need healing (one badly counts as two).</summary>
    public static int InNeed(Companion c, int around, double below)
    {
        int n = 0;
        void See(IPlaced who, double part)
        {
            if (part > 0 && part < below && c.DistanceTo(who) <= around)
                n += part < below / 2 ? 2 : 1;
        }
        See(Game.Link, Game.Link.Health / (double)Math.Max(1, Game.Link.MaxHealth));
        foreach (var o in s_with)
            if (!o.S.Down && o.MaxHealth > 0 && o.S.Floor == c.S.Floor)
                See(o, o.Health / (double)o.MaxHealth);
        return n;
    }

    private static void HealAround(Companion c, CompanionAttack a)
    {
        if (c.DistanceTo(Game.Link) <= a.HealsAround && Game.Link.Health < Game.Link.MaxHealth)
        {
            Game.Link.Heal(a.Heals);
            Call(c, "attack Healed", () => a.Healed?.Invoke(c, null));
        }
        foreach (var o in s_with.ToArray())
            if (!o.S.Down && o.MaxHealth > 0 && o.Health < o.MaxHealth && o.S.Floor == c.S.Floor && c.DistanceTo(o) <= a.HealsAround)
            {
                o.Health = Math.Min(o.MaxHealth, o.Health + a.Heals);
                Call(c, "attack Healed", () => a.Healed?.Invoke(c, o));
            }
    }

    // A shot of his bursts.
    private static void Burst(Companion c, CompanionAttack a, double x, double y)
    {
        Strike(c, (int)x, (int)y, a.Blast, a.Damage, a.Gives, a.Push, null, a);
        ToolRunner.OnGround(a.Tool, (int)x, (int)y, a.Blast, c.S.Floor, c);
        BlowRunner.Tell(new object(), BlowKind.Companion, new Box((int)x - a.Blast, (int)y - a.Blast, a.Blast * 2, a.Blast * 2), c.S.Floor, c);
        if (NumberOf(c, a) is >= 0 and var number)
            s_bursts.Add(new Burst_(c.FullId, number, (int)x, (int)y, 0));
        GameSound.Instance.PlayEffect(SoundEffect.Explosion);
    }

    private static void Attacking(Companion c, bool ticks = true)
    {
        var s = c.S;
        if (c.Attacking is not { } a)
        {
            EndAttack(s);
            return;
        }
        // (slower or faster: some frames count for nothing, or for two)
        double pace = Math.Clamp(c.AttackSpeed, 0.1, 4);
        if (ticks)
            s.Paced += (int)Math.Round(pace * 256);
        if (s.Paced < 256)
            return;
        s.Paced -= 256;
        if (s.Charged < a.Charge)
        {
            s.Charged++;
            if (FoeOf(c) is { } aimed)
                CompanionFight.Face(c, Bodies.Of(aimed));
            else if (a.NeedsFoe)
                Break(c);   // (nobody left to send it to)
            if (s.Attack >= 0 && s.Paced >= 256)
                Attacking(c, false);
            return;
        }
        if (a.Weapon != null && a.Stroke != null)
            Stroke(c, a);
        if (s.AttackFrame == a.HitsAt)
        {
            if (a.Sound is { } sound)
                GameSound.Instance.PlayEffect(sound);
            var foe = FoeOf(c);
            if (a.Does is { } does)
                Call(c, "attack", () => does(c, foe));
            else if (a.Weapon != null && a.Stroke != null) { }
            else if (a.Heals > 0 && a.HealsAround > 0)
                HealAround(c, a);
            else if (a.Heals > 0)
            {
                if (Hurt(c, a) is { } friend)
                    s_shots.Add(new Shot(c.FullId, s.Attack, s.X + 8, s.Y + 6, 0, 0, s.Floor, 240, friend.FullId ?? "link"));
            }
            else if (a.ShotSpeed > 0)
            {
                if (foe != null)
                {
                    var b = Bodies.Of(foe);
                    double aim = Math.Atan2(b.Y + b.Height / 2 - s.Y - 8, b.X + b.Width / 2 - s.X - 8);
                    int shots = Math.Clamp(a.Shots, 1, 32);
                    for (int i = 0; i < shots; i++)
                    {
                        double angle = aim + (shots == 1 ? 0 : (i / (shots - 1.0) - 0.5) * a.Cone * Math.PI / 180);
                        s_shots.Add(new Shot(c.FullId, s.Attack, s.X + 8, s.Y + 8, Math.Cos(angle) * a.ShotSpeed / 16, Math.Sin(angle) * a.ShotSpeed / 16, s.Floor, 90));
                    }
                }
            }
            else
            {
                var (ox, oy) = (Facing)s.Facing switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };
                int reach = Math.Max(8, a.Range / 2 + 2);
                BlowRunner.Tell(new object(), BlowKind.Companion, new Box(s.X + 6 + ox * reach - reach, s.Y + 6 + oy * reach - reach, reach * 2 + 4, reach * 2 + 4), s.Floor, c);
                Strike(c, s.X + 8 + ox * reach, s.Y + 8 + oy * reach, reach + 2, a.Damage, a.Gives, a.Push, a.HitsAll ? null : foe, a);
                ToolRunner.OnGround(a.Tool, s.X + 8 + ox * reach, s.Y + 8 + oy * reach, reach + 2, s.Floor, c);
            }
        }
        if (s.Attack >= 0 && ++s.AttackFrame >= a.Frames)
        {
            if (s.Attack < s.Rests.Length)
                s.Rests[s.Attack] = (int)(a.Rest / pace);
            EndAttack(s);
        }
        if (s.Attack >= 0 && s.Paced >= 256)
            Attacking(c, false);
    }

    // The hand of a companion: he is drawn as tall as Link.
    private static (double X, double Y) HandOf(Companion c) => WeaponRunner.HandAt((Facing)c.S.Facing, c.S.X, c.S.Y - 8 - c.Z - c.Height);

    // A frame of a stroke with a weapon of a mod's: it hits where it is, each foe once (or as often as the stroke says).
    private static void Stroke(Companion c, CompanionAttack a)
    {
        var (s, stroke) = (c.S, a.Stroke);
        if (s.AttackFrame == 0)
            s.Struck.Clear();
        if (s.AttackFrame < stroke.HitsFrom || s.AttackFrame > (stroke.HitsTo ?? stroke.Frames))
            return;
        if (stroke.Every is { } every && (s.AttackFrame - stroke.HitsFrom) % Math.Max(9, every) == 0)
            s.Struck.Clear();
        var paths = WeaponRunner.Swept(a.Weapon, stroke, (Facing)s.Facing, HandOf(c), s.AttackFrame);
        if ((a.Tool ?? stroke.Tool ?? a.Weapon.Tool) is { } tool)
        {
            if (s.AttackFrame == stroke.HitsFrom)
                s.ToolUse = null;
            ToolRunner.Along(ref s.ToolUse, tool, paths, stroke.Width, s.Floor, c);
        }
        BlowRunner.Tell(c.S, BlowKind.Companion, WeaponRunner.BoundsOf(paths, stroke.Width), s.Floor, c, null, null, box => WeaponRunner.Touches(paths, stroke.Width, box));
        foreach (var foe in PerkRunner.Foes(f => f.Floor == s.Floor && !s.Struck.Contains(f.Slot)))
        {
            if (stroke.Most is { } most && s.Struck.Count >= most)
                break;
            if (WeaponRunner.Touches(paths, stroke.Width, Bodies.Of(foe)) && Blow(c, foe, Math.Max(1, (int)Math.Round(a.Damage * stroke.Cuts)), a.Gives ?? stroke.Gives ?? a.Weapon.Gives, a.Push, a))
                s.Struck.Add(foe.Slot);
        }
    }

    /// <summary>Who of Link and the companions needs healing most, for this one's spell: near enough, and below what it is for.</summary>
    /// <returns>Null: nobody. Its name is null for Link.</returns>
    public static (string FullId, double Part)? Hurt(Companion c, CompanionAttack a)
    {
        (string, double)? worst = null;
        void See(string id, IPlaced who, int health, int most)
        {
            double part = health / (double)Math.Max(1, most);
            if (health > 0 && part < a.HealsBelow && (worst == null || part < worst.Value.Item2) && c.DistanceTo(who) < a.Range)
                worst = (id, part);
        }
        See(null, Game.Link, Game.Link.Health, Game.Link.MaxHealth);
        foreach (var o in s_with)
            if (o != c && !o.S.Down && o.MaxHealth > 0 && o.S.Floor == c.S.Floor)
                See(o.FullId, o, o.Health, o.MaxHealth);
        return worst;
    }

    // A healing shot goes to its friend, over all that is between.
    private static bool ToFriend(ref Shot shot)
    {
        var c = CompanionRegistry.Instance.Find(shot.Who);
        var friend = shot.For == "link" ? null : CompanionRegistry.Instance.Find(shot.For);
        if (c == null || shot.Attack >= c.Attacks.Count || shot.Left <= 0 || shot.For != "link" && (friend == null || !friend.S.With || friend.S.Down))
            return true;
        var a = c.Attacks[shot.Attack];
        double tx = friend?.S.X + 8 ?? Game.Link.X + 8, ty = friend?.S.Y + 6 ?? Game.Link.Y + 13, dx = tx - shot.X, dy = ty - shot.Y, far = Math.Sqrt(dx * dx + dy * dy), step = Math.Max(1, a.ShotSpeed) / 16.0;
        if (far > step + 3)
        {
            shot = shot with { VX = dx / far * step, VY = dy / far * step, X = shot.X + dx / far * step, Y = shot.Y + dy / far * step, Left = shot.Left - 1 };
            return false;
        }
        if (friend != null) friend.Health = Math.Min(friend.MaxHealth, friend.Health + a.Heals);
        else Game.Link.Heal(a.Heals);
        GameSound.Instance.PlayEffect(SoundEffect.HeartRefill);
        Call(c, "attack Healed", () => a.Healed?.Invoke(c, friend));
        return true;
    }

    public static int Strike(Companion c, int x, int y, int reach, int damage, StatusEffect gives, int push, Sprite only, CompanionAttack a)
    {
        int hit = 0;
        foreach (var foe in PerkRunner.Foes(f => (only == null || f == only) && f.Floor == c.S.Floor))
        {
            var b = Bodies.Of(foe);
            int dx = Math.Max(Math.Max(b.X - x, x - (b.X + b.Width)), 0), dy = Math.Max(Math.Max(b.Y - y, y - (b.Y + b.Height)), 0);
            if (dx * dx + dy * dy <= reach * reach && Blow(c, foe, damage, gives, push, a))
                hit++;
        }
        return hit;
    }

    // A blow by the game's own rules: what this weapon does to this enemy.
    private static bool AsTheGame(Companion c, Sprite foe, CompanionAttack a)
    {
        int k = foe.Slot, kind = a.As is { } weapon ? (int)weapon : Math.Clamp(a.SwordLevel, 1, 4);
        if (!foe.IsAlive || sprite_state[k] == 10 || sprite_hit_timer[k] != 0 || (sprite_flags3[k] & 0x40) != 0)
            return false;
        // (what the game sorts out before a blow lands: Helmasaur King's mask, a closed Eyegore, a crouching Stalfos Knight)
        if (kind != (int)Weapon.Bomb && foe.ModType == null && ((int)foe.GameType == 0x92 && sprite_C[k] < 3 || (int)foe.GameType == 0x91 && sprite_ai_state[k] is 6 or 7))
        {
            GameSound.Instance.PlayEffect(SoundEffect.Tink);
            return false;
        }
        Triforge.ZeldaGame.Sprite.Ancilla_CheckDamageToSprite_preset(k, kind);
        if (sprite_give_damage[k] == 0)
            return false;
        if (sprite_give_damage[k] < 100)   // (more than that is no damage, but what it does to him)
            sprite_give_damage[k] = (byte)Math.Clamp((int)Math.Round(sprite_give_damage[k] * a.Power * c.Strength), 1, 99);
        var pushed = Triforge.ZeldaGame.Sprite.Sprite_ProjectSpeedTowardsLocation(k, (ushort)c.X, (ushort)c.Y, (byte)Math.Clamp(a.Push, 0, 127));
        (sprite_x_recoil[k], sprite_y_recoil[k]) = ((byte)-(sbyte)pushed.x, (byte)-(sbyte)pushed.y);
        return true;
    }

    private static bool Blow(Companion c, Sprite foe, int damage, StatusEffect gives, int push, CompanionAttack a)
    {
        if (a?.Obeys is { } rule && foe.ModType == null && Triforge.ZeldaGame.Sprite.DamageTo((int)foe.GameType, (int)rule) == 0)
        {
            GameSound.Instance.PlayEffect(SoundEffect.Tink);
            return false;
        }
        bool hurt = a != null && (a.As != null || a.SwordLevel > 0) ? AsTheGame(c, foe, a) : damage > 0 && foe.HurtBy(Math.Max(1, (int)Math.Round(damage * c.Strength)), c, push);
        if (!hurt && damage > 0)
            return false;
        CompanionAim.ByCompanion(foe.Slot);
        CompanionAim.Angers(c, foe, Math.Clamp((int)sprite_give_damage[foe.Slot], 1, 16));
        if (gives != null)
            foe.Statuses.Give(gives);
        Call(c, "attack Hit", () => a?.Hit?.Invoke(c, foe));
        return true;
    }

    private static Sprite Touching(Companion c)
    {
        var s = c.S;
        foreach (var f in Game.Actors.Sprites)
        {
            if (!f.IsAlive || f.Floor != s.Floor || f.IsScout || (sprite_bump_damage[f.Slot] & 0xf) == 0 || !(f.IsShot || PerkRunner.IsFoe(f) && f.IsActive) || f.Maker is { ModType: CompanionBody })
                continue;
            var b = f.IsShot ? f.HitBox : Bodies.Of(f);
            if (b.Width > 0 && b.X < s.X + 13 && b.X + b.Width > s.X + 3 && b.Y < s.Y + 15 && b.Y + b.Height > s.Y + 3 || !f.IsShot && CompanionFight.IsStruck(c, f))
                return f;
        }
        return null;
    }

    private static bool IsAsked(Companion c)
    {
        int dx = c.S.X - Game.Link.X, dy = c.S.Y - Game.Link.Y - 8;
        return Math.Abs(dx) < 20 && Math.Abs(dy) < 22 && c.S.Foe < 0 && GamePeople.Instance.Toward(0, 0, dx, dy) == Game.Link.Facing;
    }

    // ---- shots

    // Each once, the newest first: what one does (a companion sent away by the mod) may take others out meanwhile.
    private static void Fly()
    {
        var all = s_shots.ToArray();
        for (int i = all.Length - 1; i >= 0; i--)
        {
            var was = all[i];
            if (PlaceOf(was) < 0)
                continue;
            var next = was;
            bool over = was.For != null ? ToFriend(ref next) : Goes(ref next);
            if (PlaceOf(was) is >= 0 and var at)
            {
                if (over) s_shots.RemoveAt(at);
                else s_shots[at] = next;
            }
        }
    }

    private static int PlaceOf(Shot shot) => s_shots.FindIndex(s => ReferenceEquals(s, shot));

    // A shot at a foe, a frame further: true when it is over.
    private static bool Goes(ref Shot shot)
    {
        var was = shot;
        var next = shot = was with { X = was.X + was.VX, Y = was.Y + was.VY, Left = was.Left - 1 };
        if (CompanionRegistry.Instance.Find(was.Who) is not { } c || was.Attack >= c.Attacks.Count)
            return true;
        var a = c.Attacks[was.Attack];
        bool over = next.Left <= 0
            || !WalkMap.IsClear(new WalkMap.Walker { Floor = was.Floor, OnePoint = true, Sees = true }, (int)was.X - 8, (int)was.Y - 8, (int)next.X - 8, (int)next.Y - 8);
        // (what its tool works on stops it: a torch, a pot)
        if (!over && a.Tool is { } tool && ToolRunner.Meets(tool, (int)next.X, (int)next.Y, was.Floor, c))
            over = true;
        if (!over)
            foreach (var foe in PerkRunner.Foes(f => f.Floor == was.Floor))
            {
                var b = Bodies.Of(foe);
                if (next.X < b.X - 2 || next.X > b.X + b.Width + 2 || next.Y < b.Y - 2 || next.Y > b.Y + b.Height + 2)
                    continue;
                if (a.Blast > 0 || Blow(c, foe, a.Damage, a.Gives, a.Push, a))
                {
                    over = true;
                    break;
                }
            }
        if (over && a.Blast > 0)
            Burst(c, a, next.X, next.Y);
        else if (over)
            ToolRunner.OnGround(a.Tool, (int)next.X, (int)next.Y, 8, was.Floor, c);
        return over;
    }

    private readonly record struct Burst_(string Who, int Attack, int X, int Y, int Age);
    private static readonly List<Burst_> s_bursts = new();   // (only seen: nothing of the game goes by them)

    private static void DrawShots()
    {
        for (int i = s_bursts.Count - 1; i >= 0; i--)
        {
            var b = s_bursts[i];
            if (b.Age > 18 || CompanionRegistry.Instance.Find(b.Who) is not { } who || b.Attack >= who.Attacks.Count)
            {
                s_bursts.RemoveAt(i);
                continue;
            }
            double part = b.Age / 18.0, wide = who.Attacks[b.Attack].Blast * 2 * (0.35 + 0.65 * Math.Sqrt(part));
            CompanionPictures.Glow(b.X, b.Y, wide, who.Attacks[b.Attack].ChargeColor ?? 0xffffffff, 1 - part);
            s_bursts[i] = b with { Age = b.Age + 1 };
        }
        foreach (var shot in s_shots)
        {
            if (CompanionRegistry.Instance.Find(shot.Who) is not { } c || shot.Attack >= c.Attacks.Count)
                continue;
            var image = c.Attacks[shot.Attack].Image ?? (shot.For != null ? CompanionPictures.Healing : CompanionPictures.Bolt);
            GraphicsRegistry.Instance.DrawWorld(image, shot.Left / 4 % image.FrameCount, shot.X - image.FrameWidth / 2.0, shot.Y - image.FrameHeight / 2.0,
                new PictureStyle { Angle = Math.Atan2(shot.VY, shot.VX) * 180 / Math.PI, ScaleX = c.Attacks[shot.Attack].ImageScale, ScaleY = c.Attacks[shot.Attack].ImageScale });
        }
    }

    // ---- how he looks

    public static void Draw(Companion c)
    {
        var s = c.S;
        bool swims = IsSwimming(c);
        if (!s.With || !s.Seen && c.DistanceTo(Game.Link) < 6 || swims && InWaterOf(c) == CompanionInWater.Hides)
            return;
        if (s.Safe > 0 && !s.Down && (s.Safe & 4) != 0)
            return;
        if (c.Draw is { } own && !(swims && c.SwimLook != null))
            Call(c, "Draw", () => own(c));
        else
            DrawReady(c);
        if (s.Down && s.Raised > 0)
            CompanionPictures.Ring(s.X + 8, s.Y - 10, c.Reviving);
        if (c.Idling?.Draw is { } over && !s.Down)
            Call(c, "idle " + c.Idling.Name + " Draw", () => over(c));
        if (s_told > 0 && !s.Down)
            CompanionPictures.DrawOrder(c, s.X + 8, s.Y - 14 - c.Height);
    }

    /// <summary>What he does in the water: as the mod says, or what there are pictures for.</summary>
    public static CompanionInWater InWaterOf(Companion c) => c.InWater
        ?? (c.SwimLook != null || c.Draw == null && (c.LinkLook != null || c.Look == null || c.Look.HeadRows > 0) ? CompanionInWater.Swims
        : c.Height > 0 ? CompanionInWater.StaysDry : CompanionInWater.Hides);

    public static bool IsSwimming(Companion c) => c.S.With && c.S.Led == 0 && c.S.Swims && InWaterOf(c) != CompanionInWater.StaysDry;

    private static bool InWater(State s)
    {
        foreach (var p in s_trail)
            if (p.Gone >= s.Gone)
                return p.Water;
        return false;
    }

    public static void DrawReady(Companion c)
    {
        var s = c.S;
        int z = s.Down ? 0 : c.Z + c.Height + s.HopZ;
        var facing = (Facing)s.Facing;
        void Himself()
        {
            if (IsSwimming(c))
            {
                DrawSwimming(c, facing);
                return;
            }
            if (c.LinkLook is { } link) AsLink(c, link, facing, z);
            else Person();
        }
        void Person() => GamePeople.DrawPerson(c.Person ?? PersonId.RunningMan, c.Look, s.Down ? Facing.Down : facing, s.Walking && !s.Down, s.Age, s.X, s.Y + (s.Down ? 3 : 0), z,
            s.Down ? new PictureStyle { Angle = 90, FootY = 18, Tint = 0xffb0a8a8, Stands = true, Blended = true } : new PictureStyle { Stands = true, Blended = true });
        if (c.Attacking is not { } a)
        {
            Himself();
            return;
        }
        if (s.Charged < a.Charge || a.HealsAround > 0)
        {
            // the light he gathers, growing; for a circle: as wide as it heals
            double part = Math.Min(1, s.Charged / (double)Math.Max(1, a.Charge)), beat = 1 + 0.06 * Math.Sin(s.Age * 0.5);
            uint color = a.ChargeColor ?? 0xffffffff;
            if (a.HealsAround > 0) CompanionPictures.Glow(s.X + 8, s.Y + 10, a.HealsAround * 2 * (0.3 + 0.7 * part), color, s.Charged < a.Charge ? 0.35 + 0.25 * part : 1 - c.AttackPart);
            if (s.Charged < a.Charge) CompanionPictures.Glow(s.X + 8, s.Y + 8 - z, (12 + 26 * part) * beat, color, 0.5 + 0.5 * part);
        }
        if (s.Charged < a.Charge && a.Draw == null)
        {
            Himself();
            return;
        }
        bool behind = facing == Facing.Up;
        if (!behind) Himself();
        if (a.Draw != null) Call(c, "attack Draw", () => a.Draw(c));
        else if (a.Weapon != null && a.Stroke != null)
            WeaponRunner.DrawStroke(a.Weapon, a.Stroke, facing, HandOf(c), Math.Clamp((s.AttackFrame - 1) / (double)Math.Max(1, a.Stroke.Frames - 1), 0, 1), s.Y + 16, s.Floor);
        else if (a.ShotSpeed <= 0 && a.Does == null && !(c.LinkLook != null && a.Pose != null)) Swing(c, a, z);
        if (behind) Himself();
    }

    // In the water: his own pictures of it, or a head on Link's body. Without health he only keeps his head up.
    private static void DrawSwimming(Companion c, Facing facing)
    {
        var s = c.S;
        bool strokes = s.Walking && !s.Down;
        uint tint = s.Down ? 0xffb0a8a8 : 0xffffffff;
        if (c.SwimLook is { } own)
        {
            GraphicsRegistry.Instance.DrawWorld(own.Image, own.Row(facing) * own.FramesPerRow + s.Age / (strokes ? 8 : 16) % own.FramesPerRow, s.X + (16 - own.FrameWidth) / 2,
                s.Y + 16 - own.FrameHeight, new PictureStyle { Stands = true, Blended = true, Tint = tint });
            return;
        }
        var (pose, step) = SwimPictures.Step(strokes, s.Stroke);
        var picture = c.LinkLook != null ? c.LinkLook.Picture(pose, step, facing)
            : c.Look is { HeadRows: > 0 } look ? SwimPictures.Of(look, facing, strokes, s.Stroke) : SwimPictures.Of(c.Person ?? PersonId.RunningMan, facing, strokes, s.Stroke);
        if (picture == null)
            return;
        double y = s.Y - 8 + picture.OffsetY;
        GraphicsRegistry.Instance.DrawWorld(picture.Image, 0, s.X + picture.OffsetX, y, new PictureStyle { FootY = s.Y + 16 - y, Stands = true, Blended = true, Tint = tint });
    }

    // As a second Link: in the pose of what he does.
    private static void AsLink(Companion c, LinkLook look, Facing facing, int z)
    {
        var s = c.S;
        var (pose, step) = (BodyPose.Walking, 0);
        if (c.Attacking is { } a && (a.Pose ?? a.Stroke?.Pose) is { } own)
            (pose, step) = (own, (int)(c.AttackPart * PlayerCharacter.StepsOf(own)));
        else if (s.Walking && !s.Down)
            step = 1 + s.Age / 3 % 8;
        GraphicsRegistry.Instance.DrawShadow(s.X + 8, s.Y + 14);
        if (look.Picture(pose, step, s.Down ? Facing.Down : facing) is not { } picture)
            return;
        double y = s.Y - 8 + picture.OffsetY + (s.Down ? 3 : 0) - z;
        GraphicsRegistry.Instance.DrawWorld(picture.Image, 0, s.X + picture.OffsetX, y, s.Down
            ? new PictureStyle { Angle = 90, FootY = 18, Tint = 0xffb0a8a8, Stands = true, Blended = true }
            : new PictureStyle { FootY = s.Y + 16 - y, Stands = true, Blended = true });
    }

    private static void Swing(Companion c, CompanionAttack a, int z)
    {
        var s = c.S;
        var image = a.Image ?? WeaponPictures.Blade;
        double part = Math.Clamp((s.AttackFrame - a.HitsAt + 5) / 10.0, 0, 1);
        double angle = (Facing)s.Facing switch { Facing.Up => 270, Facing.Down => 90, Facing.Left => 180, _ => 0 } - 80 + 160 * part;
        double x = s.X + 8, y = s.Y + 8 - z, grip = image.FrameHeight / 2.0;
        GraphicsRegistry.Instance.DrawWorld(image, 0, x - 2, y - grip, new PictureStyle
        {
            Angle = angle, PivotX = 2, PivotY = grip, FootY = s.Y + 18 - (y - grip), Stands = true, Blended = true, ScaleX = Math.Clamp(a.Range / (double)image.FrameWidth, 0.5, 1.5),
        });
    }

    private static void OnHud(UiPainter p)
    {
        if (FightDrawing.Hidden || !Any || !CompanionRegistry.Instance.ShowsOnHud)
            return;
        float u = p.GameScale * HudDrawings.Instance.Size;
        float x = p.GameView.X + 10 * u, y = p.GameView.Y + HudDrawings.Instance.Under(62) * p.GameScale;
        if (CompanionRegistry.Instance.DrawHud is { } own)
        {
            Call(s_with[0], "DrawHud", () => own(p, new Vector2(x, y)));
            return;
        }
        foreach (var c in s_with)
        {
            FightDrawing.Written(p, c.Name, x, y, 9 * u, c.IsDown ? UiTheme.Bad : Color.White, 0);
            y += 12 * u;
            if (c.MaxHealth > 0)
            {
                float wide = Math.Min(60, 6 * (c.MaxHealth / 8f)) * u;
                p.Fill(new Rectangle((int)(x - u), (int)(y - u), (int)(wide + 2 * u), (int)(6 * u)), Color.Black * 0.75f);
                p.Fill(new Rectangle((int)x, (int)y, (int)(wide * c.Health / c.MaxHealth), (int)(4 * u)), c.Health * 4 <= c.MaxHealth ? UiTheme.Bad : UiTheme.Ok);
                y += 9 * u;
            }
        }
    }

    // ---- kept

    public static KeptAll Keep() => Any ? new KeptAll(s_with.Select(c => new Kept(c.FullId, c.Order.Id, c.S)).ToList(),
        s_trail.Select(p => new[] { p.X, p.Y, p.Floor, p.Gone, p.Water ? 1 : 0 }).ToList(), s_shots.ToList(), CompanionAim.Keep(), (int)s_held[0], s_where, Array.TrueForAll(s_held[1..], b => b == 0) ? null : s_held[1..].Select(b => (int)b).ToArray()) : null;

    private static CompanionOrder OrderOf(Companion c, string id) =>
        c.Orders.Concat(new[] { CompanionOrder.Follow, CompanionOrder.Stay, CompanionOrder.GoTo, CompanionOrder.Attack }).FirstOrDefault(o => o.Id == id) ?? CompanionOrder.Follow;

    public static void PutBack(KeptAll kept)
    {
        FromFileData();
        if (kept == null)
            return;
        foreach (var k in kept.All)
            if (CompanionRegistry.Instance.Find(k.Id) is { S.With: true } c)
            {
                Copy(k.S, c.S);
                c.S.Own = new(k.S.Own ?? new());   // (his own copy)
                c.Order = OrderOf(c, k.Order);
            }
        s_trail.AddRange(kept.Trail.Select(p => (p[0], p[1], p[2], p[3], p[4] != 0)));
        s_shots.AddRange(kept.Shots);
        CompanionAim.PutBack(kept.Aims);
        s_where = kept.Where;
        for (int i = 0; i < s_held.Length; i++)
            s_held[i] = (Buttons)(i == 0 ? kept.Held : kept.OthersHeld?.ElementAtOrDefault(i - 1) ?? 0);
    }

    public static void ToFileData()
    {
        if (s_given.Count == 0) ModLoader.CoreFileData.Remove(kGiven);
        else ModLoader.CoreFileData.Set(kGiven, s_given.Order(StringComparer.Ordinal).ToArray());
        if (!s_installed && s_unknown == null)
            return;
        var all = new Dictionary<string, InFile>(s_unknown?.All ?? new());
        var with = new List<string>(s_unknown?.With ?? new());
        foreach (var c in s_with)
        {
            with.Add(c.FullId);
            all[c.FullId] = new InFile(c.S.Health, c.S.Down, c.Order.Id, c.S.PlaceX, c.S.PlaceY, c.StaysBehind ? c.S.Where : -1, c.S.Own.Count == 0 ? null : new(c.S.Own));
        }
        if (with.Count == 0) ModLoader.CoreFileData.Remove(kFile);
        else ModLoader.CoreFileData.Set(kFile, new FileAll(with, all));
    }

    public static void FromFileData()
    {
        s_with.Clear();
        s_trail.Clear();
        s_shots.Clear();
        CompanionAim.Clear();
        s_where = -1;
        foreach (var c in CompanionRegistry.Instance)
            Reset(c);
        s_given.Clear();
        s_given.UnionWith(ModLoader.CoreFileData.Get<string[]>(kGiven, null) ?? Array.Empty<string>());
        var kept = ModLoader.CoreFileData.Get<FileAll>(kFile, null);
        var left = new FileAll(new(), new());
        foreach (string id in kept?.With ?? new())
        {
            kept.All.TryGetValue(id, out var k);
            if (CompanionRegistry.Instance.Find(id) is not { } c)
            {
                left.With.Add(id);
                if (k != null)
                    left.All[id] = k;
                continue;
            }
            if (c.S.With)
                continue;
            s_with.Add(c);
            c.S.With = true;
            c.S.Health = c.MaxHealth;
            if (k == null)
                continue;
            (c.S.Health, c.S.Down) = (k.Health, k.Down && c.MaxHealth > 0);
            c.S.Own = k.Own == null ? new() : new(k.Own);
            c.Order = OrderOf(c, k.Order);
            (c.S.PlaceX, c.S.PlaceY, c.S.Where) = (k.X, k.Y, k.Where);
            if (k.Where < 0 && (c.Order == CompanionOrder.Stay || c.Order == CompanionOrder.GoTo) || c.Order == CompanionOrder.Attack)
                c.Order = CompanionOrder.Follow;
        }
        s_unknown = left.With.Count > 0 ? left : null;
    }
}

/// <summary>The small pictures a companion comes with.</summary>
internal static class CompanionPictures
{
    public static ModImage Bolt { get; } = Make();
    public static ModImage Healing { get; } = Bolt.Recolor(c => c switch { 0xff803818 => 0xff206018, 0xfff0b060 => 0xff50d868, 0xfffff8e0 => 0xffd8ffe0, _ => c });
    // (pointing right, as all that flies)
    public static ModImage Arrow { get; } = Of(new Dictionary<char, uint> { ['#'] = 0xff282020, ['w'] = 0xff4888b8, ['s'] = 0xffe8e0d8, ['r'] = 0xff3838d0 },
        "rr.........##..", "rrr########ss#.", "#rrwwwwwwwwsss#", "rrr########ss#.", "rr.........##..");
    public static ModImage Flame { get; } = Of(new Dictionary<char, uint> { ['r'] = 0xe02838d8, ['o'] = 0xff3088f8, ['y'] = 0xff70e0ff, ['w'] = 0xffe8ffff },
        "......rrr...", "r..rrroooor.", ".rooooyyyyor", "rrooyyywwwyo", ".rooooyyyyor", "..r.rroooor.", "r.....rrr...");

    public static ModImage Ice { get; } = Flame.Recolor(c => c switch { 0xe02838d8 => 0xe0d08030, 0xff3088f8 => 0xfff0b868, 0xff70e0ff => 0xfffff0c0, _ => c });

    private static readonly ModImage s_glow = MakeGlow();
    private static ModImage MakeGlow()
    {
        const int n = 48;
        var px = new uint[n * n];
        for (int i = 0; i < px.Length; i++)
        {
            double x = (i % n - n / 2 + .5) / (n / 2), y = (i / n - n / 2 + .5) / (n / 2), r = Math.Sqrt(x * x + y * y);
            double a = r >= 1 ? 0 : 0.35 * (1 - r) + (r > 0.8 ? 0.7 * (1 - Math.Abs(r - 0.9) * 10) : 0);
            px[i] = (uint)(Math.Clamp(a, 0, 1) * 255) << 24 | 0xffffff;
        }
        return new ModImage(n, n, px);
    }

    /// <summary>A round light of a color, so wide, its middle there.</summary>
    public static void Glow(double x, double y, double wide, uint color, double strong)
    {
        double scale = wide / s_glow.FrameWidth;
        uint tint = color & 0xffffff | (uint)(Math.Clamp(strong, 0, 1) * 255) << 24;
        GraphicsRegistry.Instance.DrawWorld(s_glow, 0, x - s_glow.FrameWidth / 2.0, y - s_glow.FrameHeight / 2.0, new PictureStyle { ScaleX = scale, ScaleY = scale, Tint = tint });
    }

    private static ModImage Of(Dictionary<char, uint> colors, params string[] rows)
    {
        var px = new uint[rows[0].Length * rows.Length];
        for (int i = 0; i < px.Length; i++)
            px[i] = colors.GetValueOrDefault(rows[i / rows[0].Length][i % rows[0].Length]);
        return new ModImage(rows[0].Length, rows.Length, px);
    }

    private static readonly Dictionary<string, ModImage> s_words = new();
    private static readonly ModImage[] s_rings = new ModImage[19];

    private static ModImage Make()
    {
        string[] rows = { "...##..", ".##oo#.", "#--ooo#", ".##oo#.", "...##.." };
        var px = new uint[rows[0].Length * rows.Length];
        for (int i = 0; i < px.Length; i++)
            px[i] = rows[i / rows[0].Length][i % rows[0].Length] switch { '#' => 0xff803818, 'o' => 0xfffff8e0, '-' => 0xfff0b060, _ => 0u };
        return new ModImage(rows[0].Length, rows.Length, px);
    }

    /// <summary>A bar that fills, its middle there.</summary>
    public static void Ring(int x, int y, double part)
    {
        const int wide = 20, high = 5;
        int full = (int)(part * (wide - 2));
        if (s_rings[full] is { } made)
        {
            GraphicsRegistry.Instance.DrawWorldInFront(made, 0, x - wide / 2, y - high, 3);
            return;
        }
        var px = new uint[wide * high];
        for (int i = 0; i < px.Length; i++)
        {
            int cx = i % wide, cy = i / wide;
            px[i] = cx == 0 || cy == 0 || cx == wide - 1 || cy == high - 1 ? 0xff201818 : cx - 1 < full ? 0xff60e078 : 0xff504848;
        }
        GraphicsRegistry.Instance.DrawWorldInFront(s_rings[full] = new ModImage(wide, high, px), 0, x - wide / 2, y - high, 3);
    }

    public static ModImage Word(string text) => s_words.TryGetValue(text, out var word) ? word : s_words[text] = TextRegistry.Instance.Picture(text);

    /// <summary>What he was told, over his head.</summary>
    public static void DrawOrder(Companion c, int x, int y)
    {
        var word = Word(c.Order.Name);
        GraphicsRegistry.Instance.DrawWorldInFront(word, 0, x - word.FrameWidth / 2, y - word.FrameHeight, 3);
    }
}
