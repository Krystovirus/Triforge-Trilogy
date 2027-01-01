// The 3D view: the finished picture (Finish.cs): the light in the air, the rain, what is out of focus, the glow of what is bright, the film's colors.
#include "Light3D.fxh"

float2 Texel, Way;
float Focus, FocusRange, Fade;
texture Soft;
sampler SoftS = sampler_state { Texture = <Soft>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
texture Glow;
sampler GlowS = sampler_state { Texture = <Glow>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
texture AirLight;
sampler AirS = sampler_state { Texture = <AirLight>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };

// The light the air throws back on its way to the eye: the way through it is followed from as high as anything stands down to what is seen.
// The light from above is stopped by the world's heights, so its beams show; a lamp has a halo.
float4 AirPS(FlatOut v) : COLOR0
{
    float2 at = (v.Texture * 2 - 1) * float2(1, -1);
    float3 ahead = cross(CameraUp, CameraRight), way = ahead + CameraRight * at.x * Rays.x + CameraUp * at.y * Rays.y;
    float far = tex2Dlod(PictureS, float4(v.Texture, 0, 0)).a, from = min((90 - EyeAt.y) / min(way.y, -0.05), far), jitter = Dither(v.Texture / Texel);
    float3 sum = 0;
    float each = (far - from) / 12;
    for (int i = 0; i < 12; i++)
    {
        float3 p = EyeAt + way * (from + (i + jitter) * each);
        float lit = 1;
        for (int k = 1; k <= 6; k++)
        {
            float3 q = p + ToKey * k * 11;
            lit = min(lit, 1 - saturate((HeightAt(q.xz) - q.y) * 0.12));
        }
        sum += KeyColor * lit * lerp(0.0004, 0.0003, Outdoors) * exp(-max(p.y, 0) / 45);
        for (int l = 0; l < 6; l++)
        {
            float3 to = Lights[l].xyz - p;
            float d2 = dot(to, to), fall = saturate(1 - sqrt(d2) / Lights[l].w);
            sum += LightColors[l].rgb * (l < LightCount ? fall * fall * 0.9 / (d2 + 180) : 0);
        }
    }
    return float4(sum * each, 1);
}
float4 BrightPS(FlatOut v) : COLOR0
{
    float3 c = tex2D(PictureS, v.Texture).rgb;
    float m = max(c.r, max(c.g, c.b));
    return float4(min(c * saturate((m - 0.75) / max(m, 0.01)), 6), 1);
}
// A bell curve over thirteen points of the picture, exp(-d*d / 5.6), its sum one: read in seven, two points at a time between them.
float4 BlurPS(FlatOut v) : COLOR0
{
    float2 step = Way * Texel;
    float4 c = tex2D(PictureS, v.Texture) * 0.23843;
    [unroll] for (int side = -1; side <= 1; side += 2)
    {
        c += tex2D(PictureS, v.Texture + side * step * 1.3692) * 0.31616;
        c += tex2D(PictureS, v.Texture + side * step * 3.2227) * 0.06149;
        c += tex2D(PictureS, v.Texture + side * step * 5.1230) * 0.00313;
    }
    return c;
}
float3 Film(float3 x) { x *= 1.05; return saturate(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14)); }
// The rain: three curtains of drops, each farther, smaller and slower than the one before.
float Streaks(float2 at)
{
    float sum = 0;
    float2 p = at / Texel / 900;   // (as large on any screen)
    [unroll] for (int i = 0; i < 3; i++)
    {
        float2 q = float2((p.x + p.y * 0.16) * (46 + 26 * i), p.y * (3.2 + 1.7 * i) - Time * (5.4 - i));
        float column = Hash(float2(floor(q.x), 17 + i * 31));
        q.y += column * 13;
        float drop = Hash(float2(floor(q.x) + i * 57, floor(q.y)));
        float2 f = frac(q);
        sum += step(0.74, drop) * smoothstep(0.5, 0.36, abs(f.x - 0.5) * 3.2) * smoothstep(0, 0.42, f.y) * step(f.y, 0.46) * (0.75 - 0.2 * i);
    }
    return sum;
}
float4 FinalPS(FlatOut v) : COLOR0
{
    float4 c = tex2Dlod(PictureS, float4(v.Texture, 0, 0));
    float away = saturate((abs(c.a - Focus) - FocusRange) / (FocusRange * 2.2));
    // (the larger picture brought down: four of its points for one of the screen's)
    float2 h = Texel * 0.5;
    c.rgb = (tex2Dlod(PictureS, float4(v.Texture + float2(h.x, h.y), 0, 0)).rgb + tex2Dlod(PictureS, float4(v.Texture + float2(-h.x, h.y), 0, 0)).rgb
           + tex2Dlod(PictureS, float4(v.Texture + float2(h.x, -h.y), 0, 0)).rgb + tex2Dlod(PictureS, float4(v.Texture + float2(-h.x, -h.y), 0, 0)).rgb) / 4;
    float3 k = lerp(c.rgb, tex2D(SoftS, v.Texture).rgb, away * 0.9);
    k += tex2D(GlowS, v.Texture).rgb * 0.55 + tex2D(AirS, v.Texture).rgb;
    if (Rain > 0.01)
        k += Streaks(v.Texture) * Rain * (Ambient * 0.5 + 0.05);
    k = pow(Film(k), 1 / 2.2);
    float2 o = v.Texture - 0.5;
    k *= 1 - dot(o, o) * 0.55;
    k += (Dither(v.Texture / Texel) - 0.5) / 255;
    return float4(k * Fade, 1);
}
technique BrightParts { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL BrightPS(); } }
technique Air { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL AirPS(); } }
technique Blur { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL BlurPS(); } }
technique Final { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL FinalPS(); } }
