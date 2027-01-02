using Avalonia;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void NativeFeedbackTest(MainWindow w,string folder,Action<string> log)
    {
        var id=w.MakeField("Native brush feedback",0,48,32,44);
        var node=Find(w.Maps,MapKind.Field,id);w.Select(node);Pump(w.Open(node));w.SetLayer(EditLayer.Lower);w.SetAuthoringStyle(true);
                if(Environment.GetCommandLineArgs().Contains("--native-palette"))
        {
            var pic=w.OpenPicture;var ids=pic.PaletteIds.Where(t=>t>=0&&t<w.TilesModel.GameCount&&pic.TilePictures.ContainsKey(t)).Distinct().OrderBy(t=>t).ToArray();
            int cols=16;var pixels=new Picture(cols*16,((ids.Length+cols-1)/cols)*16);for(int i=0;i<ids.Length;i++)GameEngine.Blit(pixels,pic.TilePictures[ids[i]],i%cols*16,i/cols*16);
            SavePng(Triforge.Editor.Controls.Bitmaps.From(pixels),Path.Combine(folder,"palette.png"));
            File.WriteAllLines(Path.Combine(folder,"palette.csv"),ids.Select(t=>$"{t},"+string.Join(",",Enumerable.Range(0,4).Select(q=>w.TilesModel.Square(t,q).ToString("X4")))));
            for(int area=0;area<128;area++)if(w.AreaLooks[area]==pic.Look){var tiles=w.TestTiles(area);File.WriteAllLines(Path.Combine(folder,$"area-{area}.csv"),Enumerable.Range(0,tiles.GetLength(0)).Select(y=>string.Join(",",Enumerable.Range(0,tiles.GetLength(1)).Select(x=>tiles[y,x]))));}
        }
        foreach(var brush in new[]{"Lake","Cliff"})
        {
            var edit=w.ShapePaint(brush);Pump(Task.Delay(150));var d=w.Shapes;Pump(d.Pending);d.Shape.SelectedIndex=1;
            void Rect(int x,int y,int xx,int yy,bool erase=false){d.CanvasMap.TestPress(new(x,y),erase);d.CanvasMap.TestDrag(new(xx,yy));d.CanvasMap.TestRelease(new(xx,yy));Pump(d.Pending);}
            if(brush=="Lake") {Rect(2,2,12,13);Rect(12,9,17,17);Rect(6,6,8,9,true);}
            else {Rect(22,2,39,5);Rect(37,5,43,11);Rect(33,10,40,15);Rect(28,14,35,20);Rect(23,19,31,23);}
            d.Shape.SelectedIndex=0;d._size.Value=5;
            if(brush=="Lake") {Rect(3,23,10,28);Rect(10,28,17,23);}
            else {Rect(36,21,43,28);Rect(43,28,45,23);}
            if(!d.ApplyButton.IsEnabled || d.Output.Count==0 || d.NewTiles.Count!=0 || d.Extra.Count!=0)throw new Exception(brush+" native fixture did not render");
            log($"{brush} seams: {d.NativeSeamsBefore} -> {d.NativeSeamsAfter}; {d.Output.Count} native tiles; visual cost {d.NativeVisualBefore} -> {d.NativeVisualAfter}");
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,brush+"-fixture.png"));
            File.WriteAllLines(Path.Combine(folder,brush+"-tiles.csv"),d.Output.OrderBy(k=>k.Key.Y).ThenBy(k=>k.Key.X).Select(k=>$"{k.Key.X},{k.Key.Y},{k.Value.Tile},"+string.Join(",",Enumerable.Range(0,4).Select(q=>w.TilesModel.Square(k.Value.Tile,q).ToString("X4")))));
            // Narrow one-tile steps and interior elbows like the reported screenshot.
            var example=brush=="Lake"?
                new[]{(4,5,16),(5,5,20),(6,5,22),(7,5,22),(8,6,8),(8,12,22),(9,13,21)}:
                new[]{(4,9,10),(5,8,12),(6,7,14),(7,7,16),(8,7,16),(9,7,16),(10,8,16),(11,9,15),(12,10,15),(13,11,14)};
            var cells=example.SelectMany(row=>Enumerable.Range(row.Item2,row.Item3-row.Item2+1).Select(x=>new PixelPoint(x,row.Item1))).ToHashSet();
            d.TestTerrainMask(cells);Pump(d.Pending);

            if(!d.ApplyButton.IsEnabled||d.Output.Count==0||d.NewTiles.Count!=0||d.Extra.Count!=0)throw new Exception(brush+" screenshot fixture did not render");
            if(d.NativeSeamsAfter>d.NativeSeamsBefore||d.NativeVisualAfter>d.NativeVisualBefore)throw new Exception(brush+" screenshot joins became worse");
            if(brush=="Lake")
            {
                if(d.Output.Values.Any(m=>m.Tile is 349 or 350 or 351))throw new Exception("Dry raised caps leaked into native lake banks");
                if(d.NativeSeamsAfter!=0)throw new Exception("Stepped bank of the lake has a gap");
                log("PASS screenshot lake uses connected native bank and water corner, never dry cliff caps");
            }
            log($"{brush} screenshot seams: {d.NativeSeamsBefore} -> {d.NativeSeamsAfter}; {d.Output.Count} native tiles; visual cost {d.NativeVisualBefore} -> {d.NativeVisualAfter}");
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,brush+"-screenshot.png"));
            File.WriteAllLines(Path.Combine(folder,brush+"-screenshot.csv"),d.Output.OrderBy(k=>k.Key.Y).ThenBy(k=>k.Key.X).Select(k=>$"{k.Key.X},{k.Key.Y},{k.Value.Tile},"+string.Join(",",Enumerable.Range(0,4).Select(q=>w.TilesModel.Square(k.Value.Tile,q).ToString("X4")))));
            d.Close();Pump(edit);
        }
        // Rebuild a legacy bank without painting over the map. The old terrain
        // mark and native tile are deliberately injected into this throwaway field.
        var repairId=w.MakeField("Native seam repair test",0,40,26,44);
        var field=Find(w.Maps,MapKind.Field,repairId);w.Select(field);Pump(w.Open(field));w.SetLayer(EditLayer.Lower);
        var paint=w.ShapePaint("Lake");Pump(Task.Delay(150));var pond=w.Shapes;Pump(pond.Pending);
        var footprint=new[]{(4,5,16),(5,5,20),(6,5,22),(7,5,22),(8,6,8),(8,12,22),(9,13,21)}
            .SelectMany(row=>Enumerable.Range(row.Item2,row.Item3-row.Item2+1).Select(x=>new PixelPoint(x,row.Item1))).ToHashSet();
        pond.TestTerrainMask(footprint);Pump(pond.Pending);
        pond.ApplyButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));Pump(paint);
        int k=(4<<16)|16;var marks=w.DecorModel.Depth.Values.Single(m=>m.ContainsKey(k)&&m[k].Terrain=="auto:lake"&&footprint.All(p=>m.ContainsKey((p.Y<<16)|p.X)));
        w.OpenTiles[4,16]=351;marks[k]=marks[k] with {Tile=351};Pump(w.Open(field));
                w.GenerateMode.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));Pump(w.WorkspaceSwitch);Pump(Task.Delay(150));
        var polishButton=w.GeneratorButtons["Polish field"];
        if(!polishButton.IsEnabled)throw new Exception("Native polish recipe unavailable for marked bank");
        polishButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));Pump(Task.Delay(200));var polish=w.Shapes;Pump(polish.Pending);
        log($"Polish style={polish.Style}, apply={polish.ApplyButton.IsEnabled}, output={polish.Output.Count}, target={polish.Output.GetValueOrDefault(new PixelPoint(16,4))?.Tile}, new={polish.NewTiles.Count}, extra={polish.Extra.Count}");
        if(!polish.ApplyButton.IsEnabled||!polish.Output.TryGetValue(new PixelPoint(16,4),out var fixedMark)||fixedMark.Tile==351||
            polish.NewTiles.Count!=0||polish.Extra.Count!=0||polish.NativeSeamsAfter!=0)
            throw new Exception("Native Polish field did not repair a marked legacy shoreline in place");
        log("PASS Native Polish field repairs a planted legacy dry cap without creating art");
        SavePng(polish.CanvasMap.Bitmap,Path.Combine(folder,"native-polish-repair.png"));
        w.TestSwitchChoice=_=>1;w.StampMode.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));Pump(w.WorkspaceSwitch);w.TestSwitchChoice=null;
    }
}
