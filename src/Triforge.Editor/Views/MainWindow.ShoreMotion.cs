using Avalonia;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private sealed record BankPixel(int X,int Y,int Tile,uint Color);
    private List<BankPixel> _bankMotion=new();
    private int _tidePhase;
    internal sealed record GlowCell(int X,int Y,int Tile,uint[] Strip,uint[] Floor);
    private readonly List<GlowCell> _luminous=new();

    // Keep the saved sheet immutable. The running map and the brush preview
    // animate only the water-colored pixels of a verified shore detail.
    private List<BankPixel> LakePixels(ShapeWindow preview,int[,] upper)
    {
        var result=new List<BankPixel>();
        var lit=preview==null?_luminous:preview._lights;
        lit.Clear();
        var sequences=new Dictionary<(int,int,int,int),uint[]>();
        if(_open?.Kind!=MapKind.Field || !_work.TryGetValue(OpenKey,out var lower))return result;
        var key=$"{OpenKey}/0/{lower.GetLength(1)}/{lower.GetLength(0)}";
        void Add(PixelPoint p,DecorBook.Mark m)
        {
            int kind=SpectralMotion.Kind(m.Terrain,m.Plant);
            if(m.Cascade==null && kind==0 && (m.Terrain!="auto:lake" || m.Detail<0 || m.Bank<0) ||
                (uint)p.X>=upper.GetLength(1) || (uint)p.Y>=upper.GetLength(0))return;
            int id=upper[p.Y,p.X];
            if(preview!=null)id=preview.Canopy.GetValueOrDefault(p,id);
            if(m.Cascade is {} fall && id==fall.Art)
            {
                var back=fall.Previous<0?null:FieldPixels(p,fall.Previous,preview);
                var sheet=WaterfallMotion.Strip(fall,p.X,p.Y,back,m.Terrain);
                var ground=preview==null?null:preview.GroundPixels(m.Tile);
                lit.Add(new(p.X*16,p.Y*16,id,sheet,ground));
                return;
            }
            if(kind!=0)
            {
                if(id<0 || id!=(kind==SpectralMotion.Crystal?m.Crown:m.Detail))return;
                var cacheKey=(id,kind,p.X&7,p.Y&7);
                if(!sequences.TryGetValue(cacheKey,out var strip))
                {
                    var art=FieldPixels(p,id,preview);if(art==null)return;
                    sequences[cacheKey]=strip=SpectralMotion.Strip(art,kind,p.X,p.Y);
                }
                var floor=preview==null?null:preview.TerrainPictures.GetValueOrDefault(m.Tile)??_openPicture.TilePictures.GetValueOrDefault(m.Tile);
                lit.Add(new(p.X*16,p.Y*16,id,strip,floor));
                return;
            }
            if(m.Detail!=id && !Raised(p,id,preview))return;
            var px=FieldPixels(p,id,preview);
            if(px==null)return;
            for(int i=0;i<256;i++)
                if(ShoreMotion.Wet(px[i]))result.Add(new(p.X*16+i%16,p.Y*16+i/16,id,px[i]));
        }
        if(_decor.Depth.TryGetValue(key,out var saved))
            foreach(var (k,m) in saved)
            {
                var p=new PixelPoint(k&65535,k>>16);
                if(preview?.Output.ContainsKey(p)==true || (uint)p.X>=lower.GetLength(1) ||
                    (uint)p.Y>=lower.GetLength(0) || lower[p.Y,p.X]!=m.Tile)continue;
                Add(p,m);
            }
        if(preview!=null)foreach(var (p,m) in preview.Output)Add(p,m);
        return result;
    }

    private static bool Ripple(List<BankPixel> water,List<GlowCell> lights,Picture pic,WriteableBitmap bitmap,int phase,int[,] upper)
    {
        if(pic==null || bitmap==null || water.Count==0 && lights.Count==0)return false;
        int x0=pic.Width,y0=pic.Height,x1=-1,y1=-1;
        foreach(var p in water)
        {
            int x=p.X,y=p.Y;
            if(x>=pic.Width || y>=pic.Height || (upper!=null &&
                ((y>>4)>=upper.GetLength(0) || (x>>4)>=upper.GetLength(1) || upper[y>>4,x>>4]!=p.Tile)))continue;
            uint c=ShoreMotion.Water(p.Color,x,y,phase);
            int i=4*(y*pic.Width+x);
            pic.Bgra[i]=(byte)(c>>16);pic.Bgra[i+1]=(byte)(c>>8);pic.Bgra[i+2]=(byte)c;
            x0=Math.Min(x,x0);y0=Math.Min(y,y0);x1=Math.Max(x,x1);y1=Math.Max(y,y1);
        }
        foreach(var cell in lights)
        {
            int x=cell.X,y=cell.Y;
            if(x+16>pic.Width || y+16>pic.Height || upper!=null &&
                ((y>>4)>=upper.GetLength(0) || (x>>4)>=upper.GetLength(1) || upper[y>>4,x>>4]!=cell.Tile))continue;
            for(int j=0;j<256;j++)
            {
                uint c=cell.Strip[256*phase+j];
                if(c==0 && cell.Floor!=null)c=cell.Floor[j];
                int i=4*((y+j/16)*pic.Width+x+j%16);
                pic.Bgra[i]=(byte)(c>>16);pic.Bgra[i+1]=(byte)(c>>8);pic.Bgra[i+2]=(byte)c;pic.Bgra[i+3]=(byte)(c>>24);
            }
            x0=Math.Min(x,x0);y0=Math.Min(y,y0);x1=Math.Max(x+15,x1);y1=Math.Max(y+15,y1);
        }
        if(x1<0)return false;
        Bitmaps.Update(bitmap,pic,new PixelRect(x0,y0,x1-x0+1,y1-y0+1));
        return true;
    }

    private void TickShores()
    {
        _tidePhase=(_tidePhase+1)%ShoreMotion.Frames;
        if(Shapes!=null)Shapes.TickShore(_tidePhase);
        else if(_open?.Kind==MapKind.Field && _upper.TryGetValue(OpenKey,out var upper) &&
            Ripple(_bankMotion,_luminous,_upperPic,_upperBmp,_tidePhase,upper))
        {
            if(_extraComposite!=null)RefreshExtraCells(_bankMotion.Select(p=>new PixelPoint(p.X/16,p.Y/16)).Concat(_luminous.Select(p=>new PixelPoint(p.X/16,p.Y/16))));
            _map.InvalidateVisual();
        }
    }

    internal sealed partial class ShapeWindow
    {
        private Picture _wavePic;
        private List<BankPixel> _tide=new();
        internal readonly List<GlowCell> _lights=new();
        internal int WaveSample(int phase)
        {
            int sample=17;
            foreach(var p in _tide)
                sample=unchecked(31*sample+(int)ShoreMotion.Water(p.Color,p.X,p.Y,phase));
            foreach(var cell in _lights)
                for(int i=0;i<256;i++)sample=unchecked(31*sample+(int)cell.Strip[phase*256+i]);
            return sample;
        }
        internal void TickShore(int phase)
        {
            if((Inline || IsVisible || Studio && !Comparing) && !_dragging && Ripple(_tide,_lights,_wavePic,CanvasMap.Bitmap,phase,null))
                { CanvasMap.InvalidateVisual(); if(Inline)_w._map.InvalidateVisual(); }
        }
    }
}
