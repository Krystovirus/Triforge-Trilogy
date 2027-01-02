using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal uint[] GroundPixels(int id)=>TerrainPictures.GetValueOrDefault(id)??_w._openPicture.TilePictures.GetValueOrDefault(id);

        // Never flatten a native stamp into a walkable custom tile. Its old
        // map16 still drives the object and its collision. Fill only the
        // exposed background pixels on the visual layer above it.
        private bool NativeDecoration(int id)=>FieldArt.Scenery(id) || NativeSkullTree && FieldArt.SkullTreeIndex(id)>=0 || id is 218 or 225 or 226 or 113;
        private static bool SceneryPlate(DecorBook.Mark m)=>m?.Terrain=="blend:decor";
        private bool GroundDetail(DecorBook.Mark m)=>m is { Terrain:null, Detail:>=0, Crown:<0, Stamp:null, Foot:0 }
            && RegionalGround(m.Tile);
        private static bool LandscapePlate(DecorBook.Mark m)=>m?.Terrain is "auto:lake" or "auto:cliff" or "auto:path" or "dark:pool";
        private bool CanResurface(PixelPoint p,DecorBook.Mark m,int tile,int top)
        {
            if(OnHill(m))return false;
            if(top>=0 && top!=m?.Detail && top!=m?.Crown && !_w.Raised(p,top))return false;
            if(GroundDetail(m))return top==m.Detail || _w.Raised(p,top);
            if(LandscapePlate(m))return m.Bank>=0;
            if(SceneryPlate(m))return top==m.Detail || _w.Raised(p,top);
            return NativeDecoration(tile) && m?.Terrain==null && m?.Crown is not >=0 && m?.Detail is not >=0 &&
                (top<0 || _w.Raised(p,top)) && GroundPixels(tile)!=null;
        }
        private int SourceFloor(DecorBook.Mark m,int original)
        {
            if(m?.Biome>0)return m.GroundSource;
            if(LandscapePlate(m) && m.Under>=0 && GroundPixels(m.Under)!=null)return m.Under;
            if(NativeDecoration(original) || LandscapePlate(m))return Has(52)?52:Fallback;
            return original;
        }
        private void Resurface(PixelPoint p,DecorBook.Mark m,int id,int code,int origin,
            uint[] ground,HashSet<PixelPoint> paths,Contour trail,Contour pool)
        {
            int original=SourceMap[p.Y,p.X];
            m??=new(original,0);
            int upper=SourceTop[p.Y,p.X];
            void Show(int next)
            {
                if(!_w.Raised(p,upper) && upper!=next)Canopy[p]=next;
            }
            if(GroundDetail(m))
            {
                // Rounded path shoulders and other transparent contact details
                // already sit above the floor. Retain that art and its owner.
                int detail=m.Detail;
                var originalInk=GroundPixels(m.Detail);
                var previous=GroundPixels(m.Tile);
                if(originalInk!=null && previous!=null &&
                    (paths.Contains(new(p.X-1,p.Y)) || paths.Contains(new(p.X+1,p.Y))) &&
                    (paths.Contains(new(p.X,p.Y-1)) || paths.Contains(new(p.X,p.Y+1))))
                {
                    var ink=(uint[])originalInk.Clone();
                    for(int i=0;i<256;i++)
                    {
                        if(ink[i]==0)continue;
                        for(int depth=81;depth>=67;depth-=14)
                        {
                            if(ink[i]!=Shade(previous[i],depth) && ink[i]!=Shade(_atlas.Colors[2][6],depth))continue;
                            ink[i]=Shade(ground[i],depth);
                            break;
                        }
                    }
                    if(!ink.AsSpan().SequenceEqual(originalInk)){detail=Variant(ink);Show(detail);}
                }
                Output[p]=m with { Tile=id, Detail=detail, Biome=code, GroundSource=origin };
                return;
            }
            if(!LandscapePlate(m))
            {
                if(code==0)
                {
                    if(!SceneryPlate(m))return;
                    Show(-1);
                    Output[p]=m with {Terrain=null,Detail=-1,Under=-1,Biome=0,GroundSource=0};
                    return;
                }
                var tile=GroundPixels(original);
                var grass=GroundPixels(52);
                var patch=new uint[256];
                int skull=NativeSkullTree?FieldArt.SkullTreeIndex(original):-1;
                if(skull>=0 && _regionTiles!=null)
                {for(int i=0;i<256;i++)if(_regionTiles[28+skull][i]==0)patch[i]=ground[i];}
                else for(int i=0;i<256;i++)if(tile[i]==_atlas.Colors[2][6] || grass!=null && tile[i]==grass[i])patch[i]=ground[i];
                int detail=patch.Any(c=>c!=0)?Variant(patch):-1;
                if(detail<0 && m.Biome==0)return;
                Show(detail);
                Output[p]=m with {Terrain="blend:decor",Under=id,Detail=detail,Biome=code,GroundSource=origin};
                return;
            }
            var next=m with {Under=id,Biome=code,GroundSource=origin};
            if(m.Terrain=="auto:path")
            {
                if(m.Tile>=BookMap.OwnBase || m.Under<0)
                    next=next with {Tile=PathBlend(p,paths,id,trail)};
            }
            else if(m.Terrain=="dark:pool")
            {
                int detail=Variant(SpringTile(p,pool,ground,out int surface,IsLava(m)));
                Show(detail);
                next=next with {Tile=id,Detail=detail,Surface=surface};
            }
            else
            {
                // The original custom bank may also contain roots, cattails,
                // cliff fragments or animation. Repaint the dry matte only.
                var old=GroundPixels(m.Tile);var layer=GroundPixels(m.Detail);
                var previous=m.Biome>0?GroundPixels(m.Under):null;
                var crown=GroundPixels(m.Crown);
                var pixels=layer==null?new uint[256]:(uint[])layer.Clone();
                bool cliff=m.Terrain=="auto:cliff";
                uint grass=_atlas.Colors[2][6];
                int mid=cliff?84:78,low=cliff?71:59;
                for(int i=0;i<256;i++)
                {
                    if(crown!=null && crown[i]!=0 && pixels[i]==crown[i])continue;
                    uint c=pixels[i]!=0?pixels[i]:old?[i]??0;
                    uint before=previous?[i]??grass;
                    // Runtime art has 5-bit channels, including after a save.
                    static bool Same(uint a,uint b)=>(a&0xfff8f8f8)==(b&0xfff8f8f8);
                    if(Same(c,before) || Same(c,grass))pixels[i]=ground[i];
                    else if(Same(c,Shade(before,mid)) || Same(c,Shade(grass,mid)))pixels[i]=Shade(ground[i],mid);
                    else if(Same(c,Shade(before,low)) || Same(c,Shade(grass,low)))pixels[i]=Shade(ground[i],low);
                    if(old!=null && pixels[i]==old[i] && crown==null)pixels[i]=0;
                }
                int detail=pixels.Any(c=>c!=0)?Variant(pixels):-1;
                Show(detail>=0?detail:m.Crown);
                next=next with {Detail=detail};
            }
            if(next!=m)Output[p]=next;
        }
    }
}
