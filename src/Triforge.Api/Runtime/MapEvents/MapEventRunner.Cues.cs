using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private sealed class ColorCue(int first, int second, int interval, int repeats)
    {
        private readonly Func<uint, uint> _first = EventCues.Tint(first);
        private readonly Func<uint, uint> _second = EventCues.Tint(second);
        private int _elapsed;
        internal Func<uint, uint> Color => ModHost.World.FlashesOff || _elapsed / interval % 2 == 0 ? _first : _second;
        internal bool Tick() => ++_elapsed >= interval * repeats * 2;
    }

    private sealed record EffectCue(DatabaseLook.Playback Animation, int X, int Y);
    private readonly Dictionary<Api.Sprite, ColorCue> _actorColors = new();
    private readonly List<EffectCue> _effectCues = new();

    internal Func<uint, uint> ActorCueColor(Actor actor) => actor is Api.Sprite sprite && _actorColors.TryGetValue(sprite, out var cue)
        ? cue.Color : null;

    private void ClearActorCues()
    {
        _actorColors.Clear();
        _effectCues.Clear();
    }

    private void ActorCueFrame()
    {
        if ((_actorColors.Count == 0 && _effectCues.Count == 0) || !Game.World.IsPlaying) return;
        foreach (var (actor, cue) in _actorColors.ToArray())
            if (!actor.IsAlive || cue.Tick()) _actorColors.Remove(actor);
        for (int i = _effectCues.Count - 1; i >= 0; i--)
        {
            var cue = _effectCues[i];
            cue.Animation.DrawAt(cue.X, cue.Y, 2);
            cue.Animation.Tick();
            if (cue.Animation.IsOver) _effectCues.RemoveAt(i);
        }
    }

    private void ExplodeActor(Api.Sprite actor, bool remove)
    {
        Game.Effects.BossExplosion(actor);
        if (!remove) return;
        // Record the disappearance against this placement, even after native setup releases its slot marker.
        if (_live.FirstOrDefault(live => live.Sprite == actor) is { } live)
        {
            live.Killed = true;
            live.Slot = -1;
        }
        RestoreEnemy(actor);
        actor.Remove();
    }

    private static int ArtOf(Api.Sprite actor) => actor.ModType == EventActorType.Instance ? EventActorType.LookOf(actor) : (int)actor.GameType;

    private sealed partial class Interp
    {
        private bool _waitingActorCue;

        private void WaitForCue(Func<bool> done)
        {
            _waitingActorCue = true;
            _until = () =>
            {
                if (!done()) return false;
                _waitingActorCue = false;
                return true;
            };
        }

        private bool RunActorCue(EventCommand command)
        {
            bool animation = command.Op == "enemyanimation";
            if (!animation && !EventCues.IsCommand(command.Op)) return false;
            if ((animation ? EventCombat.Problem(command) : EventCues.Problem(command)) is { } problem)
            {
                CombatMiss($"{command.Op}: {problem}");
                return true;
            }

            int targetId = command.Arg(0, animation ? EventCombat.Selected : EventCombat.ThisEvent);
            var actor = CombatActor(targetId);
            if (actor is { Exists: true } && Game.Memory.sprite_state[actor.Slot] == 8)
            {
                // Map entry cues may run before the native actor's first setup frame.
                int waited = 0;
                WaitForCue(() =>
                {
                    if (actor.Exists && !actor.IsAlive && ++waited < 120) return false;
                    if (actor.IsAlive && CombatActor(targetId) == actor) _pc--;
                    else CombatMiss($"{command.Op}: the actor did not finish setup");
                    return true;
                });
                return true;
            }

            if (command.Op == "visualeffect") { PlayVisualEffect(command, targetId, actor); return true; }
            if (actor is not { IsAlive: true })
            {
                CombatMiss($"{command.Op}: no living actor for this target");
                return true;
            }
            switch (command.Op)
            {
                case "enemyanimation": AnimateActor(command, actor); break;
                case "actorflash":
                    var flash = new ColorCue(command.Arg(1, 0xff7838), command.Arg(2, 0x60d8ff), command.Arg(3, 8), command.Arg(4, 4));
                    _r._actorColors[actor] = flash;
                    if (command.Arg(5, 1) != 0) WaitForCue(() => !actor.IsAlive || _r._actorColors.GetValueOrDefault(actor) != flash);
                    break;
                case "actorexplode": _r.ExplodeActor(actor, command.Arg(1, 1) != 0); break;
            }
            return true;
        }

        private void AnimateActor(EventCommand c, Api.Sprite actor)
        {
            if (EventCues.StopsAnimation(c)) { _r.StopEnemyAnimation(actor); return; }
            int art = ArtOf(actor);
            bool loop = c.Arg(1) != 0;
            IActorAnimation playing = null;
            if (c.Arg(3) == EventCues.Named)
            {
                var running = _r._enemyAnimations.FirstOrDefault(a => a.Actor == actor);
                var appearance = running != null ? running.Previous ?? actor.Type?.Look : actor.ActiveLook;
                if (appearance == null && actor.ModType == EventActorType.Instance && art >= 0)
                    appearance = EventActorType.FigureLook(actor);
                playing = (appearance as DatabaseLook)?.Play((c.T ?? "").Trim(), loop);
            }
            else if (art >= 0)
                playing = c.Arg(3) == EventCues.NativeMotion
                        ? c.Arg(4) is >= 1 and <= 4 ? Game.Sprites[(SpriteId)art].Pictures.Walk((Facing)(c.Arg(4) - 1), loop) : Game.Sprites[(SpriteId)art].Pictures.Play(loop)
                    : Game.Sprites[(SpriteId)art].Pictures.Hold(c.Arg(4) >> 8, c.Arg(4) & 255, c.Arg(5, 30), loop);

            if (playing == null)
            {
                CombatMiss(c.Arg(3) == EventCues.Named ? $"the actor has no animation named '{c.T}'" : "no captured pictures for this pose or motion");
                return;
            }
            _r.StopEnemyAnimation(actor);
            _r._enemyAnimations.Add(new(actor, actor.Look, playing));
            actor.Look = playing;
            if (c.Arg(2, 1) != 0) WaitForCue(() => !actor.IsAlive || actor.Look != playing || playing.IsOver);
        }

        private void PlayVisualEffect(EventCommand command, int targetId, Api.Sprite actor)
        {
            int x, y;
            if (actor is { IsAlive: true }) (x, y) = (actor.X + 8, actor.Y + 8 - actor.Z);
            else if (targetId == 0) (x, y) = (Game.Link.X + 8, Game.Link.Y + 8 - Game.Link.Z);
            else if (targetId == EventCombat.ThisEvent && _event?.Map is { } map && map == _r._map)
            {
                var (ox, oy) = Origin(map);
                (x, y) = (ox + _event.X * 16 + 8, oy + _event.Y * 16 + 8);
            }
            else { CombatMiss("visual effect has no target here"); return; }

            int effect = command.Arg(1);
            if (effect < EventCues.CustomEffect)
            {
                var particles = effect switch { 1 => Glitter.Sparks, 2 => Glitter.Dust, _ => Glitter.Stars };
                if (actor is { IsAlive: true }) Glitter.Burst(actor, particles);
                else Glitter.At(particles, x - 8, y - 8, 14);
                if (command.Arg(2) != 0) _wait = (int)Math.Ceiling(particles.Life * 60);
                return;
            }
            var look = Game.Ancillas[(AncillaId)(effect - EventCues.CustomEffect)]?.Look as DatabaseLook;
            var animation = look?.Play((command.T ?? "").Trim(), loop: false);
            if (animation == null) { CombatMiss($"the effect has no animation named '{command.T}'"); return; }
            if (_r._effectCues.Count >= 128) { CombatMiss("too many effects playing at once"); return; }
            var cue = new EffectCue(animation, x, y);
            _r._effectCues.Add(cue);
            if (command.Arg(2) != 0) WaitForCue(() => !_r._effectCues.Contains(cue));
        }
    }
}
