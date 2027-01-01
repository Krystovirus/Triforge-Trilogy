using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// The right click's menus really opened, at 100, 150 and 200 %: each one whole in its window, no letter cut off (pokecraft38's
/// report: the map's own was, on both sides). <c>--menus</c> with the other tests, where menus are drawn in the window;
/// <c>--menucheck &lt;folder&gt; --assets &lt;dat&gt;</c>: the editor as the players have it, with the system's own windows (to be
/// started on the hidden desktop: tools/run-hidden.ps1). menus.txt, menu_*.png.
/// </summary>
internal static partial class SelfTest
{
    private static void Menus(MainWindow w, string folder, Action<string> Log) => Pump(MenusOf(w, folder, Log));

    /// <summary>The game data copied, so that nothing of the player's is touched, and the editor told that it is a test.</summary>
    internal static GameDataChoice MenuCheckData(string folder, string assets)
    {
        MainWindow.SelfTesting = true;
        MainWindow.GameFolderOverride = Path.Combine(folder, "game");
        Directory.CreateDirectory(MainWindow.GameFolderOverride);
        string dir = Path.Combine(folder, "roms", "TEST");
        Directory.CreateDirectory(dir);
        File.Copy(assets, Path.Combine(dir, "zelda3_assets.dat"), true);
        return new GameDataChoice("Test", "TEST", Path.Combine(dir, "zelda3_assets.dat"));
    }

    internal static async Task MenuCheck(MainWindow w, string folder)
    {
        var said = new List<string>();
        try
        {
            await Task.Delay(1500);
            await MenusOf(w, folder, said.Add);
        }
        catch (Exception e) { said.Add("menus: ERROR " + e); }
        File.WriteAllLines(Path.Combine(folder, "menus.txt"), said);
        Environment.Exit(0);
    }

    private static async Task MenusOf(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0;
        async Task Look(string name, MenuBase menu)
        {
            await Task.Delay(250);
            bool whole = false;
            string detail = menu == null ? "no menu" : "not opened";
            // the window that holds it: the system's own, or a part of the editor's (where the system has none)
            var host = menu?.GetVisualAncestors().OfType<Control>().FirstOrDefault(a => a is PopupRoot or OverlayPopupHost);
            if (host != null)
            {
                Rect In(Visual v, Size s) => new Rect(s).TransformToAABB(v.TransformToVisual(host) ?? Matrix.Identity);
                var room = host is PopupRoot p ? p.ClientSize : host.Bounds.Size;
                var box = In(menu, menu.Bounds.Size);
                var texts = menu.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Bounds.Width > 0).Select(t => In(t, t.Bounds.Size)).ToList();
                double left = texts.Min(t => t.X), right = texts.Max(t => t.Right);
                whole = box.X >= -0.5 && box.Right <= room.Width + 1 && box.Bottom <= room.Height + 1 && left > 0 && right < room.Width;
                detail = $"from {box.X:0} to {box.Right:0}, texts from {left:0} to {right:0}, down to {box.Bottom:0.#}, its window {room.Width:0.#} x {room.Height:0.#} ({host.GetType().Name})";
                using var picture = new RenderTargetBitmap(new PixelSize(Math.Max(1, (int)room.Width), Math.Max(1, (int)room.Height)));
                picture.Render(host);
                picture.Save(Path.Combine(folder, $"menu_{name}.png"));
            }
            if (whole) ok++; else failed++;
            Log($"menus: {(whole ? "OK" : "FAILED")} {name}: {detail}");
            // the menu in it, "Quick event"
            if (menu?.Items.OfType<MenuItem>().FirstOrDefault(i => i.Items.Count > 0) is { } more)
            {
                more.IsSubMenuOpen = true;
                await Task.Delay(250);
                var inside = more.GetVisualDescendants().OfType<Popup>().FirstOrDefault()?.Child;
                if (inside != null && TopLevel.GetTopLevel(inside) is PopupRoot sub)
                {
                    bool all = inside.DesiredSize.Width * UiSize.Scale <= sub.ClientSize.Width + 1;
                    if (all) ok++; else failed++;
                    Log($"menus: {(all ? "OK" : "FAILED")} {name}, its {more.Header}: {inside.DesiredSize.Width * UiSize.Scale:0.#} in {sub.ClientSize.Width:0.#}");
                }
            }
            menu?.Close();
            await Task.Delay(80);
        }

        MainWindow.Filming = true;
        await w.GoToMap(MapKind.Area, 0x2c);
        await Task.Delay(500);
        w.TestShowTab(2);
        foreach (int percent in new[] { 100, 150, 200 })
        {
            w.SetInterfaceSize(percent);
            await Task.Delay(300);
            w.TestMapMenu(new PixelPoint(10, 10));
            await Look($"map_{percent}", w.FilmMenu);
            w.TestTreeMenu(w.TreeRows[0]);
            await Look($"tree_{percent}", w.FilmMenu);
            // an event's list of commands: its menu is one that the system opens, all of its lines with a shortcut
            EventWindow shown = null;
            w.TestEventWindow = win => { win.Show(); win.ShowTab(1); shown = win; };
            _ = w.TestNewEvent(() => w.TestNewScript(12, 20));
            for (int i = 0; i < 40 && shown == null; i++) await Task.Delay(50);
            w.TestEventWindow = null;
            await Task.Delay(300);
            var list = shown?.GetVisualDescendants().OfType<ListBox>().FirstOrDefault(l => l.ContextMenu != null);
            list?.ContextMenu.Open(list);
            await Look($"commands_{percent}", list?.ContextMenu);
            shown?.Close();
        }
        w.SetInterfaceSize(100);
        MainWindow.Filming = false;
        Log($"menus: {ok} OK, {failed} FAILED");
    }
}
