// The 3D view: what the game's picture looks like as a surface (Skin.cs): its colors and its relief.
// Texture coordinates are pixels of the ground's picture everywhere, however large the texture is that holds it.

#ifndef SKIN3D
#define SKIN3D
#include "Light3D.fxh"

// Gives a surface its colors and its relief. at: the pixel of the ground's picture it shows.
// Its alpha: 0 where the picture has a hole.
float Skin(inout Surface s, float2 at)
{
    float4 c = Pixel(at);
    s.Color = Linear(c.rgb) * c.a;
    // its picture's light and dark as relief
    float3 px = ddx(s.At), py = ddy(s.At);
    float2 ux = ddx(at), uy = ddy(at);
    float det = ux.x * uy.y - ux.y * uy.x;
    float3 t = (px * uy.y - py * ux.y) * sign(det), b = (py * ux.x - px * uy.x) * sign(det);
    t /= max(length(t), 1e-5); b /= max(length(b), 1e-5);
    float2 g = float2(Bright(at + float2(0.7, 0)) - Bright(at - float2(0.7, 0)), Bright(at + float2(0, 0.7)) - Bright(at - float2(0, 0.7)));
    s.Normal = normalize(s.Face - (t * g.x + b * g.y) * 1.5);
    return c.a;
}

// The same for a model (Models.cs), and how much it shines; look: Corner.Look. picked: it is all of the color of that pixel, and at is that pixel's middle everywhere on
// its part (no way to tell which way the picture goes); else the picture is laid on it.
void Coat(inout Surface s, float2 at, float4 look, bool picked)
{
    Surface laid = s;
    Skin(laid, at);
    s.Color = Linear(tex2Dlod(PictureS, float4((floor(at) + 0.5) / PictureSize, 0, 0)).rgb);
    s.Rough = Is(look, METAL) || Is(look, GOLD) ? 0.35 : Is(look, CLAY) || Is(look, GLASS) ? 0.45 : 0.9;
    if (!picked) s = laid;
}

#endif
