using System;
using System.Collections.Generic;
using System.IO;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A look made in the map editor's database (<see cref="GameDatabase.LookData"/>): its own pictures in free colours,
/// animated. For a game sprite, the animation shown is the one given to the picture the game draws now (its
/// sprite_graphics and sprite_D), else the one given for every other picture, else the game's own picture; for an effect
/// (an ancilla) the one given for every picture. A frame is drawn with the sprite's place where the game's is.
/// </summary>
internal sealed class DatabaseLook : ILook
{
    private readonly ModImage _image;
    private readonly GameDatabase.LookData _data;
    private readonly Dictionary<string, (int[] Frames, int[] Times, int Total)> _anims = new(StringComparer.Ordinal);

    private DatabaseLook(ModImage image, GameDatabase.LookData data)
    {
        _image = image;
        _data = data;
        foreach (var a in data.Animations)
        {
            if (a.Frames.Count == 0) continue;
            var times = new int[a.Frames.Count];
            int total = 0;
            for (int i = 0; i < times.Length; i++) { times[i] = Math.Max(1, i < a.Times.Count ? a.Times[i] : 8); total += times[i]; }
            _anims[a.Name] = (a.Frames.ToArray(), times, total);
        }
    }

    /// <summary>The look, its picture read from the database's folder; null when it cannot be read (logged).</summary>
    public static DatabaseLook Make(GameDatabase.LookData data, string folder, int sprite)
    {
        string path = Path.Combine(folder, data.Picture ?? "");
        if (string.IsNullOrEmpty(data.Picture) || !File.Exists(path))
        {
            Game.Log.Write("database", $"look of {(sprite >= 0 ? $"sprite 0x{sprite:X2}" : "an effect")}: no picture {data.Picture}");
            return null;
        }
        try { return new DatabaseLook(ModImage.Load(path, Math.Max(1, data.FrameWidth), Math.Max(1, data.FrameHeight)), data); }
        catch (Exception e) { Game.Log.Write("database", $"{path}: not read ({e.Message})"); return null; }
    }

    public void Draw(Actor actor, int priority)
    {
        string pose = actor is Sprite { ModType: null } s ? $"{Game.Memory.sprite_graphics[s.Slot]}:{Game.Memory.sprite_D[s.Slot]}" : null;
        if (!DrawPose(actor, priority, pose)) DrawGame(priority);
    }

    // An event's figure: its look's own walk of the way it faces ("walk_up", "walk_down", "walk_left", "walk_right"), the first picture as it
    // stands. False: the look has none (the game's townspeople have one picture for all four ways, so a pose cannot tell them apart).
    internal bool DrawWay(Actor actor, int priority, Facing way, int ticks, int height, int? foot)
    {
        if (!_anims.TryGetValue("walk_" + way.ToString().ToLowerInvariant(), out var a)) return false;
        int t = ticks % a.Total, n = 0;
        while (t >= a.Times[n]) { t -= a.Times[n]; n++; }
        Put(actor, a.Frames[n], priority, height, foot);
        return true;
    }

    private void Put(Actor actor, int frame, int priority, int height, int? foot)
    {
        int x = actor.X - _data.OriginX, y = actor.Y - _data.OriginY - actor.Z - height;
        if (foot is int at) Game.Graphics.DrawWorldStanding(_image, frame, x, y, at, priority);
        else Game.Graphics.DrawWorld(_image, frame, x, y, priority);
    }

    internal bool DrawPose(Actor actor, int priority, string pose, int height = 0, int? foot = null)
    {
        string anim = pose != null && _data.Shows.TryGetValue(pose, out var shown) ? shown : _data.Otherwise;
        if (string.IsNullOrEmpty(anim) || !_anims.TryGetValue(anim, out var a))
            return false;
        int t = Game.Memory.frame_counter % a.Total, n = 0;
        while (t >= a.Times[n]) { t -= a.Times[n]; n++; }
        Put(actor, a.Frames[n], priority, height, foot);
        return true;
    }

    /// <summary>A named animation with a private clock; never changes the type's shared look.</summary>
    internal Playback Play(string name, bool loop) => _anims.TryGetValue(name, out var a) ? new Playback(this, a, loop) : null;

    internal sealed class Playback : IActorAnimation
    {
        private readonly DatabaseLook _source;
        private readonly (int[] Frames, int[] Times, int Total) _anim;
        private readonly bool _loop;
        private int _frame;
        public bool IsOver => !_loop && _frame >= _anim.Total;
        internal Playback(DatabaseLook source, (int[] Frames, int[] Times, int Total) anim, bool loop) => (_source, _anim, _loop) = (source, anim, loop);
        public void Tick() => _frame = _loop ? (_frame + 1) % _anim.Total : Math.Min(_frame + 1, _anim.Total);
        public void Draw(Actor actor, int priority)
        {
            if (actor is Sprite sprite && EventActorType.Hidden(sprite)) return;
            DrawAt(actor.X, actor.Y - actor.Z, priority);
        }

        internal void DrawAt(int x, int y, int priority)
        {
            int t = Math.Min(_frame, _anim.Total - 1), n = 0;
            while (t >= _anim.Times[n]) { t -= _anim.Times[n]; n++; }
            Game.Graphics.DrawWorld(_source._image, _anim.Frames[n], x - _source._data.OriginX, y - _source._data.OriginY, priority);
        }
    }

    // the game's own picture, as the game drew it this frame (its OAM pieces, hidden for the look)
    private static void DrawGame(int priority)
    {
        Game.Graphics.DrawGamePicture();
    }
}
