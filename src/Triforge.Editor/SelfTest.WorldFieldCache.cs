using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void WorldFieldCacheTest(MainWindow w,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Click(Button button)=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        IEnumerable<MapNode> All(IEnumerable<MapNode> nodes)=>nodes.SelectMany(n=>new[]{n}.Concat(All(n.Children)));
        var field=All(w.Maps).First(n=>n.Kind==MapKind.Field && n.Id==1);
        Pump(w.Open(field));
        Check(w.OpenNode.Kind==MapKind.Field && w.OpenNode.Id==1,$"Custom field #1 loaded ({(w.EmptyProject?"blank":"loaded game")})");
        var original=(int[,])w.OpenTiles.Clone();
        var before=w.TestWorldJson();
        var preview=w.TestColdFieldDestinationPreview();Pump(preview);
        Check(preview.Result && w.OpenTiles==null,"Destination preview caches correct field artwork without working tiles (key 1048577)");
        Pump(w.Open(field));
        Check(w.OpenTiles!=null && original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Reopening cached field rehydrates exact book tiles");
        Click(w.OverviewTab);
        Pump(w._overview.Pending);
        Check(w._overview!=null,"World Overview rendered");
        Check(w.TestEvictOpenFieldTiles() && w.OpenTiles==null,"Evict active field tiles while overview keeps rendered picture");
        var generate=w._overview.GetVisualDescendants().OfType<Button>().Single(b=>Equals(b.Content,"Generate world"));
        Click(generate);
        for(int i=0;i<120 && w.WorldDialog==null;i++)Pump(Task.Delay(50));
        Check(w.WorldDialog!=null && w.OpenTiles!=null,"World Overview Generate opens after rehydrating selected field");
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Generate starts with original field tiles");
        w.WorldDialog.Close();
        for(int i=0;i<40 && w.WorldDialog!=null;i++)Pump(Task.Delay(50));
        Check(w.WorldDialog==null && w.TestWorldJson()==before,"Cancel preserves original project");
        Click(w.OverviewTab);Pump(w._overview.Pending);
        Check(w.TestEvictOpenFieldTiles(),"Cold field for populated-world creation");
        Click(w._overview.GetVisualDescendants().OfType<Button>().Single(b=>Equals(b.Content,"Generate world")));
        for(int i=0;i<120 && w.WorldDialog==null;i++)Pump(Task.Delay(50));
        var dialog=w.WorldDialog;
        Check(dialog!=null,"Reopen generator after a second cold cache");
        dialog.Across.SelectedIndex=dialog.Down.SelectedIndex=0;dialog.Extent.SelectedIndex=0;
        dialog.Seed.Value=42173;
        Click(dialog.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="WorldPagePopulation"));
        Pump(Task.Delay(150));dialog.Populate.IsChecked=true;dialog.Rates[3].Value=10;
        Pump(Task.Delay(100));
        Click(dialog.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="AllWorldRates"));
        for(int i=0;i<240 && !dialog.Generate.IsEnabled;i++)Pump(Task.Delay(100));
        Check(dialog.Generate.IsEnabled,"Populated preview is ready");
        int maps=w.World.Maps.Count;
        Click(dialog.Generate);
        for(int i=0;i<1200 && dialog.Busy;i++)Pump(Task.Delay(100));
        if(dialog.Failure!=null)throw dialog.Failure;
        Check(w.WorldDialog==null && !dialog.Busy && w.World.Maps.Count==maps+4,"Create four connected regions from the cold field");
        Check(w.WorldResult.Enemies>0,"Population uses loaded tile caches for generated regions");
        Check(original.Cast<int>().SequenceEqual(w.FieldTilesNow(field.Id).Cast<int>()),"Generation leaves source field tiles unchanged");
        Pump(w.UndoStep(true));
        Check(w.TestWorldJson()==before,"One undo restores the original world");
    }
}
