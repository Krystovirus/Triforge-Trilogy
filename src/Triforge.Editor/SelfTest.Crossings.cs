using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void CrossingTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string name){log((ok?"PASS ":"FAIL ")+name);if(!ok)throw new Exception(name);}
        void Wait()=>Pump(Task.Delay(140));
        foreach(bool vertical in new[]{false,true})foreach(bool tunnel in new[]{false,true})
        {
            var route=new FieldTerrain.SpanRoute(new(0,0,vertical?3:12,vertical?12:3,vertical,tunnel,0,-1));
            void Feet(int slot,int u,int v)=>route.Track(slot,vertical?v:u,vertical?u:v);
            byte Probe(int slot,int u,int v,byte attr)=>route.Surface(slot,vertical?v:u,vertical?u:v,attr);
            Feet(-1,-5,24);Feet(16,96,-5);
            for(int i=0;i<=96;i+=4){Feet(-1,i,24);Feet(16,96,Math.Min(i,24));}
            Check(route.Separated(-1,16) && route.Below(-1)==tunnel && route.Below(16)!=tunnel,"Separate overlapping actors");
            Check(route.Covered(-1,vertical?24:96,vertical?96:24)==tunnel &&
                route.Covered(16,vertical?24:96,vertical?96:24)!=tunnel,"Only the lower actor is hidden");
            Check(Probe(-1,96,24,8)==0 && Probe(-1,96,4,0)==1 && Probe(16,96,24,8)==8,"Lane floor, rails and original water");
            for(int i=96;i<=206;i+=4)Feet(-1,i,24);
            Check(Probe(-1,204,24,1)==1 && !route.Separated(-1,16),"Normal collision beyond the exit");
            route.Leave(16);Check(!route.Below(16),"Release a reused slot");
        }
        w.DecorModel.Depth.Clear();
        Snap(w,Path.Combine(folder,"sidebar.png"));
        Task action=null;MainWindow.ShapeWindow d=null;
        void Open(string name="Bridges & tunnels",int mode=0)
        {
            action=w.ShapePaint();Wait();d=w.Shapes;d.Material.SelectedItem=name;d.CrossTool.SelectedIndex=mode;
            d._size.Value=3;Pump(d.Pending);
        }
        void Draw(int x,int y,int x2,int y2,int shape=1)
        {
            d.Shape.SelectedIndex=shape;
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(x2,y2));d.CanvasMap.TestRelease(new(x2,y2));Pump(d.Pending);
            log(d._crossStatus??d.Style);
        }
        void Image(string name){Wait();Snap(d,Path.Combine(folder,name+".png"));}
        void Commit(){Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();}
        void Cancel(){d.Close();Pump(action);Wait();}
        if(Environment.GetCommandLineArgs().Contains("--mouths"))
        {
            void Render(string name)
            {
                var picture=new Picture(30*16*2,18*16*2);
                using(var bitmap=d.CanvasMap.Bitmap.Lock())
                {
                    var line=new byte[30*16*4];
                    for(int y=0;y<picture.Height;y++)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(bitmap.Address+y/2*bitmap.RowBytes,line,0,line.Length);
                        for(int x=0;x<picture.Width;x++)
                            Array.Copy(line,x/2*4,picture.Bgra,(y*picture.Width+x)*4,4);
                    }
                }
                using var view=Controls.Bitmaps.From(picture);
                SavePng(view,Path.Combine(folder,name+".png"));
            }
            Open("Hills & ramps");Draw(6,3,13,13);Draw(17,6,26,11);Commit();
            Open("Dirt path");Draw(4,7,5,16);Draw(14,1,15,8);Draw(20,0,22,5);Draw(21,12,22,16);Draw(22,15,28,16);Commit();
            var floor=(int[,])w.OpenTiles.Clone();
            var ceiling=(int[,])w.OpenUpper.Clone();
            string before=w.DecorModel.ToJson();
            Open("Bridges & tunnels",1);Draw(2,8,15,8,0);
            Check(d.Output.Count==30 && d.Output.Values.All(m=>m.Crossing is {Tunnel:true,Vertical:false}),"Horizontal portals with side roads");Commit();
            Open("Bridges & tunnels",1);Draw(21,2,21,16,0);
            Check(d.Output.Count==24 && d.Output.Values.All(m=>m.Crossing is {Tunnel:true,Vertical:true}),"Vertical portals with front roads");
            Render("mouths");Commit();
            Check(floor.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Tunnel blend keeps all floor tiles");
            var tops=(int[,])w.OpenUpper.Clone();
            Open("Bridges & tunnels",3);Draw(3,1,27,16);
            Check(d.Output.Count==54 && d.Canopy.All(k=>k.Value==tops[k.Key.Y,k.Key.X]),"Four mouths replay identically after Apply");
            int rim=0;
            foreach(var (p,m) in d.Output)
            {
                var c=m.Crossing;
                var art=c.Art<0?null:d.GroundPixels(c.Art);
                var previous=c.Previous<0?null:d.GroundPixels(c.Previous);
                if(c.Art>=0 && art==null || c.Previous>=0 && previous==null)throw new Exception("Missing tunnel artwork");
                for(int i=0;i<256;i++)
                {
                    int x=(p.X-c.X)*16+i%16,y=(p.Y-c.Y)*16+i/16;
                    if(x>0 && x<c.W*16-1 && y>0 && y<c.H*16-1)continue;
                    if((art?[i]??0)!=(previous?[i]??0))throw new Exception("Tunnel cut through the original border");
                    rim++;
                }
            }
            Check(rim==2*(10+8+3+3)*16-8,"All four openings meet their original edges pixel for pixel");
            Render("reblended");Cancel();
            Pump(w.UndoStep(true));Wait();Pump(w.UndoStep(true));Wait();
            Check(before==w.DecorModel.ToJson() && ceiling.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Undo restores all road and hill details");
            Pump(w.UndoStep(false));Wait();Pump(w.UndoStep(false));Wait();
            Check(tops.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Redo restores both tunnels");
            return;
        }
        Open("Hills & ramps");Draw(2,3,10,15);Draw(19,3,27,15);Draw(5,20,24,26);
        d.HillTool.SelectedIndex=MainWindow.OpenRamp;Draw(4,13,6,17);Draw(22,13,24,17);
        Image("before");Commit();
        bool river=Environment.GetCommandLineArgs().Contains("--river");
        if(river)
        {
            Open("Lake");Draw(12,2,17,16);Commit();
        }
        else
        {
            Open("Dirt path");Draw(13,2,15,16);
            Check(d.Output.Values.Any(m=>m.Terrain=="auto:path"),"Ordinary valley trail");Commit();
        }
        var hill=w.DecorModel.ToJson();var lower=(int[,])w.OpenTiles.Clone();
        var previousUpper=(int[,])w.OpenUpper.Clone();
        Open("Dirt path");Draw(6,9,23,9,0);Image("bridge");
        Check(d.Output.Count>=21 && d.Output.Values.All(m=>m.Crossing is {Vertical:false,Tunnel:false}),"Path snaps to a bridge");
        Check(d.Output.Values.Any(m=>m.Surface>0) && d.Output.Values.Any(m=>m.Rise==0),"Original ledges and valley retained");
        Check(d.Output[new(14,9)].Terrain==(river?"auto:lake":"auto:path"),"Retain the underlying material");
        Commit();
        var built=w.DecorModel.ToJson();
        Check(lower.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Lower terrain unchanged");
        int deck=w.OpenUpper[9,14];
        w.TestSetBrush(new[,]{{53}});w.MapGrid.TestPress(new(14,9),false);w.MapGrid.TestRelease(new(14,9));Wait();
        Check(w.DecorModel.ToJson()==built && w.OpenTiles[9,14]==lower[9,14],"Pencil protects the ground under a bridge");
        w.SetLayer(EditLayer.Upper);w.SetTool(PaintTool.Eraser);
        w.MapGrid.TestPress(new(14,9),false);w.MapGrid.TestRelease(new(14,9));Wait();
        Check(deck>=0 && w.OpenUpper[9,14]==deck,"Single eraser cannot break a span");
        w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Pencil);
        Pump(w.UndoStep(true));Wait();Check(w.DecorModel.ToJson()==hill,"Undo bridge");Pump(w.UndoStep(false));Wait();
        Check(w.DecorModel.ToJson()==built,"Redo bridge");
        Open();Draw(6,9,23,9,0);Check(!d.ApplyButton.IsEnabled,"Prevent stacked spans");Cancel();
        Open("Bridges & tunnels",2);Draw(14,9,14,9);Commit();
        Check(w.DecorModel.ToJson()==hill && previousUpper.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),
            "Lift whole bridge and restore marks and upper artwork");Pump(w.UndoStep(true));Wait();
        Open("Bridges & tunnels",1);Draw(14,18,14,28,0);Image("tunnel");
        Check(d.Output.Count>=15 && d.Output.Values.All(m=>m.Crossing is {Vertical:true,Tunnel:true}),"Through tunnel with a walkable roof");Commit();
        var savedTunnel=w.DecorModel.Depth.Values.SelectMany(v=>v).Where(k=>k.Value.Crossing is {Tunnel:true})
            .ToDictionary(k=>new PixelPoint(k.Key&65535,k.Key>>16),k=>k.Value);
        Open("Blend biomes");Draw(9,17,20,29);Image("tunnel-biome");
        var roof=savedTunnel.Where(k=>k.Value.Rise>0).ToArray();
        Check(roof.Length>0 && roof.All(k=>d.Output.TryGetValue(k.Key,out var m) && m.Biome==2 &&
            m.Surface==k.Value.Surface && m.Rise==k.Value.Rise && m.Crossing!=null &&
            m.Crossing with {Art=k.Value.Crossing.Art}==k.Value.Crossing),"Vertical tunnel roof takes mountain biome without changing lanes");
        Cancel();
        Open("Bridges & tunnels",3);Draw(14,20,14,20);Image("reblend");
        Check(d.Output.Count==savedTunnel.Count && savedTunnel.All(k=>d.Output.TryGetValue(k.Key,out var next) &&
            next with {Crossing=k.Value.Crossing}==k.Value &&
            next.Crossing with {Art=k.Value.Crossing.Art}==k.Value.Crossing),
            "Reblend both mouths without changing the roof, previous artwork or collision");
        Check(d.Canopy.Values.Any(id=>id<0) && d.Canopy.Values.Any(id=>id>=BookMap.OwnBase),"Open roof and custom portal art");Cancel();
        Open("Bridges & tunnels",3);Draw(14,9,14,9);Check(!d.ApplyButton.IsEnabled,"Tunnel refresh ignores bridges");Cancel();
        Open("Bridges & tunnels",1);Draw(0,6,12,6,0);Image("side");
        Check(d.Output.Values.Any(m=>m.Crossing is {Vertical:false,Tunnel:true}),"Horizontal tunnel");
        if(Environment.GetCommandLineArgs().Contains("--transverse"))Commit();else Cancel();
        Open("Bridges & tunnels");Draw(8,12,8,23,0);Image("vertical");
        Check(d.Output.Values.Any(m=>m.Crossing is {Vertical:true,Tunnel:false}),"Vertical bridge");
        if(Environment.GetCommandLineArgs().Contains("--transverse"))Commit();else Cancel();
        Open("Polish field");Pump(d.Pending);
        Check(!d.Output.Keys.Any(p=>p.X==14 && p.Y==9 || p.X==14 && p.Y==20),"Polish respects crossings");Cancel();
        action=w.ShapePaint("Wilderness");Wait();d=w.Shapes;Pump(d.Pending);
        Check(d.Style=="Wilderness" && d.Climate.IsVisible,"Open generator directly");
        Check(!d.Output.ContainsKey(new(14,18)) && !d.Output.ContainsKey(new(14,11)) &&
            !d.Output.ContainsKey(new(8,9)),"Keep crossing approaches open");
        Image("generator");d._drawnArea.IsChecked=true;Pump(d.Pending);
        Check(d.Shape.IsVisible && d.Output.Count==0,"Limit generation to a drawn area");Cancel();
        w.OpenGenerator();d=w.Shapes;d.OverwriteHeight.IsChecked=d.OverwriteTerrain.IsChecked=true;Pump(d.Pending);
        Check(!d.Output.Keys.Any(p=>p.X==14 && p.Y is 9 or 11 or 18 or 20 || p.X==8 && p.Y==9),
            "Terrain and height replacement protect crossings and approaches");
        w.FinishGenerator(false);Wait();
        Check(w.Save(),"Save crossings");var saved=w.DecorModel.ToJson();
        var again=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        again.Show();Pump(again.Ready);Pump(again.Open(again.OpenNode));Wait();
        Check(again.DecorModel.ToJson()==saved && lower.Cast<int>().SequenceEqual(again.OpenTiles.Cast<int>()),"Both routes survive reload");
        again.Close();
    }
}
