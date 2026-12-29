namespace Triforge.Classic;

public abstract class Processor
{
	protected readonly byte[] _m = new byte[65536];

	protected int _a;

	protected int _x;

	protected int _y;

	protected int _s;

	protected int _pc;

	protected bool _c;

	protected bool _z;

	protected bool _i;

	protected bool _d;

	protected bool _v;

	protected bool _n;

	protected abstract int Read(int at);

	protected abstract void Write(int at, int v);

	protected int Word(int at)
	{
		return Read(at) | (Read(at + 1) << 8);
	}

	private int ZeroWord(int at)
	{
		return Read(at & 0xFF) | (Read((at + 1) & 0xFF) << 8);
	}

	protected void Push(int v)
	{
		_m[256 + (_s-- & 0xFF)] = (byte)v;
	}

	private int Pull()
	{
		return _m[256 + (++_s & 0xFF)];
	}

	private int Set(int v)
	{
		v &= 0xFF;
		_z = v == 0;
		_n = v >= 128;
		return v;
	}

	protected void Step()
	{
		int num = Read(_pc++);
		int num2 = num & 3;
		int num3 = num >> 5;
		int num4 = (num >> 2) & 7;
		switch (num)
		{
		case 32:
			Push(_pc + 1 >> 8);
			Push(_pc + 1);
			_pc = Word(_pc);
			return;
		case 96:
			_pc = Pull();
			_pc = ((_pc | (Pull() << 8)) + 1) & 0xFFFF;
			return;
		case 64:
			Flags(Pull());
			_pc = Pull();
			_pc |= Pull() << 8;
			return;
		case 76:
			_pc = Word(_pc);
			return;
		case 108:
		{
			int num5 = Word(_pc);
			_pc = Read(num5) | (Read((num5 & 0xFF00) | ((num5 + 1) & 0xFF)) << 8);
			return;
		}
		case 0:
			_pc = 65535;
			return;
		case 8:
			Push(Flags() | 0x10);
			return;
		case 40:
			Flags(Pull());
			return;
		case 72:
			Push(_a);
			return;
		case 104:
			_a = Set(Pull());
			return;
		case 136:
			_y = Set(_y - 1);
			return;
		case 168:
			_y = Set(_a);
			return;
		case 200:
			_y = Set(_y + 1);
			return;
		case 232:
			_x = Set(_x + 1);
			return;
		case 138:
			_a = Set(_x);
			return;
		case 154:
			_s = _x;
			return;
		case 170:
			_x = Set(_a);
			return;
		case 186:
			_x = Set(_s);
			return;
		case 202:
			_x = Set(_x - 1);
			return;
		case 234:
			return;
		case 152:
			_a = Set(_y);
			return;
		case 24:
			_c = false;
			return;
		case 56:
			_c = true;
			return;
		case 88:
			_i = false;
			return;
		case 120:
			_i = true;
			return;
		case 184:
			_v = false;
			return;
		case 216:
			_d = false;
			return;
		case 248:
			_d = true;
			return;
		}
		if ((num & 0x1F) == 16)
		{
			int num6 = (num >> 6) switch
			{
				0 => _n ? 1 : 0, 
				1 => _v ? 1 : 0, 
				2 => _c ? 1 : 0, 
				_ => _z ? 1 : 0, 
			};
			int num7 = (sbyte)Read(_pc++);
			if (num6 == (((num & 0x20) != 0) ? 1 : 0))
			{
				_pc = (_pc + num7) & 0xFFFF;
			}
			return;
		}
		bool flag = num2 == 2 && num4 == 2;
		int num8 = 0;
		if (!flag)
		{
			switch ((num2 == 1) ? num4 : (num4 switch
			{
				2 => 8, 
				0 => 2, 
				_ => num4, 
			}))
			{
			case 0:
				num8 = ZeroWord(Read(_pc++) + _x);
				break;
			case 1:
				num8 = Read(_pc++);
				break;
			case 2:
				num8 = _pc++;
				break;
			case 3:
				num8 = Word(_pc);
				_pc += 2;
				break;
			case 4:
				num8 = ZeroWord(Read(_pc++)) + _y;
				break;
			case 5:
			{
				int num9 = Read(_pc++);
				bool flag2 = num2 == 2;
				if (flag2)
				{
					bool flag3 = (uint)(num3 - 4) <= 1u;
					flag2 = flag3;
				}
				num8 = (num9 + (flag2 ? _y : _x)) & 0xFF;
				break;
			}
			case 6:
				num8 = Word(_pc) + _y;
				_pc += 2;
				break;
			case 7:
				num8 = Word(_pc) + ((num2 == 2 && num3 == 5) ? _y : _x);
				_pc += 2;
				break;
			}
		}
		num8 &= 0xFFFF;
		switch (num2)
		{
		case 1:
		{
			if (num3 == 4)
			{
				Write(num8, _a);
				break;
			}
			int num13 = Read(num8);
			switch (num3)
			{
			case 0:
				_a = Set(_a | num13);
				break;
			case 1:
				_a = Set(_a & num13);
				break;
			case 2:
				_a = Set(_a ^ num13);
				break;
			case 3:
				Add(num13);
				break;
			case 5:
				_a = Set(num13);
				break;
			case 6:
				_c = _a >= num13;
				Set(_a - num13);
				break;
			case 7:
				Add(num13 ^ 0xFF);
				break;
			case 4:
				break;
			}
			break;
		}
		case 2:
			switch (num3)
			{
			case 4:
				Write(num8, _x);
				break;
			case 5:
				_x = Set(Read(num8));
				break;
			default:
			{
				int num11 = (flag ? _a : Read(num8));
				int num12 = num11;
				switch (num3)
				{
				case 0:
					num11 <<= 1;
					_c = num12 >= 128;
					break;
				case 1:
					num11 = (num11 << 1) | (_c ? 1 : 0);
					_c = num12 >= 128;
					break;
				case 2:
					num11 >>= 1;
					_c = (num12 & 1) != 0;
					break;
				case 3:
					num11 = (num11 >> 1) | (_c ? 128 : 0);
					_c = (num12 & 1) != 0;
					break;
				case 6:
					num11--;
					break;
				case 7:
					num11++;
					break;
				}
				num11 = Set(num11);
				if (flag)
				{
					_a = num11;
				}
				else
				{
					Write(num8, num11);
				}
				break;
			}
			}
			break;
		default:
		{
			int num10 = ((num3 != 4) ? Read(num8) : 0);
			switch (num3)
			{
			case 1:
				_z = (_a & num10) == 0;
				_n = (num10 & 0x80) != 0;
				_v = (num10 & 0x40) != 0;
				break;
			case 4:
				Write(num8, _y);
				break;
			case 5:
				_y = Set(num10);
				break;
			case 6:
				_c = _y >= num10;
				Set(_y - num10);
				break;
			case 7:
				_c = _x >= num10;
				Set(_x - num10);
				break;
			case 2:
			case 3:
				break;
			}
			break;
		}
		}
	}

	private void Add(int v)
	{
		int num = _a + v + (_c ? 1 : 0);
		_v = (~(_a ^ v) & (_a ^ num) & 0x80) != 0;
		_c = num > 255;
		_a = Set(num);
	}

	protected int Flags()
	{
		return (_n ? 128 : 0) | (_v ? 64 : 0) | 0x20 | (_d ? 8 : 0) | (_i ? 4 : 0) | (_z ? 2 : 0) | (_c ? 1 : 0);
	}

	private void Flags(int f)
	{
		bool n = (f & 0x80) != 0;
		bool v = (f & 0x40) != 0;
		bool d = (f & 8) != 0;
		bool i = (f & 4) != 0;
		bool z = (f & 2) != 0;
		bool c = (f & 1) != 0;
		_n = n;
		_v = v;
		_d = d;
		_i = i;
		_z = z;
		_c = c;
	}
}
