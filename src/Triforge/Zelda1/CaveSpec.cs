using System;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct CaveSpec
{
	public const int Count = 3;

	public byte Dweller;

	public byte StringId;

	public byte ItemA;

	public byte ItemB;

	public byte ItemC;

	public byte PriceA;

	public byte PriceB;

	public byte PriceC;

	public ObjType DwellerType
	{
		readonly get
		{
			return (ObjType)Dweller;
		}
		set
		{
			Dweller = (byte)value;
		}
	}

	public readonly ItemId GetItemId(int i)
	{
		return i switch
		{
			0 => (ItemId)(ItemA & 0x3F), 
			1 => (ItemId)(ItemB & 0x3F), 
			2 => (ItemId)(ItemC & 0x3F), 
			_ => throw new ArgumentOutOfRangeException("i"), 
		};
	}

	public readonly byte GetPrice(int i)
	{
		return i switch
		{
			0 => PriceA, 
			1 => PriceB, 
			2 => PriceC, 
			_ => throw new ArgumentOutOfRangeException("i"), 
		};
	}

	public readonly StringId GetStringId()
	{
		return (StringId)(StringId & 0x3F);
	}

	public readonly bool GetPay()
	{
		return (StringId & 0x80) != 0;
	}

	public readonly bool GetPickUp()
	{
		return (StringId & 0x40) != 0;
	}

	public readonly bool GetShowNegative()
	{
		return (ItemA & 0x80) != 0;
	}

	public readonly bool GetCheckHearts()
	{
		return (ItemA & 0x40) != 0;
	}

	public readonly bool GetSpecial()
	{
		return (ItemB & 0x80) != 0;
	}

	public readonly bool GetHint()
	{
		return (ItemB & 0x40) != 0;
	}

	public readonly bool GetShowPrices()
	{
		return (ItemC & 0x80) != 0;
	}

	public readonly bool GetShowItems()
	{
		return (ItemC & 0x40) != 0;
	}

	public void ClearPickUp()
	{
		StringId &= 191;
	}

	public void ClearShowPrices()
	{
		ItemC &= 127;
	}

	public void SetPickUp()
	{
		StringId |= 64;
	}

	public void SetShowNegative()
	{
		ItemA |= 128;
	}

	public void SetSpecial()
	{
		ItemB |= 128;
	}

	public void SetShowPrices()
	{
		ItemC |= 128;
	}

	public void SetShowItems()
	{
		ItemC |= 64;
	}
}
