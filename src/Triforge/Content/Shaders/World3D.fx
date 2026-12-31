// The 3D view: the world's solid shape (Solid.cs), with the ground's own picture on it.
#include "Skin3D.fxh"

WorldOut WorldVS(WorldIn v)
{
    WorldOut o;
    o.Position = mul(float4(v.Position, 1), ViewProjection);
    o.World = v.Position; o.Normal = v.Normal; o.Texture = v.Texture; o.Look = v.Look; o.Depth = o.Position.w;
    return o;
}

// A model (Models.cs): its corner, and where one of it stands.
struct ModelIn
{
    float3 Position : POSITION0; float3 Normal : NORMAL0; float3 Paint : TEXCOORD0; float2 Pick : TEXCOORD1;
    float4 X : TEXCOORD2; float4 Y : TEXCOORD3; float4 Z : TEXCOORD4; float4 Shown : TEXCOORD5; float2 Own : TEXCOORD6;
};
struct ModelOut { WorldOut W; float Picked : TEXCOORD5; };
ModelOut ModelVS(ModelIn v)
{
    ModelOut o;
    float4 p = float4(v.Position, 1);
    float3 w = float3(dot(v.X, p), dot(v.Y, p), dot(v.Z, p));
    // its color: the pixel the model says, or the picture laid on the whole thing
    o.Picked = v.Pick.x < 0 ? 0 : 1;
    o.W.Texture = v.Pick.x < 0 ? float2(w.x + v.Shown.x, v.Shown.y + w.z * v.Shown.z - w.y * v.Shown.w) : v.Own + v.Pick;
    w = Blown(w, v.Paint.z);
    o.W.Position = mul(float4(w, 1), ViewProjection);
    o.W.World = w; o.W.Depth = o.W.Position.w;
    o.W.Normal = normalize(float3(dot(v.X.xyz, v.Normal), dot(v.Y.xyz, v.Normal), dot(v.Z.xyz, v.Normal)));
    o.W.Look = float4(v.Paint.x, v.Paint.y, 0, 0);
    return o;
}

float4 Lit(Surface s, WorldOut v)
{
    float3 light = Light(s);
    if (Is(v.Look, PIT)) light *= 0.05;
    light *= 1 - v.Look.x * 0.86;
    light *= exp(-saturate(-v.World.y / 80) * 3.2 * (1 - Outdoors));
    return float4(light, v.Depth);
}
Surface At(WorldOut v, float2 screen)
{
    float3 n = normalize(v.Normal);
    return NewSurface(v.World + n * 1.2, n, 0, screen);
}
float4 WorldPS(WorldOut v, float2 screen : VPOS) : COLOR0
{
    Surface s = At(v, screen);
    float there = Skin(s, v.Texture);
    if (v.Look.z > 0.5) clip(there - 0.5);
    return Lit(s, v);
}
float4 ModelPS(ModelOut v, float2 screen : VPOS) : COLOR0
{
    Surface s = At(v.W, screen);
    Coat(s, v.W.Texture, v.W.Look, v.Picked > 0.5);
    return Lit(s, v.W);
}

technique World { pass P0 { VertexShader = compile VS_SHADERMODEL WorldVS(); PixelShader = compile PS_SHADERMODEL WorldPS(); } }
technique Model { pass P0 { VertexShader = compile VS_SHADERMODEL ModelVS(); PixelShader = compile PS_SHADERMODEL ModelPS(); } }
