using System;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>A visual replay of pictures captured by the native sprite API.</summary>
internal sealed class NativeAnimationPlayback : IActorAnimation
{
    private readonly SpriteFrame[] _frames;
    private readonly EnemySkinLook _colors;
    private readonly bool _loop;
    private int _at;

    private NativeAnimationPlayback(SpriteId source, SpriteFrame[] frames, bool loop)
    {
        _frames = frames;
        _colors = new EnemySkinLook(source);
        _loop = loop;
    }

    internal static NativeAnimationPlayback Create(SpriteId source, bool motion, int pose, int frames, bool loop)
    {
        var pictures = Game.Sprites[source].Pictures;
        var shown = pictures.Shown();
        if (motion && pose is >= 1 and <= 4)
        {
            var steps = pictures.Walking((Facing)(pose - 1));
            if (steps.Count > 0) return new(source, steps.SelectMany(f => Enumerable.Repeat(f, 8)).ToArray(), loop);
        }
        if (motion)
        {
            var timeline = pictures.Timeline.Select(i => i >= 0 && i < shown.Count ? shown[i].Frame : null).ToArray();
            if (timeline.Any(f => f != null)) return new(source, timeline, loop);
        }
        int graphics = pose >> 8, direction = pose & 255;
        var frame = motion ? shown.FirstOrDefault().Frame ?? pictures.Frame(0)
            : shown.FirstOrDefault(p => p.Graphics == graphics && p.Direction == direction).Frame ?? pictures.Frame(graphics, direction);
        return frame == null ? null : new(source, Enumerable.Repeat(frame, motion ? 30 : frames).ToArray(), loop);
    }

    public bool IsOver => !_loop && _at >= _frames.Length;
    public void Tick() => _at = _loop ? (_at + 1) % _frames.Length : Math.Min(_at + 1, _frames.Length);

    public void Draw(Actor actor, int priority)
    {
        var frame = _frames[Math.Min(_at, _frames.Length - 1)];
        if (frame == null || actor is not Sprite sprite) return;
        if (EventActorType.Hidden(sprite)) return;
        Game.Graphics.DrawWorld(_colors.PictureFor(sprite, frame), 0,
            actor.X - frame.OriginX, actor.Y - frame.OriginY - actor.Z, priority, frame.Mirrored);
    }
}
