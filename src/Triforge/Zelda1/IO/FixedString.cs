using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1, Size = 32)]
[DebuggerDisplay("{ToString()}")]
internal struct FixedString
{
	private const int Length = 32;

	public unsafe fixed byte Str[32];

	public unsafe bool IsNull => Str[0] == 0;

	public unsafe override string ToString()
	{
		fixed (byte* ptr = Str)
		{
			int num = ((ReadOnlySpan<byte>)new Span<byte>(ptr, 32)).IndexOf((byte)0);
			return Encoding.ASCII.GetString(ptr, (num == -1) ? 32 : num);
		}
	}

	public Asset ToAsset()
	{
		return new Asset(ToString());
	}
}
