using System;

namespace Triforge.Snes;

/// <summary>
/// Port (several players in one picture): in a dark room the game's lamp is one cone of light, a layer that darkens what is around it.
/// The other players' lamps are the same layer again, placed elsewhere: at each point of the picture, the least dark of them all.
/// </summary>
public partial class Ppu
{
    /// <summary>The first layer's shift for each other lamp of this frame.</summary>
    public readonly (int X, int Y)[] moreLights = new (int, int)[8];
    public int moreLightCount;
    /// <summary>The lamp about to be drawn (-1: the first one again).</summary>
    public Action<int> lightBegins;

    private ushort[] _lightLine;

    // The second screen's line is drawn, with the first lamp: the others on it.
    private void AddLights(int y)
    {
        var first = bgBuffers[1];
        var line = _lightLine?.Length == first.Length ? _lightLine : _lightLine = new ushort[first.Length];
        var (x1, y1) = (bg1ShiftX, bg1ShiftY);
        bgBuffers[1] = line;
        try
        {
            for (int i = 0; i < moreLightCount; i++)
            {
                lightBegins?.Invoke(i);
                (bg1ShiftX, bg1ShiftY) = moreLights[i];
                ClearBackdrop(line);
                DrawBackgrounds(y, true);
                for (int x = 0; x < first.Length; x++)
                    if (line[x] != first[x] && Dark(line[x]) < Dark(first[x]))
                        first[x] = line[x];
            }
        }
        finally
        {
            bgBuffers[1] = first;
            (bg1ShiftX, bg1ShiftY) = (x1, y1);
            lightBegins?.Invoke(-1);
        }

        int Dark(ushort at)
        {
            if ((at & 0xff) == 0)
                return fixedColorR + fixedColorG + fixedColorB;   // (nothing of the layer there: the game's own dark)
            int color = cgram[at & 0xff];
            return (color & 31) + (color >> 5 & 31) + (color >> 10 & 31);
        }
    }
}
