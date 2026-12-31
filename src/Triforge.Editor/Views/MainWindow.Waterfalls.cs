using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private bool Waterfalls=>Style=="Waterfalls";
        internal readonly ComboBox FallTool=Options("Auto · match the pool","Blue waterfall","Magenta waterfall","Remove waterfall");
        private string _fallStatus;
        private void FallSettings()
        {
            FallTool.IsVisible=Waterfalls;
            if(!Waterfalls)return;
            _amount.IsVisible=_density.IsVisible=_shuffle.IsVisible=_protect.IsVisible=false;
            _note.Text=FallTool.SelectedIndex switch {
                3=>"Touch any part of a waterfall to lift the whole curtain and restore the original ledge and water.",
                0=>"Drag across the front of a cliff or hill. A magenta spring below turns the falls pink.",
                _=>"Drag along a front-facing ledge. The water falls to the next shelf or splashes into a pool below."};
            _help.Text="Use stroke width for a trickle or a wide cascade. Ramps, crossings, events and scenery stay clear.";
        }

        private void PlanFalls(Landscape generated=null,Continent world=null)
        {
            bool auto=generated!=null;
            bool erase=!auto && FallTool.SelectedIndex==3;
            _fallStatus=erase?"Touch a saved waterfall.":"Draw along a front-facing cliff or hill.";
            if(!auto && _mask.Count==0)return;
            if(_propsOnMap==null)FindProps();
            var upper=SourceTop;
            int Top(PixelPoint p)=>world!=null ? (RouteMark(p)?.Detail ?? -1) : auto?Canopy.GetValueOrDefault(p,upper[p.Y,p.X]):upper[p.Y,p.X];
            if(erase)
            {
                var remove=_mask.Select(p=>_known.GetValueOrDefault(p)?.Cascade).Where(f=>f!=null)
                    .Select(f=>(f.Left,f.Lip,f.Width,f.Foot)).ToHashSet();
                foreach(var (p,m) in _known)
                    if(m.Cascade is {} f && remove.Contains((f.Left,f.Lip,f.Width,f.Foot)))
                    {
                        Output[p]=m with {Cascade=null};
                        if(upper[p.Y,p.X]==f.Art)Canopy[p]=f.Previous;
                    }
                _fallStatus=remove.Count==0?"No waterfall here.":$"Remove {remove.Count}  ·  one undo step";
                return;
            }
            var reserved=world!=null?new HashSet<PixelPoint>(world.Reserve):_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            if(world==null)ReserveCrossings(reserved);
            if(world==null && _w._project.Start is {Room:null} s && s.Map==_w._open.Id)reserved.Add(new(s.X,s.Y));
            DecorBook.Mark At(int x,int y)=>auto?RouteMark(new(x,y)):_known.GetValueOrDefault(new(x,y));
            int Height(int x,int y)=>Elevation(At(x,y)).Level;
            bool Free(PixelPoint p)
            {
                var m=At(p.X,p.Y);
                if(auto && (generated.RouteCells.Contains(p) || world==null && !FallAllowed(p,generated)))return false;
                if(m==null || m.Crossing!=null || m.Cascade!=null || m.Ramp || m.Trail ||
                    m.Stamp!=null || m.Crown>=0 || m.Plant is not (0 or 20) && !(auto && OnRock(m.Plant)) || reserved.Contains(p))return false;
                int top=Top(p);
                return top<0?m.Detail<0:top==m.Detail && top>=BookMap.OwnBase && GroundPixels(top)!=null;
            }
            // A horizontal run is one object. Its phase and silhouette are
            // evaluated in world pixels, including across internal tile edges.
            var columns=new HashSet<(int x,int row,int lip,int foot,bool pink,bool wet,bool lava)>();
            IEnumerable<PixelPoint> sources=_mask;
            if(auto)sources=SpanSaved.IsChecked==true?Output.Keys.Union(_known.Keys):Output.Keys;
            int[] probes=auto?[0]:[0,1,-1,..Enumerable.Range(2,FaceRows(MaxHill)-2)];
            foreach(var p in sources)
            {
                int x=p.X;
                foreach(int dy in probes)
                {
                    int row=p.Y+dy;
                    if((uint)row>=_height)continue;
                    int level=Height(x,row),drop=level-Height(x,row+1);
                    if(drop<=0 || Height(x,row-1)<level || dy>2 && (drop<=3 || dy>=FaceRows(drop)))continue;
                    var ledge=At(x,row);
                    if(ledge.Terrain is not ("auto:hill" or "auto:cliff") || ledge.Surface==0 || !Free(new(x,row)))continue;
                    var pool=At(x,row+1);
                    bool wet=pool?.Terrain is "dark:pool" or "auto:lake";
                    if(world!=null && !wet)continue;
                    if(auto && !wet && Height(x,row+1)<=0)continue;
                    if(wet && !Free(new(x,row+1)))continue;
                    int bottom=16*(row+1);
                    int lip=bottom-(ledge.Terrain=="auto:cliff"?16:drop<=3?21+11*(drop-1):FaceHeight(drop));
                    int foot=bottom+(wet?7:-4);
                    bool clear=true;
                    for(int y=(lip-7)>>4;y<=row;y++)
                        if(Height(x,y)!=level || !Free(new(x,y)) || At(x,y).Terrain is not ("auto:hill" or "auto:cliff"))
                        {clear=false;break;}
                    if(!clear)continue;
                    bool pink=auto?pool?.Terrain=="dark:pool" || !wet && !ClassicDark && Climate.SelectedIndex>=8:
                        FallTool.SelectedIndex==2 || FallTool.SelectedIndex==0 && pool?.Terrain=="dark:pool";
                    bool lava=(auto || FallTool.SelectedIndex==0) && (IsLava(pool) || auto && !wet && !ClassicDark && Climate.SelectedIndex==12);
                    columns.Add((x,row,lip,foot,pink && !lava,wet,lava));
                    break;
                }
            }
            int count=0;
            var used=new List<PixelPoint>();
            foreach(var group in columns.GroupBy(c=>(c.row,c.lip,c.foot,c.pink,c.wet,c.lava))
                .OrderByDescending(g=>auto && g.Key.wet).ThenByDescending(g=>auto?g.Count():0).ThenBy(g=>g.Key.row))
            {
                var (row,lip,foot,pink,wet,lava)=group.Key;
                var xs=group.Select(c=>c.x).Order().ToArray();
                for(int i=0;i<xs.Length;)
                {
                    int start=xs[i++];
                    while(i<xs.Length && xs[i]==xs[i-1]+1)i++;
                    int end=xs[i-1];
                    if(auto)
                    {
                        if(count>=Math.Clamp(_width*_height/520,2,10))break;
                        if(end-start>=3)
                        {
                            int width=2+Noise(start,row,944)%2;
                            start+=(end-start+1-width)/2;end=start+width-1;
                        }
                        if(used.Any(p=>Math.Abs(p.X-start)+Math.Abs(p.Y-row)<7))continue;
                    }
                    var cells=new List<PixelPoint>();
                    for(int x=start;x<=end;x++)
                        for(int y=(lip-7)>>4;y<=row+(wet?1:0);y++)cells.Add(new(x,y));
                    if(world!=null && cells.Any(c=>world.At(c.X,c.Y)!=world.At(start,row) || world.Bare.Contains(c)))continue;
                    if(!auto && cells.Any(Output.ContainsKey))continue;
                    var span=new BookWaterfall(start*16,(end-start+1)*16,lip,foot,pink,-1,-1){Lava=lava};
                    foreach(var q in cells)
                    {
                        var m=At(q.X,q.Y);
                        var prior=Top(q);
                        var strip=WaterfallMotion.Strip(span,q.X,q.Y,prior<0?null:GroundPixels(prior),m.Terrain);
                        var id=Canopy[q]=Variant(strip[..256]);
                        Output[q]=m with {Cascade=span with {Art=id,Previous=prior}};
                        if(auto)generated.RouteCells.Add(q);
                    }
                    used.Add(new(start,row));count++;
                }
            }
            if(auto)_fallCount=count;
            _fallStatus=count==0?"No clear drop here. Try the lower edge of a hill, away from ramps or scenery.":
                $"{count} waterfall{(count==1?"":"s")}  ·  one undo step";
        }
    }
}
