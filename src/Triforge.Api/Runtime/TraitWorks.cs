using System;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// What one sprite's rush, shield and helpers are at (TraitRunner.Held).
internal sealed class KnownFor
{
    public bool Broken;                         // its shield
    public long Struck = -100;                  // when it last stopped a blow, or broke
    public bool IsCalled, IsPart;               // another called it; it fell out of another
    public readonly List<Sprite> Called = new();
    public int Rest, Rush;                      // before the next rush; frames of this one (0: none)
    public IBehavior Before, Rushing;
}

// The ready parts of a trait: the rush, the shield, those it calls, what becomes of it when it dies, what its touch takes.
internal static class TraitWorks
{
    public static void Update(Sprite s, TraitRunner.Held h, Trait t)
    {
        if (t.RushSpeed > 0)
            Rush(s, h.Known, t);
        if (t.Shield != 0 && t.ShowsShield && !h.Known.Broken)
            DrawShield(s, t);
        if (t.Summons != null && !h.Known.IsCalled && (h.Time + s.Slot * 23) % t.SummonEvery == 0)
            Summon(s, h.Known, t);
    }

    // ---- the rush

    private const int kLongest = 90;

    private static void Rush(Sprite s, KnownFor w, Trait t)
    {
        if (w.Rushing != null)
        {
            if (s.Behavior != w.Rushing)   // (the mod gave it another meanwhile)
                (w.Rushing, w.Rush, w.Rest) = (null, 0, t.RushRest);
            return;
        }
        if (w.Rest > 0 && --w.Rest > 0 || !s.IsAlive || s.StunTimer > 0)
            return;
        var link = Game.Link;
        int dx = link.X - s.X, dy = link.Y + 8 - s.Y;
        bool across = Math.Abs(dy) <= 12, along = Math.Abs(dx) <= 12;
        if (across == along || s.DistanceTo(link) > t.RushRange || !s.CanSee(link))
            return;
        var (vx, vy) = across ? (Math.Sign(dx), 0) : (0, Math.Sign(dy));
        (w.Before, w.Rush) = (s.Behavior, 0);
        GameSound.Instance.PlayEffect(SoundEffect.DashStep);
        MoveBehavior rushing = null;
        rushing = Behaviors.Steered((a, blocked) =>
        {
            w.Rush++;
            if (w.Rush <= t.RushWindup)
            {
                (a.VelocityX, a.VelocityY) = (0, 0);
                a.Facing = vx < 0 ? Facing.Left : vx > 0 ? Facing.Right : vy < 0 ? Facing.Up : Facing.Down;
                return;
            }
            if (blocked && w.Rush > t.RushWindup + 2 || w.Rush > t.RushWindup + kLongest || t.RushSpeed == 0)
            {
                (a.VelocityX, a.VelocityY) = (0, 0);
                (w.Rushing, w.Rush, w.Rest) = (null, 0, t.RushRest);
                a.Behavior = w.Before;
                return;
            }
            (a.VelocityX, a.VelocityY) = (vx * t.RushSpeed, vy * t.RushSpeed);
        });
        s.Behavior = w.Rushing = rushing;
    }

    // ---- the shield

    private static BlowKind KindOf(DamageArgs e) =>
        e.OwnWeapon != null ? BlowKind.OwnWeapon
        : e.ByHammer ? BlowKind.Hammer : e.ByThrown ? BlowKind.Thrown
        : e.BySword ? e.Sword switch { SwordBlow.Spin => BlowKind.Spin, SwordBlow.Dash => BlowKind.Dash, SwordBlow.Beam => BlowKind.SwordBeam, _ => BlowKind.Sword }
        : KindOf(e.Weapon);

    private static BlowKind KindOf(Weapon? weapon) => weapon switch
        {
            Weapon.Boomerang => BlowKind.Boomerang, Weapon.Beam => BlowKind.SwordBeam, Weapon.Arrow => BlowKind.Arrow, Weapon.Hookshot => BlowKind.Hookshot,
            Weapon.Bomb => BlowKind.Bomb, Weapon.SilverArrow => BlowKind.SilverArrow, Weapon.Powder => BlowKind.Powder, Weapon.FireRod => BlowKind.FireRod,
            Weapon.IceRod => BlowKind.IceRod, Weapon.Bombos => BlowKind.Bombos, Weapon.Ether => BlowKind.Ether, Weapon.Quake => BlowKind.Quake,
            _ => BlowKind.Tool,
        };

    // The side of it a blow comes from.
    private static ShieldSides SideOf(Sprite s, BlowKind kind)
    {
        var body = PerkRunner.BodyOf(s);
        var near = new Box(body.X - 12, body.Y - 12, body.Width + 24, body.Height + 24);
        var blow = BlowRunner.Now.FirstOrDefault(b => b.Is(kind) && b.Area.Overlaps(near));
        double x = Game.Link.X + 8, y = Game.Link.Y + 12;
        if (blow != null && blow.Is(BlowKind.AnyShot))
            (x, y) = (blow.Area.X + blow.Area.Width / 2, blow.Area.Y + blow.Area.Height / 2);
        else if (blow?.By is { } by && by is not PlayerCharacter)
            (x, y) = (by.X + 8, by.Y + 8);
        double dx = x - (body.X + body.Width / 2.0), dy = y - (body.Y + body.Height / 2.0);
        var from = Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? Facing.Left : Facing.Right : dy < 0 ? Facing.Up : Facing.Down;
        return Side(s.Facing, from);
    }

    private static ShieldSides Side(Facing faces, Facing from)
    {
        // round it as a clock: up, right, down, left
        static int Turn(Facing f) => f switch { Facing.Up => 0, Facing.Right => 1, Facing.Down => 2, _ => 3 };
        return ((Turn(from) - Turn(faces)) & 3) switch { 0 => ShieldSides.Front, 1 => ShieldSides.Right, 2 => ShieldSides.Back, _ => ShieldSides.Left };
    }

    // A blow of the game's is about to hit it: stopped here it neither flashes nor cries out.
    public static bool Stopped(int k, TraitRunner.Held h, int cls, bool hammer, bool thrown)
    {
        if (ActorTable.At(k) is not { } s || !h.All.Any(t => t.Shield != 0))
            return false;
        var kind = thrown ? BlowKind.Thrown : cls is >= 1 and <= 5
            ? hammer ? BlowKind.Hammer : !ZeldaGame.Sprite.ByHand ? BlowKind.SwordBeam : link_is_running != 0 ? BlowKind.Dash : button_b_frames >= 0x80 ? BlowKind.Spin : BlowKind.Sword
            : KindOf((Weapon)cls);
        return Stops(s, h, kind);
    }

    // What the game does not ask about beforehand: a mod's weapon, a tool.
    public static void Shielded(Sprite s, TraitRunner.Held h, DamageArgs e)
    {
        if (!e.Cancel && e.Status == null && Stops(s, h, KindOf(e)))
            e.Cancel = true;
    }

    private static bool Stops(Sprite s, TraitRunner.Held h, BlowKind kind)
    {
        // (the blow that broke it does no harm, as long as it lasts)
        if (h.Known.Broken)
            return Triforge.Modding.ModHooks.Frame - h.Known.Struck is >= 0 and < 12;
        foreach (var t in h.All)
        {
            if (t.Shield == 0)
                continue;
            bool breaks = (t.ShieldBreaks & kind) != 0;
            if (!breaks && (t.ShieldStops & kind) == 0 || (t.Shield & SideOf(s, kind)) == 0)
                continue;
            // (a sword held against it touches it each frame)
            bool again = Triforge.Modding.ModHooks.Frame - h.Known.Struck is >= 0 and < 12;
            h.Known.Struck = Triforge.Modding.ModHooks.Frame;
            if (breaks)
            {
                h.Known.Broken = true;
                Glitter.Burst(s, Glitter.Gold);
            }
            if (breaks || !again)
                GameSound.Instance.PlayEffect(breaks ? SoundEffect.Shatter : SoundEffect.Clank);
            return true;
        }
        return false;
    }

    private static readonly ModImage s_plate = Plate();

    // A plain shield seen from the front: a rim and a boss.
    private static ModImage Plate()
    {
        const int W = 12, H = 9;
        var px = new uint[W * H];
        for (int y = 0; y < H; y++)
        {
            int cut = y < 5 ? 0 : y - 4;   // (narrower to its foot)
            for (int x = cut; x < W - cut; x++)
            {
                bool rim = y == 0 || y == H - 1 || x == cut || x == W - 1 - cut;
                bool boss = x is 5 or 6 && y is >= 2 and <= 5;
                px[y * W + x] = rim ? 0xff282830 : boss ? 0xff60d0f8 : x < W / 2 ? 0xffd8a070 : 0xffb07848;
            }
        }
        return new ModImage(W, H, px);
    }

    private static void DrawShield(Sprite s, Trait t)
    {
        var picture = t.ShieldPicture ?? s_plate;
        var body = PerkRunner.BodyOf(s);
        double cx = body.X + body.Width / 2.0, cy = body.Y + body.Height / 2.0 - s.Z;
        foreach (var way in new[] { Facing.Up, Facing.Down, Facing.Left, Facing.Right })
        {
            if ((t.Shield & Side(s.Facing, way)) == 0)
                continue;
            var (dx, dy) = way switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };
            double x = cx + dx * (body.Width / 2.0 + 1), y = cy + dy * (body.Height / 2.0 + 1);
            GraphicsRegistry.Instance.DrawWorld(picture, 0, x - picture.FrameWidth / 2.0, y - picture.FrameHeight / 2.0,
                new PictureStyle { ScaleX = dx != 0 ? 0.55 : 1, FootY = s.Y + (way == Facing.Up ? 0 : 24) });
        }
    }

    // ---- those it calls

    private static void Summon(Sprite s, KnownFor w, Trait t)
    {
        w.Called.RemoveAll(c => !c.Exists);
        if (w.Called.Count >= t.SummonMost || s.DistanceTo(Game.Link) > t.SummonRange)
            return;
        int first = (int)(Triforge.Modding.ModHooks.Frame / 7 % 8);   // (not the game's chance: a replay goes the same way)
        for (int i = 0; i < 8; i++)
        {
            double way = (first + i * 3) % 8 * Math.PI / 4;
            int x = s.X + (int)Math.Round(Math.Cos(way) * 24), y = s.Y + (int)Math.Round(Math.Sin(way) * 24);
            if (!s.CanStandAt(x, y))
                continue;
            int floor = s.Floor;
            var called = t.Summons.Spawn(x, y, c =>
            {
                c.Floor = floor;
                if (t.SummonedCount)
                    return;
                c.NotAnEnemy = true;
                c.PrizePack = 0;
            });
            if (called == null)
                return;
            TraitRunner.Hold(called);
            TraitRunner.At(called.Slot).Known.IsCalled = true;
            w.Called.Add(called);
            Glitter.Burst(s, Glitter.Stars);
            GameSound.Instance.PlayEffect(SoundEffect.PoofIn);
            return;
        }
    }

    // ---- its end

    public static void Died(Sprite s, TraitRunner.Held h, Trait t)
    {
        var w = h.Known;
        if (t.SummonedGoWithIt && t.Summons != null)
            foreach (var c in w.Called.Where(c => c.Exists).ToArray())
            {
                Glitter.Burst(c, Glitter.Stars);
                c.Remove();
            }
        if (t.BurstDamage > 0)
        {
            Glitter.Burst(s, Glitter.Embers);
            GameSound.Instance.PlayEffect(SoundEffect.Explosion);
            if (s.DistanceTo(Game.Link.X, Game.Link.Y + 8) <= t.BurstRange)
                Game.Link.Damage(t.BurstDamage);
        }
        if (t.SplitsInto > 0 && !w.IsPart)
        {
            var kind = t.SplitsAs ?? s.CreatureType;
            int floor = s.Floor;
            var own = t.SplitsAs == null ? h.Own.Where(o => o.SplitsInto == 0).Append(TraitRegistry.Instance.Tiny).Distinct().ToArray() : Array.Empty<Trait>();
            for (int i = 0; i < t.SplitsInto; i++)
            {
                double way = i * 2 * Math.PI / t.SplitsInto;
                int x = s.X + (int)Math.Round(Math.Cos(way) * 14), y = s.Y + (int)Math.Round(Math.Sin(way) * 14);
                if (!s.CanStandAt(x, y))
                    (x, y) = (s.X, s.Y);
                var part = kind.Spawn(x, y, p => p.Floor = floor);
                if (part == null)
                    break;
                TraitRunner.Hold(part);
                TraitRunner.At(part.Slot).Known.IsPart = true;
                part.Traits.Add(own);
            }
        }
    }

    public static void Gone(Sprite s, TraitRunner.Held h) => h.Known.Called.Clear();

    /// <summary>What its touch takes from Link.</summary>
    public static void Takes(Trait t)
    {
        if (t.TakesMagic > 0)
            Game.Link.Magic = Math.Max(0, Game.Link.Magic - t.TakesMagic);
        if (t.TakesRupees > 0 && Game.Link.Rupees > 0)
        {
            Game.Link.Rupees = Math.Max(0, Game.Link.Rupees - t.TakesRupees);
            GameSound.Instance.PlayEffect(SoundEffect.RupeePickup);
        }
    }
}
