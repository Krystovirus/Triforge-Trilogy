using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void FloraTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string what){log((ok?"PASS ":"FAIL ")+what);if(!ok)throw new Exception(what);}
        void Wait()=>Pump(Task.Delay(130));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        w.DecorModel.Depth.Clear();
        var action=w.ShapePaint();Wait();var d=w.Shapes;
        void Ready(){Pump(d.Pending);Wait();}
        void Capture(string name)=>SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,name+".png"));
        void Stroke(int x,int y,int u,int v)
        {
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(u,v));d.CanvasMap.TestRelease(new(u,v));Ready();
        }
        void Again(string style,int s=1)
        {
            action=w.ShapePaint();Wait();d=w.Shapes;d.Material.SelectedItem=style;d.Shape.SelectedIndex=s;
        }
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);
            Click(d.ApplyButton);Pump(action);Wait();
        }
        void Cancel(){d.Close();Pump(action);Wait();}
        d.DarkCollection.SelectedIndex=1;d.Material.SelectedItem="Wilderness";Ready();
        var images=new uint[4*104*3*96];
        var checks=new HashSet<string>[3]{new(),new(),new()};
        var rootMasks=new HashSet<string>();
        void Portrait(int family)
        {
            int x0=104*(family%4),y0=96*(family/4);
            for(int j=0;j<96;j++)for(int i=0;i<104;i++)
                images[(y0+j)*416+x0+i]=i==0 || j==0?0xff302828u:family>=8?0xff465043u:d.SourceGrass;
            void Blit(int x,int y,int part,int width,uint[] art)
            {
                string fingerprint=Convert.ToBase64String(System.Runtime.InteropServices.MemoryMarshal.AsBytes(art.AsSpan()));
                Check(checks[part].Add(fingerprint) && art.Any(c=>c==0) && art.Any(c=>c!=0),"Distinct transparent art "+family+"/"+part);
                for(int k=0;k<art.Length;k++)if(art[k]!=0)images[(y0+y+k/width)*416+x0+x+k%width]=art[k];
            }
            var tree=d.RegionalTree(family,1);
            string mask=string.Concat(tree.Skip(64*56).Select(c=>c==0?'.':'#'));
            Check(rootMasks.Add(mask),"Unique root silhouette "+family);
            for(int v=0;v<4;v++)
            {
                var pixels=d.RegionalTree(family,v);
                Check(Enumerable.Range(48,16).All(y=>Enumerable.Range(17,30).Any(x=>pixels[y*64+x]!=0)) &&
                    pixels.Skip(64*64).Any(c=>c!=0),"Anchored trunk "+family+"/"+v);
            }
            var bands=tree.Take(44*64).Where(c=>c!=0).GroupBy(c=>c).Select(g=>g.Count()).OrderDescending().ToArray();
            Check(bands.Length>2 && bands[1]>90,"Shaded canopy "+family);
            Blit(6,8,0,64,tree);
            Blit(78,29,1,16,d.RegionalProp(family,27,0));
            Blit(78,56,2,16,d.RegionalProp(family,26,1));
        }
        for(int family=0;family<11;family++)
        {
            d.Climate.SelectedIndex=family;Ready();Portrait(family);Capture("field-"+family);
            log("Flora "+family+" "+string.Join(" ",d.Output.Values.GroupBy(m=>m.Plant).Select(g=>g.Key+"="+g.Count())));
            Check(d.ApplyButton.IsEnabled && d.Output.Values.Any(m=>m.Terrain=="wild:tree" && m.Plant is 0 or 23 && m.Tile!=m.Under),"Standing trees "+family);
            foreach(var kind in new[]{26,27})Check(d.Output.Values.Any(m=>m.Plant==kind && m.Tile==m.Under && m.Detail>=0),"Living pickup "+family+"/"+kind);
        }
        var donor=d.WildTree(3,0);
        for(int y=0;y<96;y++)for(int x=0;x<104;x++)
        {
            int sx=x-20,sy=y-8;
            uint c=(uint)sx<64 && (uint)sy<80?donor[sy*64+sx]:0;
            images[(192+y)*416+312+x]=c!=0?c:x==0||y==0?0xff302828u:d.SourceGrass;
        }
        Controls.Png.Write(Path.Combine(folder,"families-1x.png"),images,416,288);
        var scale=new uint[832*576];
        for(int j=0;j<576;j++)for(int i=0;i<832;i++)scale[j*832+i]=images[j/2*416+i/2];
        Controls.Png.Write(Path.Combine(folder,"families.png"),scale,832,576);
        Cancel();
        Again("Blend biomes");d.RegionPicker.SelectedIndex=4;Stroke(0,0,14,29);
        d.RegionPicker.SelectedIndex=2;Stroke(15,0,29,29);Commit();
        Again("Hills & ramps",2);d.HillTool.SelectedIndex=0;Stroke(1,1,28,16);
        d.HillTool.SelectedIndex=MainWindow.OpenRamp;d.Shape.SelectedIndex=1;Stroke(13,11,16,17);
        var heights=d.Output.ToDictionary(e=>e.Key,e=>e.Value);
        Check(heights.Values.Any(m=>m.Ramp),"Ramp fixture");Commit();
        Again("Cliff");Stroke(2,21,10,28);Commit();
        Again("Biome brush");d.Species.SelectedIndex=30;Stroke(0,0,29,29);Capture("mixed");
        Check(d.Output.Values.Any(m=>m.Plant==86) && d.Output.Values.Any(m=>m.Plant==84),"Match sand and marsh on one stroke");
        for(int f=0;f<11;f++)
        {
            d.GrovePicker.SelectedIndex=f+1;Ready();
            Check(d.ApplyButton.IsEnabled && d.Output.Values.All(m=>m.Plant==80+f && !m.Ramp && m.Surface>0),"Cliff family "+f);
            Check(d.Output.Values.Any(m=>m.Terrain=="auto:cliff") && d.Output.Values.Any(m=>m.Terrain=="auto:hill"),"Both ledge types "+f);
            Check(d.Output.All(e=>!heights.TryGetValue(e.Key,out var old) || old.Tile==e.Value.Tile && old.Surface==e.Value.Surface && !old.Ramp),"Unchanged ledge masks "+f);
            Capture("cliff-"+f);
        }
        d.GrovePicker.SelectedIndex=0;Ready();Commit();
        Again("Biome brush");d.Species.SelectedIndex=27;d.GrovePicker.SelectedIndex=5;Stroke(17,18,28,29);
        Check(d.Output.Values.Any(m=>m.Terrain=="wild:tree" && m.Tile!=m.Under),"Direct tree brush");Commit();
        Again("Biome brush");d.Species.SelectedIndex=29;Stroke(13,21,13,21);
        Check(d.Output[new(13,21)].Plant==26,"Local sandstone");Commit();
        Again("Biome brush");d.Species.SelectedIndex=28;Stroke(16,21,16,21);
        Check(d.Output[new(16,21)].Plant==27,"Local marsh shrub");Commit();
        Again("Biome brush");d.Species.SelectedIndex=27;d.GrovePicker.SelectedIndex=7;Stroke(0,12,11,20);
        Capture("local");Snap(d,Path.Combine(folder,"picker.png"));Cancel();
        var marks=w.DecorModel.ToJson();
        Pump(w.UndoStep(true));Wait();Pump(w.UndoStep(false));Wait();
        Check(w.DecorModel.ToJson()==marks,"Undo and redo regional brush");
        Check(w.Save(),"Save mixed flora");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(reload.DecorModel.ToJson()==marks && reload.OpenTiles.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) &&
            reload.OpenUpper.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Reopen both layers and growth");reload.Close();
        Again("Wilderness");d.Climate.SelectedIndex=4;d.Scope.SelectedIndex=4;Click(d.Improve);Ready();
        Check(d.ApplyButton.IsEnabled && d.Output.Values.All(m=>m.Stamp==null && !m.Ramp && m.Plant is 0 or 26 or 27 or 84),"Regional small growth only");
        Capture("refined");Cancel();
        Again("Hills & ramps");d.HillTool.SelectedIndex=MainWindow.FlattenHill;Stroke(0,0,29,16);
        Check(d.Output.Values.All(m=>m.Rise==0 && m.Plant is not (>=80 and <91)),"Flatten clears face growth");Cancel();
    }
}
