using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
using Triforge.Modding;
using MW=Triforge.Editor.Views.MainWindow;
namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void NativeSmartTest(MW w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(150));
        w.SetAuthoringStyle(true);Check(w.VanillaOnly,"Native mode enabled");
        var original=(int[,])w.OpenTiles.Clone();var count=w.TilesModel.Count;
        w.OpenGenerator();Wait();var d=w.Shapes;Pump(d.Pending);
        Check(d!=null && d.Style=="Native field" && d.ApplyButton.IsEnabled,"Native smart generator opens actual preview");
        void Ready(){Pump(d.Pending);log("Native masks: "+string.Join(", ",d.Output.GroupBy(x=>x.Value.Terrain).Select(g=>$"{g.Key??"ground"} {g.Count()}")));}
        bool Connected(IEnumerable<PixelPoint> cells)
        {
            var all=cells.ToHashSet();if(all.Count==0)return false;
            var queue=new Queue<PixelPoint>();var seen=new HashSet<PixelPoint>{all.First()};queue.Enqueue(all.First());
            while(queue.TryDequeue(out var p))
                foreach(var n in new[]{new PixelPoint(p.X-1,p.Y),new(p.X+1,p.Y),new(p.X,p.Y-1),new(p.X,p.Y+1)})
                    if(all.Contains(n)&&seen.Add(n))queue.Enqueue(n);
            return seen.Count==all.Count;
        }
        var roadIds=new HashSet<int>{158,159,380,169,198,377,173,165,172,163,511,452,164,171};
        bool Native()=>d.NewTiles.Count==0 && d.Extra.Count==0 && d.Output.Values.All(m=>m.Tile>=0 && m.Tile<w.TilesModel.GameCount);
        Ready();Check(Native() && original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Mixed preview uses original tiles and never modifies source");
        Check(d.Output.Values.Any(m=>m.Terrain=="auto:lake"),"Mixed native generation paints connected water");
        log($"Native unobserved neighboring edges: {d.NativeSeamsBefore} -> {d.NativeSeamsAfter}");
        Check(d.NativeSeamsAfter==0,"Native banks and paths meet without a gap");
        Check(d.Output.Values.Any(m=>m.Terrain=="auto:cliff"),"Mixed native generation paints cliffs");
        Check(d.Output.Values.Where(m=>m.Terrain=="auto:cliff" && NativeTiles.OfBank(m.Tile)).All(m=>Enumerable.Range(0,4).All(q=>((w.TilesModel.Square(m.Tile,q)&511) is not (>=0x1c0 and <=0x1df or 0x1fe)))),
            "Dry cliffs do not borrow water-bank art");
        Check(d.Output.Values.Any(m=>m.Terrain=="auto:path"),"Mixed native generation paints paths");
        Check(Connected(d.Output.Where(k=>k.Value.Terrain=="auto:path").Select(k=>k.Key)),"Generated trails form one cardinally connected network");
        Check(d.Output.Values.Where(m=>m.Terrain=="auto:path").All(m=>roadIds.Contains(m.Tile)),"Generated trail uses only native road pieces");
        d.NativeTrailWidth.SelectedIndex=0;Ready();var narrow=d.Output.Count(k=>k.Value.Terrain=="auto:path");
        d.NativeTrailWidth.SelectedIndex=2;Ready();Check(d.Output.Count(k=>k.Value.Terrain=="auto:path")>narrow,"Trail width changes native footprint");
        d.NativeTrailWidth.SelectedIndex=1;Ready();
        Check(d.Output.Values.Any(m=>m.Terrain=="native:vegetation"),"Native generation places whole vegetation stamps");
        Snap(w,Path.Combine(folder,"native-mixed.png"));SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"native-mixed-map.png"));
        d.NativeLandscape.SelectedIndex=2;Ready();Check(Native() && d.Output.Values.Any(m=>m.Terrain=="auto:lake"),"Coast profile creates native shoreline");
        Check(d.Output.Any(k=>k.Key.X==0 && k.Value.Terrain=="auto:lake"),"Coast touches edge");
        Snap(w,Path.Combine(folder,"native-coast.png"));
        d.NativeLandscape.SelectedIndex=5;Ready();
        Check(Native()&&d.Output.Values.Count(m=>m.Terrain=="auto:lake")>d.Output.Count*.5,"Ocean islands generates mostly native water and isolated shores without imported artwork");
        Snap(w,Path.Combine(folder,"native-ocean.png"));

        d.NativeLandscape.SelectedIndex=1;Ready();Check(Native() && d.Output.Values.Any(m=>m.Terrain=="auto:cliff"),"Mountain profile creates native cliff mask");
        Check(d.Output.Values.All(m=>m.Terrain!="auto:lake"),"Mountain profile has no water unless enabled");
        d.NativeLandscape.SelectedIndex=3;Ready();Check(Native() && d.Output.Values.Any(m=>m.Terrain=="auto:lake"),"Wetland profile creates native pools");
        d.NativeLandscape.SelectedIndex=4;Ready();Check(Native(),"Settlement profile keeps native references");
        var hasBuilding=d.Output.Values.Any(m=>m.Terrain=="native:building");Check(hasBuilding,"Settlement places a complete native house in compatible look");
        Snap(w,Path.Combine(folder,"native-settlement.png"));
        d.NativeLandscape.SelectedIndex=0;Ready();w.TestKey(Avalonia.Input.Key.Enter);Pump(w.PaintCommit);Wait();
        Check(w.Shapes==null && w.TilesModel.Count==count && w.OpenTiles.Cast<int>().All(t=>t>=0 && t<w.TilesModel.GameCount),"Apply uses original tiles without allocating new art");
        var generated=(int[,])w.OpenTiles.Clone();var marks=w.DecorModel.ToJson();Pump(w.UndoStep(true));Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo restores whole unmodified field");
        Pump(w.UndoStep(false));Check(generated.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Redo restores native landscape");
        Check(w.Save(),"Save native landscape");var reload=new MW(new GameDataChoice("Native test","",assets)){Width=1400,Height=860};reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(reload.VanillaOnly && reload.DecorModel.ToJson()==marks && generated.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()),"Save and reopen retain native mode and appearance");
        reload.Close();Pump(w.UndoStep(true));
        // (open ground for the strokes: the area has people, trees and a cliff there)
        w.EventsShown.Clear();
        for(int y=0;y<18;y++)for(int x=0;x<24;x++)w.OpenTiles[y,x]=52;
        foreach(string brush in new[]{"Lake","Cliff","Dirt path"})
        {
            var edit=w.ShapePaint(brush);Wait();var paint=w.Shapes;Pump(paint.Pending);paint.Shape.SelectedIndex=1;
            paint.CanvasMap.TestPress(new(3,3),false);paint.CanvasMap.TestDrag(new(12,11));paint.CanvasMap.TestRelease(new(12,11));Pump(paint.Pending);
            if(brush!="Dirt path"){log($"{brush} unobserved edges: {paint.NativeSeamsBefore} -> {paint.NativeSeamsAfter}");
                SavePng(paint.CanvasMap.Bitmap,Path.Combine(folder,"native-"+brush.ToLowerInvariant()+"-rectangle.png"));
                Check(paint.NativeSeamsAfter<=paint.NativeSeamsBefore,"Native "+brush+" solves neighboring edges together");}
            Check(paint.ApplyButton.IsEnabled && paint.Output.Count>0 && paint.NewTiles.Count==0 && paint.Extra.Count==0 && paint.Output.Values.All(m=>m.Tile>=0&&m.Tile<w.TilesModel.GameCount),"Smart "+brush+" brush uses native corners without generating art");
            if(brush!="Dirt path")
            {
                // L-shaped native pond/ledge with both convex and concave corners,
                // clear of the protected player start at (15,15).
                paint.CanvasMap.TestPress(new(8,8),false);paint.CanvasMap.TestDrag(new(18,13));paint.CanvasMap.TestRelease(new(18,13));Pump(paint.Pending);
                log($"{brush} stepped outline unobserved edges: {paint.NativeSeamsBefore} -> {paint.NativeSeamsAfter}");
                Check(paint.ApplyButton.IsEnabled && paint.NativeSeamsAfter<=paint.NativeSeamsBefore &&
                    paint.Output.Values.All(m=>m.Tile>=0&&m.Tile<w.TilesModel.GameCount) && paint.NewTiles.Count==0,
                    "Stepped "+brush+" outline fits native neighbors without new art");
                SavePng(paint.CanvasMap.Bitmap,Path.Combine(folder,"native-"+brush.ToLowerInvariant()+"-stepped.png"));
            }
            paint.Close();Pump(edit);
        }
        var roadEdit=w.ShapePaint("Dirt path");Wait();var road=w.Shapes;Pump(road.Pending);road.Shape.SelectedIndex=1;
        void Stroke(int x,int y,int xx,int yy)
        {road.CanvasMap.TestPress(new(x,y),false);road.CanvasMap.TestDrag(new(xx,yy));road.CanvasMap.TestRelease(new(xx,yy));Pump(road.Pending);}
        Stroke(2,3,14,5);Stroke(10,3,12,14);
        var path=road.Output.Where(k=>k.Value.Terrain=="auto:path").ToDictionary(k=>k.Key,k=>k.Value.Tile);
        log("Bend native ids: "+string.Join(",",path.Values.Distinct()));
        Check(Connected(path.Keys),"Manually painted trail bend stays connected");
        Check(path.Values.All(roadIds.Contains),"Trail bends never substitute unrelated scenery");
        Check(path.Values.Any(id=>id is 163 or 511 or 452 or 164),"Bend uses a native inward corner");
        SavePng(road.CanvasMap.Bitmap,Path.Combine(folder,"native-trail-bend.png"));
        road.Close();Pump(roadEdit);
    }
}
