using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private static int YoungDefault(int biome)=>biome switch {3=>17,5 or 6 or 9=>34,11=>24,_=>27};
        private static int GapDefault(int biome)=>biome switch {0 or 1 or 3 or 8=>20,6 or 7=>48,_=>32};
        private int YoungAmount=>Studio?Dial("Saplings"):Generating?Level(5):Species.SelectedIndex==31?100:0;
        private int TreeGap=>Studio?Dial("Tree spacing"):Generating?Level(6):20;
        private bool IsYoung(PixelPoint p,int salt)=>Noise(p.X,p.Y,salt+218)<YoungAmount*100;
        private bool GroupTrees(PixelPoint p,int salt)=>(Studio || Generating) && TreeGap<55 && Noise(p.X,p.Y,salt+774)<(55-TreeGap)*167;

        // A stand stays one editable stamp. Its trunks reserve separate
        // footprints and its visible pixels sort at their own tree's feet.
        private void PlantStand(PixelPoint at,int family,int variant,bool young,bool giant,bool together,
            HashSet<PixelPoint> open,HashSet<PixelPoint> used,Spacing spacing,Func<PixelPoint,DecorBook.Mark> mark,
            HashSet<PixelPoint> roots,HashSet<PixelPoint> keepClear,HashSet<PixelPoint> fringe,
            Action<PixelPoint,Growth> put,WalkMap access=null,WorldGeography atlas=null,Func<PixelPoint,bool> blocked=null)
        {
            if(family==11)return;
            bool nativeDark=ClassicDark && family>=8;
            if(nativeDark)giant=false;
            int x=at.X,y=at.Y,level=mark(at).Rise,gap=atlas==null?TreeGap:atlas.TreeGap*20;
            var planted=new List<(int left,int top,int width,int height,int variant,int bottom)>();
            var trunks=new HashSet<PixelPoint>();
            bool Fits(int left,int top,int width,int v)
            {
                int height=width==3?3:width+1,stem=width==6?2:1;
                int thick=width==3?1:2,depth=width==6?2:1;
                int bottom=top+(width==4 && !nativeDark?4:height);
                var anchor=new PixelPoint(x+left+stem,y+bottom-depth);
                // Keep a whole tile around each trunk free, even diagonally.
                // Crowns may touch or overlap anywhere in the stand.
                int ring=1+gap/30;
                for(int j=-ring;j<depth+ring;j++)for(int i=-ring;i<thick+ring;i++)
                    if(trunks.Contains(new(anchor.X+i,anchor.Y+j)))return false;
                for(int j=0;j<height;j++)for(int i=0;i<width;i++)
                {
                    var q=new PixelPoint(x+left+i,y+top+j);
                    bool solid=j+top>=bottom-depth && j+top<bottom && i>=stem && i<stem+thick;
                    if((!open.Contains(q) && (solid || fringe?.Contains(q)!=true)) || used.Contains(q) ||
                        mark(q).Rise!=level || roots!=null && Habitat(q)==13)return false;
                    if(solid && (keepClear?.Contains(q)==true || (blocked!=null?blocked(q):!spacing.CanPlant(q,gap))))return false;
                }
                if(access!=null && !access.CanBlock(anchor,thick,depth) ||
                    roots!=null && !ReserveRoots(open,roots,anchor,thick,depth))return false;
                for(int j=0;j<depth;j++)for(int i=0;i<thick;i++)trunks.Add(new(anchor.X+i,anchor.Y+j));
                planted.Add((left,top,width,height,v,bottom));
                return true;
            }
            if(!(giant && Fits(0,0,6,variant)) && !Fits(0,0,young?3:4,variant))return;
            if(together)
            {
                int density=atlas==null?(Studio?Dial("Tree density"):Level(0)):atlas.Trees/2;
                int target=2+Noise(x,y,638)%(gap<15?4:gap<35?3:2);
                if(gap<20 && density>55)target+=(density-45)/15;
                for(int n=1;n<target;n++)
                {
                    int salt=673+n*137;
                    bool small=atlas==null?IsYoung(at,salt):Noise(at.X,at.Y,salt+218)<atlas.Saplings*100;
                    int width=small?3:4,v=(variant+1+Noise(x,y,salt+3)%3)%4;
                    int hand=Noise(x,y,salt+1)%2==0?1:-1,dir=Noise(x,y,salt+2)%2==0?1:-1;
                    bool added=false;
                    for(int attempt=0;attempt<16 && !added;attempt++)
                    {
                        int roll=Noise(x,y,salt+4+attempt);
                        var parent=planted[roll%planted.Count];
                        int side=(attempt&1)==0?hand:-hand,sign=(attempt&2)==0?dir:-dir;
                        int rise=gap>=40?3:attempt<6 && gap<30?2+roll/7%2:1+roll/7%3;
                        if(rise==3 && gap<40 && (small && parent.width==3 || n==1 && attempt<4))rise=2;
                        // Offset by the width of a trunk, with occasional closer
                        // overlap on deeper rows and an open lane on shallow ones.
                        int extra=rise<2+gap/30?1+gap/30:
                            n==1 && attempt<4?1:(roll/23%7) switch {0=>-1,1 or 2=>1,_=>0};
                        int stem=parent.left+(parent.width==6?2:1);
                        int trunkWidth=(side>0?parent.width==3:small)?1:2;
                        int next=stem+side*(trunkWidth+extra);
                        if(next==stem)continue;
                        int top=parent.bottom+sign*rise-(small?3:nativeDark?5:4);
                        added=Fits(next-1,top,width,v);
                    }
                    if(!added)break;
                }
            }
            int foot=y+planted.Max(t=>t.top+t.height);
            string stamp=Guid.NewGuid().ToString("N");
            var pieces=new Dictionary<PixelPoint,(uint[] px,byte[] depth)>();
            foreach(var t in planted.OrderBy(t=>t.bottom))
            {
                var pixels=t.width==3?Sapling(family,t.variant):RegionalTree(family,t.variant,t.width==6);
                for(int j=0;j<t.height;j++)for(int i=0;i<t.width;i++)
                {
                    var q=new PixelPoint(x+t.left+i,y+t.top+j);
                    var tile=new uint[256];
                    for(int r=0;r<16;r++)Array.Copy(pixels,((j*16+r)*t.width+i)*16,tile,r*16,16);
                    if(t.width==4 && j==4 && i is 1 or 2 && fringe?.Contains(q)==true)
                        HangingRoots(tile,pixels,i,t.variant);
                    if(!tile.Any(c=>c!=0) && !trunks.Contains(q))continue;
                    int stem=t.width==6?2:1;
                    bool trunk=i>=stem && i<stem+(t.width==3?1:2) &&
                        j+t.top<t.bottom && j+t.top>=t.bottom-(t.width==6?2:1);
                    tile=HillPlant(tile,mark(q),trunk,j==t.height-1);
                    if(!pieces.TryGetValue(q,out var part))pieces[q]=part=(new uint[256],new byte[256]);
                    byte offset=(byte)(t.bottom-t.top-j);
                    for(int k=0;k<256;k++)
                        if(tile[k]!=0){part.px[k]=tile[k];part.depth[k]=offset;}
                }
            }
            foreach(var (q,part) in pieces)
            {
                byte[] depth=null;
                if(planted.Count>1)
                {
                    int first=Array.FindIndex(part.px,c=>c!=0);
                    if(first>=0)
                    {
                        byte d=part.depth[first];
                        depth=[d];
                        for(int i=first+1;i<256;i++)
                            if(part.px[i]!=0 && part.depth[i]!=d){depth=part.depth;break;}
                    }
                }
                bool solid=trunks.Contains(q);
                put(q,new(part.px,family>=8?23:0,solid,foot,stamp,depth));
                if(solid)spacing?.TreeBase(q);
            }
        }

        private void ScatterStands(HashSet<PixelPoint> open,HashSet<PixelPoint> used,Spacing spacing,
            Func<PixelPoint,DecorBook.Mark> mark,HashSet<PixelPoint> roots,int power,
            HashSet<PixelPoint> fringe=null,Func<PixelPoint,double> abundance=null)
        {
            if(power<=0)return;
            int salt=(abundance==null?1297:359)+_treePass*91;
            void Put(PixelPoint q,Growth part)
            {
                var m=mark(q);
                int tile=part.Solid?Variant(GroundPixels(m.Tile)??_w.UpperPixels(m.Tile)??FieldTile(m.Tile),1):m.Tile;
                int crown=Canopy[q]=Variant(part.Pixels);
                Output[q]=m with {Tile=tile,Foot=part.Foot,Terrain="wild:tree",Stamp=part.Stamp,TreeDepth=part.TreeDepth,Under=m.Tile,Crown=crown,Plant=part.Plant};
                used.Add(q);
                if(part.Solid)spacing.Accept(q,true);
            }
            IEnumerable<PixelPoint> candidates=fringe==null?open:open.Concat(fringe);
            foreach(var p in candidates.OrderBy(p=>Noise(p.X,p.Y,salt)))
            {
                int x=p.X,y=p.Y;
                if(used.Contains(p))continue;
                if((Generating || used.Count>0) && Noise(x,y,salt+1)>=power*(Generating?(abundance?.Invoke(p)??8):47))continue;
                int family=LocalFamily(p);
                if(family==11)continue;
                bool young=IsYoung(p,salt);
                bool giant=!young && (family==3 && Noise(x,y,345)<7300 ||
                    family==0 && Generating && Noise(x,y,345)<1600);
                if(roots!=null && abundance!=null && Habitat(p) is Dunes or Sand or 36 or 14 or 34 &&
                    Noise(x,y,salt+29)>1800)continue;
                PlantStand(p,family,Noise(x,y,salt+3)%4,young,giant,GroupTrees(p,salt),open,used,spacing,mark,roots,null,fringe,Put);
            }
        }
    }
}
