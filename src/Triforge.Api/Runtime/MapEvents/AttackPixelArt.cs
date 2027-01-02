using System;
using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>Original, hard-edged combat sprites shared by rehearsal and live play. No game asset is embedded.</summary>
internal static class AttackPixelArt
{
    internal const int Size = 16;
    internal readonly record struct Stamp(AttackArt Art, double X, double Y, double Angle, int Frame, int Color, double Scale, int Shot = -3);
    private static readonly Dictionary<(AttackArt,int,int,int),uint[]> Cache = new();
    private static readonly uint[] Palette = { Colors.Rgb(88,169,255), Colors.Rgb(255,138,231), Colors.Rgb(255,203,107), Colors.Rgb(110,232,159), Colors.Rgb(255,230,237) };
    internal static uint[] Pixels(Stamp stamp)
    {
        int direction = ((int)Math.Round(stamp.Angle / 45) % 8 + 8) % 8;
        int frame = Math.Clamp(stamp.Frame, 0, 3);
        var key = (stamp.Art, direction, frame, stamp.Color);
        if (Cache.TryGetValue(key, out var existing)) return existing;
        var pixels = new uint[Size * Size];
        uint shade = Colors.Rgb(40,32,48), light = Colors.Rgb(255,250,239), col = Palette[Math.Clamp(stamp.Color, 0, 4)];
        double a = direction * Math.PI / 4, c = Math.Cos(a), s = Math.Sin(a);
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            // Rotate on the pixel grid, not a filtered or translucent vector overlay.
            double u = (x - 7.5) * c + (y - 7.5) * s, v = -(x - 7.5) * s + (y - 7.5) * c;
            double r = Math.Sqrt(u*u + v*v);
            uint p = 0;
            switch (stamp.Art)
            {
                case AttackArt.Slash:
                    double ring = Math.Sqrt((u+2)*(u+2)+v*v);
                    if (u > -2 && ring >= 4-frame*.4 && ring <= 7.1 && Math.Abs(v) <= 7-frame*.7)
                        p = ring > 6 || Math.Abs(v) > 5 ? col : light;
                    break;
                case AttackArt.Bite:
                    double jaw = 5-frame*.9;
                    if (u > -5 && u < 6 && Math.Abs(Math.Abs(v)-jaw) < 1.7 && ((int)Math.Floor(u+5)%4 < 3))
                        p = Math.Abs(v) > jaw ? shade : light;
                    break;
                case AttackArt.Claw:
                    if (u > -6 && u < 6 && Math.Abs(v - u*.35) < 7 && Math.Abs((v-u*.35+12)%4-2)<1.0)
                        p = u < -3 || u > 4 ? col : light;
                    break;
                case AttackArt.Impact:
                    if (r > 2+frame && r < 4+frame && (Math.Abs(u)<2 || Math.Abs(v)<2 || Math.Abs(Math.Abs(u)-Math.Abs(v))<1.4)) p = r > 3+frame ? col : light;
                    break;
                case AttackArt.Blade:
                    if (Math.Abs(v) < (u > 2 ? (7-u)*.5 : 2) && u > -6 && u < 7) p = v < 0 ? light : col;
                    if (u < -3 && u > -5 && Math.Abs(v)<3.5) p = shade;
                    break;
                case AttackArt.Fire:
                    if (r < 4.8 || u < 0 && u > -7 && Math.Abs(v) < (7+u)*.55 && ((x+y+frame)%3!=0 || u > -3)) p = r < 2.4 ? light : r < 4 ? col : stamp.Color==2 ? Colors.Rgb(221,58,32) : shade;
                    break;
                case AttackArt.Arrow:
                    if (u >= -6 && u <= 3 && Math.Abs(v)<.9) p = Colors.Rgb(202,160,91);
                    if (u >= 2 && u <= 7 && Math.Abs(v) <= (7-u)*.8) p = v < 0 ? light : shade;
                    if (u < -3 && u >= -6 && Math.Abs(v)<3) p = col;
                    break;
                case AttackArt.Bone:
                    if (Math.Abs(u)<5 && Math.Abs(v)<1.4 || Math.Abs(u)>3 && Math.Abs(u)<6.5 && Math.Abs(v)<3.2)
                        p = Math.Abs(v)>2 ? shade : light;
                    break;
                case AttackArt.Beam:
                    if (Math.Abs(u)<7 && Math.Abs(v)<2.4) p = Math.Abs(v)<1 ? light : col;
                    if (Math.Abs(u)>5 && Math.Abs(v)<1) p = shade;
                    break;
                case AttackArt.Boomerang:
                    if (u>-5 && u<5 && Math.Abs(v-Math.Abs(u)*.78+2)<1.6) p = v<1 ? light : col;
                    break;
                case AttackArt.Dust:
                    if (r<2+frame && (x+y+frame)%3 != 0 && v>-.8) p = frame>1 ? Colors.Rgb(152,124,90) : Colors.Rgb(229,200,143);
                    break;
                case AttackArt.Ice:
                    if (Math.Abs(u)+Math.Abs(v)<6.5 && (Math.Abs(u)<1.4 || Math.Abs(v)<1.4 || Math.Abs(Math.Abs(u)-Math.Abs(v))<1.2)) p = r<2.5 ? light : col;
                    break;
                case AttackArt.Rock:
                    if (Math.Abs(u)+Math.Abs(v)*.65<5.8 && r<5) p = r>4 ? shade : v<0 ? 0xffaeb6bf : 0xff717a87;
                    break;
                case AttackArt.Seed:
                    if (Math.Abs(u)*.72+Math.Abs(v)<3.6) p = v<0 ? 0xffb0e4ba : col;
                    break;
                case AttackArt.Orb:
                    if (r <= 5) p = r>4 ? shade : r<2.2 || u<-1 && v<-1 ? light : col;
                    break;
                default:
                    if (r < 2 || Math.Abs(u) < 1.15 && Math.Abs(v) < 5+frame*.5 || Math.Abs(v)<1.15 && Math.Abs(u)<5+frame*.5)
                        p = r < 2 || Math.Abs(u)+Math.Abs(v)<3 ? light : col;
                    break;
            }
            pixels[y*Size+x] = p;
        }
        return Cache[key] = pixels;
    }
    private static AttackArt ArtOf(EnemyAttackPhase p) => p.Art != AttackArt.Auto ? p.Art : p.Kind == AttackPhaseKind.Melee ? p.Melee switch
    {
        MeleePattern.Slam => AttackArt.Impact, MeleePattern.Bite => AttackArt.Bite, MeleePattern.Claw => AttackArt.Claw,
        MeleePattern.Thrust => AttackArt.Blade, _ => AttackArt.Slash
    } : p.Shot switch
    {
        -1 => AttackArt.Fire, -2 => AttackArt.Bone, (int)ProjectileId.Arrow => AttackArt.Arrow,
        (int)ProjectileId.OctorokRock or (int)ProjectileId.Cannonball or (int)ProjectileId.ThrownItem => AttackArt.Rock,
        (int)ProjectileId.HelmasaurFireball or (int)ProjectileId.KodongoFire => AttackArt.Fire,
        (int)ProjectileId.FallingIce => AttackArt.Ice, (int)ProjectileId.MothulaBeam or (int)ProjectileId.BunnyBeam or (int)ProjectileId.VitreousLightning => AttackArt.Beam,
        _ => AttackArt.Orb,
    };
    internal static IEnumerable<Stamp> Sprites(EnemyAttackSimulation s, bool includeNative = false)
    {
        foreach (var b in s.Bullets)
            if (includeNative || !b.Native) yield return new(ArtOf(b.Source), b.X, b.Y, b.Source.Art == AttackArt.Boomerang || b.Source.Shot == -2 ? b.Angle + b.Age*18 : b.Angle, b.Age/5%4, b.Source.Color, Math.Max(.75, b.Source.Radius/4.0), b.Source.Shot);
        if (s.SequenceDone) yield break;
        var p = s.Current;
        double a = s.Angle*Math.PI/180;
        if (s.Telegraph)
        {
            double d = p.Kind == AttackPhaseKind.Melee ? Math.Max(12, p.Reach*.75) : 18;
            if (p.Kind == AttackPhaseKind.Melee && p.Melee == MeleePattern.Slam)
                for (int i=0;i<8;i++) { double t=i*Math.PI/4; yield return new(AttackArt.Spark,s.X+Math.Cos(t)*d,s.Y+Math.Sin(t)*d,i*45,s.Frame/5%4,2,.65); }
            else if (p.Kind == AttackPhaseKind.Melee && p.Melee is MeleePattern.Sweep or MeleePattern.Claw)
                for (int i=-1; i<=1; i++) { double t=a+i*p.Arc*Math.PI/360; yield return new(AttackArt.Spark,s.X+Math.Cos(t)*d,s.Y+Math.Sin(t)*d,t*180/Math.PI,s.Frame/5%4,2,.75); }
            else if (p.Kind != AttackPhaseKind.Rest) yield return new(AttackArt.Spark, s.X+Math.Cos(a)*d, s.Y+Math.Sin(a)*d, s.Angle,s.Frame/5%4,2,.65);
        }
        if (s.Active && p.Kind == AttackPhaseKind.Melee)
        {
            int f = Math.Min(3,(int)(s.ActivePart*4));
            if (p.Melee == MeleePattern.Slam)
            {
                for (int i = 0; i < 8; i++) { double t=i*Math.PI/4; yield return new(AttackArt.Impact,s.X+Math.Cos(t)*p.Reach*.78,s.Y+Math.Sin(t)*p.Reach*.78,i*45,f,p.Color,1); }
            }
            else
            {
                double heading = p.Melee is MeleePattern.Sweep or MeleePattern.Claw ? s.Angle-p.Arc/2.0+p.Arc*s.ActivePart : s.Angle;
                double t = heading*Math.PI/180;
                // The tip follows the same sweep as the damage; leave a short, disappearing trail behind it.
                double dist = Math.Max(8,p.Reach-4);
                yield return new(ArtOf(p),s.X+Math.Cos(t)*dist,s.Y+Math.Sin(t)*dist,heading,f,p.Color,Math.Clamp(p.Width/10.0,.75,2));
                if(p.Reach>36 && p.Melee is MeleePattern.Thrust or MeleePattern.Lunge)
                    yield return new(ArtOf(p),s.X+Math.Cos(t)*dist*.55,s.Y+Math.Sin(t)*dist*.55,heading,f,p.Color,.75);
                if (p.Melee is MeleePattern.Sweep or MeleePattern.Claw && s.ActivePart > .1)
                {
                    double prev = (heading-Math.Min(22,p.Arc*s.ActivePart))*Math.PI/180;
                    yield return new(AttackArt.Slash,s.X+Math.Cos(prev)*dist,s.Y+Math.Sin(prev)*dist,prev*180/Math.PI,3,p.Color,.75);
                }
            }
        }
        if (s.Active && p.Kind == AttackPhaseKind.Maneuver)
            yield return new(AttackArt.Dust,s.X-s.MoveX*3,s.Y-s.MoveY*3+6, s.Angle,s.Frame/4%4,0,.75);
        if (s.Shielded)
            for (int i=0;i<4;i++) { double t=(s.Frame*3+i*90)*Math.PI/180; yield return new(AttackArt.Ice,s.X+Math.Cos(t)*13,s.Y+Math.Sin(t)*13,0,s.Frame/6%4,0,1); }
    }
}
