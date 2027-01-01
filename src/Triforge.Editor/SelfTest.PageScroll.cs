using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Controls;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    /// <summary>--pagescroll: a page of the database made again by a click on it stays where it was scrolled; another page starts at its top.</summary>
    private static void PageScroll(MainWindow w, string folder, Action<string> log)
    {
        void Check(string what, bool good, string detail = "") { log($"pagescroll: {(good ? "OK" : "FAILED")} {what} {detail}"); if (!good) throw new InvalidOperationException(what + " " + detail); }
        string png = Path.Combine(folder, "many-tiles.png");
        Png.Write(png, Enumerable.Range(0, 128 * 640).Select(i => 0xff000000u | (uint)(i * 2654435761L & 0xffffff)).ToArray(), 128, 640);
        int set = w.NewTileset(png, "Many tiles");
        var field = new Triforge.Modding.BookMap { Id = 1, Name = "Page scroll field", Width = 32, Height = 32, Look = 44, Tileset = set };
        field.SetTiles(new int[32 * 32]); w.World.Maps.Add(field);
        w.TestDatabaseWindow = win =>
        {
            win.Width = 1000; win.Height = 620; win.Show();
            void Settle() { Pump(Task.Delay(200)); win.UpdateLayout(); }
            ScrollViewer Page() => win.GetVisualDescendants().OfType<ScrollViewer>().OrderByDescending(s => s.Extent.Height).First();
            Settle();
            Check("the page is longer than the window", Page().Extent.Height > Page().Viewport.Height + 600, $"{Page().Extent.Height}");
            var before = Page(); before.Offset = new Vector(0, 500); Settle();
            var tile = win.GetVisualDescendants().OfType<Button>().Where(b => b.Content is Image).Skip(250).First();
            tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Check("a tile clicked: the page is another one, at the same place", Page() != before && Page().Offset.Y == 500, $"{Page().Offset.Y}");
            win.ShowCategory("Shops"); Settle(); win.ShowCategory("Tilesets"); Settle();
            Check("back from another page: at its top", Page().Offset.Y == 0, $"{Page().Offset.Y}");
            win.Close();
        };
        Pump(w.EditDatabase("Tilesets", -1));
        w.TestDatabaseWindow = null;
    }
}
