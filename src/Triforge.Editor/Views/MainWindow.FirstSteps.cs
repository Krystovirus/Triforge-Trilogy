using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private bool CanGuideEdit => _open?.Kind == MapKind.Field && !_worldBroken && TerrainTools;
    private Action _endPractice, _practiceChanged;

    // Observe the normal journal. The guide never adds, replays or discards edits.
    internal void StartFirstSteps() => StartPractice("Paint");

    internal void StartPractice(string lesson)
    {
        _endPractice?.Invoke();
        var root = _workspaceRoot;
        var hint = new TextBlock { Name = "FirstEditHint", TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Cream };
        var skip = new Button { Content = "End guide", Classes = { "flat" }, Padding = new Thickness(8, 4) };
        var row = new DockPanel { Children = { Docked(skip, Dock.Right), hint } };
        var bar = new Border { Background = Ui.Island2, Child = row, Padding = new Thickness(10, 4) };
        root.Children.Insert(0, Docked(bar, Dock.Top));
        long baseline = Position;
        var startMap = _open;
        Step change = null;
        bool undone = false, reviewed = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        void Stop()
        {
            timer.Stop();
            root.Children.Remove(bar);
            _endPractice = _practiceChanged = null;
        }
        string Prompt()
        {
            if (startMap != _open)
            {
                startMap = _open;
                baseline = Position;
                change = null;
                reviewed = undone = false;
            }
            skip.Content = "End guide";
            if (lesson == "Stamp")
            {
                if (Shapes != null || GeneratorsOpen) return "1 / 3   Choose Stamp. Keep any work you want when switching.";
                if (_tool != PaintTool.Select || !InspectorVisible) return "2 / 3   Press S for Inspect. Click one tile on the map to see its actions.";
                if (_inspectCell == null) return "3 / 3   Click one tile. The inspector shows actions for just that spot.";
                skip.Content = "Finish";
                return "Inspected! F4 hides the inspector. Choose a palette tile and B to draw when you are ready.";
            }
            if (!TerrainTools) return "Enable Paint and Generate workflows in Tools to practice painting.";
            if (!CanGuideEdit) return "Open one of your outdoor maps or choose New map > Outside to practice. Your existing maps stay available.";
            if (lesson is "Build" or "Generate")
            {
                bool build = lesson == "Build";
                if (Position > baseline)
                {
                    skip.Content = "Finish";
                    return "A map edit was applied. Use Stamp and Ctrl+Z to undo that edit, or keep it and save with Ctrl+S.";
                }
                if (reviewed && Shapes == null)
                {
                    skip.Content = "Finish";
                    return "Preview closed. The map is unchanged. Next time choose Apply when you want to keep it.";
                }
                bool active = build ? Shapes?.BuildWorkspace == true : Shapes?.Style == "Wilderness";
                if (!active)
                {
                    if (!build && GeneratorsOpen && Shapes == null) return "2 / 4   Choose Wilderness to generate inside a shape.";
                    return "1 / 4   Choose " + lesson + " on this outside map. Keep any work you want when switching.";
                }
                if (Shapes.ApplyButton.IsEnabled)
                {
                    reviewed = true;
                    return "4 / 4   Inspect the preview. Choose Cancel and discard this practice preview to leave the map alone.";
                }
                return build ? "Choose Buildings, then House. Click a clear patch of ground away from water and doors." :
                    "3 / 4   Choose Rectangle and drag across an open patch. Release to preview a small landscape.";
            }
            if (GeneratorsOpen) return "Press Esc to return to Stamp for this exercise.";
            if (Shapes != null)
            {
                if (Shapes.Instant && Position > baseline) return "Stroke applied. Choose Done to return to the map and practice undo.";
                if (Shapes.BuildWorkspace || Shapes.AreaGenerator) return "Finish this preview, then choose Paint for the exercise.";
                if (Shapes.HasDraft && !Shapes.Instant) return "Review the preview. Apply it to change the map, or cancel to leave the map alone.";
                return "Choose Dirt path and drag on open ground. " + (Shapes.Instant ? "Release to apply." : "Release to preview.");
            }
            if (change != null && !_journal.Contains(change)) { change = null; undone = false; }
            if (Position > baseline && _at > 0)
            {
                if (change != _journal[_at - 1])
                {
                    change = _journal[_at - 1];
                    baseline = Position - 1;
                    undone = false;
                }
                if (undone)
                {
                    skip.Content = "Finish";
                    return "Restored! Press F9 to play from the gold star with your edits. Ctrl+S saves the project.";
                }
                return $"Applied {change.Label}. Press Ctrl+Z to undo that edit.";
            }
            if (change != null && _at < _journal.Count && _journal[_at] == change)
            {
                undone = true;
                return "Undone. Press Ctrl+Y to restore your edit.";
            }
            baseline = Position;
            return _layer == EditLayer.Lower ? "Try a path on this map. Choose Paint, then Dirt path. This is a real edit you can undo." :
                "Select Lower layer (F5) to work on the ground.";
        }
        void Refresh()
        {
            if (bar.IsEffectivelyVisible && !_committingPaint && !_preparingPaint && !_painting) hint.Text = Prompt();
        }
        skip.Click += (_, _) => Stop();
        timer.Tick += (_, _) => Refresh();
        bar.DetachedFromVisualTree += (_, _) => timer.Stop();
        _endPractice = Stop;
        _practiceChanged = () => hint.Text = Prompt();
        Refresh();
        timer.Start();
    }
}
