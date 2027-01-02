using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;
using Sprite = Triforge.Api.Sprite;
using Ancilla = Triforge.Api.Ancilla;

namespace Triforge.Modding;

internal static class ItemEffectRunner
{
    private static readonly List<CastRun> Active = new();
    private static readonly ModImage Pixel = new(1, 1, new[] { 0xffffffffu });
    private static readonly Tool Take = new(null, "item-retrieve", "Retrieve") { Works = ToolWork.Collect };

    internal static void Cast(ProjectItems.Item item, ItemUse use, Action afterHook = null)
    {
        string map = MapEventRunner.MapNow();
        if (map == null || item.Effect == null || Active.Count >= 24) return;
        if (item.Effect.Shape == ItemCast.Hook && !Game.Link.Use(ItemId.Hookshot)) return;
        if (item.CastArt == null)
        {
            var (pixels, frames) = ItemEffectArt.Strip(item.Effect);
            item.CastArt = item.Painted(new ModImage(frames * 16, 16, pixels, 16, 16));
        }
        Active.Add(new CastRun(item, map, use, afterHook));
    }

    internal static int Count => Active.Count;
    internal static void Clear()
    {
        ItemFlairRunner.Clear();
        foreach (var cast in Active) cast.Release();
        Active.Clear();
    }

    internal static void AfterFrame()
    {
        ItemFlairRunner.AfterFrame();
        if (Active.Count == 0) return;
        // The item menu and dialogue pause the effect along with its map.
        if (Ram.main_module_index is 0x0e or 0x0f) return;
        string map = MapEventRunner.MapNow();
        if (!Game.World.IsPlaying || Ram.submodule_index != 0 || map == null) { Clear(); return; }
        var actors = Game.Actors.OfType<Sprite>().Where(s => s.Exists && (PerkRunner.IsFoe(s) || s.Kind == ActorKind.Pickup)).ToArray();
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            var cast = Active[i];
            if (cast.Map == map && cast.Floor == Game.Link.Floor && cast.Advance(actors)) continue;
            cast.Release(); Active.RemoveAt(i);
        }
    }

    private sealed class CastRun : ILook
    {
        internal readonly string Map;
        internal readonly int Floor;
        private readonly ItemEffect _effect;
        private readonly Element _element;
        private readonly StatusEffect _status;
        private readonly ModImage _art;
        private readonly ItemCastMotion _motion;
        private readonly ProjectItems.Item _item;
        private readonly Tool _tool;
        private readonly HashSet<(int X, int Y)> _ground = new();
        private readonly HashSet<Sprite> _hit = new();
        private readonly Dictionary<Sprite,int> _lastHit = new();
        private readonly List<Sprite> _reeling = new();
        private readonly WalkMap.Walker _shot;
        private Sprite[] _actors = Array.Empty<Sprite>();
        private bool _blockPlaced;
        private (int X, int Y)? _blockSite;
        private int _age;
        private Ancilla _hook;
        private ILook _previousLook;
        private int _hookX, _hookY;
        private Action _afterHook;

        public CastRun(ProjectItems.Item item, string map, ItemUse use, Action afterHook)
        {
            _afterHook = afterHook;
            _item = item;
            (Map, Floor, _effect, _art) = (map, Game.Link.Floor, item.Effect, item.CastArt);
            _element = Game.Elements.Find(_effect.Element);
            _status = _effect.Status == null ? null : Game.Statuses.Find(_effect.Status);
            _tool = new Tool(null, "item-impact", item.Name) { Works = _effect.Terrain };
            _shot = new WalkMap.Walker { Floor = Floor, OnePoint = true, Sees = true };
            _motion = new(_effect, use.X + 8, use.Y + 8, Math.Atan2(use.StepY, use.StepX));
            (_hookX, _hookY) = (use.X + 8, use.Y + 8);
        }

        public bool Advance(Sprite[] actors)
        {
            _age++;
            _actors = actors;
            bool visible;
            if (_effect.Shape == ItemCast.Hook)
            {
                visible = AdvanceHook();
            }
            else
            {
                if (!_motion.Done) _motion.Step(Contact, Impact, SeekTarget, ()=> (Game.Link.X+8.0,Game.Link.Y+8.0));
                visible = !_motion.Done;
                if (visible) ItemCastDrawing.Draw(_motion, Line, Stamp);
            }
            Reel();
            PlaceBlock();
            return _age < 720 && (visible || _reeling.Count != 0 || _blockSite.HasValue);
        }

        private bool AdvanceHook()
        {
            if (_hook == null)
            {
                _hook = Game.Actors.OfType<Ancilla>().FirstOrDefault(a => a.Exists && a.Id == AncillaId.Hookshot && a.Floor == Floor);
                if (_hook == null) return _age < 18;
                _previousLook = _hook.Look;
                if (!_effect.NativeHook) _hook.Look = this;
                else if (_item.NativeColors is { } colors)
                {
                    _hook.Look = colors;
                    Triforge.ZeldaGame.LinkParts.HookPalette = _item.Palette.Colors;
                }
            }
            if (!_hook.Exists)
            {
                // A grapple occupies Link's hands through retraction. Its melee part follows the native pose.
                if (_afterHook == null) return false;
                if (!Game.Link.CanAct) return true;
                _afterHook();
                _afterHook = null;
                return false;
            }
            var (x, y) = HookTip();
            if (_effect.Shape == ItemCast.Hook && Ram.related_to_hookshot != 0 && !_hookImpact && _item.Parts?.Flair is { } flair)
            {
                _hookImpact = true;
                ItemFlairRunner.Emit(_item, flair.Impact, x, y);
            }
            VisitActors(_hookX, _hookY, x, y);
            VisitGround(x, y);
            // The native hook owns travel, anchor tests, retraction and Link's collision and pose.
            if (_effect.CreateBlock && !_blockPlaced && !_blockSite.HasValue && Ram.related_to_hookshot != 0 && Ram.hookshot_effect_index == _hook.Slot)
                _blockSite = ((int)_motion.X - 8, (int)_motion.Y - 8);
            (_hookX, _hookY) = (x, y);
            return true;
        }

        private (int X, int Y) HookTip() => _hook.Facing is Facing.Left or Facing.Right
            ? (_hook.X + 4, _hook.Y + 8) : (_hook.X + 8, _hook.Y + 4);

        // This one hook uses the item's tether in place of the native chain, at the native tip.
        public void Draw(Actor actor, int priority)
        {
            if (actor != _hook) return;
            var (x, y) = HookTip();
            int handX = Game.Link.X + (_hook.Facing == Facing.Right ? 15 : _hook.Facing == Facing.Left ? 1 : 8);
            int handY = Game.Link.Y + (_hook.Facing == Facing.Up ? 5 : _hook.Facing == Facing.Down ? 20 : 16);
            ItemCastDrawing.Hook(_effect, _motion.Art, _age, handX, handY, x, y, Line, Stamp);
        }

        public void Release()
        {
            if (_hook?.Exists == true && (_hook.Look == this || _item.NativeColors is { } colors && _hook.Look == colors))
                _hook.Look = _previousLook;
            if (_effect.NativeHook && ReferenceEquals(Triforge.ZeldaGame.LinkParts.HookPalette, _item.Palette?.Colors))
                Triforge.ZeldaGame.LinkParts.HookPalette = null;
        }

        private (double X,double Y)? SeekTarget(double x,double y)
        {
            Sprite best=null;double distance=160*160;
            foreach(var a in _actors)
            {
                if(!a.Exists||a.Floor!=Floor||!PerkRunner.IsFoe(a)||(_hit.Contains(a)&&_effect.HitInterval==0))continue;
                double dx=a.X+8-x,dy=a.Y+8-y,d=dx*dx+dy*dy;
                if(d<distance){best=a;distance=d;}
            }
            return best==null?null:(best.X+8.0,best.Y+8.0);
        }

        private CastContact Contact(double x, double y, double xx, double yy)
        {
            int px = (int)Math.Round(xx), py = (int)Math.Round(yy);
            bool clear = px is >= 0 and <= 65535 && py is >= 0 and <= 65535 &&
                WalkMap.IsClear(_shot, (int)x - 8, (int)y - 8, px - 8, py - 8);
            if (!clear)
            {
                // A breakable at the wall itself can receive the impact, targets behind it cannot.
                if (px is >= 0 and <= 65535 && py is >= 0 and <= 65535) VisitGround(px, py);
                return CastContact.Wall;
            }
            VisitGround(px, py);
            return VisitActors(x, y, xx, yy) && !_effect.Pierce ? CastContact.Hit : CastContact.Pass;
        }

        private bool VisitActors(double x, double y, double xx, double yy)
        {
            bool hit = false;
            foreach (var actor in _actors)
            {
                if (!actor.Exists || actor.Floor != Floor || (_hit.Contains(actor)&&(_effect.HitInterval==0||actor.Kind==ActorKind.Pickup||_age-_lastHit.GetValueOrDefault(actor)<_effect.HitInterval))) continue;
                if (!EnemyAttackSimulation.SegmentTouches(x, y, xx, yy, _effect.Radius, PerkRunner.BodyOf(actor))) continue;
                if (actor.Kind == ActorKind.Pickup)
                {
                    if (_effect.ReelPickups && _hit.Add(actor)) _reeling.Add(actor);
                    continue;
                }
                if ((_effect.Damage <= 0 && _status == null) || !PerkRunner.IsFoe(actor)) continue;
                _hit.Add(actor);_lastHit[actor]=_age;
                double mult = _element == null ? 1 : TraitRunner.TimesAgainst(actor.Slot, _element);
                if (mult > 0)
                {
                    if (_effect.Damage > 0) actor.HurtBy(Math.Clamp((int)Math.Round(_effect.Damage * mult), 1, 127), Game.Link, _effect.Knockback);
                    if (_status != null) actor.Statuses.Give(_status, _effect.StatusFrames, Game.Link);
                }
                hit = true;
            }
            return hit;
        }

        private void VisitGround(int x, int y)
        {
            if (_tool.Works == ToolWork.None || !_ground.Add((x >> 3, y >> 3))) return;
            _tool.Use(x, y, Math.Min(4, _effect.Radius), Floor, Game.Link);
        }

        private bool _hookImpact;

        private void Impact(double x, double y)
        {
            if (_item.Parts?.Flair is { } flair) ItemFlairRunner.Emit(_item, flair.Impact, x, y);
            if (!_effect.CreateBlock || _blockPlaced || _blockSite.HasValue) return;
            int px = (int)Math.Round(x) - 8, py = (int)Math.Round(y) - 8;
            if (Math.Abs(px - Game.Link.X) < 14 && Math.Abs(py - Game.Link.Y) < 14 || !Game.Link.CanStandAt(px, py)) return;
            _blockSite = (px, py);
        }

        private void PlaceBlock()
        {
            if (_blockSite is not { } site || !Game.Link.CanAct) return;
            _blockSite = null;
            if (Math.Abs(site.X - Game.Link.X) < 14 && Math.Abs(site.Y - Game.Link.Y) < 14 || !Game.Link.CanStandAt(site.X, site.Y)) return;
            // The native cane toggles a previous block into a burst. An impact only creates in free space.
            if (Game.Actors.OfType<Ancilla>().Any(a => a.Id == AncillaId.SomariaBlock && a.Exists)) return;
            if (Game.Effects.MakeSomariaBlock() is not { } block) return;
            if (_item.NativeColors is { } colors) block.Look = colors;
            block.X = site.X; block.Y = site.Y; block.Floor = Floor;
            _blockPlaced = true;
        }

        private void Reel()
        {
            for (int i = _reeling.Count - 1; i >= 0; i--)
            {
                var target = _reeling[i];
                if (!target.Exists || target.Floor != Floor) { _reeling.RemoveAt(i); continue; }
                int dx = Game.Link.X - target.X, dy = Game.Link.Y - target.Y;
                double distance = Math.Sqrt((double)dx * dx + (double)dy * dy);
                if (distance < 12)
                {
                    Take.Use(target.X + 8, target.Y + 8, 8, Floor, Game.Link);
                    _reeling.RemoveAt(i);
                    continue;
                }
                int x = target.X + (int)Math.Round(5 * dx / distance), y = target.Y + (int)Math.Round(5 * dy / distance);
                if (!WalkMap.IsClear(_shot, target.X, target.Y, x, y)) { _reeling.RemoveAt(i); continue; }
                target.X = x; target.Y = y;
            }
        }

        private void Stamp(double x, double y, int frame, double scale, double angle) =>
            Game.Graphics.DrawWorld(_art, frame % _art.FrameCount, x - 8, y - 8,
                new PictureStyle { Scale = scale, Angle = angle * 180 / Math.PI, PivotX = 8, PivotY = 8, Priority = 3, InFront = true });

        private void Line(double x, double y, double xx, double yy, double width, uint color, double opacity)
        {
            double dx = xx - x, dy = yy - y;
            Game.Graphics.DrawWorld(Pixel, 0, x, y - 0.5, new PictureStyle { PivotX = 0, PivotY = 0.5,
                ScaleX = Math.Max(0.5, Math.Sqrt(dx * dx + dy * dy)), ScaleY = width,
                Angle = Math.Atan2(dy, dx) * 180 / Math.PI, Tint = _item.Palette?.Map(color) ?? color, Opacity = opacity, Priority = 3, InFront = true });
        }
    }
}
