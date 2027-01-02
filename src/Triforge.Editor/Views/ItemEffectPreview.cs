using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

internal sealed class ItemEffectPreview : Control
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(1000 / 30.0) };
    private readonly Dictionary<uint, IBrush> _colors = new();
    private Bitmap _texture;
    private string _textureElement, _strip;
    private CastPicture _textureStyle;
    private bool _nativeHook;
    internal Modding.ItemGameArt GameArt;
    internal ItemPalette Palette;
    private int _frames, _age;
    private ItemEffect _effect;
    private ItemCastMotion _motion;
    private Point _target = new(123, 76), _impact;
    private bool _hit, _block, _drag;
    public bool Playing { get; set; } = true;
    private bool Radial=>_effect?.Shape==ItemCast.Ring;
    private double CanvasW=>Radial?Math.Max(280,2*_effect.Range+40):260;
    private double CanvasH=>Radial?Math.Max(180,2*_effect.Range+28):152;
    private Point Origin=>Radial?new(CanvasW/2,CanvasH/2):new(24,76);
    private double Scale => Math.Max(0.1, Math.Min(Bounds.Width / CanvasW, Bounds.Height / CanvasH));
    private Point Screen(double x, double y) => new((Bounds.Width - CanvasW * Scale) / 2 + x * Scale, (Bounds.Height - CanvasH * Scale) / 2 + y * Scale);
    internal static Color ColorOf(uint c) => Color.FromArgb((byte)(c >> 24), (byte)c, (byte)(c >> 8), (byte)(c >> 16));
    private IBrush ColorBrush(uint c)
    {
        if (!_colors.TryGetValue(c, out var b)) _colors[c] = b = new SolidColorBrush(ColorOf(c));
        return b;
    }

    public ItemEffectPreview()
    {
        MinHeight = 160; ClipToBounds = true;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        _timer.Tick += (_, _) => { if (Playing) { Advance(); Advance(); InvalidateVisual(); } };
        AttachedToVisualTree += (_, _) => { if (_texture == null && _effect != null) Set(_effect); _timer.Start(); };
        DetachedFromVisualTree += (_, _) => { _timer.Stop(); _texture?.Dispose(); _texture = null; };
        PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) { _drag = true; e.Pointer.Capture(this); MoveTarget(e.GetPosition(this)); } };
        PointerMoved += (_, e) => { if (_drag) MoveTarget(e.GetPosition(this)); };
        PointerReleased += (_, e) => { _drag = false; e.Pointer.Capture(null); };
        PointerCaptureLost += (_, _) => _drag = false;
    }

    public void Set(ItemEffect e)
    {
        bool wasRadial=Radial; _effect = e.ForPlay();
        if(Radial&&!wasRadial)_target=new(Origin.X+Math.Min(64,_effect.Range-8),Origin.Y);
        else if(!Radial&&wasRadial)_target=new(123,76);
        if (_texture == null || _textureElement != e.Element || _textureStyle != e.Picture || _strip != e.SpriteStrip || _nativeHook != e.NativeHook)
        {
            _textureElement = e.Element; _textureStyle = e.Picture; _strip = e.SpriteStrip;
            _nativeHook = e.NativeHook;
            var (pixels, frames) = ItemEffectArt.Strip(_effect);
            if (_nativeHook && GameArt != null)
            {
                frames = 3;
                pixels = ModImage.Compose(48, 16, (GameArt.Hook, 0, 0, 16, 16, 0, 0, false, false),
                    (GameArt.Chain, 0, 0, 8, 8, 20, 4, false, false), (GameArt.HookGrip, 0, 0, 8, 8, 36, 4, false, false)).GetPixels();
            }
            if (Palette != null) pixels = pixels.Select(Palette.Map).ToArray();
            _texture?.Dispose(); _texture = Texture(pixels, frames * 16, 16); _frames = frames;
        }
        Replay();
        for (int i = 0; i < 10; i++) Advance();
        InvalidateVisual();
    }

    internal static Bitmap Texture(uint[] px, int width, int height)
    {
        var p = new Picture(width, height);
        for (int i = 0; i < px.Length; i++)
        {
            uint c = px[i];
            p.Bgra[i * 4] = (byte)(c >> 16); p.Bgra[i * 4 + 1] = (byte)(c >> 8);
            p.Bgra[i * 4 + 2] = (byte)c; p.Bgra[i * 4 + 3] = (byte)(c >> 24);
        }
        return Bitmaps.From(p);
    }

    private void MoveTarget(Point p)
    {
        var zero = Screen(0, 0);
        _target = new(Math.Clamp((p.X - zero.X) / Scale, Radial?10:38, CanvasW-11), Math.Clamp((p.Y - zero.Y) / Scale, 10, CanvasH-10));
        Replay();
    }

    public void Replay()
    {
        if (_effect == null) return;
        _motion = new(_effect, Origin.X, Origin.Y, 0);
        _hit = _block = false; _age = 0; InvalidateVisual();
    }
    public void Step() { Advance(); InvalidateVisual(); }

    private void Advance()
    {
        if (_motion == null) return;
        if (++_age > (_effect.Shape == ItemCast.Hook ? 80 : Math.Ceiling(_effect.Range / (double)_effect.Speed) * (_effect.Flight==ItemFlight.Returning?2:1) + _effect.ShotGap*(_effect.RayCount-1) + 46)) Replay();
        if (_effect.Shape != ItemCast.Hook && !_motion.Done)
            _motion.Step((x, y, xx, yy) =>
            {
                if (!EnemyAttackSimulation.SegmentTouches(x, y, xx, yy, _effect.Radius, new Box((int)_target.X - 4, (int)_target.Y - 5, 9, 11))) return CastContact.Pass;
                _hit = true;
                return _effect.Pierce || _effect.Damage == 0 && _effect.Status == null ? CastContact.Pass : CastContact.Hit;
            }, (x, y) => { if (!_block && _effect.CreateBlock) { _block = true; _impact = new(x, y); } },(x,y)=>(_target.X,_target.Y),()=> (Origin.X,Origin.Y));
    }

    public override void Render(DrawingContext ctx)
    {
        var back = ColorBrush(0xff272e28); ctx.FillRectangle(back, new Rect(Bounds.Size));
        if (_motion == null || _texture == null) return;
        void RectAt(double x, double y, double w, double h, uint color)
            => ctx.FillRectangle(ColorBrush(color), new Rect(Screen(x, y), new Size(w * Scale, h * Scale)));
        void Line(double x, double y, double xx, double yy, double width, uint color, double opacity)
        {
            using var op = ctx.PushOpacity(opacity);
            ctx.DrawLine(new Pen(ColorBrush(color), Math.Max(0.7, width * Scale)), Screen(x, y), Screen(xx, yy));
        }
        void Stamp(double x, double y, int frame, double size, double angle = 0)
        {
            var box = new Rect(Screen(x - 8 * size, y - 8 * size), new Size(16 * size * Scale, 16 * size * Scale));
            using var transform = ctx.PushTransform(Matrix.CreateTranslation(-box.Center.X, -box.Center.Y) *
                Matrix.CreateRotation(angle) * Matrix.CreateTranslation(box.Center.X, box.Center.Y));
            ctx.DrawImage(_texture, new Rect(16 * (frame % _frames), 0, 16, 16), box);
        }
        void EffectLine(double x, double y, double xx, double yy, double width, uint color, double opacity) =>
            Line(x, y, xx, yy, width, Palette?.Map(color) ?? color, opacity);
        for(int y=0;y<CanvasH;y+=16)for(int x=0;x<CanvasW;x+=16)
        {
            RectAt(x,y,16,16,((x+y)/16)%2==0?0xff394238:0xff343b32);
            RectAt(x+1,y+1,14,1,0xff444b40);RectAt(x+1,y+15,14,1,0xff2a312b);
        }
        double casterX = Origin.X;
        if (_effect.Shape == ItemCast.Hook)
        {
            bool aligned = Math.Abs(_target.Y - Origin.Y) <= 8 && _target.X - Origin.X <= 128;
            double reach = aligned ? _target.X - Origin.X : 128;
            double outward = Math.Min(_age * 4, reach), backAt = Math.Ceiling(reach / 4) + 4;
            if (_age > backAt)
            {
                if (aligned) casterX += Math.Min(reach - 10, (_age - backAt) * 4);
                else outward = Math.Max(0, reach - (_age - backAt) * 4);
            }
            _hit = aligned && outward >= reach;
            if (_effect.CreateBlock && aligned && casterX >= Origin.X + 14) { _block = true; _impact = Origin; }
            if (_nativeHook && GameArt != null)
            {
                double tip = Origin.X + outward;
                for (int i = 1; i <= Math.Min(7, (int)((tip - casterX) / 8)); i++)
                    Stamp(tip - 8 * i, Origin.Y, 1, 1);
                Stamp(casterX + 8, Origin.Y, 2, 1);
                Stamp(tip, Origin.Y, 0, 1);
            }
            else ItemCastDrawing.Hook(_effect, _motion.Art, _age, casterX, Origin.Y, Origin.X + outward, Origin.Y, EffectLine, Stamp);
        }
        else if (!_motion.Done) ItemCastDrawing.Draw(_motion, EffectLine, Stamp);
        // An original practice figure and a post keep facing and contact readable at game scale.
        uint garb = 0xffabb86a, rim = 0xff4e5b3c, skin = 0xffa9d5e5;
        RectAt(casterX - 6, Origin.Y - 12, 9, 5, rim);
        RectAt(casterX - 4, Origin.Y - 10, 8, 6, skin);
        RectAt(casterX + 2, Origin.Y - 9, 1, 2, 0xff40332e);
        RectAt(casterX - 7, Origin.Y - 4, 10, 9, garb);
        RectAt(casterX - 2, Origin.Y - 2, 8, 3, skin);
        RectAt(casterX - 7, Origin.Y + 5, 4, 4, rim);
        RectAt(casterX, Origin.Y + 5, 4, 4, rim);
        RectAt(_target.X - 4, _target.Y - 7, 8, 15, 0xff635349);
        RectAt(_target.X - 8, _target.Y + 7, 16, 3, 0xff978579);
        RectAt(_target.X - 7, _target.Y - 7, 14, 10, _hit ? 0xff83c7fbu : 0xffbaa38du);
        RectAt(_target.X - 4, _target.Y - 5, 8, 6, 0xff655748);
        RectAt(_target.X - 2, _target.Y - 3, 4, 2, _hit ? 0xffa9e9ffu : 0xffcdb9a1u);
        void Label(string value, double x, double y)
        {
            var text = new FormattedText(value, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                Typeface.Default, Math.Max(9, 8 * Scale), Ui.Cream);
            var at = Screen(x, y);
            ctx.DrawText(text, new Point(Math.Clamp(at.X - text.Width / 2, 1, Math.Max(1, Bounds.Width - text.Width - 1)), at.Y));
        }
        Label("Caster", casterX, Origin.Y + 15);
        Label(_effect.Shape == ItemCast.Hook ? "Anchor" : "Target", _target.X, _target.Y - 20);
        if (_block) { RectAt(_impact.X - 6, _impact.Y - 5, 12, 11, 0xff947890); RectAt(_impact.X - 5, _impact.Y - 5, 10, 2, 0xffd0b2c9); }
    }
}
