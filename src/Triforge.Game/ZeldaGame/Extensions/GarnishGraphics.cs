using System;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

// A projectile's trail keeps its source graphics after the projectile goes away or its slot is reused.
internal static class GarnishGraphics
{
    // Store only the three immutable image arrays. AreaBank itself has versioned scene-state fields
    // which PortState deliberately skips when reading older captures.
    private sealed class TrailBank
    {
        private ushort[] _low, _obj, _colors;   // (_low null: the bank has none, as a room's or an area's own)
        private byte _left;
        private object _cached; // Derived render cache; PortState excludes object fields.
        internal TrailBank(Ppu.AreaBank bank)
        {
            _low = (ushort[])bank.LowChars?.Clone(); _left = bank.ObjLeft; _obj = (ushort[])bank.ObjChars.Clone();
            _colors = (ushort[])bank.Colors.Clone(); _cached = bank;
        }
        internal Ppu.AreaBank Bank
        {
            get
            {
                if (_cached is Ppu.AreaBank bank) return bank;
                bank = new Ppu.AreaBank { LowChars = _low, ObjLeft = _left };
                Array.Copy(_obj, bank.ObjChars, _obj.Length); Array.Copy(_colors, bank.Colors, _colors.Length);
                bank.MakeRows(); _cached = bank; return bank;
            }
        }
    }
    private static TrailBank[] s_banks = new TrailBank[30];
    private static byte[] s_types = new byte[30];

    internal static void Set(int slot, int sprite)
    {
        if (slot < 0) return;
        if (slot >= s_banks.Length) { Array.Resize(ref s_banks, slot + 1); Array.Resize(ref s_types, slot + 1); }
        var bank = Sprite.BankOf(sprite);
        s_banks[slot] = bank == null ? null : Array.Find(s_banks, b => b != null && ReferenceEquals(b.Bank, bank)) ?? new TrailBank(bank);
        s_types[slot] = garnish_type[slot];
    }
    internal static Ppu.AreaBank Of(int slot) => slot >= 0 && slot < s_banks.Length && s_types[slot] == garnish_type[slot] ? s_banks[slot]?.Bank : null;
    internal static int Clear(int slot)
    {
        if (slot >= 0 && slot < s_banks.Length) { s_banks[slot] = null; s_types[slot] = 0; }
        return slot;
    }
    internal static void Reset() { Array.Clear(s_banks); Array.Clear(s_types); }
}
