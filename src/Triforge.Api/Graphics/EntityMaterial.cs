using System;

namespace Triforge.Api;

/// <summary>An effect on an actor's pixels (<see cref="EntityMaterial.Effect"/>). What is transparent stays so.</summary>
public enum EntityPixelEffect
{
    /// <summary>None.</summary>
    None,
    /// <summary>It brightens and fades, again and again.</summary>
    Pulse,
    /// <summary>A ghost's pale blue.</summary>
    Spectral,
    /// <summary>Its shape in white.</summary>
    Silhouette
}

/// <summary>How an actor's pictures are drawn, the game's or a mod's: see-through, other colors, an effect. Only its own pictures
/// change: not the palette it shares with others, nor the scene, nor what it does. Given to one actor (<see cref="Actor.Material"/>), to a
/// whole type (<see cref="ActorType.Material"/>) or to a variant (<see cref="SpriteVariant.Material"/>). For sprites and effects, not for Link nor the HUD.
/// <code>
/// Game.Enemies[EnemyId.Octorok].Material = new EntityMaterial { Opacity = 55, Hue = 120, Effect = EntityPixelEffect.Pulse, Strength = 40 };
/// </code>
/// </summary>
public sealed record EntityMaterial
{
    /// <summary>0 (not seen) to 100, as it is.</summary>
    public int Opacity { get; init; } = 100;
    /// <summary>Its colors turned, in degrees: -360 to 360.</summary>
    public int Hue { get; init; }
    /// <summary>-100 (gray) to 100.</summary>
    public int Saturation { get; init; }
    /// <summary>-100 to 100.</summary>
    public int Contrast { get; init; }
    /// <summary>-100 (black) to 100 (white).</summary>
    public int Brightness { get; init; }
    /// <summary>An effect over its colors.</summary>
    public EntityPixelEffect Effect { get; init; }
    /// <summary>How much of <see cref="Effect"/>, 0 to 100.</summary>
    public int Strength { get; init; } = 50;
    /// <summary>Its colors by a formula of its own: <c>rgb(red, green, blue)</c>, with <c>r g b time</c> (0 to 1), <c>+ - * /</c>, min, max, clamp, mix, sin, cos and abs.
    /// <c>rgb(b, g, r)</c> exchanges red and blue. Empty: none. <see cref="EntityShader.Problem"/> tells what is wrong in one.</summary>
    public string Shader { get; init; } = "";
    /// <summary>The same with every value within its limits, and without a formula that cannot be read.</summary>
    public EntityMaterial Clean() => this with
    {
        Opacity=Math.Clamp(Opacity,0,100), Hue=Math.Clamp(Hue,-360,360),
        Saturation=Math.Clamp(Saturation,-100,100), Contrast=Math.Clamp(Contrast,-100,100),
        Brightness=Math.Clamp(Brightness,-100,100), Strength=Math.Clamp(Strength,0,100),
        Effect=Enum.IsDefined(Effect)?Effect:EntityPixelEffect.None, Shader=EntityShader.Problem(Shader)==null?Shader??"":""
    };
    [System.Text.Json.Serialization.JsonIgnore]
    /// <summary>It changes nothing.</summary>
    public bool IsNeutral => Opacity==100 && Hue%360==0 && Saturation==0 && Contrast==0 && Brightness==0 &&
        (Effect==EntityPixelEffect.None || Strength==0) && string.IsNullOrWhiteSpace(Shader);
    internal int Phase(int tick) => (Effect==EntityPixelEffect.Pulse && Strength>0)||!string.IsNullOrWhiteSpace(Shader)
        ? ((tick%64+64)%64)/4 : 0;
    internal uint Color(uint rgba,int phase)
    {
        if(rgba>>24==0)return rgba;
        int c=Colors.ShiftSnes(Colors.ToSnes(rgba),Hue,Saturation,Contrast,Brightness);
        static int Wide(int v)=>v<<3|v>>2;
        int r=Wide(c&31),g=Wide(c>>5&31),b=Wide(c>>10&31);
        double amount=Strength/100.0;
        if(Effect==EntityPixelEffect.Pulse)
            amount*=0.5+0.5*Math.Sin(phase*Math.PI/8);
        int luminance=(r*54+g*183+b*19)/256;
        (int R,int G,int B) target=Effect switch
        {
            EntityPixelEffect.Pulse=>(255,255,255),
            EntityPixelEffect.Spectral=>(luminance/3,Math.Min(255,70+luminance),Math.Min(255,100+luminance)),
            EntityPixelEffect.Silhouette=>(255,255,255),
            _=>(r,g,b)
        };
        int Mix(int a,int v)=>(int)Math.Round(Math.Clamp(a+(v-a)*amount,0,255));
        uint result=(rgba&0xff000000u)|(uint)Mix(r,target.R)|(uint)Mix(g,target.G)<<8|(uint)Mix(b,target.B)<<16;
        return string.IsNullOrWhiteSpace(Shader)?result:EntityShader.Apply(Shader,result,phase);
    }
    /// <summary>A color as this material draws it, at a given frame.</summary>
    public uint Preview(uint rgba,int tick=0)
    {
        var m=Clean(); uint color=m.Color(rgba,m.Phase(tick));
        return (color&0xffffffu)|(uint)Math.Round((rgba>>24)*m.Opacity/100.0)<<24;
    }
    /// <summary>A whole picture as this material draws it, at a given frame.</summary>
    public uint[] PreviewPixels(uint[] pixels,int tick=0)
    {
        var m=Clean();int phase=m.Phase(tick);
        return Array.ConvertAll(pixels,c=>(m.Color(c,phase)&0xffffffu)|(uint)Math.Round((c>>24)*m.Opacity/100.0)<<24);
    }
}
