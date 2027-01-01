using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--uisize</c>: the interface's size (View > Interface size): the window at 100, 150 and 200 % (uisize_*.png), the map's own
/// pixels unchanged, a click of the mouse on the map's right tile, the lists, the tour, the windows opened then, all as big; kept
/// in the settings; back at 100 % the very same picture.
/// </summary>
internal static partial class SelfTest
{
    private static void UiSizes(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0;
        void Check(string what, bool good, string detail = "")
        {
            if (good) ok++; else failed++;
            Log($"uisize: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        string P(string name) => Path.Combine(folder, "uisize_" + name + ".png");
        string game = Path.Combine(folder, "gamesize");   // (the player's own settings never touched)
        Directory.CreateDirectory(game);
        MainWindow.GameFolderOverride = game;

        Pump(w.GoToMap(MapKind.Area, 0x2c)); Settle(30);
        w.SetZoom(2); Settle();
        var size = new Size(w.Width, w.Height);
        Snap(w, P("100")); Snap(w, P("100"));
        foreach (int percent in new[] { 100, 125, 150, 200 })
        {
            double s = percent / 100.0;
            w.SetInterfaceSize(percent); Settle(20);
            Snap(w, P(percent.ToString()));
            var body = UiSize.BodyOf(w)?.Child;
            Check($"{percent} %: the window as it was, its content laid out in less room", w.Width == Math.Max(size.Width, 900 * s) && Math.Abs(body.Bounds.Width - w.Width / s) < 1, $"{w.Width:0} wide, laid out in {body?.Bounds.Width:0}");
            // the map: the same pixels of the screen
            var a = w.MapGrid.TranslatePoint(w.MapGrid.PointOf(new PixelPoint(10, 10)), w) ?? default;
            var b = w.MapGrid.TranslatePoint(w.MapGrid.PointOf(new PixelPoint(11, 10)), w) ?? default;
            Check($"{percent} %: the map keeps its zoom", Math.Abs(b.X - a.X - 32) < 0.01 && Math.Abs(w.MapScale - 2) < 1e-6, $"a tile {b.X - a.X:0.##} pixels, zoom {w.MapScale}×");
            // the mouse on the window: the map's tile under it
            PixelPoint? seen = null;
            void Seen(PixelPoint? c) => seen = c;
            w.MapGrid.HoverChanged += Seen;
            // (a tile in the middle of what is seen of the map, whatever the panels around it leave)
            var around = w.MapGrid.FindAncestorOfType<ScrollViewer>();
            var middle = around.TranslatePoint(new Point(around.Viewport.Width / 2, around.Viewport.Height / 2), w.MapGrid) ?? default;
            double tile = w.MapGrid.PointOf(new PixelPoint(1, 0)).X - w.MapGrid.PointOf(default).X;
            var aim = new PixelPoint((int)(middle.X / tile), (int)(middle.Y / tile));
            var t = w.MapGrid.TranslatePoint(w.MapGrid.PointOf(aim), w) ?? default;
            // HoverChanged fires only when the tile changes. Enter from an adjacent tile
            // even when resizing leaves the pointer over the previous target.
            w.MouseMove(new Point(t.X - 32, t.Y)); Settle(2); w.MouseMove(t); Settle(4);
            w.MapGrid.HoverChanged -= Seen;
            Check($"{percent} %: the mouse on the right tile", seen == aim, $"{seen}, aimed {aim}");
            // the hand (the middle button) moves the map as far as the mouse
            var from = w.MapGrid.TranslatePoint(default, w) ?? default;
            w.MouseDown(t, MouseButton.Middle); w.MouseMove(new Point(t.X - 40, t.Y - 30)); w.MouseUp(new Point(t.X - 40, t.Y - 30), MouseButton.Middle); Settle(4);
            var to = w.MapGrid.TranslatePoint(default, w) ?? default;
            bool AtItsEnd() => w.MapGrid.FindAncestorOfType<ScrollViewer>() is { } v && v.Offset.X >= v.Extent.Width - v.Viewport.Width - 1;   // (a map that all but fits)
            Check($"{percent} %: the hand moves the map as far as the mouse", (Math.Abs(from.X - to.X - 40) < 2 || to.X >= from.X - 40 && AtItsEnd()) && Math.Abs(from.Y - to.Y - 30) < 2, $"{from.X - to.X:0.#},{from.Y - to.Y:0.#}");
            w.TestShowTab(2); Settle(4);
            w.StartTour(); Settle(8);
            var bub = w.TestTourBubble();
            Check($"{percent} %: the tour's bubble inside", bub.X >= 0 && bub.Y >= 0 && bub.Right <= body.Bounds.Width + 1 && bub.Bottom <= body.Bounds.Height + 1, $"{bub.X:0},{bub.Y:0} {bub.Width:0}x{bub.Height:0}");
            if (percent == 150) Snap(w, P("150_tour"));
            w.EndTour(); Settle();
            w.ShowKeys(); Settle(12);
            var keys = w.KeysWindow;
            double wide = EditorLook.Classic ? 600 : 618;   // (its frame round it)
            Check($"{percent} %: a window opened then, as big", Math.Abs(keys.Width - wide * s) < 2 && Math.Abs(UiSize.BodyOf(keys).Child.Bounds.Width - wide) < 2, $"{keys.Width:0} x {keys.Height:0}");
            if (percent == 150) Snap(keys, P("150_keys"));
            keys.Close(); Settle(4);
            w.TestKey(Avalonia.Input.Key.S); Settle(5);
            var pane = w.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "MapInspector");
            var paneAt = pane?.TranslatePoint(default, w) ?? default;
            Check($"{percent} %: inspector leaves map space and fits", pane?.IsEffectivelyVisible == true &&
                paneAt.X / s > 500 && paneAt.X + pane.Bounds.Width * s <= w.Bounds.Width + 1, $"{paneAt.X},{pane?.Bounds.Width}");
            if (percent == 200) Snap(w, P("200_inspect"));
            w.TestKey(Avalonia.Input.Key.F4); w.TestKey(Avalonia.Input.Key.B); Settle(5);
        }
        w.SetInterfaceSize(150); Settle(12);
        w.TestDatabaseWindow = d => { d.Show(w); Settle(60); Snap(d, P("150_database")); d.Close(); Settle(4); };
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        // a list, a menu and its own menu: as big as the window
        void Bigger(string what, Popup pop, string picture)
        {
            var child = pop?.Child;
            var root = child == null ? null : TopLevel.GetTopLevel(child);
            var m = child == null || root == null ? null : child.TransformToVisual(root);
            Check($"{what}: as big as its window", m is { } x && Math.Abs(x.M11 - 1.5) < 0.01, $"{m?.M11:0.##}, in a {root?.GetType().Name} {root?.Bounds.Width:0} x {root?.Bounds.Height:0}");
            if (root is PopupRoot r) { for (int i = 0; i < 5; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); } if (r.CaptureRenderedFrame() is { } f) SavePng(f, P(picture)); }
        }
        w.TestPropertiesWindow = d =>
        {
            d.Show(w); Settle(20);
            Snap(d, P("150_properties"));
            var box = d.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(c => c.IsEffectivelyVisible && c.ItemCount > 1);
            if (box != null)
            {
                box.IsDropDownOpen = true; Settle(10);
                Bigger("a list opened", box.GetVisualDescendants().OfType<Popup>().FirstOrDefault(), "150_list");
                box.IsDropDownOpen = false; Settle(4);
            }
            else Check("a list opened", false, "none in the map's properties");
            d.Close(); Settle(4);
        };
        Pump(w.EditProperties()); Settle();
        w.TestPropertiesWindow = null;
        var view = w.GetVisualDescendants().OfType<MenuItem>().First(i => i.Header as string == "_View");
        view.IsSubMenuOpen = true; Settle(10);
        Bigger("a menu", view.GetVisualDescendants().OfType<Popup>().FirstOrDefault(), "150_menu");
        var sizes = view.Items.OfType<MenuItem>().First(i => i.Header as string == "Interface size");
        sizes.IsSubMenuOpen = true; Settle(10);
        Bigger("a menu in the menu", sizes.GetVisualDescendants().OfType<Popup>().FirstOrDefault(), "150_sizes");
        Log("uisize: offered: " + string.Join(", ", sizes.Items.OfType<MenuItem>().Where(i => i.IsVisible).Select(i => i.Header + (i.IsChecked ? " (on)" : ""))));
        sizes.IsSubMenuOpen = false; view.IsSubMenuOpen = false; Settle(6);
        Check("kept in the settings", File.ReadAllText(Path.Combine(game, "LauncherData", "editor-settings.json")).Contains("\"InterfaceSize\":150"));
        w.SetInterfaceSize(100); w.Width = size.Width; w.Height = size.Height; Settle(20);
        w.TestShowTab(0); w.SetZoom(2); Settle(12);
        Snap(w, P("100_again"));
        Check("back at 100 %: nothing drawn bigger", UiSize.BodyOf(w).LayoutTransform == null && Math.Abs(UiSize.BodyOf(w).Child.Bounds.Width - w.Width) < 1);
        Log($"uisize: {ok} OK, {failed} FAILED");
    }
}
