using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void SpriteSheetTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException("Sprite sheet: " + name); log($"PASS Sprite sheet {++count:00}: {name}"); }
        void Settle() { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(65)); }
        T Find<T>(Control root, string name) where T : Control => root.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        void Press(Control root, string name) { Find<Button>(root, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        const int width = 64, height = 48;
        var pixels = new uint[width * height];
        uint[] colors = { 0xff6655ee, 0xff66cc44, 0xffdd9955, 0xff33ccee, 0xffdd66cc, 0xffccaa22, 0xff5577ee, 0xffcc8855, 0xff77cc99, 0xffaa55aa, 0xff8888ee, 0xffeeaaaa };
        for (int row = 0; row < 3; row++) for (int col = 0; col < 4; col++)
            for (int y = 2; y < 14; y++) for (int x = 2; x < 14; x++)
                pixels[(row * 16 + y) * width + col * 16 + x] = y == 5 && x is 5 or 10 ? 0xff201020 : colors[row * 4 + col];
        string source = Path.Combine(folder, "enemy-sheet-source.png"); Png.Write(source, pixels, width, height);
        var sourceBytes = File.ReadAllBytes(source);
        var draft = new SpriteSheetImport(pixels, width, height, null);
        var cells = draft.Cells(16, 16, 0, 0, 0, 0);
        Check(cells.Count == 12 && cells[8] == new PixelRect(0, 32, 16, 16), "whole multi-row sheet exposes all complete frames");
        var spaced = draft.Cells(14, 14, 2, 2, 2, 2);
        Check(spaced.Count == 12 && spaced[5] == new PixelRect(18, 18, 14, 14), "offsets and gutters place the frame grid correctly");
        Check(draft.Cells(17, 17, 0, 0, 0, 0).Count == 6 && draft.Cells(16, 16, 64, 0, 0, 0).Count == 0, "partial edge frames and out-of-range grids are excluded");
        Check(draft.Add(new[] { cells[10], cells[0] }, "Walk", 10, null, true) == null, "selected frames import in chosen playback order");
        Check(draft.Look.Pictures.Count == 2 && draft.Look.Pictures[0][2 * 16 + 2] == colors[10] && draft.Look.Pictures[1][2 * 16 + 2] == colors[0], "only selected source rectangles become pictures");
        Check(draft.Look.Pictures.All(p => p[0] == 0) && draft.Look.Animations[0].Times.SequenceEqual(new[] { 10, 10 }), "transparency and frame duration survive extraction");
        Check(draft.Look.Otherwise == "Walk" && draft.Look.Shows.Count == 0, "all-pose assignment makes the animation visible without another binding step");
        string before = draft.Look.Key();
        Check(draft.Add(new[] { cells[1] }, "walk", 10, null, false) != null && draft.Look.Key() == before, "duplicate animation names reject without changing the draft");
        Check(draft.Add(new[] { new PixelRect(60, 40, 16, 16) }, "Bad", 10, null, false) != null && draft.Look.Key() == before, "invalid rectangles reject atomically");
        Check(draft.Add(new[] { new PixelRect(16, 0, 24, 20) }, "Attack", 5, new[] { "2:1", "3:1" }, false) == null, "irregular rectangles can become a second animation with specific pose bindings");
        Check(draft.Look.FrameWidth == 24 && draft.Look.FrameHeight == 20 && draft.Look.Pictures[0][2 * 24 + 2] == colors[10] && draft.Look.Shows["2:1"] == "Attack", "larger frames pad earlier art without moving its pixels or losing assignments");
        var separate = new SpriteSheetImport(pixels, width, height, draft.Look);
        Check(separate.Add(new[] { cells[7] }, "Extra", 8, null, false) == null && draft.Look.Animations.Count == 2 && separate.Look.Animations.Count == 3, "existing looks are cloned and remain unchanged until Apply");
        var quick = new SpriteSheetImportDialog("Quick enemy", source, pixels, width, height, null, Array.Empty<FramePicture>());
        quick.Window.Show(); Settle(); quick.Sheet.Picture.TestPress(new PixelPoint(3, 3)); quick.Sheet.Picture.TestRelease(); Settle();
        Check(quick.Window.TestOk() == null && quick.Draft.Added == 1 && quick.Draft.Look.Otherwise == "Walk", "Apply includes the current selection without requiring an extra Add animation click");

        if (w.SpritesModel == null) { w.TestDatabaseWindow = win => win.Accept(); Pump(w.EditDatabase()); w.TestDatabaseWindow = null; }
        var model = w.SpritesModel; var snapshot = model.Snapshot();
        var enemy = model.All.Single(e => e.Id == (int)EnemyId.Octorok);
        var originalLook = enemy.Look?.Clone(); enemy.Look = null;
        int health = enemy.Health, speed = enemy.Speed;
        try
        {
            w.TestDatabaseWindow = win =>
            {
                win.Show(); Settle(); win.ShowCategory("Enemies"); Pump(win.ChooseSprite(enemy)); win.TestDetailTab("Look"); Settle();
                Check(Find<Button>(win, "ImportEnemySpriteSheet").IsEffectivelyVisible, "native enemy Look offers whole-sheet import before making a custom look");
                win.TestSpriteSheetPath = source;
                win.TestSpriteSheetWindow = dialog =>
                {
                    dialog.Window.Show(); Settle();
                    Check(dialog.Window.TestOk() != null, "Apply requires an animation instead of silently creating an empty look");
                    dialog.Sheet.Picture.TestPress(new PixelPoint(3, 3)); dialog.Sheet.Picture.TestRelease(); Settle();
                    Press(dialog.Window, "SheetAddAnimation"); dialog.Window.TestCancel();
                };
                var task = win.ImportSpriteSheet(); Pump(task); Settle();
                Check(task.Result == null && enemy.Look == null, "Cancel discards both imported frames and animation assignments");
                int steps = win.UndoSteps;
                win.TestSpriteSheetWindow = dialog =>
                {
                    dialog.Window.Show(); Settle();
                    Find<ComboBox>(dialog.Window, "SheetZoom").SelectedIndex = 5;
                    var colorNote = Find<TextBlock>(dialog.Window, "SpriteSheetColorNote");
                    var noteBottom = colorNote.TranslatePoint(new Point(0, colorNote.Bounds.Height), dialog.Window);
                    Check(colorNote.IsEffectivelyVisible && colorNote.Bounds.Height > 0 && noteBottom?.Y < dialog.Window.ClientSize.Height,
                        "original-color and shared-palette explanation stays visible beside the source sheet");
                    var sheet = dialog.Sheet;
                    sheet.Picture.TestPress(new PixelPoint(35, 35)); sheet.Picture.TestRelease();
                    sheet.Picture.TestPress(new PixelPoint(3, 3)); sheet.Picture.TestRelease(); Settle();
                    Check(sheet.Selected.SequenceEqual(new[] { cells[10], cells[0] }), "clicking separate rows selects frames in click order");
                    Find<ListBox>(dialog.Window, "SheetFrameSequence").SelectedIndex = 1; Press(dialog.Window, "SheetFrameUp");
                    Check(sheet.Selected.SequenceEqual(new[] { cells[0], cells[10] }), "the frame sequence reorders independently of sheet layout");
                    Find<TextBox>(dialog.Window, "SheetAnimationName").Text = "Walk right";
                    Find<NumericUpDown>(dialog.Window, "SheetAnimationFps").Value = 6; Settle();
                    Press(dialog.Window, "SheetPreviewStep");
                    Check(dialog.Window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("Frame 2/2") == true), "frame stepping previews the selected order at the chosen speed");
                    Snap(dialog.Window, Path.Combine(folder, "enemy-sheet-selection.png"));
                    Press(dialog.Window, "SheetAddAnimation");
                    Check(dialog.Draft.Added == 1 && dialog.Draft.Look.Animations[0].Times.All(t => t == 10), "Add animation retains preview timing and clears the selection for another animation");
                    sheet.Picture.TestPress(new PixelPoint(16, 16)); sheet.Picture.TestDrag(new PixelPoint(47, 31)); sheet.Picture.TestRelease(); Settle();
                    Check(sheet.Selected.SequenceEqual(new[] { cells[5], cells[6] }), "dragging adds a rectangular group in row order");
                    sheet.Picture.TestPress(new PixelPoint(20, 20), true); sheet.Picture.TestRelease(); Settle();
                    Check(sheet.Selected.SequenceEqual(new[] { cells[6] }), "right-click removes a frame without changing the source sheet");
                    Find<ComboBox>(dialog.Window, "SheetSelectionMode").SelectedIndex = 1; Settle();
                    sheet.Picture.TestPress(new PixelPoint(16, 16)); sheet.Picture.TestDrag(new PixelPoint(39, 35)); sheet.Picture.TestRelease(); Settle();
                    Check(sheet.Selected.SequenceEqual(new[] { new PixelRect(16, 16, 24, 20) }), "free rectangles crop irregular art inside the editor");
                    Find<TextBox>(dialog.Window, "SheetAnimationName").Text = "Attack";
                    Find<ComboBox>(dialog.Window, "SheetBinding").SelectedIndex = 1;
                    var poses = Find<ListBox>(dialog.Window, "SheetPoses"); poses.SelectedItems.Add(poses.Items[0]);
                    Press(dialog.Window, "SheetAddAnimation");
                    Check(dialog.Draft.Added == 2 && dialog.Draft.Look.Shows.Values.Contains("Attack") && dialog.Draft.Look.Otherwise == "Walk right", "multiple animations get separate native-pose bindings in one import");
                    Snap(dialog.Window, Path.Combine(folder, "enemy-sheet-animations.png"));
                    Check(dialog.Window.TestOk() == null, "Apply accepts the complete animation draft");
                };
                task = win.ImportSpriteSheet(); Pump(task); Settle();
                Check(task.Result == null && enemy.Look?.Animations.Count == 2 && enemy.Look.Pictures.Count == 3, "accepted import updates the selected enemy with only the requested frames");
                Check(enemy.Health == health && enemy.Speed == speed, "art import leaves enemy stats and behavior settings intact");
                string applied = enemy.Look.Key();
                Check(win.UndoSteps == steps + 1, "the whole sheet import is one database undo step");
                Pump(win.Undo()); Settle(); Check(enemy.Look == null, "Undo restores the enemy's original native look");
                Pump(win.Redo()); Settle(); Check(enemy.Look?.Key() == applied, "Redo restores all imported frames, timing and bindings");
                Png.Write(Path.Combine(folder, "enemy-look.png"), enemy.Look.Strip(), enemy.Look.FrameWidth * enemy.Look.Pictures.Count, enemy.Look.FrameHeight);
                var restored = LookModel.From(enemy.Look.Data("enemy-look.png"), folder);
                Check(restored.Key() == applied, "saved look reloads with exact pixels, animation order, timing and pose mappings");
                win.TestSpriteSheetPath = Path.Combine(folder, "missing-sheet.png");
                task = win.ImportSpriteSheet(); Pump(task);
                Check(task.Result?.StartsWith("Could not open") == true && enemy.Look.Key() == applied, "unreadable input reports an error without changing the enemy");
                win.Accept();
            };
            Pump(w.EditDatabase()); w.TestDatabaseWindow = null;
            Check(File.ReadAllBytes(source).SequenceEqual(sourceBytes), "the original imported sheet is unchanged");
        }
        finally { w.TestDatabaseWindow = null; model.Restore(snapshot); enemy.Look = originalLook; }
        log($"Sprite sheet: {count} passed");
    }
}
