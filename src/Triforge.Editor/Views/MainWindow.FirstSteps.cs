using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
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
        var badge=new Border{Background=Ui.Gold,CornerRadius=new CornerRadius(6),Padding=new Thickness(8,4),Margin=new Thickness(0,0,12,0),Child=new TextBlock{Text="WALKTHROUGH",Foreground=Ui.Ink,FontWeight=FontWeight.Bold,FontSize=11}};
        var row = new DockPanel { Children = { Docked(skip, Dock.Right),Docked(badge,Dock.Left), hint } };
        var bar = new Border { Background = Ui.Island2, Child = row, Padding = new Thickness(10, 4) };
        root.Children.Insert(0, Docked(bar, Dock.Top));
        long baseline = Position;
        var startMap = _open;
        var baselineMenu = _contextSequence;
        bool sawPicker = false;
        Step change = null;
        bool undone = false, reviewed = false;
        Control highlighted=null; Border outline=null;
        void Highlight(Control target)
        {
            if(target!=null&&!target.IsEffectivelyVisible)target=null;
            if(highlighted==target)return;
            if(highlighted!=null&&AdornerLayer.GetAdorner(highlighted)==outline)AdornerLayer.SetAdorner(highlighted,null);
            highlighted=null;outline=null;
            if(target==null||AdornerLayer.GetAdorner(target)!=null)return;
            outline=new Border{BorderBrush=Ui.Gold,BorderThickness=new Thickness(3),CornerRadius=new CornerRadius(6),IsHitTestVisible=false};
            AdornerLayer.SetAdorner(target,outline);highlighted=target;
        }
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        void Stop()
        {
            timer.Stop(); Highlight(null);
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
                reviewed = undone = false; baselineMenu = _contextSequence; sawPicker = false;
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
            if (lesson is "Terrain sample" or "Stamp tiles" or "Placement" or "Context")
            {
                if (_open==null) return "Open a map first.";
                if(Shapes!=null||GeneratorsOpen)return "Choose Stamp. Keep or discard any existing draft before switching.";
                if(lesson=="Context")
                {
                    if (_contextSequence==baselineMenu) return _modifierMapMenu && _map.RightPicks ? "1 / 2   Ctrl+right-click a tile (or Shift+right-click). The action menu opens on release." : "1 / 2   Right-click a tile. The action menu opens on release, and does not stamp a tile.";
                    skip.Content="Finish";
                    return "2 / 2   The menu offers Place here / spawn, clipboard commands, and Play from here. Click outside to close. Press S to return to Select.";
                }
                if(lesson=="Placement")
                {
                    sawPicker |= PlacementPaletteWindow!=null || _placing!=null;
                    if(Position>baseline){skip.Content="Finish";return "Placed! Select is active unless Repeat is enabled. Click the object to inspect it, or Ctrl+Z to undo.";}
                    if(_placing!=null)return "3 / 3   Click an empty tile once. The sprite returns to Select unless Repeat is on.";
                    if(PlacementPaletteWindow!=null)return "2 / 3   Search the thumbnail grid and choose a valid sprite.";
                    return sawPicker?"Choose another thumbnail, or click Enemies to reopen the palette.":"1 / 3   Click Enemies or People in Place events (F7), on the second toolbar row or the compact event dock, or right-click and choose Place here / spawn.";
                }
                if (EventsOn||!CanPaint||InRoomObjects)return "Use F5 on an editable outdoor map for this practice.";
                if(Position>baseline){skip.Content="Finish";return "Applied one edit. Ctrl+Z undoes this stroke, Ctrl+Y restores it.";}
                if(lesson=="Terrain sample")
                {
                    if(_tool!=PaintTool.Terrain)return "1 / 3   Choose Terrain brush in Stamp (not Paint). Hover it for the sampling hint.";
                    if(!TerrainSampleReady)return "2 / 3   Right-drag a connected 3 x 3 tile patch, including borders and corners.";
                    return "3 / 3   Drag on open ground to grow the sampled terrain.";
                }
                return "Choose a palette tile, press B and drag a short line. Ctrl or Shift+right-click opens actions; right-click or right-drag samples.";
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
                bool active = build ? Shapes?.BuildWorkspace == true : Shapes?.AreaGenerator == true;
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
                return build ? "Choose Buildings and a house or native building. Click clear ground away from water and doors." :
                    "3 / 4   Choose Rectangle and drag across an open patch. Release to preview a small landscape.";
            }
            if (GeneratorsOpen) return "Press Esc to return to Stamp for this exercise.";
            if (Shapes != null)
            {
                if (Shapes.Instant && Position > baseline) return "Stroke applied. Choose Done to return to the map and practice undo.";
                if (Shapes.BuildWorkspace || Shapes.AreaGenerator) return "Finish this preview, then choose Paint for the exercise.";
                if (Shapes.HasDraft && !Shapes.Instant) return "Review the preview. Apply it to change the map, or cancel to leave the map alone.";
                string brush = lesson=="Hills" ? "Hills & ramps" : lesson=="Terrain paint" ? "Lake, Cliff or Dirt path" : "Dirt path";
                return "Choose " + brush + " and drag on open ground. " + (Shapes.Instant ? "Release to apply." : "Release to preview.");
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
            return _layer == EditLayer.Lower ? (lesson=="Hills" ? "Choose Paint, Hills & ramps, then a level. Draw a hill on empty ground." : lesson=="Terrain paint" ? "Choose Tile style in Stamp, then Paint. Try Lake or Cliff on open ground." : "Try a path on this map. Choose Paint, then Dirt path. This is a real edit you can undo.") :
                "Select Lower layer (F5) to work on the ground.";
        }
        void Refresh()
        {
                        if (bar.IsEffectivelyVisible && !_committingPaint && !_preparingPaint && !_painting)
            {
                hint.Text=Prompt();
                Control target=null;
                if(lesson=="Placement"&&_placing==null&&Position==baseline&&PlacementPaletteWindow==null)
                    target=this.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.Name=="QuickSpawnEnemies"&&b.IsEffectivelyVisible)??(Control)EventMode;
                else if(lesson=="Build"&&Shapes==null)target=BuildMode;
                else if(lesson=="Generate"&&Shapes==null)target=GeneratorsOpen&&GeneratorButtons.TryGetValue("Wilderness",out var wild)?wild:GenerateMode;
                else if(lesson is "Build" or "Generate"&&Shapes?.ApplyButton.IsEnabled==true)target=Shapes.PaintPanel?.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.Content?.ToString()=="Cancel"&&b.IsEffectivelyVisible);
                else if(lesson is "Paint" or "Terrain paint" or "Hills"&&Shapes==null&&Position==baseline)target=PaintMode;
                                else if(lesson is "Stamp" or "Stamp tiles" or "Terrain sample"&&Shapes!=null)target=StampMode;
                else if(lesson=="Stamp tiles"&&Position==baseline)
                    target=this.GetVisualDescendants().OfType<Border>().FirstOrDefault(b=>b.Name=="StampBottomDock"&&b.IsEffectivelyVisible);
                else if(lesson is "Paint" or "Terrain paint" or "Hills"&&Shapes?.PaintPanel!=null&&Position==baseline)
                {
                    string label=lesson=="Hills"?"Hills / ramps":lesson=="Terrain paint"?"Lake":"Path";
                    target=Shapes.PaintPanel.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(b=>b.IsEffectivelyVisible&&b.IsChecked!=true&&b.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text==label));
                }
                Highlight(target);
            }
        }
        skip.Click += (_, _) => Stop();
        timer.Tick += (_, _) => Refresh();
        bar.DetachedFromVisualTree += (_, _) => {timer.Stop();Highlight(null);};
        _endPractice = Stop;
        _practiceChanged = () => hint.Text = Prompt();
        Refresh();
        timer.Start();
    }
}
