using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private sealed class EnemyAppearance
    {
        public ILook Previous, Applied;
        public double? PreviousScale, AppliedScale;
    }
    private readonly Dictionary<Api.Sprite,(EntityMaterial Before,EntityMaterial Applied)> _enemyMaterials=new();
    private void SetEnemyMaterial(Api.Sprite actor,EntityMaterial material)
    {
        if(material==null){RestoreEnemyMaterial(actor);return;}
        var previous=_enemyMaterials.TryGetValue(actor,out var old)&&actor.Material==old.Applied?old.Before:actor.Material;
        actor.Material=material;
        _enemyMaterials[actor]=(previous,actor.Material);
    }
    private void RestoreEnemyMaterial(Api.Sprite actor)
    {
        if(_enemyMaterials.Remove(actor,out var state)&&actor.Exists&&actor.Material==state.Applied)actor.Material=state.Before;
    }
    private sealed record EnemyColors(int[] Previous, int[] Applied);
    private readonly Dictionary<Api.Sprite, EnemyAppearance> _enemyLooks = new();
    private readonly Dictionary<Api.Sprite, ((double Hue,double Saturation,double Contrast,double Light)? Before,(double Hue,double Saturation,double Contrast,double Light)? Applied)> _enemyGrades = new();
    private void SetEnemyGrade(Api.Sprite actor,int hue,int sat,int contrast,int light)
    {
        var palettes=Game.Graphics.SpritePalettes;
        if(hue%360==0&&sat==0&&contrast==0&&light==0) { RestoreEnemyGrade(actor); return; }
        var now=palettes.GradeOf(actor);
        var before=_enemyGrades.TryGetValue(actor,out var old)&&old.Applied==now?old.Before:now;
        palettes.SetHueSaturation(actor,hue,sat,contrast,light);
        _enemyGrades[actor]=(before,palettes.GradeOf(actor));
    }
    private void RestoreEnemyGrade(Api.Sprite actor)
    {
        if(!_enemyGrades.Remove(actor,out var old)||!actor.Exists) return;
        var palettes=Game.Graphics.SpritePalettes;
        if(palettes.GradeOf(actor)!=old.Applied) return;
        if(old.Before is {} g) palettes.SetHueSaturation(actor,g.Hue,g.Saturation,g.Contrast,g.Light);
        else palettes.ClearHueSaturation(actor);
    }
    private readonly Dictionary<Api.Sprite, Dictionary<int, EnemyColors>> _enemyColors = new();

    private void SetEnemyColors(Api.Sprite actor, int palette, int[] colors)
    {
        var palettes = Game.Graphics.SpritePalettes;
        if (palette < 0) palette = palettes.Of(actor.GameType);
        if (!_enemyColors.TryGetValue(actor, out var rows)) _enemyColors[actor] = rows = new();
        var current = palettes.ColorsSet(actor, palette);
        var previous = rows.TryGetValue(palette, out var old) && SameColors(current, old.Applied) ? old.Previous : current;
        var next = current?.ToArray() ?? Enumerable.Repeat(-1, 15).ToArray();
        for (int i = 0; i < 15 && i < colors.Length; i++) if (colors[i] >= 0) next[i] = colors[i];
        palettes.SetColors(actor, palette, next);
        rows[palette] = new(previous, next);
    }

    private static bool SameColors(int[] a, int[] b) => a == b || a != null && b != null && a.SequenceEqual(b);

    private void RestoreEnemyColors(Api.Sprite actor, int? palette = null)
    {
        if (!_enemyColors.TryGetValue(actor, out var rows)) return;
        if (palette < 0) palette = Game.Graphics.SpritePalettes.Of(actor.GameType);
        foreach (var (p, colors) in rows.ToArray())
        {
            if (palette != null && palette != p) continue;
            if (actor.Exists && SameColors(Game.Graphics.SpritePalettes.ColorsSet(actor, p), colors.Applied))
                Game.Graphics.SpritePalettes.SetColors(actor, p, colors.Previous);
            rows.Remove(p);
        }
        if (rows.Count == 0) _enemyColors.Remove(actor);
    }

    private void RestoreEnemyLook(Api.Sprite actor)
    {
        StopEnemyAnimation(actor);
        if (_enemyLooks.Remove(actor, out var state) && actor.Exists)
        {
            if (actor.Look == state.Applied) actor.Look = state.Previous;
            if (actor.Scale == state.AppliedScale) actor.Scale = state.PreviousScale;
        }
        RestoreEnemyColors(actor);
        RestoreEnemyGrade(actor);
        RestoreEnemyMaterial(actor);
    }

    private void SetEnemyLook(Api.Sprite actor, ILook look, double scale)
    {
        StopEnemyAnimation(actor);
        if (!_enemyLooks.TryGetValue(actor, out var state) || actor.Look != state.Applied)
            _enemyLooks[actor] = state = new() { Previous = actor.Look, PreviousScale = actor.Scale };
        actor.Look = state.Applied = look;
        actor.Scale = state.AppliedScale = scale;
    }

    private void ResetEnemySetup()
    {
        foreach (var actor in _enemyLooks.Keys.ToArray()) RestoreEnemyLook(actor);
        foreach (var actor in _enemyColors.Keys.ToArray()) RestoreEnemyColors(actor);
        foreach (var actor in _enemyGrades.Keys.ToArray()) RestoreEnemyGrade(actor);
        foreach(var actor in _enemyMaterials.Keys.ToArray())RestoreEnemyMaterial(actor);
    }

    private void PruneEnemySetup()
    {
        foreach (var actor in _enemyLooks.Keys.Where(a => !a.IsAlive).ToArray()) _enemyLooks.Remove(actor);
        foreach (var actor in _enemyColors.Keys.Where(a => !a.IsAlive).ToArray()) _enemyColors.Remove(actor);
        foreach (var actor in _enemyGrades.Keys.Where(a=>!a.IsAlive).ToArray()) _enemyGrades.Remove(actor);
        foreach(var actor in _enemyMaterials.Keys.Where(a=>!a.IsAlive).ToArray())_enemyMaterials.Remove(actor);
    }

    private static void FirePatternShot(Api.Sprite actor, Shot shot, int speed, int aim, double offset)
    {
        if (!actor.IsAlive || shot == null) return;
        double angle = aim switch
        {
            0 => Math.Atan2(Game.Link.Y - actor.Y, Game.Link.X - actor.X),
            2 => -Math.PI / 2, 3 => Math.PI / 2, 4 => Math.PI, 5 => 0,
            _ => actor.Facing switch { Facing.Up => -Math.PI / 2, Facing.Down => Math.PI / 2, Facing.Left => Math.PI, _ => 0 },
        };
        angle += offset * Math.PI / 180;
        int vx = (int)Math.Round(Math.Cos(angle) * speed), vy = (int)Math.Round(Math.Sin(angle) * speed), floor = actor.Floor;
        shot.Type.Spawn(actor.X, actor.Y, p =>
        {
            p.Floor = floor;
            if (actor.Exists) ZeldaGame.SpriteMakers.Set(p.Slot, actor.Slot);
            shot.MakeReady(p);
            p.VelocityX = vx; p.VelocityY = vy; p.FaceMovement();
        });
    }

    private static IBehavior EnemyPattern(Api.Sprite actor, EventCommand command)
    {
        // Copy values now: editing a running event never mutates an attack in progress.
        int interval = command.Arg(2, 90), speed = command.Arg(3, 32), range = command.Arg(4, 256), aim = command.Arg(5),
            pattern = command.Arg(6, 1), count = command.Arg(7, 3), gap = command.Arg(9, 8), limit = command.Arg(10),
            wait = command.Arg(11, 30), rotation = command.Arg(12), volley = 0, burst = 0;
        if (interval == 0) return null;
        var angles = EventCombat.PatternAngles(pattern, count, command.Arg(8, 60));
        var shot = CombatShot(command.Arg(1, -1));
        return Behavior.From(_ =>
        {
            if (!actor.IsAlive || limit > 0 && volley >= limit || actor.Floor != Game.Link.Floor || range > 0 && actor.DistanceTo(Game.Link) > range) return;
            if (wait > 0 && --wait > 0) return;
            foreach (double angle in angles) FirePatternShot(actor, shot, speed, aim, angle + (double)volley * rotation);
            if (pattern == 3 && ++burst < count) { wait = gap; return; }
            burst = 0; volley++; wait = interval;
        });
    }

    private sealed partial class Interp
    {
        private bool RunEnemySetup(EventCommand c, Api.Sprite target)
        {
            switch (c.Op)
            {
                case "enemyai":
                {
                    var state = _r.ControlEnemy(target);
                    int speed = c.Arg(2, 16), distance = c.Arg(3, 96), sight = c.Arg(4, 256);
                    state.Movement = CombatMovement(c.Arg(1, 4), speed, distance, sight, state.Original);
                    ApplyControl(target, state);
                    return true;
                }
                case "enemypattern":
                {
                    var state = _r.ControlEnemy(target);
                    state.Shooting = EnemyPattern(target, c);
                    ApplyControl(target, state);
                    return true;
                }
                case "enemyappearance":
                {
                    int template = c.Arg(1);
                    if (template == -1) { _r.RestoreEnemyLook(target); return true; }
                    var variant = template >= EventCombat.VariantOffset ? SpriteVariant.Find(template - EventCombat.VariantOffset) : null;
                    int type = variant != null ? (int)variant.Base : template;
                    if (type < 0 || type > 0xF2 || Game.Sprites[(SpriteId)type].Kind is not (ActorKind.Enemy or ActorKind.Boss))
                    { CombatMiss("appearance source is missing or is not an enemy"); return true; }
                    ILook look = variant?.Look ?? Game.Sprites[(SpriteId)type].Look;
                    if (look == null)
                    {
                        var native = new EnemySkinLook((SpriteId)type);
                        if (!native.HasPictures) { CombatMiss("appearance source has no usable pictures"); return true; }
                        look = native;
                    }
                    _r.SetEnemyLook(target, look, c.Arg(2, 100) / 100.0);
                    if (c.Arg(3, 1) != 0 && variant?.Colors is { } colors) _r.SetEnemyColors(target, -1, colors.ToArray());
                    return true;
                }
                case "enemymaterial":
                    _r.SetEnemyMaterial(target,c.Arg(1,100)<0?null:new EntityMaterial{Opacity=c.Arg(1,100),Hue=c.Arg(2),Saturation=c.Arg(3),Contrast=c.Arg(4),Brightness=c.Arg(5),Effect=(EntityPixelEffect)c.Arg(6),Strength=c.Arg(7,50)});
                    return true;
                case "enemygrade":
                    var gradeLook = _r._enemyAnimations.FirstOrDefault(a => a.Actor == target)?.Previous ?? target.ActiveLook;
                    if(gradeLook!=null&&gradeLook is not EnemySkinLook&&!(c.Arg(1)==0&&c.Arg(2)==0&&c.Arg(3)==0&&c.Arg(4)==0))
                    { CombatMiss("indexed color grades need a native or borrowed native look"); return true; }
                    _r.SetEnemyGrade(target,c.Arg(1),c.Arg(2),c.Arg(3),c.Arg(4));
                    return true;
                case "enemypalette":
                    if (c.Arg(1) == 1) _r.RestoreEnemyColors(target, c.Arg(2, -1));
                    else
                    {
                        var current = _r._enemyAnimations.FirstOrDefault(a => a.Actor == target)?.Previous ?? target.ActiveLook;
                        if (current != null && current is not EnemySkinLook)
                        { CombatMiss("this enemy uses a custom image look; edit its image colors or choose a base-game appearance first"); return true; }
                        _r.SetEnemyColors(target, c.Arg(2, -1), Enumerable.Range(4, 15).Select(i => c.Arg(i, -1)).ToArray());
                    }
                    return true;
            }
            return false;
        }
    }
}
