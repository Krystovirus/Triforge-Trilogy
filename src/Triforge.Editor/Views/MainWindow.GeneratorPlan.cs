using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Locks store map coordinates, artwork and semantic layers. Tile IDs
        // belong to one preview only and can change on the next sheet build.
        private sealed record Growth(uint[] Pixels,int Plant,bool Solid,int Foot=0,string Stamp=null,byte[] TreeDepth=null);
        private sealed class Landscape
        {
            internal Dictionary<PixelPoint,int> Ground=new();
            internal HashSet<PixelPoint> ReplacementArea;
            internal HashSet<PixelPoint> Water=new(),Paths=new();
            internal HashSet<PixelPoint> RouteCells=new();
            internal List<SpanPlan> Spans=new();
            internal Dictionary<PixelPoint,Hill> Hills=new(),Crags=new();
            internal Dictionary<PixelPoint,Growth> Plants=new(),Stone=new();
            internal int WetClimate,WaterSeed,PlantSeed,PlantClimate,PathClimate;
            internal Landscape Restyle(bool plantsLocked,bool geologyLocked)
            {
                // Layout and access routes are read-only during growth.
                var copy=(Landscape)MemberwiseClone();
                if(!plantsLocked)copy.Plants=new();
                if(!geologyLocked)copy.Stone=new();
                return copy;
            }
        }
        private Landscape _lastWorld;
        private int[] _lastSettings;
        private readonly HashSet<PixelPoint> _landings=new();
        private static readonly PixelPoint[] Steps=[new(0,1),new(1,0),new(0,-1),new(-1,0)];
        private static PixelPoint Move(PixelPoint p,PixelPoint d)=>new(p.X+d.X,p.Y+d.Y);
        private static IEnumerable<PixelPoint> Around(PixelPoint p,int radius)
        {
            for(int y=p.Y-radius;y<=p.Y+radius;y++)for(int x=p.X-radius;x<=p.X+radius;x++)yield return new(x,y);
        }
        private double PatchNoise(PixelPoint p,int salt,double scale,double detail=.23)
        {
            double x=p.X/scale,y=p.Y/scale;
            return (1-detail)*Region(x+1.43,y-.72,salt)+detail*Region(2.85*x+.18,2.85*y+.51,salt+31);
        }
        private HashSet<PixelPoint> OpenCells()
        {
            if(_propsOnMap==null)FindProps();
            var safe=_propsOnMap.SelectMany(a=>a.Cells).ToHashSet();
            ReserveCrossings(safe);
            _landings.Clear();
            foreach(var e in _w._events)_landings.UnionWith(Around(new(e.X,e.Y),1));
            if(_w._project.Start is {Room:null} s && s.Map==_w._open.Id)_landings.UnionWith(Around(new(s.X,s.Y),1));
            var upper=SourceTop;
            var map=SourceMap;
            var open=new HashSet<PixelPoint>();
            for(int y=0;y<_height;y++)for(int x=0;x<_width;x++)
            {
                PixelPoint p=new(x,y);
                if(safe.Contains(p) || upper[y,x]>=0 || _known.ContainsKey(p) || !OpenSoil(map[y,x]))continue;
                // Give empty grass under an entrance the same floor palette,
                // but preserve special terrain, triggers and their behaviors.
                if(_landings.Contains(p) && map[y,x]!=52)continue;
                open.Add(p);
            }
            return open;
        }

        private Dictionary<PixelPoint,int> SoilPlan(HashSet<PixelPoint> open,int biome,double scale)
        {
            int amount=Dial("Coverage"),bare=Dial("Bare ground");
            var plan=new Dictionary<PixelPoint,int>();
            if(_coverageCells!=null)open.IntersectWith(_coverageCells);
            else if(amount<100)open=open.OrderBy(p=>PatchNoise(p,805,scale*1.6)).Take(open.Count*amount/100).ToHashSet();
            foreach(var p in open)
            {
                double s=PatchNoise(p,110,scale);
                bool patch=bare>0 && s<bare*.0085+.08;
                double alt=PatchNoise(p,240,scale*.76);
                plan[p]=biome switch{
                    8=>patch?12:10,9=>patch?14:11,10=>patch?10:12,11=>patch?11:14,12=>patch && alt<.5?11:15,
                    4=>patch?(alt>.4?37:32):alt>.6?Reeds:Marsh,5=>patch?(alt>.5?34:35):alt>.66?Stone:Upland,6=>patch?(alt>.47?36:33):alt>.55?Dunes:Sand,
                      1 or 3 when !patch=>Woods,2 or 7 when !patch=>Glade,_ when !patch=>Local,
                    _=>alt<.27?35:alt>.72?33:32};
            }
            return plan;
        }

        private void PlanGenerator()
        {
            if(Comparing)return;
            int seed=(int)(WildSeed.Value??0),climate=Climate.SelectedIndex;
            _seed=seed;
            // Preview overlays and Original must return to the identical
            // landscape, even if a layer was locked after the last render.
            int[] settings=PreviewKey();
            if(_lastWorld!=null && settings.SequenceEqual(_lastSettings))
            {
                if(CanReuse && _finishedLayer!=null)
                {
                    _finishedLayer.Restore(this);ReusedPreview++;return;
                }
                FinishLandscape(_lastWorld,true);
                return;
            }
            int[] terrainKey=CanReuse?TerrainKey(settings):null;
            if(terrainKey!=null && _landLayer!=null && _landKey!=null && terrainKey.SequenceEqual(_landKey))
            {
                var restyled=_lastWorld.Restyle(Frozen("Vegetation"),Frozen("Geology"));
                _landLayer.Restore(this);
                FinishGrowth(restyled,false);
                _lastWorld=restyled;_lastSettings=settings;
                _finishedLayer=new(this);ReusedLand++;
                return;
            }
            _landKey=null;_landLayer=null;_finishedLayer=null;
            var plan=new Landscape{WetClimate=climate,WaterSeed=seed,PlantClimate=climate,PlantSeed=seed,PathClimate=climate,
                ReplacementArea=_coverageCells};
            var old=_lastWorld;
            double scale=4+Dial("Region size")*.17;
            plan.Ground=Frozen("Ground")?old.Ground:SoilPlan(OpenCells(),climate,scale);
            var free=plan.Ground.Keys.ToHashSet();
            free.ExceptWith(_landings);
            if(Frozen("Vegetation"))
            {
                plan.Plants=old.Plants;plan.PlantSeed=old.PlantSeed;plan.PlantClimate=old.PlantClimate;
                free.ExceptWith(plan.Plants.Keys);
            }
            if(Frozen("Geology"))
            {
                plan.Stone=old.Stone;
                free.ExceptWith(plan.Stone.Keys);
            }
            bool fixCrags=Frozen("Geology") || Frozen("Elevation");
            if(fixCrags){plan.Crags=old.Crags;free.ExceptWith(plan.Crags.Keys);}
            if(Frozen("Water"))
            {
                plan.Water=old.Water;plan.WetClimate=old.WetClimate;plan.WaterSeed=old.WaterSeed;
                free.ExceptWith(plan.Water);
            }
            if(Frozen("Paths")){plan.PathClimate=old.PathClimate;plan.Paths=new(old.Paths);free.ExceptWith(plan.Paths);}
            if(Frozen("Elevation")){plan.Hills=old.Hills;free.ExceptWith(plan.Hills.Keys);}
            if(!Frozen("Water"))
            {
                plan.Water=WaterPlan(AwayFromSaved(free,m=>m.Terrain is "auto:lake" or "dark:pool"),scale);
                free.ExceptWith(plan.Water);
            }
            if(!Frozen("Paths") && !Routing)
            {
                plan.Paths=Trails(AwayFromSaved(free,m=>m.Terrain=="auto:path"));
                free.ExceptWith(plan.Paths);
            }
            if(HillsEnabled && !Frozen("Elevation"))
            {
                free=HillRoom(free);
                free.ExceptWith(plan.Crags.Keys);
                plan.Hills=Heights(free,scale,false);
                free.ExceptWith(plan.Hills.Keys);
            }
            if(HillsEnabled && !fixCrags)plan.Crags=Heights(free,scale,true);
            FinishLandscape(plan,false);
            _lastWorld=plan;
            _lastSettings=settings;
            _landKey=terrainKey;
            if(CanReuse)_finishedLayer=new(this);
        }

        // Open a patch around its interior. Keep every selected component
        // attached to a core so one-tile flecks don't become square ledges.
        private HashSet<PixelPoint> Patches(HashSet<PixelPoint> free,double fraction,int salt,double scale,double rough,int min,int? cleanupOverride=null)
        {
            if(fraction<=0 || free.Count==0)return new();
            var selected=free.OrderBy(p=>PatchNoise(p,salt,scale,rough)).Take((int)(fraction*free.Count)).ToHashSet();
            var mask=new HashSet<PixelPoint>();
            int cleanup=cleanupOverride??(Studio?Dial("Cleanup"):52);
            foreach(var p in selected)
            {
                int count=0;
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                    if(selected.Contains(new(p.X+i,p.Y+j)))count++;
                if(count<Math.Min(9,min+(cleanup>=75?1:cleanup<20?-1:0)))continue;
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                {
                    PixelPoint q=new(p.X+i,p.Y+j);
                    if(selected.Contains(q))mask.Add(q);
                }
            }
            if(cleanup>0)
                foreach(var p in selected.Except(mask).ToArray())
                    if(Steps.Count(d=>mask.Contains(Move(p,d)))>= (cleanup>60?2:3))mask.Add(p);
            return mask;
        }

        private HashSet<PixelPoint> WaterPlan(HashSet<PixelPoint> free,double scale)
        {
            double rough=Dial("Shore roughness")*.004;
            var water=Patches(free,Math.Pow(Dial("Lake size")*.01,1.28)*.56,582,scale*1.14,rough,8);
            int rivers=Dial("Rivers");
            if(rivers>0)
            {
                bool across=Noise(2,1,490)>5000;
                int len=across?_width:_height,span=across?_height:_width;
                for(int channel=0;channel<1+rivers/60;channel++)
                {
                    int radius=1+rivers/44;
                    // Plan the full channel before carving it. An edit mask or
                    // a landing can deflect the river gradually upstream.
                    PixelPoint At(int i,int j)=>across?new(i,j):new(j,i);
                    var back=new int[len,span];
                    var cost=new double[span];
                    var next=new double[span];
                    for(int i=0;i<len;i++)
                    {
                        double bend=.26+.48*Region(i/(scale*1.7),.4+channel,690);
                        double desired=(bend+(rivers<60?0:channel==0?-.2:.2))*span;
                        for(int j=0;j<span;j++)
                        {
                            int blocked=0;
                            for(int k=-radius;k<=radius;k++)if(!free.Contains(At(i,j+k)))blocked++;
                            int best=j;
                            if(j>0 && cost[j-1]+.42<cost[best])best=j-1;
                            if(j+1<span && cost[j+1]+.42<cost[best]+(best==j?0:.42))best=j+1;
                            back[i,j]=best;
                            next[j]=cost[best]+(best==j?0:.42)+Math.Abs(j-desired)+blocked*13;
                        }
                        (cost,next)=(next,cost);
                    }
                    int mid=Array.IndexOf(cost,cost.Min());
                    for(int i=len-1;i>=0;i--)
                    {
                        for(int j=mid-radius;j<=mid+radius;j++)
                        {
                            var p=At(i,j);
                            if(free.Contains(p))water.Add(p);
                        }
                        mid=back[i,mid];
                    }
                }
            }
            if(Dial("Cleanup")>=25)
            {
                // Keep a two-tile channel through a bend. A clipped single
                // water cell on a protected landing would render as a speck.
                var full=new HashSet<PixelPoint>();
                foreach(var p in water)
                {
                    var a=new PixelPoint(p.X+1,p.Y);var b=new PixelPoint(p.X,p.Y+1);var c=new PixelPoint(p.X+1,p.Y+1);
                    if(water.Contains(a) && water.Contains(b) && water.Contains(c))
                    {full.Add(p);full.Add(a);full.Add(b);full.Add(c);}
                }
                water=full;
            }
            return water;
        }

        // A single source search links every branch to the same reachable
        // junction. Winding changes traversal cost, never connectivity.
        private HashSet<PixelPoint> Trails(HashSet<PixelPoint> free)
        {
            var shape=new HashSet<PixelPoint>();
            int count=Dial("Connections"),width=Dial("Width");
            if(count==0 || free.Count==0)return shape;
            double winding=Dial("Winding")*.01;
            int ox=_width/2+Noise(0,0,900)%Math.Max(1,_width/4)-_width/8;
            int oy=_height/2+Noise(0,0,901)%Math.Max(1,_height/4)-_height/8;
            var hub=free.MinBy(p=>Math.Abs(p.X-ox)+Math.Abs(p.Y-oy));
            var queue=new PriorityQueue<PixelPoint,double>();
            var score=new Dictionary<PixelPoint,double>{{hub,0}};
            var prev=new Dictionary<PixelPoint,PixelPoint>{{hub,hub}};
            queue.Enqueue(hub,0);
            while(queue.TryDequeue(out var p,out var cost))
            {
                if(cost>score[p])continue;
                foreach(var d in Steps)
                {
                    var q=Move(p,d);
                    if(!free.Contains(q))continue;
                    double v=PatchNoise(q,464,4.8);
                    double next=cost+1+winding*19*v*v;
                    if(next>=score.GetValueOrDefault(q,double.MaxValue))continue;
                    score[q]=next;prev[q]=p;queue.Enqueue(q,next);
                }
            }
            int start=Noise(81,6,810)%4;
            for(int k=0;k<count+1;k++)
            {
                int edge=(start+(k==1?2:k==2?1:k))%4;
                int x=edge==1?_width-1:edge==3?0:_width*(22+Noise(k,0,312)%57)/100;
                int y=edge==0?_height-1:edge==2?0:_height*(22+Noise(k,1,312)%57)/100;
                var end=score.Keys.MinBy(p=>Math.Abs(p.X-x)+Math.Abs(p.Y-y));
                for(var p=end;;p=prev[p])
                {
                    for(int j=0;j<width;j++)for(int i=0;i<width;i++)
                    {
                        var q=new PixelPoint(p.X+i-width/2,p.Y+j-width/2);
                        if(free.Contains(q))shape.Add(q);
                    }
                    if(p==hub)break;
                }
            }
            return shape;
        }

        private Dictionary<PixelPoint,Hill> Relief(HashSet<PixelPoint> cells,int width,int height,
            int tiers,int grade,int rugged,double scale,bool open,out Dictionary<PixelPoint,int> distance,double spacingScale=1)
        {
            distance=new();
            var queue=new Queue<PixelPoint>();
            bool Inside(PixelPoint p)=>(uint)p.X<width && (uint)p.Y<height;
            bool Edge(PixelPoint p)=>p.X==0 || p.Y==0 || p.X==width-1 || p.Y==height-1;
            foreach(var p in cells)
                if(Steps.Any(d=>{var q=Move(p,d);return !cells.Contains(q) && (!open || Inside(q));}))
                {queue.Enqueue(p);distance[p]=0;}
            // A map completely filled by raised terrain has no low boundary.
            // Keep it high rather than creating an artificial crater at (0,0).
            if(queue.Count==0 && cells.Count>0)
                foreach(var p in cells)distance[p]=Math.Max(width,height);
            while(queue.TryDequeue(out var p))
                foreach(var d in Steps)
                {
                    var q=Move(p,d);
                    if(cells.Contains(q) && distance.TryAdd(q,distance[p]+1))queue.Enqueue(q);
                }
            int step=2+(100-grade)/27;
            double spacing=(tiers<=3?step:Math.Max(1.0,step*3.0/tiers))*spacingScale;
            var result=new Dictionary<PixelPoint,Hill>();
            bool across=Noise(29,11,1531)>5000;
            foreach(var p in cells)
            {
                double relief=0;
                if(rugged>0)
                {
                    double x=p.X/Math.Max(3,scale),y=p.Y/Math.Max(3,scale);
                    double shape=across?Region(x*.65,y*2.3,1532):Region(x*2.3,y*.65,1532);
                    double detail=PatchNoise(p,1533,Math.Max(3,scale*.48));
                    double ridge=1-Math.Abs(shape*2-1);
                    relief=rugged*.01*tiers*(.85*ridge+.4*detail-.44);
                }
                int level=Math.Clamp(1+(int)Math.Floor(distance[p]/spacing+relief),1,tiers);
                result[p]=new(level,false,0,OpenEdge:open&&Edge(p));
            }
            // Treat the next field as continuation if an edge is open.
            // Do not trim a narrow summit just because the map ends there.
            for(int level=tiers;level>1;level--)
            {
                var tops=result.Where(k=>k.Value.Level>=level).Select(k=>k.Key).ToHashSet();
                var shelf=new HashSet<PixelPoint>();
                foreach(var p in tops)
                {
                    var core=Around(p,1).Where(tops.Contains).ToArray();
                    int outside=open?Around(p,1).Count(q=>!Inside(q)):0;
                    if(core.Length+outside>=7)shelf.UnionWith(core);
                }
                foreach(var p in tops.Except(shelf))result[p]=result[p] with {Level=level-1};
            }
            return result;
        }

        private Dictionary<PixelPoint,Hill> Heights(HashSet<PixelPoint> free,double scale,bool crag)
        {
            int power=Studio?Dial(crag?"Cliffs":"Hill frequency"):(int)_hillAmount.Value;
            int grade=Studio?Dial("Steepness"):63,ramps=Studio?Dial("Ramps"):68;
            var cells=Patches(free,power*(crag?.0034:.0066),crag?851:15,scale*(crag?.67:1.33),
                crag?Dial("Erosion")*.004:.15,crag?8:9);
            int tiers=crag?1:Studio?Dial("Height"):Math.Clamp(WildHeight.SelectedIndex+1,1,MaxHill);
            int rugged=Studio && !crag?Dial("Mountain ridges"):0;
            bool open=!crag && (!Studio || Dial("Open cliff edges")>0);
            var result=Relief(cells,_width,_height,tiers,grade,rugged,scale,open,out var distance);
            var queue=new Queue<PixelPoint>();
            if(crag || ramps==0)return result;
            var seen=new HashSet<PixelPoint>();
            foreach(var p in cells)
            {
                if(!seen.Add(p))continue;
                queue.Enqueue(p);
                var component=new List<PixelPoint>();
                while(queue.TryDequeue(out var q))
                {
                    component.Add(q);
                    foreach(var d in Steps)
                    {
                        var n=Move(q,d);
                        if(cells.Contains(n) && seen.Add(n))queue.Enqueue(n);
                    }
                }
                if(component.Count<10 || ramps<40 && Noise(p.X,p.Y,735)>250*ramps)continue;
                var peak=rugged==0?component.MaxBy(q=>distance[q]):component.OrderByDescending(q=>result[q].Level).ThenByDescending(q=>distance[q]).ThenBy(q=>q.Y).ThenBy(q=>q.X).First();
                var back=new Dictionary<PixelPoint,PixelPoint>{{peak,peak}};
                var exits=new List<PixelPoint>();
                queue.Enqueue(peak);
                while(queue.TryDequeue(out var q))
                foreach(var d in Steps)
                {
                    var n=Move(q,d);
                    if(cells.Contains(n)){if(back.TryAdd(n,q))queue.Enqueue(n);}
                    else if(free.Contains(n))exits.Add(q);
                }
                for(int pass=0;pass<1+ramps/72 && exits.Count>0;pass++)
                {
                    var exit=exits.MinBy(q=>Math.Abs(q.X-peak.X)+(pass==0?-q.Y:q.Y));
                    for(var q=exit;;q=back[q])
                    {
                        foreach(var r in Around(q,ramps<28?0:1))
                            if(result.TryGetValue(r,out var h))result[r]=h with {Ramp=true};
                        if(q==peak)break;
                    }
                }
            }
            return result;
        }
    }
}
