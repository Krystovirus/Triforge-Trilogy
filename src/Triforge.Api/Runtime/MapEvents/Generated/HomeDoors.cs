using System;
using System.Linq;
using Triforge.Api;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private int _homeRoom=-1,_homeOpened;
    private bool _homeKey;
    private HomePassages _home;
    private byte[] _homeOriginal;
    private string _homeSave;
    private HomeExit _street;
    private int _streetSwing,_streetHold;
    private int[] _homeSwing;

    private void LeaveHome()
    {
        if(_home!=null && main_module_index==7 && dungeon_room_index==_homeRoom)
            SetHomeDoors(_home,_homeOriginal,-1);
        _home=null;_homeRoom=-1;_homeOriginal=null;
        _street=null;_homeSwing=null;_streetSwing=_streetHold=0;
    }

    internal static void SetHomeDoors(HomePassages plan,byte[] original,int opened)
    {
        for(int i=0;i<plan.Doors.Length;i++)
        for(int n=0;n<16;n++)
            Set_dung_bg2_attr_table(plan.Doors[i].Cell(n),
                plan.Arches || (opened&1<<i)!=0?original[16*i+n]:(byte)1);
    }

    private void HomeFrame()
    {
        if(main_module_index!=7 || submodule_index!=0)return;
        int room=dungeon_room_index;
        bool first=_homeRoom!=room;
        if(first)
        {
            LeaveHome();
            _homeRoom=room;
            _home=RoomRelief.Passages(room);
            _street=HomeExit.Find(room,_live.Select(l=>l.Event));
            if(_home!=null)
            {
                _homeSave="Passages:"+_map;
                int state=Data.Get(_homeSave,0);
                _homeOpened=state&255;_homeKey=(state&256)!=0;
                _homeSwing=new int[_home.Doors.Length];
                _homeOriginal=new byte[16*_home.Doors.Length];
                for(int i=0;i<_home.Doors.Length;i++)
                for(int n=0;n<16;n++)_homeOriginal[i*16+n]=Get_dung_bg2_attr_table(_home.Doors[i].Cell(n));
            }
        }
        if(_home==null && _street==null)return;
        var (ox,oy)=Origin(_map);
        int x=link_x_coord+8-ox,y=link_y_coord+16-oy;
        if(_street!=null)
        {
            // The normal transfer still owns both walk-on squares. A door is
            // already open behind arrivals and never moves or blocks them.
            if(first && Math.Abs(x-_street.Centre)<=24 && Math.Abs(y-_street.Threshold)<=36)
            {
                _streetSwing=6;_streetHold=9;
            }
            bool near=_street.Near(x,y);
            if(near && _streetSwing==0 && !first)Game.Sound.PlayEffect(SoundEffect.DoorOpen);
            if(_streetHold>0)_streetHold--;
            else _streetSwing=Math.Clamp(_streetSwing+(near?1:-1),0,6);
        }
        if(_home!=null)OpenHomeDoors(first,x,y);
        DrawHome();
    }

    // Also behind a text or the item menu, where nothing of it moves.
    private void DrawHome()
    {
        if(_map==null || _homeRoom!=dungeon_room_index)return;
        var (ox,oy)=Origin(_map);
        void Paint(ModImage art,int u,int v)=>Game.Graphics.DrawWorldStanding(art,0,ox+u,oy+v,oy+v+28);
        _street?.Draw(Paint,_streetSwing);
        _home?.Draw(frame_counter,Paint,_homeOpened,_homeKey,_homeSwing);
    }

    private void OpenHomeDoors(bool first,int x,int y)
    {
        if(_blocking==null && Game.World.IsPlaying && !_home.Arches)
        {
            bool take=!_homeKey && _home.Collect(x,y);
            _homeKey|=take;
            int next=_home.Approach(_homeOpened,_homeKey,x,y);
            if(take || next!=_homeOpened)
            {
                _homeOpened=next;
                Data.Set(_homeSave,next|(_homeKey?256:0));
                Game.Sound.PlayEffect(take?SoundEffect.Secret:SoundEffect.DoorOpen);
            }
        }
        int clear=0;
        for(int i=0;i<_homeSwing.Length;i++)
        {
            var d=_home.Doors[i];
            int reach=Math.Max(Math.Abs(x-8*d.X-16),Math.Abs(y-8*d.Y-16));
            bool pass=(_homeOpened&1<<i)!=0 && (d.Near(x,y) || _homeSwing[i]>0 && reach<42);
            _homeSwing[i]=first && pass?6:Math.Clamp(_homeSwing[i]+(pass?1:-1),0,6);
            if(_homeSwing[i]>=4)clear|=1<<i;
        }
        if(!_home.Arches)SetHomeDoors(_home,_homeOriginal,clear);
    }
}
