using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;

namespace Triforge.Zelda2;

public sealed class Zelda2Code
{
	internal sealed class Held
	{
		private readonly byte[]? _from;

		private readonly MemoryStream _to;

		private int _at;

		public byte[] Made => _to.ToArray();

		public Held(byte[]? from)
		{
			_from = from;
			_to = new MemoryStream();
		}

		public void Bytes(Span<byte> v)
		{
			if (_from == null)
			{
				_to.Write(v);
				return;
			}
			_from.AsSpan(_at, v.Length).CopyTo(v);
			_at += v.Length;
		}

		public void Byte(ref byte v)
		{
			Bytes(new Span<byte>(ref v));
		}

		public void Flag(ref bool v)
		{
			byte v2 = (v ? ((byte)1) : ((byte)0));
			Byte(ref v2);
			v = v2 != 0;
		}

		public void Number(ref int v)
		{
			Span<byte> span = stackalloc byte[4];
			BinaryPrimitives.WriteInt32LittleEndian(span, v);
			Bytes(span);
			v = BinaryPrimitives.ReadInt32LittleEndian(span);
		}
	}

	public readonly byte[] R = new byte[2048];

	public readonly byte[] Kept = new byte[8192];

	private readonly byte[] _prg;

	private byte A;

	private byte X;

	private byte Y;

	private byte S;

	private byte T;

	private bool C;

	private bool V;

	private bool _c;

	private byte _n;

	private byte _z;

	private int _to;

	private int _padAt;

	public const int Files = 29696;

	public const int FilesSize = 1024;

	private readonly byte[] _keptR = new byte[2048];

	private readonly byte[] _keptKept = new byte[8192];

	private bool _beside;

	private int _told;

	private int _bits;

	public Screen Screen { get; }

	public Zelda2Sound Sound { get; }

	public byte Pad { get; set; }

	public int Bank { get; private set; }

	public bool KeptChanged { get; set; }

	private byte Flags
	{
		get
		{
			return (byte)((_n & 0x80u) | (V ? 64u : 0u) | 0x30u | ((_z == 0) ? 2u : 0u) | (C ? 1u : 0u));
		}
		set
		{
			_n = value;
			V = (value & 0x40) != 0;
			_z = (byte)((uint)(~value) & 2u);
			C = (value & 1) != 0;
		}
	}

	private void ChandeliersInNorthCastle_080E5()
	{
		A = R[1799];
		A |= R[1377];
		A |= R[1798];
		_n = (_z = A);
		At_080EE();
	}

	private void At_080EE()
	{
		if (_z == 0)
		{
			X = 15;
			do
			{
				A = Read(32981 + X);
				R[592 + X] = A;
				X--;
			}
			while (X < 128);
			A = R[18];
			A &= 4;
			if (A == 0)
			{
				A = 65;
				R[594] = A;
				R[602] = A;
			}
			A = 88;
			C = true;
			Sub(R[1836]);
			R[595] = A;
			R[599] = A;
			A = 1;
			SubOnly(R[1834]);
			if (A != 0)
			{
				A = 248;
				R[592] = A;
				R[596] = A;
			}
			A = 160;
			C = true;
			Sub(R[1836]);
			R[603] = A;
			R[607] = A;
			A = 1;
			Sub(R[1834]);
			_n = (_z = A);
			if (A != 0)
			{
				A = 248;
				_n = (_z = A);
				R[600] = A;
				R[604] = A;
			}
		}
		Back();
	}

	private void At_08140()
	{
		A = 5;
		R[1829] = A;
		R[1853]++;
		_n = (_z = R[1853]);
		Back();
	}

	private void InitializationStuff_08149()
	{
		A = 15;
		_n = (_z = A);
		From(33101);
		ConfigureMMC1_7FF9D();
		if (_to != 33101)
		{
			return;
		}
		A = 16;
		_n = (_z = A);
		From(33106);
		SwapCHR_7FFB1();
		if (_to != 33106)
		{
			return;
		}
		From(33109);
		TurnPalacesIntoStoneBank1_7E01B();
		if (_to != 33109)
		{
			return;
		}
		A = 252;
		R[129] = A;
		A = 4;
		R[1378] = A;
		A = R[116];
		C = true;
		SubOnly(8);
		R[118] = A;
		A = R[115];
		C = true;
		Sub(11);
		_n = (_z = A);
		R[117] = A;
		From(33135);
		At_7DF01();
		if (_to == 33135)
		{
			A = R[115];
			C = true;
			Sub(7);
			_n = (_z = A);
			From(33143);
			At_7DF3F();
			if (_to == 33143)
			{
				A <<= 1;
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				_n = (_z = A);
				At_0817B();
			}
		}
	}

	private void At_0817B()
	{
		A <<= 1;
		R[252] = A;
		A = R[118];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		R[253] = A;
		A = Y;
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 2;
		R[1863] = A;
		A = 0;
		R[125] = A;
		R[126] = A;
		R[1868] = A;
		R[112] = A;
		R[128] = A;
		R[1896] = A;
		A = 23;
		R[113] = A;
		A = 10;
		_n = (_z = A);
		At_081A3();
	}

	private void At_081A3()
	{
		R[1829] = A;
		R[1830]++;
		R[1846]++;
		_n = (_z = R[1846]);
		Back();
	}

	private void At_081B1()
	{
		From(33203);
		At_08222();
		if (_to != 33203)
		{
			return;
		}
		From(33206);
		At_081F6();
		if (_to != 33206)
		{
			return;
		}
		if (_z != 0)
		{
			C = A >= 240;
			_n = (_z = (byte)(A - 240));
			if (A < 240)
			{
				At_081BD();
				return;
			}
		}
		R[1830]++;
		A = 6;
		R[1896] = A;
		A = 6;
		_n = (_z = A);
		R[1846] = A;
		R[1962] = A;
		Back();
	}

	private void At_081BD()
	{
		From(33215);
		At_08728();
		if (_to == 33215)
		{
			A = 69;
			R[513] = A;
			A = 71;
			R[517] = A;
			Y = R[1961];
			A = Read(33198 + Y);
			R[514] = A;
			R[518] = A;
			C = Y >= 1;
			_n = (_z = (byte)(Y - 1));
			if (Y == 1)
			{
				A = 71;
				R[513] = A;
				A = 69;
				_n = (_z = A);
				R[517] = A;
			}
			Back();
		}
	}

	private void At_081F6()
	{
		Y = R[1961];
		R[1378] = Y;
		A = R[129];
		C = false;
		Add(Read(33196 + Y));
		_n = (_z = A);
		R[129] = A;
		Back();
	}

	private void At_08207()
	{
		R[128]++;
		_n = (_z = R[128]);
		From(33291);
		At_081F6();
		if (_to != 33291)
		{
			return;
		}
		From(33294);
		At_081BD();
		if (_to != 33294)
		{
			return;
		}
		From(33297);
		At_08222();
		if (_to == 33297)
		{
			Y = R[1961];
			X = Read(33284 + Y);
			C = X >= R[128];
			_n = (_z = (byte)(X - R[128]));
			if (X != R[128])
			{
				At_08221();
				return;
			}
			A = 5;
			_n = (_z = A);
			R[1846] = A;
			At_08221();
		}
	}

	private void At_08221()
	{
		Back();
	}

	private void At_08222()
	{
		A = R[18];
		A &= 15;
		_n = (_z = A);
		if (A != 0)
		{
			At_08221();
		}
		else
		{
			Back();
		}
	}

	private void Overworld1_08284()
	{
		A = R[1798];
		if (A == 0)
		{
			A = R[115];
			C = A >= 60;
			if (A < 60)
			{
				goto IL_005d;
			}
		}
		A = R[38];
		if (A != 0)
		{
			goto IL_005d;
		}
		goto IL_008f;
		IL_0189:
		Back();
		return;
		IL_008f:
		A = R[115];
		R[1] = A;
		A = R[116];
		_n = (_z = A);
		R[0] = A;
		From(33442);
		OverworldBoundariesMountainOrWaterBank1_7DFEF();
		if (_to != 33442)
		{
			return;
		}
		A = R[2];
		Y = 6;
		do
		{
			T = Read(33329 + Y);
			C = A >= T;
			_z = (byte)(A - T);
			if (_z != 0)
			{
				Y--;
				_n = (_z = Y);
				continue;
			}
			A = R[38];
			if (A != 0)
			{
				A = Read(33343 + Y);
				R[1302] = A;
			}
			A = R[1308];
			A &= 3;
			R[0] = A;
			R[11] = Y;
			A = Read(33336 + Y);
			A <<= 1;
			A <<= 1;
			A |= 3;
			R[9] = A;
			X = 7;
			R[128] = X;
			A = 3;
			R[10] = A;
			A = Y;
			A <<= 1;
			A <<= 1;
			Y = A;
			Y--;
			do
			{
				A = R[1307];
				C = A >= Read(33357 + Y);
				if (C)
				{
					break;
				}
				Y--;
			}
			while (Y != 0);
			A = Y;
			A &= 3;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			A |= 3;
			R[8] = A;
			while (true)
			{
				A = R[(byte)(130 + X)];
				if (A != 0)
				{
					R[128]--;
					X--;
					_n = (_z = X);
					if (X >= 128)
					{
						Back();
						return;
					}
					continue;
				}
				A = R[0];
				C = A >= R[10];
				if (A != R[10])
				{
					Y = R[9];
					A = Read(33321 + Y);
					A &= 240;
					C = false;
					AddOnly(R[127]);
					R[(byte)(42 + X)] = A;
					A = Read(33321 + Y);
					A <<= 1;
					A <<= 1;
					A <<= 1;
					A <<= 1;
					C = false;
					Add(R[253]);
					R[(byte)(78 + X)] = A;
					Y = R[11];
					A = Read(33350 + Y);
					R[1294 + X] = A;
					Y = R[8];
					A = Read(33381 + Y);
					R[(byte)(130 + X)] = A;
				}
				R[8]--;
				R[9]--;
				R[10]--;
				_n = (_z = R[10]);
				if (R[10] >= 128)
				{
					break;
				}
				X--;
				_n = (_z = X);
				R[128] = X;
				if (_n >= 128)
				{
					break;
				}
			}
			Back();
			return;
		}
		while (Y != 0);
		goto IL_0189;
		IL_005d:
		A = R[1302];
		_n = (_z = A);
		if (A == 0)
		{
			goto IL_008f;
		}
		goto IL_0189;
	}

	private void At_08336()
	{
		Round_08336(0);
	}

	private void At_08368()
	{
		Round_08336(1);
	}

	private void At_083A1()
	{
		Round_08336(2);
	}

	private void At_083AB()
	{
		Round_08336(3);
	}

	private void At_0840B()
	{
		Round_08336(4);
	}

	private void At_08412()
	{
		Round_08336(5);
	}

	private void Round_08336(int at)
	{
		switch (at)
		{
		case 0:
			A = R[1294 + X];
			if (A != 0)
			{
				A = R[(byte)(130 + X)];
				if (A != 0)
				{
					A = X;
					A <<= 1;
					A <<= 1;
					A <<= 1;
					A <<= 1;
					Y = A;
					A = R[(byte)(42 + X)];
					C = false;
					AddOnly(R[1389 + X]);
					R[(byte)(42 + X)] = A;
					C = true;
					SubOnly(R[127]);
					R[640 + Y] = A;
					R[644 + Y] = A;
					A = R[(byte)(78 + X)];
					C = false;
					AddOnly(R[1397 + X]);
					R[(byte)(78 + X)] = A;
					C = true;
					SubOnly(R[253]);
					R[643 + Y] = A;
					C = false;
					goto case 1;
				}
			}
			goto case 4;
		case 1:
			AddOnly(8);
			R[647 + Y] = A;
			A = X;
			Push(A);
			A = R[18];
			A &= 8;
			A >>= 1;
			A >>= 1;
			R[7] = A;
			A = R[(byte)(130 + X)];
			X = A;
			X--;
			A = Read(33409 + X);
			R[642 + Y] = A;
			R[646 + Y] = A;
			A = X;
			A <<= 1;
			A <<= 1;
			C = false;
			Add(R[7]);
			X = A;
			A = Read(33397 + X);
			R[641 + Y] = A;
			A = Read(33398 + X);
			R[645 + Y] = A;
			A = Pull();
			X = A;
			A = R[7];
			if (A != 0)
			{
				A = R[(byte)(130 + X)];
				_z = (byte)(A - 2);
				goto case 2;
			}
			goto case 3;
		case 2:
			if (_z == 0)
			{
				A = 66;
				R[642 + Y] = A;
				R[646 + Y] = A;
			}
			goto case 3;
		case 3:
			A = R[640 + Y];
			if (A >= 100 && A < 118)
			{
				A = R[643 + Y];
				if (A >= 122)
				{
					C = A >= 134;
					if (A < 134)
					{
						A = R[112];
						_n = (_z = A);
						Push(A);
						From(33734);
						BlockedByTileOrNotRoutine_0870F();
						if (_to != 33734)
						{
							break;
						}
						A = Pull();
						R[112] = A;
						X = R[128];
						if (!C)
						{
							A = R[1379];
							if (A >= 4 && A != 13)
							{
								Y = byte.MaxValue;
								R[1864] = Y;
								Y++;
								R[1882] = Y;
								A = 1;
								Y = R[(byte)(130 + X)];
								C = Y >= 3;
								if (Y != 3)
								{
									R[1882] = Y;
									C = (A & 1) != 0;
									A >>= 1;
								}
								R[1881] = A;
								A = Pull();
								A = Pull();
								A = 2;
								R[238] = A;
								R[1964]++;
								_n = (_z = R[1964]);
								At_085D5();
								break;
							}
						}
					}
				}
			}
			A = R[640 + Y];
			C = A >= 248;
			if (A < 248)
			{
				A = R[643 + Y];
				C = A >= 248;
				if (A < 248)
				{
					goto case 5;
				}
			}
			goto case 4;
		case 4:
			A = 0;
			R[(byte)(130 + X)] = A;
			R[1294 + X] = A;
			goto case 5;
		case 5:
			X--;
			_n = (_z = X);
			R[128] = X;
			if (_n >= 128)
			{
				Back();
				break;
			}
			goto case 0;
		}
	}

	private void At_0841B()
	{
		A = R[18];
		A &= 15;
		if (A == 0)
		{
			X = 7;
			do
			{
				A = 0;
				R[1389 + X] = A;
				R[1397 + X] = A;
				A = R[(byte)(130 + X)];
				if (A == 0)
				{
					goto IL_00c0;
				}
				A = R[(byte)(130 + X)];
				if (A < 3)
				{
					A = R[18];
					C = A >= 64;
					if (A >= 64)
					{
						A = 112;
						SubOnly(R[(byte)(42 + X)]);
						C = false;
						AddOnly(R[127]);
						C = false;
						AddOnly(16);
						if (A < 32)
						{
							Y = 1;
							A = R[(byte)(78 + X)];
							C = true;
							Sub(R[253]);
							C = A >= R[515];
							if (A >= R[515])
							{
								Y = byte.MaxValue;
							}
							A = Y;
							R[1397 + X] = A;
						}
						else
						{
							A = R[515];
							C = true;
							SubOnly(R[(byte)(78 + X)]);
							C = false;
							AddOnly(R[253]);
							C = false;
							AddOnly(16);
							if (A >= 32)
							{
								goto IL_030f;
							}
							Y = 1;
							A = R[(byte)(42 + X)];
							C = true;
							Sub(R[127]);
							C = A >= 112;
							if (A >= 112)
							{
								Y = byte.MaxValue;
							}
							A = Y;
							R[1389 + X] = A;
						}
						goto IL_00c0;
					}
				}
				goto IL_030f;
				IL_00c0:
				X--;
				continue;
				IL_030f:
				Y = 1;
				A = R[1307 + X];
				if (A >= 128)
				{
					Y = byte.MaxValue;
				}
				A &= 4;
				if (A == 0)
				{
					A = Y;
					R[1389 + X] = A;
					C = false;
					Add(R[(byte)(42 + X)]);
					R[(byte)(42 + X)] = A;
				}
				else
				{
					A = Y;
					R[1397 + X] = A;
					C = false;
					Add(R[(byte)(78 + X)]);
					R[(byte)(78 + X)] = A;
				}
				goto IL_00c0;
			}
			while (X < 128);
		}
		X = 7;
		_n = (_z = X);
		R[128] = X;
		At_08336();
	}

	private void Overworld2_084BF()
	{
		Y = R[1378];
		A = R[115];
		C = false;
		AddOnly(Read(33974 + Y));
		R[117] = A;
		R[1] = A;
		A = R[116];
		C = false;
		Add(Read(33965 + Y));
		_n = (_z = A);
		R[118] = A;
		From(34006);
		At_08A0D();
		if (_to != 34006)
		{
			return;
		}
		A = R[1384];
		if (A != 0)
		{
			A = R[1383];
			_n = (_z = A);
			if (A == 0)
			{
				A = R[116];
				R[0] = A;
				A = R[115];
				_n = (_z = A);
				R[1] = A;
				From(34027);
				CheckForHiddenPalaceSpotBank1_7DFF8();
				if (_to != 34027)
				{
					return;
				}
				A = 0;
				_n = (_z = A);
				R[1384] = A;
			}
			Back();
			return;
		}
		A = R[245];
		A &= 128;
		if (A != 0)
		{
			A = R[1379];
			C = A >= 14;
			if (A != 14)
			{
				C = A >= 6;
				if (A != 6)
				{
					goto IL_0289;
				}
			}
			A = R[1931];
			if (A != 0)
			{
				A = 4;
				_n = (_z = A);
				R[237] = A;
				At_0850C();
				return;
			}
		}
		goto IL_0289;
		IL_0289:
		A = R[245];
		A &= 64;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1929];
			_n = (_z = A);
			if (A != 0)
			{
				A = 8;
				_n = (_z = A);
				R[236] = A;
				R[1383] = A;
				R[1384] = A;
			}
		}
		Back();
	}

	private void At_0850C()
	{
		From(34062);
		At_7E024();
		if (_to == 34062)
		{
			At_7DFD2();
		}
	}

	private void Overworld3_08558()
	{
		A = 0;
		R[1964] = A;
		R[1965] = A;
		R[1833]++;
		_n = (_z = R[1833]);
		From(34149);
		Overworld1_08284();
		if (_to != 34149)
		{
			return;
		}
		From(34152);
		At_0841B();
		if (_to != 34152)
		{
			return;
		}
		From(34155);
		At_08726();
		if (_to != 34155)
		{
			return;
		}
		A = R[125];
		_n = (_z = A);
		if (A != 0)
		{
			At_086AF();
			return;
		}
		From(34165);
		Overworld2_084BF();
		if (_to != 34165)
		{
			return;
		}
		A = R[112];
		_n = (_z = A);
		if (A != 0)
		{
			From(34175);
			At_08A07();
			if (_to != 34175)
			{
				return;
			}
			X = 61;
			while (true)
			{
				A = Read(27136 + X);
				A &= 127;
				C = A >= R[115];
				if (A == R[115])
				{
					A = Read(27199 + X);
					A &= 63;
					C = A >= R[116];
					if (A == R[116])
					{
						goto IL_0236;
					}
				}
				X--;
				if (X < 128)
				{
					continue;
				}
				if (X >= 128)
				{
					break;
				}
				goto IL_0236;
				IL_0236:
				if (X == 41)
				{
					A = R[1798];
					C = A >= 1;
					if (A != 1)
					{
						A = R[1927];
						if (A == 0)
						{
							break;
						}
					}
				}
				R[1864] = X;
				X = 1;
				do
				{
					A = R[116];
					T = Read(34088 + X);
					C = A >= T;
					_z = (byte)(A - T);
					if (_z == 0)
					{
						A = R[115];
						T = Read(34090 + X);
						C = A >= T;
						_z = (byte)(A - T);
						if (_z == 0)
						{
							X++;
							R[1961] = X;
							A = 192;
							R[236] = A;
							A <<= 1;
							R[129] = A;
							C = (A & 0x80) != 0;
							A <<= 1;
							R[1833] = A;
							A = 23;
							_n = (_z = A);
							R[1846] = A;
							if (_z != 0)
							{
								At_085FB();
								return;
							}
						}
					}
					X--;
					_n = (_z = X);
				}
				while (X < 128);
				At_085D5();
				return;
			}
		}
		A = R[247];
		A &= 15;
		_n = (_z = A);
		if (A == 0)
		{
			At_08600();
			return;
		}
		R[112] = A;
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			A = 1;
			R[1378] = A;
			R[116]++;
			_n = (_z = R[116]);
			From(34325);
			BlockedByTileOrNotRoutine_0870F();
			if (_to == 34325)
			{
				if (C)
				{
					R[116]--;
					_n = (_z = R[116]);
					Back();
				}
				else
				{
					A = R[116];
					Add(7);
					_n = (_z = A);
					At_0861F();
				}
			}
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			A = 2;
			R[1378] = A;
			R[116]--;
			_n = (_z = R[116]);
			From(34374);
			BlockedByTileOrNotRoutine_0870F();
			if (_to == 34374)
			{
				At_08647();
			}
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			A = 4;
			R[1378] = A;
			R[115]++;
			_n = (_z = R[115]);
			From(34423);
			BlockedByTileOrNotRoutine_0870F();
			if (_to != 34423)
			{
				return;
			}
			if (C)
			{
				R[115]--;
				_n = (_z = R[115]);
				Back();
				return;
			}
			A = R[116];
			SubOnly(7);
			R[118] = A;
			A = R[115];
			C = false;
			Add(11);
			_n = (_z = A);
			R[117] = A;
			From(34444);
			At_7DF01();
			if (_to == 34444)
			{
				At_086AF();
			}
			return;
		}
		A = 8;
		R[1378] = A;
		R[115]--;
		_n = (_z = R[115]);
		From(34457);
		BlockedByTileOrNotRoutine_0870F();
		if (_to != 34457)
		{
			return;
		}
		if (C)
		{
			R[115]++;
			_n = (_z = R[115]);
			At_0869E();
			return;
		}
		A = R[116];
		SubOnly(7);
		R[118] = A;
		A = R[115];
		C = true;
		Sub(11);
		_n = (_z = A);
		R[117] = A;
		From(34478);
		At_7DF01();
		if (_to == 34478)
		{
			At_086AF();
		}
	}

	private void At_085D5()
	{
		Y = R[1798];
		if (Y != 0)
		{
			A = R[115];
			T = Read(34131 + Y);
			C = A >= T;
			_z = (byte)(A - T);
			if (_z == 0)
			{
				A = R[116];
				T = Read(34133 + Y);
				C = A >= T;
				_z = (byte)(A - T);
				if (_z == 0)
				{
					R[1965] = A;
				}
			}
		}
		A = 0;
		R[1833] = A;
		R[1830]++;
		R[1846]++;
		A = 6;
		_n = (_z = A);
		R[1896] = A;
		At_085FB();
	}

	private void At_085FB()
	{
		A = 0;
		_n = (_z = A);
		R[1868] = A;
		At_08600();
	}

	private void At_08600()
	{
		Back();
	}

	private void At_0861F()
	{
		R[118] = A;
		A = R[115];
		C = true;
		Sub(11);
		_n = (_z = A);
		R[117] = A;
		From(34346);
		At_7DF01();
		if (_to != 34346)
		{
			return;
		}
		A = R[119];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			R[117]--;
			A = R[117];
			_n = (_z = A);
			From(34358);
			At_7DF01();
			if (_to != 34358)
			{
				return;
			}
		}
		At_086AF();
	}

	private void At_08647()
	{
		if (C)
		{
			R[116]++;
			_n = (_z = R[116]);
			Back();
			return;
		}
		A = R[116];
		SubOnly(7);
		R[118] = A;
		A = R[115];
		C = true;
		Sub(11);
		_n = (_z = A);
		R[117] = A;
		From(34395);
		At_7DF01();
		if (_to != 34395)
		{
			return;
		}
		A = R[119];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			R[117]--;
			A = R[117];
			_n = (_z = A);
			From(34407);
			At_7DF01();
			if (_to != 34407)
			{
				return;
			}
		}
		At_086AF();
	}

	private void At_0869E()
	{
		Back();
	}

	private void At_086AF()
	{
		A = R[1379];
		if (A == 7)
		{
			A = R[18];
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				At_0869E();
				return;
			}
		}
		R[125]--;
		R[38]++;
		A = R[1378];
		A &= 3;
		if (A != 0)
		{
			R[253]--;
			C = (A & 1) != 0;
			A >>= 1;
			if (C)
			{
				R[253]++;
				R[253]++;
			}
			A = R[117];
			R[1] = A;
			A = R[125];
			C = A >= 14;
			_n = (_z = (byte)(A - 14));
			if (A >= 14)
			{
				At_088B2();
				return;
			}
			A = R[126];
			_n = (_z = A);
			From(35025);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
			return;
		}
		A = R[1378];
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			R[252]++;
			R[127]++;
			A = R[252];
			C = A >= 240;
			if (A != 240)
			{
				goto IL_02e3;
			}
			A = 0;
			_z = A;
			R[252] = A;
			if (_z == 0)
			{
				goto IL_02b0;
			}
		}
		R[252]--;
		R[127]--;
		A = R[252];
		C = A >= byte.MaxValue;
		if (A == byte.MaxValue)
		{
			A = 239;
			R[252] = A;
			goto IL_02b0;
		}
		goto IL_02e3;
		IL_02e3:
		A = R[118];
		R[0] = A;
		A = R[117];
		_n = (_z = A);
		R[1] = A;
		At_088B3();
		return;
		IL_02b0:
		A = R[1863];
		A ^= 2;
		R[1863] = A;
		goto IL_02e3;
	}

	private void BlockedByTileOrNotRoutine_0870F()
	{
		From(34577);
		At_08A07();
		if (_to != 34577)
		{
			return;
		}
		if (A == 13)
		{
			Y = R[1928];
			_n = (_z = Y);
			if (Y != 0)
			{
				goto IL_008e;
			}
		}
		C = A >= 11;
		_n = (_z = (byte)(A - 11));
		if (A >= 11)
		{
			A = 0;
			_n = (_z = A);
			R[112] = A;
			Back();
			return;
		}
		goto IL_008e;
		IL_008e:
		C = false;
		Back();
	}

	private void At_08726()
	{
		A = 132;
		_n = (_z = A);
		At_08728();
	}

	private void At_08728()
	{
		R[515] = A;
		C = false;
		Add(8);
		R[519] = A;
		A = 109;
		R[512] = A;
		R[516] = A;
		A = 245;
		R[517] = A;
		A = 64;
		R[518] = A;
		A = R[1378];
		if (A < 4)
		{
			C = (A & 1) != 0;
			A >>= 1;
			A = 0;
			A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
			C = (A & 1) != 0;
			A >>= 1;
			R[514] = A;
			X = 119;
			A = R[125];
			_n = A;
			if (A != 0)
			{
				A &= 8;
				_n = A;
				if (A == 0)
				{
					X--;
					X--;
					_n = X;
				}
			}
			R[513] = X;
			if (_n < 128)
			{
				goto IL_026d;
			}
		}
		X = 123;
		C = A >= 4;
		if (A != 4)
		{
			X--;
			X--;
		}
		R[513] = X;
		X = 64;
		A = R[125];
		if (A != 0)
		{
			A &= 8;
			if (A == 0)
			{
				X = A;
			}
		}
		R[514] = X;
		goto IL_026d;
		IL_026d:
		X = 14;
		Y = 0;
		_n = (_z = Y);
		R[0] = Y;
		At_08782();
	}

	private void At_08782()
	{
		Round_08782(0);
	}

	private void At_0879B()
	{
		Round_08782(1);
	}

	private void Round_08782(int at)
	{
		if (at == 0)
		{
			goto IL_000b;
		}
		if (at != 1)
		{
			return;
		}
		goto IL_00b7;
		IL_000b:
		A = R[0];
		R[520 + Y] = A;
		C = false;
		Add(16);
		R[0] = A;
		A = byte.MaxValue;
		R[521 + Y] = A;
		A = 248;
		R[523 + Y] = A;
		A = 1;
		R[522 + Y] = A;
		goto IL_00b7;
		IL_00b7:
		Y++;
		Y++;
		Y++;
		Y++;
		X--;
		_n = (_z = X);
		if (X >= 128)
		{
			Back();
			return;
		}
		goto IL_000b;
	}

	private void Overworld4_087F3()
	{
		A = 0;
		R[14] = A;
		A = 124;
		R[15] = A;
		Y = 0;
		_z = Y;
		R[0] = Y;
		if (_z != 0)
		{
			goto IL_0056;
		}
		goto IL_00a6;
		IL_0056:
		X = 0;
		R[3] = X;
		Y = 0;
		_n = (_z = Y);
		From(34825);
		At_08C30();
		if (_to != 34825)
		{
			return;
		}
		goto IL_00a6;
		IL_00a6:
		X = R[0];
		A = Y;
		C = false;
		Add(R[14]);
		R[14] = A;
		Write(24576 + X, A);
		A = R[15];
		Add(0);
		R[15] = A;
		Write(24577 + X, A);
		X++;
		X++;
		R[0] = X;
		A = X;
		A >>= 1;
		C = A >= 75;
		if (A == 75)
		{
			A = 0;
			R[126] = A;
			while (true)
			{
				A = R[118];
				R[0] = A;
				A = R[117];
				_n = (_z = A);
				R[1] = A;
				From(34870);
				At_088B3();
				if (_to != 34870)
				{
					return;
				}
				A = 2;
				R[0] = A;
				A = 3;
				_n = (_z = A);
				R[1] = A;
				From(34881);
				At_7D2EC();
				if (_to != 34881)
				{
					return;
				}
				A = 0;
				R[769] = A;
				A = byte.MaxValue;
				R[770] = A;
				A = R[126];
				C = A >= 6;
				if (A == 6)
				{
					R[117]++;
					A = R[117];
					_n = (_z = A);
					From(34904);
					At_7DF3F();
					if (_to != 34904)
					{
						return;
					}
					R[0] = A;
					A = Y;
					A <<= 1;
					A <<= 1;
					A <<= 1;
					C = (A & 0x80) != 0;
					A <<= 1;
					A |= R[0];
					_n = (_z = A);
					R[119] = A;
					From(34918);
					At_7C1B6();
					if (_to != 34918)
					{
						return;
					}
					X = 0;
					R[126] = X;
					R[113]--;
					if (R[113] == 0)
					{
						break;
					}
				}
			}
			Y = 7;
			do
			{
				R[(byte)(130 + Y)] = X;
				Y--;
			}
			while (Y < 128);
			X++;
			R[38] = X;
			A = 8;
			_n = (_z = A);
			R[1302] = A;
			From(34944);
			At_08A07();
			if (_to != 34944)
			{
				return;
			}
			A = R[1962];
			A |= R[1965];
			if (A == 0)
			{
				A = R[1798];
				A |= R[1864];
				if (A != 0)
				{
					A = 2;
					R[235] = A;
				}
				X = 0;
				R[234] = X;
				A = R[1513];
				R[238] = A;
			}
			A = 4;
			Y = R[1962];
			_n = (_z = Y);
			if (Y != 0)
			{
				X = 0;
				R[1962] = X;
				R[1830] = X;
				A = 24;
				_n = (_z = A);
			}
			R[1846] = A;
			At_088B2();
			return;
		}
		goto IL_0056;
	}

	private void At_088B2()
	{
		Back();
	}

	private void At_088B3()
	{
		A = R[126];
		_n = (_z = A);
		From(35000);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void DefineOverworldBoundariesMountainOrWater_088E8()
	{
		A = R[1378];
		C = (A & 1) != 0;
		A >>= 1;
		if (!C)
		{
			R[122]++;
		}
		X = 23;
		A = 12;
		Y = R[1798];
		if (Y < 2)
		{
			Y = R[118];
			_n = (byte)(Y - 12);
			if (_n >= 128)
			{
				A = 11;
			}
		}
		do
		{
			R[1232 + X] = A;
			X--;
		}
		while (X < 128);
		A = R[121];
		R[123] = A;
		A = R[122];
		R[124] = A;
		A = R[117];
		C = true;
		Sub(30);
		R[10] = A;
		A = R[118];
		C = A >= 64;
		if (A < 64)
		{
			X = 0;
			do
			{
				A = R[10];
				C = A >= 75;
				_n = (_z = (byte)(A - 75));
				if (A < 75)
				{
					From(35112);
					At_08C48();
					if (_to != 35112)
					{
						return;
					}
					A = byte.MaxValue;
					_n = (_z = A);
					R[3] = A;
					do
					{
						From(35119);
						At_7E001();
						if (_to != 35119)
						{
							return;
						}
						Y++;
						C = A >= R[118];
						_n = (_z = (byte)(A - R[118]));
					}
					while (A < R[118]);
					A = R[2];
					R[1232 + X] = A;
				}
				R[10]++;
				X++;
				C = X >= 24;
			}
			while (X != 24);
		}
		R[126]++;
		A = 0;
		_n = (_z = A);
		R[23] = A;
		Back();
	}

	private void OverworldRedrawingHorizontalMovement_08948()
	{
		A = R[121];
		R[770] = A;
		R[14] = A;
		A = R[122];
		R[771] = A;
		R[15] = A;
		A = 0;
		R[6] = A;
		A = R[23];
		R[7] = A;
		while (true)
		{
			X = R[7];
			A = R[1232 + X];
			A <<= 1;
			A <<= 1;
			X = A;
			A = R[1378];
			A >>= 1;
			if (A == 0)
			{
				goto IL_0158;
			}
			A = R[126];
			A &= 4;
			if (A == 0)
			{
				X++;
				X++;
				if (X == 0)
				{
					goto IL_0158;
				}
			}
			goto IL_019c;
			IL_02f1:
			R[126] = A;
			A = R[1378];
			C = (A & 1) != 0;
			A >>= 1;
			if (A != 0)
			{
				R[124]--;
			}
			else
			{
				R[124]++;
			}
			A = R[123];
			R[121] = A;
			A = R[124];
			_n = (_z = A);
			R[122] = A;
			Back();
			return;
			IL_019c:
			do
			{
				Y = R[6];
				A = Read(34723 + X);
				R[773 + Y] = A;
				R[6]++;
				X++;
				A = X;
				A &= 1;
			}
			while (A != 0);
			R[7]++;
			A = R[7];
			if (A == 24)
			{
				A = R[6];
				A |= 128;
				R[772] = A;
				A = byte.MaxValue;
				R[774 + Y] = A;
				A = R[126];
				A &= 4;
				if (A == 0)
				{
					R[23] = A;
					A = 4;
					if (A != 0)
					{
						goto IL_02f1;
					}
				}
				A = 7;
				goto IL_02f1;
			}
			A = R[15];
			C = false;
			Add(64);
			R[15] = A;
			A = R[14];
			Add(0);
			R[14] = A;
			A &= 3;
			if (A == 3)
			{
				A = R[15];
				A &= 240;
				C = A >= 192;
				if (A >= 192)
				{
					break;
				}
			}
			continue;
			IL_0158:
			A = R[126];
			A &= 4;
			if (A != 0)
			{
				X++;
				X++;
			}
			goto IL_019c;
		}
		A = R[6];
		A |= 128;
		R[772] = A;
		A = byte.MaxValue;
		R[774 + Y] = A;
		A = R[122];
		A &= 31;
		R[122] = A;
		A = R[121];
		A ^= 8;
		A &= 248;
		R[121] = A;
		A = R[7];
		R[23] = A;
		R[126]++;
		_n = (_z = R[126]);
		Back();
	}

	private void At_08A07()
	{
		A = R[115];
		R[1] = A;
		A = R[116];
		_n = (_z = A);
		At_08A0D();
	}

	private void At_08A0D()
	{
		R[0] = A;
		From(35345);
		OverworldBoundariesMountainOrWaterBank1_7DFEF();
		if (_to == 35345)
		{
			A = R[2];
			_n = (_z = A);
			R[1379] = A;
			Back();
		}
	}

	private void Overworld6_08A1A()
	{
		A = R[1378];
		A &= 4;
		if (A != 0)
		{
			A = R[119];
			A &= 15;
			if (A != 14)
			{
				C = (A & 1) != 0;
				A >>= 1;
				_n = (_z = A);
				if (!C)
				{
					goto IL_0092;
				}
				goto IL_0110;
			}
		}
		A = R[119];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			goto IL_0092;
		}
		goto IL_0110;
		IL_0110:
		From(35384);
		At_08A4B();
		if (_to == 35384)
		{
			A = R[1378];
			A &= 4;
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			Y = A;
			A = R[117];
			Add(Read(35352 + Y));
			_n = (_z = A);
			R[1] = A;
			At_08BFE();
		}
		return;
		IL_0092:
		A = 6;
		_n = (_z = A);
		R[126] = A;
		Back();
	}

	private void At_08A4B()
	{
		Y = 95;
		do
		{
			A = R[1136 + Y];
			R[1040 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		Back();
	}

	private void At_08A57()
	{
		A = R[118];
		A &= 15;
		if (A != 0)
		{
			X = A;
			A = R[118];
			C = false;
			Add(16);
			A &= 240;
			Y = A;
			do
			{
				A = R[1056 + Y];
				R[1040 + Y] = A;
				A = R[1152 + Y];
				R[1136 + Y] = A;
				Y++;
				X--;
			}
			while (X != 0);
		}
		R[126]++;
		_n = (_z = R[126]);
		Back();
	}

	private void At_08A79()
	{
		A = R[119];
		A &= 16;
		A >>= 1;
		A |= 35;
		R[770] = A;
		A = R[119];
		A &= 14;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A |= 192;
		R[771] = A;
		A = 8;
		R[772] = A;
		A = R[118];
		Add(16);
		A &= 240;
		Y = A;
		X = 0;
		R[14] = X;
		do
		{
			X = R[14];
			A = 0;
			R[773 + X] = A;
			X = R[1040 + Y];
			A = Read(34787 + X);
			_n = (_z = A);
			From(35501);
			At_08BF5();
			if (_to != 35501)
			{
				return;
			}
			X = R[1041 + Y];
			A = Read(34787 + X);
			_n = (_z = A);
			From(35510);
			At_08BF3();
			if (_to != 35510)
			{
				return;
			}
			X = R[1136 + Y];
			A = Read(34787 + X);
			_n = (_z = A);
			From(35519);
			At_08BF1();
			if (_to != 35519)
			{
				return;
			}
			X = R[1137 + Y];
			A = Read(34787 + X);
			_n = (_z = A);
			From(35528);
			At_08BEF();
			if (_to != 35528)
			{
				return;
			}
			A = R[1378];
			A &= 4;
			if (A != 0)
			{
				A = R[119];
				A &= 15;
				if (A != 14)
				{
					A = 0;
					R[0] = A;
					A = R[773 + X];
					C = (A & 0x80) != 0;
					A <<= 1;
					R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
					C = (A & 0x80) != 0;
					A <<= 1;
					R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
					C = (A & 0x80) != 0;
					A <<= 1;
					R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
					C = (A & 0x80) != 0;
					A <<= 1;
					R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
					A |= R[0];
					R[773 + X] = A;
				}
			}
			Y++;
			Y++;
			R[14]++;
			A = R[14];
			C = A >= 8;
		}
		while (A < 8);
		A = byte.MaxValue;
		R[781] = A;
		R[126]++;
		_n = (_z = R[126]);
		Back();
	}

	private void At_08B02()
	{
		A = R[118];
		Push(A);
		A &= 1;
		A ^= 1;
		Y = A;
		Y++;
		if (Y == R[1378])
		{
			C = Y >= 2;
			if (Y != 2)
			{
				R[118]--;
				R[118]--;
			}
			R[118]++;
		}
		else
		{
			Y--;
			A = R[118];
			C = false;
			Add(Read(35628 + Y));
			R[118] = A;
		}
		X = 23;
		do
		{
			A = R[1232 + X];
			R[1256 + X] = A;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		From(35623);
		DefineOverworldBoundariesMountainOrWater_088E8();
		if (_to == 35623)
		{
			A = Pull();
			_n = (_z = A);
			R[118] = A;
			Back();
		}
	}

	private void At_08B3A()
	{
		A = 11;
		R[11] = A;
		X = 0;
		_n = (_z = X);
		R[114] = X;
		At_08B42();
	}

	private void At_08B42()
	{
		Round_08B42(0);
	}

	private void At_08B69()
	{
		Round_08B42(1);
	}

	private void Round_08B42(int at)
	{
		if (at == 0)
		{
			goto IL_000b;
		}
		if (at != 1)
		{
			return;
		}
		goto IL_01b9;
		IL_000b:
		From(35652);
		At_08B76();
		if (_to != 35652)
		{
			return;
		}
		A = R[119];
		A &= 15;
		C = A >= 14;
		if (A != 14)
		{
			R[117]++;
			R[114]++;
		}
		R[117]++;
		R[114]++;
		A = R[117];
		_n = (_z = A);
		From(35673);
		At_7DF3F();
		if (_to != 35673)
		{
			return;
		}
		R[0] = A;
		A = Y;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A |= R[0];
		R[119] = A;
		A = R[114];
		C = A >= R[11];
		_n = (_z = (byte)(A - R[11]));
		goto IL_01b9;
		IL_01b9:
		if (C)
		{
			R[126]++;
			_n = (_z = R[126]);
			Back();
			return;
		}
		goto IL_000b;
	}

	private void At_08B6E()
	{
		A = 24;
		R[11] = A;
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_08B42();
		}
		else
		{
			At_08B76();
		}
	}

	private void At_08B76()
	{
		R[14] = X;
		A = R[119];
		A &= 16;
		A >>= 1;
		A |= 35;
		R[770 + X] = A;
		A = R[119];
		A &= 14;
		A <<= 1;
		A <<= 1;
		A |= 192;
		R[0] = A;
		A = R[118];
		C = (A & 1) != 0;
		A >>= 1;
		A &= 7;
		A |= R[0];
		R[771 + X] = A;
		A = 1;
		_n = (_z = A);
		R[772 + X] = A;
		From(35741);
		At_08BA8();
		if (_to == 35741)
		{
			A = byte.MaxValue;
			R[774 + X] = A;
			X++;
			X++;
			X++;
			X++;
			_n = (_z = X);
			Back();
		}
	}

	private void At_08BA8()
	{
		A = 0;
		R[773 + X] = A;
		Y = R[114];
		X = R[1232 + Y];
		A = Read(34787 + X);
		_n = (_z = A);
		From(35768);
		At_08BF5();
		if (_to == 35768)
		{
			X = R[1256 + Y];
			A = Read(34787 + X);
			_n = (_z = A);
			At_08BBF();
		}
	}

	private void At_08BBF()
	{
		From(35777);
		At_08BF3();
		if (_to != 35777)
		{
			return;
		}
		Y++;
		X = R[1232 + Y];
		A = Read(34787 + X);
		_n = (_z = A);
		From(35787);
		At_08BF1();
		if (_to != 35787)
		{
			return;
		}
		X = R[1256 + Y];
		A = Read(34787 + X);
		_n = (_z = A);
		From(35796);
		At_08BEF();
		if (_to == 35796)
		{
			A = R[118];
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				A = R[773 + X];
				Push(A);
				A >>= 1;
				A >>= 1;
				A &= 51;
				R[0] = A;
				A = Pull();
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				A &= 204;
				A |= R[0];
				_n = (_z = A);
				R[773 + X] = A;
			}
			Back();
		}
	}

	private void At_08BEF()
	{
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		At_08BF1();
	}

	private void At_08BF1()
	{
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		At_08BF3();
	}

	private void At_08BF3()
	{
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		At_08BF5();
	}

	private void At_08BF5()
	{
		X = R[14];
		A |= R[773 + X];
		_n = (_z = A);
		R[773 + X] = A;
		Back();
	}

	private void At_08BFE()
	{
		X = 62;
		A = 12;
		do
		{
			R[1163 + X] = A;
			X--;
		}
		while (X < 128);
		X = 20;
		Y = R[1798];
		if (Y < 2)
		{
			A = 11;
		}
		do
		{
			R[1143 + X] = A;
			X--;
		}
		while (X < 128);
		X = 0;
		R[3] = X;
		A = R[0];
		C = false;
		AddOnly(16);
		R[0] = A;
		A = R[1];
		C = true;
		Sub(30);
		C = A >= 75;
		_n = (_z = (byte)(A - 75));
		if (A >= 75)
		{
			At_08C45();
			return;
		}
		From(35887);
		At_08C48();
		if (_to == 35887)
		{
			At_08C30();
		}
	}

	private void At_08C30()
	{
		while (true)
		{
			From(35890);
			At_7E001();
			if (_to != 35890)
			{
				return;
			}
			C = A >= 65;
			_n = (_z = (byte)(A - 65));
			if (_n < 128)
			{
				break;
			}
			A = R[2];
			do
			{
				R[1152 + X] = A;
				X++;
				C = X >= R[3];
			}
			while (X != R[3]);
			Y++;
			_n = (_z = Y);
		}
		At_08C45();
	}

	private void At_08C45()
	{
		R[126]++;
		_n = (_z = R[126]);
		Back();
	}

	private void At_08C48()
	{
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(24576 + Y);
		R[14] = A;
		A = Read(24577 + Y);
		R[15] = A;
		Y = 0;
		_n = (_z = Y);
		Back();
	}

	private void At_08C57()
	{
		A = R[121];
		R[770] = A;
		A = R[122];
		A &= 224;
		R[771] = A;
		A = 32;
		R[772] = A;
		A = 0;
		R[6] = A;
		A = R[0];
		C = false;
		Add(16);
		A &= 240;
		_n = (_z = A);
		R[0] = A;
		From(35959);
		At_08A57();
		if (_to != 35959)
		{
			return;
		}
		do
		{
			Y = R[0];
			if (Y >= 96)
			{
				A = 12;
			}
			else
			{
				A = R[1136 + Y];
			}
			A <<= 1;
			A <<= 1;
			X = A;
			Y = R[6];
			A = 1;
			R[8] = A;
			A = R[126];
			if (A != 2)
			{
				X++;
			}
			do
			{
				A = Read(34723 + X);
				R[773 + Y] = A;
				Y++;
				X++;
				X++;
				R[8]--;
			}
			while (R[8] < 128);
			R[6] = Y;
			R[0]++;
			A = R[0];
			A &= 15;
		}
		while (A != 0);
		A = byte.MaxValue;
		R[805] = A;
		A = R[122];
		C = false;
		Add(32);
		R[122] = A;
		A = R[121];
		Add(0);
		R[121] = A;
		A &= 3;
		C = A >= 3;
		_n = (_z = (byte)(A - 3));
		if (A == 3)
		{
			A = R[122];
			A &= 240;
			C = A >= 192;
			_n = (_z = (byte)(A - 192));
			if (A >= 192)
			{
				A = R[122];
				A &= 31;
				R[122] = A;
				A = R[121];
				A ^= 8;
				A &= 248;
				_n = (_z = A);
				R[121] = A;
			}
		}
		Back();
	}

	private void SideViewInitializationWhenEnteringAKeyArea_08CE1()
	{
		Y = 3;
		do
		{
			A = Read(36061 + Y);
			R[512 + Y] = A;
			Y--;
		}
		while (Y < 128);
		A = 6;
		R[1896] = A;
		Y = 0;
		A = Y;
		R[1903] = A;
		do
		{
			R[768 + Y] = A;
			R[1024 + Y] = A;
			Y--;
		}
		while (Y != 0);
		R[1832] = A;
		R[1867] = A;
		Y--;
		R[867] = Y;
		R[932] = Y;
		R[770] = Y;
		Y = R[1884];
		A = Y;
		Push(A);
		A = Read(27017 + Y);
		R[1842] = A;
		A = Read(27024 + Y);
		R[1843] = A;
		A = Read(27031 + Y);
		R[1844] = A;
		A = Read(27038 + Y);
		R[1845] = A;
		A = Read(27066 + Y);
		R[1823] = A;
		R[1824] = A;
		A = Read(27045 + Y);
		R[1834] = A;
		A &= 1;
		R[1862] = A;
		A = Read(27059 + Y);
		R[253] = A;
		A = Read(27052 + Y);
		R[1836] = A;
		A &= 16;
		R[1825] = A;
		A = 0;
		_n = (_z = A);
		R[1856] = A;
		From(36185);
		At_099D4();
		if (_to == 36185)
		{
			A = Pull();
			Y = A;
			A = 165;
			R[1306] = A;
			R[1831]++;
			A = R[1887];
			R[235] = A;
			A = 0;
			_n = (_z = A);
			R[1887] = A;
			At_7C72D();
		}
	}

	private void SpellCastingRoutine_08DC3()
	{
		A = R[1868];
		A |= R[1316];
		A |= R[222];
		if (A == 0)
		{
			Y = R[1865];
			Y++;
			T = R[1866];
			C = Y >= T;
			_z = (byte)(Y - T);
			if (_z != 0)
			{
				A = R[245];
				A &= 32;
				if (A != 0)
				{
					Y = R[1865];
					A = Read(1915 + Y);
					if (A != 0)
					{
						A = Y;
						A <<= 1;
						A <<= 1;
						C = (A & 0x80) != 0;
						A <<= 1;
						AddOnly(R[1912]);
						Y = A;
						A = R[1907];
						C = true;
						Sub(Read(36218 + Y));
						if (!C)
						{
							C = A >= byte.MaxValue;
							if (A != byte.MaxValue)
							{
								goto IL_02e5;
							}
							A = 0;
						}
						R[1907] = A;
						Y = R[1865];
						A = Read(36283 + Y);
						A |= R[1903];
						R[1903] = A;
						Y++;
						R[1866] = Y;
						A = R[1871];
						A |= 128;
						R[1871] = A;
						A = 32;
						C = Y >= 6;
						if (Y >= 6)
						{
							A |= 128;
						}
						R[1867] = A;
						A = 4;
						R[236] = A;
					}
				}
			}
		}
		goto IL_02e5;
		IL_02e5:
		A = 0;
		_n = (_z = A);
		R[208] = A;
		From(36389);
		RelatedToPaletteCyclingFlashing_09235();
		if (_to != 36389)
		{
			return;
		}
		Y = 7;
		do
		{
			A = Y;
			Push(A);
			A = Read(36283 + Y);
			T = R[1903];
			_n = T;
			_z = (byte)(T & A);
			V = (T & 0x40) != 0;
			if (_z != 0)
			{
				From(36404);
				At_08E44();
				if (_to != 36404)
				{
					return;
				}
			}
			A = Pull();
			Y = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		Back();
	}

	private void At_08E44()
	{
		A = Y;
		_n = (_z = A);
		From(36423);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void JumpSpell_08E58()
	{
		A = 1;
		_n = (_z = A);
		R[208] = A;
		Back();
	}

	private void LifeSpell_08E5D()
	{
		A = R[1903];
		A &= 251;
		R[1903] = A;
		A = R[1805];
		C = false;
		Add(48);
		_n = (_z = A);
		if (C)
		{
			A = byte.MaxValue;
			_n = (_z = A);
		}
		R[1805] = A;
		Back();
	}

	private void SpellSpell_08E73()
	{
		A = R[1799];
		if (A != 0)
		{
			C = A >= 3;
			if (A < 3)
			{
				A = R[1377];
				C = A >= 20;
				_n = (_z = (byte)(A - 20));
				if (A != 20)
				{
					At_08E95();
					return;
				}
				A = 1;
				R[222] = A;
				A = R[1891];
				C = A >= 16;
				if (A == 16)
				{
					A = 0;
					_n = (_z = A);
					R[222] = A;
					Back();
					return;
				}
				C = A >= 15;
				_n = (_z = (byte)(A - 15));
				if (A == 15)
				{
					From(36586);
					At_08F84();
					if (_to != 36586)
					{
						return;
					}
				}
				A = R[1183];
				if (A == 0)
				{
					A = 16;
					R[236] = A;
					R[1183] = A;
				}
				A = 84;
				Write(24765, A);
				A = R[18];
				A &= 15;
				_n = (_z = A);
				if (A == 0)
				{
					A = 35;
					R[0] = A;
					A = 54;
					R[1] = A;
					X = 0;
					A = R[1891];
					do
					{
						Push(A);
						_n = (byte)(A - 3);
						if (_n >= 128)
						{
							C = (A & 0x80) != 0;
							A <<= 1;
							Y = A;
							A = Read(36562 + Y);
							R[2] = A;
							A = Read(36563 + Y);
							_n = (_z = A);
							R[3] = A;
							From(36642);
							At_08F58();
							if (_to != 36642)
							{
								return;
							}
							X++;
							X++;
							X++;
						}
						A = R[1];
						C = true;
						Sub(32);
						R[1] = A;
						if (!C)
						{
							R[0]--;
						}
						A = Pull();
						C = true;
						Sub(1);
					}
					while (A < 128);
					A = R[1892];
					if (A == 0)
					{
						X = 0;
						do
						{
							A = Read(36538 + X);
							R[867 + X] = A;
							X++;
							C = X >= 24;
						}
						while (X != 24);
						R[1892]++;
						R[1891]--;
					}
					A = byte.MaxValue;
					R[867 + X] = A;
					R[1891]++;
					_n = (_z = R[1891]);
				}
				Back();
				return;
			}
		}
		A = R[1903];
		A &= 191;
		R[1903] = A;
		X = 5;
		do
		{
			R[16] = X;
			A = R[(byte)(182 + X)];
			if (A != 0)
			{
				Y = R[(byte)(161 + X)];
				A = Read(28153 + Y);
				A &= 16;
				if (A == 0)
				{
					X++;
					Y = 1;
					_n = (_z = Y);
					From(37325);
					At_7F27D();
					if (_to != 37325)
					{
						return;
					}
					X = R[16];
					A = R[201];
					if (A == 0)
					{
						R[(byte)(113 + X)] = A;
						R[1406 + X] = A;
						R[1284 + X] = A;
						R[(byte)(194 + X)] = A;
						A = 4;
						R[(byte)(161 + X)] = A;
					}
				}
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void ShieldSpell_08E8D()
	{
		A = 22;
		_n = (_z = A);
		Write(27102, A);
		R[1807] = A;
		At_08E95();
	}

	private void At_08E95()
	{
		Back();
	}

	private void ReflectSpell_08E96()
	{
		A = 1;
		_n = (_z = A);
		R[1808] = A;
		Back();
	}

	private void At_08F58()
	{
		A = 1;
		R[1829] = A;
		A = R[0];
		R[867 + X] = A;
		A = R[1];
		R[868 + X] = A;
		A = 10;
		R[869 + X] = A;
		Y = 0;
		do
		{
			A = Read(Word(2) + Y);
			R[870 + X] = A;
			X++;
			Y++;
			C = Y >= 10;
			_n = (_z = (byte)(Y - 10));
		}
		while (Y != 10);
		Back();
	}

	private void At_08F84()
	{
		A = 0;
		R[14] = A;
		A = 96;
		R[15] = A;
		A = 59;
		R[2] = A;
		X = 4;
		do
		{
			Y = R[2];
			A = Read(36730 + X);
			_n = (_z = A);
			while (true)
			{
				From(36761);
				At_7DF56();
				if (_to != 36761)
				{
					return;
				}
				C = A >= 176;
				if (A >= 176)
				{
					break;
				}
				A = Read(36735 + X);
				_n = (_z = A);
			}
			R[2]++;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_08FB7()
	{
		R[41]++;
		R[41]++;
		A = R[41];
		Sub(8);
		R[42] = A;
		A = 120;
		R[204] = A;
		A = 128;
		R[205] = A;
		A = 10;
		R[128] = A;
		R[129] = A;
		A = R[159];
		R[160] = A;
		A = 48;
		R[145] = A;
		X = 0;
		R[200] = X;
		R[201] = X;
		X++;
		_n = (_z = X);
		R[17] = X;
		R[1875] = X;
		From(36837);
		At_7EC02();
		if (_to != 36837)
		{
			return;
		}
		A = 8;
		R[144] = A;
		X = 0;
		_n = (_z = X);
		R[17] = X;
		From(36848);
		At_7EC02();
		if (_to == 36848)
		{
			A = R[18];
			A &= 1;
			_n = (_z = A);
			if (A != 0)
			{
				At_09039();
				return;
			}
			X = 7;
			_n = (_z = X);
			At_08FFA();
		}
	}

	private void At_08FFA()
	{
		Round_08FFA(0);
	}

	private void At_09000()
	{
		Round_08FFA(1);
	}

	private void Round_08FFA(int at)
	{
		if (at == 0)
		{
			goto IL_0008;
		}
		if (at != 1)
		{
			return;
		}
		goto IL_0039;
		IL_0008:
		A = Read(36778 + X);
		R[770 + X] = A;
		goto IL_0039;
		IL_0039:
		X--;
		if (X >= 128)
		{
			R[1156]++;
			Y = R[1156];
			if (Y >= 3)
			{
				Y = 0;
				R[1156] = Y;
			}
			A = Read(36786 + Y);
			R[774] = A;
			A = Read(36787 + Y);
			R[775] = A;
			A = Read(36788 + Y);
			R[776] = A;
			A = R[41];
			C = A >= 232;
			_n = (_z = (byte)(A - 232));
			if (A < 232)
			{
				At_09039();
				return;
			}
			R[1830]++;
			A = 8;
			Y = R[1799];
			_n = (_z = Y);
			if (Y != 0)
			{
				A = 16;
				_n = (_z = A);
			}
			R[1846] = A;
			At_09039();
			return;
		}
		goto IL_0008;
	}

	private void At_09039()
	{
		Back();
	}

	private void At_0903A()
	{
		A = R[181];
		_n = (_z = A);
		From(36926);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void RelatedToSideViewInitialization_09047()
	{
		A = 3;
		R[128] = A;
		A >>= 1;
		R[25] = A;
		R[23] = A;
		A >>= 1;
		R[1875] = A;
		R[1405] = A;
		X = 7;
		do
		{
			R[(byte)(135 + X)] = A;
			X--;
		}
		while (X < 128);
		Y = R[1884];
		C = Y >= 4;
		if (Y < 4)
		{
			Y = R[1793];
			A = R[1836];
			Add(Read(36933 + Y));
			R[77] = A;
			A = R[1834];
			Add(0);
			X = 8;
			if (X != 0)
			{
				goto IL_0197;
			}
		}
		A = R[1491 + Y];
		R[77] = A;
		A = R[1484 + Y];
		goto IL_0197;
		IL_0197:
		R[59] = A;
		X++;
		R[1283] = X;
		Y = R[1793];
		Y++;
		R[95] = Y;
		R[159] = Y;
		A = R[1796];
		_n = (_z = A);
		if (A == 0)
		{
			From(37014);
			At_7E030();
			if (_to != 37014)
			{
				return;
			}
		}
		From(37017);
		At_090ED();
		if (_to == 37017)
		{
			Y = R[209];
			Y--;
			if (Y == 0)
			{
				A = R[59];
				A &= 2;
				Y = A;
				Write(27074, Y);
				Y++;
				Write(27077, Y);
			}
			A = 0;
			R[1796] = A;
			R[1797] = A;
			R[200] = A;
			R[1857] = A;
			R[1858] = A;
			R[1024] = A;
			R[112] = A;
			R[1808] = A;
			R[1807] = A;
			Y = R[1806];
			if (Y != 0)
			{
				R[41] = A;
				R[1283] = A;
				R[1806] = A;
				A = 80;
				R[77] = A;
			}
			R[181]++;
			A = 42;
			Write(27102, A);
			A = R[1887];
			C = A >= 4;
			_n = (_z = (byte)(A - 4));
			if (A == 4)
			{
				A = 2;
				_n = (_z = A);
				R[238] = A;
				Back();
			}
			else
			{
				R[235] = A;
				Back();
			}
		}
	}

	private void At_090ED()
	{
		A = R[1881];
		if (A == 0)
		{
			A = R[1879];
			_n = (_z = A);
			if (A != 0)
			{
				From(37113);
				PlaceElevatorSpawn_09150();
				if (_to != 37113)
				{
					return;
				}
			}
			A = R[1880];
			_n = (_z = A);
			if (A != 0)
			{
				A >>= 1;
				A >>= 1;
				A >>= 1;
				C = (A & 1) != 0;
				A >>= 1;
				R[13] = A;
				X = A;
				_n = (_z = X);
				From(37128);
				At_7C2A6();
				if (_to != 37128)
				{
					return;
				}
				if (_z != 0)
				{
					A = R[13];
					R[61] = A;
					A = R[1880];
					A <<= 1;
					A <<= 1;
					A <<= 1;
					C = (A & 0x80) != 0;
					A <<= 1;
					R[79] = A;
					A = 160;
					R[43] = A;
					A = 2;
					goto IL_0203;
				}
			}
			goto IL_02aa;
		}
		A = 128;
		R[79] = A;
		A = R[41];
		Sub(42);
		R[43] = A;
		A = 1;
		R[61] = A;
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		R[130] = A;
		R[182] = A;
		R[184] = A;
		R[185] = A;
		R[186] = A;
		R[187] = A;
		R[209] = A;
		if (_n >= 128)
		{
			if (_n < 128)
			{
				Lost(37137);
			}
			else
			{
				PlaceElevatorSpawn_09150();
			}
			return;
		}
		goto IL_0203;
		IL_0203:
		R[162] = A;
		X = byte.MaxValue;
		R[189] = X;
		R[195] = X;
		X++;
		R[176] = X;
		X++;
		_n = (_z = X);
		R[27] = X;
		R[183] = X;
		goto IL_02aa;
		IL_02aa:
		Back();
	}

	private void PlaceElevatorSpawn_09150()
	{
		Y = 0;
		R[60] = Y;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		R[60] = (byte)((uint)(R[60] << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		_c = (R[60] & 0x80) != 0;
		R[60] = (byte)((uint)(R[60] << 1) | (C ? 1u : 0u));
		C = _c;
		Add(4);
		R[78] = A;
		A = 19;
		R[161] = A;
		Y++;
		R[26] = Y;
		R[182] = Y;
		A = 152;
		R[42] = A;
		R[188] = A;
		Y = R[1797];
		if (Y != 0)
		{
			A = 112;
			R[77] = A;
			A = R[1859];
			A >>= 1;
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			Y = A;
			A = Read(37198 + Y);
			R[42] = A;
			Add(8);
			R[41] = A;
		}
		A = 0;
		_n = (_z = A);
		R[1859] = A;
		Back();
	}

	private void At_0918E()
	{
		A = 0;
		R[20] = A;
		A = R[41];
		C = A >= 208;
		if (A >= 208)
		{
			R[1172]++;
		}
		R[41]++;
		_n = (_z = R[41]);
		From(37280);
		At_093AC();
		if (_to == 37280)
		{
			LinksDisplayRoutine_7EBF0();
		}
	}

	private void FairySpell_091A4()
	{
		A = R[41];
		C = A >= 32;
		_n = (_z = (byte)(A - 32));
		if (A >= 32)
		{
			A = 8;
			_n = (_z = A);
			R[19] = A;
		}
		Back();
	}

	private void ThunderSpell_091E6()
	{
		A = R[1903];
		A &= 127;
		R[1903] = A;
		A = 0;
		if (A != 0)
		{
			A = 10;
		}
		R[217] = A;
		A = R[16];
		Push(A);
		X = 5;
		do
		{
			R[16] = X;
			A = 0;
			R[(byte)(135 + X)] = A;
			A = R[(byte)(182 + X)];
			if (A != 0)
			{
				C = A >= 1;
				if (A == 1)
				{
					X++;
					Y = 1;
					_n = (_z = Y);
					From(37390);
					At_7F27D();
					if (_to != 37390)
					{
						return;
					}
					X = R[16];
					Y = R[217];
					_n = (_z = Y);
					if (Y != 0)
					{
						goto IL_0240;
					}
					A = R[201];
					A &= 136;
					if (A == 0)
					{
						Y = R[(byte)(161 + X)];
						A = Read(28225 + Y);
						Y = 9;
						A &= 160;
						_n = (_z = A);
						if (A < 128)
						{
							if (A != 0)
							{
								Y = 1;
								_n = (_z = Y);
							}
							goto IL_0240;
						}
					}
				}
			}
			goto IL_025f;
			IL_025f:
			X--;
			continue;
			IL_0240:
			From(37420);
			At_7E726();
			if (_to != 37420)
			{
				return;
			}
			goto IL_025f;
		}
		while (X < 128);
		A = Pull();
		R[16] = A;
		X = A;
		_n = (_z = X);
		Back();
	}

	private void RelatedToPaletteCyclingFlashing_09235()
	{
		A = R[1873];
		Write(27084, A);
		A = R[1867];
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A == 0)
		{
			R[1867] = A;
		}
		else
		{
			X = R[769];
			C = X >= 25;
			_n = (_z = (byte)(X - 25));
			if (X < 25)
			{
				R[1867]--;
				A = 63;
				R[770 + X] = A;
				A = 16;
				R[771 + X] = A;
				A = 4;
				R[772 + X] = A;
				Y = 4;
				A = R[1967];
				A &= 56;
				if (A == 8)
				{
					A = R[1799];
					A |= R[1925];
					if (A == 0)
					{
						Y++;
					}
				}
				A = R[1867];
				A &= 127;
				if (A != 0)
				{
					A &= 3;
					Y = A;
				}
				A = Read(27086 + Y);
				R[774 + X] = A;
				A = Read(27092 + Y);
				R[775 + X] = A;
				A = Read(27098 + Y);
				R[776 + X] = A;
				A = R[1867];
				C = (A & 0x80) != 0;
				A <<= 1;
				if (!C)
				{
					Y = 4;
				}
				A = Read(27080 + Y);
				R[773 + X] = A;
				A = byte.MaxValue;
				R[777 + X] = A;
				A = X;
				C = false;
				Add(7);
				_n = (_z = A);
				R[769] = A;
				Back();
				return;
			}
		}
		Back();
	}

	private void SideView3_092BF()
	{
		X = 0;
		R[20] = X;
		A = R[1806];
		if (A != 0)
		{
			R[1806]++;
			A = R[1806];
			C = A >= 56;
			if (A < 56)
			{
				R[41]++;
				A = 32;
				R[1874] = A;
				A = 6;
				_n = (_z = A);
				R[128] = A;
				LinksDisplayRoutine_7EBF0();
			}
			else
			{
				R[1883]++;
				A = 22;
				_n = (_z = A);
				At_7E187();
			}
			return;
		}
		A = R[222];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1874];
			A |= R[1875];
			R[1875] = A;
			A = R[19];
			if (A == 0)
			{
				A = R[1180];
				if (A != 0)
				{
					R[1180]--;
					A = R[2043];
					if (A != 0)
					{
						A = R[41];
						C = false;
						Add(8);
						A &= 240;
						R[41] = A;
						Y = 12;
						A = R[1799];
						if (A != 0)
						{
							Y++;
							C = A >= 3;
							if (A >= 3)
							{
								Y++;
							}
						}
						R[128] = Y;
						A = 2;
						_n = (_z = A);
						R[159] = A;
						Back();
						return;
					}
				}
				A = R[1292];
				_n = (_z = A);
				if (A != 0)
				{
					From(37746);
					LinkJumpingRoutine_094C5();
					if (_to != 37746)
					{
						return;
					}
					From(37749);
					At_093A3();
					if (_to != 37749)
					{
						return;
					}
				}
				else
				{
					A = R[1283];
					_n = (_z = A);
					if (A == 0)
					{
						From(37760);
						At_0959C();
						if (_to != 37760)
						{
							return;
						}
					}
					From(37763);
					SideView4Walking_093BC();
					if (_to != 37763)
					{
						return;
					}
					From(37766);
					LinkJumpingRoutine_094C5();
					if (_to != 37766)
					{
						return;
					}
					From(37769);
					SwordSlash_09483();
					if (_to != 37769)
					{
						return;
					}
				}
				Y = 2;
				A = R[112];
				_n = (_z = A);
				if (A != 0)
				{
					if (A < 128)
					{
						Y--;
						_n = (_z = Y);
					}
					R[95] = Y;
				}
				From(37783);
				At_7E070();
				if (_to == 37783)
				{
					A = R[167];
					A &= 3;
					_n = (_z = A);
					if (A != 0)
					{
						A = 0;
						_n = (_z = A);
						R[112] = A;
					}
					Back();
				}
				return;
			}
			A = 0;
			R[112] = A;
			A = 2;
			R[239] = A;
			A = R[247];
			A &= 12;
			R[1859] = A;
			A = R[247];
			A &= 15;
			_n = (_z = A);
			if (A != 0)
			{
				Y = A;
				A &= R[1511];
				_n = (_z = A);
				if (A == 0)
				{
					A = R[247];
					A &= 3;
					if (A != 0)
					{
						R[95] = A;
					}
					A = Read(37546 + Y);
					R[112] = A;
					A = Read(37556 + Y);
					_n = (_z = A);
					R[1405] = A;
					From(37675);
					At_7E070();
					if (_to != 37675)
					{
						return;
					}
					A = R[167];
					Y = R[41];
					C = Y >= 24;
					if (Y < 24)
					{
						A |= 8;
					}
					A &= R[247];
					_n = (_z = A);
					if (A == 0)
					{
						From(37692);
						Goto1610_09610();
						if (_to == 37692)
						{
							At_7D20A();
						}
						return;
					}
				}
			}
		}
		Back();
	}

	private void At_093A3()
	{
		A = R[167];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			At_093AC();
			return;
		}
		From(37803);
		JumpTo143A_0943A();
		if (_to == 37803)
		{
			At_093AC();
		}
	}

	private void At_093AC()
	{
		A = 10;
		_n = (_z = A);
		R[128] = A;
		At_093B0();
	}

	private void At_093B0()
	{
		Back();
	}

	private void SideView4Walking_093BC()
	{
		A = R[1283];
		if (A != 0)
		{
			Y = R[1793];
			A = Read(37813 + Y);
			C = (A & 0x80) != 0;
			A <<= 1;
			_n = (_z = A);
			R[112] = A;
			JumpTo143A_0943A();
			return;
		}
		A = R[1282];
		if (A == 0)
		{
			A = R[1024];
			if (A != 0)
			{
				A = R[1145];
				_n = (_z = A);
				if (A == 0)
				{
					At_093B0();
					return;
				}
			}
		}
		A = R[23];
		if (A != 0)
		{
			Y = R[1858];
			Y--;
			if (Y < 128)
			{
				A = R[112];
				T = Read(37811 + Y);
				C = A >= T;
				_z = (byte)(A - T);
				if (_z != 0)
				{
					C = false;
					Add(Read(37809 + Y));
					Y++;
					C = Y >= R[95];
					if (Y != R[95])
					{
						Y--;
						T = Read(37811 + Y);
						C = A >= T;
						_z = (byte)(A - T);
						if (_z != 0)
						{
							C = false;
							Add(Read(37809 + Y));
						}
					}
					R[112] = A;
				}
				goto IL_033b;
			}
		}
		A = R[1145];
		_n = (_z = A);
		if (A != 0)
		{
			At_0942B();
			return;
		}
		Y = R[95];
		Y--;
		A = R[112];
		if (A != 0)
		{
			C = true;
			Sub(Read(37809 + Y));
			_z = A;
			R[112] = A;
			if (_z == 0)
			{
			}
		}
		goto IL_033b;
		IL_033b:
		A = R[23];
		_n = (_z = A);
		if (A != 0)
		{
			At_0942B();
			return;
		}
		From(37919);
		At_0942B();
		if (_to == 37919)
		{
			A = R[167];
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				A = 6;
				_n = (_z = A);
				R[128] = A;
			}
			Back();
		}
	}

	private void At_0942B()
	{
		A = R[167];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			JumpTo143A_0943A();
			return;
		}
		A = R[1858];
		_n = (_z = A);
		if (A != 0)
		{
			A = 5;
			_n = (_z = A);
		}
		if (_n < 128)
		{
			At_0943F();
		}
		else
		{
			JumpTo143A_0943A();
		}
	}

	private void JumpTo143A_0943A()
	{
		From(37948);
		Goto1610_09610();
		if (_to == 37948)
		{
			A = R[112];
			_n = (_z = A);
			At_0943F();
		}
	}

	private void At_0943F()
	{
		Y = R[1145];
		if (Y == 0)
		{
			C = A >= 0;
			_n = A;
			if (A == 0)
			{
				goto IL_0193;
			}
			if (_n >= 128)
			{
				A ^= byte.MaxValue;
				C = false;
				Add(1);
			}
			A >>= 1;
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			Y = A;
			X = R[1281];
			if (X == 0)
			{
				A = Read(37815 + Y);
				R[1281] = A;
				R[174]++;
				A = R[174];
				C = A >= 3;
				if (A >= 3)
				{
					R[174] = X;
				}
			}
		}
		A = R[174];
		_n = (_z = A);
		if (A < 128)
		{
			At_0949B();
			return;
		}
		goto IL_0193;
		IL_0193:
		A = 3;
		_n = (_z = A);
		if (A != 0)
		{
			At_0949B();
		}
		else
		{
			Lost(38000);
		}
	}

	private void SwordSlash_09483()
	{
		Y = R[1024];
		_n = (_z = Y);
		if (Y == 0)
		{
			At_094C2();
			return;
		}
		Y--;
		X = R[1173];
		A = R[1290];
		if (A != 0)
		{
			X--;
			if (X >= 128)
			{
				Y++;
				Y++;
				Y++;
				Y++;
			}
			A = Read(38011 + Y);
			_n = (_z = A);
			At_0949B();
			return;
		}
		A = Y;
		T = Read(38017 + X);
		C = A >= T;
		_z = (byte)(A - T);
		if (_z != 0)
		{
			A = Read(38008 + Y);
			R[1290] = A;
			R[1024]++;
			Y++;
			C = Y >= R[1173];
			_n = (_z = (byte)(Y - R[1173]));
			if (Y != R[1173])
			{
				At_094C2();
			}
			else
			{
				SetSoundOfSwordSlash_0960B();
			}
		}
		else
		{
			A = 0;
			R[1024] = A;
			A = R[1145];
			_n = (_z = A);
			if (A != 0)
			{
				At_094C2();
				return;
			}
			R[112] = A;
			At_094C2();
		}
	}

	private void At_0949B()
	{
		R[128] = A;
		Back();
	}

	private void At_094C2()
	{
		Back();
	}

	private void LinkJumpingRoutine_094C5()
	{
		A = R[1876];
		_n = (_z = A);
		if (A != 0)
		{
			At_094C2();
			return;
		}
		A = R[167];
		A &= 4;
		if (A != 0)
		{
			goto IL_00a3;
		}
		A = R[1145];
		if (A == 0)
		{
			R[1145]++;
			if (R[1145] == 0)
			{
				goto IL_00a3;
			}
		}
		goto IL_02e0;
		IL_04f0:
		Y = R[1145];
		Y--;
		if (Y != 0)
		{
			Y = 6;
			A = R[1942];
			A &= 4;
			if (A != 0)
			{
				A = R[247];
				A &= 8;
				if (A != 0)
				{
					Y = A;
				}
			}
			A = Y;
			Y = R[1405];
			if (Y < 128)
			{
				A = 2;
			}
			R[128] = A;
		}
		A = R[1942];
		A &= 16;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[23];
			_n = (_z = A);
			if (A == 0)
			{
				A = 9;
				_n = (_z = A);
				R[128] = A;
			}
		}
		Back();
		return;
		IL_00a3:
		A = R[1145];
		if (A != 0)
		{
			Y = R[1405];
			if (Y >= 128)
			{
				goto IL_02e0;
			}
			C = Y >= 5;
			if (Y >= 5)
			{
				A = 8;
				R[1175] = A;
			}
			A = 0;
			R[1145] = A;
			R[1405] = A;
			R[1024] = A;
		}
		A = R[41];
		A &= 240;
		R[41] = A;
		A = R[1857];
		A &= 128;
		_n = (_z = A);
		if (A == 0)
		{
			At_094C2();
			return;
		}
		Y = 0;
		R[1024] = Y;
		R[1175] = Y;
		A = R[112];
		Add(19);
		C = A >= 38;
		if (A >= 38)
		{
			Y++;
		}
		A = R[208];
		if (A == 0)
		{
			Y++;
			Y++;
		}
		A = Read(38000 + Y);
		R[1405] = A;
		A = Read(38004 + Y);
		R[998] = A;
		A = 2;
		R[1145] = A;
		goto IL_02e0;
		IL_02e0:
		Y = 72;
		A = R[247];
		A &= 128;
		if (A != 0)
		{
			A = R[1405];
			if (A >= 128)
			{
				Y = 48;
			}
		}
		R[0] = Y;
		A = 5;
		R[2] = A;
		X = 0;
		A = R[1405];
		_n = (_z = A);
		if (A >= 128)
		{
			A = R[167];
			A &= 8;
			_n = (_z = A);
			if (A != 0)
			{
				Y = R[1405];
				Y++;
				if (Y >= 128)
				{
					Y = byte.MaxValue;
					R[1405] = Y;
					Y++;
					R[998] = Y;
				}
				A = R[41];
				_n = (_z = A);
				Push(A);
				From(38243);
				ApplyGravityMotion_7D19B();
				if (_to != 38243)
				{
					return;
				}
				A = Pull();
				_n = (_z = A);
				R[41] = A;
				if (_z != 0)
				{
					goto IL_04f0;
				}
			}
		}
		From(38251);
		ApplyGravityMotion_7D19B();
		if (_to != 38251)
		{
			return;
		}
		goto IL_04f0;
	}

	private void At_0959C()
	{
		A = R[247];
		A &= 135;
		if (A != 0)
		{
			Y = R[1024];
			C = Y >= 4;
			if (Y == 4)
			{
				Y = 0;
				R[1024] = Y;
				A = R[1145];
				if (A == 0)
				{
					R[112] = A;
				}
			}
		}
		A = R[247];
		A &= 12;
		R[1859] = A;
		Y = 0;
		A &= 4;
		if (A == 0)
		{
			Y++;
		}
		R[23] = Y;
		A = R[247];
		A &= 3;
		_z = A;
		R[1858] = A;
		if (_z != 0)
		{
			R[159] = A;
		}
		A = R[245];
		A &= 192;
		R[1857] = A;
		A &= 64;
		_n = (_z = A);
		if (A == 0)
		{
			At_0960F();
			return;
		}
		A = R[159];
		R[1098] = A;
		A = R[1145];
		if (A == 0)
		{
			A = R[1282];
			if (A == 0)
			{
				R[112] = A;
			}
		}
		Y = 1;
		A = R[1024];
		if (A != 0)
		{
			C = A >= 4;
			_n = (_z = (byte)(A - 4));
			if (A != 4)
			{
				At_0960F();
				return;
			}
			From(38394);
			SetSoundOfSwordSlash_0960B();
			if (_to != 38394)
			{
				return;
			}
			Y++;
		}
		R[1024] = Y;
		A = 6;
		R[1290] = A;
		A = R[23];
		_n = (_z = A);
		R[1173] = A;
		if (_z != 0)
		{
			At_0960F();
		}
		else
		{
			SetSoundOfSwordSlash_0960B();
		}
	}

	private void SetSoundOfSwordSlash_0960B()
	{
		A = 32;
		_n = (_z = A);
		R[237] = A;
		At_0960F();
	}

	private void At_0960F()
	{
		Back();
	}

	private void Goto1610_09610()
	{
		A = R[1874];
		if (A != 0)
		{
			A = R[18];
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				goto IL_00fe;
			}
			A &= 3;
			if (A == 0)
			{
				Y = R[112];
				if (Y != 0)
				{
					A = 32;
					R[238] = A;
				}
			}
		}
		X = 0;
		_n = (_z = X);
		From(38442);
		XYMovementsRoutine_7D1CE();
		if (_to != 38442)
		{
			return;
		}
		R[20] = A;
		goto IL_00fe;
		IL_00fe:
		Back();
	}

	private void HubUpdateRoutine_0968D()
	{
		A = R[1910];
		C = true;
		Sub(R[1905]);
		A = R[1909];
		Sub(R[1904]);
		if (C)
		{
			A = 1;
			R[1868] = A;
		}
		Y = R[769];
		C = Y >= 8;
		_n = (_z = (byte)(Y - 8));
		if (Y >= 8)
		{
			At_0971C();
		}
		else
		{
			At_096A8();
		}
	}

	private void At_096A8()
	{
		X = 0;
		A = R[1872];
		T = R[1871];
		_n = T;
		_z = (byte)(T & A);
		V = (T & 0x40) != 0;
		if (_z != 0)
		{
			T = R[1872];
			_n = T;
			if (_n >= 128)
			{
				goto IL_0096;
			}
		}
		else
		{
			if (_n >= 128)
			{
				goto IL_0096;
			}
			if (!V)
			{
				At_0971C();
				return;
			}
		}
		A = R[1871];
		A &= 191;
		R[1871] = A;
		Y = R[769];
		do
		{
			A = Read(38465 + X);
			R[770 + Y] = A;
			Y++;
			X++;
		}
		while (X < 24);
		A = Y;
		Push(A);
		Y = R[769];
		A = R[1913];
		C = false;
		Add(208);
		R[773 + Y] = A;
		A = R[1909];
		R[0] = A;
		A = R[1910];
		_n = (_z = A);
		From(38738);
		ExperienceConvertionAndDisplayRoutine_0A5A4();
		if (_to != 38738)
		{
			return;
		}
		Push(A);
		A = Y;
		Y = R[769];
		R[787 + Y] = A;
		A = R[0];
		R[786 + Y] = A;
		A = R[1];
		R[785 + Y] = A;
		A = Pull();
		R[788 + Y] = A;
		A = R[1904];
		R[0] = A;
		A = R[1905];
		_n = (_z = A);
		From(38771);
		ExperienceConvertionAndDisplayRoutine_0A5A4();
		if (_to != 38771)
		{
			return;
		}
		A = Y;
		Y = R[769];
		R[792 + Y] = A;
		A = R[0];
		R[791 + Y] = A;
		A = R[1];
		R[790 + Y] = A;
		Y = R[769];
		A = R[1924];
		X = A;
		C = false;
		Add(R[769]);
		Y = A;
		Y--;
		A = 200;
		do
		{
			R[777 + Y] = A;
			Y--;
			X--;
		}
		while (X != 0);
		Y++;
		A = R[1908];
		R[1381] = A;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		R[0] = A;
		while (true)
		{
			R[0]--;
			if (R[0] >= 128)
			{
				break;
			}
			A = 199;
			R[777 + Y] = A;
			Y++;
		}
		goto IL_035b;
		IL_035b:
		A = R[1872];
		A ^= 192;
		R[1872] = A;
		A = Pull();
		Y = A;
		Y--;
		_n = (_z = Y);
		R[769] = Y;
		At_0971C();
		return;
		IL_0096:
		do
		{
			R[1871] = (byte)(R[1871] << 1);
			R[1871] = (byte)(R[1871] >> 1);
			A = Read(38446 + X);
			R[770 + Y] = A;
			Y++;
			X++;
		}
		while (X < 19);
		A = Y;
		Push(A);
		Y = R[769];
		A = R[1911];
		C = false;
		AddOnly(208);
		R[777 + Y] = A;
		A = R[1912];
		C = false;
		AddOnly(208);
		R[773 + Y] = A;
		A = R[1923];
		X = A;
		C = false;
		Add(R[769]);
		Y = A;
		Y--;
		A = 151;
		do
		{
			R[780 + Y] = A;
			Y--;
			X--;
		}
		while (X != 0);
		Y++;
		A = R[1907];
		R[1380] = A;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		R[0] = A;
		while (true)
		{
			R[0]--;
			if (R[0] >= 128)
			{
				break;
			}
			A = 198;
			R[780 + Y] = A;
			Y++;
		}
		goto IL_035b;
	}

	private void At_0971C()
	{
		X = 1;
		A = Read(38841);
		R[0] = A;
		A = Read(38842);
		R[1] = A;
		do
		{
			A = X;
			Push(A);
			A <<= 1;
			A <<= 1;
			Y = A;
			A = X;
			A &= 1;
			X = A;
			A = 15;
			Write(Word(0) + Y, A);
			Y++;
			A = Read(38537 + X);
			Write(Word(0) + Y, A);
			Y++;
			A = 33;
			Write(Word(0) + Y, A);
			Y++;
			A = R[1380 + X];
			A >>= 1;
			A >>= 1;
			C = false;
			Add(Read(38539 + X));
			Write(Word(0) + Y, A);
			A = Pull();
			X = A;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void FireSpell_097F1()
	{
		X = 1;
		A = R[1911];
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		if (A >= 4)
		{
			At_097FC();
		}
		else
		{
			ElseGoto17FA_097FA();
		}
	}

	private void ElseGoto17FA_097FA()
	{
		X = 0;
		_n = (_z = X);
		At_097FC();
	}

	private void At_097FC()
	{
		Y = R[1024];
		Y--;
		_n = (_z = (byte)(Y - R[1173]));
		if (Y == R[1173])
		{
			A = R[1290];
			C = A >= 5;
			_n = (_z = (byte)(A - 5));
			if (A == 5)
			{
				do
				{
					A = R[(byte)(141 + X)];
					if (A != 0)
					{
						X--;
						_n = (_z = X);
						continue;
					}
					R[(byte)(141 + X)]++;
					A = R[77];
					Add(12);
					R[(byte)(90 + X)] = A;
					A = R[59];
					Add(0);
					R[(byte)(72 + X)] = A;
					A = R[41];
					Y = R[23];
					Add(Read(38933 + Y));
					R[(byte)(54 + X)] = A;
					A = 1;
					R[(byte)(38 + X)] = A;
					C = (A & 1) != 0;
					A >>= 1;
					R[1482 + X] = A;
					Y = R[159];
					R[(byte)(109 + X)] = Y;
					A = Read(38936 + Y);
					_n = (_z = A);
					R[(byte)(125 + X)] = A;
					Back();
					return;
				}
				while (X < 128);
			}
		}
		C = false;
		Back();
	}

	private void CheckForFireSpell_09847()
	{
		A = R[1903];
		A &= 16;
		if (A == 0)
		{
			A = R[1924];
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			C = true;
			Sub(1);
			T = R[1908];
			C = A >= T;
			_n = (_z = (byte)(A - T));
			if (_z == 0)
			{
				From(39008);
				ElseGoto17FA_097FA();
				if (_to != 39008)
				{
					return;
				}
				if (C)
				{
					A = R[41];
					Y = R[1173];
					Add(Read(38935 + Y));
					R[(byte)(54 + X)] = A;
					A = 210;
					R[1482] = A;
					A = R[239];
					A |= 8;
					R[239] = A;
				}
			}
		}
		X = 0;
		A = R[1911];
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		if (A >= 4)
		{
			X++;
			_n = (_z = X);
		}
		From(39044);
		At_09888();
		if (_to == 39044)
		{
			X--;
			_n = (_z = X);
			if (X >= 128)
			{
				At_098BF();
			}
			else
			{
				At_09888();
			}
		}
	}

	private void At_09888()
	{
		R[16] = X;
		A = Read(38981 + X);
		R[(byte)(157 + X)] = A;
		A = R[(byte)(141 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_098BF();
			return;
		}
		if (A < 128)
		{
			A = R[1482 + X];
			_n = (_z = A);
			if (A != 0)
			{
				R[1482 + X]++;
				C = A >= 242;
				_n = (_z = (byte)(A - 242));
				if (A == 242)
				{
					At_098BD();
					return;
				}
				if (A != 242)
				{
					At_098A6();
					return;
				}
			}
			From(39077);
			SetSoundEffectToFlame_09901();
			if (_to == 39077)
			{
				At_098A6();
			}
			return;
		}
		From(39178);
		At_098A6();
		if (_to == 39178)
		{
			Y = R[(byte)(157 + X)];
			A = R[(byte)(141 + X)];
			_n = (_z = A);
			From(39185);
			At_7D55E();
			if (_to == 39185)
			{
				A = R[(byte)(54 + X)];
				R[512 + Y] = A;
				A = R[(byte)(90 + X)];
				Sub(R[1836]);
				R[515 + Y] = A;
				R[(byte)(141 + X)]++;
				R[(byte)(141 + X)]++;
				_n = (_z = R[(byte)(141 + X)]);
				Back();
			}
		}
	}

	private void At_098A6()
	{
		A = X;
		C = false;
		Add(13);
		X = A;
		_n = (_z = X);
		From(39085);
		XYMovementsRoutine_7D1CE();
		if (_to != 39085)
		{
			return;
		}
		Y = 3;
		_n = (_z = Y);
		From(39090);
		At_7F27D();
		if (_to != 39090)
		{
			return;
		}
		X = R[16];
		A = R[203];
		A &= 252;
		if (A != 0)
		{
			A = 0;
			_n = (_z = A);
			At_098BD();
			return;
		}
		Y = R[(byte)(157 + X)];
		A = R[(byte)(54 + X)];
		R[512 + Y] = A;
		A = R[(byte)(109 + X)];
		C = (A & 1) != 0;
		A >>= 1;
		A = 0;
		_c = (A & 1) != 0;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		C = _c;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		R[0] = A;
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 128;
		A |= R[0];
		A |= 1;
		R[514 + Y] = A;
		A = 132;
		R[513 + Y] = A;
		A = R[1482 + X];
		if (A != 0)
		{
			A = 50;
			R[513 + Y] = A;
			A = R[18];
			A &= 3;
			A |= R[514 + Y];
			A &= 127;
			R[514 + Y] = A;
		}
		A = R[207];
		_n = (_z = A);
		R[515 + Y] = A;
		Back();
	}

	private void At_098BD()
	{
		R[(byte)(141 + X)] = A;
		At_098BF();
	}

	private void At_098BF()
	{
		Back();
	}

	private void SetSoundEffectToFlame_09901()
	{
		A = R[237];
		A |= 64;
		_n = (_z = A);
		R[237] = A;
		Back();
	}

	private void At_09925()
	{
		Y = R[209];
		_n = (_z = Y);
		if (Y != 0)
		{
			A = R[1832];
			_n = (_z = A);
			if (A == 0)
			{
				R[1481] = A;
				A = R[20];
				R[0] = A;
				X = R[95];
				A = R[1834];
				T = Read(27073 + Y);
				C = A >= T;
				_n = (_z = (byte)(A - T));
				if (_n >= 128)
				{
					goto IL_0148;
				}
				if (_z == 0)
				{
					A = R[1836];
					C = A >= 4;
					if (A < 4)
					{
						goto IL_0148;
					}
				}
				goto IL_01a9;
			}
		}
		Back();
		return;
		IL_0148:
		X--;
		if (X == 0)
		{
			A = R[204];
			C = false;
			Add(32);
			C = A >= 144;
			if (A >= 144)
			{
				goto IL_01a9;
			}
		}
		goto IL_0285;
		IL_02bd:
		Y = R[0];
		A = Y;
		_n = (_z = A);
		if (A == 0)
		{
			At_099E5();
			return;
		}
		C = false;
		Add(R[1825]);
		R[1825] = A;
		X = 1;
		R[1823] = X;
		X--;
		A = Y;
		_n = A;
		Push(A);
		if (_n >= 128)
		{
			X--;
			R[1823]++;
		}
		R[0] = X;
		Y = R[1823];
		_z = (byte)(Y - R[1824]);
		if (_z != 0)
		{
			A = R[1825];
			if (A >= 128 || A >= 32)
			{
				R[1824] = Y;
				A = R[1856];
				if (A < 6)
				{
					C = A >= 2;
					_n = (_z = (byte)(A - 2));
					if (A < 2)
					{
						From(39348);
						At_09A30();
						if (_to != 39348)
						{
							return;
						}
					}
					From(39351);
					At_09A30();
					if (_to != 39351)
					{
						return;
					}
				}
				A = 0;
				R[1856] = A;
			}
		}
		A = Pull();
		C = false;
		Add(R[1836]);
		R[1836] = A;
		R[253] = A;
		A = R[1834];
		Add(R[0]);
		R[1834] = A;
		A &= 1;
		_n = (_z = A);
		R[1862] = A;
		At_099D4();
		return;
		IL_0285:
		R[1481]++;
		_n = (_z = R[1481]);
		At_099D4();
		return;
		IL_01a9:
		A = R[1836];
		C = false;
		Add(2);
		A = R[1834];
		Add(0);
		T = Read(27076 + Y);
		C = A >= T;
		_z = (byte)(A - T);
		if (_z == 0)
		{
			X--;
			if (X != 0)
			{
				A = R[204];
				C = true;
				Sub(32);
				C = A >= 81;
				if (A < 81)
				{
					goto IL_02bd;
				}
			}
			goto IL_0285;
		}
		goto IL_02bd;
	}

	private void At_099D4()
	{
		A = R[1836];
		C = false;
		Add(byte.MaxValue);
		R[1837] = A;
		A = R[1834];
		Add(0);
		_n = (_z = A);
		R[1835] = A;
		At_099E5();
	}

	private void At_099E5()
	{
		Back();
	}

	private void At_099E6()
	{
		A = R[1856];
		_n = (_z = A);
		if (A != 0)
		{
			At_09A04();
			return;
		}
		A = R[1825];
		if (A < 128)
		{
			C = A >= 32;
			_n = (_z = (byte)(A - 32));
			if (A < 32)
			{
				At_099E5();
				return;
			}
			Sub(32);
		}
		else
		{
			C = false;
			Add(32);
		}
		R[1825] = A;
		A = 0;
		_n = (_z = A);
		R[931] = A;
		At_09A04();
	}

	private void At_09A04()
	{
		R[1856]--;
		_n = R[1856];
		if (_n >= 128)
		{
			A = 8;
			R[1856] = A;
			A = 0;
			X = 7;
			do
			{
				R[1137 + X] = A;
				X--;
			}
			while (X != 0);
		}
		A = R[1856];
		_n = (_z = A);
		From(39453);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_09A30()
	{
		A = R[1824];
		X = 1;
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			do
			{
				Y = Read(1844 + X);
				Y++;
				A = Y;
				A &= 15;
				_z = A;
				Write(1844 + X, A);
				if (_z == 0)
				{
					T = (byte)(Read(1842 + X) + 1);
					Write(1842 + X, T);
					A = Read(1842 + X);
					T = R[1819];
					C = A >= T;
					_z = (byte)(A - T);
					if (C && _z != 0)
					{
						A = 0;
						Write(1842 + X, A);
					}
				}
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			Back();
			return;
		}
		do
		{
			Y = Read(1844 + X);
			Y--;
			A = Y;
			A &= 15;
			Write(1844 + X, A);
			C = A >= 15;
			if (A == 15)
			{
				T = (byte)(Read(1842 + X) - 1);
				Write(1842 + X, T);
				_n = T;
				if (_n >= 128)
				{
					A = R[1819];
					Write(1842 + X, A);
				}
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_09A77()
	{
		A = R[1824];
		C = (A & 1) != 0;
		A >>= 1;
		X = R[1844];
		A = R[1842];
		_n = (_z = A);
		if (C)
		{
			X = R[1845];
			A = R[1843];
			_n = (_z = A);
		}
		From(39563);
		At_09AA8();
		if (_to == 39563)
		{
			A = X;
			Y = A;
			X = 0;
			do
			{
				A = Read(Word(14) + Y);
				R[1124 + X] = A;
				A = Y;
				C = false;
				Add(16);
				Y = A;
				X++;
				C = X >= 13;
				_n = (_z = (byte)(X - 13));
			}
			while (X != 13);
			Back();
		}
	}

	private void At_09AA8()
	{
		A &= 3;
		Y = A;
		A = Read(39584 + Y);
		R[14] = A;
		A = Read(39588 + Y);
		_n = (_z = A);
		R[15] = A;
		Back();
	}

	private void At_09AB8()
	{
		A = R[1824];
		A &= 1;
		Y = A;
		A = Read(1844 + Y);
		A &= 1;
		R[5] = A;
		A = Read(1842 + Y);
		A &= 1;
		X = A;
		A = Read(39606 + X);
		R[1821] = A;
		A = R[1856];
		A &= 1;
		A ^= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A = Read(1844 + Y);
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		Add(128);
		R[1822] = A;
		Y = R[931];
		R[0] = Y;
		A = R[1822];
		R[933 + Y] = A;
		A = R[1821];
		R[932 + Y] = A;
		A = 154;
		R[934 + Y] = A;
		A = 0;
		R[4] = A;
		X = A;
		_n = (_z = X);
		From(39679);
		At_7FED0();
		if (_to == 39679)
		{
			Y = R[0];
			Y++;
			Y++;
			Y++;
			A = byte.MaxValue;
			R[932 + Y] = A;
			R[931] = Y;
			A = 2;
			_n = (_z = A);
			R[1829] = A;
			Back();
		}
	}

	private void At_09B13()
	{
		A = 1;
		_n = (_z = A);
		R[1966] = A;
		Back();
	}

	private void At_09B19()
	{
		A = R[1836];
		A &= 15;
		R[1] = A;
		C = A >= 8;
		if (A < 8)
		{
			A = 152;
			C = true;
			Sub(R[1]);
		}
		else
		{
			A = 168;
			Sub(R[1]);
		}
		R[1] = A;
		Y = 7;
		do
		{
			A = Read(1925 + Y);
			if (A != 0)
			{
				A = Y;
				A <<= 1;
				A <<= 1;
				Push(A);
				X = A;
				A = 183;
				R[516 + X] = A;
				A = Y;
				C = (A & 0x80) != 0;
				A <<= 1;
				AddOnly(140);
				R[517 + X] = A;
				A = 1;
				R[518 + X] = A;
				A = Pull();
				C = (A & 0x80) != 0;
				A <<= 1;
				Add(R[1]);
				R[519 + X] = A;
			}
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		Back();
	}

	private void At_09D54()
	{
		Y = 80;
		do
		{
			Y--;
		}
		while (Y != 0);
		do
		{
			T = Screen.AfterCounters();
			V = (T & 0x40) != 0;
		}
		while (!V);
		A = R[255];
		A |= R[1862];
		R[255] = A;
		X = R[253];
		Y = 16;
		do
		{
			Y--;
		}
		while (Y != 0);
		Write(8192, A);
		Write(8197, X);
		Write(8197, Y);
		A = R[1316];
		_n = (_z = A);
		From(40314);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_09D91()
	{
		A = R[1316];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1860];
			A &= 16;
			R[0] = A;
			A = R[247];
			A &= 16;
			_n = (_z = A);
			if (A == 0)
			{
				At_09DCC();
				return;
			}
			C = A >= R[0];
			_n = (_z = (byte)(A - R[0]));
			if (A == R[0])
			{
				At_09DCC();
				return;
			}
			R[1316]++;
			Y = 0;
			do
			{
				Y--;
				_n = (_z = Y);
			}
			while (Y != 0);
			At_09DB0();
			return;
		}
		From(40399);
		At_09DB0();
		if (_to != 40399)
		{
			return;
		}
		A = R[1316];
		C = A >= 5;
		if (A >= 5)
		{
			C = A >= 7;
			_n = (_z = (byte)(A - 7));
			if (A < 7)
			{
				From(40413);
				At_09B19();
				if (_to != 40413)
				{
					return;
				}
			}
		}
		A = R[1316];
		_n = (_z = A);
		From(40419);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_09DB0()
	{
		do
		{
			T = Screen.AfterCounters();
			V = (T & 0x40) != 0;
		}
		while (!V);
		A = R[255];
		A |= R[1862];
		R[255] = A;
		X = R[253];
		Y = 16;
		do
		{
			Y--;
			_n = (_z = Y);
		}
		while (Y != 0);
		Write(8192, A);
		Write(8197, X);
		Write(8197, Y);
		At_09DCC();
	}

	private void At_09DCC()
	{
		Back();
	}

	private void At_09DF6()
	{
		A = R[1860];
		A &= 12;
		R[1] = A;
		A = 12;
		R[0] = A;
		A = R[247];
		A &= 12;
		_n = R[0];
		_z = (byte)(R[0] & A);
		V = (R[0] & 0x40) != 0;
		if (_z != 0)
		{
			if (A == R[1])
			{
				R[1159]--;
				_n = (_z = R[1159]);
				if (R[1159] != 0)
				{
					goto IL_015b;
				}
				Y = 7;
				_n = (_z = Y);
				if (Y != 0)
				{
					goto IL_013b;
				}
			}
			Y = 16;
			_n = (_z = Y);
			goto IL_013b;
		}
		goto IL_015b;
		IL_015b:
		C = false;
		Back();
		return;
		IL_013b:
		R[1159] = Y;
		C = true;
		Back();
	}

	private void At_09E7A()
	{
		From(40572);
		At_09DF6();
		if (_to != 40572)
		{
			return;
		}
		if (C)
		{
			while (true)
			{
				A &= 8;
				Y = R[1870];
				Y++;
				_z = (byte)(R[0] & A);
				V = (R[0] & 0x40) != 0;
				if (_z != 0)
				{
					Y--;
					Y--;
					if (Y >= 128)
					{
						Y = 3;
					}
				}
				if (Y >= 4)
				{
					Y = 0;
				}
				R[1870] = Y;
				C = Y >= 3;
				_n = (_z = (byte)(Y - 3));
				if (Y != 3)
				{
					A = Y;
					A <<= 1;
					A <<= 1;
					C = (A & 0x80) != 0;
					A <<= 1;
					AddOnly(Read(1911 + Y));
					X = A;
					A = R[1910];
					C = true;
					Sub(Read(38512 + X));
					A = R[1909];
					Sub(Read(38488 + X));
					A = R[247];
					_n = (_z = A);
					if (!C)
					{
						continue;
					}
					if (C)
					{
						break;
					}
				}
				From(40636);
				At_0A0CE();
				if (_to != 40636)
				{
					return;
				}
				A = R[2];
				A |= R[3];
				A |= R[4];
				if (A != 0)
				{
					break;
				}
				A = R[247];
			}
			A = 16;
			R[239] = A;
			Y = 0;
			X = 0;
			do
			{
				A = Read(40479 + X);
				R[770 + Y] = A;
				X++;
				A = X;
				A &= 3;
				X = A;
				Y++;
			}
			while (Y < 16);
			A = R[1836];
			C = false;
			Add(168);
			A &= 240;
			R[1] = A;
			A = R[1834];
			AddOnly(0);
			A &= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			AddOnly(33);
			R[770] = A;
			R[774] = A;
			R[778] = A;
			R[782] = A;
			A = R[1];
			A >>= 1;
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			AddOnly(0);
			R[771] = A;
			C = false;
			AddOnly(96);
			R[775] = A;
			C = false;
			AddOnly(160);
			R[779] = A;
			R[778]++;
			C = false;
			AddOnly(160);
			R[783] = A;
			R[782]++;
			A = byte.MaxValue;
			R[786] = A;
			Y = R[1870];
			Y++;
			if (Y == 4)
			{
				Y = 0;
			}
			A = Y;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			A = 251;
			R[773 + Y] = A;
		}
		A = R[247];
		A &= 16;
		T = R[1860];
		_n = T;
		_z = (byte)(T & A);
		V = (T & 0x40) != 0;
		if (_z == 0)
		{
			A &= 16;
			_n = (_z = A);
			if (A != 0)
			{
				X = R[1870];
				C = X >= 3;
				_n = (_z = (byte)(X - 3));
				if (X != 3)
				{
					A = 16;
					R[235] = A;
					X--;
					_n = (_z = X);
					if (X < 128)
					{
						From(40794);
						LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18();
						if (_to != 40794)
						{
							return;
						}
					}
					X++;
					A = X;
					A <<= 1;
					A <<= 1;
					C = (A & 0x80) != 0;
					A <<= 1;
					AddOnly(Read(1911 + X));
					Y = A;
					A = R[1910];
					C = true;
					Sub(Read(38512 + Y));
					R[1910] = A;
					A = R[1909];
					Sub(Read(38488 + Y));
					R[1909] = A;
					X = R[1870];
					A = Read(1911 + X);
					C = A >= 8;
					if (A < 8)
					{
						X = R[1870];
						T = (byte)(Read(1911 + X) + 1);
						Write(1911 + X, T);
					}
					else
					{
						R[1792]++;
						_n = R[1792];
						if (_n >= 128)
						{
							R[1792]--;
						}
					}
					A = 1;
					_n = (_z = A);
					R[2] = A;
					R[3] = A;
					R[4] = A;
					From(40849);
					At_0A08B();
					if (_to != 40849)
					{
						return;
					}
					X = 2;
					do
					{
						A = X;
						A <<= 1;
						Y = A;
						A = Read(40270 + Y);
						R[0] = A;
						A = Read(40271 + Y);
						R[1] = A;
						A = Read(1911 + X);
						R[2] = A;
						Y = 7;
						do
						{
							A = 244;
							C = Y >= R[2];
							if (Y < R[2])
							{
								A = Read(40483 + X);
							}
							Write(Word(0) + Y, A);
							Y--;
						}
						while (Y < 128);
						X--;
					}
					while (X < 128);
				}
				else
				{
					From(40895);
					At_0A088();
					if (_to != 40895)
					{
						return;
					}
				}
				R[1316]++;
				_n = (_z = R[1316]);
			}
		}
		Back();
	}

	private void At_09FCE()
	{
		X = 2;
		_n = (_z = X);
		At_09FD0();
	}

	private void At_09FD0()
	{
		Round_09FD0(0);
	}

	private void At_0A000()
	{
		Round_09FD0(1);
	}

	private void At_0A012()
	{
		Round_09FD0(2);
	}

	private void Round_09FD0(int at)
	{
		switch (at)
		{
		case 0:
			A = X;
			A <<= 1;
			Y = A;
			A = Read(40486 + Y);
			R[0] = A;
			A = Read(40487 + Y);
			R[1] = A;
			A = Read(40492 + Y);
			R[2] = A;
			A = Read(40493 + Y);
			R[3] = A;
			A = X;
			Push(A);
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			AddOnly(Read(1911 + X));
			Push(A);
			Y = A;
			A = R[1910];
			C = true;
			Sub(Read(38512 + Y));
			A = R[1909];
			Sub(Read(38488 + Y));
			if (C)
			{
				goto case 1;
			}
			goto case 2;
		case 1:
			R[1870] = X;
			Y = 13;
			do
			{
				A = Read(40242 + Y);
				Write(Word(0) + Y, A);
				A = Read(40256 + Y);
				Write(Word(2) + Y, A);
				Y--;
			}
			while (Y < 128);
			goto case 2;
		case 2:
			A = Pull();
			X = A;
			Y = 1;
			A = Read(40545 + X);
			Write(Word(0) + Y, A);
			Y++;
			A = Read(40521 + X);
			Write(Word(0) + Y, A);
			Y++;
			A = Read(40497 + X);
			Write(Word(0) + Y, A);
			A = Pull();
			X = A;
			X--;
			if (X >= 128)
			{
				X = 2;
				do
				{
					A = X;
					A <<= 1;
					Y = A;
					A = Read(40270 + Y);
					R[0] = A;
					A = Read(40271 + Y);
					R[1] = A;
					A = Read(1911 + X);
					R[2] = A;
					Y = 7;
					do
					{
						A = 244;
						C = Y >= R[2];
						if (Y < R[2])
						{
							A = Read(40483 + X);
						}
						Write(Word(0) + Y, A);
						Y--;
					}
					while (Y < 128);
					X--;
				}
				while (X < 128);
				R[1316]++;
				_n = (_z = R[1316]);
				Back();
				break;
			}
			goto case 0;
		}
	}

	private void UpdateNextLevelExp_0A057()
	{
		A = byte.MaxValue;
		R[1904] = A;
		R[1905] = A;
		X = 2;
		_n = (_z = X);
		At_0A061();
	}

	private void At_0A061()
	{
		Round_0A061(0);
	}

	private void At_0A07E()
	{
		Round_0A061(1);
	}

	private void At_0A084()
	{
		Round_0A061(2);
	}

	private void Round_0A061(int at)
	{
		switch (at)
		{
		case 0:
			A = X;
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			AddOnly(Read(1911 + X));
			Y = A;
			A = Read(38512 + Y);
			C = true;
			Sub(R[1905]);
			A = Read(38488 + Y);
			Sub(R[1904]);
			if (!C)
			{
				A = Read(38488 + Y);
				R[1904] = A;
				goto case 1;
			}
			goto case 2;
		case 1:
			A = Read(38512 + Y);
			R[1905] = A;
			goto case 2;
		case 2:
			X--;
			_n = (_z = X);
			if (X >= 128)
			{
				Back();
				break;
			}
			goto case 0;
		}
	}

	private void At_0A088()
	{
		From(41098);
		At_0A0CE();
		if (_to == 41098)
		{
			At_0A08B();
		}
	}

	private void At_0A08B()
	{
		A = R[2];
		A |= R[3];
		A |= R[4];
		if (A == 0)
		{
			R[2]++;
			R[3]++;
			R[4]++;
		}
		A = byte.MaxValue;
		R[1904] = A;
		R[1905] = A;
		X = 2;
		do
		{
			A = R[(byte)(2 + X)];
			if (A != 0)
			{
				A = X;
				A <<= 1;
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				AddOnly(Read(1911 + X));
				Y = A;
				A = Read(38512 + Y);
				C = true;
				Sub(R[1905]);
				A = Read(38488 + Y);
				Sub(R[1904]);
				if (!C)
				{
					A = Read(38488 + Y);
					R[1904] = A;
					A = Read(38512 + Y);
					R[1905] = A;
				}
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_0A0CE()
	{
		X = 2;
		do
		{
			A = 0;
			R[(byte)(2 + X)] = A;
			A = X;
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			AddOnly(Read(1911 + X));
			Y = A;
			A = R[1905];
			C = true;
			Sub(Read(38512 + Y));
			A = R[1904];
			Sub(Read(38488 + Y));
			if (!C)
			{
				R[(byte)(2 + X)]++;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		At_0A0F0();
	}

	private void At_0A0F0()
	{
		Back();
	}

	private void At_0A0F1()
	{
		R[1159]--;
		A = R[2043];
		C = A >= 16;
		_n = (_z = (byte)(A - 16));
		if (A != 16)
		{
			At_0A325();
			return;
		}
		A = R[769];
		_n = (_z = A);
		if (A != 0)
		{
			At_0A0F0();
			return;
		}
		A = R[1317];
		C = A >= 3;
		if (A != 3)
		{
			Push(A);
			Y = R[1870];
			A = Read(42632 + Y);
			_n = (_z = A);
			R[1317] = A;
			From(41238);
			PausePaneLOADFROMROMTORAMFORMENUTEXTLEVELUP_0A647();
			if (_to != 41238)
			{
				return;
			}
			A = R[1159];
			A &= 15;
			C = A >= 8;
			_n = (_z = (byte)(A - 8));
			if (A >= 8)
			{
				Y = 7;
				A = R[1870];
				C = (A & 1) != 0;
				A >>= 1;
				A = 244;
				if (!C)
				{
					do
					{
						R[1347 + Y] = A;
						Y--;
						_n = (_z = Y);
					}
					while (Y < 128);
				}
				else
				{
					do
					{
						R[1361 + Y] = A;
						Y--;
						_n = (_z = Y);
					}
					while (Y < 128);
					if (Y < 128)
					{
						goto IL_02eb;
					}
				}
			}
			From(41266);
			PartOfBank0PausePaneLOADFROMROMTORAMFORMENUTEXTS_0A35F();
			if (_to != 41266)
			{
				return;
			}
			A = Pull();
			_n = (_z = A);
			R[1317] = A;
			goto IL_028a;
		}
		goto IL_02eb;
		IL_02eb:
		A = R[1159];
		_n = (_z = A);
		if (A == 0)
		{
			At_0A325();
			return;
		}
		goto IL_028a;
		IL_028a:
		Back();
	}

	private void At_0A148()
	{
		A = 0;
		R[1866] = A;
		R[866] = A;
		A = R[1939];
		C = false;
		AddOnly(208);
		Write(30849, A);
		A = R[1940];
		C = false;
		AddOnly(208);
		Write(30863, A);
		A = R[1792];
		C = false;
		AddOnly(207);
		Write(30723, A);
		A = R[1912];
		C = false;
		Add(55);
		Y = A;
		X = 98;
		do
		{
			A = Y;
			Push(A);
			A = 0;
			R[0] = A;
			A = Read(36219 + Y);
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			From(41344);
			ExperienceConvertionAndDisplayRoutine_0A5A4();
			if (_to != 41344)
			{
				return;
			}
			Write(30746 + X, A);
			A = Y;
			Write(30745 + X, A);
			A = R[0];
			Write(30744 + X, A);
			A = Pull();
			C = true;
			SubOnly(8);
			Y = A;
			A = X;
			C = true;
			Sub(14);
			X = A;
			_n = (_z = X);
		}
		while (X < 128);
		At_0A199();
	}

	private void At_0A199()
	{
		At_0A267();
	}

	private void ManualSaveGameRoutineUPANDA_0A19C()
	{
		From(41374);
		At_0A256();
		if (_to == 41374)
		{
			A = R[248];
			C = A >= 136;
			_n = (_z = (byte)(A - 136));
			if (A != 136)
			{
				At_0A1DC();
			}
			else
			{
				At_0A1A5();
			}
		}
	}

	private void At_0A1A5()
	{
		From(41383);
		RemoveAllSprites_7D24C();
		if (_to != 41383)
		{
			return;
		}
		From(41386);
		MuteMusicWhenLoadingBetweenAreas_7D03D();
		if (_to != 41386)
		{
			return;
		}
		A = 2;
		R[1900] = A;
		R[1901] = A;
		A = 5;
		R[1846] = A;
		A = 0;
		R[1868] = A;
		R[1316] = A;
		R[1317] = A;
		R[1160] = A;
		R[1881] = A;
		R[1909] = A;
		R[1910] = A;
		A = 6;
		R[1896] = A;
		X = 1;
		_n = (_z = X);
		do
		{
			From(41432);
			LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18();
			if (_to != 41432)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		At_0A1DC();
	}

	private void At_0A1DC()
	{
		Back();
	}

	private void PausePanePointer5Table1DE4_0A1DD()
	{
		A = R[248];
		C = A >= 136;
		_n = (_z = (byte)(A - 136));
		if (A == 136)
		{
			At_0A1A5();
			return;
		}
		Y = 7;
		A = 0;
		do
		{
			A |= Read(1915 + Y);
			Y--;
		}
		while (Y < 128);
		C = A >= 0;
		_n = (_z = A);
		if (A == 0)
		{
			At_0A256();
			return;
		}
		From(41459);
		At_09DF6();
		if (_to != 41459)
		{
			return;
		}
		if (!C)
		{
			At_0A256();
			return;
		}
		A &= 8;
		Y = R[1865];
		do
		{
			Y++;
			_z = (byte)(R[0] & A);
			if (_z != 0)
			{
				Y--;
				Y--;
				if (Y >= 128)
				{
					Y = 7;
				}
			}
			if (Y >= 8)
			{
				Y = 0;
			}
			X = Read(1915 + Y);
		}
		while (X == 0);
		R[1865] = Y;
		A = 16;
		R[239] = A;
		A = R[1836];
		C = false;
		Add(120);
		A &= 240;
		R[1] = A;
		A = R[1834];
		AddOnly(0);
		A &= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		AddOnly(32);
		R[770] = A;
		A = R[1];
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Add(225);
		R[771] = A;
		A = 143;
		R[772] = A;
		Y = 14;
		A = 244;
		do
		{
			R[773 + Y] = A;
			Y--;
		}
		while (Y < 128);
		R[788] = Y;
		A = R[1865];
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = 250;
		_n = (_z = A);
		R[773 + Y] = A;
		At_0A256();
	}

	private void At_0A256()
	{
		A = R[1860];
		A &= 16;
		R[0] = A;
		A = R[247];
		A &= 16;
		_n = (_z = A);
		if (A == 0)
		{
			At_0A26A();
			return;
		}
		C = A >= R[0];
		_n = (_z = (byte)(A - R[0]));
		if (A == R[0])
		{
			At_0A26A();
		}
		else
		{
			At_0A267();
		}
	}

	private void At_0A267()
	{
		R[1316]++;
		_n = (_z = R[1316]);
		At_0A26A();
	}

	private void At_0A26A()
	{
		Back();
	}

	private void At_0A26B()
	{
		A = R[1836];
		C = false;
		Add(120);
		X = A;
		A = R[1834];
		Add(0);
		_n = (_z = A);
		From(41593);
		At_09AA8();
		if (_to != 41593)
		{
			return;
		}
		A = X;
		A &= 224;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Y = A;
		X = 0;
		A = 4;
		R[0] = A;
		do
		{
			A = 0;
			R[1] = A;
			do
			{
				A = 12;
				_n = (_z = A);
				R[2] = A;
				do
				{
					From(41618);
					At_0A2D4();
					if (_to != 41618)
					{
						return;
					}
					A = Y;
					C = false;
					Add(16);
					Y = A;
					A <<= 1;
					A <<= 1;
					A <<= 1;
					C = (A & 0x80) != 0;
					A <<= 1;
					if (!C)
					{
						X++;
						X++;
						X++;
						X++;
					}
					R[2]--;
					_n = (_z = R[2]);
				}
				while (R[2] != 0);
				A = Y;
				C = true;
				SubOnly(191);
				Y = A;
				A &= 15;
				if (A == 0)
				{
					A = R[14];
					C = false;
					Add(208);
					R[14] = A;
					if (C)
					{
						R[15]++;
					}
					A = Y;
					C = true;
					SubOnly(16);
					Y = A;
				}
				A = X;
				C = true;
				Sub(24);
				X = A;
				A = R[1];
				A ^= 128;
				_z = A;
				R[1] = A;
			}
			while (_z != 0);
			X++;
			R[0]--;
			_n = (_z = R[0]);
		}
		while (R[0] != 0);
		At_0A267();
	}

	private void At_0A2D4()
	{
		A = Y;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A = Read(Word(14) + Y);
		A &= 192;
		if (!C)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			_n = R[1];
			_z = (byte)(R[1] & A);
			V = (R[1] & 0x40) != 0;
			if (_n < 128)
			{
				goto IL_023f;
			}
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
		}
		else
		{
			_n = R[1];
			V = (R[1] & 0x40) != 0;
			if (_n < 128)
			{
				A >>= 1;
				C = (A & 1) != 0;
				A >>= 1;
			}
		}
		A |= R[1318 + X];
		_n = (_z = A);
		goto IL_023f;
		IL_023f:
		R[1318 + X] = A;
		Back();
	}

	private void At_0A2F8()
	{
		From(41722);
		PausePaneLOADFROMROMTORAMFORMENUTEXTLEVELUP_0A647();
		if (_to == 41722)
		{
			At_0A301();
		}
	}

	private void InvolvesPausePaneDecidingWhatToDrawBasedOnWhatSp_0A2FE()
	{
		From(41728);
		InvolvesPausePaneDecidingWhatToDrawBasedOnWhatSp_0A5E3();
		if (_to == 41728)
		{
			At_0A301();
		}
	}

	private void At_0A301()
	{
		From(41731);
		PartOfBank0PausePaneLOADFROMROMTORAMFORMENUTEXTS_0A35F();
		if (_to == 41731)
		{
			R[1317]++;
			A = R[1317];
			C = A >= 10;
			_n = (_z = (byte)(A - 10));
			if (A >= 10)
			{
				At_0A325();
			}
			else
			{
				Back();
			}
		}
	}

	private void At_0A30F()
	{
		A = 1;
		_n = (_z = A);
		R[234] = A;
		if (_z != 0)
		{
			At_0A325();
		}
		else
		{
			At_0A315();
		}
	}

	private void At_0A315()
	{
		A = 136;
		_n = (_z = A);
		R[1382] = A;
		if (_z != 0)
		{
			At_0A325();
		}
		else
		{
			At_0A31C();
		}
	}

	private void At_0A31C()
	{
		A = 192;
		R[1871] = A;
		A = 8;
		_n = (_z = A);
		R[238] = A;
		At_0A325();
	}

	private void At_0A325()
	{
		R[1316]++;
		_n = (_z = R[1316]);
		Back();
	}

	private void At_0A329()
	{
		R[1382]--;
		A = R[1382];
		C = A >= byte.MaxValue;
		_n = (_z = (byte)(A - 255));
		if (A == byte.MaxValue)
		{
			At_0A325();
		}
		else
		{
			Back();
		}
	}

	private void At_0A334()
	{
		A = 0;
		_n = (_z = A);
		R[234] = A;
		At_0A338();
	}

	private void At_0A338()
	{
		A = 0;
		_n = (_z = A);
		R[1868] = A;
		R[1317] = A;
		R[1316] = A;
		R[1383] = A;
		Back();
	}

	private void PausePaneLOADFROMROMTORAMFORMENUTEXTSPELL_0A347()
	{
		Y = 0;
		do
		{
			A = Read(39962 + Y);
			Write(30720 + Y, A);
			Y++;
		}
		while (Y != 0);
		do
		{
			A = Read(40218 + Y);
			Write(30976 + Y, A);
			Y++;
			C = Y >= 24;
			_n = (_z = (byte)(Y - 24));
			if (Y == 24)
			{
				At_0A31C();
				return;
			}
		}
		while (Y != 24);
		PartOfBank0PausePaneLOADFROMROMTORAMFORMENUTEXTS_0A35F();
	}

	private void PartOfBank0PausePaneLOADFROMROMTORAMFORMENUTEXTS_0A35F()
	{
		From(41825);
		At_0A546();
		if (_to != 41825)
		{
			return;
		}
		do
		{
			From(41828);
			At_0A3B3();
			if (_to != 41828)
			{
				return;
			}
			A &= 254;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(200);
			_n = (_z = A);
			From(41837);
			At_0A558();
			if (_to != 41837)
			{
				return;
			}
			A = 15;
			_n = (_z = A);
			R[5] = A;
			From(41844);
			At_0A56B();
			if (_to != 41844)
			{
				return;
			}
			if (_z != 0)
			{
				A = R[4];
				if (A != 0)
				{
					goto IL_019d;
				}
				A = 63;
				R[5] = A;
				A = 243;
				if (A != 0)
				{
					goto IL_018f;
				}
			}
			A = R[4];
			if (A == 3)
			{
				A = 207;
				R[5] = A;
				A = 252;
				goto IL_018f;
			}
			goto IL_019d;
			IL_018f:
			R[6] = A;
			goto IL_019d;
			IL_019d:
			A = R[2];
			C = (A & 1) != 0;
			A >>= 1;
			A = R[5];
			if (!C)
			{
				A = R[6];
			}
			A &= R[1318 + X];
			_n = (_z = A);
			R[1318 + X] = A;
			From(41890);
			At_0A589();
			if (_to != 41890)
			{
				return;
			}
		}
		while (!C);
		At_0A3A5();
	}

	private void At_0A3A5()
	{
		A = byte.MaxValue;
		R[867 + Y] = A;
		R[866] = Y;
		A = 1;
		_n = (_z = A);
		R[1829] = A;
		Back();
	}

	private void At_0A3B3()
	{
		A = R[1];
		C = false;
		Add(120);
		_n = (_z = A);
		Push(Flags);
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		R[3] = A;
		Flags = Pull();
		A = R[0];
		AddOnly(0);
		A &= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		AddOnly(35);
		R[867 + Y] = A;
		A = R[1317];
		C = false;
		Add(1);
		_n = (_z = A);
		R[2] = A;
		Back();
	}

	private void At_0A3D7()
	{
		R[1317]--;
		_n = (_z = R[1317]);
		if (R[1317] >= 128)
		{
			At_0A267();
			return;
		}
		A = R[1836];
		C = false;
		Add(120);
		X = A;
		A = R[1834];
		Add(0);
		_n = (_z = A);
		From(41965);
		At_09AA8();
		if (_to != 41965)
		{
			return;
		}
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		Y = A;
		A = R[1317];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(16);
		_n = (_z = A);
		From(41983);
		At_0A57E();
		if (_to != 41983)
		{
			return;
		}
		X = 0;
		do
		{
			A = Read(Word(14) + Y);
			R[1370 + X] = A;
			Y++;
			A = Y;
			A &= 15;
			if (A == 0)
			{
				A = 208;
				_n = (_z = A);
				C = false;
				From(42002);
				At_0A57E();
				if (_to != 42002)
				{
					return;
				}
				A = Y;
				C = true;
				Sub(16);
				Y = A;
			}
			X++;
		}
		while (X < 7);
		A = 0;
		R[0] = A;
		R[1] = A;
		do
		{
			X = R[0];
			A = R[1370 + X];
			A &= 192;
			C = (A & 0x80) != 0;
			A <<= 1;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			_n = (_z = Y);
			From(42033);
			At_7DFDB();
			if (_to != 42033)
			{
				return;
			}
			A = R[1370 + X];
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			X = R[1];
			_n = (_z = X);
			From(42044);
			At_7C24F();
			if (_to != 42044)
			{
				return;
			}
			Y++;
			_n = (_z = Y);
			From(42048);
			At_7C24F();
			if (_to != 42048)
			{
				return;
			}
			R[1] = X;
			R[0]++;
			C = X >= 14;
			_n = (_z = (byte)(X - 14));
		}
		while (X < 14);
		From(42059);
		At_0A546();
		if (_to != 42059)
		{
			return;
		}
		do
		{
			From(42062);
			At_0A3B3();
			if (_to != 42062)
			{
				return;
			}
			A >>= 1;
			C = false;
			AddOnly(1);
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(192);
			_n = (_z = A);
			From(42074);
			At_0A558();
			if (_to != 42074)
			{
				return;
			}
			From(42077);
			At_0A56B();
			if (_to != 42077)
			{
				return;
			}
			A = 240;
			R[6] = A;
			A = R[1836];
			C = false;
			Add(120);
			A &= 240;
			R[7] = A;
			A &= 224;
			if (A != R[7])
			{
				A = R[4];
				if (A != 0)
				{
					goto IL_06ee;
				}
				A = 243;
				if (A != 0)
				{
					goto IL_06e0;
				}
			}
			A = R[4];
			if (A == 3)
			{
				A = 252;
				goto IL_06e0;
			}
			goto IL_06ee;
			IL_06e0:
			R[6] = A;
			goto IL_06ee;
			IL_06ee:
			C = X >= 4;
			if (X >= 4)
			{
				A = R[2];
				C = (A & 1) != 0;
				A >>= 1;
				A = R[6];
				if (C)
				{
					goto IL_0758;
				}
			}
			A = byte.MaxValue;
			goto IL_0758;
			IL_0758:
			A &= R[1318 + X];
			_n = (_z = A);
			From(42134);
			At_0A589();
			if (_to != 42134)
			{
				return;
			}
		}
		while (!C);
		At_0A3A5();
	}

	private void InvolvesDrawingTheSpellMenu_0A49F()
	{
		Y = R[866];
		A = 192;
		R[7] = A;
		A = 2;
		R[8] = A;
		X = 0;
		do
		{
			A = R[1836];
			C = false;
			Add(120);
			A &= 240;
			R[1] = A;
			A = R[1834];
			AddOnly(0);
			R[0] = A;
			A = R[1];
			A ^= byte.MaxValue;
			C = false;
			AddOnly(1);
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			if (A == 0 || A >= 7)
			{
				A = 7;
			}
			R[6] = A;
			A = 7;
			R[3] = A;
			while (true)
			{
				A = R[1317];
				A <<= 1;
				A <<= 1;
				A <<= 1;
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				R[4] = (byte)((uint)(R[4] << 1) | (C ? 1u : 0u));
				C = (A & 0x80) != 0;
				A <<= 1;
				R[4] = (byte)((uint)(R[4] << 1) | (C ? 1u : 0u));
				C = false;
				Add(R[7]);
				R[5] = A;
				A = R[4];
				AddOnly(0);
				A &= 3;
				R[4] = A;
				A = R[1];
				A >>= 1;
				A >>= 1;
				C = (A & 1) != 0;
				A >>= 1;
				AddOnly(R[5]);
				R[868 + Y] = A;
				A = R[0];
				A &= 1;
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				Add(32);
				AddOnly(R[4]);
				R[867 + Y] = A;
				A = R[6];
				A <<= 1;
				R[869 + Y] = A;
				Y++;
				Y++;
				Y++;
				while (true)
				{
					A = R[1342 + X];
					R[867 + Y] = A;
					X++;
					A = R[1342 + X];
					R[868 + Y] = A;
					X++;
					A = R[1];
					C = false;
					Add(16);
					R[1] = A;
					if (C)
					{
						R[0]++;
					}
					Y++;
					Y++;
					R[3]--;
					if (R[3] == 0)
					{
						break;
					}
					R[6]--;
					if (R[6] != 0)
					{
						continue;
					}
					goto IL_04f0;
				}
				break;
				IL_04f0:
				A = R[3];
				R[6] = A;
			}
			A = 224;
			R[7] = A;
			R[8]--;
			_n = (_z = R[8]);
		}
		while (R[8] != 0);
		Back();
	}

	private void At_0A546()
	{
		From(42312);
		InvolvesDrawingTheSpellMenu_0A49F();
		if (_to == 42312)
		{
			A = R[1834];
			R[0] = A;
			A = R[1836];
			R[1] = A;
			A = 0;
			_n = (_z = A);
			R[4] = A;
			Back();
		}
	}

	private void At_0A558()
	{
		AddOnly(R[3]);
		R[868 + Y] = A;
		A = 1;
		R[869 + Y] = A;
		A = R[2];
		A &= 254;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(R[4]);
		X = A;
		_n = (_z = X);
		Back();
	}

	private void At_0A56B()
	{
		A = 240;
		R[6] = A;
		A = R[1836];
		C = false;
		Add(120);
		A &= 240;
		R[7] = A;
		A &= 224;
		C = A >= R[7];
		_n = (_z = (byte)(A - R[7]));
		Back();
	}

	private void At_0A57E()
	{
		Add(R[14]);
		R[14] = A;
		A = R[15];
		Add(0);
		_n = (_z = A);
		R[15] = A;
		Back();
	}

	private void At_0A589()
	{
		R[870 + Y] = A;
		Y++;
		Y++;
		Y++;
		Y++;
		A = R[1];
		C = false;
		Add(32);
		R[1] = A;
		A = R[0];
		Add(0);
		R[0] = A;
		R[4]++;
		A = R[4];
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		Back();
	}

	private void ExperienceConvertionAndDisplayRoutine_0A5A4()
	{
		Y = 208;
		do
		{
			Y++;
			C = true;
			Sub(232);
			if (!C)
			{
				R[0]--;
			}
			R[0]--;
			R[0]--;
			R[0]--;
		}
		while (R[0] < 128);
		C = false;
		Add(232);
		if (C)
		{
			R[0]++;
		}
		R[0]++;
		R[0]++;
		R[0]++;
		Y--;
		R[1] = Y;
		Y = 208;
		while (true)
		{
			Y++;
			C = true;
			Sub(100);
			if (!C)
			{
				R[0]--;
				if (R[0] >= 128)
				{
					break;
				}
			}
		}
		AddOnly(100);
		Y--;
		R[0] = Y;
		Y = 208;
		do
		{
			Y++;
			C = true;
			Sub(10);
		}
		while (C);
		Add(218);
		Y--;
		_n = (_z = Y);
		Back();
	}

	private void InvolvesPausePaneDecidingWhatToDrawBasedOnWhatSp_0A5E3()
	{
		A = R[1317];
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(39770 + Y);
		R[2] = A;
		A = Read(39771 + Y);
		R[3] = A;
		A = Read(39790 + Y);
		R[4] = A;
		A = Read(39791 + Y);
		R[5] = A;
		Y = 13;
		_n = (_z = Y);
		At_0A5FE();
	}

	private void At_0A5FE()
	{
		Round_0A5FE(0);
	}

	private void At_0A610()
	{
		Round_0A5FE(1);
	}

	private void At_0A619()
	{
		Round_0A5FE(2);
	}

	private void Round_0A5FE(int at)
	{
		switch (at)
		{
		case 0:
			A = Read(Word(2) + Y);
			R[1342 + Y] = A;
			A = Read(Word(4) + Y);
			X = R[1317];
			if (X < 8)
			{
				Push(A);
				A = Read(1915 + X);
				goto case 1;
			}
			goto case 2;
		case 1:
			X = A;
			A = Pull();
			if (X == 0)
			{
				A = Read(39878 + Y);
			}
			goto case 2;
		case 2:
			{
				R[1356 + Y] = A;
				Y--;
				if (Y < 128)
				{
					goto case 0;
				}
				X = R[1865];
				if (X == 0)
				{
					while (true)
					{
						R[1865] = X;
						A = Read(1915 + X);
						if (A != 0)
						{
							break;
						}
						X++;
						C = X >= 8;
						_n = (_z = (byte)(X - 8));
						if (X < 8)
						{
							continue;
						}
						goto IL_01a0;
					}
				}
				goto IL_01ac;
			}
			IL_0267:
			Back();
			break;
			IL_01a0:
			if (X < 8)
			{
				goto IL_01ac;
			}
			goto IL_0267;
			IL_01ac:
			C = X >= R[1317];
			_n = (_z = (byte)(X - R[1317]));
			if (X == R[1317])
			{
				A = Read(1915 + X);
				_n = (_z = A);
				if (A != 0)
				{
					A = 250;
					_n = (_z = A);
					R[1357] = A;
				}
			}
			goto IL_0267;
		}
	}

	private void PausePaneLOADFROMROMTORAMFORMENUTEXTLEVELUP_0A647()
	{
		A = R[1317];
		A <<= 1;
		Y = A;
		A = Read(39810 + Y);
		R[2] = A;
		A = Read(39811 + Y);
		R[3] = A;
		A = Read(39830 + Y);
		R[4] = A;
		A = Read(39831 + Y);
		R[5] = A;
		Y = 13;
		do
		{
			A = Read(Word(2) + Y);
			R[1342 + Y] = A;
			A = Read(Word(4) + Y);
			R[1356 + Y] = A;
			Y--;
		}
		while (Y < 128);
		X = R[1870];
		A = Read(42563 + X);
		C = A >= R[1317];
		_n = (_z = (byte)(A - R[1317]));
		if (A == R[1317])
		{
			A = X;
			X = 251;
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (C)
			{
				R[1348] = X;
				Back();
				return;
			}
			R[1362] = X;
		}
		Back();
	}

	private void At_0A68B()
	{
		Y = R[1870];
		C = Y >= 3;
		if (Y != 3)
		{
			A = R[1317];
			Push(A);
			A = Read(42632 + Y);
			_n = (_z = A);
			R[1317] = A;
			From(42654);
			PausePaneLOADFROMROMTORAMFORMENUTEXTLEVELUP_0A647();
			if (_to != 42654)
			{
				return;
			}
			From(42657);
			PartOfBank0PausePaneLOADFROMROMTORAMFORMENUTEXTS_0A35F();
			if (_to != 42657)
			{
				return;
			}
			A = Pull();
			R[1317] = A;
			A = 96;
		}
		else
		{
			A = 32;
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(149 + X)] = Y;
				R[(byte)(149 + X)] = Y;
				Lost(42686);
				return;
			}
		}
		R[1159] = A;
		A = R[1871];
		A |= 192;
		_n = (_z = A);
		R[1871] = A;
		At_0A325();
	}

	private void At_0A6D2()
	{
		X = 4;
		_n = (_z = X);
		do
		{
			R[16] = X;
			From(42712);
			OccursWhenBreakBlockStabBlock_0A6DD();
			if (_to != 42712)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		At_0A6DC();
	}

	private void At_0A6DC()
	{
		Back();
	}

	private void OccursWhenBreakBlockStabBlock_0A6DD()
	{
		A = R[1050 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_0A6DC();
			return;
		}
		R[1050 + X]++;
		Y = A;
		if (Y < 128)
		{
			C = A >= 18;
			if (A >= 18)
			{
				goto IL_0096;
			}
			A &= 7;
			C = A >= 1;
			_n = (_z = (byte)(A - 1));
			if (A != 1)
			{
				At_0A6DC();
				return;
			}
			A = Y;
			A &= 24;
			C = (A & 1) != 0;
			A >>= 1;
			Add(12);
			if (A != 0)
			{
				goto IL_02c7;
			}
		}
		A &= 127;
		C = A >= 32;
		if (A == 32)
		{
			goto IL_00b6;
		}
		C = A >= 48;
		if (A >= 48)
		{
			goto IL_0096;
		}
		A &= 15;
		C = A >= 7;
		_n = (_z = (byte)(A - 7));
		if (A != 7)
		{
			At_0A6DC();
			return;
		}
		A = Y;
		A >>= 1;
		A >>= 1;
		A &= 12;
		goto IL_02c7;
		IL_02c7:
		Y = A;
		X = R[866];
		A = Read(42682 + Y);
		R[870 + X] = A;
		A = Read(42683 + Y);
		R[871 + X] = A;
		A = Read(42684 + Y);
		R[875 + X] = A;
		A = Read(42685 + Y);
		R[876 + X] = A;
		X = R[16];
		A = R[1055 + X];
		A &= 1;
		A <<= 1;
		A <<= 1;
		Push(A);
		A = R[1065 + X];
		R[2] = A;
		A = R[1060 + X];
		R[3] = A;
		A = 8;
		R[0] = A;
		A = R[2];
		C = (A & 0x80) != 0;
		A <<= 1;
		R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
		A &= 224;
		R[1] = A;
		A = R[3];
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A |= R[1];
		R[1] = A;
		X = R[866];
		A = Pull();
		A |= R[0];
		R[867 + X] = A;
		R[872 + X] = A;
		A = X;
		C = false;
		Add(10);
		R[866] = A;
		A = R[1];
		R[868 + X] = A;
		Add(1);
		R[873 + X] = A;
		A = 130;
		R[869 + X] = A;
		R[874 + X] = A;
		A = byte.MaxValue;
		R[877 + X] = A;
		A = 1;
		R[1829] = A;
		X = R[16];
		_n = (_z = X);
		Back();
		return;
		IL_0096:
		A = 0;
		R[1050 + X] = A;
		goto IL_00b6;
		IL_00b6:
		A = R[1075 + X];
		R[0] = A;
		A = R[1080 + X];
		R[1] = A;
		Y = R[1070 + X];
		A = 66;
		_n = (_z = A);
		Write(Word(0) + Y, A);
		Back();
	}

	private void At_0A7AB()
	{
		Y = 240;
		do
		{
			Y--;
		}
		while (Y != 0);
		do
		{
			T = Screen.AfterCounters();
			V = (T & 0x40) != 0;
		}
		while (!V);
		A = R[255];
		A |= R[1862];
		R[255] = A;
		X = R[253];
		Y = 16;
		do
		{
			Y--;
		}
		while (Y != 0);
		Write(8192, A);
		Write(8197, X);
		Write(8197, Y);
		R[18]++;
		A = R[18];
		A &= 7;
		_n = (_z = A);
		if (A == 0)
		{
			Y = 9;
			do
			{
				A = Read(42913 + Y);
				R[770 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = R[771];
			C = true;
			Sub(R[1890]);
			R[771] = A;
			A = 2;
			R[237] = A;
			R[1890]++;
			A = R[1890];
			A &= 15;
			_n = (_z = A);
			if (A == 0)
			{
				R[1890] = A;
				A = 16;
				R[0] = A;
				A = 99;
				R[1] = A;
				X = 81;
				do
				{
					Y = 7;
					do
					{
						A = X;
						Write(Word(0) + Y, A);
						Y--;
					}
					while (Y < 128);
					X = 86;
					A = R[0];
					C = false;
					Add(16);
					R[0] = A;
					C = A >= 48;
				}
				while (A != 48);
				A = 0;
				R[1316] = A;
				A = R[1942];
				A &= 254;
				_n = (_z = A);
				R[1942] = A;
			}
		}
		Back();
	}

	private void At_0A82A()
	{
		A = R[1853];
		_n = (_z = A);
		From(43055);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_0A85A()
	{
		From(43100);
		RemoveAllSprites_7D24C();
		if (_to == 43100)
		{
			A = 6;
			R[1829] = A;
			R[1853]++;
			_n = (_z = R[1853]);
			Back();
		}
	}

	private void At_0A869()
	{
		A = 2;
		_n = (_z = A);
		From(43117);
		SwapCHR_7FFB1();
		if (_to != 43117)
		{
			return;
		}
		A = R[255];
		A &= 251;
		Write(8192, A);
		A = Read(8194);
		A = 32;
		Y = 0;
		Write(8198, A);
		Write(8198, Y);
		A = 9;
		R[0] = A;
		do
		{
			X = 2;
			do
			{
				Y = 31;
				A = Read(43110 + X);
				do
				{
					Write(8199, A);
					Y--;
				}
				while (Y < 128);
				X--;
			}
			while (X < 128);
			R[0]--;
		}
		while (R[0] < 128);
		R[1846]++;
		_n = (_z = R[1846]);
		Back();
	}

	private void StartupInitBeginGame_0AA08()
	{
		R[1848] = A;
		R[1798] = A;
		R[1799] = A;
		R[1377] = A;
		R[1864] = A;
		R[1855] = A;
		R[1884] = A;
		R[1793] = A;
		X = 1;
		_n = (_z = X);
		R[1885] = X;
		R[1887] = X;
		do
		{
			From(43562);
			LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18();
			if (_to != 43562)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		R[1800] = X;
		From(43571);
		UpdateNextLevelExp_0A057();
		if (_to == 43571)
		{
			Y = 136;
			do
			{
				A = Read(43391 + Y);
				Write(26967 + Y, A);
				Y--;
				_n = (_z = Y);
			}
			while (Y != 0);
			Back();
		}
	}

	private bool GoIn0(int at)
	{
		switch (at)
		{
		case 32997:
			ChandeliersInNorthCastle_080E5();
			return true;
		case 33006:
			At_080EE();
			return true;
		case 33088:
			At_08140();
			return true;
		case 33097:
			InitializationStuff_08149();
			return true;
		case 33147:
			At_0817B();
			return true;
		case 33187:
			At_081A3();
			return true;
		case 33201:
			At_081B1();
			return true;
		case 33213:
			At_081BD();
			return true;
		case 33270:
			At_081F6();
			return true;
		case 33287:
			At_08207();
			return true;
		case 33313:
			At_08221();
			return true;
		case 33314:
			At_08222();
			return true;
		case 33412:
			Overworld1_08284();
			return true;
		case 33590:
			At_08336();
			return true;
		case 33640:
			At_08368();
			return true;
		case 33697:
			At_083A1();
			return true;
		case 33707:
			At_083AB();
			return true;
		case 33803:
			At_0840B();
			return true;
		case 33810:
			At_08412();
			return true;
		case 33819:
			At_0841B();
			return true;
		case 33983:
			Overworld2_084BF();
			return true;
		case 34060:
			At_0850C();
			return true;
		case 34136:
			Overworld3_08558();
			return true;
		case 34261:
			At_085D5();
			return true;
		case 34299:
			At_085FB();
			return true;
		case 34304:
			At_08600();
			return true;
		case 34335:
			At_0861F();
			return true;
		case 34375:
			At_08647();
			return true;
		case 34462:
			At_0869E();
			return true;
		case 34479:
			At_086AF();
			return true;
		case 34575:
			BlockedByTileOrNotRoutine_0870F();
			return true;
		case 34598:
			At_08726();
			return true;
		case 34600:
			At_08728();
			return true;
		case 34690:
			At_08782();
			return true;
		case 34715:
			At_0879B();
			return true;
		case 34803:
			Overworld4_087F3();
			return true;
		case 34994:
			At_088B2();
			return true;
		case 34995:
			At_088B3();
			return true;
		case 35048:
			DefineOverworldBoundariesMountainOrWater_088E8();
			return true;
		case 35144:
			OverworldRedrawingHorizontalMovement_08948();
			return true;
		case 35335:
			At_08A07();
			return true;
		case 35341:
			At_08A0D();
			return true;
		case 35354:
			Overworld6_08A1A();
			return true;
		case 35403:
			At_08A4B();
			return true;
		case 35415:
			At_08A57();
			return true;
		case 35449:
			At_08A79();
			return true;
		case 35586:
			At_08B02();
			return true;
		case 35642:
			At_08B3A();
			return true;
		case 35650:
			At_08B42();
			return true;
		case 35689:
			At_08B69();
			return true;
		case 35694:
			At_08B6E();
			return true;
		case 35702:
			At_08B76();
			return true;
		case 35752:
			At_08BA8();
			return true;
		case 35775:
			At_08BBF();
			return true;
		case 35823:
			At_08BEF();
			return true;
		case 35825:
			At_08BF1();
			return true;
		case 35827:
			At_08BF3();
			return true;
		case 35829:
			At_08BF5();
			return true;
		case 35838:
			At_08BFE();
			return true;
		case 35888:
			At_08C30();
			return true;
		case 35909:
			At_08C45();
			return true;
		case 35912:
			At_08C48();
			return true;
		case 35927:
			At_08C57();
			return true;
		case 36065:
			SideViewInitializationWhenEnteringAKeyArea_08CE1();
			return true;
		case 36291:
			SpellCastingRoutine_08DC3();
			return true;
		case 36420:
			At_08E44();
			return true;
		case 36440:
			JumpSpell_08E58();
			return true;
		case 36445:
			LifeSpell_08E5D();
			return true;
		case 36467:
			SpellSpell_08E73();
			return true;
		case 36493:
			ShieldSpell_08E8D();
			return true;
		case 36501:
			At_08E95();
			return true;
		case 36502:
			ReflectSpell_08E96();
			return true;
		case 36696:
			At_08F58();
			return true;
		case 36740:
			At_08F84();
			return true;
		case 36791:
			At_08FB7();
			return true;
		case 36858:
			At_08FFA();
			return true;
		case 36864:
			At_09000();
			return true;
		case 36921:
			At_09039();
			return true;
		case 36922:
			At_0903A();
			return true;
		case 36935:
			RelatedToSideViewInitialization_09047();
			return true;
		case 37101:
			At_090ED();
			return true;
		case 37200:
			PlaceElevatorSpawn_09150();
			return true;
		case 37262:
			At_0918E();
			return true;
		case 37284:
			FairySpell_091A4();
			return true;
		case 37350:
			ThunderSpell_091E6();
			return true;
		case 37429:
			RelatedToPaletteCyclingFlashing_09235();
			return true;
		case 37567:
			SideView3_092BF();
			return true;
		case 37795:
			At_093A3();
			return true;
		case 37804:
			At_093AC();
			return true;
		case 37808:
			At_093B0();
			return true;
		case 37820:
			SideView4Walking_093BC();
			return true;
		case 37931:
			At_0942B();
			return true;
		case 37946:
			JumpTo143A_0943A();
			return true;
		case 37951:
			At_0943F();
			return true;
		case 38019:
			SwordSlash_09483();
			return true;
		case 38043:
			At_0949B();
			return true;
		case 38082:
			At_094C2();
			return true;
		case 38085:
			LinkJumpingRoutine_094C5();
			return true;
		case 38300:
			At_0959C();
			return true;
		case 38411:
			SetSoundOfSwordSlash_0960B();
			return true;
		case 38415:
			At_0960F();
			return true;
		case 38416:
			Goto1610_09610();
			return true;
		case 38541:
			HubUpdateRoutine_0968D();
			return true;
		case 38568:
			At_096A8();
			return true;
		case 38684:
			At_0971C();
			return true;
		case 38897:
			FireSpell_097F1();
			return true;
		case 38906:
			ElseGoto17FA_097FA();
			return true;
		case 38908:
			At_097FC();
			return true;
		case 38983:
			CheckForFireSpell_09847();
			return true;
		case 39048:
			At_09888();
			return true;
		case 39078:
			At_098A6();
			return true;
		case 39101:
			At_098BD();
			return true;
		case 39103:
			At_098BF();
			return true;
		case 39169:
			SetSoundEffectToFlame_09901();
			return true;
		case 39205:
			At_09925();
			return true;
		case 39380:
			At_099D4();
			return true;
		case 39397:
			At_099E5();
			return true;
		case 39398:
			At_099E6();
			return true;
		case 39428:
			At_09A04();
			return true;
		case 39472:
			At_09A30();
			return true;
		case 39543:
			At_09A77();
			return true;
		case 39592:
			At_09AA8();
			return true;
		case 39608:
			At_09AB8();
			return true;
		case 39699:
			At_09B13();
			return true;
		case 39705:
			At_09B19();
			return true;
		case 40276:
			At_09D54();
			return true;
		case 40337:
			At_09D91();
			return true;
		case 40368:
			At_09DB0();
			return true;
		case 40396:
			At_09DCC();
			return true;
		case 40438:
			At_09DF6();
			return true;
		case 40570:
			At_09E7A();
			return true;
		case 40910:
			At_09FCE();
			return true;
		case 40912:
			At_09FD0();
			return true;
		case 40960:
			At_0A000();
			return true;
		case 40978:
			At_0A012();
			return true;
		case 41047:
			UpdateNextLevelExp_0A057();
			return true;
		case 41057:
			At_0A061();
			return true;
		case 41086:
			At_0A07E();
			return true;
		case 41092:
			At_0A084();
			return true;
		case 41096:
			At_0A088();
			return true;
		case 41099:
			At_0A08B();
			return true;
		case 41166:
			At_0A0CE();
			return true;
		case 41200:
			At_0A0F0();
			return true;
		case 41201:
			At_0A0F1();
			return true;
		case 41288:
			At_0A148();
			return true;
		case 41369:
			At_0A199();
			return true;
		case 41372:
			ManualSaveGameRoutineUPANDA_0A19C();
			return true;
		case 41381:
			At_0A1A5();
			return true;
		case 41436:
			At_0A1DC();
			return true;
		case 41437:
			PausePanePointer5Table1DE4_0A1DD();
			return true;
		case 41558:
			At_0A256();
			return true;
		case 41575:
			At_0A267();
			return true;
		case 41578:
			At_0A26A();
			return true;
		case 41579:
			At_0A26B();
			return true;
		case 41684:
			At_0A2D4();
			return true;
		case 41720:
			At_0A2F8();
			return true;
		case 41726:
			InvolvesPausePaneDecidingWhatToDrawBasedOnWhatSp_0A2FE();
			return true;
		case 41729:
			At_0A301();
			return true;
		case 41743:
			At_0A30F();
			return true;
		case 41749:
			At_0A315();
			return true;
		case 41756:
			At_0A31C();
			return true;
		case 41765:
			At_0A325();
			return true;
		case 41769:
			At_0A329();
			return true;
		case 41780:
			At_0A334();
			return true;
		case 41784:
			At_0A338();
			return true;
		case 41799:
			PausePaneLOADFROMROMTORAMFORMENUTEXTSPELL_0A347();
			return true;
		case 41823:
			PartOfBank0PausePaneLOADFROMROMTORAMFORMENUTEXTS_0A35F();
			return true;
		case 41893:
			At_0A3A5();
			return true;
		case 41907:
			At_0A3B3();
			return true;
		case 41943:
			At_0A3D7();
			return true;
		case 42143:
			InvolvesDrawingTheSpellMenu_0A49F();
			return true;
		case 42310:
			At_0A546();
			return true;
		case 42328:
			At_0A558();
			return true;
		case 42347:
			At_0A56B();
			return true;
		case 42366:
			At_0A57E();
			return true;
		case 42377:
			At_0A589();
			return true;
		case 42404:
			ExperienceConvertionAndDisplayRoutine_0A5A4();
			return true;
		case 42467:
			InvolvesPausePaneDecidingWhatToDrawBasedOnWhatSp_0A5E3();
			return true;
		case 42494:
			At_0A5FE();
			return true;
		case 42512:
			At_0A610();
			return true;
		case 42521:
			At_0A619();
			return true;
		case 42567:
			PausePaneLOADFROMROMTORAMFORMENUTEXTLEVELUP_0A647();
			return true;
		case 42635:
			At_0A68B();
			return true;
		case 42706:
			At_0A6D2();
			return true;
		case 42716:
			At_0A6DC();
			return true;
		case 42717:
			OccursWhenBreakBlockStabBlock_0A6DD();
			return true;
		case 42923:
			At_0A7AB();
			return true;
		case 43050:
			At_0A82A();
			return true;
		case 43098:
			At_0A85A();
			return true;
		case 43113:
			At_0A869();
			return true;
		case 43528:
			StartupInitBeginGame_0AA08();
			return true;
		default:
			return false;
		}
	}

	private void At_180EE()
	{
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		X = A;
		X--;
		A = R[1840];
		A &= 240;
		C = A >= 240;
		if (A == 240)
		{
			A = X;
			C = false;
			Add(15);
			X = A;
		}
		A = X;
		_n = (_z = A);
		From(33030);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_1812F()
	{
		A = X;
		_n = (_z = A);
		From(33074);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void BuildPointerForLayerTilesBank1And2_181A3()
	{
		X = R[268];
		A = Read(33179 + X);
		R[12] = A;
		A = 129;
		R[13] = A;
		Y = 8;
		_n = (_z = Y);
		At_181B1();
	}

	private void At_181B1()
	{
		A = Read(Word(12) + Y);
		_n = (_z = A);
		R[269] = A;
		Back();
	}

	private void ObjectsConstructionObject2highXwide_181F3()
	{
		From(33269);
		ObjectsConstructionObject1highXwide_18201();
		if (_to == 33269)
		{
			A = R[0];
			_n = (_z = A);
			R[274] = A;
			From(33277);
			At_7DF4C();
			if (_to == 33277)
			{
				At_18204();
			}
		}
	}

	private void ObjectsConstructionObject1highXwide_18201()
	{
		From(33283);
		At_18247();
		if (_to == 33283)
		{
			At_18204();
		}
	}

	private void At_18204()
	{
		A = R[1841];
		_n = (_z = A);
		At_18207();
	}

	private void At_18207()
	{
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33292);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33292)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33298);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to != 33298)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void ObjectsConstructionObjectXhigh1wideSingleTileTyp_18217()
	{
		From(33305);
		At_18247();
		if (_to == 33305)
		{
			At_18234();
		}
	}

	private void ObjectsConstructionObjectXhigh1wide_1821D()
	{
		From(33311);
		At_18247();
		if (_to != 33311)
		{
			return;
		}
		From(33314);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33314)
		{
			A = R[274];
			_n = (_z = A);
			From(33320);
			At_7DF56();
			if (_to == 33320)
			{
				R[1840] = A;
				R[1841]--;
				A = R[0];
				_n = (_z = A);
				R[274] = A;
				At_18234();
			}
		}
	}

	private void At_18234()
	{
		A = R[1841];
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33340);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33340)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33346);
			At_7DF56();
			if (_to != 33346)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_18247()
	{
		A = X;
		A <<= 1;
		X = A;
		Y = 1;
		A = Read(Word(212) + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		A = Read(33237 + X);
		if (!C)
		{
			A = Read(33207 + X);
		}
		R[274] = A;
		A = Read(33238 + X);
		_n = (_z = A);
		if (!C)
		{
			A = Read(33208 + X);
			_n = (_z = A);
		}
		R[0] = A;
		Back();
	}

	private void ObjectsConstructionObjectCactus_18265()
	{
		From(33383);
		SetRamAddyForObject0E0F_7C947();
		if (_to == 33383)
		{
			A = R[1840];
			A &= 15;
			A |= 144;
			R[1840] = A;
			Y = A;
			A = R[1841];
			A &= 15;
			X = A;
			do
			{
				A = 71;
				Write(Word(14) + Y, A);
				A = Y;
				C = true;
				Sub(16);
				Y = A;
				X--;
			}
			while (X != 0);
			A = 70;
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void ObjectsConstructionObjectLavaPit_1828A()
	{
		A = R[1840];
		A &= 15;
		A |= 160;
		R[1840] = A;
		A = 128;
		R[274] = A;
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33441);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33441)
			{
				return;
			}
			do
			{
				A = R[274];
				_n = (_z = A);
				From(33447);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33447)
				{
					return;
				}
				X--;
			}
			while (X < 128);
			A = 137;
			_n = (_z = A);
			R[274] = A;
			From(33458);
			At_7DF4C();
			if (_to != 33458)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void ObjectsConstructionObjectElevator_182BA()
	{
		A = R[266];
		_n = (_z = A);
		R[1879] = A;
		Back();
	}

	private void SmallObjectsConstructionLockedDoorYpos8_182C1()
	{
		A = R[266];
		_n = (_z = A);
		R[1880] = A;
		Back();
	}

	private void SmallObjectsConstructionTreeStump_182C8()
	{
		From(33482);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33482)
		{
			A = 91;
			_n = (_z = A);
			From(33487);
			At_7DF56();
			if (_to == 33487)
			{
				A = 92;
				_n = (_z = A);
				Write(Word(14) + Y, A);
				Back();
			}
		}
	}

	private void ObjectsConstructionObjectCactusWithStem_182D5()
	{
		From(33495);
		SetRamAddyForObject0E0F_7C947();
		if (_to == 33495)
		{
			A = R[1840];
			A &= 15;
			A |= 144;
			Y = A;
			A = 73;
			Write(Word(14) + Y, A);
			A = Y;
			C = true;
			Sub(16);
			Y = A;
			A = 72;
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void SmallObjectsConstructionCross_182EE()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_182FB();
		}
		else
		{
			SmallObjectsConstructionSlantedCross_182F2();
		}
	}

	private void SmallObjectsConstructionSlantedCross_182F2()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_182FB();
			return;
		}
		R[199]--;
		C = A >= R[162];
		_n = (_z = (byte)(A - R[162]));
		Lost(33530);
	}

	private void SmallObjectsConstructionGravestone_182F9()
	{
		X = 2;
		_n = (_z = X);
		At_182FB();
	}

	private void At_182FB()
	{
		From(33533);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33533)
		{
			A = Read(33526 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			At_18303();
		}
	}

	private void At_18303()
	{
		Back();
	}

	private void SmallObjectsConstructionDolmen_18313()
	{
		X = 0;
		_n = (_z = X);
		while (true)
		{
			From(33559);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33559)
			{
				break;
			}
			while (true)
			{
				A = Read(33540 + X);
				C = A >= byte.MaxValue;
				_n = (_z = (byte)(A - 255));
				if (A == byte.MaxValue)
				{
					break;
				}
				From(33569);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33569)
				{
					return;
				}
				X++;
			}
			C = X >= 14;
			_n = (_z = (byte)(X - 14));
			if (X == 14)
			{
				At_18303();
				break;
			}
			From(33580);
			At_7DF4C();
			if (_to != 33580)
			{
				break;
			}
			X++;
			_n = (_z = X);
		}
	}

	private void SmallObjectsConstructionPitExtendingToGround_18331()
	{
		From(33587);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33587)
		{
			return;
		}
		do
		{
			A = 64;
			_n = (_z = A);
			From(33592);
			At_7DF56();
			if (_to != 33592)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void SmallObjectsConstructionZelda_18340()
	{
		From(33602);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33602)
		{
			return;
		}
		X = 1;
		A = 78;
		if (A == 0)
		{
			goto IL_0036;
		}
		goto IL_003e;
		IL_003e:
		Write(Word(14) + Y, A);
		Y++;
		X--;
		_n = (_z = X);
		if (X >= 128)
		{
			Back();
			return;
		}
		goto IL_0036;
		IL_0036:
		A = 79;
		goto IL_003e;
	}

	private void SmallObjectsConstructionLongCloud_18352()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_1835A();
		}
		else
		{
			Lost(33622);
		}
	}

	private void SmallObjectsConstructionShortCloud_18358()
	{
		X = 1;
		_n = (_z = X);
		At_1835A();
	}

	private void At_1835A()
	{
		From(33628);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33628)
		{
			A = 194;
			Write(Word(14) + Y, A);
			Y++;
			A = Read(33622 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void CheckForHiddenPalaceSpot_18368()
	{
		A = R[1798];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A == 2)
		{
			A = R[115];
			if (A == 100)
			{
				A = R[116];
				C = A >= 45;
				if (A == 45)
				{
					A = 11;
					R[1829] = A;
					R[1]++;
					R[1]++;
					_n = (_z = R[1]);
					ForestChopWithHammer_7DF79();
					return;
				}
			}
			A = R[1379];
			C = A >= 15;
			_n = (_z = (byte)(A - 15));
			if (A == 15)
			{
				From(33681);
				At_183A1();
				if (_to == 33681)
				{
					ForestChopWithHammer_7DF79();
				}
				return;
			}
		}
		Back();
	}

	private void At_183A1()
	{
		From(33699);
		At_7DF01();
		if (_to == 33699)
		{
			A = 0;
			R[125] = A;
			Y = 11;
			do
			{
				A = Read(33685 + Y);
				R[769 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = R[121];
			R[770] = A;
			R[775] = A;
			A = R[122];
			R[771] = A;
			C = false;
			Add(1);
			R[776] = A;
			A = R[118];
			R[0] = A;
			A = R[117];
			_n = (_z = A);
			R[1] = A;
			Back();
		}
	}

	private void OverworldLimitCheckJmpFromBank7_183CF()
	{
		A = R[0];
		C = A >= 64;
		if (A < 64)
		{
			A = R[1];
			C = true;
			Sub(30);
			R[4] = A;
			C = A >= 75;
			_n = (_z = (byte)(A - 75));
			if (A < 75)
			{
				From(33762);
				At_193AC();
				if (_to != 33762)
				{
					return;
				}
				R[0]++;
				A = 0;
				R[3] = A;
				X = 3;
				while (true)
				{
					A = Read(Word(14) + Y);
					A &= 15;
					R[2] = A;
					A = Read(Word(14) + Y);
					A >>= 1;
					A >>= 1;
					A >>= 1;
					A >>= 1;
					C = true;
					Add(R[3]);
					R[3] = A;
					C = A >= R[0];
					_n = (_z = (byte)(A - R[0]));
					if (A >= R[0])
					{
						break;
					}
					Y++;
				}
				goto IL_0219;
			}
		}
		A = 12;
		_n = (_z = A);
		R[2] = A;
		goto IL_0219;
		IL_0219:
		Back();
	}

	private void At_1850C()
	{
		Push(A);
		A &= 192;
		C = false;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		Y = A;
		Y--;
		A = Pull();
		T = Read(37801 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		Back();
	}

	private void TransformCompletedPalacesIntoStone_1879B()
	{
		X = 2;
		do
		{
			A = Read(34711 + X);
			C = A >= byte.MaxValue;
			if (A != byte.MaxValue)
			{
				Y = A;
				A = Read(1925 + Y);
				if (A != 0)
				{
					A = Read(1933 + Y);
					if (A != 0)
					{
						A = X;
						C = (A & 0x80) != 0;
						A <<= 1;
						Y = A;
						A = Read(34703 + Y);
						R[14] = A;
						A = Read(34704 + Y);
						R[15] = A;
						Y = 0;
						A = 11;
						Write(Word(14) + Y, A);
					}
				}
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_193AC()
	{
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(24576 + Y);
		R[14] = A;
		A = Read(24577 + Y);
		R[15] = A;
		Y = 0;
		_n = (_z = Y);
		Back();
	}

	private void RTS_195AD()
	{
		Back();
	}

	private void EnemyInitRoutinesRedJar_19620()
	{
		A = 17;
		_n = (_z = A);
		R[(byte)(175 + X)] = A;
		Back();
	}

	private void EnemyInitRoutinesRedBlueDeeler_19625()
	{
		A = R[(byte)(42 + X)];
		R[1501] = A;
		C = false;
		Add(96);
		_n = (_z = A);
		R[1500] = A;
		Back();
	}

	private void EnemyInitRoutinesMoblinDairaGoriya_19631()
	{
		R[(byte)(175 + X)]--;
		_n = (_z = R[(byte)(175 + X)]);
		Back();
	}

	private void At_19634()
	{
		From(38454);
		At_19EB2();
		if (_to == 38454)
		{
			_ = _z;
			VariousProjectiles_19639();
		}
	}

	private void VariousProjectiles_19639()
	{
		A = 254;
		_n = (_z = A);
		R[1412 + X] = A;
		At_1963E();
	}

	private void At_1963E()
	{
		R[1412 + X]++;
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_196FF();
	}

	private void At_19647()
	{
		Y = 4;
		R[1100 + X]++;
		A = R[1100 + X];
		A &= 16;
		_n = (_z = A);
		if (A != 0)
		{
			Y = 252;
			_n = (_z = Y);
		}
		R[(byte)(119 + X)] = Y;
		At_196FF();
	}

	private void At_1965A()
	{
		From(38492);
		At_196EB();
		if (_to == 38492)
		{
			VariousProjectiles_19639();
		}
	}

	private void At_19664()
	{
		From(38502);
		At_196EB();
		if (_to != 38502)
		{
			return;
		}
		A = R[18];
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			A = 128;
			R[237] = A;
			A = R[1412 + X];
			if (A < 128)
			{
				if (A == 0)
				{
					goto IL_00fb;
				}
				R[1412 + X]--;
				R[1412 + X]--;
			}
			R[1412 + X]++;
		}
		goto IL_00fb;
		IL_00fb:
		A = R[1100 + X];
		_n = (_z = A);
		if (A >= 128)
		{
			At_196B4();
			return;
		}
		if (A != 0)
		{
			At_196B1();
			return;
		}
		Y = R[1112 + X];
		A = Read(38498 + Y);
		_n = (_z = A);
		At_1968D();
	}

	private void At_1968D()
	{
		R[1412 + X] = A;
		Y = R[1106 + X];
		A = R[(byte)(119 + X)];
		C = false;
		Add(Read(38495 + Y));
		R[(byte)(119 + X)] = A;
		Y = 2;
		_n = A;
		if (_n < 128)
		{
			Y--;
		}
		R[(byte)(102 + X)] = Y;
		A &= 63;
		C = A >= 32;
		_n = (_z = (byte)(A - 32));
		At_196A8();
	}

	private void At_196A8()
	{
		if (_z != 0)
		{
			At_196B4();
			return;
		}
		A = byte.MaxValue;
		_n = (_z = A);
		R[1100 + X] = A;
		if (_z != 0)
		{
			At_196B4();
		}
		else
		{
			At_196B1();
		}
	}

	private void At_196B1()
	{
		R[1100 + X]--;
		_n = (_z = R[1100 + X]);
		At_196B4();
	}

	private void At_196B4()
	{
		From(38582);
		At_196FF();
		if (_to != 38582)
		{
			return;
		}
		Y = R[1100 + X];
		Y--;
		_n = (_z = Y);
		if (Y < 128)
		{
			At_196EA();
			return;
		}
		A = R[1118 + X];
		X = A;
		A = R[(byte)(182 + X)];
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A != 1)
		{
			At_196EA();
			return;
		}
		A = R[(byte)(78 + X)];
		Sub(R[1836]);
		Y = 0;
		_n = (_z = Y);
		From(38608);
		At_7E94C();
		if (_to != 38608)
		{
			return;
		}
		Y = 3;
		do
		{
			A = R[4 + Y];
			R[Y] = A;
			Y--;
		}
		while (Y < 128);
		X = R[16];
		_n = (_z = X);
		From(38624);
		At_7E469();
		if (_to != 38624)
		{
			return;
		}
		From(38627);
		IdemMaybe_7E9F9();
		if (_to == 38627)
		{
			if (!C)
			{
				At_196EA();
				return;
			}
			A = 0;
			_n = (_z = A);
			R[(byte)(135 + X)] = A;
			At_196EA();
		}
	}

	private void At_196EA()
	{
		Back();
	}

	private void At_196EB()
	{
		Y = 2;
		A = R[(byte)(119 + X)];
		if (A < 128)
		{
			Y--;
		}
		A = Y;
		C = A >= R[(byte)(102 + X)];
		_n = (_z = (byte)(A - R[(byte)(102 + X)]));
		if (A == R[(byte)(102 + X)])
		{
			At_196EA();
			return;
		}
		A = Pull();
		A = Pull();
		R[1412 + X]++;
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_196FF();
	}

	private void At_196FF()
	{
		From(38657);
		At_7DED4();
		if (_to != 38657)
		{
			return;
		}
		A = R[202];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = 0;
			_n = (_z = A);
			R[(byte)(135 + X)] = A;
			Back();
			return;
		}
		From(38671);
		At_19718();
		if (_to == 38671)
		{
			From(38674);
			At_7E48A();
			if (_to == 38674)
			{
				At_7E3B9();
			}
		}
	}

	private void At_19718()
	{
		A = R[(byte)(135 + X)];
		Push(A);
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(28352 + Y);
		R[14] = A;
		A = Read(28353 + Y);
		R[15] = A;
		Y = R[(byte)(151 + X)];
		A = R[(byte)(48 + X)];
		R[512 + Y] = A;
		R[0] = A;
		A = R[206];
		R[1] = A;
		R[515 + Y] = A;
		A = Pull();
		Y = A;
		A = Read(28333 + Y);
		Push(A);
		A = Read(28342 + Y);
		R[3] = A;
		Y = R[(byte)(102 + X)];
		R[2] = Y;
		A |= Read(38677 + Y);
		Y = R[(byte)(151 + X)];
		R[514 + Y] = A;
		A = Pull();
		_n = (_z = A);
		R[513 + Y] = A;
		Go(Word(14));
	}

	private void ProjectilesRoutinesDesertRock_19759()
	{
		A = R[18];
		A &= 48;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		X = A;
		A = R[512 + Y];
		Add(Read(38741 + X));
		R[512 + Y] = A;
		X = R[16];
		_n = (_z = X);
		ProjectilesRoutinesOctorokRockOrFlame_1976D();
	}

	private void ProjectilesRoutinesOctorokRockOrFlame_1976D()
	{
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 128;
		A |= R[514 + Y];
		_n = (_z = A);
		if (A != 0)
		{
			At_19785();
		}
		else
		{
			ProjectilesRoutinesRaisingBubble_1977B();
		}
	}

	private void ProjectilesRoutinesRaisingBubble_1977B()
	{
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = true;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 67;
		_n = (_z = A);
		At_19785();
	}

	private void At_19785()
	{
		R[514 + Y] = A;
		Back();
	}

	private void ProjectilesRoutinesMoblinSpear_19789()
	{
		A = R[1038 + X];
		Push(A);
		A = R[1118 + X];
		if (A != 0)
		{
			R[3] = A;
		}
		A = 0;
		R[201] = A;
		R[1038 + X] = A;
		X = 72;
		_n = (_z = X);
		From(38815);
		At_7F0D7();
		if (_to == 38815)
		{
			A = Pull();
			_n = (_z = A);
			R[1038 + X] = A;
			Back();
		}
	}

	private void ProjectilesRoutinesBoomerang_197A9()
	{
		A = R[18];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A &= 3;
		Y = R[(byte)(102 + X)];
		Y--;
		if (Y == 0)
		{
			A ^= 3;
		}
		Y = A;
		A = Read(38821 + Y);
		Y = R[(byte)(151 + X)];
		_n = (_z = Y);
		R[514 + Y] = A;
		Back();
	}

	private void ProjectilesRoutinesRedDariaAxe_197C0()
	{
		A = R[18];
		A &= 4;
		R[0] = A;
		A = 246;
		C = false;
		Add(R[0]);
		R[513 + Y] = A;
		X = 2;
		A = R[18];
		A &= 8;
		if (A == 0)
		{
			X = 194;
		}
		R[0] = X;
		X = R[16];
		A = R[(byte)(102 + X)];
		C = A >= 1;
		if (A == 1)
		{
			A = R[0];
			A ^= 64;
			R[0] = A;
		}
		A = R[0];
		_n = (_z = A);
		R[514 + Y] = A;
		Back();
	}

	private void At_197F2()
	{
		Y = 5;
		while (true)
		{
			A = R[135 + Y];
			if (A == 0)
			{
				break;
			}
			Y--;
			_n = (_z = Y);
			if (Y >= 128)
			{
				Back();
				return;
			}
		}
		R[1118 + Y] = A;
		A = 5;
		R[135 + Y] = A;
		A = R[(byte)(78 + X)];
		R[0] = Y;
		Y = R[(byte)(96 + X)];
		Add(Read(38895 + Y));
		Y = R[0];
		R[84 + Y] = A;
		Y = R[(byte)(96 + X)];
		A = R[(byte)(60 + X)];
		Add(Read(38895 + Y));
		Y = R[0];
		R[66 + Y] = A;
		A = R[(byte)(42 + X)];
		Add(5);
		R[48 + Y] = A;
		A = R[(byte)(26 + X)];
		Add(0);
		R[32 + Y] = A;
		R[0] = Y;
		A = R[(byte)(96 + X)];
		R[102 + Y] = A;
		Y = A;
		A = Read(38893 + Y);
		Y = R[0];
		R[119 + Y] = A;
		A = 232;
		R[1412 + Y] = A;
		A = R[(byte)(161 + X)];
		C = A >= 20;
		_n = (_z = (byte)(A - 20));
		if (A == 20)
		{
			A = 1;
			_n = (_z = A);
			R[1118 + Y] = A;
		}
		Back();
	}

	private void EnemyInitRoutinesBubbleRockBagoBagoMobyDumbMobli_1984E()
	{
		Y = 5;
		while (true)
		{
			C = Y >= R[16];
			if (Y != R[16])
			{
				A = R[182 + Y];
				if (A != 0)
				{
					A = R[161 + Y];
					C = A >= R[(byte)(161 + X)];
					if (A == R[(byte)(161 + X)])
					{
						break;
					}
				}
			}
			Y--;
			_n = (_z = Y);
			if (Y >= 128)
			{
				Back();
				return;
			}
		}
		A = Y;
		X = A;
		_n = (_z = X);
		From(39016);
		At_7DD3D();
		if (_to == 39016)
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void EnemyInitRoutinesGeldarm_1986C()
	{
		A = 1;
		R[(byte)(175 + X)] = A;
		C = (A & 1) != 0;
		A >>= 1;
		R[(byte)(96 + X)] = A;
		A = R[(byte)(42 + X)];
		Add(63);
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		Back();
	}

	private void EnemyRoutines1Megmat_1987E()
	{
		From(39040);
		EnemyStopsWhenHit_7DA02();
		if (_to != 39040)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 8;
		_n = (_z = A);
		if (A != 0)
		{
			From(39049);
			At_7DAC7();
			if (_to != 39049)
			{
				return;
			}
			R[(byte)(42 + X)]++;
		}
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			From(39060);
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			if (_to != 39060)
			{
				return;
			}
		}
		From(39063);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39063)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		if (A != 0)
		{
			A = R[1307 + X];
			A &= 1;
			Y = A;
			A = Read(39036 + Y);
			_n = (_z = A);
			R[1406 + X] = A;
			From(39084);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 39084)
			{
				return;
			}
			A = Read(39034 + Y);
			R[(byte)(113 + X)] = A;
		}
		A = 48;
		_n = (_z = A);
		R[0] = A;
		R[2] = A;
		From(39098);
		At_7DECE();
		if (_to == 39098)
		{
			From(39101);
			At_7DE3D();
			if (_to == 39101)
			{
				LinkCollisionDetection_7D6C1();
			}
		}
	}

	private void EnemyRoutines1Lowder_198C3()
	{
		From(39109);
		EnemyStopsWhenHit_7DA02();
		if (_to != 39109)
		{
			return;
		}
		From(39112);
		LinkCollisionDetection_7D6C1();
		if (_to != 39112)
		{
			return;
		}
		From(39115);
		At_7DE3D();
		if (_to != 39115)
		{
			return;
		}
		A = R[(byte)(113 + X)];
		Push(A);
		A = R[(byte)(96 + X)];
		_n = (_z = A);
		Push(A);
		From(39124);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 39124)
		{
			return;
		}
		A = Pull();
		R[(byte)(96 + X)] = A;
		Y++;
		A = Y;
		C = A >= R[(byte)(96 + X)];
		_n = (_z = (byte)(A - R[(byte)(96 + X)]));
		if (A == R[(byte)(96 + X)])
		{
			C = (R[(byte)(113 + X)] & 0x80) != 0;
			R[(byte)(113 + X)] = (byte)(R[(byte)(113 + X)] << 1);
			_n = (_z = R[(byte)(113 + X)]);
		}
		From(39138);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39138)
		{
			return;
		}
		A = Pull();
		R[(byte)(113 + X)] = A;
		A = R[41];
		C = false;
		Add(16);
		C = A >= R[(byte)(42 + X)];
		if (A == R[(byte)(42 + X)])
		{
			A = R[1284 + X];
			if (A == 0)
			{
				A = 160;
				_n = (_z = A);
				R[1284 + X] = A;
				From(39163);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 39163)
				{
					return;
				}
				A = Read(39105 + Y);
				R[(byte)(113 + X)] = A;
			}
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(39177);
			FloorYPosition_7DAC1();
			if (_to != 39177)
			{
				return;
			}
			A = R[(byte)(168 + X)];
			A &= 3;
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(129 + X)] = A;
				Back();
				return;
			}
		}
		A = R[(byte)(129 + X)];
		if (A != 0)
		{
			A = 32;
			R[0] = A;
			A = 3;
			_n = (_z = A);
			R[2] = A;
			At_7DECE();
			return;
		}
		R[(byte)(129 + X)]++;
		_n = (_z = R[(byte)(129 + X)]);
		From(39203);
		ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
		if (_to == 39203)
		{
			From(39206);
			SimpleHorizontalMovement_7DEB8();
			if (_to == 39206)
			{
				SimpleHorizontalMovement_7DEB8();
			}
		}
	}

	private void EnemyRoutines1DumbMoblinGenerator_1992F()
	{
		A = R[1481];
		_n = (_z = A);
		if (A == 0)
		{
			From(39222);
			EnemyRoutines1Generators_19B31();
			if (_to != 39222)
			{
				return;
			}
			if (!C)
			{
				X = R[0];
				R[(byte)(194 + X)]--;
				A = 34;
				R[(byte)(161 + X)] = A;
				Y = R[(byte)(96 + X)];
				A = Read(39212 + Y);
				R[(byte)(113 + X)] = A;
				A = 160;
				R[(byte)(42 + X)] = A;
				X = R[16];
				_n = (_z = X);
			}
		}
		Back();
	}

	private void EnemyRoutines1DumbMoblin_1994F()
	{
		A = 8;
		_n = (_z = A);
		R[1284 + X] = A;
		From(39254);
		EnemyStopsWhenHit_7DA02();
		if (_to != 39254)
		{
			return;
		}
		From(39257);
		At_7DE3D();
		if (_to != 39257)
		{
			return;
		}
		From(39260);
		At_7E563();
		if (_to != 39260)
		{
			return;
		}
		From(39263);
		LinkCollisionDetection_7D6C1();
		if (_to != 39263)
		{
			return;
		}
		From(39266);
		At_19B22();
		if (_to != 39266)
		{
			return;
		}
		From(39269);
		Gravity_7DEBE();
		if (_to == 39269)
		{
			A = R[(byte)(168 + X)];
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				FloorYPosition_7DAC1();
			}
			else
			{
				Back();
			}
		}
	}

	private void EnemyRoutines1Goriya_19972()
	{
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_199EB();
			return;
		}
		A &= 1;
		_n = (_z = A);
		if (A == 0)
		{
			From(39292);
			Display_7EF11();
			if (_to != 39292)
			{
				return;
			}
			From(39295);
			At_7E558();
			if (_to != 39295)
			{
				return;
			}
		}
		A = R[1284 + X];
		_n = (_z = A);
		if (A != 0)
		{
			At_199EB();
			return;
		}
		A = R[(byte)(161 + X)];
		C = A >= 25;
		_n = (_z = (byte)(A - 25));
		if (A >= 25)
		{
			From(39309);
			SpawnNewProjectile_7DBCE();
			if (_to != 39309)
			{
				return;
			}
			if (!C)
			{
				A = X;
				R[1118 + Y] = A;
				A = R[102 + Y];
				R[1106 + Y] = A;
				A = R[(byte)(129 + X)];
				C = (A & 1) != 0;
				A >>= 1;
				R[1112 + Y] = A;
				X = A;
				A = Read(39280 + X);
				X = R[16];
				Add(R[(byte)(42 + X)]);
				R[48 + Y] = A;
				A = R[1307 + X];
				A &= 16;
				X = R[1112 + Y];
				if (X != 0)
				{
					A = 240;
				}
				R[1412 + Y] = A;
				X = R[16];
				A = 32;
				R[1100 + Y] = A;
				A = 6;
				R[135 + Y] = A;
			}
		}
		else
		{
			R[(byte)(129 + X)]++;
			A = R[(byte)(129 + X)];
			C = A >= 3;
			if (A != 3)
			{
				C = A >= 5;
				if (A < 5)
				{
					C = A >= 4;
					_n = (_z = (byte)(A - 4));
					if (A != 4)
					{
						At_199E6();
						return;
					}
					A = R[(byte)(161 + X)];
					C = A >= 21;
					_n = (_z = (byte)(A - 21));
					if (A == 21)
					{
						At_199E6();
						return;
					}
					From(39393);
					At_197F2();
					if (_to == 39393)
					{
						A = 5;
						_n = (_z = A);
						R[(byte)(129 + X)] = A;
						At_199E6();
					}
					return;
				}
			}
		}
		A = 0;
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		At_199F2();
	}

	private void At_199E6()
	{
		A = 16;
		_n = (_z = A);
		R[1284 + X] = A;
		At_199EB();
	}

	private void At_199EB()
	{
		At_199F2();
	}

	private void At_199F2()
	{
		A = 22;
		Y = R[(byte)(161 + X)];
		C = Y >= 20;
		if (Y != 20)
		{
			C = Y >= 25;
			_n = (_z = (byte)(Y - 25));
			if (Y < 25)
			{
				goto IL_0092;
			}
		}
		A = 96;
		_n = (_z = A);
		goto IL_0092;
		IL_0092:
		At_19A22();
	}

	private void EnemyRoutines1Daira_19A15()
	{
		From(39447);
		At_19AD1();
		if (_to == 39447)
		{
			A = 30;
			Y = R[(byte)(161 + X)];
			C = Y >= 24;
			_n = (_z = (byte)(Y - 24));
			if (Y != 24)
			{
				At_19A22();
				return;
			}
			A = 55;
			_n = (_z = A);
			At_19A22();
		}
	}

	private void At_19A22()
	{
		R[1509] = A;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		R[1510] = A;
		From(39467);
		At_7DE3D();
		if (_to != 39467)
		{
			return;
		}
		From(39470);
		LinkCollisionDetection_7D6C1();
		if (_to != 39470)
		{
			return;
		}
		From(39473);
		Gravity_7DEBE();
		if (_to != 39473)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(39482);
			FloorYPosition_7DAC1();
			if (_to != 39482)
			{
				return;
			}
		}
		From(39485);
		At_19B0A();
		if (_to != 39485)
		{
			return;
		}
		From(39488);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 39488)
		{
			return;
		}
		A = R[15];
		C = false;
		Add(R[1509]);
		C = A >= R[1510];
		if (A >= R[1510])
		{
			A = R[15];
			Add(80);
			if (A < 160)
			{
				A = R[(byte)(161 + X)];
				C = A >= 24;
				_n = (_z = (byte)(A - 24));
				if (A < 24)
				{
					A = R[(byte)(129 + X)];
					_n = (_z = A);
					if (A == 0)
					{
						From(39520);
						At_19A82();
						if (_to != 39520)
						{
							return;
						}
					}
				}
				From(39523);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 39523)
				{
					return;
				}
			}
			A = Read(39443 + Y);
			C = (A & 0x80) != 0;
			A <<= 1;
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			Back();
			return;
		}
		Y = R[(byte)(161 + X)];
		A = Read(39415 + Y);
		R[(byte)(175 + X)]++;
		A &= R[(byte)(175 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			At_19AAB();
			return;
		}
		A = R[1307 + X];
		A &= Read(39407 + Y);
		_n = (_z = A);
		if (A != 0)
		{
			At_19A82();
			return;
		}
		A = 224;
		_n = (_z = A);
		R[(byte)(175 + X)] = A;
		At_19A82();
	}

	private void At_19A82()
	{
		Y = 1;
		A = R[(byte)(161 + X)];
		C = A >= 20;
		if (A == 20)
		{
			goto IL_010b;
		}
		C = A >= 23;
		if (A != 23)
		{
			C = A >= 24;
			if (A != 24)
			{
				A = R[1307 + X];
				C = (A & 1) != 0;
				A >>= 1;
				if (!C)
				{
					A &= 2;
					Y = A;
					Y++;
					if (Y != 0)
					{
						goto IL_0129;
					}
				}
				A = R[23];
				if (A == 0)
				{
					goto IL_010b;
				}
			}
		}
		goto IL_0129;
		IL_010b:
		Y++;
		Y++;
		goto IL_0129;
		IL_0129:
		R[(byte)(129 + X)] = Y;
		A = 24;
		_n = (_z = A);
		R[1284 + X] = A;
		At_19AAB();
	}

	private void At_19AAB()
	{
		A = 0;
		R[(byte)(113 + X)] = A;
		A = R[167];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1858];
			if (A != 0)
			{
				A = R[112];
				if (A != 0)
				{
					goto IL_00d5;
				}
			}
			Y = 4;
			A = R[18];
			A &= 64;
			if (A == 0)
			{
				Y = 252;
			}
			A = Y;
			goto IL_00d5;
		}
		goto IL_018e;
		IL_018e:
		Back();
		return;
		IL_00d5:
		R[(byte)(113 + X)] = A;
		C = (A & 0x80) != 0;
		A <<= 1;
		_c = (R[(byte)(113 + X)] & 1) != 0;
		R[(byte)(113 + X)] = (byte)((uint)(R[(byte)(113 + X)] >> 1) | (C ? 128u : 0u));
		C = _c;
		_n = (_z = R[(byte)(113 + X)]);
		goto IL_018e;
	}

	private void At_19AD1()
	{
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1284 + X];
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(129 + X)]++;
				Y = R[(byte)(161 + X)];
				A = R[(byte)(129 + X)];
				T = Read(39608 + Y);
				C = A >= T;
				_z = (byte)(A - T);
				if (_z == 0)
				{
					A = 0;
					_n = (_z = A);
					R[(byte)(129 + X)] = A;
					Back();
					return;
				}
				C = A >= 2;
				_n = (_z = (byte)(A - 2));
				if (A == 2)
				{
					From(39659);
					Display_7EF11();
					if (_to != 39659)
					{
						return;
					}
					From(39662);
					At_7E558();
					if (_to != 39662)
					{
						return;
					}
					A = R[(byte)(161 + X)];
					C = A >= 24;
					_n = (_z = (byte)(A - 24));
					if (A == 24)
					{
						From(39671);
						SpawnNewProjectile_7DBCE();
						if (_to != 39671)
						{
							return;
						}
						if (!C)
						{
							A = 7;
							R[135 + Y] = A;
						}
					}
				}
				A = 5;
				_n = (_z = A);
				R[1284 + X] = A;
			}
		}
		Back();
	}

	private void At_19B0A()
	{
		A = R[1086 + X];
		_n = (_z = A);
		if (A != 0)
		{
			R[1086 + X]--;
			if (R[1086 + X] >= 128)
			{
				R[1086 + X]++;
				R[1086 + X]++;
			}
			R[(byte)(113 + X)] = A;
			A = Pull();
			A = Pull();
			_n = (_z = A);
		}
		At_19B22();
	}

	private void At_19B22()
	{
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			Back();
		}
		else
		{
			SimpleHorizontalMovement_7DEB8();
		}
	}

	private void EnemyRoutines1Generators_19B31()
	{
		A = R[18];
		A &= 127;
		if (A == 0)
		{
			A = R[(byte)(161 + X)];
			R[13] = A;
			X = 5;
			do
			{
				A = R[(byte)(182 + X)];
				if (A != 0)
				{
					X--;
					continue;
				}
				R[(byte)(182 + X)]++;
				A = byte.MaxValue;
				R[188 + X] = A;
				A = 3;
				R[194 + X] = A;
				A = 30;
				R[(byte)(161 + X)] = A;
				A = R[1307 + X];
				A &= 1;
				Y = A;
				A = R[13];
				C = A >= 33;
				if (A == 33)
				{
					Y++;
					Y++;
				}
				A = R[1836];
				Add(Read(39725 + Y));
				R[(byte)(78 + X)] = A;
				A = R[1834];
				Add(0);
				R[(byte)(60 + X)] = A;
				A = 32;
				_n = (_z = A);
				R[(byte)(42 + X)] = A;
				R[1406 + X] = A;
				From(39806);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to == 39806)
				{
					A = 1;
					R[(byte)(26 + X)] = A;
					A >>= 1;
					R[1038 + X] = A;
					R[(byte)(175 + X)] = A;
					R[(byte)(113 + X)] = A;
					R[1092 + X] = A;
					R[0] = X;
					X = R[16];
					_n = (_z = X);
					C = false;
					Back();
				}
				return;
			}
			while (X < 128);
		}
		X = R[16];
		_n = (_z = X);
		C = true;
		Back();
	}

	private void EnemyRoutines1Moby_19B94()
	{
		From(39830);
		EnemyStopsWhenHit_7DA02();
		if (_to != 39830)
		{
			return;
		}
		A = R[(byte)(42 + X)];
		C = A >= R[41];
		_n = (_z = (byte)(A - R[41]));
		if (A >= R[41])
		{
			Y = R[(byte)(96 + X)];
			A = Read(39722 + Y);
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			From(39846);
			At_7DAC7();
			if (_to != 39846)
			{
				return;
			}
		}
		From(39849);
		SimpleVerticalMovement_7DEC8();
		if (_to != 39849)
		{
			return;
		}
		From(39852);
		SimpleHorizontalMovement_7DEB8();
		if (_to == 39852)
		{
			From(39855);
			At_7DE40();
			if (_to == 39855)
			{
				LinkCollisionDetection_7D6C1();
			}
		}
	}

	private void EnemyRoutines1Geldarm_19BB5()
	{
		A = R[(byte)(175 + X)];
		if (A == 0)
		{
			Y = R[(byte)(96 + X)];
			if (Y == 0)
			{
				A = R[(byte)(42 + X)];
				C = false;
				AddOnly(Read(39859 + Y));
				R[(byte)(42 + X)] = A;
				A = R[1284 + X];
				if (A != 0)
				{
					A = R[(byte)(42 + X)];
					C = true;
					Sub(Read(39859 + Y));
					_n = (_z = A);
					R[(byte)(42 + X)] = A;
					goto IL_04b2;
				}
			}
			A = R[(byte)(42 + X)];
			C = false;
			AddOnly(Read(39859 + Y));
			R[(byte)(42 + X)] = A;
			A = 5;
			R[1284 + X] = A;
			A = R[(byte)(129 + X)];
			C = true;
			Sub(R[(byte)(42 + X)]);
			if (A == 0)
			{
				A = 128;
				R[1284 + X] = A;
				goto IL_03fc;
			}
			C = A >= 64;
			_n = (_z = (byte)(A - 64));
			if (A != 64)
			{
				goto IL_04b2;
			}
			A = 1;
			R[(byte)(175 + X)] = A;
		}
		A = R[201];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(42 + X)];
			AddOnly(8);
			R[5] = A;
			A = R[(byte)(129 + X)];
			C = true;
			Sub(R[(byte)(42 + X)]);
			R[7] = A;
			A = R[205];
			R[4] = A;
			A = 8;
			_n = (_z = A);
			R[6] = A;
			From(39945);
			At_7E9A2();
			if (_to != 39945)
			{
				return;
			}
			From(39948);
			IdemMaybe_7E9F9();
			if (_to != 39948)
			{
				return;
			}
			if (C)
			{
				A = 0;
				R[(byte)(175 + X)] = A;
				A = 1;
				R[1284 + X] = A;
				A = 16;
				_n = (_z = A);
				R[237] = A;
				if (_z != 0)
				{
					goto IL_03fc;
				}
			}
			From(39968);
			At_7E975();
			if (_to != 39968)
			{
				return;
			}
			From(39971);
			IdemMaybe_7E9F9();
			if (_to != 39971)
			{
				return;
			}
			if (C)
			{
				From(39976);
				LinkHitRoutine_7E2EF();
				if (_to != 39976)
				{
					return;
				}
			}
		}
		goto IL_04b2;
		IL_03fc:
		A = R[(byte)(96 + X)];
		A ^= 1;
		_n = (_z = A);
		R[(byte)(96 + X)] = A;
		goto IL_04b2;
		IL_04b2:
		From(39999);
		At_7DE40();
		if (_to == 39999)
		{
			LinkCollisionDetection_7D6C1();
		}
	}

	private void EnemyRoutines2DumbMoblin_19C43()
	{
		A = R[18];
		A &= 16;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Add(3);
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		From(40017);
		EnemyRoutines2Moblin_19CA4();
		if (_to == 40017)
		{
			A = R[(byte)(145 + X)];
			C = false;
			Add(8);
			Y = A;
			A = R[(byte)(42 + X)];
			Add(16);
			R[0] = A;
			A = R[205];
			R[1] = A;
			X = 56;
			A = R[18];
			A &= 8;
			_n = (_z = A);
			if (A == 0)
			{
				X = 74;
				_n = (_z = X);
			}
			At_7F0D7();
		}
	}

	private void EnemyRoutines2Goriya_19C6F()
	{
		Y = 12;
		A = R[(byte)(129 + X)];
		if (A == 0)
		{
			goto IL_0054;
		}
		C = A >= 1;
		if (A == 1)
		{
			Y = 8;
			if (Y == 0)
			{
				goto IL_0054;
			}
		}
		goto IL_00a7;
		IL_0054:
		Y = 0;
		A = R[(byte)(113 + X)];
		if (A != 0)
		{
			A = R[18];
			A &= 8;
			if (A != 0)
			{
				Y = 4;
			}
		}
		goto IL_00a7;
		IL_00a7:
		A = Y;
		Y = R[(byte)(145 + X)];
		X = A;
		_n = (_z = X);
		From(40081);
		At_7F1F4();
		if (_to == 40081)
		{
			At_7F0D7();
		}
	}

	private void EnemyRoutines2Moblin_19CA4()
	{
		A = R[2];
		R[217] = A;
		A = R[(byte)(129 + X)];
		if (A == 2)
		{
			A = R[1284 + X];
			C = A >= 8;
			A = R[(byte)(129 + X)];
			if (!C)
			{
				A >>= 1;
			}
		}
		R[1508] = A;
		X = A;
		A = Read(40085 + X);
		C = X >= 0;
		if (X == 0)
		{
			X = R[16];
			Y = R[(byte)(113 + X)];
			if (Y != 0)
			{
				Y = 36;
				A = R[18];
				A &= 8;
				if (A != 0)
				{
					Y = 30;
				}
				A = Y;
			}
		}
		X = R[16];
		Y = R[(byte)(145 + X)];
		X = A;
		_n = (_z = X);
		From(40155);
		At_7F1F4();
		if (_to != 40155)
		{
			return;
		}
		From(40158);
		At_7F1F4();
		if (_to != 40158)
		{
			return;
		}
		R[13] = X;
		X = R[16];
		A = R[201];
		if (A == 0)
		{
			A = R[1508];
			if (A != 0)
			{
				if (A == 1)
				{
					A = R[2];
					A ^= 3;
					R[2] = A;
				}
				A = R[0];
				C = true;
				SubOnly(24);
				R[0] = A;
				A = R[1508];
				if (A >= 3)
				{
					A = R[(byte)(42 + X)];
					R[0] = A;
				}
				A = R[1508];
				X = A;
				X--;
				A = Read(40095 + X);
				X = A;
				A = R[217];
				if (A == 1)
				{
					X++;
					X++;
				}
				A = Y;
				Push(A);
				A = Read(40091 + X);
				X = R[16];
				Y = R[1284 + X];
				if (Y >= 3 && Y < 13)
				{
					A <<= 1;
				}
				C = false;
				Add(R[1]);
				R[1] = A;
				A = Pull();
				Y = A;
				X = R[13];
				_n = (_z = X);
				From(40247);
				At_7F0D7();
				if (_to != 40247)
				{
					return;
				}
				A = R[1508];
				C = false;
				Add(1);
				A &= 3;
				if (A == 0)
				{
					A = 243;
					X = R[217];
					C = X >= 2;
					if (X != 2)
					{
						A = 12;
						Y++;
						Y++;
						Y++;
						Y++;
					}
					Add(R[507 + Y]);
					R[507 + Y] = A;
				}
			}
		}
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines2DairaOrange_19D65()
	{
		A = 246;
		_n = (_z = A);
		if (A != 0)
		{
			At_19D6B();
		}
		else
		{
			EnemyRoutines2DairaRed_19D69();
		}
	}

	private void EnemyRoutines2DairaRed_19D69()
	{
		A = 245;
		_n = (_z = A);
		At_19D6B();
	}

	private void At_19D6B()
	{
		Write(38374, A);
		A = 0;
		R[13] = A;
		A = R[2];
		R[217] = A;
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A == 0)
		{
			At_19D91();
			return;
		}
		A = R[(byte)(113 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_19D91();
			return;
		}
		C = false;
		Add(8);
		Y = A;
		A = 8;
		C = Y >= 17;
		if (Y >= 17)
		{
			C = (A & 1) != 0;
			A >>= 1;
		}
		A &= R[18];
		_n = (_z = A);
		if (A != 0)
		{
			At_19D91();
			return;
		}
		R[13]++;
		_n = (_z = R[13]);
		At_19D91();
	}

	private void At_19D91()
	{
		Y = R[(byte)(129 + X)];
		Y--;
		R[14] = Y;
		Y = R[(byte)(145 + X)];
		X = 22;
		A = R[13];
		_n = (_z = A);
		if (A == 0)
		{
			X = 26;
			_n = (_z = X);
		}
		From(40354);
		At_7F1F4();
		if (_to != 40354)
		{
			return;
		}
		From(40357);
		At_7F1F4();
		if (_to != 40357)
		{
			return;
		}
		A = R[201];
		if (A == 0)
		{
			X = R[14];
			if (X < 128)
			{
				if (X == 0)
				{
					A = R[2];
					A ^= 3;
					R[2] = A;
					A = R[3];
					A |= 128;
					R[3] = A;
				}
				A = Read(40281 + X);
				X = A;
				_n = (_z = X);
				From(40386);
				At_7F0D7();
				if (_to != 40386)
				{
					return;
				}
				A = R[(byte)(42 + X)];
				X = R[14];
				C = false;
				AddOnly(Read(40284 + X));
				R[504 + Y] = A;
				R[508 + Y] = A;
				A = R[217];
				C = (A & 1) != 0;
				A >>= 1;
				if (C)
				{
					A = X;
					C = false;
					AddOnly(3);
					X = A;
				}
				A = Read(40287 + X);
				Push(A);
				C = false;
				AddOnly(R[507 + Y]);
				R[507 + Y] = A;
				A = Pull();
				C = false;
				Add(R[511 + Y]);
				R[511 + Y] = A;
			}
		}
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines2Lowder_19DF1()
	{
		A = 60;
		_n = (_z = A);
		At_7F0CC();
	}

	private void EnemyRoutines2Moby_19DF6()
	{
		A = 68;
		_n = (_z = A);
		At_7F0CC();
	}

	private void EnemyRoutines2Megmat_19DFB()
	{
		A = R[1406 + X];
		X = 64;
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (_n < 128)
		{
			X++;
			X++;
			_n = (_z = X);
		}
		At_7F0D7();
	}

	private void GeldarmBodyTilesLayout_19E0C()
	{
		A = R[1038 + X];
		if (A != 0)
		{
			A &= 3;
			R[3] = A;
		}
		A = R[201];
		A &= 8;
		_n = (_z = A);
		if (A != 0)
		{
			Back();
			return;
		}
		A = 0;
		R[0] = A;
		A = R[(byte)(129 + X)];
		C = true;
		SubOnly(R[(byte)(42 + X)]);
		R[2] = A;
		while (A >= 5)
		{
			R[0]++;
			C = true;
			SubOnly(5);
		}
		R[1] = A;
		Y = R[(byte)(145 + X)];
		A = Y;
		C = false;
		AddOnly(20);
		R[15] = A;
		A = R[(byte)(42 + X)];
		R[512 + Y] = A;
		A = 98;
		R[513 + Y] = A;
		A = R[2];
		if (A != 0)
		{
			goto IL_01f5;
		}
		A = Y;
		C = false;
		Add(4);
		R[15] = A;
		goto IL_02c5;
		IL_01f5:
		A = R[512 + Y];
		C = false;
		Add(R[0]);
		R[516 + Y] = A;
		A = R[1];
		if (A != 0)
		{
			R[1]--;
			A = R[516 + Y];
			C = false;
			Add(1);
			R[516 + Y] = A;
		}
		A = 100;
		R[517 + Y] = A;
		goto IL_02c5;
		IL_02c5:
		A = R[18];
		A &= 16;
		A <<= 1;
		A <<= 1;
		A |= R[3];
		R[514 + Y] = A;
		R[518 + Y] = A;
		A = R[205];
		R[515 + Y] = A;
		R[519 + Y] = A;
		Y++;
		Y++;
		Y++;
		Y++;
		C = Y >= R[15];
		if (Y == R[15])
		{
			Y = R[(byte)(145 + X)];
			A = R[(byte)(175 + X)];
			if (A != 0)
			{
				A = R[18];
				A &= 32;
				A >>= 1;
				A >>= 1;
				A >>= 1;
				A >>= 1;
				A >>= 1;
				X = A;
				A = R[515 + Y];
				C = false;
				AddOnly(Read(40458 + X));
				R[519 + Y] = A;
				C = false;
				Add(Read(40458 + X));
				R[515 + Y] = A;
			}
			X = R[16];
			_n = (_z = X);
			Back();
			return;
		}
		goto IL_01f5;
	}

	private void At_19EB2()
	{
		A = R[237];
		A |= 64;
		_n = (_z = A);
		R[237] = A;
		Back();
	}

	private bool GoIn1(int at)
	{
		switch (at)
		{
		case 33006:
			At_180EE();
			return true;
		case 33071:
			At_1812F();
			return true;
		case 33187:
			BuildPointerForLayerTilesBank1And2_181A3();
			return true;
		case 33201:
			At_181B1();
			return true;
		case 33267:
			ObjectsConstructionObject2highXwide_181F3();
			return true;
		case 33281:
			ObjectsConstructionObject1highXwide_18201();
			return true;
		case 33284:
			At_18204();
			return true;
		case 33287:
			At_18207();
			return true;
		case 33303:
			ObjectsConstructionObjectXhigh1wideSingleTileTyp_18217();
			return true;
		case 33309:
			ObjectsConstructionObjectXhigh1wide_1821D();
			return true;
		case 33332:
			At_18234();
			return true;
		case 33351:
			At_18247();
			return true;
		case 33381:
			ObjectsConstructionObjectCactus_18265();
			return true;
		case 33418:
			ObjectsConstructionObjectLavaPit_1828A();
			return true;
		case 33466:
			ObjectsConstructionObjectElevator_182BA();
			return true;
		case 33473:
			SmallObjectsConstructionLockedDoorYpos8_182C1();
			return true;
		case 33480:
			SmallObjectsConstructionTreeStump_182C8();
			return true;
		case 33493:
			ObjectsConstructionObjectCactusWithStem_182D5();
			return true;
		case 33518:
			SmallObjectsConstructionCross_182EE();
			return true;
		case 33522:
			SmallObjectsConstructionSlantedCross_182F2();
			return true;
		case 33529:
			SmallObjectsConstructionGravestone_182F9();
			return true;
		case 33531:
			At_182FB();
			return true;
		case 33539:
			At_18303();
			return true;
		case 33555:
			SmallObjectsConstructionDolmen_18313();
			return true;
		case 33585:
			SmallObjectsConstructionPitExtendingToGround_18331();
			return true;
		case 33600:
			SmallObjectsConstructionZelda_18340();
			return true;
		case 33618:
			SmallObjectsConstructionLongCloud_18352();
			return true;
		case 33624:
			SmallObjectsConstructionShortCloud_18358();
			return true;
		case 33626:
			At_1835A();
			return true;
		case 33640:
			CheckForHiddenPalaceSpot_18368();
			return true;
		case 33697:
			At_183A1();
			return true;
		case 33743:
			OverworldLimitCheckJmpFromBank7_183CF();
			return true;
		case 34060:
			At_1850C();
			return true;
		case 34715:
			TransformCompletedPalacesIntoStone_1879B();
			return true;
		case 37804:
			At_193AC();
			return true;
		case 38317:
			RTS_195AD();
			return true;
		case 38432:
			EnemyInitRoutinesRedJar_19620();
			return true;
		case 38437:
			EnemyInitRoutinesRedBlueDeeler_19625();
			return true;
		case 38449:
			EnemyInitRoutinesMoblinDairaGoriya_19631();
			return true;
		case 38452:
			At_19634();
			return true;
		case 38457:
			VariousProjectiles_19639();
			return true;
		case 38462:
			At_1963E();
			return true;
		case 38471:
			At_19647();
			return true;
		case 38490:
			At_1965A();
			return true;
		case 38500:
			At_19664();
			return true;
		case 38541:
			At_1968D();
			return true;
		case 38568:
			At_196A8();
			return true;
		case 38577:
			At_196B1();
			return true;
		case 38580:
			At_196B4();
			return true;
		case 38634:
			At_196EA();
			return true;
		case 38635:
			At_196EB();
			return true;
		case 38655:
			At_196FF();
			return true;
		case 38680:
			At_19718();
			return true;
		case 38745:
			ProjectilesRoutinesDesertRock_19759();
			return true;
		case 38765:
			ProjectilesRoutinesOctorokRockOrFlame_1976D();
			return true;
		case 38779:
			ProjectilesRoutinesRaisingBubble_1977B();
			return true;
		case 38789:
			At_19785();
			return true;
		case 38793:
			ProjectilesRoutinesMoblinSpear_19789();
			return true;
		case 38825:
			ProjectilesRoutinesBoomerang_197A9();
			return true;
		case 38848:
			ProjectilesRoutinesRedDariaAxe_197C0();
			return true;
		case 38898:
			At_197F2();
			return true;
		case 38990:
			EnemyInitRoutinesBubbleRockBagoBagoMobyDumbMobli_1984E();
			return true;
		case 39020:
			EnemyInitRoutinesGeldarm_1986C();
			return true;
		case 39038:
			EnemyRoutines1Megmat_1987E();
			return true;
		case 39107:
			EnemyRoutines1Lowder_198C3();
			return true;
		case 39215:
			EnemyRoutines1DumbMoblinGenerator_1992F();
			return true;
		case 39247:
			EnemyRoutines1DumbMoblin_1994F();
			return true;
		case 39282:
			EnemyRoutines1Goriya_19972();
			return true;
		case 39398:
			At_199E6();
			return true;
		case 39403:
			At_199EB();
			return true;
		case 39410:
			At_199F2();
			return true;
		case 39445:
			EnemyRoutines1Daira_19A15();
			return true;
		case 39458:
			At_19A22();
			return true;
		case 39554:
			At_19A82();
			return true;
		case 39595:
			At_19AAB();
			return true;
		case 39633:
			At_19AD1();
			return true;
		case 39690:
			At_19B0A();
			return true;
		case 39714:
			At_19B22();
			return true;
		case 39729:
			EnemyRoutines1Generators_19B31();
			return true;
		case 39828:
			EnemyRoutines1Moby_19B94();
			return true;
		case 39861:
			EnemyRoutines1Geldarm_19BB5();
			return true;
		case 40003:
			EnemyRoutines2DumbMoblin_19C43();
			return true;
		case 40047:
			EnemyRoutines2Goriya_19C6F();
			return true;
		case 40100:
			EnemyRoutines2Moblin_19CA4();
			return true;
		case 40293:
			EnemyRoutines2DairaOrange_19D65();
			return true;
		case 40297:
			EnemyRoutines2DairaRed_19D69();
			return true;
		case 40299:
			At_19D6B();
			return true;
		case 40337:
			At_19D91();
			return true;
		case 40433:
			EnemyRoutines2Lowder_19DF1();
			return true;
		case 40438:
			EnemyRoutines2Moby_19DF6();
			return true;
		case 40443:
			EnemyRoutines2Megmat_19DFB();
			return true;
		case 40460:
			GeldarmBodyTilesLayout_19E0C();
			return true;
		case 40626:
			At_19EB2();
			return true;
		default:
			return false;
		}
	}

	private void At_280EE()
	{
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		X = A;
		X--;
		A = R[1840];
		A &= 240;
		C = A >= 240;
		if (A == 240)
		{
			A = X;
			C = false;
			Add(15);
			X = A;
		}
		A = X;
		_n = (_z = A);
		From(33030);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_2812F()
	{
		A = X;
		_n = (_z = A);
		From(33074);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void BuildAPointerWith81_281A3()
	{
		X = R[268];
		A = Read(33179 + X);
		R[12] = A;
		A = 129;
		R[13] = A;
		Y = 8;
		_n = (_z = Y);
		At_281B1();
	}

	private void At_281B1()
	{
		A = Read(Word(12) + Y);
		_n = (_z = A);
		R[269] = A;
		Back();
	}

	private void ObjectsConstructionObject2highXwide_281F3()
	{
		From(33269);
		ObjectsConstructionObject1highXwide_28201();
		if (_to == 33269)
		{
			A = R[0];
			_n = (_z = A);
			R[274] = A;
			From(33277);
			At_7DF4C();
			if (_to == 33277)
			{
				At_28204();
			}
		}
	}

	private void ObjectsConstructionObject1highXwide_28201()
	{
		From(33283);
		At_28247();
		if (_to == 33283)
		{
			At_28204();
		}
	}

	private void At_28204()
	{
		A = R[1841];
		_n = (_z = A);
		At_28207();
	}

	private void At_28207()
	{
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33292);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33292)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33298);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to != 33298)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void ObjectsConstructionObjectXhigh1wideSingleTileTyp_28217()
	{
		From(33305);
		At_28247();
		if (_to == 33305)
		{
			At_28234();
		}
	}

	private void ObjectsConstructionObjectXhigh1wide_2821D()
	{
		From(33311);
		At_28247();
		if (_to != 33311)
		{
			return;
		}
		From(33314);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33314)
		{
			A = R[274];
			_n = (_z = A);
			From(33320);
			At_7DF56();
			if (_to == 33320)
			{
				R[1840] = A;
				R[1841]--;
				A = R[0];
				_n = (_z = A);
				R[274] = A;
				At_28234();
			}
		}
	}

	private void At_28234()
	{
		A = R[1841];
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33340);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33340)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33346);
			At_7DF56();
			if (_to != 33346)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_28247()
	{
		A = X;
		A <<= 1;
		X = A;
		Y = 1;
		A = Read(Word(212) + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		A = Read(33237 + X);
		if (!C)
		{
			A = Read(33207 + X);
		}
		R[274] = A;
		A = Read(33238 + X);
		_n = (_z = A);
		if (!C)
		{
			A = Read(33208 + X);
			_n = (_z = A);
		}
		R[0] = A;
		Back();
	}

	private void ObjectsConstructionObjectCactus_28265()
	{
		From(33383);
		SetRamAddyForObject0E0F_7C947();
		if (_to == 33383)
		{
			A = R[1840];
			A &= 15;
			A |= 144;
			R[1840] = A;
			Y = A;
			A = R[1841];
			A &= 15;
			X = A;
			do
			{
				A = 71;
				Write(Word(14) + Y, A);
				A = Y;
				C = true;
				Sub(16);
				Y = A;
				X--;
			}
			while (X != 0);
			A = 70;
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void ObjectsConstructionObjectLavaPit_2828A()
	{
		A = R[1840];
		A &= 15;
		A |= 160;
		R[1840] = A;
		A = 128;
		R[274] = A;
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33441);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33441)
			{
				return;
			}
			do
			{
				A = R[274];
				_n = (_z = A);
				From(33447);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33447)
				{
					return;
				}
				X--;
			}
			while (X < 128);
			A = 137;
			_n = (_z = A);
			R[274] = A;
			From(33458);
			At_7DF4C();
			if (_to != 33458)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void ObjectsConstructionObjectElevator_282BA()
	{
		A = R[266];
		_n = (_z = A);
		R[1879] = A;
		Back();
	}

	private void SmallObjectsConstructionLockedDoorYpos8_282C1()
	{
		A = R[266];
		_n = (_z = A);
		R[1880] = A;
		Back();
	}

	private void SmallObjectsConstructionTreeStump_282C8()
	{
		From(33482);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33482)
		{
			A = 91;
			_n = (_z = A);
			From(33487);
			At_7DF56();
			if (_to == 33487)
			{
				A = 92;
				_n = (_z = A);
				Write(Word(14) + Y, A);
				Back();
			}
		}
	}

	private void ObjectsConstructionObjectCactusWithStem_282D5()
	{
		From(33495);
		SetRamAddyForObject0E0F_7C947();
		if (_to == 33495)
		{
			A = R[1840];
			A &= 15;
			A |= 144;
			Y = A;
			A = 73;
			Write(Word(14) + Y, A);
			A = Y;
			C = true;
			Sub(16);
			Y = A;
			A = 72;
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void SmallObjectsConstructionCross_282EE()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_282FB();
		}
		else
		{
			SmallObjectsConstructionSlantedCross_282F2();
		}
	}

	private void SmallObjectsConstructionSlantedCross_282F2()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_282FB();
			return;
		}
		R[199]--;
		C = A >= R[162];
		_n = (_z = (byte)(A - R[162]));
		Lost(33530);
	}

	private void SmallObjectsConstructionGravestone_282F9()
	{
		X = 2;
		_n = (_z = X);
		At_282FB();
	}

	private void At_282FB()
	{
		From(33533);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33533)
		{
			A = Read(33526 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			At_28303();
		}
	}

	private void At_28303()
	{
		Back();
	}

	private void SmallObjectsConstructionDolmen_28313()
	{
		X = 0;
		_n = (_z = X);
		while (true)
		{
			From(33559);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33559)
			{
				break;
			}
			while (true)
			{
				A = Read(33540 + X);
				C = A >= byte.MaxValue;
				_n = (_z = (byte)(A - 255));
				if (A == byte.MaxValue)
				{
					break;
				}
				From(33569);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33569)
				{
					return;
				}
				X++;
			}
			C = X >= 14;
			_n = (_z = (byte)(X - 14));
			if (X == 14)
			{
				At_28303();
				break;
			}
			From(33580);
			At_7DF4C();
			if (_to != 33580)
			{
				break;
			}
			X++;
			_n = (_z = X);
		}
	}

	private void SmallObjectsConstructionPitExtendingToGround_28331()
	{
		From(33587);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33587)
		{
			return;
		}
		do
		{
			A = 64;
			_n = (_z = A);
			From(33592);
			At_7DF56();
			if (_to != 33592)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void SmallObjectsConstructionZelda_28340()
	{
		From(33602);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33602)
		{
			return;
		}
		X = 1;
		A = 78;
		if (A == 0)
		{
			goto IL_0036;
		}
		goto IL_003e;
		IL_003e:
		Write(Word(14) + Y, A);
		Y++;
		X--;
		_n = (_z = X);
		if (X >= 128)
		{
			Back();
			return;
		}
		goto IL_0036;
		IL_0036:
		A = 79;
		goto IL_003e;
	}

	private void SmallObjectsConstructionLongCloud_28352()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_2835A();
		}
		else
		{
			Lost(33622);
		}
	}

	private void SmallObjectsConstructionShortCloud_28358()
	{
		X = 1;
		_n = (_z = X);
		At_2835A();
	}

	private void At_2835A()
	{
		From(33628);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33628)
		{
			A = 194;
			Write(Word(14) + Y, A);
			Y++;
			A = Read(33622 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void CheckForHiddenPalaceSpot_28368()
	{
		A = R[1798];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A == 2)
		{
			A = R[115];
			if (A == 100)
			{
				A = R[116];
				C = A >= 45;
				if (A == 45)
				{
					A = 11;
					R[1829] = A;
					R[1]++;
					R[1]++;
					_n = (_z = R[1]);
					ForestChopWithHammer_7DF79();
					return;
				}
			}
			A = R[1379];
			C = A >= 15;
			_n = (_z = (byte)(A - 15));
			if (A == 15)
			{
				From(33681);
				At_283A1();
				if (_to == 33681)
				{
					ForestChopWithHammer_7DF79();
				}
				return;
			}
		}
		Back();
	}

	private void At_283A1()
	{
		From(33699);
		At_7DF01();
		if (_to == 33699)
		{
			A = 0;
			R[125] = A;
			Y = 11;
			do
			{
				A = Read(33685 + Y);
				R[769 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = R[121];
			R[770] = A;
			R[775] = A;
			A = R[122];
			R[771] = A;
			C = false;
			Add(1);
			R[776] = A;
			A = R[118];
			R[0] = A;
			A = R[117];
			_n = (_z = A);
			R[1] = A;
			Back();
		}
	}

	private void At_283CF()
	{
		A = R[0];
		C = A >= 64;
		if (A < 64)
		{
			A = R[1];
			C = true;
			Sub(30);
			R[4] = A;
			C = A >= 75;
			_n = (_z = (byte)(A - 75));
			if (A < 75)
			{
				From(33762);
				At_293BA();
				if (_to != 33762)
				{
					return;
				}
				R[0]++;
				A = 0;
				R[3] = A;
				X = 3;
				while (true)
				{
					A = Read(Word(14) + Y);
					A &= 15;
					R[2] = A;
					A = Read(Word(14) + Y);
					A >>= 1;
					A >>= 1;
					A >>= 1;
					A >>= 1;
					C = true;
					Add(R[3]);
					R[3] = A;
					C = A >= R[0];
					_n = (_z = (byte)(A - R[0]));
					if (A >= R[0])
					{
						break;
					}
					Y++;
				}
				goto IL_0219;
			}
		}
		A = 12;
		_n = (_z = A);
		R[2] = A;
		goto IL_0219;
		IL_0219:
		Back();
	}

	private void At_2850C()
	{
		Push(A);
		A &= 192;
		C = false;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		Y = A;
		Y--;
		A = Pull();
		T = Read(37772 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		Back();
	}

	private void TransformCompletedPalacesIntoStone_2879B()
	{
		X = 3;
		A = R[1798];
		if (A == 2)
		{
			X = 1;
		}
		do
		{
			A = Read(34711 + X);
			if (A != byte.MaxValue)
			{
				Y = A;
				A = Read(1925 + Y);
				if (A != 0)
				{
					A = Read(1933 + Y);
					if (A != 0)
					{
						A = X;
						A <<= 1;
						Y = A;
						A = Read(34703 + Y);
						R[14] = A;
						A = Read(34704 + Y);
						R[15] = A;
						Y = 0;
						A = 11;
						Write(Word(14) + Y, A);
					}
				}
			}
			C = X >= 3;
			_n = (_z = (byte)(X - 3));
			if (X == 3)
			{
				break;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void UsedForPalisadePass_2938F()
	{
		A = 3;
		R[5] = A;
		A = R[1840];
		R[4] = A;
		while (true)
		{
			X = 13;
			_n = (_z = X);
			From(37788);
			ObjectsConstructionObjectXhigh1wide_2821D();
			if (_to != 37788)
			{
				return;
			}
			R[1841]++;
			R[4]++;
			A = R[4];
			R[1840] = A;
			A &= 15;
			if (A == 0)
			{
				A = 48;
				R[4] = A;
				R[1840] = A;
				R[1815]++;
				R[5]--;
				_n = (_z = R[5]);
				if (R[5] >= 128)
				{
					break;
				}
			}
		}
		Back();
	}

	private void At_293BA()
	{
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(24576 + Y);
		R[14] = A;
		A = Read(24577 + Y);
		R[15] = A;
		Y = 0;
		_n = (_z = Y);
		Back();
	}

	private void RTS_295AD()
	{
		Back();
	}

	private void EnemyInitRoutinesRedJar_29610()
	{
		A = 17;
		R[(byte)(175 + X)] = A;
		A = R[(byte)(78 + X)];
		Add(3);
		_n = (_z = A);
		R[(byte)(78 + X)] = A;
		Back();
	}

	private void EnemyInitRoutinesRedBlueDeeler_2961B()
	{
		A = R[(byte)(42 + X)];
		R[1501] = A;
		C = false;
		Add(96);
		_n = (_z = A);
		R[1500] = A;
		Back();
	}

	private void ProjectilesRoutinesFlame_29627()
	{
		A = R[237];
		A |= 64;
		_n = (_z = A);
		R[237] = A;
		_ = _z;
		ProjectilesRoutinesEnergyBallBlueAndMaceAndLinkD_2962F();
	}

	private void ProjectilesRoutinesEnergyBallBlueAndMaceAndLinkD_2962F()
	{
		A = 0;
		_n = (_z = A);
		R[1412 + X] = A;
		At_29665();
	}

	private void ProjectilesRoutinesRaisingBubbleWithNoYVelocity_29637()
	{
		Y = 4;
		R[1100 + X]++;
		A = R[1100 + X];
		A &= 16;
		_n = (_z = A);
		if (A != 0)
		{
			Y = 252;
			_n = (_z = Y);
		}
		R[(byte)(119 + X)] = Y;
		At_29665();
	}

	private void ProjectilesRoutinesRockMovesHorizontally_2964A()
	{
		Y = 2;
		A = R[(byte)(119 + X)];
		if (A < 128)
		{
			Y--;
		}
		A = Y;
		C = A >= R[(byte)(102 + X)];
		_n = (_z = (byte)(A - R[(byte)(102 + X)]));
		if (A == R[(byte)(102 + X)])
		{
			ProjectilesRoutinesEnergyBallBlueAndMaceAndLinkD_2962F();
			return;
		}
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		if (R[1412 + X] != 0)
		{
			At_29662();
		}
		else
		{
			ProjectilesRoutinesRockWithGravity_2965B();
		}
	}

	private void ProjectilesRoutinesRockWithGravity_2965B()
	{
		From(38493);
		At_7EA1C();
		if (_to == 38493)
		{
			A = 243;
			_n = (_z = A);
			if (C)
			{
				At_29670();
			}
			else
			{
				At_29662();
			}
		}
	}

	private void At_29662()
	{
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_29665();
	}

	private void At_29665()
	{
		From(38503);
		At_7DED4();
		if (_to != 38503)
		{
			return;
		}
		A = R[202];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = 0;
			_n = (_z = A);
			At_29670();
			return;
		}
		From(38517);
		At_2967E();
		if (_to == 38517)
		{
			From(38520);
			At_7E48A();
			if (_to == 38520)
			{
				At_7E3B9();
			}
		}
	}

	private void At_29670()
	{
		R[(byte)(135 + X)] = A;
		Back();
	}

	private void At_2967E()
	{
		A = R[(byte)(135 + X)];
		Push(A);
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(28352 + Y);
		R[14] = A;
		A = Read(28353 + Y);
		_n = (_z = A);
		R[15] = A;
		At_2968D();
	}

	private void At_2968D()
	{
		Y = R[(byte)(151 + X)];
		A = R[(byte)(48 + X)];
		R[512 + Y] = A;
		A = R[206];
		R[515 + Y] = A;
		A = Pull();
		Y = A;
		A = Read(28333 + Y);
		Push(A);
		A = Read(28342 + Y);
		Y = R[(byte)(102 + X)];
		A |= Read(38523 + Y);
		Y = R[(byte)(151 + X)];
		R[514 + Y] = A;
		A = Pull();
		_n = (_z = A);
		R[513 + Y] = A;
		Go(Word(14));
	}

	private void ProjectilesRoutines2EnergyBallTektite_296B3()
	{
		A = R[18];
		A &= 3;
		_n = (_z = A);
		R[514 + Y] = A;
		ProjectilesRoutines2EnergyBallBlueNotFlashingCau_296BA();
	}

	private void ProjectilesRoutines2EnergyBallBlueNotFlashingCau_296BA()
	{
		Back();
	}

	private void ProjectilesRoutines2LinkDoll_296BF()
	{
		A = R[18];
		A &= 48;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		X = A;
		A = R[512 + Y];
		Add(Read(38587 + X));
		R[512 + Y] = A;
		X = R[16];
		_n = (_z = X);
		ProjectilesRoutines2RockHoriFlameRockGravity_296D3();
	}

	private void ProjectilesRoutines2RockHoriFlameRockGravity_296D3()
	{
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 128;
		A |= R[514 + Y];
		_n = (_z = A);
		if (A != 0)
		{
			At_296EB();
		}
		else
		{
			ProjectilesRoutines2RaisingBubbleWithNoYVelocity_296E1();
		}
	}

	private void ProjectilesRoutines2RaisingBubbleWithNoYVelocity_296E1()
	{
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = true;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 67;
		_n = (_z = A);
		At_296EB();
	}

	private void At_296EB()
	{
		R[514 + Y] = A;
		Back();
	}

	private void ProjectilesRoutines2MaceCausesLotsOfDamage_296F3()
	{
		A = R[18];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A &= 3;
		Y = R[(byte)(102 + X)];
		Y--;
		if (Y == 0)
		{
			A ^= 3;
		}
		Y = A;
		A = Read(38639 + Y);
		Y = R[(byte)(151 + X)];
		_n = (_z = Y);
		R[514 + Y] = A;
		Back();
	}

	private void EnemyInitRoutinesBubbleRockBagoBagoGenerator_2970A()
	{
		Y = 5;
		while (true)
		{
			C = Y >= R[16];
			if (Y != R[16])
			{
				A = R[182 + Y];
				if (A != 0)
				{
					A = R[161 + Y];
					C = A >= R[(byte)(161 + X)];
					if (A == R[(byte)(161 + X)])
					{
						break;
					}
				}
			}
			Y--;
			_n = (_z = Y);
			if (Y >= 128)
			{
				Back();
				return;
			}
		}
		A = Y;
		X = A;
		_n = (_z = X);
		From(38692);
		At_7DD3D();
		if (_to == 38692)
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void EnemyRoutines1LizalfosRockTossing_29730()
	{
		From(38706);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 38706)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_2977C();
			return;
		}
		Y = R[1092 + X];
		_n = (_z = Y);
		if (Y != 0)
		{
			At_29773();
			return;
		}
		R[129 + X]++;
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A == 2)
		{
			At_29778();
			return;
		}
		A = 16;
		_n = (_z = A);
		R[1092 + X] = A;
		From(38730);
		SpawnRockWithGravityWithXYVelocitySetTo0_29A11();
		if (_to != 38730)
		{
			return;
		}
		if (C)
		{
			At_2977C();
			return;
		}
		A = R[15];
		if (A >= 128)
		{
			A ^= byte.MaxValue;
		}
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		X = R[(byte)(102 + Y)];
		X--;
		if (X != 0)
		{
			A ^= byte.MaxValue;
		}
		Add(R[112]);
		R[119 + Y] = A;
		A = R[41];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		At_29764();
	}

	private void At_29764()
	{
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		X = A;
		A = Read(38696 + X);
		R[1412 + Y] = A;
		X = R[16];
		_n = (_z = X);
		if (X < 128)
		{
			At_2977C();
		}
		else
		{
			At_29773();
		}
	}

	private void At_29773()
	{
		R[1092 + X]--;
		_n = (_z = R[1092 + X]);
		if (R[1092 + X] < 128)
		{
			At_2977C();
		}
		else
		{
			At_29778();
		}
	}

	private void At_29778()
	{
		A = 0;
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		At_2977C();
	}

	private void At_2977C()
	{
		From(38782);
		Display_7EF11();
		if (_to == 38782)
		{
			A = R[(byte)(175 + X)];
			A &= 3;
			_n = (_z = A);
			From(38789);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_2978E()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A != 0)
		{
			At_297B6();
			return;
		}
		A = R[1307 + X];
		C = (A & 1) != 0;
		A >>= 1;
		Add(64);
		Add(R[112]);
		Add(R[112]);
		Add(R[112]);
		Add(R[1836]);
		R[(byte)(78 + X)] = A;
		Push(A);
		A = R[1834];
		Add(0);
		R[(byte)(60 + X)] = A;
		A = Pull();
		A &= 31;
		Add(36);
		_n = (_z = A);
		At_297B1();
	}

	private void At_297B1()
	{
		R[1284 + X] = A;
		R[(byte)(175 + X)]++;
		_n = (_z = R[(byte)(175 + X)]);
		At_297B6();
	}

	private void At_297B6()
	{
		Back();
	}

	private void At_297B7()
	{
		A = R[1284 + X];
		if (A != 0)
		{
			A = R[(byte)(42 + X)];
			C = A >= 76;
			_n = (_z = (byte)(A - 76));
			if (A >= 76)
			{
				R[(byte)(42 + X)]--;
				_n = (_z = R[(byte)(42 + X)]);
			}
			Back();
		}
		else
		{
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
			Back();
		}
	}

	private void At_297C8()
	{
		A = R[(byte)(42 + X)];
		C = A >= 69;
		if (A >= 69)
		{
			R[(byte)(42 + X)]--;
			_n = (_z = R[(byte)(42 + X)]);
			Back();
		}
		else
		{
			A = R[1307 + X];
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			At_297D5();
		}
	}

	private void At_297D5()
	{
		A |= 64;
		_n = (_z = A);
		At_297B1();
	}

	private void At_297DA()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_297D5();
			return;
		}
		C = A >= 17;
		if (A >= 17)
		{
			A = R[(byte)(129 + X)];
			_n = (_z = A);
			if (A == 0)
			{
				R[129 + X]++;
				A = 16;
				_n = (_z = A);
				R[1092 + X] = A;
			}
			Back();
		}
		else
		{
			R[(byte)(42 + X)]++;
			_n = (_z = R[(byte)(42 + X)]);
			Back();
		}
	}

	private void EnemyInitRoutinesLeever_297F3()
	{
		A = R[1307 + X];
		R[1284 + X] = A;
		A = R[(byte)(42 + X)];
		C = false;
		Add(28);
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		R[(byte)(42 + X)] = A;
		Back();
	}

	private void EnemyRoutines1Tektite_29805()
	{
		From(38919);
		EnemyStopsWhenHit_7DA02();
		if (_to != 38919)
		{
			return;
		}
		From(38922);
		Display_7EF11();
		if (_to != 38922)
		{
			return;
		}
		A = R[1406 + X];
		if (A != 0)
		{
			A &= 2;
			if (A == 0)
			{
				goto IL_00dd;
			}
		}
		R[(byte)(175 + X)]++;
		A = R[(byte)(175 + X)];
		if (A == 17)
		{
			A = 241;
			R[(byte)(175 + X)] = A;
		}
		goto IL_00dd;
		IL_00dd:
		C = A >= 248;
		_n = (_z = (byte)(A - 248));
		if (A == 248)
		{
			A = R[1307 + X];
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (C)
			{
				A = R[(byte)(168 + X)];
				A &= 4;
				_n = (_z = A);
				if (A != 0)
				{
					A = 197;
					R[1406 + X] = A;
					R[(byte)(42 + X)]--;
					_n = (_z = R[(byte)(42 + X)]);
				}
			}
		}
		From(38969);
		At_29B42();
		if (_to != 38969)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			From(38978);
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			if (_to != 38978)
			{
				return;
			}
		}
		Y = R[(byte)(96 + X)];
		Y--;
		A = R[1406 + X];
		_n = (_z = A);
		if (A == 0)
		{
			From(38989);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 38989)
			{
				return;
			}
			A = R[(byte)(168 + X)];
			A &= 4;
			if (A != 0)
			{
				goto IL_03b0;
			}
		}
		A = Read(38915 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(39003);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39003)
		{
			return;
		}
		goto IL_03b0;
		IL_03b0:
		A = R[18];
		A &= 63;
		if (A == 0)
		{
			A = R[1307 + X];
			A &= 1;
			_n = (_z = A);
			if (A == 0)
			{
				From(39019);
				SpawnNewProjectile_7DBCE();
				if (_to != 39019)
				{
					return;
				}
				if (!C)
				{
					A = 6;
					R[135 + Y] = A;
					R[0] = Y;
					Y = R[(byte)(145 + X)];
					A = R[512 + Y];
					Y = R[0];
					R[48 + Y] = A;
				}
			}
		}
		Y = 128;
		A = R[(byte)(175 + X)];
		Add(8);
		C = A >= 16;
		if (A >= 16)
		{
			Y = 137;
		}
		Write(28209, Y);
		Y = 1;
		X++;
		_n = (_z = X);
		From(39059);
		At_7F27D();
		if (_to != 39059)
		{
			return;
		}
		X = R[16];
		A = R[(byte)(26 + X)];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A >= 2)
		{
			At_7DD3D();
			return;
		}
		A = R[201];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[(byte)(168 + X)];
			A &= 15;
			_n = (_z = A);
			R[(byte)(168 + X)] = A;
			At_7DE6C();
			return;
		}
		From(39088);
		At_7E48B();
		if (_to != 39088)
		{
			return;
		}
		From(39091);
		SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
		if (_to == 39091)
		{
			From(39094);
			At_7E4D9();
			if (_to == 39094)
			{
				LinkCollisionDetection_7D6C1();
			}
		}
	}

	private void EnemyRoutines1Girobokku_298BC()
	{
		From(39102);
		LinkCollisionDetection_7D6C1();
		if (_to != 39102)
		{
			return;
		}
		A = R[1284 + X];
		_n = (_z = A);
		if (A != 0)
		{
			At_7DE40();
			return;
		}
		A = R[(byte)(175 + X)];
		A &= 32;
		if (A != 0)
		{
			A = R[(byte)(175 + X)];
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			A = 0;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			Y = A;
			A = Read(39098 + Y);
			_n = (_z = A);
			R[1406 + X] = A;
			From(39133);
			SimpleVerticalMovement_7DEC8();
			if (_to != 39133)
			{
				return;
			}
		}
		R[(byte)(175 + X)]++;
		A = R[(byte)(175 + X)];
		A &= 63;
		_n = (_z = A);
		if (A == 0)
		{
			From(39144);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 39144)
			{
				return;
			}
		}
		Y = R[(byte)(96 + X)];
		A = Read(39097 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(39154);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39154)
		{
			return;
		}
		From(39157);
		Display_7EF11();
		if (_to != 39157)
		{
			return;
		}
		A = 5;
		_n = (_z = A);
		R[1092 + X] = A;
		From(39165);
		At_7E617();
		if (_to != 39165)
		{
			return;
		}
		From(39168);
		At_7DE40();
		if (_to == 39168)
		{
			A = R[1307 + X];
			A &= 31;
			_n = (_z = A);
			if (A == 0)
			{
				A = 63;
				_n = (_z = A);
				R[1284 + X] = A;
			}
			Back();
		}
	}

	private void EnemyRoutines1Leever_29910()
	{
		From(39186);
		EnemyStopsWhenHit_7DA02();
		if (_to != 39186)
		{
			return;
		}
		From(39189);
		At_7DE40();
		if (_to == 39189)
		{
			From(39192);
			LinkCollisionDetection_7D6C1();
			if (_to == 39192)
			{
				A = R[(byte)(175 + X)];
				A &= 3;
				_n = (_z = A);
				From(39199);
				PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
			}
		}
	}

	private void LeeverRoutinesLurking_29928()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			A = 80;
			R[1284 + X] = A;
			A = R[1307 + X];
			Add(R[1836]);
			R[(byte)(78 + X)] = A;
			A = R[1834];
			Add(0);
			_n = (_z = A);
			R[(byte)(60 + X)] = A;
			From(39235);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 39235)
			{
				return;
			}
			A = Read(39182 + Y);
			R[(byte)(113 + X)] = A;
			A = R[(byte)(129 + X)];
			R[(byte)(42 + X)] = A;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		Back();
	}

	private void LeeverRoutinesEmerging_29950()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_29960();
			return;
		}
		C = A >= 26;
		_n = (_z = (byte)(A - 26));
		if (A < 26)
		{
			A &= 1;
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(42 + X)]--;
				_n = (_z = R[(byte)(42 + X)]);
			}
		}
		Back();
	}

	private void At_29960()
	{
		R[(byte)(175 + X)]++;
		A = R[1307 + X];
		C = (A & 1) != 0;
		A >>= 1;
		A |= 48;
		_n = (_z = A);
		R[1284 + X] = A;
		Back();
	}

	private void LeeverRoutinesMoving_2996C()
	{
		From(39278);
		SimpleHorizontalMovement_7DEB8();
		if (_to == 39278)
		{
			A = R[1284 + X];
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(175 + X)]++;
				A = 32;
				_n = (_z = A);
				R[1284 + X] = A;
			}
			Back();
		}
	}

	private void LeeverRoutinesRetreating_2997C()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_29960();
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			R[(byte)(42 + X)]++;
			_n = (_z = R[(byte)(42 + X)]);
		}
		Back();
	}

	private void EnemyRoutines1Boon_29989()
	{
		A = R[(byte)(42 + X)];
		C = A >= 112;
		if (A < 112)
		{
			A = R[18];
			A &= 31;
			_n = (_z = A);
			if (A == 0)
			{
				From(39319);
				SpawnRockWithGravityWithXYVelocitySetTo0_29A11();
				if (_to != 39319)
				{
					return;
				}
			}
		}
		Y = 1;
		A = R[(byte)(113 + X)];
		_n = (_z = A);
		if (A >= 128)
		{
			Y++;
			_n = (_z = Y);
		}
		R[(byte)(96 + X)] = Y;
		From(39331);
		EnemyStopsWhenHit_7DA02();
		if (_to != 39331)
		{
			return;
		}
		From(39334);
		At_7DE40();
		if (_to != 39334)
		{
			return;
		}
		From(39337);
		LinkCollisionDetection_7D6C1();
		if (_to != 39337)
		{
			return;
		}
		From(39340);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 39340)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		if (A == 0)
		{
			R[(byte)(129 + X)] = A;
			A = 48;
			R[(byte)(42 + X)] = A;
			A = 1;
			R[(byte)(26 + X)] = A;
			A = R[1307 + X];
			Add(R[1836]);
			R[(byte)(78 + X)] = A;
			A = R[1834];
			Add(0);
			R[(byte)(60 + X)] = A;
			A = 32;
			R[1284 + X] = A;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
			Back();
			return;
		}
		A = R[201];
		A &= 204;
		if (A != 0)
		{
			R[(byte)(175 + X)]--;
		}
		A = R[1284 + X];
		if (A == 0)
		{
			A = R[1307 + X];
			Push(A);
			A &= 15;
			A |= 8;
			R[1284 + X] = A;
			A = Pull();
			A &= 3;
			R[(byte)(129 + X)] = A;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		From(39411);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_299FC()
	{
		Y = R[(byte)(129 + X)];
		A = Read(39303 + Y);
		_n = (_z = A);
		R[1406 + X] = A;
		At_29A04();
	}

	private void At_29A04()
	{
		SimpleVerticalMovement_7DEC8();
	}

	private void At_29A07()
	{
		Y = R[(byte)(129 + X)];
		A = Read(39301 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		SimpleHorizontalMovement_7DEB8();
	}

	private void SpawnRockWithGravityWithXYVelocitySetTo0_29A11()
	{
		From(39443);
		SpawnNewProjectile_7DBCE();
		if (_to == 39443)
		{
			if (!C)
			{
				A = 8;
				R[135 + Y] = A;
				A = 0;
				_n = (_z = A);
				R[1412 + Y] = A;
				R[119 + Y] = A;
			}
			Back();
		}
	}

	private void EnemyRoutines1Zora_29A2A()
	{
		A = R[18];
		A &= 63;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1307 + X];
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (C)
			{
				A = 10;
				_n = (_z = A);
				R[(byte)(129 + X)] = A;
			}
		}
		From(39484);
		At_29B42();
		if (_to == 39484)
		{
			A = 128;
			Y = R[1284 + X];
			_n = (_z = Y);
			if (Y != 0)
			{
				At_29A46();
				return;
			}
			A = 137;
			_n = (_z = A);
			At_29A46();
		}
	}

	private void At_29A46()
	{
		Write(28213, A);
		From(39499);
		At_7DE40();
		if (_to != 39499)
		{
			return;
		}
		From(39502);
		LinkCollisionDetection_7D6C1();
		if (_to != 39502)
		{
			return;
		}
		From(39505);
		At_29B24();
		if (_to != 39505)
		{
			return;
		}
		A = R[18];
		A &= 63;
		_n = (_z = A);
		if (A == 0)
		{
			From(39514);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 39514)
			{
				return;
			}
		}
		A = 0;
		R[(byte)(113 + X)] = A;
		A = R[1284 + X];
		if (A == 0)
		{
			A = R[18];
			_n = (_z = A);
			if (A == 0)
			{
				A = 80;
				_n = (_z = A);
				R[1284 + X] = A;
			}
			From(39535);
			At_29B09();
			if (_to != 39535)
			{
				return;
			}
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			R[(byte)(129 + X)]--;
			_n = (_z = R[(byte)(129 + X)]);
			if (R[(byte)(129 + X)] == 0)
			{
				From(39546);
				SpawnNewProjectile_7DBCE();
				if (_to != 39546)
				{
					return;
				}
				if (!C)
				{
					A = 6;
					R[135 + Y] = A;
					A = R[48 + Y];
					Add(4);
					R[48 + Y] = A;
					A = R[1284 + X];
					if (A == 0)
					{
						A = R[48 + Y];
						C = false;
						Add(12);
						_n = (_z = A);
						R[48 + Y] = A;
						Back();
						return;
					}
					X = R[(byte)(102 + Y)];
					A = R[84 + Y];
					Add(Read(39461 + X));
					R[84 + Y] = A;
					A = R[66 + Y];
					Add(Read(39463 + X));
					_n = (_z = A);
					R[66 + Y] = A;
				}
			}
		}
		Back();
	}

	private void EnemyRoutines1AruLowder_29AAE()
	{
		From(39600);
		At_29B42();
		if (_to != 39600)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			From(39607);
			Display_7EF11();
			if (_to != 39607)
			{
				return;
			}
			A = 3;
			_n = (_z = A);
			R[1092 + X] = A;
			From(39615);
			At_7E617();
			if (_to != 39615)
			{
				return;
			}
		}
		else
		{
			R[(byte)(129 + X)]--;
			_n = (_z = R[(byte)(129 + X)]);
		}
		From(39623);
		At_7DE40();
		if (_to != 39623)
		{
			return;
		}
		From(39626);
		LinkCollisionDetection_7D6C1();
		if (_to != 39626)
		{
			return;
		}
		From(39629);
		At_29B24();
		if (_to != 39629)
		{
			return;
		}
		A = R[18];
		A &= 63;
		_n = (_z = A);
		if (A == 0)
		{
			From(39638);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 39638)
			{
				return;
			}
		}
		A = R[1307 + X];
		A ^= byte.MaxValue;
		A &= 252;
		if (A == 0)
		{
			A = 32;
			R[(byte)(129 + X)] = A;
		}
		A = R[1308 + X];
		A &= 63;
		if (A == 0)
		{
			A = 16;
			R[1284 + X] = A;
		}
		A = 0;
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(39670);
		At_29B09();
		if (_to != 39670)
		{
			return;
		}
		A = R[1284 + X];
		C = A >= 8;
		_n = (_z = (byte)(A - 8));
		if (A == 8)
		{
			From(39680);
			SpawnNewProjectile_7DBCE();
			if (_to != 39680)
			{
				return;
			}
			if (!C)
			{
				A = 4;
				_n = (_z = A);
				R[135 + Y] = A;
			}
		}
		Back();
	}

	private void At_29B09()
	{
		R[(byte)(175 + X)]++;
		Y = R[(byte)(96 + X)];
		A = R[(byte)(175 + X)];
		A &= 192;
		if (A == 0)
		{
			A = Read(39459 + Y);
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_014e;
			}
		}
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A != 0)
		{
			At_29B23();
			return;
		}
		A = Read(39459 + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		A ^= byte.MaxValue;
		_n = (_z = A);
		goto IL_014e;
		IL_014e:
		R[(byte)(113 + X)] = A;
		At_29B23();
	}

	private void At_29B23()
	{
		Back();
	}

	private void At_29B24()
	{
		A = R[1086 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_29B39();
			return;
		}
		R[1086 + X]--;
		_n = (_z = R[1086 + X]);
		if (R[1086 + X] >= 128)
		{
			R[1086 + X]++;
			R[1086 + X]++;
			_n = (_z = R[1086 + X]);
		}
		R[(byte)(113 + X)] = A;
		From(39736);
		At_7EA32();
		if (_to == 39736)
		{
			At_29B39();
		}
	}

	private void At_29B39()
	{
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			At_29B23();
		}
		else
		{
			SimpleHorizontalMovement_7DEB8();
		}
	}

	private void At_29B42()
	{
		From(39748);
		At_7EA32();
		if (_to != 39748)
		{
			return;
		}
		A = R[1406 + X];
		_n = (_z = A);
		if (A < 128)
		{
			A = R[(byte)(168 + X)];
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				FloorYPosition_7DAC1();
				return;
			}
		}
		Gravity_7DEBE();
	}

	private void EnemyRoutines1LizalfosOrange_29B56()
	{
		From(39768);
		Display_7EF11();
		if (_to != 39768)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			C = A >= 2;
			_n = (_z = (byte)(A - 2));
			if (A != 2)
			{
				C = A >= 5;
				_n = (_z = (byte)(A - 5));
				if (A != 5)
				{
					goto IL_00de;
				}
			}
			From(39783);
			At_7E563();
			if (_to != 39783)
			{
				return;
			}
			goto IL_00de;
		}
		goto IL_01f3;
		IL_01f3:
		At_29B96();
		return;
		IL_00de:
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			R[(byte)(129 + X)]++;
			A = R[(byte)(129 + X)];
			C = A >= 4;
			if (A != 4)
			{
				C = A >= 7;
				if (A < 7)
				{
					A = 12;
					_n = (_z = A);
					R[1284 + X] = A;
					goto IL_01f3;
				}
			}
			A = 0;
			_n = (_z = A);
			R[(byte)(129 + X)] = A;
		}
		goto IL_01f3;
	}

	private void EnemyRoutines1LizalfosRedBlue_29B90()
	{
		From(39826);
		Display_7EF11();
		if (_to == 39826)
		{
			From(39829);
			At_29CBE();
			if (_to == 39829)
			{
				At_29B96();
			}
		}
	}

	private void At_29B96()
	{
		Y = R[(byte)(161 + X)];
		A = Read(39795 + Y);
		R[1508] = A;
		C = (A & 0x80) != 0;
		A <<= 1;
		R[1509] = A;
		A = R[245];
		A &= 64;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1307 + X];
			A &= 3;
			_n = (_z = A);
			if (A != 0)
			{
				A = R[23];
				_n = (_z = A);
				R[1092 + X] = A;
			}
		}
		From(39862);
		At_7E617();
		if (_to != 39862)
		{
			return;
		}
		From(39865);
		At_7EA32();
		if (_to != 39865)
		{
			return;
		}
		Y = 1;
		X++;
		_n = (_z = X);
		From(39871);
		At_7F27D();
		if (_to == 39871)
		{
			X = R[16];
			A = R[(byte)(26 + X)];
			C = A >= 2;
			_n = (_z = (byte)(A - 2));
			if (A < 2)
			{
				At_29BCB();
			}
			else
			{
				At_7DD3D();
			}
		}
	}

	private void At_29BCB()
	{
		A = R[201];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[(byte)(168 + X)];
			A &= 15;
			_n = (_z = A);
			R[(byte)(168 + X)] = A;
			From(39897);
			At_7DE6C();
			if (_to != 39897)
			{
				return;
			}
		}
		else
		{
			From(39903);
			At_7E48B();
			if (_to != 39903)
			{
				return;
			}
			From(39906);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to != 39906)
			{
				return;
			}
			From(39909);
			At_7E4D9();
			if (_to != 39909)
			{
				return;
			}
		}
		From(39912);
		LinkCollisionDetection_7D6C1();
		if (_to != 39912)
		{
			return;
		}
		From(39915);
		Gravity_7DEBE();
		if (_to != 39915)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(39924);
			FloorYPosition_7DAC1();
			if (_to != 39924)
			{
				return;
			}
		}
		From(39927);
		At_29D13();
		if (_to != 39927)
		{
			return;
		}
		From(39930);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 39930)
		{
			return;
		}
		A = R[15];
		C = false;
		Add(R[1508]);
		C = A >= R[1509];
		_n = (_z = (byte)(A - R[1509]));
		if (A < R[1509])
		{
			At_29C1C();
			return;
		}
		A = R[15];
		C = false;
		Add(80);
		C = A >= 160;
		_n = (_z = (byte)(A - 160));
		if (A < 160)
		{
			From(39953);
			At_29C1C();
			if (_to != 39953)
			{
				return;
			}
			From(39956);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 39956)
			{
				return;
			}
		}
		A = Read(39819 + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		Back();
	}

	private void At_29C1C()
	{
		A = R[(byte)(129 + X)];
		if (A == 0)
		{
			A = R[1145];
			if (A != 0)
			{
				Y = 1;
				A = R[41];
				Add(10);
				C = A >= R[(byte)(42 + X)];
				if (A >= R[(byte)(42 + X)])
				{
					Y--;
				}
				A = Y;
				R[1092 + X] = A;
			}
			R[(byte)(175 + X)]++;
			Y = R[(byte)(161 + X)];
			A = Read(39790 + Y);
			A &= R[(byte)(175 + X)];
			if (A == 0)
			{
				A = R[1307 + X];
				A &= 3;
				if (A == 0)
				{
					A = 192;
					R[(byte)(175 + X)] = A;
				}
				Y = 1;
				A = R[(byte)(161 + X)];
				C = A >= 27;
				if (A == 27)
				{
					A = R[1307 + X];
					C = (A & 1) != 0;
					A >>= 1;
					if (!C)
					{
						A = R[23];
						if (A != 0)
						{
							goto IL_0267;
						}
					}
					Y++;
					Y++;
					Y++;
				}
				goto IL_0267;
			}
		}
		goto IL_02a2;
		IL_0377:
		R[(byte)(113 + X)] = A;
		C = (A & 0x80) != 0;
		A <<= 1;
		_c = (R[(byte)(113 + X)] & 1) != 0;
		R[(byte)(113 + X)] = (byte)((uint)(R[(byte)(113 + X)] >> 1) | (C ? 128u : 0u));
		C = _c;
		_n = (_z = R[(byte)(113 + X)]);
		goto IL_0430;
		IL_0267:
		R[(byte)(129 + X)] = Y;
		A = 24;
		R[1284 + X] = A;
		goto IL_02a2;
		IL_02a2:
		A = 0;
		R[(byte)(113 + X)] = A;
		A = R[167];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1858];
			if (A != 0)
			{
				A = R[112];
				if (A != 0)
				{
					goto IL_0377;
				}
			}
			Y = 4;
			A = R[18];
			A &= 64;
			if (A == 0)
			{
				Y = 252;
			}
			A = Y;
			goto IL_0377;
		}
		goto IL_0430;
		IL_0430:
		Back();
	}

	private void At_29CBE()
	{
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1284 + X];
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(129 + X)]++;
				A = R[(byte)(129 + X)];
				C = A >= 4;
				if (A == 4)
				{
					goto IL_02c6;
				}
				C = A >= 2;
				_n = (_z = (byte)(A - 2));
				if (A == 2)
				{
					From(40149);
					Display_7EF11();
					if (_to != 40149)
					{
						return;
					}
					From(40152);
					At_7E558();
					if (_to != 40152)
					{
						return;
					}
					A = R[(byte)(161 + X)];
					C = A >= 28;
					_n = (_z = (byte)(A - 28));
					if (A == 28)
					{
						From(40161);
						SpawnNewProjectile_7DBCE();
						if (_to != 40161)
						{
							return;
						}
						if (!C)
						{
							X = R[(byte)(102 + Y)];
							A = R[84 + Y];
							Add(Read(40121 + X));
							R[84 + Y] = A;
							A = R[66 + Y];
							Add(Read(40123 + X));
							R[66 + Y] = A;
							A = 7;
							R[135 + Y] = A;
							X = R[16];
							goto IL_02c6;
						}
					}
				}
				A = 5;
				_n = (_z = A);
				R[1284 + X] = A;
			}
		}
		Back();
		return;
		IL_02c6:
		A = 0;
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		Back();
	}

	private void At_29D13()
	{
		A = R[1086 + X];
		_n = (_z = A);
		if (A != 0)
		{
			R[1086 + X]--;
			if (R[1086 + X] >= 128)
			{
				R[1086 + X]++;
				R[1086 + X]++;
			}
			R[(byte)(113 + X)] = A;
			A = Pull();
			A = Pull();
			_n = (_z = A);
		}
		At_29B39();
	}

	private void EnemyRoutines2LizalfosRockTossing_29D32()
	{
		A = R[3];
		A |= 32;
		R[3] = A;
		X = 44;
		_n = (_z = X);
		From(40252);
		At_7F0D7();
		if (_to != 40252)
		{
			return;
		}
		A = R[201];
		if (A == 0)
		{
			A = R[(byte)(129 + X)];
			if (A != 0)
			{
				X = A;
				A = 35;
				R[513 + Y] = A;
				A = R[0];
				AddOnly(Read(40237 + X));
				R[512 + Y] = A;
				A = R[506 + Y];
				if (X == 2)
				{
					A ^= 192;
				}
				R[514 + Y] = A;
				R[518 + Y] = A;
				A = R[2];
				A >>= 1;
				if (A == 0)
				{
					X++;
					X++;
				}
				R[14] = X;
				R[15] = Y;
				A = Read(40233 + X);
				if (X == 1 || X == 3)
				{
					X = R[16];
					Y = R[1092 + X];
					if (Y >= 7)
					{
						goto IL_0248;
					}
				}
				A <<= 1;
				goto IL_0248;
			}
		}
		goto IL_036a;
		IL_0248:
		C = false;
		Add(R[1]);
		Y = R[15];
		R[515 + Y] = A;
		A = R[14];
		A &= 1;
		if (A != 0)
		{
			X = R[2];
			A = R[515 + Y];
			C = false;
			Add(Read(40239 + X));
			R[519 + Y] = A;
			A = 174;
			R[517 + Y] = A;
			A = R[512 + Y];
			Sub(3);
			R[516 + Y] = A;
		}
		goto IL_036a;
		IL_036a:
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines2Tektite_29DAC()
	{
		X = 0;
		A = Read(28209);
		C = A >= 137;
		_n = (_z = (byte)(A - 137));
		if (A == 137)
		{
			X = 4;
			_n = (_z = X);
		}
		From(40377);
		At_7F1F4();
		if (_to != 40377)
		{
			return;
		}
		From(40380);
		At_7F0D7();
		if (_to == 40380)
		{
			A = R[(byte)(175 + X)];
			if (A >= 128)
			{
				A ^= byte.MaxValue;
			}
			R[0] = A;
			A = R[496 + Y];
			C = A >= 240;
			if (A < 240)
			{
				Add(R[0]);
				R[496 + Y] = A;
			}
			A = R[500 + Y];
			C = A >= 240;
			_n = (_z = (byte)(A - 240));
			if (A < 240)
			{
				Add(R[0]);
				_n = (_z = A);
				R[500 + Y] = A;
			}
			Back();
		}
	}

	private void EnemyRoutines2Girobokku_29DDE()
	{
		A = R[1284 + X];
		X = 10;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A != 0)
		{
			X = 8;
			_n = (_z = X);
		}
		At_7F0D7();
	}

	private void EnemyRoutines2Leever_29DEB()
	{
		X = 2;
		R[2] = X;
		A = 35;
		R[3] = A;
		A = 12;
		_n = (_z = A);
		From(40439);
		At_7F0CC();
		if (_to == 40439)
		{
			A = R[510 + Y];
			A |= 64;
			_n = (_z = A);
			R[510 + Y] = A;
			Back();
		}
	}

	private void EnemyRoutines2Boon_29E01()
	{
		X = 16;
		A = R[18];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			X++;
			X++;
			_n = (_z = X);
		}
		At_7F0D7();
	}

	private void EnemyRoutines2Zora_29E13()
	{
		A = R[3];
		A |= R[1875];
		R[3] = A;
		A = R[1284 + X];
		if (A == 0)
		{
			A = R[0];
			C = false;
			Add(16);
			R[0] = A;
			A = R[(byte)(113 + X)];
			X = 20;
			C = A >= 0;
			_n = (_z = A);
			if (A != 0)
			{
				if (_n >= 128)
				{
					A ^= byte.MaxValue;
				}
				C = A >= 9;
				A = 4;
				if (!C)
				{
					C = (A & 0x80) != 0;
					A <<= 1;
				}
				A &= R[18];
				_n = (_z = A);
				if (A == 0)
				{
					X = 22;
					_n = (_z = X);
				}
			}
			From(40513);
			At_7F0D7();
			if (_to != 40513)
			{
				return;
			}
			X = R[2];
			A = R[201];
			A &= Read(40464 + X);
			if (A == 0)
			{
				A = R[0];
				C = true;
				SubOnly(16);
				R[512 + Y] = A;
				A = R[510 + Y];
				R[514 + Y] = A;
				A = 220;
				R[513 + Y] = A;
				A = R[1];
				C = false;
				Add(Read(40460 + X));
				R[515 + Y] = A;
				X = R[16];
				A = R[(byte)(129 + X)];
				if (A != 0)
				{
					X = R[2];
					A = R[515 + Y];
					C = false;
					Add(Read(40462 + X));
					R[515 + Y] = A;
				}
			}
			X = R[16];
			_n = (_z = X);
			Back();
		}
		else
		{
			X = 24;
			_n = (_z = X);
			From(40576);
			At_7F1F4();
			if (_to == 40576)
			{
				At_7F0D7();
			}
		}
	}

	private void EnemyRoutines2AruLowder_29E84()
	{
		A = R[1284 + X];
		X = 32;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A != 0)
		{
			X = 34;
			_n = (_z = X);
		}
		From(40592);
		At_7F0D7();
		if (_to != 40592)
		{
			return;
		}
		A = R[(byte)(113 + X)];
		X = 28;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[18];
			A &= 4;
			_n = (_z = A);
			if (A == 0)
			{
				X = 30;
				_n = (_z = X);
			}
		}
		From(40610);
		At_7F0D7();
		if (_to != 40610)
		{
			return;
		}
		X = R[2];
		A = R[201];
		A &= Read(40464 + X);
		if (A == 0)
		{
			A = R[0];
			C = true;
			SubOnly(16);
			R[512 + Y] = A;
			A = R[510 + Y];
			R[514 + Y] = A;
			A = R[1];
			C = false;
			Add(Read(40460 + X));
			R[515 + Y] = A;
			X = R[16];
			A = R[(byte)(129 + X)];
			X = 238;
			C = (A & 0x80) != 0;
			A <<= 1;
			if (A != 0)
			{
				X = 250;
			}
			A = X;
			R[513 + Y] = A;
		}
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines2LizalfosRedOrangeBlue_29EE1()
	{
		A = R[(byte)(168 + X)];
		R[217] = A;
		A = R[(byte)(113 + X)];
		Push(A);
		A = R[1092 + X];
		X = 36;
		C = (A & 0x80) != 0;
		A <<= 1;
		if (A == 0)
		{
			X = 44;
		}
		A = Pull();
		_n = (_z = A);
		if (A != 0)
		{
			A = R[217];
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				A = R[18];
				A &= 8;
				_n = (_z = A);
				if (A == 0)
				{
					X++;
					X++;
					X++;
					X++;
					_n = (_z = X);
				}
			}
		}
		From(40711);
		At_7F1F4();
		if (_to != 40711)
		{
			return;
		}
		From(40714);
		At_7F0D7();
		if (_to != 40714)
		{
			return;
		}
		A = R[201];
		A &= 252;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(161 + X)];
			R[217] = A;
			A = R[(byte)(42 + X)];
			R[0] = A;
			A = R[(byte)(129 + X)];
			_n = (_z = A);
			if (A != 0)
			{
				X = A;
				C = X >= 4;
				if (X >= 4)
				{
					X--;
					X--;
					X--;
					A = R[0];
					AddOnly(8);
					R[0] = A;
				}
				R[15] = X;
				A = R[2];
				C = (A & 1) != 0;
				A >>= 1;
				if (C)
				{
					X++;
					X++;
					X++;
				}
				A = Read(40660 + X);
				R[7] = Y;
				X = R[16];
				Y = R[(byte)(161 + X)];
				if (Y != 26)
				{
					Y = R[1284 + X];
					if (Y < 3 || Y >= 9)
					{
						goto IL_0428;
					}
				}
				A <<= 1;
				goto IL_0428;
			}
		}
		Back();
		return;
		IL_0428:
		C = false;
		Add(R[1]);
		R[1] = A;
		Y = R[7];
		X = R[15];
		A = R[217];
		C = A >= 27;
		if (A != 27)
		{
			C = X >= 3;
			if (X == 3)
			{
				A = R[0];
				Add(13);
				R[0] = A;
			}
			C = X >= 2;
			if (X == 2)
			{
				A = R[2];
				A ^= 3;
				R[2] = A;
				A = R[3];
				A |= 128;
				R[3] = A;
			}
		}
		else
		{
			X++;
			X++;
			X++;
		}
		A = Read(40666 + X);
		X = A;
		_n = (_z = X);
		At_7F0D7();
	}

	private bool GoIn2(int at)
	{
		switch (at)
		{
		case 33006:
			At_280EE();
			return true;
		case 33071:
			At_2812F();
			return true;
		case 33187:
			BuildAPointerWith81_281A3();
			return true;
		case 33201:
			At_281B1();
			return true;
		case 33267:
			ObjectsConstructionObject2highXwide_281F3();
			return true;
		case 33281:
			ObjectsConstructionObject1highXwide_28201();
			return true;
		case 33284:
			At_28204();
			return true;
		case 33287:
			At_28207();
			return true;
		case 33303:
			ObjectsConstructionObjectXhigh1wideSingleTileTyp_28217();
			return true;
		case 33309:
			ObjectsConstructionObjectXhigh1wide_2821D();
			return true;
		case 33332:
			At_28234();
			return true;
		case 33351:
			At_28247();
			return true;
		case 33381:
			ObjectsConstructionObjectCactus_28265();
			return true;
		case 33418:
			ObjectsConstructionObjectLavaPit_2828A();
			return true;
		case 33466:
			ObjectsConstructionObjectElevator_282BA();
			return true;
		case 33473:
			SmallObjectsConstructionLockedDoorYpos8_282C1();
			return true;
		case 33480:
			SmallObjectsConstructionTreeStump_282C8();
			return true;
		case 33493:
			ObjectsConstructionObjectCactusWithStem_282D5();
			return true;
		case 33518:
			SmallObjectsConstructionCross_282EE();
			return true;
		case 33522:
			SmallObjectsConstructionSlantedCross_282F2();
			return true;
		case 33529:
			SmallObjectsConstructionGravestone_282F9();
			return true;
		case 33531:
			At_282FB();
			return true;
		case 33539:
			At_28303();
			return true;
		case 33555:
			SmallObjectsConstructionDolmen_28313();
			return true;
		case 33585:
			SmallObjectsConstructionPitExtendingToGround_28331();
			return true;
		case 33600:
			SmallObjectsConstructionZelda_28340();
			return true;
		case 33618:
			SmallObjectsConstructionLongCloud_28352();
			return true;
		case 33624:
			SmallObjectsConstructionShortCloud_28358();
			return true;
		case 33626:
			At_2835A();
			return true;
		case 33640:
			CheckForHiddenPalaceSpot_28368();
			return true;
		case 33697:
			At_283A1();
			return true;
		case 33743:
			At_283CF();
			return true;
		case 34060:
			At_2850C();
			return true;
		case 34715:
			TransformCompletedPalacesIntoStone_2879B();
			return true;
		case 37775:
			UsedForPalisadePass_2938F();
			return true;
		case 37818:
			At_293BA();
			return true;
		case 38317:
			RTS_295AD();
			return true;
		case 38416:
			EnemyInitRoutinesRedJar_29610();
			return true;
		case 38427:
			EnemyInitRoutinesRedBlueDeeler_2961B();
			return true;
		case 38439:
			ProjectilesRoutinesFlame_29627();
			return true;
		case 38447:
			ProjectilesRoutinesEnergyBallBlueAndMaceAndLinkD_2962F();
			return true;
		case 38455:
			ProjectilesRoutinesRaisingBubbleWithNoYVelocity_29637();
			return true;
		case 38474:
			ProjectilesRoutinesRockMovesHorizontally_2964A();
			return true;
		case 38491:
			ProjectilesRoutinesRockWithGravity_2965B();
			return true;
		case 38498:
			At_29662();
			return true;
		case 38501:
			At_29665();
			return true;
		case 38512:
			At_29670();
			return true;
		case 38526:
			At_2967E();
			return true;
		case 38541:
			At_2968D();
			return true;
		case 38579:
			ProjectilesRoutines2EnergyBallTektite_296B3();
			return true;
		case 38586:
			ProjectilesRoutines2EnergyBallBlueNotFlashingCau_296BA();
			return true;
		case 38591:
			ProjectilesRoutines2LinkDoll_296BF();
			return true;
		case 38611:
			ProjectilesRoutines2RockHoriFlameRockGravity_296D3();
			return true;
		case 38625:
			ProjectilesRoutines2RaisingBubbleWithNoYVelocity_296E1();
			return true;
		case 38635:
			At_296EB();
			return true;
		case 38643:
			ProjectilesRoutines2MaceCausesLotsOfDamage_296F3();
			return true;
		case 38666:
			EnemyInitRoutinesBubbleRockBagoBagoGenerator_2970A();
			return true;
		case 38704:
			EnemyRoutines1LizalfosRockTossing_29730();
			return true;
		case 38756:
			At_29764();
			return true;
		case 38771:
			At_29773();
			return true;
		case 38776:
			At_29778();
			return true;
		case 38780:
			At_2977C();
			return true;
		case 38798:
			At_2978E();
			return true;
		case 38833:
			At_297B1();
			return true;
		case 38838:
			At_297B6();
			return true;
		case 38839:
			At_297B7();
			return true;
		case 38856:
			At_297C8();
			return true;
		case 38869:
			At_297D5();
			return true;
		case 38874:
			At_297DA();
			return true;
		case 38899:
			EnemyInitRoutinesLeever_297F3();
			return true;
		case 38917:
			EnemyRoutines1Tektite_29805();
			return true;
		case 39100:
			EnemyRoutines1Girobokku_298BC();
			return true;
		case 39184:
			EnemyRoutines1Leever_29910();
			return true;
		case 39208:
			LeeverRoutinesLurking_29928();
			return true;
		case 39248:
			LeeverRoutinesEmerging_29950();
			return true;
		case 39264:
			At_29960();
			return true;
		case 39276:
			LeeverRoutinesMoving_2996C();
			return true;
		case 39292:
			LeeverRoutinesRetreating_2997C();
			return true;
		case 39305:
			EnemyRoutines1Boon_29989();
			return true;
		case 39420:
			At_299FC();
			return true;
		case 39428:
			At_29A04();
			return true;
		case 39431:
			At_29A07();
			return true;
		case 39441:
			SpawnRockWithGravityWithXYVelocitySetTo0_29A11();
			return true;
		case 39466:
			EnemyRoutines1Zora_29A2A();
			return true;
		case 39494:
			At_29A46();
			return true;
		case 39598:
			EnemyRoutines1AruLowder_29AAE();
			return true;
		case 39689:
			At_29B09();
			return true;
		case 39715:
			At_29B23();
			return true;
		case 39716:
			At_29B24();
			return true;
		case 39737:
			At_29B39();
			return true;
		case 39746:
			At_29B42();
			return true;
		case 39766:
			EnemyRoutines1LizalfosOrange_29B56();
			return true;
		case 39824:
			EnemyRoutines1LizalfosRedBlue_29B90();
			return true;
		case 39830:
			At_29B96();
			return true;
		case 39883:
			At_29BCB();
			return true;
		case 39964:
			At_29C1C();
			return true;
		case 40126:
			At_29CBE();
			return true;
		case 40211:
			At_29D13();
			return true;
		case 40242:
			EnemyRoutines2LizalfosRockTossing_29D32();
			return true;
		case 40364:
			EnemyRoutines2Tektite_29DAC();
			return true;
		case 40414:
			EnemyRoutines2Girobokku_29DDE();
			return true;
		case 40427:
			EnemyRoutines2Leever_29DEB();
			return true;
		case 40449:
			EnemyRoutines2Boon_29E01();
			return true;
		case 40467:
			EnemyRoutines2Zora_29E13();
			return true;
		case 40580:
			EnemyRoutines2AruLowder_29E84();
			return true;
		case 40673:
			EnemyRoutines2LizalfosRedOrangeBlue_29EE1();
			return true;
		default:
			return false;
		}
	}

	private void ObjectsConstructionRoutinesCrossHatchedRoof2High_380EE()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_38104();
		}
		else
		{
			ObjectsConstructionRoutinesWhiteShingleRoof2High_380F2();
		}
	}

	private void ObjectsConstructionRoutinesWhiteShingleRoof2High_380F2()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_38104();
		}
		else
		{
			ObjectsConstructionRoutinesGreenShingleRoof2High_380F6();
		}
	}

	private void ObjectsConstructionRoutinesGreenShingleRoof2High_380F6()
	{
		X = 2;
		_n = (_z = X);
		if (X != 0)
		{
			At_38104();
			return;
		}
		R[207] = Y;
		Lost(33020);
	}

	private void ObjectsConstructionRoutinesBlocksWallInCaves2Hig_38102()
	{
		X = 3;
		_n = (_z = X);
		At_38104();
	}

	private void At_38104()
	{
		A = Read(33018 + X);
		R[0] = A;
		A = Read(33022 + X);
		R[1] = A;
		A = 1;
		Push(A);
		A = R[0];
		R[274] = A;
		while (true)
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33054);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33054)
			{
				return;
			}
			do
			{
				A = R[274];
				_n = (_z = A);
				From(33060);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33060)
				{
					return;
				}
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			From(33066);
			At_7DF4C();
			if (_to != 33066)
			{
				return;
			}
			A = Pull();
			X = A;
			X--;
			_n = (_z = X);
			if (X >= 128)
			{
				break;
			}
			A = X;
			Push(A);
			A = R[1];
			R[274] = A;
		}
		Back();
	}

	private void ObjectsConstructionRoutinesHouseFacadeBricksXWid_3813B()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_38157();
		}
		else
		{
			ObjectsConstructionRoutinesHouseFacadeSmallBrick_3813F();
		}
	}

	private void ObjectsConstructionRoutinesHouseFacadeSmallBrick_3813F()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_38157();
		}
		else
		{
			ObjectsConstructionRoutinesHouseFacadeGrassXWide_38143();
		}
	}

	private void ObjectsConstructionRoutinesHouseFacadeGrassXWide_38143()
	{
		X = 2;
		_n = (_z = X);
		if (X != 0)
		{
			At_38157();
		}
		else
		{
			ObjectsConstructionRoutinesHouseFacadeWhiteBrick_38147();
		}
	}

	private void ObjectsConstructionRoutinesHouseFacadeWhiteBrick_38147()
	{
		X = 3;
		_n = (_z = X);
		At_38149();
	}

	private void At_38149()
	{
		if (_z != 0)
		{
			At_38157();
		}
		else
		{
			Lost(33099);
		}
	}

	private void ObjectsConstructionRoutinesHouseFacadeLogsXWide9_38155()
	{
		X = 4;
		_n = (_z = X);
		At_38157();
	}

	private void At_38157()
	{
		A = Read(33099 + X);
		R[0] = A;
		A = Read(33104 + X);
		_n = (_z = A);
		R[1] = A;
		At_38161();
	}

	private void At_38161()
	{
		Round_38161(0);
	}

	private void At_38167()
	{
		Round_38161(1);
	}

	private void At_3817B()
	{
		Round_38161(2);
	}

	private void Round_38161(int at)
	{
		switch (at)
		{
		case 0:
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			goto case 1;
		case 1:
			From(33129);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33129)
			{
				break;
			}
			do
			{
				A = R[0];
				_n = (_z = A);
				From(33134);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33134)
				{
					return;
				}
				X--;
			}
			while (X != 0);
			A = R[1];
			_n = (_z = A);
			From(33142);
			SetTileAndGoDown1RowIn2x2TilesUnits_7DF4A();
			if (_to != 33142)
			{
				break;
			}
			A &= 240;
			C = A >= 176;
			_n = (_z = (byte)(A - 176));
			goto case 2;
		case 2:
			if (_z == 0)
			{
				Back();
				break;
			}
			goto case 0;
		}
	}

	private void ObjectsConstructionRoutinesSquareWindow1Wide2Hig_3817E()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_3818E();
		}
		else
		{
			ObjectsConstructionRoutinesRoundedWindow1Wide2Hi_38182();
		}
	}

	private void ObjectsConstructionRoutinesRoundedWindow1Wide2Hi_38182()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_3818E();
			return;
		}
		R[209] = X;
		Lost(33160);
	}

	private void ObjectsConstructionRoutinesHatchedWindow1Wide2Hi_3818C()
	{
		X = 2;
		_n = (_z = X);
		At_3818E();
	}

	private void At_3818E()
	{
		From(33168);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33168)
		{
			At_38191();
		}
	}

	private void At_38191()
	{
		Round_38191(0);
	}

	private void At_381A3()
	{
		Round_38191(1);
	}

	private void Round_38191(int at)
	{
		if (at == 0)
		{
			goto IL_000b;
		}
		if (at != 1)
		{
			return;
		}
		goto IL_00c4;
		IL_000b:
		A = Read(33158 + X);
		_n = (_z = A);
		From(33174);
		At_7DF56();
		if (_to != 33174)
		{
			return;
		}
		A = Read(33161 + X);
		Write(Word(14) + Y, A);
		A = Y;
		C = false;
		Add(32);
		Y = A;
		A &= 240;
		goto IL_00c4;
		IL_00c4:
		C = A >= 160;
		_n = (_z = (byte)(A - 160));
		if (A >= 160)
		{
			Back();
			return;
		}
		goto IL_000b;
	}

	private void ObjectsConstructionRoutinesIndoorCeiling3StepSta_381A8()
	{
		A = 2;
		R[4] = A;
		A = R[1840];
		A &= 15;
		_n = (_z = A);
		At_381B1();
	}

	private void At_381B1()
	{
		A |= 32;
		R[1840] = A;
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33214);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33214)
			{
				return;
			}
			do
			{
				A = 68;
				_n = (_z = A);
				From(33219);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33219)
				{
					return;
				}
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			From(33225);
			At_7DF4C();
			if (_to != 33225)
			{
				return;
			}
			R[1840]++;
			R[4]--;
			_n = (_z = R[4]);
		}
		while (R[4] < 128);
		Back();
	}

	private void ObjectsConstructionRoutinesIndoorCeiling3StepSta_381D2()
	{
		A = 2;
		R[4] = A;
		A = R[1840];
		A &= 15;
		A |= 32;
		R[1840] = A;
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33256);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33256)
			{
				return;
			}
			do
			{
				A = 68;
				_n = (_z = A);
				From(33261);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33261)
				{
					return;
				}
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			From(33267);
			At_7DF4C();
			if (_to != 33267)
			{
				return;
			}
			R[1841]--;
			R[4]--;
			_n = (_z = R[4]);
		}
		while (R[4] < 128);
		Back();
	}

	private void SmallObjectsConstructionRoutinesPortalToLeft00_3826C()
	{
		Y = 0;
		_n = (_z = Y);
		if (Y == 0)
		{
			At_3827A();
		}
		else
		{
			SmallObjectsConstructionRoutinesPortalToRight01_38270();
		}
	}

	private void SmallObjectsConstructionRoutinesPortalToRight01_38270()
	{
		Y = 1;
		_n = (_z = Y);
		if (Y != 0)
		{
			At_3827A();
		}
		else
		{
			SmallObjectsConstructionRoutinesWallToLeft02_38274();
		}
	}

	private void SmallObjectsConstructionRoutinesWallToLeft02_38274()
	{
		Y = 2;
		_n = (_z = Y);
		if (Y != 0)
		{
			At_3827A();
		}
		else
		{
			SmallObjectsConstructionRoutinesWallToRight03_38278();
		}
	}

	private void SmallObjectsConstructionRoutinesWallToRight03_38278()
	{
		Y = 3;
		_n = (_z = Y);
		At_3827A();
	}

	private void At_3827A()
	{
		X = Read(33384 + Y);
		A = 26;
		R[0] = A;
		A = R[1840];
		A &= 15;
		A |= 32;
		_n = (_z = A);
		R[1840] = A;
		From(33421);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33421)
		{
			return;
		}
		while (true)
		{
			A = Read(33276 + X);
			C = A >= 68;
			if (A != 68)
			{
				Write(Word(14) + Y, A);
			}
			R[0]--;
			X--;
			_n = (_z = X);
			From(33436);
			At_7DF58();
			if (_to != 33436)
			{
				return;
			}
			if (A >= 176)
			{
				R[1840]++;
				Y = R[1840];
				A = R[0];
				C = A >= byte.MaxValue;
				_n = (_z = (byte)(A - 255));
				if (A == byte.MaxValue)
				{
					break;
				}
			}
		}
		Back();
	}

	private void SmallObjectsConstructionRoutinesTable08_382B2()
	{
		X = 3;
		_n = (_z = X);
		From(33462);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33462)
		{
			return;
		}
		do
		{
			A = Read(33454 + X);
			Write(Word(14) + Y, A);
			Y++;
			X--;
			A = Read(33454 + X);
			_n = (_z = A);
			From(33475);
			SetTileAndGoDown1RowIn2x2TilesUnits_7DF4A();
			if (_to != 33475)
			{
				return;
			}
			Y = A;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void SmallObjectsConstructionRoutinesFireplace04_382CF()
	{
		X = 5;
		A = R[1840];
		A &= 15;
		A |= 144;
		_n = (_z = A);
		R[1840] = A;
		do
		{
			From(33501);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33501)
			{
				return;
			}
			do
			{
				A = Read(33481 + X);
				Write(Word(14) + Y, A);
				X--;
				_n = (_z = X);
				From(33510);
				At_7DF58();
				if (_to != 33510)
				{
					return;
				}
				A &= 240;
				C = A >= 192;
			}
			while (A < 192);
			R[1840]++;
			C = X >= byte.MaxValue;
			_n = (_z = (byte)(X - 255));
		}
		while (X != byte.MaxValue);
		Back();
	}

	private void SmallObjectsConstructionRoutinesUndefinedObject2_382F5()
	{
		From(33527);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33527)
		{
			return;
		}
		do
		{
			A = 73;
			Write(Word(14) + Y, A);
			Y++;
			A = 73;
			_n = (_z = A);
			From(33537);
			SetTileAndGoDown1RowIn2x2TilesUnits_7DF4A();
			if (_to != 33537)
			{
				return;
			}
			Y = A;
			A &= 240;
			C = A >= 176;
			_n = (_z = (byte)(A - 176));
		}
		while (A < 176);
		Back();
	}

	private void ObjectsConstructionRoutinesWaterXWideYPositionA7_3830A()
	{
		A = R[1840];
		A &= 15;
		A |= 176;
		R[1840] = A;
		A = 64;
		R[0] = A;
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33568);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33568)
			{
				return;
			}
			do
			{
				A = R[0];
				_n = (_z = A);
				From(33573);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33573)
				{
					return;
				}
				X--;
			}
			while (X < 128);
			A = 146;
			_n = (_z = A);
			R[0] = A;
			From(33583);
			At_7DF4C();
			if (_to != 33583)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void ObjectsConstructionRoutinesBackgroundWall3WideXH_3833A()
	{
		A = R[1841];
		A &= 15;
		R[1841] = A;
		A = R[1840];
		A &= 15;
		A |= 64;
		R[1840] = A;
		do
		{
			X = 2;
			_n = (_z = X);
			From(33616);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33616)
			{
				return;
			}
			do
			{
				A = Read(33591 + X);
				Write(Word(14) + Y, A);
				Y++;
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			From(33628);
			At_7DF4C();
			if (_to != 33628)
			{
				return;
			}
			R[1841]--;
			_n = (_z = R[1841]);
		}
		while (_n < 128);
		Back();
	}

	private void ObjectsConstructionRoutinesBridgeWithWaterXWideY_38366()
	{
		A = 2;
		_n = (_z = A);
		At_38368();
	}

	private void At_38368()
	{
		R[0] = A;
		A = R[1840];
		A &= 15;
		A |= 160;
		R[1840] = A;
		do
		{
			X = R[0];
			A = Read(33635 + X);
			R[1] = A;
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33667);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33667)
			{
				return;
			}
			do
			{
				A = R[1];
				_n = (_z = A);
				From(33672);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33672)
				{
					return;
				}
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			From(33678);
			At_7DF4C();
			if (_to != 33678)
			{
				return;
			}
			R[0]--;
			_n = (_z = R[0]);
		}
		while (R[0] < 128);
		Back();
	}

	private void SmallObjectsConstructionRoutinesClosedDoorWithGr_383A4()
	{
		A = 0;
		_n = (_z = A);
		if (A == 0)
		{
			At_383B2();
		}
		else
		{
			SmallObjectsConstructionRoutinesOpenDoorWithGras_383A8();
		}
	}

	private void SmallObjectsConstructionRoutinesOpenDoorWithGras_383A8()
	{
		A = 1;
		_n = (_z = A);
		if (A != 0)
		{
			At_383B2();
		}
		else
		{
			SmallObjectsConstructionRoutinesOpenDoorWithLine_383AC();
		}
	}

	private void SmallObjectsConstructionRoutinesOpenDoorWithLine_383AC()
	{
		A = 2;
		_n = (_z = A);
		if (A != 0)
		{
			At_383B2();
		}
		else
		{
			SmallObjectsConstructionRoutinesOpenDoorWithBric_383B0();
		}
	}

	private void SmallObjectsConstructionRoutinesOpenDoorWithBric_383B0()
	{
		A = 3;
		_n = (_z = A);
		At_383B2();
	}

	private void At_383B2()
	{
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A |= 3;
		X = A;
		A = 3;
		_n = (_z = A);
		R[0] = A;
		From(33725);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33725)
		{
			return;
		}
		do
		{
			A = Read(33684 + X);
			_n = (_z = A);
			From(33731);
			At_7DF56();
			if (_to != 33731)
			{
				return;
			}
			X--;
			R[0]--;
			_n = (_z = R[0]);
		}
		while (R[0] < 128);
		Back();
	}

	private void At_3850C()
	{
		Push(A);
		A &= 192;
		C = false;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		Y = A;
		Y--;
		A = Pull();
		T = Read(34574 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		Back();
	}

	private void BuildAPointerWith86AndAValueFromC643_38647()
	{
		X = R[268];
		A = Read(34371 + X);
		R[12] = A;
		A = 134;
		R[13] = A;
		Y = 8;
		A = Read(Word(12) + Y);
		_n = (_z = A);
		R[269] = A;
		Back();
	}

	private void ObjectsConstructionRoutinesBaguMaybeConfusedRedL_3865B()
	{
		A = R[266];
		_n = (_z = A);
		R[1879] = A;
		Back();
	}

	private void SmallObjectsConstructionRoutinesCloudLong06_38662()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_3866A();
			return;
		}
		C = A >= R[198];
		_n = (_z = (byte)(A - R[198]));
		SmallObjectsConstructionRoutinesCloudShort07_38668();
	}

	private void SmallObjectsConstructionRoutinesCloudShort07_38668()
	{
		X = 1;
		_n = (_z = X);
		At_3866A();
	}

	private void At_3866A()
	{
		From(34412);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 34412)
		{
			A = 196;
			Write(Word(14) + Y, A);
			Y++;
			A = Read(34406 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void SmallObjectsConstructionRoutinesChurchbell0D_38678()
	{
		X = 2;
		_n = (_z = X);
		if (X != 0)
		{
			At_38685();
		}
		else
		{
			SmallObjectsConstructionRoutinesCross0A_3867C();
		}
	}

	private void SmallObjectsConstructionRoutinesCross0A_3867C()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_38685();
		}
		else
		{
			Lost(34432);
		}
	}

	private void SmallObjectsConstructionRoutinesChair05_38683()
	{
		X = 1;
		_n = (_z = X);
		At_38685();
	}

	private void At_38685()
	{
		From(34439);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 34439)
		{
			A = Read(34432 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void SmallObjectsConstructionRoutinesBench09_38693()
	{
		X = 4;
		_n = (_z = X);
		From(34455);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 34455)
		{
			do
			{
				A = Read(34446 + X);
				Write(Word(14) + Y, A);
				Y++;
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			Back();
		}
	}

	private void SmallObjectsConstructionRoutinesLockedDoorGlitch_38B8E()
	{
		A = R[266];
		_n = (_z = A);
		R[1880] = A;
		Back();
	}

	private void ObjectsConstructionRoutinesBushes1HighXWideYPosi_38B95()
	{
		A = R[1841];
		A &= 15;
		X = A;
		A = R[1840];
		A &= 15;
		A |= 160;
		_n = (_z = A);
		R[1840] = A;
		From(35751);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 35751)
		{
			return;
		}
		do
		{
			A = 69;
			_n = (_z = A);
			From(35756);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to != 35756)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void Rts_395AD()
	{
		Back();
	}

	private void At_396A8()
	{
		A = R[201];
		_n = (_z = A);
		if (A != 0)
		{
			At_7DD3D();
		}
		else
		{
			EnemyRoutines1AcheAndAcheman_7DB53();
		}
	}

	private void At_396B2()
	{
		Y = 5;
		while (true)
		{
			C = Y >= R[16];
			if (Y != R[16])
			{
				A = R[182 + Y];
				if (A != 0)
				{
					A = R[161 + Y];
					C = A >= R[(byte)(161 + X)];
					if (A == R[(byte)(161 + X)])
					{
						break;
					}
				}
			}
			Y--;
			_n = (_z = Y);
			if (Y >= 128)
			{
				Back();
				return;
			}
		}
		A = Y;
		X = A;
		_n = (_z = X);
		From(38604);
		At_7DD3D();
		if (_to == 38604)
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void At_396E0()
	{
		R[(byte)(175 + X)]++;
		_n = (_z = R[(byte)(175 + X)]);
		if (R[(byte)(175 + X)] == 0)
		{
			X = 5;
			do
			{
				A = R[(byte)(182 + X)];
				if (A != 0)
				{
					X--;
					continue;
				}
				A = R[1307 + X];
				R[2] = A;
				A &= 3;
				Y = A;
				A <<= 1;
				R[0] = A;
				A = Read(38608 + Y);
				R[(byte)(161 + X)] = A;
				A = 1;
				R[(byte)(182 + X)] = A;
				A = byte.MaxValue;
				R[(byte)(188 + X)] = A;
				A = 1;
				R[(byte)(26 + X)] = A;
				A >>= 1;
				R[(byte)(175 + X)] = A;
				A = 176;
				R[(byte)(42 + X)] = A;
				A = R[247];
				A &= 3;
				if (A == 0)
				{
					A = R[2];
				}
				A &= 1;
				Y = A;
				A = R[1836];
				C = false;
				Add(Read(38620 + Y));
				R[(byte)(78 + X)] = A;
				A = R[1834];
				Add(Read(38622 + Y));
				R[(byte)(60 + X)] = A;
				Y++;
				R[(byte)(96 + X)] = Y;
				A = Y;
				Add(R[0]);
				Y = A;
				A = Read(38611 + Y);
				_n = (_z = A);
				R[(byte)(113 + X)] = A;
				From(38717);
				At_3976B();
				if (_to == 38717)
				{
					X = R[16];
					_n = (_z = X);
					Back();
				}
				return;
			}
			while (X < 128);
			X = R[16];
			_n = (_z = X);
		}
		Back();
	}

	private void At_39743()
	{
		From(38725);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to == 38725)
		{
			R[0] = Y;
			A = R[(byte)(161 + X)];
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(R[0]);
			Y = A;
			A = Read(38554 + Y);
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			At_3976B();
		}
	}

	private void At_39756()
	{
		A = R[(byte)(42 + X)];
		C = true;
		Sub(8);
		_n = (_z = A);
		R[(byte)(42 + X)] = A;
		At_3975D();
	}

	private void At_3975D()
	{
		A = 128;
		R[(byte)(175 + X)] = A;
		Y = R[(byte)(96 + X)];
		A = R[(byte)(78 + X)];
		C = false;
		Add(Read(38720 + Y));
		_n = (_z = A);
		R[(byte)(78 + X)] = A;
		At_3976B();
	}

	private void At_3976B()
	{
		A = 0;
		R[1445 + X] = A;
		R[1463 + X] = A;
		R[1451 + X] = A;
		A = 16;
		R[1457 + X] = A;
		A = 144;
		_n = (_z = A);
		R[1469 + X] = A;
		Back();
	}

	private void At_39783()
	{
		A = R[18];
		A &= 128;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[18];
			A &= 24;
			R[(byte)(129 + X)] = A;
			A = 0;
			_n = (_z = A);
		}
		R[(byte)(175 + X)] = A;
		At_39793();
	}

	private void At_39793()
	{
		From(38805);
		At_39A9B();
		if (_to != 38805)
		{
			return;
		}
		From(38808);
		At_39A8D();
		if (_to != 38808)
		{
			return;
		}
		A = R[18];
		A &= 63;
		_n = (_z = A);
		if (A == 0)
		{
			From(38817);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 38817)
			{
				return;
			}
		}
		A = 0;
		_n = (_z = A);
		R[(byte)(175 + X)] = A;
		At_399B9();
	}

	private void At_397A9()
	{
		From(38827);
		At_39A9B();
		if (_to != 38827)
		{
			return;
		}
		From(38830);
		At_39A8D();
		if (_to != 38830)
		{
			return;
		}
		A = R[201];
		_n = (_z = A);
		if (A == 0)
		{
			From(38837);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 38837)
			{
				return;
			}
			A = R[1445 + X];
			_n = (_z = A);
			if (A == 0)
			{
				A = R[15];
				Add(32);
				C = A >= 64;
				_n = (_z = (byte)(A - 64));
				if (A < 64)
				{
					A = R[167];
					A = R[1145];
					_n = (_z = A);
					if (A == 0)
					{
						R[1163] = X;
						At_39A33();
						return;
					}
				}
			}
		}
		Back();
	}

	private void At_397D4()
	{
		From(38870);
		At_39A9B();
		if (_to != 38870)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			if (A < 128)
			{
				At_3983C();
				return;
			}
			C = A >= 128;
			_n = (_z = (byte)(A - 128));
			if (A == 128)
			{
				From(38883);
				At_39A90();
				if (_to != 38883)
				{
					return;
				}
				A = R[201];
				A |= R[1469 + X];
				_n = (_z = A);
				if (A == 0)
				{
					A = R[204];
					Sub(R[205]);
					Add(96);
					C = A >= 192;
					_n = (_z = (byte)(A - 192));
					if (A < 192)
					{
						From(38903);
						At_7EA32();
						if (_to == 38903)
						{
							From(38906);
							At_3989F();
							if (_to == 38906)
							{
								Y = R[(byte)(96 + X)];
								A = R[(byte)(78 + X)];
								C = true;
								Sub(Read(38720 + Y));
								_n = (_z = A);
								R[(byte)(78 + X)] = A;
								RelatedToWomanOpeningDoor_39946();
							}
						}
						return;
					}
				}
			}
			else
			{
				R[(byte)(175 + X)]++;
				C = A >= 144;
				if (A >= 144)
				{
					A = R[(byte)(175 + X)];
					Push(A);
					A = 1;
					_n = (_z = A);
					R[(byte)(175 + X)] = A;
					From(38935);
					At_39A8A();
					if (_to != 38935)
					{
						return;
					}
					A = Pull();
					R[(byte)(175 + X)] = A;
				}
				A = R[(byte)(175 + X)];
				C = A >= 144;
				_n = (_z = (byte)(A - 144));
				if (A == 144)
				{
					At_3994A();
					return;
				}
				C = A >= 160;
				_n = (_z = (byte)(A - 160));
				if (A == 160)
				{
					RelatedToWomanOpeningDoor_39946();
					return;
				}
				C = A >= 176;
				_n = (_z = (byte)(A - 176));
				if (A == 176)
				{
					A = 0;
					R[(byte)(175 + X)] = A;
					A = 144;
					_n = (_z = A);
					R[1469 + X] = A;
					At_3994E();
					return;
				}
			}
			Back();
		}
		else
		{
			A = R[(byte)(42 + X)];
			C = A >= 176;
			_n = (_z = (byte)(A - 176));
			if (A >= 176)
			{
				At_39851();
				return;
			}
			A = R[18];
			_n = (_z = A);
			At_39847();
		}
	}

	private void At_3983C()
	{
		At_39878();
	}

	private void At_39847()
	{
		A &= 15;
		_n = (_z = A);
		if (A != 0)
		{
			At_39851();
			return;
		}
		A = R[(byte)(42 + X)];
		Add(4);
		_n = (_z = A);
		R[(byte)(42 + X)] = A;
		At_39851();
	}

	private void At_39851()
	{
		A = R[1469 + X];
		_n = (_z = A);
		if (A != 0)
		{
			C = A >= 64;
			_n = (_z = (byte)(A - 64));
			if (A >= 64)
			{
				At_39870();
				return;
			}
			A = R[(byte)(113 + X)];
			Push(A);
			A = 0;
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			From(39011);
			At_39870();
			if (_to == 39011)
			{
				A = Pull();
				_n = (_z = A);
				R[(byte)(113 + X)] = A;
				Back();
			}
		}
		else
		{
			From(39018);
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			if (_to == 39018)
			{
				A = 224;
				_n = (_z = A);
				R[1469 + X] = A;
				At_39870();
			}
		}
	}

	private void At_39870()
	{
		A = R[1463 + X];
		_n = (_z = A);
		if (A != 0)
		{
			At_3983C();
			return;
		}
		From(39346);
		At_39A9B();
		if (_to != 39346)
		{
			return;
		}
		From(39349);
		At_39A8A();
		if (_to == 39349)
		{
			From(39352);
			At_39A68();
			if (_to == 39352)
			{
				At_399B9();
			}
		}
	}

	private void At_39878()
	{
		From(39034);
		At_39A9B();
		if (_to != 39034)
		{
			return;
		}
		From(39037);
		At_399B9();
		if (_to != 39037)
		{
			return;
		}
		From(39040);
		At_39A8A();
		if (_to != 39040)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			From(39047);
			At_39A68();
			if (_to != 39047)
			{
				return;
			}
			A = R[(byte)(161 + X)];
			C = A >= 10;
			_n = (_z = (byte)(A - 10));
			if (A < 10)
			{
				At_398BB();
				return;
			}
			C = A >= 25;
			_n = (_z = (byte)(A - 25));
			if (A >= 25)
			{
				C = A >= 33;
				_n = (_z = (byte)(A - 33));
				if (A < 33)
				{
					At_398BB();
					return;
				}
			}
			From(39064);
			At_7EA32();
			if (_to == 39064)
			{
				A = R[217];
				C = A >= 139;
				_n = (_z = (byte)(A - 139));
				if (A != 139)
				{
					At_398BB();
				}
				else
				{
					At_3989F();
				}
			}
			return;
		}
		R[(byte)(175 + X)]++;
		C = A >= 16;
		_n = (_z = (byte)(A - 16));
		if (A == 16)
		{
			RelatedToWomanOpeningDoor_39946();
			return;
		}
		C = A >= 32;
		_n = (_z = (byte)(A - 32));
		if (A == 32)
		{
			At_3994A();
			return;
		}
		C = A >= 64;
		_n = (_z = (byte)(A - 64));
		if (A == 64)
		{
			From(39122);
			At_398F9();
			if (_to == 39122)
			{
				A = 84;
				_n = (_z = A);
				Write(Word(0) + Y, A);
				Back();
			}
			return;
		}
		C = A >= 112;
		_n = (_z = (byte)(A - 112));
		if (A == 112)
		{
			RelatedToWomanOpeningDoor_39946();
			return;
		}
		C = A >= 126;
		_n = (_z = (byte)(A - 126));
		if (A == 126)
		{
			From(39141);
			At_3994E();
			if (_to != 39141)
			{
				return;
			}
			A = R[(byte)(161 + X)];
			C = A >= 23;
			_n = (_z = (byte)(A - 23));
			if (A >= 23)
			{
				From(39150);
				At_3975D();
				if (_to != 39150)
				{
					return;
				}
				A = byte.MaxValue;
				_n = (_z = A);
				R[1469 + X] = A;
				if (_z != 0)
				{
					At_398F9();
					return;
				}
			}
			From(39160);
			At_7DD3D();
			if (_to == 39160)
			{
				At_398F9();
			}
			return;
		}
		C = A >= 32;
		_n = (_z = (byte)(A - 32));
		if (A >= 32)
		{
			C = A >= 64;
			_n = (_z = (byte)(A - 64));
			if (A < 64)
			{
				A &= 15;
				C = A >= 7;
				_n = (_z = (byte)(A - 7));
				if (A == 7)
				{
					A = R[(byte)(42 + X)];
					Sub(4);
					_n = (_z = A);
					R[(byte)(42 + X)] = A;
				}
				At_39A68();
				return;
			}
		}
		Back();
	}

	private void At_3989F()
	{
		R[(byte)(175 + X)]++;
		A = R[220];
		R[1421 + X] = A;
		A = R[221];
		R[1427 + X] = A;
		Y = R[(byte)(96 + X)];
		A = R[(byte)(78 + X)];
		C = false;
		Add(Read(38784 + Y));
		R[1433 + X] = A;
		A = R[(byte)(60 + X)];
		_n = (_z = A);
		R[1439 + X] = A;
		At_398BB();
	}

	private void At_398BB()
	{
		Back();
	}

	private void At_398F9()
	{
		A = R[1421 + X];
		R[0] = A;
		A = R[1427 + X];
		R[1] = A;
		Y = 176;
		A = 83;
		_n = (_z = A);
		Write(Word(0) + Y, A);
		Back();
	}

	private void RelatedToWomanOpeningDoor_39946()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_39950();
		}
		else
		{
			At_3994A();
		}
	}

	private void At_3994A()
	{
		X = 6;
		_n = (_z = X);
		if (X != 0)
		{
			At_39950();
		}
		else
		{
			At_3994E();
		}
	}

	private void At_3994E()
	{
		X = 12;
		_n = (_z = X);
		At_39950();
	}

	private void At_39950()
	{
		A = R[201];
		A &= 12;
		if (A == 12)
		{
			X = 12;
		}
		A = 5;
		R[0] = A;
		Y = R[769];
		do
		{
			A = Read(39202 + X);
			R[773 + Y] = A;
			A = Read(39220 + X);
			R[782 + Y] = A;
			X++;
			Y++;
			R[0]--;
		}
		while (R[0] < 128);
		X = R[16];
		Y = R[769];
		A = R[1433 + X];
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(128);
		R[771 + Y] = A;
		AddOnly(1);
		R[780 + Y] = A;
		A = R[1439 + X];
		A &= 1;
		A <<= 1;
		A <<= 1;
		A |= 34;
		R[770 + Y] = A;
		R[779 + Y] = A;
		A = 134;
		R[772 + Y] = A;
		R[781 + Y] = A;
		A = byte.MaxValue;
		R[788 + Y] = A;
		A = Y;
		C = false;
		Add(18);
		R[769] = A;
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void At_399B9()
	{
		A = R[201];
		A |= R[1868];
		_n = (_z = A);
		if (A != 0)
		{
			At_39A1C();
			return;
		}
		A = R[(byte)(161 + X)];
		C = A >= 10;
		_n = (_z = (byte)(A - 10));
		if (A != 10)
		{
			A = R[1145];
			_n = (_z = A);
			if (A != 0)
			{
				At_39A1C();
				return;
			}
		}
		From(39373);
		At_7E4D9();
		if (_to != 39373)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 16;
		_n = (_z = A);
		if (A == 0)
		{
			At_39A1C();
			return;
		}
		R[1163] = X;
		A = R[1846];
		if (A == 22)
		{
			A = R[(byte)(175 + X)];
			C = A >= 64;
			_n = (_z = (byte)(A - 64));
			if (A < 64)
			{
				At_39A1C();
				return;
			}
			A = R[(byte)(161 + X)];
			_n = (_z = A);
			At_399E6();
			return;
		}
		A = R[1469 + X];
		C = A >= 101;
		if (A >= 101)
		{
			C = A >= 172;
			_n = (_z = (byte)(A - 172));
			if (A < 172)
			{
				At_39A4F();
				return;
			}
		}
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			At_39A4F();
			return;
		}
		A = R[245];
		A &= 64;
		_n = (_z = A);
		if (A == 0)
		{
			At_39A4F();
		}
		else
		{
			At_39A33();
		}
	}

	private void At_399E6()
	{
		C = A >= 23;
		_n = (_z = (byte)(A - 23));
		if (A < 23)
		{
			At_39A1C();
			return;
		}
		From(39404);
		At_398F9();
		if (_to == 39404)
		{
			Y = 4;
			R[1868] = Y;
			R[222] = Y;
			R[1475 + X]++;
			A = 11;
			R[1846] = A;
			R[1883]--;
			R[1165]++;
			A = 0;
			_n = (_z = A);
			At_39A04();
		}
	}

	private void At_39A04()
	{
		R[1830] = A;
		X = 5;
		do
		{
			A = R[(byte)(182 + X)];
			if (A != 0)
			{
				Y = R[(byte)(188 + X)];
				if (Y < 128)
				{
					A = Read(Word(214) + Y);
					A |= 128;
					Write(Word(214) + Y, A);
				}
			}
			X--;
		}
		while (X < 128);
		X = R[16];
		_n = (_z = X);
		At_39A1C();
	}

	private void At_39A1C()
	{
		Back();
	}

	private void At_39A33()
	{
		A = 2;
		R[1868] = A;
		R[222] = A;
		R[1475 + X]++;
		A = 0;
		R[1024] = A;
		A = 3;
		_n = (_z = A);
		R[128] = A;
		At_39A46();
	}

	private void At_39A46()
	{
		A = R[41];
		A &= 240;
		R[41] = A;
		R[1445 + X]++;
		_n = (_z = R[1445 + X]);
		At_39A4F();
	}

	private void At_39A4F()
	{
		Back();
	}

	private void At_39A50()
	{
		A = byte.MaxValue;
		R[1469 + X] = A;
		A = 2;
		R[1463 + X] = A;
		Y = R[1451 + X];
		if (Y >= 128)
		{
			A >>= 1;
		}
		C = A >= R[(byte)(96 + X)];
		_n = (_z = (byte)(A - R[(byte)(96 + X)]));
		if (A != R[(byte)(96 + X)])
		{
			From(39526);
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			if (_to != 39526)
			{
				return;
			}
		}
		Back();
	}

	private void At_39A68()
	{
		From(39530);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39530)
		{
			return;
		}
		R[1457 + X]++;
		A = R[1457 + X];
		A &= 15;
		_n = (_z = A);
		if (A == 0)
		{
			A = 1;
			Y = R[(byte)(113 + X)];
			_n = (_z = Y);
			if (Y != 0)
			{
				if (Y >= 128)
				{
					C = (A & 0x80) != 0;
					A <<= 1;
					R[1451 + X]--;
					R[1451 + X]--;
				}
				R[1451 + X]++;
				_n = (_z = R[1451 + X]);
				R[(byte)(96 + X)] = A;
			}
		}
		Back();
	}

	private void At_39A8A()
	{
		From(39564);
		At_7DE6C();
		if (_to == 39564)
		{
			At_39A8D();
		}
	}

	private void At_39A8D()
	{
		From(39567);
		Display_7EF11();
		if (_to == 39567)
		{
			At_39A90();
		}
	}

	private void At_39A90()
	{
		A = R[1469 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_39A98();
			return;
		}
		R[1469 + X]--;
		_n = (_z = R[1469 + X]);
		At_39A98();
	}

	private void At_39A98()
	{
		Back();
	}

	private void At_39A9B()
	{
		A = R[1475 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_39A98();
			return;
		}
		A = R[(byte)(96 + X)];
		_n = (_z = A);
		Push(A);
		From(39589);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 39589)
		{
			return;
		}
		A = Read(39577 + Y);
		R[159] = A;
		A = Pull();
		Y = R[(byte)(161 + X)];
		C = Y >= 19;
		if (Y >= 19)
		{
			C = Y >= 25;
			if (Y < 25)
			{
				R[(byte)(96 + X)] = A;
			}
		}
		A = Pull();
		A = Pull();
		_n = (_z = A);
		Display_7EF11();
	}

	private void At_39ABD()
	{
		A = 0;
		_n = (_z = A);
		R[1469 + X] = A;
		From(39620);
		At_399B9();
		if (_to == 39620)
		{
			At_7DE6C();
		}
	}

	private void EnemyRoutines1WiseMan_39AC8()
	{
		A = R[1182];
		_n = (_z = A);
		if (A == 0)
		{
			EnemyRoutines1ManyNPC_39AE8();
			return;
		}
		R[1182]--;
		A = 0;
		R[1475 + X] = A;
		R[0]--;
		R[0]--;
		R[0]--;
		R[0]--;
		A = 1;
		R[3] = A;
		Y = R[(byte)(145 + X)];
		X = 76;
		_n = (_z = X);
		At_39B3F();
	}

	private void EnemyRoutines1ManyNPC_39AE8()
	{
		A = R[(byte)(113 + X)];
		R[9] = A;
		A = R[(byte)(175 + X)];
		Push(A);
		A = R[1475 + X];
		R[5] = A;
		Y = R[(byte)(161 + X)];
		A = Read(28153 + Y);
		R[3] = A;
		A = Read(28117 + Y);
		Y = R[(byte)(145 + X)];
		R[15] = Y;
		X = A;
		A = Pull();
		C = (R[3] & 0x80) != 0;
		R[3] = (byte)(R[3] << 1);
		if (!C || !C)
		{
			C = A >= 64;
			if (A >= 64)
			{
				goto IL_02e8;
			}
			R[5] = (byte)(R[5] << 1);
			if (R[5] == 0)
			{
				if (A != 0)
				{
					C = A >= 64;
					if (A >= 64 && A >= 64)
					{
						goto IL_02e8;
					}
					if (A < 32)
					{
						goto IL_025b;
					}
				}
				A = R[9];
				if (A != 0)
				{
					if (A >= 128)
					{
						A ^= byte.MaxValue;
						C = false;
						Add(1);
					}
					Y = A;
					A = 8;
					if (Y < 16)
					{
						A <<= 1;
					}
					A &= R[18];
					if (A == 0)
					{
						goto IL_025b;
					}
				}
			}
		}
		goto IL_0297;
		IL_0297:
		C = (R[3] & 1) != 0;
		R[3] = (byte)(R[3] >> 1);
		Y = R[15];
		_n = (_z = Y);
		At_39B3F();
		return;
		IL_02e8:
		X = R[16];
		_n = (_z = X);
		Back();
		return;
		IL_025b:
		X++;
		X++;
		X++;
		X++;
		goto IL_0297;
	}

	private void At_39B3F()
	{
		From(39745);
		At_7F1F4();
		if (_to == 39745)
		{
			At_7F0D7();
		}
	}

	private void At_39B86()
	{
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		X = A;
		X--;
		A = R[1840];
		A &= 240;
		C = A >= 240;
		if (A == 240)
		{
			A = X;
			C = false;
			Add(15);
			X = A;
		}
		A = X;
		_n = (_z = A);
		From(39838);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_39BCB()
	{
		A = R[1840];
		A &= 240;
		C = A >= 240;
		if (A == 240)
		{
			A = X;
			C = false;
			Add(16);
			X = A;
		}
		A = X;
		_n = (_z = A);
		From(39900);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void SmallObjectsConstructionRoutinesSign06_39C11()
	{
		A = R[1840];
		A &= 15;
		A |= 144;
		_n = (_z = A);
		R[1840] = A;
		From(39965);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 39965)
		{
			A = 227;
			_n = (_z = A);
			From(39970);
			At_7DF56();
			if (_to == 39970)
			{
				A = 228;
				_n = (_z = A);
				Write(Word(14) + Y, A);
				Back();
			}
		}
	}

	private void SmallObjectsConstructionRoutinesFountain05_39C32()
	{
		X = 9;
		A = R[1840];
		A &= 15;
		A |= 144;
		_n = (_z = A);
		R[1840] = A;
		From(40000);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 40000)
		{
			return;
		}
		while (true)
		{
			A = Read(39976 + X);
			_n = (_z = A);
			From(40006);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to != 40006)
			{
				return;
			}
			X--;
			_n = (_z = X);
			if (X >= 128)
			{
				break;
			}
			C = X >= 4;
			_n = (_z = (byte)(X - 4));
			if (X == 4)
			{
				From(40016);
				At_7DF4C();
				if (_to != 40016)
				{
					return;
				}
				Y = A;
			}
		}
		Back();
	}

	private void SmallObjectsConstructionRoutinesChimney2Wide1Hig_39C5C()
	{
		X = 1;
		_n = (_z = X);
		From(40032);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 40032)
		{
			A = Read(40026 + X);
			_n = (_z = A);
			From(40038);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to == 40038)
			{
				A = Read(40026 + X);
				_n = (_z = A);
				Write(Word(14) + Y, A);
				Back();
			}
		}
	}

	private void ObjectsConstructionRoutinesColumnXHigh1WideEx_39C6D()
	{
		A = R[1841];
		A &= 15;
		X = A;
		Y = R[1840];
		_n = (_z = Y);
		From(40056);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 40056)
		{
			return;
		}
		A = 148;
		_z = A;
		Write(Word(14) + Y, A);
		if (_z == 0)
		{
			goto IL_00ae;
		}
		goto IL_00d4;
		IL_00d4:
		A = Y;
		C = false;
		Add(16);
		Y = A;
		X--;
		_n = (_z = X);
		if (X >= 128)
		{
			Back();
			return;
		}
		goto IL_00ae;
		IL_00ae:
		A = 147;
		Write(Word(14) + Y, A);
		goto IL_00d4;
	}

	private void ObjectsConstructionRoutinesSquareBrickWall1HighX_39C8C()
	{
		A = R[1841];
		A &= 15;
		X = A;
		Y = R[1840];
		_n = (_z = Y);
		From(40087);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 40087)
		{
			return;
		}
		do
		{
			A = 152;
			_n = (_z = A);
			From(40092);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to != 40092)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void SmallObjectsConstructionRoutinesGravestone07_39CA1()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_39CAE();
		}
		else
		{
			SmallObjectsConstructionRoutinesTombDecorationLe_39CA5();
		}
	}

	private void SmallObjectsConstructionRoutinesTombDecorationLe_39CA5()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_39CAE();
			return;
		}
		R[(byte)(150 + X)] = A;
		Lost(40107);
	}

	private void SmallObjectsConstructionRoutinesTombDecorationRi_39CAC()
	{
		X = 2;
		_n = (_z = X);
		At_39CAE();
	}

	private void At_39CAE()
	{
		A = R[1840];
		A &= 15;
		A |= 144;
		R[1840] = A;
		Y = A;
		_n = (_z = Y);
		From(40123);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 40123)
		{
			A = Read(40105 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void At_3B082()
	{
		A = R[1316];
		C = A >= 12;
		_n = (_z = (byte)(A - 12));
		if (A != 12)
		{
			Y = 240;
			do
			{
				Y--;
			}
			while (Y != 0);
			do
			{
				T = Screen.AfterCounters();
				V = (T & 0x40) != 0;
			}
			while (!V);
			A = R[255];
			A |= R[1862];
			R[255] = A;
			X = R[253];
			Y = 16;
			do
			{
				Y--;
			}
			while (Y != 0);
			Write(8192, A);
			Write(8197, X);
			Write(8197, Y);
			A = R[1316];
			_n = (_z = A);
		}
		From(45232);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void DialogRoutinesPlaySoundR0_3B0CB()
	{
		A = 8;
		_n = (_z = A);
		R[238] = A;
		DialogRoutinesAdvanceToNextRoutineInThisTableR2D_3B621();
	}

	private void DialogRoutinesLoadTilesToDrawTheDialogBoxLinesAn_3B0D2()
	{
		A = R[1317];
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read((Read(45272) | (Read(45273) << 8)) + Y);
		R[2] = A;
		A = Read((Read(45277) | (Read(45278) << 8)) + Y);
		R[3] = A;
		A = Read((Read(45282) | (Read(45283) << 8)) + Y);
		R[4] = A;
		A = Read((Read(45287) | (Read(45288) << 8)) + Y);
		R[5] = A;
		Y = 13;
		do
		{
			A = Read(Word(2) + Y);
			R[1342 + Y] = A;
			A = Read(Word(4) + Y);
			R[1356 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		From(45308);
		PaletteModificationRoutine_3B10B();
		if (_to == 45308)
		{
			R[1317]++;
			A = R[1317];
			T = Read(45316);
			C = A >= T;
			_n = (_z = (byte)(A - T));
			if (!C)
			{
				At_3B10A();
			}
			else
			{
				DialogRoutinesAdvanceToNextRoutineInThisTableR2_3B107();
			}
		}
	}

	private void DialogRoutinesAdvanceToNextRoutineInThisTableR2_3B107()
	{
		R[1316]++;
		_n = (_z = R[1316]);
		At_3B10A();
	}

	private void At_3B10A()
	{
		Back();
	}

	private void PaletteModificationRoutine_3B10B()
	{
		From(45325);
		DrawTilesFor2Rows_3B2F2();
		if (_to != 45325)
		{
			return;
		}
		do
		{
			From(45328);
			At_3B15F();
			if (_to != 45328)
			{
				return;
			}
			A &= 254;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(200);
			_n = (_z = A);
			From(45337);
			At_3B304();
			if (_to != 45337)
			{
				return;
			}
			A = 15;
			_n = (_z = A);
			R[5] = A;
			From(45344);
			CheckIfScrollingOffsetBits4To7IsEven_3B317();
			if (_to != 45344)
			{
				return;
			}
			if (_z != 0)
			{
				A = R[4];
				if (A != 0)
				{
					goto IL_019d;
				}
				A = 63;
				R[5] = A;
				A = 243;
				if (A != 0)
				{
					goto IL_018f;
				}
			}
			A = R[4];
			if (A == 3)
			{
				A = 207;
				R[5] = A;
				A = 252;
				goto IL_018f;
			}
			goto IL_019d;
			IL_018f:
			R[6] = A;
			goto IL_019d;
			IL_019d:
			A = R[2];
			C = (A & 1) != 0;
			A >>= 1;
			A = R[5];
			if (!C)
			{
				A = R[6];
			}
			A &= R[1318 + X];
			_n = (_z = A);
			R[1318 + X] = A;
			From(45390);
			At_3B335();
			if (_to != 45390)
			{
				return;
			}
		}
		while (!C);
		EndPPUMacro_3B151();
	}

	private void EndPPUMacro_3B151()
	{
		A = byte.MaxValue;
		R[867 + Y] = A;
		R[866] = Y;
		A = 1;
		_n = (_z = A);
		R[1829] = A;
		Back();
	}

	private void At_3B15F()
	{
		A = R[1];
		C = false;
		Add(120);
		_n = (_z = A);
		Push(Flags);
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		R[3] = A;
		Flags = Pull();
		A = R[0];
		AddOnly(0);
		A &= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		AddOnly(35);
		R[867 + Y] = A;
		A = R[1317];
		C = false;
		Add(1);
		_n = (_z = A);
		R[2] = A;
		Back();
	}

	private void DialogRoutinesDecreaseTheLineCountWhenErasingThe_3B183()
	{
		R[1317]--;
		_n = (_z = R[1317]);
		if (R[1317] >= 128)
		{
			DialogRoutinesAdvanceToNextRoutineInThisTableR2_3B107();
			return;
		}
		A = R[1836];
		C = false;
		Add(120);
		X = A;
		A = R[1834];
		Add(0);
		_n = (_z = A);
		From(45465);
		SetRAMAddressAccordingToScreenNumber_3B3E5();
		if (_to != 45465)
		{
			return;
		}
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		Y = A;
		A = R[1317];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(16);
		_n = (_z = A);
		From(45483);
		At_3B32A();
		if (_to != 45483)
		{
			return;
		}
		X = 0;
		do
		{
			A = Read(Word(14) + Y);
			R[1370 + X] = A;
			Y++;
			A = Y;
			A &= 15;
			if (A == 0)
			{
				A = 208;
				_n = (_z = A);
				C = false;
				From(45502);
				At_3B32A();
				if (_to != 45502)
				{
					return;
				}
				A = Y;
				C = true;
				Sub(16);
				Y = A;
			}
			X++;
		}
		while (X < 7);
		A = 0;
		R[0] = A;
		R[1] = A;
		do
		{
			X = R[0];
			A = R[1370 + X];
			A &= 192;
			C = (A & 0x80) != 0;
			A <<= 1;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			_n = (_z = Y);
			From(45533);
			Set0E0FPointerAccordingToObjectGroup_7DFE4();
			if (_to != 45533)
			{
				return;
			}
			A = R[1370 + X];
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			X = R[1];
			_n = (_z = X);
			From(45544);
			At_7C258();
			if (_to != 45544)
			{
				return;
			}
			Y++;
			_n = (_z = Y);
			From(45548);
			At_7C258();
			if (_to != 45548)
			{
				return;
			}
			R[1] = X;
			R[0]++;
			C = X >= 14;
			_n = (_z = (byte)(X - 14));
		}
		while (X < 14);
		From(45559);
		DrawTilesFor2Rows_3B2F2();
		if (_to != 45559)
		{
			return;
		}
		do
		{
			From(45562);
			At_3B15F();
			if (_to != 45562)
			{
				return;
			}
			A >>= 1;
			C = false;
			AddOnly(1);
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(192);
			_n = (_z = A);
			From(45574);
			At_3B304();
			if (_to != 45574)
			{
				return;
			}
			From(45577);
			CheckIfScrollingOffsetBits4To7IsEven_3B317();
			if (_to != 45577)
			{
				return;
			}
			A = 240;
			R[6] = A;
			A = R[1836];
			C = false;
			Add(120);
			A &= 240;
			R[7] = A;
			A &= 224;
			if (A != R[7])
			{
				A = R[4];
				if (A != 0)
				{
					goto IL_06ee;
				}
				A = 243;
				if (A != 0)
				{
					goto IL_06e0;
				}
			}
			A = R[4];
			if (A == 3)
			{
				A = 252;
				goto IL_06e0;
			}
			goto IL_06ee;
			IL_06e0:
			R[6] = A;
			goto IL_06ee;
			IL_06ee:
			C = X >= 4;
			if (X >= 4)
			{
				A = R[2];
				C = (A & 1) != 0;
				A >>= 1;
				A = R[6];
				if (C)
				{
					goto IL_0758;
				}
			}
			A = byte.MaxValue;
			goto IL_0758;
			IL_0758:
			A &= R[1318 + X];
			_n = (_z = A);
			From(45634);
			At_3B335();
			if (_to != 45634)
			{
				return;
			}
		}
		while (!C);
		EndPPUMacro_3B151();
	}

	private void At_3B24B()
	{
		Y = R[866];
		A = 192;
		R[7] = A;
		A = 2;
		R[8] = A;
		X = 0;
		do
		{
			A = R[1836];
			C = false;
			Add(120);
			A &= 240;
			R[1] = A;
			A = R[1834];
			AddOnly(0);
			R[0] = A;
			A = R[1];
			A ^= byte.MaxValue;
			C = false;
			AddOnly(1);
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			if (A == 0 || A >= 7)
			{
				A = 7;
			}
			R[6] = A;
			A = 7;
			R[3] = A;
			while (true)
			{
				A = R[1317];
				A <<= 1;
				A <<= 1;
				A <<= 1;
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				R[4] = (byte)((uint)(R[4] << 1) | (C ? 1u : 0u));
				C = (A & 0x80) != 0;
				A <<= 1;
				R[4] = (byte)((uint)(R[4] << 1) | (C ? 1u : 0u));
				C = false;
				Add(R[7]);
				R[5] = A;
				A = R[4];
				AddOnly(0);
				A &= 3;
				R[4] = A;
				A = R[1];
				A >>= 1;
				A >>= 1;
				C = (A & 1) != 0;
				A >>= 1;
				AddOnly(R[5]);
				R[868 + Y] = A;
				A = R[0];
				A &= 1;
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				Add(32);
				AddOnly(R[4]);
				R[867 + Y] = A;
				A = R[6];
				A <<= 1;
				R[869 + Y] = A;
				Y++;
				Y++;
				Y++;
				while (true)
				{
					A = R[1342 + X];
					R[867 + Y] = A;
					X++;
					A = R[1342 + X];
					R[868 + Y] = A;
					X++;
					A = R[1];
					C = false;
					Add(16);
					R[1] = A;
					if (C)
					{
						R[0]++;
					}
					Y++;
					Y++;
					R[3]--;
					if (R[3] == 0)
					{
						break;
					}
					R[6]--;
					if (R[6] != 0)
					{
						continue;
					}
					goto IL_04f0;
				}
				break;
				IL_04f0:
				A = R[3];
				R[6] = A;
			}
			A = 224;
			R[7] = A;
			R[8]--;
			_n = (_z = R[8]);
		}
		while (R[8] != 0);
		Back();
	}

	private void DrawTilesFor2Rows_3B2F2()
	{
		From(45812);
		At_3B24B();
		if (_to == 45812)
		{
			A = R[1834];
			R[0] = A;
			A = R[1836];
			R[1] = A;
			A = 0;
			_n = (_z = A);
			R[4] = A;
			Back();
		}
	}

	private void At_3B304()
	{
		AddOnly(R[3]);
		R[868 + Y] = A;
		A = 1;
		R[869 + Y] = A;
		A = R[2];
		A &= 254;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(R[4]);
		X = A;
		_n = (_z = X);
		Back();
	}

	private void CheckIfScrollingOffsetBits4To7IsEven_3B317()
	{
		A = 240;
		R[6] = A;
		A = R[1836];
		C = false;
		Add(120);
		A &= 240;
		R[7] = A;
		A &= 224;
		C = A >= R[7];
		_n = (_z = (byte)(A - R[7]));
		Back();
	}

	private void At_3B32A()
	{
		Add(R[14]);
		R[14] = A;
		A = R[15];
		Add(0);
		_n = (_z = A);
		R[15] = A;
		Back();
	}

	private void At_3B335()
	{
		R[870 + Y] = A;
		Y++;
		Y++;
		Y++;
		Y++;
		A = R[1];
		C = false;
		Add(32);
		R[1] = A;
		A = R[0];
		Add(0);
		R[0] = A;
		R[4]++;
		A = R[4];
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		Back();
	}

	private void DialogRoutinesSavePaletteMappingsToMemoryR4_3B350()
	{
		A = R[1836];
		C = false;
		Add(120);
		X = A;
		A = R[1834];
		Add(0);
		_n = (_z = A);
		From(45918);
		SetRAMAddressAccordingToScreenNumber_3B3E5();
		if (_to != 45918)
		{
			return;
		}
		A = X;
		A &= 224;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Y = A;
		X = 0;
		A = 4;
		R[0] = A;
		do
		{
			A = 0;
			R[1] = A;
			do
			{
				A = 12;
				_n = (_z = A);
				R[2] = A;
				do
				{
					From(45943);
					At_3B3B9();
					if (_to != 45943)
					{
						return;
					}
					A = Y;
					C = false;
					Add(16);
					Y = A;
					A <<= 1;
					A <<= 1;
					A <<= 1;
					C = (A & 0x80) != 0;
					A <<= 1;
					if (!C)
					{
						X++;
						X++;
						X++;
						X++;
					}
					R[2]--;
					_n = (_z = R[2]);
				}
				while (R[2] != 0);
				A = Y;
				C = true;
				SubOnly(191);
				Y = A;
				A &= 15;
				if (A == 0)
				{
					A = R[14];
					C = false;
					Add(208);
					R[14] = A;
					if (C)
					{
						R[15]++;
					}
					A = Y;
					C = true;
					SubOnly(16);
					Y = A;
				}
				A = X;
				C = true;
				Sub(24);
				X = A;
				A = R[1];
				A ^= 128;
				_z = A;
				R[1] = A;
			}
			while (_z != 0);
			X++;
			R[0]--;
			_n = (_z = R[0]);
		}
		while (R[0] != 0);
		DialogRoutinesAdvanceToNextRoutineInThisTableR2_3B107();
	}

	private void At_3B3B9()
	{
		A = Y;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A = Read(Word(14) + Y);
		A &= 192;
		if (!C)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			_n = R[1];
			_z = (byte)(R[1] & A);
			V = (R[1] & 0x40) != 0;
			if (_n < 128)
			{
				goto IL_023f;
			}
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
		}
		else
		{
			_n = R[1];
			V = (R[1] & 0x40) != 0;
			if (_n < 128)
			{
				A >>= 1;
				C = (A & 1) != 0;
				A >>= 1;
			}
		}
		A |= R[1318 + X];
		_n = (_z = A);
		goto IL_023f;
		IL_023f:
		R[1318 + X] = A;
		Back();
	}

	private void SetRAMAddressAccordingToScreenNumber_3B3E5()
	{
		A &= 3;
		Y = A;
		A = Read(46045 + Y);
		R[14] = A;
		A = Read(46049 + Y);
		_n = (_z = A);
		R[15] = A;
		Back();
	}

	private void DialogRoutinesSetTextPointerAccordingToTownfolkT_3B480()
	{
		A = 0;
		R[5] = A;
		R[1164] = A;
		X = R[1163];
		A = R[(byte)(161 + X)];
		C = true;
		Sub(10);
		R[0] = A;
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(46158 + Y);
		R[2] = A;
		A = Read(46159 + Y);
		R[3] = A;
		Y = R[1387];
		_n = (_z = Y);
		Go(Word(2));
	}

	private void DialogConditionsBlueOldWomanImmobileRiverMan_3B4A3()
	{
		C = Y >= 2;
		if (Y == 2)
		{
			A = R[1946];
			A &= 8;
			_n = (_z = A);
			if (A != 0)
			{
				A = R[1942];
				A |= 1;
				R[1942] = A;
				R[5]++;
				_n = (_z = R[5]);
			}
			DialogConditionsDefault_3B5C7();
			return;
		}
		C = Y >= 3;
		if (Y == 3)
		{
			A = R[1942];
			A &= 16;
			if (A != 0)
			{
				R[5]++;
				R[1164]++;
			}
			A = R[1942];
			A |= 16;
			_n = (_z = A);
		}
		else
		{
			C = Y >= 0;
			_n = (_z = Y);
			if (Y == 0)
			{
				goto IL_0237;
			}
			A = R[1942];
			A &= 4;
			if (A != 0)
			{
				R[5]++;
				R[1164]++;
			}
			A = R[1942];
			A |= 4;
			_n = (_z = A);
		}
		R[1942] = A;
		goto IL_0237;
		IL_0237:
		DialogConditionsDefault_3B5C7();
	}

	private void DialogConditionsBlueLumberjackImmobile_3B4EE()
	{
		C = Y >= 3;
		if (Y == 3)
		{
			A = R[1942];
			A |= 2;
			_n = (_z = A);
			R[1942] = A;
			DialogConditionsDefault_3B5C7();
			return;
		}
		C = Y >= 1;
		if (Y == 1)
		{
			A = R[1942];
			A &= 2;
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_00c3;
			}
		}
		else
		{
			C = Y >= 0;
			_n = (_z = Y);
			if (Y != 0)
			{
				A = R[1930];
				_n = (_z = A);
				if (A != 0)
				{
					goto IL_00c3;
				}
				if (A != 0)
				{
					DialogConditionsWiseMan_3B518();
					return;
				}
			}
		}
		goto IL_00ec;
		IL_00ec:
		DialogConditionsDefault_3B5C7();
		return;
		IL_00c3:
		R[5]++;
		_n = (_z = R[5]);
		goto IL_00ec;
	}

	private void DialogConditionsWiseMan_3B518()
	{
		R[1] = Y;
		R[1]++;
		A = Read(1915 + Y);
		if (A != 0)
		{
			R[1164]++;
			if (R[1164] != 0)
			{
				goto IL_00c1;
			}
		}
		A = R[1923];
		C = A >= R[1];
		_n = (_z = (byte)(A - R[1]));
		if (A >= R[1])
		{
			goto IL_00c1;
		}
		goto IL_019c;
		IL_019c:
		DialogConditionsDefault_3B5C7();
		return;
		IL_00c1:
		R[5]++;
		A = 1;
		Write(1915 + Y, A);
		R[1] = Y;
		X = 7;
		A = 0;
		do
		{
			if (X != R[1])
			{
				A |= Read(1915 + X);
			}
			X--;
		}
		while (X < 128);
		C = A >= 0;
		_n = (_z = A);
		if (A == 0)
		{
			R[1865] = Y;
		}
		goto IL_019c;
	}

	private void DialogConditionsImmobile_3B54E()
	{
		A = R[0];
		C = true;
		Sub(6);
		X = A;
		A = Read(1943 + Y);
		A |= Read(46123 + X);
		_n = (_z = A);
		Write(1943 + Y, A);
		DialogConditionsDefault_3B5C7();
	}

	private void DialogConditionsIdle_3B560()
	{
		C = Y >= 0;
		if (Y != 0)
		{
			R[1] = Y;
			A = R[0];
			C = true;
			SubOnly(9);
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(R[1]);
			X = A;
			A = Read(1943 + Y);
			A &= Read(46126 + X);
			_n = (_z = A);
			if (A == 0)
			{
				DialogConditionsDefault_3B5C7();
				return;
			}
		}
		R[5]++;
		_n = (_z = R[5]);
		if (R[5] != 0)
		{
			At_3B589();
		}
		else
		{
			DialogConditionsHealerLadyMagicLady_3B57D();
		}
	}

	private void DialogConditionsHealerLadyMagicLady_3B57D()
	{
		X = R[1868];
		C = X >= 2;
		_n = (_z = (byte)(X - 2));
		if (X == 2)
		{
			At_3B589();
			return;
		}
		R[5]++;
		_n = (_z = R[5]);
		DialogConditionsDefault_3B5C7();
	}

	private void At_3B589()
	{
		X = R[1163];
		_n = (_z = X);
		From(46478);
		At_39A50();
		if (_to == 46478)
		{
			DialogConditionsDefault_3B5C7();
		}
	}

	private void DialogConditionsWalking_3B592()
	{
		A = R[0];
		C = true;
		Sub(19);
		X = A;
		A = Read(1943 + Y);
		A |= Read(46119 + X);
		_n = (_z = A);
		Write(1943 + Y, A);
		DialogConditionsDefault_3B5C7();
	}

	private void DialogConditionsInvisibleDialogMirror_3B5AE()
	{
		A = Read(1943 + Y);
		A |= 1;
		_n = (_z = A);
		Write(1943 + Y, A);
		DialogConditionsDefault_3B5C7();
	}

	private void DialogConditionsAcheBitTalker_3B5B9()
	{
		A = R[1445 + X];
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		if (A < 4)
		{
			DialogConditionsDefault_3B5C7();
			return;
		}
		A = 4;
		R[1445 + X] = A;
		R[5]++;
		_n = (_z = R[5]);
		DialogConditionsDefault_3B5C7();
	}

	private void DialogConditionsDefault_3B5C7()
	{
		A = R[0];
		X = R[1164];
		if (X != 0)
		{
			A = 15;
		}
		A <<= 1;
		A <<= 1;
		R[0] = A;
		A = R[1387];
		A &= 3;
		C = false;
		Add(R[0]);
		Y = A;
		A = Read(41528 + Y);
		X = R[5];
		if (X != 0)
		{
			A = Read(41628 + Y);
		}
		X = R[1799];
		if (X == 2)
		{
			A = Read(41692 + Y);
			X = R[5];
			if (X != 0)
			{
				A = Read(41792 + Y);
			}
		}
		A <<= 1;
		Y = A;
		A = R[1799];
		C = (A & 0x80) != 0;
		A <<= 1;
		X = A;
		A = Read(46113 + X);
		R[0] = A;
		A = Read(46114 + X);
		R[1] = A;
		A = Read(Word(0) + Y);
		R[1385] = A;
		Y++;
		A = Read(Word(0) + Y);
		R[1386] = A;
		A = 42;
		R[1382] = A;
		A = 0;
		_n = (_z = A);
		R[1161] = A;
		R[1162] = A;
		DialogRoutinesAdvanceToNextRoutineInThisTableR2D_3B621();
	}

	private void DialogRoutinesAdvanceToNextRoutineInThisTableR2D_3B621()
	{
		R[1316]++;
		_n = (_z = R[1316]);
		Back();
	}

	private void At_3B6A2()
	{
		A = 0;
		R[1894] = A;
		X = R[1163];
		A = R[(byte)(161 + X)];
		C = A >= 13;
		if (A != 13)
		{
			C = A >= 15;
			if (A != 15)
			{
				A = R[245];
				A &= 64;
				if (A != 0)
				{
					goto IL_0145;
				}
			}
		}
		A = R[1382];
		if (A != 0)
		{
			R[1382]--;
			_n = (_z = R[1382]);
			Back();
			return;
		}
		R[1894]++;
		X = 244;
		A = R[1385];
		R[0] = A;
		A = R[1386];
		R[1] = A;
		Y = 0;
		A = Read(Word(0) + Y);
		if (A == byte.MaxValue)
		{
			goto IL_0145;
		}
		if (A >= 253)
		{
			Y = 11;
			if (A != 253)
			{
				Y = 45;
			}
			R[1382] = Y;
			A = 0;
			R[1161] = A;
			A = R[1162];
			C = false;
			Add(64);
			R[1162] = A;
			goto IL_07e3;
		}
		C = (A & 0x80) != 0;
		A <<= 1;
		if (C)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
			if (!C)
			{
				X = 51;
				if (!C)
				{
					goto IL_050b;
				}
			}
			A = Read(Word(0) + Y);
			A |= 192;
			if (A != 0)
			{
				goto IL_0535;
			}
		}
		C = (A & 0x80) != 0;
		A <<= 1;
		if (C)
		{
			X = 50;
		}
		goto IL_050b;
		IL_07e3:
		R[1385]++;
		_n = (_z = R[1385]);
		if (R[1385] == 0)
		{
			R[1386]++;
			_n = (_z = R[1386]);
		}
		Back();
		return;
		IL_0234:
		A = 0;
		R[1867] = A;
		R[1182] = A;
		R[1316]++;
		_n = (_z = R[1316]);
		DialogRoutinesAdvanceToNextRoutineInThisTableR2D_3B621();
		return;
		IL_0535:
		R[774] = A;
		A = R[1161];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		R[2] = A;
		A = R[1836];
		C = false;
		Add(136);
		A &= 240;
		_n = (_z = A);
		Push(Flags);
		C = false;
		Add(R[2]);
		R[2] = A;
		A = R[1834];
		AddOnly(0);
		Flags = Pull();
		AddOnly(0);
		A &= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		AddOnly(32);
		R[3] = A;
		A = R[2];
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Add(224);
		Add(R[1162]);
		R[771] = A;
		A = R[3];
		Add(0);
		R[770] = A;
		A = 130;
		R[772] = A;
		R[773] = X;
		A = byte.MaxValue;
		R[775] = A;
		A = 5;
		R[769] = A;
		A = 96;
		R[236] = A;
		R[1161]++;
		A = 5;
		R[1382] = A;
		goto IL_07e3;
		IL_0073:
		A = R[1164];
		if (A == 0)
		{
			A = 4;
			_n = (_z = A);
			R[236] = A;
			DialogRoutinesAdvanceToNextRoutineInThisTableR2D_3B621();
			return;
		}
		goto IL_0234;
		IL_003e:
		Y = R[1387];
		A = Read(1915 + Y);
		if (A != 0)
		{
			goto IL_0073;
		}
		goto IL_0234;
		IL_0145:
		A = R[1868];
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		if (A == 4)
		{
			DialogRoutinesAdvanceToNextRoutineInThisTableR2D_3B621();
			return;
		}
		A = 192;
		R[1867] = A;
		A = 64;
		R[1182] = A;
		X = R[1163];
		A = R[(byte)(161 + X)];
		C = A >= 15;
		if (A == 15)
		{
			goto IL_003e;
		}
		C = A >= 13;
		if (A == 13)
		{
			A = R[1387];
			C = A >= 3;
			if (A >= 3)
			{
				goto IL_0073;
			}
			if (A >= 3)
			{
				goto IL_003e;
			}
		}
		goto IL_0234;
		IL_050b:
		A = Read(Word(0) + Y);
		A &= 63;
		goto IL_0535;
	}

	private void DialogRoutinesLifeMagicRestore_3B75B()
	{
		X = R[1163];
		A = R[(byte)(161 + X)];
		X = 0;
		if (A != 15 && A != 13)
		{
			C = A >= 24;
			if (A < 24)
			{
				X++;
			}
			A = byte.MaxValue;
			_n = (_z = A);
			Write(1804 + X, A);
			if (_z != 0)
			{
				At_3B7A2();
				return;
			}
		}
		A = R[2044];
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		if (A == 4)
		{
			At_3B7A5();
			return;
		}
		A = 16;
		R[235] = A;
		X = R[1163];
		A = R[(byte)(161 + X)];
		C = A >= 15;
		_n = (_z = (byte)(A - 15));
		if (A != 15)
		{
			At_3B7A2();
			return;
		}
		A = 0;
		R[1316] = A;
		R[1868] = A;
		R[1317] = A;
		R[222] = A;
		R[1165] = A;
		Y = 5;
		do
		{
			R[1475 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		At_3B7A2();
	}

	private void At_3B7A2()
	{
		R[1316]++;
		_n = (_z = R[1316]);
		At_3B7A5();
	}

	private void At_3B7A5()
	{
		Back();
	}

	private void DialogRoutinesWaitForBButton_3B7A6()
	{
		A = R[1894];
		_n = (_z = A);
		if (A == 0)
		{
			At_3B7A2();
			return;
		}
		A = R[245];
		A &= 64;
		_n = (_z = A);
		if (A != 0)
		{
			At_3B7A2();
		}
		else
		{
			Back();
		}
	}

	private void At_3B7B2()
	{
		Y = 5;
		A = 0;
		do
		{
			R[1475 + Y] = A;
			Y--;
		}
		while (Y < 128);
		R[222] = A;
		R[1165] = A;
		A = R[1387];
		if (A != 2)
		{
			C = A >= 5;
			if (A != 5)
			{
				goto IL_01f9;
			}
		}
		X = R[1163];
		A = R[(byte)(161 + X)];
		C = A >= 25;
		if (A >= 25)
		{
			C = A >= 29;
			if (A < 29)
			{
				A = R[1308 + X];
				C = A >= 103;
				if (A < 103)
				{
					A = 3;
					R[(byte)(161 + X)] = A;
					R[(byte)(129 + X)] = A;
					A = 128;
					R[(byte)(175 + X)] = A;
					C = (A & 0x80) != 0;
					A <<= 1;
					R[1406 + X] = A;
					R[(byte)(113 + X)] = A;
				}
			}
		}
		goto IL_01f9;
		IL_01f9:
		A = 8;
		R[238] = A;
		A = 0;
		_n = (_z = A);
		R[1868] = A;
		R[1317] = A;
		R[1316] = A;
		R[1383] = A;
		Back();
	}

	private bool GoIn3(int at)
	{
		switch (at)
		{
		case 33006:
			ObjectsConstructionRoutinesCrossHatchedRoof2High_380EE();
			return true;
		case 33010:
			ObjectsConstructionRoutinesWhiteShingleRoof2High_380F2();
			return true;
		case 33014:
			ObjectsConstructionRoutinesGreenShingleRoof2High_380F6();
			return true;
		case 33026:
			ObjectsConstructionRoutinesBlocksWallInCaves2Hig_38102();
			return true;
		case 33028:
			At_38104();
			return true;
		case 33083:
			ObjectsConstructionRoutinesHouseFacadeBricksXWid_3813B();
			return true;
		case 33087:
			ObjectsConstructionRoutinesHouseFacadeSmallBrick_3813F();
			return true;
		case 33091:
			ObjectsConstructionRoutinesHouseFacadeGrassXWide_38143();
			return true;
		case 33095:
			ObjectsConstructionRoutinesHouseFacadeWhiteBrick_38147();
			return true;
		case 33097:
			At_38149();
			return true;
		case 33109:
			ObjectsConstructionRoutinesHouseFacadeLogsXWide9_38155();
			return true;
		case 33111:
			At_38157();
			return true;
		case 33121:
			At_38161();
			return true;
		case 33127:
			At_38167();
			return true;
		case 33147:
			At_3817B();
			return true;
		case 33150:
			ObjectsConstructionRoutinesSquareWindow1Wide2Hig_3817E();
			return true;
		case 33154:
			ObjectsConstructionRoutinesRoundedWindow1Wide2Hi_38182();
			return true;
		case 33164:
			ObjectsConstructionRoutinesHatchedWindow1Wide2Hi_3818C();
			return true;
		case 33166:
			At_3818E();
			return true;
		case 33169:
			At_38191();
			return true;
		case 33187:
			At_381A3();
			return true;
		case 33192:
			ObjectsConstructionRoutinesIndoorCeiling3StepSta_381A8();
			return true;
		case 33201:
			At_381B1();
			return true;
		case 33234:
			ObjectsConstructionRoutinesIndoorCeiling3StepSta_381D2();
			return true;
		case 33388:
			SmallObjectsConstructionRoutinesPortalToLeft00_3826C();
			return true;
		case 33392:
			SmallObjectsConstructionRoutinesPortalToRight01_38270();
			return true;
		case 33396:
			SmallObjectsConstructionRoutinesWallToLeft02_38274();
			return true;
		case 33400:
			SmallObjectsConstructionRoutinesWallToRight03_38278();
			return true;
		case 33402:
			At_3827A();
			return true;
		case 33458:
			SmallObjectsConstructionRoutinesTable08_382B2();
			return true;
		case 33487:
			SmallObjectsConstructionRoutinesFireplace04_382CF();
			return true;
		case 33525:
			SmallObjectsConstructionRoutinesUndefinedObject2_382F5();
			return true;
		case 33546:
			ObjectsConstructionRoutinesWaterXWideYPositionA7_3830A();
			return true;
		case 33594:
			ObjectsConstructionRoutinesBackgroundWall3WideXH_3833A();
			return true;
		case 33638:
			ObjectsConstructionRoutinesBridgeWithWaterXWideY_38366();
			return true;
		case 33640:
			At_38368();
			return true;
		case 33700:
			SmallObjectsConstructionRoutinesClosedDoorWithGr_383A4();
			return true;
		case 33704:
			SmallObjectsConstructionRoutinesOpenDoorWithGras_383A8();
			return true;
		case 33708:
			SmallObjectsConstructionRoutinesOpenDoorWithLine_383AC();
			return true;
		case 33712:
			SmallObjectsConstructionRoutinesOpenDoorWithBric_383B0();
			return true;
		case 33714:
			At_383B2();
			return true;
		case 34060:
			At_3850C();
			return true;
		case 34375:
			BuildAPointerWith86AndAValueFromC643_38647();
			return true;
		case 34395:
			ObjectsConstructionRoutinesBaguMaybeConfusedRedL_3865B();
			return true;
		case 34402:
			SmallObjectsConstructionRoutinesCloudLong06_38662();
			return true;
		case 34408:
			SmallObjectsConstructionRoutinesCloudShort07_38668();
			return true;
		case 34410:
			At_3866A();
			return true;
		case 34424:
			SmallObjectsConstructionRoutinesChurchbell0D_38678();
			return true;
		case 34428:
			SmallObjectsConstructionRoutinesCross0A_3867C();
			return true;
		case 34435:
			SmallObjectsConstructionRoutinesChair05_38683();
			return true;
		case 34437:
			At_38685();
			return true;
		case 34451:
			SmallObjectsConstructionRoutinesBench09_38693();
			return true;
		case 35726:
			SmallObjectsConstructionRoutinesLockedDoorGlitch_38B8E();
			return true;
		case 35733:
			ObjectsConstructionRoutinesBushes1HighXWideYPosi_38B95();
			return true;
		case 38317:
			Rts_395AD();
			return true;
		case 38568:
			At_396A8();
			return true;
		case 38578:
			At_396B2();
			return true;
		case 38624:
			At_396E0();
			return true;
		case 38723:
			At_39743();
			return true;
		case 38742:
			At_39756();
			return true;
		case 38749:
			At_3975D();
			return true;
		case 38763:
			At_3976B();
			return true;
		case 38787:
			At_39783();
			return true;
		case 38803:
			At_39793();
			return true;
		case 38825:
			At_397A9();
			return true;
		case 38868:
			At_397D4();
			return true;
		case 38972:
			At_3983C();
			return true;
		case 38983:
			At_39847();
			return true;
		case 38993:
			At_39851();
			return true;
		case 39024:
			At_39870();
			return true;
		case 39032:
			At_39878();
			return true;
		case 39071:
			At_3989F();
			return true;
		case 39099:
			At_398BB();
			return true;
		case 39161:
			At_398F9();
			return true;
		case 39238:
			RelatedToWomanOpeningDoor_39946();
			return true;
		case 39242:
			At_3994A();
			return true;
		case 39246:
			At_3994E();
			return true;
		case 39248:
			At_39950();
			return true;
		case 39353:
			At_399B9();
			return true;
		case 39398:
			At_399E6();
			return true;
		case 39428:
			At_39A04();
			return true;
		case 39452:
			At_39A1C();
			return true;
		case 39475:
			At_39A33();
			return true;
		case 39494:
			At_39A46();
			return true;
		case 39503:
			At_39A4F();
			return true;
		case 39504:
			At_39A50();
			return true;
		case 39528:
			At_39A68();
			return true;
		case 39562:
			At_39A8A();
			return true;
		case 39565:
			At_39A8D();
			return true;
		case 39568:
			At_39A90();
			return true;
		case 39576:
			At_39A98();
			return true;
		case 39579:
			At_39A9B();
			return true;
		case 39613:
			At_39ABD();
			return true;
		case 39624:
			EnemyRoutines1WiseMan_39AC8();
			return true;
		case 39656:
			EnemyRoutines1ManyNPC_39AE8();
			return true;
		case 39743:
			At_39B3F();
			return true;
		case 39814:
			At_39B86();
			return true;
		case 39883:
			At_39BCB();
			return true;
		case 39953:
			SmallObjectsConstructionRoutinesSign06_39C11();
			return true;
		case 39986:
			SmallObjectsConstructionRoutinesFountain05_39C32();
			return true;
		case 40028:
			SmallObjectsConstructionRoutinesChimney2Wide1Hig_39C5C();
			return true;
		case 40045:
			ObjectsConstructionRoutinesColumnXHigh1WideEx_39C6D();
			return true;
		case 40076:
			ObjectsConstructionRoutinesSquareBrickWall1HighX_39C8C();
			return true;
		case 40097:
			SmallObjectsConstructionRoutinesGravestone07_39CA1();
			return true;
		case 40101:
			SmallObjectsConstructionRoutinesTombDecorationLe_39CA5();
			return true;
		case 40108:
			SmallObjectsConstructionRoutinesTombDecorationRi_39CAC();
			return true;
		case 40110:
			At_39CAE();
			return true;
		case 45186:
			At_3B082();
			return true;
		case 45259:
			DialogRoutinesPlaySoundR0_3B0CB();
			return true;
		case 45266:
			DialogRoutinesLoadTilesToDrawTheDialogBoxLinesAn_3B0D2();
			return true;
		case 45319:
			DialogRoutinesAdvanceToNextRoutineInThisTableR2_3B107();
			return true;
		case 45322:
			At_3B10A();
			return true;
		case 45323:
			PaletteModificationRoutine_3B10B();
			return true;
		case 45393:
			EndPPUMacro_3B151();
			return true;
		case 45407:
			At_3B15F();
			return true;
		case 45443:
			DialogRoutinesDecreaseTheLineCountWhenErasingThe_3B183();
			return true;
		case 45643:
			At_3B24B();
			return true;
		case 45810:
			DrawTilesFor2Rows_3B2F2();
			return true;
		case 45828:
			At_3B304();
			return true;
		case 45847:
			CheckIfScrollingOffsetBits4To7IsEven_3B317();
			return true;
		case 45866:
			At_3B32A();
			return true;
		case 45877:
			At_3B335();
			return true;
		case 45904:
			DialogRoutinesSavePaletteMappingsToMemoryR4_3B350();
			return true;
		case 46009:
			At_3B3B9();
			return true;
		case 46053:
			SetRAMAddressAccordingToScreenNumber_3B3E5();
			return true;
		case 46208:
			DialogRoutinesSetTextPointerAccordingToTownfolkT_3B480();
			return true;
		case 46243:
			DialogConditionsBlueOldWomanImmobileRiverMan_3B4A3();
			return true;
		case 46318:
			DialogConditionsBlueLumberjackImmobile_3B4EE();
			return true;
		case 46360:
			DialogConditionsWiseMan_3B518();
			return true;
		case 46414:
			DialogConditionsImmobile_3B54E();
			return true;
		case 46432:
			DialogConditionsIdle_3B560();
			return true;
		case 46461:
			DialogConditionsHealerLadyMagicLady_3B57D();
			return true;
		case 46473:
			At_3B589();
			return true;
		case 46482:
			DialogConditionsWalking_3B592();
			return true;
		case 46510:
			DialogConditionsInvisibleDialogMirror_3B5AE();
			return true;
		case 46521:
			DialogConditionsAcheBitTalker_3B5B9();
			return true;
		case 46535:
			DialogConditionsDefault_3B5C7();
			return true;
		case 46625:
			DialogRoutinesAdvanceToNextRoutineInThisTableR2D_3B621();
			return true;
		case 46754:
			At_3B6A2();
			return true;
		case 46939:
			DialogRoutinesLifeMagicRestore_3B75B();
			return true;
		case 47010:
			At_3B7A2();
			return true;
		case 47013:
			At_3B7A5();
			return true;
		case 47014:
			DialogRoutinesWaitForBButton_3B7A6();
			return true;
		case 47026:
			At_3B7B2();
			return true;
		default:
			return false;
		}
	}

	private void At_480EE()
	{
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		X = A;
		X--;
		A = R[1840];
		A &= 240;
		C = A >= 240;
		if (A == 240)
		{
			A = X;
			C = false;
			Add(15);
			X = A;
		}
		A = X;
		_n = (_z = A);
		From(33030);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_4812F()
	{
		A = X;
		_n = (_z = A);
		From(33074);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void BuildAPointerWith81AndAValueFrom10165_48167()
	{
		X = R[268];
		A = Read(33125 + X);
		R[12] = A;
		A = 129;
		R[13] = A;
		Y = 8;
		A = Read(Word(12) + Y);
		_n = (_z = A);
		R[269] = A;
		Back();
	}

	private void ObjectsConstructionRoutinesObject1HighXWide_48199()
	{
		From(33179);
		GetTileCodesForObject_481F0();
		if (_to == 33179)
		{
			At_481AD();
		}
	}

	private void ObjectsConstructionRoutinesObject2HighXWide_4819F()
	{
		From(33185);
		GetTileCodesForObject_481F0();
		if (_to != 33185)
		{
			return;
		}
		From(33188);
		At_481AD();
		if (_to == 33188)
		{
			A = R[0];
			_n = (_z = A);
			R[274] = A;
			From(33196);
			At_7DF4C();
			if (_to == 33196)
			{
				At_481AD();
			}
		}
	}

	private void At_481AD()
	{
		A = R[1841];
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33205);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33205)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33211);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to != 33211)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void ObjectsConstructionRoutinesObjectXHigh1WideSingl_481C0()
	{
		From(33218);
		GetTileCodesForObject_481F0();
		if (_to == 33218)
		{
			At_481DD();
		}
	}

	private void ObjectsConstructionRoutinesObjectXHigh1Wide_481C6()
	{
		From(33224);
		GetTileCodesForObject_481F0();
		if (_to != 33224)
		{
			return;
		}
		From(33227);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33227)
		{
			A = R[274];
			_n = (_z = A);
			From(33233);
			At_7DF56();
			if (_to == 33233)
			{
				R[1840] = A;
				R[1841]--;
				A = R[0];
				_n = (_z = A);
				R[274] = A;
				At_481DD();
			}
		}
	}

	private void At_481DD()
	{
		A = R[1841];
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33253);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33253)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33259);
			At_7DF56();
			if (_to != 33259)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void GetTileCodesForObject_481F0()
	{
		A = X;
		A <<= 1;
		X = A;
		Y = 1;
		A = Read(Word(212) + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		A = Read(33177 + X);
		if (!C)
		{
			A = Read(33147 + X);
		}
		R[274] = A;
		A = Read(33178 + X);
		_n = (_z = A);
		if (!C)
		{
			A = Read(33148 + X);
			_n = (_z = A);
		}
		R[0] = A;
		Back();
	}

	private void ObjectsConstructionRoutinesLavaPit2HighBottomOfS_4820E()
	{
		A = R[1840];
		A &= 15;
		A |= 176;
		R[1840] = A;
		A = 131;
		R[274] = A;
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33317);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33317)
			{
				return;
			}
			do
			{
				A = R[274];
				_n = (_z = A);
				From(33323);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33323)
				{
					return;
				}
				X--;
			}
			while (X < 128);
			A = 132;
			_n = (_z = A);
			R[274] = A;
			From(33334);
			At_7DF4C();
			if (_to != 33334)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void ObjectsConstructionRoutinesElevator_4823E()
	{
		A = R[266];
		_n = (_z = A);
		R[1879] = A;
		Back();
	}

	private void SmallObjectsConstructionRoutinesLockedDoor_48245()
	{
		A = R[266];
		_n = (_z = A);
		R[1880] = A;
		Back();
	}

	private void SmallObjectsConstructionRoutinesWindow2High_48259()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_4826F();
		}
		else
		{
			SmallObjectsConstructionRoutinesMauStatueFacingL_4825D();
		}
	}

	private void SmallObjectsConstructionRoutinesMauStatueFacingL_4825D()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_4826F();
		}
		else
		{
			SmallObjectsConstructionRoutinesRaStatueFacingRi_48261();
		}
	}

	private void SmallObjectsConstructionRoutinesRaStatueFacingRi_48261()
	{
		X = 2;
		_n = (_z = X);
		if (X != 0)
		{
			At_4826F();
		}
		else
		{
			Lost(33381);
		}
	}

	private void SmallObjectsConstructionRoutinesIronknuckleStatu_4826D()
	{
		X = 3;
		_n = (_z = X);
		At_4826F();
	}

	private void At_4826F()
	{
		From(33393);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33393)
		{
			A = Read(33381 + X);
			_n = (_z = A);
			From(33399);
			At_7DF56();
			if (_to == 33399)
			{
				A = Read(33385 + X);
				_n = (_z = A);
				Write(Word(14) + Y, A);
				At_4827D();
			}
		}
	}

	private void At_4827D()
	{
		Back();
	}

	private void SmallObjectsConstructionRoutinesCrystalStatue_48297()
	{
		X = 0;
		_n = (_z = X);
		From(33435);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33435)
		{
			return;
		}
		while (true)
		{
			A = Read(33406 + X);
			if (A != byte.MaxValue)
			{
				Write(Word(14) + Y, A);
				Y++;
				X++;
				continue;
			}
			C = X >= 24;
			_n = (_z = (byte)(X - 24));
			if (X == 24)
			{
				At_4827D();
				break;
			}
			From(33456);
			At_7DF4C();
			if (_to != 33456)
			{
				break;
			}
			Y = A;
			X++;
		}
	}

	private void ObjectsConstructionRoutinesPit2HighXWideExtendin_482B6()
	{
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33470);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33470)
			{
				return;
			}
			do
			{
				A = 64;
				_n = (_z = A);
				From(33475);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33475)
				{
					return;
				}
				X--;
				_n = (_z = X);
			}
			while (X < 128);
			From(33481);
			At_7DF4C();
			if (_to != 33481)
			{
				return;
			}
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void SmallObjectsConstructionRoutinesCloudLong_482CF()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_482D7();
		}
		else
		{
			Lost(33491);
		}
	}

	private void SmallObjectsConstructionRoutinesCloudShort_482D5()
	{
		X = 1;
		_n = (_z = X);
		At_482D7();
	}

	private void At_482D7()
	{
		From(33497);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33497)
		{
			A = 194;
			Write(Word(14) + Y, A);
			Y++;
			A = Read(33491 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void RelatedToFalseWallMaybe_4850C()
	{
		Push(A);
		A &= 192;
		C = false;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		Y = A;
		Y--;
		A = Pull();
		T = Read(33753 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		Back();
	}

	private void CodeRts1_495AD()
	{
		Back();
	}

	private void EnemyRoutinesStalfos_4965A()
	{
		A = R[(byte)(175 + X)];
		if (A == 0)
		{
			A = R[201];
			if (A != 0)
			{
				A = 64;
				R[(byte)(42 + X)] = A;
				A = 0;
				_n = (_z = A);
				R[(byte)(113 + X)] = A;
				Back();
				return;
			}
		}
		A = 1;
		_n = (_z = A);
		R[1092 + X] = A;
		R[(byte)(175 + X)] = A;
		From(38516);
		Display_7EF11();
		if (_to != 38516)
		{
			return;
		}
		From(38519);
		At_7E617();
		if (_to != 38519)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		if (A != 0)
		{
			Y = R[1284 + X];
			if (Y == 0)
			{
				C = A >= 2;
				_n = (_z = (byte)(A - 2));
				if (A == 2)
				{
					A = byte.MaxValue;
					_n = (_z = A);
					R[(byte)(129 + X)] = A;
					IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
					return;
				}
				From(38542);
				IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
				if (_to != 38542)
				{
					return;
				}
				From(38545);
				Display_7EF11();
				if (_to != 38545)
				{
					return;
				}
				From(38548);
				At_7E563();
				if (_to != 38548)
				{
					return;
				}
			}
		}
		A = R[128];
		C = A >= 8;
		if (A == 8)
		{
			A = 248;
			R[1152] = A;
		}
		Y = 1;
		X++;
		_n = (_z = X);
		From(38565);
		At_7F27D();
		if (_to == 38565)
		{
			X = R[16];
			_n = (_z = X);
			At_496A8();
		}
	}

	private void At_496A8()
	{
		A = R[(byte)(26 + X)];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A >= 2)
		{
			At_7DD3D();
			return;
		}
		A = R[201];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[(byte)(168 + X)];
			A &= 15;
			_n = (_z = A);
			R[(byte)(168 + X)] = A;
			At_7DE6C();
			return;
		}
		From(38594);
		At_7E48B();
		if (_to != 38594)
		{
			return;
		}
		From(38597);
		SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
		if (_to != 38597)
		{
			return;
		}
		From(38600);
		At_7E4D9();
		if (_to != 38600)
		{
			return;
		}
		From(38603);
		Gravity_7DEBE();
		if (_to != 38603)
		{
			return;
		}
		From(38606);
		At_7EA32();
		if (_to != 38606)
		{
			return;
		}
		From(38609);
		LinkCollisionDetection_7D6C1();
		if (_to != 38609)
		{
			return;
		}
		From(38612);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 38612)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 8;
		if (A != 0)
		{
			A = 2;
			R[1406 + X] = A;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			R[1184 + X] = A;
			From(38635);
			At_49E17();
			if (_to != 38635)
			{
				return;
			}
			From(38638);
			FloorYPosition_7DAC1();
			if (_to != 38638)
			{
				return;
			}
			R[(byte)(113 + X)] = A;
			A = R[15];
			Add(30);
			C = A >= 60;
			if (A >= 60)
			{
				goto IL_0308;
			}
			A = R[1406 + X];
			A |= R[1284 + X];
			A |= R[(byte)(129 + X)];
			_n = (_z = A);
			if (A == 0)
			{
				A = R[1307 + X];
				A &= 3;
				if (A == 0)
				{
					Y = R[(byte)(161 + X)];
					C = Y >= 35;
					if (Y == 35)
					{
						A = 205;
						R[1406 + X] = A;
						goto IL_0308;
					}
				}
				C = A >= 3;
				_n = (_z = (byte)(A - 3));
				if (A == 3)
				{
					A = byte.MaxValue;
					_n = (_z = A);
					R[(byte)(129 + X)] = A;
				}
				IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
				return;
			}
			goto IL_0363;
		}
		At_49E2C();
		return;
		IL_0308:
		Y = R[(byte)(96 + X)];
		A = Read(38487 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		goto IL_0363;
		IL_0363:
		Back();
	}

	private void At_4973D()
	{
		Y = 2;
		A = R[(byte)(119 + X)];
		if (A < 128)
		{
			Y--;
		}
		A = Y;
		C = A >= R[(byte)(102 + X)];
		_n = (_z = (byte)(A - R[(byte)(102 + X)]));
		if (A == R[(byte)(102 + X)])
		{
			if (A != R[(byte)(102 + X)])
			{
				At_4974B();
				return;
			}
			A = 254;
			R[1412 + X] = A;
		}
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_49764();
	}

	private void At_4974B()
	{
		From(38733);
		At_4BEF6();
		if (_to == 38733)
		{
			At_4974E();
		}
	}

	private void At_4974E()
	{
		A = R[(byte)(48 + X)];
		C = A >= 197;
		_n = (_z = (byte)(A - 197));
		if (A >= 197)
		{
			A = 244;
			_n = (_z = A);
			R[(byte)(135 + X)] = A;
			Back();
		}
		else
		{
			At_49943();
		}
	}

	private void At_49764()
	{
		At_49940();
	}

	private void At_49767()
	{
		R[(byte)(119 + X)]--;
		_n = (_z = R[(byte)(119 + X)]);
		if (R[(byte)(119 + X)] == 0)
		{
			At_4995A();
			return;
		}
		Y = R[(byte)(151 + X)];
		A = R[(byte)(48 + X)];
		R[0] = A;
		A = 2;
		R[2] = A;
		A >>= 1;
		R[3] = A;
		C = (A & 1) != 0;
		A >>= 1;
		R[201] = A;
		A = R[(byte)(84 + X)];
		Sub(R[1836]);
		R[1] = A;
		A = R[(byte)(119 + X)];
		X = 0;
		C = A >= 8;
		_n = (_z = (byte)(A - 8));
		if (A < 8)
		{
			X = 2;
			_n = (_z = X);
		}
		From(38801);
		At_7F0C6();
		if (_to == 38801)
		{
			A = 65;
			_n = (_z = A);
			R[510 + Y] = A;
			Back();
		}
	}

	private void At_49798()
	{
		A = R[18];
		A &= 3;
		A |= R[514 + Y];
		_n = (_z = A);
		R[514 + Y] = A;
		At_497A2();
	}

	private void At_497A2()
	{
		Back();
	}

	private void At_497A3()
	{
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = true;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 131;
		_n = (_z = A);
		R[514 + Y] = A;
		Back();
	}

	private void At_497B5()
	{
		A = R[18];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A &= 3;
		Y = R[(byte)(102 + X)];
		Y--;
		if (Y == 0)
		{
			A ^= 3;
		}
		Y = A;
		A = Read(38833 + Y);
		Y = R[(byte)(151 + X)];
		_n = (_z = Y);
		R[514 + Y] = A;
		Back();
	}

	private void EnemyRoutines1Tinsuit_497CC()
	{
		R[0]++;
		A = R[(byte)(175 + X)];
		X = 122;
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			X = 126;
			_n = (_z = X);
		}
		From(38873);
		At_7F1F4();
		if (_to == 38873)
		{
			At_7F0D7();
		}
	}

	private void EnemyRoutines1Guma_497E1()
	{
		A = R[(byte)(168 + X)];
		X = 34;
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[18];
			A &= 16;
			_n = (_z = A);
			if (A != 0)
			{
				X = 38;
				_n = (_z = X);
			}
		}
		From(38899);
		At_7F1F4();
		if (_to != 38899)
		{
			return;
		}
		From(38902);
		At_7F0D7();
		if (_to != 38902)
		{
			return;
		}
		A = R[1284 + X];
		_n = (_z = A);
		if (A != 0)
		{
			A = R[201];
			_n = (_z = A);
			if (A == 0)
			{
				A = R[(byte)(42 + X)];
				R[0] = A;
				A = R[(byte)(96 + X)];
				X = A;
				A = R[205];
				C = false;
				Add(Read(38876 + X));
				R[1] = A;
				X = 42;
				_n = (_z = X);
				From(38931);
				At_7F0D7();
				if (_to != 38931)
				{
					return;
				}
			}
		}
		Back();
	}

	private void EnemyRoutines1Horsehead_4981D()
	{
		Y = 80;
		A = R[(byte)(175 + X)];
		X = 88;
		A &= 127;
		_n = (_z = A);
		if (A != 0)
		{
			A &= 7;
			C = true;
			Sub(3);
			C = A >= 3;
			_n = (_z = (byte)(A - 3));
			if (A < 3)
			{
				X = 94;
				_n = (_z = X);
			}
		}
		From(38964);
		At_7F1F4();
		if (_to != 38964)
		{
			return;
		}
		From(38967);
		At_7F1F4();
		if (_to != 38967)
		{
			return;
		}
		From(38970);
		At_7F0D7();
		if (_to != 38970)
		{
			return;
		}
		A = R[201];
		if (A == 0)
		{
			Y = R[(byte)(129 + X)];
			if (Y != 0)
			{
				A = R[(byte)(42 + X)];
				C = false;
				Add(16);
				R[0] = A;
				Push(A);
				X = Read(38932 + Y);
				Y = 88;
				_n = (_z = Y);
				From(38994);
				At_7F1F4();
				if (_to != 38994)
				{
					return;
				}
				R[217] = X;
				X = R[16];
				A = R[(byte)(96 + X)];
				A >>= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				AddOnly(R[(byte)(129 + X)]);
				Y = A;
				A = Pull();
				R[0] = A;
				A = R[205];
				C = false;
				Add(Read(38934 + Y));
				R[1] = A;
				X = R[217];
				Y = 104;
				_n = (_z = Y);
				From(39023);
				At_7F0D7();
				if (_to != 39023)
				{
					return;
				}
			}
		}
		A = 88;
		R[(byte)(145 + X)] = A;
		A = Read(28221);
		_n = (_z = A);
		if (A < 128)
		{
			A = R[(byte)(96 + X)];
			_n = (_z = A);
			Push(A);
			From(39038);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 39038)
			{
				return;
			}
			A = Pull();
			R[(byte)(96 + X)] = A;
			Y++;
			A = Y;
			C = A >= R[(byte)(96 + X)];
			_n = (_z = (byte)(A - R[(byte)(96 + X)]));
			if (A != R[(byte)(96 + X)])
			{
				A = R[595];
				Push(A);
				A = R[599];
				C = false;
				AddOnly(Read(38938 + Y));
				R[595] = A;
				A = Pull();
				C = false;
				Add(Read(38938 + Y));
				R[599] = A;
				A = R[594];
				A ^= 64;
				_n = (_z = A);
				R[594] = A;
				R[598] = A;
			}
		}
		Back();
	}

	private void EnemyInitRoutinesBubbleSlow_498AA()
	{
		A = 240;
		_n = (_z = A);
		if (A != 0)
		{
			At_498B0();
		}
		else
		{
			EnemyInitRoutinesBubbleFast_498AE();
		}
	}

	private void EnemyInitRoutinesBubbleFast_498AE()
	{
		A = 224;
		_n = (_z = A);
		At_498B0();
	}

	private void At_498B0()
	{
		R[(byte)(113 + X)] = A;
		R[1406 + X] = A;
		Back();
	}

	private void EnemyInitRoutinesTinsuit_498B6()
	{
		C = (R[(byte)(113 + X)] & 0x80) != 0;
		R[(byte)(113 + X)] = (byte)(R[(byte)(113 + X)] << 1);
		_n = (_z = R[(byte)(113 + X)]);
		Back();
	}

	private void At_498B9()
	{
		From(39099);
		At_4BEF6();
		if (_to != 39099)
		{
			return;
		}
		A = R[1100 + X];
		_n = (_z = A);
		if (A != 0)
		{
			R[1100 + X]--;
			_n = (_z = R[1100 + X]);
			if (R[1100 + X] != 0)
			{
				A &= 7;
				_n = (_z = A);
				if (A == 0)
				{
					A = R[(byte)(119 + X)];
					_n = (_z = A);
					if (A != 0)
					{
						if (A >= 128)
						{
							R[(byte)(119 + X)]++;
							R[(byte)(119 + X)]++;
						}
						R[(byte)(119 + X)]--;
						_n = (_z = R[(byte)(119 + X)]);
					}
				}
				From(39131);
				At_7EA14();
				if (_to == 39131)
				{
					if (C)
					{
						A = R[(byte)(48 + X)];
						A &= 240;
						R[(byte)(48 + X)] = A;
						A = byte.MaxValue;
						_n = (_z = A);
						R[1412 + X] = A;
					}
					At_49940();
				}
				return;
			}
		}
		At_4995A();
	}

	private void EnemyRoutines1DrippingColumn_498EC()
	{
		A = R[0];
		C = false;
		Add(14);
		R[0] = A;
		X = 24;
		_n = (_z = X);
		At_7F0D7();
	}

	private void At_498F8()
	{
		From(39162);
		At_7EA1C();
		if (_to != 39162)
		{
			return;
		}
		Y = 2;
		A = R[1100 + X];
		_n = (_z = A);
		if (A == 0)
		{
			Y++;
			_n = (_z = Y);
		}
		Write(28350, Y);
		if (!C)
		{
			At_49940();
			return;
		}
		Y = A;
		_n = (_z = Y);
		if (Y == 0)
		{
			From(39181);
			At_4B869();
			if (_to != 39181)
			{
				return;
			}
			if (!C)
			{
				X = R[0];
				Y = R[16];
				C = (R[(byte)(194 + X)] & 0x80) != 0;
				R[(byte)(194 + X)] = (byte)(R[(byte)(194 + X)] << 1);
				A = 4;
				R[(byte)(161 + X)] = A;
				A = R[48 + Y];
				A &= 240;
				R[(byte)(42 + X)] = A;
				A = 224;
				R[1406 + X] = A;
				A = R[84 + Y];
				R[(byte)(78 + X)] = A;
				A = R[66 + Y];
				_n = (_z = A);
				R[(byte)(60 + X)] = A;
				From(39218);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 39218)
				{
					return;
				}
				A = Read(40064 + Y);
				R[(byte)(113 + X)] = A;
				X = R[16];
				_n = (_z = X);
				if (X < 128)
				{
					At_4995A();
					return;
				}
			}
		}
		A = 242;
		_n = (_z = A);
		if (A != 0)
		{
			At_4995C();
		}
		else
		{
			At_49940();
		}
	}

	private void At_49940()
	{
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_49943();
	}

	private void At_49943()
	{
		From(39237);
		At_7DED4();
		if (_to != 39237)
		{
			return;
		}
		A = R[202];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A &= 240;
			_n = (_z = A);
			if (A != 0)
			{
				At_4995A();
				return;
			}
			Y = R[(byte)(135 + X)];
			C = Y >= 6;
			_n = (_z = (byte)(Y - 6));
			if (Y == 6)
			{
				At_4995E();
				return;
			}
			C = Y >= 8;
			_n = (_z = (byte)(Y - 8));
			if (Y == 8)
			{
				At_4995E();
			}
			else
			{
				At_4995A();
			}
			return;
		}
		From(39265);
		Code996A_4996A();
		if (_to == 39265)
		{
			From(39268);
			At_7E48A();
			if (_to == 39268)
			{
				At_7E3B9();
			}
		}
	}

	private void At_4995A()
	{
		A = 0;
		_n = (_z = A);
		At_4995C();
	}

	private void At_4995C()
	{
		R[(byte)(135 + X)] = A;
		At_4995E();
	}

	private void At_4995E()
	{
		Back();
	}

	private void Code996A_4996A()
	{
		A = R[(byte)(135 + X)];
		Push(A);
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(28352 + Y);
		R[14] = A;
		A = Read(28353 + Y);
		R[15] = A;
		Y = R[(byte)(151 + X)];
		A = R[(byte)(48 + X)];
		R[512 + Y] = A;
		A = R[206];
		R[515 + Y] = A;
		A = Pull();
		Y = A;
		A = Read(28333 + Y);
		Push(A);
		A = Read(28342 + Y);
		Y = R[(byte)(102 + X)];
		A |= Read(39271 + Y);
		Y = R[(byte)(151 + X)];
		R[514 + Y] = A;
		A = Pull();
		_n = (_z = A);
		R[513 + Y] = A;
		Go(Word(14));
	}

	private void At_4999F()
	{
		Y = R[1100 + X];
		C = Y >= 80;
		if (Y < 80)
		{
			A = 1;
			if (Y < 56)
			{
				A <<= 1;
			}
			C = Y >= 28;
			if (Y < 28)
			{
				C = (A & 0x80) != 0;
				A <<= 1;
			}
			A &= R[18];
			if (A != 0)
			{
				Y = R[(byte)(151 + X)];
				A = 248;
				_n = (_z = A);
				R[512 + Y] = A;
				Back();
				return;
			}
		}
		Y = R[(byte)(151 + X)];
		X = 1;
		A = R[18];
		A &= 4;
		if (A == 0)
		{
			X = 65;
		}
		A = X;
		R[514 + Y] = A;
		X = R[16];
		_n = (_z = X);
		At_499D0();
	}

	private void At_499D0()
	{
		Back();
	}

	private void EnemyRoutinesBubbleSlowFast_499D1()
	{
		From(39379);
		EnemyStopsWhenHit_7DA02();
		if (_to != 39379)
		{
			return;
		}
		From(39382);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39382)
		{
			return;
		}
		From(39385);
		SimpleVerticalMovement_7DEC8();
		if (_to != 39385)
		{
			return;
		}
		From(39388);
		At_7DE3D();
		if (_to == 39388)
		{
			A = R[(byte)(168 + X)];
			A &= 16;
			_n = (_z = A);
			if (A == 0)
			{
				At_499F0();
				return;
			}
			A = R[1907];
			_n = (_z = A);
			At_499E6();
		}
	}

	private void At_499E6()
	{
		C = true;
		Sub(1);
		_n = (_z = A);
		if (!C)
		{
			A = 0;
			_n = (_z = A);
		}
		R[1907] = A;
		At_499F0();
	}

	private void At_499F0()
	{
		A = R[1871];
		A |= 128;
		_n = (_z = A);
		R[1871] = A;
		From(39418);
		LinkCollisionDetection_7D6C1();
		if (_to != 39418)
		{
			return;
		}
		A = R[201];
		A &= 12;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(168 + X)];
			A &= 3;
			_n = (_z = A);
			if (A == 0)
			{
				goto IL_012e;
			}
		}
		From(39433);
		ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
		if (_to != 39433)
		{
			return;
		}
		From(39436);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39436)
		{
			return;
		}
		goto IL_012e;
		IL_022c:
		Back();
		return;
		IL_012e:
		A = R[201];
		A &= 240;
		if (A == 0)
		{
			A = R[(byte)(168 + X)];
			A &= 12;
			_n = (_z = A);
			if (A == 0)
			{
				goto IL_022c;
			}
		}
		A = R[1406 + X];
		A ^= byte.MaxValue;
		C = false;
		Add(1);
		_n = (_z = A);
		R[1406 + X] = A;
		From(39462);
		SimpleVerticalMovement_7DEC8();
		if (_to != 39462)
		{
			return;
		}
		goto IL_022c;
	}

	private void EnemyInitRoutinesGenerator_49A28()
	{
		Y = 5;
		while (true)
		{
			C = Y >= R[16];
			if (Y != R[16])
			{
				A = R[182 + Y];
				if (A != 0)
				{
					A = R[161 + Y];
					C = A >= R[(byte)(161 + X)];
					if (A == R[(byte)(161 + X)])
					{
						break;
					}
				}
			}
			Y--;
			_n = (_z = Y);
			if (Y >= 128)
			{
				Back();
				return;
			}
		}
		A = Y;
		X = A;
		_n = (_z = X);
		From(39490);
		At_7DD3D();
		if (_to == 39490)
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void At_49A46()
	{
		A = R[18];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (!C)
		{
			From(39501);
			SpawnNewProjectile_7DBCE();
			if (_to != 39501)
			{
				return;
			}
			if (!C)
			{
				A = 12;
				R[135 + Y] = A;
				A = R[1307 + X];
				A &= 31;
				Add(R[(byte)(42 + X)]);
				Sub(6);
				R[48 + Y] = A;
				A = R[1308 + X];
				A &= 15;
				Sub(8);
				Add(R[(byte)(78 + X)]);
				R[84 + Y] = A;
				A = 16;
				_n = (_z = A);
				R[119 + Y] = A;
			}
		}
		Back();
	}

	private void EnemyInitRoutinesCrystalSlotAndCrystal_49A73()
	{
		X = 3;
		_n = (_z = X);
		From(39543);
		At_7C2A6();
		if (_to == 39543)
		{
			X = R[16];
			C = A >= 0;
			if (A == 0)
			{
				A = 21;
				R[(byte)(161 + X)] = A;
			}
			A = 98;
			R[(byte)(42 + X)] = A;
			A = 124;
			_n = (_z = A);
			R[(byte)(78 + X)] = A;
			Back();
		}
	}

	private void EnemyRoutinesCrystal_49A8B()
	{
		A = R[201];
		A &= 8;
		_n = (_z = A);
		if (A == 0)
		{
			Y = R[(byte)(145 + X)];
			A = R[(byte)(42 + X)];
			R[512 + Y] = A;
			A = 61;
			R[513 + Y] = A;
			A = R[18];
			A &= 3;
			R[514 + Y] = A;
			A = R[205];
			_n = (_z = A);
			R[515 + Y] = A;
		}
		Back();
	}

	private void EnemyRoutinesCrystalSlot_49AD4()
	{
		From(39638);
		At_49B95();
		if (_to != 39638)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			From(39645);
			EnemyRoutinesCrystal_49A8B();
			if (_to != 39645)
			{
				return;
			}
		}
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		From(39650);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void RelatedToPlacingCrystalOntoStatue_49AEB()
	{
		A = R[201];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1940];
			_n = (_z = A);
			if (A != 0)
			{
				From(39670);
				At_7E4D9();
				if (_to != 39670)
				{
					return;
				}
				A = R[(byte)(168 + X)];
				A &= 16;
				_n = (_z = A);
				if (A != 0)
				{
					A = R[167];
					A &= 4;
					_n = (_z = A);
					if (A != 0)
					{
						R[(byte)(175 + X)]++;
						R[222]++;
						A = 3;
						R[128] = A;
						A = 160;
						R[(byte)(42 + X)] = A;
						R[1940]--;
						A = 8;
						R[239] = A;
						A = 128;
						R[235] = A;
						A = R[1798];
						if (A != 0)
						{
							C = false;
							AddOnly(2);
						}
						C = true;
						Add(R[1388]);
						Y = A;
						_n = (_z = Y);
						Write(1932 + Y, A);
					}
				}
			}
		}
		Back();
	}

	private void CrystalFlyingUp_49B2B()
	{
		R[(byte)(42 + X)]--;
		A = R[(byte)(42 + X)];
		R[(byte)(129 + X)] = A;
		C = A >= 98;
		_n = (_z = (byte)(A - 98));
		if (A == 98)
		{
			R[1895] = A;
			R[(byte)(175 + X)]++;
			A = 64;
			R[235] = A;
			A = 2;
			R[236] = A;
			A = 0;
			_n = (_z = A);
			R[112] = A;
		}
		Back();
	}

	private void At_49B47()
	{
		Y = R[2043];
		_n = (_z = Y);
		if (Y == 0)
		{
			Y--;
			R[1804] = Y;
			R[1805] = Y;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		Back();
	}

	private void At_49B56()
	{
		A = R[1804];
		A |= R[1805];
		_n = (_z = A);
		if (A != 0)
		{
			At_49B88();
			return;
		}
		R[222] = A;
		A = R[1905];
		C = true;
		Sub(R[1910]);
		R[1878] = A;
		A = R[1904];
		Sub(R[1909]);
		R[1877] = A;
		Y = R[(byte)(188 + X)];
		Y++;
		A = 213;
		Write(Word(214) + Y, A);
		A = 21;
		R[(byte)(161 + X)] = A;
		X = 2;
		R[235] = X;
		X++;
		_n = (_z = X);
		From(39813);
		SetItemRAMBitTo0Bits03_7C295();
		if (_to == 39813)
		{
			At_49B86();
		}
	}

	private void At_49B86()
	{
		X = R[16];
		_n = (_z = X);
		At_49B88();
	}

	private void At_49B88()
	{
		Back();
	}

	private void At_49B95()
	{
		A = R[1895];
		_n = (_z = A);
		if (A != 0)
		{
			R[1895]--;
			Y = 7;
			do
			{
				A = Read(39821 + Y);
				R[770 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = R[1895];
			if (A == 0)
			{
				A = Read(31030);
				R[774] = A;
				A = Read(31032);
				R[776] = A;
				A = Read(31031);
				if (A != 0)
				{
					goto IL_0148;
				}
			}
			A &= 3;
			Y = A;
			A = Read(39817 + Y);
			goto IL_0148;
		}
		goto IL_0188;
		IL_0148:
		R[775] = A;
		A = 7;
		_n = (_z = A);
		R[769] = A;
		goto IL_0188;
		IL_0188:
		Back();
	}

	private void EnemyRoutinesEnergyBallShooterLeftRight_49BDD()
	{
		A = R[18];
		A &= 31;
		A |= R[201];
		_n = (_z = A);
		if (A != 0)
		{
			At_49C3E();
		}
		else
		{
			At_49BE5();
		}
	}

	private void At_49BE5()
	{
		From(39911);
		SpawnNewProjectile_7DBCE();
		if (_to != 39911)
		{
			return;
		}
		if (C)
		{
			At_49C3E();
			return;
		}
		R[5] = Y;
		A = R[(byte)(96 + X)];
		_n = (_z = A);
		Push(A);
		From(39921);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 39921)
		{
			return;
		}
		A = Pull();
		R[(byte)(96 + X)] = A;
		Y++;
		A = Y;
		Y = R[5];
		C = A >= R[(byte)(96 + X)];
		if (A == R[(byte)(96 + X)])
		{
			R[102 + Y] = A;
			A = R[15];
			if (A >= 128)
			{
				A ^= byte.MaxValue;
			}
			Sub(20);
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			C = A >= 8;
			if (A < 8)
			{
				X = A;
				A = Read(39893 + X);
				R[1412 + Y] = A;
				A = Read(39885 + X);
				X = R[(byte)(102 + Y)];
				X--;
				if (X != 0)
				{
					A ^= byte.MaxValue;
				}
				R[119 + Y] = A;
				X = R[16];
				A = R[(byte)(42 + X)];
				Add(5);
				R[48 + Y] = A;
				A = R[(byte)(78 + X)];
				Add(4);
				R[84 + Y] = A;
				A = R[(byte)(60 + X)];
				R[66 + Y] = A;
				A = 1;
				_n = (_z = A);
				R[135 + Y] = A;
				At_49C3E();
				return;
			}
		}
		A = 0;
		_n = (_z = A);
		R[135 + Y] = A;
		Back();
	}

	private void At_49C3E()
	{
		Back();
	}

	private void At_49C45()
	{
		R[0] = A;
		Y = 0;
		A = R[(byte)(194 + X)];
		C = false;
		do
		{
			Sub(R[0]);
			Y++;
		}
		while (C);
		X = 28;
		A = 112;
		R[0] = A;
		do
		{
			A = 112;
			Y--;
			if (Y < 128)
			{
				A = 110;
			}
			R[705 + X] = A;
			A = 1;
			R[706 + X] = A;
			A = 16;
			R[707 + X] = A;
			A = R[0];
			R[704 + X] = A;
			Add(248);
			R[0] = A;
			X--;
			X--;
			X--;
			X--;
		}
		while (X < 128);
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutinesIronKnuckle_49C8C()
	{
		From(40078);
		Display_7EF11();
		if (_to != 40078)
		{
			return;
		}
		A = R[(byte)(161 + X)];
		C = A >= 24;
		if (A < 24)
		{
			A = 26;
		}
		R[223] = A;
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			A &= 1;
			if (A == 0)
			{
				A = R[223];
				C = A >= 26;
				_n = (_z = (byte)(A - 26));
				if (A == 26)
				{
					From(40105);
					SpawnNewProjectile_7DBCE();
					if (_to != 40105)
					{
						return;
					}
					if (!C)
					{
						A = 5;
						R[135 + Y] = A;
						A = R[(byte)(129 + X)];
						C = (A & 1) != 0;
						A >>= 1;
						A &= 1;
						X = A;
						A = Read(40066 + X);
						X = R[16];
						Add(R[(byte)(42 + X)]);
						_n = (_z = A);
						R[48 + Y] = A;
						if (_z != 0)
						{
							goto IL_0320;
						}
					}
				}
				From(40133);
				At_7E563();
				if (_to != 40133)
				{
					return;
				}
			}
			A = R[1284 + X];
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(129 + X)]++;
				A = R[(byte)(129 + X)];
				C = A >= 3;
				if (A != 3)
				{
					C = A >= 5;
					if (A < 5)
					{
						A = 16;
						_n = (_z = A);
						R[1284 + X] = A;
						goto IL_0356;
					}
				}
				goto IL_0320;
			}
		}
		goto IL_0356;
		IL_0356:
		From(40165);
		At_7E617();
		if (_to != 40165)
		{
			return;
		}
		From(40168);
		At_7EA32();
		if (_to != 40168)
		{
			return;
		}
		Y = 1;
		X++;
		_n = (_z = X);
		From(40174);
		At_7F27D();
		if (_to != 40174)
		{
			return;
		}
		X = R[16];
		A = R[(byte)(26 + X)];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A >= 2)
		{
			At_7DD3D();
			return;
		}
		A = R[201];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[(byte)(168 + X)];
			A &= 15;
			_n = (_z = A);
			R[(byte)(168 + X)] = A;
			From(40200);
			At_7DE6C();
			if (_to != 40200)
			{
				return;
			}
		}
		else
		{
			From(40206);
			At_7E48B();
			if (_to != 40206)
			{
				return;
			}
			From(40209);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to != 40209)
			{
				return;
			}
			From(40212);
			At_7E4D9();
			if (_to != 40212)
			{
				return;
			}
		}
		From(40215);
		LinkCollisionDetection_7D6C1();
		if (_to != 40215)
		{
			return;
		}
		From(40218);
		Gravity_7DEBE();
		if (_to != 40218)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(40227);
			FloorYPosition_7DAC1();
			if (_to != 40227)
			{
				return;
			}
		}
		From(40230);
		At_49E17();
		if (_to != 40230)
		{
			return;
		}
		A = R[1038 + X];
		if (A == 2)
		{
			A = R[1307 + X];
			A &= 3;
			A |= 4;
			R[1025 + X] = A;
		}
		A = R[(byte)(161 + X)];
		if (A >= 24)
		{
			A = R[201];
			A &= 12;
			if (A != 0)
			{
				goto IL_075a;
			}
		}
		A = R[(byte)(42 + X)];
		C = true;
		Sub(R[41]);
		if (C)
		{
			C = A >= 42;
			if (A < 42)
			{
				A = R[245];
				_n = (_z = A);
				At_49D54();
				return;
			}
		}
		goto IL_075a;
		IL_075a:
		A = R[(byte)(175 + X)];
		C = (A & 1) != 0;
		A >>= 1;
		if (!C)
		{
			A = R[1284 + X];
			_n = (_z = A);
			if (A == 0)
			{
				From(40442);
				At_49E0F();
				if (_to != 40442)
				{
					return;
				}
			}
			Y = R[(byte)(96 + X)];
			A = Read(40063 + Y);
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			Back();
			return;
		}
		A = 0;
		R[(byte)(113 + X)] = A;
		A = R[1284 + X];
		_n = (_z = A);
		if (A != 0)
		{
			At_49E16();
			return;
		}
		From(40462);
		ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
		if (_to == 40462)
		{
			At_49E0F();
		}
		return;
		IL_0320:
		A = 0;
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		goto IL_0356;
	}

	private void At_49D54()
	{
		A &= 64;
		if (A != 0)
		{
			Y = R[223];
			A = R[1307 + X];
			A &= Read(40037 + Y);
			if (A != 0)
			{
				A = R[23];
				R[1092 + X] = A;
			}
		}
		A = R[41];
		C = A >= R[(byte)(42 + X)];
		_n = (_z = (byte)(A - R[(byte)(42 + X)]));
		if (A != R[(byte)(42 + X)])
		{
			Y = 1;
			C = false;
			Add(10);
			C = A >= R[(byte)(42 + X)];
			if (A >= R[(byte)(42 + X)])
			{
				Y--;
			}
			A = Y;
			_n = (_z = A);
			R[1092 + X] = A;
		}
		From(40317);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to == 40317)
		{
			A = Read(40064 + Y);
			C = (A & 0x80) != 0;
			A <<= 1;
			R[(byte)(113 + X)] = A;
			Y = R[223];
			A = R[15];
			Add(Read(40044 + Y));
			T = Read(40048 + Y);
			C = A >= T;
			_n = (_z = (byte)(A - T));
			if (!C)
			{
				At_49D91();
			}
			else
			{
				Back();
			}
		}
	}

	private void At_49D91()
	{
		Y = R[112];
		if (Y == 0)
		{
			Y = 8;
			A = R[18];
			A &= 64;
			if (A == 0)
			{
				Y = 248;
			}
		}
		R[(byte)(113 + X)] = Y;
		A = Y;
		Y = R[223];
		C = Y >= 26;
		if (Y != 26)
		{
			Y = R[1145];
			if (Y != 0)
			{
				goto IL_0141;
			}
		}
		C = (A & 0x80) != 0;
		A <<= 1;
		_c = (R[(byte)(113 + X)] & 1) != 0;
		R[(byte)(113 + X)] = (byte)((uint)(R[(byte)(113 + X)] >> 1) | (C ? 128u : 0u));
		C = _c;
		goto IL_0141;
		IL_032b:
		R[(byte)(129 + X)] = Y;
		A = 24;
		_n = (_z = A);
		R[1284 + X] = A;
		goto IL_037b;
		IL_037b:
		Back();
		return;
		IL_0141:
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1025 + X];
			if (A != 0)
			{
				R[1025 + X]--;
			}
			else
			{
				A = 63;
				R[(byte)(175 + X)]++;
				A &= R[(byte)(175 + X)];
				_n = (_z = A);
				if (A != 0)
				{
					goto IL_037b;
				}
				A = R[1307 + X];
				A &= 15;
				if (A == 0)
				{
					A = 224;
					R[(byte)(175 + X)] = A;
				}
			}
			Y = 1;
			A = R[1307 + X];
			C = (A & 1) != 0;
			A >>= 1;
			if (!C)
			{
				A &= 2;
				Y = A;
				Y++;
				if (Y != 0)
				{
					goto IL_032b;
				}
			}
			A = R[23];
			if (A == 0)
			{
				Y++;
				Y++;
			}
			goto IL_032b;
		}
		goto IL_037b;
	}

	private void At_49E0F()
	{
		A = 80;
		R[1284 + X] = A;
		R[(byte)(175 + X)]++;
		_n = (_z = R[(byte)(175 + X)]);
		At_49E16();
	}

	private void At_49E16()
	{
		Back();
	}

	private void At_49E17()
	{
		A = R[1086 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_49E2C();
			return;
		}
		R[1086 + X]--;
		_n = (_z = R[1086 + X]);
		if (R[1086 + X] >= 128)
		{
			R[1086 + X]++;
			R[1086 + X]++;
			_n = (_z = R[1086 + X]);
		}
		R[(byte)(113 + X)] = A;
		From(40491);
		At_7EA32();
		if (_to == 40491)
		{
			At_49E2C();
		}
	}

	private void At_49E2C()
	{
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			At_49E16();
		}
		else
		{
			SimpleHorizontalMovement_7DEB8();
		}
	}

	private void EnemyRoutines1IronKnuckle_49E45()
	{
		A = R[1092 + X];
		Y = 0;
		C = (A & 0x80) != 0;
		A <<= 1;
		if (A == 0)
		{
			Y = 8;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		if (A != 0)
		{
			A = R[(byte)(113 + X)];
			if (A != 0)
			{
				if (A >= 128)
				{
					A ^= byte.MaxValue;
				}
				C = A >= 15;
				A = 8;
				if (C)
				{
					C = (A & 1) != 0;
					A >>= 1;
				}
				A &= R[18];
				if (A == 0)
				{
					Y++;
					Y++;
					Y++;
					Y++;
				}
			}
		}
		A = Y;
		Y = R[(byte)(145 + X)];
		X = A;
		_n = (_z = X);
		From(40562);
		At_7F1F4();
		if (_to != 40562)
		{
			return;
		}
		From(40565);
		At_7F0D7();
		if (_to != 40565)
		{
			return;
		}
		A = R[201];
		_n = (_z = A);
		if (A != 0)
		{
			At_49E16();
			return;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_49E16();
			return;
		}
		R[6] = A;
		X = A;
		A = R[0];
		AddOnly(Read(40512 + X));
		R[0] = A;
		A = R[2];
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			X++;
			X++;
			X++;
			X++;
		}
		A = Read(40504 + X);
		X = R[16];
		R[7] = Y;
		Y = R[1284 + X];
		C = Y >= 3;
		if (Y >= 3)
		{
			C = Y >= 13;
			if (Y < 13)
			{
				C = (A & 0x80) != 0;
				A <<= 1;
			}
		}
		Add(R[1]);
		R[1] = A;
		Y = R[7];
		X = R[6];
		C = X >= 4;
		if (X == 4)
		{
			A = R[3];
			A |= 128;
			R[3] = A;
		}
		A = Read(40500 + X);
		X = A;
		_n = (_z = X);
		At_49EBA();
	}

	private void At_49EBA()
	{
		At_7F0D7();
	}

	private void EnemyRoutinesTinsuitGenerator_49EC1()
	{
		From(40643);
		EnemyRoutinesMauGenerator_4B861();
		if (_to == 40643)
		{
			if (!C)
			{
				X = R[0];
				A = 176;
				R[(byte)(42 + X)] = A;
				A = 12;
				R[(byte)(161 + X)] = A;
				A = R[1307 + X];
				A &= 2;
				Add(R[(byte)(96 + X)]);
				Y = A;
				A = Read(40636 + Y);
				R[(byte)(113 + X)] = A;
				X = R[16];
				_n = (_z = X);
			}
			Back();
		}
	}

	private void CodeRts2_4AAAD()
	{
		Back();
	}

	private void EnemyRoutinesFallingBlockGenerator_4AB98()
	{
		A = R[201];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[16];
			Push(A);
			A = R[18];
			A &= 15;
			if (A == 0)
			{
				X = 5;
				while (true)
				{
					A = R[(byte)(182 + X)];
					if (A != 0)
					{
						goto IL_00a0;
					}
					goto IL_00cc;
					IL_00cc:
					A = R[1307 + X];
					A &= 240;
					C = A >= 96;
					if (A >= 96)
					{
						R[(byte)(78 + X)] = A;
						R[(byte)(182 + X)]++;
						A = 9;
						R[(byte)(161 + X)] = A;
						A = byte.MaxValue;
						R[(byte)(188 + X)] = A;
						R[(byte)(194 + X)] = A;
						A = 31;
						R[(byte)(42 + X)] = A;
						A = 1;
						_n = (_z = A);
						R[(byte)(26 + X)] = A;
						R[(byte)(60 + X)] = A;
						From(43987);
						At_7DAC7();
						if (_to != 43987)
						{
							return;
						}
						R[(byte)(175 + X)] = A;
						R[16] = X;
						From(43994);
						At_7EA32();
						if (_to == 43994)
						{
							A = R[(byte)(168 + X)];
							A &= 4;
							_n = (_z = A);
							if (A == 0)
							{
								break;
							}
							From(44003);
							At_7DD3D();
							if (_to == 44003)
							{
								break;
							}
						}
						return;
					}
					goto IL_00a0;
					IL_00a0:
					X--;
					if (X < 128)
					{
						continue;
					}
					if (X >= 128)
					{
						break;
					}
					goto IL_00cc;
				}
			}
			A = Pull();
			R[16] = A;
			X = A;
			_n = (_z = X);
		}
		Back();
	}

	private void EnemyRoutinesFallingBlock_4ABE9()
	{
		A = 0;
		R[1038 + X] = A;
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			R[(byte)(42 + X)]++;
			R[(byte)(175 + X)]++;
			C = A >= 16;
			_n = (_z = (byte)(A - 16));
			if (A == 16)
			{
				RemoveEnemyOrItem_7DD47();
				return;
			}
		}
		else
		{
			From(44034);
			Gravity_7DEBE();
			if (_to != 44034)
			{
				return;
			}
			From(44037);
			At_7EA32();
			if (_to != 44037)
			{
				return;
			}
			From(44040);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to != 44040)
			{
				return;
			}
			From(44043);
			At_7E4D9();
			if (_to != 44043)
			{
				return;
			}
			A = R[(byte)(168 + X)];
			A &= 48;
			if (A != 0)
			{
				A &= 16;
				_n = (_z = A);
				if (A != 0)
				{
					From(44056);
					LinkHitRoutine_7E2EF();
					if (_to != 44056)
					{
						return;
					}
				}
				R[(byte)(175 + X)]++;
				A = 4;
				R[237] = A;
			}
			A = R[(byte)(168 + X)];
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				A = 2;
				_n = (_z = A);
				R[237] = A;
				From(44075);
				RemoveEnemyOrItem_7DD47();
				if (_to == 44075)
				{
					Y = R[1099];
					A = Read(34078);
					Write(Word(218) + Y, A);
					A = R[(byte)(42 + X)];
					A &= 248;
					R[2] = A;
					A = R[(byte)(78 + X)];
					R[3] = A;
					A = 8;
					R[0] = A;
					A = R[2];
					C = (A & 0x80) != 0;
					A <<= 1;
					R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
					C = (A & 0x80) != 0;
					A <<= 1;
					R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
					A &= 224;
					R[1] = A;
					A = R[3];
					A >>= 1;
					A >>= 1;
					A >>= 1;
					A |= R[1];
					R[1] = A;
					X = R[16];
					A = R[(byte)(60 + X)];
					A &= 1;
					A <<= 1;
					C = (A & 0x80) != 0;
					A <<= 1;
					A |= R[0];
					X = R[769];
					R[770 + X] = A;
					Push(A);
					A = R[1];
					R[771 + X] = A;
					Add(32);
					R[776 + X] = A;
					A = Pull();
					Add(0);
					R[775 + X] = A;
					A = 2;
					R[772 + X] = A;
					R[777 + X] = A;
					A = 186;
					R[773 + X] = A;
					A = 188;
					R[774 + X] = A;
					A = 187;
					R[778 + X] = A;
					A = 189;
					R[779 + X] = A;
					A = byte.MaxValue;
					R[780 + X] = A;
					A = X;
					Add(10);
					R[769] = A;
					X = R[16];
					_n = (_z = X);
					Back();
				}
				return;
			}
		}
		Display_7EF11();
	}

	private void At_4ACA2()
	{
		X = 192;
		A = R[2];
		A ^= 3;
		_n = (_z = A);
		R[2] = A;
		At_7F0D7();
	}

	private void At_4ACAD()
	{
		A = R[41];
		Sub(36);
		R[(byte)(42 + X)] = A;
		Y = R[95];
		A = R[1836];
		Add(Read(44240 + Y));
		R[(byte)(78 + X)] = A;
		A = R[1834];
		Add(0);
		R[(byte)(60 + X)] = A;
		A = Read(44242 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(44235);
		At_7DAC7();
		if (_to == 44235)
		{
			R[(byte)(175 + X)] = A;
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		}
	}

	private void At_4ACDA()
	{
		A = R[201];
		A &= 12;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1481];
			_n = (_z = A);
			if (A != 0)
			{
				Back();
				return;
			}
			From(44263);
			At_4ACAD();
			if (_to != 44263)
			{
				return;
			}
		}
		From(44266);
		EnemyStopsWhenHit_7DA02();
		if (_to != 44266)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		A &= 1;
		Y = A;
		A = R[1406 + X];
		C = false;
		Add(Read(44245 + Y));
		R[1406 + X] = A;
		T = Read(44247 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z == 0)
		{
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		From(44291);
		SimpleVerticalMovement_7DEC8();
		if (_to != 44291)
		{
			return;
		}
		From(44294);
		SimpleHorizontalMovement_7DEB8();
		if (_to == 44294)
		{
			From(44297);
			At_7DE40();
			if (_to == 44297)
			{
				LinkCollisionDetection_7D6C1();
			}
		}
	}

	private void At_4AD0D()
	{
		A = R[1100 + X];
		if (A != 0)
		{
			R[1100 + X]--;
			_n = (_z = R[1100 + X]);
			if (R[1100 + X] < 128)
			{
				RelatedToHelmetheadMaybe1_4AD90();
				return;
			}
		}
		A = X;
		C = false;
		Add(6);
		X = A;
		_n = (_z = X);
		From(44318);
		ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
		if (_to == 44318)
		{
			X = R[16];
			A = 128;
			_n = (_z = A);
			R[1100 + X] = A;
			RelatedToHelmetheadMaybe1_4AD90();
		}
	}

	private void RelatedToHelmetheadMaybe0_4AD29()
	{
		A = R[1100 + X];
		_n = (_z = A);
		if (A != 0)
		{
			RelatedToHelmetheadMaybe1_4AD90();
			return;
		}
		A = R[1118 + X];
		X = A;
		R[17] = X;
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			RelatedToHelmetheadMaybe1_4AD90();
			return;
		}
		A = R[(byte)(182 + X)];
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A != 1)
		{
			RelatedToHelmetheadMaybe1_4AD90();
			return;
		}
		A = R[(byte)(78 + X)];
		Sub(R[1836]);
		_n = (_z = A);
		R[205] = A;
		From(44359);
		At_7E942();
		if (_to != 44359)
		{
			return;
		}
		Y = 3;
		do
		{
			A = R[4 + Y];
			R[Y] = A;
			Y--;
		}
		while (Y < 128);
		X = R[16];
		_n = (_z = X);
		From(44375);
		At_7E469();
		if (_to != 44375)
		{
			return;
		}
		From(44378);
		IdemMaybe_7E9F9();
		if (_to != 44378)
		{
			return;
		}
		if (!C)
		{
			RelatedToHelmetheadMaybe1_4AD90();
			return;
		}
		From(44383);
		At_4ADA4();
		if (_to != 44383)
		{
			return;
		}
		A = R[16];
		Push(A);
		X = R[17];
		R[16] = X;
		Y = 1;
		_n = (_z = Y);
		R[11] = Y;
		From(44397);
		At_7E726();
		if (_to != 44397)
		{
			return;
		}
		A = Pull();
		R[16] = A;
		X = R[17];
		A = R[(byte)(161 + X)];
		C = A >= 34;
		if (A == 34)
		{
			A = 1;
			C = A >= R[(byte)(182 + X)];
			if (A != R[(byte)(182 + X)])
			{
				R[(byte)(182 + X)] = A;
				A = byte.MaxValue;
				Write(28223, A);
				R[1284 + X] = A;
				C = (A & 1) != 0;
				A >>= 1;
				R[1038 + X] = A;
			}
		}
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void RelatedToHelmetheadMaybe1_4AD90()
	{
		X = R[16];
		_n = (_z = X);
		if (X < 128)
		{
			At_4ADB4();
		}
		else
		{
			At_4AD94();
		}
	}

	private void At_4AD94()
	{
		From(44438);
		At_4BEF6();
		if (_to != 44438)
		{
			return;
		}
		From(44441);
		At_7EA1C();
		if (_to == 44441)
		{
			if (C)
			{
				At_4ADA4();
			}
			else if (!C)
			{
				At_4ADBF();
			}
			else
			{
				At_4AD9E();
			}
		}
	}

	private void At_4AD9E()
	{
		A = R[(byte)(48 + X)];
		C = A >= 197;
		_n = (_z = (byte)(A - 197));
		if (A < 197)
		{
			At_4ADBF();
		}
		else
		{
			At_4ADA4();
		}
	}

	private void At_4ADA4()
	{
		A = 242;
		_n = (_z = A);
		if (A != 0)
		{
			At_4ADD4();
		}
		else
		{
			At_4ADA8();
		}
	}

	private void At_4ADA8()
	{
		Y = 2;
		A = R[(byte)(119 + X)];
		if (A < 128)
		{
			Y--;
		}
		A = Y;
		C = A >= R[(byte)(102 + X)];
		_n = (_z = (byte)(A - R[(byte)(102 + X)]));
		if (A != R[(byte)(102 + X)])
		{
			At_4ADB9();
		}
		else
		{
			At_4ADB4();
		}
	}

	private void At_4ADB4()
	{
		A = 254;
		_n = (_z = A);
		R[1412 + X] = A;
		At_4ADB9();
	}

	private void At_4ADB9()
	{
		R[1412 + X]++;
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_4ADBF();
	}

	private void At_4ADBF()
	{
		From(44481);
		At_7DED4();
		if (_to != 44481)
		{
			return;
		}
		A = R[202];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A &= 240;
			_n = (_z = A);
			if (A != 0)
			{
				At_4ADD2();
				return;
			}
			A = R[(byte)(135 + X)];
			C = A >= 8;
			_n = (_z = (byte)(A - 8));
			if (A == 8)
			{
				At_4ADD6();
			}
			else
			{
				At_4ADD2();
			}
			return;
		}
		From(44505);
		Code996A_4996A();
		if (_to == 44505)
		{
			From(44508);
			At_7E48A();
			if (_to == 44508)
			{
				At_7E3B9();
			}
		}
	}

	private void At_4ADD2()
	{
		A = 0;
		_n = (_z = A);
		At_4ADD4();
	}

	private void At_4ADD4()
	{
		R[(byte)(135 + X)] = A;
		At_4ADD6();
	}

	private void At_4ADD6()
	{
		Back();
	}

	private void At_4ADE0()
	{
		R[(byte)(119 + X)]--;
		_n = (_z = R[(byte)(119 + X)]);
		if (R[(byte)(119 + X)] == 0)
		{
			At_4ADD2();
			return;
		}
		Y = R[(byte)(151 + X)];
		A = R[(byte)(48 + X)];
		R[0] = A;
		A = 2;
		R[2] = A;
		A >>= 1;
		R[3] = A;
		C = (A & 1) != 0;
		A >>= 1;
		R[201] = A;
		A = R[(byte)(84 + X)];
		Sub(R[1836]);
		R[1] = A;
		A = R[(byte)(119 + X)];
		X = 0;
		C = A >= 8;
		_n = (_z = (byte)(A - 8));
		if (A < 8)
		{
			X = 2;
			_n = (_z = X);
		}
		From(44554);
		At_7F0C6();
		if (_to == 44554)
		{
			A = 65;
			_n = (_z = A);
			R[510 + Y] = A;
			At_4AE10();
		}
	}

	private void At_4AE10()
	{
		Back();
	}

	private void At_4AE11()
	{
		A = R[18];
		A &= 3;
		Y = R[(byte)(119 + X)];
		if (Y < 128)
		{
			A |= 64;
		}
		Y = R[151 + X];
		_n = (_z = Y);
		if (Y != 0)
		{
			At_4AE43();
		}
		else
		{
			At_4AE20();
		}
	}

	private void At_4AE20()
	{
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = true;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 131;
		_n = (_z = A);
		if (A != 0)
		{
			At_4AE43();
		}
		else
		{
			Lost(44588);
		}
	}

	private void At_4AE30()
	{
		A = R[18];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A &= 3;
		Y = R[(byte)(102 + X)];
		Y--;
		if (Y == 0)
		{
			A ^= 3;
		}
		Y = A;
		A = Read(44588 + Y);
		Y = R[(byte)(151 + X)];
		_n = (_z = Y);
		At_4AE43();
	}

	private void At_4AE43()
	{
		R[514 + Y] = A;
		At_4AE46();
	}

	private void At_4AE46()
	{
		Back();
	}

	private void At_4AE4F()
	{
		A = 0;
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		From(44629);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 44629)
		{
			return;
		}
		R[(byte)(175 + X)]--;
		A = R[(byte)(175 + X)];
		if (A >= 192)
		{
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				At_4AE46();
			}
			else
			{
				Display_7EF11();
			}
			return;
		}
		C = A >= 176;
		if (A == 176)
		{
			A = 0;
			_n = (_z = A);
			From(44652);
			At_4AED3();
			if (_to != 44652)
			{
				return;
			}
		}
		A = R[(byte)(175 + X)];
		C = A >= 64;
		_n = (_z = (byte)(A - 64));
		if (A < 64)
		{
			At_4AEBD();
			return;
		}
		C = A >= 128;
		_n = (_z = (byte)(A - 128));
		if (A >= 128)
		{
			At_4AEB2();
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (!C)
		{
			At_4AEBA();
		}
		else
		{
			Back();
		}
	}

	private void At_4AE7B()
	{
		From(44669);
		At_4B20D();
		if (_to != 44669)
		{
			return;
		}
		From(44672);
		At_4B1E9();
		if (_to != 44672)
		{
			return;
		}
		A = 2;
		_n = (_z = A);
		From(44677);
		At_49C45();
		if (_to != 44677)
		{
			return;
		}
		A = 0;
		_n = (_z = A);
		R[(byte)(129 + X)] = A;
		From(44684);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 44684)
		{
			return;
		}
		R[(byte)(175 + X)]--;
		A = R[(byte)(175 + X)];
		if (A >= 240)
		{
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				At_4AE46();
			}
			else
			{
				Display_7EF11();
			}
			return;
		}
		C = A >= 232;
		if (A == 232)
		{
			A = 2;
			_n = (_z = A);
			From(44707);
			At_4AED3();
			if (_to != 44707)
			{
				return;
			}
		}
		A = R[(byte)(175 + X)];
		C = A >= 208;
		_n = (_z = (byte)(A - 208));
		if (A < 208)
		{
			At_4AEBD();
			return;
		}
		C = A >= 224;
		_n = (_z = (byte)(A - 224));
		if (A >= 224)
		{
			At_4AEB2();
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (!C)
		{
			At_4AEBA();
		}
		else
		{
			Back();
		}
	}

	private void At_4AEB2()
	{
		R[(byte)(129 + X)]++;
		_n = (_z = R[(byte)(129 + X)]);
		From(44726);
		At_7E4D9();
		if (_to == 44726)
		{
			From(44729);
			LinkCollisionDetection_7D6C1();
			if (_to == 44729)
			{
				At_4AEBA();
			}
		}
	}

	private void At_4AEBA()
	{
		Display_7EF11();
	}

	private void At_4AEBD()
	{
		A = 0;
		R[1038 + X] = A;
		R[(byte)(175 + X)] = A;
		A = R[1307 + X];
		C = A >= 224;
		if (A >= 224)
		{
			C = (A & 1) != 0;
			A >>= 1;
		}
		R[(byte)(78 + X)] = A;
		A = 1;
		_n = (_z = A);
		R[(byte)(60 + X)] = A;
		Back();
	}

	private void At_4AED3()
	{
		R[0] = A;
		A = R[201];
		_n = (_z = A);
		if (A != 0)
		{
			At_4AF11();
			return;
		}
		From(44763);
		SpawnNewProjectile_7DBCE();
		if (_to == 44763)
		{
			A = R[0];
			_n = (_z = A);
			if (C)
			{
				At_4AF11();
				return;
			}
			Add(R[102 + Y]);
			X = A;
			R[1100 + Y] = A;
			A = Read(44614 + X);
			X = R[16];
			Add(R[(byte)(78 + X)]);
			R[84 + Y] = A;
			A = R[(byte)(60 + X)];
			X = R[(byte)(102 + Y)];
			Add(Read(44618 + X));
			R[66 + Y] = A;
			A = Read(44620 + X);
			R[119 + Y] = A;
			A = 9;
			R[135 + Y] = A;
			A = 192;
			R[48 + Y] = A;
			X = R[16];
			A = X;
			_n = (_z = A);
			R[1118 + Y] = A;
			At_4AF11();
		}
	}

	private void At_4AF11()
	{
		Back();
	}

	private void At_4AF12()
	{
		Y = 128;
		R[(byte)(145 + X)] = Y;
		A = Read(28199);
		_n = (_z = A);
		if (A >= 128)
		{
			A = 0;
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
		}
		EnemyRoutines1IronKnuckle_49E45();
	}

	private void At_4AF26()
	{
		A = R[(byte)(168 + X)];
		X = 34;
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[18];
			A &= 16;
			_n = (_z = A);
			if (A != 0)
			{
				X = 38;
				_n = (_z = X);
			}
		}
		From(44856);
		At_4B477();
		if (_to != 44856)
		{
			return;
		}
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_4AF11();
			return;
		}
		A = R[201];
		_n = (_z = A);
		if (A != 0)
		{
			At_4AF11();
			return;
		}
		A = R[(byte)(42 + X)];
		R[0] = A;
		A = R[(byte)(96 + X)];
		X = A;
		A = R[205];
		Add(Read(44833 + X));
		R[1] = A;
		X = 42;
		_n = (_z = X);
		At_7F0D7();
	}

	private void At_4AF55()
	{
		A = 240;
		_n = (_z = A);
		if (A != 0)
		{
			At_4AF5B();
		}
		else
		{
			At_4AF59();
		}
	}

	private void At_4AF59()
	{
		A = 224;
		_n = (_z = A);
		At_4AF5B();
	}

	private void At_4AF5B()
	{
		R[(byte)(113 + X)] = A;
		R[1406 + X] = A;
		Back();
	}

	private void At_4AF61()
	{
		A = R[201];
		_n = (_z = A);
		if (A == 0)
		{
			From(44903);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to != 44903)
			{
				return;
			}
			A = R[(byte)(168 + X)];
			A &= 32;
			_n = (_z = A);
			if (A != 0)
			{
				A = 17;
				R[(byte)(175 + X)] = A;
				A = 0;
				R[(byte)(194 + X)] = A;
				Y = 1;
				A = R[1307 + X];
				if (A >= 128)
				{
					A = 24;
					R[(byte)(194 + X)] = A;
					Y = 25;
				}
				R[(byte)(161 + X)] = Y;
				A = 8;
				R[1038 + X] = A;
				A = R[(byte)(78 + X)];
				Add(3);
				_n = (_z = A);
				R[(byte)(78 + X)] = A;
			}
		}
		Back();
	}

	private void At_4AF91()
	{
		X = 1;
		_n = (_z = X);
		From(44949);
		At_7C2A6();
		if (_to == 44949)
		{
			X = R[16];
			C = A >= 0;
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(182 + X)] = A;
				Back();
				return;
			}
			A = 172;
			R[(byte)(42 + X)] = A;
			A = R[128];
			Write(28199, A);
			R[1284 + X] = A;
			A = 2;
			R[(byte)(60 + X)] = A;
			A = 32;
			_n = (_z = A);
			R[(byte)(78 + X)] = A;
			At_4AFB3();
		}
	}

	private void At_4AFB3()
	{
		Back();
	}

	private void At_4AFBC()
	{
		A = R[1832];
		if (A != 0)
		{
			A = 9;
			_n = (_z = A);
			From(44997);
			At_49C45();
			if (_to != 44997)
			{
				return;
			}
		}
		A = R[1293];
		_n = (_z = A);
		if (A != 0)
		{
			At_4AFB3();
			return;
		}
		From(45005);
		Display_7EF11();
		if (_to != 45005)
		{
			return;
		}
		A = 4;
		_n = (_z = A);
		R[1092 + X] = A;
		From(45013);
		At_7E617();
		if (_to != 45013)
		{
			return;
		}
		A = R[18];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[18];
			A &= 16;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			Y = A;
			A = R[(byte)(42 + X)];
			Add(Read(44984 + Y));
			_n = (_z = A);
			R[(byte)(42 + X)] = A;
		}
		From(45038);
		At_4B20D();
		if (_to != 45038)
		{
			return;
		}
		From(45041);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 45041)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			A = 1;
			R[(byte)(182 + X)] = A;
			A = R[201];
			C = A >= 15;
			_n = (_z = (byte)(A - 15));
			if (A == 15)
			{
				At_7DD3D();
				return;
			}
		}
		else
		{
			From(45061);
			At_4B1E3();
			if (_to != 45061)
			{
				return;
			}
			From(45064);
			At_7E579();
			if (_to != 45064)
			{
				return;
			}
			A = R[(byte)(194 + X)];
			C = A >= 36;
			if (A >= 36)
			{
				A = R[(byte)(175 + X)];
				if (A != 0)
				{
					R[(byte)(175 + X)]--;
					C = A >= 16;
					_n = (_z = (byte)(A - 16));
					if (A == 16)
					{
						From(45145);
						DetermineEnemyFacingDirectionRelativeToLink_7DC91();
						if (_to != 45145)
						{
							return;
						}
					}
				}
				A = R[(byte)(96 + X)];
				_n = (_z = A);
				Push(A);
				From(45151);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 45151)
				{
					return;
				}
				A = Pull();
				R[(byte)(96 + X)] = A;
				Y++;
				A = Y;
				C = A >= R[(byte)(96 + X)];
				if (A != R[(byte)(96 + X)])
				{
					A = R[(byte)(113 + X)];
					C = false;
					Add(8);
					C = A >= 17;
					if (A < 17)
					{
						A = R[(byte)(175 + X)];
						if (A == 0)
						{
							A = 31;
							R[(byte)(175 + X)] = A;
						}
					}
				}
				A = R[1284 + X];
				if (A != 0)
				{
					A = R[18];
					C = (A & 0x80) != 0;
					A <<= 1;
					_n = (_z = A);
					At_4B082();
					return;
				}
				A = R[18];
				A &= 1;
				_n = (_z = A);
				if (A == 0)
				{
					A = R[(byte)(113 + X)];
					T = Read(44985 + Y);
					C = A >= T;
					_n = (_z = (byte)(A - T));
					if (_z != 0)
					{
						A = R[(byte)(113 + X)];
						C = false;
						Add(Read(44983 + Y));
						_n = (_z = A);
						R[(byte)(113 + X)] = A;
						if (_z == 0)
						{
							A = 83;
							_n = (_z = A);
							R[1284 + X] = A;
						}
					}
				}
				Back();
				return;
			}
			R[(byte)(129 + X)]++;
			A = R[(byte)(78 + X)];
			Add(24);
			R[81] = A;
			A = R[(byte)(60 + X)];
			Add(0);
			R[63] = A;
			A = R[(byte)(42 + X)];
			R[45] = A;
			A = R[(byte)(26 + X)];
			R[29] = A;
			A = 10;
			R[164] = A;
			A = 1;
			R[185] = A;
			R[1095] = A;
			A = 48;
			R[197] = A;
			A = byte.MaxValue;
			R[191] = A;
			A = 234;
			R[1409] = A;
			Y = R[(byte)(96 + X)];
			A = Read(44979 + Y);
			R[(byte)(113 + X)] = A;
			A ^= byte.MaxValue;
			A <<= 1;
			R[116] = A;
			C = (R[1405] & 0x80) != 0;
			R[1405] = (byte)(R[1405] << 1);
			_n = (_z = R[1405]);
		}
		Back();
	}

	private void At_4B082()
	{
		C = (A & 0x80) != 0;
		A <<= 1;
		A = 0;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		Y = A;
		A = Read(44982 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		Back();
	}

	private void At_4B0AD()
	{
		A = R[18];
		if (A == 0)
		{
			A = 208;
			R[1406 + X] = A;
		}
		A = R[(byte)(175 + X)];
		A &= 127;
		if (A == 0)
		{
			A = 16;
			R[1284 + X] = A;
		}
		A = R[1284 + X];
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A == 1)
		{
			From(45258);
			SpawnNewProjectile_7DBCE();
			if (_to != 45258)
			{
				return;
			}
			if (!C)
			{
				A = 6;
				R[135 + Y] = A;
				A = 64;
				R[1100 + Y] = A;
			}
		}
		A = R[(byte)(175 + X)];
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A = 0;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		Y = A;
		A = Read(45226 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(45286);
		Gravity_7DEBE();
		if (_to != 45286)
		{
			return;
		}
		From(45289);
		At_49E17();
		if (_to != 45289)
		{
			return;
		}
		From(45292);
		At_7DE3D();
		if (_to != 45292)
		{
			return;
		}
		From(45295);
		LinkCollisionDetection_7D6C1();
		if (_to != 45295)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(45304);
			FloorYPosition_7DAC1();
			if (_to != 45304)
			{
				return;
			}
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
	}

	private void At_4B0FE()
	{
		A = 0;
		R[1177] = A;
		A = 240;
		_n = (_z = A);
		R[(byte)(42 + X)] = A;
		At_4B107();
	}

	private void At_4B107()
	{
		X = 1;
		_n = (_z = X);
		From(45323);
		At_7C2A6();
		if (_to == 45323)
		{
			X = R[16];
			C = A >= 0;
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(182 + X)] = A;
			}
			Back();
		}
	}

	private void At_4B11F()
	{
		From(45345);
		At_4B20D();
		if (_to != 45345)
		{
			return;
		}
		From(45348);
		At_4B1DE();
		if (_to != 45348)
		{
			return;
		}
		A = 24;
		_n = (_z = A);
		From(45353);
		At_49C45();
		if (_to != 45353)
		{
			return;
		}
		From(45356);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to == 45356)
		{
			A = R[1293];
			_n = (_z = A);
			if (A != 0)
			{
				At_4B153();
				return;
			}
			A = R[1177];
			_n = (_z = A);
			From(45367);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_4B140()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A != 0)
		{
			At_4B153();
			return;
		}
		A = R[1307 + X];
		A &= 7;
		Y = A;
		A = Read(45335 + Y);
		R[(byte)(78 + X)] = A;
		R[1177]++;
		_n = (_z = R[1177]);
		At_4B153();
	}

	private void At_4B153()
	{
		Back();
	}

	private void At_4B154()
	{
		A = R[(byte)(42 + X)];
		C = A >= 128;
		if (A >= 128)
		{
			R[(byte)(42 + X)]--;
			R[(byte)(42 + X)]--;
			R[(byte)(42 + X)]--;
			_n = (_z = R[(byte)(42 + X)]);
			Back();
		}
		else
		{
			A = 160;
			R[1284 + X] = A;
			R[1177]++;
			_n = (_z = R[1177]);
			Back();
		}
	}

	private void At_4B16A()
	{
		A = R[1284 + X];
		if (A != 0)
		{
			A &= 1;
			if (A == 0)
			{
				R[(byte)(42 + X)]++;
				A = R[1284 + X];
				A &= 32;
				if (A == 0)
				{
					R[(byte)(42 + X)]--;
					R[(byte)(42 + X)]--;
				}
			}
			A = R[1284 + X];
			Sub(48);
			C = A >= 48;
			_n = (_z = (byte)(A - 48));
			if (A < 48)
			{
				A = R[1284 + X];
				A &= 48;
				_n = (_z = A);
				if (A == 0)
				{
					A = R[18];
					C = (A & 1) != 0;
					A >>= 1;
					_n = (_z = A);
					if (C)
					{
						From(45463);
						At_49BE5();
						if (_to != 45463)
						{
							return;
						}
						if (!C)
						{
							A = 4;
							R[135 + Y] = A;
							A = Y;
							X = A;
							R[(byte)(119 + X)] = (byte)(R[(byte)(119 + X)] << 1);
							R[(byte)(119 + X)] = (byte)(R[(byte)(119 + X)] << 1);
							R[1412 + X] = (byte)(R[1412 + X] << 1);
							R[1412 + X] = (byte)(R[1412 + X] << 1);
							R[(byte)(48 + X)]--;
							R[(byte)(48 + X)]--;
							R[(byte)(48 + X)]--;
							Y = R[(byte)(102 + X)];
							A = R[1178];
							C = false;
							Add(Read(45332 + Y));
							R[(byte)(84 + X)] = A;
							X = R[16];
							_n = (_z = X);
						}
					}
				}
			}
			Back();
		}
		else
		{
			A = 128;
			R[1284 + X] = A;
			R[1177]++;
			_n = (_z = R[1177]);
			Back();
		}
	}

	private void At_4B1C8()
	{
		A = R[(byte)(42 + X)];
		C = A >= 240;
		if (A < 240)
		{
			R[(byte)(42 + X)]++;
			R[(byte)(42 + X)]++;
			_n = (_z = R[(byte)(42 + X)]);
			Back();
		}
		else
		{
			A = 0;
			R[1177] = A;
			A = 96;
			_n = (_z = A);
			R[1284 + X] = A;
			Back();
		}
	}

	private void At_4B1DE()
	{
		A = R[18];
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		_ = A;
		At_4B1E3();
	}

	private void At_4B1E3()
	{
		From(45541);
		Display_7EF11();
		if (_to == 45541)
		{
			From(45544);
			LinkCollisionDetection_7D6C1();
			if (_to == 45544)
			{
				At_4B1E9();
			}
		}
	}

	private void At_4B1E9()
	{
		A = R[(byte)(161 + X)];
		C = A >= 34;
		if (A != 34)
		{
			A = R[201];
			_n = (_z = A);
			if (A == 0)
			{
				From(45557);
				At_7DE40();
				if (_to != 45557)
				{
					return;
				}
			}
		}
		A = 1;
		C = A >= R[(byte)(182 + X)];
		_n = (_z = (byte)(A - R[(byte)(182 + X)]));
		if (A != R[(byte)(182 + X)])
		{
			R[(byte)(182 + X)] = A;
			A = byte.MaxValue;
			Y = R[(byte)(161 + X)];
			Write(28189 + Y, A);
			R[1284 + X] = A;
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			R[1038 + X] = A;
		}
		Back();
	}

	private void At_4B20D()
	{
		A = R[1832];
		if (A != 0)
		{
			goto IL_00a3;
		}
		A = R[1834];
		if (A != 0)
		{
			A = byte.MaxValue;
			R[1293] = A;
			A = 8;
			R[235] = A;
			R[1832]++;
			_z = R[1832];
			if (_z == 0)
			{
				goto IL_00a3;
			}
		}
		goto IL_01aa;
		IL_01aa:
		A = Pull();
		A = Pull();
		_n = (_z = A);
		goto IL_01d7;
		IL_01d7:
		Back();
		return;
		IL_00a3:
		Y = R[(byte)(161 + X)];
		A = Read(28189 + Y);
		_n = (_z = A);
		if (A >= 128)
		{
			Y = R[1038 + X];
			_n = (_z = Y);
			if (Y == 0)
			{
				A = 128;
				R[(byte)(182 + X)]++;
				A = 128;
				_n = (_z = A);
				R[235] = A;
			}
			From(45627);
			Display_7EF11();
			if (_to != 45627)
			{
				return;
			}
			goto IL_01aa;
		}
		goto IL_01d7;
	}

	private void At_4B23F()
	{
		Y = R[(byte)(161 + X)];
		A = Read(28189 + Y);
		_n = (_z = A);
		if (A < 128)
		{
			A = R[1832];
			_n = (_z = A);
			if (A != 0)
			{
				A = 6;
				_n = (_z = A);
				From(45647);
				At_49C45();
				if (_to != 45647)
				{
					return;
				}
			}
			From(45650);
			Display_7EF11();
			if (_to != 45650)
			{
				return;
			}
			From(45653);
			At_7E617();
			if (_to != 45653)
			{
				return;
			}
			A = R[18];
			A &= 64;
			_n = (_z = A);
			R[1025 + X] = A;
			From(45663);
			EnemyRoutinesIronKnuckle_49C8C();
			if (_to != 45663)
			{
				return;
			}
		}
		From(45666);
		At_4B20D();
		if (_to == 45666)
		{
			At_4B1E9();
		}
	}

	private void At_4B290()
	{
		A = R[0];
		R[13] = A;
		A = 232;
		C = true;
		Sub(R[0]);
		if (C)
		{
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A &= 7;
			R[217] = A;
			A = R[1284 + X];
			R[6] = A;
			X = 100;
			Y = R[1177];
			C = Y >= 2;
			if (Y == 2)
			{
				SubOnly(48);
				if (A < 48)
				{
					A = R[6];
					A &= 48;
					A >>= 1;
					A >>= 1;
					A >>= 1;
					A >>= 1;
					Y = A;
					X = Read(45708 + Y);
				}
			}
			Y = 72;
			A = 0;
			R[14] = A;
			do
			{
				A = Y;
				Push(A);
				Y = R[14];
				A = R[13];
				C = false;
				AddOnly(Read(45670 + Y));
				R[0] = A;
				A = R[18];
				A >>= 1;
				A >>= 1;
				A >>= 1;
				A &= 7;
				C = false;
				AddOnly(R[14]);
				Y = A;
				A = Read(45686 + Y);
				Y = R[1177];
				if (Y == 2)
				{
					A <<= 1;
				}
				C = false;
				Add(R[205]);
				R[1] = A;
				A = Pull();
				Y = A;
				C = Y >= 72;
				_n = (_z = (byte)(Y - 72));
				if (Y == 72)
				{
					A = R[1];
					_n = (_z = A);
					R[1178] = A;
				}
				From(45821);
				At_7F1F4();
				if (_to != 45821)
				{
					return;
				}
				R[14]++;
				R[217]--;
			}
			while (R[217] < 128);
		}
		X = R[16];
		A = R[1284 + X];
		R[7] = A;
		A = R[13];
		R[0] = A;
		X = R[2];
		A = R[1178];
		C = false;
		Add(Read(45701 + X));
		R[1] = A;
		X = 154;
		A = R[1177];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A == 2)
		{
			A = R[7];
			C = true;
			Sub(48);
			C = A >= 48;
			_n = (_z = (byte)(A - 48));
			if (A < 48)
			{
				A = R[7];
				A &= 48;
				A >>= 1;
				A >>= 1;
				A >>= 1;
				C = (A & 1) != 0;
				A >>= 1;
				X = A;
				A = Read(45704 + X);
				X = A;
				_n = (_z = X);
			}
		}
		At_7F0D7();
	}

	private void At_4B33C()
	{
		C = (R[(byte)(113 + X)] & 0x80) != 0;
		R[(byte)(113 + X)] = (byte)(R[(byte)(113 + X)] << 1);
		_n = (_z = R[(byte)(113 + X)]);
		Back();
	}

	private void At_4B343()
	{
		From(45893);
		EnemyRoutinesMauGenerator_4B861();
		if (_to == 45893)
		{
			if (!C)
			{
				X = R[0];
				A = 176;
				R[(byte)(42 + X)] = A;
				A = 12;
				R[(byte)(161 + X)] = A;
				A = R[1307 + X];
				A &= 2;
				Add(R[(byte)(96 + X)]);
				Y = A;
				A = Read(45886 + Y);
				R[(byte)(113 + X)] = A;
				X = R[16];
				_n = (_z = X);
			}
			Back();
		}
	}

	private void At_4B362()
	{
		From(45924);
		At_7DE3D();
		if (_to != 45924)
		{
			return;
		}
		From(45927);
		LinkCollisionDetection_7D6C1();
		if (_to != 45927)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[(byte)(42 + X)];
			A &= 248;
			R[(byte)(42 + X)] = A;
			A = 240;
			R[1406 + X] = A;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		From(45949);
		Gravity_7DEBE();
		if (_to != 45949)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			From(45958);
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			if (_to != 45958)
			{
				return;
			}
		}
		SimpleHorizontalMovement_7DEB8();
	}

	private void At_4B38A()
	{
		R[0]++;
		A = R[(byte)(175 + X)];
		X = 184;
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			X = 188;
			_n = (_z = X);
		}
		At_4B477();
	}

	private void At_4B3A8()
	{
		A = R[(byte)(175 + X)];
		A >>= 1;
		A >>= 1;
		R[217] = A;
		Y = R[2];
		A = R[201];
		Push(A);
		Push(A);
		C = Y >= 1;
		if (Y == 1)
		{
			A = R[205];
			AddOnly(15);
			R[1] = A;
			A = R[201];
			A <<= 1;
			A <<= 1;
			A &= 15;
			R[201] = A;
		}
		Y--;
		A = Y;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(R[217]);
		Y = A;
		A = R[1];
		Add(Read(45976 + Y));
		R[1] = A;
		Y = 80;
		X = 88;
		_n = (_z = X);
		From(46043);
		At_4B477();
		if (_to != 46043)
		{
			return;
		}
		A = R[(byte)(42 + X)];
		R[0] = A;
		Y = R[2];
		A = Pull();
		R[201] = A;
		A = R[205];
		R[1] = A;
		C = Y >= 2;
		if (Y == 2)
		{
			AddOnly(15);
			R[1] = A;
			A = R[201];
			A <<= 1;
			A <<= 1;
			A &= 15;
			R[201] = A;
		}
		A = R[(byte)(129 + X)];
		X = 92;
		A <<= 1;
		if (A != 0)
		{
			X = 96;
		}
		Y--;
		A = Y;
		A ^= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(R[217]);
		Y = A;
		A = R[1];
		Add(Read(45976 + Y));
		R[1] = A;
		Y = 96;
		_n = (_z = Y);
		From(46103);
		At_4B477();
		if (_to == 46103)
		{
			A = R[18];
			A &= 16;
			if (A != 0)
			{
				R[608]++;
				R[612]++;
			}
			A = Pull();
			R[201] = A;
			A = 72;
			_n = (_z = A);
			R[(byte)(145 + X)] = A;
			Back();
		}
	}

	private void At_4B42C()
	{
		A = R[(byte)(175 + X)];
		X = 30;
		C = A >= 192;
		_n = (_z = (byte)(A - 192));
		if (A < 192)
		{
			X = 26;
			_n = (_z = X);
		}
		At_4B477();
	}

	private void At_4B439()
	{
		A = R[1];
		C = false;
		Add(16);
		R[217] = A;
		A = R[2];
		if (A == 1)
		{
			A = R[205];
			R[217] = A;
			C = false;
			Add(16);
			R[1] = A;
		}
		A = R[(byte)(175 + X)];
		X = 160;
		C = A >= 240;
		_n = (_z = (byte)(A - 240));
		if (A < 240)
		{
			X = 172;
			_n = (_z = X);
		}
		From(46171);
		At_7F1F4();
		if (_to != 46171)
		{
			return;
		}
		From(46174);
		At_7F1F4();
		if (_to != 46174)
		{
			return;
		}
		From(46177);
		At_7F0D7();
		if (_to == 46177)
		{
			A = R[217];
			R[1] = A;
			A = R[(byte)(42 + X)];
			R[0] = A;
			A = R[(byte)(175 + X)];
			X = 166;
			C = A >= 240;
			_n = (_z = (byte)(A - 240));
			if (A < 240)
			{
				X = 178;
				_n = (_z = X);
			}
			From(46198);
			At_7F1F4();
			if (_to == 46198)
			{
				At_4B477();
			}
		}
	}

	private void At_4B477()
	{
		From(46201);
		At_7F1F4();
		if (_to == 46201)
		{
			At_7F0D7();
		}
	}

	private void At_4B47D()
	{
		A = R[(byte)(78 + X)];
		C = false;
		Add(4);
		_n = (_z = A);
		R[(byte)(78 + X)] = A;
		Back();
	}

	private void At_4B485()
	{
		From(46215);
		EnemyRoutines1RedJar_7D959();
		if (_to == 46215)
		{
			LinkCollisionDetection_7D6C1();
		}
	}

	private void At_4B48B()
	{
		A = R[201];
		A &= 8;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[0];
			R[512 + Y] = A;
			A = R[1];
			R[515 + Y] = A;
			A = 82;
			R[513 + Y] = A;
			A = R[18];
			A &= 4;
			A <<= 1;
			A <<= 1;
			C = true;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = (A & 0x80) != 0;
			A <<= 1;
			_n = (_z = A);
			R[514 + Y] = A;
		}
		Back();
	}

	private void At_4B4F6()
	{
		A = R[(byte)(175 + X)];
		A &= 127;
		A |= 16;
		_n = (_z = A);
		R[(byte)(175 + X)] = A;
		Back();
	}

	private void At_4B53B()
	{
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_4B55C();
			return;
		}
		Y = R[1284 + X];
		_n = (_z = Y);
		if (Y != 0)
		{
			At_4B55C();
			return;
		}
		A = R[(byte)(129 + X)];
		C = A >= 2;
		if (A == 2)
		{
			Y--;
			R[(byte)(129 + X)] = Y;
			A = 32;
			_n = (_z = A);
			if (A != 0)
			{
				At_4B557();
				return;
			}
		}
		A = 15;
		_n = (_z = A);
		if (A != 0)
		{
			At_4B557();
			return;
		}
		A = 15;
		_n = (_z = A);
		At_4B557();
	}

	private void At_4B557()
	{
		R[1284 + X] = A;
		R[(byte)(129 + X)]++;
		_n = (_z = R[(byte)(129 + X)]);
		At_4B55C();
	}

	private void At_4B55C()
	{
		Back();
	}

	private void At_4B72D()
	{
		A = Read(46429 + X);
		R[513 + Y] = A;
		A = Read(46430 + X);
		R[517 + Y] = A;
		A = Read(46431 + X);
		R[521 + Y] = A;
		A = 0;
		R[5] = A;
		A = R[2];
		if (A == 1)
		{
			A = Read(46429 + X);
			R[521 + Y] = A;
			A = Read(46431 + X);
			R[513 + Y] = A;
			A = 64;
			R[5] = A;
		}
		A = R[5];
		A |= R[6];
		R[514 + Y] = A;
		R[518 + Y] = A;
		R[522 + Y] = A;
		A = R[201];
		A &= 8;
		if (A == 0)
		{
			A = R[0];
			R[512 + Y] = A;
		}
		A = R[201];
		A &= 4;
		if (A == 0)
		{
			A = R[0];
			R[516 + Y] = A;
		}
		A = R[201];
		A &= 2;
		if (A == 0)
		{
			A = R[0];
			R[520 + Y] = A;
		}
		A = R[0];
		C = false;
		AddOnly(16);
		R[0] = A;
		A = R[1];
		R[515 + Y] = A;
		C = false;
		AddOnly(8);
		R[519 + Y] = A;
		C = false;
		AddOnly(8);
		R[523 + Y] = A;
		X++;
		X++;
		X++;
		A = Y;
		C = false;
		Add(12);
		Y = A;
		_n = (_z = Y);
		Back();
	}

	private void EnemyRoutines1Bubble_4B7B0()
	{
		A = 2;
		R[2] = A;
		A = R[18];
		A &= 3;
		R[3] = A;
		X = 90;
		_n = (_z = X);
		At_7EF03();
	}

	private void EnemyRoutinesMago_4B7C5()
	{
		From(47047);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 47047)
		{
			return;
		}
		R[(byte)(175 + X)]--;
		A = R[(byte)(175 + X)];
		if (A >= 224)
		{
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (C)
			{
				Display_7EF11();
				return;
			}
		}
		else
		{
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
			if (A == 208)
			{
				From(47068);
				At_4B9A4();
				if (_to != 47068)
				{
					return;
				}
				if (!C)
				{
					A = 192;
					R[48 + Y] = A;
					A = R[(byte)(96 + X)];
					R[102 + Y] = A;
					X = A;
					A = R[84 + Y];
					Add(Read(47038 + X));
					R[84 + Y] = A;
					A = R[66 + Y];
					Add(Read(47040 + X));
					R[66 + Y] = A;
					A = Read(47042 + X);
					R[119 + Y] = A;
					R[1118 + Y] = A;
					X = R[16];
				}
			}
			A = R[(byte)(175 + X)];
			C = A >= 160;
			if (A < 160)
			{
				A = R[1836];
				Add(R[1307 + X]);
				R[(byte)(78 + X)] = A;
				A = R[1834];
				Add(0);
				R[(byte)(60 + X)] = A;
				A = 0;
				_n = (_z = A);
				R[1038 + X] = A;
				Back();
				return;
			}
			C = A >= 192;
			_n = (_z = (byte)(A - 192));
			if (A >= 192)
			{
				From(47127);
				At_7DE40();
				if (_to == 47127)
				{
					LinkCollisionDetection_7D6C1();
				}
				return;
			}
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				Display_7EF11();
				return;
			}
		}
		Back();
	}

	private void EnemyRoutines1RaFlyingUnicornHead_4B833()
	{
		X = 130;
		A = R[2];
		A ^= 3;
		_n = (_z = A);
		R[2] = A;
		At_7F0D7();
	}

	private void EnemyRoutinesHiddenRedJar_4B83E()
	{
		A = R[201];
		_n = (_z = A);
		if (A == 0)
		{
			From(47172);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to != 47172)
			{
				return;
			}
			A = R[(byte)(168 + X)];
			A &= 32;
			_n = (_z = A);
			if (A != 0)
			{
				A = 17;
				R[(byte)(175 + X)] = A;
				A = 1;
				R[(byte)(161 + X)] = A;
				R[(byte)(194 + X)] = A;
				C = (R[1038 + X] & 1) != 0;
				R[1038 + X] = (byte)(R[1038 + X] >> 1);
				A = R[(byte)(78 + X)];
				Add(3);
				_n = (_z = A);
				R[(byte)(78 + X)] = A;
			}
		}
		Back();
	}

	private void EnemyRoutinesMauGenerator_4B861()
	{
		A = R[18];
		C = (A & 0x80) != 0;
		A <<= 1;
		A |= R[1481];
		_n = (_z = A);
		if (A != 0)
		{
			At_4B872();
		}
		else
		{
			At_4B869();
		}
	}

	private void At_4B869()
	{
		X = 5;
		while (true)
		{
			A = R[(byte)(182 + X)];
			if (A == 0)
			{
				break;
			}
			X--;
			_n = (_z = X);
			if (X >= 128)
			{
				At_4B872();
				return;
			}
		}
		A = 2;
		R[(byte)(194 + X)] = A;
		A >>= 1;
		R[(byte)(182 + X)] = A;
		R[(byte)(26 + X)] = A;
		C = (A & 1) != 0;
		A >>= 1;
		R[1038 + X] = A;
		A = R[41];
		Sub(2);
		R[(byte)(42 + X)] = A;
		A = 28;
		R[(byte)(161 + X)] = A;
		A = R[247];
		A &= 3;
		if (A == 0)
		{
			A = R[1307 + X];
		}
		A &= 1;
		Y = A;
		A = R[1836];
		Add(Read(47199 + Y));
		R[(byte)(78 + X)] = A;
		A = R[1834];
		Add(0);
		R[(byte)(60 + X)] = A;
		A = Read(47199 + Y);
		R[(byte)(113 + X)] = A;
		A = byte.MaxValue;
		R[(byte)(188 + X)] = A;
		R[(byte)(175 + X)] = A;
		Y++;
		R[(byte)(96 + X)] = Y;
		R[0] = X;
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void At_4B872()
	{
		X = R[16];
		_n = (_z = X);
		C = true;
		Back();
	}

	private void EnemyRoutinesMauWolfHead_4B8BB()
	{
		From(47293);
		At_7DE40();
		if (_to != 47293)
		{
			return;
		}
		From(47296);
		LinkCollisionDetection_7D6C1();
		if (_to != 47296)
		{
			return;
		}
		R[(byte)(175 + X)]++;
		A = R[(byte)(175 + X)];
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		if (!C)
		{
			A = R[(byte)(175 + X)];
			A &= 63;
			_n = (_z = A);
			if (A == 0)
			{
				A = R[(byte)(96 + X)];
				_n = (_z = A);
				R[5] = A;
				Push(A);
				From(47322);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 47322)
				{
					return;
				}
				Y++;
				C = Y >= R[5];
				_n = (_z = (byte)(Y - R[5]));
				if (Y == R[5])
				{
					From(47330);
					SpawnNewProjectile_7DBCE();
					if (_to != 47330)
					{
						return;
					}
					if (!C)
					{
						A = 1;
						R[135 + Y] = A;
					}
				}
				A = Pull();
				_n = (_z = A);
				R[(byte)(96 + X)] = A;
			}
			SimpleHorizontalMovement_7DEB8();
		}
		else
		{
			A &= 1;
			Y = A;
			A = Read(47199 + Y);
			_n = (_z = A);
			R[1406 + X] = A;
			SimpleVerticalMovement_7DEC8();
		}
	}

	private void EnemyInitRoutinesEnergyBallShooterLeftRight_4B8FC()
	{
		A = R[(byte)(161 + X)];
		C = true;
		Sub(21);
		_n = (_z = A);
		R[(byte)(96 + X)] = A;
		Back();
	}

	private void EnemyRoutines1Mau_4B904()
	{
		X = 22;
		_n = (_z = X);
		At_49EBA();
	}

	private void EnemyRoutinesMoa_4B909()
	{
		A = R[(byte)(175 + X)];
		A &= 3;
		if (A != 0)
		{
			Y = 4;
			A = R[18];
			A &= 16;
			if (A == 0)
			{
				Y = 252;
			}
			A = Y;
			_n = (_z = A);
			R[1406 + X] = A;
			From(47391);
			SimpleVerticalMovement_7DEC8();
			if (_to != 47391)
			{
				return;
			}
			From(47394);
			SimpleHorizontalMovement_7DEB8();
			if (_to != 47394)
			{
				return;
			}
			From(47397);
			At_7DE3D();
			if (_to != 47397)
			{
				return;
			}
			From(47400);
			LinkCollisionDetection_7D6C1();
			if (_to != 47400)
			{
				return;
			}
		}
		A = R[(byte)(175 + X)];
		A &= 3;
		_n = (_z = A);
		From(47407);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_4B93C()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			Y = R[95];
			A = R[1836];
			Add(Read(47415 + Y));
			R[(byte)(78 + X)] = A;
			A = R[1834];
			Add(0);
			R[(byte)(60 + X)] = A;
			A = Read(47417 + Y);
			R[(byte)(113 + X)] = A;
			A = 125;
			R[(byte)(42 + X)] = A;
			R[(byte)(129 + X)] = Y;
			R[(byte)(96 + X)] = Y;
			A = 16;
			Y = R[112];
			if (Y == 0)
			{
				A = 80;
			}
			R[1284 + X] = A;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		Back();
	}

	private void At_4B96D()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			A = 64;
			R[1284 + X] = A;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		Back();
	}

	private void At_4B97C()
	{
		A = R[1284 + X];
		if (A != 0)
		{
			R[(byte)(42 + X)]--;
			Y = R[(byte)(129 + X)];
			A = R[(byte)(113 + X)];
			C = false;
			Add(Read(47481 + Y));
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			Back();
		}
		else
		{
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
			Back();
		}
	}

	private void At_4B991()
	{
		A = R[201];
		if (A != 0)
		{
			A = 191;
			R[1284 + X] = A;
			R[(byte)(175 + X)]++;
		}
		A = R[18];
		A &= 47;
		A |= R[(byte)(168 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			At_4B9BE();
		}
		else
		{
			At_4B9A4();
		}
	}

	private void At_4B9A4()
	{
		From(47526);
		SpawnNewProjectile_7DBCE();
		if (_to == 47526)
		{
			if (C)
			{
				At_4B9BE();
				return;
			}
			A = 7;
			R[135 + Y] = A;
			A = byte.MaxValue;
			R[1100 + Y] = A;
			A = 0;
			_n = (_z = A);
			R[1118 + Y] = A;
			R[119 + Y] = A;
			R[1412 + Y] = A;
			At_4B9BE();
		}
	}

	private void At_4B9BE()
	{
		Back();
	}

	private void EnemyRoutinesDrippingColumn_4B9BF()
	{
		From(47553);
		Display_7EF11();
		if (_to == 47553)
		{
			R[(byte)(175 + X)]++;
			A = R[(byte)(175 + X)];
			A &= 63;
			_n = (_z = A);
			if (A != 0)
			{
				At_4B9F3();
			}
			else
			{
				At_4B9CA();
			}
		}
	}

	private void At_4B9CA()
	{
		From(47564);
		SpawnNewProjectile_7DBCE();
		if (_to == 47564)
		{
			if (C)
			{
				At_4B9F3();
				return;
			}
			A = 8;
			R[135 + Y] = A;
			A = R[(byte)(78 + X)];
			Add(4);
			R[84 + Y] = A;
			A = R[48 + Y];
			Add(18);
			R[48 + Y] = A;
			A = 0;
			R[119 + Y] = A;
			R[1412 + Y] = A;
			A = R[1307 + X];
			A &= 7;
			_n = (_z = A);
			R[1100 + Y] = A;
			At_4B9F3();
		}
	}

	private void At_4B9F3()
	{
		Back();
	}

	private void EnemyInitRoutinesRaUnicornHead_4B9F4()
	{
		A = R[41];
		Sub(32);
		R[(byte)(42 + X)] = A;
		Y = R[95];
		A = R[1836];
		Add(Read(47639 + Y));
		R[(byte)(78 + X)] = A;
		A = R[1834];
		Add(0);
		R[(byte)(60 + X)] = A;
		A = Read(47641 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(47634);
		At_7DAC7();
		if (_to == 47634)
		{
			R[(byte)(175 + X)] = A;
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		}
	}

	private void EnemyRoutinesRaUnicornHead_4BA20()
	{
		A = R[201];
		A &= 12;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1481];
			_n = (_z = A);
			if (A != 0)
			{
				Back();
				return;
			}
			From(47661);
			EnemyInitRoutinesRaUnicornHead_4B9F4();
			if (_to != 47661)
			{
				return;
			}
		}
		From(47664);
		EnemyStopsWhenHit_7DA02();
		if (_to != 47664)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		A &= 1;
		Y = A;
		A = R[1406 + X];
		C = false;
		Add(Read(47644 + Y));
		R[1406 + X] = A;
		T = Read(47646 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z == 0)
		{
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		From(47689);
		SimpleVerticalMovement_7DEC8();
		if (_to != 47689)
		{
			return;
		}
		From(47692);
		SimpleHorizontalMovement_7DEB8();
		if (_to == 47692)
		{
			From(47695);
			At_7DE40();
			if (_to == 47695)
			{
				LinkCollisionDetection_7D6C1();
			}
		}
	}

	private void EnemyRoutinesGuma_4BA57()
	{
		A = R[18];
		if (A == 0)
		{
			A = 208;
			R[1406 + X] = A;
		}
		A = R[(byte)(175 + X)];
		C = A >= 216;
		if (A < 216)
		{
			A &= 31;
			_n = (_z = A);
			if (A == 0)
			{
				From(47724);
				IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
				if (_to != 47724)
				{
					return;
				}
			}
		}
		A = R[1284 + X];
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A == 1)
		{
			R[(byte)(129 + X)] = A;
			From(47736);
			SpawnNewProjectile_7DBCE();
			if (_to != 47736)
			{
				return;
			}
			if (!C)
			{
				A = 6;
				R[135 + Y] = A;
				A = 213;
				R[1412 + Y] = A;
				A = R[119 + Y];
				C = (A & 0x80) != 0;
				A <<= 1;
				A = R[119 + Y];
				A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
				R[119 + Y] = A;
			}
		}
		A = R[(byte)(175 + X)];
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A = 0;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		Y = A;
		A = Read(47700 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(47775);
		Gravity_7DEBE();
		if (_to != 47775)
		{
			return;
		}
		R[(byte)(175 + X)]++;
		_n = (_z = R[(byte)(175 + X)]);
		From(47780);
		At_7EA32();
		if (_to != 47780)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(47789);
			FloorYPosition_7DAC1();
			if (_to != 47789)
			{
				return;
			}
		}
		From(47792);
		At_49E17();
		if (_to != 47792)
		{
			return;
		}
		From(47795);
		At_7DE3D();
		if (_to != 47795)
		{
			return;
		}
		From(47798);
		LinkCollisionDetection_7D6C1();
		if (_to == 47798)
		{
			A = R[18];
			A &= 15;
			_n = (_z = A);
			if (A == 0)
			{
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			}
			else
			{
				Back();
			}
		}
	}

	private void EnemyRoutinesHelmetheadGooma_4BAC3()
	{
		A = R[1798];
		_n = (_z = A);
		if (A != 0)
		{
			A = 6;
			_n = (_z = A);
			R[1092 + X] = A;
			From(46260);
			At_4BE8B();
			if (_to != 46260)
			{
				return;
			}
			From(46263);
			RelatedToHorsehead_4BC4E();
			if (_to != 46263)
			{
				return;
			}
			From(46266);
			At_7E579();
			if (_to != 46266)
			{
				return;
			}
			From(46269);
			At_4B53B();
			if (_to != 46269)
			{
				return;
			}
			A = 18;
			_n = (_z = A);
			From(46274);
			At_49C45();
			if (_to != 46274)
			{
				return;
			}
			A = R[(byte)(96 + X)];
			_n = (_z = A);
			Push(A);
			From(46280);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 46280)
			{
				return;
			}
			A = Pull();
			R[0] = A;
			A = R[18];
			A &= 31;
			if (A != 0)
			{
				A = R[0];
				R[(byte)(96 + X)] = A;
			}
			A = R[(byte)(175 + X)];
			C = (A & 0x80) != 0;
			A <<= 1;
			_z = A;
			R[(byte)(113 + X)] = A;
			if (_z != 0)
			{
				if (C)
				{
					Y++;
				}
				A = Read(45226 + Y);
				R[(byte)(113 + X)] = A;
				A = R[18];
				C = (A & 1) != 0;
				A >>= 1;
				if (C)
				{
					R[(byte)(175 + X)]--;
				}
			}
			A = R[15];
			if (A >= 128)
			{
				A ^= byte.MaxValue;
			}
			C = A >= 96;
			_n = (_z = (byte)(A - 96));
			if (A >= 96)
			{
				At_4B4F6();
				return;
			}
			C = A >= 64;
			if (A >= 64)
			{
				A = R[18];
				A &= 63;
				_n = (_z = A);
				if (A == 0)
				{
					A = R[1307 + X];
					A &= 3;
					_n = (_z = A);
					if (A != 0)
					{
						At_4B4F6();
						return;
					}
				}
				Back();
				return;
			}
			A = R[1307 + X];
			A &= 7;
			A |= R[(byte)(129 + X)];
			A |= R[1284 + X];
			if (A == 0)
			{
				A = 47;
				_n = (_z = A);
				From(46369);
				At_4B557();
				if (_to != 46369)
				{
					return;
				}
			}
			A = R[(byte)(175 + X)];
			C = (A & 0x80) != 0;
			A <<= 1;
			_n = (_z = A);
			if (A == 0)
			{
				A = R[1307 + X];
				A &= 7;
				_n = (_z = A);
				if (A == 0)
				{
					From(46384);
					At_4B4F6();
					if (_to != 46384)
					{
						return;
					}
					A = R[1307 + X];
					A &= 128;
					A |= R[(byte)(175 + X)];
					_n = (_z = A);
					R[(byte)(175 + X)] = A;
				}
			}
			Back();
			return;
		}
		From(47821);
		At_4BE8B();
		if (_to != 47821)
		{
			return;
		}
		From(47824);
		RelatedToHorsehead_4BC4E();
		if (_to != 47824)
		{
			return;
		}
		A = 6;
		Y = R[1798];
		_n = (_z = Y);
		if (Y != 0)
		{
			A = 18;
			_n = (_z = A);
		}
		From(47836);
		At_4BB71();
		if (_to != 47836)
		{
			return;
		}
		A = R[18];
		A &= 127;
		_n = (_z = A);
		if (A == 0)
		{
			From(47845);
			SpawnNewProjectile_7DBCE();
			if (_to != 47845)
			{
				return;
			}
			if (!C)
			{
				A = 2;
				R[135 + Y] = A;
				A = R[48 + Y];
				Sub(8);
				R[48 + Y] = A;
				A = 2;
				R[1412 + Y] = A;
			}
		}
		A = R[1502];
		if (A == 0)
		{
			A = R[(byte)(168 + X)];
			A &= 32;
			_n = (_z = A);
			if (A != 0)
			{
				A = R[(byte)(129 + X)];
				C = A >= 2;
				_n = (_z = (byte)(A - 2));
				if (A != 2)
				{
					A = 16;
					_n = (_z = A);
					R[1502] = A;
					From(47890);
					At_4B869();
					if (_to != 47890)
					{
						return;
					}
					if (!C)
					{
						Y = R[0];
						A = R[(byte)(42 + X)];
						Sub(12);
						R[42 + Y] = A;
						A = R[(byte)(78 + X)];
						R[78 + Y] = A;
						A = R[(byte)(60 + X)];
						R[60 + Y] = A;
						A = R[(byte)(96 + X)];
						R[96 + Y] = A;
						A = 34;
						R[161 + Y] = A;
						A = 0;
						R[1092 + Y] = A;
						R[175 + Y] = A;
						A = 208;
						R[1406 + Y] = A;
						R[194 + Y] = A;
						A = R[(byte)(96 + X)];
						X = A;
						A = Read(47808 + X);
						R[113 + Y] = A;
						X = R[16];
						A = R[(byte)(129 + X)];
						R[129 + Y] = A;
						R[(byte)(129 + X)]++;
						_n = (_z = R[(byte)(129 + X)]);
					}
				}
			}
			Back();
		}
		else
		{
			A = R[18];
			A &= 3;
			_n = (_z = A);
			if (A == 0)
			{
				R[1502]--;
				_n = (_z = R[1502]);
			}
			Back();
		}
	}

	private void EnemyRoutinesHorsehead_4BB5F()
	{
		From(47969);
		At_4BE8B();
		if (_to != 47969)
		{
			return;
		}
		From(47972);
		RelatedToHorsehead_4BC4E();
		if (_to != 47972)
		{
			return;
		}
		From(47975);
		At_7E579();
		if (_to == 47975)
		{
			From(47978);
			At_4BC11();
			if (_to == 47978)
			{
				A = R[18];
				_ = A;
				A = 4;
				_n = (_z = A);
				At_4BB71();
			}
		}
	}

	private void At_4BB71()
	{
		From(47987);
		At_49C45();
		if (_to != 47987)
		{
			return;
		}
		A = R[(byte)(96 + X)];
		_n = (_z = A);
		Push(A);
		From(47993);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 47993)
		{
			return;
		}
		Y++;
		R[1] = Y;
		A = Pull();
		R[0] = A;
		A = R[(byte)(161 + X)];
		if (A == 32)
		{
			A = R[(byte)(129 + X)];
			if (A != 0)
			{
				goto IL_011a;
			}
		}
		A = R[18];
		A &= 31;
		if (A != 0)
		{
			goto IL_011a;
		}
		goto IL_013f;
		IL_013f:
		A = 0;
		R[(byte)(113 + X)] = A;
		A = R[(byte)(175 + X)];
		C = (A & 0x80) != 0;
		A <<= 1;
		if (A != 0)
		{
			if (C)
			{
				Y++;
			}
			A = R[1];
			C = A >= R[(byte)(96 + X)];
			_n = (_z = (byte)(A - R[(byte)(96 + X)]));
			if (A != R[(byte)(96 + X)])
			{
				At_4BBC4();
				return;
			}
			A = Read(47699 + Y);
			R[(byte)(113 + X)] = A;
			A = R[18];
			C = (A & 1) != 0;
			A >>= 1;
			if (C)
			{
				R[(byte)(175 + X)]--;
			}
		}
		A = R[15];
		if (A >= 128)
		{
			A ^= byte.MaxValue;
		}
		C = A >= 96;
		_n = (_z = (byte)(A - 96));
		if (A >= 96)
		{
			At_4BBBC();
			return;
		}
		C = A >= 32;
		if (A >= 32)
		{
			A = R[18];
			A &= 63;
			_n = (_z = A);
			if (A == 0)
			{
				A = R[1307 + X];
				A &= 3;
				_n = (_z = A);
				if (A != 0)
				{
					At_4BBBC();
					return;
				}
			}
			Back();
			return;
		}
		A = R[(byte)(161 + X)];
		C = A >= 32;
		if (A == 32)
		{
			A = R[1307 + X];
			A &= 7;
			A |= R[(byte)(129 + X)];
			if (A == 0)
			{
				A = R[(byte)(96 + X)];
				_n = (_z = A);
				Push(A);
				From(48107);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 48107)
				{
					return;
				}
				A = Pull();
				R[(byte)(96 + X)] = A;
				Y++;
				A = Y;
				C = A >= R[(byte)(96 + X)];
				_n = (_z = (byte)(A - R[(byte)(96 + X)]));
				if (A == R[(byte)(96 + X)])
				{
					From(48119);
					IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
					if (_to != 48119)
					{
						return;
					}
				}
			}
		}
		A = R[(byte)(175 + X)];
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1307 + X];
			A &= 7;
			_n = (_z = A);
			if (A == 0)
			{
				From(48134);
				At_4BBBC();
				if (_to != 48134)
				{
					return;
				}
				A = R[1307 + X];
				A &= 128;
				A |= R[(byte)(175 + X)];
				_n = (_z = A);
				R[(byte)(175 + X)] = A;
			}
		}
		Back();
		return;
		IL_011a:
		A = R[0];
		R[(byte)(96 + X)] = A;
		goto IL_013f;
	}

	private void At_4BBBC()
	{
		A = R[(byte)(175 + X)];
		A &= 127;
		A |= 16;
		_n = (_z = A);
		R[(byte)(175 + X)] = A;
		At_4BBC4();
	}

	private void At_4BBC4()
	{
		Back();
	}

	private void At_4BC11()
	{
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_4BC2A();
			return;
		}
		Y = R[1284 + X];
		_n = (_z = Y);
		if (Y != 0)
		{
			At_4BC2A();
			return;
		}
		A = R[(byte)(129 + X)];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A != 2)
		{
			IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
			return;
		}
		Y--;
		_n = (_z = Y);
		R[(byte)(129 + X)] = Y;
		IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
	}

	private void IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23()
	{
		R[(byte)(129 + X)]++;
		A = 15;
		_n = (_z = A);
		R[1284 + X] = A;
		At_4BC2A();
	}

	private void At_4BC2A()
	{
		Back();
	}

	private void RelatedToHorsehead_4BC4E()
	{
		From(48208);
		Display_7EF11();
		if (_to != 48208)
		{
			return;
		}
		From(48211);
		At_49E17();
		if (_to != 48211)
		{
			return;
		}
		From(48214);
		At_7E617();
		if (_to != 48214)
		{
			return;
		}
		From(48217);
		At_7DE3D();
		if (_to != 48217)
		{
			return;
		}
		From(48220);
		LinkCollisionDetection_7D6C1();
		if (_to == 48220)
		{
			A = 1;
			C = A >= R[(byte)(182 + X)];
			_n = (_z = (byte)(A - R[(byte)(182 + X)]));
			if (A != R[(byte)(182 + X)])
			{
				R[(byte)(182 + X)] = A;
				A = byte.MaxValue;
				Y = R[(byte)(161 + X)];
				Write(28189 + Y, A);
				R[1284 + X] = A;
				C = (A & 1) != 0;
				A >>= 1;
				R[1038 + X] = A;
				A = Pull();
				A = Pull();
				_n = (_z = A);
			}
			Back();
		}
	}

	private void EnemyInitRoutinesHelmetheadGoomaBarba_4BC7E()
	{
		From(48256);
		EnemyInitRoutinesHorseheadRebonack_4BCA1();
		if (_to == 48256)
		{
			Y = 0;
			A = R[1798];
			if (A != 0)
			{
				Y++;
			}
			A = Read(48246 + Y);
			R[(byte)(194 + X)] = A;
			A = Read(48248 + Y);
			Write(28150, A);
			A = Read(48250 + Y);
			Write(28186, A);
			A = Read(48252 + Y);
			_n = (_z = A);
			Write(28222, A);
			Back();
		}
	}

	private void EnemyInitRoutinesHorseheadRebonack_4BCA1()
	{
		X = 1;
		_n = (_z = X);
		From(48293);
		At_7C2A6();
		if (_to == 48293)
		{
			X = R[16];
			C = A >= 0;
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(182 + X)] = A;
				Back();
				return;
			}
			A = 2;
			R[1092 + X] = A;
			A = 7;
			Y = R[(byte)(161 + X)];
			_n = (_z = Y);
			Write(28189 + Y, A);
			Back();
		}
	}

	private void EnemyRoutinesTinsuit_4BCBC()
	{
		From(48318);
		EnemyStopsWhenHit_7DA02();
		if (_to != 48318)
		{
			return;
		}
		From(48321);
		At_7DE3D();
		if (_to != 48321)
		{
			return;
		}
		From(48324);
		LinkCollisionDetection_7D6C1();
		if (_to != 48324)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(48333);
			FloorYPosition_7DAC1();
			if (_to != 48333)
			{
				return;
			}
			A = 240;
			R[1406 + X] = A;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		From(48343);
		Gravity_7DEBE();
		if (_to != 48343)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			From(48352);
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			if (_to != 48352)
			{
				return;
			}
		}
		SimpleHorizontalMovement_7DEB8();
	}

	private void EnemyRoutinesFloatingHelmet_4BCEF()
	{
		From(48369);
		Display_7EF11();
		if (_to != 48369)
		{
			return;
		}
		From(48372);
		At_7E4D9();
		if (_to != 48372)
		{
			return;
		}
		From(48375);
		LinkCollisionDetection_7D6C1();
		if (_to != 48375)
		{
			return;
		}
		From(48378);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 48378)
		{
			return;
		}
		A = R[(byte)(42 + X)];
		Y = R[(byte)(175 + X)];
		C = Y >= 3;
		if (Y < 3)
		{
			C = A >= 196;
			_n = (_z = (byte)(A - 196));
			if (A >= 196)
			{
				A = 48;
				R[1284 + X] = A;
				R[(byte)(175 + X)]++;
				A = Read(48364 + Y);
				R[1406 + X] = A;
				A = 16;
				R[238] = A;
				A = 195;
				R[(byte)(42 + X)] = A;
				A = R[(byte)(113 + X)];
				C = (A & 0x80) != 0;
				A <<= 1;
				_c = (R[(byte)(113 + X)] & 1) != 0;
				R[(byte)(113 + X)] = (byte)((uint)(R[(byte)(113 + X)] >> 1) | (C ? 128u : 0u));
				C = _c;
				_n = (_z = R[(byte)(113 + X)]);
			}
			Gravity_7DEBE();
			return;
		}
		Y = R[1092 + X];
		_n = (_z = Y);
		if (Y == 0)
		{
			C = A >= 112;
			_n = (_z = (byte)(A - 112));
			if (A >= 112)
			{
				A = 0;
				R[(byte)(113 + X)] = A;
				R[1406 + X] = A;
				Y = R[1284 + X];
				_n = (_z = Y);
				if (Y == 0)
				{
					R[(byte)(42 + X)]--;
					R[(byte)(42 + X)]--;
					_n = (_z = R[(byte)(42 + X)]);
				}
				Back();
				return;
			}
		}
		R[1092 + X] = A;
		From(48451);
		SimpleVerticalMovement_7DEC8();
		if (_to != 48451)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		A &= 1;
		Y = A;
		A = R[1406 + X];
		C = false;
		Add(Read(48358 + Y));
		R[1406 + X] = A;
		T = Read(48356 + Y);
		C = A >= T;
		_z = (byte)(A - T);
		if (_z == 0)
		{
			R[(byte)(175 + X)]++;
		}
		A = R[18];
		_n = (_z = A);
		if (A == 0)
		{
			From(48480);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 48480)
			{
				return;
			}
			A = Read(48360 + Y);
			R[(byte)(113 + X)] = A;
		}
		R[1025 + X]++;
		A = R[1025 + X];
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A != 0)
		{
			At_4BD72();
			return;
		}
		From(48497);
		At_49BE5();
		if (_to == 48497)
		{
			At_4BD72();
		}
	}

	private void At_4BD72()
	{
		Back();
	}

	private void EnemyRoutines1HelmetheadGooma_4BD75()
	{
		A = R[1798];
		if (A != 0)
		{
			A = R[(byte)(42 + X)];
			R[0] = A;
			A = R[205];
			R[1] = A;
			A = R[(byte)(96 + X)];
			R[2] = A;
			A = 2;
			Y = R[1038 + X];
			if (Y != 0)
			{
				A = Y;
				A &= 3;
			}
			R[6] = A;
			Y = 0;
			A = R[(byte)(113 + X)];
			A |= R[(byte)(129 + X)];
			if (A != 0)
			{
				A = R[1832];
				if (A != 0)
				{
					A = R[(byte)(175 + X)];
					Y = 9;
					A &= 127;
					if (A != 0)
					{
						A &= 7;
						C = true;
						Sub(3);
						C = A >= 3;
						if (A < 3)
						{
							Y = 18;
						}
					}
					A = Read(28222);
					if (A < 128)
					{
						A = R[(byte)(129 + X)];
						if (A != 0)
						{
							Y = 36;
							C = A >= 2;
							if (A != 2)
							{
								Y = 27;
								A = R[18];
								A &= 8;
								if (A == 0)
								{
									Y = 0;
								}
							}
						}
					}
				}
			}
			A = Y;
			X = A;
			Y = 96;
			_n = (_z = Y);
			From(46598);
			At_4B72D();
			if (_to != 46598)
			{
				return;
			}
			From(46601);
			At_4B72D();
			if (_to != 46601)
			{
				return;
			}
			From(46604);
			At_4B72D();
			if (_to != 46604)
			{
				return;
			}
			X = R[16];
			A = Read(28222);
			if (A < 128)
			{
				A = R[(byte)(129 + X)];
				if (A != 2)
				{
					C = A >= 1;
					if (A == 1)
					{
						A = R[1284 + X];
						A >>= 1;
						A &= 7;
						Y = R[2];
						C = Y >= 1;
						if (Y == 1)
						{
							A ^= 7;
						}
						Y = A;
						A = R[201];
						if (A == 0)
						{
							A = R[(byte)(42 + X)];
							C = false;
							AddOnly(Read(46494 + Y));
							R[576] = A;
							R[580] = A;
							A = R[205];
							C = false;
							AddOnly(Read(46502 + Y));
							R[579] = A;
							C = false;
							Add(8);
							R[583] = A;
							A = R[201];
							if (A == 0)
							{
								goto IL_0a12;
							}
						}
					}
				}
				else
				{
					R[5] = Y;
					Y = R[(byte)(96 + X)];
					A = R[205];
					C = false;
					Add(Read(46473 + Y));
					Y--;
					_n = (_z = Y);
					if (Y != 0)
					{
						Push(A);
						Push(Flags);
						A = Pull();
						A ^= 1;
						Push(A);
						Flags = Pull();
						A = Pull();
					}
					if (!C)
					{
						Y = R[201];
						if (Y == 0)
						{
							Y = R[5];
							R[515 + Y] = A;
							R[519 + Y] = A;
							A = R[510 + Y];
							R[514 + Y] = A;
							R[518 + Y] = A;
							A = R[(byte)(42 + X)];
							R[512 + Y] = A;
							C = false;
							AddOnly(16);
							R[516 + Y] = A;
							A = 39;
							R[513 + Y] = A;
							A = 47;
							R[517 + Y] = A;
							A = R[18];
							A >>= 1;
							A &= 7;
							Y = A;
							A = R[(byte)(96 + X)];
							if (A == 2)
							{
								A = Y;
								C = false;
								AddOnly(8);
								Y = A;
							}
							A = R[205];
							C = false;
							Add(Read(46476 + Y));
							Y = R[(byte)(96 + X)];
							Y--;
							_n = (_z = Y);
							if (Y != 0)
							{
								Push(A);
								Push(Flags);
								A = Pull();
								A ^= 1;
								Push(A);
								Flags = Pull();
								A = Pull();
							}
							if (!C)
							{
								R[579] = A;
								C = false;
								AddOnly(8);
								R[583] = A;
								Y = R[(byte)(96 + X)];
								A = R[18];
								A &= 1;
								A <<= 1;
								A <<= 1;
								C = (A & 0x80) != 0;
								A <<= 1;
								AddOnly(R[579]);
								C = false;
								AddOnly(Read(46491 + Y));
								R[659] = A;
								C = false;
								AddOnly(16);
								R[663] = A;
								A = 190;
								R[657] = A;
								R[661] = A;
								A = R[578];
								R[658] = A;
								R[662] = A;
								A = R[(byte)(42 + X)];
								C = false;
								Add(18);
								R[576] = A;
								R[580] = A;
								R[656] = A;
								R[660] = A;
								goto IL_0a12;
							}
						}
					}
				}
			}
			goto IL_0ad0;
		}
		Y = 80;
		A = R[(byte)(175 + X)];
		X = 108;
		A &= 127;
		_n = (_z = A);
		if (A != 0)
		{
			A &= 7;
			C = true;
			Sub(3);
			C = A >= 3;
			_n = (_z = (byte)(A - 3));
			if (A < 3)
			{
				X = 112;
				_n = (_z = X);
			}
		}
		From(48532);
		At_7F1F4();
		if (_to != 48532)
		{
			return;
		}
		From(48535);
		At_7F0D7();
		if (_to != 48535)
		{
			return;
		}
		A = R[201];
		A &= 12;
		_n = (_z = A);
		if (A != 0)
		{
			At_4BD72();
			return;
		}
		A = R[496 + Y];
		C = true;
		Sub(12);
		Add(R[1502]);
		R[0] = A;
		Y = 96;
		_n = (_z = Y);
		From(48557);
		At_4BDD6();
		if (_to != 48557)
		{
			return;
		}
		A = Read(28222);
		_n = (_z = A);
		if (A < 128)
		{
			A = R[(byte)(96 + X)];
			_n = (_z = A);
			Push(A);
			From(48568);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 48568)
			{
				return;
			}
			A = Pull();
			R[(byte)(96 + X)] = A;
			Y++;
			A = Y;
			C = A >= R[(byte)(96 + X)];
			_n = (_z = (byte)(A - R[(byte)(96 + X)]));
			if (A != R[(byte)(96 + X)])
			{
				A = R[610];
				A ^= 64;
				_n = (_z = A);
				R[610] = A;
				R[614] = A;
			}
		}
		Back();
		return;
		IL_0a12:
		A = R[610];
		A |= 3;
		R[578] = A;
		R[582] = A;
		C = A >= 64;
		Y = 186;
		A = 188;
		R[577] = Y;
		R[581] = A;
		if (C)
		{
			R[577] = A;
			R[581] = Y;
		}
		goto IL_0ad0;
		IL_0ad0:
		A = 48;
		_n = (_z = A);
		R[(byte)(145 + X)] = A;
		Back();
	}

	private void EnemyRoutines1FloatingHelmet_4BDD0()
	{
		Y = R[(byte)(129 + X)];
		A = Read(48590 + Y);
		Y = A;
		_n = (_z = Y);
		At_4BDD6();
	}

	private void At_4BDD6()
	{
		X = R[2];
		A = R[1];
		C = false;
		AddOnly(Read(48498 + X));
		R[1] = A;
		X = R[16];
		A = R[(byte)(129 + X)];
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(116);
		X = A;
		_n = (_z = X);
		At_7F0D7();
	}

	private void EnemyRoutines1Stalfos_4BDED()
	{
		A = Y;
		_n = (_z = A);
		Push(A);
		From(48625);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 48625)
		{
			return;
		}
		A = Pull();
		Y = A;
		A = R[1184 + X];
		R[14] = A;
		A = 0;
		R[13] = A;
		A = R[1406 + X];
		if (A != 0)
		{
			X = 52;
			C = (A & 0x80) != 0;
			A <<= 1;
			if (!C)
			{
				A = R[14];
				if (A != 0)
				{
					A = R[15];
					AddOnly(48);
					if (A >= 96)
					{
						goto IL_01da;
					}
				}
				X = 56;
			}
		}
		else
		{
			A = R[(byte)(129 + X)];
			X = 60;
			if (A < 2)
			{
				C = (A & 1) != 0;
				A >>= 1;
				if (C)
				{
					A = 22;
					R[13] = A;
				}
				X = 44;
				A = R[18];
				A &= 8;
				if (A != 0)
				{
					goto IL_01da;
				}
			}
		}
		goto IL_01e2;
		IL_01da:
		X = 48;
		goto IL_01e2;
		IL_01e2:
		R[217] = X;
		A = X;
		C = false;
		Add(R[13]);
		X = A;
		_n = (_z = X);
		From(48698);
		At_7F1F4();
		if (_to != 48698)
		{
			return;
		}
		From(48701);
		At_7F0D7();
		if (_to != 48701)
		{
			return;
		}
		A = R[217];
		if (A == 56)
		{
			A = R[498 + Y];
			A &= 63;
			R[498 + Y] = A;
			R[506 + Y] = A;
			A |= 64;
			R[502 + Y] = A;
			R[510 + Y] = A;
		}
		A = R[(byte)(129 + X)];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A == 2)
		{
			A = R[201];
			A |= R[1406 + X];
			_n = (_z = A);
			if (A == 0)
			{
				A = Y;
				Push(A);
				Y = R[(byte)(96 + X)];
				A = R[1];
				Add(Read(48618 + Y));
				R[1] = A;
				A = R[(byte)(42 + X)];
				R[0] = A;
				A = Pull();
				Y = A;
				X = 64;
				_n = (_z = X);
				At_7F0D7();
				return;
			}
		}
		Back();
	}

	private void EnemyRoutines1Mago_4BE7B()
	{
		A = R[(byte)(175 + X)];
		X = 26;
		C = A >= 211;
		_n = (_z = (byte)(A - 211));
		if (A < 211)
		{
			X = 30;
			_n = (_z = X);
		}
		From(48775);
		At_7F1F4();
		if (_to == 48775)
		{
			At_7F0D7();
		}
	}

	private void At_4BE8B()
	{
		A = R[1832];
		if (A == 0)
		{
			A = R[1834];
			if (A == 0)
			{
				goto IL_037e;
			}
			A = 8;
			R[235] = A;
			R[1832]++;
		}
		Y = R[(byte)(161 + X)];
		A = Read(28189 + Y);
		_n = (_z = A);
		if (A >= 128)
		{
			Y = R[1038 + X];
			if (Y == 0)
			{
				R[(byte)(182 + X)]++;
				A = 10;
				R[217] = A;
				A = R[16];
				Push(A);
				X = 5;
				do
				{
					R[16] = X;
					A = 0;
					R[(byte)(135 + X)] = A;
					A = R[(byte)(182 + X)];
					if (A != 0)
					{
						C = A >= 1;
						if (A == 1)
						{
							X++;
							Y = 1;
							_n = (_z = Y);
							From(48838);
							At_7F27D();
							if (_to != 48838)
							{
								return;
							}
							X = R[16];
							Y = R[217];
							_n = (_z = Y);
							if (Y != 0)
							{
								goto IL_02fc;
							}
							A = R[201];
							A &= 136;
							if (A == 0)
							{
								Y = R[(byte)(161 + X)];
								A = Read(28225 + Y);
								Y = 9;
								A &= 160;
								_n = (_z = A);
								if (A < 128)
								{
									if (A != 0)
									{
										Y = 1;
										_n = (_z = Y);
									}
									goto IL_02fc;
								}
							}
						}
					}
					goto IL_031b;
					IL_031b:
					X--;
					continue;
					IL_02fc:
					From(48868);
					At_7E726();
					if (_to != 48868)
					{
						return;
					}
					goto IL_031b;
				}
				while (X < 128);
				A = Pull();
				R[16] = A;
				X = A;
				A = 128;
				R[235] = A;
			}
			goto IL_037e;
		}
		Back();
		return;
		IL_037e:
		A = Pull();
		A = Pull();
		_n = (_z = A);
		Display_7EF11();
	}

	private void At_4BEF6()
	{
		A = R[237];
		A |= 64;
		_n = (_z = A);
		R[237] = A;
		Back();
	}

	private bool GoIn4(int at)
	{
		switch (at)
		{
		case 33006:
			At_480EE();
			return true;
		case 33071:
			At_4812F();
			return true;
		case 33127:
			BuildAPointerWith81AndAValueFrom10165_48167();
			return true;
		case 33177:
			ObjectsConstructionRoutinesObject1HighXWide_48199();
			return true;
		case 33183:
			ObjectsConstructionRoutinesObject2HighXWide_4819F();
			return true;
		case 33197:
			At_481AD();
			return true;
		case 33216:
			ObjectsConstructionRoutinesObjectXHigh1WideSingl_481C0();
			return true;
		case 33222:
			ObjectsConstructionRoutinesObjectXHigh1Wide_481C6();
			return true;
		case 33245:
			At_481DD();
			return true;
		case 33264:
			GetTileCodesForObject_481F0();
			return true;
		case 33294:
			ObjectsConstructionRoutinesLavaPit2HighBottomOfS_4820E();
			return true;
		case 33342:
			ObjectsConstructionRoutinesElevator_4823E();
			return true;
		case 33349:
			SmallObjectsConstructionRoutinesLockedDoor_48245();
			return true;
		case 33369:
			SmallObjectsConstructionRoutinesWindow2High_48259();
			return true;
		case 33373:
			SmallObjectsConstructionRoutinesMauStatueFacingL_4825D();
			return true;
		case 33377:
			SmallObjectsConstructionRoutinesRaStatueFacingRi_48261();
			return true;
		case 33389:
			SmallObjectsConstructionRoutinesIronknuckleStatu_4826D();
			return true;
		case 33391:
			At_4826F();
			return true;
		case 33405:
			At_4827D();
			return true;
		case 33431:
			SmallObjectsConstructionRoutinesCrystalStatue_48297();
			return true;
		case 33462:
			ObjectsConstructionRoutinesPit2HighXWideExtendin_482B6();
			return true;
		case 33487:
			SmallObjectsConstructionRoutinesCloudLong_482CF();
			return true;
		case 33493:
			SmallObjectsConstructionRoutinesCloudShort_482D5();
			return true;
		case 33495:
			At_482D7();
			return true;
		case 34060:
			RelatedToFalseWallMaybe_4850C();
			return true;
		case 38317:
			CodeRts1_495AD();
			return true;
		case 38490:
			EnemyRoutinesStalfos_4965A();
			return true;
		case 38568:
			At_496A8();
			return true;
		case 38717:
			At_4973D();
			return true;
		case 38731:
			At_4974B();
			return true;
		case 38734:
			At_4974E();
			return true;
		case 38756:
			At_49764();
			return true;
		case 38759:
			At_49767();
			return true;
		case 38808:
			At_49798();
			return true;
		case 38818:
			At_497A2();
			return true;
		case 38819:
			At_497A3();
			return true;
		case 38837:
			At_497B5();
			return true;
		case 38860:
			EnemyRoutines1Tinsuit_497CC();
			return true;
		case 38881:
			EnemyRoutines1Guma_497E1();
			return true;
		case 38941:
			EnemyRoutines1Horsehead_4981D();
			return true;
		case 39082:
			EnemyInitRoutinesBubbleSlow_498AA();
			return true;
		case 39086:
			EnemyInitRoutinesBubbleFast_498AE();
			return true;
		case 39088:
			At_498B0();
			return true;
		case 39094:
			EnemyInitRoutinesTinsuit_498B6();
			return true;
		case 39097:
			At_498B9();
			return true;
		case 39148:
			EnemyRoutines1DrippingColumn_498EC();
			return true;
		case 39160:
			At_498F8();
			return true;
		case 39232:
			At_49940();
			return true;
		case 39235:
			At_49943();
			return true;
		case 39258:
			At_4995A();
			return true;
		case 39260:
			At_4995C();
			return true;
		case 39262:
			At_4995E();
			return true;
		case 39274:
			Code996A_4996A();
			return true;
		case 39327:
			At_4999F();
			return true;
		case 39376:
			At_499D0();
			return true;
		case 39377:
			EnemyRoutinesBubbleSlowFast_499D1();
			return true;
		case 39398:
			At_499E6();
			return true;
		case 39408:
			At_499F0();
			return true;
		case 39464:
			EnemyInitRoutinesGenerator_49A28();
			return true;
		case 39494:
			At_49A46();
			return true;
		case 39539:
			EnemyInitRoutinesCrystalSlotAndCrystal_49A73();
			return true;
		case 39563:
			EnemyRoutinesCrystal_49A8B();
			return true;
		case 39636:
			EnemyRoutinesCrystalSlot_49AD4();
			return true;
		case 39659:
			RelatedToPlacingCrystalOntoStatue_49AEB();
			return true;
		case 39723:
			CrystalFlyingUp_49B2B();
			return true;
		case 39751:
			At_49B47();
			return true;
		case 39766:
			At_49B56();
			return true;
		case 39814:
			At_49B86();
			return true;
		case 39816:
			At_49B88();
			return true;
		case 39829:
			At_49B95();
			return true;
		case 39901:
			EnemyRoutinesEnergyBallShooterLeftRight_49BDD();
			return true;
		case 39909:
			At_49BE5();
			return true;
		case 39998:
			At_49C3E();
			return true;
		case 40005:
			At_49C45();
			return true;
		case 40076:
			EnemyRoutinesIronKnuckle_49C8C();
			return true;
		case 40276:
			At_49D54();
			return true;
		case 40337:
			At_49D91();
			return true;
		case 40463:
			At_49E0F();
			return true;
		case 40470:
			At_49E16();
			return true;
		case 40471:
			At_49E17();
			return true;
		case 40492:
			At_49E2C();
			return true;
		case 40517:
			EnemyRoutines1IronKnuckle_49E45();
			return true;
		case 40634:
			At_49EBA();
			return true;
		case 40641:
			EnemyRoutinesTinsuitGenerator_49EC1();
			return true;
		case 43693:
			CodeRts2_4AAAD();
			return true;
		case 43928:
			EnemyRoutinesFallingBlockGenerator_4AB98();
			return true;
		case 44009:
			EnemyRoutinesFallingBlock_4ABE9();
			return true;
		case 44194:
			At_4ACA2();
			return true;
		case 44205:
			At_4ACAD();
			return true;
		case 44250:
			At_4ACDA();
			return true;
		case 44301:
			At_4AD0D();
			return true;
		case 44329:
			RelatedToHelmetheadMaybe0_4AD29();
			return true;
		case 44432:
			RelatedToHelmetheadMaybe1_4AD90();
			return true;
		case 44436:
			At_4AD94();
			return true;
		case 44446:
			At_4AD9E();
			return true;
		case 44452:
			At_4ADA4();
			return true;
		case 44456:
			At_4ADA8();
			return true;
		case 44468:
			At_4ADB4();
			return true;
		case 44473:
			At_4ADB9();
			return true;
		case 44479:
			At_4ADBF();
			return true;
		case 44498:
			At_4ADD2();
			return true;
		case 44500:
			At_4ADD4();
			return true;
		case 44502:
			At_4ADD6();
			return true;
		case 44512:
			At_4ADE0();
			return true;
		case 44560:
			At_4AE10();
			return true;
		case 44561:
			At_4AE11();
			return true;
		case 44576:
			At_4AE20();
			return true;
		case 44592:
			At_4AE30();
			return true;
		case 44611:
			At_4AE43();
			return true;
		case 44614:
			At_4AE46();
			return true;
		case 44623:
			At_4AE4F();
			return true;
		case 44667:
			At_4AE7B();
			return true;
		case 44722:
			At_4AEB2();
			return true;
		case 44730:
			At_4AEBA();
			return true;
		case 44733:
			At_4AEBD();
			return true;
		case 44755:
			At_4AED3();
			return true;
		case 44817:
			At_4AF11();
			return true;
		case 44818:
			At_4AF12();
			return true;
		case 44838:
			At_4AF26();
			return true;
		case 44885:
			At_4AF55();
			return true;
		case 44889:
			At_4AF59();
			return true;
		case 44891:
			At_4AF5B();
			return true;
		case 44897:
			At_4AF61();
			return true;
		case 44945:
			At_4AF91();
			return true;
		case 44979:
			At_4AFB3();
			return true;
		case 44988:
			At_4AFBC();
			return true;
		case 45186:
			At_4B082();
			return true;
		case 45229:
			At_4B0AD();
			return true;
		case 45310:
			At_4B0FE();
			return true;
		case 45319:
			At_4B107();
			return true;
		case 45343:
			At_4B11F();
			return true;
		case 45376:
			At_4B140();
			return true;
		case 45395:
			At_4B153();
			return true;
		case 45396:
			At_4B154();
			return true;
		case 45418:
			At_4B16A();
			return true;
		case 45512:
			At_4B1C8();
			return true;
		case 45534:
			At_4B1DE();
			return true;
		case 45539:
			At_4B1E3();
			return true;
		case 45545:
			At_4B1E9();
			return true;
		case 45581:
			At_4B20D();
			return true;
		case 45631:
			At_4B23F();
			return true;
		case 45712:
			At_4B290();
			return true;
		case 45884:
			At_4B33C();
			return true;
		case 45891:
			At_4B343();
			return true;
		case 45922:
			At_4B362();
			return true;
		case 45962:
			At_4B38A();
			return true;
		case 45992:
			At_4B3A8();
			return true;
		case 46124:
			At_4B42C();
			return true;
		case 46137:
			At_4B439();
			return true;
		case 46199:
			At_4B477();
			return true;
		case 46205:
			At_4B47D();
			return true;
		case 46213:
			At_4B485();
			return true;
		case 46219:
			At_4B48B();
			return true;
		case 46326:
			At_4B4F6();
			return true;
		case 46395:
			At_4B53B();
			return true;
		case 46423:
			At_4B557();
			return true;
		case 46428:
			At_4B55C();
			return true;
		case 46893:
			At_4B72D();
			return true;
		case 47024:
			EnemyRoutines1Bubble_4B7B0();
			return true;
		case 47045:
			EnemyRoutinesMago_4B7C5();
			return true;
		case 47155:
			EnemyRoutines1RaFlyingUnicornHead_4B833();
			return true;
		case 47166:
			EnemyRoutinesHiddenRedJar_4B83E();
			return true;
		case 47201:
			EnemyRoutinesMauGenerator_4B861();
			return true;
		case 47209:
			At_4B869();
			return true;
		case 47218:
			At_4B872();
			return true;
		case 47291:
			EnemyRoutinesMauWolfHead_4B8BB();
			return true;
		case 47356:
			EnemyInitRoutinesEnergyBallShooterLeftRight_4B8FC();
			return true;
		case 47364:
			EnemyRoutines1Mau_4B904();
			return true;
		case 47369:
			EnemyRoutinesMoa_4B909();
			return true;
		case 47420:
			At_4B93C();
			return true;
		case 47469:
			At_4B96D();
			return true;
		case 47484:
			At_4B97C();
			return true;
		case 47505:
			At_4B991();
			return true;
		case 47524:
			At_4B9A4();
			return true;
		case 47550:
			At_4B9BE();
			return true;
		case 47551:
			EnemyRoutinesDrippingColumn_4B9BF();
			return true;
		case 47562:
			At_4B9CA();
			return true;
		case 47603:
			At_4B9F3();
			return true;
		case 47604:
			EnemyInitRoutinesRaUnicornHead_4B9F4();
			return true;
		case 47648:
			EnemyRoutinesRaUnicornHead_4BA20();
			return true;
		case 47703:
			EnemyRoutinesGuma_4BA57();
			return true;
		case 47811:
			EnemyRoutinesHelmetheadGooma_4BAC3();
			return true;
		case 47967:
			EnemyRoutinesHorsehead_4BB5F();
			return true;
		case 47985:
			At_4BB71();
			return true;
		case 48060:
			At_4BBBC();
			return true;
		case 48068:
			At_4BBC4();
			return true;
		case 48145:
			At_4BC11();
			return true;
		case 48163:
			IncreaseAnimationFrameAndSetTimerForNextAIMaybe_4BC23();
			return true;
		case 48170:
			At_4BC2A();
			return true;
		case 48206:
			RelatedToHorsehead_4BC4E();
			return true;
		case 48254:
			EnemyInitRoutinesHelmetheadGoomaBarba_4BC7E();
			return true;
		case 48289:
			EnemyInitRoutinesHorseheadRebonack_4BCA1();
			return true;
		case 48316:
			EnemyRoutinesTinsuit_4BCBC();
			return true;
		case 48367:
			EnemyRoutinesFloatingHelmet_4BCEF();
			return true;
		case 48498:
			At_4BD72();
			return true;
		case 48501:
			EnemyRoutines1HelmetheadGooma_4BD75();
			return true;
		case 48592:
			EnemyRoutines1FloatingHelmet_4BDD0();
			return true;
		case 48598:
			At_4BDD6();
			return true;
		case 48621:
			EnemyRoutines1Stalfos_4BDED();
			return true;
		case 48763:
			EnemyRoutines1Mago_4BE7B();
			return true;
		case 48779:
			At_4BE8B();
			return true;
		case 48886:
			At_4BEF6();
			return true;
		default:
			return false;
		}
	}

	private void At_580EE()
	{
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		X = A;
		X--;
		A = R[1840];
		A &= 240;
		C = A >= 240;
		if (A == 240)
		{
			A = X;
			C = false;
			Add(15);
			X = A;
		}
		A = X;
		_n = (_z = A);
		From(33030);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_5812F()
	{
		A = X;
		_n = (_z = A);
		From(33074);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void BuildAPointerWith81AndAValueFrom14177_5817B()
	{
		X = R[268];
		A = Read(33143 + X);
		R[12] = A;
		A = 129;
		R[13] = A;
		Y = 8;
		A = Read(Word(12) + Y);
		_n = (_z = A);
		R[269] = A;
		Back();
	}

	private void ObjectsConstructionRoutinesObject1HighXWide_581AD()
	{
		From(33199);
		At_58201();
		if (_to == 33199)
		{
			At_581BE();
		}
	}

	private void ObjectsConstructionRoutines2HighXWide_581B3()
	{
		From(33205);
		ObjectsConstructionRoutinesObject1HighXWide_581AD();
		if (_to == 33205)
		{
			A = R[0];
			_n = (_z = A);
			R[274] = A;
			From(33213);
			At_7DF4C();
			if (_to == 33213)
			{
				At_581BE();
			}
		}
	}

	private void At_581BE()
	{
		A = R[1841];
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33222);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33222)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33228);
			SetTileAndMoveRight1Column_7DEE7();
			if (_to != 33228)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void ObjectsConstructionRoutinesXHigh1WideSingleTileT_581D1()
	{
		From(33235);
		At_58201();
		if (_to == 33235)
		{
			At_581EE();
		}
	}

	private void ObjectsConstructionRoutinesObjectXHigh1Wide_581D7()
	{
		From(33241);
		At_58201();
		if (_to != 33241)
		{
			return;
		}
		From(33244);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33244)
		{
			A = R[274];
			_n = (_z = A);
			From(33250);
			At_7DF56();
			if (_to == 33250)
			{
				R[1840] = A;
				R[1841]--;
				A = R[0];
				_n = (_z = A);
				R[274] = A;
				At_581EE();
			}
		}
	}

	private void At_581EE()
	{
		A = R[1841];
		A &= 15;
		X = A;
		_n = (_z = X);
		From(33270);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33270)
		{
			return;
		}
		do
		{
			A = R[274];
			_n = (_z = A);
			From(33276);
			At_7DF56();
			if (_to != 33276)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_58201()
	{
		A = X;
		A <<= 1;
		X = A;
		Y = 1;
		A = Read(Word(212) + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		A = Read(33197 + X);
		if (!C)
		{
			A = Read(33167 + X);
		}
		R[274] = A;
		A = Read(33198 + X);
		_n = (_z = A);
		if (!C)
		{
			A = Read(33168 + X);
			_n = (_z = A);
		}
		R[0] = A;
		Back();
	}

	private void ObjectsConstructionRoutinesObjectLavaPit3HighBot_5821F()
	{
		A = R[1840];
		A &= 15;
		A |= 160;
		R[1840] = A;
		A = 131;
		R[274] = A;
		do
		{
			A = R[1841];
			A &= 15;
			X = A;
			_n = (_z = X);
			From(33334);
			SetRAMAddressForObject0E0F_7C944();
			if (_to != 33334)
			{
				return;
			}
			do
			{
				A = R[274];
				_n = (_z = A);
				From(33340);
				SetTileAndMoveRight1Column_7DEE7();
				if (_to != 33340)
				{
					return;
				}
				X--;
			}
			while (X < 128);
			A = 132;
			_n = (_z = A);
			R[274] = A;
			From(33351);
			At_7DF4C();
			if (_to != 33351)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void ObjectsConstructionRoutinesObjectElevator_5824F()
	{
		A = R[266];
		_n = (_z = A);
		R[1879] = A;
		Back();
	}

	private void SmallObjectsConstructionRoutinesLockedDoor_58256()
	{
		A = R[266];
		_n = (_z = A);
		R[1880] = A;
		Back();
	}

	private void SmallObjectsConstructionRoutinesWindow2High_5826A()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_58280();
		}
		else
		{
			SmallObjectsConstructionRoutinesRaStatueFacingRi_5826E();
		}
	}

	private void SmallObjectsConstructionRoutinesRaStatueFacingRi_5826E()
	{
		X = 1;
		_n = (_z = X);
		if (X != 0)
		{
			At_58280();
		}
		else
		{
			SmallObjectsConstructionRoutinesMauStatueFacingR_58272();
		}
	}

	private void SmallObjectsConstructionRoutinesMauStatueFacingR_58272()
	{
		X = 2;
		_n = (_z = X);
		if (X != 0)
		{
			At_58280();
		}
		else
		{
			Lost(33398);
		}
	}

	private void SmallObjectsConstructionRoutinesFokkaStatue_5827E()
	{
		X = 3;
		_n = (_z = X);
		At_58280();
	}

	private void At_58280()
	{
		From(33410);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33410)
		{
			A = Read(33398 + X);
			_n = (_z = A);
			From(33416);
			At_7DF56();
			if (_to == 33416)
			{
				A = Read(33402 + X);
				_n = (_z = A);
				Write(Word(14) + Y, A);
				Back();
			}
		}
	}

	private void SmallObjectsConstructionRoutinesPitExtendingToBo_5828F()
	{
		From(33425);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33425)
		{
			return;
		}
		do
		{
			A = 64;
			_n = (_z = A);
			From(33430);
			At_7DF56();
			if (_to != 33430)
			{
				return;
			}
			A &= 240;
			C = A >= 208;
			_n = (_z = (byte)(A - 208));
		}
		while (A < 208);
		Back();
	}

	private void SmallObjectsConstructionRoutinesZelda_5829E()
	{
		From(33440);
		SetRAMAddressForObject0E0F_7C944();
		if (_to != 33440)
		{
			return;
		}
		X = 1;
		A = 134;
		while (true)
		{
			Write(Word(14) + Y, A);
			Y++;
			X--;
			_n = (_z = X);
			if (X >= 128)
			{
				break;
			}
			A = 135;
		}
		Back();
	}

	private void SmallObjectsConstructionRoutinesCloudLong_582B1()
	{
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_582B9();
		}
		else
		{
			Lost(33461);
		}
	}

	private void SmallObjectsConstructionRoutinesCloudShort_582B7()
	{
		X = 1;
		_n = (_z = X);
		At_582B9();
	}

	private void At_582B9()
	{
		From(33467);
		SetRAMAddressForObject0E0F_7C944();
		if (_to == 33467)
		{
			A = 194;
			Write(Word(14) + Y, A);
			Y++;
			A = Read(33461 + X);
			_n = (_z = A);
			Write(Word(14) + Y, A);
			Back();
		}
	}

	private void At_5850C()
	{
		Push(A);
		A &= 192;
		C = false;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		Y = A;
		Y--;
		A = Pull();
		T = Read(33611 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		Back();
	}

	private void RoutinesRelatedToEndingSequence_58B50()
	{
		A = 5;
		R[1897] = A;
		A = 5;
		R[1799] = A;
		A = 62;
		Y = R[1889];
		_n = (_z = Y);
		if (Y == 0)
		{
			A = 61;
			_n = (_z = A);
		}
		R[1377] = A;
		At_7C722();
	}

	private void At_58B69()
	{
		Y = R[1889];
		if (Y == 0)
		{
			X = 4;
			R[235] = X;
			A = 6;
			R[1799] = A;
		}
		A = Read(8194);
		A = R[255];
		A &= 251;
		Write(8192, A);
		A = 32;
		Write(8198, A);
		A = 0;
		Write(8198, A);
		Y = 3;
		A = 154;
		do
		{
			X = 32;
			do
			{
				Write(8199, A);
				X--;
			}
			while (X != 0);
			A ^= 1;
			Y--;
		}
		while (Y < 128);
		A = 35;
		Write(8198, A);
		A = 192;
		Write(8198, A);
		Y = 8;
		do
		{
			A = 85;
			Write(8199, A);
			Y--;
		}
		while (Y != 0);
		R[1846]++;
		_n = (_z = R[1846]);
		Back();
	}

	private void At_58BBF()
	{
		X = R[769];
		Y = 0;
		do
		{
			A = Read(35763 + Y);
			R[770 + X] = A;
			X++;
			Y++;
		}
		while (Y != 8);
		A = R[18];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A &= 3;
		Y = A;
		A = Read(35771 + Y);
		R[767 + X] = A;
		X--;
		R[769] = X;
		A = R[1889];
		_n = (_z = A);
		From(35814);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_58C1D()
	{
		Y = 7;
		do
		{
			A = Read(35845 + Y);
			R[560 + Y] = A;
			Y--;
		}
		while (Y < 128);
		A = 3;
		R[562] = A;
		A |= 64;
		_n = (_z = A);
		R[566] = A;
		From(35892);
		At_58C38();
		if (_to == 35892)
		{
			At_58C44();
		}
	}

	private void At_58C38()
	{
		Y = 15;
		do
		{
			A = Read(35853 + Y);
			R[528 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		Back();
	}

	private void At_58C44()
	{
		A = R[55];
		if (A == 0)
		{
			A = 96;
			R[55] = A;
		}
		R[55]--;
		_n = (_z = R[55]);
		if (R[55] == 0)
		{
			R[1889]++;
			A = R[1889];
			C = A >= 10;
			_n = (_z = (byte)(A - 10));
			if (A == 10)
			{
				A = 8;
				_n = (_z = A);
				R[235] = A;
			}
		}
		Back();
	}

	private void At_58C5F()
	{
		From(35937);
		At_58C38();
		if (_to != 35937)
		{
			return;
		}
		A = R[56];
		C = A >= 96;
		_n = (_z = (byte)(A - 96));
		if (A == 96)
		{
			From(35946);
			At_58C8B();
			if (_to == 35946)
			{
				At_58C44();
			}
			return;
		}
		A = R[56];
		if (A == 0)
		{
			X = 2;
			do
			{
				A = 160;
				R[(byte)(56 + X)] = A;
				A = 120;
				R[(byte)(59 + X)] = A;
				X--;
			}
			while (X < 128);
		}
		A = R[18];
		A &= 7;
		_n = (_z = A);
		if (A != 0)
		{
			At_58C8B();
			return;
		}
		R[56]--;
		R[60]++;
		R[61]--;
		_n = (_z = R[61]);
		At_58C8B();
	}

	private void At_58C8B()
	{
		X = 2;
		do
		{
			A = X;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			Y = A;
			A = R[(byte)(56 + X)];
			R[560 + Y] = A;
			R[564 + Y] = A;
			A = 214;
			R[561 + Y] = A;
			R[565 + Y] = A;
			A = 3;
			R[562 + Y] = A;
			A |= 64;
			R[566 + Y] = A;
			A = R[(byte)(59 + X)];
			R[563 + Y] = A;
			C = false;
			Add(8);
			R[567 + Y] = A;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_58CBB()
	{
		From(36029);
		At_58C8B();
		if (_to != 36029)
		{
			return;
		}
		From(36032);
		At_58C38();
		if (_to != 36032)
		{
			return;
		}
		A = R[51];
		if (A == 0)
		{
			A = 4;
			R[236] = A;
			A = 224;
			R[1867] = A;
			R[51]++;
		}
		A = R[1873];
		Write(27084, A);
		A = R[1867];
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A == 0)
		{
			R[1867] = A;
			At_58C44();
			return;
		}
		X = R[769];
		C = X >= 25;
		_n = (_z = (byte)(X - 25));
		if (X >= 25)
		{
			Back();
			return;
		}
		R[1867]--;
		A = 63;
		R[770 + X] = A;
		A = 16;
		R[771 + X] = A;
		A = 4;
		R[772 + X] = A;
		Y = 3;
		A = Read(Word(212) + Y);
		Y++;
		A &= 56;
		if (A == 8)
		{
			A = R[1799];
			A |= R[1925];
			if (A == 0)
			{
				Y++;
			}
		}
		A = R[1867];
		A &= 127;
		if (A != 0)
		{
			A &= 3;
			Y = A;
		}
		A = Read(27086 + Y);
		R[774 + X] = A;
		A = Read(27092 + Y);
		R[775 + X] = A;
		A = Read(27098 + Y);
		R[776 + X] = A;
		A = R[1867];
		C = (A & 0x80) != 0;
		A <<= 1;
		if (!C)
		{
			Y = 4;
		}
		A = Read(27080 + Y);
		R[773 + X] = A;
		A = byte.MaxValue;
		R[777 + X] = A;
		A = X;
		C = false;
		Add(7);
		R[769] = A;
		A = R[1867];
		_n = (_z = A);
		if (A != 0)
		{
			At_58D8C();
		}
		else
		{
			At_58C44();
		}
	}

	private void ChangeTileOfZeldaToWakeHerUp_58D64()
	{
		Y = 0;
		X = R[769];
		do
		{
			A = Read(36174 + Y);
			R[770 + X] = A;
			X++;
			Y++;
			C = Y >= 22;
		}
		while (Y != 22);
		X--;
		_n = (_z = X);
		R[769] = X;
		From(36219);
		At_58C8B();
		if (_to != 36219)
		{
			return;
		}
		From(36222);
		At_58C38();
		if (_to != 36222)
		{
			return;
		}
		From(36225);
		At_58C44();
		if (_to == 36225)
		{
			A = R[55];
			_n = (_z = A);
			if (A != 0)
			{
				At_58D8C();
				return;
			}
			Write(8193, A);
			R[1846] = A;
			At_58D8C();
		}
	}

	private void At_58D8C()
	{
		Back();
	}

	private void At_58DBA()
	{
		X = R[769];
		Y = 0;
		do
		{
			A = Read(36269 + Y);
			R[770 + X] = A;
			X++;
			Y++;
			C = Y >= 13;
		}
		while (Y != 13);
		X--;
		_n = (_z = X);
		R[769] = X;
		From(36305);
		At_58DD5();
		if (_to == 36305)
		{
			At_58C44();
		}
	}

	private void At_58DD5()
	{
		Y = 31;
		do
		{
			A = Read(36237 + Y);
			R[528 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		Back();
	}

	private void At_58E0A()
	{
		while (true)
		{
			From(36364);
			At_58DD5();
			if (_to != 36364)
			{
				return;
			}
			X = R[62];
			A = Read(36321 + X);
			C = A >= byte.MaxValue;
			if (A == byte.MaxValue)
			{
				A = 0;
				_n = (_z = A);
				R[51] = A;
				At_58C44();
				return;
			}
			C = A >= 0;
			if (A != 0)
			{
				break;
			}
			R[62]++;
			_n = (_z = R[62]);
		}
		A = R[18];
		A &= 15;
		_n = (_z = A);
		if (A == 0)
		{
			A = 33;
			R[0] = A;
			A = 203;
			R[1] = A;
			A = R[62];
			while (true)
			{
				_n = (byte)(A - 10);
				if (_n >= 128)
				{
					break;
				}
				C = true;
				SubOnly(10);
				Push(A);
				A = R[1];
				C = false;
				Add(64);
				R[1] = A;
				if (C)
				{
					R[0]++;
				}
				A = Pull();
			}
			R[62]++;
			C = false;
			Add(R[1]);
			R[771] = A;
			A = R[0];
			R[770] = A;
			A = 1;
			R[772] = A;
			A = Read(36321 + X);
			R[773] = A;
			A = byte.MaxValue;
			R[774] = A;
			A = 2;
			_n = (_z = A);
			R[239] = A;
		}
		Back();
	}

	private void At_58E6F()
	{
		A = R[1889];
		C = A >= 13;
		if (A != 13)
		{
			C = A >= 9;
			_n = (_z = (byte)(A - 9));
			if (A != 9)
			{
				From(36476);
				At_58DD5();
				if (_to != 36476)
				{
					return;
				}
			}
			else
			{
				From(36482);
				At_58F6B();
				if (_to != 36482)
				{
					return;
				}
			}
		}
		A = R[51];
		_n = (_z = A);
		From(36487);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_58E8E()
	{
		A = 33;
		R[39] = A;
		A = 96;
		R[40] = A;
		A = 216;
		R[46] = A;
		A = 0;
		R[63] = A;
		R[51]++;
		_n = (_z = R[51]);
		Back();
	}

	private void At_58EAE()
	{
		A = R[18];
		A &= 7;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[63];
			if (A == 0)
			{
				A = R[40];
				C = false;
				Add(32);
				R[771] = A;
				A = R[39];
				Add(0);
				R[770] = A;
				X = 6;
				do
				{
					A = Read(36513 + X);
					R[772 + X] = A;
					X--;
				}
				while (X < 128);
				A = R[50];
				A &= 14;
				A >>= 1;
				X = A;
				A = R[46];
				R[775] = A;
				C = A >= 240;
				if (A == 240)
				{
					X = 1;
				}
				A = Read(36520 + X);
				R[777] = A;
				R[50]++;
				A = R[50];
				A &= 3;
				if (A == 0)
				{
					A = R[46];
					C = false;
					Add(8);
					R[46] = A;
				}
			}
			R[51]++;
			_n = (_z = R[51]);
		}
		Back();
	}

	private void At_58F1B()
	{
		A = R[55];
		_n = (_z = A);
		if (A == 0)
		{
			A = 0;
			_n = (_z = A);
			R[0] = A;
			From(36645);
			At_58FF6();
			if (_to != 36645)
			{
				return;
			}
			R[63]++;
			A = R[63];
			C = A >= 4;
			if (A == 4)
			{
				A = 0;
				R[63] = A;
				A = R[40];
				C = false;
				Add(32);
				R[40] = A;
				A = R[39];
				Add(0);
				R[39] = A;
				A = R[1889];
				if (A != 13)
				{
					A = R[39];
					if (A == 34)
					{
						A = R[40];
						C = A >= 224;
						_n = (_z = (byte)(A - 224));
						if (A == 224)
						{
							goto IL_0220;
						}
					}
				}
				A = R[39];
				C = A >= 35;
				if (A == 35)
				{
					A = R[40];
					if (A != 0)
					{
						A = 0;
						_n = (_z = A);
						R[63] = A;
						R[40] = A;
						goto IL_0220;
					}
				}
			}
			R[51]--;
			_n = (_z = R[51]);
			Back();
			return;
		}
		goto IL_0220;
		IL_0220:
		At_58C44();
	}

	private void At_58F68()
	{
		From(36714);
		At_58C44();
		if (_to == 36714)
		{
			At_58F6B();
		}
	}

	private void At_58F6B()
	{
		From(36717);
		At_58DD5();
		if (_to == 36717)
		{
			A = 117;
			R[531] = A;
			R[547] = A;
			A = 125;
			R[535] = A;
			R[551] = A;
			A = 123;
			R[539] = A;
			R[555] = A;
			A = 131;
			_n = (_z = A);
			R[543] = A;
			R[559] = A;
			Back();
		}
	}

	private void At_58F9E()
	{
		A = R[55];
		_n = (_z = A);
		if (A == 0)
		{
			Y = 14;
			do
			{
				A = Read(36751 + Y);
				R[770 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = 1;
			_n = (_z = A);
			R[51] = A;
		}
		At_58F68();
	}

	private void At_58FB4()
	{
		A = R[55];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[18];
			A &= 7;
			_n = (_z = A);
			if (A == 0)
			{
				A = 16;
				_n = (_z = A);
				R[0] = A;
				From(36804);
				At_58FF6();
				if (_to != 36804)
				{
					return;
				}
				R[63]++;
				A = R[63];
				C = A >= 4;
				_n = (_z = (byte)(A - 4));
				if (A == 4)
				{
					A = 0;
					R[63] = A;
					A = R[40];
					C = true;
					Sub(32);
					R[40] = A;
					A = R[39];
					Sub(0);
					R[39] = A;
					C = A >= 33;
					_n = (_z = (byte)(A - 33));
					if (A == 33)
					{
						A = R[40];
						C = A >= 64;
						_n = (_z = (byte)(A - 64));
						if (A == 64)
						{
							A = 17;
							R[43] = A;
							A = 0;
							_n = (_z = A);
							R[44] = A;
							R[51] = A;
							goto IL_0246;
						}
					}
				}
			}
			Back();
			return;
		}
		goto IL_0246;
		IL_0246:
		At_58C44();
	}

	private void At_58FF6()
	{
		X = 0;
		A = R[63];
		A <<= 1;
		A <<= 1;
		A |= R[0];
		Y = A;
		A = R[39];
		R[770] = A;
		A = R[40];
		R[771] = A;
		C = false;
		Add(32);
		R[806] = A;
		A = R[39];
		Add(0);
		R[805] = A;
		A = 32;
		_n = (_z = A);
		R[772] = A;
		R[807] = A;
		At_5901E();
	}

	private void At_5901E()
	{
		Round_5901E(0);
	}

	private void At_5903A()
	{
		Round_5901E(1);
	}

	private void Round_5901E(int at)
	{
		if (at == 0)
		{
			goto IL_000b;
		}
		if (at != 1)
		{
			return;
		}
		goto IL_0110;
		IL_000b:
		A = Read(36603 + Y);
		R[773 + X] = A;
		A = Read(36604 + Y);
		R[774 + X] = A;
		A = Read(36605 + Y);
		R[808 + X] = A;
		A = Read(36606 + Y);
		R[809 + X] = A;
		X++;
		X++;
		C = X >= 32;
		_z = (byte)(X - 32);
		goto IL_0110;
		IL_0110:
		if (_z == 0)
		{
			A = byte.MaxValue;
			_n = (_z = A);
			R[840] = A;
			Back();
			return;
		}
		goto IL_000b;
	}

	private void At_59042()
	{
		A = 0;
		R[1893] = A;
		A = R[51];
		_n = (_z = A);
		From(36939);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_59075()
	{
		Y = 28;
		do
		{
			A = Read(36952 + Y);
			R[770 + Y] = A;
			Y--;
		}
		while (Y < 128);
		A = 17;
		R[41] = A;
		A = 0;
		R[42] = A;
		R[63] = A;
		R[51]++;
		_n = (_z = R[51]);
		Back();
	}

	private void At_5908D()
	{
		A = 0;
		R[2] = A;
		A = R[84];
		A <<= 1;
		Y = A;
		A = Read(37465 + Y);
		R[0] = A;
		A = Read(37466 + Y);
		R[1] = A;
		Y = 0;
		do
		{
			A = Read(Word(0) + Y);
			R[770 + Y] = A;
			Y++;
			C = A >= byte.MaxValue;
		}
		while (A != byte.MaxValue);
		R[51]++;
		_n = (_z = R[51]);
		Back();
	}

	private void At_590FE()
	{
		A = R[55];
		if (A == 0)
		{
			Y = R[85];
			A = Read(37038 + Y);
			R[55] = A;
		}
		R[55]--;
		_n = (_z = R[55]);
		if (R[55] == 0)
		{
			A = R[84];
			A &= 1;
			A <<= 1;
			X = A;
			A = Read(37046 + X);
			R[0] = A;
			A = Read(37047 + X);
			R[1] = A;
			A = 63;
			R[770] = A;
			A = R[84];
			A &= 1;
			X = A;
			A = Read(37114 + X);
			R[771] = A;
			A = 4;
			R[772] = A;
			A = R[85];
			A <<= 1;
			A <<= 1;
			Y = A;
			X = 0;
			do
			{
				A = Read(Word(0) + Y);
				R[773 + X] = A;
				Y++;
				X++;
			}
			while (X != 4);
			A = byte.MaxValue;
			R[777] = A;
			R[85]++;
			Y = R[85];
			A = Read(37038 + Y);
			R[55] = A;
			C = Y >= 4;
			_n = (_z = (byte)(Y - 4));
			if (Y == 4)
			{
				R[84]++;
				A = R[84];
				A &= 1;
				Y = A;
				A = Read(36950 + Y);
				R[51] = A;
				A = Read(37116 + Y);
				_n = (_z = A);
				R[85] = A;
			}
		}
		Back();
	}

	private void At_59173()
	{
		A = R[84];
		C = A >= 18;
		if (A == 18)
		{
			A = 0;
			R[63] = A;
			R[50] = A;
			R[51] = A;
			X = 2;
			do
			{
				A = Read(37224 + X);
				R[(byte)(56 + X)] = A;
				A = Read(37227 + X);
				R[(byte)(59 + X)] = A;
				X--;
			}
			while (X < 128);
			R[1889]++;
			_n = (_z = R[1889]);
			Back();
			return;
		}
		A = R[84];
		C = A >= 16;
		if (A == 16)
		{
			Y = 4;
			do
			{
				A = Read(37230 + Y);
				R[770 + Y] = A;
				Y--;
			}
			while (Y < 128);
		}
		R[51]++;
		_n = (_z = R[51]);
		Back();
	}

	private void At_591A8()
	{
		A = R[55];
		if (A == 0)
		{
			Y = R[85];
			A = Read(37038 + Y);
			R[55] = A;
		}
		R[55]--;
		_n = (_z = R[55]);
		if (R[55] == 0)
		{
			A = Read(37046);
			R[0] = A;
			A = Read(37047);
			R[1] = A;
			A = 63;
			R[770] = A;
			A = 0;
			R[771] = A;
			A = 4;
			R[772] = A;
			A = R[85];
			A <<= 1;
			A <<= 1;
			Y = A;
			X = 0;
			do
			{
				A = Read(Word(0) + Y);
				R[773 + X] = A;
				Y++;
				X++;
			}
			while (X != 4);
			A = 63;
			R[777] = A;
			A = 8;
			R[778] = A;
			A = 4;
			R[779] = A;
			X = 0;
			A = R[85];
			A <<= 1;
			A <<= 1;
			A |= 32;
			Y = A;
			do
			{
				A = Read(Word(0) + Y);
				R[780 + X] = A;
				Y++;
				X++;
			}
			while (X != 4);
			A = byte.MaxValue;
			R[780 + X] = A;
			R[85]++;
			A = R[85];
			C = A >= 8;
			_n = (_z = (byte)(A - 8));
			if (A == 8)
			{
				A = 0;
				R[85] = A;
				A = Read(36951);
				_n = (_z = A);
				R[51] = A;
			}
		}
		Back();
	}

	private void At_5921C()
	{
		A = 1;
		R[1952] = A;
		A = 0;
		R[1909] = A;
		R[1910] = A;
		Y = 105;
		do
		{
			Write(1792 + Y, A);
			Y--;
		}
		while (Y != 0);
		Y = 192;
		do
		{
			Write(1792 + Y, A);
			Y++;
		}
		while (Y != 0);
		Y = 15;
		do
		{
			R[224 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		From(37443);
		At_7D293();
		if (_to == 37443)
		{
			R[1900]++;
			_n = (_z = R[1900]);
			Back();
		}
	}

	private void At_59248()
	{
		From(37450);
		At_58C8B();
		if (_to == 37450)
		{
			A = R[247];
			A &= 16;
			_n = (_z = A);
			if (A != 0)
			{
				R[1889]++;
				_n = (_z = R[1889]);
			}
			Back();
		}
	}

	private void CodeRts_595AD()
	{
		Back();
	}

	private void EnemyRoutines2BubbleSlowOrFast_5962C()
	{
		A = 2;
		R[2] = A;
		A = R[18];
		A &= 3;
		R[3] = A;
		X = 90;
		_n = (_z = X);
		At_7EF03();
	}

	private void EnemyInitRoutinesRa_5963B()
	{
		A = R[41];
		Sub(48);
		R[(byte)(42 + X)] = A;
		Y = R[95];
		A = R[1836];
		Add(Read(38494 + Y));
		R[(byte)(78 + X)] = A;
		A = R[1834];
		Add(0);
		R[(byte)(60 + X)] = A;
		A = Read(38496 + Y);
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(38489);
		At_7DAC7();
		if (_to == 38489)
		{
			R[(byte)(175 + X)] = A;
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		}
	}

	private void EnemyRoutines1Ra_59667()
	{
		A = R[201];
		A &= 12;
		_n = (_z = A);
		if (A != 0)
		{
			From(38511);
			EnemyInitRoutinesRa_5963B();
			if (_to != 38511)
			{
				return;
			}
		}
		From(38514);
		EnemyStopsWhenHit_7DA02();
		if (_to != 38514)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		A &= 1;
		Y = A;
		A = R[1406 + X];
		C = false;
		Add(Read(38499 + Y));
		R[1406 + X] = A;
		T = Read(38501 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z == 0)
		{
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
		}
		From(38539);
		SimpleVerticalMovement_7DEC8();
		if (_to != 38539)
		{
			return;
		}
		From(38542);
		SimpleHorizontalMovement_7DEB8();
		if (_to == 38542)
		{
			From(38545);
			At_7DE40();
			if (_to == 38545)
			{
				LinkCollisionDetection_7D6C1();
			}
		}
	}

	private void EnemyRoutines2Ra_59695()
	{
		X = 74;
		A = R[2];
		A ^= 3;
		_n = (_z = A);
		R[2] = A;
		At_7F0D7();
	}

	private void EnemyRoutines2FireRopeJumpingOrMoving_596A0()
	{
		A = 70;
		_n = (_z = A);
		At_7F0CC();
	}

	private void EnemyRoutines2GiantBot_596A5()
	{
		Y = 80;
		A = 2;
		R[2] = A;
		X = 60;
		_n = (_z = X);
		From(38575);
		At_7F1F4();
		if (_to != 38575)
		{
			return;
		}
		From(38578);
		At_7F0D7();
		if (_to != 38578)
		{
			return;
		}
		A = R[201];
		Push(A);
		A <<= 1;
		A <<= 1;
		A &= 15;
		R[201] = A;
		A = R[(byte)(42 + X)];
		R[0] = A;
		A = R[1];
		C = false;
		Add(16);
		R[1] = A;
		R[2]--;
		X = 60;
		_n = (_z = X);
		From(38605);
		At_7F1F4();
		if (_to != 38605)
		{
			return;
		}
		A = R[0];
		C = true;
		Sub(R[217]);
		_n = (_z = A);
		From(38613);
		At_7F0D7();
		if (_to != 38613)
		{
			return;
		}
		A = R[(byte)(42 + X)];
		R[624] = A;
		R[632] = A;
		AddOnly(16);
		R[628] = A;
		R[636] = A;
		A = R[18];
		A &= 16;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		R[5] = A;
		AddOnly(R[205]);
		C = true;
		SubOnly(8);
		R[627] = A;
		R[631] = A;
		A = R[205];
		C = false;
		AddOnly(32);
		C = true;
		SubOnly(R[5]);
		R[635] = A;
		R[639] = A;
		A = 240;
		R[625] = A;
		R[633] = A;
		A = 246;
		R[629] = A;
		R[637] = A;
		A = R[594];
		R[626] = A;
		R[630] = A;
		A |= 64;
		R[634] = A;
		R[638] = A;
		A = R[(byte)(78 + X)];
		Push(A);
		C = true;
		Sub(8);
		R[(byte)(78 + X)] = A;
		A = R[(byte)(60 + X)];
		Push(A);
		Sub(0);
		R[(byte)(60 + X)] = A;
		X++;
		Y = 1;
		_n = (_z = Y);
		From(38718);
		At_7F2D3();
		if (_to != 38718)
		{
			return;
		}
		X = R[16];
		A &= 132;
		if (A != 0)
		{
			if (A >= 128)
			{
				Y = 248;
				R[624] = Y;
				R[628] = Y;
			}
			C = (A & 0x80) != 0;
			A <<= 1;
			if (A != 0)
			{
				Y = 248;
				R[632] = Y;
				R[636] = Y;
			}
		}
		A = Pull();
		R[(byte)(60 + X)] = A;
		A = Pull();
		R[(byte)(78 + X)] = A;
		A = Pull();
		_n = (_z = A);
		R[201] = A;
		Back();
	}

	private void At_59764()
	{
		A = R[18];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (!C)
		{
			From(38763);
			SpawnNewProjectile_7DBCE();
			if (_to != 38763)
			{
				return;
			}
			if (!C)
			{
				A = 12;
				R[135 + Y] = A;
				A = R[1307 + X];
				A &= 31;
				Add(R[(byte)(42 + X)]);
				Sub(6);
				R[48 + Y] = A;
				A = R[1308 + X];
				A &= 15;
				Sub(8);
				Add(R[(byte)(78 + X)]);
				R[84 + Y] = A;
				A = R[(byte)(60 + X)];
				R[66 + Y] = A;
				A = 16;
				_n = (_z = A);
				R[119 + Y] = A;
			}
		}
		Back();
	}

	private void EnemyInitRoutinesDarkLinkBattleTrigger_59796()
	{
		A = 35;
		R[161] = A;
		A = 8;
		R[194] = A;
		A = R[(byte)(78 + X)];
		R[78] = A;
		A = R[(byte)(42 + X)];
		R[42] = A;
		A = R[(byte)(60 + X)];
		R[60] = A;
		A = 2;
		R[1875] = A;
		A >>= 1;
		R[26] = A;
		R[182] = A;
		C = (A & 1) != 0;
		A >>= 1;
		R[(byte)(182 + X)] = A;
		R[97] = A;
		R[98] = A;
		R[99] = A;
		R[100] = A;
		A = R[(byte)(188 + X)];
		_n = (_z = A);
		R[188] = A;
		Back();
	}

	private void EnemyRoutines1DarkLinkBattleTrigger_597C6()
	{
		From(38856);
		At_5A4C4();
		if (_to == 38856)
		{
			A = R[99];
			_n = (_z = A);
			From(38861);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_597DE()
	{
		R[175]++;
		_n = (_z = R[175]);
		From(38882);
		Display_7EF11();
		if (_to != 38882)
		{
			return;
		}
		A = R[1834];
		_n = (_z = A);
		if (A == 0)
		{
			At_5980C();
			return;
		}
		R[1832]++;
		A = 0;
		R[112] = A;
		A = R[167];
		A &= 4;
		_n = (_z = A);
		if (A == 0)
		{
			At_5980C();
			return;
		}
		A = 160;
		R[41] = A;
		A = 3;
		R[128] = A;
		A >>= 1;
		R[159] = A;
		C = (A & 0x80) != 0;
		A <<= 1;
		R[160] = A;
		A = byte.MaxValue;
		_n = (_z = A);
		At_59805();
	}

	private void At_59805()
	{
		R[222]++;
		_n = (_z = R[222]);
		At_59807();
	}

	private void At_59807()
	{
		R[1284] = A;
		At_5980A();
	}

	private void At_5980A()
	{
		R[99]++;
		_n = (_z = R[99]);
		At_5980C();
	}

	private void At_5980C()
	{
		Back();
	}

	private void At_5980D()
	{
		A = R[1284];
		if (A == 0)
		{
			A = 192;
			R[1867] = A;
			A = 4;
			R[236] = A;
			A = 20;
			R[1873] = A;
			A = R[77];
			R[78] = A;
			A = R[41];
			R[42] = A;
			A = byte.MaxValue;
			_n = (_z = A);
			if (A != 0)
			{
				At_59807();
				return;
			}
		}
		C = A >= 80;
		_n = (_z = (byte)(A - 80));
		if (A < 80)
		{
			At_5980C();
			return;
		}
		C = A >= 192;
		if (A < 192)
		{
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				At_5980C();
				return;
			}
			if (C)
			{
				goto IL_01c5;
			}
		}
		R[(byte)(175 + X)]++;
		_n = (_z = R[(byte)(175 + X)]);
		goto IL_01c5;
		IL_01c5:
		Display_7EF11();
	}

	private void At_5983E()
	{
		A = R[1867];
		C = A >= 129;
		_n = (_z = (byte)(A - 129));
		if (A != 129)
		{
			At_59852();
			return;
		}
		A = 13;
		_n = (_z = A);
		At_59847();
	}

	private void At_59847()
	{
		R[1829] = A;
		A = 128;
		R[235] = A;
		A = 4;
		_n = (_z = A);
		R[236] = A;
		At_59852();
	}

	private void At_59852()
	{
		A = R[1284];
		C = A >= 128;
		_n = (_z = (byte)(A - 128));
		if (A >= 128)
		{
			if (A != 128)
			{
				At_5980C();
				return;
			}
			A = 252;
			R[1406] = A;
			A = 19;
			_n = (_z = A);
			R[113] = A;
		}
		From(39014);
		At_59A0F();
		if (_to == 39014)
		{
			A = R[42];
			C = A >= 160;
			if (A >= 160)
			{
				R[99]++;
				A = 112;
				R[1285] = A;
			}
			A = 10;
			_n = (_z = A);
			R[129] = A;
			At_59A77();
		}
	}

	private void At_5987B()
	{
		Y = R[1285];
		if (Y != 0)
		{
			Y--;
			if (Y == 0)
			{
				A = 64;
				R[235] = A;
			}
			A = 6;
			_n = (_z = A);
			R[129] = A;
			At_59A77();
			return;
		}
		A = R[2043];
		if (A == 0)
		{
			A = 64;
			R[235] = A;
		}
		R[222] = Y;
		A = 1;
		_n = (_z = A);
		From(39069);
		At_5A4E9();
		if (_to != 39069)
		{
			return;
		}
		A = R[1293];
		_n = (_z = A);
		if (A != 0)
		{
			if (A >= 128)
			{
				A &= 15;
				if (A == 0)
				{
					A = 1;
					R[233] = A;
				}
			}
			A = 10;
			_n = (_z = A);
			R[129] = A;
			From(39091);
			At_59A0F();
			if (_to != 39091)
			{
				return;
			}
			A = R[42];
			C = A >= 240;
			_n = (_z = (byte)(A - 240));
			if (A >= 240)
			{
				A = 176;
				R[1867] = A;
				A = 4;
				R[236] = A;
				A = 15;
				R[1873] = A;
				A = 128;
				R[235] = A;
				C = (A & 1) != 0;
				A >>= 1;
				_n = (_z = A);
				From(39119);
				At_59807();
				if (_to != 39119)
				{
					return;
				}
			}
			At_59A77();
			return;
		}
		From(39125);
		DarkLinkAIMovementMaybe0_598EB();
		if (_to != 39125)
		{
			return;
		}
		From(39128);
		At_599A4();
		if (_to != 39128)
		{
			return;
		}
		From(39131);
		At_599B8();
		if (_to != 39131)
		{
			return;
		}
		From(39134);
		At_59A50();
		if (_to != 39134)
		{
			return;
		}
		From(39137);
		At_59A77();
		if (_to != 39137)
		{
			return;
		}
		From(39140);
		At_59A8D();
		if (_to == 39140)
		{
			From(39143);
			At_7E4D9();
			if (_to == 39143)
			{
				LinkCollisionDetection_7D6C1();
			}
		}
	}

	private void DarkLinkAIMovementMaybe0_598EB()
	{
		A = R[78];
		Sub(R[77]);
		if (A >= 128)
		{
			A ^= byte.MaxValue;
		}
		Add(3);
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = A >= 6;
		_n = (_z = (byte)(A - 6));
		if (A < 6)
		{
			From(39167);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
			return;
		}
		A = 1;
		_n = (_z = A);
		R[24] = A;
		Back();
	}

	private void At_59911()
	{
		A = R[98];
		_n = (_z = A);
		if (A != 0)
		{
			At_5994E();
			return;
		}
		A = R[245];
		A &= 64;
		if (A != 0)
		{
			A = R[23];
			R[24] = A;
			A = R[1307];
			A &= 7;
			_n = (_z = A);
			if (A == 0)
			{
				R[999] = A;
				R[1025] = A;
				At_5992C();
				return;
			}
		}
		A = R[1309];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			From(39256);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to == 39256)
			{
				A = Y;
				A ^= 1;
				R[97] = A;
				A = 16;
				_n = (_z = A);
				R[1286] = A;
				Back();
			}
			return;
		}
		Y = R[1025];
		Y--;
		C = Y >= 2;
		_n = (_z = (byte)(Y - 2));
		if (Y >= 2)
		{
			A = R[42];
			C = A >= R[41];
			_n = (_z = (byte)(A - R[41]));
			if (A >= R[41])
			{
				A = R[23];
				A ^= 1;
				R[24] = A;
				A = 1;
				R[1025] = A;
				A >>= 1;
				R[113] = A;
				A = 32;
				R[237] = A;
				C = (A & 1) != 0;
				A >>= 1;
				_n = (_z = A);
				R[1284] = A;
			}
		}
		Back();
	}

	private void At_59925()
	{
		A &= 141;
		_n = (_z = A);
		Lost(39207);
	}

	private void At_5992C()
	{
		Y = 0;
		A = R[205];
		Add(12);
		if (A >= 128)
		{
			Y++;
		}
		A = R[1308];
		A &= 3;
		if (A == 0)
		{
			Y++;
			Y++;
		}
		A = Read(39326 + Y);
		R[113] = A;
		A = 252;
		R[1406] = A;
		A = 1;
		_n = (_z = A);
		R[98] = A;
		R[24] = A;
		At_5994E();
	}

	private void At_5994E()
	{
		Back();
	}

	private void At_59989()
	{
		A = R[98];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[18];
			A &= 192;
			_n = (_z = A);
			if (A != 0)
			{
				From(39317);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 39317)
				{
					return;
				}
				R[97] = Y;
				A = 2;
				_n = (_z = A);
				R[1286] = A;
			}
		}
		Back();
	}

	private void At_599A4()
	{
		A = R[1286];
		if (A != 0)
		{
			Y = R[97];
			A = Read(39330 + Y);
			_n = (_z = A);
			R[113] = A;
			Back();
			return;
		}
		A = R[98];
		_n = (_z = A);
		if (A == 0)
		{
			R[113] = A;
		}
		Back();
	}

	private void At_599B8()
	{
		From(39354);
		At_59A0F();
		if (_to != 39354)
		{
			return;
		}
		A = R[42];
		C = A >= 160;
		_n = (_z = (byte)(A - 160));
		if (A >= 160)
		{
			From(39363);
			FloorYPosition_7DAC1();
			if (_to != 39363)
			{
				return;
			}
			R[98] = A;
			A = 160;
			_z = A;
			R[42] = A;
			if (_z != 0)
			{
				A = R[113];
				_n = (_z = A);
				if (A != 0)
				{
					At_599E6();
					return;
				}
				A = 3;
				Y = R[24];
				_n = (_z = Y);
				if (Y == 0)
				{
					C = (A & 0x80) != 0;
					A <<= 1;
					_n = (_z = A);
				}
				R[129] = A;
				Back();
				return;
			}
		}
		A = R[23];
		R[24] = A;
		A = 6;
		Y = R[1406];
		_n = (_z = Y);
		if (Y < 128)
		{
			A = 2;
			_n = (_z = A);
		}
		R[129] = A;
		Back();
	}

	private void At_599E6()
	{
		Y = R[100];
		A = R[18];
		A &= 3;
		if (A == 0)
		{
			R[100]++;
			if (Y == 2)
			{
				R[100] = A;
			}
		}
		A = R[96];
		C = A >= R[160];
		if (A != R[160])
		{
			Y++;
			Y++;
			Y++;
		}
		A = Read(39388 + Y);
		_n = (_z = A);
		R[129] = A;
		At_59A04();
	}

	private void At_59A04()
	{
		Back();
	}

	private void At_59A0F()
	{
		From(39441);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 39441)
		{
			return;
		}
		A = R[96];
		R[160] = A;
		Y = 1;
		A = R[113];
		if (A >= 128)
		{
			Y++;
		}
		R[96] = Y;
		A = R[201];
		A &= 9;
		_n = (_z = A);
		if (A != 0)
		{
			Y = R[98];
			if (Y == 0)
			{
				Push(A);
				A = 3;
				_n = (_z = A);
				R[1308] = A;
				From(39473);
				At_5992C();
				if (_to != 39473)
				{
					return;
				}
				A = Pull();
			}
			A >>= 1;
			A >>= 1;
			A >>= 1;
			Y = A;
			Y++;
			C = Y >= R[96];
			_n = (_z = (byte)(Y - R[96]));
			if (Y == R[96])
			{
				goto IL_01f1;
			}
		}
		From(39486);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 39486)
		{
			return;
		}
		goto IL_01f1;
		IL_01f1:
		A = 60;
		R[0] = A;
		A = 4;
		_n = (_z = A);
		R[2] = A;
		At_7DECE();
	}

	private void At_59A50()
	{
		Y = R[1025];
		_n = (_z = Y);
		if (Y != 0)
		{
			A = R[1284];
			if (A == 0)
			{
				R[1025]++;
				C = Y >= 3;
				_n = (_z = (byte)(Y - 3));
				if (Y == 3)
				{
					R[1025] = A;
					Back();
					return;
				}
				A = 8;
				R[1284] = A;
			}
			A = R[24];
			if (A == 0)
			{
				Y++;
				Y++;
				Y++;
			}
			A = Read(39497 + Y);
			_n = (_z = A);
			R[129] = A;
		}
		Back();
	}

	private void At_59A77()
	{
		Y = 1;
		R[17] = Y;
		A = 80;
		_n = (_z = A);
		R[145] = A;
		From(39553);
		At_7EC02();
		if (_to == 39553)
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void At_59A8D()
	{
		A = R[98];
		A |= R[1145];
		A |= R[1289];
		_n = (_z = A);
		if (A != 0)
		{
			goto IL_0371;
		}
		From(39577);
		At_7E9A2();
		if (_to != 39577)
		{
			return;
		}
		Y = R[160];
		A = R[205];
		Add(8);
		Add(Read(39556 + Y));
		R[4] = A;
		A = 6;
		R[6] = A;
		Y = R[24];
		A = R[42];
		Add(Read(39559 + Y));
		R[5] = A;
		A = 9;
		_n = (_z = A);
		R[7] = A;
		From(39608);
		IdemMaybe_7E9F9();
		if (_to != 39608)
		{
			return;
		}
		if (!C)
		{
			From(39613);
			At_7E942();
			if (_to != 39613)
			{
				return;
			}
			Y = R[24];
			A = R[42];
			R[5] = A;
			A = 29;
			_n = (_z = A);
			R[7] = A;
			From(39626);
			IdemMaybe_7E9F9();
			if (_to != 39626)
			{
				return;
			}
			if (C)
			{
				Y = 0;
				R[1025] = Y;
				Y--;
				R[194]--;
				_n = (_z = R[194]);
				if (R[194] != 0)
				{
					A = 56;
					R[1289] = A;
					Y = 24;
					_n = (_z = Y);
				}
				R[1293] = Y;
				From(39651);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 39651)
				{
					return;
				}
				A = Read(39563 + Y);
				R[113] = A;
				A = 253;
				R[1406] = A;
				A = 1;
				_n = (_z = A);
				R[233] = A;
				R[98] = A;
				goto IL_0371;
			}
			From(39689);
			At_7E9D8();
			if (_to != 39689)
			{
				return;
			}
			Y = 0;
			A = R[1151];
			Push(A);
			C = A >= R[205];
			if (A < R[205])
			{
				Y++;
			}
			A = Pull();
			Add(Read(39561 + Y));
			R[4] = A;
			A = 14;
			R[6] = A;
			A = R[1153];
			Add(3);
			R[5] = A;
			A = 2;
			_n = (_z = A);
			R[7] = A;
			From(39724);
			IdemMaybe_7E9F9();
			if (_to != 39724)
			{
				return;
			}
			if (!C)
			{
				From(39729);
				At_7E975();
				if (_to != 39729)
				{
					return;
				}
				From(39732);
				IdemMaybe_7E9F9();
				if (_to != 39732)
				{
					return;
				}
				if (C)
				{
					LinkHitRoutine_7E2EF();
					return;
				}
				goto IL_0421;
			}
		}
		A = 0;
		_n = (_z = A);
		R[11] = A;
		From(39675);
		At_7E371();
		if (_to != 39675)
		{
			return;
		}
		A = R[112];
		A ^= byte.MaxValue;
		R[113] = A;
		A = 2;
		_n = (_z = A);
		R[236] = A;
		goto IL_0421;
		IL_0371:
		Back();
		return;
		IL_0421:
		Back();
	}

	private void At_59B3A()
	{
		A = R[1867];
		C = A >= 129;
		if (A == 129)
		{
			A = 14;
			R[1829] = A;
		}
		A = R[1145];
		A |= R[1284];
		_n = (_z = A);
		if (A != 0)
		{
			At_59B73();
			return;
		}
		A = 128;
		_n = (_z = A);
		At_59805();
	}

	private void At_59B53()
	{
		A = 3;
		R[128] = A;
		Y = R[1284];
		_n = (_z = Y);
		if (Y != 0)
		{
			At_59B73();
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		R[159] = A;
		R[59] = A;
		R[60] = A;
		A = R[77];
		Add(11);
		C = A >= 108;
		_n = (_z = (byte)(A - 108));
		if (A == 108)
		{
			At_59B81();
			return;
		}
		R[77]--;
		_n = (_z = R[77]);
		if (C)
		{
			At_59B73();
			return;
		}
		R[77]++;
		R[77]++;
		_n = (_z = R[77]);
		At_59B73();
	}

	private void At_59B73()
	{
		Back();
	}

	private void At_59B81()
	{
		A = 13;
		_n = (_z = A);
		At_59B83();
	}

	private void At_59B83()
	{
		R[1298] = A;
		At_59B86();
	}

	private void At_59B86()
	{
		A = 124;
		R[78] = A;
		A = 176;
		_n = (_z = A);
		R[42] = A;
		At_5980A();
	}

	private void At_59B91()
	{
		A = R[1298];
		C = A >= 2;
		if (A == 2)
		{
			A = 192;
			R[1867] = A;
			A = 32;
			R[235] = A;
			A = 21;
			_n = (_z = A);
			if (A != 0)
			{
				At_59B83();
			}
			else
			{
				At_59B81();
			}
			return;
		}
		C = A >= 9;
		_n = (_z = (byte)(A - 9));
		if (A >= 9)
		{
			At_59B73();
			return;
		}
		C = A >= 6;
		_n = (_z = (byte)(A - 6));
		if (A >= 6)
		{
			A = R[18];
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (!C)
			{
				At_59B73();
				return;
			}
		}
		Display_7EF11();
	}

	private void At_59BA8()
	{
		A = 2;
		R[159] = A;
		Y = R[1298];
		if (Y != 0)
		{
			A = 11;
			R[128] = A;
			R[175]++;
			_n = (_z = R[175]);
			Display_7EF11();
		}
		else
		{
			A = 3;
			R[1900] = A;
			A = 0;
			Write(8193, A);
			R[1830]++;
			_n = (_z = R[1830]);
			Back();
		}
	}

	private void At_59BC8()
	{
		From(39882);
		At_7EA1C();
		if (_to == 39882)
		{
			At_59BCB();
		}
	}

	private void At_59BCB()
	{
		if (!C)
		{
			At_59C45();
			return;
		}
		A = 244;
		_n = (_z = A);
		R[(byte)(135 + X)] = A;
		Back();
	}

	private void At_59BD2()
	{
		Y = 2;
		A = R[(byte)(119 + X)];
		if (A < 128)
		{
			Y--;
		}
		A = Y;
		C = A >= R[(byte)(102 + X)];
		_n = (_z = (byte)(A - R[(byte)(102 + X)]));
		if (A != R[(byte)(102 + X)])
		{
			At_59C42();
		}
		else
		{
			At_59C3D();
		}
	}

	private void At_59BE1()
	{
		From(39907);
		At_7EA18();
		if (_to != 39907)
		{
			return;
		}
		if (!C)
		{
			At_59C45();
			return;
		}
		A = R[237];
		A |= 64;
		R[237] = A;
		A = R[(byte)(48 + X)];
		A &= 240;
		R[(byte)(48 + X)] = A;
		A = R[1118 + X];
		if (A == 0)
		{
			R[(byte)(119 + X)] = A;
			Y = 48;
			A = R[1307 + X];
			A &= 3;
			if (A == 0)
			{
				Y = 240;
				A = R[206];
				C = A >= R[204];
				A = 2;
				if (!C)
				{
					C = (A & 1) != 0;
					A >>= 1;
					Y = 16;
				}
				R[(byte)(102 + X)] = A;
				R[(byte)(119 + X)] = Y;
				Y = byte.MaxValue;
			}
			A = Y;
			R[1100 + X] = A;
			R[1118 + X]++;
			A = 240;
			_n = (_z = A);
			R[1412 + X] = A;
			if (_z != 0)
			{
				At_59C45();
				return;
			}
		}
		A = R[1100 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_59C5B();
			return;
		}
		R[1100 + X]--;
		_n = (_z = R[1100 + X]);
		if (R[1100 + X] == 0)
		{
			At_59C5B();
			return;
		}
		A &= 7;
		_n = (_z = A);
		if (A != 0)
		{
			At_59C3D();
			return;
		}
		A = R[(byte)(119 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_59C3D();
			return;
		}
		if (A >= 128)
		{
			R[(byte)(119 + X)]++;
			R[(byte)(119 + X)]++;
		}
		R[(byte)(119 + X)]--;
		_n = (_z = R[(byte)(119 + X)]);
		At_59C3D();
	}

	private void At_59C3D()
	{
		A = 254;
		_n = (_z = A);
		R[1412 + X] = A;
		At_59C42();
	}

	private void At_59C42()
	{
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_59C45();
	}

	private void At_59C45()
	{
		R[1412 + X]++;
		_n = (_z = R[1412 + X]);
		At_59C48();
	}

	private void At_59C48()
	{
		From(40010);
		At_7DED4();
		if (_to != 40010)
		{
			return;
		}
		A = R[202];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A &= 240;
			_n = (_z = A);
			if (A != 0)
			{
				At_59C5B();
				return;
			}
			A = R[(byte)(135 + X)];
			C = A >= 7;
			_n = (_z = (byte)(A - 7));
			if (A == 7)
			{
				At_59C5F();
			}
			else
			{
				At_59C5B();
			}
			return;
		}
		From(40034);
		At_59C99();
		if (_to == 40034)
		{
			From(40037);
			At_7E48A();
			if (_to == 40037)
			{
				At_7E3B9();
			}
		}
	}

	private void At_59C5B()
	{
		A = 0;
		_n = (_z = A);
		R[(byte)(135 + X)] = A;
		At_59C5F();
	}

	private void At_59C5F()
	{
		Back();
	}

	private void At_59C69()
	{
		R[(byte)(119 + X)]--;
		_n = (_z = R[(byte)(119 + X)]);
		if (R[(byte)(119 + X)] == 0)
		{
			At_59C5B();
			return;
		}
		Y = R[(byte)(151 + X)];
		A = R[(byte)(48 + X)];
		R[0] = A;
		A = 2;
		R[2] = A;
		A >>= 1;
		R[3] = A;
		C = (A & 1) != 0;
		A >>= 1;
		R[201] = A;
		A = R[(byte)(84 + X)];
		Sub(R[1836]);
		R[1] = A;
		A = R[(byte)(119 + X)];
		X = 0;
		C = A >= 8;
		_n = (_z = (byte)(A - 8));
		if (A < 8)
		{
			X = 2;
			_n = (_z = X);
		}
		From(40080);
		At_7F0C6();
		if (_to == 40080)
		{
			A = 65;
			_n = (_z = A);
			R[510 + Y] = A;
			Back();
		}
	}

	private void At_59C99()
	{
		A = R[(byte)(135 + X)];
		Push(A);
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(28352 + Y);
		R[14] = A;
		A = Read(28353 + Y);
		R[15] = A;
		Y = R[(byte)(151 + X)];
		A = R[(byte)(48 + X)];
		R[512 + Y] = A;
		A = R[206];
		R[515 + Y] = A;
		A = Pull();
		Y = A;
		A = Read(28333 + Y);
		Push(A);
		A = Read(28342 + Y);
		Y = R[(byte)(102 + X)];
		A |= Read(40086 + Y);
		Y = R[(byte)(151 + X)];
		R[514 + Y] = A;
		A = Pull();
		_n = (_z = A);
		R[513 + Y] = A;
		Go(Word(14));
	}

	private void At_59CCE()
	{
		From(40144);
		At_59D18();
		if (_to != 40144)
		{
			return;
		}
		A = R[1118 + X];
		_n = (_z = A);
		if (A != 0)
		{
			Y = R[1100 + X];
			C = Y >= 32;
			if (Y < 32)
			{
				A = R[18];
				A &= 2;
				if (A != 0)
				{
					Y = R[(byte)(151 + X)];
					A = 248;
					_n = (_z = A);
					R[512 + Y] = A;
					Back();
					return;
				}
			}
			Y = R[(byte)(151 + X)];
			A = R[514 + Y];
			A &= 67;
			R[514 + Y] = A;
			A = 82;
			_n = (_z = A);
			R[513 + Y] = A;
		}
		Back();
	}

	private void At_59CFB()
	{
		A = R[18];
		A &= 3;
		A |= R[514 + Y];
		_n = (_z = A);
		R[514 + Y] = A;
		Back();
	}

	private void At_59D06()
	{
		A = R[(byte)(102 + X)];
		C = (A & 1) != 0;
		A >>= 1;
		A = 0;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		Push(A);
		A = R[18];
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A = Pull();
		_c = (A & 1) != 0;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		C = _c;
		A |= 1;
		_n = (_z = A);
		if (A != 0)
		{
			At_59D22();
		}
		else
		{
			At_59D18();
		}
	}

	private void At_59D18()
	{
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = true;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 195;
		_n = (_z = A);
		At_59D22();
	}

	private void At_59D22()
	{
		R[514 + Y] = A;
		Back();
	}

	private void EnemyRoutines1Fokka_59D2C()
	{
		From(40238);
		Display_7EF11();
		if (_to != 40238)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			A &= 1;
			_n = (_z = A);
			if (A == 0)
			{
				From(40249);
				SpawnNewProjectile_7DBCE();
				if (_to != 40249)
				{
					return;
				}
				A = Y;
				_n = (_z = A);
				if (A < 128)
				{
					A = 5;
					R[135 + Y] = A;
					A = R[(byte)(129 + X)];
					A >>= 1;
					A &= 1;
					X = A;
					A = Read(40232 + X);
					X = R[16];
					C = false;
					Add(R[(byte)(42 + X)]);
					R[48 + Y] = A;
					A = 0;
					_n = (_z = A);
					R[(byte)(129 + X)] = A;
				}
				From(40281);
				At_7E563();
				if (_to != 40281)
				{
					return;
				}
			}
			A = R[1284 + X];
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(129 + X)]++;
				A = R[(byte)(129 + X)];
				C = A >= 3;
				if (A != 3)
				{
					C = A >= 5;
					if (A < 5)
					{
						A = 16;
						_n = (_z = A);
						R[1284 + X] = A;
						goto IL_0301;
					}
				}
				A = 0;
				_n = (_z = A);
				R[(byte)(129 + X)] = A;
			}
		}
		goto IL_0301;
		IL_0aca:
		Back();
		return;
		IL_0301:
		From(40313);
		At_7E617();
		if (_to != 40313)
		{
			return;
		}
		From(40316);
		At_7EA32();
		if (_to != 40316)
		{
			return;
		}
		Y = 1;
		X++;
		_n = (_z = X);
		From(40322);
		At_7F27D();
		if (_to != 40322)
		{
			return;
		}
		X = R[16];
		A = R[(byte)(26 + X)];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A >= 2)
		{
			At_7DD3D();
			return;
		}
		A = R[201];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[(byte)(168 + X)];
			A &= 15;
			_n = (_z = A);
			R[(byte)(168 + X)] = A;
			From(40348);
			At_7DE6C();
			if (_to != 40348)
			{
				return;
			}
		}
		else
		{
			From(40354);
			At_7E48B();
			if (_to != 40354)
			{
				return;
			}
			From(40357);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to != 40357)
			{
				return;
			}
			From(40360);
			At_7E4D9();
			if (_to != 40360)
			{
				return;
			}
		}
		From(40363);
		LinkCollisionDetection_7D6C1();
		if (_to != 40363)
		{
			return;
		}
		From(40366);
		Gravity_7DEBE();
		if (_to != 40366)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 8;
		if (A != 0)
		{
			A = 16;
			R[1406 + X] = A;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(40386);
			FloorYPosition_7DAC1();
			if (_to != 40386)
			{
				return;
			}
		}
		From(40389);
		At_59E42();
		if (_to != 40389)
		{
			return;
		}
		A = R[245];
		A &= 64;
		if (A != 0)
		{
			A = R[23];
			R[1092 + X] = A;
		}
		A = R[1145];
		_n = (_z = A);
		if (A != 0)
		{
			Y = 1;
			A = R[41];
			Add(5);
			C = A >= R[(byte)(42 + X)];
			if (A >= R[(byte)(42 + X)])
			{
				Y--;
			}
			A = Y;
			_n = (_z = A);
			R[1092 + X] = A;
		}
		From(40424);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 40424)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		if (A != 0 || A != 0)
		{
			A = R[1307 + X];
			A &= 31;
			if (A == 0)
			{
				A = 200;
				R[1406 + X] = A;
				R[(byte)(42 + X)]--;
				A = Read(40230 + Y);
				C = (A & 0x80) != 0;
				A <<= 1;
				_n = (_z = A);
				R[(byte)(113 + X)] = A;
				Back();
				return;
			}
			A = R[112];
			if (A == 0)
			{
				Y = 8;
				A = R[18];
				A &= 64;
				if (A == 0)
				{
					Y = 248;
				}
				A = Y;
			}
			R[(byte)(113 + X)] = A;
			C = (A & 0x80) != 0;
			A <<= 1;
			_c = (R[(byte)(113 + X)] & 1) != 0;
			R[(byte)(113 + X)] = (byte)((uint)(R[(byte)(113 + X)] >> 1) | (C ? 128u : 0u));
			C = _c;
			A = R[(byte)(129 + X)];
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_0aca;
			}
		}
		Y = R[(byte)(161 + X)];
		A = Read(40209 + Y);
		R[(byte)(175 + X)]++;
		A &= R[(byte)(175 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1307 + X];
			A &= 2;
			Y = A;
			Y++;
			R[(byte)(129 + X)] = Y;
			A = 24;
			_n = (_z = A);
			R[1284 + X] = A;
		}
		goto IL_0aca;
	}

	private void At_59D54()
	{
		Lost(40276);
	}

	private void At_59E42()
	{
		Y = R[1086 + X];
		if (Y == 0)
		{
			goto IL_0002;
		}
		A = R[(byte)(161 + X)];
		C = A >= 29;
		if (A != 29)
		{
			A = R[(byte)(168 + X)];
			A &= 4;
			_n = (_z = A);
			if (A == 0)
			{
				goto IL_01ac;
			}
		}
		R[1086 + X]--;
		_n = (_z = R[1086 + X]);
		if (R[1086 + X] >= 128)
		{
			R[1086 + X]++;
			R[1086 + X]++;
			_n = (_z = R[1086 + X]);
		}
		goto IL_01ac;
		IL_0002:
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			SimpleHorizontalMovement_7DEB8();
		}
		else
		{
			Back();
		}
		return;
		IL_01ac:
		R[(byte)(113 + X)] = Y;
		From(40546);
		At_7EA32();
		if (_to != 40546)
		{
			return;
		}
		goto IL_0002;
	}

	private void At_59E66()
	{
		Back();
	}

	private void EnemyRoutines1Fokkeru_59E6B()
	{
		From(40557);
		At_59E42();
		if (_to != 40557)
		{
			return;
		}
		From(40560);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 40560)
		{
			return;
		}
		R[(byte)(175 + X)]++;
		A = R[(byte)(175 + X)];
		A &= 63;
		_n = (_z = A);
		if (A == 0)
		{
			From(40571);
			SpawnNewProjectile_7DBCE();
			if (_to != 40571)
			{
				return;
			}
			if (!C)
			{
				A = 7;
				R[135 + Y] = A;
				A = 224;
				R[1412 + Y] = A;
				X = R[(byte)(102 + Y)];
				A = Read(40552 + X);
				C = (A & 0x80) != 0;
				A <<= 1;
				R[119 + Y] = A;
				A = 0;
				R[1118 + Y] = A;
				X = R[16];
				_n = (_z = X);
			}
		}
		From(40602);
		Gravity_7DEBE();
		if (_to != 40602)
		{
			return;
		}
		From(40605);
		At_7DE3D();
		if (_to != 40605)
		{
			return;
		}
		From(40608);
		LinkCollisionDetection_7D6C1();
		if (_to != 40608)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(40617);
			FloorYPosition_7DAC1();
			if (_to != 40617)
			{
				return;
			}
			A = R[1307 + X];
			C = (A & 1) != 0;
			A >>= 1;
			A &= 3;
			Y = A;
			A = Read(40551 + Y);
			R[(byte)(113 + X)] = A;
			A = 240;
			_n = (_z = A);
			if (C)
			{
				C = (A & 0x80) != 0;
				A <<= 1;
				_n = (_z = A);
			}
			R[1406 + X] = A;
		}
		Back();
	}

	private void EnemyRoutines2Thunderbird_59EBF()
	{
		A = R[(byte)(194 + X)];
		X = 41;
		Y = 2;
		C = A >= 192;
		if (A != 192)
		{
			if (A < 192)
			{
				X = 43;
				A = R[18];
				A &= 24;
				if (A == 0)
				{
					goto IL_0090;
				}
			}
			X = 25;
			goto IL_0090;
		}
		goto IL_0097;
		IL_0090:
		Y = 3;
		goto IL_0097;
		IL_0097:
		R[3] = Y;
		Write(28419, X);
		Y = 80;
		A = 2;
		R[2] = A;
		X = 44;
		_n = (_z = X);
		From(40678);
		At_7F1F4();
		if (_to != 40678)
		{
			return;
		}
		From(40681);
		At_7F1F4();
		if (_to != 40681)
		{
			return;
		}
		From(40684);
		At_7F1F4();
		if (_to != 40684)
		{
			return;
		}
		From(40687);
		At_7F1F4();
		if (_to != 40687)
		{
			return;
		}
		From(40690);
		At_7F0D7();
		if (_to != 40690)
		{
			return;
		}
		A = R[201];
		Push(A);
		A <<= 1;
		A <<= 1;
		A &= 15;
		R[201] = A;
		A = R[(byte)(42 + X)];
		R[0] = A;
		A = R[1];
		C = false;
		Add(16);
		R[1] = A;
		R[2]--;
		X = 44;
		_n = (_z = X);
		From(40717);
		At_7F1F4();
		if (_to != 40717)
		{
			return;
		}
		From(40720);
		At_7F1F4();
		if (_to != 40720)
		{
			return;
		}
		From(40723);
		At_7F1F4();
		if (_to != 40723)
		{
			return;
		}
		From(40726);
		At_7F1F4();
		if (_to != 40726)
		{
			return;
		}
		From(40729);
		At_7F0D7();
		if (_to != 40729)
		{
			return;
		}
		A = R[18];
		A &= 6;
		C = (A & 1) != 0;
		A >>= 1;
		Add(12);
		R[0] = A;
		A = R[(byte)(42 + X)];
		R[672] = A;
		R[684] = A;
		Add(R[0]);
		R[676] = A;
		R[688] = A;
		AddOnly(R[0]);
		R[680] = A;
		R[692] = A;
		A = R[205];
		C = true;
		SubOnly(8);
		R[675] = A;
		R[679] = A;
		R[683] = A;
		C = false;
		AddOnly(40);
		R[687] = A;
		R[691] = A;
		R[695] = A;
		A = 15;
		R[673] = A;
		R[685] = A;
		A = 21;
		R[677] = A;
		R[689] = A;
		A = 27;
		R[681] = A;
		R[693] = A;
		A = R[594];
		R[674] = A;
		R[678] = A;
		R[682] = A;
		A |= 64;
		R[686] = A;
		R[690] = A;
		R[694] = A;
		A = R[(byte)(78 + X)];
		Push(A);
		C = true;
		Sub(8);
		R[(byte)(78 + X)] = A;
		A = R[(byte)(60 + X)];
		Push(A);
		Sub(0);
		R[(byte)(60 + X)] = A;
		X++;
		Y = 1;
		_n = (_z = Y);
		From(40856);
		At_7F2D3();
		if (_to != 40856)
		{
			return;
		}
		X = R[16];
		A &= 132;
		if (A != 0)
		{
			if (A >= 128)
			{
				Y = 248;
				R[672] = Y;
				R[676] = Y;
				R[680] = Y;
			}
			C = (A & 0x80) != 0;
			A <<= 1;
			if (A != 0)
			{
				Y = 248;
				R[684] = Y;
				R[688] = Y;
				R[692] = Y;
			}
		}
		A = Pull();
		R[(byte)(60 + X)] = A;
		A = Pull();
		R[(byte)(78 + X)] = A;
		A = Pull();
		_n = (_z = A);
		R[201] = A;
		Back();
	}

	private void EnemyRoutines2Fokka_59FD4()
	{
		A = R[1092 + X];
		Y = 0;
		C = A >= 0;
		if (A == 0)
		{
			Y = 8;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		if (A == 0)
		{
			A = R[1406 + X];
			_n = (_z = A);
			if (A < 128)
			{
				At_5A008();
				return;
			}
			Y = 16;
			_n = (_z = Y);
			if (Y != 0)
			{
				At_5A008();
				return;
			}
		}
		A = R[(byte)(113 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_5A008();
			return;
		}
		if (A >= 128)
		{
			A ^= byte.MaxValue;
			C = false;
			Add(1);
		}
		C = A >= 16;
		A = 8;
		_n = (_z = A);
		if (!C)
		{
			At_5A000();
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		At_5A000();
	}

	private void At_5A000()
	{
		A &= R[18];
		_n = (_z = A);
		if (A != 0)
		{
			At_5A008();
			return;
		}
		Y++;
		Y++;
		Y++;
		Y++;
		_n = (_z = Y);
		At_5A008();
	}

	private void At_5A008()
	{
		A = Y;
		Y = R[(byte)(145 + X)];
		X = A;
		_n = (_z = X);
		From(40974);
		At_7F1F4();
		if (_to != 40974)
		{
			return;
		}
		From(40977);
		At_7F0D7();
		if (_to != 40977)
		{
			return;
		}
		A = R[(byte)(129 + X)];
		if (A != 0)
		{
			R[6] = A;
			X = A;
			A = R[0];
			C = false;
			AddOnly(Read(40911 + X));
			R[0] = A;
			A = R[2];
			if (A == 1)
			{
				X++;
				X++;
				X++;
				X++;
			}
			A = Read(40903 + X);
			X = R[16];
			R[7] = Y;
			Y = R[1284 + X];
			if (Y >= 3 && Y < 13)
			{
				A <<= 1;
			}
			C = false;
			Add(R[1]);
			R[1] = A;
			Y = R[7];
			X = R[6];
			C = X >= 4;
			if (X == 4)
			{
				A = R[3];
				A |= 128;
				R[3] = A;
			}
			A = Read(40899 + X);
			X = A;
			_n = (_z = X);
			At_7F0D7();
		}
		else
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void EnemyRoutines2Fokkeru_5A05B()
	{
		A = R[(byte)(175 + X)];
		Push(A);
		X = 28;
		A &= 16;
		if (A != 0)
		{
			X = 36;
		}
		A = Pull();
		A &= 8;
		_n = (_z = A);
		if (A == 0)
		{
			X++;
			X++;
			X++;
			X++;
			_n = (_z = X);
		}
		From(41073);
		At_7F1F4();
		if (_to == 41073)
		{
			At_7F0D7();
		}
	}

	private void EnemyRoutines1Bubbles_5A075()
	{
		From(41079);
		EnemyStopsWhenHit_7DA02();
		if (_to != 41079)
		{
			return;
		}
		From(41082);
		SimpleHorizontalMovement_7DEB8();
		if (_to == 41082)
		{
			From(41085);
			SimpleVerticalMovement_7DEC8();
			if (_to == 41085)
			{
				At_5A07E();
			}
		}
	}

	private void At_5A07E()
	{
		From(41088);
		At_7DE3D();
		if (_to != 41088)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 16;
		if (A != 0)
		{
			A = R[1907];
			C = true;
			Sub(1);
			if (!C)
			{
				A = 0;
			}
			R[1907] = A;
		}
		A = R[1871];
		A |= 128;
		_n = (_z = A);
		R[1871] = A;
		From(41118);
		LinkCollisionDetection_7D6C1();
		if (_to != 41118)
		{
			return;
		}
		A = R[(byte)(161 + X)];
		C = A >= 23;
		if (A == 23)
		{
			A = R[(byte)(194 + X)];
			C = A >= 192;
			if (A < 192)
			{
				R[(byte)(113 + X)] = (byte)(R[(byte)(113 + X)] << 1);
				C = (R[1406 + X] & 0x80) != 0;
				R[1406 + X] = (byte)(R[1406 + X] << 1);
				A = 21;
				R[(byte)(161 + X)] = A;
				Y = 5;
				while (true)
				{
					A = R[182 + Y];
					if (A != 0)
					{
						Y--;
						if (Y < 128)
						{
							continue;
						}
						if (Y >= 128)
						{
							break;
						}
					}
					A = 1;
					R[182 + Y] = A;
					R[26 + Y] = A;
					A = R[(byte)(194 + X)];
					R[194 + Y] = A;
					A = 21;
					R[161 + Y] = A;
					A = R[(byte)(113 + X)];
					R[113 + Y] = A;
					A = R[1406 + X];
					A ^= byte.MaxValue;
					R[1406 + Y] = A;
					A = R[(byte)(42 + X)];
					Add(16);
					R[42 + Y] = A;
					A = R[(byte)(78 + X)];
					Add(16);
					R[78 + Y] = A;
					A = R[(byte)(60 + X)];
					Add(0);
					R[60 + Y] = A;
					A = byte.MaxValue;
					R[194 + Y] = A;
					R[(byte)(194 + X)] = A;
					break;
				}
			}
		}
		A = R[201];
		A &= 15;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(168 + X)];
			A &= 3;
			_n = (_z = A);
			if (A == 0)
			{
				goto IL_04f8;
			}
		}
		From(41225);
		ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
		if (_to != 41225)
		{
			return;
		}
		From(41228);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 41228)
		{
			return;
		}
		goto IL_04f8;
		IL_04f8:
		A = R[201];
		A &= 240;
		if (A == 0)
		{
			A = R[(byte)(168 + X)];
			A &= 12;
			_n = (_z = A);
			if (A == 0)
			{
				At_5A132();
				return;
			}
		}
		A = R[1406 + X];
		A ^= byte.MaxValue;
		C = false;
		Add(1);
		_n = (_z = A);
		R[1406 + X] = A;
		SimpleVerticalMovement_7DEC8();
	}

	private void At_5A0FC()
	{
		C = A >= 41;
		_n = (_z = (byte)(A - 41));
		Lost(41214);
	}

	private void EnemyInitRoutinesBubble_5A127()
	{
		A = 240;
		_n = (_z = A);
		if (A != 0)
		{
			At_5A12D();
		}
		else
		{
			EnemyInitRoutinesBubbleFast_5A12B();
		}
	}

	private void EnemyInitRoutinesBubbleFast_5A12B()
	{
		A = 224;
		_n = (_z = A);
		At_5A12D();
	}

	private void At_5A12D()
	{
		R[(byte)(113 + X)] = A;
		R[1406 + X] = A;
		At_5A132();
	}

	private void At_5A132()
	{
		Back();
	}

	private void EnemyRoutines2BigBubble_5A133()
	{
		A = 2;
		R[2] = A;
		A = R[18];
		A >>= 1;
		A &= 3;
		R[3] = A;
		X = 64;
		A = R[201];
		Push(A);
		C = (R[201] & 0x80) != 0;
		R[201] = (byte)(R[201] << 1);
		A = R[1];
		Add(8);
		_n = (_z = A);
		R[1] = A;
		From(41293);
		At_7F1F4();
		if (_to != 41293)
		{
			return;
		}
		From(41296);
		At_7EF08();
		if (_to != 41296)
		{
			return;
		}
		From(41299);
		At_7F1F4();
		if (_to != 41299)
		{
			return;
		}
		From(41302);
		At_7EF08();
		if (_to != 41302)
		{
			return;
		}
		A = Pull();
		A &= 9;
		if (A == 0)
		{
			A = R[0];
			C = true;
			Sub(24);
			R[0] = A;
			A = R[1];
			Sub(8);
			_n = (_z = A);
			R[1] = A;
			From(41323);
			At_7F0D7();
			if (_to != 41323)
			{
				return;
			}
			From(41326);
			At_7EF08();
			if (_to != 41326)
			{
				return;
			}
			A = R[511 + Y];
			C = false;
			Add(16);
			R[511 + Y] = A;
		}
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines1GiantBot_5A180()
	{
		A = R[(byte)(194 + X)];
		C = A >= 48;
		if (A < 48)
		{
			Y = 5;
			_n = (_z = Y);
			At_5A188();
			return;
		}
		A = R[(byte)(129 + X)];
		if (A == 0)
		{
			A = R[201];
			_n = (_z = A);
			if (A != 0)
			{
				At_5A1C9();
				return;
			}
			From(41428);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 41428)
			{
				return;
			}
			A = R[15];
			Add(48);
			C = A >= 96;
			_n = (_z = (byte)(A - 96));
			if (A >= 96)
			{
				At_5A1C9();
				return;
			}
			R[(byte)(129 + X)]++;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(41447);
			FloorYPosition_7DAC1();
			if (_to != 41447)
			{
				return;
			}
			goto IL_01ab;
		}
		goto IL_01c4;
		IL_032b:
		LinkCollisionDetection_7D6C1();
		return;
		IL_01ab:
		R[1406 + X] = A;
		goto IL_01c4;
		IL_01c4:
		From(41453);
		Gravity_7DEBE();
		if (_to != 41453)
		{
			return;
		}
		From(41456);
		At_7DE3D();
		if (_to != 41456)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1307 + X];
			A &= 7;
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_032b;
			}
			From(41472);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 41472)
			{
				return;
			}
			A = Read(38442 + Y);
			R[(byte)(113 + X)] = A;
			A = 232;
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_01ab;
			}
		}
		From(41484);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 41484)
		{
			return;
		}
		goto IL_032b;
	}

	private void At_5A188()
	{
		Round_5A188(0);
	}

	private void At_5A199()
	{
		Round_5A188(1);
	}

	private void At_5A19C()
	{
		Round_5A188(2);
	}

	private void Round_5A188(int at)
	{
		switch (at)
		{
		case 0:
			A = 4;
			R[161 + Y] = A;
			A = 1;
			R[182 + Y] = A;
			R[1038 + Y] = A;
			R[26 + Y] = A;
			C = (A & 1) != 0;
			A >>= 1;
			goto case 1;
		case 1:
			R[168 + Y] = A;
			goto case 2;
		case 2:
			A = R[(byte)(78 + X)];
			Add(Read(38431 + Y));
			R[78 + Y] = A;
			A = R[(byte)(60 + X)];
			Add(Read(38436 + Y));
			R[60 + Y] = A;
			A = R[(byte)(42 + X)];
			Add(Read(41338 + Y));
			R[42 + Y] = A;
			A = 208;
			R[1406 + Y] = A;
			R[194 + Y] = A;
			A = R[1308 + Y];
			A &= 31;
			Add(240);
			R[113 + Y] = A;
			Y--;
			_n = (_z = Y);
			if (Y == 0)
			{
				At_5A1C9();
				break;
			}
			goto case 0;
		}
	}

	private void At_5A1C9()
	{
		Back();
	}

	private void EnemyRoutines1ElectricBarrier_5A234()
	{
		A = R[(byte)(175 + X)];
		if (A == 0)
		{
			A = R[1940];
			A |= R[201];
			if (A == 0)
			{
				A = R[59];
				if (A == 0)
				{
					A = R[77];
					C = A >= 192;
					if (A >= 192)
					{
						_c = (R[222] & 0x80) != 0;
						R[222] = (byte)((uint)(R[222] << 1) | (C ? 1u : 0u));
						C = _c;
						A = 0;
						R[(byte)(113 + X)] = A;
						R[63] = A;
						R[81] = A;
						R[132] = A;
						A = 64;
						R[236] = A;
						A = 3;
						R[(byte)(175 + X)] = A;
						R[128] = A;
					}
				}
			}
			A = R[201];
			A |= R[1172];
			_n = (_z = A);
			if (A == 0)
			{
				R[1304] = A;
				From(41579);
				At_7E4D9();
				if (_to != 41579)
				{
					return;
				}
				From(41582);
				LinkCollisionDetection_7D6C1();
				if (_to != 41582)
				{
					return;
				}
				A = R[(byte)(168 + X)];
				A &= 16;
				if (A != 0)
				{
					A = R[19];
					if (A != 0)
					{
						R[1172]++;
					}
				}
			}
			A = 0;
			Y = R[(byte)(175 + X)];
			if (Y == 0)
			{
				A = R[18];
				A &= 3;
				_n = (_z = A);
				if (A != 0)
				{
					goto IL_03e6;
				}
				A = R[18];
				A &= 12;
				A <<= 1;
			}
			X = A;
			Y = 0;
			do
			{
				A = Read(41488 + X);
				R[867 + Y] = A;
				X++;
				Y++;
				C = Y >= 8;
			}
			while (Y != 8);
			A = 7;
			R[866] = A;
			A = 1;
			_n = (_z = A);
			R[1829] = A;
			goto IL_03e6;
		}
		A = R[63];
		if (A == 0)
		{
			A = 129;
			R[132] = A;
			A = 162;
			R[81] = A;
			A = 38;
			R[63] = A;
		}
		C = A >= 36;
		if (A == 36)
		{
			A = R[81];
			C = A >= 226;
			if (A == 226)
			{
				C = (R[222] & 1) != 0;
				R[222] = (byte)(R[222] >> 1);
				_n = (_z = R[222]);
				goto IL_04f1;
			}
		}
		R[(byte)(113 + X)]++;
		A = R[(byte)(113 + X)];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(113 + X)];
			A &= 4;
			if (A != 0)
			{
				Y = R[132];
				X = 6;
				A = 64;
				do
				{
					Write(24784 + Y, A);
					Y++;
					X--;
				}
				while (X < 128);
				A = R[132];
				C = true;
				SubOnly(16);
				R[132] = A;
			}
			A = R[63];
			R[867] = A;
			A = R[81];
			R[868] = A;
			X = 12;
			R[869] = X;
			A = byte.MaxValue;
			R[882] = A;
			X--;
			do
			{
				A = 244;
				R[870 + X] = A;
				X--;
			}
			while (X < 128);
			A = R[81];
			C = true;
			Sub(32);
			R[81] = A;
			A = R[63];
			Sub(0);
			R[63] = A;
			A = 15;
			_n = (_z = A);
			R[866] = A;
			At_5A315();
			return;
		}
		goto IL_04f1;
		IL_04f1:
		Back();
		return;
		IL_03e6:
		Back();
	}

	private void At_5A256()
	{
		BackFromFrame();
	}

	private void At_5A315()
	{
		A = 1;
		R[1829] = A;
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyInitRoutinesFireBagoBagoGenerator_5A31D()
	{
		Y = 5;
		while (true)
		{
			C = Y >= R[16];
			if (Y != R[16])
			{
				A = R[182 + Y];
				if (A != 0)
				{
					A = R[161 + Y];
					C = A >= R[(byte)(161 + X)];
					if (A == R[(byte)(161 + X)])
					{
						break;
					}
				}
			}
			Y--;
			_n = (_z = Y);
			if (Y >= 128)
			{
				Back();
				return;
			}
		}
		A = Y;
		_n = (_z = A);
		At_5A334();
	}

	private void At_5A334()
	{
		X = A;
		_n = (_z = X);
		From(41783);
		At_7DD3D();
		if (_to == 41783)
		{
			At_5A338();
		}
	}

	private void At_5A338()
	{
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyInitRoutinesThunderbird_5A33B()
	{
		X = 1;
		_n = (_z = X);
		From(41791);
		At_7C2A6();
		if (_to == 41791)
		{
			X = R[16];
			C = A >= 0;
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(182 + X)] = A;
				Back();
				return;
			}
			A = 8;
			_n = (_z = A);
			R[1406 + X] = A;
			Back();
		}
	}

	private void EnemyRoutines1Thunderbird_5A359()
	{
		A = R[1832];
		if (A == 0)
		{
			A = R[1834];
			if (A == 0)
			{
				goto IL_0353;
			}
			R[1832]++;
			A = 144;
			R[1284 + X] = A;
		}
		A = Read(28223);
		if (A >= 128)
		{
			Y = R[1038 + X];
			if (Y == 0)
			{
				R[(byte)(182 + X)]++;
				A = 10;
				R[217] = A;
				A = R[16];
				Push(A);
				X = 5;
				do
				{
					R[16] = X;
					A = 0;
					R[(byte)(135 + X)] = A;
					A = R[(byte)(182 + X)];
					if (A != 0)
					{
						C = A >= 1;
						if (A == 1)
						{
							X++;
							Y = 1;
							_n = (_z = Y);
							From(41875);
							At_7F27D();
							if (_to != 41875)
							{
								return;
							}
							X = R[16];
							Y = R[217];
							_n = (_z = Y);
							if (Y != 0)
							{
								goto IL_02d1;
							}
							A = R[201];
							A &= 136;
							if (A == 0)
							{
								Y = R[(byte)(161 + X)];
								A = Read(28225 + Y);
								Y = 9;
								A &= 160;
								_n = (_z = A);
								if (A < 128)
								{
									if (A != 0)
									{
										Y = 1;
										_n = (_z = Y);
									}
									goto IL_02d1;
								}
							}
						}
					}
					goto IL_02f0;
					IL_02f0:
					X--;
					continue;
					IL_02d1:
					From(41905);
					At_7E726();
					if (_to != 41905)
					{
						return;
					}
					goto IL_02f0;
				}
				while (X < 128);
				A = Pull();
				R[16] = A;
				X = A;
				A = 128;
				R[235] = A;
			}
			goto IL_0353;
		}
		A = R[1024];
		if (A == 0)
		{
			A = 248;
			R[1152] = A;
		}
		A = R[(byte)(194 + X)];
		C = A >= 192;
		_n = (_z = (byte)(A - 192));
		if (A >= 192)
		{
			From(41940);
			Display_7EF11();
			if (_to != 41940)
			{
				return;
			}
		}
		else
		{
			From(41946);
			At_7DE40();
			if (_to != 41946)
			{
				return;
			}
		}
		A = 1;
		C = A >= R[(byte)(182 + X)];
		if (A != R[(byte)(182 + X)])
		{
			R[(byte)(182 + X)] = A;
			A = byte.MaxValue;
			Write(28223, A);
			R[1284 + X] = A;
			C = (A & 1) != 0;
			A >>= 1;
			R[1038 + X] = A;
		}
		A = R[1284 + X];
		_n = (_z = A);
		if (A != 0)
		{
			Back();
			return;
		}
		A = 24;
		_n = (_z = A);
		From(41977);
		At_5A4E9();
		if (_to != 41977)
		{
			return;
		}
		A = R[18];
		_ = A;
		A = 31;
		Y = R[(byte)(194 + X)];
		C = Y >= 96;
		if (Y < 96)
		{
			C = (A & 1) != 0;
			A >>= 1;
		}
		A &= R[18];
		_n = (_z = A);
		if (A == 0)
		{
			From(41997);
			SpawnNewProjectile_7DBCE();
			if (_to != 41997)
			{
				return;
			}
			if (!C)
			{
				A = 8;
				R[135 + Y] = A;
				A = R[(byte)(78 + X)];
				Add(12);
				R[84 + Y] = A;
				A = R[(byte)(60 + X)];
				Add(0);
				R[66 + Y] = A;
				A = R[1308];
				A &= 7;
				X = A;
				A = Read(41809 + X);
				R[119 + Y] = A;
				A = 240;
				R[1412 + Y] = A;
				X = R[16];
				_n = (_z = X);
			}
		}
		From(42040);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 42040)
		{
			return;
		}
		From(42043);
		SimpleVerticalMovement_7DEC8();
		if (_to != 42043)
		{
			return;
		}
		A = R[18];
		A &= 3;
		if (A == 0)
		{
			A = R[1406 + X];
			if (A == 16 || A == 240)
			{
				R[(byte)(175 + X)]++;
			}
			A = R[(byte)(175 + X)];
			C = (A & 1) != 0;
			A >>= 1;
			R[1406 + X]++;
			if (!C)
			{
				R[1406 + X]--;
				R[1406 + X]--;
			}
		}
		A = R[18];
		A &= 31;
		_n = (_z = A);
		if (A == 0)
		{
			From(42085);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 42085)
			{
				return;
			}
			A = Read(41807 + Y);
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
		}
		Back();
		return;
		IL_0353:
		A = Pull();
		A = Pull();
		_n = (_z = A);
		Display_7EF11();
	}

	private void EnemyRoutines2DarkLinkBattleTrigger_5A472()
	{
		A = 2;
		R[2] = A;
		X = 54;
		A = R[175];
		A &= 24;
		_n = (_z = A);
		if (A == 0)
		{
			X++;
			X++;
			_n = (_z = X);
		}
		From(42114);
		At_7F0D7();
		if (_to != 42114)
		{
			return;
		}
		X = 0;
		A = R[99];
		if (A >= 6)
		{
			X++;
			if (A == 7)
			{
				X++;
			}
		}
		A = R[42];
		C = false;
		AddOnly(Read(42095 + X));
		R[0] = A;
		A = R[205];
		C = false;
		Add(Read(42092 + X));
		R[1] = A;
		A = R[201];
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 15;
		R[201] = A;
		A = 3;
		R[3] = A;
		X = 58;
		_n = (_z = X);
		From(42161);
		At_7F0D7();
		if (_to == 42161)
		{
			A = 67;
			_n = (_z = A);
			R[510 + Y] = A;
			Back();
		}
	}

	private void At_5A4C4()
	{
		X = R[769];
		Y = 0;
		do
		{
			A = Read(42168 + Y);
			R[770 + X] = A;
			X++;
			Y++;
		}
		while (Y < 8);
		A = R[18];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A &= 3;
		Y = A;
		A = Read(42176 + Y);
		R[767 + X] = A;
		X--;
		R[769] = X;
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void At_5A4E9()
	{
		R[0] = A;
		Y = 0;
		A = R[(byte)(194 + X)];
		C = false;
		do
		{
			Sub(R[0]);
			Y++;
		}
		while (C);
		X = 28;
		A = 112;
		R[0] = A;
		do
		{
			A = 112;
			Y--;
			if (Y < 128)
			{
				A = 110;
			}
			R[705 + X] = A;
			A = 1;
			R[706 + X] = A;
			A = 16;
			R[707 + X] = A;
			A = R[0];
			R[704 + X] = A;
			Add(248);
			R[0] = A;
			X--;
			X--;
			X--;
			X--;
		}
		while (X < 128);
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines1HiddenRedJar_5A521()
	{
		A = R[201];
		_n = (_z = A);
		if (A == 0)
		{
			From(42279);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to != 42279)
			{
				return;
			}
			A = R[(byte)(168 + X)];
			A &= 32;
			_n = (_z = A);
			if (A != 0)
			{
				A = 17;
				R[(byte)(175 + X)] = A;
				Y = 1;
				R[(byte)(194 + X)] = Y;
				A = R[1307 + X];
				if (A >= 128)
				{
					A = 48;
					R[(byte)(194 + X)] = A;
					Y = 25;
				}
				R[(byte)(161 + X)] = Y;
				A = 8;
				R[1038 + X] = A;
				A = R[(byte)(78 + X)];
				Add(3);
				_n = (_z = A);
				R[(byte)(78 + X)] = A;
			}
		}
		Back();
	}

	private void At_5A610()
	{
		A = R[255];
		A &= 124;
		A |= R[1863];
		R[255] = A;
		Write(8192, A);
		A = R[254];
		A &= 224;
		Write(8193, A);
		Y = R[1830];
		if (Y == 0)
		{
			A = R[254];
			A |= 30;
		}
		R[254] = A;
		X = Read(8194);
		A = 0;
		Write(8197, A);
		Write(8197, A);
		Write(8195, A);
		A = 2;
		Write(16404, A);
		A = R[1829];
		C = (A & 0x80) != 0;
		A <<= 1;
		X = A;
		A = Read(42496 + X);
		R[0] = A;
		A = Read(42497 + X);
		_n = (_z = A);
		R[1] = A;
		From(42578);
		At_7D2EC();
		if (_to != 42578)
		{
			return;
		}
		A = 63;
		Write(8198, A);
		Y = 0;
		Write(8198, Y);
		Write(8198, Y);
		Write(8198, Y);
		A = R[255];
		Write(8192, A);
		A = Read(8194);
		A = R[252];
		Write(8197, Y);
		Write(8197, A);
		A = R[254];
		Write(8193, A);
		R[769] = Y;
		R[1829] = Y;
		Y--;
		_n = (_z = Y);
		R[770] = Y;
		From(42628);
		LBank6Code0_7C032();
		if (_to != 42628)
		{
			return;
		}
		A = R[247];
		_n = (_z = A);
		R[1860] = A;
		From(42636);
		ControllersInput_7D346();
		if (_to == 42636)
		{
			R[18]++;
			_n = (_z = R[18]);
			From(42642);
			At_5A6D9();
			if (_to == 42642)
			{
				A = Read(8194);
				A = R[255];
				A |= 128;
				_n = (_z = A);
				R[255] = A;
				Write(8192, A);
				BackFromFrame();
			}
		}
	}

	private void ResetMemory()
	{
		From(42658);
		At_5B960();
		if (_to != 42658)
		{
			return;
		}
		From(42661);
		ResetMemoryRanges_7D281();
		if (_to != 42661)
		{
			return;
		}
		Y = 31;
		do
		{
			R[224 + Y] = A;
			Y--;
		}
		while (Y < 128);
		Write(16401, A);
		A = 15;
		Write(16405, A);
		R[1899] = A;
		A = 0;
		_n = (_z = A);
		Write(8193, A);
		From(42688);
		RemoveAllSprites_7D24C();
		if (_to == 42688)
		{
			From(42691);
			EraseNameTables0and1SetScrollTo00_7D266();
			if (_to == 42691)
			{
				R[1830]++;
				A = 6;
				R[1896] = A;
				A = 128;
				R[256] = A;
				A = 176;
				_n = (_z = A);
				R[255] = A;
				Write(8192, A);
				Back();
			}
		}
	}

	private void At_5A6D9()
	{
		From(42715);
		At_7D174();
		if (_to == 42715)
		{
			From(42718);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_5A6E5()
	{
		A = 192;
		R[256] = A;
		A = 0;
		_n = (_z = A);
		R[1900] = A;
		Back();
	}

	private void At_5A6F0()
	{
		A = R[1846];
		C = A >= 3;
		_n = (_z = (byte)(A - 3));
		if (A >= 3)
		{
			From(42745);
			AnimationOfStarsInTheSky_5A8CF();
			if (_to != 42745)
			{
				return;
			}
			From(42748);
			AnimationOfGlintsInWater_5A918();
			if (_to != 42748)
			{
				return;
			}
			A = 0;
			_n = (_z = A);
		}
		From(42753);
		At_7D168();
		if (_to == 42753)
		{
			From(42756);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_5A70F()
	{
		From(42769);
		SetMemory3004FFAnd00DFToZero_7D29C();
		if (_to != 42769)
		{
			return;
		}
		A = 15;
		_n = (_z = A);
		From(42774);
		ConfigureMMC1_7FF9D();
		if (_to != 42774)
		{
			return;
		}
		A = R[1384];
		_n = (_z = A);
		if (A == 0)
		{
			A = 1;
			R[234] = A;
			R[1384]++;
			_n = (_z = R[1384]);
		}
		From(42789);
		CodeADE0_5ADE0();
		if (_to == 42789)
		{
			A = 0;
			_n = (_z = A);
			From(42794);
			SwapCHR_7FFB1();
			if (_to == 42794)
			{
				At_7C722();
			}
		}
	}

	private void At_5A72E()
	{
		From(42800);
		At_5A8C1();
		if (_to == 42800)
		{
			R[1831]++;
			_n = (_z = R[1831]);
			At_7C72D();
		}
	}

	private void At_5A737()
	{
		Y = 0;
		do
		{
			Y--;
		}
		while (Y != 0);
		do
		{
			T = Screen.AfterCounters();
			V = (T & 0x40) != 0;
		}
		while (!V);
		Y = 0;
		do
		{
			Y--;
		}
		while (Y != 0);
		Y = 74;
		do
		{
			Y--;
		}
		while (Y != 0);
		A = R[255];
		A &= 252;
		A |= R[54];
		R[255] = A;
		Write(8192, A);
		A = R[39];
		Y = R[40];
		Write(8198, A);
		Write(8198, Y);
		A = Read(8199);
		A = Read(8199);
		A = Read(8194);
		A = R[252];
		C = A >= 96;
		if (A == 96)
		{
			A = 128;
			_n = (_z = A);
			R[1284] = A;
			From(42871);
			At_5A795();
			if (_to == 42871)
			{
				A = R[232];
				C = A >= 8;
				_n = (_z = (byte)(A - 8));
				if (A != 8)
				{
					CodeABF7_5ABF7();
					return;
				}
				R[1846]++;
				_n = (_z = R[1846]);
				At_5A795();
			}
			return;
		}
		A = R[232];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A != 2)
		{
			At_5A795();
			return;
		}
		A = R[18];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			At_5A795();
			return;
		}
		R[252]++;
		_n = (_z = R[252]);
		At_5A795();
	}

	private void At_5A795()
	{
		A = R[247];
		T = R[1860];
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z == 0)
		{
			At_5A7C0();
			return;
		}
		A &= 16;
		_n = (_z = A);
		if (A == 0)
		{
			At_5A7C0();
			return;
		}
		A = 0;
		_n = (_z = A);
		R[1831] = A;
		R[1889] = A;
		From(42922);
		RemoveAllSpritesExceptSprite0_7D250();
		if (_to == 42922)
		{
			At_5A7AB();
		}
	}

	private void At_5A7AB()
	{
		A = 128;
		R[234] = A;
		A = 0;
		R[1863] = A;
		R[1384] = A;
		R[1854] = A;
		R[1830]++;
		R[1900]++;
		_n = (_z = R[1900]);
		At_5A7C0();
	}

	private void At_5A7C0()
	{
		Back();
	}

	private void At_5A8C1()
	{
		Y = byte.MaxValue;
		do
		{
			A = Read(42945 + Y);
			R[512 + Y] = A;
			Y--;
			C = Y >= byte.MaxValue;
			_n = (_z = (byte)(Y - 255));
		}
		while (Y != byte.MaxValue);
		Back();
	}

	private void AnimationOfStarsInTheSky_5A8CF()
	{
		X = 107;
		A = R[18];
		A &= 15;
		if (A == 0)
		{
			do
			{
				R[615 + X]++;
				A = R[615 + X];
				A &= 35;
				R[615 + X] = A;
				X--;
				X--;
				X--;
				X--;
			}
			while (X < 128);
		}
		A = R[18];
		if (A == 0)
		{
			R[38]++;
		}
		A = R[620];
		C = A >= 55;
		if (A >= 55)
		{
			A = 0;
			R[38] = A;
			A = 248;
			R[620] = A;
		}
		A = R[38];
		_n = (_z = A);
		if (A != 0)
		{
			A = R[18];
			A &= 3;
			_n = (_z = A);
			if (A == 0)
			{
				R[620]++;
				R[620]++;
				R[623]++;
				R[623]++;
				R[623]++;
				_n = (_z = R[623]);
			}
		}
		Back();
	}

	private void AnimationOfGlintsInWater_5A918()
	{
		X = 43;
		A = R[18];
		A &= 7;
		_n = (_z = A);
		if (A == 0)
		{
			do
			{
				R[723 + X]++;
				A = R[723 + X];
				A &= 3;
				R[723 + X] = A;
				X--;
				X--;
				X--;
				X--;
				_n = (_z = X);
			}
			while (X < 128);
		}
		Back();
	}

	private void At_5AB6D()
	{
		Y = 0;
		do
		{
			Y--;
		}
		while (Y != 0);
		do
		{
			T = Screen.AfterCounters();
			V = (T & 0x40) != 0;
		}
		while (!V);
		Y = 0;
		do
		{
			Y--;
		}
		while (Y != 0);
		Y = 74;
		do
		{
			Y--;
		}
		while (Y != 0);
		A = R[255];
		A &= 252;
		A |= R[54];
		R[255] = A;
		Write(8192, A);
		A = R[39];
		Y = R[40];
		Write(8198, A);
		Write(8198, Y);
		A = Read(8199);
		A = Read(8199);
		A = Read(8194);
		_n = (_z = A);
		From(43938);
		At_5A795();
		if (_to != 43938)
		{
			return;
		}
		A = R[1830];
		_n = (_z = A);
		if (A != 0)
		{
			At_5AC06();
			return;
		}
		A = R[1284];
		_n = (_z = A);
		if (A != 0)
		{
			CodeABF7_5ABF7();
			return;
		}
		A = R[63];
		_n = (_z = A);
		if (A != 0)
		{
			At_5ABE5();
			return;
		}
		A = R[18];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			At_5AC06();
			return;
		}
		R[252]++;
		A = R[252];
		C = A >= 240;
		if (A == 240)
		{
			A = 0;
			R[252] = A;
			A = R[1863];
			A ^= 2;
			R[1863] = A;
		}
		A = R[1889];
		_n = (_z = A);
		if (A != 0)
		{
			At_5ABE5();
			return;
		}
		A = R[49];
		if (A == 0)
		{
			A = R[252];
			C = A >= 96;
			if (A == 96)
			{
				A = 5;
				R[1889] = A;
			}
		}
		A = R[252];
		A &= 7;
		_n = (_z = A);
		if (A != 0)
		{
			At_5AC06();
		}
		else
		{
			At_5ABE5();
		}
	}

	private void At_5ABE5()
	{
		A = R[1889];
		_n = (_z = A);
		From(44010);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_5ABE9()
	{
		R[211] = A;
		A &= Read(Word(172) + Y);
		_n = (_z = A);
		Lost(44013);
	}

	private void CodeABF7_5ABF7()
	{
		From(44025);
		At_5AC07();
		if (_to != 44025)
		{
			return;
		}
		A = R[51];
		_n = (_z = A);
		if (A == 0)
		{
			At_5ABE5();
			return;
		}
		A = R[1889];
		_n = (_z = A);
		if (A == 0)
		{
			At_5AC06();
		}
		else
		{
			At_5ABE5();
		}
	}

	private void At_5AC06()
	{
		Back();
	}

	private void At_5AC07()
	{
		A = R[18];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			R[1284]--;
			_n = (_z = R[1284]);
		}
		Back();
	}

	private void At_5AC31()
	{
		A = R[252];
		A &= 15;
		if (A != 0)
		{
			A = 3;
			_n = (_z = A);
			R[1889] = A;
			Back();
			return;
		}
		A = R[43];
		R[770] = A;
		A = R[44];
		_n = (_z = A);
		R[771] = A;
		From(44105);
		At_5AEC1();
		if (_to == 44105)
		{
			A = R[43];
			R[805] = A;
			A = R[44];
			R[806] = A;
			A = 32;
			R[772] = A;
			R[807] = A;
			Y = 31;
			do
			{
				A = Read(44049 + Y);
				R[773 + Y] = A;
				R[808 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = byte.MaxValue;
			R[840] = A;
			R[1889]++;
			_n = (_z = R[1889]);
			Back();
		}
	}

	private void At_5AC73()
	{
		X = R[51];
		A = Read(43749 + X);
		R[0] = A;
		A = Read(43764 + X);
		R[1] = A;
		Y = 29;
		A = R[43];
		R[770] = A;
		A = R[44];
		C = false;
		Add(3);
		R[771] = A;
		R[772] = Y;
		A = byte.MaxValue;
		R[773 + Y] = A;
		Y--;
		do
		{
			A = Read(Word(0) + Y);
			R[773 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		From(44193);
		At_5AEC1();
		if (_to == 44193)
		{
			R[51]++;
			R[1889]++;
			_n = (_z = R[1889]);
			Back();
		}
	}

	private void At_5ACA8()
	{
		A = R[51];
		A &= 1;
		if (A != 0)
		{
			A = R[51];
			if (A == 15)
			{
				A = 0;
				R[51] = A;
			}
			X = R[50];
			A = Read(43795 + X);
			R[2] = A;
			A = Read(43803 + X);
			R[3] = A;
			Y = 8;
			A = R[45];
			R[770] = A;
			A = R[46];
			R[771] = A;
			R[772] = Y;
			A = byte.MaxValue;
			R[773 + Y] = A;
			Y--;
			do
			{
				A = Read(Word(2) + Y);
				R[773 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = R[46];
			C = false;
			Add(8);
			_z = A;
			R[46] = A;
			if (_z == 0)
			{
				A = 192;
				R[46] = A;
			}
			R[50]++;
			A = R[50];
			A &= 7;
			R[50] = A;
		}
		R[1889]++;
		_n = (_z = R[1889]);
		Back();
	}

	private void At_5ACFA()
	{
		X = R[49];
		A = Read(43811 + X);
		R[0] = A;
		A = Read(43841 + X);
		R[1] = A;
		Y = 32;
		A = R[41];
		R[770] = A;
		A = R[42];
		R[771] = A;
		R[772] = Y;
		A = byte.MaxValue;
		R[773 + Y] = A;
		Y--;
		do
		{
			A = Read(Word(0) + Y);
			R[773 + Y] = A;
			Y--;
		}
		while (Y < 128);
		A = R[42];
		C = false;
		Add(32);
		R[42] = A;
		A = R[41];
		Add(0);
		R[41] = A;
		R[49]++;
		A = R[49];
		if (A != 16)
		{
			C = A >= 30;
			_n = (_z = (byte)(A - 30));
			if (A != 30)
			{
				At_5AD5E();
				return;
			}
			A = 0;
			R[49] = A;
		}
		A = R[42];
		C = A >= 192;
		if (A == 192)
		{
			A = R[41];
			A &= 35;
			C = A >= 35;
			if (A == 35)
			{
				A = 0;
				R[42] = A;
				A = R[41];
				A &= 40;
				A ^= 8;
				R[41] = A;
			}
		}
		R[1889]++;
		_n = (_z = R[1889]);
		Back();
	}

	private void At_5AD5E()
	{
		A = 0;
		_n = (_z = A);
		R[1889] = A;
		Back();
	}

	private void CodeAD7C_5AD7C()
	{
		A = 20;
		R[2] = A;
		A = 178;
		R[3] = A;
		Y = 24;
		A = R[47];
		R[770] = A;
		R[797] = A;
		A = R[48];
		R[771] = A;
		A ^= 32;
		R[798] = A;
		R[772] = Y;
		R[799] = Y;
		A = byte.MaxValue;
		R[800 + Y] = A;
		Y--;
		do
		{
			A = Read(Word(2) + Y);
			R[773 + Y] = A;
			A = Read(44388 + Y);
			R[800 + Y] = A;
			Y--;
		}
		while (Y < 128);
		A = R[48];
		C = false;
		Add(32);
		_z = A;
		R[48] = A;
		if (_z == 0)
		{
			A = R[47];
			A ^= 8;
			R[47] = A;
			A = 192;
			R[48] = A;
		}
		R[39]++;
		R[39]++;
		A = R[39];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[54];
			A ^= 2;
			R[54] = A;
			A = R[39];
			A &= 40;
			A ^= 8;
			_n = (_z = A);
			R[39] = A;
		}
		At_5AD5E();
	}

	private void CodeADE0_5ADE0()
	{
		A = 42;
		R[39] = A;
		A = 32;
		R[41] = A;
		A = 40;
		R[43] = A;
		A = 43;
		R[45] = A;
		A = 35;
		R[47] = A;
		A = 0;
		R[40] = A;
		R[42] = A;
		R[44] = A;
		R[49] = A;
		R[50] = A;
		R[51] = A;
		R[1889] = A;
		R[1863] = A;
		R[252] = A;
		A = 192;
		R[46] = A;
		R[48] = A;
		A = 2;
		_n = (_z = A);
		R[54] = A;
		At_5AE14();
	}

	private void At_5AE14()
	{
		Back();
	}

	private void At_5AE15()
	{
		A = R[1863];
		if (A == 0)
		{
			A = R[1284];
			_n = (_z = A);
			if (A != 0)
			{
				From(44577);
				At_5AC07();
				if (_to != 44577)
				{
					return;
				}
				A = 1;
				R[63] = A;
				A = R[232];
				C = A >= 2;
				_n = (_z = (byte)(A - 2));
				if (A != 2)
				{
					goto IL_01af;
				}
				A = 0;
				R[63] = A;
			}
			A = R[49];
			if (A == 0)
			{
				A = R[53];
				if (A == 0)
				{
					A = 0;
					_n = (_z = A);
					R[1889] = A;
					R[53] = A;
					R[52] = A;
					From(44611);
					At_5A8C1();
					if (_to != 44611)
					{
						return;
					}
					A = 3;
					_n = (_z = A);
					R[1846] = A;
					goto IL_01af;
				}
			}
		}
		A = R[53];
		_n = (_z = A);
		From(44622);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		return;
		IL_01af:
		Back();
	}

	private void At_5AE55()
	{
		A = R[252];
		A &= 7;
		_n = (_z = A);
		if (A != 0)
		{
			At_5AE14();
			return;
		}
		A = R[252];
		if (A == 240)
		{
			A = 0;
			R[252] = A;
			A = R[1863];
			A ^= 2;
			R[1863] = A;
			A = 144;
			R[1284] = A;
		}
		A = R[52];
		A <<= 1;
		X = A;
		A = Read(43871 + X);
		R[0] = A;
		A = Read(43872 + X);
		R[1] = A;
		A = R[43];
		R[770] = A;
		A = R[44];
		R[771] = A;
		A = 32;
		R[772] = A;
		A = byte.MaxValue;
		Y = 31;
		R[774 + Y] = A;
		do
		{
			A = Read(44049 + Y);
			R[773 + Y] = A;
			Y--;
		}
		while (Y < 128);
		A = R[52];
		C = A >= 7;
		_n = (_z = (byte)(A - 7));
		if (A != 7)
		{
			Y = 0;
			A = Read(Word(0) + Y);
			C = A >= R[43];
			_n = (_z = (byte)(A - R[43]));
			if (A == R[43])
			{
				Y++;
				A = Read(Word(0) + Y);
				A &= 240;
				C = A >= R[44];
				_n = (_z = (byte)(A - R[44]));
				if (A == R[44])
				{
					From(44728);
					At_5AEEE();
					if (_to != 44728)
					{
						return;
					}
					R[52]++;
					_n = (_z = R[52]);
				}
			}
		}
		From(44733);
		At_5AEC1();
		if (_to == 44733)
		{
			R[53]++;
			_n = (_z = R[53]);
			Back();
		}
	}

	private void At_5AEC1()
	{
		A = R[44];
		C = false;
		Add(32);
		R[44] = A;
		A = R[43];
		Add(0);
		R[43] = A;
		A &= 3;
		C = A >= 3;
		_n = (_z = (byte)(A - 3));
		if (A == 3)
		{
			A = R[44];
			C = A >= 192;
			_n = (_z = (byte)(A - 192));
			if (A == 192)
			{
				A = 0;
				R[44] = A;
				A = R[43];
				A &= 40;
				A ^= 8;
				_n = (_z = A);
				R[43] = A;
			}
		}
		Back();
	}

	private void At_5AEEE()
	{
		X = R[52];
		Y = Read(44775 + X);
		A = byte.MaxValue;
		R[805 + Y] = A;
		Y--;
		do
		{
			A = Read(Word(0) + Y);
			R[805 + Y] = A;
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		Back();
	}

	private void At_5AF02()
	{
		From(44804);
		At_5ACFA();
		if (_to == 44804)
		{
			A = R[1889];
			_n = (_z = A);
			if (A == 0)
			{
				At_5AF0F();
				return;
			}
			R[53]++;
			_n = (_z = R[53]);
			At_5AF13();
		}
	}

	private void At_5AF0F()
	{
		A = 0;
		_n = (_z = A);
		R[53] = A;
		At_5AF13();
	}

	private void At_5AF13()
	{
		A = 5;
		_n = (_z = A);
		R[1889] = A;
		Back();
	}

	private void At_5AF19()
	{
		From(44827);
		CodeAD7C_5AD7C();
		if (_to == 44827)
		{
			At_5AF0F();
		}
	}

	private void At_5AF1F()
	{
		A = R[1853];
		_n = (_z = A);
		From(44836);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_5AF2B()
	{
		A = 1;
		R[1829] = A;
		R[1853]++;
		_n = (_z = R[1853]);
		Back();
	}

	private void At_5AF34()
	{
		A = 4;
		R[1829] = A;
		R[1846]++;
		_n = (_z = R[1846]);
		Back();
	}

	private void At_5B22D()
	{
		From(45615);
		RemoveAllSprites_7D24C();
		if (_to == 45615)
		{
			From(45618);
			At_7D168();
			if (_to == 45618)
			{
				From(45621);
				PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
			}
		}
	}

	private void At_5B242()
	{
		A = R[1851];
		_n = (_z = A);
		From(45639);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_5B24E()
	{
		Y = 0;
		do
		{
			A = Read(48153 + Y);
			Write(32512 + Y, A);
			Y++;
			C = Y >= 166;
			_n = (_z = (byte)(Y - 166));
		}
		while (Y < 166);
		From(45661);
		EraseNameTables0and1SetScrollTo00_7D266();
		if (_to == 45661)
		{
			At073BPlusEqual1AndRTS_5B41D();
		}
	}

	private void LoadSavedGamesData_5B261()
	{
		From(45667);
		RelatedToAttackMagicLifeLevelsAndConvertNumbersT_5B5D8();
		if (_to != 45667)
		{
			return;
		}
		From(45670);
		LoadNumberOfSaves_5B603();
		if (_to != 45670)
		{
			return;
		}
		From(45673);
		At_5B63C();
		if (_to != 45673)
		{
			return;
		}
		From(45676);
		At_5B5B5();
		if (_to != 45676)
		{
			return;
		}
		Y = R[1854];
		if (Y == 0)
		{
			A = 2;
			R[1829] = A;
			R[1854]++;
			_n = (_z = R[1854]);
			Back();
			return;
		}
		Y--;
		if (Y == 0)
		{
			R[1854]++;
			A = 5;
			R[1829] = A;
			A = 0;
			_n = (_z = A);
			R[25] = A;
			Back();
			return;
		}
		A = 0;
		R[1830] = A;
		A = R[245];
		A &= 16;
		if (A != 0)
		{
			A = 0;
			R[1854] = A;
			R[1851] = A;
			A = R[25];
			C = A >= 3;
			if (A == 3)
			{
				A = 1;
				_n = (_z = A);
				R[1846] = A;
				Back();
				return;
			}
			C = A >= 4;
			if (A == 4)
			{
				A = 2;
				_n = (_z = A);
				R[1846] = A;
				Back();
				return;
			}
			A = R[25];
			_n = (_z = A);
			R[1906] = A;
			From(45755);
			At_5B911();
			if (_to != 45755)
			{
				return;
			}
			A = R[1952];
			C = A >= 1;
			if (A == 1)
			{
				A = R[1942];
				A &= 20;
				R[0] = A;
				Y = 41;
				do
				{
					A = Read(47843 + Y);
					Write(1911 + Y, A);
					Y--;
				}
				while (Y >= 12);
				Y = 223;
				do
				{
					A = Read(47893 + Y);
					R[1536 + Y] = A;
					Y--;
					C = Y >= byte.MaxValue;
				}
				while (Y != byte.MaxValue);
				A = R[0];
				R[1942] = A;
				A = 2;
				R[1952] = A;
			}
			X = 15;
			A = 0;
			do
			{
				R[(byte)(224 + X)] = A;
				X--;
			}
			while (X < 128);
			Y = 218;
			do
			{
				Write(1792 + Y, A);
				Y++;
			}
			while (Y != 0);
			R[1900]++;
			_n = (_z = R[1900]);
			Back();
			return;
		}
		A = R[245];
		A &= 32;
		if (A != 0)
		{
			A = 4;
			R[235] = A;
			R[25]++;
			A = R[25];
			C = A >= 5;
			if (A == 5)
			{
				A = 0;
				R[25] = A;
			}
		}
		A = R[25];
		if (A == 0)
		{
			A = R[26];
			A &= 1;
			if (A == 0)
			{
				A = 64;
				R[27] = A;
				goto IL_07b7;
			}
			R[25]++;
		}
		A = R[25];
		C = A >= 1;
		if (A == 1)
		{
			A = R[26];
			A &= 2;
			if (A == 0)
			{
				A = 88;
				R[27] = A;
				goto IL_07b7;
			}
			R[25]++;
		}
		A = R[25];
		C = A >= 2;
		if (A == 2)
		{
			A = R[26];
			A &= 4;
			if (A == 0)
			{
				A = 112;
				R[27] = A;
				goto IL_07b7;
			}
			R[25]++;
		}
		while (true)
		{
			A = R[25];
			C = A >= 3;
			if (A == 3)
			{
				A = R[26];
				if (A != 0)
				{
					A = 144;
					R[27] = A;
					break;
				}
				R[25]++;
			}
			A = R[26];
			C = A >= 7;
			if (A == 7)
			{
				R[25]--;
				continue;
			}
			A = 168;
			R[27] = A;
			break;
		}
		goto IL_07b7;
		IL_07b7:
		A = 28;
		R[77] = A;
		Y = R[27];
		_n = (_z = Y);
		From(45965);
		At_5B574();
		if (_to != 45965)
		{
			return;
		}
		A = 64;
		Y = 40;
		_n = (_z = Y);
		From(45972);
		At_5B596();
		if (_to != 45972)
		{
			return;
		}
		From(45975);
		At_5B5B5();
		if (_to != 45975)
		{
			return;
		}
		X = 8;
		A = 67;
		R[0] = A;
		do
		{
			C = (R[2] & 1) != 0;
			R[2] = (byte)(R[2] >> 1);
			if (C)
			{
				A = R[0];
				R[536 + X] = A;
				A = 210;
				R[537 + X] = A;
				A = 1;
				R[538 + X] = A;
				A = 48;
				R[539 + X] = A;
			}
			A = R[0];
			C = false;
			Add(24);
			R[0] = A;
			X--;
			X--;
			X--;
			X--;
		}
		while (X < 128);
		A = 33;
		R[0] = A;
		A = 7;
		_n = (_z = A);
		R[1] = A;
		From(46029);
		DisplaySavedGamesNames_5B529();
		if (_to == 46029)
		{
			Back();
		}
	}

	private void At_5B3CF()
	{
		A = R[1851];
		_n = (_z = A);
		From(46036);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_5B3DF()
	{
		X = 2;
		do
		{
			A = X;
			_n = (_z = A);
			Push(A);
			From(46053);
			At_5BA18();
			if (_to != 46053)
			{
				return;
			}
			A = Pull();
			X = A;
			X--;
		}
		while (X < 128);
		A = 0;
		Write(16405, A);
		R[1851]++;
		_n = (_z = R[1851]);
		Back();
	}

	private void At_5B3F4()
	{
		A = 0;
		_n = (_z = A);
		R[1846] = A;
		Back();
	}

	private void At_5B3FA()
	{
		A = R[1851];
		_n = (_z = A);
		From(46079);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_5B40A()
	{
		X = 2;
		_n = (_z = X);
		do
		{
			From(46094);
			At_5BA40();
			if (_to != 46094)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		At_5B412();
	}

	private void At_5B412()
	{
		R[1830]++;
		_n = (_z = R[1830]);
		At073BPlusEqual1AndRTS_5B41D();
	}

	private void At073BPlusEqual1AndRTS_5B41D()
	{
		R[1851]++;
		_n = (_z = R[1851]);
		Back();
	}

	private void At_5B425()
	{
		Y = R[1854];
		if (Y == 0)
		{
			A = 6;
			R[1829] = A;
			R[1854]++;
			_n = (_z = R[1854]);
			Back();
			return;
		}
		Y--;
		if (Y == 0)
		{
			A = 7;
			R[1829] = A;
			R[1854]++;
			A = 0;
			_n = (_z = A);
			R[25] = A;
			Back();
			return;
		}
		A = 0;
		R[1830] = A;
		A = R[245];
		A &= 16;
		if (A != 0)
		{
			A = R[25];
			C = A >= 3;
			if (A == 3)
			{
				A = 0;
				R[1854] = A;
				R[1851] = A;
				A = 1;
				_n = (_z = A);
				R[1846] = A;
				Back();
				return;
			}
			A = R[25];
			C = (A & 0x80) != 0;
			A <<= 1;
			X = A;
			A = Read(47825 + X);
			R[0] = A;
			A = Read(47826 + X);
			R[1] = A;
			Y = 49;
			do
			{
				A = Read(47843 + Y);
				Write(Word(0) + Y, A);
				Y--;
			}
			while (Y < 128);
			A = 8;
			R[235] = A;
			Y++;
			A = Read(47454);
			R[0] = A;
			A = Read(47455);
			R[1] = A;
			A = Read(47831 + X);
			R[2] = A;
			A = Read(47832 + X);
			R[3] = A;
			while (true)
			{
				A = Read(Word(0) + Y);
				_n = (_z = A);
				Write(Word(2) + Y, A);
				From(46233);
				At_5BAB8();
				if (_to != 46233)
				{
					return;
				}
				A = R[0];
				C = A >= 245;
				if (A == 245)
				{
					A = R[1];
					C = A >= 187;
					if (A == 187)
					{
						break;
					}
				}
			}
		}
		A = R[245];
		A &= 32;
		_n = (_z = A);
		if (A != 0)
		{
			A = 4;
			R[235] = A;
			R[25]++;
			A = R[25];
			C = A >= 4;
			_n = (_z = (byte)(A - 4));
			if (A == 4)
			{
				A = 0;
				_n = (_z = A);
				R[25] = A;
			}
		}
		From(46270);
		At_5B502();
		if (_to != 46270)
		{
			return;
		}
		A = R[25];
		C = A >= 3;
		if (A != 3)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
			if (A == 0)
			{
				C = false;
				Add(1);
			}
			while (true)
			{
				A &= R[26];
				if (A == 0)
				{
					break;
				}
				R[25]++;
				C = (A & 0x80) != 0;
				A <<= 1;
			}
		}
		X = R[25];
		A = Read(46113 + X);
		R[27] = A;
		A = 76;
		R[77] = A;
		Y = R[27];
		Y--;
		Y--;
		Y--;
		Y--;
		_n = (_z = Y);
		From(46313);
		At_5B574();
		if (_to != 46313)
		{
			return;
		}
		A = 44;
		Y = 88;
		_n = (_z = Y);
		From(46320);
		At_5B596();
		if (_to == 46320)
		{
			A = 32;
			R[0] = A;
			A = 205;
			_n = (_z = A);
			R[1] = A;
			From(46331);
			DisplaySavedGamesNames_5B529();
			if (_to == 46331)
			{
				Back();
			}
		}
	}

	private void At_5B502()
	{
		A = 0;
		R[26] = A;
		X = 4;
		do
		{
			A = Read(45628 + X);
			R[0] = A;
			A = Read(45629 + X);
			R[1] = A;
			Y = 7;
			while (true)
			{
				A = Read(Word(0) + Y);
				C = A >= 244;
				if (A != 244)
				{
					break;
				}
				Y--;
				if (Y >= 128)
				{
					A = Read(46333 + X);
					A |= R[26];
					R[26] = A;
					break;
				}
			}
			X--;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void DisplaySavedGamesNames_5B529()
	{
		A = 0;
		X = 0;
		do
		{
			Push(A);
			A <<= 1;
			Y = A;
			A = Read(45628 + Y);
			R[2] = A;
			A = Read(45629 + Y);
			R[3] = A;
			A = R[0];
			R[770 + X] = A;
			A = R[1];
			R[771 + X] = A;
			A = 8;
			R[772 + X] = A;
			Y = 0;
			do
			{
				A = Read(Word(2) + Y);
				R[773 + X] = A;
				X++;
				Y++;
			}
			while (Y != 8);
			A = R[1];
			C = false;
			Add(96);
			R[1] = A;
			A = R[0];
			AddOnly(0);
			R[0] = A;
			A = Pull();
			C = false;
			Add(1);
			X++;
			X++;
			X++;
			C = X >= 33;
		}
		while (X != 33);
		A = byte.MaxValue;
		_n = (_z = A);
		R[770 + X] = A;
		Back();
	}

	private void At_5B574()
	{
		R[29]++;
		X = 104;
		A = R[29];
		A &= 4;
		if (A != 0)
		{
			X++;
			X++;
		}
		R[28] = X;
		R[512] = Y;
		A = 1;
		R[514] = A;
		A = R[77];
		R[515] = A;
		A = R[28];
		_n = (_z = A);
		R[513] = A;
		Back();
	}

	private void At_5B596()
	{
		X = 8;
		do
		{
			Push(A);
			R[524 + X] = A;
			A = Y;
			R[527 + X] = A;
			A = 208;
			R[525 + X] = A;
			A = 0;
			R[526 + X] = A;
			A = Pull();
			C = false;
			Add(24);
			X--;
			X--;
			X--;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void At_5B5B5()
	{
		A = 0;
		R[2] = A;
		Y = 41;
		X = 4;
		do
		{
			A = Read(47813 + X);
			R[0] = A;
			A = Read(47814 + X);
			R[1] = A;
			C = (R[2] & 0x80) != 0;
			R[2] = (byte)(R[2] << 1);
			A = Read(Word(0) + Y);
			if (A != 0)
			{
				A = R[2];
				A |= 1;
				R[2] = A;
			}
			X--;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void RelatedToAttackMagicLifeLevelsAndConvertNumbersT_5B5D8()
	{
		X = 0;
		Y = 0;
		_n = (_z = Y);
		From(46558);
		At_5B5EA();
		if (_to == 46558)
		{
			X = 50;
			Y = 14;
			_n = (_z = Y);
			From(46565);
			At_5B5EA();
			if (_to == 46565)
			{
				X = 100;
				Y = 28;
				_n = (_z = Y);
				At_5B5EA();
			}
		}
	}

	private void At_5B5EA()
	{
		A = Read(24578 + X);
		A |= 208;
		Write(32570 + Y, A);
		A = Read(24579 + X);
		A |= 208;
		Write(32574 + Y, A);
		A = Read(24580 + X);
		A |= 208;
		_n = (_z = A);
		Write(32578 + Y, A);
		Back();
	}

	private void LoadNumberOfSaves_5B603()
	{
		X = 40;
		A = 0;
		_n = (_z = A);
		R[2] = A;
		From(46603);
		At_5B623();
		if (_to == 46603)
		{
			A = 40;
			C = false;
			Add(50);
			X = A;
			A = 6;
			_n = (_z = A);
			R[2] = A;
			From(46616);
			At_5B623();
			if (_to == 46616)
			{
				A = 40;
				C = false;
				Add(100);
				X = A;
				A = 12;
				_n = (_z = A);
				R[2] = A;
				At_5B623();
			}
		}
	}

	private void At_5B623()
	{
		A = 0;
		R[0] = A;
		A = Read(24578 + X);
		_n = (_z = A);
		From(46636);
		At_5B8D2();
		if (_to == 46636)
		{
			X = R[2];
			Write(32633 + X, A);
			A = Y;
			Write(32632 + X, A);
			A = R[0];
			_n = (_z = A);
			Write(32631 + X, A);
			Back();
		}
	}

	private void At_5B63C()
	{
		From(46654);
		At_5B502();
		if (_to != 46654)
		{
			return;
		}
		A = R[26];
		A &= 1;
		if (A != 0)
		{
			X = 0;
			Y = 0;
			_n = (_z = Y);
			From(46667);
			At_5B663();
			if (_to != 46667)
			{
				return;
			}
		}
		A = R[26];
		A &= 2;
		if (A != 0)
		{
			X = 14;
			Y = 6;
			_n = (_z = Y);
			From(46680);
			At_5B663();
			if (_to != 46680)
			{
				return;
			}
		}
		A = R[26];
		A &= 4;
		_n = (_z = A);
		if (A == 0)
		{
			At_5B677();
			return;
		}
		X = 28;
		Y = 12;
		_n = (_z = Y);
		At_5B663();
	}

	private void At_5B663()
	{
		A = 244;
		_n = (_z = A);
		Write(32570 + X, A);
		Write(32574 + X, A);
		Write(32578 + X, A);
		Write(32631 + Y, A);
		Write(32632 + Y, A);
		Write(32633 + Y, A);
		At_5B677();
	}

	private void At_5B677()
	{
		Back();
	}

	private void At_5B678()
	{
		Y = R[1854];
		if (Y == 0)
		{
			A = 6;
			R[1829] = A;
			R[1854]++;
			A = 0;
			_n = (_z = A);
			R[25] = A;
			R[30] = A;
			R[31] = A;
			R[32] = A;
			At_5B502();
			return;
		}
		A = 0;
		R[1830] = A;
		A = R[245];
		A &= 16;
		if (A != 0)
		{
			A = R[25];
			C = A >= 3;
			if (A == 3)
			{
				A = 0;
				R[1854] = A;
				R[1851]++;
				_n = (_z = R[1851]);
				Back();
				return;
			}
		}
		A = R[245];
		A &= 32;
		if (A != 0)
		{
			A = 4;
			R[235] = A;
			R[25]++;
			A = R[25];
			if (A == 4)
			{
				A = 0;
				R[25] = A;
			}
			A = 0;
			R[30] = A;
		}
		A = R[26];
		A |= 8;
		R[26] = A;
		A = R[25];
		C = A >= 3;
		if (A != 3)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
			if (A == 0)
			{
				C = false;
				Add(1);
			}
			while (true)
			{
				Y = A;
				A &= R[26];
				if (A != 0)
				{
					break;
				}
				R[25]++;
				A = Y;
				C = (A & 0x80) != 0;
				A <<= 1;
			}
		}
		X = R[25];
		A = Read(46113 + X);
		R[27] = A;
		A = 76;
		R[77] = A;
		Y = R[27];
		Y--;
		Y--;
		Y--;
		Y--;
		_n = (_z = Y);
		From(46840);
		At_5B574();
		if (_to != 46840)
		{
			return;
		}
		A = 44;
		Y = 88;
		_n = (_z = Y);
		From(46847);
		At_5B596();
		if (_to != 46847)
		{
			return;
		}
		A = R[27];
		C = A >= 120;
		if (A == 120)
		{
			A = 248;
			R[516] = A;
			R[520] = A;
			goto IL_0f12;
		}
		A = R[245];
		A &= 192;
		if (A != 0)
		{
			A = 1;
			R[235] = A;
			R[30]++;
			A = R[30];
			if (A == 8)
			{
				A = 0;
				R[30] = A;
			}
		}
		A = 104;
		X = R[30];
		for (_z = X; _z != 0; _z = X)
		{
			C = false;
			Add(8);
			X--;
		}
		R[982] = A;
		A = R[27];
		if (A == 120)
		{
			A = 248;
		}
		R[36] = A;
		A = R[29];
		A &= 8;
		if (A != 0)
		{
			A = 248;
			R[36] = A;
		}
		A = R[36];
		R[516] = A;
		R[516]--;
		A = R[982];
		R[519] = A;
		A = byte.MaxValue;
		R[517] = A;
		A = 3;
		R[518] = A;
		A = R[247];
		A &= 15;
		if (A == 0)
		{
			A = 0;
			R[33] = A;
			R[34] = A;
		}
		else
		{
			A = R[33];
			if (A == 0)
			{
				goto IL_0748;
			}
			R[34]++;
			A = R[34];
			_n = (byte)(A - 31);
			if (_n < 128)
			{
				A &= 7;
				if (A == 0)
				{
					A = 32;
					R[34] = A;
					goto IL_0748;
				}
			}
		}
		goto IL_0ad5;
		IL_0f12:
		A = 32;
		R[0] = A;
		A = 205;
		_n = (_z = A);
		R[1] = A;
		DisplaySavedGamesNames_5B529();
		return;
		IL_0748:
		A = 1;
		R[33] = A;
		A = 2;
		R[235] = A;
		A = R[247];
		A &= 3;
		if (A != 0)
		{
			if (A == 1)
			{
				R[31]++;
				A = R[31];
				if (A == 11)
				{
					R[32]++;
					A = 0;
					R[31] = A;
				}
				A = R[32];
				if (A == 4)
				{
					A = 0;
					R[31] = A;
					R[32] = A;
				}
				A = R[32];
				if (A == 2)
				{
					A = R[31];
					if (A == 6)
					{
						A = 0;
						R[31] = A;
						R[32]++;
					}
				}
			}
			else
			{
				R[31]--;
				if (R[31] >= 128)
				{
					R[32]--;
					A = 10;
					R[31] = A;
					A = R[32];
					if (A == 2)
					{
						A = 5;
						R[31] = A;
					}
				}
				A = R[32];
				if (A >= 128)
				{
					A = 3;
					R[32] = A;
					A = 10;
					R[31] = A;
				}
			}
		}
		else
		{
			A = R[247];
			A &= 8;
			if (A != 0)
			{
				R[32]--;
				if (R[32] >= 128)
				{
					A = 3;
					R[32] = A;
				}
				else
				{
					A = R[31];
					_n = (byte)(A - 6);
					if (_n < 128)
					{
						A = R[32];
						if (A == 2)
						{
							R[32]--;
						}
					}
				}
			}
			else
			{
				R[32]++;
				A = R[32];
				if (A == 4)
				{
					A = 0;
					R[32] = A;
				}
				else
				{
					A = R[31];
					_n = (byte)(A - 6);
					if (_n < 128)
					{
						A = R[32];
						if (A == 2)
						{
							R[32]++;
						}
					}
				}
			}
		}
		goto IL_0ad5;
		IL_0ad5:
		A = 48;
		X = R[31];
		for (_z = X; _z != 0; _z = X)
		{
			C = false;
			Add(16);
			X--;
		}
		R[35] = A;
		A = 144;
		X = R[32];
		for (_z = X; _z != 0; _z = X)
		{
			C = false;
			Add(16);
			X--;
		}
		R[37] = A;
		A = R[34];
		C = A >= 31;
		_n = (byte)(A - 31);
		if (_n >= 128)
		{
			A = R[29];
			A &= 8;
			if (A != 0)
			{
				A = 248;
				R[37] = A;
			}
		}
		A = R[37];
		R[580] = A;
		R[580]--;
		A = R[35];
		R[583] = A;
		A = byte.MaxValue;
		R[581] = A;
		A = 3;
		R[582] = A;
		X = 28;
		do
		{
			A = 199;
			R[548 + X] = A;
			A = 245;
			R[549 + X] = A;
			A = 0;
			R[550 + X] = A;
			A = 16;
			R[551 + X] = A;
			X--;
			X--;
			X--;
			X--;
		}
		while (X < 128);
		A = R[245];
		A &= 128;
		if (A != 0)
		{
			X = R[32];
			for (A = R[31]; X != 0; X--)
			{
				C = false;
				Add(11);
			}
			Push(A);
			Y = R[30];
			if (Y == 0)
			{
				Y = 8;
			}
			Y--;
			A = R[25];
			C = (A & 0x80) != 0;
			A <<= 1;
			X = A;
			A = Read(45628 + X);
			R[0] = A;
			A = Read(45629 + X);
			R[1] = A;
			A = Pull();
			X = A;
			A = Read(48501 + X);
			Write(Word(0) + Y, A);
		}
		goto IL_0f12;
	}

	private void At_5B8D2()
	{
		Y = 208;
		do
		{
			Y++;
			C = true;
			Sub(232);
			if (!C)
			{
				R[0]--;
			}
			R[0]--;
			R[0]--;
			R[0]--;
		}
		while (R[0] < 128);
		C = false;
		Add(232);
		if (C)
		{
			R[0]++;
		}
		R[0]++;
		R[0]++;
		R[0]++;
		Y--;
		R[1] = Y;
		Y = 208;
		while (true)
		{
			Y++;
			C = true;
			Sub(100);
			if (!C)
			{
				R[0]--;
				if (R[0] >= 128)
				{
					break;
				}
			}
		}
		AddOnly(100);
		Y--;
		R[0] = Y;
		Y = 208;
		do
		{
			Y++;
			C = true;
			Sub(10);
		}
		while (C);
		Add(218);
		Y--;
		_n = (_z = Y);
		Back();
	}

	private void At_5B911()
	{
		From(47379);
		At_5BA6C();
		if (_to != 47379)
		{
			return;
		}
		do
		{
			A = Read(Word(0) + Y);
			Write(1911 + Y, A);
			Y--;
		}
		while (Y < 128);
		Y++;
		while (true)
		{
			A = Read(Word(2) + Y);
			_n = (_z = A);
			Write(Word(4) + Y, A);
			From(47395);
			At_5BAB8();
			if (_to != 47395)
			{
				return;
			}
			A = R[6];
			C = A >= 245;
			if (A == 245)
			{
				A = R[7];
				C = A >= 187;
				_n = (_z = (byte)(A - 187));
				if (A == 187)
				{
					break;
				}
			}
		}
		Back();
	}

	private void At_5B960()
	{
		X = 2;
		do
		{
			A = X;
			_n = (_z = A);
			From(47461);
			At_5BA6F();
			if (_to != 47461)
			{
				return;
			}
			Y = 0;
			A = Read(Word(12) + Y);
			C = A >= 165;
			if (A != 165)
			{
				C = A >= 90;
				if (A != 90)
				{
					C = A >= 105;
					if (A != 105)
					{
						Y = 49;
						do
						{
							A = Read(47843 + Y);
							Write(Word(0) + Y, A);
							Y--;
						}
						while (Y < 128);
						Y++;
						while (true)
						{
							A = Read(Word(6) + Y);
							Write(Word(2) + Y, A);
							R[6]++;
							if (R[6] == 0)
							{
								R[7]++;
							}
							R[2]++;
							if (R[2] == 0)
							{
								R[3]++;
							}
							A = R[6];
							if (A == 245)
							{
								A = R[7];
								C = A >= 187;
								if (A == 187)
								{
									break;
								}
							}
						}
					}
					else
					{
						Y = 49;
						do
						{
							A = Read(Word(8) + Y);
							Write(Word(0) + Y, A);
							Y--;
						}
						while (Y < 128);
						Y++;
						while (true)
						{
							A = Read(Word(10) + Y);
							Write(Word(2) + Y, A);
							A = X;
							_n = (_z = A);
							Push(A);
							From(47545);
							At_5BAB8();
							if (_to != 47545)
							{
								return;
							}
							A = Pull();
							X = A;
							A = R[6];
							C = A >= 245;
							if (A == 245)
							{
								A = R[7];
								C = A >= 187;
								_n = (_z = (byte)(A - 187));
								if (A == 187)
								{
									break;
								}
								if (A == 187)
								{
									SaveFile();
									return;
								}
							}
						}
					}
				}
				Y = 0;
				A = 165;
				Write(Word(12) + Y, A);
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void SaveFile()
	{
		From(47564);
		At_5BA6C();
		if (_to != 47564)
		{
			return;
		}
		Y = 0;
		A = 90;
		Write(Word(12) + Y, A);
		Y = 49;
		do
		{
			A = Read(1911 + Y);
			Write(Word(8) + Y, A);
			Y--;
		}
		while (Y < 128);
		Y++;
		while (true)
		{
			A = Read(Word(4) + Y);
			_n = (_z = A);
			Write(Word(10) + Y, A);
			From(47588);
			At_5BAB8();
			if (_to != 47588)
			{
				return;
			}
			A = R[6];
			C = A >= 245;
			if (A == 245)
			{
				A = R[7];
				C = A >= 187;
				if (A == 187)
				{
					break;
				}
			}
		}
		A = 105;
		_n = (_z = A);
		Write(Word(12) + Y, A);
		From(47607);
		At_5BA6C();
		if (_to != 47607)
		{
			return;
		}
		do
		{
			A = Read(Word(8) + Y);
			Write(Word(0) + Y, A);
			Y--;
		}
		while (Y < 128);
		Y++;
		while (true)
		{
			A = Read(Word(10) + Y);
			_n = (_z = A);
			Write(Word(2) + Y, A);
			From(47622);
			At_5BAB8();
			if (_to != 47622)
			{
				return;
			}
			A = R[6];
			C = A >= 245;
			if (A == 245)
			{
				A = R[7];
				C = A >= 187;
				_n = (_z = (byte)(A - 187));
				if (A == 187)
				{
					break;
				}
			}
		}
		At_5BA13();
	}

	private void At_5BA13()
	{
		A = 165;
		_n = (_z = A);
		Write(Word(12) + Y, A);
		Back();
	}

	private void At_5BA18()
	{
		From(47642);
		At_5BA6F();
		if (_to != 47642)
		{
			return;
		}
		Y = 0;
		A = 105;
		Write(Word(12) + Y, A);
		Y = 49;
		do
		{
			A = Read(Word(8) + Y);
			Write(Word(0) + Y, A);
			Y--;
		}
		while (Y < 128);
		Y++;
		while (true)
		{
			A = Read(Word(10) + Y);
			_n = (_z = A);
			Write(Word(2) + Y, A);
			From(47665);
			At_5BAB8();
			if (_to != 47665)
			{
				return;
			}
			A = R[6];
			C = A >= 245;
			if (A == 245)
			{
				A = R[7];
				C = A >= 187;
				_n = (_z = (byte)(A - 187));
				if (A == 187)
				{
					At_5BA13();
					return;
				}
				if (A == 187)
				{
					break;
				}
			}
		}
		At_5BA40();
	}

	private void At_5BA40()
	{
		A = X;
		_n = (_z = A);
		From(47683);
		At_5BA6F();
		if (_to != 47683)
		{
			return;
		}
		Y = 0;
		A = 90;
		Write(Word(12) + Y, A);
		Y = 49;
		do
		{
			A = Read(Word(0) + Y);
			Write(Word(8) + Y, A);
			Y--;
		}
		while (Y < 128);
		Y++;
		while (true)
		{
			A = Read(Word(2) + Y);
			Write(Word(10) + Y, A);
			A = X;
			_n = (_z = A);
			Push(A);
			From(47708);
			At_5BAB8();
			if (_to != 47708)
			{
				return;
			}
			A = Pull();
			X = A;
			A = R[6];
			C = A >= 245;
			if (A == 245)
			{
				A = R[7];
				C = A >= 187;
				_n = (_z = (byte)(A - 187));
				if (A == 187)
				{
					break;
				}
			}
		}
		Back();
	}

	private void At_5BA6C()
	{
		A = R[1906];
		_n = (_z = A);
		At_5BA6F();
	}

	private void At_5BA6F()
	{
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(47813 + Y);
		R[0] = A;
		A = Read(47814 + Y);
		R[1] = A;
		A = Read(47819 + Y);
		R[2] = A;
		A = Read(47820 + Y);
		R[3] = A;
		A = 0;
		R[4] = A;
		A = 6;
		R[5] = A;
		A = Read(47454);
		R[6] = A;
		A = Read(47455);
		R[7] = A;
		A = Read(47825 + Y);
		R[8] = A;
		A = Read(47826 + Y);
		R[9] = A;
		A = Read(47831 + Y);
		R[10] = A;
		A = Read(47832 + Y);
		R[11] = A;
		A = Read(47837 + Y);
		R[12] = A;
		A = Read(47838 + Y);
		R[13] = A;
		Y = 49;
		_n = (_z = Y);
		Back();
	}

	private void At_5BAB8()
	{
		X = 10;
		do
		{
			R[X]++;
			if (R[X] == 0)
			{
				R[(byte)(1 + X)]++;
			}
			X--;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private bool GoIn5(int at)
	{
		switch (at)
		{
		case 33006:
			At_580EE();
			return true;
		case 33071:
			At_5812F();
			return true;
		case 33147:
			BuildAPointerWith81AndAValueFrom14177_5817B();
			return true;
		case 33197:
			ObjectsConstructionRoutinesObject1HighXWide_581AD();
			return true;
		case 33203:
			ObjectsConstructionRoutines2HighXWide_581B3();
			return true;
		case 33214:
			At_581BE();
			return true;
		case 33233:
			ObjectsConstructionRoutinesXHigh1WideSingleTileT_581D1();
			return true;
		case 33239:
			ObjectsConstructionRoutinesObjectXHigh1Wide_581D7();
			return true;
		case 33262:
			At_581EE();
			return true;
		case 33281:
			At_58201();
			return true;
		case 33311:
			ObjectsConstructionRoutinesObjectLavaPit3HighBot_5821F();
			return true;
		case 33359:
			ObjectsConstructionRoutinesObjectElevator_5824F();
			return true;
		case 33366:
			SmallObjectsConstructionRoutinesLockedDoor_58256();
			return true;
		case 33386:
			SmallObjectsConstructionRoutinesWindow2High_5826A();
			return true;
		case 33390:
			SmallObjectsConstructionRoutinesRaStatueFacingRi_5826E();
			return true;
		case 33394:
			SmallObjectsConstructionRoutinesMauStatueFacingR_58272();
			return true;
		case 33406:
			SmallObjectsConstructionRoutinesFokkaStatue_5827E();
			return true;
		case 33408:
			At_58280();
			return true;
		case 33423:
			SmallObjectsConstructionRoutinesPitExtendingToBo_5828F();
			return true;
		case 33438:
			SmallObjectsConstructionRoutinesZelda_5829E();
			return true;
		case 33457:
			SmallObjectsConstructionRoutinesCloudLong_582B1();
			return true;
		case 33463:
			SmallObjectsConstructionRoutinesCloudShort_582B7();
			return true;
		case 33465:
			At_582B9();
			return true;
		case 34060:
			At_5850C();
			return true;
		case 35664:
			RoutinesRelatedToEndingSequence_58B50();
			return true;
		case 35689:
			At_58B69();
			return true;
		case 35775:
			At_58BBF();
			return true;
		case 35869:
			At_58C1D();
			return true;
		case 35896:
			At_58C38();
			return true;
		case 35908:
			At_58C44();
			return true;
		case 35935:
			At_58C5F();
			return true;
		case 35979:
			At_58C8B();
			return true;
		case 36027:
			At_58CBB();
			return true;
		case 36196:
			ChangeTileOfZeldaToWakeHerUp_58D64();
			return true;
		case 36236:
			At_58D8C();
			return true;
		case 36282:
			At_58DBA();
			return true;
		case 36309:
			At_58DD5();
			return true;
		case 36362:
			At_58E0A();
			return true;
		case 36463:
			At_58E6F();
			return true;
		case 36494:
			At_58E8E();
			return true;
		case 36526:
			At_58EAE();
			return true;
		case 36635:
			At_58F1B();
			return true;
		case 36712:
			At_58F68();
			return true;
		case 36715:
			At_58F6B();
			return true;
		case 36766:
			At_58F9E();
			return true;
		case 36788:
			At_58FB4();
			return true;
		case 36854:
			At_58FF6();
			return true;
		case 36894:
			At_5901E();
			return true;
		case 36922:
			At_5903A();
			return true;
		case 36930:
			At_59042();
			return true;
		case 36981:
			At_59075();
			return true;
		case 37005:
			At_5908D();
			return true;
		case 37118:
			At_590FE();
			return true;
		case 37235:
			At_59173();
			return true;
		case 37288:
			At_591A8();
			return true;
		case 37404:
			At_5921C();
			return true;
		case 37448:
			At_59248();
			return true;
		case 38317:
			CodeRts_595AD();
			return true;
		case 38444:
			EnemyRoutines2BubbleSlowOrFast_5962C();
			return true;
		case 38459:
			EnemyInitRoutinesRa_5963B();
			return true;
		case 38503:
			EnemyRoutines1Ra_59667();
			return true;
		case 38549:
			EnemyRoutines2Ra_59695();
			return true;
		case 38560:
			EnemyRoutines2FireRopeJumpingOrMoving_596A0();
			return true;
		case 38565:
			EnemyRoutines2GiantBot_596A5();
			return true;
		case 38756:
			At_59764();
			return true;
		case 38806:
			EnemyInitRoutinesDarkLinkBattleTrigger_59796();
			return true;
		case 38854:
			EnemyRoutines1DarkLinkBattleTrigger_597C6();
			return true;
		case 38878:
			At_597DE();
			return true;
		case 38917:
			At_59805();
			return true;
		case 38919:
			At_59807();
			return true;
		case 38922:
			At_5980A();
			return true;
		case 38924:
			At_5980C();
			return true;
		case 38925:
			At_5980D();
			return true;
		case 38974:
			At_5983E();
			return true;
		case 38983:
			At_59847();
			return true;
		case 38994:
			At_59852();
			return true;
		case 39035:
			At_5987B();
			return true;
		case 39147:
			DarkLinkAIMovementMaybe0_598EB();
			return true;
		case 39185:
			At_59911();
			return true;
		case 39205:
			At_59925();
			return true;
		case 39212:
			At_5992C();
			return true;
		case 39246:
			At_5994E();
			return true;
		case 39305:
			At_59989();
			return true;
		case 39332:
			At_599A4();
			return true;
		case 39352:
			At_599B8();
			return true;
		case 39398:
			At_599E6();
			return true;
		case 39428:
			At_59A04();
			return true;
		case 39439:
			At_59A0F();
			return true;
		case 39504:
			At_59A50();
			return true;
		case 39543:
			At_59A77();
			return true;
		case 39565:
			At_59A8D();
			return true;
		case 39738:
			At_59B3A();
			return true;
		case 39763:
			At_59B53();
			return true;
		case 39795:
			At_59B73();
			return true;
		case 39809:
			At_59B81();
			return true;
		case 39811:
			At_59B83();
			return true;
		case 39814:
			At_59B86();
			return true;
		case 39825:
			At_59B91();
			return true;
		case 39848:
			At_59BA8();
			return true;
		case 39880:
			At_59BC8();
			return true;
		case 39883:
			At_59BCB();
			return true;
		case 39890:
			At_59BD2();
			return true;
		case 39905:
			At_59BE1();
			return true;
		case 39997:
			At_59C3D();
			return true;
		case 40002:
			At_59C42();
			return true;
		case 40005:
			At_59C45();
			return true;
		case 40008:
			At_59C48();
			return true;
		case 40027:
			At_59C5B();
			return true;
		case 40031:
			At_59C5F();
			return true;
		case 40041:
			At_59C69();
			return true;
		case 40089:
			At_59C99();
			return true;
		case 40142:
			At_59CCE();
			return true;
		case 40187:
			At_59CFB();
			return true;
		case 40198:
			At_59D06();
			return true;
		case 40216:
			At_59D18();
			return true;
		case 40226:
			At_59D22();
			return true;
		case 40236:
			EnemyRoutines1Fokka_59D2C();
			return true;
		case 40276:
			At_59D54();
			return true;
		case 40514:
			At_59E42();
			return true;
		case 40550:
			At_59E66();
			return true;
		case 40555:
			EnemyRoutines1Fokkeru_59E6B();
			return true;
		case 40639:
			EnemyRoutines2Thunderbird_59EBF();
			return true;
		case 40916:
			EnemyRoutines2Fokka_59FD4();
			return true;
		case 40960:
			At_5A000();
			return true;
		case 40968:
			At_5A008();
			return true;
		case 41051:
			EnemyRoutines2Fokkeru_5A05B();
			return true;
		case 41077:
			EnemyRoutines1Bubbles_5A075();
			return true;
		case 41086:
			At_5A07E();
			return true;
		case 41212:
			At_5A0FC();
			return true;
		case 41255:
			EnemyInitRoutinesBubble_5A127();
			return true;
		case 41259:
			EnemyInitRoutinesBubbleFast_5A12B();
			return true;
		case 41261:
			At_5A12D();
			return true;
		case 41266:
			At_5A132();
			return true;
		case 41267:
			EnemyRoutines2BigBubble_5A133();
			return true;
		case 41344:
			EnemyRoutines1GiantBot_5A180();
			return true;
		case 41352:
			At_5A188();
			return true;
		case 41369:
			At_5A199();
			return true;
		case 41372:
			At_5A19C();
			return true;
		case 41417:
			At_5A1C9();
			return true;
		case 41524:
			EnemyRoutines1ElectricBarrier_5A234();
			return true;
		case 41558:
			At_5A256();
			return true;
		case 41749:
			At_5A315();
			return true;
		case 41757:
			EnemyInitRoutinesFireBagoBagoGenerator_5A31D();
			return true;
		case 41780:
			At_5A334();
			return true;
		case 41784:
			At_5A338();
			return true;
		case 41787:
			EnemyInitRoutinesThunderbird_5A33B();
			return true;
		case 41817:
			EnemyRoutines1Thunderbird_5A359();
			return true;
		case 42098:
			EnemyRoutines2DarkLinkBattleTrigger_5A472();
			return true;
		case 42180:
			At_5A4C4();
			return true;
		case 42217:
			At_5A4E9();
			return true;
		case 42273:
			EnemyRoutines1HiddenRedJar_5A521();
			return true;
		case 42512:
			At_5A610();
			return true;
		case 42656:
			ResetMemory();
			return true;
		case 42713:
			At_5A6D9();
			return true;
		case 42725:
			At_5A6E5();
			return true;
		case 42736:
			At_5A6F0();
			return true;
		case 42767:
			At_5A70F();
			return true;
		case 42798:
			At_5A72E();
			return true;
		case 42807:
			At_5A737();
			return true;
		case 42901:
			At_5A795();
			return true;
		case 42923:
			At_5A7AB();
			return true;
		case 42944:
			At_5A7C0();
			return true;
		case 43201:
			At_5A8C1();
			return true;
		case 43215:
			AnimationOfStarsInTheSky_5A8CF();
			return true;
		case 43288:
			AnimationOfGlintsInWater_5A918();
			return true;
		case 43885:
			At_5AB6D();
			return true;
		case 44005:
			At_5ABE5();
			return true;
		case 44009:
			At_5ABE9();
			return true;
		case 44023:
			CodeABF7_5ABF7();
			return true;
		case 44038:
			At_5AC06();
			return true;
		case 44039:
			At_5AC07();
			return true;
		case 44081:
			At_5AC31();
			return true;
		case 44147:
			At_5AC73();
			return true;
		case 44200:
			At_5ACA8();
			return true;
		case 44282:
			At_5ACFA();
			return true;
		case 44382:
			At_5AD5E();
			return true;
		case 44412:
			CodeAD7C_5AD7C();
			return true;
		case 44512:
			CodeADE0_5ADE0();
			return true;
		case 44564:
			At_5AE14();
			return true;
		case 44565:
			At_5AE15();
			return true;
		case 44629:
			At_5AE55();
			return true;
		case 44737:
			At_5AEC1();
			return true;
		case 44782:
			At_5AEEE();
			return true;
		case 44802:
			At_5AF02();
			return true;
		case 44815:
			At_5AF0F();
			return true;
		case 44819:
			At_5AF13();
			return true;
		case 44825:
			At_5AF19();
			return true;
		case 44831:
			At_5AF1F();
			return true;
		case 44843:
			At_5AF2B();
			return true;
		case 44852:
			At_5AF34();
			return true;
		case 45613:
			At_5B22D();
			return true;
		case 45634:
			At_5B242();
			return true;
		case 45646:
			At_5B24E();
			return true;
		case 45665:
			LoadSavedGamesData_5B261();
			return true;
		case 46031:
			At_5B3CF();
			return true;
		case 46047:
			At_5B3DF();
			return true;
		case 46068:
			At_5B3F4();
			return true;
		case 46074:
			At_5B3FA();
			return true;
		case 46090:
			At_5B40A();
			return true;
		case 46098:
			At_5B412();
			return true;
		case 46109:
			At073BPlusEqual1AndRTS_5B41D();
			return true;
		case 46117:
			At_5B425();
			return true;
		case 46338:
			At_5B502();
			return true;
		case 46377:
			DisplaySavedGamesNames_5B529();
			return true;
		case 46452:
			At_5B574();
			return true;
		case 46486:
			At_5B596();
			return true;
		case 46517:
			At_5B5B5();
			return true;
		case 46552:
			RelatedToAttackMagicLifeLevelsAndConvertNumbersT_5B5D8();
			return true;
		case 46570:
			At_5B5EA();
			return true;
		case 46595:
			LoadNumberOfSaves_5B603();
			return true;
		case 46627:
			At_5B623();
			return true;
		case 46652:
			At_5B63C();
			return true;
		case 46691:
			At_5B663();
			return true;
		case 46711:
			At_5B677();
			return true;
		case 46712:
			At_5B678();
			return true;
		case 47314:
			At_5B8D2();
			return true;
		case 47377:
			At_5B911();
			return true;
		case 47456:
			At_5B960();
			return true;
		case 47562:
			SaveFile();
			return true;
		case 47635:
			At_5BA13();
			return true;
		case 47640:
			At_5BA18();
			return true;
		case 47680:
			At_5BA40();
			return true;
		case 47724:
			At_5BA6C();
			return true;
		case 47727:
			At_5BA6F();
			return true;
		case 47800:
			At_5BAB8();
			return true;
		default:
			return false;
		}
	}

	private void Bank6Code0_68000()
	{
		A = byte.MaxValue;
		Write(16407, A);
		A = 15;
		_n = (_z = A);
		Write(16405, A);
		From(32780);
		At_6821B();
		if (_to == 32780)
		{
			From(32783);
			At_6826A();
			if (_to == 32783)
			{
				A = 0;
				_n = (_z = A);
				R[235] = A;
				R[234] = A;
				Back();
			}
		}
	}

	private void Bank6Code1_6810F()
	{
		Write(16384, X);
		Write(16385, Y);
		Back();
	}

	private void At_68116()
	{
		Write(16388, X);
		Write(16389, Y);
		Back();
	}

	private void At_68120()
	{
		X = 0;
		_n = (_z = X);
		At_68122();
	}

	private void At_68122()
	{
		Y = A;
		A = Read(32912 + Y);
		_n = (_z = A);
		if (A == 0)
		{
			At_68143();
			return;
		}
		Write(16386 + X, A);
		C = X >= 0;
		_n = (_z = X);
		if (X != 0)
		{
			At_68134();
		}
		else
		{
			At_6812F();
		}
	}

	private void At_6812F()
	{
		R[2036] = A;
		if (_z != 0)
		{
			At_6813B();
		}
		else
		{
			At_68134();
		}
	}

	private void At_68134()
	{
		C = X >= 4;
		_n = (_z = (byte)(X - 4));
		if (X != 4)
		{
			At_6813B();
			return;
		}
		R[2035] = A;
		At_6813B();
	}

	private void At_6813B()
	{
		A = Read(32911 + Y);
		A |= 8;
		_n = (_z = A);
		At_68140();
	}

	private void At_68140()
	{
		Write(16387 + X, A);
		At_68143();
	}

	private void At_68143()
	{
		Back();
	}

	private void At_68147()
	{
		X = 4;
		_n = (_z = X);
		At_68149();
	}

	private void At_68149()
	{
		if (_z != 0)
		{
			At_68122();
		}
		else
		{
			At_6814B();
		}
	}

	private void At_6814B()
	{
		X = 8;
		_n = (_z = X);
		if (X != 0)
		{
			At_68122();
		}
		else
		{
			At_6814F();
		}
	}

	private void At_6814F()
	{
		A &= 15;
		C = false;
		Add(R[2037]);
		Y = A;
		A = Read(32900 + Y);
		_n = (_z = A);
		Back();
	}

	private void At_6815A()
	{
		A = R[230];
		_n = (_z = A);
		if (A != 0)
		{
			At_68160();
		}
		else
		{
			At_6815E();
		}
	}

	private void At_6815E()
	{
		A = R[237];
		_n = (_z = A);
		At_68160();
	}

	private void At_68160()
	{
		X = 0;
		Y = R[2036];
		_n = (_z = Y);
		if (Y != 0)
		{
			At_68172();
		}
		else
		{
			At_68167();
		}
	}

	private void At_68167()
	{
		A = R[230];
		_n = (_z = A);
		if (A != 0)
		{
			At_6816D();
		}
		else
		{
			At_6816B();
		}
	}

	private void At_6816B()
	{
		A = R[236];
		_n = (_z = A);
		At_6816D();
	}

	private void At_6816D()
	{
		X = 4;
		Y = R[2035];
		_n = (_z = Y);
		At_68172();
	}

	private void At_68172()
	{
		R[2034] = Y;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		if (!C)
		{
			A = 254;
			C = false;
			Add(R[2034]);
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_00ce;
			}
		}
		A = 2;
		C = false;
		Add(R[2034]);
		_n = (_z = A);
		goto IL_00ce;
		IL_00ce:
		Write(16386 + X, A);
		Back();
	}

	private void At_6818C()
	{
		R[233] = Y;
		R[230] = A;
		A = 0;
		_n = (_z = A);
		R[2043] = A;
		R[2042] = A;
		R[2041] = A;
		Back();
	}

	private void At_681A3()
	{
		Y = 127;
		_n = (_z = Y);
		From(33191);
		Bank6Code1_6810F();
		if (_to != 33191)
		{
			return;
		}
		From(33194);
		At_68116();
		if (_to == 33194)
		{
			A = 86;
			_n = (_z = A);
			if (A != 0)
			{
				At_681BF();
			}
			else
			{
				At_681AF();
			}
		}
	}

	private void At_681AF()
	{
		A = R[230];
		_n = (_z = A);
		At_681B1();
	}

	private void At_681B1()
	{
		C = A >= 8;
		if (A == 8)
		{
			A = 94;
			_n = (_z = A);
			if (A != 0)
			{
				At_681BF();
				return;
			}
		}
		C = A >= 4;
		_n = (_z = (byte)(A - 4));
		if (A != 4)
		{
			At_681C6();
			return;
		}
		A = 100;
		_n = (_z = A);
		At_681BF();
	}

	private void At_681BF()
	{
		From(33217);
		At_68120();
		if (_to == 33217)
		{
			A = Y;
			_n = (_z = A);
			From(33221);
			At_68147();
			if (_to == 33221)
			{
				At_681C6();
			}
		}
	}

	private void At_681C6()
	{
		At_681FE();
	}

	private void At_681FE()
	{
		From(33280);
		At_6815A();
		if (_to == 33280)
		{
			From(33283);
			At_68167();
			if (_to == 33283)
			{
				At_68204();
			}
		}
	}

	private void At_68204()
	{
		R[230]--;
		_n = (_z = R[230]);
		if (R[230] == 0)
		{
			A = 0;
			R[233] = A;
			A = 16;
			_n = (_z = A);
			Write(16384, A);
			Write(16388, A);
		}
		Back();
	}

	private void At_6821B()
	{
		Y = R[235];
		A = R[233];
		C = (R[235] & 1) != 0;
		R[235] = (byte)(R[235] >> 1);
		if (C)
		{
			A = 12;
			_n = (_z = A);
			From(33184);
			At_6818C();
			if (_to == 33184)
			{
				X = 136;
				_n = (_z = X);
				At_681A3();
			}
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			At_681AF();
			return;
		}
		C = (R[235] & 1) != 0;
		R[235] = (byte)(R[235] >> 1);
		if (C)
		{
			A = 6;
			_n = (_z = A);
			From(33229);
			At_6818C();
			if (_to != 33229)
			{
				return;
			}
			X = 159;
			Y = 127;
			A = 113;
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_0149;
			}
		}
		else
		{
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			if (C)
			{
				At_681FE();
				return;
			}
			C = (R[235] & 1) != 0;
			R[235] = (byte)(R[235] >> 1);
			if (!C)
			{
				C = (A & 1) != 0;
				A >>= 1;
				_n = (_z = A);
				if (C)
				{
					At_681FE();
					return;
				}
				C = (R[235] & 1) != 0;
				R[235] = (byte)(R[235] >> 1);
				if (!C)
				{
					C = (A & 1) != 0;
					A >>= 1;
					_n = (_z = A);
					if (!C)
					{
						Back();
						return;
					}
				}
				else
				{
					A = 31;
					_n = (_z = A);
					From(33344);
					At_6818C();
					if (_to != 33344)
					{
						return;
					}
					A = 138;
					Write(16385, A);
					Write(16389, A);
				}
				A = R[230];
				A >>= 1;
				Y = A;
				A = Read(32884 + Y);
				Write(16384, A);
				Write(16388, A);
				Write(16386, A);
				C = true;
				Sub(4);
				Write(16390, A);
				A = 8;
				_n = (_z = A);
				Write(16387, A);
				Write(16391, A);
				At_68204();
				return;
			}
		}
		A = 6;
		_n = (_z = A);
		From(33242);
		At_6818C();
		if (_to != 33242)
		{
			return;
		}
		X = 159;
		Y = 127;
		A = 169;
		_n = (_z = A);
		goto IL_0149;
		IL_0149:
		From(33251);
		Bank6Code1_6810F();
		if (_to == 33251)
		{
			From(33254);
			At_68116();
			if (_to == 33254)
			{
				Write(16386, A);
				R[2036] = A;
				C = true;
				Sub(2);
				Write(16390, A);
				R[2035] = A;
				A = 8;
				_n = (_z = A);
				Write(16387, A);
				Write(16391, A);
				At_681FE();
			}
		}
	}

	private void At_6826A()
	{
		A = R[234];
		A &= 1;
		if (A == 0)
		{
			A = R[234];
			_n = (_z = A);
			if (A != 0)
			{
				At_682CF();
				return;
			}
			A = R[232];
			_n = (_z = A);
			if (A == 0)
			{
				At_682AC();
			}
			else
			{
				At_68347();
			}
		}
		else
		{
			X = 32;
			_n = (_z = X);
			R[2026] = X;
			R[2025] = X;
			At_682CF();
		}
	}

	private void At_68293()
	{
		X = 0;
		R[2043] = X;
		R[2042] = X;
		R[2041] = X;
		Write(16392, X);
		X = 16;
		_n = (_z = X);
		Write(16396, X);
		Write(16384, X);
		Write(16388, X);
		At_682AC();
	}

	private void At_682AC()
	{
		Back();
	}

	private void At_682CF()
	{
		Round_682CF(0);
	}

	private void At_682EF()
	{
		Round_682CF(1);
	}

	private void At_68344()
	{
		Round_682CF(2);
	}

	private void At_68347()
	{
		Round_682CF(3);
	}

	private void At_68368()
	{
		Round_682CF(4);
	}

	private void At_6837A()
	{
		Round_682CF(5);
	}

	private void At_6837C()
	{
		Round_682CF(6);
	}

	private void At_6837F()
	{
		Round_682CF(7);
	}

	private void Round_682CF(int at)
	{
		switch (at)
		{
		case 0:
			R[232] = A;
			From(33491);
			At_68293();
			if (_to != 33491)
			{
				break;
			}
			X = A;
			A &= 1;
			if (A != 0)
			{
				Y = 1;
				if (Y != 0)
				{
					goto IL_020f;
				}
			}
			Y = 0;
			goto IL_020f;
		case 1:
		case 2:
			while (true)
			{
				Y = R[2040];
				A = Read(34009 + Y);
				C = false;
				Add(R[2039]);
				R[2039]++;
				Y = A;
				A = Read(34010 + Y);
				Y = A;
				if (Y == 0)
				{
					break;
				}
				A = Read(34010 + Y);
				R[2037] = A;
				A = Read(34011 + Y);
				R[224] = A;
				A = Read(34012 + Y);
				R[225] = A;
				A = Read(34013 + Y);
				R[228] = A;
				A = Read(34014 + Y);
				R[227] = A;
				A = Read(34015 + Y);
				R[229] = A;
				R[2038] = A;
				A = Read(34016 + Y);
				R[2033] = A;
				A = Read(34017 + Y);
				R[2032] = A;
				A = 0;
				R[226] = A;
				R[2042] = A;
				A = 1;
				_z = A;
				R[236] = A;
				R[237] = A;
				R[238] = A;
				R[239] = A;
				if (_z == 0)
				{
					continue;
				}
				goto case 3;
			}
			A = R[232];
			A &= 31;
			if (A == 0)
			{
				X = 0;
				_n = (_z = X);
				R[232] = X;
				At_68293();
				break;
			}
			C = A >= 1;
			if (A == 1)
			{
				A = 2;
				_n = (_z = A);
				if (A != 0)
				{
					goto case 0;
				}
			}
			C = A >= 2;
			if (A == 2)
			{
				A = 4;
				_n = (_z = A);
				if (A != 0)
				{
					goto case 0;
				}
			}
			C = A >= 4;
			if (A == 4)
			{
				A = 8;
				_n = (_z = A);
				if (A != 0)
				{
					goto case 0;
				}
			}
			C = A >= 8;
			if (A == 8)
			{
				A = 16;
				_n = (_z = A);
				if (A != 0)
				{
					goto case 0;
				}
			}
			A = 2;
			_n = (_z = A);
			goto case 0;
		case 3:
			A = R[2030];
			if (A != 0)
			{
				A = R[233];
				if (A == 0)
				{
					R[2029]++;
					A = R[2029];
					C = A >= 8;
					if (A == 8)
					{
						A = R[2028];
						_n = (_z = A);
						From(33631);
						At_68120();
						if (_to != 33631)
						{
							break;
						}
						if (_z != 0)
						{
							A = R[232];
							A &= 1;
							if (A != 0)
							{
								goto case 4;
							}
							goto case 5;
						}
					}
				}
			}
			goto case 7;
		case 4:
			A = R[2026];
			C = A >= 95;
			if (A < 95)
			{
				R[2025]++;
				R[2025]++;
				A = R[2025];
				if (A != 0)
				{
					goto case 6;
				}
			}
			goto case 5;
		case 5:
			A = 95;
			goto case 6;
		case 6:
			R[2042] = A;
			goto case 7;
		case 7:
			{
				R[236]--;
				_n = (_z = R[236]);
				if (R[236] != 0)
				{
					At_683CF();
					break;
				}
				A = 0;
				_n = (_z = A);
				R[2029] = A;
				if (_z != 0)
				{
					goto IL_071b;
				}
				goto IL_074c;
			}
			IL_074c:
			Y = R[226];
			R[226]++;
			A = Read(Word(224) + Y);
			_n = (_z = A);
			if (A == 0)
			{
				goto case 1;
			}
			if (A < 128)
			{
				C = A >= 2;
				_n = (_z = (byte)(A - 2));
				if (A == 2)
				{
					At_683A1();
					break;
				}
				C = false;
				Add(4);
				_n = (_z = A);
				At_683A1();
				break;
			}
			goto IL_071b;
			IL_020f:
			R[2030] = Y;
			Y = 0;
			R[2039] = Y;
			A = X;
			do
			{
				Y++;
				C = (A & 1) != 0;
				A >>= 1;
			}
			while (!C);
			R[2040] = Y;
			goto case 1;
			IL_071b:
			From(33676);
			At_6814F();
			if (_to != 33676)
			{
				break;
			}
			R[2047] = A;
			goto IL_074c;
		}
	}

	private void At_683A1()
	{
		R[2028] = A;
		Y = R[233];
		_n = (_z = Y);
		if (Y == 0)
		{
			From(33706);
			At_68147();
			if (_to != 33706)
			{
				return;
			}
			if (_z != 0)
			{
				A = R[232];
				A &= 1;
				if (A != 0)
				{
					A = R[2026];
					C = A >= 95;
					if (A < 95)
					{
						R[2026]++;
						R[2026]++;
						A = R[2026];
						if (A != 0)
						{
							goto IL_0114;
						}
					}
				}
				A = 95;
				goto IL_0114;
			}
		}
		goto IL_0126;
		IL_0126:
		A = R[2047];
		_n = (_z = A);
		R[236] = A;
		At_683CF();
		return;
		IL_0114:
		R[2043] = A;
		goto IL_0126;
	}

	private void At_683CF()
	{
		A = R[233];
		if (A == 0)
		{
			A = R[232];
			A &= 1;
			_n = (_z = A);
			if (A == 0)
			{
				From(33755);
				At_6816B();
				if (_to != 33755)
				{
					return;
				}
			}
			A = R[2043];
			if (A != 0)
			{
				A >>= 1;
				A >>= 1;
				R[2043]--;
			}
			C = false;
			Add(R[2033]);
			Y = A;
			A = Read(32791 + Y);
			X = A;
			Y = 127;
			_n = (_z = Y);
			From(33779);
			At_68116();
			if (_to != 33779)
			{
				return;
			}
			A = R[2030];
			if (A != 0)
			{
				A = R[233];
				if (A == 0)
				{
					A = R[2042];
					if (A != 0)
					{
						A >>= 1;
						A >>= 1;
						R[2042]--;
					}
					goto IL_043c;
				}
			}
		}
		A = R[227];
		if (A != 0)
		{
			R[237]--;
			_n = (_z = R[237]);
			if (R[237] == 0)
			{
				if (R[237] != 0)
				{
					goto IL_0244;
				}
				goto IL_0275;
			}
			goto IL_039d;
		}
		goto IL_04c1;
		IL_0859:
		Y = R[2027];
		if (Y == 0)
		{
			Y = A;
			A = Read(32861 + Y);
			Write(16396, A);
			A = Read(32862 + Y);
			Write(16398, A);
			A = Read(32863 + Y);
			Write(16399, A);
		}
		A = R[2044];
		_n = (_z = A);
		R[239] = A;
		goto IL_0936;
		IL_06b3:
		A = R[238];
		C = A >= 4;
		if (A == 4)
		{
			goto IL_06e0;
		}
		goto IL_06f8;
		IL_055f:
		Y = R[228];
		R[228]++;
		A = Read(Word(224) + Y);
		_n = (_z = A);
		if (A >= 128)
		{
			goto IL_052e;
		}
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A != 2)
		{
			C = false;
			Add(4);
			_n = (_z = A);
		}
		From(33916);
		At_6814B();
		if (_to != 33916)
		{
			return;
		}
		if (_z == 0)
		{
			A = 0;
			_z = A;
			Write(16392, A);
			if (_z == 0)
			{
				goto IL_068f;
			}
		}
		A = 129;
		Write(16392, A);
		goto IL_068f;
		IL_039d:
		A = R[233];
		_n = (_z = A);
		if (A == 0)
		{
			From(33858);
			At_6815E();
			if (_to != 33858)
			{
				return;
			}
			A = R[2041];
			if (A != 0)
			{
				A >>= 1;
				A >>= 1;
				R[2041]--;
			}
			goto IL_043c;
		}
		goto IL_04c1;
		IL_052e:
		From(33895);
		At_6814F();
		if (_to != 33895)
		{
			return;
		}
		R[2045] = A;
		goto IL_055f;
		IL_06e0:
		A = 0;
		Write(16392, A);
		goto IL_06f8;
		IL_07ab:
		while (true)
		{
			Y = R[229];
			R[229]++;
			A = Read(Word(224) + Y);
			_n = (_z = A);
			if (A >= 128)
			{
				break;
			}
			if (A == 0)
			{
				A = R[2038];
				_z = A;
				R[229] = A;
				if (_z != 0)
				{
					continue;
				}
			}
			goto IL_0859;
		}
		goto IL_077a;
		IL_0936:
		Back();
		return;
		IL_077a:
		From(33959);
		At_6814F();
		if (_to != 33959)
		{
			return;
		}
		R[2044] = A;
		goto IL_07ab;
		IL_043c:
		C = false;
		Add(R[2032]);
		Y = A;
		A = Read(32791 + Y);
		X = A;
		Y = 127;
		_n = (_z = Y);
		From(33882);
		Bank6Code1_6810F();
		if (_to != 33882)
		{
			return;
		}
		goto IL_04c1;
		IL_0244:
		From(33814);
		At_6814F();
		if (_to != 33814)
		{
			return;
		}
		R[2046] = A;
		goto IL_0275;
		IL_06f8:
		A = R[229];
		_n = (_z = A);
		if (A != 0)
		{
			R[239]--;
			_n = (_z = R[239]);
			if (R[239] == 0)
			{
				goto IL_07ab;
			}
			if (R[239] == 0)
			{
				goto IL_077a;
			}
		}
		goto IL_0936;
		IL_0275:
		Y = R[227];
		R[227]++;
		A = Read(Word(224) + Y);
		_n = (_z = A);
		if (A >= 128)
		{
			goto IL_0244;
		}
		C = A >= 2;
		if (A != 2)
		{
			C = false;
			Add(4);
		}
		Y = R[233];
		_n = (_z = Y);
		if (Y == 0)
		{
			From(33839);
			At_68120();
			if (_to != 33839)
			{
				return;
			}
			if (_z != 0)
			{
				A = 95;
				R[2041] = A;
			}
		}
		A = R[2046];
		R[237] = A;
		goto IL_039d;
		IL_04c1:
		Y = R[228];
		if (Y != 0)
		{
			R[238]--;
			_n = (_z = R[238]);
			if (R[238] == 0)
			{
				goto IL_055f;
			}
			if (R[238] == 0)
			{
				goto IL_052e;
			}
			goto IL_06b3;
		}
		goto IL_06e0;
		IL_068f:
		A = R[2045];
		R[238] = A;
		goto IL_06b3;
	}

	private void Bank6Code2_69000()
	{
		A = R[234];
		if (A != 0)
		{
			A = 0;
			_n = (_z = A);
			Write(16405, A);
			if (_z == 0)
			{
				goto IL_01c5;
			}
		}
		A = byte.MaxValue;
		_n = (_z = A);
		Write(16407, A);
		From(36882);
		Bank6Code3_6920B();
		if (_to != 36882)
		{
			return;
		}
		From(36885);
		At_6990B();
		if (_to != 36885)
		{
			return;
		}
		From(36888);
		At_692F4();
		if (_to != 36888)
		{
			return;
		}
		From(36891);
		At_69408();
		if (_to != 36891)
		{
			return;
		}
		From(36894);
		At_695A7();
		if (_to != 36894)
		{
			return;
		}
		From(36897);
		At_69B18();
		if (_to != 36897)
		{
			return;
		}
		A = 0;
		_n = (_z = A);
		R[239] = A;
		R[238] = A;
		R[237] = A;
		R[236] = A;
		R[235] = A;
		R[233] = A;
		goto IL_01c5;
		IL_01c5:
		Back();
	}

	private void At_69031()
	{
		Write(16384, X);
		Write(16385, Y);
		Back();
	}

	private void At_69038()
	{
		Write(16388, X);
		Write(16389, Y);
		Back();
	}

	private void At_6903F()
	{
		From(36929);
		At_69031();
		if (_to == 36929)
		{
			At_69042();
		}
	}

	private void At_69042()
	{
		X = 0;
		_n = (_z = X);
		At_69044();
	}

	private void At_69044()
	{
		Y = A;
		A = Read(37264 + Y);
		_n = (_z = A);
		if (A != 0)
		{
			Write(16386 + X, A);
			C = X >= 0;
			_z = X;
			if (X == 0)
			{
				R[230] = A;
				if (_z != 0)
				{
					goto IL_00ca;
				}
			}
			C = X >= 4;
			if (X == 4)
			{
				R[231] = A;
			}
			goto IL_00ca;
		}
		goto IL_011e;
		IL_011e:
		Back();
		return;
		IL_00ca:
		A = Read(37263 + Y);
		A |= 8;
		_n = (_z = A);
		Write(16387 + X, A);
		goto IL_011e;
	}

	private void At_69064()
	{
		From(36966);
		At_69038();
		if (_to == 36966)
		{
			At_69067();
		}
	}

	private void At_69067()
	{
		X = 4;
		_n = (_z = X);
		if (X != 0)
		{
			At_69044();
		}
		else
		{
			At_6906B();
		}
	}

	private void At_6906B()
	{
		X = 8;
		_n = (_z = X);
		if (X != 0)
		{
			At_69044();
		}
		else
		{
			At_6906F();
		}
	}

	private void At_6906F()
	{
		X = A;
		_c = (A & 1) != 0;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		C = _c;
		A = X;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		A &= 7;
		C = false;
		Add(R[229]);
		Y = A;
		A = Read(37197 + Y);
		_n = (_z = A);
		Back();
	}

	private void At_6907F()
	{
		A = R[2035];
		_n = (_z = A);
		if (A != 0)
		{
			At_6908C();
			return;
		}
		A = R[2041];
		_n = (_z = A);
		if (A != 0)
		{
			At_6908C();
		}
		else
		{
			At_69089();
		}
	}

	private void At_69089()
	{
		A = R[2022];
		_n = (_z = A);
		At_6908C();
	}

	private void At_6908C()
	{
		X = 0;
		Y = R[230];
		_n = (_z = Y);
		if (Y != 0)
		{
			At_6909E();
			return;
		}
		A = R[2039];
		_n = (_z = A);
		if (A != 0)
		{
			At_6909A();
		}
		else
		{
			At_69097();
		}
	}

	private void At_69097()
	{
		A = R[2023];
		_n = (_z = A);
		At_6909A();
	}

	private void At_6909A()
	{
		X = 4;
		Y = R[231];
		_n = (_z = Y);
		At_6909E();
	}

	private void At_6909E()
	{
		R[232] = Y;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		if (!C)
		{
			A = 254;
			C = false;
			Add(R[232]);
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_00ce;
			}
		}
		A = 2;
		C = false;
		Add(R[232]);
		_n = (_z = A);
		goto IL_00ce;
		IL_00ce:
		Write(16386 + X, A);
		Back();
	}

	private void At_690B5()
	{
		A = 0;
		_n = (_z = A);
		R[2047] = A;
		R[2045] = A;
		R[2017] = A;
		R[2016] = A;
		R[2015] = A;
		From(37064);
		At_69B3B();
		if (_to == 37064)
		{
			Back();
		}
	}

	private void At_690CB()
	{
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		At_690CC();
	}

	private void At_690CC()
	{
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		At_690CD();
	}

	private void At_690CD()
	{
		A >>= 1;
		A >>= 1;
		A >>= 1;
		_z = A;
		R[2014] = A;
		if (_z == 0)
		{
			R[2014]++;
		}
		A = R[2012];
		if (A != 0)
		{
			A = Y;
			C = false;
			Add(R[2014]);
			_n = (_z = A);
			Back();
		}
		else
		{
			A = Y;
			C = true;
			Sub(R[2014]);
			_n = (_z = A);
			Back();
		}
	}

	private void Bank6Code3_6920B()
	{
		Y = R[233];
		A = R[2042];
		C = (R[233] & 1) != 0;
		R[233] = (byte)(R[233] >> 1);
		if (!C)
		{
			C = (R[233] & 1) != 0;
			R[233] = (byte)(R[233] >> 1);
			if (!C)
			{
				C = (A & 1) != 0;
				A >>= 1;
				if (!C)
				{
					C = (A & 1) != 0;
					A >>= 1;
					if (!C)
					{
						goto IL_03e3;
					}
				}
				goto IL_02a2;
			}
		}
		else
		{
			X = 192;
			A = 4;
			_z = A;
			R[2042] = Y;
			R[2030] = X;
			R[2029] = A;
			if (_z != 0)
			{
				goto IL_01e2;
			}
		}
		R[2042] = Y;
		X = 192;
		R[2030] = X;
		X = 3;
		R[2010] = X;
		A = 8;
		if (A == 0)
		{
			goto IL_01af;
		}
		goto IL_01b6;
		IL_03ca:
		A = 0;
		R[2042] = A;
		goto IL_03e3;
		IL_03e3:
		A = 15;
		_n = (_z = A);
		Write(16405, A);
		Back();
		return;
		IL_01e2:
		A = Y;
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(37243 + Y);
		Write(16402, A);
		A = Read(37244 + Y);
		Write(16403, A);
		A = 15;
		Write(16400, A);
		A = 15;
		Write(16405, A);
		goto IL_02a2;
		IL_01af:
		A = 5;
		goto IL_01b6;
		IL_01b6:
		R[2029] = A;
		A = 24;
		R[2028] = A;
		goto IL_01e2;
		IL_02a2:
		R[2030]--;
		_z = R[2030];
		if (_z == 0)
		{
			goto IL_03ca;
		}
		A = R[2042];
		C = A >= 1;
		if (A != 1)
		{
			R[2028]--;
			_z = R[2028];
			if (_z == 0)
			{
				R[2010]++;
				Y = R[2010];
				C = Y >= 8;
				if (Y < 8)
				{
					goto IL_01af;
				}
			}
		}
		A = R[2029];
		if (A != 0)
		{
			R[2029]--;
			_z = R[2029];
			if (_z != 0)
			{
				if (_z != 0)
				{
					A = 31;
					_n = (_z = A);
					Write(16405, A);
					Back();
					return;
				}
				goto IL_03ca;
			}
		}
		goto IL_03e3;
	}

	private void At_692F4()
	{
		Y = R[239];
		A = R[2047];
		C = (R[239] & 1) != 0;
		R[239] = (byte)(R[239] >> 1);
		if (C)
		{
			X = 0;
			R[236] = X;
			R[2044] = X;
			R[2017] = X;
			R[2042] = X;
			R[2016] = X;
			R[2015] = X;
			X = 16;
			Write(16384, X);
			Write(16396, X);
			X = 15;
			_z = X;
			Write(16405, X);
			if (_z == 0)
			{
				goto IL_00d2;
			}
		}
		X = R[2015];
		if (X != 0)
		{
			X = 0;
			_n = (_z = X);
			R[2047] = X;
			Back();
			return;
		}
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			goto IL_0150;
		}
		C = (R[239] & 1) != 0;
		R[239] = (byte)(R[239] >> 1);
		if (C)
		{
			goto IL_00d2;
		}
		C = (R[239] & 1) != 0;
		R[239] = (byte)(R[239] >> 1);
		if (C)
		{
			goto IL_059e;
		}
		C = (A & 1) != 0;
		A >>= 1;
		if (!C)
		{
			C = (R[239] & 1) != 0;
			R[239] = (byte)(R[239] >> 1);
			if (C)
			{
				goto IL_059e;
			}
			C = (A & 1) != 0;
			A >>= 1;
			if (!C)
			{
				C = (A & 1) != 0;
				A >>= 1;
				if (!C)
				{
					C = (R[239] & 1) != 0;
					R[239] = (byte)(R[239] >> 1);
					if (!C)
					{
						C = (A & 1) != 0;
						A >>= 1;
						if (!C)
						{
							C = (R[239] & 1) != 0;
							R[239] = (byte)(R[239] >> 1);
							if (!C)
							{
								C = (A & 1) != 0;
								A >>= 1;
								if (!C)
								{
									C = (R[239] & 1) != 0;
									R[239] = (byte)(R[239] >> 1);
									_n = (_z = R[239]);
									if (!C)
									{
										Back();
										return;
									}
									R[2047] = Y;
									A = 48;
									R[2041] = A;
									X = 150;
									Y = 127;
									_n = (_z = Y);
									From(37820);
									At_69031();
									if (_to != 37820)
									{
										return;
									}
									X = 96;
									A = 112;
									_n = (_z = A);
									if (A == 0)
									{
										At_693C3();
										return;
									}
									goto IL_0876;
								}
								goto IL_0898;
							}
							A = 12;
							R[2041] = A;
							R[2047] = Y;
							X = 26;
							Y = 127;
							_n = (_z = Y);
							From(37768);
							At_69031();
							if (_to != 37768)
							{
								return;
							}
						}
						A = R[2041];
						C = A >= 6;
						if (A >= 6)
						{
							X = byte.MaxValue;
							if (X != 0)
							{
								goto IL_086e;
							}
						}
						X = 0;
						goto IL_086e;
					}
					R[2047] = Y;
					A = 2;
					R[2041] = A;
				}
				X = 156;
				Y = 130;
				_n = (_z = Y);
				From(37612);
				At_69031();
				if (_to != 37612)
				{
					return;
				}
				X = 144;
				A = 8;
				goto IL_0876;
			}
		}
		goto IL_061f;
		IL_059e:
		R[2047] = Y;
		A = R[2047];
		A &= 8;
		if (A == 0)
		{
			A = 20;
			if (A != 0)
			{
				goto IL_05f1;
			}
		}
		A = 59;
		goto IL_05f1;
		IL_0898:
		R[2041]--;
		_n = (_z = R[2041]);
		if (_z == 0)
		{
			A = 0;
			R[2047] = A;
			A = 144;
			_n = (_z = A);
			Write(16384, A);
		}
		Back();
		return;
		IL_0795:
		From(37750);
		At_69042();
		if (_to != 37750)
		{
			return;
		}
		goto IL_0898;
		IL_05f1:
		R[2041] = A;
		A = 138;
		Write(16385, A);
		goto IL_061f;
		IL_00d2:
		A = 24;
		R[2041] = A;
		R[2047] = Y;
		X = 149;
		Y = 227;
		A = 82;
		_n = (_z = A);
		From(37582);
		At_6903F();
		if (_to != 37582)
		{
			return;
		}
		goto IL_0150;
		IL_0150:
		A = R[2041];
		C = A >= 12;
		if (A == 12)
		{
			A = 78;
			_n = (_z = A);
			From(37594);
			At_69042();
			if (_to != 37594)
			{
				return;
			}
		}
		goto IL_0898;
		IL_086e:
		A = 13;
		goto IL_0876;
		IL_0876:
		Write(16386, X);
		Write(16387, A);
		goto IL_0898;
		IL_061f:
		A = R[2041];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Y = A;
		A = R[2047];
		A &= 8;
		if (A == 0)
		{
			A = Read(37112 + Y);
			Write(16384, A);
			A = Read(37118 + Y);
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_0795;
			}
		}
		A = Read(37124 + Y);
		Write(16384, A);
		A = Y;
		C = (A & 1) != 0;
		A >>= 1;
		if (C)
		{
			A = 84;
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_0795;
			}
		}
		A = 98;
		_n = (_z = A);
		goto IL_0795;
	}

	private void At_693C3()
	{
		R[2046] = Y;
		A = 0;
		R[2047] = A;
		R[2045] = A;
		R[2017] = A;
		R[2016] = A;
		R[2015] = A;
		R[2043] = A;
		A = 16;
		Write(16396, A);
		A = 0;
		_n = (_z = A);
		Write(16392, A);
		Back();
	}

	private void At_69408()
	{
		Y = R[238];
		A = R[2046];
		C = (R[238] & 1) != 0;
		R[238] = (byte)(R[238] >> 1);
		_n = (_z = R[238]);
		if (C)
		{
			R[2046] = Y;
			From(37866);
			At_690B5();
			if (_to != 37866)
			{
				return;
			}
			A = 121;
			R[2039] = A;
			X = 159;
			Y = 197;
			A = 88;
			_n = (_z = A);
			From(37880);
			At_69064();
			if (_to != 37880)
			{
				return;
			}
		}
		else
		{
			C = (A & 1) != 0;
			A >>= 1;
			if (!C)
			{
				C = (R[238] & 1) != 0;
				R[238] = (byte)(R[238] >> 1);
				_n = (_z = R[238]);
				if (!C)
				{
					C = (A & 1) != 0;
					A >>= 1;
					if (!C)
					{
						C = (R[238] & 1) != 0;
						R[238] = (byte)(R[238] >> 1);
						_n = (_z = R[238]);
						if (!C)
						{
							C = (A & 1) != 0;
							A >>= 1;
							if (!C)
							{
								C = (R[238] & 1) != 0;
								R[238] = (byte)(R[238] >> 1);
								if (C)
								{
									R[2046] = Y;
									A = 12;
									R[2039] = A;
									X = 159;
									Y = 127;
									A = 34;
									_n = (_z = A);
									From(38141);
									At_69064();
									if (_to != 38141)
									{
										return;
									}
								}
								else
								{
									C = (A & 1) != 0;
									A >>= 1;
									if (!C)
									{
										C = (R[238] & 1) != 0;
										R[238] = (byte)(R[238] >> 1);
										if (!C)
										{
											C = (A & 1) != 0;
											A >>= 1;
											if (!C)
											{
												C = (R[238] & 1) != 0;
												R[238] = (byte)(R[238] >> 1);
												if (C)
												{
													A = 3;
													R[2046] = Y;
													R[2039] = A;
													R[2038]++;
													A = R[2038];
													C = (A & 1) != 0;
													A >>= 1;
													if (!C)
													{
														A = 4;
														if (A != 0)
														{
															goto IL_0d59;
														}
													}
													A = 16;
													goto IL_0d59;
												}
												C = (A & 1) != 0;
												A >>= 1;
												_n = (_z = A);
												if (!C)
												{
													Back();
													return;
												}
											}
										}
										else
										{
											R[2046] = Y;
											A = 16;
											R[2039] = A;
											X = 130;
											Y = 207;
											A = 60;
											_n = (_z = A);
											From(38203);
											At_69064();
											if (_to != 38203)
											{
												return;
											}
										}
										goto IL_0c3d;
									}
								}
								A = R[2039];
								C = A >= 8;
								if (A == 8)
								{
									A = 40;
									_n = (_z = A);
									if (A != 0)
									{
										goto IL_0a49;
									}
								}
								C = A >= 4;
								if (A == 4)
								{
									A = 50;
									_n = (_z = A);
									goto IL_0a49;
								}
								goto IL_0c3d;
							}
						}
						else
						{
							From(38034);
							At_693C3();
							if (_to != 38034)
							{
								return;
							}
							A = 16;
							Write(16384, A);
							A = 36;
							X = 160;
							R[2039] = A;
							R[2038] = X;
							X = 158;
							Y = 130;
							_n = (_z = Y);
							From(38056);
							At_69038();
							if (_to != 38056)
							{
								return;
							}
							A = 0;
							R[2012] = A;
						}
						A = R[2039];
						C = A >= 16;
						if (A == 16)
						{
							A = 0;
							R[2012] = A;
						}
						A = R[2038];
						Y = A;
						_n = (_z = Y);
						From(38080);
						At_690CD();
						if (_to == 38080)
						{
							R[2038] = A;
							_c = (A & 0x80) != 0;
							A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
							C = _c;
							_c = (A & 0x80) != 0;
							A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
							C = _c;
							Write(16390, A);
							A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
							A &= 3;
							A |= 8;
							Write(16391, A);
							A = R[2039];
							C = A >= 15;
							if (A < 15)
							{
								A |= 16;
								Write(16388, A);
							}
							R[2039]--;
							_n = (_z = R[2039]);
							if (_z == 0)
							{
								A = 0;
								R[2046] = A;
								A = 16;
								_n = (_z = A);
								Write(16388, A);
							}
							Back();
						}
						return;
					}
				}
				else
				{
					From(37933);
					At_693C3();
					if (_to != 37933)
					{
						return;
					}
					A = 80;
					X = 143;
					R[2039] = A;
					R[2038] = X;
					X = 94;
					Y = 129;
					_n = (_z = Y);
					From(37950);
					At_69031();
					if (_to != 37950)
					{
						return;
					}
					From(37953);
					At_69038();
					if (_to != 37953)
					{
						return;
					}
					A = 0;
					R[2012] = A;
				}
				A = R[2039];
				C = A >= 40;
				if (A == 40)
				{
					A = 1;
					R[2012] = A;
				}
				A = R[2038];
				Y = A;
				_n = (_z = Y);
				From(37977);
				At_690CC();
				if (_to != 37977)
				{
					return;
				}
				R[2038] = A;
				_c = (A & 0x80) != 0;
				A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
				C = _c;
				_c = (A & 0x80) != 0;
				A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
				C = _c;
				Write(16386, A);
				Write(16390, A);
				A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
				A &= 3;
				A |= 8;
				Write(16387, A);
				Write(16391, A);
				A = R[2039];
				C = A >= 15;
				if (A < 15)
				{
					A |= 144;
					Write(16384, A);
					Write(16388, A);
					A = R[2039];
					C = A >= 1;
					_n = (_z = (byte)(A - 1));
					if (A == 1)
					{
						From(38024);
						At_69B43();
						if (_to != 38024)
						{
							return;
						}
						A = 4;
						R[235] = A;
					}
				}
				goto IL_0c3d;
			}
		}
		A = R[2039];
		C = A >= 1;
		if (A == 1)
		{
			A = 34;
			_n = (_z = A);
			From(37892);
			At_69067();
			if (_to != 37892)
			{
				return;
			}
		}
		goto IL_0c3d;
		IL_0a49:
		From(38161);
		At_69067();
		if (_to != 38161)
		{
			return;
		}
		goto IL_0c3d;
		IL_0d59:
		X = 28;
		Y = 131;
		_n = (_z = Y);
		From(38249);
		At_69064();
		if (_to != 38249)
		{
			return;
		}
		if (_z == 0)
		{
			At_6956C();
			return;
		}
		goto IL_0c3d;
		IL_0c3d:
		R[2039]--;
		_n = (_z = R[2039]);
		if (_z == 0)
		{
			A = 0;
			R[2046] = A;
			A = 144;
			_n = (_z = A);
			Write(16388, A);
		}
		Back();
	}

	private void At_6956C()
	{
		A = 6;
		X = 24;
		R[2045] = Y;
		R[2037] = A;
		Write(16392, X);
		A = 10;
		_n = (_z = A);
		From(38269);
		At_6906B();
		if (_to == 38269)
		{
			X = 12;
			A = 26;
			Y = 8;
			_n = (_z = Y);
			From(38278);
			At_6959D();
			if (_to == 38278)
			{
				At_69587();
			}
		}
	}

	private void At_69587()
	{
		R[2037]--;
		_n = (_z = R[2037]);
		if (_z == 0)
		{
			A = 0;
			R[2045] = A;
			A = 16;
			_n = (_z = A);
			Write(16396, A);
		}
		Back();
	}

	private void At_6959D()
	{
		Write(16399, Y);
		Write(16398, X);
		Write(16396, A);
		Back();
	}

	private void At_695A7()
	{
		A = R[2016];
		if (A != 0)
		{
			A = 0;
			_n = (_z = A);
			R[2045] = A;
			Back();
			return;
		}
		Y = R[237];
		A = R[2045];
		R[237] = (byte)(R[237] >> 1);
		A >>= 1;
		C = (R[237] & 1) != 0;
		R[237] = (byte)(R[237] >> 1);
		_n = (_z = R[237]);
		if (C)
		{
			At_6956C();
			return;
		}
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			At_69587();
			return;
		}
		C = (R[237] & 1) != 0;
		R[237] = (byte)(R[237] >> 1);
		if (C)
		{
			goto IL_03ab;
		}
		C = (A & 1) != 0;
		A >>= 1;
		if (!C)
		{
			R[237] = (byte)(R[237] >> 1);
			A >>= 1;
			C = (R[237] & 1) != 0;
			R[237] = (byte)(R[237] >> 1);
			if (C)
			{
				goto IL_03ab;
			}
			C = (A & 1) != 0;
			A >>= 1;
			if (!C)
			{
				C = (R[237] & 1) != 0;
				R[237] = (byte)(R[237] >> 1);
				if (C)
				{
					goto IL_046e;
				}
				C = (A & 1) != 0;
				A >>= 1;
				if (!C)
				{
					C = (R[237] & 1) != 0;
					R[237] = (byte)(R[237] >> 1);
					if (C)
					{
						A = 29;
						X = 15;
						Y = 40;
						_n = (_z = Y);
						At_6959D();
						return;
					}
					A >>= 1;
					C = (A & 1) != 0;
					A >>= 1;
					if (!C)
					{
						C = (R[237] & 1) != 0;
						R[237] = (byte)(R[237] >> 1);
						_n = (_z = R[237]);
						if (!C)
						{
							Back();
							return;
						}
						goto IL_046e;
					}
				}
				goto IL_049a;
			}
		}
		goto IL_03d7;
		IL_03d7:
		A = R[2037];
		A >>= 1;
		Y = A;
		A = R[2045];
		A &= 16;
		if (A == 0)
		{
			A = Read(37164 + Y);
			if (A != 0)
			{
				goto IL_04c4;
			}
		}
		A = Read(37155 + Y);
		if (A == 0)
		{
			goto IL_046e;
		}
		goto IL_04c4;
		IL_0548:
		Write(16398, A);
		A = X;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A |= 16;
		Write(16396, A);
		A = 8;
		_n = (_z = A);
		Write(16399, A);
		At_69587();
		return;
		IL_046e:
		R[2045] = Y;
		A = 15;
		R[2037] = A;
		goto IL_049a;
		IL_049a:
		Y = R[2037];
		A = Read(37096 + Y);
		goto IL_04c4;
		IL_04c4:
		X = A;
		A = R[2045];
		A &= 32;
		if (A != 0)
		{
			A = X;
			A &= 15;
			C = true;
			Sub(2);
			if (A != 0)
			{
				goto IL_0548;
			}
		}
		A = X;
		A &= 15;
		goto IL_0548;
		IL_03ab:
		A = 16;
		R[2037] = A;
		R[2045] = Y;
		goto IL_03d7;
	}

	private void Bank6Code4_69794()
	{
		R[2044] = Y;
		R[2017] = Y;
		R[2035] = A;
		R[2034] = X;
		A = 192;
		R[2013] = A;
		A = R[2015];
		if (A != 0)
		{
			A = 16;
			Write(16384, A);
		}
		A = 1;
		R[2016] = A;
		A = 0;
		_n = (_z = A);
		R[2015] = A;
		Back();
	}

	private void At_697BA()
	{
		R[2044] = Y;
		R[2017] = Y;
		R[2035] = A;
		R[2034] = X;
		A = 192;
		R[2013] = A;
		A = R[2016];
		if (A != 0)
		{
			A = 16;
			Write(16396, A);
		}
		A = 1;
		R[2015] = A;
		A = 0;
		_n = (_z = A);
		R[2016] = A;
		Back();
	}

	private void At_697EC()
	{
		A = R[2035];
		Y = R[2034];
		T = Read(38458 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z != 0)
		{
			At_69805();
			return;
		}
		A = Read(38463 + Y);
		_n = (_z = A);
		From(38908);
		At_69042();
		if (_to == 38908)
		{
			A = R[2034];
			_n = (_z = A);
			if (A == 0)
			{
				At_69805();
				return;
			}
			R[2034]--;
			_n = (_z = R[2034]);
			At_69805();
		}
	}

	private void At_69805()
	{
		A = R[2035];
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Y = A;
		A = Read(38512 + Y);
		_n = (_z = A);
		Write(16384, A);
		From(38931);
		At_6907F();
		if (_to == 38931)
		{
			At_698E9();
		}
	}

	private void At_69828()
	{
		Y = R[2035];
		A = Read(38559 + Y);
		_n = (_z = A);
		Write(16396, A);
		At_698E9();
	}

	private void At_69847()
	{
		R[2031] = A;
		A = 0;
		R[2047] = A;
		R[2046] = A;
		R[2045] = A;
		R[2042] = A;
		A = 15;
		_n = (_z = A);
		Write(16405, A);
		From(39007);
		At_69B3B();
		if (_to == 39007)
		{
			At_69860();
		}
	}

	private void At_69860()
	{
		Y = R[2033];
		A = R[2032];
		if (A != 0)
		{
			A = Read(38694 + Y);
			if (A != 0)
			{
				goto IL_0064;
			}
		}
		A = Read(38710 + Y);
		goto IL_0064;
		IL_0294:
		A = R[2033];
		_n = (_z = A);
		if (A != 0)
		{
			R[2033]--;
			_n = (_z = R[2033]);
		}
		At_698E9();
		return;
		IL_01ad:
		R[2032] = X;
		Write(16385, A);
		A = R[2034];
		if (A != 0)
		{
			R[2034]--;
		}
		Y = R[2031];
		A = Read(38613 + Y);
		Write(16386, A);
		A = Read(38617 + Y);
		Write(16387, A);
		Y--;
		if (Y == 0)
		{
			Y = 4;
		}
		R[2031] = Y;
		goto IL_0294;
		IL_0064:
		Write(16384, A);
		A = R[2035];
		Y = R[2034];
		T = Read(38621 + Y);
		C = A >= T;
		_z = (byte)(A - T);
		if (_z == 0)
		{
			Y++;
			A = Y;
			A >>= 1;
			Y = A;
			A = Read(38669 + Y);
			R[2033] = A;
			A = R[2034];
			C = (A & 1) != 0;
			A >>= 1;
			if (!C)
			{
				A = 202;
				X = 0;
				if (X == 0)
				{
					goto IL_01ad;
				}
			}
			A = 202;
			X = 1;
			goto IL_01ad;
		}
		goto IL_0294;
	}

	private void At_698E9()
	{
		R[2035]--;
		_n = (_z = R[2035]);
		if (_z == 0)
		{
			A = R[2015];
			if (A != 0)
			{
				A = 16;
				_z = A;
				Write(16384, A);
				if (_z != 0)
				{
					goto IL_009c;
				}
			}
			A = 16;
			Write(16396, A);
			goto IL_009c;
		}
		goto IL_00ee;
		IL_009c:
		A = 0;
		_n = (_z = A);
		R[2017] = A;
		R[2015] = A;
		R[2016] = A;
		goto IL_00ee;
		IL_00ee:
		Back();
	}

	private void At_6990B()
	{
		A = R[2013];
		_z = A;
		if (A == 0)
		{
			R[2044] = A;
			if (_z == 0)
			{
				goto IL_0161;
			}
		}
		R[2013]--;
		goto IL_0161;
		IL_0161:
		Y = R[236];
		A = R[2017];
		C = Y >= 192;
		if (Y == 192)
		{
			A = 127;
			X = 4;
			_n = (_z = X);
			From(38886);
			At_697BA();
			if (_to == 38886)
			{
				A = 127;
				_n = (_z = A);
				Write(16385, A);
				At_697EC();
			}
			return;
		}
		C = Y >= 96;
		_n = (_z = (byte)(Y - 96));
		if (Y == 96)
		{
			A = 6;
			X = 0;
			_n = (_z = X);
			From(38941);
			Bank6Code4_69794();
			if (_to == 38941)
			{
				A = 5;
				Write(16398, A);
				A = 8;
				_n = (_z = A);
				Write(16399, A);
				At_69828();
			}
		}
		else
		{
			At_69925();
		}
	}

	private void At_69925()
	{
		C = (R[236] & 1) != 0;
		R[236] = (byte)(R[236] >> 1);
		if (C)
		{
			A = 192;
			X = 48;
			_n = (_z = X);
			From(38970);
			At_697BA();
			if (_to == 38970)
			{
				A = 15;
				R[2033] = A;
				A = 0;
				R[2032] = A;
				A = 4;
				_n = (_z = A);
				At_69847();
			}
			return;
		}
		C = (R[236] & 1) != 0;
		R[236] = (byte)(R[236] >> 1);
		if (C)
		{
			A = 31;
			X = 0;
			_n = (_z = X);
			From(39118);
			At_697BA();
			if (_to != 39118)
			{
				return;
			}
			A = 138;
			Write(16385, A);
			goto IL_0101;
		}
		C = (R[236] & 1) != 0;
		R[236] = (byte)(R[236] >> 1);
		if (!C)
		{
			C = (R[236] & 1) != 0;
			R[236] = (byte)(R[236] >> 1);
			if (!C)
			{
				C = (R[236] & 1) != 0;
				R[236] = (byte)(R[236] >> 1);
				if (!C)
				{
					C = (R[236] & 1) != 0;
					R[236] = (byte)(R[236] >> 1);
					if (!C)
					{
						C = (R[236] & 1) != 0;
						R[236] = (byte)(R[236] >> 1);
						if (!C)
						{
							C = (R[236] & 1) != 0;
							R[236] = (byte)(R[236] >> 1);
							if (!C)
							{
								C = A >= 192;
								_n = (_z = (byte)(A - 192));
								if (A == 192)
								{
									At_697EC();
									return;
								}
								C = A >= 96;
								_n = (_z = (byte)(A - 96));
								if (A == 96)
								{
									At_69828();
									return;
								}
								C = (A & 1) != 0;
								A >>= 1;
								_n = (_z = A);
								if (C)
								{
									At_69860();
									return;
								}
								C = (A & 1) != 0;
								A >>= 1;
								if (C)
								{
									goto IL_0101;
								}
								C = (A & 1) != 0;
								A >>= 1;
								if (C)
								{
									goto IL_066a;
								}
								C = (A & 1) != 0;
								A >>= 1;
								if (C)
								{
									goto IL_0877;
								}
								C = (A & 1) != 0;
								A >>= 1;
								if (C)
								{
									goto IL_0a01;
								}
								C = (A & 1) != 0;
								A >>= 1;
								if (C)
								{
									goto IL_0b8e;
								}
								C = (A & 1) != 0;
								A >>= 1;
								if (C)
								{
									goto IL_0d63;
								}
								C = (A & 1) != 0;
								A >>= 1;
								_n = (_z = A);
								if (!C)
								{
									Back();
									return;
								}
							}
							else
							{
								A = 107;
								X = 27;
								_n = (_z = X);
								From(39639);
								Bank6Code4_69794();
								if (_to != 39639)
								{
									return;
								}
								A = 5;
								R[2033] = A;
							}
							A = R[2035];
							Y = R[2033];
							_z = (byte)(A - Read(38798 + Y));
							if (_z == 0)
							{
								A = R[2033];
								if (A != 0)
								{
									R[2033]--;
								}
								A = 27;
								R[2034] = A;
							}
							A = R[2034];
							A >>= 1;
							Y = A;
							A = Read(38784 + Y);
							X = A;
							A &= 15;
							Write(16398, A);
							A = X;
							A >>= 1;
							A >>= 1;
							A >>= 1;
							C = (A & 1) != 0;
							A >>= 1;
							A |= 16;
							Write(16396, A);
							A = 8;
							Write(16399, A);
							R[2034]--;
							_n = (_z = R[2034]);
							At_698E9();
							return;
						}
						A = 96;
						X = 143;
						_n = (_z = X);
						From(39582);
						At_697BA();
						if (_to != 39582)
						{
							return;
						}
						A = 0;
						R[2012] = A;
						X = 93;
						Y = 129;
						_n = (_z = Y);
						From(39594);
						At_69031();
						if (_to != 39594)
						{
							return;
						}
						goto IL_0d63;
					}
					A = 159;
					X = 8;
					_n = (_z = X);
					From(39542);
					At_697BA();
					if (_to != 39542)
					{
						return;
					}
					A = 127;
					Write(16385, A);
					goto IL_0b8e;
				}
				A = 127;
				X = 5;
				_n = (_z = X);
				From(39502);
				At_697BA();
				if (_to != 39502)
				{
					return;
				}
				A = 127;
				Write(16385, A);
				goto IL_0a01;
			}
			A = 127;
			X = 6;
			_n = (_z = X);
			From(39462);
			At_697BA();
			if (_to != 39462)
			{
				return;
			}
			A = 127;
			Write(16385, A);
			goto IL_0877;
		}
		A = 96;
		X = 12;
		_n = (_z = X);
		From(39336);
		At_697BA();
		if (_to != 39336)
		{
			return;
		}
		A = 15;
		R[2033] = A;
		A = 0;
		R[2032] = A;
		A = 4;
		R[2031] = A;
		goto IL_066a;
		IL_0a01:
		A = R[2035];
		Y = R[2034];
		T = Read(38482 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z == 0)
		{
			A = Read(38488 + Y);
			_n = (_z = A);
			From(39524);
			At_69042();
			if (_to != 39524)
			{
				return;
			}
			A = R[2034];
			_n = (_z = A);
			if (A != 0)
			{
				R[2034]--;
				_n = (_z = R[2034]);
			}
		}
		At_69805();
		return;
		IL_06ce:
		Write(16384, A);
		A = R[2035];
		Y = R[2034];
		T = Read(38729 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z != 0)
		{
			At_69A15();
			return;
		}
		Y++;
		A = Y;
		A >>= 1;
		Y = A;
		A = Read(38741 + Y);
		R[2033] = A;
		A = R[2034];
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		if (C)
		{
			At_699EC();
		}
		else
		{
			At_699E6();
		}
		return;
		IL_0101:
		A = R[2035];
		C = (A & 1) != 0;
		A >>= 1;
		Y = A;
		A = Read(38566 + Y);
		Write(16384, A);
		A = R[2035];
		Y = A;
		A = Read(38582 + Y);
		_n = (_z = A);
		From(39144);
		At_69042();
		if (_to == 39144)
		{
			At_698E9();
		}
		return;
		IL_066a:
		Y = R[2033];
		A = R[2032];
		if (A != 0)
		{
			A = Read(38764 + Y);
			if (A != 0)
			{
				goto IL_06ce;
			}
		}
		A = Read(38748 + Y);
		goto IL_06ce;
		IL_0d63:
		A = R[2034];
		Y = A;
		_n = (_z = Y);
		From(39601);
		At_690CB();
		if (_to == 39601)
		{
			R[2034] = A;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			Write(16386, A);
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			A &= 3;
			A |= 8;
			Write(16387, A);
			A = R[2035];
			C = A >= 13;
			_n = (_z = (byte)(A - 13));
			if (A < 13)
			{
				A |= 144;
				_n = (_z = A);
				Write(16384, A);
			}
			At_698E9();
		}
		return;
		IL_0877:
		A = R[2035];
		Y = R[2034];
		T = Read(38468 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z == 0)
		{
			A = Read(38475 + Y);
			_n = (_z = A);
			From(39484);
			At_69042();
			if (_to != 39484)
			{
				return;
			}
			A = R[2034];
			_n = (_z = A);
			if (A != 0)
			{
				R[2034]--;
				_n = (_z = R[2034]);
			}
		}
		At_69805();
		return;
		IL_0b8e:
		A = R[2035];
		Y = R[2034];
		T = Read(38494 + Y);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z == 0)
		{
			A = Read(38503 + Y);
			_n = (_z = A);
			From(39564);
			At_69042();
			if (_to != 39564)
			{
				return;
			}
			A = R[2034];
			_n = (_z = A);
			if (A != 0)
			{
				R[2034]--;
				_n = (_z = R[2034]);
			}
		}
		At_69805();
	}

	private void At_699E6()
	{
		A = 202;
		X = 0;
		_n = (_z = X);
		if (X == 0)
		{
			At_699F0();
		}
		else
		{
			At_699EC();
		}
	}

	private void At_699EC()
	{
		A = 187;
		X = 1;
		_n = (_z = X);
		At_699F0();
	}

	private void At_699F0()
	{
		R[2032] = X;
		Write(16385, A);
		A = R[2034];
		if (A != 0)
		{
			R[2034]--;
		}
		Y = R[2031];
		A = Read(38725 + Y);
		_n = (_z = A);
		At_69A04();
	}

	private void At_69A04()
	{
		Write(16386, A);
		A = Read(38779 + Y);
		Write(16387, A);
		Y--;
		_n = (_z = Y);
		if (Y == 0)
		{
			Y = 4;
			_n = (_z = Y);
		}
		R[2031] = Y;
		At_69A15();
	}

	private void At_69A15()
	{
		A = R[2033];
		_n = (_z = A);
		if (A != 0)
		{
			R[2033]--;
			_n = (_z = R[2033]);
		}
		At_698E9();
	}

	private void At_69B18()
	{
		A = R[235];
		if (A != 0)
		{
			goto IL_0179;
		}
		A = R[2043];
		_n = (_z = A);
		if (A == 0)
		{
			At_69B4E();
			return;
		}
		goto IL_09c3;
		IL_0b76:
		R[2019] = A;
		goto IL_0b88;
		IL_09c3:
		A = R[2046];
		if (A != 0)
		{
			A = 0;
			R[2019] = A;
		}
		R[2023]--;
		_z = R[2023];
		if (_z == 0)
		{
			Y = R[2027];
			R[2027]++;
			A = Read(Word(224) + Y);
			_n = (_z = A);
			if (A == 0)
			{
				goto IL_027d;
			}
			From(40098);
			At_6906F();
			if (_to != 40098)
			{
				return;
			}
			R[2023] = A;
			A = R[2046];
			if (A != 0)
			{
				goto IL_0c95;
			}
			A = X;
			A &= 62;
			_n = (_z = A);
			From(40112);
			At_69067();
			if (_to != 40112)
			{
				return;
			}
			if (_z != 0)
			{
				A = R[2043];
				A &= 4;
				if (A != 0)
				{
					A = 24;
					if (A != 0)
					{
						goto IL_0b76;
					}
				}
				A = 47;
				goto IL_0b76;
			}
		}
		goto IL_0b88;
		IL_0c95:
		A = R[2047];
		A |= R[2015];
		if (A != 0)
		{
			A = 0;
			R[2018] = A;
		}
		R[2022]--;
		_z = R[2022];
		if (_z == 0)
		{
			Y = R[2026];
			R[2026]++;
			A = Read(Word(224) + Y);
			_n = (_z = A);
			From(40186);
			At_6906F();
			if (_to != 40186)
			{
				return;
			}
			R[2022] = A;
			A = R[2047];
			A |= R[2015];
			if (A != 0)
			{
				goto IL_0faa;
			}
			A = X;
			A &= 62;
			_n = (_z = A);
			From(40203);
			At_69042();
			if (_to != 40203)
			{
				return;
			}
			if (_z != 0)
			{
				A = R[2043];
				A &= 4;
				if (A != 0)
				{
					A = 24;
					if (A != 0)
					{
						goto IL_0e71;
					}
				}
				A = 47;
				goto IL_0e71;
			}
		}
		goto IL_0e83;
		IL_0faa:
		R[2021]--;
		_n = (_z = R[2021]);
		if (_z != 0)
		{
			At_69D6C();
			return;
		}
		Y = R[2025];
		R[2025]++;
		A = Read(Word(224) + Y);
		_n = (_z = A);
		From(40267);
		At_6906F();
		if (_to == 40267)
		{
			R[2021] = A;
			A = R[2045];
			A &= 10;
			_n = (_z = A);
			At_69D54();
		}
		return;
		IL_0e83:
		A = R[2047];
		A |= R[2015];
		_n = (_z = A);
		if (A == 0)
		{
			From(40232);
			At_69089();
			if (_to != 40232)
			{
				return;
			}
			A = R[2018];
			if (A != 0)
			{
				C = (A & 1) != 0;
				A >>= 1;
				R[2018]--;
			}
			Y = A;
			A = Read(37173 + Y);
			X = A;
			Y = 127;
			_n = (_z = Y);
			From(40251);
			At_69031();
			if (_to != 40251)
			{
				return;
			}
		}
		goto IL_0faa;
		IL_027d:
		A = R[1799];
		if (A == 0)
		{
			Y = R[226];
			A = Read(40959 + Y);
			C = false;
			Add(R[227]);
			R[227]++;
			Y = A;
			A = Read(40960 + Y);
			Y = A;
			if (Y == 0)
			{
				goto IL_0056;
			}
			A = Read(40960 + Y);
			R[229] = A;
			A = Read(40961 + Y);
			R[224] = A;
			A = Read(40962 + Y);
			R[225] = A;
			A = Read(40963 + Y);
			R[2025] = A;
			A = Read(40964 + Y);
			R[2026] = A;
			A = Read(40965 + Y);
			R[2024] = A;
			R[228] = A;
		}
		else if (A == 1 || A == 2)
		{
			Y = R[226];
			A = Read(41929 + Y);
			C = false;
			Add(R[227]);
			R[227]++;
			Y = A;
			A = Read(41930 + Y);
			Y = A;
			if (Y == 0)
			{
				goto IL_0056;
			}
			A = Read(41930 + Y);
			R[229] = A;
			A = Read(41931 + Y);
			R[224] = A;
			A = Read(41932 + Y);
			R[225] = A;
			A = Read(41933 + Y);
			R[2025] = A;
			A = Read(41934 + Y);
			R[2026] = A;
			A = Read(41935 + Y);
			R[2024] = A;
			R[228] = A;
		}
		else if (A == 3 || A == 4)
		{
			Y = R[226];
			A = Read(42542 + Y);
			C = false;
			Add(R[227]);
			R[227]++;
			Y = A;
			A = Read(42543 + Y);
			Y = A;
			if (Y == 0)
			{
				goto IL_0056;
			}
			A = Read(42543 + Y);
			R[229] = A;
			A = Read(42544 + Y);
			R[224] = A;
			A = Read(42545 + Y);
			R[225] = A;
			A = Read(42546 + Y);
			R[2025] = A;
			A = Read(42547 + Y);
			R[2026] = A;
			A = Read(42548 + Y);
			R[2024] = A;
			R[228] = A;
		}
		else
		{
			Y = R[226];
			A = Read(43317 + Y);
			C = false;
			Add(R[227]);
			R[227]++;
			Y = A;
			A = Read(43318 + Y);
			Y = A;
			if (Y == 0)
			{
				goto IL_0056;
			}
			A = Read(43318 + Y);
			R[229] = A;
			A = Read(43319 + Y);
			R[224] = A;
			A = Read(43320 + Y);
			R[225] = A;
			A = Read(43321 + Y);
			R[2025] = A;
			A = Read(43322 + Y);
			R[2026] = A;
			A = Read(43323 + Y);
			R[2024] = A;
			R[228] = A;
		}
		A = 0;
		R[2027] = A;
		A = 1;
		R[2023] = A;
		R[2022] = A;
		R[2021] = A;
		R[2020] = A;
		goto IL_09c3;
		IL_0e71:
		R[2018] = A;
		goto IL_0e83;
		IL_0179:
		X = A;
		A &= 16;
		if (A != 0)
		{
			A = R[2043];
			A &= 15;
			if (A != 0)
			{
				R[2011] = A;
			}
		}
		A = X;
		_n = (_z = A);
		if (A == 0)
		{
			At_69B3B();
			return;
		}
		R[2043] = A;
		Y = 0;
		R[227] = Y;
		do
		{
			Y++;
			C = (A & 1) != 0;
			A >>= 1;
		}
		while (!C);
		R[226] = Y;
		goto IL_027d;
		IL_0117:
		A &= 1;
		if (A != 0)
		{
			A = 2;
			if (A != 0)
			{
				goto IL_0179;
			}
		}
		A = R[2043];
		A &= 78;
		if (A == 0)
		{
			A = R[2011];
		}
		goto IL_0179;
		IL_0b88:
		A = R[2046];
		_n = (_z = A);
		if (A == 0)
		{
			From(40138);
			At_69097();
			if (_to != 40138)
			{
				return;
			}
			A = R[2019];
			if (A != 0)
			{
				C = (A & 1) != 0;
				A >>= 1;
				R[2019]--;
			}
			Y = A;
			A = Read(37173 + Y);
			X = A;
			Y = 127;
			_n = (_z = Y);
			From(40157);
			At_69038();
			if (_to != 40157)
			{
				return;
			}
		}
		goto IL_0c95;
		IL_0056:
		A = R[1799];
		C = A >= 5;
		if (A == 5)
		{
			A = R[2043];
			A &= 95;
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_0117;
			}
			if (A == 0)
			{
				At_69B3B();
				return;
			}
		}
		A = R[2043];
		A &= 31;
		_n = (_z = A);
		if (A == 0)
		{
			At_69B3B();
			return;
		}
		goto IL_0117;
	}

	private void At_69B3B()
	{
		A = 0;
		_n = (_z = A);
		R[2043] = A;
		Write(16392, A);
		At_69B43();
	}

	private void At_69B43()
	{
		A = 16;
		_n = (_z = A);
		Write(16384, A);
		Write(16388, A);
		Write(16396, A);
		At_69B4E();
	}

	private void At_69B4E()
	{
		Back();
	}

	private void At_69D54()
	{
		if (_z != 0)
		{
			At_69D6C();
			return;
		}
		A = R[2043];
		A &= 16;
		if (A == 0)
		{
			Y = 31;
			if (Y != 0)
			{
				goto IL_0051;
			}
		}
		Y = 96;
		goto IL_0051;
		IL_0051:
		Write(16392, Y);
		A = X;
		A &= 62;
		_n = (_z = A);
		From(40299);
		At_6906B();
		if (_to == 40299)
		{
			At_69D6C();
		}
	}

	private void At_69D6C()
	{
		A = R[2024];
		_n = (_z = A);
		if (A != 0)
		{
			R[2020]--;
			_n = (_z = R[2020]);
			if (_z == 0)
			{
				do
				{
					Y = R[2024];
					R[2024]++;
					A = Read(Word(224) + Y);
					_n = (_z = A);
					if (A != 0)
					{
						break;
					}
					A = R[228];
					_n = (_z = A);
					R[2024] = A;
				}
				while (_z != 0);
				From(40329);
				At_6906F();
				if (_to != 40329)
				{
					return;
				}
				R[2020] = A;
				A = R[2045];
				A |= R[2016];
				_n = (_z = A);
				if (A == 0)
				{
					A = X;
					A &= 62;
					if (A == 0)
					{
						A = 16;
						_n = (_z = A);
						if (A != 0)
						{
							goto IL_0208;
						}
					}
					X = 10;
					Y = 56;
					A = 23;
					_n = (_z = A);
					goto IL_0208;
				}
			}
		}
		goto IL_0227;
		IL_0227:
		Back();
		return;
		IL_0208:
		From(40358);
		At_6959D();
		if (_to != 40358)
		{
			return;
		}
		goto IL_0227;
	}

	private bool GoIn6(int at)
	{
		switch (at)
		{
		case 32768:
			Bank6Code0_68000();
			return true;
		case 33039:
			Bank6Code1_6810F();
			return true;
		case 33046:
			At_68116();
			return true;
		case 33056:
			At_68120();
			return true;
		case 33058:
			At_68122();
			return true;
		case 33071:
			At_6812F();
			return true;
		case 33076:
			At_68134();
			return true;
		case 33083:
			At_6813B();
			return true;
		case 33088:
			At_68140();
			return true;
		case 33091:
			At_68143();
			return true;
		case 33095:
			At_68147();
			return true;
		case 33097:
			At_68149();
			return true;
		case 33099:
			At_6814B();
			return true;
		case 33103:
			At_6814F();
			return true;
		case 33114:
			At_6815A();
			return true;
		case 33118:
			At_6815E();
			return true;
		case 33120:
			At_68160();
			return true;
		case 33127:
			At_68167();
			return true;
		case 33131:
			At_6816B();
			return true;
		case 33133:
			At_6816D();
			return true;
		case 33138:
			At_68172();
			return true;
		case 33164:
			At_6818C();
			return true;
		case 33187:
			At_681A3();
			return true;
		case 33199:
			At_681AF();
			return true;
		case 33201:
			At_681B1();
			return true;
		case 33215:
			At_681BF();
			return true;
		case 33222:
			At_681C6();
			return true;
		case 33278:
			At_681FE();
			return true;
		case 33284:
			At_68204();
			return true;
		case 33307:
			At_6821B();
			return true;
		case 33386:
			At_6826A();
			return true;
		case 33427:
			At_68293();
			return true;
		case 33452:
			At_682AC();
			return true;
		case 33487:
			At_682CF();
			return true;
		case 33519:
			At_682EF();
			return true;
		case 33604:
			At_68344();
			return true;
		case 33607:
			At_68347();
			return true;
		case 33640:
			At_68368();
			return true;
		case 33658:
			At_6837A();
			return true;
		case 33660:
			At_6837C();
			return true;
		case 33663:
			At_6837F();
			return true;
		case 33697:
			At_683A1();
			return true;
		case 33743:
			At_683CF();
			return true;
		case 36864:
			Bank6Code2_69000();
			return true;
		case 36913:
			At_69031();
			return true;
		case 36920:
			At_69038();
			return true;
		case 36927:
			At_6903F();
			return true;
		case 36930:
			At_69042();
			return true;
		case 36932:
			At_69044();
			return true;
		case 36964:
			At_69064();
			return true;
		case 36967:
			At_69067();
			return true;
		case 36971:
			At_6906B();
			return true;
		case 36975:
			At_6906F();
			return true;
		case 36991:
			At_6907F();
			return true;
		case 37001:
			At_69089();
			return true;
		case 37004:
			At_6908C();
			return true;
		case 37015:
			At_69097();
			return true;
		case 37018:
			At_6909A();
			return true;
		case 37022:
			At_6909E();
			return true;
		case 37045:
			At_690B5();
			return true;
		case 37067:
			At_690CB();
			return true;
		case 37068:
			At_690CC();
			return true;
		case 37069:
			At_690CD();
			return true;
		case 37387:
			Bank6Code3_6920B();
			return true;
		case 37620:
			At_692F4();
			return true;
		case 37827:
			At_693C3();
			return true;
		case 37896:
			At_69408();
			return true;
		case 38252:
			At_6956C();
			return true;
		case 38279:
			At_69587();
			return true;
		case 38301:
			At_6959D();
			return true;
		case 38311:
			At_695A7();
			return true;
		case 38804:
			Bank6Code4_69794();
			return true;
		case 38842:
			At_697BA();
			return true;
		case 38892:
			At_697EC();
			return true;
		case 38917:
			At_69805();
			return true;
		case 38952:
			At_69828();
			return true;
		case 38983:
			At_69847();
			return true;
		case 39008:
			At_69860();
			return true;
		case 39145:
			At_698E9();
			return true;
		case 39179:
			At_6990B();
			return true;
		case 39205:
			At_69925();
			return true;
		case 39398:
			At_699E6();
			return true;
		case 39404:
			At_699EC();
			return true;
		case 39408:
			At_699F0();
			return true;
		case 39428:
			At_69A04();
			return true;
		case 39445:
			At_69A15();
			return true;
		case 39704:
			At_69B18();
			return true;
		case 39739:
			At_69B3B();
			return true;
		case 39747:
			At_69B43();
			return true;
		case 39758:
			At_69B4E();
			return true;
		case 40276:
			At_69D54();
			return true;
		case 40300:
			At_69D6C();
			return true;
		default:
			return false;
		}
	}

	private void LBank6Code0_7C032()
	{
		A = 6;
		_n = (_z = A);
		From(49206);
		SwapPRG_7FFCC();
		if (_to == 49206)
		{
			From(49209);
			Go(32768);
			if (_to == 49209)
			{
				At_7C388();
			}
		}
	}

	private void TheFrame()
	{
		Push(Flags);
		_n = R[256];
		V = (R[256] & 0x40) != 0;
		if (_n < 128)
		{
			Push(A);
			A = X;
			Push(A);
			A = Y;
			Push(A);
			A = 6;
			_n = (_z = A);
			From(49257);
			SwapPRG_7FFCC();
			if (_to != 49257)
			{
				return;
			}
			From(49260);
			Go(36864);
			if (_to == 49260)
			{
				From(49263);
				SwapToSavedPRG_7FFC9();
				if (_to == 49263)
				{
					A = Pull();
					Y = A;
					A = Pull();
					X = A;
					A = Pull();
					Flags = Pull();
					BackFromFrame();
				}
			}
			return;
		}
		if (!V)
		{
			Flags = Pull();
			Go(42512);
			return;
		}
		Flags = Pull();
		Push(A);
		A = R[255];
		A &= 124;
		A |= R[1863];
		R[255] = A;
		Write(8192, A);
		A = R[1831];
		_ = A;
		Y = 0;
		A = R[254];
		A &= 224;
		Y = R[1830];
		if (Y == 0)
		{
			A = R[254];
			A |= 24;
			A |= R[1896];
		}
		R[254] = A;
		A &= 225;
		Write(8193, A);
		X = Read(8194);
		A = 0;
		Write(8197, A);
		Write(8197, A);
		Write(8195, A);
		A = 2;
		Write(16404, A);
		A = R[1966];
		_n = (_z = A);
		if (A != 0)
		{
			From(49353);
			At_7FD82();
			if (_to != 49353)
			{
				return;
			}
		}
		A = R[1829];
		C = (A & 0x80) != 0;
		A <<= 1;
		X = A;
		A = Read(49213 + X);
		R[0] = A;
		A = Read(49214 + X);
		_n = (_z = A);
		R[1] = A;
		From(49371);
		At_7D2EC();
		if (_to != 49371)
		{
			return;
		}
		A = 63;
		Write(8198, A);
		Y = 0;
		Write(8198, Y);
		Write(8198, Y);
		Write(8198, Y);
		A = R[1896];
		if (A == 0)
		{
			A = R[255];
			Write(8192, A);
			X = Read(8194);
			A = R[253];
			Write(8197, A);
			A = R[252];
			Write(8197, A);
		}
		A = R[254];
		Write(8193, A);
		X = R[1829];
		if (X != 0)
		{
			Y++;
			C = X >= 1;
			if (X != 1)
			{
				Y++;
				A = 0;
				C = X >= 2;
				_n = (_z = (byte)(X - 2));
				if (X != 2)
				{
					goto IL_0665;
				}
			}
			R[1829]--;
		}
		X = Read(49245 + Y);
		A = 0;
		R[769 + X] = A;
		A = byte.MaxValue;
		R[770 + X] = A;
		A = R[1829];
		_n = (_z = A);
		goto IL_0665;
		IL_0665:
		R[1829] = A;
		From(49457);
		RelatedToSound_7C1C1();
		if (_to != 49457)
		{
			return;
		}
		A = R[247];
		_n = (_z = A);
		R[1860] = A;
		From(49465);
		ControllersInput_7D346();
		if (_to != 49465)
		{
			return;
		}
		A = R[222];
		if (A != 0)
		{
			A = R[1891];
			A |= R[1892];
			if (A != 0)
			{
				goto IL_078a;
			}
		}
		A = R[1833];
		_n = (_z = A);
		if (A != 0)
		{
			From(49485);
			RelatedToPausePaneRoutine_7C1CD();
			if (_to != 49485)
			{
				return;
			}
		}
		goto IL_078a;
		IL_0a58:
		A = Read(8194);
		A = R[255];
		A |= 128;
		R[255] = A;
		Write(8192, A);
		A = Pull();
		_n = (_z = A);
		BackFromFrame();
		return;
		IL_0804:
		A = R[1316];
		if (A == 0)
		{
			goto IL_0821;
		}
		goto IL_0a58;
		IL_0821:
		X = 12;
		R[1280]--;
		if (R[1280] >= 128)
		{
			A = 20;
			R[1280] = A;
			X = 24;
		}
		do
		{
			A = R[1281 + X];
			if (A != 0)
			{
				R[1281 + X]--;
			}
			X--;
		}
		while (X < 128);
		R[18]++;
		X = 0;
		Y = 9;
		A = R[1306];
		A &= 2;
		R[0] = A;
		A = R[1307];
		A &= 2;
		A ^= R[0];
		_z = A;
		C = false;
		if (_z != 0)
		{
			C = true;
		}
		do
		{
			_c = (R[1306 + X] & 1) != 0;
			R[1306 + X] = (byte)((uint)(R[1306 + X] >> 1) | (C ? 128u : 0u));
			C = _c;
			X++;
			Y--;
			_n = (_z = Y);
		}
		while (Y != 0);
		From(49572);
		RemoveAllSpritesExceptSprite0_7D250();
		if (_to != 49572)
		{
			return;
		}
		From(49575);
		At_7C2CA();
		if (_to != 49575)
		{
			return;
		}
		goto IL_0a58;
		IL_078a:
		A = R[1868];
		if (A == 0)
		{
			goto IL_0804;
		}
		C = A >= 2;
		if (A >= 2)
		{
			A = R[1316];
			if (A >= 3)
			{
				C = A >= 7;
				if (A < 7)
				{
					if (A >= 7)
					{
						goto IL_0804;
					}
					goto IL_0a58;
				}
			}
			goto IL_0821;
		}
		goto IL_0a58;
	}

	private void At_7C1B6()
	{
		A = R[1963];
		C = false;
		Add(216);
		_n = (_z = A);
		R[1963] = A;
		if (C)
		{
			RelatedToSound_7C1C1();
		}
		else
		{
			Back();
		}
	}

	private void RelatedToSound_7C1C1()
	{
		A = 6;
		_n = (_z = A);
		From(49605);
		SwapPRG_7FFCC();
		if (_to == 49605)
		{
			From(49608);
			Go(36864);
			if (_to == 49608)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void RelatedToPausePaneRoutine_7C1CD()
	{
		From(49615);
		SwapToPRG0_7FFC5();
		if (_to != 49615)
		{
			return;
		}
		A = R[1846];
		C = A >= 11;
		_n = (_z = (byte)(A - 11));
		if (A != 11)
		{
			At_7C220();
			return;
		}
		From(49625);
		At_7C1DD();
		if (_to == 49625)
		{
			SwapToSavedPRG_7FFC9();
		}
	}

	private void At_7C1DD()
	{
		From(49631);
		FUNCTIONCONVERT706And707ToRx5plusW_7CF30();
		if (_to != 49631)
		{
			return;
		}
		C = A >= 1;
		if (A == 1)
		{
			A = R[1387];
			C = A >= 2;
			if (A == 2)
			{
				A = R[1377];
				C = A >= 6;
				if (A == 6)
				{
					A = R[59];
					C = A >= 2;
					if (A >= 2)
					{
						A = R[1942];
						C = (A & 1) != 0;
						A >>= 1;
						if (C)
						{
							A = 1;
							_n = (_z = A);
							R[1316] = A;
							Go(42923);
							return;
						}
					}
				}
			}
		}
		A = R[1316];
		if (A != 0)
		{
			A = R[1868];
			C = A >= 2;
			_n = (_z = (byte)(A - 2));
			if (A < 2)
			{
				From(49684);
				RemoveAllSpritesExceptSprite0_7D250();
				if (_to != 49684)
				{
					return;
				}
				From(49687);
				Go(38541);
				if (_to != 49687)
				{
					return;
				}
			}
		}
		A = R[1868];
		_n = (_z = A);
		if (A == 0)
		{
			Go(40337);
			return;
		}
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A < 2)
		{
			Go(40276);
			return;
		}
		C = A >= 5;
		_n = (_z = (byte)(A - 5));
		if (A >= 5)
		{
			At_7C220();
			return;
		}
		From(49739);
		SwapToSavedPRG_7FFC9();
		if (_to == 49739)
		{
			Go(45186);
		}
	}

	private void At_7C220()
	{
		A = R[1316];
		Y = R[1383];
		_n = (_z = Y);
		if (Y == 0)
		{
			From(49706);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
		else
		{
			From(49724);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C24F()
	{
		From(49745);
		SwapToSavedPRG_7FFC9();
		if (_to == 49745)
		{
			From(49748);
			At_7C258();
			if (_to == 49748)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void At_7C258()
	{
		A = Read(Word(14) + Y);
		R[1342 + X] = A;
		Y++;
		A = Read(Word(14) + Y);
		R[1356 + X] = A;
		X++;
		_n = (_z = X);
		Back();
	}

	private void SetItemRAMBitTo0Bits03_7C295()
	{
		From(49815);
		At_7C2B3();
		if (_to == 49815)
		{
			if (C)
			{
				A &= Read(49797 + X);
				_n = (_z = A);
				Write(Word(0) + Y, A);
				Back();
			}
			else
			{
				A &= Read(49801 + X);
				_n = (_z = A);
				Write(Word(0) + Y, A);
				Back();
			}
		}
	}

	private void At_7C2A6()
	{
		From(49832);
		At_7C2B3();
		if (_to == 49832)
		{
			if (C)
			{
				A &= Read(49805 + X);
				_n = (_z = A);
				Back();
			}
			else
			{
				A &= Read(49809 + X);
				_n = (_z = A);
				Back();
			}
		}
	}

	private void At_7C2B3()
	{
		From(49845);
		FUNCTIONCONVERT706And707ToRx5plusW_7CF30();
		if (_to == 49845)
		{
			A <<= 1;
			Y = A;
			A = Read(49765 + Y);
			R[0] = A;
			A = Read(49766 + Y);
			R[1] = A;
			A = R[1377];
			C = (A & 1) != 0;
			A >>= 1;
			Y = A;
			A = Read(Word(0) + Y);
			_n = (_z = A);
			Back();
		}
	}

	private void At_7C2CA()
	{
		Y = 0;
		_n = (_z = Y);
		R[1831] = Y;
		R[1833] = Y;
		From(49876);
		At_7D174();
		if (_to == 49876)
		{
			From(49879);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C2E6()
	{
		From(49896);
		At_7D168();
		if (_to == 49896)
		{
			From(49899);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C31E()
	{
		From(49952);
		At_7D168();
		if (_to == 49952)
		{
			From(49955);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C33C()
	{
		A = 5;
		_n = (_z = A);
		From(49984);
		SwapPRG_7FFCC();
		if (_to == 49984)
		{
			From(49987);
			SwapCHR_7FFB1();
			if (_to == 49987)
			{
				A = 128;
				R[256] = A;
				A = 0;
				_n = (_z = A);
				R[1900] = A;
				Back();
			}
		}
	}

	private void At_7C34F()
	{
		From(50001);
		SwapToPRG0_7FFC5();
		if (_to != 50001)
		{
			return;
		}
		From(50004);
		At_7D293();
		if (_to == 50004)
		{
			From(50007);
			Go(43528);
			if (_to == 50007)
			{
				ResetNumberOfLivesTo3_7C358();
			}
		}
	}

	private void ResetNumberOfLivesTo3_7C358()
	{
		A = 3;
		R[1792] = A;
		R[1888]++;
		_n = (_z = R[1888]);
		At_7C360();
	}

	private void At_7C360()
	{
		R[1900]++;
		_n = (_z = R[1900]);
		Back();
	}

	private void At_7C364()
	{
		From(50022);
		At_7D168();
		if (_to == 50022)
		{
			From(50025);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C376()
	{
		From(50040);
		At_7C388();
		if (_to == 50040)
		{
			Go(35664);
		}
	}

	private void At_7C37C()
	{
		From(50046);
		At_7C388();
		if (_to == 50046)
		{
			Go(35689);
		}
	}

	private void At_7C382()
	{
		From(50052);
		At_7C388();
		if (_to == 50052)
		{
			Go(35775);
		}
	}

	private void At_7C388()
	{
		A = 5;
		_n = (_z = A);
		SwapPRG_7FFCC();
	}

	private void At_7C38D()
	{
		From(50063);
		At_7D168();
		if (_to == 50063)
		{
			From(50066);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C397()
	{
		From(50073);
		At_7D15C();
		if (_to == 50073)
		{
			From(50076);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C3A5()
	{
		A = 12;
		R[1829] = A;
		A = 0;
		R[1888] = A;
		R[1830]++;
		_n = (_z = R[1830]);
		At_7C3E2();
	}

	private void LoadLivesRemainingScreen_7C3B5()
	{
		A = R[1902];
		_n = (_z = A);
		From(50106);
		SwapCHR_7FFB1();
		if (_to != 50106)
		{
			return;
		}
		From(50109);
		EraseNameTables0and1SetScrollTo00_7D266();
		if (_to == 50109)
		{
			Y = 19;
			do
			{
				A = Read(26968 + Y);
				R[770 + Y] = A;
				Y--;
			}
			while (Y < 128);
			Y = 7;
			do
			{
				A = Read(1953 + Y);
				R[773 + Y] = A;
				Y--;
			}
			while (Y < 128);
			A = R[1792];
			C = false;
			Add(208);
			R[788] = A;
			A = 112;
			_n = (_z = A);
			R[1281] = A;
			At_7C3E2();
		}
	}

	private void At_7C3E2()
	{
		R[1848]++;
		_n = (_z = R[1848]);
		Back();
	}

	private void At_7C3E6()
	{
		A = 0;
		_n = (_z = A);
		R[1830] = A;
		if (_z == 0)
		{
			At_7C3E2();
		}
		else
		{
			At_7C3ED();
		}
	}

	private void At_7C3ED()
	{
		A = R[1281];
		_n = (_z = A);
		if (A != 0)
		{
			At_7C3F5();
			return;
		}
		R[1846]++;
		_n = (_z = R[1846]);
		At_7C3F5();
	}

	private void At_7C3F5()
	{
		A = 80;
		R[41] = A;
		A = 120;
		R[204] = A;
		A = 3;
		R[128] = A;
		A >>= 1;
		R[159] = A;
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		R[200] = A;
		R[19] = A;
		R[17] = A;
		R[144] = A;
		At_7EC02();
	}

	private void At_7C410()
	{
		From(50194);
		At_7D15C();
		if (_to == 50194)
		{
			From(50197);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7C41E()
	{
		A = R[1281];
		_n = (_z = A);
		if (A == 0)
		{
			A = 2;
			Y = R[1799];
			if (Y == 0)
			{
				goto IL_009b;
			}
			C = Y >= 3;
			if (Y < 3)
			{
				Y = R[1387];
				C = Y >= 7;
				if (Y == 7)
				{
					goto IL_009b;
				}
			}
			goto IL_00bf;
		}
		goto IL_012a;
		IL_009b:
		C = (A & 0x80) != 0;
		A <<= 1;
		goto IL_00bf;
		IL_00bf:
		R[1887] = A;
		A = 1;
		R[1900] = A;
		R[1901] = A;
		A = 7;
		_n = (_z = A);
		R[1846] = A;
		goto IL_012a;
		IL_012a:
		At_7C3F5();
	}

	private void At_7C4A4()
	{
		At_7C722();
	}

	private void LoadPlace()
	{
		A = 48;
		Write(8192, A);
		A = 14;
		_n = (_z = A);
		From(50388);
		ConfigureMMC1_7FF9D();
		if (_to != 50388)
		{
			return;
		}
		From(50391);
		SwapToSavedPRG_7FFC9();
		if (_to != 50391)
		{
			return;
		}
		A = R[255];
		_n = (_z = A);
		Write(8192, A);
		From(50399);
		SetMemory3004FFAnd00DFToZero_7D29C();
		if (_to != 50399)
		{
			return;
		}
		R[253] = A;
		R[1863] = A;
		R[1834] = A;
		R[1835] = A;
		R[1842] = A;
		R[1844] = A;
		R[1843] = A;
		R[1845] = A;
		R[1891] = A;
		R[1892] = A;
		Y = R[1799];
		if (Y == 0)
		{
			A = R[1798];
			if (A == 1)
			{
				Y = 4;
			}
		}
		A = Read(50365 + Y);
		Y = A;
		A = Read(50371 + Y);
		R[0] = A;
		A = Read(50372 + Y);
		R[1] = A;
		A = Read(50375 + Y);
		R[2] = A;
		A = Read(50376 + Y);
		R[3] = A;
		A = R[1377];
		A <<= 1;
		Y = A;
		A = Read(Word(0) + Y);
		R[212] = A;
		A = Read(Word(2) + Y);
		R[214] = A;
		Y++;
		A = Read(Word(0) + Y);
		R[213] = A;
		A = Read(Word(2) + Y);
		R[215] = A;
		A = R[1882];
		Push(A);
		C = A >= 2;
		if (A >= 2)
		{
			Y = 0;
			A = R[214];
			C = false;
			Add(Read(Word(214) + Y));
			R[214] = A;
			A = R[215];
			Add(0);
			R[215] = A;
		}
		A = Pull();
		if (A != 0)
		{
			Y = 1;
			do
			{
				A = Y;
				Y = 0;
				C = A >= Read(Word(214) + Y);
				if (C)
				{
					break;
				}
				Y = A;
				A = Read(Word(214) + Y);
				A &= 127;
				Write(Word(214) + Y, A);
				Y++;
				Y++;
			}
			while (Y != 0);
		}
		X = 64;
		Y = 2;
		A = Read(Word(212) + Y);
		A &= 112;
		if (A == 0)
		{
			X = 66;
		}
		Y = 208;
		R[0] = Y;
		A = X;
		do
		{
			Y = R[0];
			Write(24575 + Y, A);
			Write(24783 + Y, A);
			Write(24991 + Y, A);
			Write(25199 + Y, A);
			R[0]--;
		}
		while (R[0] != 0);
		Y = 3;
		A = Read(Word(212) + Y);
		R[1967] = A;
		A = 0;
		R[1839] = A;
		R[266] = A;
		Y = 3;
		A = Read(Word(212) + Y);
		A &= 7;
		_n = (_z = A);
		if (A != 0)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
			X = A;
			X--;
			X--;
			A = R[212];
			Push(A);
			A = R[213];
			Push(A);
			A = Read(32768 + X);
			R[212] = A;
			A = Read(32769 + X);
			_n = (_z = A);
			R[213] = A;
			From(50616);
			ProcessMapData_7C755();
			if (_to != 50616)
			{
				return;
			}
			From(50619);
			At_7C89D();
			if (_to != 50619)
			{
				return;
			}
			A = Pull();
			R[213] = A;
			A = Pull();
			_n = (_z = A);
			R[212] = A;
		}
		From(50628);
		ProcessMapData_7C755();
		if (_to != 50628)
		{
			return;
		}
		Y = 1;
		A = Read(Word(212) + Y);
		A &= 28;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		X = A;
		Y--;
		R[1815] = Y;
		A = Read(50351 + X);
		_n = (_z = A);
		R[266] = A;
		if (_z != 0)
		{
			do
			{
				From(50652);
				SetRamAddyForObject0E0F_7C947();
				if (_to != 50652)
				{
					return;
				}
				Y = R[266];
				do
				{
					A = R[0];
					A = Read(50343 + X);
					Write(Word(14) + Y, A);
					A = R[0];
					Y++;
					A = Y;
					A &= 15;
				}
				while (A != 0);
				R[1815]++;
				A = R[1815];
				C = A >= 4;
				_n = (_z = (byte)(A - 4));
			}
			while (A != 4);
		}
		From(50683);
		At_7C89D();
		if (_to == 50683)
		{
			A = 3;
			R[1819] = A;
			A >>= 1;
			R[1823] = A;
			R[1824] = A;
			C = (A & 1) != 0;
			A >>= 1;
			R[1820] = A;
			R[1825] = A;
			R[1856] = A;
			Y = R[1884];
			A = 15;
			R[1826] = A;
			A = Read(27003 + Y);
			R[1842] = A;
			R[1843] = A;
			A = Read(27010 + Y);
			_n = (_z = A);
			R[1844] = A;
			R[1845] = A;
			At_7C722();
		}
	}

	private void At_7C62F()
	{
		A = R[1902];
		_n = (_z = A);
		From(50740);
		SwapCHR_7FFB1();
		if (_to == 50740)
		{
			From(50743);
			SwapToPRG0_7FFC5();
			if (_to == 50743)
			{
				Go(36065);
			}
		}
	}

	private void At_7C63E()
	{
		R[1846]++;
		_n = (_z = R[1846]);
		At_7C68A();
	}

	private void TakeElevatorExit_7C644()
	{
		From(50758);
		SwapToSavedPRG_7FFC9();
		if (_to == 50758)
		{
			A = R[1377];
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			AddOnly(1);
			Y = R[1859];
			C = Y >= 8;
			if (Y == 8)
			{
				AddOnly(0);
			}
			Y = A;
			A = Read(27388 + Y);
			A >>= 1;
			A >>= 1;
			R[1377] = A;
			A = Read(27388 + Y);
			A &= 3;
			R[59] = A;
			R[1834] = A;
			C = false;
			AddOnly(1);
			R[1843] = A;
			C = true;
			Sub(2);
			C = A >= byte.MaxValue;
			_n = (_z = (byte)(A - 255));
			if (A == byte.MaxValue)
			{
				A = 3;
				_n = (_z = A);
			}
			R[1842] = A;
			At_7C67C();
		}
	}

	private void At_7C67C()
	{
		X = 4;
		_n = (_z = X);
		R[1884] = X;
		From(50819);
		At_7C690();
		if (_to == 50819)
		{
			R[1797]++;
			_n = (_z = R[1797]);
			At_7C722();
		}
	}

	private void At_7C68A()
	{
		From(50828);
		SwapToPRG0_7FFC5();
		if (_to == 50828)
		{
			At_7C67C();
		}
	}

	private void At_7C690()
	{
		A = R[253];
		A &= 240;
		Write(27059 + X, A);
		A = R[1823];
		Write(27066 + X, A);
		A = R[1836];
		A &= 240;
		Write(27052 + X, A);
		Push(A);
		C = true;
		Sub(96);
		_n = (_z = A);
		Push(Flags);
		A |= 16;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		Write(27031 + X, A);
		A &= 14;
		Write(27010 + X, A);
		A = R[1834];
		Write(27045 + X, A);
		Flags = Pull();
		SubOnly(0);
		A &= 3;
		Write(27017 + X, A);
		Write(27003 + X, A);
		A = Pull();
		C = false;
		Add(96);
		_n = (_z = A);
		Push(Flags);
		A &= 224;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		Write(27038 + X, A);
		A = R[1834];
		Flags = Pull();
		Add(1);
		A &= 3;
		Write(27024 + X, A);
		A = R[59];
		R[1484 + X] = A;
		A = R[77];
		A &= 240;
		_n = (_z = A);
		R[1491 + X] = A;
		At_7C6EE();
	}

	private void At_7C6EE()
	{
		Back();
	}

	private void RelatedToLinkFalling_7C6EF()
	{
		R[1796]++;
		A = 1;
		R[25] = A;
		A = 16;
		R[41] = A;
		A = 2;
		Y = R[1799];
		if (Y == 0)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
		}
		R[1887] = A;
		A = 1;
		_n = (_z = A);
		R[238] = A;
		At_7C72D();
	}

	private void At_7C70C()
	{
		A = R[1823];
		R[1824] = A;
		A = 9;
		_n = (_z = A);
		R[1846] = A;
		At_7E030();
	}

	private void FlashingEffectLengthWhenLinkDies_7C71A()
	{
		A = 7;
		_n = (_z = A);
		R[1294] = A;
		At_7C72D();
	}

	private void At_7C722()
	{
		A = 0;
		R[1853] = A;
		R[1830]++;
		_n = (_z = R[1830]);
		At_7CF05();
	}

	private void At_7C72D()
	{
		A = 0;
		_n = (_z = A);
		R[1830] = A;
		At_7CF05();
	}

	private void ProcessMapData_7C755()
	{
		A = 0;
		R[266] = A;
		R[267] = A;
		R[1815] = A;
		Y = 2;
		A = Read(Word(212) + Y);
		A &= 15;
		R[1841] = A;
		A = Read(Word(212) + Y);
		A &= 128;
		R[1158] = A;
		A = Read(Word(212) + Y);
		A &= 112;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		R[268] = A;
		A = 4;
		_n = (_z = A);
		R[1839] = A;
		From(51074);
		SetAddyForAreaLayerTilesUsing10C_7C819();
		if (_to != 51074)
		{
			return;
		}
		Y = 0;
		A = Read(Word(212) + Y);
		R[1838] = A;
		while (true)
		{
			Y = R[1839];
			while (true)
			{
				A = Read(Word(212) + Y);
				_n = (_z = A);
				R[1840] = A;
				From(51092);
				At_7C95C();
				if (_to != 51092)
				{
					return;
				}
				while (true)
				{
					A = R[267];
					A >>= 1;
					A >>= 1;
					A >>= 1;
					C = (A & 1) != 0;
					A >>= 1;
					_n = (_z = A);
					R[1815] = A;
					From(51105);
					SetRamAddyForObject0E0F_7C947();
					if (_to != 51105)
					{
						return;
					}
					A = R[266];
					C = A >= R[267];
					_n = (byte)(A - R[267]);
					if (A != R[267])
					{
						if (_n >= 128)
						{
							Y++;
							A = Read(Word(212) + Y);
							if (A == 15)
							{
								Y++;
							}
							Y++;
							C = Y >= R[1838];
							if (!C)
							{
								break;
							}
							Y--;
							A = Read(Word(212) + Y);
							C = A >= 15;
							if (A == 15)
							{
								Y--;
							}
							Y--;
						}
					}
					else
					{
						A = R[1840];
						A &= 240;
						C = A >= 208;
						if (A == 208)
						{
							Y++;
							A = Read(Word(212) + Y);
							Push(A);
							A &= 15;
							R[1841] = A;
							A = Pull();
							A &= 128;
							R[1158] = A;
							Y++;
						}
						else
						{
							C = Y >= R[1838];
							if (!C)
							{
								Y++;
								A = Read(Word(212) + Y);
								C = A >= 15;
								if (A == 15)
								{
									Y++;
								}
								Y++;
							}
						}
					}
					R[1839] = Y;
					A = R[267];
					A &= 15;
					_n = (_z = A);
					R[10] = A;
					From(51196);
					At_7C82B();
					if (_to != 51196)
					{
						return;
					}
					R[267]++;
					A = R[267];
					C = A >= 64;
					_n = (_z = (byte)(A - 64));
					if (A != 64)
					{
						A = R[266];
						C = A >= R[267];
						_n = (byte)(A - R[267]);
						if (_n >= 128)
						{
							goto end_IL_01ea;
						}
						Y = R[1839];
						continue;
					}
					Back();
					return;
				}
				continue;
				end_IL_01ea:
				break;
			}
		}
	}

	private void SetAddyForAreaLayerTilesUsing10C_7C819()
	{
		A = R[1799];
		_n = (_z = A);
		From(51230);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void At_7C82B()
	{
		A = R[1841];
		A <<= 1;
		Y = A;
		X = 5;
		A = R[1158];
		if (A == 0)
		{
			goto IL_008d;
		}
		A = R[10];
		A |= 32;
		R[10] = A;
		A = 56;
		X = 3;
		goto IL_0098;
		IL_008d:
		A = 224;
		goto IL_0098;
		IL_0098:
		R[270] = A;
		R[271] = X;
		do
		{
			R[8] = Y;
			X = R[271];
			A = Read(50997 + Y);
			A &= R[270];
			if (X != 0)
			{
				do
				{
					A >>= 1;
					X--;
				}
				while (X != 0);
			}
			Y = A;
			A = Read(Word(12) + Y);
			R[11] = A;
			Y = R[10];
			if (A != 64)
			{
				if (A == 66)
				{
					A = Read(Word(14) + Y);
					if (A != 64)
					{
						goto IL_01e4;
					}
				}
				A = R[11];
				Write(Word(14) + Y, A);
			}
			goto IL_01e4;
			IL_01e4:
			A = Y;
			C = false;
			Add(16);
			R[10] = A;
			Y = R[8];
			C = (R[270] & 1) != 0;
			R[270] = (byte)(R[270] >> 1);
			R[271]--;
		}
		while (R[271] < 128);
		X = 5;
		Y++;
		A = Y;
		A &= 1;
		if (A == 0)
		{
			Y = R[10];
			A = R[269];
			Write(Word(14) + Y, A);
			A = Y;
			A &= 15;
			_n = (_z = A);
			R[10] = A;
			Back();
			return;
		}
		goto IL_008d;
	}

	private void At_7C89D()
	{
		A = 0;
		R[1815] = A;
		R[266] = A;
		R[1879] = A;
		R[1880] = A;
		Y = A;
		A = Read(Word(212) + Y);
		R[1838] = A;
		Y++;
		A = Read(Word(212) + Y);
		A &= 96;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		R[209] = A;
		A = 4;
		R[1839] = A;
		Y = R[1839];
		while (true)
		{
			A = Read(Word(212) + Y);
			_n = (_z = A);
			R[1840] = A;
			From(51404);
			CheckForSkipObjectE0_7C988();
			if (_to != 51404)
			{
				return;
			}
			Y++;
			A = Read(Word(212) + Y);
			R[1841] = A;
			Y++;
			_n = (_z = Y);
			R[1839] = Y;
			From(51417);
			At_7C95F();
			if (_to != 51417)
			{
				return;
			}
			A = R[1840];
			A &= 240;
			C = A >= 208;
			if (A == 208)
			{
				T = R[1838];
				C = Y >= T;
				_n = (_z = (byte)(Y - T));
				if (_z == 0)
				{
					Back();
					return;
				}
				continue;
			}
			A = R[1841];
			A &= 240;
			_n = (_z = A);
			if (A != 0)
			{
				From(51442);
				At_7C912();
				if (_to != 51442)
				{
					return;
				}
			}
			else
			{
				A = R[1841];
				C = A >= 15;
				_n = (_z = (byte)(A - 15));
				if (A == 15)
				{
					From(51455);
					At_7C9A5();
					if (_to != 51455)
					{
						return;
					}
					R[1839]++;
				}
				else
				{
					From(51464);
					SetAddressForSmallObject_7C927();
					if (_to != 51464)
					{
						return;
					}
				}
			}
			Y = R[1839];
			T = R[1838];
			C = Y >= T;
			_n = (_z = (byte)(Y - T));
			if (_z == 0)
			{
				break;
			}
		}
		Back();
	}

	private void At_7C912()
	{
		X = R[1841];
		A = R[1799];
		_n = (_z = A);
		From(51482);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void SetAddressForSmallObject_7C927()
	{
		X = R[1841];
		A = R[1799];
		_n = (_z = A);
		From(51503);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void SetRAMAddressForObject0E0F_7C944()
	{
		Y = R[1840];
		_n = (_z = Y);
		SetRamAddyForObject0E0F_7C947();
	}

	private void SetRamAddyForObject0E0F_7C947()
	{
		A = Y;
		Push(A);
		A = R[1815];
		A &= 3;
		Y = A;
		A = Read(51516 + Y);
		R[14] = A;
		A = Read(51520 + Y);
		R[15] = A;
		A = Pull();
		Y = A;
		_n = (_z = Y);
		Back();
	}

	private void At_7C95C()
	{
		From(51550);
		CheckForSkipObjectE0_7C988();
		if (_to == 51550)
		{
			At_7C95F();
		}
	}

	private void At_7C95F()
	{
		A = R[1840];
		A &= 15;
		C = false;
		Add(R[266]);
		R[266] = A;
		A &= 15;
		Push(A);
		A = R[1840];
		A &= 240;
		R[1840] = A;
		A = Pull();
		A |= R[1840];
		R[1840] = A;
		A = R[266];
		A >>= 1;
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		R[1815] = A;
		Back();
	}

	private void CheckForSkipObjectE0_7C988()
	{
		A = R[1840];
		A &= 240;
		C = A >= 224;
		_n = (_z = (byte)(A - 224));
		if (A == 224)
		{
			A = R[1840];
			A &= 3;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			R[266] = A;
			Y++;
			Y++;
			A = Read(Word(212) + Y);
			_n = (_z = A);
			R[1840] = A;
		}
		Back();
	}

	private void At_7C9A5()
	{
		X = 5;
		while (true)
		{
			A = R[(byte)(182 + X)];
			if (A == 0)
			{
				break;
			}
			X--;
			if (X >= 128)
			{
				X++;
				break;
			}
		}
		R[16] = X;
		A = R[1815];
		R[(byte)(60 + X)] = A;
		X = A;
		_n = (_z = X);
		From(51641);
		At_7C2A6();
		if (_to == 51641)
		{
			X = R[16];
			C = A >= 0;
			_n = (_z = A);
			if (A != 0)
			{
				R[(byte)(188 + X)] = (byte)((uint)(R[(byte)(188 + X)] >> 1) | (C ? 128u : 0u));
				A = R[1840];
				Push(A);
				A <<= 1;
				A <<= 1;
				A <<= 1;
				A <<= 1;
				C = false;
				AddOnly(3);
				R[(byte)(78 + X)] = A;
				A = Pull();
				A &= 240;
				C = false;
				Add(32);
				R[(byte)(42 + X)] = A;
				A = 1;
				R[(byte)(26 + X)] = A;
				R[(byte)(182 + X)] = A;
				R[(byte)(161 + X)] = A;
				R[1406 + X] = A;
				Y = R[1839];
				A = Read(Word(212) + Y);
				_n = (_z = A);
				R[(byte)(175 + X)] = A;
			}
			Back();
		}
	}

	private void At_7C9EE()
	{
		From(51696);
		SwapToPRG0_7FFC5();
		if (_to != 51696)
		{
			return;
		}
		A = 10;
		_n = (_z = A);
		R[128] = A;
		From(51703);
		LinksDisplayRoutine_7EBF0();
		if (_to != 51703)
		{
			return;
		}
		A = R[18];
		A &= 3;
		X = A;
		A = Read(51690 + X);
		Write(26991, A);
		A = R[1294];
		if (A == 0)
		{
			A = 15;
			Write(26991, A);
			A = 16;
			_n = (_z = A);
			From(51729);
			SwapCHR_7FFB1();
			if (_to != 51729)
			{
				return;
			}
			R[1846]++;
		}
		A = 4;
		_n = (_z = A);
		At_7CA17();
	}

	private void At_7CA17()
	{
		R[1829] = A;
		Back();
	}

	private void At_7CA1B()
	{
		From(51741);
		JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382();
	}

	private void At_7CA24()
	{
		X = 1;
		_n = (_z = X);
		do
		{
			From(51752);
			LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18();
			if (_to != 51752)
			{
				return;
			}
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		A = 0;
		R[1868] = A;
		R[1316] = A;
		R[1317] = A;
		R[222] = A;
		R[1165] = A;
		Y = 5;
		do
		{
			R[1475 + Y] = A;
			Y--;
		}
		while (Y < 128);
		R[1792]--;
		_z = R[1792];
		if (_z == 0)
		{
			A = 2;
			R[233] = A;
			A = 240;
			R[1281] = A;
			R[1830]++;
			R[1853]++;
			A = 9;
			_n = (_z = A);
			From(51804);
			At_7CA17();
			if (_to == 51804)
			{
				A = 0;
				_n = (_z = A);
				R[1909] = A;
				R[1910] = A;
				R[1878] = A;
				R[1877] = A;
				Back();
			}
		}
		else
		{
			A = 6;
			_n = (_z = A);
			R[1900] = A;
			At_7CA71();
		}
	}

	private void At_7CA71()
	{
		Back();
	}

	private void At_7CA72()
	{
		A = 0;
		R[1830] = A;
		A = R[247];
		A &= 16;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1281];
			_n = (_z = A);
			if (A != 0)
			{
				At_7CA71();
				return;
			}
		}
		At_7CF05();
	}

	private void At_7CA85()
	{
		A = R[247];
		A &= 48;
		A <<= 1;
		A <<= 1;
		R[0] = A;
		A = R[1860];
		A &= 48;
		A <<= 1;
		A <<= 1;
		C = A >= R[0];
		_n = (_z = (byte)(A - R[0]));
		if (A != R[0])
		{
			_n = R[0];
			_z = (byte)(R[0] & A);
			V = (R[0] & 0x40) != 0;
			if (V)
			{
				A = R[1951];
				C = A >= byte.MaxValue;
				if (A != byte.MaxValue)
				{
					R[1951]++;
				}
				X = 15;
				A = 0;
				do
				{
					R[(byte)(224 + X)] = A;
					X--;
				}
				while (X < 128);
				Y = 192;
				do
				{
					Write(1792 + Y, A);
					Y++;
				}
				while (Y != 0);
				A = R[1160];
				_n = (_z = A);
				if (A != 0)
				{
					A = 64;
					_n = (_z = A);
					R[1968] = A;
					At_7CF05();
					return;
				}
				R[1909] = A;
				R[1910] = A;
				R[1878] = A;
				R[1877] = A;
				From(51922);
				FUNCTIONCONVERT706And707ToRx5plusW_7CF30();
				if (_to != 51922)
				{
					return;
				}
				C = A >= 15;
				_n = (_z = (byte)(A - 15));
				if (A != 15)
				{
					A = 0;
					Y = 1;
					_n = (_z = Y);
				}
				else
				{
					From(51936);
					ResetNumberOfLivesTo3_7C358();
					if (_to != 51936)
					{
						return;
					}
					A = 0;
					R[1377] = A;
					R[1793] = A;
					R[1884] = A;
					A = 1;
					Y = 2;
					_n = (_z = Y);
				}
				R[1900] = A;
				R[1887] = Y;
			}
			else if (_n >= 128)
			{
				A = 16;
				R[239] = A;
				Y = 6;
				do
				{
					A = Read(26996 + Y);
					R[770 + Y] = A;
					Y--;
				}
				while (Y < 128);
				A = R[1160];
				A ^= 1;
				R[1160] = A;
				C = (A & 0x80) != 0;
				A <<= 1;
				Y = A;
				A = 250;
				_n = (_z = A);
				R[773 + Y] = A;
				Back();
				return;
			}
		}
		Back();
	}

	private void LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18()
	{
		A = Read(1923 + X);
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = true;
		Sub(1);
		_n = (_z = A);
		Write(1907 + X, A);
		Back();
	}

	private void At_7CB27()
	{
		A = 14;
		_n = (_z = A);
		R[1902] = A;
		From(52014);
		At_7C388();
		if (_to == 52014)
		{
			At_7C360();
		}
	}

	private void At_7CB35()
	{
		From(52023);
		SwapToSavedPRG_7FFC9();
		if (_to != 52023)
		{
			return;
		}
		Y = R[1864];
		C = Y >= byte.MaxValue;
		if (Y != byte.MaxValue)
		{
			A = R[1798];
			if (A == 0)
			{
				C = Y >= 0;
				_n = (_z = Y);
				if (Y == 0)
				{
					At_7CB59();
					return;
				}
			}
			A = R[1964];
			A |= R[1962];
			A |= R[1965];
			_n = (_z = A);
			if (A != 0)
			{
				At_7CB59();
				return;
			}
			From(52056);
			MuteMusicWhenLoadingBetweenAreas_7D03D();
			if (_to == 52056)
			{
				At_7CB59();
			}
			return;
		}
		Y = R[1798];
		A = R[115];
		C = A >= Read(52018 + Y);
		A = 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		R[0] = A;
		A = R[1379];
		C = true;
		SubOnly(4);
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(R[0]);
		Y = A;
		A = Read(33801 + Y);
		Y = 62;
		Write(27262 + Y, A);
		A = R[115];
		Write(27136 + Y, A);
		A = R[116];
		_n = (_z = A);
		Write(27199 + Y, A);
		From(52282);
		At_7CB59();
		if (_to == 52282)
		{
			A = 0;
			_n = (_z = A);
			R[1887] = A;
			At_7CC40();
		}
	}

	private void At_7CB59()
	{
		A = Read(27199 + Y);
		A &= 192;
		C = (A & 0x80) != 0;
		A <<= 1;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		R[0] = A;
		A = Y;
		C = true;
		Sub(R[0]);
		R[1864] = A;
		A = Read(27136 + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		if (C)
		{
			A = 0;
			_n = (_z = A);
			R[2011] = A;
			From(52087);
			GetAreaCodeEnterCodeAndDirection_7CC97();
			if (_to == 52087)
			{
				A = R[1864];
				C = true;
				SubOnly(44);
				A >>= 1;
				R[1387] = A;
				A = R[1864];
				C = true;
				Sub(52);
				R[1388] = A;
				A = R[1798];
				R[1802] = A;
				A = Read(27325 + Y);
				Push(A);
				A &= 3;
				_z = A;
				R[1798] = A;
				if (_z != 0)
				{
					A = R[1387];
					C = false;
					Add(4);
					R[1387] = A;
				}
				A = Pull();
				A >>= 1;
				C = (A & 1) != 0;
				A >>= 1;
				A &= 7;
				_z = A;
				R[1799] = A;
				if (_z == 0)
				{
					R[1801]++;
				}
				A = 0;
				_n = (_z = A);
				R[1846] = A;
				Back();
			}
			return;
		}
		A = R[1798];
		A |= R[1799];
		A |= R[1864];
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1964];
			_n = (_z = A);
			if (A == 0)
			{
				A = 4;
				_n = (_z = A);
				R[1887] = A;
			}
		}
		From(52175);
		GetAreaCodeEnterCodeAndDirection_7CC97();
		if (_to != 52175)
		{
			return;
		}
		A = Read(27325 + Y);
		A &= 96;
		if (A != 0)
		{
			A &= 32;
			if (A == 0)
			{
				A = R[1378];
				C = A >= 4;
				if (A >= 4)
				{
					A >>= 1;
					C = (A & 1) != 0;
					A >>= 1;
				}
				A &= 1;
				A ^= 1;
				_z = A;
				R[1793] = A;
				if (_z != 0)
				{
					A = 3;
				}
				R[1884] = A;
			}
			else
			{
				A = 1;
				R[1793] = A;
				A = R[1887];
				C = A >= 1;
				_n = (_z = (byte)(A - 1));
				if (A == 1)
				{
					R[1884] = A;
					From(52233);
					At_7CC50();
					if (_to == 52233)
					{
						A = 17;
						_n = (_z = A);
						At_7CC85();
					}
					return;
				}
			}
		}
		R[1846]++;
		_n = (_z = R[1846]);
		At_7CC40();
	}

	private void At_7CC40()
	{
		A = Read(27325 + Y);
		A &= 32;
		if (A == 0)
		{
			A = R[1884];
			if (A != 0)
			{
				C = A >= 3;
				_n = (_z = (byte)(A - 3));
				if (A != 3)
				{
					At_7CC50();
					return;
				}
			}
		}
		A = Read(27325 + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (!C)
		{
			At_7CC88();
			return;
		}
		A = 1;
		_n = (_z = A);
		R[1884] = A;
		At_7CC50();
	}

	private void At_7CC50()
	{
		A &= 1;
		R[1793] = A;
		A = 112;
		R[77] = A;
		X = 11;
		R[1844] = X;
		X = 6;
		R[1845] = X;
		X = 0;
		R[253] = X;
		R[1836] = X;
		X = R[1884];
		R[59] = X;
		R[1834] = X;
		X--;
		R[1842] = X;
		X++;
		X++;
		R[1843] = X;
		A = Read(27325 + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		A = 18;
		_n = (_z = A);
		if (!C)
		{
			At_7CC85();
			return;
		}
		A = 12;
		_n = (_z = A);
		At_7CC85();
	}

	private void At_7CC85()
	{
		R[1846] = A;
		At_7CC88();
	}

	private void At_7CC88()
	{
		Back();
	}

	private void GetAreaCodeEnterCodeAndDirection_7CC97()
	{
		A = Read(27262 + Y);
		Push(A);
		A &= 63;
		R[1377] = A;
		A = Pull();
		C = (A & 0x80) != 0;
		A <<= 1;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		A &= 3;
		R[1884] = A;
		A &= 1;
		_n = (_z = A);
		R[1793] = A;
		Back();
	}

	private void GoOutside_7CCB3()
	{
		do
		{
			A = 0;
			R[1801] = A;
			R[1883] = A;
			Y = R[1864];
			A = Read(27136 + Y);
			if (A != 0)
			{
				break;
			}
			A = 61;
			T = Read(27199 + Y);
			C = A >= T;
			_z = (byte)(A - T);
			if (_z != 0)
			{
				A = 102;
				continue;
			}
			A = 81;
			break;
		}
		while (A == 0);
		A &= 127;
		R[115] = A;
		A = Read(27199 + Y);
		A &= 63;
		R[116] = A;
		A = Read(27325 + Y);
		A &= 64;
		_n = (_z = A);
		if (A != 0)
		{
			X = R[1378];
			if (X < 4)
			{
				R[116]++;
				X = R[95];
				A = Read(27136 + Y);
				C = (A & 0x80) != 0;
				A <<= 1;
				if (C)
				{
					X = R[1378];
				}
				X--;
				_n = (_z = X);
				if (X != 0)
				{
					R[116]--;
					R[116]--;
					_n = (_z = R[116]);
				}
			}
			else
			{
				R[115]++;
				X = R[95];
				A = Read(27136 + Y);
				C = (A & 0x80) != 0;
				A <<= 1;
				if (C)
				{
					A = R[1378];
					A >>= 1;
					C = (A & 1) != 0;
					A >>= 1;
					X = A;
				}
				X--;
				_n = (_z = X);
				if (X != 0)
				{
					R[115]--;
					R[115]--;
					_n = (_z = R[115]);
				}
			}
		}
		From(52475);
		SwapToPRG0_7FFC5();
		if (_to == 52475)
		{
			At_7CF05();
		}
	}

	private void At_7CD19()
	{
		From(52507);
		At_7D15C();
		if (_to == 52507)
		{
			From(52510);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void At_7CD40()
	{
		Y = R[1799];
		A = Read(50359 + Y);
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A == 1)
		{
			Y = R[1798];
			_n = (_z = Y);
			if (Y != 0)
			{
				Y--;
				if (Y == 0)
				{
					Y = R[1802];
					_n = (_z = Y);
					if (Y == 0)
					{
						goto IL_00f1;
					}
				}
				A = 2;
				_n = (_z = A);
			}
		}
		goto IL_00f1;
		IL_00f1:
		R[1897] = A;
		From(52574);
		SwapPRG_7FFCC();
		if (_to != 52574)
		{
			return;
		}
		A = R[1897];
		Y = R[1799];
		if (Y >= 3)
		{
			A = R[1798];
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			AddOnly(R[1388]);
			Y = A;
			A = Read(52522 + Y);
			R[1803] = A;
		}
		A <<= 1;
		R[1902] = A;
		Y = R[1799];
		if (Y == 0)
		{
			A = R[1798];
			if (A == 1)
			{
				Y = 4;
			}
		}
		A = Read(50365 + Y);
		Y = A;
		A = Read(52515 + Y);
		R[0] = A;
		A = Read(52516 + Y);
		R[1] = A;
		Y = 0;
		do
		{
			A = Read(34976 + Y);
			Write(28672 + Y, A);
			Y++;
		}
		while (Y != 0);
		do
		{
			A = Read(35232 + Y);
			Write(28928 + Y, A);
			Y++;
		}
		while (Y != 0);
		do
		{
			A = Read(35488 + Y);
			Write(29184 + Y, A);
			Y++;
		}
		while (Y != 0);
		do
		{
			A = Read(35744 + Y);
			Write(29440 + Y, A);
			Y++;
		}
		while (Y != 0);
		X = R[1798];
		A = Read(52519 + X);
		X = A;
		A = Read(34056 + X);
		R[2] = A;
		A = Read(34057 + X);
		R[3] = A;
		do
		{
			A = Read(Word(2) + Y);
			Write(31744 + Y, A);
			Y++;
		}
		while (Y != 0);
		R[3]++;
		do
		{
			A = Read(Word(2) + Y);
			Write(32000 + Y, A);
			Y++;
		}
		while (Y != 0);
		R[3]++;
		do
		{
			A = Read(Word(2) + Y);
			Write(32256 + Y, A);
			Y++;
		}
		while (Y != 0);
		R[3]++;
		do
		{
			A = Read(Word(2) + Y);
			Write(32512 + Y, A);
			Y++;
		}
		while (Y < 128);
		Y = 0;
		do
		{
			A = Read(Word(0) + Y);
			Write(27136 + Y, A);
			Y++;
		}
		while (Y != 0);
		R[1]++;
		do
		{
			A = Read(Word(0) + Y);
			Write(27392 + Y, A);
			Y++;
		}
		while (Y != 0);
		R[1]++;
		do
		{
			A = Read(Word(0) + Y);
			Write(27648 + Y, A);
			Y++;
		}
		while (Y != 88);
		Y = 0;
		do
		{
			A = Read(32782 + Y);
			Write(31001 + Y, A);
			Y++;
		}
		while (Y < 224);
		A = R[1799];
		if (A >= 3)
		{
			A = R[1798];
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			AddOnly(R[1388]);
			Y = A;
			A = Read(52533 + Y);
			Y = A;
			if (A != 96)
			{
				Push(A);
				Push(A);
				X = 0;
				do
				{
					A = Read(33904 + Y);
					Write(31001 + X, A);
					Y++;
					X++;
				}
				while (X < 16);
				A = Pull();
				Y = A;
				while (true)
				{
					A = Read(48896 + Y);
					Write(31001 + X, A);
					Y++;
					X++;
					A = Y;
					A &= 15;
					if (A == 0)
					{
						A = Y;
						C = true;
						SubOnly(16);
						Y = A;
						if (X >= 128)
						{
							break;
						}
					}
				}
				A = Pull();
			}
			A >>= 1;
			A >>= 1;
			Y = A;
			X = 0;
			do
			{
				A = Read(34008 + Y);
				Write(31173 + X, A);
				Write(31189 + X, A);
				Y++;
				X++;
			}
			while (X < 4);
		}
		A = 0;
		R[0] = A;
		A = 148;
		R[1] = A;
		A = R[1799];
		if (A == 4)
		{
			A = 0;
			R[0] = A;
			A = 169;
			R[1] = A;
		}
		A = 0;
		R[2] = A;
		A = 109;
		R[3] = A;
		A = 161;
		R[4] = A;
		A = 2;
		R[5] = A;
		Y = 0;
		do
		{
			A = Read(Word(0) + Y);
			Write(Word(2) + Y, A);
			A = R[0];
			C = false;
			Add(1);
			R[0] = A;
			A = R[1];
			AddOnly(0);
			R[1] = A;
			A = R[2];
			C = false;
			Add(1);
			R[2] = A;
			A = R[3];
			AddOnly(0);
			R[3] = A;
			A = R[4];
			C = true;
			Sub(1);
			R[4] = A;
			A = R[5];
			Sub(0);
			R[5] = A;
			A |= R[4];
		}
		while (A != 0);
		Y = R[1799];
		Y--;
		C = Y >= 2;
		if (Y < 2)
		{
			Y = R[1387];
			Y--;
			C = Y >= 6;
			if (Y < 6)
			{
				A = Y;
				C = (A & 0x80) != 0;
				A <<= 1;
				Y = A;
				A = Read(38436 + Y);
				R[0] = A;
				A = Read(38437 + Y);
				R[1] = A;
				Y = 19;
				do
				{
					A = Read(Word(0) + Y);
					Write(28130 + Y, A);
					Y--;
				}
				while (Y < 128);
			}
		}
		Y = R[1799];
		if (Y == 0)
		{
			A = R[1801];
			_n = (_z = A);
			if (A != 0)
			{
				At_7CF05();
				return;
			}
			A = 6;
		}
		else
		{
			A = 7;
		}
		R[1846] = A;
		A = 1;
		C = Y >= 2;
		_n = (_z = (byte)(Y - 2));
		if (Y == 2)
		{
			Y = R[1387];
			C = Y >= 7;
			_n = (_z = (byte)(Y - 7));
			if (Y == 7)
			{
				A = 8;
				_n = (_z = A);
			}
		}
		R[1887] = A;
		Back();
	}

	private void At_7CF05()
	{
		R[1846]++;
		_n = (_z = R[1846]);
		Back();
	}

	private void LCF21SaveGameWhenChooseSAVEwhenDeadMaybe_7CF21()
	{
		A = 5;
		_n = (_z = A);
		From(53029);
		SwapPRG_7FFCC();
		if (_to != 53029)
		{
			return;
		}
		From(53032);
		Go(47562);
		if (_to == 53032)
		{
			From(53035);
			SwapToSavedPRG_7FFC9();
			if (_to == 53035)
			{
				R[1848]++;
				_n = (_z = R[1848]);
				Back();
			}
		}
	}

	private void FUNCTIONCONVERT706And707ToRx5plusW_7CF30()
	{
		A = R[1798];
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(R[1798]);
		Add(R[1799]);
		_n = (_z = A);
		Back();
	}

	private void At_7CF3C()
	{
		From(53054);
		SwapToSavedPRG_7FFC9();
		if (_to == 53054)
		{
			From(53057);
			JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382();
		}
	}

	private void TakeSideExit_7CF4C()
	{
		From(53070);
		RemoveAllSprites_7D24C();
		if (_to != 53070)
		{
			return;
		}
		From(53073);
		SwapToSavedPRG_7FFC9();
		if (_to != 53073)
		{
			return;
		}
		A = R[1377];
		Y = R[1799];
		if (Y == 0 && A >= 29)
		{
			A = 0;
		}
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(R[59]);
		Y = A;
		A = Read(27388 + Y);
		Push(A);
		A &= 252;
		if (A == 252)
		{
			A = Pull();
			A &= 3;
			C = false;
			Add(R[1864]);
			R[1864] = A;
			Y = 0;
			R[2047] = Y;
			R[1513] = Y;
			Y = 144;
			Write(16384, Y);
			A = 1;
			Y = R[1799];
			_n = (_z = Y);
			if (Y != 0)
			{
				From(53135);
				MuteMusicWhenLoadingBetweenAreas_7D03D();
				if (_to != 53135)
				{
					return;
				}
				Y = 0;
				R[1799] = Y;
				R[1801]++;
				A = 0;
				_n = (_z = A);
			}
			else
			{
				Y = 4;
				R[1513] = Y;
				Y = R[1798];
				_n = (_z = Y);
				if (Y == 0)
				{
					Y = R[1377];
					_n = (_z = Y);
					if (Y == 0)
					{
						R[1513] = Y;
						At_7CFF8();
						return;
					}
				}
			}
			At_7CFF8();
			return;
		}
		A >>= 1;
		A >>= 1;
		R[1377] = A;
		A = Pull();
		X = R[1796];
		if (X == 0)
		{
			A &= 3;
			R[1884] = A;
		}
		A &= 1;
		R[1793] = A;
		A = R[1377];
		C = A >= 36;
		_n = (_z = (byte)(A - 36));
		if (A >= 36)
		{
			At_7CFEC();
			return;
		}
		A = R[1883];
		_n = (_z = A);
		if (A == 0)
		{
			At_7CFEC();
			return;
		}
		C = false;
		Add(4);
		R[1884] = A;
		R[1883]--;
		_n = (_z = R[1883]);
		if (_z != 0)
		{
			At_7CFEC();
			return;
		}
		A = R[1387];
		C = A >= 7;
		_n = (_z = (byte)(A - 7));
		if (A == 7)
		{
			At_7CFEC();
			return;
		}
		From(53223);
		MuteMusicWhenLoadingBetweenAreas_7D03D();
		if (_to == 53223)
		{
			A = 2;
			_n = (_z = A);
			if (A != 0)
			{
				At_7CFF3();
			}
			else
			{
				At_7CFEC();
			}
		}
	}

	private void At_7CFEC()
	{
		X = R[1796];
		_n = (_z = X);
		if (X != 0)
		{
			At_7CFF6();
			return;
		}
		A = 0;
		_n = (_z = A);
		At_7CFF3();
	}

	private void At_7CFF3()
	{
		R[1887] = A;
		At_7CFF6();
	}

	private void At_7CFF6()
	{
		A = 7;
		_n = (_z = A);
		At_7CFF8();
	}

	private void At_7CFF8()
	{
		R[1846] = A;
		Back();
	}

	private void TakeDoorExit_7CFFC()
	{
		From(53246);
		SwapToSavedPRG_7FFC9();
		if (_to == 53246)
		{
			A = R[1377];
			_n = (_z = A);
			At_7D002();
		}
	}

	private void At_7D000()
	{
		Add(Read(Word((byte)(5 + X))));
		_n = (_z = A);
		At_7D002();
	}

	private void At_7D002()
	{
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		AddOnly(R[59]);
		Y = A;
		A = Read(34839 + Y);
		A &= 252;
		A >>= 1;
		A >>= 1;
		R[1377] = A;
		A = Read(34839 + Y);
		A &= 3;
		R[1884] = A;
		A &= 1;
		R[1793] = A;
		A = R[1883];
		C = false;
		Add(4);
		X = A;
		_n = (_z = X);
		From(53287);
		At_7C690();
		if (_to != 53287)
		{
			return;
		}
		From(53290);
		At_7CFEC();
		if (_to != 53290)
		{
			return;
		}
		X = R[1883];
		X--;
		_n = (_z = X);
		if (X != 0)
		{
			At_7D041();
			return;
		}
		A = R[1387];
		C = A >= 7;
		_n = (_z = (byte)(A - 7));
		if (A == 7)
		{
			At_7D041();
			return;
		}
		A = 8;
		_n = (_z = A);
		R[1887] = A;
		MuteMusicWhenLoadingBetweenAreas_7D03D();
	}

	private void MuteMusicWhenLoadingBetweenAreas_7D03D()
	{
		A = 128;
		_n = (_z = A);
		R[235] = A;
		At_7D041();
	}

	private void At_7D041()
	{
		Back();
	}

	private void At_7D042()
	{
		A = 2;
		_n = (_z = A);
		From(53318);
		SwapCHR_7FFB1();
		if (_to == 53318)
		{
			From(53321);
			EraseNameTables0and1SetScrollTo00_7D266();
			if (_to == 53321)
			{
				At_7CF05();
			}
		}
	}

	private void At_7D04D()
	{
		A = 6;
		_n = (_z = A);
		From(53329);
		SwapCHR_7FFB1();
		if (_to == 53329)
		{
			From(53332);
			JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382();
		}
	}

	private void SetPPUMacroForPalettes_7D05B()
	{
		Y = 3;
		A = Read(Word(212) + Y);
		A >>= 1;
		A >>= 1;
		A &= 48;
		R[0] = A;
		A = Read(Word(212) + Y);
		A <<= 1;
		A &= 112;
		if (A == 16)
		{
			X = R[1799];
			if (X == 0)
			{
				X = R[1925];
				if (X == 0)
				{
					A = 64;
					R[0] = A;
					A <<= 1;
				}
			}
		}
		X = A;
		Y = 0;
		A = 63;
		R[770] = A;
		R[771] = Y;
		do
		{
			A = Read(31001 + X);
			R[773 + Y] = A;
			X++;
			Y++;
		}
		while (Y < 16);
		X = R[0];
		do
		{
			A = Read(31145 + X);
			if (A == byte.MaxValue)
			{
				A = R[773];
				R[1873] = A;
			}
			R[773 + Y] = A;
			X++;
			Y++;
			C = Y >= 32;
		}
		while (Y < 32);
		R[772] = Y;
		A = byte.MaxValue;
		R[773 + Y] = A;
		R[1853]++;
		_n = (_z = R[1853]);
		Back();
	}

	private void At_7D0B8()
	{
		A = 3;
		_n = (_z = A);
		At_7D11A();
	}

	private void At_7D0FC()
	{
		From(53502);
		SwapToPRG0_7FFC5();
		if (_to != 53502)
		{
			return;
		}
		A = 128;
		R[1871] = A;
		R[1872] = A;
		Y = R[769];
		_n = (_z = Y);
		From(53516);
		Go(38568);
		if (_to == 53516)
		{
			A = 64;
			R[1871] = A;
			Y = R[769];
			_n = (_z = Y);
			From(53527);
			Go(38568);
			if (_to == 53527)
			{
				A = 7;
				_n = (_z = A);
				At_7D11A();
			}
		}
	}

	private void At_7D11A()
	{
		R[1853]++;
		_n = (_z = R[1853]);
		At_7D158();
	}

	private void At_7D120()
	{
		while (true)
		{
			From(53538);
			SwapToPRG0_7FFC5();
			if (_to != 53538)
			{
				return;
			}
			From(53541);
			Go(39428);
			if (_to != 53541)
			{
				return;
			}
			From(53544);
			SwapToSavedPRG_7FFC9();
			if (_to != 53544)
			{
				return;
			}
			X = 5;
			do
			{
				R[16] = X;
				A = R[(byte)(182 + X)];
				if (A == 0)
				{
					X = A;
					_n = (_z = X);
					From(53556);
					At_7D625();
					if (_to != 53556)
					{
						return;
					}
				}
				X--;
			}
			while (X < 128);
			A = R[1856];
			if (A != 0)
			{
				C = A >= 5;
				_n = (_z = (byte)(A - 5));
				if (A == 5)
				{
					break;
				}
				if (A != 5)
				{
					continue;
				}
			}
			R[1826]--;
			_n = R[1826];
			if (_n >= 128)
			{
				R[1846]++;
			}
			break;
		}
		A = 2;
		_n = (_z = A);
		At_7D158();
	}

	private void At_7D150()
	{
		R[1846]++;
		A = 8;
		_n = (_z = A);
		At_7D158();
	}

	private void At_7D158()
	{
		R[1829] = A;
		Back();
	}

	private void At_7D15C()
	{
		A = R[1848];
		T = R[1849];
		C = A >= T;
		_n = (_z = (byte)(A - T));
		R[1849] = A;
		if (_z != 0)
		{
			At_7D195();
		}
		else
		{
			Back();
		}
	}

	private void At_7D168()
	{
		A = R[1846];
		T = R[1847];
		C = A >= T;
		_n = (_z = (byte)(A - T));
		R[1847] = A;
		if (_z != 0)
		{
			At_7D18D();
		}
		else
		{
			Back();
		}
	}

	private void At_7D174()
	{
		A = R[1900];
		T = R[1901];
		C = A >= T;
		_n = (_z = (byte)(A - T));
		R[1901] = A;
		if (_z == 0)
		{
			At_7D19A();
			return;
		}
		From(53633);
		RemoveAllSprites_7D24C();
		if (_to == 53633)
		{
			A = R[1900];
			Y = 0;
			_n = (_z = Y);
			R[1852] = Y;
			R[1846] = Y;
			At_7D18D();
		}
	}

	private void At_7D18D()
	{
		Y = 0;
		_n = (_z = Y);
		R[1851] = Y;
		R[1848] = Y;
		At_7D195();
	}

	private void At_7D195()
	{
		Y = 0;
		_n = (_z = Y);
		R[1853] = Y;
		At_7D19A();
	}

	private void At_7D19A()
	{
		Back();
	}

	private void ApplyGravityMotion_7D19B()
	{
		Y = 0;
		A = R[1405 + X];
		if (A >= 128)
		{
			Y--;
		}
		R[7] = Y;
		C = false;
		Add(R[(byte)(41 + X)]);
		R[(byte)(41 + X)] = A;
		A = R[(byte)(25 + X)];
		AddOnly(R[7]);
		R[(byte)(25 + X)] = A;
		A = R[998 + X];
		C = false;
		Add(R[0]);
		R[998 + X] = A;
		A = R[1405 + X];
		Add(0);
		R[1405 + X] = A;
		C = A >= R[2];
		_n = (_z = (byte)(A - R[2]));
		if (A == R[2])
		{
			R[1405 + X] = A;
			A = 0;
			_n = (_z = A);
			R[998 + X] = A;
		}
		Back();
	}

	private void XYMovementsRoutine_7D1CE()
	{
		A = R[(byte)(112 + X)];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		R[1] = A;
		A = R[(byte)(112 + X)];
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		if (A >= 8)
		{
			A |= 240;
		}
		R[0] = A;
		Y = 0;
		_n = A;
		if (_n >= 128)
		{
			Y--;
		}
		R[2] = Y;
		A = R[982 + X];
		C = false;
		Add(R[1]);
		R[982 + X] = A;
		A = 0;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		Push(A);
		_c = (A & 1) != 0;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		C = _c;
		A = R[(byte)(77 + X)];
		Add(R[0]);
		R[(byte)(77 + X)] = A;
		A = R[(byte)(59 + X)];
		Add(R[2]);
		_n = (_z = A);
		R[(byte)(59 + X)] = A;
		At_7D247();
	}

	private void At_7D20A()
	{
		A = R[1405 + X];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		R[1] = A;
		A = R[1405 + X];
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		if (A >= 8)
		{
			A |= 240;
		}
		R[0] = A;
		Y = 0;
		_n = A;
		if (_n >= 128)
		{
			Y--;
		}
		R[2] = Y;
		A = R[998 + X];
		C = false;
		Add(R[1]);
		R[998 + X] = A;
		A = 0;
		_c = (A & 0x80) != 0;
		A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
		C = _c;
		Push(A);
		_c = (A & 1) != 0;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		C = _c;
		A = R[41 + X];
		Add(R[0]);
		R[41 + X] = A;
		A = R[(byte)(25 + X)];
		Add(R[2]);
		_n = (_z = A);
		R[(byte)(25 + X)] = A;
		At_7D247();
	}

	private void At_7D247()
	{
		A = Pull();
		C = false;
		Add(R[0]);
		_n = (_z = A);
		Back();
	}

	private void RemoveAllSprites_7D24C()
	{
		Y = 0;
		_n = (_z = Y);
		if (Y == 0)
		{
			At_7D252();
		}
		else
		{
			RemoveAllSpritesExceptSprite0_7D250();
		}
	}

	private void RemoveAllSpritesExceptSprite0_7D250()
	{
		Y = 4;
		_n = (_z = Y);
		At_7D252();
	}

	private void At_7D252()
	{
		A = 248;
		do
		{
			R[512 + Y] = A;
			Y++;
			Y++;
			Y++;
			Y++;
			_n = (_z = Y);
		}
		while (Y != 0);
		Back();
	}

	private void At_7D25E()
	{
		From(53856);
		At_7D27D();
		if (_to == 53856)
		{
			EraseNameTable1_7D261();
		}
	}

	private void EraseNameTable1_7D261()
	{
		A = 36;
		_n = (_z = A);
		EraseNameTable0_7D263();
	}

	private void EraseNameTable0_7D263()
	{
		Y = Read(8194);
		Y = 48;
		Write(8192, Y);
		Y = 0;
		Write(8198, A);
		Write(8198, Y);
		X = 3;
		A = 244;
		while (true)
		{
			Write(8199, A);
			Y++;
			if (Y == 0)
			{
				X--;
				if (X == 0)
				{
					break;
				}
			}
		}
		do
		{
			Write(8199, A);
			Y++;
			C = Y >= 192;
		}
		while (Y != 192);
		A = 0;
		do
		{
			Write(8199, A);
			Y++;
			_n = (_z = Y);
		}
		while (Y != 0);
		At_7D2EB();
	}

	private void EraseNameTables0and1SetScrollTo00_7D266()
	{
		From(53864);
		EraseNameTable1_7D261();
		if (_to == 53864)
		{
			At_7D269();
		}
	}

	private void At_7D269()
	{
		A = 32;
		_n = (_z = A);
		From(53869);
		EraseNameTable0_7D263();
		if (_to == 53869)
		{
			A = 0;
			_n = (_z = A);
			R[252] = A;
			R[253] = A;
			R[1862] = A;
			Write(8197, A);
			Write(8197, A);
			At_7D27D();
		}
	}

	private void At_7D27D()
	{
		R[1853]++;
		_n = (_z = R[1853]);
		Back();
	}

	private void ResetMemoryRanges_7D281()
	{
		X = 0;
		A = X;
		do
		{
			Write(1792 + X, A);
			X--;
		}
		while (X != 0);
		X = 0;
		A = X;
		do
		{
			R[1536 + X] = A;
			X--;
			_n = (_z = X);
		}
		while (X != 0);
		At_7D293();
	}

	private void At_7D293()
	{
		X = 0;
		A = X;
		do
		{
			R[1280 + X] = A;
			X--;
			_n = (_z = X);
		}
		while (X != 0);
		SetMemory3004FFAnd00DFToZero_7D29C();
	}

	private void SetMemory3004FFAnd00DFToZero_7D29C()
	{
		X = 0;
		A = X;
		do
		{
			R[1024 + X] = A;
			X--;
		}
		while (X != 0);
		X = 0;
		A = X;
		do
		{
			R[768 + X] = A;
			X--;
		}
		while (X != 0);
		X = 223;
		do
		{
			R[X] = A;
			X--;
			C = X >= byte.MaxValue;
			_n = (_z = (byte)(X - 255));
		}
		while (X != byte.MaxValue);
		R[770] = X;
		R[867] = X;
		Back();
	}

	private void At_7D2EB()
	{
		Back();
	}

	private void At_7D2EC()
	{
		Round_7D2EC(0);
	}

	private void At_7D323()
	{
		Round_7D2EC(1);
	}

	private void Round_7D2EC(int at)
	{
		if (at == 0)
		{
			goto IL_000b;
		}
		if (at != 1)
		{
			return;
		}
		goto IL_021c;
		IL_000b:
		Y = 0;
		A = Read(Word(0) + Y);
		C = A >= byte.MaxValue;
		_n = (_z = (byte)(A - 255));
		if (A == byte.MaxValue)
		{
			At_7D2EB();
			return;
		}
		if (A == 76)
		{
			Y++;
			A = Read(Word(0) + Y);
			X = A;
			Y++;
			A = Read(Word(0) + Y);
			R[1] = A;
			R[0] = X;
			Y = 0;
			A = Read(Word(0) + Y);
		}
		X = Read(8194);
		Write(8198, A);
		Y++;
		A = Read(Word(0) + Y);
		Write(8198, A);
		Y++;
		A = Read(Word(0) + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		Push(A);
		A = R[255];
		A |= 4;
		if (!C)
		{
			A &= 251;
		}
		Write(8192, A);
		goto IL_021c;
		IL_021c:
		A = Pull();
		C = (A & 0x80) != 0;
		A <<= 1;
		if (C)
		{
			A |= 2;
			Y++;
		}
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		X = A;
		do
		{
			if (!C)
			{
				Y++;
			}
			A = Read(Word(0) + Y);
			Write(8199, A);
			X--;
		}
		while (X != 0);
		Y++;
		A = Y;
		C = false;
		Add(R[0]);
		R[0] = A;
		if (C)
		{
			R[1]++;
		}
		goto IL_000b;
	}

	private void ControllersInput_7D346()
	{
		do
		{
			From(54088);
			ControllersInputCapture_7D367();
			if (_to != 54088)
			{
				return;
			}
			A = R[245];
			_n = (_z = A);
			R[0] = A;
			From(54095);
			ControllersInputCapture_7D367();
			if (_to != 54095)
			{
				return;
			}
			A = R[245];
			C = A >= R[0];
			_n = (_z = (byte)(A - R[0]));
		}
		while (A != R[0]);
		X = 1;
		do
		{
			A = R[(byte)(245 + X)];
			Y = A;
			A ^= R[(byte)(247 + X)];
			A &= R[(byte)(245 + X)];
			R[(byte)(245 + X)] = A;
			R[(byte)(247 + X)] = Y;
			X--;
			_n = (_z = X);
		}
		while (X < 128);
		Back();
	}

	private void ControllersInputCapture_7D367()
	{
		X = 1;
		Write(16406, X);
		X--;
		Write(16406, X);
		X = 8;
		do
		{
			A = Read(16406);
			C = (A & 1) != 0;
			A >>= 1;
			R[245] = (byte)((uint)(R[245] << 1) | (C ? 1u : 0u));
			A = Read(16407);
			C = (A & 1) != 0;
			A >>= 1;
			_c = (R[246] & 0x80) != 0;
			R[246] = (byte)((uint)(R[246] << 1) | (C ? 1u : 0u));
			C = _c;
			X--;
			_n = (_z = X);
		}
		while (X != 0);
		Back();
	}

	private void JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382()
	{
		A = R[1853];
		_n = (_z = A);
		PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
	}

	private void PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385()
	{
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Pull();
		R[12] = A;
		A = Pull();
		R[13] = A;
		Y++;
		A = Read(Word(12) + Y);
		R[14] = A;
		Y++;
		A = Read(Word(12) + Y);
		_n = (_z = A);
		R[15] = A;
		Go(Word(14));
	}

	private void CheckIfLinkDied0494Linkdeath_7D3CC()
	{
		A = R[1172];
		_n = (_z = A);
		if (A != 0)
		{
			X = R[1292];
			_n = (_z = X);
			if (X == 0)
			{
				R[1172] = X;
				X++;
				R[236] = X;
				A = 2;
				R[1900] = A;
				A = 0;
				_n = (_z = A);
				Write(8193, A);
				At_7E18A();
				return;
			}
		}
		From(54251);
		SwapToPRG0_7FFC5();
		if (_to != 54251)
		{
			return;
		}
		From(54254);
		Go(36291);
		if (_to != 54254)
		{
			return;
		}
		A = R[18];
		A &= 1;
		X = A;
		A = Read(1804 + X);
		if (A != 0)
		{
			T = (byte)(Read(1804 + X) - 1);
			Write(1804 + X, T);
			A = Read(1923 + X);
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			C = true;
			SubOnly(1);
			R[0] = A;
			A = Read(1907 + X);
			C = false;
			Add(2);
			if (C || A >= R[0])
			{
				A = 0;
				Write(1804 + X, A);
				A = R[0];
			}
			Write(1907 + X, A);
			A = R[1871];
			A |= Read(54218 + X);
			R[1871] = A;
			A = R[2043];
			if (A != 16)
			{
				A = 16;
				R[239] = A;
			}
		}
		A = R[1878];
		A |= R[1877];
		if (A != 0)
		{
			Y = 10;
			A = R[1878];
			X = R[1877];
			if (X == 0 && A < 10)
			{
				Y = 1;
			}
			R[0] = Y;
			C = true;
			Sub(R[0]);
			R[1878] = A;
			if (!C)
			{
				R[1877]--;
			}
			A = R[1910];
			C = false;
			Add(R[0]);
			R[1910] = A;
			A = R[1909];
			Add(0);
			R[1909] = A;
			A = R[2043];
			if (A != 16)
			{
				A = 16;
				R[239] = A;
			}
			goto IL_0591;
		}
		A = R[1512];
		if (A != 0)
		{
			R[1512]--;
			A = R[1910];
			A |= R[1909];
			if (A != 0)
			{
				A = R[1910];
				C = true;
				Sub(1);
				R[1910] = A;
				A = R[1909];
				Sub(0);
				R[1909] = A;
				A = R[2043];
				if (A != 16)
				{
					A = 16;
					R[239] = A;
				}
				goto IL_0591;
			}
		}
		goto IL_05c5;
		IL_0b37:
		A = R[1846];
		C = A >= 11;
		_n = (_z = (byte)(A - 11));
		if (A == 11)
		{
			R[1831]++;
			R[1833]++;
			_n = (_z = R[1833]);
		}
		Go(39398);
		return;
		IL_0591:
		A = R[1871];
		A |= 64;
		R[1871] = A;
		goto IL_05c5;
		IL_05c5:
		A = R[1868];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A < 2)
		{
			do
			{
				T = Screen.AfterCounters();
				V = (T & 0x40) != 0;
			}
			while (!V);
			A = R[255];
			A |= R[1862];
			R[255] = A;
			X = R[253];
			Y = 16;
			do
			{
				Y--;
				_n = (_z = Y);
			}
			while (Y != 0);
			Write(8192, A);
			Write(8197, X);
			Write(8197, Y);
		}
		From(54480);
		Go(38541);
		if (_to != 54480)
		{
			return;
		}
		A = R[1381];
		C = A >= 32;
		_n = (_z = (byte)(A - 32));
		if (A < 32)
		{
			A = R[2043];
			C = A >= 16;
			_n = (_z = (byte)(A - 16));
			if (A < 16)
			{
				A = R[2044];
				C = A >= 64;
				_n = (_z = (byte)(A - 64));
				if (A != 64)
				{
					A = R[2046];
					C = A >= 2;
					_n = (_z = (byte)(A - 2));
					if (A != 2)
					{
						A = R[239];
						A |= 64;
						_n = (_z = A);
						R[239] = A;
					}
				}
			}
		}
		From(54517);
		Go(36922);
		if (_to != 54517)
		{
			return;
		}
		A = 0;
		_n = (_z = A);
		R[1876] = A;
		R[1511] = A;
		From(54528);
		Go(39205);
		if (_to != 54528)
		{
			return;
		}
		From(54531);
		SwapToSavedPRG_7FFC9();
		if (_to != 54531)
		{
			return;
		}
		From(54534);
		At_7D5A7();
		if (_to != 54534)
		{
			return;
		}
		From(54537);
		SwapToPRG0_7FFC5();
		if (_to != 54537)
		{
			return;
		}
		From(54540);
		Go(32997);
		if (_to != 54540)
		{
			return;
		}
		From(54543);
		Go(38983);
		if (_to != 54543)
		{
			return;
		}
		From(54546);
		Go(42706);
		if (_to != 54546)
		{
			return;
		}
		A = R[1175];
		if (A != 0)
		{
			R[1175]--;
			A = 6;
			R[128] = A;
		}
		A = R[1304];
		_n = (_z = A);
		if (A != 0)
		{
			C = A >= 3;
			_n = (_z = (byte)(A - 3));
			if (A < 3)
			{
				A = R[18];
				C = (A & 1) != 0;
				A >>= 1;
				_n = (_z = A);
				if (C)
				{
					goto IL_0b37;
				}
			}
		}
		From(54575);
		LinksDisplayRoutine_7EBF0();
		if (_to != 54575)
		{
			return;
		}
		A = R[1283];
		_n = (_z = A);
		if (A == 0)
		{
			From(54583);
			RelatedToBreakableBlock_7E1DD();
			if (_to != 54583)
			{
				return;
			}
		}
		goto IL_0b37;
	}

	private void At_7D55E()
	{
		A &= 8;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Add(120);
		R[513 + Y] = A;
		A = 1;
		_n = (_z = A);
		R[514 + Y] = A;
		At_7D56C();
	}

	private void At_7D56C()
	{
		Back();
	}

	private void At_7D56D()
	{
		A = X;
		C = false;
		Add(7);
		X = A;
		Y = 2;
		_n = (_z = Y);
		From(54646);
		At_7F27D();
		if (_to != 54646)
		{
			return;
		}
		X = R[16];
		A = R[(byte)(135 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			At_7D56C();
		}
		else if (A >= 128)
		{
			Y = R[(byte)(151 + X)];
			A = R[202];
			A &= 8;
			if (A == 0)
			{
				A = R[(byte)(48 + X)];
				R[512 + Y] = A;
				A = R[206];
				R[515 + Y] = A;
			}
			R[(byte)(135 + X)]++;
			A = R[(byte)(135 + X)];
			_n = (_z = A);
			At_7D55E();
		}
		else
		{
			C = true;
			Sub(1);
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			A = Read(27904 + Y);
			R[14] = A;
			A = Read(27905 + Y);
			_n = (_z = A);
			JUMPSTOE_7D6D6();
		}
	}

	private void At_7D5A7()
	{
		A = R[181];
		_n = (_z = A);
		if (A != 0)
		{
			R[1157]++;
			X = 5;
			do
			{
				R[16] = X;
				A = R[1157];
				if (A >= 6)
				{
					A = 0;
					R[1157] = A;
				}
				C = false;
				Add(R[16]);
				Y = A;
				A = Read(54671 + Y);
				R[(byte)(145 + X)] = A;
				A = Read(54683 + Y);
				_n = (_z = A);
				R[(byte)(151 + X)] = A;
				From(54734);
				At_7D5DA();
				if (_to != 54734)
				{
					return;
				}
				X = R[16];
				_n = (_z = X);
				From(54739);
				At_7D56D();
				if (_to != 54739)
				{
					return;
				}
				X = R[16];
				X--;
				_n = (_z = X);
			}
			while (X < 128);
		}
		Back();
	}

	private void At_7D5DA()
	{
		Y = 1;
		X++;
		_n = (_z = X);
		From(54751);
		At_7F27D();
		if (_to == 54751)
		{
			X = R[16];
			A = R[(byte)(182 + X)];
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			A = Read(54769 + Y);
			R[14] = A;
			A = Read(54770 + Y);
			_n = (_z = A);
			JUMPSTOE_7D6D6();
		}
	}

	private void At_7D603()
	{
		A = R[1881];
		_n = (_z = A);
		if (A != 0)
		{
			At_7D624();
			return;
		}
		A = R[1823];
		A >>= 1;
		A ^= 1;
		X = A;
		A = R[1842];
		T = R[1843];
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (!C)
		{
			At_7D625();
		}
		else if (A != 2)
		{
			C = X >= 1;
			_n = (_z = (byte)(X - 1));
			if (X == 1)
			{
				At_7D625();
			}
			else
			{
				Back();
			}
		}
		else
		{
			C = X >= 0;
			_n = (_z = X);
			if (X == 0)
			{
				At_7D625();
			}
			else
			{
				At_7D624();
			}
		}
	}

	private void At_7D624()
	{
		Back();
	}

	private void At_7D625()
	{
		A = Read(1842 + X);
		R[0] = A;
		A = Read(1844 + X);
		R[1] = A;
		X = R[16];
		Y = 1;
		while (true)
		{
			A = Y;
			Y = 0;
			T = Read(Word(214) + Y);
			C = A >= T;
			_n = (_z = (byte)(A - T));
			if (C)
			{
				At_7D624();
				return;
			}
			Y = A;
			Y++;
			A = Read(Word(214) + Y);
			C = (A & 0x80) != 0;
			A <<= 1;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			A &= 3;
			if (A == R[0])
			{
				Y--;
				A = Read(Word(214) + Y);
				A &= 15;
				if (A == R[1])
				{
					break;
				}
				Y++;
			}
			Y++;
		}
		A = Read(Word(214) + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (C)
		{
			At_7D6C0();
			return;
		}
		R[(byte)(182 + X)]++;
		Push(A);
		C = true;
		A = (byte)((uint)(A >> 1) | (C ? 128u : 0u));
		Write(Word(214) + Y, A);
		R[2] = Y;
		A = Pull();
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A >>= 1;
		A &= 7;
		Y = A;
		A = Read(54779 + Y);
		R[(byte)(42 + X)] = A;
		Y = R[2];
		R[(byte)(188 + X)] = Y;
		A = R[0];
		R[(byte)(60 + X)] = A;
		A = R[1];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		R[(byte)(78 + X)] = A;
		Y++;
		A = Read(Word(214) + Y);
		A &= 63;
		_n = (_z = A);
		R[(byte)(161 + X)] = A;
		From(54925);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to == 54925)
		{
			A = Read(54777 + Y);
			R[(byte)(113 + X)] = A;
			A = 1;
			R[(byte)(26 + X)] = A;
			A >>= 1;
			R[1038 + X] = A;
			R[(byte)(175 + X)] = A;
			R[(byte)(129 + X)] = A;
			R[1086 + X] = A;
			R[1406 + X] = A;
			R[1092 + X] = A;
			R[1184 + X] = A;
			Y = R[(byte)(161 + X)];
			A = Read(27937 + Y);
			R[(byte)(194 + X)] = A;
			A = Y;
			C = (A & 0x80) != 0;
			A <<= 1;
			Y = A;
			A = Read(27973 + Y);
			R[14] = A;
			A = Read(27974 + Y);
			_n = (_z = A);
			JUMPSTOE_7D6D6();
		}
	}

	private void At_7D6C0()
	{
		Back();
	}

	private void LinkCollisionDetection_7D6C1()
	{
		A = R[(byte)(168 + X)];
		A &= 16;
		_n = (_z = A);
		if (A == 0)
		{
			At_7D6C0();
		}
		else
		{
			LinkHitRoutine_7E2EF();
		}
	}

	private void EnemyEveryFrameRoutine_7D6CA()
	{
		A = R[(byte)(161 + X)];
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(28045 + Y);
		R[14] = A;
		A = Read(28046 + Y);
		_n = (_z = A);
		JUMPSTOE_7D6D6();
	}

	private void JUMPSTOE_7D6D6()
	{
		R[15] = A;
		Go(Word(14));
	}

	private void EnemyRoutines1Deeler_7D6DF()
	{
		From(55009);
		EnemyStopsWhenHit_7DA02();
		if (_to != 55009)
		{
			return;
		}
		From(55012);
		LinkCollisionDetection_7D6C1();
		if (_to != 55012)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		if (A < 128)
		{
			From(55022);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 55022)
			{
				return;
			}
			A = R[(byte)(175 + X)];
			if (A != 0)
			{
				goto IL_01cd;
			}
			A = R[15];
			Add(64);
			C = A >= 128;
			if (A < 128)
			{
				A = R[1307 + X];
				A &= 31;
				A |= R[201];
				if (A == 0)
				{
					goto IL_01af;
				}
			}
			A = Read(55005 + Y);
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			From(55042);
			SimpleHorizontalMovement_7DEB8();
			if (_to != 55042)
			{
				return;
			}
			goto IL_0468;
		}
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1307 + X];
			A &= 63;
			A |= 64;
			_n = (_z = A);
			R[1284 + X] = A;
			From(55137);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 55137)
			{
				return;
			}
			A = Read(55005 + Y);
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			R[(byte)(113 + X)] = A;
			A = R[1307 + X];
			A &= 7;
			A |= 232;
			_n = (_z = A);
			R[1406 + X] = A;
		}
		goto IL_05f9;
		IL_05f9:
		From(55157);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 55157)
		{
			return;
		}
		From(55160);
		SimpleVerticalMovement_7DEC8();
		if (_to != 55160)
		{
			return;
		}
		R[1406 + X]++;
		_n = (_z = R[1406 + X]);
		From(55166);
		At_7DE3D();
		if (_to != 55166)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			From(55175);
			FloorYPosition_7DAC1();
			if (_to != 55175)
			{
				return;
			}
			R[(byte)(113 + X)] = A;
		}
		Back();
		return;
		IL_01cd:
		A = R[(byte)(175 + X)];
		A >>= 1;
		Y = A;
		A = R[(byte)(42 + X)];
		if (A == R[1500 + Y])
		{
			A = R[(byte)(175 + X)];
			C = A >= 2;
			if (A != 2)
			{
				goto IL_01af;
			}
			A = 0;
			_n = (_z = A);
			R[(byte)(175 + X)] = A;
			if (_z == 0)
			{
				goto IL_0468;
			}
		}
		A = R[(byte)(161 + X)];
		C = A >= 14;
		if (A == 14)
		{
			A = R[(byte)(42 + X)];
			C = A >= 142;
			if (A >= 142)
			{
				_c = (R[(byte)(175 + X)] & 1) != 0;
				R[(byte)(175 + X)] = (byte)((uint)(R[(byte)(175 + X)] >> 1) | (C ? 128u : 0u));
				C = _c;
				A = 0;
				R[(byte)(113 + X)] = A;
				A = 32;
				_n = (_z = A);
				R[1406 + X] = A;
				R[1284 + X] = A;
				if (_z != 0)
				{
					goto IL_05f9;
				}
			}
		}
		A = Read(55003 + Y);
		_n = (_z = A);
		R[1406 + X] = A;
		From(55116);
		SimpleVerticalMovement_7DEC8();
		if (_to != 55116)
		{
			return;
		}
		goto IL_0468;
		IL_01af:
		R[(byte)(175 + X)]++;
		goto IL_01cd;
		IL_0468:
		At_7DE40();
	}

	private void EnemyRoutines1BagoBagoGenerator_7D78F()
	{
		A = R[18];
		A &= 127;
		if (A == 0)
		{
			X = 5;
			do
			{
				A = R[(byte)(182 + X)];
				if (A != 0)
				{
					X--;
					continue;
				}
				A = 1;
				R[(byte)(182 + X)] = A;
				A = 16;
				R[(byte)(161 + X)] = A;
				A = R[1307 + X];
				A &= 1;
				Y = A;
				A = R[1836];
				Add(Read(55179 + Y));
				R[(byte)(78 + X)] = A;
				A = R[1834];
				Add(0);
				R[(byte)(60 + X)] = A;
				A = Read(55181 + Y);
				R[(byte)(113 + X)] = A;
				A = 208;
				R[(byte)(42 + X)] = A;
				R[(byte)(188 + X)] = A;
				A = 192;
				R[1406 + X] = A;
				A = 3;
				R[(byte)(194 + X)] = A;
				A >>= 1;
				R[(byte)(26 + X)] = A;
				C = (A & 1) != 0;
				A >>= 1;
				R[1038 + X] = A;
				Y++;
				R[(byte)(96 + X)] = Y;
				X = R[16];
				_n = (_z = X);
				Back();
				return;
			}
			while (X < 128);
		}
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines1BagoBago0_7D7E1()
	{
		From(55267);
		EnemyStopsWhenHit_7DA02();
		if (_to != 55267)
		{
			return;
		}
		A = R[201];
		A &= 12;
		C = A >= 12;
		_n = (_z = (byte)(A - 12));
		if (A == 12)
		{
			A = 0;
			_n = (_z = A);
			R[(byte)(182 + X)] = A;
			Back();
			return;
		}
		From(55283);
		LinkCollisionDetection_7D6C1();
		if (_to != 55283)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		if (A != 0)
		{
			BagoBagoAndOctorok_7D838();
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A == 0)
		{
			At_7D812();
			return;
		}
		A = R[1406 + X];
		_n = (_z = A);
		if (A >= 128)
		{
			At_7D812();
			return;
		}
		R[(byte)(175 + X)]++;
		_n = (_z = R[(byte)(175 + X)]);
		From(55303);
		FloorYPosition_7DAC1();
		if (_to == 55303)
		{
			At_7D808();
		}
	}

	private void At_7D808()
	{
		From(55306);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to == 55306)
		{
			A = Read(55263 + Y);
			_n = (_z = A);
			R[(byte)(113 + X)] = A;
			if (_z != 0)
			{
				BagoBagoAndOctorok_7D838();
			}
			else
			{
				At_7D812();
			}
		}
	}

	private void At_7D812()
	{
		R[1406 + X]++;
		_n = (_z = R[1406 + X]);
		From(55319);
		SimpleVerticalMovement_7DEC8();
		if (_to == 55319)
		{
			At_7D818();
		}
	}

	private void At_7D818()
	{
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(42 + X)];
			Sub(R[41]);
			C = A >= 17;
			_n = (_z = (byte)(A - 17));
			if (A < 17)
			{
				A = 112;
				R[1284 + X] = A;
				A = R[1307 + X];
				_n = (_z = A);
				if (A < 128)
				{
					From(55345);
					ShootRock_7D86C();
					if (_to != 55345)
					{
						return;
					}
				}
			}
		}
		From(55348);
		SimpleHorizontalMovement_7DEB8();
		if (_to == 55348)
		{
			At_7DE3D();
		}
	}

	private void BagoBagoAndOctorok_7D838()
	{
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A == 0)
		{
			R[(byte)(175 + X)] = A;
		}
		if (_n < 128)
		{
			At_7D818();
		}
		else
		{
			EnemyRoutines1BagoBago1_7D842();
		}
	}

	private void EnemyRoutines1BagoBago1_7D842()
	{
		From(55364);
		EnemyStopsWhenHit_7DA02();
		if (_to == 55364)
		{
			From(55367);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to == 55367)
			{
				At_7D848();
			}
		}
	}

	private void At_7D848()
	{
		R[(byte)(175 + X)]++;
		A = R[(byte)(175 + X)];
		A &= 127;
		_n = (_z = A);
		if (A == 0)
		{
			A = 224;
			_n = (_z = A);
			R[1406 + X] = A;
		}
		From(55383);
		Gravity_7DEBE();
		if (_to != 55383)
		{
			return;
		}
		From(55386);
		At_7DE3D();
		if (_to != 55386)
		{
			return;
		}
		From(55389);
		LinkCollisionDetection_7D6C1();
		if (_to != 55389)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			FloorYPosition_7DAC1();
			return;
		}
		A = R[1406 + X];
		_n = (_z = A);
		if (A != 0)
		{
			At_7D885();
		}
		else
		{
			ShootRock_7D86C();
		}
	}

	private void ShootRock_7D86C()
	{
		A = R[(byte)(96 + X)];
		_n = (_z = A);
		Push(A);
		From(55409);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 55409)
		{
			return;
		}
		A = Pull();
		R[(byte)(96 + X)] = A;
		Y++;
		A = Y;
		C = A >= R[(byte)(96 + X)];
		_n = (_z = (byte)(A - R[(byte)(96 + X)]));
		if (A != R[(byte)(96 + X)])
		{
			At_7D885();
			return;
		}
		From(55421);
		SpawnNewProjectile_7DBCE();
		if (_to == 55421)
		{
			if (C)
			{
				At_7D885();
				return;
			}
			A = 3;
			_n = (_z = A);
			R[135 + Y] = A;
			At_7D885();
		}
	}

	private void At_7D885()
	{
		Back();
	}

	private void EnemyRoutines1Octorok_7D888()
	{
		From(55434);
		EnemyStopsWhenHit_7DA02();
		if (_to != 55434)
		{
			return;
		}
		From(55437);
		At_7D848();
		if (_to != 55437)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A != 0)
		{
			From(55446);
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			if (_to != 55446)
			{
				return;
			}
		}
		From(55449);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 55449)
		{
			return;
		}
		A = R[(byte)(175 + X)];
		A <<= 1;
		C = A >= 128;
		_n = (_z = (byte)(A - 128));
		if (A == 128)
		{
			From(55459);
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			if (_to != 55459)
			{
				return;
			}
			A = Read(55430 + Y);
			R[(byte)(113 + X)] = A;
		}
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1307 + X];
			A &= 127;
			A |= 128;
			R[1284 + X] = A;
			A = R[(byte)(168 + X)];
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				ShootRock_7D86C();
				return;
			}
		}
		Back();
	}

	private void EnemyRoutines1Elevator_7D8C2()
	{
		A = R[(byte)(168 + X)];
		A &= 16;
		_n = (_z = A);
		if (A != 0)
		{
			R[1876] = A;
			A = 0;
			R[1145] = A;
			R[1405] = A;
			A = R[1859];
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			Y = A;
			A = Read(55487 + Y);
			R[1406 + X] = A;
			A = R[1859];
			if (A != 0)
			{
				A = R[167];
				A &= 12;
				A ^= R[1859];
				if (A == 0)
				{
					goto IL_01eb;
				}
				A = 32;
				_n = (_z = A);
				R[239] = A;
				From(55539);
				SimpleVerticalMovement_7DEC8();
				if (_to != 55539)
				{
					return;
				}
			}
			A = R[(byte)(42 + X)];
			C = false;
			Add(8);
			R[41] = A;
			goto IL_01eb;
		}
		goto IL_02dd;
		IL_02dd:
		At_7DE40();
		return;
		IL_01eb:
		A = R[(byte)(42 + X)];
		C = A >= 216;
		_n = (_z = (byte)(A - 216));
		if (A >= 216)
		{
			A = 112;
			R[77] = A;
			A = 6;
			R[1845] = A;
			A = 11;
			R[1844] = A;
			A = 0;
			R[253] = A;
			R[1836] = A;
			A = 19;
			_n = (_z = A);
			At_7E187();
			return;
		}
		goto IL_02dd;
	}

	private void EnemyRoutines1Fairy_7D91E()
	{
		A = R[201];
		A &= 8;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(129 + X)];
			A |= R[2046];
			_n = (_z = A);
			if (A == 0)
			{
				A = 192;
				R[236] = A;
				R[(byte)(129 + X)]++;
				_n = (_z = R[(byte)(129 + X)]);
			}
		}
		From(55603);
		At_7DE40();
		if (_to != 55603)
		{
			return;
		}
		Y = R[(byte)(175 + X)];
		if (Y == 0)
		{
			A = R[(byte)(168 + X)];
			A &= 16;
			_n = (_z = A);
			if (A != 0)
			{
				R[(byte)(175 + X)]++;
				R[222]++;
				Y--;
				_n = (_z = Y);
				R[1805] = Y;
			}
		}
		else
		{
			A = R[1867];
			A |= 16;
			R[1867] = A;
			A = R[1805];
			_n = (_z = A);
			if (A == 0)
			{
				R[222] = A;
				RemoveEnemyOrItem_7DD47();
				return;
			}
		}
		Back();
	}

	private void EnemyRoutines1RedJar_7D959()
	{
		From(55643);
		At_7DE3D();
		if (_to != 55643)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		if (A != 0)
		{
			A = R[(byte)(42 + X)];
			A &= 240;
			R[(byte)(42 + X)] = A;
			A = R[(byte)(175 + X)];
			A &= 127;
			Y = A;
			A = byte.MaxValue;
			if (Y >= 10)
			{
				C = Y >= 14;
				if (Y < 14)
				{
					goto IL_0183;
				}
			}
			Y = R[1406 + X];
			C = Y >= 14;
			if (Y >= 14)
			{
				R[(byte)(42 + X)]--;
				A = 247;
				C = Y >= 48;
				if (Y >= 48)
				{
					A = 240;
				}
			}
			goto IL_0183;
		}
		goto IL_019c;
		IL_019c:
		R[1406 + X]++;
		_n = (_z = R[1406 + X]);
		SimpleVerticalMovement_7DEC8();
		return;
		IL_0183:
		R[1406 + X] = A;
		goto IL_019c;
	}

	private void EnemyRoutines1LockedDoor_7D991()
	{
		From(55699);
		At_7DE40();
		if (_to != 55699)
		{
			return;
		}
		Y = R[(byte)(175 + X)];
		if (Y != 0)
		{
			R[(byte)(175 + X)]++;
			C = Y >= 17;
			_n = (_z = (byte)(Y - 17));
			if (Y != 17)
			{
				At_7D9FD();
				return;
			}
			A = 240;
			R[135] = A;
			A = R[(byte)(78 + X)];
			R[84] = A;
			A = R[(byte)(60 + X)];
			R[66] = A;
			A = 172;
			R[48] = A;
			A = 1;
			R[32] = A;
			R[239] = A;
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			R[222] = A;
			RemoveEnemyOrItem_7DD47();
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 16;
		_n = (_z = A);
		R[1511] = A;
		if (_z == 0)
		{
			At_7D9FD();
			return;
		}
		A = R[19];
		_n = (_z = A);
		if (A == 0)
		{
			A = 0;
			_n = (_z = A);
			R[5] = A;
			R[11] = A;
			From(55759);
			At_7E371();
			if (_to != 55759)
			{
				return;
			}
		}
		From(55762);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 55762)
		{
			return;
		}
		Y++;
		A = Y;
		A ^= 3;
		R[1511] = A;
		A = R[1932];
		if (A == 0)
		{
			A = R[1939];
			_n = (_z = A);
			if (A == 0)
			{
				At_7D9FD();
				return;
			}
			R[1939]--;
		}
		A = R[(byte)(60 + X)];
		X = A;
		_n = (_z = X);
		From(55788);
		SetItemRAMBitTo0Bits03_7C295();
		if (_to == 55788)
		{
			X = R[16];
			A = 128;
			R[236] = A;
			R[222] = A;
			C = (A & 0x80) != 0;
			A <<= 1;
			R[112] = A;
			R[1405] = A;
			R[(byte)(175 + X)]++;
			_n = (_z = R[(byte)(175 + X)]);
			At_7D9FD();
		}
	}

	private void At_7D9FD()
	{
		Back();
	}

	private void EnemyStopsWhenHit_7DA02()
	{
		A = R[1038 + X];
		_n = (_z = A);
		if (A == 0)
		{
			At_7D9FD();
			return;
		}
		A = Pull();
		A = Pull();
		_n = (_z = A);
		At_7DE40();
	}

	private void EnemyRoutines1Bot_7DA0C()
	{
		From(55822);
		EnemyStopsWhenHit_7DA02();
		if (_to != 55822)
		{
			return;
		}
		A = R[(byte)(168 + X)];
		A &= 4;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[1307 + X];
			C = (A & 0x80) != 0;
			A <<= 1;
			_n = (_z = A);
			if (A == 0)
			{
				A = 229;
				_n = (_z = A);
				R[1406 + X] = A;
				From(55842);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 55842)
				{
					return;
				}
				A = Read(55806 + Y);
				_n = (_z = A);
				R[(byte)(113 + X)] = A;
			}
		}
		EnemyRoutines1Myu_7DA47();
	}

	private void EnemyRoutines1Bit_7DA2B()
	{
		From(55853);
		EnemyStopsWhenHit_7DA02();
		if (_to == 55853)
		{
			A = X;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A |= R[18];
			C = A >= 192;
			_n = (_z = (byte)(A - 192));
			if (A < 192)
			{
				EnemyRoutines1Myu_7DA47();
				return;
			}
			A = 64;
			R[1498] = A;
			A = 192;
			_n = (_z = A);
			R[1499] = A;
			At_7DA54();
		}
	}

	private void EnemyRoutines1Myu_7DA47()
	{
		From(55881);
		EnemyStopsWhenHit_7DA02();
		if (_to == 55881)
		{
			A = 32;
			R[1498] = A;
			A = 224;
			_n = (_z = A);
			R[1499] = A;
			At_7DA54();
		}
	}

	private void At_7DA54()
	{
		From(55894);
		Gravity_7DEBE();
		if (_to != 55894)
		{
			return;
		}
		From(55897);
		At_7DE3D();
		if (_to != 55897)
		{
			return;
		}
		From(55900);
		LinkCollisionDetection_7D6C1();
		if (_to != 55900)
		{
			return;
		}
		A = R[(byte)(42 + X)];
		C = A >= 96;
		if (A >= 96)
		{
			A = R[(byte)(168 + X)];
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				From(55924);
				FloorYPosition_7DAC1();
				if (_to != 55924)
				{
					return;
				}
				A = R[(byte)(175 + X)];
				_z = A;
				if (A != 0)
				{
					R[(byte)(129 + X)] = A;
					if (_z != 0)
					{
						goto IL_030a;
					}
				}
				A = R[1092 + X];
				Push(A);
				A &= 12;
				R[(byte)(129 + X)] = A;
				R[1092 + X]++;
				A = Pull();
				A &= 15;
				C = A >= 15;
				if (A != 15)
				{
					C = A >= 3;
					if (A != 3)
					{
						goto IL_030a;
					}
				}
				Y = R[1025 + X];
				A = R[1498 + Y];
				R[(byte)(113 + X)] = A;
				A = R[(byte)(168 + X)];
				A &= 3;
				_n = (_z = A);
				if (A == 0)
				{
					From(55971);
					SimpleHorizontalMovement_7DEB8();
					if (_to != 55971)
					{
						return;
					}
				}
				goto IL_030a;
			}
		}
		A = R[(byte)(168 + X)];
		A &= 3;
		_n = (_z = A);
		if (A == 0)
		{
			SimpleHorizontalMovement_7DEB8();
			return;
		}
		goto IL_0431;
		IL_030a:
		A = R[1284 + X];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(175 + X)];
			A ^= 1;
			R[(byte)(175 + X)] = A;
			Y = A;
			A = R[1307 + X];
			A &= 63;
			A |= Read(55808 + Y);
			R[1284 + X] = A;
			A &= 1;
			_n = (_z = A);
			R[1025 + X] = A;
		}
		goto IL_0431;
		IL_0431:
		Back();
	}

	private void FloorYPosition_7DAC1()
	{
		A = R[(byte)(42 + X)];
		A &= 240;
		_n = (_z = A);
		R[(byte)(42 + X)] = A;
		At_7DAC7();
	}

	private void At_7DAC7()
	{
		A = 0;
		_n = (_z = A);
		R[1406 + X] = A;
		Back();
	}

	private void EnemyRoutines1Moa_7DACF()
	{
		From(56017);
		EnemyStopsWhenHit_7DA02();
		if (_to != 56017)
		{
			return;
		}
		From(56020);
		At_7DE54();
		if (_to != 56020)
		{
			return;
		}
		A = R[1798];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A == 2)
		{
			A = R[1930];
			_n = (_z = A);
			if (A == 0)
			{
				goto IL_00d1;
			}
		}
		From(56035);
		Display_7EF11();
		if (_to != 56035)
		{
			return;
		}
		goto IL_00d1;
		IL_0537:
		Back();
		return;
		IL_00d1:
		From(56038);
		LinkCollisionDetection_7D6C1();
		if (_to != 56038)
		{
			return;
		}
		From(56041);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 56041)
		{
			return;
		}
		A = R[(byte)(113 + X)];
		Push(A);
		Add(R[112]);
		Add(Read(56013 + Y));
		_n = (_z = A);
		R[(byte)(113 + X)] = A;
		From(56054);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 56054)
		{
			return;
		}
		A = Pull();
		R[(byte)(113 + X)] = A;
		Y = 2;
		C = (A & 0x80) != 0;
		A <<= 1;
		if (!C)
		{
			Y--;
		}
		R[(byte)(96 + X)] = Y;
		A = R[(byte)(175 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			A = R[1284 + X];
			_n = (_z = A);
			if (A == 0)
			{
				R[(byte)(175 + X)]++;
				A = R[1307 + X];
				A &= 1;
				Y = A;
				A = R[(byte)(42 + X)];
				if (A < 64)
				{
					Y = 0;
				}
				C = A >= 192;
				if (A >= 192)
				{
					Y = 1;
				}
				A = Read(56013 + Y);
				R[1406 + X] = A;
				A = R[(byte)(96 + X)];
				_n = (_z = A);
				R[1025 + X] = A;
			}
			Back();
			return;
		}
		From(56111);
		SimpleVerticalMovement_7DEC8();
		if (_to != 56111)
		{
			return;
		}
		Y = R[1025 + X];
		Y--;
		if (Y != 0)
		{
			R[(byte)(113 + X)]++;
			A = R[(byte)(113 + X)];
			C = A >= 32;
			_n = (_z = (byte)(A - 32));
			if (A != 32)
			{
				Back();
				return;
			}
		}
		else
		{
			R[(byte)(113 + X)]--;
			A = R[(byte)(113 + X)];
			C = A >= 224;
			_n = (_z = (byte)(A - 224));
			if (A != 224)
			{
				goto IL_0537;
			}
		}
		R[(byte)(175 + X)]--;
		A = 32;
		_n = (_z = A);
		R[1284 + X] = A;
		goto IL_0537;
	}

	private void EnemyRoutines1AcheAndAcheman_7DB53()
	{
		From(56149);
		EnemyStopsWhenHit_7DA02();
		if (_to != 56149)
		{
			return;
		}
		A = R[(byte)(161 + X)];
		C = A >= 10;
		if (A == 10)
		{
			A = R[(byte)(175 + X)];
			if (A != 0)
			{
				R[(byte)(175 + X)]--;
				C = A >= 24;
				_n = (_z = (byte)(A - 24));
				if (A == 24)
				{
					From(56168);
					SpawnNewProjectile_7DBCE();
					if (_to != 56168)
					{
						return;
					}
					if (!C)
					{
						A = R[48 + Y];
						Add(2);
						_n = (_z = A);
						R[48 + Y] = A;
					}
				}
				From(56181);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 56181)
				{
					return;
				}
				goto IL_04cc;
			}
		}
		A = R[(byte)(129 + X)];
		_n = (_z = A);
		if (A == 0)
		{
			Y = R[(byte)(60 + X)];
			Y--;
			C = Y >= 2;
			_n = (_z = (byte)(Y - 2));
			if (Y >= 2)
			{
				A = Y;
				A &= 1;
				Y = A;
			}
			else
			{
				From(56205);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 56205)
				{
					return;
				}
				A = R[15];
				Add(32);
				C = A >= 64;
				_n = (_z = (byte)(A - 64));
				if (A >= 64)
				{
					goto IL_04cc;
				}
				A = R[1307 + X];
				A &= 1;
				Y = A;
			}
			A = Read(56143 + Y);
			R[(byte)(113 + X)] = A;
			R[(byte)(129 + X)]++;
			A = 64;
			_n = (_z = A);
			R[1406 + X] = A;
		}
		From(56234);
		SimpleHorizontalMovement_7DEB8();
		if (_to != 56234)
		{
			return;
		}
		R[1406 + X]--;
		_n = (_z = R[1406 + X]);
		if (R[1406 + X] == 0)
		{
			A = 48;
			_n = (_z = A);
			R[(byte)(175 + X)] = A;
		}
		From(56246);
		SimpleVerticalMovement_7DEC8();
		if (_to != 56246)
		{
			return;
		}
		A = R[(byte)(42 + X)];
		C = A >= 48;
		_n = (_z = (byte)(A - 48));
		if (A < 48)
		{
			A = 48;
			R[(byte)(42 + X)] = A;
			A = 0;
			_n = (_z = A);
			R[1406 + X] = A;
			R[(byte)(129 + X)] = A;
		}
		goto IL_04cc;
		IL_04cc:
		From(56266);
		At_7DE40();
		if (_to == 56266)
		{
			LinkCollisionDetection_7D6C1();
		}
	}

	private void SpawnNewProjectile_7DBCE()
	{
		Y = 5;
		_n = (_z = Y);
		From(56274);
		At_7DBFD();
		if (_to == 56274)
		{
			if (!C)
			{
				A = 4;
				R[135 + Y] = A;
				A = R[(byte)(78 + X)];
				R[84 + Y] = A;
				A = R[(byte)(60 + X)];
				R[66 + Y] = A;
				A = R[(byte)(42 + X)];
				R[48 + Y] = A;
				A = R[(byte)(96 + X)];
				R[102 + Y] = A;
				X = A;
				A = Read(56144 + X);
				R[119 + Y] = A;
				X = R[16];
				_n = (_z = X);
				C = false;
			}
			Back();
		}
	}

	private void SpawnNewBubbleOrRock_7DBFB()
	{
		Y = 3;
		_n = (_z = Y);
		At_7DBFD();
	}

	private void At_7DBFD()
	{
		while (true)
		{
			A = R[135 + Y];
			if (A == 0)
			{
				break;
			}
			Y--;
			_n = (_z = Y);
			if (Y >= 128)
			{
				C = true;
				Back();
				return;
			}
		}
		A = 1;
		R[32 + Y] = A;
		R[102 + Y] = A;
		A >>= 1;
		_n = (_z = A);
		R[1412 + Y] = A;
		C = false;
		Back();
	}

	private void EnemyRoutines1RaisingBubbles_7DC15()
	{
		R[(byte)(175 + X)]++;
		A = R[(byte)(175 + X)];
		A &= 31;
		_n = (_z = A);
		if (A == 0)
		{
			From(56351);
			SpawnNewBubbleOrRock_7DBFB();
			if (_to != 56351)
			{
				return;
			}
			if (!C)
			{
				A = 2;
				R[135 + Y] = A;
				A = R[1836];
				Add(R[1307 + X]);
				A &= 240;
				R[84 + Y] = A;
				A = R[1834];
				Add(0);
				R[66 + Y] = A;
				A = 224;
				R[48 + Y] = A;
				A = 228;
				_n = (_z = A);
				R[1412 + Y] = A;
			}
		}
		Back();
	}

	private void DesertRocksInitializationRoutine_7DC4F()
	{
		A = R[18];
		A &= 31;
		_n = (_z = A);
		if (A == 0)
		{
			From(56407);
			SpawnNewBubbleOrRock_7DBFB();
			if (_to != 56407)
			{
				return;
			}
			if (!C)
			{
				A = R[1307 + X];
				A &= 7;
				X = A;
				A = R[41];
				Add(Read(56391 + X));
				R[48 + Y] = A;
				A = X;
				A &= 1;
				R[1100 + Y] = A;
				X = A;
				A = R[1836];
				Add(Read(56389 + X));
				R[84 + Y] = A;
				A = R[1834];
				Add(0);
				R[66 + Y] = A;
				A = Read(56313 + X);
				R[119 + Y] = A;
				X++;
				R[(byte)(102 + Y)] = X;
				X = R[16];
				A = 1;
				_n = (_z = A);
				R[135 + Y] = A;
			}
		}
		Back();
	}

	private void DetermineEnemyFacingDirectionRelativeToLink_7DC91()
	{
		Y = 1;
		A = R[77];
		Add(8);
		Push(A);
		A = R[59];
		Add(0);
		R[14] = A;
		A = Pull();
		Sub(R[(byte)(78 + X)]);
		R[15] = A;
		A = R[14];
		Sub(R[(byte)(60 + X)]);
		if (A >= 128)
		{
			Y++;
		}
		R[(byte)(96 + X)] = Y;
		Y--;
		_n = (_z = Y);
		Back();
	}

	private void At_7DCAE()
	{
		A = R[1284 + X];
		if (A == 0)
		{
			A = 32;
			Y = R[1044 + X];
			if (Y >= 128)
			{
				A = 0;
			}
			R[1284 + X] = A;
			R[(byte)(182 + X)]++;
			_n = (_z = R[(byte)(182 + X)]);
			Back();
			return;
		}
		Y = R[(byte)(161 + X)];
		A = Read(28189 + Y);
		Y = R[1284 + X];
		if (A == byte.MaxValue)
		{
			C = Y >= 104;
			_n = (_z = (byte)(Y - 104));
			if (Y == 104)
			{
				A = 232;
				R[1867] = A;
				A = 15;
				R[1829] = A;
				A = 128;
				_n = (_z = A);
				R[236] = A;
			}
			if (C)
			{
				From(56561);
				Display_7EF11();
				if (_to != 56561)
				{
					return;
				}
			}
			else
			{
				A = R[41];
				_n = (_z = A);
				R[42] = A;
				From(56571);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 56571)
				{
					return;
				}
				A = R[204];
				Add(Read(56529 + Y));
				R[205] = A;
				A = R[128];
				R[129] = A;
				A = R[159];
				R[160] = A;
				A = 80;
				R[145] = A;
				A = 0;
				R[201] = A;
				X = 1;
				R[17] = X;
				X++;
				_n = (_z = X);
				R[1875] = X;
				From(56605);
				At_7EC02();
				if (_to != 56605)
				{
					return;
				}
				X = R[16];
				A = R[(byte)(78 + X)];
				Sub(R[1836]);
				_n = (_z = A);
				R[205] = A;
			}
			From(56617);
			FUNCTIONCONVERT706And707ToRx5plusW_7CF30();
			if (_to == 56617)
			{
				C = A >= 15;
				_n = (_z = (byte)(A - 15));
				if (A == 15)
				{
					Go(38756);
				}
				else
				{
					Go(39494);
				}
			}
			return;
		}
		C = Y >= 24;
		if (Y >= 24)
		{
			A = Y;
			R[1038 + X] = A;
			A = R[(byte)(145 + X)];
			Push(A);
			Add(15);
			_n = (_z = A);
			R[(byte)(145 + X)] = A;
			From(61123);
			Display_7EF11();
			if (_to != 61123)
			{
				return;
			}
			A = Pull();
			R[(byte)(145 + X)] = A;
		}
		A = 0;
		R[1038 + X] = A;
		Y = R[(byte)(161 + X)];
		A = Read(28189 + Y);
		Push(A);
		A = R[(byte)(42 + X)];
		R[0] = A;
		A = R[205];
		R[1] = A;
		A = 2;
		R[2] = A;
		A = R[18];
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A <<= 1;
		A &= 128;
		A |= 1;
		R[3] = A;
		Y = R[(byte)(145 + X)];
		A = R[1284 + X];
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		X = A;
		A = Read(61101 + X);
		X = A;
		_n = (_z = X);
		From(61178);
		At_7F216();
		if (_to != 61178)
		{
			return;
		}
		From(61181);
		At_7EF08();
		if (_to == 61181)
		{
			A = Pull();
			_n = (_z = A);
			if (A < 128)
			{
				At_7EF06();
				return;
			}
			X--;
			X--;
			_n = (_z = X);
			At_7EF03();
		}
	}

	private void At_7DD34()
	{
		Y = R[(byte)(161 + X)];
		A = Read(28225 + Y);
		A &= 64;
		_n = (_z = A);
		if (A == 0)
		{
			RemoveEnemyOrItem_7DD47();
		}
		else
		{
			At_7DD3D();
		}
	}

	private void At_7DD3D()
	{
		Y = R[(byte)(188 + X)];
		_n = (_z = Y);
		if (Y >= 128)
		{
			RemoveEnemyOrItem_7DD47();
			return;
		}
		A = Read(Word(214) + Y);
		A &= 127;
		_n = (_z = A);
		Write(Word(214) + Y, A);
		RemoveEnemyOrItem_7DD47();
	}

	private void RemoveEnemyOrItem_7DD47()
	{
		A = 0;
		_n = (_z = A);
		R[(byte)(182 + X)] = A;
		Back();
	}

	private void At_7DD6C()
	{
		A = R[1284 + X];
		if (A != 0)
		{
			Y = R[(byte)(145 + X)];
			A = R[1044 + X];
			A &= 15;
			X = A;
			A = Read(56652 + X);
			R[513 + Y] = A;
			A = Read(56668 + X);
			X = R[16];
			R[517 + Y] = A;
			A = 1;
			R[514 + Y] = A;
			R[518 + Y] = A;
			A = R[18];
			C = (A & 1) != 0;
			A >>= 1;
			if (C)
			{
				R[(byte)(42 + X)]--;
			}
			A = R[(byte)(42 + X)];
			R[512 + Y] = A;
			R[516 + Y] = A;
			A = R[205];
			R[515 + Y] = A;
			C = false;
			Add(8);
			R[519 + Y] = A;
			A = R[201];
			Push(A);
			A &= 8;
			if (A != 0)
			{
				A = 248;
				R[512 + Y] = A;
			}
			A = Pull();
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				A = 248;
				_n = (_z = A);
				R[516 + Y] = A;
			}
			Back();
			return;
		}
		A = R[1044 + X];
		_n = (_z = A);
		if (A >= 128)
		{
			At_7DE20();
			return;
		}
		Y = A;
		A = Read(56768 + Y);
		C = false;
		Add(R[1878]);
		R[1878] = A;
		A = Read(56796 + Y);
		Add(R[1877]);
		R[1877] = A;
		Y = R[(byte)(161 + X)];
		A = Read(28189 + Y);
		C = A >= byte.MaxValue;
		_n = (_z = (byte)(A - 255));
		if (A == byte.MaxValue)
		{
			A = 128;
			R[(byte)(78 + X)] = A;
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			R[(byte)(42 + X)] = A;
			From(56855);
			At_7DE20();
			if (_to == 56855)
			{
				A = 8;
				_n = (_z = A);
				R[(byte)(175 + X)] = A;
				Back();
			}
		}
		else
		{
			At_7DD34();
		}
	}

	private void At_7DE20()
	{
		From(56866);
		At_7DD34();
		if (_to == 56866)
		{
			A = 2;
			R[239] = A;
			A = R[1166 + X];
			R[(byte)(175 + X)] = A;
			A = byte.MaxValue;
			R[(byte)(188 + X)] = A;
			A = 1;
			R[(byte)(182 + X)] = A;
			R[(byte)(161 + X)] = A;
			C = (A & 1) != 0;
			A >>= 1;
			_n = (_z = A);
			R[1406 + X] = A;
			R[(byte)(194 + X)] = A;
			Back();
		}
	}

	private void At_7DE3D()
	{
		From(56895);
		At_7EA32();
		if (_to == 56895)
		{
			At_7DE40();
		}
	}

	private void At_7DE40()
	{
		Y = 1;
		X++;
		_n = (_z = X);
		From(56901);
		At_7F27D();
		if (_to != 56901)
		{
			return;
		}
		X = R[16];
		A = R[(byte)(26 + X)];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A >= 2)
		{
			At_7DD3D();
			return;
		}
		From(56915);
		Display_7EF11();
		if (_to == 56915)
		{
			At_7DE54();
		}
	}

	private void At_7DE54()
	{
		A = R[201];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[(byte)(168 + X)];
			A &= 15;
			_n = (_z = A);
			R[(byte)(168 + X)] = A;
			At_7DE6C();
			return;
		}
		From(56933);
		At_7E48B();
		if (_to == 56933)
		{
			From(56936);
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			if (_to == 56936)
			{
				At_7E4D9();
			}
		}
	}

	private void At_7DE6C()
	{
		A = R[(byte)(161 + X)];
		C = A >= 19;
		_n = (_z = (byte)(A - 19));
		if (A != 19)
		{
			C = A >= 3;
			_n = (_z = (byte)(A - 3));
			if (A >= 3)
			{
				Y = 1;
				R[15] = Y;
				A = R[1836];
				C = true;
				Sub(96);
				R[1] = A;
				A = R[1834];
				SubOnly(R[15]);
				R[0] = A;
				R[0]++;
				A = R[1837];
				C = false;
				Add(96);
				R[3] = A;
				A = R[1835];
				AddOnly(R[15]);
				R[2] = A;
				R[2]++;
				A = R[(byte)(78 + X)];
				C = A >= R[1];
				Y = R[(byte)(60 + X)];
				Y++;
				A = Y;
				Sub(R[0]);
				_n = (_z = A);
				if (A < 128)
				{
					A = R[(byte)(78 + X)];
					C = A >= R[3];
					Y = R[(byte)(60 + X)];
					Y++;
					A = Y;
					Sub(R[2]);
					_n = (_z = A);
					if (A >= 128)
					{
						goto IL_02c5;
					}
				}
				From(57014);
				At_7DD3D();
				if (_to != 57014)
				{
					return;
				}
			}
		}
		goto IL_02c5;
		IL_02c5:
		Back();
	}

	private void SimpleHorizontalMovement_7DEB8()
	{
		X++;
		_n = (_z = X);
		From(57019);
		XYMovementsRoutine_7D1CE();
		if (_to == 57019)
		{
			X--;
			_n = (_z = X);
			Back();
		}
	}

	private void Gravity_7DEBE()
	{
		From(57024);
		SimpleVerticalMovement_7DEC8();
		if (_to == 57024)
		{
			R[1406 + X]++;
			R[1406 + X]++;
			_n = (_z = R[1406 + X]);
			Back();
		}
	}

	private void SimpleVerticalMovement_7DEC8()
	{
		X++;
		_n = (_z = X);
		From(57035);
		At_7D20A();
		if (_to == 57035)
		{
			X--;
			_n = (_z = X);
			Back();
		}
	}

	private void At_7DECE()
	{
		X++;
		_n = (_z = X);
		From(57041);
		ApplyGravityMotion_7D19B();
		if (_to == 57041)
		{
			X--;
			_n = (_z = X);
			Back();
		}
	}

	private void At_7DED4()
	{
		A = X;
		C = false;
		Add(7);
		X = A;
		_n = (_z = X);
		From(57051);
		XYMovementsRoutine_7D1CE();
		if (_to != 57051)
		{
			return;
		}
		From(57054);
		At_7D20A();
		if (_to == 57054)
		{
			Y = 2;
			_n = (_z = Y);
			From(57059);
			At_7F27D();
			if (_to == 57059)
			{
				X = R[16];
				_n = (_z = X);
				Back();
			}
		}
	}

	private void SetTileAndMoveRight1Column_7DEE7()
	{
		Write(Word(14) + Y, A);
		Y++;
		A = Y;
		A &= 15;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[14];
			C = false;
			Add(208);
			R[14] = A;
			if (C)
			{
				R[15]++;
			}
			A = R[1840];
			A &= 240;
			Y = A;
			_n = (_z = Y);
		}
		Back();
	}

	private void At_7DF01()
	{
		A = R[117];
		_n = (_z = A);
		From(57093);
		At_7DF3F();
		if (_to == 57093)
		{
			R[0] = A;
			A = Y;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A |= R[0];
			R[10] = A;
			R[119] = A;
			A = 8;
			R[0] = A;
			A <<= 1;
			R[125] = A;
			A = R[10];
			A <<= 1;
			A <<= 1;
			A <<= 1;
			A <<= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
			C = (A & 0x80) != 0;
			A <<= 1;
			R[0] = (byte)((uint)(R[0] << 1) | (C ? 1u : 0u));
			R[1] = A;
			A = R[118];
			A &= 15;
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(R[1]);
			R[122] = A;
			A = R[10];
			A &= 16;
			C = (A & 1) != 0;
			A >>= 1;
			A |= R[0];
			R[121] = A;
			A = 0;
			_n = (_z = A);
			R[126] = A;
			Back();
		}
	}

	private void At_7DF3F()
	{
		Y = byte.MaxValue;
		do
		{
			Y++;
			C = true;
			Sub(15);
		}
		while (C);
		Add(15);
		_n = (_z = A);
		Back();
	}

	private void SetTileAndGoDown1RowIn2x2TilesUnits_7DF4A()
	{
		Write(Word(14) + Y, A);
		At_7DF4C();
	}

	private void At_7DF4C()
	{
		A = R[1840];
		C = false;
		Add(16);
		_n = (_z = A);
		R[1840] = A;
		Back();
	}

	private void At_7DF56()
	{
		Write(Word(14) + Y, A);
		At_7DF58();
	}

	private void At_7DF58()
	{
		A = Y;
		C = false;
		Add(16);
		Y = A;
		_n = (_z = Y);
		Back();
	}

	private void ForestChopWithHammer_7DF79()
	{
		From(57211);
		Go(33743);
		if (_to != 57211)
		{
			return;
		}
		while (true)
		{
			A = Read(Word(14) + Y);
			T = Read(57182 + X);
			C = A >= T;
			_z = (byte)(A - T);
			if (_z == 0)
			{
				break;
			}
			X--;
			if (X >= 128)
			{
				X++;
				_n = (_z = X);
				R[1829] = X;
				Back();
				return;
			}
		}
		A = X;
		if (A != 0)
		{
			A = R[1798];
			C = A >= 2;
			_n = (_z = (byte)(A - 2));
			if (A != 2)
			{
				At_7DFD1();
				return;
			}
			if (X == 3)
			{
				A = R[4];
				C = A >= 51;
				_n = (_z = (byte)(A - 51));
				if (A != 51)
				{
					At_7DFD1();
					return;
				}
				A = R[0];
				C = A >= 62;
				_n = (_z = (byte)(A - 62));
				if (A != 62)
				{
					At_7DFD1();
					return;
				}
				A = 92;
				R[773] = A;
				A = 93;
				R[774] = A;
				A = 94;
				R[778] = A;
				A = 95;
				R[779] = A;
			}
			A = 16;
			R[235] = A;
		}
		A = Read(57186 + X);
		Write(Word(14) + Y, A);
		C = X >= 2;
		_n = (_z = (byte)(X - 2));
		if (X < 2)
		{
			At_7DFD1();
			return;
		}
		X--;
		X--;
		Y = Read(57190 + X);
		A = Read(57192 + X);
		_n = (_z = A);
		Write(27136 + Y, A);
		At_7DFD1();
	}

	private void At_7DFD1()
	{
		Back();
	}

	private void At_7DFD2()
	{
		From(57300);
		SwapToSavedPRG_7FFC9();
		if (_to == 57300)
		{
			From(57303);
			ForestChopWithHammer_7DF79();
			if (_to == 57303)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void At_7DFDB()
	{
		From(57309);
		SwapToSavedPRG_7FFC9();
		if (_to == 57309)
		{
			From(57312);
			Set0E0FPointerAccordingToObjectGroup_7DFE4();
			if (_to == 57312)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void Set0E0FPointerAccordingToObjectGroup_7DFE4()
	{
		A = Read(34048 + Y);
		R[14] = A;
		A = Read(34049 + Y);
		_n = (_z = A);
		R[15] = A;
		Back();
	}

	private void OverworldBoundariesMountainOrWaterBank1_7DFEF()
	{
		From(57329);
		SwapToSavedPRG_7FFC9();
		if (_to == 57329)
		{
			From(57332);
			Go(33743);
			if (_to == 57332)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void CheckForHiddenPalaceSpotBank1_7DFF8()
	{
		From(57338);
		SwapToSavedPRG_7FFC9();
		if (_to == 57338)
		{
			From(57341);
			Go(33640);
			if (_to == 57341)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void At_7E001()
	{
		From(57347);
		SwapToSavedPRG_7FFC9();
		if (_to == 57347)
		{
			A = Read(Word(14) + Y);
			A &= 15;
			R[2] = A;
			A = Read(Word(14) + Y);
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			C = true;
			Add(R[3]);
			_n = (_z = A);
			R[3] = A;
			Push(A);
			From(57368);
			SwapToPRG0_7FFC5();
			if (_to == 57368)
			{
				A = Pull();
				_n = (_z = A);
				Back();
			}
		}
	}

	private void TurnPalacesIntoStoneBank1_7E01B()
	{
		From(57373);
		SwapToSavedPRG_7FFC9();
		if (_to == 57373)
		{
			From(57376);
			Go(34715);
			if (_to == 57376)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void At_7E024()
	{
		From(57382);
		SwapToSavedPRG_7FFC9();
		if (_to == 57382)
		{
			From(57385);
			Go(33697);
			if (_to == 57385)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void At_7E030()
	{
		A = 175;
		do
		{
			R[41] = A;
			Y = 0;
			X = 0;
			_n = (_z = X);
			From(57402);
			At_7F27D();
			if (_to != 57402)
			{
				return;
			}
			From(57405);
			At_7E070();
			if (_to != 57405)
			{
				return;
			}
			A = R[167];
			if (A == 0)
			{
				break;
			}
			A = R[41];
			C = true;
			Sub(16);
			C = A >= 16;
		}
		while (A >= 16);
		R[41]++;
		_n = (_z = R[41]);
		Back();
	}

	private void At_7E070()
	{
		From(57458);
		SwapToSavedPRG_7FFC9();
		if (_to == 57458)
		{
			From(57461);
			RelatedToLinkFallingInLavaWater_7E079();
			if (_to == 57461)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void RelatedToLinkFallingInLavaWater_7E079()
	{
		X = 0;
		R[167] = X;
		A = 7;
		C = false;
		Add(R[19]);
		Y = A;
		_n = (_z = Y);
		From(57477);
		At_7E1B8();
		if (_to != 57477)
		{
			return;
		}
		A = R[3];
		R[13] = A;
		A = 5;
		C = false;
		Add(R[19]);
		Y = A;
		_n = (_z = Y);
		From(57490);
		At_7E1B8();
		if (_to != 57490)
		{
			return;
		}
		Y = 29;
		_n = (_z = Y);
		From(57495);
		GenericCollisionTestWithLevelObjects_7EAE8();
		if (_to != 57495)
		{
			return;
		}
		A = 0;
		R[1874] = A;
		A = R[3];
		T = Read(34080);
		C = A >= T;
		_z = (byte)(A - T);
		if (_z == 0)
		{
			A = 1;
			R[233] = A;
			A = 16;
			R[1292] = A;
			R[181]++;
			_n = (_z = R[181]);
			Back();
			return;
		}
		_z = (byte)(A - Read(34081));
		if (_z != 0)
		{
			_z = (byte)(A - Read(34082));
			if (_z != 0)
			{
				goto IL_027a;
			}
		}
		Y = R[41];
		if (Y >= 165)
		{
			Y = 32;
			R[1874] = Y;
		}
		goto IL_027a;
		IL_0633:
		A = R[95];
		A >>= 1;
		C = false;
		Add(R[19]);
		R[0] = A;
		Push(A);
		A = 0;
		_n = (_z = A);
		R[1] = A;
		From(57658);
		At_7E1BE();
		if (_to != 57658)
		{
			return;
		}
		A = Pull();
		C = false;
		Add(2);
		Add(R[19]);
		R[0] = A;
		A = 0;
		_n = (_z = A);
		R[1] = A;
		From(57673);
		At_7E1BE();
		if (_to != 57673)
		{
			return;
		}
		A = R[181];
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A != 1)
		{
			At_7E19D();
			return;
		}
		A = R[1283];
		if (A == 0)
		{
			A = R[200];
			Y = R[1832];
			if (Y != 0)
			{
				A &= 9;
				_n = (_z = A);
				if (A != 0)
				{
					A >>= 1;
					A >>= 1;
					A >>= 1;
					Y = A;
					Y++;
					C = Y >= R[95];
					_n = (_z = (byte)(Y - R[95]));
					if (Y == R[95])
					{
						A = Y;
						A |= R[167];
						_n = (_z = A);
						R[167] = A;
					}
				}
				Back();
				return;
			}
			A &= 6;
			if (A != 0)
			{
				A &= 4;
				if (A != 0)
				{
					R[59]++;
				}
				A = 0;
				R[19] = A;
				R[1881] = A;
				R[1882] = A;
				R[112] = A;
				A = 16;
				_n = (_z = A);
				At_7E187();
				return;
			}
		}
		A = R[19];
		if (A != 0)
		{
			A = R[41];
			C = A >= 228;
			if (A >= 228)
			{
				goto IL_0a3c;
			}
		}
		A = R[25];
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A < 2)
		{
			At_7E19D();
			return;
		}
		goto IL_0a3c;
		IL_027a:
		T = Read(34079);
		C = A >= T;
		_z = (byte)(A - T);
		if (_z != 0)
		{
			T = Read(34074);
			C = A >= T;
			_z = (byte)(A - T);
			if (_z != 0)
			{
				T = Read(34076);
				C = A >= T;
				_z = (byte)(A - T);
				if (_z != 0)
				{
					T = Read(34075);
					C = A >= T;
					_z = (byte)(A - T);
					if (_z != 0)
					{
						T = Read(34077);
						C = A >= T;
						_z = (byte)(A - T);
						if (_z == 0)
						{
							A = R[23];
							if (A == 0)
							{
								R[1806]++;
								_n = (_z = R[1806]);
								goto IL_0428;
							}
						}
						goto IL_0633;
					}
				}
			}
			A = R[247];
			A &= 8;
			if (A != 0)
			{
				A = R[1145];
				_n = (_z = A);
				if (A == 0)
				{
					R[1883]++;
					A = 22;
					_n = (_z = A);
					At_7E187();
					return;
				}
				goto IL_0428;
			}
		}
		else
		{
			A = 143;
			Y = R[2];
			_n = (_z = Y);
			Write(Word(14) + Y, A);
			From(57604);
			FindNextFree41AXOrSomethingAndWriteToAssociated_7E292();
			if (_to != 57604)
			{
				return;
			}
			A = 129;
			R[1050 + X] = A;
			A = 2;
			R[237] = A;
			A = R[41];
			C = false;
			AddOnly(32);
			A &= 240;
			R[1065 + X] = A;
			A = R[77];
			C = false;
			Add(15);
			A &= 240;
			R[1060 + X] = A;
			A = R[59];
			AddOnly(0);
			R[1055 + X] = A;
			X = 0;
		}
		goto IL_0633;
		IL_0428:
		Back();
		return;
		IL_0a3c:
		A = 0;
		R[19] = A;
		R[1846]++;
		_n = (_z = R[1846]);
		At_7E18A();
	}

	private void At_7E187()
	{
		R[1846] = A;
		At_7E18A();
	}

	private void At_7E18A()
	{
		R[1830]++;
		X = 5;
		do
		{
			A = R[(byte)(182 + X)];
			_n = (_z = A);
			if (A != 0)
			{
				From(57749);
				At_7DD3D();
				if (_to != 57749)
				{
					return;
				}
				R[(byte)(182 + X)]++;
			}
			X--;
		}
		while (X < 128);
		X = R[16];
		_n = (_z = X);
		At_7E19D();
	}

	private void At_7E19D()
	{
		Back();
	}

	private void At_7E1B8()
	{
		R[0] = Y;
		A = 1;
		_n = (_z = A);
		R[1] = A;
		At_7E1BE();
	}

	private void At_7E1BE()
	{
		do
		{
			Y = R[0];
			_n = (_z = Y);
			From(57794);
			GenericCollisionTestWithLevelObjects_7EAE8();
			if (_to != 57794)
			{
				return;
			}
			From(57797);
			Go(34060);
			if (_to != 57797)
			{
				return;
			}
			if (C)
			{
				Y = R[0];
				A = R[(byte)(167 + X)];
				A |= Read(57422 + Y);
				_n = (_z = A);
				R[(byte)(167 + X)] = A;
				Back();
				return;
			}
			R[0]--;
			R[1]--;
			_n = (_z = R[1]);
		}
		while (R[1] < 128);
		Back();
	}

	private void RelatedToBreakableBlock_7E1DD()
	{
		From(57823);
		SwapToSavedPRG_7FFC9();
		if (_to == 57823)
		{
			From(57826);
			RelatedToBreakableBlocks_7E1E6();
			if (_to == 57826)
			{
				SwapToPRG0_7FFC5();
			}
		}
	}

	private void RelatedToBreakableBlocks_7E1E6()
	{
		A = R[1152];
		C = A >= 248;
		_n = (_z = (byte)(A - 248));
		if (A >= 248)
		{
			goto IL_025b;
		}
		Y = R[128];
		if (Y != 8)
		{
			_ = Y;
			_ = 9;
		}
		C = false;
		AddOnly(3);
		R[57] = A;
		A = R[1150];
		if (Y == 8)
		{
			R[57]--;
			R[57]--;
			R[57]--;
			A = R[204];
			C = false;
			Add(10);
			Y = R[95];
			Y--;
			AddOnly(Read(57819 + Y));
		}
		C = false;
		Add(4);
		Add(R[1836]);
		R[93] = A;
		A = R[1834];
		Add(0);
		R[75] = A;
		X = 16;
		Y = 28;
		_n = (_z = Y);
		From(57897);
		GenericCollisionTestWithLevelObjects_7EAE8();
		if (_to != 57897)
		{
			return;
		}
		T = Read(34078);
		C = A >= T;
		_n = (_z = (byte)(A - T));
		if (_z != 0)
		{
			From(57905);
			Go(34060);
			if (_to != 57905)
			{
				return;
			}
			if (!C)
			{
				goto IL_025b;
			}
		}
		else
		{
			A = R[1926];
			if (A != 0)
			{
				A = 66;
				Y = R[2];
				_n = (_z = Y);
				Write(Word(14) + Y, A);
				From(57922);
				FindNextFree41AXOrSomethingAndWriteToAssociated_7E292();
				if (_to != 57922)
				{
					return;
				}
				A = 1;
				R[1050 + X] = A;
				A = 4;
				R[237] = A;
				A = R[57];
				A &= 240;
				R[1065 + X] = A;
				A = R[93];
				A &= 240;
				R[1060 + X] = A;
				A = R[75];
				R[1055 + X] = A;
				A = R[128];
				C = true;
				Sub(8);
				C = A >= 2;
				if (A < 2)
				{
					A = 0;
					_n = (_z = A);
					R[1405] = A;
					Back();
					return;
				}
				if (A >= 2)
				{
					goto IL_0471;
				}
			}
		}
		A = R[128];
		C = true;
		Sub(8);
		C = A >= 2;
		_n = (_z = (byte)(A - 2));
		if (A >= 2)
		{
			A = 2;
			R[236] = A;
			goto IL_0471;
		}
		goto IL_0520;
		IL_025b:
		Back();
		return;
		IL_0520:
		Back();
		return;
		IL_0471:
		A = 24;
		R[1282] = A;
		Y = 0;
		A = R[1150];
		C = A >= R[204];
		if (A >= R[204])
		{
			Y++;
		}
		A = Read(57817 + Y);
		_n = (_z = A);
		R[112] = A;
		goto IL_0520;
	}

	private void FindNextFree41AXOrSomethingAndWriteToAssociated_7E292()
	{
		X = 4;
		while (true)
		{
			A = R[1050 + X];
			if (A == 0)
			{
				break;
			}
			X--;
			if (X >= 128)
			{
				X = 0;
				break;
			}
		}
		Y = R[2];
		A = Y;
		R[1070 + X] = A;
		A = R[14];
		R[1075 + X] = A;
		A = R[15];
		_n = (_z = A);
		R[1080 + X] = A;
		Back();
	}

	private void LinkHitRoutine_7E2EF()
	{
		Y = R[(byte)(161 + X)];
		A = R[1304];
		if (A == 0)
		{
			A = Read(28117 + Y);
			A &= 16;
			if (A != 0)
			{
				A = 10;
				C = Y >= 6;
				if (Y == 6)
				{
					A = 20;
				}
			}
			R[1512] = A;
		}
		A = Read(28153 + Y);
		A &= 15;
		_n = (_z = A);
		At_7E30D();
	}

	private void At_7E30D()
	{
		R[12] = A;
		A = R[1304];
		_n = (_z = A);
		if (A == 0)
		{
			A = 1;
			_n = (_z = A);
			R[233] = A;
			R[0] = A;
			From(58140);
			SetLinksRecoil_7E399();
			if (_to == 58140)
			{
				A = R[12];
				A <<= 1;
				A <<= 1;
				C = (A & 0x80) != 0;
				A <<= 1;
				AddOnly(R[1913]);
				Y = A;
				A = Read(58030 + Y);
				Y = R[1807];
				if (Y != 0)
				{
					A >>= 1;
				}
				R[12] = A;
				A = R[1908];
				C = true;
				Sub(R[12]);
				R[1908] = A;
				A = R[1871];
				A |= 64;
				R[1871] = A;
				if (!C)
				{
					A = 0;
					R[1908] = A;
					R[1172]++;
				}
				A = 32;
				R[1292] = A;
				A = 4;
				R[1304] = A;
				A = 0;
				R[1024] = A;
				A = R[167];
				A &= 251;
				R[167] = A;
				A = 254;
				_n = (_z = A);
				R[1405] = A;
				C = true;
				Back();
			}
		}
		else
		{
			C = false;
			Back();
		}
	}

	private void At_7E371()
	{
		A = 0;
		R[0] = A;
		A = R[11];
		if (A == 0)
		{
			A = 24;
			_n = (_z = A);
			R[1282] = A;
			From(58240);
			SetLinksRecoil_7E399();
			if (_to != 58240)
			{
				return;
			}
		}
		A = R[(byte)(96 + X)];
		_n = (_z = A);
		Push(A);
		From(58246);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to == 58246)
		{
			A = Pull();
			R[(byte)(96 + X)] = A;
			Y++;
			Y++;
			_n = (_z = Y);
			At_7E38C();
		}
	}

	private void At_7E38C()
	{
		A = Read(58217 + Y);
		Y = R[1038 + X];
		_n = (_z = Y);
		if (Y != 0)
		{
			C = (A & 0x80) != 0;
			A <<= 1;
			_n = (_z = A);
		}
		R[1086 + X] = A;
		Back();
	}

	private void SetLinksRecoil_7E399()
	{
		A = R[167];
		A &= 3;
		R[13] = A;
		A = R[(byte)(96 + X)];
		_n = (_z = A);
		Push(A);
		From(58276);
		DetermineEnemyFacingDirectionRelativeToLink_7DC91();
		if (_to != 58276)
		{
			return;
		}
		A = Pull();
		R[(byte)(96 + X)] = A;
		Y++;
		C = Y >= R[13];
		_n = (_z = (byte)(Y - R[13]));
		if (Y == R[13])
		{
			At_7E3B8();
			return;
		}
		A = R[0];
		_n = (_z = A);
		if (A == 0)
		{
			At_7E3B3();
		}
		else
		{
			At_7E3B1();
		}
	}

	private void At_7E3B1()
	{
		Y++;
		Y++;
		_n = (_z = Y);
		At_7E3B3();
	}

	private void At_7E3B3()
	{
		A = Read(58220 + Y);
		_n = (_z = A);
		R[112] = A;
		At_7E3B8();
	}

	private void At_7E3B8()
	{
		Back();
	}

	private void At_7E3B9()
	{
		A = R[18];
		C = (A & 1) != 0;
		A >>= 1;
		A = X;
		A &= 1;
		_n = (_z = A);
		if (A == 0)
		{
			Push(Flags);
			A = Pull();
			A ^= 1;
			Push(A);
			Flags = Pull();
		}
		if (C)
		{
			At_7E3B8();
			return;
		}
		From(58315);
		At_7E469();
		if (_to != 58315)
		{
			return;
		}
		Y = R[(byte)(135 + X)];
		A = Read(27927 + Y);
		A &= 192;
		C = A >= 128;
		if (A == 128)
		{
			Y = R[1808];
			_n = (_z = Y);
			if (Y == 0)
			{
				goto IL_052e;
			}
			C = (A & 0x80) != 0;
			A <<= 1;
		}
		R[217] = A;
		Y = 2;
		A = R[(byte)(119 + X)];
		if (A != 0)
		{
			if (A < 128)
			{
				Y--;
			}
			A = Y;
			C = A >= R[(byte)(102 + X)];
			_n = (_z = (byte)(A - R[(byte)(102 + X)]));
			if (A != R[(byte)(102 + X)])
			{
				At_7E441();
				return;
			}
		}
		A = R[19];
		_n = (_z = A);
		if (A == 0)
		{
			From(58355);
			At_7E9D8();
			if (_to != 58355)
			{
				return;
			}
			From(58358);
			IdemMaybe_7E9F9();
			if (_to != 58358)
			{
				return;
			}
			if (C)
			{
				A = R[217];
				if (A != 0)
				{
					C = A >= 64;
					_n = (_z = (byte)(A - 64));
					if (A == 64)
					{
						At_7E431();
						return;
					}
					A = R[1808];
					if (A != 0)
					{
						A = 0;
						_n = (_z = A);
						R[1100 + X] = A;
						From(58381);
						At_7E431();
						if (_to == 58381)
						{
							R[(byte)(119 + X)] = (byte)(R[(byte)(119 + X)] << 1);
							C = (R[(byte)(119 + X)] & 0x80) != 0;
							R[(byte)(119 + X)] = (byte)(R[(byte)(119 + X)] << 1);
							_n = (_z = R[(byte)(119 + X)]);
							Back();
						}
						return;
					}
				}
				Y = R[(byte)(135 + X)];
				A = Read(27927 + Y);
				Y = 16;
				A &= 16;
				if (A != 0)
				{
					A = 2;
					R[236] = A;
					Y = 0;
				}
				R[238] = Y;
				R[(byte)(48 + X)]--;
				R[(byte)(48 + X)]--;
				A = 242;
				_n = (_z = A);
				R[(byte)(135 + X)] = A;
				Back();
				return;
			}
		}
		goto IL_052e;
		IL_052e:
		From(58436);
		At_7E975();
		if (_to != 58436)
		{
			return;
		}
		From(58439);
		IdemMaybe_7E9F9();
		if (_to != 58439)
		{
			return;
		}
		if (!C)
		{
			At_7E441();
			return;
		}
		Y = R[(byte)(135 + X)];
		A = Read(27927 + Y);
		A &= 32;
		if (A == 0)
		{
			A = 0;
			R[(byte)(135 + X)] = A;
		}
		A = R[1304];
		_n = (_z = A);
		if (A != 0)
		{
			At_7E441();
			return;
		}
		A = Read(27927 + Y);
		A &= 7;
		_n = (_z = A);
		From(58467);
		At_7E30D();
		if (_to == 58467)
		{
			Y = R[(byte)(102 + X)];
			_n = (_z = Y);
			At_7E3B1();
		}
	}

	private void At_7E431()
	{
		A = 16;
		R[238] = A;
		Y = R[(byte)(102 + X)];
		A = Read(58414 + Y);
		R[(byte)(119 + X)] = A;
		A = 248;
		_n = (_z = A);
		R[1412 + X] = A;
		At_7E441();
	}

	private void At_7E441()
	{
		Back();
	}

	private void At_7E469()
	{
		Y = R[(byte)(135 + X)];
		A = Read(27927 + Y);
		Y = 3;
		A &= 8;
		if (A != 0)
		{
			Y = 10;
		}
		R[6] = Y;
		A = R[(byte)(48 + X)];
		C = false;
		AddOnly(7);
		R[5] = A;
		A = 2;
		R[7] = A;
		A = R[206];
		C = false;
		Add(3);
		_n = (_z = A);
		R[4] = A;
		At_7E48A();
	}

	private void At_7E48A()
	{
		Back();
	}

	private void At_7E48B()
	{
		A = R[(byte)(182 + X)];
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A == 1)
		{
			A = R[1038 + X];
			_n = (_z = A);
			if (A == 0)
			{
				Y = 1;
				do
				{
					R[17] = Y;
					A = R[141 + Y];
					_n = (_z = A);
					if (A != 0 && A < 128)
					{
						From(58531);
						At_7E4BC();
						if (_to != 58531)
						{
							return;
						}
						A = 1;
						_n = (_z = A);
						R[11] = A;
						From(58538);
						At_7E694();
						if (_to != 58538)
						{
							return;
						}
						Y = R[17];
						if (C)
						{
							A = R[109 + Y];
							Y = A;
							_n = (_z = Y);
							At_7E38C();
							return;
						}
					}
					Y--;
					_n = (_z = Y);
				}
				while (Y < 128);
			}
		}
		Back();
	}

	private void At_7E4BC()
	{
		A = R[90 + Y];
		C = true;
		SubOnly(R[1836]);
		C = false;
		AddOnly(2);
		R[0] = A;
		A = 4;
		R[2] = A;
		A = R[54 + Y];
		C = false;
		Add(4);
		R[1] = A;
		A = 6;
		_n = (_z = A);
		R[3] = A;
		Back();
	}

	private void At_7E4D9()
	{
		A = R[(byte)(161 + X)];
		if (A != 19)
		{
			Y = R[1799];
			Y--;
			if (Y >= 2)
			{
				A = R[18];
				C = (A & 1) != 0;
				A >>= 1;
				A = X;
				A &= 1;
				_n = (_z = A);
				if (A == 0)
				{
					Push(Flags);
					A = Pull();
					A ^= 1;
					Push(A);
					Flags = Pull();
				}
				if (C)
				{
					goto IL_04b3;
				}
			}
		}
		A = R[(byte)(182 + X)];
		C = A >= 1;
		if (A == 1)
		{
			A = R[1038 + X];
			if (A == 0)
			{
				A = R[200];
				A &= 6;
				C = (A & 0x80) != 0;
				A <<= 1;
				A |= R[201];
				A &= 252;
				_n = (_z = A);
				if (A == 0)
				{
					From(58639);
					At_7E942();
					if (_to != 58639)
					{
						return;
					}
					From(58642);
					At_7E975();
					if (_to != 58642)
					{
						return;
					}
					From(58645);
					IdemMaybe_7E9F9();
					if (_to != 58645)
					{
						return;
					}
					if (C)
					{
						A = R[(byte)(168 + X)];
						A |= 16;
						R[(byte)(168 + X)] = A;
						A = R[(byte)(161 + X)];
						C = A >= 1;
						_n = (_z = (byte)(A - 1));
						if (A == 1)
						{
							A = R[(byte)(175 + X)];
							A &= 127;
							C = A >= 8;
							_n = (_z = (byte)(A - 8));
							if (A < 8)
							{
								goto IL_03fa;
							}
							C = A >= 14;
							_n = (_z = (byte)(A - 14));
							if (A >= 14)
							{
								C = A >= 16;
								_n = (_z = (byte)(A - 16));
								if (A != 16)
								{
									C = A >= 17;
									_n = (_z = (byte)(A - 17));
									if (A != 17)
									{
										goto IL_03fa;
									}
								}
							}
						}
						goto IL_050f;
					}
				}
			}
		}
		goto IL_04b3;
		IL_03fa:
		From(58682);
		GetItem_7E771();
		if (_to == 58682)
		{
			A = 112;
			R[1180] = A;
			A = 0;
			R[1405] = A;
			R[112] = A;
			A = R[(byte)(175 + X)];
			A &= 127;
			_n = (_z = A);
			R[1181] = A;
			Back();
		}
		return;
		IL_04b3:
		A = R[(byte)(168 + X)];
		A &= 239;
		_n = (_z = A);
		R[(byte)(168 + X)] = A;
		goto IL_050f;
		IL_050f:
		Back();
	}

	private void At_7E558()
	{
		A = R[1808];
		_n = (_z = A);
		if (A != 0)
		{
			At_7E563();
			return;
		}
		A = R[(byte)(161 + X)];
		C = A >= 23;
		_n = (_z = (byte)(A - 23));
		if (A >= 23)
		{
			At_7E579();
		}
		else
		{
			At_7E563();
		}
	}

	private void At_7E563()
	{
		From(58725);
		CheckIfShieldProtectsFromSwordHit_7E5F3();
		if (_to != 58725)
		{
			return;
		}
		From(58728);
		At_7E9D8();
		if (_to != 58728)
		{
			return;
		}
		From(58731);
		IdemMaybe_7E9F9();
		if (_to == 58731)
		{
			if (!C)
			{
				At_7E579();
				return;
			}
			A = 2;
			R[236] = A;
			A = 0;
			_n = (_z = A);
			R[11] = A;
			At_7E371();
		}
	}

	private void At_7E579()
	{
		From(58747);
		CheckIfShieldProtectsFromSwordHit_7E5F3();
		if (_to != 58747)
		{
			return;
		}
		From(58750);
		At_7E975();
		if (_to != 58750)
		{
			return;
		}
		From(58753);
		IdemMaybe_7E9F9();
		if (_to != 58753)
		{
			return;
		}
		if (!C)
		{
			At_7E5F2();
			return;
		}
		From(58758);
		LinkHitRoutine_7E2EF();
		if (_to != 58758)
		{
			return;
		}
		if (C)
		{
			A = R[1092 + X];
			C = A >= 2;
			_n = (_z = (byte)(A - 2));
			if (A >= 2)
			{
				C = (R[1405] & 0x80) != 0;
				R[1405] = (byte)(R[1405] << 1);
				_n = (_z = R[1405]);
				From(58773);
				DetermineEnemyFacingDirectionRelativeToLink_7DC91();
				if (_to != 58773)
				{
					return;
				}
				A = Read(58710 + Y);
				_n = (_z = A);
				R[112] = A;
			}
		}
		Back();
	}

	private void At_7E5BA()
	{
		A = R[(byte)(42 + X)];
		Y = R[1092 + X];
		C = false;
		Add(Read(58780 + Y));
		R[5] = A;
		A = Read(58787 + Y);
		R[7] = A;
		A = R[205];
		Add(Read(58794 + Y));
		R[4] = A;
		A = Read(58801 + Y);
		R[6] = A;
		if (Y < 2)
		{
			A = R[(byte)(96 + X)];
			C = (A & 1) != 0;
			A >>= 1;
			if (C)
			{
				A = R[4];
				Add(13);
				R[4] = A;
			}
		}
		C = Y >= 4;
		_n = (_z = (byte)(Y - 4));
		if (Y != 4)
		{
			At_7E5F2();
			return;
		}
		Y = R[(byte)(96 + X)];
		A = R[4];
		Add(Read(58807 + Y));
		_n = (_z = A);
		R[4] = A;
		At_7E5F2();
	}

	private void At_7E5F2()
	{
		Back();
	}

	private void CheckIfShieldProtectsFromSwordHit_7E5F3()
	{
		Y = R[(byte)(145 + X)];
		A = R[528 + Y];
		C = false;
		Add(9);
		R[5] = A;
		A = 1;
		R[7] = A;
		A = R[531 + Y];
		R[4] = A;
		A = 14;
		R[6] = A;
		A = R[4];
		Add(R[6]);
		_n = (_z = A);
		if (!C)
		{
			At_7E616();
			return;
		}
		A = R[4];
		A ^= byte.MaxValue;
		_n = (_z = A);
		R[6] = A;
		At_7E616();
	}

	private void At_7E616()
	{
		Back();
	}

	private void At_7E617()
	{
		A = R[200];
		C = (A & 0x80) != 0;
		A <<= 1;
		A &= 12;
		A |= R[201];
		A &= 252;
		_n = (_z = A);
		if (A != 0)
		{
			At_7E616();
			return;
		}
		A = R[(byte)(42 + X)];
		Add(16);
		C = A >= 48;
		_n = (_z = (byte)(A - 48));
		if (A < 48)
		{
			At_7E616();
			return;
		}
		From(58924);
		At_7E5BA();
		if (_to != 58924)
		{
			return;
		}
		Y = 1;
		do
		{
			R[17] = Y;
			A = R[141 + Y];
			_n = (_z = A);
			if (A != 0 && A < 128)
			{
				From(58938);
				At_7E4BC();
				if (_to != 58938)
				{
					return;
				}
				From(58941);
				IdemMaybe_7E9F9();
				if (_to != 58941)
				{
					return;
				}
				Y = R[17];
				if (C)
				{
					A = 2;
					_n = (_z = A);
					R[236] = A;
					From(58952);
					At_7E6E8();
					if (_to != 58952)
					{
						return;
					}
				}
			}
			Y--;
			_n = (_z = Y);
		}
		while (Y < 128);
		From(58958);
		At_7E9A2();
		if (_to != 58958)
		{
			return;
		}
		From(58961);
		IdemMaybe_7E9F9();
		if (_to == 58961)
		{
			if (!C)
			{
				At_7E616();
			}
			else
			{
				At_7E654();
			}
		}
	}

	private void At_7E654()
	{
		A = 2;
		R[236] = A;
		A = 0;
		R[11] = A;
		A = Pull();
		A = Pull();
		A = R[128];
		C = A >= 9;
		_n = (_z = (byte)(A - 9));
		if (A == 9)
		{
			A = 254;
			_n = (_z = A);
			R[1405] = A;
			Back();
		}
		else
		{
			At_7E371();
		}
	}

	private void SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677()
	{
		A = R[1152];
		C = A >= 248;
		_n = (_z = (byte)(A - 248));
		if (A == 248)
		{
			At_7E6A6();
			return;
		}
		Y = R[(byte)(161 + X)];
		A = Read(28225 + Y);
		A &= 16;
		_n = (_z = A);
		if (A != 0)
		{
			At_7E6A6();
			return;
		}
		A = R[(byte)(182 + X)];
		C = A >= 1;
		_n = (_z = (byte)(A - 1));
		if (A != 1)
		{
			At_7E6A6();
			return;
		}
		From(59023);
		At_7E9A2();
		if (_to == 59023)
		{
			A = 0;
			_n = (_z = A);
			R[11] = A;
			At_7E694();
		}
	}

	private void At_7E694()
	{
		Y = R[(byte)(161 + X)];
		C = Y >= 19;
		_n = (_z = (byte)(Y - 19));
		if (Y == 19)
		{
			At_7E6AC();
			return;
		}
		C = Y >= 2;
		_n = (_z = (byte)(Y - 2));
		if (Y == 2)
		{
			At_7E6AC();
			return;
		}
		From(59040);
		At_7E942();
		if (_to != 59040)
		{
			return;
		}
		From(59043);
		IdemMaybe_7E9F9();
		if (_to != 59043)
		{
			return;
		}
		if (!C)
		{
			At_7E6A6();
			return;
		}
		Y = R[(byte)(161 + X)];
		A = R[11];
		if (A == 0)
		{
			A = Read(28117 + Y);
			A &= 32;
			_n = (_z = A);
			if (A != 0)
			{
				At_7E654();
				return;
			}
		}
		A = R[11];
		if (A == 0)
		{
			C = Y >= 1;
			if (Y == 1)
			{
				A = R[1038 + X];
				_n = (_z = A);
				if (A != 0)
				{
					At_7E6AC();
					return;
				}
			}
		}
		A = R[11];
		if (A != 0)
		{
			A = Read(28117 + Y);
			A &= 32;
			if (A != 0)
			{
				Y = R[17];
				A = R[1482 + Y];
				if (A != 0)
				{
					goto IL_028e;
				}
			}
			Y = R[(byte)(161 + X)];
			A = Read(28153 + Y);
			A &= 32;
			if (A != 0)
			{
				goto IL_028e;
			}
		}
		A = R[128];
		C = A >= 8;
		if (A == 8)
		{
			A = R[11];
			if (A == 0)
			{
				A = R[41];
				C = A >= R[(byte)(42 + X)];
				_n = (_z = (byte)(A - R[(byte)(42 + X)]));
				if (A < R[(byte)(42 + X)])
				{
					At_7E6A6();
					return;
				}
				A = 0;
				R[1405] = A;
			}
		}
		A = R[(byte)(168 + X)];
		A &= 32;
		_n = (_z = A);
		if (A != 0)
		{
			At_7E6AD();
			return;
		}
		A = R[(byte)(168 + X)];
		A |= 32;
		R[(byte)(168 + X)] = A;
		A = R[128];
		C = A >= 9;
		if (A == 9)
		{
			A = R[11];
			if (A == 0)
			{
				A = 254;
				R[1405] = A;
			}
		}
		Y = R[1911];
		_n = (_z = Y);
		At_7E726();
		return;
		IL_028e:
		Y = R[17];
		_n = (_z = Y);
		At_7E6E8();
	}

	private void At_7E6A6()
	{
		A = R[(byte)(168 + X)];
		A &= 223;
		_n = (_z = A);
		R[(byte)(168 + X)] = A;
		At_7E6AC();
	}

	private void At_7E6AC()
	{
		C = false;
		At_7E6AD();
	}

	private void At_7E6AD()
	{
		Back();
	}

	private void At_7E6E8()
	{
		A = 0;
		R[125 + Y] = A;
		A = 242;
		_n = (_z = A);
		R[141 + Y] = A;
		Back();
	}

	private void At_7E726()
	{
		A = 48;
		R[1038 + X] = A;
		A = 16;
		R[237] = A;
		A = R[(byte)(194 + X)];
		C = true;
		Sub(Read(58988 + Y));
		_z = A;
		R[(byte)(194 + X)] = A;
		if (_z != 0 && C)
		{
			A = R[(byte)(161 + X)];
			if (A != 1)
			{
				A = R[128];
				C = A >= 9;
				_n = (_z = (byte)(A - 9));
				if (A != 9)
				{
					From(59209);
					At_7E371();
					if (_to != 59209)
					{
						return;
					}
				}
				C = true;
				Back();
				return;
			}
		}
		else
		{
			Y = R[(byte)(161 + X)];
			C = Y >= 1;
			_n = (_z = (byte)(Y - 1));
			if (Y != 1)
			{
				MonsterDeath_7E880();
				return;
			}
		}
		A = R[(byte)(175 + X)];
		A &= 127;
		C = A >= 8;
		if (A >= 8)
		{
			C = A >= 14;
			_n = (_z = (byte)(A - 14));
			if (A < 14)
			{
				GetItem_7E771();
				return;
			}
			C = A >= 16;
			_n = (_z = (byte)(A - 16));
			if (A == 16)
			{
				GetItem_7E771();
				return;
			}
			C = A >= 17;
			_n = (_z = (byte)(A - 17));
			if (A == 17)
			{
				GetItem_7E771();
				return;
			}
		}
		A = 0;
		_n = (_z = A);
		R[1038 + X] = A;
		R[237] = A;
		Back();
	}

	private void GetItem_7E771()
	{
		A = R[(byte)(175 + X)];
		if (A < 128)
		{
			A = R[(byte)(60 + X)];
			X = A;
			_n = (_z = X);
			From(59258);
			SetItemRAMBitTo0Bits03_7C295();
			if (_to != 59258)
			{
				return;
			}
			X = R[16];
		}
		A = R[(byte)(175 + X)];
		A &= 127;
		Y = A;
		C = Y >= 8;
		if (Y < 8)
		{
			A = 160;
			R[1867] = A;
			A = 16;
			R[235] = A;
			A = Read(1925 + Y);
			A |= 1;
			_n = (_z = A);
			Write(1925 + Y, A);
		}
		else
		{
			A = 8;
			R[239] = A;
			C = Y >= 8;
			if (Y != 8)
			{
				C = Y >= 14;
				_n = (_z = (byte)(Y - 14));
				if (Y >= 14)
				{
					if (Y < 16)
					{
						A = 16;
						R[235] = A;
						A = 0;
						R[239] = A;
						A = Y;
						X = A;
						T = (byte)(Read(1909 + X) + 1);
						Write(1909 + X, T);
						if (X == 14)
						{
							Y = Read(1909 + X);
							if (Y >= 7)
							{
								A = R[1949];
								A |= 8;
								R[1949] = A;
							}
						}
						A = Y;
						A <<= 1;
						A <<= 1;
						A <<= 1;
						C = (A & 0x80) != 0;
						A <<= 1;
						R[1790 + X] = A;
						X = R[16];
						_n = (_z = X);
						RemoveEnemyOrItem_7DD47();
						return;
					}
					A = 16;
					R[235] = A;
					A = 0;
					R[239] = A;
					C = Y >= 18;
					if (Y == 18)
					{
						R[1792]++;
						_n = (_z = R[1792]);
						if (_z != 0)
						{
							goto IL_07ef;
						}
					}
					C = Y >= 19;
					if (Y == 19)
					{
						A = R[1948];
						A |= 32;
						_n = (_z = A);
						R[1948] = A;
						if (_z != 0)
						{
							goto IL_07ef;
						}
					}
					C = Y >= 20;
					if (Y == 20)
					{
						A = R[1944];
						A |= 16;
						_n = (_z = A);
						R[1944] = A;
						if (_z != 0)
						{
							goto IL_07ef;
						}
					}
					C = Y >= 21;
					if (Y == 21)
					{
						A = R[1946];
						A |= 64;
						_n = (_z = A);
						R[1946] = A;
						if (_z != 0)
						{
							goto IL_07ef;
						}
					}
					A = 8;
					R[239] = A;
					A = 0;
					R[235] = A;
					A = 16;
					R[1506] = A;
					A = R[1923];
					A <<= 1;
					A <<= 1;
					A <<= 1;
					A <<= 1;
					R[1507] = A;
					A = Y;
					C = true;
					SubOnly(16);
					Y = A;
					A = R[1804];
					C = false;
					Add(R[1506 + Y]);
					_n = (_z = A);
					R[1804] = A;
					goto IL_07ef;
				}
				From(59382);
				MonsterDeath_7E880();
				if (_to == 59382)
				{
					A = R[(byte)(175 + X)];
					A &= 127;
					Y = A;
					A = Read(59366 + Y);
					R[1044 + X] = A;
					A = 8;
					R[239] = A;
					A = 0;
					_n = (_z = A);
					R[1284 + X] = A;
					Back();
				}
				return;
			}
			A = R[1832];
			if (A != 0)
			{
				A = 0;
				R[1832] = A;
				A = R[2043];
				if (A == 0)
				{
					A = 2;
					R[235] = A;
				}
			}
			R[1939]++;
			_n = (_z = R[1939]);
		}
		RemoveEnemyOrItem_7DD47();
		return;
		IL_07ef:
		RemoveEnemyOrItem_7DD47();
	}

	private void MonsterDeath_7E880()
	{
		Y = R[(byte)(161 + X)];
		A = Read(28117 + Y);
		A &= 15;
		R[1044 + X] = A;
		A = Read(28153 + Y);
		A &= 192;
		if (A != 0)
		{
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			X = A;
			Y = A;
			R[1502 + X]++;
			A = R[1502 + X];
			C = A >= 6;
			if (A == 6)
			{
				A = 0;
				R[1502 + X] = A;
				X = R[16];
				R[1044 + X] = (byte)((uint)(R[1044 + X] >> 1) | (C ? 128u : 0u));
				A = R[1307 + X];
				A &= 7;
				C = Y >= 2;
				if (Y == 2)
				{
					Add(7);
				}
				Y = A;
				A = Read(59504 + Y);
				R[1166 + X] = A;
			}
		}
		X = R[16];
		A = 37;
		R[1284 + X] = A;
		A = 0;
		R[1086 + X] = A;
		A = 2;
		R[(byte)(182 + X)] = A;
		A = 4;
		_n = (_z = A);
		R[239] = A;
		C = true;
		Back();
	}

	private void ChangeEnemyFacingDirectionAndXVelocity_7E8EB()
	{
		A = R[(byte)(96 + X)];
		A ^= 3;
		R[(byte)(96 + X)] = A;
		A = R[(byte)(113 + X)];
		A ^= byte.MaxValue;
		Y = A;
		Y++;
		_n = (_z = Y);
		R[(byte)(113 + X)] = Y;
		Back();
	}

	private void At_7E942()
	{
		Y = R[(byte)(161 + X)];
		A = Read(28189 + Y);
		A <<= 1;
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = R[205];
		_n = (_z = A);
		At_7E94C();
	}

	private void At_7E94C()
	{
		C = false;
		AddOnly(Read(59642 + Y));
		R[4] = A;
		A = Read(59643 + Y);
		R[6] = A;
		A = R[(byte)(42 + X)];
		C = false;
		Add(Read(59644 + Y));
		R[5] = A;
		A = Read(59645 + Y);
		R[7] = A;
		A = R[4];
		Add(R[6]);
		_n = (_z = A);
		if (C)
		{
			A = R[4];
			A ^= byte.MaxValue;
			_n = (_z = A);
			R[6] = A;
		}
		Back();
	}

	private void At_7E975()
	{
		A = R[204];
		C = false;
		AddOnly(9);
		R[0] = A;
		A = 13;
		R[2] = A;
		Y = R[23];
		A = R[41];
		C = false;
		Add(Read(59761 + Y));
		R[1] = A;
		A = Read(59763 + Y);
		R[3] = A;
		A = R[0];
		Add(R[2]);
		_n = (_z = A);
		if (C)
		{
			A = R[0];
			A ^= byte.MaxValue;
			_n = (_z = A);
			R[2] = A;
		}
		Back();
	}

	private void At_7E9A2()
	{
		Y = 0;
		A = R[1150];
		Push(A);
		if (A < R[204])
		{
			Y++;
		}
		A = Pull();
		C = false;
		AddOnly(Read(59804 + Y));
		R[0] = A;
		A = 14;
		R[2] = A;
		Y = 0;
		A = R[128];
		if (A == 8 || A == 9)
		{
			Y++;
		}
		A = R[1152];
		C = false;
		Add(Read(59806 + Y));
		R[1] = A;
		A = Read(59808 + Y);
		_n = (_z = A);
		R[3] = A;
		Back();
	}

	private void At_7E9D8()
	{
		Y = R[159];
		Y--;
		A = R[204];
		C = false;
		AddOnly(8);
		C = false;
		AddOnly(Read(59860 + Y));
		R[0] = A;
		A = 5;
		R[2] = A;
		Y = R[23];
		A = R[41];
		C = false;
		Add(Read(59862 + Y));
		R[1] = A;
		A = 12;
		_n = (_z = A);
		R[3] = A;
		Back();
	}

	private void IdemMaybe_7E9F9()
	{
		X = 1;
		do
		{
			A = R[(byte)(4 + X)];
			C = true;
			SubOnly(R[X]);
			C = false;
			AddOnly(R[(byte)(6 + X)]);
			R[15] = A;
			A = R[(byte)(2 + X)];
			C = false;
			Add(R[(byte)(6 + X)]);
			C = A >= R[15];
			if (A < R[15])
			{
				break;
			}
			X--;
		}
		while (X < 128);
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void At_7EA14()
	{
		Y = 30;
		_n = (_z = Y);
		if (Y != 0)
		{
			At_7EA1E();
		}
		else
		{
			At_7EA18();
		}
	}

	private void At_7EA18()
	{
		Y = 30;
		_n = (_z = Y);
		if (Y != 0)
		{
			At_7EA24();
		}
		else
		{
			At_7EA1C();
		}
	}

	private void At_7EA1C()
	{
		Y = 31;
		_n = (_z = Y);
		At_7EA1E();
	}

	private void At_7EA1E()
	{
		A = R[(byte)(48 + X)];
		C = A >= 144;
		_n = (_z = (byte)(A - 144));
		if (A < 144)
		{
			At_7EA31();
		}
		else
		{
			At_7EA24();
		}
	}

	private void At_7EA24()
	{
		A = X;
		C = false;
		Add(7);
		X = A;
		_n = (_z = X);
		From(59947);
		GenericCollisionTestWithLevelObjects_7EAE8();
		if (_to == 59947)
		{
			From(59950);
			Go(34060);
			if (_to == 59950)
			{
				X = R[16];
				_n = (_z = X);
				At_7EA31();
			}
		}
	}

	private void At_7EA31()
	{
		Back();
	}

	private void At_7EA32()
	{
		Y = R[(byte)(161 + X)];
		A = Read(28225 + Y);
		A &= 15;
		R[9] = A;
		X++;
		A = R[(byte)(167 + X)];
		A &= 240;
		R[(byte)(167 + X)] = A;
		A = 21;
		C = false;
		Add(R[9]);
		R[0] = A;
		A = 0;
		_n = (_z = A);
		R[1] = A;
		From(59983);
		At_7E1BE();
		if (_to != 59983)
		{
			return;
		}
		A = 20;
		C = false;
		Add(R[9]);
		R[0] = A;
		A = 0;
		_n = (_z = A);
		R[1] = A;
		From(59997);
		At_7E1BE();
		if (_to != 59997)
		{
			return;
		}
		A = R[2];
		C = true;
		SubOnly(16);
		R[1099] = A;
		A = R[14];
		R[218] = A;
		A = R[15];
		R[219] = A;
		A = 1;
		Y = R[(byte)(112 + X)];
		if (Y < 128)
		{
			A >>= 1;
		}
		C = false;
		AddOnly(16);
		C = false;
		Add(R[9]);
		R[0] = A;
		Push(A);
		A = 0;
		_n = (_z = A);
		R[1] = A;
		From(60036);
		At_7E1BE();
		if (_to == 60036)
		{
			A = Pull();
			C = false;
			Add(2);
			R[0] = A;
			A = 0;
			_n = (_z = A);
			R[1] = A;
			From(60049);
			At_7E1BE();
			if (_to == 60049)
			{
				X--;
				A = R[14];
				R[220] = A;
				A = R[15];
				R[221] = A;
				A = R[3];
				_n = (_z = A);
				R[217] = A;
				Back();
			}
		}
	}

	private void GenericCollisionTestWithLevelObjects_7EAE8()
	{
		R[12] = Y;
		A = R[(byte)(77 + X)];
		C = false;
		Add(Read(60064 + Y));
		R[14] = A;
		A = R[(byte)(59 + X)];
		AddOnly(0);
		C = A >= 4;
		if (A < 4)
		{
			Y = A;
			A = R[14];
			A >>= 1;
			A >>= 1;
			A >>= 1;
			A >>= 1;
			C = false;
			AddOnly(Read(60128 + Y));
			R[14] = A;
			A = Read(60132 + Y);
			R[15] = A;
			Y = R[12];
			A = R[(byte)(41 + X)];
			C = false;
			Add(Read(60096 + Y));
			A &= 240;
			R[2] = A;
			Y = A;
			C = Y >= 208;
			if (Y < 208)
			{
				A = Read(Word(14) + Y);
				_n = (_z = A);
				goto IL_024e;
			}
		}
		A = 64;
		T = Read(3761);
		_n = T;
		_z = (byte)(T & A);
		V = (T & 0x40) != 0;
		goto IL_024e;
		IL_024e:
		R[3] = A;
		Back();
	}

	private void At_7EBEF()
	{
		Back();
	}

	private void LinksDisplayRoutine_7EBF0()
	{
		A = R[1165];
		_n = (_z = A);
		if (A != 0)
		{
			At_7EBEF();
			return;
		}
		X = 0;
		R[17] = X;
		A = 8;
		R[144] = A;
		Y = 0;
		_n = (_z = Y);
		From(60417);
		At_7F27D();
		if (_to == 60417)
		{
			At_7EC02();
		}
	}

	private void At_7EC02()
	{
		X = R[17];
		A = R[(byte)(41 + X)];
		C = X >= 0;
		if (X == 0)
		{
			Y = R[1145];
			if (Y != 0)
			{
				Y = R[(byte)(128 + X)];
				C = Y >= 6;
				if (Y == 6)
				{
					Sub(4);
				}
			}
		}
		R[0] = A;
		A = 248;
		R[1152 + X] = A;
		A = R[19];
		if (A != 0)
		{
			A = R[200];
			A &= 6;
			_n = (_z = A);
			if (A != 0)
			{
				At_7EBEF();
				return;
			}
			A = R[18];
			A &= 56;
			A >>= 1;
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			Y = A;
			A = R[41];
			Add(8);
			Add(Read(60336 + Y));
			R[520] = A;
			A = R[204];
			AddOnly(12);
			R[523] = A;
			A = R[18];
			A &= 4;
			C = (A & 1) != 0;
			A >>= 1;
			Add(104);
			R[521] = A;
			Y = 1;
			A = R[1292];
			_n = (_z = A);
			if (A != 0)
			{
				C = (A & 1) != 0;
				A >>= 1;
				A &= 3;
				Y = A;
				_n = (_z = Y);
			}
			R[522] = Y;
			At_7EBEF();
			return;
		}
		A = R[1874];
		if (A != 0)
		{
			A = R[41];
			if (A >= 128)
			{
				A = R[112];
				if (A != 0)
				{
					A = R[18];
					A >>= 1;
					A >>= 1;
					A >>= 1;
					A >>= 1;
					A &= 7;
					Y = A;
					A = R[0];
					C = true;
					Sub(Read(60336 + Y));
					R[0] = A;
				}
			}
		}
		Y = R[(byte)(144 + X)];
		A = R[(byte)(128 + X)];
		X = A;
		A = Read(60311 + X);
		X = A;
		A = R[200];
		A &= 192;
		if (A == 0)
		{
			A = R[1874];
			Push(A);
			A = R[1806];
			_n = (_z = A);
			if (A == 0)
			{
				R[1874] = A;
			}
			From(60509);
			SwordSlashDisplayMaybe_7ED7A();
			if (_to != 60509)
			{
				return;
			}
			A = Pull();
			R[1874] = A;
		}
		A = R[200];
		A &= 48;
		_n = (_z = A);
		if (A == 0)
		{
			From(60522);
			SwordSlashDisplayMaybe_7ED7A();
			if (_to != 60522)
			{
				return;
			}
		}
		Y = 20;
		do
		{
			A = R[521 + Y];
			if (A == 245)
			{
				A = 248;
				R[520 + Y] = A;
			}
			Y--;
			Y--;
			Y--;
			Y--;
		}
		while (Y < 128);
		X = R[17];
		Y = R[(byte)(144 + X)];
		A = R[515 + Y];
		R[(byte)(21 + X)] = A;
		A = R[(byte)(128 + X)];
		if (A == 11)
		{
			A = 64;
			R[522 + Y] = A;
			R[534 + Y] = A;
		}
		Push(A);
		A = R[(byte)(159 + X)];
		X = A;
		X--;
		A = Pull();
		if (A == 5)
		{
			A = 50;
			R[537 + Y] = A;
			X = R[17];
			A = R[(byte)(41 + X)];
			R[536 + Y] = A;
		}
		else
		{
			if (A != 7)
			{
				C = A >= 8;
				_n = (_z = (byte)(A - 8));
				if (A == 8)
				{
					At_7ECEA();
					return;
				}
				goto IL_0980;
			}
			A = 84;
			R[537 + Y] = A;
			X = R[17];
			A = R[(byte)(41 + X)];
			C = false;
			AddOnly(16);
			R[536 + Y] = A;
		}
		A = R[(byte)(204 + X)];
		Push(A);
		A = R[(byte)(159 + X)];
		X = A;
		A = Pull();
		C = false;
		AddOnly(12);
		C = false;
		Add(Read(60331 + X));
		_n = (_z = A);
		R[539 + Y] = A;
		Push(Flags);
		X--;
		if (X != 0)
		{
			A = Pull();
			A ^= 1;
			Push(A);
		}
		Flags = Pull();
		if (C)
		{
			A = 248;
			R[536 + Y] = A;
		}
		X = R[17];
		A = R[536 + Y];
		R[1152 + X] = A;
		A = R[539 + Y];
		R[1150 + X] = A;
		goto IL_0980;
		IL_0980:
		X = R[17];
		A = R[(byte)(128 + X)];
		C = A >= 9;
		_n = (_z = (byte)(A - 9));
		if (A == 9)
		{
			From(60684);
			At_7ECEA();
			if (_to != 60684)
			{
				return;
			}
			C = false;
			AddOnly(37);
			R[1152 + X] = A;
			A = R[(byte)(204 + X)];
			C = false;
			Add(16);
			R[1150 + X] = A;
		}
		A = R[128];
		C = A >= 12;
		_n = (_z = (byte)(A - 12));
		if (A >= 12)
		{
			A = R[1181];
			A <<= 1;
			Y = A;
			A = Read(61055 + Y);
			R[545] = A;
			A = Read(61056 + Y);
			R[549] = A;
			A = R[41];
			C = true;
			SubOnly(16);
			R[544] = A;
			R[548] = A;
			A = R[204];
			C = false;
			Add(8);
			R[547] = A;
			Add(8);
			R[551] = A;
			A = 1;
			R[546] = A;
			A = 65;
			R[550] = A;
			Y = R[1181];
			C = Y >= 16;
			_n = (_z = (byte)(Y - 16));
			if (Y >= 16)
			{
				A = Read(61692 + Y);
				R[546] = A;
				A |= 64;
				_n = (_z = A);
				R[550] = A;
			}
		}
		Back();
	}

	private void At_7ECEA()
	{
		X = R[17];
		A = R[(byte)(21 + X)];
		Y = R[(byte)(159 + X)];
		C = false;
		AddOnly(Read(60333 + Y));
		R[1150 + X] = A;
		Y = R[(byte)(144 + X)];
		A = R[(byte)(41 + X)];
		C = true;
		Sub(4);
		_n = (_z = A);
		R[1152 + X] = A;
		Back();
	}

	private void SwordSlashDisplayMaybe_7ED7A()
	{
		R[8] = Y;
		R[9] = X;
		A = Read(60197 + X);
		R[513 + Y] = A;
		A = Read(60198 + X);
		R[517 + Y] = A;
		A = Read(60199 + X);
		R[521 + Y] = A;
		A = 0;
		R[1] = A;
		X = R[17];
		A = R[(byte)(200 + X)];
		R[11] = A;
		A = R[(byte)(204 + X)];
		Push(A);
		A = R[(byte)(159 + X)];
		Y = R[(byte)(128 + X)];
		X = A;
		A = Pull();
		if (Y == 4)
		{
			C = false;
			Add(Read(60791 + X));
			Push(A);
			R[217] = X;
			X = 0;
			Y = 0;
			_n = (_z = Y);
			From(60852);
			At_7F2D3();
			if (_to != 60852)
			{
				return;
			}
			A >>= 1;
			A >>= 1;
			A >>= 1;
			R[217]--;
			if (R[217] == 0)
			{
				A >>= 1;
				A >>= 1;
			}
			R[11] = A;
			A = Pull();
		}
		R[2] = A;
		X = R[17];
		A = R[(byte)(159 + X)];
		X = R[9];
		Y = R[8];
		A >>= 1;
		if (A == 0)
		{
			R[11] = (byte)(R[11] << 1);
			A = Read(60197 + X);
			R[521 + Y] = A;
			A = Read(60199 + X);
			R[513 + Y] = A;
			A = R[2];
			C = false;
			AddOnly(8);
			R[2] = A;
			A = 64;
			R[1] = A;
		}
		X = R[17];
		A = R[1292 + X];
		if (A != 0)
		{
			A >>= 1;
			A &= 3;
		}
		A |= R[1];
		A |= Read(1874 + X);
		X = R[181];
		X--;
		if (X != 0)
		{
			A |= 32;
		}
		R[514 + Y] = A;
		R[518 + Y] = A;
		R[522 + Y] = A;
		R[526 + Y] = A;
		A = R[0];
		R[512 + Y] = A;
		R[516 + Y] = A;
		R[520 + Y] = A;
		C = false;
		AddOnly(16);
		R[0] = A;
		A = 8;
		R[10] = A;
		X = 3;
		do
		{
			A = R[10];
			A &= R[11];
			if (A != 0)
			{
				A = 248;
				R[512 + Y] = A;
			}
			Y++;
			Y++;
			Y++;
			Y++;
			R[10] = (byte)(R[10] >> 1);
			X--;
		}
		while (X != 0);
		Y = R[8];
		X = R[9];
		A = R[2];
		R[515 + Y] = A;
		C = false;
		AddOnly(8);
		R[519 + Y] = A;
		C = false;
		AddOnly(8);
		R[523 + Y] = A;
		X++;
		X++;
		X++;
		A = Y;
		C = false;
		Add(12);
		Y = A;
		_n = (_z = Y);
		Back();
	}

	private void At_7EF03()
	{
		From(61189);
		At_7F216();
		if (_to == 61189)
		{
			At_7EF06();
		}
	}

	private void At_7EF06()
	{
		X = R[16];
		_n = (_z = X);
		At_7EF08();
	}

	private void At_7EF08()
	{
		A = R[510 + Y];
		A |= 64;
		_n = (_z = A);
		R[510 + Y] = A;
		Back();
	}

	private void Display_7EF11()
	{
		A = R[1038 + X];
		if (A != 0)
		{
			R[1038 + X]--;
		}
		A = R[(byte)(42 + X)];
		R[0] = A;
		A = R[205];
		R[1] = A;
		A = R[(byte)(96 + X)];
		R[2] = A;
		A = 0;
		R[3] = A;
		A = R[(byte)(161 + X)];
		Y = A;
		A = Read(28117 + Y);
		C = (A & 0x80) != 0;
		A <<= 1;
		R[3] = (byte)((uint)(R[3] << 1) | (C ? 1u : 0u));
		C = (A & 0x80) != 0;
		A <<= 1;
		R[3] = (byte)((uint)(R[3] << 1) | (C ? 1u : 0u));
		A = Y;
		C = (A & 0x80) != 0;
		A <<= 1;
		Y = A;
		A = Read(28261 + Y);
		R[14] = A;
		A = Read(28262 + Y);
		R[15] = A;
		Y = R[(byte)(145 + X)];
		_n = (_z = Y);
		Go(Word(14));
	}

	private void EnemyRoutines2Elevator_7EF47()
	{
		X = 6;
		_n = (_z = X);
		From(61259);
		At_7F216();
		if (_to != 61259)
		{
			return;
		}
		X--;
		X--;
		Y++;
		Y++;
		Y++;
		Y++;
		A = R[0];
		C = false;
		Add(24);
		_n = (_z = A);
		R[0] = A;
		From(61275);
		At_7F216();
		if (_to == 61275)
		{
			A = R[0];
			C = true;
			SubOnly(16);
			R[512 + Y] = A;
			C = true;
			SubOnly(40);
			R[500 + Y] = A;
			A = R[1];
			C = false;
			Add(16);
			R[503 + Y] = A;
			R[515 + Y] = A;
			X = 172;
			A = R[201];
			A &= 2;
			if (A != 0)
			{
				X = 245;
			}
			A = X;
			R[501 + Y] = A;
			R[513 + Y] = A;
			A = 1;
			R[502 + Y] = A;
			R[514 + Y] = A;
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void EnemyRoutines2BotAndBit_7EF91()
	{
		A = 2;
		R[2] = A;
		A = R[(byte)(129 + X)];
		X = 38;
		C = A >= 0;
		_n = (_z = A);
		if (A != 0)
		{
			X++;
			X++;
			_n = (_z = X);
		}
		From(61345);
		At_7F216();
		if (_to != 61345)
		{
			return;
		}
		A = Y;
		X = A;
		Y = R[16];
		A = R[175 + Y];
		if (A != 0)
		{
			A = R[18];
			A &= 4;
			if (A == 0)
			{
				R[507 + X]++;
				R[511 + X]--;
			}
		}
		A = R[506 + X];
		A |= 64;
		R[510 + X] = A;
		X = R[16];
		_n = (_z = X);
		Back();
	}

	private void EnemyRoutines2Myu_7EFC2()
	{
		A = 2;
		R[2] = A;
		A = R[(byte)(129 + X)];
		X = 42;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A != 0)
		{
			X++;
			X++;
			_n = (_z = X);
		}
		At_7EF03();
	}

	private void EnemyRoutines2Unknown_7EFD2()
	{
		A = 2;
		R[2] = A;
		A = R[(byte)(175 + X)];
		X = 32;
		C = A >= 0;
		_n = (_z = A);
		if (A != 0)
		{
			X = 34;
			C = A >= 8;
			_n = (_z = (byte)(A - 8));
			if (A >= 8)
			{
				X = 36;
				_n = (_z = X);
			}
		}
		At_7F0C6();
	}

	private void EnemyRoutines2Moa_7EFF2()
	{
		A = 1;
		R[2] = A;
		A = R[(byte)(113 + X)];
		if (A >= 128)
		{
			R[2]++;
		}
		X = 30;
		A = R[18];
		A &= 16;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[3];
			A |= 128;
			_n = (_z = A);
			R[3] = A;
		}
		From(61452);
		At_7F216();
		if (_to == 61452)
		{
			X = R[16];
			Y = R[(byte)(145 + X)];
			A = R[(byte)(113 + X)];
			if (A >= 128)
			{
				A ^= byte.MaxValue;
			}
			A >>= 1;
			A >>= 1;
			X = A;
			A = R[519 + Y];
			C = true;
			Sub(Read(61417 + X));
			R[519 + Y] = A;
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void EnemyRoutines2Deeler_7F027()
	{
		A = R[3];
		Y = R[(byte)(175 + X)];
		if (Y == 0)
		{
			A |= 128;
		}
		_n = Y;
		if (_n >= 128)
		{
			R[0]++;
			R[0]++;
		}
		R[3] = A;
		Y = R[(byte)(145 + X)];
		A = R[18];
		A >>= 1;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		A &= 1;
		X = A;
		X++;
		R[2] = X;
		X = 16;
		_n = (_z = X);
		From(61514);
		At_7F0C6();
		if (_to != 61514)
		{
			return;
		}
		A = R[201];
		A &= 12;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[(byte)(175 + X)];
			_n = (_z = A);
			if (A < 128)
			{
				Y = R[(byte)(145 + X)];
				A = R[(byte)(42 + X)];
				C = true;
				Sub(R[1501]);
				_n = (_z = A);
				if (A != 0)
				{
					Y = byte.MaxValue;
					do
					{
						Y++;
						C = true;
						SubOnly(3);
					}
					while (A < 128);
					R[0] = Y;
					Y = R[(byte)(145 + X)];
					A = R[18];
					C = (A & 1) != 0;
					A >>= 1;
					A = R[0];
					if (C)
					{
						A = 0;
					}
					A >>= 1;
					C = false;
					Add(R[1501]);
					R[520 + Y] = A;
					Add(R[0]);
					R[524 + Y] = A;
					Add(R[0]);
					R[528 + Y] = A;
					A = R[205];
					R[523 + Y] = A;
					R[527 + Y] = A;
					R[531 + Y] = A;
					A = 1;
					R[522 + Y] = A;
					R[526 + Y] = A;
					R[530 + Y] = A;
					A = 190;
					_n = (_z = A);
					R[521 + Y] = A;
					R[525 + Y] = A;
					R[529 + Y] = A;
				}
			}
		}
		Back();
	}

	private void EnemyRoutines2Octorok_7F0A8()
	{
		A = R[0];
		C = A >= 181;
		if (A >= 181)
		{
			A = R[3];
			A |= R[1875];
			R[3] = A;
		}
		A = 18;
		_n = (_z = A);
		if (A != 0)
		{
			At_7F0BB();
		}
		else
		{
			EnemyRoutines2BagoBago_7F0B9();
		}
	}

	private void EnemyRoutines2BagoBago_7F0B9()
	{
		A = 12;
		_n = (_z = A);
		At_7F0BB();
	}

	private void At_7F0BB()
	{
		R[5] = A;
		A = R[18];
		A &= 8;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Add(R[5]);
		X = A;
		_n = (_z = X);
		At_7F0C6();
	}

	private void At_7F0C6()
	{
		From(61640);
		At_7F216();
		if (_to == 61640)
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void At_7F0CC()
	{
		R[5] = A;
		A = R[18];
		A &= 8;
		A >>= 1;
		C = (A & 1) != 0;
		A >>= 1;
		Add(R[5]);
		X = A;
		_n = (_z = X);
		At_7F0D7();
	}

	private void At_7F0D7()
	{
		From(61657);
		At_7F1F4();
		if (_to == 61657)
		{
			X = R[16];
			_n = (_z = X);
			Back();
		}
	}

	private void EnemyRoutines2Fairy_7F0DD()
	{
		A = R[201];
		A &= 8;
		_n = (_z = A);
		if (A == 0)
		{
			A = R[18];
			A &= 56;
			A >>= 1;
			A >>= 1;
			C = (A & 1) != 0;
			A >>= 1;
			X = A;
			A = R[0];
			Add(8);
			AddOnly(Read(60336 + X));
			R[512 + Y] = A;
			X = R[16];
			A = R[1];
			R[515 + Y] = A;
			A = 1;
			R[514 + Y] = A;
			A = R[18];
			A &= 4;
			C = (A & 1) != 0;
			A >>= 1;
			Add(104);
			_n = (_z = A);
			R[513 + Y] = A;
		}
		Back();
	}

	private void EnemyRoutines2RedJar_7F112()
	{
		A = 2;
		R[2] = A;
		A = R[(byte)(175 + X)];
		A &= 127;
		X = A;
		Push(A);
		if (X >= 16)
		{
			A = Read(61692 + X);
			R[3] = A;
		}
		A = Pull();
		C = (A & 0x80) != 0;
		A <<= 1;
		Add(46);
		X = A;
		_n = (_z = X);
		From(61740);
		At_7F0C6();
		if (_to == 61740)
		{
			A = R[509 + Y];
			C = A >= 245;
			_n = (_z = (byte)(A - 245));
			if (A == 245)
			{
				R[508 + Y] = A;
			}
			At_7EF08();
		}
	}

	private void EnemyRoutines2LockedDoor_7F13A()
	{
		A = R[201];
		A &= 8;
		_n = (_z = A);
		if (A == 0)
		{
			R[0]--;
			A = R[0];
			C = false;
			Add(16);
			R[512 + Y] = A;
			AddOnly(16);
			C = true;
			SubOnly(R[(byte)(175 + X)]);
			R[516 + Y] = A;
			A = R[0];
			C = false;
			Add(R[(byte)(175 + X)]);
			R[520 + Y] = A;
			A = R[1];
			R[515 + Y] = A;
			R[519 + Y] = A;
			R[523 + Y] = A;
			A = 118;
			R[513 + Y] = A;
			A = 116;
			R[517 + Y] = A;
			R[521 + Y] = A;
			A = 1;
			_n = (_z = A);
			R[514 + Y] = A;
			R[518 + Y] = A;
			R[522 + Y] = A;
		}
		Back();
	}

	private void EnemyRoutines2AcheAndAcheman_7F17E()
	{
		A = R[(byte)(161 + X)];
		C = A >= 10;
		if (A == 10)
		{
			A = R[(byte)(175 + X)];
			if (A != 0)
			{
				X = 26;
				_n = (_z = X);
				From(61873);
				At_7F216();
				if (_to == 61873)
				{
					At_7F0C6();
				}
				return;
			}
		}
		A = R[3];
		A |= 128;
		R[3] = A;
		A = 2;
		R[2] = A;
		A = R[(byte)(129 + X)];
		X = 22;
		C = (A & 0x80) != 0;
		A <<= 1;
		_n = (_z = A);
		if (A != 0)
		{
			A = R[3];
			A &= 15;
			R[3] = A;
			A = 22;
			_n = (_z = A);
			From(61859);
			At_7F0BB();
			if (_to == 61859)
			{
				At_7EF08();
			}
		}
		else
		{
			From(61865);
			At_7F0C6();
			if (_to == 61865)
			{
				At_7EF08();
			}
		}
	}

	private void At_7F1B5()
	{
		A |= R[3];
		R[9] = Y;
		R[8] = X;
		X = R[16];
		Y = R[1038 + X];
		if (Y != 0)
		{
			A &= 252;
			R[4] = A;
			A = Y;
			C = (A & 1) != 0;
			A >>= 1;
			A &= 3;
			A |= R[4];
		}
		Y = R[9];
		R[514 + Y] = A;
		R[518 + Y] = A;
		X = R[8];
		_n = (_z = X);
		Back();
	}

	private void At_7F1D7()
	{
		A = 8;
		R[10] = A;
		do
		{
			A = R[10];
			A &= R[201];
			if (A != 0)
			{
				A = 248;
				R[512 + Y] = A;
			}
			Y++;
			Y++;
			Y++;
			Y++;
			C = (R[10] & 1) != 0;
			R[10] = (byte)(R[10] >> 1);
			X--;
		}
		while (X != 0);
		X = R[8];
		Y = R[9];
		_n = (_z = Y);
		Back();
	}

	private void At_7F1F4()
	{
		A = R[2];
		C = (A & 1) != 0;
		A >>= 1;
		A = Read(28372 + X);
		if (C)
		{
			R[517 + Y] = A;
			A = Read(28373 + X);
			R[513 + Y] = A;
			A = 64;
			_n = (_z = A);
			if (A != 0)
			{
				goto IL_0123;
			}
		}
		R[513 + Y] = A;
		A = Read(28373 + X);
		R[517 + Y] = A;
		A = 0;
		_n = (_z = A);
		goto IL_0123;
		IL_0123:
		if (_n < 128)
		{
			At_7F236();
		}
		else
		{
			At_7F216();
		}
	}

	private void At_7F216()
	{
		A = R[2];
		C = (A & 1) != 0;
		A >>= 1;
		A = Read(61009 + X);
		if (C)
		{
			R[517 + Y] = A;
			A = Read(61010 + X);
			R[513 + Y] = A;
			A = 64;
			_n = (_z = A);
			if (A != 0)
			{
				At_7F236();
				return;
			}
		}
		R[513 + Y] = A;
		A = Read(61010 + X);
		R[517 + Y] = A;
		A = 0;
		_n = (_z = A);
		At_7F236();
	}

	private void At_7F236()
	{
		Push(A);
		A = 1;
		R[15] = A;
		A = Pull();
		_n = (_z = A);
		From(62014);
		At_7F1B5();
		if (_to != 62014)
		{
			return;
		}
		A = R[201];
		A &= 240;
		if (A == 0)
		{
			A = R[0];
			R[512 + Y] = A;
			R[516 + Y] = A;
			X = 2;
			_n = (_z = X);
			From(62033);
			At_7F1D7();
			if (_to != 62033)
			{
				return;
			}
			A = R[1];
			R[515 + Y] = A;
			C = false;
			AddOnly(8);
			R[519 + Y] = A;
		}
		A = R[0];
		C = false;
		AddOnly(16);
		R[0] = A;
		A = Y;
		C = false;
		Add(8);
		Y = A;
		X++;
		X++;
		_n = (_z = X);
		Back();
	}

	private void At_7F27D()
	{
		R[0] = Y;
		A = 0;
		R[200 + Y] = A;
		Y = 3;
		do
		{
			A = R[(byte)(77 + X)];
			C = false;
			Add(Read(62068 + Y));
			R[14] = A;
			A = R[(byte)(59 + X)];
			AddOnly(0);
			R[15] = A;
			A = R[14];
			C = A >= R[1836];
			A = R[15];
			SubOnly(R[1834]);
			if (A != 0)
			{
				R[1] = Y;
				A = Read(62064 + Y);
				Y = R[0];
				A |= R[200 + Y];
				R[200 + Y] = A;
				Y = R[1];
			}
			Y--;
		}
		while (Y < 128);
		Y = R[0];
		A = R[(byte)(41 + X)];
		C = false;
		Add(16);
		A = R[(byte)(25 + X)];
		AddOnly(0);
		if (A != 1)
		{
			A = 240;
			A |= R[200 + Y];
			R[200 + Y] = A;
		}
		A = R[(byte)(77 + X)];
		C = true;
		Sub(R[1836]);
		_n = (_z = A);
		R[204 + Y] = A;
		Back();
	}

	private void At_7F2D3()
	{
		A = 0;
		R[2] = A;
		Y = 7;
		do
		{
			A = R[(byte)(77 + X)];
			C = false;
			Add(Read(62068 + Y));
			R[14] = A;
			A = R[(byte)(59 + X)];
			AddOnly(0);
			R[15] = A;
			A = R[14];
			C = A >= R[1836];
			A = R[15];
			Sub(R[1834]);
			if (A != 0)
			{
				A = R[2];
				A |= Read(62060 + Y);
				R[2] = A;
			}
			Y--;
		}
		while (Y < 128);
		A = R[2];
		_n = (_z = A);
		Back();
	}

	private void At_7FD82()
	{
		A = R[1824];
		A >>= 1;
		X = A;
		A = R[1822];
		A &= 31;
		C = true;
		SubOnly(Read(64896 + X));
		A >>= 1;
		A >>= 1;
		C = false;
		AddOnly(192);
		R[1] = A;
		A = R[1821];
		A |= 3;
		R[0] = A;
		X = 0;
		R[1966] = X;
		do
		{
			A = Read(8194);
			A = R[0];
			Write(8198, A);
			A = R[1];
			C = false;
			Add(8);
			Write(8198, A);
			R[1] = A;
			A = R[1137 + X];
			Write(8199, A);
			A = 0;
			R[1137 + X] = A;
			X++;
			C = X >= 7;
		}
		while (X < 7);
		A = byte.MaxValue;
		_n = (_z = A);
		R[931] = Y;
		Back();
	}

	private void At_7FE76()
	{
		From(65144);
		At_7D15C();
		if (_to == 65144)
		{
			From(65147);
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
		}
	}

	private void Code54FlashTextQUITRedAndWhite_7FE87()
	{
		A = R[1968];
		if (A != 0)
		{
			R[1968]--;
			Push(A);
			X = 4;
			do
			{
				A = Read(65154 + X);
				R[770 + X] = A;
				X--;
			}
			while (X < 128);
			A = Pull();
			A &= 4;
			_n = (_z = A);
			if (A != 0)
			{
				A = byte.MaxValue;
				_n = (_z = A);
				R[773] = A;
			}
			Back();
		}
		else
		{
			R[1848]++;
			_n = (_z = R[1848]);
			Back();
		}
	}

	private void At_7FED0()
	{
		From(65234);
		SwapToSavedPRG_7FFC9();
		if (_to != 65234)
		{
			return;
		}
		do
		{
			R[1] = X;
			A = R[1124 + X];
			A &= 192;
			R[3] = A;
			C = (A & 0x80) != 0;
			A <<= 1;
			_c = (A & 0x80) != 0;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			C = _c;
			A = (byte)((uint)(A << 1) | (C ? 1u : 0u));
			A <<= 1;
			Y = A;
			A = Read(34048 + Y);
			R[14] = A;
			A = Read(34049 + Y);
			R[15] = A;
			A = R[1124 + X];
			A &= 63;
			A <<= 1;
			A <<= 1;
			R[2] = A;
			A = R[1856];
			A &= 1;
			A ^= 1;
			C = (A & 0x80) != 0;
			A <<= 1;
			Add(R[2]);
			Y = A;
			X = R[0];
			A = Read(Word(14) + Y);
			R[935 + X] = A;
			Y++;
			A = Read(Word(14) + Y);
			R[936 + X] = A;
			Y = R[4];
			A = R[5];
			if (A == 0)
			{
				A = R[1];
				C = (A & 1) != 0;
				A >>= 1;
				if (C)
				{
					R[3] = (byte)(R[3] >> 1);
					R[3] = (byte)(R[3] >> 1);
					goto IL_043b;
				}
				_c = (R[3] & 0x80) != 0;
				R[3] = (byte)((uint)(R[3] << 1) | (C ? 1u : 0u));
				C = _c;
				_c = (R[3] & 0x80) != 0;
				R[3] = (byte)((uint)(R[3] << 1) | (C ? 1u : 0u));
				C = _c;
				R[3] = (byte)((uint)(R[3] << 1) | (C ? 1u : 0u));
			}
			else
			{
				A = R[1];
				C = (A & 1) != 0;
				A >>= 1;
				if (C)
				{
					goto IL_043b;
				}
				R[3] = (byte)(R[3] >> 1);
				R[3] = (byte)(R[3] >> 1);
				R[3] = (byte)(R[3] >> 1);
				R[3] = (byte)(R[3] >> 1);
			}
			goto IL_044d;
			IL_043b:
			R[4]++;
			goto IL_044d;
			IL_044d:
			A = R[1137 + Y];
			A |= R[3];
			R[1137 + Y] = A;
			R[0]++;
			R[0]++;
			X = R[1];
			X++;
			C = X >= 13;
			_n = (_z = (byte)(X - 13));
		}
		while (X < 13);
		SwapToPRG0_7FFC5();
	}

	private void Reset_7FF70()
	{
		X = 0;
		Write(8192, X);
		X++;
		while (true)
		{
			A = Read(8194);
			if (A >= 128)
			{
				X--;
				if (X != 0)
				{
					break;
				}
			}
		}
		S = X;
		Write(32768, X);
		Write(40960, X);
		Write(49152, X);
		Write(57344, X);
		A = 15;
		_n = (_z = A);
		From(65425);
		ConfigureMMC1_7FF9D();
		if (_to != 65425)
		{
			return;
		}
		From(65428);
		SwapCHR_7FFB1();
		if (_to != 65428)
		{
			return;
		}
		A = 7;
		_n = (_z = A);
		From(65433);
		SwapPRG_7FFCC();
		if (_to != 65433)
		{
			return;
		}
		A = 0;
		Write(8193, A);
		Write(8192, A);
		A = 5;
		_n = (_z = A);
		From(49164);
		SwapPRG_7FFCC();
		if (_to != 49164)
		{
			return;
		}
		From(49167);
		Go(42656);
		if (_to != 49167)
		{
			return;
		}
		while (true)
		{
			A = R[1846];
			if (A != 8 && A != 20)
			{
				continue;
			}
			A = R[1900];
			C = A >= 1;
			if (A == 1)
			{
				A = 64;
				_n = (_z = A);
				R[256] = A;
				From(49193);
				LoadPlace();
				if (_to != 49193)
				{
					break;
				}
				A = 192;
				R[256] = A;
			}
		}
	}

	private void ConfigureMMC1_7FF9D()
	{
		Write(32768, A);
		A >>= 1;
		Write(32768, A);
		A >>= 1;
		Write(32768, A);
		A >>= 1;
		Write(32768, A);
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		Write(32768, A);
		Back();
	}

	private void SwapCHR_7FFB1()
	{
		Write(40960, A);
		A >>= 1;
		Write(40960, A);
		A >>= 1;
		Write(40960, A);
		A >>= 1;
		Write(40960, A);
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		Write(40960, A);
		Back();
	}

	private void SwapToPRG0_7FFC5()
	{
		A = 0;
		_n = (_z = A);
		if (A == 0)
		{
			SwapPRG_7FFCC();
		}
		else
		{
			SwapToSavedPRG_7FFC9();
		}
	}

	private void SwapToSavedPRG_7FFC9()
	{
		A = R[1897];
		_n = (_z = A);
		SwapPRG_7FFCC();
	}

	private void SwapPRG_7FFCC()
	{
		Write(57344, A);
		A >>= 1;
		Write(57344, A);
		A >>= 1;
		Write(57344, A);
		A >>= 1;
		Write(57344, A);
		C = (A & 1) != 0;
		A >>= 1;
		_n = (_z = A);
		Write(57344, A);
		Back();
	}

	private bool GoIn7(int at)
	{
		switch (at)
		{
		case 49202:
			LBank6Code0_7C032();
			return true;
		case 49275:
			TheFrame();
			return true;
		case 49590:
			At_7C1B6();
			return true;
		case 49601:
			RelatedToSound_7C1C1();
			return true;
		case 49613:
			RelatedToPausePaneRoutine_7C1CD();
			return true;
		case 49629:
			At_7C1DD();
			return true;
		case 49696:
			At_7C220();
			return true;
		case 49743:
			At_7C24F();
			return true;
		case 49752:
			At_7C258();
			return true;
		case 49813:
			SetItemRAMBitTo0Bits03_7C295();
			return true;
		case 49830:
			At_7C2A6();
			return true;
		case 49843:
			At_7C2B3();
			return true;
		case 49866:
			At_7C2CA();
			return true;
		case 49894:
			At_7C2E6();
			return true;
		case 49950:
			At_7C31E();
			return true;
		case 49980:
			At_7C33C();
			return true;
		case 49999:
			At_7C34F();
			return true;
		case 50008:
			ResetNumberOfLivesTo3_7C358();
			return true;
		case 50016:
			At_7C360();
			return true;
		case 50020:
			At_7C364();
			return true;
		case 50038:
			At_7C376();
			return true;
		case 50044:
			At_7C37C();
			return true;
		case 50050:
			At_7C382();
			return true;
		case 50056:
			At_7C388();
			return true;
		case 50061:
			At_7C38D();
			return true;
		case 50071:
			At_7C397();
			return true;
		case 50085:
			At_7C3A5();
			return true;
		case 50101:
			LoadLivesRemainingScreen_7C3B5();
			return true;
		case 50146:
			At_7C3E2();
			return true;
		case 50150:
			At_7C3E6();
			return true;
		case 50157:
			At_7C3ED();
			return true;
		case 50165:
			At_7C3F5();
			return true;
		case 50192:
			At_7C410();
			return true;
		case 50206:
			At_7C41E();
			return true;
		case 50340:
			At_7C4A4();
			return true;
		case 50379:
			LoadPlace();
			return true;
		case 50735:
			At_7C62F();
			return true;
		case 50750:
			At_7C63E();
			return true;
		case 50756:
			TakeElevatorExit_7C644();
			return true;
		case 50812:
			At_7C67C();
			return true;
		case 50826:
			At_7C68A();
			return true;
		case 50832:
			At_7C690();
			return true;
		case 50926:
			At_7C6EE();
			return true;
		case 50927:
			RelatedToLinkFalling_7C6EF();
			return true;
		case 50956:
			At_7C70C();
			return true;
		case 50970:
			FlashingEffectLengthWhenLinkDies_7C71A();
			return true;
		case 50978:
			At_7C722();
			return true;
		case 50989:
			At_7C72D();
			return true;
		case 51029:
			ProcessMapData_7C755();
			return true;
		case 51225:
			SetAddyForAreaLayerTilesUsing10C_7C819();
			return true;
		case 51243:
			At_7C82B();
			return true;
		case 51357:
			At_7C89D();
			return true;
		case 51474:
			At_7C912();
			return true;
		case 51495:
			SetAddressForSmallObject_7C927();
			return true;
		case 51524:
			SetRAMAddressForObject0E0F_7C944();
			return true;
		case 51527:
			SetRamAddyForObject0E0F_7C947();
			return true;
		case 51548:
			At_7C95C();
			return true;
		case 51551:
			At_7C95F();
			return true;
		case 51592:
			CheckForSkipObjectE0_7C988();
			return true;
		case 51621:
			At_7C9A5();
			return true;
		case 51694:
			At_7C9EE();
			return true;
		case 51735:
			At_7CA17();
			return true;
		case 51739:
			At_7CA1B();
			return true;
		case 51748:
			At_7CA24();
			return true;
		case 51825:
			At_7CA71();
			return true;
		case 51826:
			At_7CA72();
			return true;
		case 51845:
			At_7CA85();
			return true;
		case 51992:
			LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18();
			return true;
		case 52007:
			At_7CB27();
			return true;
		case 52021:
			At_7CB35();
			return true;
		case 52057:
			At_7CB59();
			return true;
		case 52288:
			At_7CC40();
			return true;
		case 52304:
			At_7CC50();
			return true;
		case 52357:
			At_7CC85();
			return true;
		case 52360:
			At_7CC88();
			return true;
		case 52375:
			GetAreaCodeEnterCodeAndDirection_7CC97();
			return true;
		case 52403:
			GoOutside_7CCB3();
			return true;
		case 52505:
			At_7CD19();
			return true;
		case 52544:
			At_7CD40();
			return true;
		case 52997:
			At_7CF05();
			return true;
		case 53025:
			LCF21SaveGameWhenChooseSAVEwhenDeadMaybe_7CF21();
			return true;
		case 53040:
			FUNCTIONCONVERT706And707ToRx5plusW_7CF30();
			return true;
		case 53052:
			At_7CF3C();
			return true;
		case 53068:
			TakeSideExit_7CF4C();
			return true;
		case 53228:
			At_7CFEC();
			return true;
		case 53235:
			At_7CFF3();
			return true;
		case 53238:
			At_7CFF6();
			return true;
		case 53240:
			At_7CFF8();
			return true;
		case 53244:
			TakeDoorExit_7CFFC();
			return true;
		case 53248:
			At_7D000();
			return true;
		case 53250:
			At_7D002();
			return true;
		case 53309:
			MuteMusicWhenLoadingBetweenAreas_7D03D();
			return true;
		case 53313:
			At_7D041();
			return true;
		case 53314:
			At_7D042();
			return true;
		case 53325:
			At_7D04D();
			return true;
		case 53339:
			SetPPUMacroForPalettes_7D05B();
			return true;
		case 53432:
			At_7D0B8();
			return true;
		case 53500:
			At_7D0FC();
			return true;
		case 53530:
			At_7D11A();
			return true;
		case 53536:
			At_7D120();
			return true;
		case 53584:
			At_7D150();
			return true;
		case 53592:
			At_7D158();
			return true;
		case 53596:
			At_7D15C();
			return true;
		case 53608:
			At_7D168();
			return true;
		case 53620:
			At_7D174();
			return true;
		case 53645:
			At_7D18D();
			return true;
		case 53653:
			At_7D195();
			return true;
		case 53658:
			At_7D19A();
			return true;
		case 53659:
			ApplyGravityMotion_7D19B();
			return true;
		case 53710:
			XYMovementsRoutine_7D1CE();
			return true;
		case 53770:
			At_7D20A();
			return true;
		case 53831:
			At_7D247();
			return true;
		case 53836:
			RemoveAllSprites_7D24C();
			return true;
		case 53840:
			RemoveAllSpritesExceptSprite0_7D250();
			return true;
		case 53842:
			At_7D252();
			return true;
		case 53854:
			At_7D25E();
			return true;
		case 53857:
			EraseNameTable1_7D261();
			return true;
		case 53859:
			EraseNameTable0_7D263();
			return true;
		case 53862:
			EraseNameTables0and1SetScrollTo00_7D266();
			return true;
		case 53865:
			At_7D269();
			return true;
		case 53885:
			At_7D27D();
			return true;
		case 53889:
			ResetMemoryRanges_7D281();
			return true;
		case 53907:
			At_7D293();
			return true;
		case 53916:
			SetMemory3004FFAnd00DFToZero_7D29C();
			return true;
		case 53995:
			At_7D2EB();
			return true;
		case 53996:
			At_7D2EC();
			return true;
		case 54051:
			At_7D323();
			return true;
		case 54086:
			ControllersInput_7D346();
			return true;
		case 54119:
			ControllersInputCapture_7D367();
			return true;
		case 54146:
			JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382();
			return true;
		case 54149:
			PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
			return true;
		case 54220:
			CheckIfLinkDied0494Linkdeath_7D3CC();
			return true;
		case 54622:
			At_7D55E();
			return true;
		case 54636:
			At_7D56C();
			return true;
		case 54637:
			At_7D56D();
			return true;
		case 54695:
			At_7D5A7();
			return true;
		case 54746:
			At_7D5DA();
			return true;
		case 54787:
			At_7D603();
			return true;
		case 54820:
			At_7D624();
			return true;
		case 54821:
			At_7D625();
			return true;
		case 54976:
			At_7D6C0();
			return true;
		case 54977:
			LinkCollisionDetection_7D6C1();
			return true;
		case 54986:
			EnemyEveryFrameRoutine_7D6CA();
			return true;
		case 54998:
			JUMPSTOE_7D6D6();
			return true;
		case 55007:
			EnemyRoutines1Deeler_7D6DF();
			return true;
		case 55183:
			EnemyRoutines1BagoBagoGenerator_7D78F();
			return true;
		case 55265:
			EnemyRoutines1BagoBago0_7D7E1();
			return true;
		case 55304:
			At_7D808();
			return true;
		case 55314:
			At_7D812();
			return true;
		case 55320:
			At_7D818();
			return true;
		case 55352:
			BagoBagoAndOctorok_7D838();
			return true;
		case 55362:
			EnemyRoutines1BagoBago1_7D842();
			return true;
		case 55368:
			At_7D848();
			return true;
		case 55404:
			ShootRock_7D86C();
			return true;
		case 55429:
			At_7D885();
			return true;
		case 55432:
			EnemyRoutines1Octorok_7D888();
			return true;
		case 55490:
			EnemyRoutines1Elevator_7D8C2();
			return true;
		case 55582:
			EnemyRoutines1Fairy_7D91E();
			return true;
		case 55641:
			EnemyRoutines1RedJar_7D959();
			return true;
		case 55697:
			EnemyRoutines1LockedDoor_7D991();
			return true;
		case 55805:
			At_7D9FD();
			return true;
		case 55810:
			EnemyStopsWhenHit_7DA02();
			return true;
		case 55820:
			EnemyRoutines1Bot_7DA0C();
			return true;
		case 55851:
			EnemyRoutines1Bit_7DA2B();
			return true;
		case 55879:
			EnemyRoutines1Myu_7DA47();
			return true;
		case 55892:
			At_7DA54();
			return true;
		case 56001:
			FloorYPosition_7DAC1();
			return true;
		case 56007:
			At_7DAC7();
			return true;
		case 56015:
			EnemyRoutines1Moa_7DACF();
			return true;
		case 56147:
			EnemyRoutines1AcheAndAcheman_7DB53();
			return true;
		case 56270:
			SpawnNewProjectile_7DBCE();
			return true;
		case 56315:
			SpawnNewBubbleOrRock_7DBFB();
			return true;
		case 56317:
			At_7DBFD();
			return true;
		case 56341:
			EnemyRoutines1RaisingBubbles_7DC15();
			return true;
		case 56399:
			DesertRocksInitializationRoutine_7DC4F();
			return true;
		case 56465:
			DetermineEnemyFacingDirectionRelativeToLink_7DC91();
			return true;
		case 56494:
			At_7DCAE();
			return true;
		case 56628:
			At_7DD34();
			return true;
		case 56637:
			At_7DD3D();
			return true;
		case 56647:
			RemoveEnemyOrItem_7DD47();
			return true;
		case 56684:
			At_7DD6C();
			return true;
		case 56864:
			At_7DE20();
			return true;
		case 56893:
			At_7DE3D();
			return true;
		case 56896:
			At_7DE40();
			return true;
		case 56916:
			At_7DE54();
			return true;
		case 56940:
			At_7DE6C();
			return true;
		case 57016:
			SimpleHorizontalMovement_7DEB8();
			return true;
		case 57022:
			Gravity_7DEBE();
			return true;
		case 57032:
			SimpleVerticalMovement_7DEC8();
			return true;
		case 57038:
			At_7DECE();
			return true;
		case 57044:
			At_7DED4();
			return true;
		case 57063:
			SetTileAndMoveRight1Column_7DEE7();
			return true;
		case 57089:
			At_7DF01();
			return true;
		case 57151:
			At_7DF3F();
			return true;
		case 57162:
			SetTileAndGoDown1RowIn2x2TilesUnits_7DF4A();
			return true;
		case 57164:
			At_7DF4C();
			return true;
		case 57174:
			At_7DF56();
			return true;
		case 57176:
			At_7DF58();
			return true;
		case 57209:
			ForestChopWithHammer_7DF79();
			return true;
		case 57297:
			At_7DFD1();
			return true;
		case 57298:
			At_7DFD2();
			return true;
		case 57307:
			At_7DFDB();
			return true;
		case 57316:
			Set0E0FPointerAccordingToObjectGroup_7DFE4();
			return true;
		case 57327:
			OverworldBoundariesMountainOrWaterBank1_7DFEF();
			return true;
		case 57336:
			CheckForHiddenPalaceSpotBank1_7DFF8();
			return true;
		case 57345:
			At_7E001();
			return true;
		case 57371:
			TurnPalacesIntoStoneBank1_7E01B();
			return true;
		case 57380:
			At_7E024();
			return true;
		case 57392:
			At_7E030();
			return true;
		case 57456:
			At_7E070();
			return true;
		case 57465:
			RelatedToLinkFallingInLavaWater_7E079();
			return true;
		case 57735:
			At_7E187();
			return true;
		case 57738:
			At_7E18A();
			return true;
		case 57757:
			At_7E19D();
			return true;
		case 57784:
			At_7E1B8();
			return true;
		case 57790:
			At_7E1BE();
			return true;
		case 57821:
			RelatedToBreakableBlock_7E1DD();
			return true;
		case 57830:
			RelatedToBreakableBlocks_7E1E6();
			return true;
		case 58002:
			FindNextFree41AXOrSomethingAndWriteToAssociated_7E292();
			return true;
		case 58095:
			LinkHitRoutine_7E2EF();
			return true;
		case 58125:
			At_7E30D();
			return true;
		case 58225:
			At_7E371();
			return true;
		case 58252:
			At_7E38C();
			return true;
		case 58265:
			SetLinksRecoil_7E399();
			return true;
		case 58289:
			At_7E3B1();
			return true;
		case 58291:
			At_7E3B3();
			return true;
		case 58296:
			At_7E3B8();
			return true;
		case 58297:
			At_7E3B9();
			return true;
		case 58417:
			At_7E431();
			return true;
		case 58433:
			At_7E441();
			return true;
		case 58473:
			At_7E469();
			return true;
		case 58506:
			At_7E48A();
			return true;
		case 58507:
			At_7E48B();
			return true;
		case 58556:
			At_7E4BC();
			return true;
		case 58585:
			At_7E4D9();
			return true;
		case 58712:
			At_7E558();
			return true;
		case 58723:
			At_7E563();
			return true;
		case 58745:
			At_7E579();
			return true;
		case 58810:
			At_7E5BA();
			return true;
		case 58866:
			At_7E5F2();
			return true;
		case 58867:
			CheckIfShieldProtectsFromSwordHit_7E5F3();
			return true;
		case 58902:
			At_7E616();
			return true;
		case 58903:
			At_7E617();
			return true;
		case 58964:
			At_7E654();
			return true;
		case 58999:
			SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677();
			return true;
		case 59028:
			At_7E694();
			return true;
		case 59046:
			At_7E6A6();
			return true;
		case 59052:
			At_7E6AC();
			return true;
		case 59053:
			At_7E6AD();
			return true;
		case 59112:
			At_7E6E8();
			return true;
		case 59174:
			At_7E726();
			return true;
		case 59249:
			GetItem_7E771();
			return true;
		case 59520:
			MonsterDeath_7E880();
			return true;
		case 59627:
			ChangeEnemyFacingDirectionAndXVelocity_7E8EB();
			return true;
		case 59714:
			At_7E942();
			return true;
		case 59724:
			At_7E94C();
			return true;
		case 59765:
			At_7E975();
			return true;
		case 59810:
			At_7E9A2();
			return true;
		case 59864:
			At_7E9D8();
			return true;
		case 59897:
			IdemMaybe_7E9F9();
			return true;
		case 59924:
			At_7EA14();
			return true;
		case 59928:
			At_7EA18();
			return true;
		case 59932:
			At_7EA1C();
			return true;
		case 59934:
			At_7EA1E();
			return true;
		case 59940:
			At_7EA24();
			return true;
		case 59953:
			At_7EA31();
			return true;
		case 59954:
			At_7EA32();
			return true;
		case 60136:
			GenericCollisionTestWithLevelObjects_7EAE8();
			return true;
		case 60399:
			At_7EBEF();
			return true;
		case 60400:
			LinksDisplayRoutine_7EBF0();
			return true;
		case 60418:
			At_7EC02();
			return true;
		case 60650:
			At_7ECEA();
			return true;
		case 60794:
			SwordSlashDisplayMaybe_7ED7A();
			return true;
		case 61187:
			At_7EF03();
			return true;
		case 61190:
			At_7EF06();
			return true;
		case 61192:
			At_7EF08();
			return true;
		case 61201:
			Display_7EF11();
			return true;
		case 61255:
			EnemyRoutines2Elevator_7EF47();
			return true;
		case 61329:
			EnemyRoutines2BotAndBit_7EF91();
			return true;
		case 61378:
			EnemyRoutines2Myu_7EFC2();
			return true;
		case 61394:
			EnemyRoutines2Unknown_7EFD2();
			return true;
		case 61426:
			EnemyRoutines2Moa_7EFF2();
			return true;
		case 61479:
			EnemyRoutines2Deeler_7F027();
			return true;
		case 61608:
			EnemyRoutines2Octorok_7F0A8();
			return true;
		case 61625:
			EnemyRoutines2BagoBago_7F0B9();
			return true;
		case 61627:
			At_7F0BB();
			return true;
		case 61638:
			At_7F0C6();
			return true;
		case 61644:
			At_7F0CC();
			return true;
		case 61655:
			At_7F0D7();
			return true;
		case 61661:
			EnemyRoutines2Fairy_7F0DD();
			return true;
		case 61714:
			EnemyRoutines2RedJar_7F112();
			return true;
		case 61754:
			EnemyRoutines2LockedDoor_7F13A();
			return true;
		case 61822:
			EnemyRoutines2AcheAndAcheman_7F17E();
			return true;
		case 61877:
			At_7F1B5();
			return true;
		case 61911:
			At_7F1D7();
			return true;
		case 61940:
			At_7F1F4();
			return true;
		case 61974:
			At_7F216();
			return true;
		case 62006:
			At_7F236();
			return true;
		case 62077:
			At_7F27D();
			return true;
		case 62163:
			At_7F2D3();
			return true;
		case 64898:
			At_7FD82();
			return true;
		case 65142:
			At_7FE76();
			return true;
		case 65159:
			Code54FlashTextQUITRedAndWhite_7FE87();
			return true;
		case 65232:
			At_7FED0();
			return true;
		case 65392:
			Reset_7FF70();
			return true;
		case 65437:
			ConfigureMMC1_7FF9D();
			return true;
		case 65457:
			SwapCHR_7FFB1();
			return true;
		case 65477:
			SwapToPRG0_7FFC5();
			return true;
		case 65481:
			SwapToSavedPRG_7FFC9();
			return true;
		case 65484:
			SwapPRG_7FFCC();
			return true;
		default:
			return false;
		}
	}

	public Zelda2Code(byte[] prg, byte[] chr, int soundRate)
	{
		_prg = prg;
		Screen = new Screen(chr);
		Sound = new Zelda2Sound(prg, soundRate);
		Start();
	}

	public void Start()
	{
		Array.Clear(R);
		Screen.Reset();
		A = 0;
		X = 0;
		Y = 0;
		S = byte.MaxValue;
		C = false;
		V = false;
		_n = 0;
		_z = 1;
		Bank = 5;
		Outside(ResetMemory);
	}

	public void Frame()
	{
		Screen.BeginFrame();
		if (Screen.CallsFrames)
		{
			byte s = S;
			Push(byte.MaxValue);
			Push(byte.MaxValue);
			Push((byte)(Flags & 0xEFu));
			TheFrame();
			if (S != s)
			{
				throw new InvalidOperationException($"Zelda II: the frame did not end where it began (mode {R[1846]}, bank {Bank}).");
			}
		}
		byte b = R[1846];
		bool flag = ((b == 8 || b == 20) ? true : false);
		if (flag && R[1900] == 1)
		{
			R[256] = 64;
			Outside(LoadPlace);
			R[256] = 192;
		}
		Sound.EndFrame();
	}

	private void Outside(Action routine)
	{
		From(65534);
		routine();
		if (_to != 65534)
		{
			throw new InvalidOperationException($"Zelda II: a routine ended at {_to:X4} (mode {R[1846]}, bank {Bank}).");
		}
	}

	public void SaveGame()
	{
		byte[] subArray = R[..16];
		byte a = A;
		byte x = X;
		byte y = Y;
		int bank = Bank;
		byte b = y;
		byte b2 = x;
		Bank = 5;
		Outside(SaveFile);
		subArray.CopyTo(R, 0);
		byte a2 = a;
		byte x2 = b2;
		byte y2 = b;
		int bank2 = bank;
		A = a2;
		X = x2;
		Y = y2;
		Bank = bank2;
	}

	internal void State(Held held)
	{
		held.Bytes(R);
		held.Bytes(Kept.AsSpan(0, 5120));
		held.Bytes(Kept.AsSpan(6144));
		held.Byte(ref A);
		held.Byte(ref X);
		held.Byte(ref Y);
		held.Byte(ref S);
		held.Byte(ref T);
		held.Byte(ref _n);
		held.Byte(ref _z);
		held.Flag(ref C);
		held.Flag(ref V);
		held.Flag(ref _c);
		int v = Bank;
		held.Number(ref v);
		held.Number(ref _to);
		held.Number(ref _padAt);
		held.Number(ref _told);
		held.Number(ref _bits);
		Bank = v;
		Screen.State(held);
	}

	internal bool Beside(int by, Span<byte> sprites)
	{
		R.CopyTo(_keptR, 0);
		Kept.CopyTo(_keptKept, 0);
		byte a = A;
		byte x = X;
		byte y = Y;
		byte s = S;
		byte t = T;
		bool c = C;
		bool v = V;
		bool c2 = _c;
		byte n = _n;
		byte z = _z;
		int to = _to;
		int bank = Bank;
		int told = _told;
		int bits = _bits;
		bool keptChanged = KeptChanged;
		int num = bits;
		int num2 = told;
		int num3 = bank;
		int num4 = to;
		byte b = z;
		byte b2 = n;
		bool flag = c2;
		bool flag2 = v;
		bool flag3 = c;
		byte b3 = t;
		byte b4 = s;
		byte b5 = y;
		byte b6 = x;
		byte b7 = a;
		bool result = true;
		byte b9;
		byte b8;
		try
		{
			int num5 = ((R[1834] << 8) | R[1836]) + by;
			ref byte reference = ref R[1834];
			ref byte reference2 = ref R[1836];
			b8 = (byte)(num5 >> 8);
			b9 = (byte)num5;
			reference = b8;
			reference2 = b9;
			R.AsSpan(512, 256).Fill(248);
			Bank = R[1897] & 7;
			_beside = true;
			From(65534);
			At_7D5A7();
			R.AsSpan(512, 256).CopyTo(sprites);
		}
		catch (Exception ex) when (((ex is InvalidOperationException || ex is IndexOutOfRangeException) ? 1 : 0) != 0)
		{
			result = false;
		}
		_beside = false;
		_keptR.CopyTo(R, 0);
		_keptKept.CopyTo(Kept, 0);
		b9 = b7;
		b8 = b6;
		byte y2 = b5;
		byte s2 = b4;
		byte t2 = b3;
		bool c3 = flag3;
		bool v2 = flag2;
		bool c4 = flag;
		byte n2 = b2;
		byte z2 = b;
		int to2 = num4;
		int bank2 = num3;
		int told2 = num2;
		int bits2 = num;
		bool keptChanged2 = keptChanged;
		A = b9;
		X = b8;
		Y = y2;
		S = s2;
		T = t2;
		C = c3;
		V = v2;
		_c = c4;
		_n = n2;
		_z = z2;
		_to = to2;
		Bank = bank2;
		_told = told2;
		_bits = bits2;
		KeptChanged = keptChanged2;
		return result;
	}

	private void From(int back)
	{
		Push((byte)(back >> 8));
		Push((byte)back);
	}

	private void Back()
	{
		int num = Pull();
		_to = num | (Pull() << 8);
	}

	private void BackFromFrame()
	{
		Flags = Pull();
		Back();
	}

	private void Push(byte v)
	{
		R[256 + S--] = v;
	}

	private byte Pull()
	{
		return R[256 + ++S];
	}

	private void Go(int at)
	{
		if (((at < 49152) ? (Bank switch
		{
			0 => GoIn0(at) ? 1 : 0, 
			1 => GoIn1(at) ? 1 : 0, 
			2 => GoIn2(at) ? 1 : 0, 
			3 => GoIn3(at) ? 1 : 0, 
			4 => GoIn4(at) ? 1 : 0, 
			5 => GoIn5(at) ? 1 : 0, 
			6 => GoIn6(at) ? 1 : 0, 
			_ => GoIn7(at) ? 1 : 0, 
		}) : (GoIn7(at) ? 1 : 0)) == 0)
		{
			Lost(at);
		}
	}

	private void Lost(int at)
	{
		throw new InvalidOperationException($"Zelda II: no routine at {at:X4} of bank {Bank} (mode {R[1846]}, routine {R[1853]}).");
	}

	private void Add(byte v)
	{
		int num = A + v + (C ? 1 : 0);
		V = ((A ^ num) & (v ^ num) & 0x80) != 0;
		C = num > 255;
		A = (byte)num;
	}

	private void AddOnly(byte v)
	{
		A = (byte)((uint)(A + v) + (C ? 1u : 0u));
	}

	private void Sub(byte v)
	{
		Add((byte)(~v));
	}

	private void SubOnly(byte v)
	{
		A = (byte)((uint)(A - v) - ((!C) ? 1u : 0u));
	}

	private int Word(int at)
	{
		if (at >= 255)
		{
			return Read(at) | (Read((at != 255) ? (at + 1) : 0) << 8);
		}
		return R[at] | (R[at + 1] << 8);
	}

	public byte Read(int at)
	{
		at &= 0xFFFF;
		if (at >= 49152)
		{
			return _prg[114688 + (at & 0x3FFF)];
		}
		if (at >= 32768)
		{
			return _prg[(Bank << 14) | (at & 0x3FFF)];
		}
		if (at >= 24576)
		{
			return Kept[at & 0x1FFF];
		}
		if (at < 8192)
		{
			return R[at & 0x7FF];
		}
		if (at < 16384)
		{
			if (!_beside)
			{
				return Screen.Read(at & 7);
			}
			return 0;
		}
		if (at != 16406)
		{
			return 0;
		}
		return (byte)(0x40u | ((_padAt >= 8) ? 1u : ((uint)(Pad >> 7 - _padAt++) & 1u)));
	}

	private void Write(int at, byte v)
	{
		at &= 0xFFFF;
		if (at >= 32768)
		{
			Mapper(at, v);
		}
		else if (at >= 24576)
		{
			KeptChanged |= at >= 29696 && at < 30720 && Kept[at & 0x1FFF] != v;
			Kept[at & 0x1FFF] = v;
		}
		else if (at < 8192)
		{
			R[at & 0x7FF] = v;
		}
		else if (!_beside)
		{
			if (at < 16384)
			{
				Screen.Write(at & 7, v);
			}
			else if (at == 16404)
			{
				Screen.TakeSprites(R.AsSpan((v << 8) & 0x7FF, 256));
			}
			else if (at == 16406)
			{
				_padAt = 0;
			}
			else if (at < 16408)
			{
				Sound.Ask(at & 0x1F, v);
			}
		}
	}

	private void Mapper(int at, byte v)
	{
		if ((v & 0x80u) != 0)
		{
			_told = 0;
			_bits = 0;
			return;
		}
		_told |= (v & 1) << _bits;
		if (++_bits >= 5)
		{
			int num;
			switch ((at >> 13) & 3)
			{
			case 0:
				num = 0;
				goto IL_006c;
			case 1:
				num = 1;
				goto IL_006c;
			case 2:
				num = 2;
				goto IL_006c;
			default:
				{
					Bank = _told & 7;
					break;
				}
				IL_006c:
				if (!_beside)
				{
					switch (num)
					{
					case 0:
						Screen.Mirroring = _told & 3;
						Screen.Halves = (_told & 0x10) != 0;
						break;
					case 1:
						Screen.LowPictures = _told;
						break;
					case 2:
						Screen.HighPictures = _told;
						break;
					}
				}
				break;
			}
			_told = 0;
			_bits = 0;
		}
	}
}
