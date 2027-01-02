using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
using Triforge.Api;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void NativePlusTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string name){log((ok?"PASS ":"FAIL ")+name);if(!ok)throw new Exception(name);}
        var count=w.TilesModel.Count;var types=w.TilesModel.Snapshot().Types;
        var nativeButton=w.GetVisualDescendants().OfType<ToggleButton>().Single(b=>b.Name=="NativePlusStyle");nativeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.StyleChangeAction);Check(w.VanillaOnly&&w.NativeComposite&&nativeButton.IsChecked==true,"Native+ authoring mode distinct from strict Vanilla and accessible in the toolbar");
        int lastId=0;
        foreach(var brush in new[]{"Lake","Cliff","Dirt path"})
        {
            lastId=w.MakeField("Native+ "+brush,0,40,26,44);
            var field=Find(w.Maps,MapKind.Field,lastId);w.Select(field);Pump(w.Open(field));w.SetLayer(EditLayer.Lower);
            var act=w.ShapePaint(brush);Pump(Task.Delay(150));var d=w.Shapes;Pump(d.Pending);
            var example=brush=="Lake"?
                new[]{(4,5,16),(5,5,20),(6,5,22),(7,5,22),(8,6,8),(8,12,22),(9,13,21)}:
                new[]{(4,9,10),(5,8,12),(6,7,14),(7,7,16),(8,7,16),(9,7,16),(10,8,16),(11,9,15),(12,10,15),(13,11,14)};
            var footprint=example.SelectMany(row=>Enumerable.Range(row.Item2,row.Item3-row.Item2+1).Select(x=>new PixelPoint(x,row.Item1))).ToHashSet();
            var oldCount=w.TilesModel.Count;
            d.TestTerrainMask(footprint);Pump(d.Pending);
            if(brush!="Dirt path")
            {
                // Lakes and cliffs are shaped to the banks the game has: they close without a new tile.
                Check(d.ApplyButton.IsEnabled&&d.NewTiles.Count==0&&d.Extra.Count==0&&d.NativeSeamsAfter==0&&footprint.All(p=>d.Output.ContainsKey(p)),"Native+ "+brush+" closes with the game's own banks");
                SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,brush+"-native-plus.png"));
                d.Close();Pump(act);continue;
            }
            Check(d.ApplyButton.IsEnabled&&d.NewTiles.Count>0&&d.Extra.Count==0&&d.Canopy.Count==0,"Native+ "+brush+" fills missing map16 combinations with original 8x8 squares only");
            Check(w.TilesModel.Count==oldCount&&d.Output.Keys.All(footprint.Contains),"Preview preserves map footprint and allocates nothing before Apply");
            var recipes=d.NewTiles.Select(t=>t.ToArray()).ToArray();
            Check(recipes.All(q=>q.Length==4),"All combinations have four original map8 words");
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,brush+"-native-plus.png"));
            d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(act);
            Check(w.TilesModel.Count==oldCount+recipes.Length&&w.TilesModel.Snapshot().Types.SequenceEqual(types),"Apply allocates recipe IDs without changing any original collision types");
            Check(recipes.Select((q,i)=>Enumerable.Range(0,4).All(j=>w.TilesModel.Square(oldCount+i,j)==q[j])).All(x=>x),"Committed native combinations preserve exact original graphics words");
            Check(w.OpenTiles.Cast<int>().Any(t=>t>=oldCount&&t<w.TilesModel.Count),"The map references the new combinations");
        }
        // Isolate every possible 8-neighbor mask into independent 3x3
        // fixtures. Test the real brush preview, not only the word selector.
        // Four pages avoid exhausting the small shared map16 table in one draft.
        var cornerField=w.MakeField("Native+ corner matrix",0,48,48,44);
        var corners=Find(w.Maps,MapKind.Field,cornerField);w.Select(corners);Pump(w.Open(corners));w.SetLayer(EditLayer.Lower);
        var neighbors=new[]{new PixelPoint(-1,-1),new(0,-1),new(1,-1),new(-1,0),new(1,0),new(-1,1),new(0,1),new(1,1)};
        foreach(var brush in new[]{"Dirt path"})
        {
            var act=w.ShapePaint(brush);Pump(Task.Delay(150));var d=w.Shapes;Pump(d.Pending);
            for(int page=0;page<4;page++)
            {
                var matrixMask=new HashSet<PixelPoint>();var centers=new List<PixelPoint>();
                for(int i=0;i<64;i++)
                {
                    int bits=page*64+i;var p=new PixelPoint(4+i%8*5,4+i/8*5);
                    centers.Add(p);matrixMask.Add(p);
                    for(int j=0;j<8;j++)if((bits&(1<<j))!=0)matrixMask.Add(p+neighbors[j]);
                }
                d.TestTerrainMask(matrixMask);Pump(d.Pending);
                Check(d.ApplyButton.IsEnabled&&d.Extra.Count==0&&matrixMask.All(d.Output.ContainsKey),
                    $"{brush}: all painted squares retained for neighborhood masks {page*64}-{page*64+63}");
                Check(centers.All(p=>d.Output[p].Tile>=0&&d.Output[p].Tile<w.TilesModel.Count+d.NewTiles.Count),
                    $"{brush}: every center has an assigned valid native/composite tile");
                Check(d.NewTiles.All(t=>t.Length==4),$"{brush}: no new bitmap artwork in corner matrix");
                ushort Word(int tile,int q)=>tile<w.TilesModel.Count?w.TilesModel.Square(tile,q):d.NewTiles[tile-w.TilesModel.Count][q];
                Check(centers.Select((p,i)=>(p,i)).Where(c=>page*64+c.i!=255).All(c=>Enumerable.Range(0,4).Any(q=>(Word(d.Output[c.p].Tile,q)&511)!=0xaa)),
                    $"{brush}: no contour center disappears into an all-grass tile");
                SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,$"corner-matrix-{brush}-{page}.png"));
            }
            d.Close();Pump(act);
        }
        w.Select(Find(w.Maps,MapKind.Field,lastId));Pump(w.Open(Find(w.Maps,MapKind.Field,lastId)));
        Check(w.Save(),"Save Native+ map and recipes");
        var saved=(int[,])w.OpenTiles.Clone();int made=w.TilesModel.Count;
        var reload=new MainWindow(new GameDataChoice("Native plus test","",assets)){Width=1400,Height=860};reload.Show();Pump(reload.Ready);
        var last=Find(reload.Maps,MapKind.Field,lastId);reload.Select(last);Pump(reload.Open(last));
        Check(reload.NativeComposite&&reload.TilesModel.Count==made&&saved.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()),"Native+ recipes and preference survive reopen");
        Check(saved.Cast<int>().Where(t=>t>=count).Distinct().All(t=>reload.OpenPicture.TilePictures.ContainsKey(t)),"New native combinations render after reload");
        reload.Close();
                w.SetAuthoringStyle(true);Check(w.VanillaOnly&&!w.NativeComposite,"Strict original tile mode remains available and does not convert existing artwork");
        // Begin from a strict native pond; change the mode, then repair the
        // marked outline in place. Native+ must work on existing fields too.
        var oldId=w.MakeField("Strict native before repair",0,40,26,44);
        var oldField=Find(w.Maps,MapKind.Field,oldId);w.Select(oldField);Pump(w.Open(oldField));w.SetLayer(EditLayer.Lower);
        var oldPaint=w.ShapePaint("Lake");Pump(Task.Delay(150));var oldPond=w.Shapes;Pump(oldPond.Pending);
        var mask=new[]{(4,5,16),(5,5,20),(6,5,22),(7,5,22),(8,6,8),(8,12,22),(9,13,21)}.SelectMany(r=>Enumerable.Range(r.Item2,r.Item3-r.Item2+1).Select(x=>new PixelPoint(x,r.Item1))).ToHashSet();
        oldPond.TestTerrainMask(mask);Pump(oldPond.Pending);oldPond.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(oldPaint);
        w.SetAuthoringStyle(true,true);w.GenerateMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);
        w.GeneratorButtons["Polish field"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(Task.Delay(150));var polish=w.Shapes;Pump(polish.Pending);
        Check(polish.Extra.Count==0&&polish.NewTiles.Count==0&&polish.NativeSeamsAfter==0,"Native+ Polish keeps a pond of whole native banks closed");
        SavePng(polish.CanvasMap.Bitmap,Path.Combine(folder,"native-plus-polish.png"));
        w.TestSwitchChoice=_=>1;w.StampMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);w.TestSwitchChoice=null;
        var genId=w.MakeField("Native+ generator",0,48,32,44);var genField=Find(w.Maps,MapKind.Field,genId);w.Select(genField);Pump(w.Open(genField));w.SetLayer(EditLayer.Lower);
        var slots=w.TilesModel.Count;w.OpenGenerator();Pump(Task.Delay(150));var gen=w.Shapes;Pump(gen.Pending);
        Check(gen.ApplyButton.IsEnabled&&gen.Output.Count>0&&gen.NewTiles.Count>0&&gen.Extra.Count==0&&w.TilesModel.Count==slots,"Native+ field generator previews original-art combinations without allocating slots");
        SavePng(gen.CanvasMap.Bitmap,Path.Combine(folder,"native-plus-generator.png"));
        w.TestKey(Avalonia.Input.Key.Enter);Pump(w.PaintCommit);
        Check(w.TilesModel.Count>slots,"Native+ generator commits the additional map16 recipes");
        Pump(w.UndoStep(true));Check(w.TilesModel.Count==slots,"Undo restores the map16 slot count after generating");
    }
}
