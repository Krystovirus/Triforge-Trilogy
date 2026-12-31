using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor.Views
{
    public sealed partial class MainWindow
    {
        internal sealed partial class ShapeWindow
        {
            internal void TestMosaic(Dictionary<PixelPoint,int> floor)
            {
                _regionDraft=floor;
                Refresh();
            }
            internal bool TestFloor(int t)=>RegionalGround(t);
            internal void RestrictMosaic()=>_drawnArea.IsChecked=true;
            internal bool TestNarrowPath()
            {
                var cells=new HashSet<PixelPoint>();
                for(int y=1;y<10;y++)for(int x=1;x<10;x++)if(x!=5 || y==5)cells.Add(new(x,y));
                var roots=new HashSet<PixelPoint>();
                return !ReserveRoots(cells,roots,new(5,5),1,1) && ReserveRoots(cells,roots,new(2,4),2,1) &&
                    !ReserveRoots(cells,roots,new(3,5),1,1);
            }
            internal bool SameType(int before,int after)
            {
                int i=after-BookMap.OwnBase;
                int behavior=i<0?-1:i<(Existing?.Count??0)?_existingTypes?.ElementAtOrDefault(i)??0:_extraTypes.GetValueOrDefault(i);
                return _w._tiles.Types(before).All(t=>t==behavior);
            }
            internal void TestPairs(string folder,Action<string> log)
            {
                var colors=Enumerable.Range(1,14).Concat(Enumerable.Range(32,6)).Append(Sample+198).ToArray();
                int n=colors.Length,size=32*n;
                var art=new uint[size*size];
                int tests=0,different=0,zero=0;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                for(int mode=0;mode<4;mode++)
                {
                    int Kind(int i,int j)=> (mode switch{0=>i<=0,1=>j<=0,2=>i<=0 && j<=0,_=>(i<=0)==(j<=0)})?colors[x]:colors[y];
                    bool changed=false;
                    for(int j=0;j<2;j++)for(int i=0;i<2;i++)
                    {
                        var p=new PixelPoint(2*x+i,2*y+j);
                        var kinds=Enumerable.Range(0,9).Select(k=>Kind(i+k%3-1,j+k/3-1)).ToArray();
                        var inks=kinds.Select(k=>RegionalFloor(k,p,52)).ToArray();
                        var pixels=RegionEdge(p,kinds,inks,new bool[9]);
                        if(pixels.Any(c=>c>>24!=255))zero++;
                        if(!pixels.AsSpan().SequenceEqual(inks[4]))changed=true;
                        if(mode==2)
                            for(int row=0;row<16;row++)Array.Copy(pixels,row*16,art,(p.Y*16+row)*size+p.X*16,16);
                    }
                    if(x==y)continue;
                    tests++;
                    if(changed)different++;
                    else if((colors[x],colors[y]) is not ((Glade,Local) or (Local,Glade)))
                        throw new Exception($"Missing contact {colors[x]} to {colors[y]} mode {mode}");
                }
                Controls.Png.Write(Path.Combine(folder,"pairs.png"),art,size,size);
                log($"LAB ordered contacts {tests}, rendered transitions {different}, transparent ground tiles {zero}");
                if(zero!=0 || tests!=1680)throw new Exception("Incomplete floor");
                // Every arrangement of the eight neighbors around a given
                // square, for every ordered pair. Includes needle tips,
                // single-cell islands, diagonal touches and both saddles.
                var ids=new int[9];
                var samples=new uint[9][];
                var plain=new bool[9];
                int masks=0;
                var inksByKind=colors.ToDictionary(c=>c,c=>RegionalFloor(c,new(11,12),52));
                foreach(int a in colors)foreach(int b in colors)
                {
                    if(a==b)continue;
                    for(int mask=0;mask<256;mask++)
                    {
                        for(int k=0;k<9;k++)
                        {
                            int bit=k>4?k-1:k;
                            ids[k]=k==4 || (mask&(1<<bit))==0?a:b;
                            samples[k]=inksByKind[ids[k]];
                        }
                        var result=RegionEdge(new(mask%16,mask/16),ids,samples,plain);
                        if(result.Any(c=>c>>24!=255) || mask==0 && !result.AsSpan().SequenceEqual(samples[4]))
                            throw new Exception($"Broken mask {a} / {b} / {mask}");
                        masks++;
                    }
                }
                log($"LAB {masks} neighborhood masks, solid pixels and uniform interiors preserved");
                if(masks!=107520)throw new Exception("Incomplete neighborhood sweep");
            }
        }
    }
}
namespace Triforge.Editor
{
    internal static partial class SelfTest
    {
        private static void MosaicTest(MainWindow w,string folder,string assets,Action<string> log)
        {
            int faults=0;
            void Check(bool ok,string note){log((ok?"PASS ":"FAULT ")+note);if(!ok)faults++;}
            void Wait()=>Pump(Task.Delay(100));
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            w.DecorModel.Depth.Clear();
            var action=w.ShapePaint();Wait();var d=w.Shapes;
            void Open(string tool){d.Material.SelectedItem=tool;Pump(d.Pending);}
            void Again(string tool){action=w.ShapePaint();Wait();d=w.Shapes;Open(tool);}
            void Finish(bool commit)
            {
                if(commit && d.ApplyButton.IsEnabled)Click(d.ApplyButton);else d.Close();
                Pump(action);Wait();
            }
            void SnapMap(string name){Wait();Snap(d,Path.Combine(folder,name+".png"));}
            void Refine(int biome,int scope)
            {
                d.Climate.SelectedIndex=biome;d.Scope.SelectedIndex=scope;Click(d.Improve);Pump(d.Pending);
            }
            void Draw(int x,int y,int x2,int y2,int shape=1)
            {
                d.Shape.SelectedIndex=shape;
                d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(x2,y2));d.CanvasMap.TestRelease(new(x2,y2));
                Pump(d.Pending);
            }
            Open("Blend biomes");
            var zones=new Dictionary<PixelPoint,int>();
            for(int y=0;y<30;y++)for(int x=0;x<30;x++)
            {
                int f=y*5/30*4+x*4/30;
                zones[new(x,y)]=f<13?f+2:f<19?32+f-13:298;
            }
            d.TestMosaic(zones);Pump(d.Pending);
            Check(d.TestNarrowPath(),"Single-cell choke point and neighboring root clearance");
            Check(d.ApplyButton.IsEnabled && d.Output.Count==900,"Mixed 20-surface field");
            d.TestPairs(folder,log);SnapMap("mixed");Finish(true);
            var mixed=(int[,])w.OpenTiles.Clone();
            Again("Wilderness");
            for(int c=0;c<12;c++)
            {
                Refine(c,3);
                int n=d.Output.Count(t=>t.Value.Tile!=mixed[t.Key.Y,t.Key.X]);
                log($"LAB mixed ground {c}: {n} changes, {d.Extra.Count} tiles");
                Check(n>0,"Ground-only on regional map "+c);
                if(c==0)SnapMap("ground");
                Refine(c,1);
                Check(d.ApplyButton.IsEnabled && d.Output.Values.All(m=>m.Terrain=="wild:plant"),"Plant-only scope "+c);
                Refine(c,2);
                Check(d.ApplyButton.IsEnabled && d.Output.Values.All(m=>m.Terrain=="wild:tree"),"Tree-only scope "+c);
                Refine(c,0);
                Check(d.ApplyButton.IsEnabled && !d.Output.Values.Any(m=>m.Terrain is "auto:lake" or "dark:pool"),"Mixed refine "+c);
                Check(!d.Output.Values.Any(m=>m.Biome==13 && (m.Plant!=0 || m.Tile!=m.Under && m.Terrain=="wild:tree")),"Clear paving "+c);
                if(c==0||c==10)SnapMap("mixed-"+c);
            }
            Finish(false);
            Check(mixed.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Cancel mixed pass");
            Again("Wilderness");Refine(0,3);
            Check(d.Output.All(t=>t.Value.RefineBase==mixed[t.Key.Y,t.Key.X]+1),"Original substrates retained");
            Finish(true);
            var applied=(int[,])w.OpenTiles.Clone();
            Check(!applied.Cast<int>().SequenceEqual(mixed.Cast<int>()),"Committed ground");
            Pump(w.UndoStep(true));Wait();
            Check(mixed.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo ground");
            Pump(w.UndoStep(false));Wait();
            Check(applied.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Redo ground");
            Check(w.Save(),"Save ground");
            var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
            reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
            Check(applied.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()),"Reopen ground");
            var original=w;w=reload;
            Again("Wilderness");Refine(0,3);
            Check(d.Output.Count==0 && d.Extra.Count==0,"Same seed never compounds detail or burns slots");
            d.WildSeed.Value=721;Pump(d.Pending);
            Check(d.Output.Count>0 && d.Output.All(t=>t.Value.RefineBase==mixed[t.Key.Y,t.Key.X]+1),"Reroll from saved originals");
            d.RestrictMosaic();d.Shape.SelectedIndex=1;
            d.CanvasMap.TestPress(new(4,5),false);d.CanvasMap.TestDrag(new(20,22));d.CanvasMap.TestRelease(new(20,22));Pump(d.Pending);
            Check(d.Output.Count>0 && d.Output.Keys.All(p=>p.X>=4 && p.Y>=5 && p.X<=20 && p.Y<=22),"Refine stays inside selection");
            Finish(false);w=original;reload.Close();
            // A map painted from an existing custom sheet, with no saved biome identities.
            w.DecorModel.Depth.Clear();
            Again("Wilderness");Refine(0,3);
            Check(d.Output.Count>0 && d.Output.Values.All(m=>m.RefineBase>BookMap.OwnBase),"Unmarked custom floor");
            log($"LAB unmarked custom: {d.Output.Count} changed, {d.Extra.Count} tiles");
            SnapMap("custom");Finish(false);
            // Raw custom tiles, four sharp quadrants with one-tile inlets.
            w.SetTool(PaintTool.Rectangle);
            void Stamp(int x,int y,int x2,int y2,int tile)
            {
                w.TestSetBrush(new[,]{{tile}});
                w.MapGrid.TestPress(new(x,y),false);w.MapGrid.TestDrag(new(x2,y2));w.MapGrid.TestRelease(new(x2,y2));
                Wait();
            }
            Stamp(0,0,14,14,mixed[2,3]);Stamp(15,0,29,14,mixed[2,26]);
            Stamp(0,15,14,29,mixed[14,3]);Stamp(15,15,29,29,mixed[14,26]);
            Stamp(15,10,15,10,mixed[2,3]);w.SetTool(PaintTool.Pencil);
            Check(w.OpenTiles.Cast<int>().Distinct().Count()==4,"Four plain custom textures");
            Again("Wilderness");Refine(0,3);
            Check(d.Output.Keys.Count(p=>p.X==14 || p.X==15)>30,"Real custom seam is softened");
            SnapMap("raw-seam");Finish(false);
            int scene=w.MakeField("Refine crossing",0,30,30,44);
            Pump(w.Open(Find(w.Maps,MapKind.Field,scene)));Wait();
            Again("Blend biomes");
            var landscape=new Dictionary<PixelPoint,int>();
            for(int y=0;y<30;y++)for(int x=0;x<30;x++)
            {
                double lake=Math.Pow((x-17)/8.5,2)+Math.Pow((y-23)/6.5,2);
                double bend=Math.Sin(y*.46)*1.8+Math.Sin(x*.63);
                int code=lake<.75+bend*.06?5:lake<1.54+bend*.08?4:
                    y<13+bend && x<10+bend?3:y<10+bend && x>20+bend?2:
                    x>22+bend || x<4+bend || y<4+bend?8:9;
                landscape[new(x,y)]=code;
            }
            d.TestMosaic(landscape);Pump(d.Pending);Finish(true);
            Again("Hills & ramps");d._size.Value=3;
            Draw(2,3,10,15);Draw(19,3,27,15);d.HillTool.SelectedIndex=MainWindow.OpenRamp;Draw(4,13,6,17);Draw(22,13,24,17);
            Finish(true);
            Again("Dirt path");d._size.Value=3;Draw(6,9,23,9,0);
            Check(d.Output.Values.Any(m=>m.Crossing!=null),"Bridge fixture");Finish(true);
            Again("Lake");Draw(12,19,23,27,2);Finish(true);
            Again("Dirt path");d._size.Value=2;Draw(5,17,5,26,0);Finish(true);
            var marked=w.DecorModel.Depth[$"{0x100000+scene}/0/30/30"];
            var locked=marked.Where(k=>k.Value.Crossing!=null || k.Value.Ramp ||
                k.Value.Terrain is "auto:lake" or "auto:path").Select(k=>new PixelPoint(k.Key&65535,k.Key>>16)).ToHashSet();
            var faces=marked.Where(k=>k.Value.Terrain=="auto:hill" && k.Value.Surface>0).ToDictionary(
                k=>new PixelPoint(k.Key&65535,k.Key>>16),k=>k.Value);
            Check(marked.Values.Any(m=>m.Ramp) && marked.Values.Any(m=>m.Terrain=="auto:path") &&
                marked.Values.Any(m=>m.Terrain=="auto:lake"),"Lake, ramps and trail fixture");
            Again("Wilderness");
            SnapMap("landscape-preview");
            foreach(int c in new[]{0,11})
            {
                Refine(c,0);
                Check(d.Output.Count>0 && !d.Output.Keys.Any(locked.Contains) && !d.Canopy.Keys.Any(locked.Contains),
                    "Preserve bridge, banks, ramps and path "+c);
                Check(faces.Count>0 && faces.All(k=>!d.Output.TryGetValue(k.Key,out var m) ||
                    (k.Value.Tile,k.Value.Surface,k.Value.Rise,k.Value.HillBase,k.Value.Ivy)==(m.Tile,m.Surface,m.Rise,m.HillBase,m.Ivy)),
                    "Tree overhangs keep all cliff ground and collision masks "+c);
                SnapMap("crossing-"+c);
            }
            Finish(false);
            foreach(int look in new[]{0,3,44,48,60,64,67,108,112,124})
            {
                int id=w.CopyArea(look);
                Pump(w.Open(Find(w.Maps,MapKind.Field,id)));Wait();
                var before=(int[,])w.OpenTiles.Clone();
                Again("Wilderness");Refine(0,3);
                int count=d.Output.Count,bad=0,green=0,solid=0;
                foreach(var (p,m) in d.Output)
                {
                    int t=before[p.Y,p.X];
                    if(t==m.Tile)continue;
                    if(!d.TestFloor(t))bad++;
                    if(!d.SameType(t,m.Tile))solid++;
                    if(m.Tile==52 && t!=52)green++;
                }
                log($"LAB map {look}: {count} output, {bad} nonfloor, {solid} collision changes, {green} forced grass");
                Check(count>0 && bad==0 && solid==0 && green==0 && d.Canopy.Count==0,"Protected copied floor "+look);
                if(look is 3 or 48 or 60 or 112)SnapMap("original-"+look);
                Refine(look>=64?11:0,0);
                Check(d.Output.Count>0 && d.Output.Keys.All(p=>d.TestFloor(before[p.Y,p.X])) &&
                    !d.Output.Values.Any(m=>m.WaterArt || m.Ramp),"Refine all on copied field "+look);
                if(look is 0 or 48 or 112)SnapMap("grown-"+look);
                Finish(false);Check(before.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Copy unchanged "+look);
            }
            if(faults>0)throw new Exception($"{faults} mosaic checks failed");
        }
    }
}
