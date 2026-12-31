using System;
using System.Collections.Generic;

namespace Triforge.Api;

internal enum CastContact { Pass, Hit, Wall }

/// <summary>The same expanding, swept shapes drive the game and the Item Maker's rehearsal.</summary>
internal sealed class ItemCastMotion
{
    internal sealed class Ray
    {
        public double Cos, Sin, Distance;
        public bool Finished;
    }
    public ItemEffect Effect { get; }
    public ItemEffectArt.Motif Art { get; }
    public readonly Ray[] Rays;
    public readonly double X, Y;
    public int Age { get; private set; }
    public int Fade { get; private set; }
    public bool Done => Fade > (Effect.Shape == ItemCast.Beam ? 12 : 5);

    public ItemCastMotion(ItemEffect effect, double x, double y, double angle)
    {
        Effect = effect;
        Art = ItemEffectArt.Colors(effect);
        (X, Y) = (x, y);
        Rays = new Ray[effect.RayCount];
        for (int i = 0; i < Rays.Length; i++)
        {
            double a = effect.RayAngle(i, angle);
            Rays[i] = new() { Cos = Math.Cos(a), Sin = Math.Sin(a) };
        }
    }

    public void Step(Func<double, double, double, double, CastContact> contact, Action<double, double> impact)
    {
        Age++;
        bool allFinished = true;
        foreach (var ray in Rays)
        {
            if (ray.Finished) continue;
            double end = Math.Min(Effect.Range, ray.Distance + (Effect.Shape == ItemCast.Beam ? Effect.Range : Effect.Speed));
            while (ray.Distance < end)
            {
                double next = Math.Min(end, ray.Distance + 4);
                var hit = contact?.Invoke(X + ray.Cos * ray.Distance, Y + ray.Sin * ray.Distance, X + ray.Cos * next, Y + ray.Sin * next) ?? CastContact.Pass;
                if (hit != CastContact.Wall) ray.Distance = next;
                if (hit != CastContact.Pass || ray.Distance >= Effect.Range)
                {
                    ray.Finished = true;
                    impact?.Invoke(X + ray.Cos * ray.Distance, Y + ray.Sin * ray.Distance);
                    break;
                }
            }
            allFinished &= ray.Finished;
        }
        if (allFinished) Fade++;
    }
}

internal static class ItemCastDrawing
{
    internal delegate void Line(double x, double y, double xx, double yy, double width, uint color, double opacity);
    internal delegate void Stamp(double x, double y, int frame, double scale, double angle = 0);
    public static void Draw(ItemCastMotion motion, Line line, Stamp stamp)
    {
        var e = motion.Effect;
        var art = motion.Art;
        double opacity = Math.Max(0.1, 1 - motion.Fade / (e.Shape == ItemCast.Beam ? 14.0 : 7.0));
        for (int rayIndex = 0; rayIndex < motion.Rays.Length; rayIndex++)
        {
            var ray = motion.Rays[rayIndex];
            double x = motion.X + ray.Cos * ray.Distance, y = motion.Y + ray.Sin * ray.Distance;
            if (e.Shape == ItemCast.Beam)
            {
                line(motion.X, motion.Y, x, y, e.Radius * 2, art.Body, opacity * 0.65);
                double lastX = motion.X, lastY = motion.Y;
                int segments = Math.Max(1, (int)Math.Ceiling(ray.Distance / 7));
                for (int part = 1; part <= segments; part++)
                {
                    double along = ray.Distance * part / segments;
                    double offset = part == segments ? 0 : e.Radius * 0.65 * ItemEffectArt.Drift(art.Id, part, motion.Age);
                    double px = motion.X + ray.Cos * along - ray.Sin * offset, py = motion.Y + ray.Sin * along + ray.Cos * offset;
                    line(lastX, lastY, px, py, Math.Max(1, e.Radius / 2), art.Spark, opacity);
                    lastX = px; lastY = py;
                }
            }
            if (e.Shape == ItemCast.Cone)
                line(motion.X, motion.Y, x, y, e.Radius * 1.6, art.Body, opacity * 0.26);
            if (ray.Finished && motion.Fade == 0 && e.Shape is ItemCast.Volley or ItemCast.Projectile) continue;
            // Space visible stamps along the front of a cone while its coverage remains continuous.
            if (e.Shape == ItemCast.Cone && rayIndex % Math.Max(1, motion.Rays.Length / 7) != 0) continue;
            if (e.Particles)
            {
                for (int i = 1; i <= e.TrailLength; i++)
                {
                    double back = Math.Min(ray.Distance, i * 3.5);
                    double drift = ItemEffectArt.Drift(art.Id, i, motion.Age) * i * 0.8;
                    double px = x - ray.Cos * back - ray.Sin * drift, py = y - ray.Sin * back + ray.Cos * drift;
                    Mote(art, line, px, py, ray.Cos, ray.Sin, i, opacity / (1 + i * 0.2));
                }
                if (e.Shape is ItemCast.Cone or ItemCast.Beam)
                {
                    double fraction = ((motion.Age + 5 * rayIndex) % 19 + 1) / 20.0;
                    double along = ray.Distance * fraction;
                    double drift = ItemEffectArt.Drift(art.Id, rayIndex + 1, motion.Age) * e.Radius;
                    Mote(art, line, motion.X + ray.Cos * along - ray.Sin * drift,
                        motion.Y + ray.Sin * along + ray.Cos * drift, ray.Cos, ray.Sin, rayIndex + 1, opacity);
                }
            }
            stamp(x, y, motion.Age / e.AnimationFrames, Math.Clamp(e.Radius / 6.0, 0.45, 1.75),
                e.FaceTravel ? Math.Atan2(ray.Sin, ray.Cos) : 0);
        }
    }

    private static void Mote(ItemEffectArt.Motif art, Line line, double x, double y, double dx, double dy, int step, double alpha)
    {
        uint color = step % 2 == 0 ? art.Spark : art.Body;
        switch (art.Id)
        {
            case "wind": case "grass": case "ice":
                double length = art.Id == "wind" ? 4 : art.Id == "grass" ? 2.5 : 2;
                line(x, y, x - dx * length + dy, y - dy * length - dx, 1, color, alpha);
                break;
            case "lightning": case "light": case "gold":
                double arm = art.Id == "light" ? 2 : 1.3;
                line(x - arm, y, x + arm, y, 1, color, alpha);
                line(x, y - arm, x, y + arm, 1, color, alpha);
                break;
            case "flowers": case "mushroom": case "poison":
                line(x - 1.3, y, x, y - 0.8, 1.5, color, alpha);
                line(x + 0.5, y + 1, x + 1.5, y + (art.Id == "flowers" ? -0.5 : 1), 1, art.Spark, alpha);
                break;
            case "smoke": case "darkness": case "water":
                line(x - dx, y - dy, x + dx, y + dy, art.Id == "smoke" ? 3 : 2, color, alpha * 0.65);
                break;
            case "earth": case "stone": case "sand":
                line(x, y, x + 1, y + (step & 1), art.Id == "sand" ? 1 : 2, color, alpha);
                break;
            default:
                line(x, y, x - dx * 1.5, y - dy * 1.5 - 1, 1, color, alpha);
                break;
        }
    }

    public static void Hook(ItemEffect effect, ItemEffectArt.Motif art, int age, double x, double y, double headX, double headY, Line line, Stamp stamp)
    {
        double dx = headX - x, dy = headY - y, length = Math.Sqrt(dx * dx + dy * dy);
        line(x, y, headX, headY, 2, art.Body, 0.8);
        if (effect.Particles && length > 0.01)
            for (double gap = 32.0 / effect.TrailLength, n = age % gap; n < length; n += gap)
            {
                double wave = Math.Sin(n / 7 + age * 0.3) * 2.5;
                double px = x + dx * n / length - dy / length * wave, py = y + dy * n / length + dx / length * wave;
                line(px, py, px + dx / length * 3, py + dy / length * 3, 1.5, art.Spark, 0.9);
            }
        stamp(headX, headY, age / effect.AnimationFrames, 0.75, effect.FaceTravel ? Math.Atan2(dy, dx) : 0);
    }
}
