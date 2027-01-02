using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    // --brushes --native-banks: lakes, cliffs and paths of the game's own tiles, drawn with the mouse on new maps. Each pair
    // of tiles that stands side by side in a bank must stand side by side somewhere in the game.
    private static void NativeBanksTest(MainWindow w, string folder, Action<string> log)
    {
        int failed = 0;
        void Check(bool ok, string label) { log((ok ? "PASS " : "FAIL ") + label); if (!ok) failed++; }
        w.SetAuthoringStyle(true);
        Check(w.VanillaOnly, "Native mode enabled");

        var joins = new HashSet<(int, int, int)>();
        Pump(GameEngine.Run(() =>
        {
            for (int a = 0; a < 0x80; a++)
            {
                var map = GameEngine.AreaMap(a);
                for (int y = 0; y < map.GetLength(0); y++)
                    for (int x = 0; x < map.GetLength(1); x++)
                    {
                        if (x + 1 < map.GetLength(1)) joins.Add((map[y, x], map[y, x + 1], 0));
                        if (y + 1 < map.GetLength(0)) joins.Add((map[y, x], map[y + 1, x], 1));
                    }
            }
            return true;
        }));

        // (two edges that look just as two in the game do are the same join)
        var looks = new Dictionary<int, string[]>();
        HashSet<(string, string, int)> alike = null;
        void Look(int area) => Pump(GameEngine.Run(() =>
        {
            looks.Clear();
            foreach (var (a, b, _) in joins)
                foreach (int t in new[] { a, b })
                {
                    if (!NativeTiles.OfBank(t) || looks.ContainsKey(t)) continue;
                    var px = Game.Graphics.TilePixels((AreaId)area, t, false);
                    looks[t] = new[] { Edge(px, 15, 16), Edge(px, 240, 1), Edge(px, 0, 16), Edge(px, 0, 1) };
                }
            alike = joins.Where(j => looks.ContainsKey(j.Item1) && looks.ContainsKey(j.Item2)).Select(j => (looks[j.Item1][j.Item3], looks[j.Item2][j.Item3 + 2], j.Item3)).ToHashSet();
            return true;
        }));
        static string Edge(uint[] px, int from, int step) => string.Join(",", Enumerable.Range(0, 16).Select(i => px[from + i * step]));
        bool Known(int a, int b, int side) => joins.Contains((a, b, side)) || alike.Contains((looks[a][side], looks[b][side + 2], side)) ||
            looks[a][side] == looks[b][side + 2] && looks[a][side].Split(',').Distinct().Count() == 1;

        void Box(MainWindow.ShapeWindow d, int shape, int x, int y, int u, int v)
        {
            d.Shape.SelectedIndex = shape;
            if (shape == 0) d._size.Value = 1;
            d.CanvasMap.TestPress(new(x, y), false);
            int steps = shape == 0 ? Math.Max(Math.Abs(u - x), Math.Abs(v - y)) : 1;
            for (int i = 1; i <= steps; i++) d.CanvasMap.TestDrag(new(x + (u - x) * i / steps, y + (v - y) * i / steps));
            d.CanvasMap.TestRelease(new(u, v));
            Pump(d.Pending);
        }
        int Unknown(MainWindow.ShapeWindow d)
        {
            int n = 0;
            foreach (var (p, m) in d.Output)
                foreach (int side in new[] { 0, 1 })
                    if (m.Terrain is "auto:lake" or "auto:cliff" && d.Output.TryGetValue(new(p.X + 1 - side, p.Y + side), out var o) &&
                        o.Terrain == m.Terrain && NativeTiles.OfBank(m.Tile) && NativeTiles.OfBank(o.Tile) && !Known(m.Tile, o.Tile, side)) n++;
            return n;
        }
        // One brush: what it lays, and how long it takes.
        Dictionary<PixelPoint, int> Draw(string style, string label, Action<MainWindow.ShapeWindow> act, bool apply = false, bool over = false)
        {
            var edit = w.ShapePaint(style);
            Pump(Task.Delay(40));
            var d = w.Shapes;
            Pump(d.Pending);
            Check(d.Style == style, $"{label}: {style} is offered");
            d._instant.IsChecked = false;
            if (over) d._protect.IsChecked = false;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            act(d);
            long ms = clock.ElapsedMilliseconds;
            int unknown = Unknown(d);
            Check(d.Output.Count > 0 && d.NativeSeamsAfter == 0 && unknown == 0, $"{label}: {d.Output.Count} tiles, {d.NativeSeamsAfter} gaps, {unknown} joins the game does not have ({ms} ms){(d.Output.Count==0?" "+d._count.Text:"")}");
            Check(d.NewTiles.Count == 0 && d.Output.Values.All(m => m.Tile >= 0 && m.Tile < w.TilesModel.GameCount), $"{label}: only the game's tiles");
            SavePng(d.CanvasMap.Bitmap, Path.Combine(folder, label.Replace(' ', '-').Replace(",", "") + ".png"));
            var r = d.Output.ToDictionary(k => k.Key, k => k.Value.Tile);
            if (apply && d.ApplyButton.IsEnabled)
            {
                d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(edit); Pump(Task.Delay(60));
            }
            else { d.Close(); Pump(edit); }
            return r;
        }
        void Map(string name, int area)
        {
            int id = w.MakeField(name, 0, 32, 30, area);
            Pump(w.Open(Find(w.Maps, MapKind.Field, id)));
            Pump(Task.Delay(100));
            Look(area);
        }
        static bool Same(Dictionary<PixelPoint, int> a, Dictionary<PixelPoint, int> b) => a.Count == b.Count && a.All(k => b.TryGetValue(k.Key, out int t) && t == k.Value);

        // (the first map of a project gets the player's start)
        Map("Start", 0x2c);
        foreach (var (area, world, styles) in new[] { (0x2c, "light", new[] { "Lake", "Cliff" }), (0x58, "dark", new[] { "Lake", "Cliff" }), (0x03, "mountain", new[] { "Cliff" }) })
        {
            Map("Banks " + world, area);
            foreach (var style in styles)
            {
                string of = $"{style} {world}";
                var first = Draw(style, of + " stepped", d => { Box(d, 1, 3, 3, 12, 9); Box(d, 1, 8, 8, 19, 14); });
                var again = Draw(style, of + " stepped again", d => { Box(d, 1, 3, 3, 12, 9); Box(d, 1, 8, 8, 19, 14); });
                Check(Same(first, again), of + ": the same stroke gives the same bank");
                Draw(style, of + " ellipse", d => Box(d, 2, 2, 2, 20, 13));
                Draw(style, of + " cross", d => { Box(d, 1, 2, 6, 20, 8); Box(d, 1, 10, 1, 12, 14); });
                Draw(style, of + " thin line", d => Box(d, 0, 4, 4, 15, 12));
                Draw(style, of + " at the corner", d => Box(d, 1, 0, 0, 9, 8));
                Draw(style, of + " across the map", d => Box(d, 1, 0, 10, 31, 17));
            }
            Draw("Dirt path", "Path " + world, d => { Box(d, 0, 2, 5, 14, 5); Box(d, 0, 14, 5, 6, 13); });
        }

        foreach (var style in new[] { "Lake", "Cliff" })
        {
            Map("Edit " + style, 0x2c);
            Draw(style, style + " to edit", d => Box(d, 1, 4, 4, 18, 13), true);
            var one = (int[,])w.OpenTiles.Clone();
            Draw(style, style + " made larger", d => Box(d, 1, 15, 10, 25, 20), true);
            var two = (int[,])w.OpenTiles.Clone();
            Check(w.Save(), style + ": saved");
            Pump(w.Open(w.OpenNode)); Pump(Task.Delay(60));
            Check(two.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()), style + ": the same after it is opened again");
            Draw("Dirt path", style + " with a path across", d => Box(d, 1, 9, 1, 11, 17), true, true);
            Draw(style == "Lake" ? "Cliff" : "Lake", style + " with another bank over it", d => Box(d, 1, 19, 12, 29, 24), false, true);
            Pump(w.UndoStep(true)); Pump(w.UndoStep(true));
            Check(one.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()), style + ": undo gives the first one back");
            Draw("Local ground", style + " with ground over half of it", d => Box(d, 1, 1, 1, 10, 20), true, true);
            Draw("Local ground", style + " with ground over all of it", d => Box(d, 1, 1, 1, 24, 20), true, true);
            Check(!w.OpenTiles.Cast<int>().Any(NativeTiles.OfBank), style + ": nothing of it is left");
        }

        foreach (int area in new[] { 0x03, 0x05, 0x43 })
        {
            Map("Trees " + area.ToString("x"), area);
            var edit = w.ShapePaint("Cliff"); Pump(Task.Delay(40)); Pump(w.Shapes.Pending);
            var offered = w.Shapes.Material.ItemsSource.Cast<string>().ToArray();
            Check(!offered.Contains("Grove") && !offered.Contains("Lake"), $"Mountain {area:x}: no trees and no lake, its graphics have none");
            w.Shapes.Close(); Pump(edit);
        }
        if (failed > 0) throw new Exception(failed + " native bank checks failed");
    }
}
