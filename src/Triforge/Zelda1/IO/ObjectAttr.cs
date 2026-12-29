using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct ObjectAttr
{
	[Flags]
	private enum Type
	{
		None = 0,
		CustomCollision = 1,
		CustomDraw = 4,
		Unknown10__ = 0x10,
		InvincibleToWeapons = 0x20,
		HalfWidth = 0x40,
		Unknown80__ = 0x80,
		WorldCollision = 0x100
	}

	public short Data;

	private readonly Type Typed => (Type)Data;

	public readonly bool GetCustomCollision()
	{
		return Typed.HasFlag(Type.CustomCollision);
	}

	public readonly bool GetUnknown10__()
	{
		return Typed.HasFlag(Type.Unknown10__);
	}

	public readonly bool GetInvincibleToWeapons()
	{
		return Typed.HasFlag(Type.InvincibleToWeapons);
	}

	public readonly bool GetHalfWidth()
	{
		return Typed.HasFlag(Type.HalfWidth);
	}

	public readonly bool GetUnknown80__()
	{
		return Typed.HasFlag(Type.Unknown80__);
	}

	public readonly bool GetWorldCollision()
	{
		return Typed.HasFlag(Type.WorldCollision);
	}

	public readonly int GetItemDropClass()
	{
		return (Data >> 9) & 7;
	}
}
