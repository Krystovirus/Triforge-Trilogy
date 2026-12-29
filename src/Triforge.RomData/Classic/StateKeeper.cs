using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Triforge.Classic;

public sealed class StateKeeper
{
	private enum Kind : byte
	{
		Bool = 1,
		Byte,
		SByte,
		Short,
		UShort,
		Int,
		UInt,
		Long,
		ULong,
		Float,
		Double,
		Char,
		Struct,
		Nullable,
		Ref
	}

	private enum Made : byte
	{
		Known = 1,
		Text,
		Array,
		List,
		Queue,
		Set,
		Map,
		Delegate,
		Named,
		Boxed,
		Object,
		OfType
	}

	private sealed class Plan
	{
		public required Type Type;

		public required Field[] Fields;
	}

	private sealed class Field
	{
		public required string Name;

		public required Kind Kind;

		public required Type Type;

		public FieldInfo? Info;
	}

	private delegate Span<byte> AsBytes(Array a);

	private sealed class Writer
	{
		public readonly MemoryStream Stream = new MemoryStream();

		public readonly BinaryWriter To;

		public readonly Dictionary<object, int> Ids = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);

		public readonly Dictionary<string, int> Texts = new Dictionary<string, int>();

		public readonly Dictionary<Type, int> Types = new Dictionary<Type, int>();

		public readonly Queue<object> Line = new Queue<object>();

		public Writer()
		{
			To = new BinaryWriter(Stream, Encoding.UTF8);
		}
	}

	private sealed class Reader
	{
		public readonly BinaryReader From;

		public readonly List<object?> Things;

		public readonly List<(Type Type, Plan? Plan)> Types;

		public readonly Dictionary<Type, (Plan? Plan, Said[] Said)> Ways;

		public readonly Queue<(object Thing, Type Type, int Length)> Line;

		public Reader(byte[] bytes)
		{
			From = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8);
			Things = new List<object?> { null };
			Types = new List<(Type, Plan?)> { (typeof(object), null) };
			Ways = new Dictionary<Type, (Plan?, Said[])>();
			Line = new Queue<(object, Type, int)>();
		}
	}

	private sealed record Said(Kind Kind, int Type, Said? Inside);

	private readonly Assembly _assembly;

	private readonly string _space;

	private readonly (string Name, object Root)[] _roots;

	private readonly Dictionary<object, (string Path, bool Fixed)> _known = new Dictionary<object, (string, bool)>(ReferenceEqualityComparer.Instance);

	private readonly Dictionary<string, object> _byPath = new Dictionary<string, object>();

	private readonly FieldInfo[] _statics;

	private readonly Dictionary<Type, Plan> _plans = new Dictionary<Type, Plan>();

	private readonly Func<Type, string, object> _named;

	private static readonly Dictionary<Type, bool> s_plain = new Dictionary<Type, bool>();

	private static readonly Type[] s_open = new Type[16]
	{
		typeof(List<>),
		typeof(Queue<>),
		typeof(HashSet<>),
		typeof(Dictionary<, >),
		typeof(Nullable<>),
		typeof(ImmutableArray<>),
		typeof(Action<>),
		typeof(Action<, >),
		typeof(Action<, , >),
		typeof(Func<>),
		typeof(Func<, >),
		typeof(Func<, , >),
		typeof(ValueTuple<, >),
		typeof(ValueTuple<, , >),
		typeof(ValueTuple<, , , >),
		typeof(KeyValuePair<, >)
	};

	private static readonly MethodInfo s_bytes = typeof(StateKeeper).GetMethod("BytesOf", BindingFlags.Static | BindingFlags.NonPublic);

	private static readonly Dictionary<Type, AsBytes> s_asBytes = new Dictionary<Type, AsBytes>();

	private const int Mark = 827541076;

	public StateKeeper(Assembly assembly, string space, (string Name, object Root)[] roots, Func<Type, string, object> named, params (string Name, object Root)[] mutable)
	{
		int num = 0;
		(string, object)[] array = new(string, object)[roots.Length + mutable.Length];
		ReadOnlySpan<(string, object)> readOnlySpan = new ReadOnlySpan<(string, object)>(roots);
		readOnlySpan.CopyTo(new Span<(string, object)>(array).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		ReadOnlySpan<(string, object)> readOnlySpan2 = new ReadOnlySpan<(string, object)>(mutable);
		readOnlySpan2.CopyTo(new Span<(string, object)>(array).Slice(num, readOnlySpan2.Length));
		num += readOnlySpan2.Length;
		(string, object)[] roots2 = array;
		_assembly = assembly;
		_space = space;
		_named = named;
		_roots = roots2;
		List<FieldInfo> list = new List<FieldInfo>();
		roots2 = _roots;
		for (num = 0; num < roots2.Length; num++)
		{
			var (path, from) = roots2[num];
			Learn(from, path, false);
		}
		Type[] types = assembly.GetTypes();
		foreach (Type type in types)
		{
			if (type.Namespace == null || (type.Namespace != space && !type.Namespace.StartsWith(space + ".")) || type.ContainsGenericParameters)
			{
				continue;
			}
			FieldInfo[] fields = type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (fieldInfo.IsLiteral || fieldInfo.IsDefined(typeof(UnkeptAttribute)) || (fieldInfo.Name.Contains('<') && !fieldInfo.Name.EndsWith("k__BackingField")))
				{
					continue;
				}
				if (!fieldInfo.IsInitOnly)
				{
					list.Add(fieldInfo);
					continue;
				}
				object value = fieldInfo.GetValue(null);
				if (value != null && !_known.ContainsKey(value))
				{
					Learn(value, type.FullName + "." + fieldInfo.Name, true);
				}
			}
		}
		_statics = list.OrderBy<FieldInfo, string>((FieldInfo f) => f.DeclaringType.FullName + "." + f.Name, StringComparer.Ordinal).ToArray();
	}

	private void Learn(object from, string path, bool same)
	{
		Queue<(object, string)> queue = new Queue<(object, string)>();
		queue.Enqueue((from, path));
		while (queue.Count > 0)
		{
			(object, string) tuple = queue.Dequeue();
			object item = tuple.Item1;
			string item2 = tuple.Item2;
			Type type = item.GetType();
			bool flag = ((item is string || item is Type || item is INamedThing || item is Delegate) ? true : false);
			if (flag || type.IsPrimitive || type.IsEnum || _known.ContainsKey(item))
			{
				continue;
			}
			if (!type.IsValueType)
			{
				_known[item] = (item2, same);
				_byPath[item2] = item;
			}
			if (item is Array array)
			{
				if (Plain(type.GetElementType()))
				{
					continue;
				}
				int num = 0;
				foreach (object item3 in array)
				{
					if (item3 != null)
					{
						queue.Enqueue((item3, $"{item2}[{num}]"));
					}
					num++;
				}
				continue;
			}
			if (item is IEnumerable enumerable && Gathers(type) != Made.Object)
			{
				if (type.GetGenericArguments().All(Plain))
				{
					continue;
				}
				int num2 = 0;
				foreach (object item4 in enumerable)
				{
					queue.Enqueue((item4, $"{item2}[{num2++}]"));
				}
				continue;
			}
			Field[] fields = PlanOf(type).Fields;
			foreach (Field field in fields)
			{
				Kind kind = field.Kind;
				if (kind - 13 <= Kind.Byte)
				{
					object value = field.Info.GetValue(item);
					if (value != null && !Plain(value.GetType()))
					{
						queue.Enqueue((value, item2 + "." + field.Name));
					}
				}
			}
		}
	}

	private static bool Plain(Type t)
	{
		if (t.IsPrimitive || t.IsEnum)
		{
			return true;
		}
		if (!t.IsValueType)
		{
			return false;
		}
		if (!s_plain.TryGetValue(t, out var value))
		{
			value = (s_plain[t] = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).All((FieldInfo f) => Plain(f.FieldType)));
		}
		return value;
	}

	private static Kind KindOf(Type t)
	{
		if (t.IsEnum)
		{
			t = Enum.GetUnderlyingType(t);
		}
		if (Nullable.GetUnderlyingType(t) != null)
		{
			return Kind.Nullable;
		}
		return Type.GetTypeCode(t) switch
		{
			TypeCode.Boolean => Kind.Bool, 
			TypeCode.Byte => Kind.Byte, 
			TypeCode.SByte => Kind.SByte, 
			TypeCode.Int16 => Kind.Short, 
			TypeCode.UInt16 => Kind.UShort, 
			TypeCode.Int32 => Kind.Int, 
			TypeCode.UInt32 => Kind.UInt, 
			TypeCode.Int64 => Kind.Long, 
			TypeCode.UInt64 => Kind.ULong, 
			TypeCode.Single => Kind.Float, 
			TypeCode.Double => Kind.Double, 
			TypeCode.Char => Kind.Char, 
			_ => t.IsValueType ? Kind.Struct : Kind.Ref, 
		};
	}

	private static Made Gathers(Type t)
	{
		if (!t.IsGenericType)
		{
			return Made.Object;
		}
		Type genericTypeDefinition = t.GetGenericTypeDefinition();
		if (!(genericTypeDefinition == typeof(List<>)))
		{
			if (!(genericTypeDefinition == typeof(Queue<>)))
			{
				if (!(genericTypeDefinition == typeof(HashSet<>)))
				{
					if (!(genericTypeDefinition == typeof(Dictionary<, >)))
					{
						return Made.Object;
					}
					return Made.Map;
				}
				return Made.Set;
			}
			return Made.Queue;
		}
		return Made.List;
	}

	private Plan PlanOf(Type type)
	{
		if (_plans.TryGetValue(type, out Plan value))
		{
			return value;
		}
		List<Field> list = new List<Field>();
		Type type2 = type;
		while (type2 != null && type2 != typeof(object) && type2 != typeof(ValueType))
		{
			FieldInfo[] fields = type2.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (!fieldInfo.IsDefined(typeof(UnkeptAttribute)) && !fieldInfo.FieldType.IsPointer)
				{
					list.Add(new Field
					{
						Name = type2.Name + "." + fieldInfo.Name,
						Kind = KindOf(fieldInfo.FieldType),
						Type = fieldInfo.FieldType,
						Info = fieldInfo
					});
				}
			}
			type2 = type2.BaseType;
		}
		return _plans[type] = new Plan
		{
			Type = type,
			Fields = list.OrderBy<Field, string>((Field f) => f.Name, StringComparer.Ordinal).ToArray()
		};
	}

	private static string NameOf(Type t)
	{
		if (t.IsArray)
		{
			return NameOf(t.GetElementType()) + "[]";
		}
		if (t.IsGenericType)
		{
			return t.GetGenericTypeDefinition().FullName + "<" + string.Join(";", t.GetGenericArguments().Select(NameOf)) + ">";
		}
		return t.FullName;
	}

	private Type TypeOf(string name)
	{
		if (name.EndsWith("[]"))
		{
			return TypeOf(name.Substring(0, name.Length - 2)).MakeArrayType();
		}
		int num = name.IndexOf('<', name.Contains('`') ? name.IndexOf('`') : name.Length);
		if (num > 0)
		{
			if (name[name.Length - 1] == '>')
			{
				List<string> list = new List<string>();
				int num2 = 0;
				int num3 = num + 1;
				for (int i = num + 1; i < name.Length; i++)
				{
					if (name[i] == '<' && i > 0 && char.IsDigit(name[i - 1]))
					{
						num2++;
						continue;
					}
					bool flag = name[i] == '>' && num2 > 0;
					if (flag)
					{
						bool flag2 = i + 1 == name.Length;
						if (!flag2)
						{
							char c = name[i + 1];
							bool flag3 = ((c == ';' || c == '>' || c == '[') ? true : false);
							flag2 = flag3;
						}
						flag = flag2;
					}
					if (flag)
					{
						num2--;
					}
					else if (num2 == 0 && (name[i] == ';' || i == name.Length - 1))
					{
						int num4 = num3;
						list.Add(name.Substring(num4, i - num4));
						num3 = i + 1;
					}
				}
				string open = name.Substring(0, num);
				return (s_open.FirstOrDefault((Type t) => t.FullName == open) ?? _assembly.GetType(open) ?? throw new InvalidDataException("No type " + open + ".")).MakeGenericType(list.Select(TypeOf).ToArray());
			}
		}
		return _assembly.GetType(name) ?? typeof(object).Assembly.GetType(name) ?? typeof(StateKeeper).Assembly.GetType(name) ?? throw new InvalidDataException("No type " + name + ".");
	}

	private static Span<byte> BytesOf<T>(Array a) where T : struct
	{
		return MemoryMarshal.AsBytes(((T[])a).AsSpan());
	}

	private static Span<byte> Raw(Array a)
	{
		Type elementType = a.GetType().GetElementType();
		if (a is byte[] array)
		{
			return array;
		}
		if (!s_asBytes.TryGetValue(elementType, out AsBytes value))
		{
			value = (s_asBytes[elementType] = s_bytes.MakeGenericMethod(elementType).CreateDelegate<AsBytes>());
		}
		return value(a);
	}

	public byte[] Take()
	{
		Writer writer = new Writer();
		writer.To.Write(827541076);
		writer.To.Write(_roots.Length);
		(string, object)[] roots = _roots;
		for (int i = 0; i < roots.Length; i++)
		{
			object item = roots[i].Item2;
			Refer(writer, item);
		}
		writer.To.Write(_statics.Length);
		FieldInfo[] statics = _statics;
		foreach (FieldInfo fieldInfo in statics)
		{
			writer.To.Write(fieldInfo.DeclaringType.FullName + "." + fieldInfo.Name);
			Say(writer, new Field
			{
				Name = "",
				Kind = KindOf(fieldInfo.FieldType),
				Type = fieldInfo.FieldType
			});
			Put(writer, KindOf(fieldInfo.FieldType), fieldInfo.FieldType, fieldInfo.GetValue(null));
		}
		while (writer.Line.Count > 0)
		{
			Contents(writer, writer.Line.Dequeue());
		}
		writer.To.Flush();
		return writer.Stream.ToArray();
	}

	private void Refer(Writer w, Type type)
	{
		if (w.Types.TryGetValue(type, out var value))
		{
			w.To.Write7BitEncodedInt(value);
			return;
		}
		value = (w.Types[type] = w.Types.Count + 1);
		w.To.Write7BitEncodedInt(value);
		w.To.Write(NameOf(type));
		bool flag = !type.IsArray && !type.IsPrimitive && !type.IsEnum && Gathers(type) == Made.Object && !typeof(Delegate).IsAssignableFrom(type) && !typeof(INamedThing).IsAssignableFrom(type) && Nullable.GetUnderlyingType(type) == null && type != typeof(string) && type != typeof(object) && !type.IsInterface;
		w.To.Write(flag);
		if (!flag)
		{
			Type[] array = PartsOf(type);
			w.To.Write((byte)array.Length);
			Type[] array2 = array;
			foreach (Type type2 in array2)
			{
				Say(w, new Field
				{
					Name = "",
					Kind = KindOf(type2),
					Type = type2
				});
			}
		}
		else
		{
			Field[] fields = PlanOf(type).Fields;
			w.To.Write7BitEncodedInt(fields.Length);
			Field[] array3 = fields;
			foreach (Field field in array3)
			{
				w.To.Write(field.Name);
				Say(w, field);
			}
		}
	}

	private static Type[] PartsOf(Type type)
	{
		if (!type.IsArray)
		{
			if (Gathers(type) == Made.Object)
			{
				return Array.Empty<Type>();
			}
			return type.GetGenericArguments();
		}
		return new Type[1] { type.GetElementType() };
	}

	private void Say(Writer w, Field f)
	{
		w.To.Write((byte)f.Kind);
		if (f.Kind == Kind.Struct)
		{
			Refer(w, f.Type);
		}
		if (f.Kind == Kind.Nullable)
		{
			Type underlyingType = Nullable.GetUnderlyingType(f.Type);
			Say(w, new Field
			{
				Name = "",
				Kind = KindOf(underlyingType),
				Type = underlyingType
			});
		}
	}

	private void Put(Writer w, Kind kind, Type type, object? v)
	{
		BinaryWriter to = w.To;
		switch (kind)
		{
		case Kind.Bool:
			to.Write((bool)v);
			break;
		case Kind.Byte:
			to.Write((byte)v);
			break;
		case Kind.SByte:
			to.Write((sbyte)v);
			break;
		case Kind.Short:
			to.Write((short)v);
			break;
		case Kind.UShort:
			to.Write((ushort)v);
			break;
		case Kind.Int:
			to.Write((int)v);
			break;
		case Kind.UInt:
			to.Write((uint)v);
			break;
		case Kind.Long:
			to.Write((long)v);
			break;
		case Kind.ULong:
			to.Write((ulong)v);
			break;
		case Kind.Float:
			to.Write((float)v);
			break;
		case Kind.Double:
			to.Write((double)v);
			break;
		case Kind.Char:
			to.Write((ushort)(char)v);
			break;
		case Kind.Nullable:
			to.Write(v != null);
			if (v != null)
			{
				Type underlyingType = Nullable.GetUnderlyingType(type);
				Put(w, KindOf(underlyingType), underlyingType, v);
			}
			break;
		case Kind.Struct:
		{
			Field[] fields = PlanOf(type).Fields;
			foreach (Field field in fields)
			{
				Put(w, field.Kind, field.Type, field.Info.GetValue(v));
			}
			break;
		}
		default:
			Refer(w, v);
			break;
		}
	}

	private void Refer(Writer w, object? o)
	{
		BinaryWriter to = w.To;
		if (o == null)
		{
			to.Write7BitEncodedInt(0);
			return;
		}
		if (w.Ids.TryGetValue(o, out var value))
		{
			to.Write7BitEncodedInt(value);
			return;
		}
		value = (w.Ids[o] = w.Ids.Count + 1);
		to.Write7BitEncodedInt(value);
		Type type = o.GetType();
		if (_known.TryGetValue(o, out (string, bool) value2))
		{
			to.Write((byte)1);
			to.Write(value2.Item1);
			to.Write(value2.Item2);
			if (!value2.Item2)
			{
				Refer(w, type);
				if (o is Array array)
				{
					to.Write7BitEncodedInt(array.Length);
				}
				w.Line.Enqueue(o);
			}
		}
		else if (!(o is string value3))
		{
			if (!(o is Type t))
			{
				if (!(o is INamedThing namedThing))
				{
					if (!(o is Array array2))
					{
						if (o is Delegate @delegate)
						{
							Delegate[] invocationList = @delegate.GetInvocationList();
							to.Write((byte)8);
							Refer(w, type);
							to.Write7BitEncodedInt(invocationList.Length);
							Delegate[] array3 = invocationList;
							foreach (Delegate delegate2 in array3)
							{
								to.Write(NameOf(delegate2.Method.DeclaringType));
								to.Write(delegate2.Method.Name);
								Refer(w, delegate2.Target);
							}
						}
						else if (type.IsValueType)
						{
							to.Write((byte)10);
							Refer(w, type);
							Say(w, new Field
							{
								Name = "",
								Kind = KindOf(type),
								Type = type
							});
							Put(w, KindOf(type), type, o);
						}
						else
						{
							if (type.Namespace == null || (type.Namespace != _space && !type.Namespace.StartsWith(_space + ".") && Gathers(type) == Made.Object && type != typeof(object)))
							{
								throw new NotSupportedException("A state cannot hold a " + type.FullName + ".");
							}
							to.Write((byte)Gathers(type));
							Refer(w, type);
							w.Line.Enqueue(o);
						}
					}
					else
					{
						to.Write((byte)3);
						Refer(w, type);
						to.Write7BitEncodedInt(array2.Length);
						w.Line.Enqueue(o);
					}
				}
				else
				{
					to.Write((byte)9);
					Refer(w, type);
					to.Write(namedThing.KeptName);
				}
			}
			else
			{
				to.Write((byte)12);
				to.Write(NameOf(t));
			}
		}
		else
		{
			to.Write((byte)2);
			to.Write(value3);
		}
	}

	private void Contents(Writer w, object o)
	{
		Type type = o.GetType();
		if (o is Array array)
		{
			Type elementType = type.GetElementType();
			if (Plain(elementType))
			{
				w.To.Write(Raw(array));
				return;
			}
			Kind kind = KindOf(elementType);
			{
				foreach (object item in array)
				{
					Put(w, kind, elementType, item);
				}
				return;
			}
		}
		switch (Gathers(type))
		{
		case Made.Map:
		{
			IDictionary dictionary = (IDictionary)o;
			w.To.Write7BitEncodedInt(dictionary.Count);
			Type obj = type.GetGenericArguments()[0];
			Type type2 = type.GetGenericArguments()[1];
			Type type3 = obj;
			{
				foreach (DictionaryEntry item2 in dictionary)
				{
					Put(w, KindOf(type3), type3, item2.Key);
					Put(w, KindOf(type2), type2, item2.Value);
				}
				break;
			}
		}
		case Made.List:
		case Made.Queue:
		case Made.Set:
		{
			Type type4 = type.GetGenericArguments()[0];
			List<object> list = ((IEnumerable)o).Cast<object>().ToList();
			w.To.Write7BitEncodedInt(list.Count);
			{
				foreach (object item3 in list)
				{
					Put(w, KindOf(type4), type4, item3);
				}
				break;
			}
		}
		default:
		{
			Field[] fields = PlanOf(type).Fields;
			foreach (Field field in fields)
			{
				Put(w, field.Kind, field.Type, field.Info.GetValue(o));
			}
			break;
		}
		}
	}

	public void Give(byte[] bytes)
	{
		Reader reader = new Reader(bytes);
		if (reader.From.ReadInt32() != 827541076)
		{
			throw new InvalidDataException("Not a state.");
		}
		int num = reader.From.ReadInt32();
		for (int i = 0; i < num; i++)
		{
			Thing(reader);
		}
		int num2 = reader.From.ReadInt32();
		List<(FieldInfo, object)> list = new List<(FieldInfo, object)>();
		for (int j = 0; j < num2; j++)
		{
			string name = reader.From.ReadString();
			Said said = Hear(reader);
			FieldInfo fieldInfo = Array.Find(_statics, (FieldInfo f) => f.DeclaringType.FullName + "." + f.Name == name);
			object item = Get(reader, said, fieldInfo?.FieldType);
			if (fieldInfo != null)
			{
				list.Add((fieldInfo, item));
			}
		}
		while (reader.Line.Count > 0)
		{
			var (o, type, length) = reader.Line.Dequeue();
			Fill(reader, o, type, length);
		}
		foreach (var (fieldInfo2, value) in list)
		{
			fieldInfo2.SetValue(null, value);
		}
	}

	private int TypeId(Reader r)
	{
		int num = r.From.Read7BitEncodedInt();
		if (num < r.Types.Count)
		{
			return num;
		}
		Type type = TypeOf(r.From.ReadString());
		r.Types.Add((type, null));
		if (!r.From.ReadBoolean())
		{
			Said[] array = new Said[r.From.ReadByte()];
			for (int j = 0; j < array.Length; j++)
			{
				array[j] = Hear(r);
			}
			r.Ways[type] = (null, array);
			return num;
		}
		int num2 = r.From.Read7BitEncodedInt();
		Field[] fields = PlanOf(type).Fields;
		Field[] array2 = new Field[num2];
		Said[] said = new Said[num2];
		for (int i = 0; i < num2; i++)
		{
			string name = r.From.ReadString();
			said[i] = Hear(r);
			Field field = Array.Find(fields, (Field f) => f.Name == name && f.Kind == said[i].Kind);
			array2[i] = field ?? new Field
			{
				Name = name,
				Kind = said[i].Kind,
				Type = typeof(object)
			};
		}
		Plan plan = new Plan
		{
			Type = type,
			Fields = array2
		};
		r.Ways[type] = (plan, said);
		r.Types[num] = (type, plan);
		return num;
	}

	private Said Hear(Reader r)
	{
		Kind kind = (Kind)r.From.ReadByte();
		return new Said(kind, (kind == Kind.Struct) ? TypeId(r) : 0, (kind == Kind.Nullable) ? Hear(r) : null);
	}

	private object? Get(Reader r, Said said, Type? type)
	{
		BinaryReader from = r.From;
		object obj;
		switch (said.Kind)
		{
		case Kind.Bool:
			return from.ReadBoolean();
		case Kind.Byte:
			obj = from.ReadByte();
			break;
		case Kind.SByte:
			obj = from.ReadSByte();
			break;
		case Kind.Short:
			obj = from.ReadInt16();
			break;
		case Kind.UShort:
			obj = from.ReadUInt16();
			break;
		case Kind.Int:
			obj = from.ReadInt32();
			break;
		case Kind.UInt:
			obj = from.ReadUInt32();
			break;
		case Kind.Long:
			obj = from.ReadInt64();
			break;
		case Kind.ULong:
			obj = from.ReadUInt64();
			break;
		case Kind.Float:
			return from.ReadSingle();
		case Kind.Double:
			return from.ReadDouble();
		case Kind.Char:
			return (char)from.ReadUInt16();
		case Kind.Nullable:
			if (!from.ReadBoolean())
			{
				return null;
			}
			return Get(r, said.Inside, (type == null) ? null : Nullable.GetUnderlyingType(type));
		case Kind.Struct:
		{
			object uninitializedObject = RuntimeHelpers.GetUninitializedObject(r.Types[said.Type].Type);
			FillFields(r, uninitializedObject);
			return uninitializedObject;
		}
		default:
			return Thing(r);
		}
		if ((object)type == null || !type.IsEnum)
		{
			return obj;
		}
		return Enum.ToObject(type, obj);
	}

	private void FillFields(Reader r, object to)
	{
		(Plan? Plan, Said[] Said) tuple = r.Ways[to.GetType()];
		Plan item = tuple.Plan;
		Said[] item2 = tuple.Said;
		for (int i = 0; i < item2.Length; i++)
		{
			Field field = item.Fields[i];
			object value = Get(r, item2[i], (field.Info == null) ? null : field.Type);
			field.Info?.SetValue(to, value);
		}
	}

	private object? Thing(Reader r)
	{
		Reader r2 = r;
		BinaryReader from = r2.From;
		int num = from.Read7BitEncodedInt();
		if (num < r2.Things.Count)
		{
			return r2.Things[num];
		}
		int at = r2.Things.Count;
		r2.Things.Add(null);
		Made made = (Made)from.ReadByte();
		switch (made)
		{
		case Made.Known:
		{
			string text = from.ReadString();
			bool num3 = from.ReadBoolean();
			_byPath.TryGetValue(text, out object value);
			if (num3)
			{
				return Keep(value ?? throw new InvalidDataException("No " + text + " any more."));
			}
			Type item3 = r2.Types[TypeId(r2)].Type;
			int num4 = (item3.IsArray ? from.Read7BitEncodedInt() : 0);
			if (value == null || value.GetType() != item3 || (value is Array array && array.Length != num4))
			{
				value = New(item3, num4);
			}
			r2.Line.Enqueue((Keep(value), item3, num4));
			return value;
		}
		case Made.Text:
			return Keep(from.ReadString());
		case Made.OfType:
			return Keep(TypeOf(from.ReadString()));
		case Made.Named:
		{
			Type item2 = r2.Types[TypeId(r2)].Type;
			return Keep(_named(item2, from.ReadString()));
		}
		case Made.Delegate:
		{
			Type item5 = r2.Types[TypeId(r2)].Type;
			Delegate @delegate = null;
			for (int num5 = from.Read7BitEncodedInt(); num5 > 0; num5--)
			{
				Type type = TypeOf(from.ReadString());
				string text2 = from.ReadString();
				object obj2 = Thing(r2);
				Type[] types = (from p in item5.GetMethod("Invoke").GetParameters()
					select p.ParameterType).ToArray();
				MethodInfo method = type.GetMethod(text2, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, types, null) ?? throw new InvalidDataException($"No {type.Name}.{text2} any more.");
				@delegate = Delegate.Combine(@delegate, (obj2 == null) ? Delegate.CreateDelegate(item5, method) : Delegate.CreateDelegate(item5, obj2, method));
			}
			return Keep(@delegate);
		}
		case Made.Boxed:
		{
			Type item4 = r2.Types[TypeId(r2)].Type;
			return Keep(Get(r2, Hear(r2), item4));
		}
		default:
		{
			Type item = r2.Types[TypeId(r2)].Type;
			int num2 = ((made == Made.Array) ? from.Read7BitEncodedInt() : 0);
			object obj = Keep(New(item, num2));
			r2.Line.Enqueue((obj, item, num2));
			return obj;
		}
		}
		object Keep(object o)
		{
			r2.Things[at] = o;
			return o;
		}
	}

	private static object New(Type type, int length)
	{
		if (!type.IsArray)
		{
			if (Gathers(type) == Made.Object)
			{
				return RuntimeHelpers.GetUninitializedObject(type);
			}
			return Activator.CreateInstance(type);
		}
		return Array.CreateInstance(type.GetElementType(), length);
	}

	private void Fill(Reader r, object o, Type type, int length)
	{
		if (o is Array array)
		{
			Type elementType = type.GetElementType();
			if (Plain(elementType))
			{
				r.From.BaseStream.ReadExactly(Raw(array));
				return;
			}
			Said said = r.Ways[type].Said[0];
			for (int i = 0; i < length; i++)
			{
				array.SetValue(Get(r, said, elementType), i);
			}
			return;
		}
		switch (Gathers(type))
		{
		case Made.Map:
		{
			IDictionary dictionary = (IDictionary)o;
			dictionary.Clear();
			Type obj = type.GetGenericArguments()[0];
			Type type3 = type.GetGenericArguments()[1];
			Type type4 = obj;
			Said obj2 = r.Ways[type].Said[0];
			Said said3 = r.Ways[type].Said[1];
			Said said4 = obj2;
			for (int num2 = r.From.Read7BitEncodedInt(); num2 > 0; num2--)
			{
				object key = Get(r, said4, type4);
				dictionary[key] = Get(r, said3, type3);
			}
			break;
		}
		case Made.List:
		case Made.Queue:
		case Made.Set:
		{
			Type type2 = type.GetGenericArguments()[0];
			Said said2 = r.Ways[type].Said[0];
			type.GetMethod("Clear").Invoke(o, null);
			MethodInfo method = type.GetMethod((Gathers(type) == Made.Queue) ? "Enqueue" : "Add");
			for (int num = r.From.Read7BitEncodedInt(); num > 0; num--)
			{
				method.Invoke(o, new object[1] { Get(r, said2, type2) });
			}
			break;
		}
		default:
			FillFields(r, o);
			break;
		}
	}
}
