using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>Pictures borrowed without borrowing the donor's native AI or memory layout.</summary>
internal sealed class EnemySkinLook : ILook
{
    private readonly SpriteId _source;
    internal SpriteId Source => _source;
    private readonly Dictionary<Facing, List<SpriteFrame>> _walking = new();
    private readonly Dictionary<SpriteFrame, ModImage> _painted = new();
    private int[][] _colors;
    private (double Hue,double Saturation,double Contrast,double Light)? _grade;
    internal bool HasPictures => _walking.Values.Any(frames => frames.Count > 0);

    internal EnemySkinLook(SpriteId source)
    {
        _source = source;
        var native = Game.Sprites[source].Pictures;
        foreach (var facing in Enum.GetValues<Facing>()) _walking[facing] = native.Walking(facing);
        // Some native enemies are hidden, child sprites, or have no four-way walking animation.
        // Keep the appearance using their real featured/reference pose, never the AI donor's pixels.
        if (_walking.Values.Any(frames => frames.Count == 0) &&
            SpritePlacementArt.Reference(source, Game.World.IsIndoors)?.Frame is { } fallback)
            foreach (var facing in Enum.GetValues<Facing>())
                if (_walking[facing].Count == 0) _walking[facing].Add(fallback);
    }

    public void Draw(Actor actor, int priority)
    {
        if (actor is not Sprite s) return;
        var direction = s.MovesTo;
        if (!DrawStep(s, priority, direction, s.VelocityX == 0 && s.VelocityY == 0 ? 0 : Game.Memory.frame_counter))
            Game.Graphics.DrawGamePicture();
    }

    internal SpriteFrame StepFrame(Facing facing, int ticks) => _walking.TryGetValue(facing,out var frames) && frames.Count>0
        ? frames[(ticks/8)%frames.Count] : null;

    internal bool DrawStep(Sprite actor,int priority,Facing facing,int ticks)
    {
        if (StepFrame(facing,ticks) is not {} frame) return false;
        Game.Graphics.DrawWorld(PictureFor(actor, frame), 0, actor.X-frame.OriginX, actor.Y-frame.OriginY-actor.Z, priority, frame.Mirrored);
        return true;
    }

    internal ModImage PictureFor(Sprite s, SpriteFrame frame)
    {
        var colors = Enumerable.Range(0, 8).Select(p => Game.Graphics.SpritePalettes.ColorsSet(s, p)).ToArray();
        var grade = Game.Graphics.SpritePalettes.GradeOf(s);
        if (_grade != grade || _colors == null || colors.Where((row, i) => !(row == _colors[i] || row != null && _colors[i] != null && row.SequenceEqual(_colors[i]))).Any())
        { _colors = colors; _grade = grade; _painted.Clear(); }
        if (grade == null && colors.All(row => row == null)) return frame.Image;
        if (!_painted.TryGetValue(frame, out var picture))
        {
            var palette = frame.Colours.ToArray();
            int own = Game.Graphics.SpritePalettes.Of(s.GameType), donor = Game.Graphics.SpritePalettes.Of(_source);
            for (int p = 0; p < 8; p++)
            {
                var row = colors[p == donor ? own : p];
                for (int i = 0; row != null && i < 15 && p * 16 + i + 1 < palette.Length; i++) if (row[i] >= 0) palette[p * 16 + i + 1] = (ushort)row[i];
            }
            if (grade is { } g) for (int i=0;i<palette.Length;i++) if (i%16!=0) palette[i]=(ushort)Triforge.Api.Colors.ShiftSnes(palette[i],g.Hue,g.Saturation,g.Contrast,g.Light);
            picture = Recolor(frame, palette);
            _painted[frame] = picture;
        }
        return picture;
    }

    internal static ModImage Recolor(SpriteFrame frame, ushort[] palette)
    {
        if (frame.SpriteVram == null || palette.Length < 128 || frame.Pieces.Length == 0) return frame.Image;
        return ModImage.Compose(frame.Width, frame.Height, frame.Pieces.Reverse().Select(p =>
        {
            var image = GraphicsRegistry.SpriteChars(frame.SpriteVram, ((p.Char & 0x100) << 4) - 0x400, palette, 0, p.Char, p.Size, p.Pal, false);
            return (image, 0, 0, p.Size, p.Size, p.X, p.Y, p.H, p.V);
        }).ToArray());
    }
}
