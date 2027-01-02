using System;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>The most health each sprite there has had (<see cref="Sprite.MaxHealth"/>), by slot: the game keeps only what is left.</summary>
internal static class HealthRunner
{
    private static readonly byte[] s_most = new byte[ExtSpriteSlots.Most];
    // A mod asked for it: only then is it in the saved states (the same as ever without).
    private static bool s_used;

    public static int MostOf(int k)
    {
        s_used = true;
        return k < s_most.Length ? Math.Max(s_most[k], sprite_health[k]) : sprite_health[k];
    }

    /// <summary>What slot <paramref name="k"/> has after a frame; <paramref name="isNew"/>: another sprite than before it.</summary>
    public static void See(int k, bool isNew)
    {
        if (k < s_most.Length)   // (8: about to be set up, the slot still has the health of the one before it)
            s_most[k] = sprite_state[k] is 0 or 8 ? (byte)0 : isNew ? sprite_health[k] : Math.Max(s_most[k], sprite_health[k]);
    }

    /// <summary>Its whole health became that many times as much (its traits changed).</summary>
    public static void Times(int k, double ratio)
    {
        if (k < s_most.Length && s_most[k] != 0)
            s_most[k] = (byte)Math.Clamp((int)Math.Round(s_most[k] * ratio), 1, 255);
    }

    public static void Swap(int a, int b)
    {
        if (a < s_most.Length && b < s_most.Length)
            (s_most[a], s_most[b]) = (s_most[b], s_most[a]);
    }

    public static int[] Keep() => s_used && Array.Exists(s_most, m => m != 0) ? s_most.Select(m => (int)m).ToArray() : null;

    /// <summary>A saved moment is back; null: it has none, each sprite's is what it has now.</summary>
    public static void PutBack(int[] kept)
    {
        Array.Clear(s_most);
        for (int k = 0; kept != null && k < Math.Min(kept.Length, s_most.Length); k++)
            s_most[k] = (byte)kept[k];
    }
}
