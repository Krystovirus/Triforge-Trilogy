using System;

namespace Triforge.Host;

// One repeating cloud field in world coordinates, shared by both cartridge maps.
// Pixels use MonoGame's packed ABGR order.
internal static class AtlasSky
{
    static readonly uint[] clouds = Bake();

    internal static int Seed(int x, int y)
    {
        uint n = unchecked((uint)x * 374761393u + (uint)y * 668265263u);
        n = unchecked((n ^ n >> 13) * 1274126177u);
        return (int)((n ^ n >> 16) & 0x7fffffff);
    }

    static float Noise(int x, int y, int step)
    {
        int mask = 256 / step - 1;
        float At(int i, int j) => (Seed(i & mask, j & mask) & 255) / 255f;
        int a = x / step, b = y / step;
        float u = (x % step) / (float)step, v = (y % step) / (float)step;
        u *= u * (3 - 2 * u);
        v *= v * (3 - 2 * v);
        return (At(a,b)*(1-u)+At(a+1,b)*u)*(1-v) + (At(a,b+1)*(1-u)+At(a+1,b+1)*u)*v;
    }

    static uint[] Bake()
    {
        var pixels = new uint[256 * 256];
        for (int y=0;y<256;y++)
        for (int x=0;x<256;x++)
        {
            float n = Noise(x,y,32)*0.43f + Noise(x,y,16)*0.29f + Noise(x,y,8)*0.18f + Noise(x,y,4)*0.1f;
            int k = (int)(Math.Clamp(1.45f-2.2f*n,0,1)*90);
            pixels[y*256+x] = 0xff000000u | (uint)(255-k/3)<<16 | (uint)(253-k*3/4)<<8 | (uint)(250-k);
        }
        return pixels;
    }

    internal static uint Cloud(int x,int y) => clouds[(y & 255)*256+(x & 255)];

    internal static uint Mix(uint a,uint b,int amount)
    {
        uint t=(uint)Math.Clamp(amount,0,256);
        uint rb = ((a & 0xff00ff)*(256-t)+(b & 0xff00ff)*t) >> 8;
        uint g = ((a & 0xff00)*(256-t)+(b & 0xff00)*t) >> 8;
        return 0xff000000 | (rb & 0xff00ff) | (g & 0xff00);
    }

    // Clear in the morning, wet at dusk, lantern light at night. 12 minutes per day.
    internal static (float Night, float Rain) Weather(long tick)
    {
        float phase = (tick % 43200) / 43200f;
        float night = Math.Clamp(0.5f - 1.7f * MathF.Cos((phase - 0.21f)*MathF.Tau), 0, 1);
        float rain = Math.Clamp(1.6f - 9 * Math.Abs(phase-0.60f),0,1);
        return (night,rain);
    }
}
