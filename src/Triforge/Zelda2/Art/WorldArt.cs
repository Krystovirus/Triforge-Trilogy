using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Triforge.Classic;

namespace Triforge.Zelda2.Art;

internal sealed class WorldArt
{
	public const int Across = 64;

	public const int Down = 75;

	public const int Square = 16;

	private const int Piece = 64;

	private readonly Land[] _land = new Land[4800];

	private readonly Land[] _ground = new Land[4800];

	private readonly ConcurrentDictionary<int, uint[]> _pieces = new ConcurrentDictionary<int, uint[]>();

	private Task _ahead = Task.CompletedTask;

	private readonly byte[] _prg;

	private readonly int _seed;

	public static readonly uint WaterColour = Paint.Hex(3178712u);

	public static readonly uint LavaColour = Paint.Hex(15759392u);

	private static readonly uint[] s_leaves = new uint[6]
	{
		Paint.Hex(798744u),
		Paint.Hex(1593384u),
		Paint.Hex(2650168u),
		Paint.Hex(4231240u),
		Paint.Hex(6860888u),
		Paint.Hex(10014832u)
	};

	private static readonly uint[] s_dead = new uint[6]
	{
		Paint.Hex(2103336u),
		Paint.Hex(3682376u),
		Paint.Hex(5263456u),
		Paint.Hex(7368816u),
		Paint.Hex(9474176u),
		Paint.Hex(11579544u)
	};

	private static readonly uint[] s_rock = new uint[7]
	{
		Paint.Hex(3152920u),
		Paint.Hex(5779488u),
		Paint.Hex(8409144u),
		Paint.Hex(11040848u),
		Paint.Hex(13672560u),
		Paint.Hex(15782048u),
		Paint.Hex(16774368u)
	};

	private static readonly uint[] s_stone = new uint[6]
	{
		Paint.Hex(2631728u),
		Paint.Hex(4737104u),
		Paint.Hex(7368824u),
		Paint.Hex(10000544u),
		Paint.Hex(12632264u),
		Paint.Hex(15263984u)
	};

	private static readonly string[] s_tuft = new string[3] { "d..d..d", ".d.d.d.", ".dd.dd." };

	private static readonly string[] s_flower = new string[3] { ".s...", "sys..", ".s.d." };

	private static readonly string[] s_pebble = new string[3] { ".ll..", "ldds.", ".ss.." };

	private static readonly string[] s_reed = new string[4] { "..d.d..", ".d.d.d.", ".d.d.d.", "ddddddd" };

	private static readonly string[] s_grave = new string[5] { ".kkk.", "klllk", "klmlk", "kmmmk", "kmmmk" };

	private static readonly string[] s_town = new string[16]
	{
		"................", "....kk..........", "...krrk....kk...", "..krorrk..kcck..", ".krorrrRkkcCcck.", "krorrrrRRkCccckk", "kkkkkkkkkkkkkkkk", ".kwwwwWk.kwwWk..", ".kwyWdWk.kydWk..", ".kwwWdWkkkwdWk..",
		".kkkkkkkkokkkk..", "...kroorrrRk....", "...kkkkkkkkk....", "...kwwyWdWk.....", "...kwwwWdWk.....", "...kkkkkkkk....."
	};

	private static readonly string[] s_palace = new string[16]
	{
		".......kk.......", ".....kkLlkk.....", "...kkLllssskk...", ".kkLlllssstttkk.", "kLLllllsssttttSk", "kkkkkkkkkkkkkkkk", ".kLsSkkLsSkLsSk.", ".kLsSbbLsSbLsSk.", ".kLsSbbLsSbLsSk.", ".kLsSbbLsSbLsSk.",
		".kLsSbbLsSbLsSk.", ".kLsSbbLsSbLsSk.", "kkkkkkkkkkkkkkkk", "kLLlllssssttttSk", "kLlllsssstttSSSk", "kkkkkkkkkkkkkkkk"
	};

	private static readonly string[] s_cave = new string[16]
	{
		"................", "......kkkk......", "....kkeeaakk....", "...keeaaaaAAk...", "..keeakkkkAAAk..", ".keeakbbbbkAAk..", ".keakbbbbbbkAAk.", "keeakbbbbbbkAAmk", "keakbbbbbbbbkAmk", "keakbbbbbbbbkAmk",
		"keakbbbbbbbbkAmk", "keakbbbbbbbbkAmk", "keakbbbbbbbbkAmk", "kaakbbbbbbbbkmmk", "kkkkbbbbbbbbkkkk", "................"
	};

	private static readonly string[] s_boulder = new string[16]
	{
		"................", ".....kkkkkk.....", "...kkeeeaaakk...", "..keeeeaaaaAAk..", ".keeeaaaaaaAAAk.", ".keeaaaaaaAAAmk.", "keeaaaaaaaaAAmmk", "keaaaAAaaaaAAmmk", "keaaaaaaAaaAAmmk", "kaaaaaaaaAAAAmmk",
		"kaaaAaaaaAAAmmmk", ".kaaaaaAAAAmmmk.", ".kAAAAAAAAmmmmk.", "..kkAAAAmmmmkk..", "....kkkkkkkk....", "................"
	};

	private static readonly string[] s_spider = new string[16]
	{
		"................", ".kk..........kk.", "k..k.kkkkkk.k..k", "...kkcccccckk...", ".kkkcCCcccccckk.", "k.kcCCcccccccckk", "..kccccccccccc.k", ".kkcyycccyyccckk", "k.kcykcccykccck.", "..kcccccccccck.k",
		".kkkcckkkkccckk.", "k..kkccccccckk.k", "...k.kkkkkkk.k..", "..kk..k..k..kk..", ".k...kk..kk...k.", "................"
	};

	public int Version { get; private set; }

	public WorldArt(byte[] prg, int at, int seed)
	{
		_prg = prg;
		_seed = seed;
		int num = 0;
		while (num < _land.Length && at < prg.Length)
		{
			int num2 = prg[at] >> 4;
			while (num2 >= 0 && num < _land.Length)
			{
				_land[num++] = (Land)(prg[at] & 0xFu);
				num2--;
			}
			at++;
		}
		FindGround();
	}

	private Land At(int cx, int cy)
	{
		return _land[Math.Clamp(cy, 0, 74) * 64 + Math.Clamp(cx, 0, 63)];
	}

	private Land GroundAt(int cx, int cy)
	{
		return _ground[Math.Clamp(cy, 0, 74) * 64 + Math.Clamp(cx, 0, 63)];
	}

	public Land LandOf(int cx, int cy)
	{
		return At(cx, cy);
	}

	public void Change(int cx, int cy, Land to)
	{
		if ((uint)cx < 64u && (uint)cy < 75u && _land[cy * 64 + cx] != to)
		{
			_land[cy * 64 + cx] = to;
			FindGround();
			_pieces.Clear();
			Version++;
		}
	}

	private void FindGround()
	{
		Queue<int> queue = new Queue<int>();
		Array.Fill(_ground, (Land)255);
		for (int i = 0; i < _land.Length; i++)
		{
			Land land = _land[i];
			if ((land - 4 <= Land.Cave || land - 7 <= Land.Cave) ? true : false)
			{
				_ground[i] = _land[i];
				queue.Enqueue(i);
			}
		}
		while (queue.Count > 0)
		{
			int num = queue.Dequeue();
			int num2 = num % 64;
			int num3 = num / 64;
			(int, int)[] array = new(int, int)[4]
			{
				(1, 0),
				(-1, 0),
				(0, 1),
				(0, -1)
			};
			for (int j = 0; j < array.Length; j++)
			{
				var (num4, num5) = array[j];
				if ((uint)(num2 + num4) < 64u && (uint)(num3 + num5) < 75u && _ground[(num3 + num5) * 64 + num2 + num4] == (Land)255)
				{
					_ground[(num3 + num5) * 64 + num2 + num4] = _ground[num];
					queue.Enqueue((num3 + num5) * 64 + num2 + num4);
				}
			}
		}
		for (int k = 0; k < _ground.Length; k++)
		{
			if (_ground[k] == (Land)255)
			{
				_ground[k] = Land.Desert;
			}
		}
	}

	public void Draw(ClassicPicture picture, int left, int top)
	{
		picture.Into = ClassicLayer.Ground;
		int x0 = (int)MathF.Floor((float)left / 64f);
		int y0 = (int)MathF.Floor((float)top / 64f);
		int x1 = (left + picture.Width - 1 - x0 * 64) / 64 + x0;
		int y1 = (top + picture.Height - 1 - y0 * 64) / 64 + y0;
		if (_pieces.Count > 400)
		{
			_pieces.Clear();
		}
		Missing(x0, y0, x1, y1);
		if (_ahead.IsCompleted && Lacks(x0 - 1, y0 - 1, x1 + 1, y1 + 1))
		{
			_ahead = Task.Run(delegate
			{
				Missing(x0 - 1, y0 - 1, x1 + 1, y1 + 1);
			});
		}
		for (int i = (int)MathF.Floor((float)top / 64f); i * 64 < top + picture.Height; i++)
		{
			for (int j = (int)MathF.Floor((float)left / 64f); j * 64 < left + picture.Width; j++)
			{
				picture.Lay(PieceAt(j, i), 64, 64, j * 64 - left - picture.Side, i * 64 - top);
			}
		}
	}

	private static int KeyOf(int px, int py)
	{
		return (py + 64) * 1024 + px + 512;
	}

	private bool Lacks(int x0, int y0, int x1, int y1)
	{
		for (int i = y0; i <= y1; i++)
		{
			for (int j = x0; j <= x1; j++)
			{
				if (!_pieces.ContainsKey(KeyOf(j, i)))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void Missing(int x0, int y0, int x1, int y1)
	{
		if (Lacks(x0, y0, x1, y1))
		{
			int wide = x1 - x0 + 1;
			Parallel.For(0, wide * (y1 - y0 + 1), delegate(int i)
			{
				PieceAt(x0 + i % wide, y0 + i / wide);
			});
		}
	}

	private uint[] PieceAt(int px, int py)
	{
		int key = KeyOf(px, py);
		int version = Version;
		if (_pieces.TryGetValue(key, out uint[] value))
		{
			return value;
		}
		value = new uint[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				value[i * 64 + j] = Point(px * 64 + j, py * 64 + i);
			}
		}
		if (version != Version)
		{
			return value;
		}
		return _pieces[key] = value;
	}

	public ClassicImage Small(int step)
	{
		int w = 1024 / step;
		int num = 1200 / step;
		ClassicImage image = new ClassicImage(w, num, new uint[w * num]);
		Parallel.For(0, num, delegate(int y)
		{
			for (int i = 0; i < w; i++)
			{
				uint num2 = Point(i * step + step / 2, y * step + step / 2);
				image.Pixels[y * w + i] = ((num2 == WaterColour) ? WaterOnMap(i * step, y * step) : num2);
			}
		});
		return image;
	}

	private static uint WaterOnMap(int x, int y)
	{
		if (!(Paint.Noise((float)x / 23f, (float)y / 7f, 91) > 0.6f))
		{
			return Paint.Hex(3172544u);
		}
		return Paint.Hex(4225232u);
	}

	private (Land What, float X, float Y) Bent(int wx, int wy, float much)
	{
		float num = (float)wx + (Paint.Noise((float)wx / 9f, (float)wy / 9f, 101 + _seed) - 0.5f) * much * 2f + (Paint.Noise((float)wx / 3.3f, (float)wy / 3.3f, 103) - 0.5f) * much * 0.7f;
		float num2 = (float)wy + (Paint.Noise((float)wx / 9f, (float)wy / 9f, 102 + _seed) - 0.5f) * much * 2f + (Paint.Noise((float)wx / 3.3f, (float)wy / 3.3f, 104) - 0.5f) * much * 0.7f;
		return (What: At((int)MathF.Floor(num / 16f), (int)MathF.Floor(num2 / 16f)), X: num, Y: num2);
	}

	public int Water(int wx, int wy)
	{
		int num = 3;
		(int, int)[] array = new(int, int)[5]
		{
			(0, 0),
			(-4, -4),
			(3, -4),
			(-4, 3),
			(3, 3)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(int, int) tuple = array[i];
			int item = tuple.Item1;
			int item2 = tuple.Item2;
			Land item3 = Bent(wx + item, wy + item2, 4.5f).What;
			if (Point(wx + item, wy + item2) != WaterColour)
			{
				return 0;
			}
			num = Math.Min(num, (item3 == Land.Shallows) ? 1 : 2);
		}
		if (num != 3)
		{
			return num;
		}
		return 0;
	}

	private uint Point(int wx, int wy)
	{
		int cx = (int)MathF.Floor((float)wx / 16f);
		int cy = (int)MathF.Floor((float)wy / 16f);
		Land land = At(cx, cy);
		uint num = land switch
		{
			Land.Town => Stamp(s_town, wx, wy), 
			Land.Palace => Stamp(s_palace, wx, wy), 
			Land.Cave => Stamp(s_cave, wx, wy), 
			Land.Rock => Stamp(s_boulder, wx, wy), 
			Land.Spider => Stamp(s_spider, wx, wy), 
			_ => 0u, 
		};
		if (num != 0)
		{
			return num;
		}
		if (land == Land.Bridge)
		{
			return Bridge(wx, wy, cx, cy);
		}
		uint num2 = Peak(wx, wy);
		if (num2 != 0)
		{
			return num2;
		}
		if (land == Land.Forest || At(cx, wy + 8 >> 4) == Land.Forest || At(cx, wy - 8 >> 4) == Land.Forest || At(wx + 8 >> 4, cy) == Land.Forest || At(wx - 8 >> 4, cy) == Land.Forest)
		{
			uint num3 = Wood(wx, wy);
			if (num3 != 0)
			{
				return num3;
			}
		}
		var (land2, num4, num5) = Bent(wx, wy, 4.5f);
		if (land2 - 12 <= Land.Cave)
		{
			return WaterColour;
		}
		for (int i = 1; i <= 4; i++)
		{
			Land item = Bent(wx, wy + i, 4.5f).What;
			bool flag = item - 12 <= Land.Cave;
			bool flag2 = flag;
			if (!flag2)
			{
				Land item2 = Bent(wx + i, wy, 4.5f).What;
				bool flag3 = item2 - 12 <= Land.Cave;
				flag2 = flag3;
			}
			bool flag4 = flag2;
			if (!flag4)
			{
				Land item2 = Bent(wx - i, wy, 4.5f).What;
				bool flag3 = item2 - 12 <= Land.Cave;
				flag4 = flag3;
			}
			bool flag5 = flag4;
			if (!flag5)
			{
				Land item2 = Bent(wx, wy - i, 4.5f).What;
				bool flag3 = item2 - 12 <= Land.Cave;
				flag5 = flag3;
			}
			if (!flag5)
			{
				continue;
			}
			if (i != 1)
			{
				if (i >= 4)
				{
					return Paint.Hex(13677688u);
				}
				return Paint.Hex(15257752u);
			}
			return Paint.Hex(10518600u);
		}
		switch (land2)
		{
		case Land.Road:
		{
			float num8 = num4 / 16f - MathF.Floor(num4 / 16f);
			float num9 = num5 / 16f - MathF.Floor(num5 / 16f);
			int rx = (int)MathF.Floor(num4 / 16f);
			int ry = (int)MathF.Floor(num5 / 16f);
			bool Goes(int dx, int dy)
			{
				Land n = At(rx + dx, ry + dy);
				return n <= Land.Bridge || n == Land.Road;
			}
			float num10 = 1f;
			if (!Goes(-1, 0))
			{
				num10 = Math.Min(num10, num8 * 16f);
			}
			if (!Goes(1, 0))
			{
				num10 = Math.Min(num10, (1f - num8) * 16f);
			}
			if (!Goes(0, -1))
			{
				num10 = Math.Min(num10, num9 * 16f);
			}
			if (!Goes(0, 1))
			{
				num10 = Math.Min(num10, (1f - num9) * 16f);
			}
			if (num10 > 0.9f || num10 >= 1f)
			{
				uint num11 = Paint.Chance(wx, wy, 111);
				if (!(num10 < 1.6f) || !(num10 < 1f))
				{
					if ((num11 & 0x3Fu) != 0)
					{
						if ((num11 & 0x3F) != 1)
						{
							if (!(Paint.Noise((float)wx / 8f, (float)wy / 5f, 112) > 0.62f))
							{
								return Paint.Hex(13674600u);
							}
							return Paint.Hex(14728320u);
						}
						return Paint.Hex(15784096u);
					}
					return Paint.Hex(11040832u);
				}
				return Paint.Hex(11040832u);
			}
			return Paint.Hex(11040832u);
		}
		case Land.Lava:
		{
			float num7 = Paint.Noise((float)wx / 6f, (float)wy / 5f, 121) * 0.6f + Paint.Noise((float)wx / 2.4f, (float)wy / 2.1f, 122) * 0.4f;
			if (!(num7 > 0.62f))
			{
				if (!(num7 > 0.48f))
				{
					if (!(num7 > 0.36f))
					{
						return Paint.Hex(5773328u);
					}
					return Paint.Hex(13123608u);
				}
				return LavaColour;
			}
			return Paint.Hex(16767072u);
		}
		case Land.Mountain:
			return s_rock[Math.Clamp((int)(Paint.Noise((float)wx / 3f, (float)wy / 2.5f, 155) * 3.4f), 0, 2)];
		default:
		{
			bool flag5 = ((land2 - 4 <= Land.Cave || land2 - 7 <= Land.Cave) ? true : false);
			uint num6 = Open(wx, wy, flag5 ? land2 : GroundAt((int)MathF.Floor(num4 / 16f), (int)MathF.Floor(num5 / 16f)));
			for (int j = 1; j <= 4; j++)
			{
				if (Peak(wx - j, wy - 1) != 0 || (At((int)MathF.Floor((float)(wx - j) / 16f), cy) == Land.Forest && Bent(wx - j, wy, 4.5f).What == Land.Forest))
				{
					return Paint.Dim(num6, 0.74f + (float)j * 0.05f);
				}
			}
			return num6;
		}
		}
	}

	private static uint Open(int wx, int wy, Land land)
	{
		var (item, item2, item3, item4) = land switch
		{
			Land.Grass => (Paint.Hex(8439920u), Paint.Hex(10016896u), Paint.Hex(6334552u), Paint.Hex(15268048u)), 
			Land.Swamp => (Paint.Hex(6850648u), Paint.Hex(8427624u), Paint.Hex(4745288u), Paint.Hex(3688504u)), 
			Land.Graves => (Paint.Hex(11051152u), Paint.Hex(12367008u), Paint.Hex(8945776u), Paint.Hex(6840408u)), 
			_ => (Paint.Hex(14729344u), Paint.Hex(15783064u), Paint.Hex(12621912u), Paint.Hex(10516544u)), 
		};
		uint num = ((Paint.Noise((float)wx / 41f, (float)wy / 31f, 131) * 0.65f + Paint.Noise((float)wx / 11f, (float)wy / 9f, 132) * 0.35f > 0.62f) ? item2 : item);
		switch (land)
		{
		case Land.Desert:
		{
			float num2 = MathF.Sin((float)wy * 0.5f + Paint.Noise((float)wx / 21f, (float)wy / 17f, 133) * 10f);
			if (num2 > 0.86f)
			{
				return item3;
			}
			if (!(num2 < -0.75f))
			{
				return num;
			}
			return item2;
		}
		case Land.Swamp:
			if (Paint.Noise((float)wx / 9f, (float)wy / 5f, 134) > 0.66f)
			{
				if (!(Paint.Noise((float)wx / 9f, (float)wy / 5f, 134) > 0.72f))
				{
					return item3;
				}
				return Paint.Hex(3168360u);
			}
			break;
		}
		int num3 = ((land == Land.Graves) ? 16 : 13);
		int num4 = ((land == Land.Graves) ? 14 : 11);
		int num5 = (int)MathF.Floor((float)wx / (float)num3);
		int num6 = (int)MathF.Floor((float)wy / (float)num4);
		uint num7 = Paint.Chance(num5, num6, 135);
		int num8 = wx - num5 * num3 - 1 - (int)((num7 >> 8) & 3);
		int num9 = wy - num6 * num4 - 1 - (int)((num7 >> 12) & 3);
		int num10 = (int)(num7 & 0x1F);
		string[] array = land switch
		{
			Land.Grass => (num10 < 13) ? s_tuft : ((num10 == 13) ? s_flower : null), 
			Land.Swamp => (num10 < 14) ? s_reed : null, 
			_ => (num10 < 11) ? s_grave : ((num10 < 15) ? s_pebble : null), 
		};
		return ((array != null && (uint)num9 < (uint)array.Length && (uint)num8 < (uint)array[num9].Length) ? array[num9][num8] : '.') switch
		{
			'd' => item3, 
			'l' => (land == Land.Graves) ? Paint.Hex(14211288u) : item2, 
			's' => item4, 
			'y' => Paint.Hex(16308288u), 
			'k' => Paint.Hex(4210760u), 
			'm' => Paint.Hex(10000544u), 
			_ => num, 
		};
	}

	private uint Wood(int wx, int wy)
	{
		uint result = 0u;
		float num = -1E+09f;
		int num2 = (int)MathF.Floor((float)wy / 9f);
		for (int i = num2 - 1; i <= num2 + 1; i++)
		{
			int num3 = (i & 1) * 7;
			int num4 = (int)MathF.Floor((float)(wx + num3) / 14f);
			for (int j = num4 - 1; j <= num4 + 1; j++)
			{
				uint num5 = Paint.Chance(j, i, 141);
				float num6 = (float)(j * 14 - num3 + 7 + ((num5 >> 4) & 3)) - 1.5f;
				float num7 = (float)(i * 9 + 5 + ((num5 >> 6) & 3)) - 1.5f;
				float num8 = 7.6f + (float)((num5 >> 8) & 1u);
				if (At((int)MathF.Floor(num6 / 16f), (int)MathF.Floor(num7 / 16f)) == Land.Forest)
				{
					float num9 = ((float)wx - num6) / num8;
					float num10 = ((float)wy - num7) / (num8 * 0.92f);
					float num11 = num9 * num9 + num10 * num10;
					if (!(num11 > 1f) && !(num7 < num))
					{
						num = num7;
						float num12 = (0f - num9) * 0.55f - num10 * 0.75f + (1f - num11) * 0.5f + (Paint.Noise((float)wx / 2.1f, (float)wy / 1.8f, 142) - 0.5f) * 1.2f;
						uint[] array = (((num5 & 0x7F) == 1) ? s_dead : s_leaves);
						result = ((num11 > 0.85f) ? array[0] : array[Math.Clamp((int)MathF.Round(2.4f + num12 * 1.9f), 1, 5)]);
					}
				}
			}
		}
		return result;
	}

	private uint Peak(int wx, int wy)
	{
		int num = (int)MathF.Floor((float)wx / 16f);
		int num2 = (int)MathF.Floor((float)wy / 16f);
		for (int num3 = num2 + 1; num3 >= num2; num3--)
		{
			uint num4 = 0u;
			float num5 = 1E+09f;
			for (int i = num - 1; i <= num + 1; i++)
			{
				if (At(i, num3) != Land.Mountain)
				{
					continue;
				}
				uint num6 = Paint.Chance(i, num3, 151 + _seed);
				float num7 = (float)(i * 16 + 8 + (num6 & 7)) - 3.5f;
				float num8 = (float)(num3 * 16) + 15.5f;
				float num9 = 21 + ((num6 >> 4) & 7);
				float num10 = 11.5f + (float)((num6 >> 8) & 1u);
				float num11 = num8 - (float)wy;
				float num12 = 1f - num11 / num9;
				if (num11 < 0f || num12 < 0f)
				{
					continue;
				}
				float num13 = (Paint.Noise((float)wx / 2.5f, (float)wy / 2.5f, 152) - 0.5f) * 2.4f;
				float x = (float)wx - num7;
				float num14 = num10 * num12 + num13 * 0.6f;
				if (!(MathF.Abs(x) > num14) && (!(num14 - MathF.Abs(x) > num5) || num4 == 0))
				{
					num5 = num14 - MathF.Abs(x);
					float num15 = num7 + (Paint.Noise((float)wy / 4f, i * 7 + num3, 153) - 0.5f) * 7f;
					bool flag = (float)wx < num15;
					float num16 = Paint.Noise((float)wx / 3.2f + (float)wy / 5f, (float)wy / 6f, 154);
					int num17 = ((!flag) ? ((num16 > 0.62f) ? 2 : ((num16 > 0.2f) ? 1 : 0)) : ((num16 > 0.6f) ? 5 : ((num16 > 0.3f) ? 4 : 3)));
					if (num12 < 0.22f)
					{
						num17 = (flag ? 6 : 4);
					}
					if (MathF.Abs(x) > num14 - 1f)
					{
						num17 = 0;
					}
					num4 = s_rock[num17];
				}
			}
			if (num4 != 0)
			{
				return num4;
			}
		}
		return 0u;
	}

	private uint Bridge(int wx, int wy, int cx, int cy)
	{
		Land land = At(cx - 1, cy);
		bool flag = land - 11 <= Land.Palace;
		bool flag2 = !flag;
		if (!flag2)
		{
			Land land2 = At(cx + 1, cy);
			bool flag3 = land2 - 11 <= Land.Palace;
			flag2 = !flag3;
		}
		bool num = flag2;
		int num2 = (num ? (wy & 0xF) : (wx & 0xF));
		int num3 = (num ? wx : wy) & 3;
		if ((num2 < 2 || num2 > 13) ? true : false)
		{
			return WaterColour;
		}
		if ((num2 == 2 || num2 == 13) ? true : false)
		{
			return Paint.Hex(5255192u);
		}
		if ((num2 == 3 || num2 == 12) ? true : false)
		{
			return Paint.Hex(14198888u);
		}
		return num3 switch
		{
			0 => Paint.Hex(13144152u), 
			3 => Paint.Hex(5780504u), 
			_ => Paint.Hex(11038784u), 
		};
	}

	private uint Stamp(string[] stamp, int wx, int wy)
	{
		return stamp[wy & 0xF][wx & 0xF] switch
		{
			'k' => Paint.Hex(2103328u), 
			'r' => Paint.Hex(13125688u), 
			'R' => Paint.Hex(8923168u), 
			'o' => Paint.Hex(15763560u), 
			'w' => Paint.Hex(15786176u), 
			'W' => Paint.Hex(13150344u), 
			'd' => Paint.Hex(5781544u), 
			'y' => Paint.Hex(16308328u), 
			's' => s_stone[3], 
			'S' => s_stone[1], 
			't' => s_stone[2], 
			'l' => s_stone[4], 
			'L' => s_stone[5], 
			'b' => Paint.Hex(788496u), 
			'a' => s_rock[3], 
			'A' => s_rock[2], 
			'e' => s_rock[4], 
			'm' => s_rock[1], 
			'c' => Paint.Hex(3694760u), 
			'C' => Paint.Hex(7381216u), 
			_ => 0u, 
		};
	}
}
