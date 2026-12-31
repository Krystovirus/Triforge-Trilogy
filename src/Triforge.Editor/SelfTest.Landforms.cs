using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void LandformsTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(120));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Image(string name){Wait();Snap(w,Path.Combine(folder,name+".png"));}
        w.DecorModel.Depth.Clear();
        Task action=null;
        MainWindow.ShapeWindow d=null;
        void Ready()
        {
            Pump(d.Pending);
            if(d.Studio)log("Preview "+d.GeneratorStatus.Text);
            log("Output "+d.Output.Count+" heights "+d.Output.Values.Count(m=>m.Rise>0)+" paths "+d.Output.Values.Count(m=>m.Terrain=="auto:path"));
        }
        void Open(string name="Wilderness"){action=w.ShapePaint(name);Wait();d=w.Shapes;Ready();}
        void Drag(int x,int y,int u,int v)
        {
            d.Shape.SelectedIndex=1;
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(u,v));d.CanvasMap.TestRelease(new(u,v));Ready();
        }
        void End(bool apply)
        {
            if(apply){Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);Click(d.ApplyButton);}else d.Close();
            Pump(action);Wait();
        }
        void Studio(){w.OpenGenerator();d=w.Shapes;Ready();}
        void Stop(){w.FinishGenerator(false);Wait();}
        void Bare()
        {
            foreach(string dial in new[]{"Lake size","Rivers","Connections","Tree density","Flowers","Underbrush","Rocks","Crystals","Cliffs","Vines"})
                d.Sliders[dial].Value=0;
        }
        Open("Blend biomes");d.RegionPicker.SelectedIndex=6;Drag(0,0,29,29);End(true);
        Studio();Bare();d.Sliders["Hill frequency"].Value=93;d.Sliders["Cleanup"].Value=100;Ready();
        Check(d.Output.Values.Count(m=>m.Rise>0 && m.Biome>0)>100,"Hills can rise on a painted biome without erasing it");
        d.CreateHills.IsChecked=false;Ready();
        Check(!d.Output.Values.Any(m=>m.Rise>0),"Create hills change invalidates cached layout");
        d.OverwriteTerrain.IsChecked=true;d.Sliders["Coverage"].Value=50;Ready();
        Check(d.Output.Count is >=420 and <=460,"Replacement coverage is applied exactly once");
        Stop();Pump(w.UndoStep(true));Wait();
        Open("Hills & ramps");Drag(1,1,25,25);End(true);
        Open("Biome brush");d.Species.SelectedIndex=3;Drag(4,4,22,22);End(true);
        var forest=w.DecorModel.Depth["1048577/0/30/30"].Where(k=>k.Value.Stamp!=null && k.Value.Rise>0).ToArray();
        Studio();Bare();d.CreateHills.IsChecked=false;d.OverwriteHeight.IsChecked=true;Ready();
        Check(forest.Length>0 && forest.All(k=>d.Output.TryGetValue(new(k.Key&65535,k.Key>>16),out var m) &&
            m.Rise==0 && m.Stamp==k.Value.Stamp && m.Crown==k.Value.Crown && (m.Tile==m.Under)==(k.Value.Tile==k.Value.Under)),
            "Flattening keeps hill trees, sorted crowns and solid trunks");
        Check(!d.Output.Values.Any(m=>m.Rise>0),"Whole-field flatten leaves no ring of walls around the start");
        Stop();Pump(w.UndoStep(true));Pump(w.UndoStep(true));Wait();
        Open("Hills & ramps");Drag(2,2,12,12);d.HillTool.SelectedIndex=1;Drag(4,4,10,9);
        d.HillTool.SelectedIndex=MainWindow.OpenRamp;Drag(6,10,8,13);End(true);
        Open("Lake");Drag(17,2,27,12);End(true);
        Open("Dirt path");Drag(2,17,27,19);End(true);
        Open("Biome brush");d.Species.SelectedIndex=3;Drag(2,21,13,28);End(true);
        w.SetLayer(EditLayer.Upper);w.TestSetBrush(new[,]{{54}});w.SetTool(PaintTool.Pencil);
        w.MapGrid.TestPress(new(23,25),false);w.MapGrid.TestRelease(new(23,25));w.SetLayer(EditLayer.Lower);Wait();
        var before=w.DecorModel.ToJson();var low=(int[,])w.OpenTiles.Clone();var top=(int[,])w.OpenUpper.Clone();
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        bool Untouched()=>Same(low,w.OpenTiles) && Same(top,w.OpenUpper) && w.DecorModel.ToJson()==before;
        var marks=w.DecorModel.Depth["1048577/0/30/30"].ToDictionary(k=>new PixelPoint(k.Key&65535,k.Key>>16),k=>k.Value);
        var hills=marks.Where(k=>k.Value.Rise>0).Select(k=>k.Key).ToHashSet();
        var water=marks.Where(k=>k.Value.Terrain=="auto:lake").Select(k=>k.Key).ToHashSet();
        var roads=marks.Where(k=>k.Value.Terrain=="auto:path").Select(k=>k.Key).ToHashSet();
        var trunks=marks.Where(k=>k.Value.Stamp!=null).Select(k=>k.Key).ToHashSet();
        Check(hills.Count>80 && water.Count>70 && roads.Count>32 && trunks.Count>0 && top[25,23]==54,"Saved landscape fixture");
        Studio();Image("options");
        Check(!d.Output.Keys.Any(marks.ContainsKey),"Default protects the saved landscape");
        d.Locks["Elevation"].IsChecked=true;
        Check(!d.CreateHills.IsEnabled && !d.OverwriteHeight.IsEnabled && !d.OverwriteTerrain.IsEnabled,"Locked preview prevents changes to the footprint");
        d.Locks["Elevation"].IsChecked=false;
        Check(d.CreateHills.IsEnabled && d.OverwriteTerrain.IsEnabled,"Unlock restores replacement controls");
        Bare();d.CreateHills.IsChecked=false;d.OverwriteHeight.IsChecked=true;Ready();
        Check(hills.All(p=>d.Output.TryGetValue(p,out var m) && m.Rise==0 && !m.Ramp && m.Surface<=0),"Height only flattens the old hill and opens walls");
        Check(!water.Concat(roads).Concat(trunks).Any(d.Output.ContainsKey),"Height only preserves water, paths and trees");
        d.OverwriteHeight.IsChecked=false;d.OverwriteTerrain.IsChecked=true;Ready();
        Check(!hills.Any(d.Output.ContainsKey),"Terrain only preserves hill, tiers and ramp");
        Check(water.Concat(roads).All(p=>d.Output.TryGetValue(p,out var m) && m.Terrain is not ("auto:lake" or "auto:path") && m.Surface<=0),"Remove saved water and path collision");
        Check(trunks.All(p=>d.Output.ContainsKey(p) && d.Canopy.GetValueOrDefault(p,-1)==-1),"Clear generated trees as units");
        Check(!d.Output.ContainsKey(new(23,25)) && !d.Canopy.ContainsKey(new(23,25)),"Custom upper tile preserved");
        d.OverwriteHeight.IsChecked=true;d.CreateHills.IsChecked=true;d.Sliders["Hill frequency"].Value=93;
        d.Sliders["Height"].Value=3;d.Sliders["Steepness"].Value=90;d.WildSeed.Value=4709;Ready();Image("rebuilt");
        var rises=d.Output.Where(k=>k.Value.Rise>0).ToDictionary(k=>k.Key,k=>(k.Value.Rise,k.Value.Ramp,k.Value.Surface));
        Check(rises.Values.Any(m=>m.Rise>1) && rises.Values.Any(m=>m.Ramp && m.Surface==0),"Regenerate walkable terraces on saved terrain");
        Check(rises.Keys.Any(p=>water.Contains(p)||roads.Contains(p)) && hills.Any(p=>!rises.ContainsKey(p)),"New hills replace old materials and heights");
        Check(Untouched(),"Rebuild preview is private");
        d.Sliders["Coverage"].Value=0;Ready();
        Check(d.Output.Count==0 && d.Canopy.Count==0 && !d.ApplyButton.IsEnabled,"No clearing at zero coverage");
        d.Sliders["Coverage"].Value=100;Ready();
        Check(rises.Count==d.Output.Values.Count(m=>m.Rise>0) && rises.All(k=>d.Output.TryGetValue(k.Key,out var m) && (m.Rise,m.Ramp,m.Surface)==k.Value),"Same seed restores the same heights and routes");
        d.Sliders["Coverage"].Value=57;Ready();
        var selected=marks.Keys.Where(d.Output.ContainsKey).ToHashSet();
        d.Locks["Ground"].IsChecked=true;d.WildSeed.Value=806;Ready();
        Check(selected.Count>0 && selected.SetEquals(marks.Keys.Where(d.Output.ContainsKey)),"Ground lock retains the exact partial replacement boundary");
        d.Locks["Ground"].IsChecked=false;d.Sliders["Coverage"].Value=100;
        d.Sliders["Hill frequency"].Value=61;d.Sliders["Height"].Value=2;d.Sliders["Steepness"].Value=48;
        d.Sliders["Lake size"].Value=50;d.Sliders["Tree density"].Value=57;d.Sliders["Flowers"].Value=35;
        d.Sliders["Underbrush"].Value=25;d.Sliders["Vines"].Value=81;d.Sliders["Connections"].Value=2;
        d.Sliders["Rocks"].Value=18;Ready();Image("landforms");
        Check(d.Output.Values.Any(m=>m.Rise>0) && d.Output.Values.Any(m=>m.Terrain=="auto:lake") &&
            d.Output.Values.Any(m=>m.Terrain=="auto:path"),"Regenerate hills, water and paths together");
        d.Compare.IsChecked=true;Ready();Check(!d.ApplyButton.IsEnabled && Untouched(),"Original comparison never clears the field");
        Stop();Check(Untouched(),"Cancel preserves the field");
        Open();d.OverwriteTerrain.IsChecked=true;Ready();
        Check(!d.Output.Keys.Any(hills.Contains) && water.All(d.Output.ContainsKey),"Wilderness repaints water without editing the saved hill");
        End(false);
        Open();d._drawnArea.IsChecked=true;d.OverwriteHeight.IsChecked=true;Drag(1,1,13,13);
        Check(hills.All(p=>d.Output.TryGetValue(p,out var m) && m.Rise==0),"Drawn area supports flatten");
        Check(d.Output.Keys.Concat(d.Canopy.Keys).All(p=>p.X is >=1 and <=13 && p.Y is >=1 and <=13),"Drawn area bounds");
        End(false);
        Open();d._drawnArea.IsChecked=true;d.OverwriteHeight.IsChecked=d.OverwriteTerrain.IsChecked=true;
        Drag(7,1,22,20);
        Check(d.Output.Keys.Concat(d.Canopy.Keys).All(p=>p.X is >=7 and <=22 && p.Y is >=1 and <=20),
            "Cut shores, paths and cliffs stay within the drawn area");
        Check(d.Output.Any(k=>k.Key.X==7 && k.Value.Rise>0 && k.Value.Surface>0) &&
            d.Output.Any(k=>k.Key.X==22 && k.Value.Terrain=="auto:lake" && k.Value.Detail>=0),
            "A partial overwrite seals the new ledge and bank");
        Snap(d,Path.Combine(folder,"cut.png"));End(false);
        Open();d.OverwriteTerrain.IsChecked=true;d.OverwriteHeight.IsChecked=true;d.CreateHills.IsChecked=true;Ready();
        Snap(d,Path.Combine(folder,"wilderness.png"));
        Check(d.Output.Values.Any(m=>m.Rise>0 && m.Ramp) && d.Output.Values.Any(m=>m.Rise>0 && m.Surface>0),"Wilderness hills and ramps");
        d.Climate.SelectedIndex=11;Ready();
        Check(d.Output.Values.Any(m=>m.Rise>0) && !d.Output.Values.Any(m=>m.Ramp && m.Plant>0),"Crystal fen hills and clear ramps");
        End(false);Check(Untouched(),"Wilderness cancel");
        Studio();Bare();d.OverwriteHeight.IsChecked=d.OverwriteTerrain.IsChecked=true;
        d.Sliders["Hill frequency"].Value=80;d.WildSeed.Value=441;Ready();Click(d.ApplyButton);Pump(w.GeneratorCommit);Wait();
        Check(!Untouched() && w.OpenUpper[25,23]==54,"Commit both changes without losing artwork");
        var applied=w.DecorModel.ToJson();var lower=(int[,])w.OpenTiles.Clone();var upper=(int[,])w.OpenUpper.Clone();
        Pump(w.UndoStep(true));Wait();Check(Untouched(),"Undo restores every tile and height mark");
        Pump(w.UndoStep(false));Wait();Check(w.DecorModel.ToJson()==applied && Same(lower,w.OpenTiles) && Same(upper,w.OpenUpper),"Redo restores the preview");
        Check(w.Save(),"Save replacement");
        var reopened=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(reopened.OpenNode));Wait();
        Check(reopened.DecorModel.ToJson()==applied && Same(lower,reopened.OpenTiles) && Same(upper,reopened.OpenUpper),"Elevation, artwork and masks round trip");
        reopened.Close();
    }
}
