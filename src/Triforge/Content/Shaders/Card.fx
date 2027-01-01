// The moving backdrops of the menus' boxes and pages, each style with its own: a night sky with stars that twinkle, the Dark World's clouds
// with lightning far behind them, a forest with leaves in the wind and fireflies. They come from Immersive Hyrule (by Beardmo); the launcher's cards have the same (its ui/effects.js: a change here belongs there too). Ui/UiEffects.cs draws with it.

#if OPENGL
#define PS_SHADERMODEL ps_3_0
#else
#define PS_SHADERMODEL ps_4_0_level_9_3
#endif

float2 Size;    // of the box, in dots
float2 Seed;    // what makes a box unlike the others
float3 Bolt;    // where the lightning is, how strong
float Time;
Texture2D NoiseTexture;     // Hd.EnhNoise: clouds in A, 256 x 256 with a texel more on every side (s0 is the batch's own)
sampler2D NoiseSampler : register(s1) = sampler_state { Texture = <NoiseTexture>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
// The forest's leaves (tools/launcher_look.py): its roof, two layers that are open in R and in G; whole leaves that hang in from an edge.
Texture2D CanopyTexture;
sampler2D CanopySampler : register(s2) = sampler_state { Texture = <CanopyTexture>; MinFilter = Point; MagFilter = Point; MipFilter = None; AddressU = Wrap; AddressV = Wrap; };
Texture2D LeavesTexture;
sampler2D LeavesSampler : register(s3) = sampler_state { Texture = <LeavesTexture>; MinFilter = Point; MagFilter = Point; MipFilter = None; AddressU = Wrap; AddressV = Clamp; };

float Step(float v, float steps) { return floor(v * steps + 0.5) / steps; }
float Chance(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
float Checker(float2 p) { return frac((p.x + p.y) * 0.5) > 0.25 ? 0.25 : -0.25; }
float4 Roof(float2 at) { return tex2Dlod(CanopySampler, float4((at + 0.5) / 256.0, 0.0, 0.0)); }
float4 Leaves(float2 at) { return tex2Dlod(LeavesSampler, float4((at + 0.5) / float2(256.0, 40.0), 0.0, 0.0)); }
float Cloud(float2 p) { return tex2Dlod(NoiseSampler, float4((frac(p) * 256.0 + 1.0) / 258.0, 0.0, 0.0)).a; }

// A box higher than the dialog box (64 dots) has larger clouds, not more of them.
float Large() { return clamp(Size.y / 64.0, 1.0, 2.6); }

float3 NightSky(float2 p, float2 q, float down)
{
    float3 c = lerp(float3(0.016, 0.026, 0.105), float3(0.052, 0.070, 0.215), Step(down + Checker(p) * 0.10 / Large(), floor(9.0 * Large())));
    float2 drift = float2(q.x / (190.0 * Large()) + Time * 0.010, q.y / (78.0 * Large()) - Time * 0.003);
    float mist = Cloud(drift) * 0.65 + Cloud(drift * 2.1 + 0.37 + Time * 0.004) * 0.45;
    c += float3(0.085, 0.080, 0.190) * Step(smoothstep(0.42, 0.95, mist) * (0.35 + 0.65 * down) + Checker(p) * 0.03, 12.0);
    for (int i = 0; i < 2; i++)
    {
        float d = i, wide = 13.0 + 8.0 * d;
        float2 cell = floor(q / wide), inside = q - cell * wide, spot = floor(float2(Chance(cell + d * 3.7), Chance(cell + 7.3 + d)) * wide);
        float shines = Chance(cell + 1.7 + d * 2.0), twinkles = 0.62 + 0.38 * sin(Time * (0.8 + 1.6 * Chance(cell + 5.0)) + shines * 40.0);
        float2 off = abs(inside - spot);
        float star = step(max(off.x, off.y), 0.5) + (i == 1 && shines > 0.72 ? step(off.x + off.y, 1.5) * 0.35 * twinkles : 0.0);
        c += lerp(float3(0.62, 0.72, 1.0), float3(1.0, 0.90, 0.70), Chance(cell + 9.1)) * star * step(0.50, shines) * Step(twinkles, 5.0) * (i == 1 ? 1.0 : 0.62);
    }
    return c;
}

float3 DarkRealm(float2 p, float2 q, float down)
{
    float2 drift = float2(q.x / (170.0 * Large()) - Time * 0.013, q.y / (74.0 * Large()) + Time * 0.002), fine = drift * 2.3 + 0.3 - Time * 0.005;
    float cloud = Cloud(drift) * 0.62 + Cloud(fine) * 0.38, lower = Cloud(drift + float2(0.012, 0.055)) * 0.62 + Cloud(fine + float2(0.027, 0.12)) * 0.38;
    float3 c = lerp(float3(0.040, 0.010, 0.075), float3(0.150, 0.035, 0.150), Step(down + Checker(p) * 0.10 / Large(), floor(9.0 * Large())));
    float dense = smoothstep(0.38, 0.72, cloud), rims = saturate((cloud - lower) * 5.0);
    c = lerp(c, lerp(float3(0.080, 0.026, 0.150), float3(0.250, 0.095, 0.330), Step(saturate(0.35 + rims + 0.3 * down), 6.0)), Step(dense + Checker(p) * 0.05, 8.0) * 0.85);
    // Now and then lightning, far away and behind the clouds.
    float2 to = (p - Bolt.xy) * float2(0.75, 1.0);
    return c + float3(0.42, 0.28, 0.62) * Step(Bolt.z / (1.0 + dot(to, to) / (700.0 * Large())) * (0.35 + 0.9 * dense), 8.0) * 0.8;
}

// Leaves that hang in from an edge: X along it, Y how far from it.
float4 Hang(float2 at)
{
    at += float2(1.7 * sin(Time * 0.9 + at.x / 23.0), 1.2 * sin(Time * 1.15 + at.x / 31.0)) * at.y / 22.0;
    return at.y < 0.0 || at.y > 39.0 ? float4(0.0, 0.0, 0.0, 0.0) : Leaves(floor(at));
}
// The leaves of all four edges at a place, the upper ones in front. A low card has shorter ones.
float4 Edges(float2 p)
{
    float less = clamp(4.0 + (150.0 - Size.y) * 0.10, 4.0, 14.0);
    float4 up = Hang(float2(p.x + Seed.x, p.y + less)), low = Hang(float2(p.x + Seed.x + 90.0, Size.y - 1.0 - p.y + less + 8.0));
    float4 left = Hang(float2(p.y + Seed.y + 40.0, p.x + less + 3.0)), right = Hang(float2(p.y + Seed.y + 170.0, Size.x - 1.0 - p.x + less + 3.0));
    return up.a > 0.5 ? up : left.a > 0.5 ? left : right.a > 0.5 ? right : low;
}

float3 Forest(float2 p, float2 q, float down)
{
    // The roof of leaves, as over the Lost Woods: two layers sway in the wind, and where both are open the light falls through.
    float2 wind = float2(2.6 * sin(Time * 0.50 + q.y / 41.0), 1.5 * sin(Time * 0.63 + q.x / 53.0)), sun = float2(Time * 0.45, 5.0 * sin(Time * 0.11));
    float near = Roof(floor(q + wind)).r, far = Roof(floor(q - wind * 1.5 + sun + 97.0)).g, open = near + far;
    float mist = Cloud(q / 210.0 + float2(Time * 0.006, 0.0));
    float3 c = open > 1.5 ? float3(0.150, 0.275, 0.075) : open > 0.5 ? (near > 0.5 ? float3(0.046, 0.132, 0.056) : float3(0.038, 0.110, 0.054)) : float3(0.018, 0.060, 0.038);
    c *= (1.10 - 0.42 * down) * (0.72 + 0.62 * Step(smoothstep(0.30, 0.75, mist), 6.0));
    // Shafts of light from the gaps.
    float shaft = Cloud(float2((p.x + p.y * 0.62 + Seed.x) / 150.0 + Time * 0.004, 0.41));
    c += float3(0.062, 0.080, 0.026) * Step(smoothstep(0.52, 0.72, shaft) * (1.0 - 0.75 * down) + Checker(p) * 0.06, 6.0);
    // A few fireflies.
    float many = clamp(floor(Size.x * Size.y / 4200.0), 2.0, 14.0);
    for (int n = 0; n < 14; n++)
    {
        float k = n;
        float own = Time + Seed.x + k * 9.0, pace = k - floor(k / 5.0) * 5.0;
        float2 to = p - float2(Size.x * (k + 0.7) / (many + 0.4) + 15.0 * sin(own * (0.31 + 0.07 * pace)), Size.y * (0.30 + 0.45 * Chance(float2(k, Seed.x))) + min(20.0, Size.y * 0.2) * sin(own * (0.43 - 0.05 * pace)));
        float glows = step(k + 0.5, many) * saturate(sin(own * (0.8 + 0.13 * pace)) * 1.4);
        c += float3(0.55, 0.62, 0.16) * glows * (Step(0.46 / (1.0 + dot(to, to) / 17.0), 10.0) + step(max(abs(to.x), abs(to.y)), 1.0));
    }
    // Whole leaves hang in from the edges and throw a shadow.
    c *= Edges(p - float2(1.0, 3.0)).a > 0.5 ? 0.50 : 1.0;
    float4 leaf = Edges(p);
    return leaf.a > 0.5 ? leaf.rgb * (1.0 - 0.25 * down) : c;
}

struct Input { float4 Position : SV_POSITION; float4 Color : COLOR0; float2 Uv : TEXCOORD0; };
float4 NightSkyPS(Input input) : COLOR
{
    float2 p = floor(input.Uv * Size);
    return float4(NightSky(p, p + Seed, p.y / max(Size.y - 1.0, 1.0)), 1.0) * input.Color;
}
float4 DarkRealmPS(Input input) : COLOR
{
    float2 p = floor(input.Uv * Size);
    return float4(DarkRealm(p, p + Seed, p.y / max(Size.y - 1.0, 1.0)), 1.0) * input.Color;
}
float4 ForestPS(Input input) : COLOR
{
    float2 p = floor(input.Uv * Size);
    return float4(Forest(p, p + Seed, p.y / max(Size.y - 1.0, 1.0)), 1.0) * input.Color;
}
technique NightSky { pass P0 { PixelShader = compile PS_SHADERMODEL NightSkyPS(); } };
technique DarkRealm { pass P0 { PixelShader = compile PS_SHADERMODEL DarkRealmPS(); } };
technique Forest { pass P0 { PixelShader = compile PS_SHADERMODEL ForestPS(); } };
