using System.Collections.Generic;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>A project item's companion uses the game's party, combat, and save-file systems.</summary>
internal static class ItemAlly
{
    private static readonly System.Lazy<ModImage> Wisp = new(() =>
    {
        var (pixels, frames) = ItemEffectArt.Strip(new ItemEffect { Element = "magic" });
        return new ModImage(frames * 16, 16, pixels, 16, 16);
    });

    internal static Companion Register(Mod owner, int number, ItemSummon summon)
    {
        var ally = Game.Companions.Add(owner, $"item_ally_{number}", summon.DisplayName);
        ally.Class = summon.Ability switch
        {
            AllyAbility.Spark or AllyAbility.FrostBurst => CompanionClass.Mage,
            AllyAbility.Heal => CompanionClass.Healer,
            _ => CompanionClass.Fighter,
        };
        ally.MaxHealth = summon.Hearts * 8;
        ally.Height = summon.Hover;
        ally.Attacks.Clear();
        ally.Attacks.Add(summon.Attack());
        if (summon.WhileEquipped)
            ally.Updating = c =>
            {
                if (!Game.World.IsPlaying || Game.Items.Mods.Equipped is ProjectItems.Item item && item.Number == number) return false;
                c.Leave();
                return true;
            };
        var type = (SpriteId)summon.Monster;
        var variant = SpriteVariant.Find(summon.Variant);
        if (variant?.Base != type) variant = null;
        ally.Scale = variant?.Scale ?? Game.Sprites[type].Scale;
        var walking = new Dictionary<Facing, List<SpriteFrame>>();
        var colored = new Dictionary<SpriteFrame, ModImage>();
        ally.Draw = c =>
        {
            if (c.Sprite is not { } body) return;
            var reference = SpritePlacementArt.Reference(type);
            if (!walking.TryGetValue(c.Facing, out var frames))
                walking[c.Facing] = frames = (reference?.Pictures ?? Game.Sprites[type].Pictures).Walking(c.Facing);
            int height = c.IsDown ? 0 : c.Height;
            var frame = frames.Count == 0 ? reference?.Frame : frames[(!c.IsDown && (c.IsWalking || height > 0 || c.Attacking != null) ? c.Age / 7 : 0) % frames.Count];
            if (height > 0) Game.Graphics.DrawShadow(c.X + 8, c.Y + 14);
            if ((variant?.Look ?? Game.Sprites[type].Look) is DatabaseLook look &&
                look.DrawPose(body, 2, frame == null ? null : $"{frame.Graphics}:{frame.Direction}", height)) return;
            if (frame == null)
            {
                Game.Graphics.DrawWorldStanding(Wisp.Value, c.Age / 6 % Wisp.Value.FrameCount, c.X, c.Y - c.Z - height, c.Y + 16, 2);
                return;
            }
            var art = EventActorType.FigureImage(colored, type, frame, variant);
            Game.Graphics.DrawWorldStanding(art, 0, c.X - frame.OriginX, c.Y - frame.OriginY - c.Z - height,
                c.Y + 16, 2, frame.Mirrored);
        };
        return ally;
    }
}
