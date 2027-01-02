using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    // --brushes --ground-color: paths, lakes and cliffs on sand, dead grass and dirt, with their grass in the ground's colour.
    private static void GroundColorTest(MainWindow w, string folder, Action<string> log)
    {
        int failed = 0;
        void Check(bool ok, string label) { log((ok ? "PASS " : "FAIL ") + label); if (!ok) failed++; }

        void Box(MainWindow.ShapeWindow d, int x, int y, int u, int v)
        {
            d.Shape.SelectedIndex = 1;
            d.CanvasMap.TestPress(new(x, y), false);
            d.CanvasMap.TestDrag(new(u, v));
            d.CanvasMap.TestRelease(new(u, v));
            Pump(d.Pending);
        }
        // One stroke: what it lays, and the words of each tile.
        (Dictionary<PixelPoint, int> Tiles, Dictionary<PixelPoint, ushort[]> Words, int New) Draw(string style, string label, bool match, bool apply, Action<MainWindow.ShapeWindow> act)
        {
            var edit = w.ShapePaint(style);
            Pump(Task.Delay(40));
            var d = w.Shapes;
            Pump(d.Pending);
            d._instant.IsChecked = false;
            Check(d.MatchGround.IsVisible, $"{label}: the option is offered");
            d.MatchGround.IsChecked = match;
            act(d);
            int made = d.NewTiles.Count, count = w.TilesModel.Count;
            var tiles = d.Output.ToDictionary(k => k.Key, k => k.Value.Tile);
            var words = tiles.ToDictionary(k => k.Key, k => k.Value < 0 || k.Value >= count + made ? new ushort[4] : k.Value >= count ? d.NewTiles[k.Value - count] : Enumerable.Range(0, 4).Select(q => w.TilesModel.Square(k.Value, q)).ToArray());
            SavePng(d.CanvasMap.Bitmap, Path.Combine(folder, label.Replace(' ', '-') + ".png"));
            if (apply && d.ApplyButton.IsEnabled)
            {
                d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(edit); Pump(Task.Delay(60));
            }
            else { d.Close(); Pump(edit); }
            return (tiles, words, made);
        }
        static bool Green(ushort[] words) => words.Any(t => (t >> 10 & 7) == 2);
        static bool Picture(ushort[] a, ushort[] b) => a.Zip(b).All(p => ((p.First ^ p.Second) & ~0x1c00) == 0);
        bool Equal(int[,] a) => a.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>());

        foreach (string mode in new[] { "", " native+", " expanded" })
        {
            bool native = mode != " expanded", strict = mode == "";
            w.SetAuthoringStyle(native, mode == " native+");
            foreach (var (area, name) in new[] { (0x30, "sand"), (0x1e, "dead grass"), (0x3a, "dirt"), (0x5e, "dark world") })
            {
                if (mode == " native+" && area != 0x30) continue;
                int id = w.MakeField(name + mode, 0, 32, 30, area);
                Pump(w.Open(Find(w.Maps, MapKind.Field, id)));
                Pump(Task.Delay(100));
                var bare = (int[,])w.OpenTiles.Clone();
                foreach (var style in new[] { "Lake", "Cliff", "Dirt path" })
                {
                    string of = $"{style} on {name}{mode}";
                    void Two(MainWindow.ShapeWindow d) { Box(d, 3, 3, 12, 9); Box(d, 8, 8, 19, 14); }
                    var plain = Draw(style, of + " as it was", false, false, Two);
                    if (strict) Check(plain.New == 0, of + ": only the game's tiles with the option off");
                    var made = Draw(style, of, true, false, Two);
                    var green = made.Words.Where(k => Green(k.Value) && made.Tiles[k.Key] != bare[k.Key.Y, k.Key.X]).ToArray();
                    Check(made.Tiles.Count > 0 && green.Length == 0, $"{of}: no green grass is left ({made.Tiles.Count} tiles, {green.Length} green, {made.New} new, {w.TilesModel.Count} before)");
                    int other = made.Tiles.Count(k => !plain.Words.TryGetValue(k.Key, out var was) || !Picture(made.Words[k.Key], was) && !(was.All(t => t == 0x08aa) && k.Value == bare[k.Key.Y, k.Key.X]));
                    Check(made.Tiles.Count == plain.Tiles.Count && other == 0, $"{of}: the same pieces, only their colours differ ({other} others)");
                    if (native == (style == "Dirt path")) continue;

                    Draw(style, of + " first", true, true, d => Box(d, 3, 3, 12, 9));
                    var one = (int[,])w.OpenTiles.Clone();
                    int count = w.TilesModel.Count;
                    Draw(style, of + " larger", true, true, d => Box(d, 8, 8, 19, 14));
                    Check(made.Tiles.Keys.All(p => w.OpenTiles[p.Y, p.X] == bare[p.Y, p.X] || w.OpenTiles[p.Y, p.X] >= w.TilesModel.Count || Enumerable.Range(0, 4).All(q => (w.TilesModel.Square(w.OpenTiles[p.Y, p.X], q) >> 10 & 7) != 2)), of + ": made larger, still no green");
                    var two = (int[,])w.OpenTiles.Clone();
                    Check(w.Save(), of + ": saved");
                    Pump(w.Open(w.OpenNode)); Pump(Task.Delay(60));
                    Check(Equal(two), of + ": the same after it is opened again");
                    var again = Draw(style, of + " again", true, false, d => Box(d, 8, 8, 19, 14));
                    Check(again.New == 0 && again.Tiles.All(k => k.Value == two[k.Key.Y, k.Key.X]), $"{of}: the same stroke again changes nothing ({again.New} new tiles, {again.Tiles.Count(k => k.Value != two[k.Key.Y, k.Key.X])} others)");
                    Pump(w.UndoStep(true));
                    Check(Equal(one), of + ": undo gives the first one back");
                    Pump(w.UndoStep(true));
                    Check(Equal(bare), of + ": and then the bare ground");
                }
            }
        }

        w.SetAuthoringStyle(false);
        // What was painted green is matched with "Refine all saved shapes", and turned back the same way.
        int field = w.MakeField("Refine", 0, 32, 30, 0x30);
        Pump(w.Open(Find(w.Maps, MapKind.Field, field))); Pump(Task.Delay(100));
        Draw("Cliff", "Refine green", false, true, d => Box(d, 4, 4, 16, 12));
        var before = (int[,])w.OpenTiles.Clone();
        var refined = Draw("Cliff", "Refine matched", true, true, d => { d.Refine.IsChecked = true; Pump(d.Pending); });
        Check(refined.Tiles.Count > 20 && refined.Words.All(k => !Green(k.Value)), $"Refine gives a finished cliff the ground's colour ({refined.Tiles.Count} tiles)");
        Draw("Cliff", "Refine back", false, true, d => { d.Refine.IsChecked = true; Pump(d.Pending); });
        Check(Equal(before), "Refine with the option off gives the green one back");
        if (failed > 0) throw new Exception(failed + " ground colour checks failed");
    }
}
