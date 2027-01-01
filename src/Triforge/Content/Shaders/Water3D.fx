// The 3D view: the water's surfaces and the rain's puddles (Water.cs), over the solid world and who stands in it.
#include "Light3D.fxh"

texture Behind;               // the scene without them: its colors, A how far from the eye
sampler BehindS = sampler_state { Texture = <Behind>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };

WorldOut WaterVS(WorldIn v)
{
    WorldOut o;
    o.Position = mul(float4(v.Position, 1), ViewProjection);
    o.World = v.Position; o.Normal = v.Normal; o.Texture = v.Texture; o.Look = v.Look; o.Depth = o.Position.w;
    return o;
}
// (the puddles lie on the ground's own triangles: a little nearer to the eye, to be seen)
WorldOut PuddleVS(WorldIn v)
{
    WorldOut o = WaterVS(v);
    o.Position.z -= 0.0004 * o.Position.w;
    return o;
}
float4 CopyPS(FlatOut v) : COLOR0 { return tex2D(PictureS, v.Texture); }

// What is seen in a mirror there: its way is followed over the scene until it goes behind something. A: how much of it was found.
float4 Mirrored(float3 from, float3 way, float jitter)
{
    float4 found = 0;
    float far = 3 + jitter * 3, was = 0;
    for (int i = 0; i < 20; i++)
    {
        float3 p = from + way * far - EyeAt;
        float ahead = dot(p, cross(CameraUp, CameraRight));
        float2 at = float2(dot(p, CameraRight), -dot(p, CameraUp)) / (Rays * ahead) * 0.5 + 0.5;
        float4 there = tex2Dlod(BehindS, float4(at, 0, 0));
        float deep = ahead - there.a;
        if (found.a == 0 && deep > 0.4 && deep < 7 + (far - was) * 1.5)
        {
            float2 edge = saturate((0.5 - abs(at - 0.5)) * 12);
            found = float4(there.rgb, edge.x * edge.y * saturate(1.6 - far / 130) + 0.001);
        }
        was = far;
        far = far * 1.17 + 2;
    }
    return found;
}
float3 Sky(float3 way) { return lerp(Ambient * 0.9 + KeyColor * 0.12, Ambient * float3(0.55, 0.72, 1.05), saturate(way.y)); }

// Rings where drops fall: how the surface leans there.
float2 Rings(float2 world)
{
    float2 sum = 0;
    [unroll] for (int i = 0; i < 2; i++)
    {
        float2 p = world / 16 + i * 0.5, cell = floor(p);
        float n = Hash(cell + i * 71), t = frac(Time * 1.4 + n);
        float2 to = frac(p) - 0.5 - (float2(Hash(cell + 13), Hash(cell + 29)) - 0.5) * 0.4;
        float d = length(to), ring = (d - t * 0.42) * 22;
        sum += to / max(d, 0.01) * sin(ring) * exp(-ring * ring * 0.35) * (1 - t);
    }
    return sum * Rain;
}

float4 WaterPS(WorldOut v, float2 screen : VPOS) : COLOR0
{
    float2 w = v.World.xz + Origin;
    // long swells, short ripples, the wind's way
    float2 swell = float2(cos(w.x * 0.0736 + w.y * 0.0307 + Time * 1.1), cos(w.y * 0.0859 - w.x * 0.0245 + Time * 0.9)) * 0.030;
    float2 lean = swell + float2(cos(w.x * 0.2025 - w.y * 0.1289 + Time * 2.3), cos(w.y * 0.2454 + w.x * 0.1595 + Time * 1.9)) * 0.028
                + (float2(Hills(w + float2(Time * 9, 0), 8), Hills(w + float2(400, Time * 7), 8)) - 0.5) * 0.09 + Rings(w) * 0.22;
    float3 n = normalize(float3(lean.x, 1, lean.y)), eye = normalize(EyeAt - v.World), way = reflect(-eye, n);
    way.y = max(way.y, 0.05);
    Surface s = NewSurface(v.World, n, Linear(Pixel(v.Texture + swell * 20).rgb), screen);
    s.Rough = 0.1;
    float3 deep = Light(s);
    float4 seen = Mirrored(v.World, way, Dither(screen));
    // (the water's own color stays: it takes a little of the sky, and more of what stands behind it)
    float slant = pow(1 - saturate(dot(n, eye)), 4);
    float3 c = lerp(deep, Sky(way) * float3(0.5, 0.85, 1.1), 0.05 + 0.5 * slant);
    c *= 1 + (Hills(w + float2(Time * 9, 0), 32) - 0.5) * 0.22;
    c = lerp(c, seen.rgb * 0.9, seen.a * (0.50 + 0.4 * slant));
    // the sun on the ripples
    c += KeyColor * pow(saturate(dot(way, ToKey)), 90) * 1.6 * KeyReaches(v.World, 0.5, 2) * (1 - Rain);
    return float4(c, 1) * 0.86;   // (its alpha multiplied in: Stage.Over)
}

// Rain on flat ground: it gathers where the ground is a little lower, and mirrors what stands behind.
float4 PuddlePS(WorldOut v, float2 screen : VPOS) : COLOR0
{
    float2 w = v.World.xz + Origin;
    clip(min(v.Normal.y - 0.97, 0.5 - abs(v.Look.y)));   // (flat, and nothing but ground)
    float level = Hills(w, 64) * 0.62 + Hills(w + 300, 32) * 0.28 + Hills(w + 700, 8) * 0.10;
    float wet = smoothstep(0.635, 0.70, level);
    float even = 1;
    for (int i = 0; i < 4; i++)
    {
        float2 to;
        sincos(i * 1.5708, to.y, to.x);
        even = min(even, 1 - saturate(abs(HeightAt(v.World.xz + to * 7) - v.World.y) - 1.2));
    }
    wet *= even;
    // all of the ground is darker when it is wet
    float damp = 0.22 * Rain;
    float2 lean = Rings(w) * 0.16 + float2(cos(w.x * 0.2025 + Time * 2.1), cos(w.y * 0.2454 + Time * 1.7)) * 0.006;
    float3 n = normalize(float3(lean.x, 1, lean.y)), eye = normalize(EyeAt - v.World), way = reflect(-eye, n);
    way.y = max(way.y, 0.05);
    float4 seen = Mirrored(v.World, way, Dither(screen));
    float3 c = lerp(Sky(way) * 0.75, seen.rgb, seen.a);
    float a = wet * Rain * (0.42 + 0.26 * seen.a);
    return float4(c * a, a + damp * (1 - a));
}

technique Copy { pass P0 { VertexShader = compile VS_SHADERMODEL FlatVS(); PixelShader = compile PS_SHADERMODEL CopyPS(); } }
technique Water { pass P0 { VertexShader = compile VS_SHADERMODEL WaterVS(); PixelShader = compile PS_SHADERMODEL WaterPS(); } }
technique Puddles { pass P0 { VertexShader = compile VS_SHADERMODEL PuddleVS(); PixelShader = compile PS_SHADERMODEL PuddlePS(); } }
