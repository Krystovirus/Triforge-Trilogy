using System;

namespace Triforge.Host.Adventure;

// A bit per tile. The original four-byte position save stays independent.
internal sealed class Exploration
{
    internal const int Scale=6, Width=World.Width*Scale;
    readonly byte[] seen = new byte[17280/8];
    static readonly int[] start = { 0,4800,8640,13440 };
    int last=-1;
    internal bool Changed { get; private set; }

    internal byte[] Snapshot() => (byte[])seen.Clone();

    internal bool Restore(byte[] bytes)
    {
        if (bytes.Length!=seen.Length) return false;
        bytes.CopyTo(seen,0);
        last=-1;
        return true;
    }

    internal void Reveal(World world)
    {
        int at=start[world.Region]+world.Y*World.Width+world.X;
        if (at==last) return;
        last=at;
        for(int dy=-5;dy<=5;dy++)
        for(int dx=-5;dx<=5;dx++)
        {
            int x=world.X+dx, y=world.Y+dy;
            if(x<0 || y<0 || x>=World.Width || y>=world.Height || dx*dx+dy*dy>26) continue;
            int k=at+dy*World.Width+dx;
            byte bit=(byte)(1<<(k%8));
            if ((seen[k/8]&bit)!=0) continue;
            seen[k/8]|=bit;
            Changed=true;
        }
    }

    // Smooth only the cover boundary. This runs on movement, never once per draw.
    internal void Cover(World world,uint[] pixels)
    {
        int h=world.Height*Scale;
        int Opacity(int x,int y)
        {
            int k=start[world.Region]+Math.Clamp(y,0,world.Height-1)*World.Width+Math.Clamp(x,0,World.Width-1);
            return (seen[k/8]&(1<<(k%8)))==0 ? 255 : 0;
        }
        for(int y=0;y<h;y++)
        for(int x=0;x<Width;x++)
        {
            int i=(x+Scale/2)/Scale-1,j=(y+Scale/2)/Scale-1;
            int u=(x+Scale/2)%Scale,v=(y+Scale/2)%Scale;
            int a=Opacity(i,j)*(Scale-u)+Opacity(i+1,j)*u;
            int b=Opacity(i,j+1)*(Scale-u)+Opacity(i+1,j+1)*u;
            int alpha=(a*(Scale-v)+b*v)/(Scale*Scale);
            uint cloud=AtlasSky.Cloud(2*x,2*y);
            if(alpha>0 && alpha<255) alpha=Math.Clamp(alpha+(int)(cloud&255)-210,0,255);
            uint t=(uint)alpha;
            pixels[y*Width+x]=(t<<24) | (((cloud&0xff)*t/255)) |
                (((cloud>>8&0xff)*t/255)<<8) | (((cloud>>16&0xff)*t/255)<<16);
        }
        Changed=false;
    }
}
