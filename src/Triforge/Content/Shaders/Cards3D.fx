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
    // Its picture is flat, the one it shows is not: it turns away toward its outline, which is felt for round this pixel.
    float2 out_ = 0;
    for (int i = 0; i < 8; i++)
    {
        float2 way;
        sincos(i * 0.7854, way.y, way.x);
        out_ += way * (2 - tex2Dlod(PictureS, float4((v.Texture + way * 2) / PictureSize, 0, 0)).a - tex2Dlod(PictureS, float4((v.Texture + way * 4.5) / PictureSize, 0, 0)).a);
    }
    float2 g = float2(Bright(v.Texture + float2(0.7, 0)) - Bright(v.Texture - float2(0.7, 0)), Bright(v.Texture + float2(0, 0.7)) - Bright(v.Texture - float2(0, 0.7)));
    Surface s = NewSurface(v.World + float3(0, 3, 2), normalize(float3(out_.x * 0.30 + v.Normal.x * 0.25 - g.x * 0.5, 0.55 - out_.y * 0.24 + g.y * 0.5, 0.8)), Linear(c.rgb / c.a), screen);
    s.Through = 0.8;
    s.Skip = 9;
    return float4(lerp(Light(s), Linear(c.rgb) * 3.2, v.Look.x), v.Depth);
}

technique Cards { pass P0 { VertexShader = compile VS_SHADERMODEL CardVS(); PixelShader = compile PS_SHADERMODEL CardPS(); } }
