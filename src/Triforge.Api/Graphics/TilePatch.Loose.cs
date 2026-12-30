using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>What Link can do with a thing that lies in a <see cref="TilePatch"/> (<see cref="TilePatch.SetLoose"/>).</summary>
public enum LooseKind
{
    /// <summary>Tall grass: the sword cuts it.</summary>
    Grass,
    /// <summary>A bush: the sword cuts it, Link lifts it and runs through it.</summary>
    Bush,
    /// <summary>A bush of the Dark World: as <see cref="Bush"/>.</summary>
    DarkBush,
    /// <summary>A small rock: lifted with the Power Glove.</summary>
    Rock,
    /// <summary>A dark small rock: lifted with the Titan's Mitt.</summary>
    DarkRock,
    /// <summary>A pot or a skull: Link lifts it, the hammer breaks it.</summary>
    Pot,
    /// <summary>A sign: Link lifts it.</summary>
    Sign,
    /// <summary>A big rock (4 x 4 tiles): lifted with the Power Glove.</summary>
    BigRock,
    /// <summary>A dark big rock (4 x 4 tiles): lifted with the Titan's Mitt.</summary>
    DarkBigRock,
    /// <summary>A pile of rocks (4 x 4 tiles): Link runs into it with the Pegasus Boots.</summary>
    RockPile,
    /// <summary>A peg: the hammer drives it into the ground.</summary>
    Peg,
    /// <summary>Ground the shovel digs.</summary>
    Soil,
}

// The bushes, the pots, the rocks... in it.
public sealed partial class TilePatch
{
    /// <summary>One of them: its first tile in the patch, what is left when it is gone, what it hides.</summary>
    internal sealed record Loose(int X, int Y, LooseKind Kind, TilePatch Under, RoomSecretKind Hides = RoomSecretKind.Nothing)
    {
        public int Size => SizeOf(Kind);
    }

    private readonly Dictionary<(int X, int Y), Loose> _loose = new();

    internal static int SizeOf(LooseKind kind) => kind is LooseKind.BigRock or LooseKind.DarkBigRock or LooseKind.RockPile ? 4 : 2;

    /// <summary>
    /// Tiles of it are a thing that Link can cut, lift and throw, break or dig. The bushes, tall grass, rocks, signs, pots and pegs of the areas and the
    /// rooms it was cut from are that already (<see cref="OfArea"/>, <see cref="OfRoom"/>, <see cref="Lay"/>): this is for tiles laid one by one,
    /// for scenery that is none in the game, or to make it another kind.
    /// <code>
    /// // a statue's head that Link can carry, with the floor of the same room under it
    /// var patch = TilePatch.OfRoom(RoomId.Sanctuary, 20, 10, 24, 24);
    /// patch.SetLoose(4, 6, LooseKind.Pot, TilePatch.OfRoom(RoomId.Sanctuary, 30, 40, 2, 2));
    /// </code>
    /// It is back when Link comes into the place again.
    /// </summary>
    /// <param name="x">Its first tile, from the left.</param>
    /// <param name="y">Its first tile, from the top. It is 2 x 2 tiles, the big ones 4 x 4.</param>
    /// <param name="kind">What it is.</param>
    /// <param name="under">What is there when it is gone; null: the place's own ground shows.</param>
    public void SetLoose(int x, int y, LooseKind kind, TilePatch under = null)
    {
        int size = SizeOf(kind);
        if (x < 0 || y < 0 || x + size > Width || y + size > Height) throw new ArgumentOutOfRangeException(nameof(x), $"{kind}: {size} x {size} tiles inside of the patch");
        _loose[(x, y)] = new(x, y, kind, under);
    }

    /// <summary>What lies there is scenery only: the bush at that tile can't be cut nor lifted.</summary>
    public void ClearLoose(int x, int y)
    {
        if (LooseOver(x, y) is { } l) _loose.Remove((l.X, l.Y));
    }

    /// <summary>What Link can do with what lies at a tile; null: nothing.</summary>
    public LooseKind? LooseAt(int x, int y) => LooseOver(x, y)?.Kind;

    /// <summary>What comes out when the thing at a tile is cut, lifted or broken, as under a room's pots. A hole, stairs and the like can't be under it.</summary>
    public void Hide(int x, int y, RoomSecretKind secret)
    {
        if ((int)secret >= 0x80) throw new ArgumentException($"{secret}: only what comes out of a thing", nameof(secret));
        var l = LooseOver(x, y) ?? throw new ArgumentException($"nothing to hide it in at tile {x}, {y}", nameof(x));
        _loose[(l.X, l.Y)] = l with { Hides = secret };
    }

    internal IEnumerable<Loose> LooseOnes => _loose.Values;

    internal Loose LooseOver(int x, int y)
    {
        for (int b = 0; b < 4; b++)
            for (int a = 0; a < 4; a++)
                if (_loose.TryGetValue((x - a, y - b), out var l) && a < l.Size && b < l.Size) return l;
        return null;
    }

    // ---- The game's own, by the number of their map tile (Overworld_ToolAndTileInteraction, Overworld_HandleLiftableTiles, Overworld_SmashRockPile) ----

    private readonly Dictionary<(int X, int Y), int> _map = new();   // (the map tiles laid, for the big ones' four parts)

    private static int WordOf(int tile, int quarter) => Assets.GetAssetU16(Assets.kMap16ToMap8_idx, (tile & 0xfff) * 4 + quarter);

    private static int Does(int tile) => Assets.GetAssetU8(Assets.kMap8DataToTileAttr_idx, WordOf(tile, 0) & 0x1ff);

    private static LooseKind Big(int tile) => Does(tile) == 0x56 ? LooseKind.DarkBigRock : LooseKind.BigRock;

    private void LayLoose(int x, int y, int tile)
    {
        _map[(x, y)] = tile;
        (LooseKind Kind, int Under)? small = tile switch
        {
            0x36 => (LooseKind.Bush, 0xdc7), 0x72a => (LooseKind.DarkBush, 0xdc8), 0x37e => (LooseKind.Grass, 0xdc5),
            0x20f or 0x239 => (Does(tile) == 0x53 ? LooseKind.DarkRock : LooseKind.Rock, 0xdca), 0x101 => (LooseKind.Sign, 0xdc6), 0x21b => (LooseKind.Peg, 0xdcb),
            0x34 or 0x71 or 0x35 or 0x10d or 0x10f or 0xe1 or 0xe2 or 0xda or 0xf8 or 0x10e => (LooseKind.Soil, 0xdc9),
            _ => null,
        };
        ClearLoose(x, y);
        if (small is { } s)
        {
            var under = new TilePatch(Look, 2, 2);
            for (int q = 0; q < 4; q++) under[q & 1, q >> 1] = WordOf(s.Under, q);
            SetLoose(x, y, s.Kind, under);
            return;
        }
        foreach (var (first, second, kind) in ((int, int, LooseKind)[])[(0x36d, 0x374, Big(0x36d)), (0x23b, 0x23d, Big(0x23b)), (0x226, 0x228, LooseKind.RockPile)])
            for (int part = 0; part < 4; part++)
            {
                if (tile != (part < 2 ? first : second) + (part & 1)) continue;
                int left = x - (part & 1) * 2, top = y - (part >> 1) * 2;
                bool whole = left >= 0 && top >= 0 && left + 4 <= Width && top + 4 <= Height;
                for (int p = 0; whole && p < 4; p++)
                    whole = _map.TryGetValue((left + (p & 1) * 2, top + (p >> 1) * 2), out int other) && other == (p < 2 ? first : second) + (p & 1);
                if (!whole) return;
                var under = new TilePatch(Look, 4, 4);
                for (int p = 0; p < 4; p++)
                    for (int q = 0; q < 4; q++)
                        under[(p & 1) * 2 + (q & 1), (p >> 1) * 2 + (q >> 1)] = WordOf(0xdcd + p, q);
                SetLoose(left, top, kind, under);
                return;
            }
    }
}
