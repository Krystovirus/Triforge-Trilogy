// The 3D view: the finished picture (Finish.cs): what is out of focus, the glow of what is bright, the film's colors.
#include "Common3D.fxh"

float2 Texel, Way;
float Focus, FocusRange, Fade;
texture Soft;
sampler SoftS = sampler_state { Texture = <Soft>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
texture Glow;
sampler GlowS = sampler_state { Texture = <Glow>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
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
float4 FinalPS(FlatOut v) : COLOR0
{
    float4 c = tex2Dlod(PictureS, float4(v.Texture, 0, 0));
    float away = saturate((abs(c.a - Focus) - FocusRange) / (FocusRange * 2.2));
    // (the larger picture brought down: four of its points for one of the screen's)
    float2 h = Texel * 0.5;
    c.rgb = (tex2Dlod(PictureS, float4(v.Texture + float2(h.x, h.y), 0, 0)).rgb + tex2Dlod(PictureS, float4(v.Texture + float2(-h.x, h.y), 0, 0)).rgb
           + tex2Dlod(PictureS, float4(v.Texture + float2(h.x, -h.y), 0, 0)).rgb + tex2Dlod(PictureS, float4(v.Texture + float2(-h.x, -h.y), 0, 0)).rgb) / 4;
    float3 k = lerp(c.rgb, tex2D(SoftS, v.Texture).rgb, away * 0.9);
    k += tex2D(GlowS, v.Texture).rgb * 0.55;
    k = pow(Film(k), 1 / 2.2);
    float2 o = v.Texture - 0.5;
    k *= 1 - dot(o, o) * 0.55;
    k += (Dither(v.Texture / Texel) - 0.5) / 255;
    return float4(k * Fade, 1);
}
technique BrightParts { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL BrightPS(); } }
technique Blur { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL BlurPS(); } }
technique Final { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL FinalPS(); } }
