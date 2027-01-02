using System;
using System.Text.Json.Serialization;

namespace Triforge.Api;

/// <summary>Persistent, page-local effects. No command or parallel event is needed.</summary>
public sealed class EventEffects
{
    public bool Light { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int LightColor { get; set; } = 0xffc878;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int Radius { get; set; } = 48;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int Strength { get; set; } = 100;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int Flicker { get; set; } = 25;
    public int Pulse { get; set; }
    public EventParticleKind Particles { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleColor { get; set; } = 0xffc878;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleRate { get; set; } = 12;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleLife { get; set; } = 100;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleSpeed { get; set; } = 16;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleSpread { get; set; } = 60;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleDirection { get; set; } = 270;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleWidth { get; set; } = 8;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int ParticleSize { get; set; } = 100;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public bool Additive { get; set; } = true;
    public bool InFront { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int OffsetX { get; set; } = 8;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int OffsetY { get; set; } = 8;
    /// <summary>Zero means always active. Otherwise light and particles activate near Link.</summary>
    public int NearRadius { get; set; }
    public string LoopFile { get; set; } = "";
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int SoundRadius { get; set; } = 112;
    [JsonIgnore(Condition=JsonIgnoreCondition.Never)] public int SoundVolume { get; set; } = 60;
    public static EventEffects Preset(string name) => name switch
    {
        "torch" => new() { Light=true, LightColor=0xffa24b, Radius=48, Flicker=65, Particles=EventParticleKind.Embers, ParticleColor=0xffad45, ParticleRate=9, ParticleLife=85, ParticleSpeed=18 },
        "crystal" => new() { Light=true, LightColor=0x68dfff, Radius=56, Flicker=0, Pulse=35, Particles=EventParticleKind.Sparkles, ParticleColor=0x9cecff, ParticleSpread=360, ParticleRate=8 },
        "smoke" => new() { Particles=EventParticleKind.Smoke, ParticleColor=0xb5bac3, ParticleRate=10, ParticleSize=200, ParticleLife=180, ParticleSpeed=15, ParticleSpread=30, Additive=false },
        "fairy" => new() { Light=true, LightColor=0xf9aaff, Radius=28, Pulse=50, Flicker=0, Particles=EventParticleKind.Sparkles, ParticleColor=0xffa9ed, ParticleRate=16, ParticleSpread=360, ParticleSpeed=12 },
        "leaves" => new() { Particles=EventParticleKind.Leaves, ParticleColor=0x7ec76a, ParticleRate=5, ParticleLife=250, ParticleDirection=35, ParticleSpread=60, ParticleSpeed=18, ParticleWidth=32, Additive=false },
        "fountain" => new() { Particles=EventParticleKind.Droplets, ParticleColor=0x9cdcff, ParticleDirection=270, ParticleSpread=70, ParticleRate=22, ParticleSpeed=36, ParticleLife=85, Additive=false },
        _ => new()
    };
}

public enum EventParticleKind { None, Sparkles, Embers, Smoke, Leaves, Droplets }
