// The 3D view: the water's surfaces (Water.cs), over the solid world and who stands in it.
#include "Light3D.fxh"

WorldOut WaterVS(WorldIn v)
{
    WorldOut o;
    o.Position = mul(float4(v.Position, 1), ViewProjection);
    o.World = v.Position; o.Normal = v.Normal; o.Texture = v.Texture; o.Look = v.Look; o.Depth = o.Position.w;
    return o;
}
float4 WaterPS(WorldOut v, float2 screen : VPOS) : COLOR0
{
    Surface s = NewSurface(v.World, float3(0, 1, 0), Linear(Pixel(v.Texture).rgb), screen);
    s.Rough = 0.1;
    return float4(Light(s), 1) * 0.7;   // (its alpha multiplied in: Stage.Over)
}
technique Water { pass P0 { VertexShader = compile VS_SHADERMODEL WaterVS(); PixelShader = compile PS_SHADERMODEL WaterPS(); } }
