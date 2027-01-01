using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor.Controls;

internal sealed class DungeonBoard:Control
{
    internal DungeonDraft Plan;
    internal Dictionary<int,DungeonDraft.Chamber> Preview=new();
    internal int Boss=-1;
    internal readonly Dictionary<int,string> Stairs=new();
    internal int Selected;
    internal Action<int,bool,bool> Stroke;
    internal Action Finished;
    private int _last=-1,_hover=-1;
    private bool _drag,_erase;
    private static readonly IBrush Slate=Ui.Brush("#4c4150"),Tile=Ui.Brush("#855674"),Pin=Ui.Brush("#dba267"),
        Lost=Ui.Brush("#8a333e"),Enemy=Ui.Brush("#ff9a8b"),Border=Ui.Brush("#593c50"),Gilt=Ui.Brush("#ffda88");
    private int _left,_top,_span=16;
    internal bool Fitted=>_span<16;
    internal void ToggleFit()
    {
        if(Fitted){_span=16;_left=_top=0;}
        else
        {
            int l=Plan.Rooms.Min(p=>p%16),r=Plan.Rooms.Max(p=>p%16),t=Plan.Rooms.Min(p=>p/16),b=Plan.Rooms.Max(p=>p/16);
            _span=Math.Clamp(Math.Max(r-l,b-t)+3,6,16);
            _left=Math.Clamp((l+r-_span+1)/2,0,16-_span);_top=Math.Clamp((t+b-_span+1)/2,0,16-_span);
        }
        InvalidateVisual();
    }
    internal void RevealAll(){if(Fitted)ToggleFit();}
    private double Step=>Math.Min(Bounds.Width,Bounds.Height)/_span;
    private Point Centre(int p)=>new(Bounds.Width/2+(p%16-_left+.5-_span*.5)*Step,Bounds.Height/2+(p/16-_top+.5-_span*.5)*Step);
    private int At(Point pos)
    {
        if(Step<=0)return -1;
        int x=(int)Math.Floor((pos.X-Bounds.Width/2)/Step+_left+_span*.5),y=(int)Math.Floor((pos.Y-Bounds.Height/2)/Step+_top+_span*.5);
        return (uint)x>=16 || (uint)y>=16?-1:x+y*16;
    }
    public override void Render(DrawingContext dc)
    {
        base.Render(dc);
        dc.FillRectangle(Ui.MapBack,new Rect(Bounds.Size));
        if(Plan==null || Step<3)return;
        using var clip=dc.PushClip(new Rect(Bounds.Size));
        double s=Step;
        var route=Plan.Distances();
        var line=new Pen(Border,1);var gold=new Pen(Ui.Gold,Math.Max(3,s*.16));
        var white=new Pen(Ui.Cream,1.6);
        var font=new Typeface(FontFamily.Default,FontStyle.Normal,FontWeight.Bold);
        Rect Cell(Point c,double r)=>new(c.X-r*s,c.Y-r*s,2*r*s,2*r*s);
        void Label(Point c,string text,IBrush color,double size)
        {
            var t=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,s*size,color);
            dc.DrawText(t,new Point(c.X-t.Width/2,c.Y-t.Height/2));
        }
        for(int p=0;p<256;p++)
        {
            Point c=Centre(p);
            dc.DrawRectangle(_hover==p?Ui.Island2:Ui.Bg,null,Cell(c,.466),3,3);
            if(Plan.Protected.Contains(p))
            {
                dc.DrawRectangle(Slate,line,Cell(c,.37),3,3);Label(c,"■",Ui.Muted,.38);
            }
            else if(Plan.Avoid.Contains(p))Label(c,"×",Slate,.51);
            else dc.DrawEllipse(Border,null,c,1,1);
        }
        foreach(int door in Plan.Doors)dc.DrawLine(gold,Centre(door>>8),Centre(door&255));
        foreach(int p in Plan.Rooms)
        {
            var c=Centre(p);
            bool here=p==Plan.Start;
            var fill=!route.ContainsKey(p)?Lost:here?Ui.Ok:Tile;
            dc.DrawRectangle(fill,Plan.Pinned.Contains(p)?new Pen(Pin,1.7):null,Cell(c,.385),4,4);
            if(p==Boss)
            {
                dc.DrawRectangle(Enemy,null,Cell(c,.36),4,4);Label(c,"B",Ui.Cream,.49);
            }
            else if(Stairs.TryGetValue(p,out string way))
            {
                dc.DrawRectangle(Gilt,null,Cell(c,.365),4,4);
                Label(c,way,Ui.Ink,.305);
                if(Preview[p].Guards.Count>0)dc.DrawEllipse(Enemy,new Pen(Ui.Ink,1),new Point(c.X+s*.25,c.Y+s*.28),s*.085,s*.085);
            }
            else if(here)Label(c,"IN",Ui.Ink,.35);
            else if(Preview.TryGetValue(p,out var ch))
            {
                bool enemy=ch.Guards.Count>0,chest=ch.Prize.HasValue;
                if(chest)
                {
                    var center=new Point(c.X,c.Y-(enemy?s*.10:0));
                    dc.DrawRectangle(Gilt,null,new Rect(center.X-s*.2,center.Y-s*.14,s*.4,s*.28),1.4,1.4);
                    dc.DrawLine(new Pen(Ui.Ink,1.2),new(center.X-s*.2,center.Y),new(center.X+s*.2,center.Y));
                    dc.DrawRectangle(Ui.Ink,null,Cell(center,.045));
                }
                if(enemy)
                {
                    if(chest)dc.DrawEllipse(Enemy,null,new Point(c.X,c.Y+s*.2),s*.08,s*.08);
                    else
                    {
                        var pen=new Pen(Enemy,Math.Max(1.6,s*.078));
                        foreach(int d in new[]{-1,1})
                        {
                            dc.DrawLine(pen,new(c.X-s*.19*d,c.Y-s*.20),new(c.X+s*.19*d,c.Y+s*.20));
                            dc.DrawLine(pen,new(c.X+s*.025*d,c.Y+s*.18),new(c.X+s*.18*d,c.Y+s*.025));
                        }
                    }
                }
                if(!chest && !enemy)Label(c,Plan.Role(p)==DungeonDraft.Purpose.Rest?"✦":"·",Ui.Cream,.53);
            }
        }
        // Keep room labels and stair arrows visible. Small silver locks spend one key.
        // The larger gold plates all accept the same reusable boss key.
        foreach(var (p,chamber) in Preview)
        {
            var c=Centre(p);
            IBrush Metal(bool big)=>big?Ui.Gold:Brushes.LightCyan;
            if(chamber.Key is {} key)
            {
                var ink=Metal(key==Triforge.Api.ReceiptId.BigKey);
                double u=Math.Max(1.15,s*.031);
                double x=c.X-s*.22,y=c.Y-s*.28;
                dc.DrawRectangle(Ui.Ink,null,new Rect(x-u*3,y-u*3,14*u,6*u),2,2);
                dc.DrawEllipse(null,new Pen(ink,u*1.4),new Point(x,y),1.65*u,1.65*u);
                dc.DrawLine(new Pen(ink,u*1.45),new Point(x+u*1.8,y),new Point(x+u*9,y));
                foreach(int tooth in new[]{6,8})dc.DrawLine(new Pen(ink,u*1.3),new Point(x+u*tooth,y),new Point(x+u*tooth,y+2*u));
            }
            foreach(var d in chamber.Shape.Doors.SelectMany(list=>list))
            {
                if(d.Side is not (Triforge.Api.Facing.Right or Triforge.Api.Facing.Down) ||
                    d.DoorType is not (Triforge.Api.RoomDoorType.SmallKey or Triforge.Api.RoomDoorType.BigKey))continue;
                var ink=Metal(d.DoorType==Triforge.Api.RoomDoorType.BigKey);
                double x=c.X+(d.Side==Triforge.Api.Facing.Right?s/2:0),y=c.Y+(d.Side==Triforge.Api.Facing.Down?s/2:0);
                double u=Math.Max(.85,s*.024);
                dc.DrawRectangle(Ui.Ink,null,new Rect(x-5*u,y-6*u,10*u,11*u),2,2);
                dc.DrawRectangle(null,new Pen(ink,u*1.4),new Rect(x-u*2,y-u*4.4,4*u,5*u),2,2);
                dc.DrawRectangle(ink,null,new Rect(x-3.4*u,y-1.3*u,6.8*u,5*u),1,1);
                dc.DrawEllipse(Ui.Ink,null,new Point(x,y+u),u,u*1.5);
            }
        }
        if(Selected>=0)dc.DrawRectangle(null,white,Cell(Centre(Selected),.465),5,5);
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        var at=e.GetCurrentPoint(this);int cell=At(at.Position);
        if(cell<0 || !at.Properties.IsLeftButtonPressed && !at.Properties.IsRightButtonPressed)return;
        _drag=true;_erase=at.Properties.IsRightButtonPressed;_last=cell;
        e.Pointer.Capture(this);Stroke?.Invoke(cell,_erase,true);e.Handled=true;
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        int cell=At(e.GetPosition(this));
        if(_hover!=cell){_hover=cell;InvalidateVisual();}
        if(!_drag || cell<0 || cell==_last)return;
        // Visit every crossed square, including when the pointer moves
        // several cells per event. Always turn through a shared doorway.
        int x=_last%16,y=_last/16,dx=cell%16-x,dy=cell/16-y,ix=0,iy=0;
        while(ix<Math.Abs(dx) || iy<Math.Abs(dy))
        {
            if((2*ix+1)*Math.Abs(dy)<(2*iy+1)*Math.Abs(dx)){x+=Math.Sign(dx);ix++;}
            else {y+=Math.Sign(dy);iy++;}
            Stroke?.Invoke(x+y*16,_erase,false);
        }
        _last=cell;
    }
    private void End()
    {
        if(!_drag)return;_drag=false;_last=-1;Finished?.Invoke();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e){End();e.Pointer.Capture(null);}
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e){End();base.OnPointerCaptureLost(e);}
    protected override void OnPointerExited(PointerEventArgs e){_hover=-1;InvalidateVisual();base.OnPointerExited(e);}
}
