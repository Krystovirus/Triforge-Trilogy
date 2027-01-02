using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>Original, tile-scale decorative map objects with ready-to-use effects. No game artwork is redistributed.</summary>
public static class MapPrefabs
{
    public sealed record Entry(string Id,string Name,string Description,string Effects);
    public static IReadOnlyList<Entry> All {get;}=new Entry[]{
        new("lantern","Lit lantern","A warm hanging lantern with a gently flickering light.","torch"),
        new("brazier","Fire brazier","A bronze bowl of flame with rising embers.","torch"),
        new("campfire","Campfire","A crackling fire and glowing embers on a bed of rocks.","torch"),
        new("crystal","Glowing crystal","A bright cyan crystal with pulsing magical light.","crystal"),
        new("fountain","Water fountain","A stone basin with a softly animated water spray.","fountain"),
        new("smoke","Smoke vent","A metal grate emitting drifting smoke.","smoke"),
        new("fairy","Fairy light","A floating pink wisp with a magical aura.","fairy"),
        new("leaves","Leafy planter","A patch of greenery with drifting leaves.","leaves")
    };
    public static Entry Find(string id)=>All.FirstOrDefault(p=>p.Id==id);
    public static EventPage Page(string id)
    {
        var prop=Find(id)??throw new ArgumentException("Unknown prefab",nameof(id));
        var fx=EventEffects.Preset(prop.Effects);
        fx.OffsetY=id is "lantern" or "brazier" or "campfire"?5:8;
        if(id=="campfire"){fx.Radius=68;fx.ParticleRate=14;}
        if(id=="lantern"){fx.Radius=40;fx.Flicker=22;fx.ParticleRate=0;}
        return new(){Sprite=-1,Trigger=EventTrigger.Call,Prefab=id,Effects=fx};
    }
    private static readonly Dictionary<(string Id,int Frame),ModImage> Images=new();
    private static uint C(int rgb)=>0xff000000u|(uint)((rgb&255)<<16)|(uint)(rgb&0xff00)|(uint)((rgb>>16)&255);
    public static uint[] Pixels(string id,int frame=0)
    {
        uint[] p=new uint[256];int flick=frame%2;
        void Rect(int x,int y,int w,int h,int c){for(int yy=y;yy<y+h;yy++)for(int xx=x;xx<x+w;xx++)if((uint)xx<16&&(uint)yy<16)p[yy*16+xx]=C(c);}
        void Shape(int x,int y,string[] rows,params int[] colors){for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++)if(rows[j][i] is >= '1' and <= '9')Rect(x+i,y+j,1,1,colors[rows[j][i]-'1']);}
        void Flame(int x,int y){Shape(x,y+flick,new[]{"..1...","..12..",".1221.",".1231.","122321","123321",".2221."},0x9d4325,0xff9e35,0xffec91);}
        switch(id)
        {
            case "lantern":
                Rect(7,0,2,2,0x554f43);Rect(5,2,6,2,0x3f3431);Rect(4,4,8,8,0x3b3330);Rect(5,5,6,6,0xf6b84f);Rect(6,6,4,4,flick==0?0xffe7a2:0xffd374);Rect(7,4,2,8,0xbd8129);Rect(4,12,8,2,0x514039);Rect(6,14,4,1,0x29252b);break;
            case "brazier":
                Rect(5,13,6,2,0x43332b);Rect(7,10,2,3,0x9b744b);Rect(3,8,10,2,0x533b2c);Rect(4,10,8,1,0xa87845);Flame(5,1);break;
            case "campfire":
                Rect(3,12,10,2,0x3b302d);Rect(2,11,3,3,0x776752);Rect(11,11,3,3,0x776752);Rect(4,10,8,2,0x9b6240);Rect(5,12,6,1,0x53392e);Flame(5,3);break;
            case "crystal":
                Shape(3,1,new[]{"....1.....","...121....","..12231...","..122331..",".1223331..",".1223331..","122233331.","122333341.",".1233441..","..13441...","...141....","....1....."},0x244a69,0x87e6f1,0x48b4d3,0x326caa);Rect(4,13,9,2,0x4b575a);Rect(5,12,7,1,0x8c9b9a);break;
            case "fountain":
                Rect(2,10,12,4,0x46575d);Rect(3,11,10,2,0x7496a0);Rect(1,9,14,2,0xa1b6b0);Rect(3,9,10,1,0x357dba);Rect(7,4,2,6,0x899d9d);Rect(6,3,4,1,0xc6d8d3);Rect(4+flick,2,2,2,0x76dafa);Rect(10-flick,2,2,2,0x76dafa);Rect(3,5,1,3,0x9ce8ff);Rect(12,5,1,3,0x9ce8ff);break;
            case "smoke":
                Rect(3,8,10,6,0x323740);Rect(2,7,12,2,0x65717a);Rect(3,13,10,1,0x849099);for(int x=4;x<13;x+=2)Rect(x,9,1,3,0x89969e);Rect(6,4-flick,4,2,0x747d87);Rect(8,1+flick,3,2,0xa9b1b3);break;
            case "fairy":
                Shape(2,2+flick,new[]{"....1.....","....2.....","..11211...",".1233321..","123444321.",".1233321..","..11211...","....2.....","....1....."},0xa753b6,0xee8af2,0xffb8ff,0xfff2e9);break;
            case "leaves":
                Rect(3,11,10,4,0x80543a);Rect(2,10,12,2,0xc08a59);Rect(4,8,8,2,0x365b3c);Shape(2,2,new[]{"..11..11..",".12211221.","1223322331",".12222231.","..122231..","....11...."},0x25482d,0x4b8346,0x8fb85a);Rect(7,7,2,3,0x5e6440);break;
        }
        return p;
    }
    /// <summary>The picture of one (<see cref="Entry.Id"/>), to draw yourself; most have two frames, 0 and 1. Null: there is no such object.</summary>
    public static ModImage Image(string id,int frame=0)
    {
        if(Find(id)==null)return null;var key=(id,frame%2);
        if(!Images.TryGetValue(key,out var img))Images[key]=img=new ModImage(16,16,Pixels(id,key.Item2));return img;
    }
}
