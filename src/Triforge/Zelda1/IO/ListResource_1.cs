using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

internal readonly struct ListResource<T> where T : struct
{
	private readonly T[] _backing;

	public T this[int i]
	{
		get
		{
			return _backing[i];
		}
		set
		{
			_backing[i] = value;
		}
	}

	public ListResource(T[] backing)
	{
		_backing = backing;
	}

	public static ListResource<T> Load(string file)
	{
		return Load(new Asset(file));
	}

	public static ListResource<T> Load(Asset file)
	{
		Span<byte> span = file.ReadAllBytes();
		short num = BitConverter.ToInt16(span);
		span = span.Slice(2, span.Length - 2);
		if (span.Length != num)
		{
			throw new InvalidOperationException();
		}
		return new ListResource<T>(MemoryMarshal.Cast<byte, T>(span).ToArray());
	}

	public static ReadOnlySpan<T> LoadList(string file, int amount)
	{
		return LoadList(new Asset(file), amount);
	}

	public static ReadOnlySpan<T> LoadList(Asset file, int amount)
	{
		return MemoryMarshal.Cast<byte, T>(file.ReadAllBytes()).Slice(0, amount);
	}

	public static T LoadSingle(string file)
	{
		return LoadSingle(new Asset(file));
	}

	public static T LoadSingle(Asset file)
	{
		return LoadList(file, 1)[0];
	}
}
