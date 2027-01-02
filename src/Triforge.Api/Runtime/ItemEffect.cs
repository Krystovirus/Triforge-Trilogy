using System;

namespace Triforge.Api;

internal enum ItemCast { Projectile, Volley, Beam, Cone, Hook, Ring }
internal enum ItemFlight { Straight, Wave, Zigzag, Curve, Homing, Returning }
internal enum ItemImpact { None, Spark, Slash, Burst }
internal enum CastPicture { Element, Bullet, Custom }

/// <summary>An inventory item's authored use. Distances are game pixels and timing is in game frames.</summary>
internal sealed class ItemEffect
{
    public string Element { get; set; } = "fire";
    public ItemCast Shape { get; set; }
    public ItemFlight Flight { get; set; }
    public ItemImpact Impact { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.Never)] public int Turn { get; set; } = 7;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.Never)] public int Wobble { get; set; } = 30;
    public int ShotGap { get; set; }
    public int HitInterval { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool MovingCast => Shape is ItemCast.Projectile or ItemCast.Volley or ItemCast.Ring;
    public CastPicture Picture { get; set; }
    public string SpriteStrip { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ElementalHook { get; set; }
    internal bool NativeHook => Shape == ItemCast.Hook && Picture == CastPicture.Element && !ElementalHook;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool UseSpriteColors { get; set; }
    public bool Particles { get; set; } = true;
    public int TrailLength { get; set; } = 4;
    public int AnimationFrames { get; set; } = 4;
    public bool FaceTravel { get; set; }
    public int Range { get; set; } = 96;
    public int Speed { get; set; } = 4;
    public int Radius { get; set; } = 4;
    public int Spread { get; set; } = 50;
    public int Count { get; set; } = 3;
    public int Damage { get; set; } = 4;
    public string Status { get; set; }
    public int StatusFrames { get; set; } = 120;
    public int Knockback { get; set; } = 24;
    public int Cooldown { get; set; } = 20;
    public bool Pierce { get; set; }
    public bool ReelPickups { get; set; }
    public bool CreateBlock { get; set; }
    public ToolWork Terrain { get; set; }

    internal const ToolWork AllowedTerrain = ToolWork.Grass | ToolWork.Bushes | ToolWork.Pots | ToolWork.Rocks |
        ToolWork.BigRocks | ToolWork.RockPiles | ToolWork.Pegs | ToolWork.CrackedWalls | ToolWork.LightTorches |
        ToolWork.PutOutTorches | ToolWork.Switches | ToolWork.Dig;

    public ItemEffect Copy() => (ItemEffect)MemberwiseClone();
    public ItemEffect ForPlay()
    {
        var e = Copy();
        e.Element = ItemEffectArt.Find(Element).Id;
        if (!Enum.IsDefined(e.Shape)) e.Shape = ItemCast.Projectile;
        if (!Enum.IsDefined(e.Picture)) e.Picture = CastPicture.Element;
        e.Range = Math.Clamp(Range, 16, 224);
        e.Speed = Math.Clamp(Speed, 1, 12);
        e.Radius = Math.Clamp(Radius, 2, 12);
        e.Spread = Math.Clamp(Spread, 5, 120);
        e.Count = Math.Clamp(Count, 2, e.Shape == ItemCast.Ring ? 16 : 9);
        if(!Enum.IsDefined(e.Flight)||!e.MovingCast)e.Flight=ItemFlight.Straight;
        if(!Enum.IsDefined(e.Impact))e.Impact=ItemImpact.None;
        e.Turn=Math.Clamp(Turn,1,24);e.Wobble=Math.Clamp(Wobble,0,80);
        e.ShotGap=e.MovingCast?Math.Clamp(ShotGap,0,20):0;
        e.HitInterval=Math.Clamp(HitInterval,0,120);
        e.Damage = Math.Clamp(Damage, 0, 127);
        e.StatusFrames = Math.Clamp(StatusFrames, 1, 1800);
        e.Knockback = Math.Clamp(Knockback, 0, 96);
        e.Cooldown = Math.Clamp(Cooldown, 4, 120);
        e.Terrain &= AllowedTerrain;
        e.TrailLength = Math.Clamp(TrailLength, 1, 8);
        e.AnimationFrames = Math.Clamp(AnimationFrames, 1, 16);
        return e;
    }

    public static readonly string[] PresetNames = { "Ember fan", "Wind grappling hook", "Ice barrier", "Stonebreaker beam", "Spore cloud", "Lightning bolt", "Star halo", "Seeking wisp", "Viper volley", "Returning crescent", "Spiral bloom", "Arcane barrage" };
    public static ItemEffect Preset(int index) => index switch
    {
        1 => new() { Element = "wind", Shape = ItemCast.Hook, Damage = 0, Knockback = 0, ReelPickups = true },
        2 => new() { Element = "ice", CreateBlock = true, Damage = 0, Range = 64, Speed = 3 },
        3 => new() { Element = "stone", Shape = ItemCast.Beam, Terrain = ToolWork.Rocks | ToolWork.Pots, Damage = 6, Range = 112 },
        4 => new() { Element = "mushroom", Status = "poisoned", StatusFrames = 240, Shape = ItemCast.Cone, Spread = 75, Speed = 2, Range = 64, Damage = 2, Pierce = true },
        5 => new() { Element = "lightning", Status = "shocked", Range = 144, Speed = 10, Pierce = true, Damage = 5 },
        6 => new() { Element="light",Shape=ItemCast.Ring,Count=12,Range=72,Speed=4,Damage=3,Impact=ItemImpact.Spark },
        7 => new() { Element="magic",Flight=ItemFlight.Homing,Turn=9,Range=144,Speed=4,Damage=5,Impact=ItemImpact.Burst,FaceTravel=true },
        8 => new() { Element="poison",Shape=ItemCast.Volley,Count=5,Flight=ItemFlight.Zigzag,Wobble=38,ShotGap=3,Range=100,Speed=5,Status="poisoned",Impact=ItemImpact.Spark },
        9 => new() { Element="wind",Flight=ItemFlight.Returning,Pierce=true,Range=88,Speed=6,Damage=4,ReelPickups=true,Impact=ItemImpact.Slash,FaceTravel=true },
        10 => new() { Element="flowers",Shape=ItemCast.Ring,Count=12,Flight=ItemFlight.Curve,Turn=12,ShotGap=2,Range=108,Speed=5,Impact=ItemImpact.Spark },
        11 => new() { Element="fire",Shape=ItemCast.Volley,Count=7,Spread=16,ShotGap=5,Flight=ItemFlight.Wave,Wobble=22,Range=140,Speed=7,Damage=3,Impact=ItemImpact.Burst },
        _ => new() { Element = "fire", Status = "burning", Shape = ItemCast.Volley, Count = 3, Spread = 40, Terrain = ToolWork.LightTorches },
    };

    public static string ShapeName(ItemCast shape) => shape switch
    {
        ItemCast.Projectile => "Projectile", ItemCast.Volley => "Bullet spread", ItemCast.Beam => "Beam",
        ItemCast.Cone => "Cone", ItemCast.Hook => "Grappling hook", ItemCast.Ring => "Radial ring", _ => "Projectile"
    };

    internal int RayCount => Shape switch
    {
        ItemCast.Volley or ItemCast.Ring => Count,
        // Cover the full cone at its far end, including a narrow tip between neighboring rays.
        ItemCast.Cone => Math.Clamp(1 + (int)Math.Ceiling(Range * Spread * Math.PI / 180 / (Radius * 2.0)), 3, 65),
        _ => 1,
    };

    public double RayAngle(int ray, double facing)
    {
        int rays = RayCount;
        if(Shape==ItemCast.Ring)return facing+ray*(Math.PI*2/rays);
        return rays <= 1 ? facing : facing + (ray / (double)(rays - 1) - 0.5) * Spread * Math.PI / 180;
    }
}
