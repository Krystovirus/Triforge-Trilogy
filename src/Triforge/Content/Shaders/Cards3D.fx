// The 3D view: who stands in the world (Cast.cs): the sprites' own pictures, upright in it, turned to the eye.
#include "Light3D.fxh"

// A card: Position its feet, Normal.xy how far a corner is from them (right, up), Look its light.
WorldOut CardVS(WorldIn v)
{
    WorldOut o;
    float up = v.Normal.y;
    float3 facing = v.Position + CameraRight * v.Normal.x + CameraUp * up;
    float3 stands = v.Position + CameraRight * v.Normal.x + float3(0, max(up, 0), max(-up, 0));
    o.Position = mul(float4(facing, 1), ViewProjection);
    float4 s = mul(float4(stands + normalize(EyeAt - stands) * 5, 1), ViewProjection);
    o.Position.z = s.z / s.w * o.Position.w;
    o.World = stands; o.Normal = float3(v.Normal.z, 0, 0); o.Texture = v.Texture; o.Look = v.Look; o.Depth = o.Position.w;
    return o;
}

float4 CardPS(WorldOut v, float2 screen : VPOS) : COLOR0
{
    float4 c = Pixel(v.Texture);
    clip(c.a - 0.5);
    Surface s = NewSurface(v.World + float3(0, 3, 2), normalize(float3(v.Normal.x * 0.9, 0.55, 0.8)), Linear(c.rgb / c.a), screen);
    s.Through = 0.8;
    s.Skip = 9;
    return float4(lerp(Light(s), Linear(c.rgb) * 3.2, v.Look.x), v.Depth);
}

technique Cards { pass P0 { VertexShader = compile VS_SHADERMODEL CardVS(); PixelShader = compile PS_SHADERMODEL CardPS(); } }
