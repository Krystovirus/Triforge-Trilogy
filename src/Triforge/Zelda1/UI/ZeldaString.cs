using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Zelda1.UI;

internal static class ZeldaString
{
	public static string FromBytes(byte[] bytes)
	{
		Span<char> span = stackalloc char[bytes.Length];
		for (int i = 0; i < bytes.Length; i++)
		{
			span[i] = CharFromByte(bytes[i]);
		}
		return new string(span);
	}

	public static IEnumerable<char> EnumerateBytes(IEnumerable<byte> bytes)
	{
		return bytes.Select(CharFromByte);
	}

	public static IEnumerable<int> EnumerateText(IEnumerable<char> text)
	{
		return text.Select(ByteFromChar);
	}

	public static int ByteFromChar(char c)
	{
		int? num = Words.Tile(c);
		if (num.HasValue)
		{
			return num.GetValueOrDefault();
		}
		int result;
		if (c >= 'A')
		{
			if (c >= 'a')
			{
				if (c < '\u0080')
				{
					if (c > 'z')
					{
						goto IL_0169;
					}
					result = (byte)(c - 97 + 10);
				}
				else
				{
					result = (byte)(c & -129);
				}
			}
			else
			{
				if (c > 'Z')
				{
					goto IL_0169;
				}
				result = (byte)(char.ToLower(c) - 97 + 10);
			}
		}
		else
		{
			switch (c)
			{
			case ' ':
				break;
			case ',':
				goto IL_00e3;
			case '!':
				goto IL_00eb;
			case '\'':
				goto IL_00f0;
			case '&':
				goto IL_00f5;
			case '.':
				goto IL_00fa;
			case '"':
				goto IL_00ff;
			case '?':
				goto IL_0104;
			case '-':
				goto IL_0109;
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
				goto IL_010e;
			case '(':
				goto IL_0131;
			case ')':
				goto IL_0139;
			case ':':
				goto IL_0141;
			case '%':
				goto IL_0149;
			case '/':
				goto IL_0151;
			case '<':
				goto IL_0159;
			case '>':
				goto IL_0161;
			default:
				goto IL_0169;
			}
			result = 36;
		}
		goto IL_016c;
		IL_0169:
		result = 46;
		goto IL_016c;
		IL_016c:
		return result;
		IL_0104:
		result = 46;
		goto IL_016c;
		IL_00eb:
		result = 41;
		goto IL_016c;
		IL_00ff:
		result = 45;
		goto IL_016c;
		IL_0149:
		result = 259;
		goto IL_016c;
		IL_00f5:
		result = 43;
		goto IL_016c;
		IL_00f0:
		result = 42;
		goto IL_016c;
		IL_0131:
		result = 256;
		goto IL_016c;
		IL_0139:
		result = 257;
		goto IL_016c;
		IL_00e3:
		result = 40;
		goto IL_016c;
		IL_0109:
		result = 98;
		goto IL_016c;
		IL_00fa:
		result = 44;
		goto IL_016c;
		IL_0151:
		result = 260;
		goto IL_016c;
		IL_010e:
		result = (byte)(c - 48);
		goto IL_016c;
		IL_0141:
		result = 258;
		goto IL_016c;
		IL_0159:
		result = 261;
		goto IL_016c;
		IL_0161:
		result = 262;
		goto IL_016c;
	}

	public static char CharFromByte(byte b)
	{
		if (b > 9)
		{
			return b switch
			{
				96 => ' ', 
				36 => ' ', 
				40 => ',', 
				41 => '!', 
				42 => '\'', 
				43 => '&', 
				44 => '.', 
				45 => '"', 
				46 => '?', 
				98 => '-', 
				_ => (char)(b + 97 - 10), 
			};
		}
		return (char)(b + 48);
	}
}
