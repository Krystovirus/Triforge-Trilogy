using System;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>Keep native combat/contact logic, but draw the direction and step cycle of the
/// authored locomotion instead of the native routine's unrelated poses. No replacement
/// of the actor's look or AI is persisted; a temporary animation retains precedence.</summary>
internal sealed class EnemyWalkPresentation : ILook
{
    private readonly EnemySkinLook _native;
    private Facing _facing;
    private int _ticks;
    private double _stride;
    private bool _moving;
    internal EnemyWalkPresentation(Sprite actor)
    {
        _facing=actor.Facing;
        _native=new EnemySkinLook(SpriteVariant.Of(actor)?.Base ?? actor.GameType);
    }
    internal Facing Direction => _facing;
    internal int Ticks => _moving ? _ticks : 0;
    internal SpriteFrame Frame => _native.StepFrame(_facing,Ticks);
    /// <summary>Where the actor is inside its pixel, to be given to Observe once it has moved.</summary>
    internal static (byte X,byte Y,byte Z) PartsOf(Actor actor)=>actor.PixelParts;
    internal void Observe(Actor actor,int x,int y,(byte X,byte Y,byte Z) parts)
    {
        if(!actor.Exists)return;
        int dx=actor.X-x,dy=actor.Y-y;
        var after=actor.PixelParts;
        int subX=dx*256+after.X-parts.X, subY=dy*256+after.Y-parts.Y;
        bool moved=subX!=0||subY!=0;
        _moving=moved;
        if (moved)
        {
            int vx=subX,vy=subY;
            if(vx!=0||vy!=0)_facing=Math.Abs(vx)>=Math.Abs(vy)?(vx<0?Facing.Left:Facing.Right):(vy<0?Facing.Up:Facing.Down);
            _stride=(_stride+Math.Max(Math.Abs(subX),Math.Abs(subY))/256.0)%24000;
            _ticks=(int)_stride;
        }
        else { _facing=actor.Facing; _ticks=0; _stride=0; }
        actor.Facing=_facing;
    }
    internal bool CanDraw(ILook active)=>active==null||active is DatabaseLook or EnemySkinLook;
    public void Draw(Actor actor,int priority)
    {
        if(actor is not Sprite sprite)return;
        if(sprite.ActiveLook is DatabaseLook custom)
        {
            if(custom.DrawWay(actor,priority,_facing,Ticks,0,null))return;
            if(Frame is {} f && custom.DrawPose(actor,priority,$"{f.Graphics}:{f.Direction}"))return;
            custom.Draw(actor,priority);return;
        }
        var skin=sprite.ActiveLook as EnemySkinLook??_native;
        if(!skin.DrawStep(sprite,priority,_facing,Ticks))Game.Graphics.DrawGamePicture();
    }
}
