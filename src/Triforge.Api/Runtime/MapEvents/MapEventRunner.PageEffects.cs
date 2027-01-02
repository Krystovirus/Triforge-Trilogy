using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private sealed class PageEffectState
    {
        public EventEffects Settings;
        public ParticleSystem Particles;
        public SoundLoop Loop;
        public bool TriedLoop;
    }
    private readonly Dictionary<Live,PageEffectState> _pageEffects = new();
    private static readonly Dictionary<EventParticleKind,ModImage> _effectPixels = new();
    private static int Bound(int n,int min,int max)=>Math.Clamp(n,min,max);
    private static uint EffectTint(int rgb)=>0xff000000u | (uint)((rgb & 255)<<16) | (uint)(rgb&0xff00) | (uint)((rgb>>16)&255);
    internal static ModImage EffectPixels(EventParticleKind kind)
    {
        if(_effectPixels.TryGetValue(kind,out var image))return image;
        string[] rows=kind switch {
            EventParticleKind.Sparkles=>new[]{"..#..","..#..","#####","..#..","..#.."},
            EventParticleKind.Embers=>new[]{".#.","###",".#."},
            EventParticleKind.Smoke=>new[]{".###.","#####","#####",".###.","..#.."},
            EventParticleKind.Leaves=>new[]{"..##.",".####","#####",".##..","#...."},
            _=>new[]{".#.",".#.","###",".#."}
        };
        return _effectPixels[kind]=new ModImage(rows[0].Length,rows.Length,rows.SelectMany(row=>row.Select(c=>c=='#'?0xffffffffu:0u)).ToArray());
    }
    private void ClearPageEffects()
    {
        foreach(var s in _pageEffects.Values){s.Particles?.Remove();s.Loop?.Stop(0.15);}
        _pageEffects.Clear();
    }
    private void RemovePageEffects(Live l)
    {
        if(_pageEffects.Remove(l,out var s)){s.Particles?.Remove();s.Loop?.Stop(0.15);}
    }
    private static ParticleSystem MakePageParticles(EventEffects f)
    {
        var p=Game.Graphics.AddParticles(EffectPixels(f.Particles));
        p.Rate=Bound(f.ParticleRate,0,60); p.Max=120;
        p.Life=Bound(f.ParticleLife,10,500)/100.0;p.Speed=Bound(f.ParticleSpeed,0,100);
        p.Direction=Bound(f.ParticleDirection,0,360);p.Spread=Bound(f.ParticleSpread,0,360);
        p.Width=Bound(f.ParticleWidth,0,64);p.Height=p.Width/3;
        p.StartScale=Bound(f.ParticleSize,25,400)/100.0;p.EndScale=f.Particles==EventParticleKind.Smoke?p.StartScale*1.7:p.StartScale*.65;
        p.StartTint=p.EndTint=EffectTint(f.ParticleColor);
        p.Adds=f.Additive;p.InFront=f.InFront;p.Priority=f.InFront?3:2;
        p.PullY=f.Particles==EventParticleKind.Droplets?65:f.Particles==EventParticleKind.Leaves?9:f.Particles==EventParticleKind.Embers?-10:0;
        p.AnyAngle=f.Particles==EventParticleKind.Leaves;p.Spin=p.AnyAngle?55:0;
        return p;
    }
    private void PageEffectsFrame()
    {
        foreach(var l in _live)
        {
            var f=l.Page?.Effects;
            if(!l.Erased&&!l.Killed&&l.Page?.Prefab is {} prefab&&MapPrefabs.Image(prefab,(Game.Memory.frame_counter/12)%2) is {} art)
            {
                var (px,py)=Origin(l.Event.Map);
                Game.Graphics.DrawWorld(art,0,px+l.Event.X*16,py+l.Event.Y*16,2);
            }
            if(f==null||l.Erased||l.Killed||(l.Page.Sprite>=0&&(l.Sprite==null||!l.Sprite.IsAlive))) {RemovePageEffects(l);continue;}
            if(_pageEffects.TryGetValue(l,out var prev)&&!ReferenceEquals(prev.Settings,f))RemovePageEffects(l);
            if(!_pageEffects.TryGetValue(l,out var s))_pageEffects[l]=s=new(){Settings=f};
            var (ox,oy)=Origin(l.Event.Map);
            int x=(l.Sprite?.X??ox+l.Event.X*16)+Bound(f.OffsetX,-64,64),y=(l.Sprite?.Y??oy+l.Event.Y*16)+Bound(f.OffsetY,-64,64);
            double dx=x-Game.Link.X-8,dy=y-Game.Link.Y-8,distance=Math.Sqrt(dx*dx+dy*dy);
            bool near=f.NearRadius<=0||distance<=Bound(f.NearRadius,1,512);
            if(f.Light&&near)
            {
                int rgb=f.LightColor;var color=new LightColor((rgb>>16&255)/255f,(rgb>>8&255)/255f,(rgb&255)/255f);
                float strength=Bound(f.Strength,0,100)/100f;
                if(f.Pulse>0)strength*=1-(Bound(f.Pulse,0,100)/100f)*(float)(.5+.5*Math.Sin(Game.Memory.frame_counter*Math.PI/64));
                Game.World.Lights.Glow(x,y,Bound(f.Radius,8,192),color,Bound(f.Flicker,0,100)/100f,strength);
            }
            if(near&&distance<640&&f.Particles!=EventParticleKind.None&&Enum.IsDefined(f.Particles))
            {
                s.Particles??=MakePageParticles(f);s.Particles.X=x;s.Particles.Y=y;
            }
            else if(s.Particles!=null){s.Particles.Remove();s.Particles=null;}
            if(!string.IsNullOrWhiteSpace(f.LoopFile))
            {
                int radius=Bound(f.SoundRadius,16,512);
                float volume=(float)(Math.Clamp(1-distance/radius,0,1)*Bound(f.SoundVolume,0,100)/100.0);
                if(volume>0&&!s.TriedLoop)
                {
                    s.TriedLoop=true;
                    var path=DataFile("sounds",f.LoopFile);
                    if(System.IO.File.Exists(path))s.Loop=Game.Sound.PlayLoopAt(path,0);
                }
                if(s.Loop!=null){s.Loop.Volume=volume;s.Loop.Pan=(float)Math.Clamp(dx/radius,-1,1);}
            }
        }
    }
    internal int PageEffectCount=>_pageEffects.Count;
    internal int PageParticleCount=>_pageEffects.Values.Count(s=>s.Particles!=null);
}
