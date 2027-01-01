// The 3D view: what all its effects share (Stage.Fill gives the values). Lengths are the game's pixels: x east, y up, z south.

#ifndef COMMON3D
#define COMMON3D

#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_4_0
#define PS_SHADERMODEL ps_4_0
#endif

float4x4 ViewProjection;
float3 EyeAt, CameraUp, CameraRight;
float2 PictureSize, WorldSize;               // Picture's pixels, the window's (Ground)
float Time;                                  // seconds of the game
float2 Origin;                               // the window's place in the world: a pattern laid on world.xz + Origin stays where it is when the window moves
float2 Rays;                                 // how far a ray at the picture's edge goes right and up for each one forward
float2 Wind;                                 // how many pixels it bends what is light (x east, y south)

texture Picture;                             // what is drawn: the ground's own picture, the sprites' sheet, the scene
sampler PictureS = sampler_state { Texture = <Picture>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };

// What a surface is made of (Things.cs, Matter), in Look.y: the ones that look their own way
#define PIT 2
#define METAL 7
#define GOLD 18
#define GLASS 19
#define CLAY 21
bool Is(float4 look, float what) { return abs(look.y - what) < 0.5; }

// A corner of the shape (Shape.cs)
struct WorldIn { float3 Position : POSITION0; float3 Normal : NORMAL0; float2 Texture : TEXCOORD0; float4 Look : TEXCOORD1; };
struct WorldOut { float4 Position : SV_POSITION; float3 World : TEXCOORD0; float3 Normal : TEXCOORD1; float2 Texture : TEXCOORD2; float4 Look : TEXCOORD3; float Depth : TEXCOORD4; };

// What the wind does to a point of something that gives way to it (weight: 0 stiff, 1 a blade's tip).
float3 Blown(float3 world, float weight)
{
    float gust = sin(Time * 1.3 - dot(world.xz, float2(0.021, 0.012))) * 0.5 + 0.5, flutter = sin(Time * 5.1 + dot(world.xz, float2(0.31, 0.23)));
    world.xz += Wind * weight * (0.3 + 0.9 * gust * gust + 0.22 * flutter);
    return world;
}

// Each of the game's pixels a clean square, its edges smoothed over one of the screen's.
float4 Pixel(float2 at)
{
    float2 width = max(abs(ddx(at)) + abs(ddy(at)), 0.0001), edge = floor(at + 0.5);
    return tex2D(PictureS, (edge + clamp((at - edge) / width, -0.5, 0.5)) / PictureSize);
}
float3 Linear(float3 c) { return c * c * (0.35 + 0.65 * c); }   // the game's colors as light
float Bright(float2 at) { return dot(tex2Dlod(PictureS, float4(at / PictureSize, 0, 0)).rgb, float3(0.3, 0.55, 0.15)); }
// Smooth noise, 0 to 1, that comes back after 1024 pixels as Origin does (size: how many pixels one of its hills is wide, a power of two).
float Hash(float2 p) { p = frac(p * float2(0.7549, 0.5698) + float2(0.13, 0.37)); return frac((p.x + 2.3) * (p.y + 5.1) * (p.x + p.y + 1.7) * 97.31); }
float Hills(float2 world, float size)
{
    float2 p = world / size, i = floor(p), f = frac(p);
    float n = 1024 / size;
    f = f * f * (3 - 2 * f);
    #define HILL(x, y) Hash(fmod(i + float2(x, y) + n * 4, n))
    return lerp(lerp(HILL(0, 0), HILL(1, 0), f.x), lerp(HILL(0, 1), HILL(1, 1), f.x), f.y);
}
float Dither(float2 p) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }

// A whole target
struct FlatOut { float4 Position : SV_POSITION; float2 Texture : TEXCOORD0; };
FlatOut FlatVS(float3 p : POSITION0, float2 t : TEXCOORD0) { FlatOut o; o.Position = float4(p, 1); o.Texture = t; return o; }

#endif
