namespace Triforge.Zelda1.UI;

internal readonly record struct TileInst(byte Id, byte X, byte Y, byte PaletteId)
{
	public Palette Palette => (Palette)PaletteId;
}
