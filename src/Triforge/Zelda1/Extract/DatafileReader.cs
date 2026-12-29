using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Triforge.Zelda1.Extract;

internal static class DatafileReader
{
	private delegate object ReadMTableItem(string[] fields, int index);

	private delegate void WriteMTableItem(BinaryWriter writer, object item);

	private delegate int GetMTableItemSize(object item);

	private static class MTableReader
	{
		public class Node
		{
			public string Name;

			public object Children;
		}

		private static Node ReadMTable(Stream stream, ReadMTableItem readItem)
		{
			Node node = new Node();
			using TextFieldParser textFieldParser = new TextFieldParser(stream);
			textFieldParser.SetDelimiters(",");
			textFieldParser.ReadLine();
			while (!textFieldParser.EndOfData)
			{
				string[] array = textFieldParser.ReadFields();
				Node node2 = node;
				int num = 0;
				for (num = 0; num < 10 && array[num] != ":"; num++)
				{
					if (!(array[num] == ""))
					{
						string text = array[num];
						if (node2.Children == null)
						{
							node2.Children = new List<Node>();
						}
						List<Node> list = (List<Node>)node2.Children;
						if (list.Count == 0 || text != list[list.Count - 1].Name)
						{
							Node node3 = new Node();
							node3.Name = text;
							list.Add(node3);
							node2 = node3;
						}
						else
						{
							node2 = list[list.Count - 1];
						}
					}
				}
				for (num++; num < array.Length && array[num] == ""; num++)
				{
				}
				node2.Children = readItem(array, num);
			}
			return node;
		}

		private static void WriteMTable(Stream stream, Node root, WriteMTableItem writeItem, GetMTableItemSize getItemSize)
		{
			using BinaryWriter binaryWriter = new BinaryWriter(stream);
			List<Node> list = (List<Node>)root.Children;
			int num = (1 + list.Count) * 2;
			ushort[] array = new ushort[list.Count];
			binaryWriter.BaseStream.Position = num;
			for (int i = 0; i < list.Count; i++)
			{
				Node node = list[i];
				List<int> list2 = new List<int>();
				while (node.Children is List<Node> list3)
				{
					list2.Add(list3.Count);
					node = list3[0];
				}
				int item = getItemSize(node.Children);
				list2.Add(item);
				for (int num2 = list2.Count - 2; num2 >= 0; num2--)
				{
					list2[num2] *= list2[num2 + 1];
				}
				array[i] = (ushort)binaryWriter.BaseStream.Position;
				binaryWriter.Write((byte)(list2.Count - 1));
				for (int j = 1; j < list2.Count; j++)
				{
					binaryWriter.Write((byte)list2[j]);
				}
				WriteArrayDim(binaryWriter, list[i], writeItem);
			}
			Utility.PadStream(binaryWriter.BaseStream);
			binaryWriter.BaseStream.Position = 0L;
			binaryWriter.Write((ushort)list.Count);
			ushort[] array2 = array;
			foreach (ushort num3 in array2)
			{
				binaryWriter.Write((ushort)(num3 - num));
			}
		}

		private static void WriteArrayDim(BinaryWriter writer, Node node, WriteMTableItem writeItem)
		{
			if (node.Children is List<Node> list)
			{
				{
					foreach (Node item in list)
					{
						WriteArrayDim(writer, item, writeItem);
					}
					return;
				}
			}
			writeItem(writer, node.Children);
		}

		public static void ConvertMTable(Stream inStream, Stream outStream, ReadMTableItem readItem, WriteMTableItem writeItem, GetMTableItemSize getItemSize)
		{
			Node root = ReadMTable(inStream, readItem);
			WriteMTable(outStream, root, writeItem, getItemSize);
		}
	}

	private static class TableReader
	{
		public class Node
		{
			public string Name;

			public object Child;
		}

		private static List<Node> ReadTable(Stream stream, ReadMTableItem readItem)
		{
			List<Node> list = new List<Node>();
			using TextFieldParser textFieldParser = new TextFieldParser(stream);
			textFieldParser.SetDelimiters(",");
			textFieldParser.ReadLine();
			while (!textFieldParser.EndOfData)
			{
				string[] array = textFieldParser.ReadFields();
				string name = array[0];
				Node node = new Node();
				node.Name = name;
				node.Child = readItem(array, 1);
				list.Add(node);
			}
			return list;
		}

		private static void WriteTable(Stream stream, List<Node> itemList, WriteMTableItem writeItem, GetMTableItemSize getItemSize)
		{
			using BinaryWriter binaryWriter = new BinaryWriter(stream);
			int num = (1 + itemList.Count) * 2;
			ushort[] array = new ushort[itemList.Count];
			binaryWriter.BaseStream.Position = num;
			for (int i = 0; i < itemList.Count; i++)
			{
				Node node = itemList[i];
				array[i] = (ushort)Utility.AlignStream(binaryWriter.BaseStream, 2);
				writeItem(binaryWriter, node.Child);
			}
			Utility.PadStream(binaryWriter.BaseStream);
			binaryWriter.BaseStream.Position = 0L;
			binaryWriter.Write((ushort)itemList.Count);
			ushort[] array2 = array;
			foreach (ushort num2 in array2)
			{
				binaryWriter.Write((ushort)(num2 - num));
			}
		}

		public static void ConvertTable(Stream inStream, Stream outStream, ReadMTableItem readItem, WriteMTableItem writeItem, GetMTableItemSize getItemSize)
		{
			List<Node> itemList = ReadTable(inStream, readItem);
			WriteTable(outStream, itemList, writeItem, getItemSize);
		}
	}

	public delegate T ReadTableItem<T>(string[] fields);

	private static SpriteAnim ReadSpriteAnim(string[] fields, int index)
	{
		int num = index;
		int num2 = int.Parse(fields[num]);
		SpriteAnim spriteAnim = new SpriteAnim();
		spriteAnim.Frames = new SpriteFrame[num2];
		spriteAnim.Width = byte.Parse(fields[num + 1]);
		spriteAnim.Height = byte.Parse(fields[num + 2]);
		num += 3;
		for (int i = 0; i < num2; i++)
		{
			for (; num < fields.Length && fields[num] == ""; num++)
			{
			}
			SpriteFrame spriteFrame = new SpriteFrame();
			spriteFrame.X = byte.Parse(fields[num]);
			spriteFrame.Y = byte.Parse(fields[num + 1]);
			spriteFrame.Flags = byte.Parse(fields[num + 2]);
			num += 3;
			spriteAnim.Frames[i] = spriteFrame;
		}
		return spriteAnim;
	}

	private static void WriteSpriteAnim(BinaryWriter writer, object obj)
	{
		SpriteAnim spriteAnim = (SpriteAnim)obj;
		writer.Write((byte)spriteAnim.Frames.Length);
		writer.Write(spriteAnim.Width);
		writer.Write(spriteAnim.Height);
		SpriteFrame[] frames = spriteAnim.Frames;
		foreach (SpriteFrame spriteFrame in frames)
		{
			writer.Write(spriteFrame.X);
			writer.Write(spriteFrame.Y);
			writer.Write(spriteFrame.Flags);
		}
	}

	private static int GetSpriteAnimSize(object obj)
	{
		SpriteAnim spriteAnim = (SpriteAnim)obj;
		return 3 + spriteAnim.Frames.Length * 3;
	}

	public static void ConvertSpriteAnimMTable(Stream inStream, Stream outStream)
	{
		MTableReader.ConvertMTable(inStream, outStream, ReadSpriteAnim, WriteSpriteAnim, GetSpriteAnimSize);
	}

	public static void ConvertSpriteAnimTable(Stream inStream, Stream outStream)
	{
		TableReader.ConvertTable(inStream, outStream, ReadSpriteAnim, WriteSpriteAnim, GetSpriteAnimSize);
	}

	public static ushort[,] ReadHexMap16(Stream stream)
	{
		ushort[,] array = null;
		List<string[]> list = new List<string[]>();
		using (TextFieldParser textFieldParser = new TextFieldParser(stream))
		{
			textFieldParser.SetDelimiters(",");
			while (!textFieldParser.EndOfData)
			{
				string[] item = textFieldParser.ReadFields();
				list.Add(item);
			}
		}
		int count = list.Count;
		int num = list[0].Length;
		array = new ushort[count, num];
		for (int i = 0; i < count; i++)
		{
			string[] array2 = list[i];
			for (int j = 0; j < num; j++)
			{
				array[i, j] = ushort.Parse(array2[j], NumberStyles.HexNumber);
			}
		}
		return array;
	}

	public static byte[] ReadHexArray8(Stream stream, byte[] fieldLengths)
	{
		byte[] array = null;
		List<string[]> list = new List<string[]>();
		using (TextFieldParser textFieldParser = new TextFieldParser(stream))
		{
			textFieldParser.SetDelimiters(",");
			textFieldParser.ReadLine();
			while (!textFieldParser.EndOfData)
			{
				string[] item = textFieldParser.ReadFields();
				list.Add(item);
			}
		}
		int count = list.Count;
		array = new byte[count];
		for (int i = 0; i < count; i++)
		{
			string[] array2 = list[i];
			byte b = 0;
			int num = 0;
			for (int j = 0; j < array2.Length && j < fieldLengths.Length; j++)
			{
				if (fieldLengths[j] != 0)
				{
					int num2 = (1 << (int)fieldLengths[j]) - 1;
					int num3 = byte.Parse(array2[j], NumberStyles.HexNumber);
					num3 &= num2;
					num3 <<= num;
					b = (byte)(b | num3);
					num += fieldLengths[j];
				}
			}
			array[i] = b;
		}
		return array;
	}

	public static List<T> ReadTable<T>(Stream stream, ReadTableItem<T> readItem)
	{
		List<T> list = new List<T>();
		using TextFieldParser textFieldParser = new TextFieldParser(stream);
		textFieldParser.SetDelimiters(",");
		textFieldParser.ReadLine();
		while (!textFieldParser.EndOfData)
		{
			string[] fields = textFieldParser.ReadFields();
			T item = readItem(fields);
			list.Add(item);
		}
		return list;
	}
}
