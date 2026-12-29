using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

internal readonly struct TableResource<T> where T : struct
{
	public readonly Asset Asset;

	public readonly int Length;

	public readonly short[] Offsets;

	public readonly byte[] Heap;

	public TableResource(Asset asset, int length, short[] offsets, byte[] heap)
	{
		Asset = asset;
		Length = length;
		Offsets = offsets;
		Heap = heap;
	}

	public static TableResource<T> Load(string file)
	{
		return Load(new Asset(file));
	}

	public static TableResource<T> Load(Asset file)
	{
		Span<byte> span = file.ReadAllBytes();
		short num = BitConverter.ToInt16(span);
		ref Span<byte> reference = ref span;
		span = reference.Slice(2, reference.Length - 2);
		int num2 = num * 2;
		Span<short> span2 = MemoryMarshal.Cast<byte, short>(span.Slice(0, num2));
		reference = ref span;
		int num3 = num2;
		Span<byte> span3 = reference.Slice(num3, reference.Length - num3);
		return new TableResource<T>(file, num, span2.ToArray(), span3.ToArray());
	}

	public ReadOnlySpan<T> GetItem(int index)
	{
		if (index >= Length)
		{
			return null;
		}
		if (Heap == null || index >= Offsets.Length)
		{
			throw new Exception();
		}
		short num = Offsets[index];
		if (Heap.Length <= num)
		{
			throw new Exception();
		}
		Span<byte> span = Heap.AsSpan();
		int num2 = num;
		return MemoryMarshal.Cast<byte, T>(span.Slice(num2, span.Length - num2));
	}

	public ReadOnlySpan<T> ReadLengthPrefixedItem(int index)
	{
		short num = Offsets[index];
		Span<byte> span = Heap.AsSpan();
		int num2 = num;
		Span<byte> span2 = span.Slice(num2, span.Length - num2);
		int num3 = MemoryMarshal.Read<int>(span2);
		return MemoryMarshal.Cast<byte, T>(span2.Slice(4, num3 - 4));
	}

	public TAs LoadVariableLengthData<TAs>(int index)
	{
		short num = Offsets[index];
		if (Heap.Length <= num)
		{
			throw new Exception();
		}
		Span<byte> span = Heap.AsSpan();
		ref Span<byte> reference = ref span;
		int num2 = num;
		Span<byte> span2 = reference.Slice(num2, reference.Length - num2);
		ILoadVariableLengthData<TAs> obj = (MemoryMarshal.Read<T>(span2) as ILoadVariableLengthData<TAs>) ?? throw new ArgumentOutOfRangeException();
		reference = ref span2;
		num2 = Unsafe.SizeOf<T>();
		return obj.LoadVariableData(reference.Slice(num2, reference.Length - num2));
	}

	public TAs LoadVariableLengthData<TIn, TAs>(int index) where TIn : struct, ILoadVariableLengthData<TAs>
	{
		short num = Offsets[index];
		if (Heap.Length <= num)
		{
			throw new Exception();
		}
		Span<byte> span = Heap.AsSpan();
		ref Span<byte> reference = ref span;
		int num2 = num;
		Span<byte> span2 = reference.Slice(num2, reference.Length - num2);
		TIn val = MemoryMarshal.Read<TIn>(span2);
		reference = ref span2;
		num2 = Unsafe.SizeOf<TIn>();
		return val.LoadVariableData(reference.Slice(num2, reference.Length - num2));
	}

	public TAs GetItem<TAs>(Extra extra) where TAs : struct
	{
		return GetItem<TAs>((int)extra);
	}

	public ReadOnlySpan<TAs> GetItems<TAs>(Extra extra) where TAs : struct
	{
		return GetItems<TAs>((int)extra);
	}

	public TAs GetItem<TAs>(Sparse extra) where TAs : struct
	{
		return GetItem<TAs>((int)extra);
	}

	public ReadOnlySpan<TAs> GetItems<TAs>(Sparse extra) where TAs : struct
	{
		return GetItems<TAs>((int)extra);
	}

	public ReadOnlySpan<TAs> GetItems<TAs>(int index) where TAs : struct
	{
		return MemoryMarshal.Cast<T, TAs>(GetItem(index));
	}

	public TAs GetItem<TAs>(int index) where TAs : struct
	{
		return GetItems<TAs>(index)[0];
	}

	public TSparse? FindSparseAttr<TSparse>(Sparse attrId, int elemId) where TSparse : struct
	{
		if (Heap == null)
		{
			return null;
		}
		ReadOnlySpan<byte> items = GetItems<byte>(attrId);
		byte b = items[0];
		byte b2 = items[1];
		ref ReadOnlySpan<byte> reference = ref items;
		ReadOnlySpan<byte> span = reference.Slice(2, reference.Length - 2);
		int num = 0;
		while (num < b)
		{
			if (span[0] == elemId)
			{
				return MemoryMarshal.Cast<byte, TSparse>(span)[0];
			}
			num++;
			reference = ref span;
			int num2 = b2;
			span = reference.Slice(num2, reference.Length - num2);
		}
		return null;
	}
}
