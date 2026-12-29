using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly record struct SpriteFrame(byte X, byte Y, byte Flags)
{
	public DrawingFlags DrawingFlags => (DrawingFlags)Flags;
}
