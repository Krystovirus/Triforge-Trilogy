using System;
using System.Collections.Generic;
using Triforge.Api;

namespace Triforge.Modding;

internal static class ItemFlairRunner
{
    private sealed class Burst
    {
        internal ItemFlair Flair;
        internal ItemPalette Palette;
        internal ItemBurst Shape;
        internal double X, Y;
        internal int Age;
    }

    private sealed class Shot
    {
        internal Ancilla Actor;
        internal ProjectItems.Item Item;
        internal int X, Y;
    }

    private static readonly List<Burst> Bursts = new();
    private static readonly List<Shot> Shots = new();
    private static readonly ModImage Pixel = new(1, 1, new[] { 0xffffffffu });
    private static string _map;
    private static int _floor;
    internal static int Count => Bursts.Count;

    private static void CheckMap()
    {
        string map = MapEventRunner.MapNow();
        if (map == _map && Game.Link.Floor == _floor) return;
        Clear();
        (_map, _floor) = (map, Game.Link.Floor);
    }

    internal static void Emit(ProjectItems.Item item, ItemBurst shape, double x, double y)
    {
        if (shape == ItemBurst.None || item.Parts?.Flair is not { } flair) return;
        CheckMap();
        if (_map == null || Bursts.Count >= 32) return;
        // A cone or several spread rays can strike the same spot on the same frame.
        foreach (var b in Bursts)
            if (b.Age == 0 && b.Flair == flair && b.Shape == shape && Math.Abs(b.X - x) < 7 && Math.Abs(b.Y - y) < 7) return;
        Bursts.Add(new Burst { Flair = flair, Palette = item.Palette, Shape = shape, X = x, Y = y });
    }

    internal static void Follow(ProjectItems.Item item, Ancilla actor)
    {
        if (actor == null || item.Parts?.Flair is not { Impact: not ItemBurst.None }) return;
        CheckMap();
        if (Shots.Count < 24) Shots.Add(new Shot { Item = item, Actor = actor, X = actor.X + 8, Y = actor.Y + 8 });
    }

    internal static void Clear() { Bursts.Clear(); Shots.Clear(); _map = null; }
    internal static void AfterFrame()
    {
        if (Bursts.Count == 0 && Shots.Count == 0 || Game.Memory.main_module_index is 0x0e or 0x0f) return;
        if (!Game.World.IsPlaying || Game.Memory.submodule_index != 0) { Clear(); return; }
        CheckMap();
        for (int i = Shots.Count - 1; i >= 0; i--)
        {
            var s = Shots[i];
            if (s.Actor.Exists) { s.X = s.Actor.X + 8; s.Y = s.Actor.Y + 8; continue; }
            Shots.RemoveAt(i);
            Emit(s.Item, s.Item.Parts.Flair.Impact, s.X, s.Y);
        }
        for (int i = Bursts.Count - 1; i >= 0; i--)
        {
            var b = Bursts[i];
            b.Flair.Draw(b.Shape, b.Age, b.X, b.Y, (x, y, xx, yy, width, color, opacity) =>
            {
                double dx = xx - x, dy = yy - y;
                Game.Graphics.DrawWorld(Pixel, 0, x, y - 0.5, new PictureStyle { PivotX = 0, PivotY = 0.5,
                    ScaleX = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), ScaleY = width, Angle = Math.Atan2(dy, dx) * 180 / Math.PI,
                    Tint = b.Palette?.Map(color) ?? color, Opacity = opacity, Priority = 3, InFront = true });
            });
            if (++b.Age >= b.Flair.Frames) Bursts.RemoveAt(i);
        }
    }
}
