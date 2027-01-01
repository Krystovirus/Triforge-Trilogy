using System;

namespace Triforge.Host;

/// <summary>The castle of the title goes on past the edge of the game's picture: its near wall comes toward us, and the wall behind it goes on until it is hidden.</summary>
internal static class TitleCastle
{
    /// <summary>How wide the picture is with the rest of the castle.</summary>
    public const int Wide = 544;
    private const int Old = 256, Edge = 255, Scatter = 0xFFFF;
    // Where the near wall's top, its foot and the far wall's top are at the old edge, and how they go on for each pixel.
    private const float Top = 64.8f, Rises = 0.39f, Foot = 150.7f, Falls = 0.2f, FarTop = 35, FarFalls = 0.055f, High = Foot - Top;
    // The game draws the joints between the bricks level; past the edge they turn only little by little to where they should go.
    private const float LevelBy = 11, LevelFor = 16;
    // The near wall from its top down at the old edge, as the game draws it: light edge, plain, shade, dark, shade, and then the bricks.
    private const float LightEdge = 3, Under = 11, Dark = 12, DarkEnds = 17, ShadeEnds = 20, Stones = 14.6f;
    private const float SlitEvery = 46, SlitTop = 36, SlitHigh = 13;
    // The rows of the game's own joints: each pair of courses is 8 rows high, the first of them 3.
    private const float FirstJoint = 87, PairHigh = 8, FirstHigh = 3, BrickWide = 9;

    // Where the game's own picture has each of its colors.
    private static readonly (int X, int Y) LightAt = (250, 76), PlainAt = (239, 103), ShadeAt = (254, 106), DarkAt = (230, 102), SkyAt = (233, 51), WaterAt = (241, 161);

    /// <summary>The colors it goes on with.</summary>
    public static (uint Light, uint Plain, uint Shade, uint Dark, uint Sky, uint Water) ColorsOf(uint[] own)
    {
        uint of((int X, int Y) at) => own[at.Y * Old + at.X];
        return (of(LightAt), of(PlainAt), of(ShadeAt), of(DarkAt), of(SkyAt), of(WaterAt));
    }

    /// <summary>The game's picture with the rest of the castle on its right.</summary>
    public static uint[] Widen(uint[] own, int high)
    {
        var (light, plain, shade, dark, sky, water) = ColorsOf(own);
        var stone = new Stone(light, plain, shade, dark);
        var into = new uint[Wide * high];
        for (int y = 0; y < high; y++)
            Array.Copy(own, y * Old, into, y * Wide, Old);
        for (int x = Old; x < Wide; x++)
        {
            int past = x - Edge;
            float top = Top - Rises * past, foot = Foot + Falls * past, larger = (foot - top) / High, along = High / (Rises + Falls) * MathF.Log(larger), farTop = FarTop + FarFalls * past;
            for (int y = 0; y < high; y++)
                into[y * Wide + x] = y > foot ? water : y >= top ? Near(stone, past, along, (y - top) / larger, (foot - y) / larger, larger, y) : y >= farTop ? Far(stone, past, (int)(y - farTop)) : sky;
        }
        return into;
    }

    private readonly record struct Stone(uint Light, uint Plain, uint Shade, uint Dark);

    private static uint Near(Stone stone, int past, float along, float down, float up, float larger, int y)
    {
        if (up < Stones)
            return FootStones(stone, along, up, larger);
        if (down < DarkEnds)
            return Parapet(stone, (along - 4) / 9.2f, down, 9.2f, larger);
        if (down < ShadeEnds)
            return stone.Shade;
        float slit = (along + 22) % SlitEvery, inSlit = down - SlitTop;
        if (inSlit is >= 0 and < SlitHigh)
        {
            if (slit < 2 && inSlit >= 1)
                return stone.Dark;
            if (slit < 3)
                return stone.Shade;
            if (slit > SlitEvery - 1)
                return stone.Light;
        }
        return Bricks(stone, along, RowAt(past, y), larger, past, FirstJoint);
    }

    // Which row of the old edge a joint comes from that is now at a height.
    private static float RowAt(int past, float y)
    {
        float top = Top - Rises * past, larger = 1 + (Rises + Falls) * past / High, row = Top + (y - top) / larger, level = LevelBy * (1 - MathF.Exp(-past / LevelFor));
        for (int i = 0; i < 6; i++)
        {
            float part = Math.Clamp((row - Top) / High, 0, 1), middle = Math.Clamp(Math.Min(part, 1 - part) * 5, 0, 1);
            row = Top + (y + (part * (Rises + Falls) - Rises) * level * middle - top) / larger;
        }
        return row;
    }

    private static uint Parapet(Stone stone, float tooth, float down, float every, float larger)
    {
        if (down < LightEdge)
            return stone.Light;
        // Stone teeth carry the edge; dark gaps are between their feet.
        float at = (tooth - MathF.Floor(tooth)) * every, below = down - 6.6f;
        if (tooth > -0.1f && at < 4 && below >= 0 && down < DarkEnds - 3)
        {
            float edge = Math.Max(1, 1.1f / larger);
            if (at < edge ? below >= 0.9f : below < 1.1f && at < 2.6f)
                return down < DarkEnds - 4 ? stone.Light : stone.Shade;
            if (at < 3)
                return down < Dark + 1 ? stone.Plain : stone.Shade;
            return below > 2.6f ? stone.Dark : below > 1.4f ? stone.Shade : stone.Plain;
        }
        return down < Under ? stone.Plain : down < Dark ? stone.Shade : stone.Dark;
    }

    private static uint Far(Stone stone, int past, int down)
    {
        // The game's round tower ends in a dark crease beside the wall.
        if (down >= 12)
        {
            if (past < 3)
                return past == 1 && (down + 1) % 4 != 0 ? stone.Dark : stone.Shade;
            return down < 14 || past < 8 && Chance(past / 3, down) > past / 9f ? stone.Shade : Bricks(stone, past, down + FarTop, 1, past, 47);
        }
        if (down < 2)
            return down == 0 || past > 2 ? stone.Light : stone.Plain;
        int at = (past + 3) % 6;
        if (past > 2 && down is >= 5 and < 11 && at < 3)
            return at == 0 || down == 5 && at == 1 ? down < 10 ? stone.Light : stone.Shade : down < 9 && at == 1 ? stone.Plain : down < 7 ? stone.Plain : at == 2 ? stone.Dark : stone.Shade;
        return down < 7 ? stone.Plain : down < 8 ? stone.Shade : stone.Dark;
    }

    /// <summary>Bricks like the game's: each pair of courses has a low and a high one, until the wall is nearer.</summary>
    private static uint Bricks(Stone stone, float along, float row, float larger, int past, float first)
    {
        float pairs = (row - first) / PairHigh;
        int pair = (int)MathF.Floor(pairs);
        float inPair = (pairs - pair) * PairHigh, low = FirstHigh + Math.Min(1, past / 40f);
        bool isLow = inPair < low;
        int course = pair * 2 + (isLow ? 0 : 1);
        float below = (isLow ? inPair : inPair - low) * larger, moved = along + (isLow ? 1 : 5) + (Chance(course, 3) - 0.5f) * Math.Min(past / 10f, 5);
        int column = (int)MathF.Floor(moved / BrickWide);
        float beside = (moved / BrickWide - column) * BrickWide * larger;
        // The joints are worn away here and there.
        if (below < 1)
            return past > 4 && Chance(column * 3 + (int)(beside / (3 * larger)), course) < 0.16f ? stone.Plain : stone.Shade;
        if (beside < 1)
            return Chance(column, course + 50) < 0.08f ? stone.Plain : stone.Shade;
        return stone.Plain;
    }

    // Round stones in three rows, dark between them, with a plain upper left side.
    private static uint FootStones(Stone stone, float along, float up, float larger)
    {
        const float stoneHigh = 4.75f, stoneWide = 5.2f;
        if (up > Stones - 1)
            return Chance((int)(along / 1.3f), 77) > 0.25f ? stone.Dark : stone.Shade;
        int row = (int)(up / stoneHigh);
        float moved = along + 2.4f * row + Chance(row, 8) * 2;
        int column = (int)(moved / stoneWide);
        float across = moved / stoneWide - column + (Chance(column, row + 5) - 0.5f) * 0.24f, down = 1 - (up / stoneHigh - row) + (Chance(column, row + 9) - 0.5f) * 0.24f;
        float round = MathF.Pow(Math.Abs(across - 0.5f) * 2, 3) + MathF.Pow(Math.Abs(down - 0.5f) * 2, 3);
        if (round > 0.72f)
            return stone.Dark;
        float lit = 0.5f + 0.3f * Chance(column, row + 30) - 0.22f * Math.Max(0, 1.4f - larger) * 2;
        return across + down * 0.9f < lit + 0.22f && round < 0.6f ? stone.Plain : stone.Shade;
    }

    // The same for the same place each time.
    private static float Chance(int x, int y)
    {
        uint mixed = unchecked((uint)(x * 374761393 + y * 668265263));
        mixed = unchecked((mixed ^ mixed >> 13) * 1274126177);
        return ((mixed ^ mixed >> 16) & Scatter) / (Scatter + 1f);
    }
}
