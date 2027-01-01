// The 3D view: its light (Lamps.cs gives the values): lamps whose light is stopped by what stands in its way, the light from
// above, and what the sky or the room gives everywhere but in the corners. Every surface is lit with Light.

#ifndef LIGHT3D
#define LIGHT3D
#include "Common3D.fxh"

#define LIGHTS 10
float4 Lights[LIGHTS];        // x, y, z, reach
float4 LightColors[LIGHTS];
float LightCount, Outdoors, Rain;
float3 Ambient, AmbientLow, KeyColor, ToKey;
texture HeightMap;            // how high the world is (Shape.Heights)
sampler HeightS = sampler_state { Texture = <HeightMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };

float HeightAt(float2 at) { return tex2Dlod(HeightS, float4(at / WorldSize, 0, 0)).r; }

// How much of a lamp's light gets there: the way to it is followed over the ground's heights.
float Reaches(float3 from, float3 to, float jitter, float skip)
{
    float3 way = to - from;
    float len = length(way), hidden = 0;
    float first = skip / len, last = 1 - 13 / len;
    for (int i = 0; i < 14; i++)
    {
        float t = lerp(first, last, (i + jitter) / 14.0);
        float3 p = from + way * t;
        hidden = max(hidden, saturate((HeightAt(p.xz) - p.y - 0.8) * (0.2 + 0.25 * (1 - t))));
    }
    return last <= first ? 1 : 1 - hidden;
}

float KeyReaches(float3 from, float jitter, float skip)
{
    float hidden = 0;
    for (int i = 0; i < 14; i++)
    {
        float t = skip + (i + jitter) * 4.2;
        float3 p = from + ToKey * t;
        hidden = max(hidden, saturate((HeightAt(p.xz) - p.y - 0.8) * 0.4));
    }
    return 1 - hidden;
}

// The light of the sky or the room that corners keep out.
float Open(float3 p)
{
    float shut = 0;
    for (int i = 0; i < 8; i++)
    {
        float s, c;
        sincos(i * 0.7854 + 0.3, s, c);
        shut += saturate((HeightAt(p.xz + float2(c, s) * 6) - p.y - 1) / 14) * 0.6 + saturate((HeightAt(p.xz + float2(c, s) * 15) - p.y - 2) / 40);
    }
    return 1 - 0.75 * saturate(shut / 5.5);
}

// A point of something, to be lit.
struct Surface
{
    float3 At;       // where it is
    float3 Face;     // the way its shape turns there
    float3 Normal;   // the same with its relief
    float3 Color;    // how much of each color it throws back (Linear)
    float3 Own;      // light of its own
    float Rough;     // 0 a mirror, 1 chalk
    float Through;   // light from behind comes through it (leaves, cloth), 0 to 1
    float Open;      // how much of the light around gets there past its own folds, 0 to 1 (the world's corners are seen to here)
    float Skip;      // how far off the ground's shadows begin, so that it does not stand in its own
    float2 Screen;   // VPOS
};
Surface NewSurface(float3 at, float3 normal, float3 color, float2 screen)
{
    Surface s;
    s.At = at; s.Face = normal; s.Normal = normal; s.Color = color; s.Own = 0; s.Rough = 0.9; s.Through = 0; s.Open = 1; s.Skip = 1.5; s.Screen = screen;
    return s;
}

float3 Light(Surface s)
{
    float jitter = Dither(s.Screen), wrap = lerp(0.15, 0.6, s.Through), gloss = (1 - s.Rough) * 0.6;
    float3 light = lerp(AmbientLow, Ambient, s.Normal.y * 0.5 + 0.5) * s.Open * Open(s.At);
    float k = saturate((dot(s.Normal, ToKey) + wrap) / (1 + wrap));
    if (k > 0)
        light += KeyColor * k * KeyReaches(s.At, jitter, s.Skip);
    float3 shine = 0, eye = normalize(EyeAt - s.At);
    for (int i = 0; i < LIGHTS; i++)
    {
        float3 way = Lights[i].xyz - s.At;
        float d = length(way), fall = saturate(1 - d / Lights[i].w);
        if (i < LightCount && fall > 0)
        {
            way /= d;
            float f = saturate((dot(s.Normal, way) + wrap) / (1 + wrap)) * fall * fall * (1 + 900 / (d * d + 700));
            if (f > 0.002)
            {
                f *= Reaches(s.At, Lights[i].xyz, jitter, s.Skip);
                light += LightColors[i].rgb * f;
                shine += LightColors[i].rgb * f * pow(saturate(dot(s.Normal, normalize(way + eye))), 28) * gloss;
            }
        }
    }
    return s.Color * light + shine + s.Own;
}

#endif
