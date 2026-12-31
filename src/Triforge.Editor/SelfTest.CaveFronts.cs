using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using MW=Triforge.Editor.Views.MainWindow;
using Kind=Triforge.Modding.PlaceKind;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    internal static void CaveFrontRules(Action<string> log)
    {
        void Check(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException(label);
            log("PASS "+label);
        }
        PixelPoint at=new(14,15);
        MW.DungeonSite Field(int rise=0,int width=8)
        {
            var rock=new int[32,32];var walk=new bool[32,32];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                if(rise>0 && y<at.Y && y>=at.Y-MW.FaceRows(MW.MaxHill) && x>at.X-width/2 && x<=at.X+width/2)
                    rock[y,x]=y==at.Y-1?rise:-rise;
                walk[y,x]=rock[y,x]==0;
            }
            return new(new MapNode{Kind=MapKind.Field,Name="Caves"},0,"",true,[at],at){
                Walk=walk,Clear=(bool[,])walk.Clone(),Rock=rock,
                Obstructions=MW.BlockSums(32,32,(x,y)=>!walk[y,x]),Obstacles=MW.BlockSums(32,32,(x,y)=>!walk[y,x])};
        }
        var ground=new Picture(512,512);
        var detail=Enumerable.Repeat(0xff867768u,256).ToArray();
        var bank=new DecorBook.Mark(27000,0,"auto:hill",Rise:2,HillBase:191,Surface:0x1100);
        var source=bank with {Terrain="auto:cliff",Rise=0,Detail=BookMap.OwnBase+8};
        Check(MW.RockFace(bank,bank.Tile,-1,false)==2 && MW.RockFace(source,source.Tile,source.Detail,true)==1,
            "Recognize editor hills and legacy cliff banks");
        Check(MW.RockFace(bank with{Surface=0},bank.Tile,-1,true)==-2,"A walkable summit is never a cut face");
        Check(MW.RockFace(bank with{Ramp=true},bank.Tile,-1,false)==0 && MW.RockFace(bank with{Trail=true},bank.Tile,-1,false)==0 &&
            MW.RockFace(bank with{Plant=26},bank.Tile,-1,false)==0 && MW.RockFace(bank with{Stamp="story"},bank.Tile,-1,false)==0 &&
            MW.RockFace(bank with{WaterArt=true},bank.Tile,-1,false)==0 && MW.RockFace(bank,bank.Tile,123,false)==0 &&
            MW.RockFace(bank,bank.Tile+1,-1,false)==0,"Protect ramps, trails, scenery, water, upper art and edited tiles");
        var oldCliff=MW.CaveMark(source,28101,source.Tile,15,411,0,true);
        Check(oldCliff.Tile==source.Tile && oldCliff.Detail==28101 && oldCliff.Terrain=="auto:cliff" &&
            oldCliff.Surface==source.Surface && oldCliff.Stamp=="dungeon:411","Cliff detail replacement keeps the lower bank and quadrants");
        Check(MW.RockFace(bank with{Surface=0,Rise=4},bank.Tile,-1,true)==-4 && MW.CanopyBlock < -MW.MaxHill,
            "A level-four shelf is distinct from blocked scenery");
        var high=Field(7);
        Check(MW.CaveSnap(high,new(at.X,at.Y-MW.FaceRows(7)))==at,"Snap from the top of a seven-level bank");
        high.Rock[at.Y-3,at.X]=MW.CanopyBlock;
        Check(MW.CaveSnap(high,new(at.X,at.Y-4))!=at,"Snapping cannot pass through blocked scenery");
        for(int rise=1;rise<=MW.MaxHill;rise++)
        foreach(int width in new[]{4,6,8})
        {
            var ledge=Field(rise,width);
            var cut=MW.CutAt(ledge,at);
            Check(cut==new MW.CaveCut(width,Math.Min(rise+1,MW.FrontDepth(width)),true) &&
                MW.CaveSnap(ledge,new(at.X,at.Y-1))==at,$"{width}-wide recess at height {rise}, snapped to the foot");
            ledge.Rock[at.Y-1,at.X+1]=0;
            Check(MW.CutAt(ledge,at).Width==0,$"No cut across a split lip {rise}/{width}");
        }
        var blocked=Field(1);
        blocked.Walk[at.Y+2,at.X+1]=false;
        Check(MW.CutAt(blocked,at).Width==0,"Keep both return lanes clear");
        blocked=Field(1);blocked.Rock[at.Y,at.X]=MW.CanopyBlock;
        Check(MW.CutAt(blocked,at).Width==0,"No retained canopy over an inset threshold");
        blocked=Field(1);blocked.Clear[at.Y,at.X]=false;
        Check(MW.CutAt(blocked,at).Width==0,"Refuse occupied entrance");
        Check(MW.CutAt(Field(),at)==new MW.CaveCut(8,6,false),"Flat ground gets an outcrop");
        Check(MW.CutAt(Field(),new(1,1))==default && MW.CutAt(Field(),new(31,31))==default,"Bounded at map corners");
        var unique=new HashSet<string>();
        int runs=0;
        foreach(var theme in Sanctum.Caves)
        {
            foreach(int width in new[]{4,6,8})
            for(int rows=2;rows<=MW.FrontDepth(width);rows++)
            for(int seed=0;seed<12;seed++)
            {
                var pts=new PixelPoint(at.X+seed,at.Y);
                var cut=new MW.CaveCut(width,rows,rows<MW.FrontDepth(width));
                var raw=MW.CaveArt(pts,cut,theme);
                var next=MW.CaveArt(pts,cut,theme);
                if(MW.FrontWidth(raw)!=width || !raw.SelectMany(t=>t??[]).SequenceEqual(next.SelectMany(t=>t??[])) ||
                   raw.Take((MW.FrontDepth(width)-rows)*width).Any(t=>t!=null) || raw[^1]==null || raw[^2]==null ||
                   raw.Where(t=>t!=null).Any(t=>t.Length!=256 || t.Any(c=>c!=0 && c>>24!=255)))throw new Exception("Invalid panels "+theme.Name);
                var front=MW.FitCave(ground,pts,cut,theme,411,(x,y)=>detail);
                if(front.RockMasks[^1]!=0 || front.RockMasks[^2]!=0 || front.Art[^1][255]!=0xff000000u ||
                   front.Art[^2][255]!=0xff000000u || front.Insets!=cut.Inset)throw new Exception("Invalid landing "+theme.Name);
                if(!cut.Inset && (front.RockMasks[raw.Length-2-width/2]!=0x1111 ||
                    front.RockMasks[raw.Length-3-width/2]!=0x1111))throw new Exception("Incomplete jamb "+theme.Name);
                if(cut.Inset)
                for(int i=0;i<raw.Length-2;i++)
                {
                    if(raw[i]==null)continue;
                    for(int j=0;j<256;j++)
                        if(front.Art[i][j]!=(raw[i][j]==0?detail[j]:raw[i][j]))throw new Exception("Lost cliff detail");
                }
                runs++;
            }
            var art=MW.CaveArt(at,new(8,6,false),theme);
            Check(unique.Add(string.Join(",",art.SelectMany(t=>t??[]).Where(v=>v!=0).Distinct().Order())),
                theme.Name+" has a distinct rock and vegetation palette");
        }
        Check(detail.All(c=>c==0xff867768u),$"{runs} seeded mouths preserve prior art, both steps, silhouette, and exact replay");
        for(int q=0;q<4;q++)
        {
            var test=new uint[256];
            for(int j=0;j<8;j++)for(int i=0;i<8;i++)test[(j+(q>>1)*8)*16+i+(q&1)*8]=0xff123456u;
            Check(MW.CaveMask(test)==1<<(q*4),$"Only rock quadrant {q} blocks movement");
        }

        var rooms=new RoomBook{Rooms=[new(){Id=411,Place=1,Relief=new("crystal",[],true)}],Places=[new(){Id=1,Kind=Kind.Cave,RockWalls=true}]};
        var script=new EventBook();
        for(int k=0;k<2;k++)
        {
            var enter=new ScriptEvent{Id=script.NewEventId(),Map=EventBook.FieldKey(1),X=at.X+k,Y=at.Y,Name="Enter · Mirror"};
            var leave=new ScriptEvent{Id=script.NewEventId(),Map=EventBook.MapKey(true,411),X=15+k,Y=28,Name="Leave · Mirror"};
            foreach(var door in new[]{enter,leave}){door.Pages[0].Trigger=EventTrigger.Touch;door.Pages[0].Priority=EventPriority.Below;script.Events.Add(door);}
            enter.Pages[0].Commands.Add(new("transfer",null,2,411,15+k,26,1,1));
            leave.Pages[0].Commands.Add(new("transfer",null,3,1,at.X+k,at.Y+2,2,1));
        }
        var floor=new int[32,32];var marks=new Dictionary<int,DecorBook.Mark>();
        foreach(var (x,y,i) in MW.Panels(at))
            marks[y<<16|x]=new(floor[y,x]=500+i,at.Y,"dungeon:gate","dungeon:411",19);
        List<MW.OldEntrance> Plans()=>MW.FindOldEntrances(1,(int[,])floor.Clone(),script,rooms,marks,_=>Field(),true);
        Check(Plans() is [{Width:8,Theme:{Warped:true,Motif:"crystal"}}],"Restore the saved cave theme from a compact stamp");
        for(int x=at.X-1;x<=at.X+2;x++)marks[(at.Y-4)<<16|x]=new(floor[at.Y-4,x]=600+x,at.Y,"dungeon:gate","dungeon:411",19);
        var core=Plans().Single();
        var skin=MW.CaveArt(at,core.Cut,core.Theme);
        Check(core.Cut.Legacy && MW.Panels(at,core.Width).Where(t=>skin[t.Index]!=null).Select(t=>t.Y<<16|t.X).ToHashSet().SetEquals(marks.Keys),
            "Reface only the original world cave core");
        floor[at.Y-1,at.X]++;
        Check(Plans().Count==0,"Reject a hand-edited core");
        floor[at.Y-1,at.X]--;
        rooms.Places[0].Kind=Kind.Dungeon;
        Check(Plans().Count==0,"Cave upgrade leaves dungeon gates alone");
    }
}
