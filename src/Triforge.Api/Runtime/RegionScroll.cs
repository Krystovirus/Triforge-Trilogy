using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

// Geography is visual. Permission to travel still comes from OpenBorders
// or a successful generated road event. Portals and indoor links do neither.
internal static class RegionScroll
{
    internal sealed record Neighbor(ModWorld World,BookMap Map,int X,int Y);
    private static readonly Dictionary<ModWorld,List<Neighbor>> Views=new();
    private static readonly Dictionary<ModWorld,(int X,int Y)> Places=new();
    private static Walk _walk;
    internal static bool Walking=>_walk!=null;
    // Directional input is sampled one frame before the native walking step.
    internal static bool Landing=>_walk==null || _walk.Tick>=_walk.Time-1;
    internal static List<Neighbor> Visible {get;private set;}

    internal static void Load(WorldBook book,Dictionary<int,RegionAddress> addresses)
    {
        Views.Clear();
        ResetWalk();
        Visible=null;
        ZeldaRtl.RegionView=null;
        var grid=book.Maps.Where(m=>addresses.ContainsKey(m.Id) && WorldBook.WorldOf(m.Id)!=null &&
            m.Width>=32 && m.Height>=32 && m.Tiles is not (null or "" or "area"))
            .GroupBy(m=>{var a=addresses[m.Id];return (a.Group,a.Column,a.Row);})
            .Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        foreach(var ((group,col,row),m) in grid)
        {
            var view=new List<Neighbor>();
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
            {
                if(i==0 && j==0 || !grid.TryGetValue((group,col+i,row+j),out var other))continue;
                if(i==0 && other.Width!=m.Width || j==0 && other.Height!=m.Height)continue;
                int x=i==0?0:i>0?m.Width:-other.Width, y=j==0?0:j>0?m.Height:-other.Height;
                view.Add(new(WorldBook.WorldOf(other.Id),other,x*16,y*16));
            }
            if(view.Count!=0)Views[WorldBook.WorldOf(m.Id)]=view;
        }
        if(Views.Count!=0)OamOwners.ModsTrack=true;
        // Each map's own place, from its neighbours' to theirs.
        Places.Clear();
        foreach(var first in Views.Keys)
        {
            if(!Places.TryAdd(first,(0,0)))continue;
            var todo=new Queue<ModWorld>();todo.Enqueue(first);
            while(todo.TryDequeue(out var world))
                foreach(var n in Views[world])
                    if(Views.ContainsKey(n.World) && Places.TryAdd(n.World,(Places[world].X+n.X,Places[world].Y+n.Y)))todo.Enqueue(n.World);
        }
    }

    internal static bool Linked(int id)=>WorldBook.WorldOf(id) is {} world && Views.ContainsKey(world);

    internal static bool Near(ModWorld current,int map)
    {
        if(!Views.TryGetValue(current,out var view))return false;
        foreach(var n in view)if(n.Map.Id==map)return true;
        return false;
    }

    private static Neighbor Next(ModWorld from,ModWorld to,Facing side)
    {
        if(from==null || to==null || !Views.TryGetValue(from,out var view))return null;
        foreach(var n in view)
            if(n.World==to && (side switch
            {
                Facing.Right=>n.X>0 && n.Y==0, Facing.Left=>n.X<0 && n.Y==0,
                Facing.Down=>n.X==0 && n.Y>0, Facing.Up=>n.X==0 && n.Y<0,_=>false
            }))return n;
        return null;
    }

    internal static bool Road(ScriptEvent ev,ModWorld to,Facing side,int x,int y)
    {
        var from=ModWorldRegistry.Instance.Current;
        if(ev?.Name?.StartsWith("Road · ",StringComparison.Ordinal)!=true ||
            Next(from,to,side) is not {} n || ev.Map!=MapEventRunner.MapNow())return false;
        int dx=n.X/16+x-ev.X,dy=n.Y/16+y-ev.Y;
        return (n.X!=0?dy==0:dx==0) && Math.Abs(dx)+Math.Abs(dy) is >=1 and <=16;
    }

    private sealed class Walk
    {
        public ModWorld From;
        public Neighbor Target;
        public Facing Side;
        public Exit Landing;
        public int X,Y,EndX,EndY,Tick,Time;
        public int ViewX,ViewY;
        public bool Arrived,Protected,Swim;
    }

    internal static bool Start(ModWorld from,ModWorld to,Facing side,int x,int y,bool road,bool swim=false)
    {
        if(_walk!=null)return false;
        if(main_module_index!=9 || player_is_indoors!=0 || Next(from,to,side) is not {} n)return false;
        int ax=link_x_coord,ay=link_y_coord;
        int bx=x*16,by=(y-1)*16;
        // Keep the sub-tile position on a free edge. A road leads to the
        // precise authored landing, including a longer walk past a gate.
        if(!road)
        {
            if(n.X!=0)by=ay;else bx=ax;
        }
        int distance=Math.Max(Math.Abs(bx+n.X-ax),Math.Abs(by+n.Y-ay));
        if(distance>288 || distance==0)return false;
        _walk=new(){From=from,Target=n,Side=side,X=ax,Y=ay,EndX=bx,EndY=by,
            Landing=to.AddExit(0,x,y-1),Swim=swim,Time=Math.Max(2,(distance*2+1)/3)};
        return true;
    }

    internal static void ResetWalk()
    {
        EndFrame();
        _walk=null;
        ZeldaRtl.WalkOffsetX=ZeldaRtl.WalkOffsetY=0;
        ZeldaRtl.WalkPose=-1;
    }

    // During a handoff the underlying actor is parked on one of the two
    // validated cells. A monster there cannot hit the visible walker from afar.
    internal static void EndFrame()
    {
        if(_walk is not {Protected:true} w)return;
        if(link_disable_sprite_damage==1)link_disable_sprite_damage=0;
        w.Protected=false;
    }

    internal static int Step(int inputs)
    {
        if(_walk is not {} w)return inputs;
        var n=w.Target;
        if(main_module_index!=9 || player_is_indoors!=0 ||
            ModWorldRegistry.Instance.Current!=(w.Arrived?n.World:w.From) || ++w.Tick>w.Time)
        {ResetWalk();return inputs;}
        int x=w.X+(int)Math.Round((w.EndX+n.X-w.X)*w.Tick/(double)w.Time);
        int y=w.Y+(int)Math.Round((w.EndY+n.Y-w.Y)*w.Tick/(double)w.Time);
        bool across=n.X>0?x+8>=n.X:n.X<0?x+8<0:n.Y>0?y+16>=n.Y:y+16<0;
        if(!w.Arrived && (across || w.Tick==w.Time))
        {
            // Decode the destination with the normal exit tables and NMI uploads.
            // No intermediate blank frame is presented, and no game frames
            // in which the player can move are consumed by this loop.
            Game.World.ModWorlds.CrossBorder(n.World,w.Landing,w.Side);
            main_module_index=8;
            int errors=ZeldaRtl.RunFrameExceptionCount;
            ZeldaRtl.RegionLoading=true;
            try
            {
                for(int i=0;i<8 && main_module_index is 8 or 16 && errors==ZeldaRtl.RunFrameExceptionCount;i++)
                    ZeldaRtl.RunFrameInternal(0,1);
            }
            finally {ZeldaRtl.RegionLoading=false;}
            if(main_module_index!=9 || ModWorldRegistry.Instance.Current!=n.World)
            {ResetWalk();return 0;}
            link_x_coord=(ushort)w.EndX;
            link_y_coord=(ushort)w.EndY;
            w.Arrived=true;
            if(w.Swim)link_player_handler_state=4;
        }
        if(link_disable_sprite_damage==0){link_disable_sprite_damage=1;w.Protected=true;}
        link_direction_facing=(byte)((int)w.Side*2);
        w.ViewX=x-(w.Arrived?n.X:0);
        w.ViewY=y-(w.Arrived?n.Y:0);
        ZeldaRtl.WalkPose=w.Swim?-1:(w.Tick/5)%6;
        return w.Tick==w.Time ? inputs&0xf0 : 0;
    }

    /// <summary>How far from the camera's own picture the wide one may show the ground, on either side: at a region's outer edge the view stops before Link does.</summary>
    internal static int Reach=>192+2*ZeldaRtl.Env.ppu.extraLeftRight;

    // The ground of the neighbors in the picture (its water, for the HD effects).
    private static readonly Func<int,int,int> Ground=(wx,wy)=>
    {
        if(Visible is {} view)
            foreach(var n in view)
                if((uint)(wx-n.X)<n.Map.Width*16 && (uint)(wy-n.Y)<n.Map.Height*16)
                    return n.World.Tiles[0].TryGetValue((wy-n.Y>>4)*256+(wx-n.X>>4),out var tile)?tile:-1;
        return -1;
    };

    internal static void Camera()
    {
        OwExtTilemap.Beyond=null;
        ZeldaRtl.RegionView=null;
        ZeldaRtl.RegionX=ZeldaRtl.RegionY=0;
        Visible=null;
        if(player_is_indoors!=0 || main_module_index is not (9 or 14 or 15) ||
            ModWorldRegistry.Instance.Current is not {} current || !Views.TryGetValue(current,out var view))return;
        // The native movement step may still consume the previous frame's
        // direction or push the player back inside an edge. Anchor the camera
        // and the player's picture to the same stride after that correction.
        if(_walk is {Tick:>0} w)
        {
            ZeldaRtl.WalkOffsetX=w.ViewX-link_x_coord;
            ZeldaRtl.WalkOffsetY=w.ViewY-link_y_coord;
        }
        int x=link_x_coord+ZeldaRtl.WalkOffsetX-120,y=link_y_coord+ZeldaRtl.WalkOffsetY-104;
        bool l=false,r=false,u=false,d=false;
        foreach(var n in view)
        {
            if(n.Y==0){l|=n.X<0;r|=n.X>0;}
            if(n.X==0){u|=n.Y<0;d|=n.Y>0;}
        }
        ZeldaRtl.RegionView=(x,y,l,r,u,d);
        (ZeldaRtl.RegionX,ZeldaRtl.RegionY)=Places[current];
        Visible=view;
        OwExtTilemap.Beyond=Ground;
    }
}
