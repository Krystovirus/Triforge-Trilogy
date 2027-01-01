using System;
using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>Original, hard-edged combat sprites shared by rehearsal and live play. No game asset is embedded.</summary>
internal static class AttackPixelArt
{
    internal const int Size = 16;
    internal readonly record struct Stamp(AttackArt Art, double X, double Y, double Angle, int Frame, int Color, double Scale);
    private static readonly Dictionary<(AttackArt,int,int,int),uint[]> Cache = new();
    private static readonly uint[] Palette = { 0xffffa958, 0xffe78aff, 0xff6bcbff, 0xff9fe86e, 0xffede6ff };
    internal static uint[] Pixels(Stamp stamp)
    {
        int direction = ((int)Math.Round(stamp.Angle / 45) % 8 + 8) % 8;
        int frame = Math.Clamp(stamp.Frame, 0, 3);
        var key = (stamp.Art, direction, frame, stamp.Color);
        if (Cache.TryGetValue(key, out var existing)) return existing;
        var pixels = new uint[Size * Size];
        uint shade = 0xff342a38, light = 0xffeffaff, col = Palette[Math.Clamp(stamp.Color, 0, 4)];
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
                    if (r < 4.8 || u < 0 && u > -7 && Math.Abs(v) < (7+u)*.55 && ((x+y+frame)%3!=0 || u > -3)) p = r < 2.4 ? light : r < 4 ? col : 0xff3455dc;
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
    } : AttackArt.Orb;
    internal static IEnumerable<Stamp> Sprites(EnemyAttackSimulation s, bool includeNative = false)
    {
        foreach (var b in s.Bullets)
            if (includeNative || !b.Native) yield return new(ArtOf(b.Source), b.X, b.Y, b.Angle, b.Age/5%4, b.Source.Color, Math.Max(.5, b.Source.Radius/5.0));
        if (s.SequenceDone) yield break;
        var p = s.Current;
        double a = s.Angle*Math.PI/180;
        if (s.Telegraph)
        {
            double d = p.Kind == AttackPhaseKind.Melee ? Math.Max(12, p.Reach*.75) : 18;
            if (p.Kind == AttackPhaseKind.Melee && p.Melee == MeleePattern.Slam)
                for (int i=0;i<8;i++) { double t=i*Math.PI/4; yield return new(AttackArt.Spark,s.X+Math.Cos(t)*d,s.Y+Math.Sin(t)*d,i*45,s.Frame/5%4,2,.75); }
            else if (p.Kind == AttackPhaseKind.Melee && p.Melee is MeleePattern.Sweep or MeleePattern.Claw)
                for (int i=-1; i<=1; i++) { double t=a+i*p.Arc*Math.PI/360; yield return new(AttackArt.Spark,s.X+Math.Cos(t)*d,s.Y+Math.Sin(t)*d,t*180/Math.PI,s.Frame/5%4,2,.75); }
            else if (p.Kind != AttackPhaseKind.Rest) yield return new(AttackArt.Spark, s.X+Math.Cos(a)*d, s.Y+Math.Sin(a)*d, s.Angle,s.Frame/5%4,2,1);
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
                yield return new(ArtOf(p),s.X+Math.Cos(t)*p.Reach*.72,s.Y+Math.Sin(t)*p.Reach*.72,heading,f,p.Color,Math.Clamp(p.Width/9.0,1,4));
            }
        }
        if (s.Active && p.Kind == AttackPhaseKind.Maneuver)
            yield return new(AttackArt.Spark,s.X-s.MoveX*4,s.Y-s.MoveY*4, s.Angle,s.Frame/4%4,0,1);
        if (s.Shielded)
            for (int i=0;i<4;i++) { double t=(s.Frame*3+i*90)*Math.PI/180; yield return new(AttackArt.Ice,s.X+Math.Cos(t)*13,s.Y+Math.Sin(t)*13,0,s.Frame/6%4,0,1); }
    }
}
