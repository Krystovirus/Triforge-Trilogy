// The Diorama of The Legend of Zelda (Classic/Diorama.cs): a place as a small model of clay, seen from a tilted camera. Light and shadow of the sun, stone with its
// layers, leaves and grass, water that mirrors what stands by it, pictures that stand up and are round in the light; then the glow and the lens.
#if OPENGL
#define SV_POSITION POSITION
#define VS_SHADERMODEL vs_3_0
#define PS_SHADERMODEL ps_3_0
#else
#define VS_SHADERMODEL vs_5_0
#define PS_SHADERMODEL ps_5_0
#endif

float4x4 View, SunView;
float3 Eye, EyeUp, EyeRight;
float2 Place, World0;              // where the place's corner is on the picture, and in the world: what is grown on it stays there
float PlaceLight, Time, Outdoors, Cut, Night, FromSide, WaterAt;   // (FromSide: a place seen from its side)
float2 PictureSize, Screen;
float Focus, FocusRange, Fade, Red, Aspect;
float3 ToSun, SunColour, SkyColour, EarthColour, HazeColour;
#define LAMPS 8
float4 Lamps[LAMPS];               // x, y, z, reach
float4 LampColours[LAMPS];
float ShadowTexel, LampCount;
float4 Season;                     // spring, autumn, how much snow lies, how wet it is
float4 Fall;                       // rain, falling snow, fog, how far the clouds cover the sky
float4 AcrossView, UpView, DeepView; // where a point is on the picture (the View's own columns: a matrix does not stand between a pixel shader's other values on OpenGL)
float FallAt, FogFrom;             // how far what falls has come (0 to 64), where the fog begins
float4 Among, Others;              // who is among trees, two and two (not an array: in a vertex shader of OpenGL what is after one is lost); they bend aside there

texture Picture;
sampler PictureS = sampler_state { Texture = <Picture>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
texture Sheet;                     // the creatures' pictures
sampler SheetS = sampler_state { Texture = <Sheet>; MinFilter = Point; MagFilter = Point; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
texture Grain;                     // R soft hills, G and B which way they lean, A small cells
sampler GrainS = sampler_state { Texture = <Grain>; MinFilter = Linear; MagFilter = Linear; MipFilter = Linear; AddressU = Wrap; AddressV = Wrap; };
texture Shadows;
sampler ShadowS = sampler_state { Texture = <Shadows>; MinFilter = Point; MagFilter = Point; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
texture Mirror;
sampler MirrorS = sampler_state { Texture = <Mirror>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };

float3 Linear(float3 c) { return c * c * (0.32 + 0.68 * c); }

struct WorldIn
{
    float3 At : POSITION0;
    float3 Normal : NORMAL0;
    float2 Point : TEXCOORD0;
    float4 Colour : COLOR0;
    float4 Look : COLOR1;          // matter, sky, sway, shine
};
struct WorldOut
{
    float4 Position : SV_POSITION;
    float4 World : TEXCOORD0;      // w: how far from the eye
    float4 Normal : TEXCOORD1;     // w: the sky it sees
    float4 Point : TEXCOORD2;      // z: shine, w: dark
    float4 Colour : TEXCOORD3;     // w: falling water
    float4 Matter : TEXCOORD4;     // grass, rock, leaves, its own colour
    float4 Sun : TEXCOORD5;        // on the sun's map; w: it is land, which is rock where it is steep
};

float Apart(float2 p, float2 who) { return smoothstep(7, 17, length((p - who - float2(0, 3)) * float2(1, 0.85))); }
WorldOut WorldVS(WorldIn v)
{
    WorldOut o;
    float3 p = v.At + float3(Place.x, 0, Place.y);
    float2 w = v.At.xz + World0;
    float wind = sin(Time * 1.7 + w.x * 0.05 + w.y * 0.03) * 0.6 + sin(Time * 3.1 + w.x * 0.21) * 0.25;
    p.x += v.Look.z * wind;
    p.z += v.Look.z * wind * 0.35;
    float kind = floor(v.Look.x * 255 / 16 + 0.5), pool = kind == 8, glass = kind == 9;
    float apart = min(min(Apart(p.xz, Among.xy), Apart(p.xz, Among.zw)), min(Apart(p.xz, Others.xy), Apart(p.xz, Others.zw)));
    p.y = lerp(p.y, min(p.y, 1 + p.y * 0.14), (1 - apart) * (kind == 4) * (1 - FromSide));
    o.Position = mul(float4(p, 1), View);
    o.World = float4(p, length(p - Eye));
    o.Normal = float4(v.Normal, v.Look.y);
    o.Point = float4(v.Point / PictureSize, v.Look.w, kind == 6);
    o.Colour = float4(Linear(v.Colour.rgb), (kind == 7) + 2 * pool + 4 * glass);
    o.Matter = float4(kind == 1, kind == 3, kind == 4, (kind >= 3) * (1 - pool));
    float4 s = mul(float4(p + v.Normal * 0.45, 1), SunView);
    o.Sun = float4(s.xy * float2(0.5, -0.5) + 0.5, s.z, kind == 1 || kind == 2);
    return o;
}

// ---- the light

float Lit(float3 at)
{
    float2 p = at.xy / ShadowTexel - 0.5, i = floor(p), f = p - i;
    float here = at.z - 0.0022;
    float3 wx = float3(1 - f.x, 1, f.x), wy = float3(1 - f.y, 1, f.y);
    float sum = 0;
    [unroll] for (int y = 0; y < 3; y++)
        [unroll] for (int x = 0; x < 3; x++)
            sum += wx[x] * wy[y] * step(here, tex2Dlod(ShadowS, float4((i + float2(x, y) - 0.5) * ShadowTexel, 0, 0)).r);
    return sum / 4;
}

float3 LampLight(float3 at, float3 n, float through)
{
    float3 sum = 0;
    [branch] if (LampCount > 0.5)
    [unroll] for (int i = 0; i < LAMPS; i++)
    {
        float3 to = Lamps[i].xyz - at;
        float d = length(to), fall = saturate(1 - d / Lamps[i].w);
        sum += LampColours[i].rgb * (fall * fall * saturate(dot(n, to) / d * (1 - through) + through));
    }
    return sum;
}

float Clouds(float2 w)
{
    float n = tex2Dlod(GrainS, float4((w + Time * float2(9, 4)) / 900, 0, 0)).r * 0.65 + tex2Dlod(GrainS, float4((w * 1.9 + Time * float2(12, 9)) / 900, 0, 0)).r * 0.35;
    return 1 - 0.42 * Outdoors * smoothstep(0.52, 0.68, n);
}

float3 Haze(float3 c, float far) { return lerp(c, HazeColour, saturate((far - 720) / 900) * Outdoors); }

// The fog: banks that drift over the land, thicker far away.
float3 Fog(float3 c, float2 w, float far, float much)
{
    float bank = tex2Dlod(GrainS, float4((w + Time * float2(7, 3)) / 430, 0, 0)).r * 0.6 + tex2Dlod(GrainS, float4((w * 1.7 - Time * float2(4, -5)) / 430, 0, 0)).r * 0.4;
    return lerp(c, HazeColour * 0.92, saturate(0.20 + 0.75 * (bank - 0.25) + (far - FogFrom) / 620) * Fall.z * much);
}
float Green(float3 c) { return saturate((c.g - max(c.r * 0.92, c.b)) * 9 / (c.g + 0.05)); }

float PictureLight(float2 p) { return dot(tex2Dlod(PictureS, float4(p, 0, 0)).rgb, float3(0.3, 0.55, 0.15)); }

float4 WorldLit(WorldOut v, bool weather)
{
    clip(v.World.y - Cut);
    float3 n = normalize(v.Normal.xyz);
    float2 w = v.World.xz - Place + World0;
    float y = v.World.y;
    float upright = FromSide * step(abs(n.y), 0.75);
    w = lerp(w, float2(w.x + v.World.z, -y), upright);      // (the grain of what stands upright)
    float4 drawn = tex2D(PictureS, v.Point.xy);
    clip(drawn.a - 0.5 * FromSide * (1 - saturate(v.Matter.w)) + 0.004);
    // (its edge is soft: the colour without the nothing beside it)
    float3 picture = Linear(drawn.rgb / max(drawn.a, 0.01)) * lerp(1, v.Colour.rgb, FromSide);
    float4 wide = tex2D(GrainS, w / 97), close = tex2D(GrainS, w / 23), fine = tex2D(GrainS, w / 9);

    // the ground: its picture, with blades or grains; what has a colour of its own, in place of it
    float3 ground = picture * (0.80 + 0.40 * fine.r) * (0.90 + 0.2 * close.r);
    float blades = tex2D(GrainS, float2(w.x / 11 + close.r * 0.05, w.y / 26)).r, tips = tex2D(GrainS, float2(w.x / 5.3, w.y / 9.7)).r;
    float3 grass = picture * (0.60 + 0.42 * blades + 0.52 * tips * tips + 0.16 * wide.r);
    grass = lerp(grass, grass * float3(1.18, 1.12, 0.72), saturate(wide.r * 2 - 0.9));
    float3 c = lerp(ground, grass, v.Matter.x);
    float2 lean = (fine.gb - 0.5) * (0.5 + v.Matter.x * 0.6);

    // a cliff: its layers, the cracks across them, seen from whichever side it shows
    float side = abs(n.x) / (abs(n.x) + abs(n.z) + 0.001);
    float along = lerp(w.x, w.y, step(0.5, side));
    float4 stone = tex2D(GrainS, float2(along / 67, y / 52)), chips = tex2D(GrainS, float2(along / 31, y / 19 + 0.3));
    float layer = frac((y + stone.r * 10 + wide.r * 5) / 7.4);
    float ledge = smoothstep(0, 0.22, layer) * (1 - 0.30 * smoothstep(0.5, 0.9, layer)) * (1 - 0.8 * smoothstep(0.88, 1, layer));
    ledge = lerp(ledge, 0.86, max(smoothstep(0.74, 0.92, n.y), 0.72 * v.Matter.y) * (1 - FromSide));      // (where it is flat its layers do not show)
    float3 rock = v.Colour.rgb * (0.50 + 0.58 * ledge) * (0.66 + 0.68 * chips.r) * (0.80 + 0.34 * fine.r);
    float steep = max(v.Matter.y, v.Sun.w * smoothstep(0.86, 0.70, n.y + (close.r - 0.5) * 0.12));
    c = lerp(c, rock * lerp(1, 1.25, smoothstep(0.60, 0.84, n.y)), steep);

    // leaves: small cells, their tips in the light
    float4 leaf = tex2D(GrainS, float2(w.x + y * 0.55, w.y - y * 0.8) / 31);
    float3 leaves = lerp(v.Colour.rgb, picture * 1.5, FromSide) * (0.50 + 0.95 * leaf.a * (0.55 + 0.45 * close.r));
    if (weather)
    {
        // the season: blossom, or gold and red leaves, each tree its own; the grass turns too
        float patchy = tex2Dlod(GrainS, float4(w / 210, 0, 0)).r, green = Green(lerp(v.Colour.rgb, picture, FromSide)), cell = 0.50 + 0.95 * leaf.a * (0.55 + 0.45 * close.r);
        float3 turned = lerp(lerp(float3(0.56, 0.085, 0.022), float3(0.74, 0.27, 0.03), smoothstep(0.30, 0.50, patchy)), float3(0.74, 0.50, 0.07), smoothstep(0.50, 0.68, patchy + (leaf.r - 0.5) * 0.3));
        leaves = lerp(leaves, turned * cell, Season.y * green * 0.92);
        leaves = lerp(leaves, float3(0.92, 0.40, 0.56) * (0.45 + 0.75 * leaf.a * (0.6 + 0.4 * close.r)), Season.x * green * 0.90 * smoothstep(0.46, 0.60, patchy + (leaf.r - 0.5) * 0.25) * smoothstep(0.05, 0.40, leaf.a + close.r * 0.2));
        float turf = Green(picture) * (1 - saturate(v.Matter.w));
        c = lerp(c, dot(c, float3(0.35, 0.55, 0.1)) * lerp(float3(1.45, 1.02, 0.34), float3(1.50, 0.80, 0.30), close.r), Season.y * turf * (0.45 + 0.35 * wide.r));
        c = lerp(c, c * float3(0.88, 1.12, 0.72), Season.x * turf * 0.6);
        // (small flowers in the grass)
        c = lerp(c, lerp(float3(0.95, 0.85, 0.30), float3(0.95, 0.90, 0.95), step(0.5, close.r)), Season.x * turf * step(0.93, fine.a) * step(0.56, wide.r) * step(0.7, n.y));
    }
    c = lerp(c, leaves, v.Matter.z);
    float own = v.Matter.w - v.Matter.y - v.Matter.z;
    c = lerp(c, v.Colour.rgb * (0.86 + 0.28 * fine.r), saturate(own));

    float3 bump = float3(lean.x, -lean.y * upright, lean.y * (1 - upright));
    // what the picture draws lighter stands out of it: its stones have a form
    [branch] if (FromSide > 0.5)
    {
        float2 one = 0.7 / PictureSize;
        float2 rise = float2(PictureLight(v.Point.xy - float2(one.x, 0)) - PictureLight(v.Point.xy + float2(one.x, 0)), PictureLight(v.Point.xy + float2(0, one.y)) - PictureLight(v.Point.xy - float2(0, one.y)));
        bump += (1 - saturate(v.Matter.w)) * 2.4 * lerp(float3(rise.x, 0, -rise.y), float3(rise.x * abs(n.z), rise.y, -rise.x * n.x), upright);
    }
    bump = lerp(bump, float3((chips.g - 0.5) * (1 - side), (0.5 - chips.b) * 0.8 + (ledge - 0.6) * 0.5, (chips.g - 0.5) * side) * 1.1, steep);
    bump = lerp(bump, float3(leaf.g - 0.5, 0.12, leaf.b - 0.5) * 1.8, v.Matter.z);
    float pool = 0, lies = 0;
    if (weather)
    {
        // snow lies on what looks up to the sky; what burns melts it
        float open = (1 - v.Point.w) * step(v.Colour.w, 0.5) * smoothstep(0.35, 0.75, v.Normal.w) * (1 - smoothstep(2.6, 4.0, picture.r / max(picture.g, 0.02)) * (1 - saturate(v.Matter.w)));
        lies = open * Season.z * smoothstep(0.22, 0.62, n.y + (close.r - 0.5) * 0.35 + v.Matter.z * (leaf.a - 0.45) * 0.5);
        lies = smoothstep(0.30, 0.62, lies * (1.02 - 0.16 * v.Sun.w * (1 - v.Matter.x)) - 0.26 * (1 - Season.z * 0.55) * (close.r + fine.r * 0.5)
            - 0.34 * smoothstep(0.58, 0.72, wide.r * 0.6 + close.r * 0.4) * v.Sun.w * smoothstep(0.35, 0.65, fine.r));      // (here and there the ground comes through)
        c = lerp(c, float3(0.62, 0.71, 0.84) * (0.74 + 0.20 * fine.r + 0.26 * wide.r), lies);
        bump = lerp(bump, float3(close.g - 0.5, 0, close.b - 0.5) * 0.7, lies * 0.85);
        // what is wet is darker; the water stands in the hollows of the ground
        float flatly = smoothstep(0.90, 0.985, n.y) * (1 - saturate(v.Matter.w)) * (1 - FromSide) * open * (1 - lies);
        pool = flatly * smoothstep(0.645, 0.71, tex2Dlod(GrainS, float4(w / 196, 0, 0)).r + (close.r - 0.5) * 0.06 - (1 - Season.w) * 0.14) * saturate(Season.w * 1.6);
        c *= 1 - 0.36 * Season.w * open * (1 - lies);
        bump *= 1 - 0.95 * pool;
    }
    n = normalize(n + bump * (1 - saturate(own) * 0.8));

    float sun = Lit(v.Sun.xyz) * Clouds(w);
    float through = v.Matter.z * 0.30 + v.Matter.x * 0.10;
    float front = saturate(dot(n, ToSun) * (1 - through) + through);
    float sky = v.Normal.w;
    float3 light = SunColour * front * sun + lerp(EarthColour, SkyColour, n.y * 0.5 + 0.5) * sky * (0.55 + 0.45 * sky);
    light += LampLight(v.World.xyz, n, 0.25) * (0.4 + 0.6 * sky);
    float3 toEye = normalize(Eye - v.World.xyz), middle = normalize(toEye + ToSun);
    float gloss = pow(saturate(dot(n, middle)), 26) * (v.Point.z * 0.8 + 0.05 + v.Matter.z * 0.05);
    c = c * light + SunColour * gloss * sun;
    if (weather)
    {
        c += (SkyColour + SunColour * 0.4 * sun) * Season.w * (1 - lies) * (1 - v.Point.w) * pow(saturate(dot(n, middle)), 14) * 0.16;
        // a puddle mirrors what stands by it, and the sky; the drops make rings on it
        [branch] if (pool > 0.01)
        {
            float2 at = w / 13, cellOf = floor(at), off = frac(at) - 0.5;
            float one = frac(sin(dot(cellOf, float2(12.99, 78.23))) * 4375.85), t = frac(Time * 1.1 + one), d = length(off + (float2(one, frac(one * 7.3)) - 0.5) * 0.4) * 2.6;
            float ring = smoothstep(0.16, 0, abs(d - t)) * (1 - t) * Fall.x;
            float4 here = float4(v.World.xyz, 1);
            float3 seen = float3(dot(here, AcrossView), dot(here, UpView), dot(here, DeepView));
            float4 mirror = tex2Dlod(MirrorS, float4(seen.xy / seen.z * float2(0.5, -0.5) + 0.5 + off * ring * 0.016 + (close.gb - 0.5) * 0.006, 0, 0));
            float3 above = lerp(lerp(HazeColour, SkyColour, 0.45) * 0.62, mirror.rgb * 1.15, mirror.a);
            c = lerp(c, c * 0.30 + above * 0.60 + SkyColour * ring * 0.45, pool * 0.90);
        }
    }
    // what falls: white streaks going down
    float fallen = tex2D(GrainS, float2(w.x / 13, (y - w.y * 0.5) / 60 + Time * 1.3)).r;
    c = lerp(c, lerp(float3(0.05, 0.22, 0.62), float3(0.75, 0.92, 1.1), smoothstep(0.42, 0.72, fallen)) * (light * 0.5 + 0.2), saturate(v.Colour.w) * step(v.Colour.w, 1.5));
    // the front of deep water: darker as it goes down, with the light that plays in it; what burns shines by itself
    [branch] if (v.Colour.w > 3)
    {
        float look = saturate(0.5 + toEye.y * 0.9 + (w.x * 0.9 - w.y) * 0.012), streak = smoothstep(0.55, 0.62, frac((w.x - w.y * 0.55) / 17)) * smoothstep(0.80, 0.72, frac((w.x - w.y * 0.55) / 17));
        float3 day = v.Colour.rgb * light * 0.7 + SkyColour * (0.10 + 0.34 * look) + SunColour * streak * 0.10;
        c = lerp(day, float3(1.75, 0.98, 0.36) * (0.75 + 0.35 * close.r), smoothstep(0.35, 0.9, Night) * 0.92);
        c = lerp(v.Colour.rgb * (1.3 + 0.9 * look), c, Outdoors);       // (from inside: the day)
    }
    else [branch] if (v.Colour.w > 1.5)
    {
        float hot = smoothstep(1.2, 1.9, picture.r / max(picture.b, 0.02)), down = saturate((WaterAt - y) / 46);
        float rays = tex2Dlod(GrainS, float4(w.x / 90 + y / 240 + Time * 0.02, 0.3 + Time * 0.011, 0, 0)).r, web = tex2Dlod(GrainS, float4(w.x / 41 + Time * 0.03, -w.y / 33 - Time * 0.05, 0, 0)).r;
        float3 wet = picture * (light * 0.55 + 0.10) * (1.25 - 0.95 * down) * (0.65 + 0.8 * rays * rays + 0.35 * web) + SunColour * 0.34 * smoothstep(1.6, 0.2, WaterAt - y);
        float flow = tex2Dlod(GrainS, float4(w.x / 47 + Time * 0.02, -w.y / 29 + Time * 0.045, 0, 0)).r * 0.6 + web * 0.4;
        c = lerp(wet, picture * (0.5 + 3.4 * flow * flow) * (1.25 - 0.6 * down), hot);
    }
    // (what is dark inside: at night, a fire burns deep in it)
    c = lerp(c, v.Colour.rgb * 0.2 + lerp(float3(0.75, 0.20, 0.035), float3(1.7, 0.72, 0.20), saturate(1 - y / 9)) * (smoothstep(0.45, 0.95, Night) * Outdoors * saturate(1.15 - y / 16)), v.Point.w);
    c = Haze(c * PlaceLight, v.World.w);
    if (weather) c = Fog(c, w, v.World.w, 1);
    return float4(c, v.World.w);
}
float4 WorldPS(WorldOut v) : COLOR0 { return WorldLit(v, false); }
float4 WorldWeatherPS(WorldOut v) : COLOR0 { return WorldLit(v, true); }

// What the water mirrors: the same with a plain light.
float4 MirrorPS(WorldOut v) : COLOR0
{
    clip(v.World.y - Cut);
    float3 n = normalize(v.Normal.xyz);
    float own = saturate(v.Matter.w);
    float3 c = lerp(Linear(tex2D(PictureS, v.Point.xy).rgb), v.Colour.rgb, own);
    c *= 0.7 + 0.6 * tex2D(GrainS, (v.World.xz + v.World.y) / 21).r;
    return float4(c * (SunColour * saturate(dot(n, ToSun)) + SkyColour * v.Normal.w) * (1 - v.Point.w), 1);
}

struct DepthOut { float4 Position : SV_POSITION; float2 Depth : TEXCOORD0; float2 Point : TEXCOORD1; float2 Map : TEXCOORD2; };
DepthOut DepthVS(WorldIn v)
{
    DepthOut o;
    o.Position = mul(float4(v.At + float3(Place.x, 0, Place.y), 1), SunView);
    o.Depth = o.Position.zw;
    o.Point = 0;
    o.Map = 0;
    return o;
}
float4 DepthPS(DepthOut v) : COLOR0 { return float4(v.Depth.x, 0, 0, 1); }

// ---- who stands in it: a picture upright at its foot, always turned to the eye; as deep in the world as its foot is

struct CardIn { float3 Foot : POSITION0; float2 Point : TEXCOORD0; float4 Corner : TEXCOORD1; };   // Corner: how far right and up, how deep its foot is under its line, 1: fire, 2: it lies
struct CardOut
{
    float4 Position : SV_POSITION;
    float2 Point : TEXCOORD0;
    float4 World : TEXCOORD1;
    float4 Sun : TEXCOORD2;        // w: fire
};
float Raised(float y) { return max(y - 10, 0) * (1 - FromSide); }      // (over the land, where that is high)
CardOut CardVS(CardIn v)
{
    CardOut o;
    float lies = v.Corner.w > 1.5, high = v.Foot.y * FromSide, low = v.Foot.y * (1 - FromSide) * step(v.Foot.y, 5);       // (low: in a doorway, under its roof)
    v.Foot.y = Raised(v.Foot.y);
    float3 flat_ = v.Foot + float3(v.Corner.x, 0.9, -v.Corner.y), stands = v.Foot + float3(v.Corner.x, 0.1, 0) + EyeUp * v.Corner.y;
    float4 at = mul(float4(lerp(stands, flat_, lies), 1), View);
    float3 real = v.Foot + float3(v.Corner.x, max(v.Corner.y, 0) * (0.92 - 0.55 * low), 1 + v.Corner.z);
    float4 deep = mul(float4(real, 1), View);
    at.z = lerp(deep.z / deep.w * at.w, at.z, lies);
    // (from the side it stands where it is, before all but what it is behind of)
    float3 beside = v.Foot + float3(v.Corner.x, high + v.Corner.y, 0);      // (behind, v.Foot.z is less than 0)
    real = lerp(real, beside + float3(0, 0, 1), FromSide);
    float4 before = mul(float4(beside, 1), View), nearer = mul(float4(beside.xy, lerp(7, beside.z, step(v.Foot.z, -18)), 1), View);
    before.z = nearer.z / nearer.w * before.w;
    o.Position = lerp(at, before, FromSide);
    o.Point = v.Point;
    o.World = float4(real, length(real - Eye));
    float4 s = mul(float4(real + float3(0, 0.5, 1.5), 1), SunView);
    o.Sun = float4(s.xy * float2(0.5, -0.5) + 0.5, s.z, v.Corner.w > 0.5 && v.Corner.w < 1.5);
    return o;
}
// (in the water he stands on his head, as tall as the eye sees him)
CardOut CardMirrorVS(CardIn v)
{
    CardOut o = CardVS(v);
    o.World.y = max(v.Corner.y, 0) * 1.3;
    o.Position = mul(float4(v.Foot.x + v.Corner.x, lerp(o.World.y, v.Foot.y + v.Corner.y, FromSide), v.Foot.z + v.Corner.z, 1), View);
    return o;
}
float SheetAt(float2 p) { return tex2Dlod(SheetS, float4(p / PictureSize, 0, 0)).a; }
float SheetLight(float2 p) { return dot(tex2Dlod(SheetS, float4(p / PictureSize, 0, 0)).rgb, float3(0.3, 0.55, 0.15)); }
float4 CardPS(CardOut v) : COLOR0
{
    float4 c = tex2Dlod(SheetS, float4(v.Point / PictureSize, 0, 0));
    clip(c.a - 0.5);
    // flat as its picture is, it turns away toward its outline: that is felt for round this point
    float2 away = 0;
    [unroll] for (int i = 0; i < 8; i++)
    {
        float2 way;
        sincos(i * 0.7853982, way.y, way.x);
        away += way * (2 - SheetAt(v.Point + way * 2) - SheetAt(v.Point + way * 4.5));
    }
    float2 folds = float2(SheetLight(v.Point + float2(0.8, 0)) - SheetLight(v.Point - float2(0.8, 0)), SheetLight(v.Point + float2(0, 0.8)) - SheetLight(v.Point - float2(0, 0.8)));
    float3 n = normalize(float3(away.x * 0.30 - folds.x * 0.4, 0.5 - away.y * 0.24 + folds.y * 0.4, 0.85));
    float3 own = Linear(c.rgb);
    float sun = Lit(v.Sun.xyz) * Clouds(v.World.xz - Place + World0);
    float3 light = SunColour * (0.30 + 0.78 * saturate(dot(n, ToSun))) * sun + lerp(EarthColour, SkyColour, n.y * 0.5 + 0.5) * 1.15 + LampLight(v.World.xyz, n, 0.35);
    float3 lit = Fog(own * light, v.World.xz - Place + World0, v.World.w, 0.45);
    return float4(lerp(lit, own * 2.6, v.Sun.w), v.World.w);
}
float4 CardMirrorPS(CardOut v) : COLOR0
{
    float4 c = tex2Dlod(SheetS, float4(v.Point / PictureSize, 0, 0));
    clip(c.a - 0.5);
    return float4(Linear(c.rgb) * (SunColour * 0.6 + SkyColour), 1);
}
DepthOut CardDepthVS(CardIn v)
{
    DepthOut o;
    float lies = v.Corner.w > 0.5;      // (fire throws no shadow, nor does what lies)
    o.Position = mul(float4(v.Foot.x + v.Corner.x, lerp(max(v.Corner.y, 0) * 0.92 + Raised(v.Foot.y), v.Foot.y + v.Corner.y, FromSide) - lies * 400, v.Foot.z + v.Corner.z, 1), SunView);
    o.Depth = o.Position.zw;
    o.Point = v.Point;
    o.Map = o.Position.xy / o.Position.w * float2(0.5, -0.5) + 0.5;
    return o;
}
// (over the shadows of what never moves, made once: what is nearer to the sun stays)
float4 CardDepthPS(DepthOut v) : COLOR0
{
    clip(SheetAt(v.Point) - 0.5);
    return float4(min(v.Depth.x, tex2Dlod(ShadowS, float4(v.Map, 0, 0)).r), 0, 0, 1);
}

// ---- the water

struct WaterOut { float4 Position : SV_POSITION; float4 World : TEXCOORD0; float4 Screen : TEXCOORD1; float3 Sun : TEXCOORD2; };
WaterOut WaterVS(WorldIn v)
{
    WaterOut o;
    float3 p = v.At + float3(Place.x, 0, Place.y);
    o.Position = mul(float4(p, 1), View);
    o.World = float4(p, v.Look.y);
    o.Screen = o.Position;
    float4 s = mul(float4(p, 1), SunView);
    o.Sun = float3(s.xy * float2(0.5, -0.5) + 0.5, s.z);
    return o;
}
float4 WaterPS(WaterOut v) : COLOR0
{
    float deep = saturate((v.World.w - 0.5) * 2.6);
    clip(v.World.w - 0.49);
    float2 w = v.World.xz - Place + World0;
    float4 a = tex2Dlod(GrainS, float4((w + Time * float2(3.5, 2)) / 118, 0, 2.6)), b = tex2Dlod(GrainS, float4((w * float2(1, 1.3) - Time * float2(2.6, -3.1)) / 79, 0, 2.3));
    float2 wave = (a.gb + b.gb - 1) * 1.5;
    float3 n = normalize(float3(wave.x * 0.9, 1, wave.y * 0.9)), toEye = normalize(Eye - v.World.xyz);
    float2 at = v.Screen.xy / v.Screen.w * float2(0.5, -0.5) + 0.5;
    float4 mirror = tex2Dlod(MirrorS, float4(at + wave * float2(0.010, 0.018) + 0.5 / Screen, 0, 0));
    float slant = pow(1 - saturate(dot(n, toEye)), 3);
    float sun = Lit(v.Sun) * Clouds(w);
    float3 colour = lerp(float3(0.10, 0.46, 0.66), float3(0.022, 0.16, 0.50), deep) * (SunColour * (0.25 + 0.42 * sun) + SkyColour * 0.55);
    colour *= 0.82 + 0.5 * a.r * b.r * 2;
    float3 above = lerp(SkyColour * float3(0.55, 0.8, 1.05), mirror.rgb, mirror.a);
    colour = lerp(colour, above, (0.10 + 0.62 * slant) + mirror.a * 0.24);
    // the light that plays on it, and its foam along the land
    float one = tex2Dlod(GrainS, float4((w * float2(1, 1.5) + Time * float2(2.1, 1.1)) / 330, 0, 1.5)).r, two = tex2Dlod(GrainS, float4((w * float2(1, 1.5) * 1.17 + 40 - Time * float2(1.6, -1.3)) / 330, 0, 1.5)).r;
    float web = 1 - smoothstep(0.015, 0.075, abs(one - two)), patch = smoothstep(0.42, 0.72, tex2Dlod(GrainS, float4((w - Time * float2(3, -1.4)) / 620, 0, 3)).r);
    colour += SunColour * web * (0.05 + 0.20 * patch) * (0.35 + 0.65 * sun) * smoothstep(0.1, 0.6, deep);
    float edge = deep * 7 - 0.5 - sin(Time * 1.3 + a.r * 9) * 0.25;
    float foam = (1 - smoothstep(0.10, 0.34, abs(edge - 0.35 - b.r * 0.5))) * 0.55 + (1 - smoothstep(0, 0.30, edge)) * 0.5;
    colour = lerp(colour, (SunColour * (0.35 + 0.4 * sun) + SkyColour) * 0.78, saturate(foam));
    float cover = saturate(0.45 + deep * 1.4 + foam);
    colour = lerp(colour, lerp(HazeColour, SkyColour, 0.5) * 0.9, step(0.60, tex2Dlod(GrainS, float4((w * 2.3 + floor(Time * 9) * 37) / 97, 0, 0)).a) * Fall.x * 0.30);      // (the drops on it)
    return float4(Fog(Haze(colour * PlaceLight + LampLight(v.World.xyz, n, 0.3) * 0.12, length(v.World.xyz - Eye)), w, length(v.World.xyz - Eye), 1) * cover, cover);
}

// ---- the finished picture

float2 Texel, Way;
texture Soft;
sampler SoftS = sampler_state { Texture = <Soft>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
texture Glow;
sampler GlowS = sampler_state { Texture = <Glow>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };

struct FlatOut { float4 Position : SV_POSITION; float2 Point : TEXCOORD0; };
FlatOut FlatVS(float4 at : POSITION0, float2 p : TEXCOORD0) { FlatOut o; o.Position = at; o.Point = p; return o; }

float4 CopyPS(FlatOut v) : COLOR0 { return float4(tex2Dlod(ShadowS, float4(v.Point, 0, 0)).r, 0, 0, 1); }
// What is far behind, by day and at night.
texture FarAtNight;
sampler FarAtNightS = sampler_state { Texture = <FarAtNight>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
float Evening;
float3 FarLight;
float4 FarPS(FlatOut v) : COLOR0
{
    float3 c = lerp(tex2D(PictureS, v.Point).rgb * FarLight, tex2D(FarAtNightS, v.Point).rgb, smoothstep(0.1, 0.9, Evening));
    c = Linear(c) * 1.25;
    float bank = tex2Dlod(GrainS, float4(v.Point * float2(0.9, 0.5) + Time * float2(0.006, 0.001), 0, 0)).r;
    c = lerp(c, HazeColour * (0.62 + 0.55 * bank) * lerp(1, dot(c, 0.4) + 0.5, 0.4), Fall.w * 0.86);
    return float4(c, Focus + FocusRange * 1.35);
}
float4 BlurPS(FlatOut v) : COLOR0
{
    float4 c = tex2D(PictureS, v.Point) * 0.227;
    c += (tex2D(PictureS, v.Point + Way * Texel * 1.385) + tex2D(PictureS, v.Point - Way * Texel * 1.385)) * 0.3162;
    c += (tex2D(PictureS, v.Point + Way * Texel * 3.231) + tex2D(PictureS, v.Point - Way * Texel * 3.231)) * 0.0703;
    return c;
}
float4 BrightPS(FlatOut v) : COLOR0
{
    float3 c = tex2D(PictureS, v.Point).rgb;
    float most = max(c.r, max(c.g, c.b));
    return float4(c * saturate((most - 0.85) * 1.4) / (1 + most * 0.25), 1);
}
// Light as a film takes it: a soft shoulder, the shades kept.
float3 Film(float3 c) { c *= 1.18; return c * (1 + c * 0.16) / (c + 0.72) * 1.02; }
// What falls between the eye and the land: three curtains of it, those behind something not seen.
float One(float2 c) { return frac(sin(dot(c, float2(12.99, 78.23))) * 4375.85); }
float3 Falling(float3 k, float2 p, float far)
{
    float rain = 0, snow = 0;
    [unroll] for (int i = 0; i < 3; i++)
    {
        float size = 1 + i * 0.65, there = step(Focus * (0.30 + 0.24 * i), far);
        float2 r = float2((p.x + p.y * 0.10) * 30 * size, p.y * lerp(7.5, 4.6, FromSide) * size);
        float row = floor(r.x);
        r.y += One(float2(row, i)) * 7 - FallAt * (3 + i);
        float line_ = floor(r.y), had = One(float2(row + i * 31, line_ - floor(line_ / 64) * 64));
        float2 f = float2(frac(r.x) - 0.5 - (frac(had * 13.7) - 0.5) * 0.7, frac(r.y));
        rain += there * step(had, 0.30 + 0.45 * Fall.x) * smoothstep(0.085, 0.01, abs(f.x)) * smoothstep(0.02, 0.5, f.y) * smoothstep(0.98, 0.84, f.y) * (0.34 - 0.07 * i);
        float2 s = p * 9.5 * size;
        s += float2(sin(Time * 0.55 + i * 2.1 + p.y * 3.1) * 0.45, -FallAt * 0.25 * (2 + i));
        float2 cell = floor(s), q = frac(s);
        float seed = One(float2(cell.x + i * 31, cell.y - floor(cell.y / 16) * 16));
        float2 mid = 0.25 + 0.5 * float2(seed, frac(seed * 9.7));
        snow += there * step(frac(seed * 5.3), 0.35 + 0.55 * Fall.y) * smoothstep(0.17 - 0.03 * i, 0.02, length(q - mid)) * (0.95 - 0.18 * i);
    }
    float3 light = SkyColour * 0.9 + SunColour * 0.30 + 0.05;
    return lerp(lerp(k, light * 1.15, saturate(rain * Fall.x)), light * 1.35, saturate(snow * Fall.y));
}
float4 Finished(FlatOut v, bool weather)
{
    float4 c = tex2Dlod(PictureS, float4(v.Point, 0, 0));
    float away = saturate((abs(c.a - Focus) - FocusRange) / (FocusRange * 1.7));
    float3 k = lerp(c.rgb, tex2D(SoftS, v.Point).rgb, away * away * 0.95);
    k += tex2D(GlowS, v.Point).rgb * 0.50;
    if (weather) k = Falling(k, (v.Point - float2(0.5, 0)) * float2(Aspect, 1), c.a);
    k = pow(saturate(Film(k)), 1 / 2.05);
    float grey = dot(k, float3(0.3, 0.55, 0.15));
    k = lerp(grey, k, 1.18 - 0.42 * Night * Outdoors * saturate(1.3 - k.r / max(k.b, 0.02)));
    k = lerp(k, k * k * (3 - 2 * k), 0.42);
    float2 o = (v.Point - 0.5) * float2(Aspect, 1);
    k *= 1 - dot(o, o) * 0.30;
    k = lerp(k, grey * float3(1.1, 0.22, 0.14), Red);
    return float4(k * Fade, 1);
}
float4 FinalPS(FlatOut v) : COLOR0 { return Finished(v, false); }
float4 FinalWeatherPS(FlatOut v) : COLOR0 { return Finished(v, true); }

// The finished picture's stairs: where a light meets a dark, the picture goes a little along their edge.
float Light(float2 p) { return dot(tex2Dlod(PictureS, float4(p, 0, 0)).rgb, float3(0.3, 0.6, 0.1)); }
float4 SmoothPS(FlatOut v) : COLOR0
{
    float3 c = tex2Dlod(PictureS, float4(v.Point, 0, 0)).rgb;
    float a = Light(v.Point + Texel * float2(-0.75, -0.75)), b = Light(v.Point + Texel * float2(0.75, -0.75)), d = Light(v.Point + Texel * float2(-0.75, 0.75)), e = Light(v.Point + Texel * float2(0.75, 0.75));
    float2 up = float2(b + e - a - d, d + e - a - b);
    float much = length(up);
    float2 along = float2(-up.y, up.x) / max(much, 0.001) * Texel;
    float3 soft = (tex2Dlod(PictureS, float4(v.Point + along * 0.6, 0, 0)).rgb + tex2Dlod(PictureS, float4(v.Point - along * 0.6, 0, 0)).rgb) * 0.3
                + (tex2Dlod(PictureS, float4(v.Point + along * 1.7, 0, 0)).rgb + tex2Dlod(PictureS, float4(v.Point - along * 1.7, 0, 0)).rgb) * 0.2;
    return float4(lerp(c, soft, smoothstep(0.08, 0.22, much)), 1);
}

#define PASS(name, vs, ps) technique name { pass P0 { VertexShader = compile VS_SHADERMODEL vs(); PixelShader = compile PS_SHADERMODEL ps(); } }
PASS(World, WorldVS, WorldPS)
PASS(WorldWeather, WorldVS, WorldWeatherPS)
PASS(WorldMirror, WorldVS, MirrorPS)
PASS(WorldDepth, DepthVS, DepthPS)
PASS(Cards, CardVS, CardPS)
PASS(CardsMirror, CardMirrorVS, CardMirrorPS)
PASS(CardsDepth, CardDepthVS, CardDepthPS)
PASS(Water, WaterVS, WaterPS)
PASS(CopyShadows, FlatVS, CopyPS)
PASS(Far, FlatVS, FarPS)
PASS(Blur, FlatVS, BlurPS)
PASS(Bright, FlatVS, BrightPS)
PASS(Final, FlatVS, FinalPS)
PASS(FinalWeather, FlatVS, FinalWeatherPS)
PASS(Smooth, FlatVS, SmoothPS)
