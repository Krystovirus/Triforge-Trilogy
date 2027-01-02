using System;
using System.Text.Json.Serialization;

namespace Triforge.Api;

internal enum ItemStroke { None, Slash, Thrust, Slam, Spin, Lash }

/// <summary>Independent additions to an inventory item's use. Absent parts have no effect.</summary>
internal sealed class ItemParts
{
    public ItemStroke Stroke { get; set; }
    public ItemStroke FollowUp { get; set; }
    public ItemStroke Finisher { get; set; }
    public int ComboPace { get; set; } = 75;
    public int StrokeReach { get; set; } = 32;
    public int StrokePower { get; set; } = 100;
    public bool Deflect { get; set; }
    public bool WieldIcon { get; set; }
    public ToolWork Terrain { get; set; }
    public int WorkRadius { get; set; } = 8;
    public int GatherRadius { get; set; }
    public int Hearts { get; set; }
    public int Magic { get; set; }
    public ItemFlair Flair { get; set; }
    public ItemSummon Summon { get; set; }

    public const ToolWork SupportedTerrain = ItemEffect.AllowedTerrain | ToolWork.Shake;
    [JsonIgnore] public bool Any => Stroke != ItemStroke.None || Terrain != 0 || GatherRadius > 0 || Hearts > 0 || Magic > 0 || Flair != null || Summon != null;
    public ItemParts Copy()
    {
        var copy = (ItemParts)MemberwiseClone();
        copy.Flair = Flair?.Copy();
        copy.Summon = Summon?.Copy();
        return copy;
    }

    public ItemParts ForPlay()
    {
        var parts = Copy();
        if (!Enum.IsDefined(Stroke)) parts.Stroke = ItemStroke.None;
        if(!Enum.IsDefined(FollowUp)||parts.Stroke==ItemStroke.None)parts.FollowUp=ItemStroke.None;
        if(!Enum.IsDefined(Finisher)||parts.Stroke==ItemStroke.None)parts.Finisher=ItemStroke.None;
        parts.ComboPace=Math.Clamp(ComboPace,40,100);
        parts.StrokeReach = Math.Clamp(StrokeReach, 12, 80);
        parts.StrokePower = Math.Clamp(StrokePower, 0, 400);
        parts.Terrain &= SupportedTerrain;
        parts.WorkRadius = Math.Clamp(WorkRadius, 2, 24);
        parts.GatherRadius = Math.Clamp(GatherRadius, 0, 64);
        parts.Hearts = Math.Clamp(Hearts, 0, 20);
        parts.Magic = Math.Clamp(Magic, 0, 128);
        parts.Flair = Flair?.ForPlay();
        parts.Summon = Summon?.ForPlay();
        return parts;
    }

    internal WeaponStroke MakeStroke(ItemStroke? motion=null)
    {
        var stroke = (motion??Stroke) switch
        {
            ItemStroke.Slash => WeaponStroke.Slash(StrokeReach),
            ItemStroke.Thrust => WeaponStroke.Thrust(StrokeReach),
            ItemStroke.Slam => WeaponStroke.Slam(StrokeReach),
            ItemStroke.Spin => WeaponStroke.Spin(StrokeReach),
            ItemStroke.Lash => WeaponStroke.Lash(StrokeReach),
            _ => null,
        };
        if (stroke != null)
        {
            stroke.Deflects = Deflect;
            stroke.Cuts *= StrokePower / 100.0;
            if(FollowUp!=ItemStroke.None||Finisher!=ItemStroke.None)stroke=stroke with{NextFrom=Math.Max(1,stroke.Frames*ComboPace/100)};
            if (Flair != null) stroke.Trail = Flair.Afterimages;
        }
        return stroke;
    }
}
