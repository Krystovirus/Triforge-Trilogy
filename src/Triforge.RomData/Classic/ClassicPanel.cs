using System;
using System.Collections.Generic;

namespace Triforge.Classic;

public sealed class ClassicPanel
{
	public int Hearts;

	public int MostHearts;

	public int Rupees;

	public int Keys;

	public int Bombs;

	public int MostBombs;

	public bool AnyKey;

	public ClassicImage? RupeePicture;

	public ClassicImage? BombPicture;

	public ClassicImage? KeyPicture;

	public IReadOnlyList<ClassicItem> Items = Array.Empty<ClassicItem>();

	public IReadOnlyList<ClassicItem> Gear = Array.Empty<ClassicItem>();

	public ClassicImage? Map;

	public float MapX;

	public float MapY;

	public int Level;

	public int Magic;

	public int MostMagic;

	public int Crystals;

	public int MostCrystals;

	public int Attack;

	public int MagicLevel;

	public int LifeLevel;

	public int Triforce;

	public int TriforcePieces;

	public bool HasMap;

	public bool HasCompass;

	public int MapVersion;
}
