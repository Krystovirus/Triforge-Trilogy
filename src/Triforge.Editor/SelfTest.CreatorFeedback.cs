using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void CreatorFeedbackTest(MainWindow source, string folder, string assets, Action<string> log)
    {
        int checks = 0;
        void Check(bool ok, string message)
        { log((ok ? "PASS " : "FAIL ") + message); if (!ok) throw new InvalidOperationException(message); checks++; }
        void Done(Task task) { Pump(task); if (!task.IsCompletedSuccessfully) throw new InvalidOperationException("Incomplete command", task.Exception); }
        void Settle() => Pump(Task.Delay(250));
        void Open(MainWindow w, MapKind kind, int id)
        { Done(w.Open(FindNode(w, kind, id))); w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Select); Settle(); }
        void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        bool Same(int[,] a, int[,] b) => a.Cast<int>().SequenceEqual(b.Cast<int>());

        Open(source, MapKind.Area, 3);
        var rectangle = new PixelRect(4, 4, 16, 16);
        source.TestChooseTiles(rectangle);
        var original = (int[,])source.OpenTiles.Clone();
        var art = original.Cast<int>().Distinct().ToDictionary(t => t, t => source.OpenPicture.TilePictures[t].ToArray());
        string clipboard = null;
        source.TestClipboardWrite = s => { clipboard = s; return Task.CompletedTask; };
        Done(source.CopySelectionToClipboard());
        string native = clipboard;
        Check(native != null && native.Contains("Appearance") && !native.Contains("Bgra") && !native.Contains(assets), "native clipboard carries references and fingerprints, no images or paths");

        string targetFolder = Path.Combine(folder, "receiver"); Directory.CreateDirectory(targetFolder);
        string targetAssets = Path.Combine(targetFolder, "zelda3_assets.dat"); File.Copy(assets, targetAssets);
        string tables = Path.ChangeExtension(assets, ".tables"); if (File.Exists(tables)) File.Copy(tables, Path.ChangeExtension(targetAssets, ".tables"));
        var blank = new WorldBook { Kind = ProjectKind.Empty, Name = "Clipboard receiver" };
        blank.AddMap("Lake palette · copied mountain tiles", 0, 64, 64, 0x35, 52);
        blank.WriteBeside(targetAssets);
        var target = new MainWindow(new GameDataChoice("Creator feedback · receiver", "", targetAssets)) { Width = 1280, Height = 800 };
        target.Show(); Done(target.Ready); Open(target, MapKind.Field, 1);
        target.TestClipboardRead = () => Task.FromResult(clipboard);
        var empty = (int[,])target.OpenTiles.Clone(); int journal = target.JournalAt;
        Done(target.PasteSelectionFromClipboard(new(4, 4)));
        Check(target.JournalAt == journal + 1, "different project / blank target accepts native source references: " + target.ClipboardStatus);
        // Native VRAM rendering expands 5-bit channels by bit replication; the public image API scales by 255/31.
        // Compare the actual native color values (the expansions differ by at most one in an 8-bit channel).
        bool NativePixels(uint[] a, uint[] b) => a.Zip(b).All(p => (p.First & 0xfff8f8f8) == (p.Second & 0xfff8f8f8));
        bool Appearance(MainWindow w) => Enumerable.Range(0, 16).All(y => Enumerable.Range(0, 16).All(x =>
            NativePixels(w.OpenPicture.TilePictures[w.OpenTiles[y + 4, x + 4]], art[original[y + 4, x + 4]])));
        Check(Appearance(target), "all copied mountain pixels retain source bank and palette on a lake map");
        var pasted = (int[,])target.OpenTiles.Clone();
        Done(target.UndoStep(true)); Check(Same(empty, target.OpenTiles), "clipboard Undo restores the target");
        Done(target.UndoStep(false)); Check(Same(pasted, target.OpenTiles) && Appearance(target), "clipboard Redo preserves appearance");
        Check(target.Save(), "copied map saves");
        var saved = WorldBook.Beside(targetAssets);
        Check(saved.Map(1).Looks != null && saved.Map(1).GetTiles().SequenceEqual(pasted.Cast<int>()), "source look references survive disk storage");
        Snap(target, Path.Combine(folder, "copied-appearance.png"));

        // Native lower maps keep the real IDs in game data and source looks in reference-only project metadata.
        Open(source, MapKind.Area, 0x2c); source.TestClipboardRead = () => Task.FromResult(native);
        var nativeBefore = (int[,])source.OpenTiles.Clone(); journal = source.JournalAt;
        Done(source.PasteSelectionFromClipboard(new(4, 4)));
        Check(source.JournalAt == journal + 1 && Appearance(source), "native destination retains every source bank and palette");
        var nativePasted = (int[,])source.OpenTiles.Clone();
        Check(source.Save() && WorldBook.Beside(assets).AreaLook(0x2c)?.Tiles != null, "native appearance references save separately from raw map16 data");
        var nativeAgain = new MainWindow(new GameDataChoice("Native receiver reopened", "", assets));
        nativeAgain.Show(); Done(nativeAgain.Ready); Open(nativeAgain, MapKind.Area, 0x2c);
        Check(Same(nativePasted, nativeAgain.OpenTiles) && Appearance(nativeAgain), "fresh native editor preserves source appearances");
        var nativeRuntime = GameEngine.Run(() => WorldBook.Apply(assets) &&
            Game.World.Tiles.LookAt(null, (0x2c & 7) * 512 + 4 * 16, ((0x2c & 0x3f) >> 3) * 512 + 4 * 16) == (AreaId)3);
        Done(nativeRuntime); Check(nativeRuntime.Result, "runtime registers source looks on native overworld cells"); nativeAgain.Close();
        Done(source.UndoStep(true)); Check(Same(nativeBefore, source.OpenTiles) && source.World.AreaLook(0x2c) == null, "native paste Undo removes appearance overrides and restores raw tiles");
        Check(source.Save(), "native Undo saves");

        // Produce an expanded surface using the actual brush, then copy its recipes to the independent target.
        Open(source, MapKind.Field, 1); source.SetTool(PaintTool.Pencil); source.TestSetBrush(new[,] { { 52, 198 } });
        source.SetTool(PaintTool.Surface);
        source.MapGrid.TestPress(new(4, 4), false); source.MapGrid.TestDrag(new(10, 4)); source.MapGrid.TestRelease(new(10, 4)); Settle();
        Check(source.World.Tilesets?.Any(t => t.Surfaces?.Count > 0) == true, "expanded surface painting still creates portable recipes");
        source.TestChooseTiles(new(0, 0, 16, 12)); Done(source.CopySelectionToClipboard()); string surfaces = clipboard;
        var sourcePart = source.OpenTiles;
        var sourcePictures = sourcePart.Cast<int>().Distinct().ToDictionary(t => t, t => source.OpenPicture.TilePictures[t].ToArray());
        Done(target.PasteSelectionFromClipboard(new(24, 4)));
        Check(!target.ClipboardStatus.StartsWith("Cannot"), "portable surface clipboard accepted across projects: " + target.ClipboardStatus);
        Check(Enumerable.Range(0, 12).All(y => Enumerable.Range(0, 16).All(x => target.OpenPicture.TilePictures[target.OpenTiles[y + 4, x + 24]].SequenceEqual(sourcePictures[sourcePart[y, x]]))), "surface recipes retain every pixel after remapping destination tile IDs");
        var withExpanded = (int[,])target.OpenTiles.Clone();
        var tileSets = target.World.Tilesets.Count;
        Done(target.UndoStep(true)); Check(Same(pasted, target.OpenTiles) && (target.World.Tilesets?.Count ?? 0) < tileSets, "surface paste undo restores tiles and tileset attachment");
        Done(target.UndoStep(false)); Check(Same(withExpanded, target.OpenTiles), "surface paste redo restores recipe indices");

        target.SetAuthoringStyle(true);
        Check(target.VanillaOnly && Same(withExpanded, target.OpenTiles), "vanilla switch explicitly retains all existing expanded artwork");
        Check(!target.ToolEnabled(PaintTool.Surface), "expanded surface brush is disabled in vanilla mode");
        var brush = target.BrushTile;
        target.TestSetBrush(new[,] { { BookMap.OwnBase } });
        Check(target.BrushTile == brush, "expanded brush cannot be selected in vanilla mode");
        journal = target.JournalAt; clipboard = surfaces; Done(target.PasteSelectionFromClipboard(new(24, 24)));
        Check(target.JournalAt == journal && Same(withExpanded, target.OpenTiles), "vanilla mode rejects expanded paste atomically");
        clipboard = native; Done(target.PasteSelectionFromClipboard(new(4, 24)));
        Check(!target.ClipboardStatus.StartsWith("Cannot"), "vanilla mode accepts a native selection with source palette");
        Done(target.UndoStep(true)); Done(target.UndoStep(true));
        Check(!target.VanillaOnly && Same(withExpanded, target.OpenTiles), "undo style setting restores Expanded without converting art");
        Done(target.UndoStep(false)); Check(target.VanillaOnly, "redo style setting");
        Snap(target, Path.Combine(folder, "vanilla-retains-expanded.png"));

        // Native generator keeps its preview separate from the map and emits only original tile IDs.
        target.OpenGenerator(); Settle(); var draft = target.Shapes; Done(draft.Pending);
        Check(draft != null && draft.Style == "Native field" && draft.Output.Count > 0 && draft.ApplyButton.IsEnabled, "native generator opens a working preview");
        Check(Same(withExpanded, target.OpenTiles) && draft.NewTiles.Count == 0 && draft.Extra.Count == 0 &&
            draft.Output.Values.All(m => m.Tile >= 0 && m.Tile < target.TilesModel.GameCount), "native preview changes no data and synthesizes no artwork");
        Snap(target, Path.Combine(folder, "native-generator-preview.png"));
        target.TestKey(Avalonia.Input.Key.Enter); Done(target.PaintCommit); Settle();
        Check(target.Shapes == null && target.JournalAt == journal + 1, "native field applies as one undo step");
        Done(target.UndoStep(true)); Check(Same(withExpanded, target.OpenTiles), "native generation undo restores expanded and native tiles exactly");
        target.SetAuthoringStyle(false); Snap(target, Path.Combine(folder, "expanded-mode.png"));

        // Neighbor edges use the current arrangement and preserve the paint source look.
        int neighbor = target.CopyField(1); Settle(); target.PlaceMap(neighbor, 1, 3);
        Open(target, MapKind.Field, 1); target.TestBesideView(true); Settle();
        Check(target.BesideList.Any(s => s.Area == MainWindow.FieldBase + neighbor) && target.BesideStrips > 0, "project neighbor strips follow Move maps placement");
        target.TestSetBrush(new[,] { { BookMap.Keep(3, original[4, 4]) } }); target.SetTool(PaintTool.Pencil);
        var neighborBefore = (int[,])target.FieldTilesNow(neighbor).Clone();
        target.TestBesidePaint(MainWindow.FieldBase + neighbor, 64 * 16 + 1, 17); Settle();
        Check(target.FieldTilesNow(neighbor)[1, 0] == BookMap.Keep(3, original[4, 4]), "painting neighbor edge preserves source appearance");
        Done(target.UndoStep(true)); Check(Same(neighborBefore, target.FieldTilesNow(neighbor)), "neighbor edge stroke undo");
        Snap(target, Path.Combine(folder, "neighbor-edges.png"));

        target.TestSetBrush(new[,] { { 198, 198 } }); target.ShowOverview(); Done(target._overview.Pending);
        var overview = target._overview; overview.StampTiles.IsChecked = true; overview.TileScope.SelectedIndex = 1;
        var left = overview.View.World.Maps.Single(s => s.Id == 1); var right = overview.View.World.Maps.Single(s => s.Id == neighbor);
        int edge = (int)left.Box.Right; journal = target.JournalAt;
        Check(overview.BeginWorldTiles(new(edge - 1, 8), false), "world tile stroke begins"); overview.FinishWorldTiles(); Done(overview.TileCommit);
        Check(target.JournalAt == journal + 1 && BookMap.GameTile(target.FieldTilesNow(1)[8, 63]) == 198 && BookMap.GameTile(target.FieldTilesNow(neighbor)[8, 0]) == 198,
            "overview stamp crosses neighboring maps with one undo step");
        Snap(target, Path.Combine(folder, "world-stamp.png"));
        Done(overview.History(true)); Check(Same(withExpanded, target.FieldTilesNow(1)) && Same(neighborBefore, target.FieldTilesNow(neighbor)), "overview keyboard history restores both maps with one Undo");
        overview.MoveMaps.IsChecked = true; Done(overview.Pending);
        Check(overview.View.Moving && overview.StampTiles.IsChecked != true, "Move maps exits tile painting and keeps existing layout workflow");
        target.ShowEditor(); Open(target, MapKind.Field, 1);

        // Native library search is independent of the current map and retains source context.
        var libraryTask = target.OpenTileLibrary(); Settle(); Done(target.TileLibrary.Pending);
        var library = target.TileLibrary; library.Source.SelectedIndex = 4; library.Category.SelectedIndex = 2; library.Search.Text = "00C6";
        Done(library.Pending); Check(library.Shown.Count == 1 && library.Shown[0].Look == 3, "all-game library searches tile ID and source without leaving the map");
        Snap(library, Path.Combine(folder, "tile-library.png"));
        Done(library.Choose(library.Shown[0])); Done(libraryTask);
        Check(target.OpenNode.Id == 1 && target.BrushTile == BookMap.Keep(3, 198), "library chooses a source-preserving brush");

        foreach (var (wide, high) in new[] { (1280, 720), (1366, 768), (900, 600) })
        {
            target.Width = wide; target.Height = high; Settle();
            Snap(target, Path.Combine(folder, wide == 900 ? "narrow-window.png" : $"window-{wide}.png"));
            var seen = target.MapGrid.FindAncestorOfType<ScrollViewer>().Bounds;
            Check(seen.Height >= 130 && seen.Width >= 250, $"the map keeps its place in a window of {wide} x {high}: {seen.Width:0} x {seen.Height:0}");
        }
        Check(target.Save(), "final project saves"); target.Close();
        var reopened = new MainWindow(new GameDataChoice("Creator feedback · reopened", "", targetAssets)) { Width = 1200, Height = 800 };
        reopened.Show(); Done(reopened.Ready); Open(reopened, MapKind.Field, 1);
        Check(Same(withExpanded, reopened.OpenTiles) && Appearance(reopened), "fresh editor preserves copied appearances and expanded recipe artwork");
        var runtime = GameEngine.Run(() => WorldBook.Apply(targetAssets) && WorldBook.WorldOf(1) != null); Done(runtime);
        Check(runtime.Result, "runtime startup loads the saved mixed-source project");
        reopened.Close(); log($"Creator feedback: {checks} checks passed");
    }
}
