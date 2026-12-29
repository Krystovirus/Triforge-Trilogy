using System;
using System.Collections.Generic;

namespace Triforge.Classic;

public sealed class ClassicScene
{
	public bool Shown;

	public bool Outdoors;

	public bool FromAbove = true;

	public int Place;

	public float Ambient = 1f;

	public Func<int, int, int>? Water;

	public readonly List<uint> WaterColours = new List<uint>();

	public readonly List<(int X, int Y)> Feet = new List<(int, int)>();

	public readonly List<(int X, int Y, int Reach, float Strength)> Lights = new List<(int, int, int, float)>();

	public void Clear()
	{
		float ambient = 1f;
		Shown = false;
		Outdoors = false;
		FromAbove = true;
		Place = 0;
		Ambient = ambient;
		Water = null;
		WaterColours.Clear();
		Feet.Clear();
		Lights.Clear();
	}
}
