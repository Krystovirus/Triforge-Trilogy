using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Triforge.ZeldaGame;

/// <summary>
/// A short number for a lot of memory: another one when a single byte of it is not the same (<see cref="ZeldaRtl.MomentHash"/>, at every frame of a game
/// played over the network). In calculations of 32 bits only: on a processor of 32 bits (a Fire TV), those of 64 took most of a frame's time.
/// </summary>
internal struct MomentPrint
{
    private const uint kWord = 0x85EBCA77, kTurn = 0x9E3779B1;
    private uint _a, _b, _c, _d;

    public MomentPrint() => (_a, _b, _c, _d) = (0x24234428, 0x85EBCA77, 1, 0x61C8864F);

    private static uint Mix(uint h, uint word) => BitOperations.RotateLeft(h + word * kWord, 13) * kTurn;

    public void Add(uint word) => (_a, _b, _c, _d) = (_b, _c, _d, Mix(_a, word));

    public void Add(ReadOnlySpan<byte> data)
    {
        var words = MemoryMarshal.Cast<byte, uint>(data);
        uint a = _a, b = _b, c = _c, d = _d;
        int i = 0;
        for (; i + 3 < words.Length; i += 4)
        {
            a = Mix(a, words[i]);
            b = Mix(b, words[i + 1]);
            c = Mix(c, words[i + 2]);
            d = Mix(d, words[i + 3]);
        }
        (_a, _b, _c, _d) = (a, b, c, d);
        for (; i < words.Length; i++)
            Add(words[i]);
        for (i = words.Length * 4; i < data.Length; i++)
            Add(data[i]);
    }

    /// <summary>All of it in 64 bits; the lower 32 alone tell one memory from another as well.</summary>
    public readonly ulong Value
    {
        get
        {
            uint h = BitOperations.RotateLeft(_a, 1) + BitOperations.RotateLeft(_b, 7) + BitOperations.RotateLeft(_c, 12) + BitOperations.RotateLeft(_d, 18);
            h = (h ^ h >> 15) * kWord;
            h = (h ^ h >> 13) * 0xC2B2AE3D;
            return (ulong)(_a ^ BitOperations.RotateLeft(_c, 9) + _b * kTurn ^ _d) << 32 | h ^ h >> 16;
        }
    }
}
