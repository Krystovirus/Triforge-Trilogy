using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Triforge.Classic;
using Triforge.Zelda2.Art;

namespace Triforge.Zelda2;

public sealed class Zelda2Game : IClassicGame
{
	private readonly Zelda2Code _code;

	private readonly byte[] _prg;

	private readonly byte[] _chr;

	private readonly string? _file;

	private uint _frame;

	private byte[]? _good;

	private byte[]? _better;

	private uint _lost;

	private int _side;

	private readonly byte[][] _beside = new byte[4][]
	{
		new byte[256],
		new byte[256],
		new byte[256],
		new byte[256]
	};

	private int _asked;

	private int _moved;

	private int _movedNow;

	private bool _besideNow;

	private bool _besideNext;

	private bool _gone;

	private readonly SideLand _land = new SideLand();

	private byte[]? _west;

	private readonly Screen.Place _place = new Screen.Place();

	private int _placeBank = -1;

	private ClassicButtons _before;

	private int _stateSize;

	private readonly Dictionary<int, WorldArt> _maps = new Dictionary<int, WorldArt>();

	private readonly Screen.Look _look = new Screen.Look();

	private readonly Dictionary<int, int[]> _seen = new Dictionary<int, int[]>();

	private const int Spells = 8;

	private const int SpellsKnown = 1915;

	private const int SpellChosen = 1865;

	private const int Found = 1925;

	private const int FoundKinds = 8;

	private const int MostContainers = 8;

	private const int Palaces = 6;

	private ClassicImage?[]? _thingPictures;

	private ClassicImage? _keyPicture;

	private ClassicImage? _dollPicture;

	private readonly Dictionary<WorldArt, (int Version, ClassicImage Picture)> _smallMaps = new Dictionary<WorldArt, (int, ClassicImage)>();

	private (int X, int Y) _lastOnMap = (X: 23, Y: 52);

	private int _mapVersion;

	private ClassicImage? _shownMap;

	private static readonly uint[] s_thing = new uint[4]
	{
		0u,
		Paint.Hex(12601384u),
		Paint.Hex(16300112u),
		Paint.Hex(16773344u)
	};

	private static readonly uint[] s_doll = new uint[4]
	{
		0u,
		Paint.Hex(4235320u),
		Paint.Hex(15773792u),
		Paint.Hex(8933400u)
	};

	private static readonly ClassicImage s_star = Drawn(16302128u, 16773296u, 12615704u, "....aa....", "....aa....", "...abba...", "aaaabbaaaa", ".aabbbbaa.", "..abbbba..", "..aabbaa..", ".aaa..aaa.", ".aa....aa.");

	private static readonly ClassicImage[] s_spells = new ClassicImage[8]
	{
		Drawn(13645864u, 15777872u, 16773328u, "..aaaaaaaa..", ".abbbbbbbba.", "aabaaaaaabaa", "aabaaccaabaa", "aabaaccaabaa", "aabccccccbaa", "aabaaccaabaa", "aabaaccaabaa", ".abaaccaaba.", ".aabaaaabaa.", "..aabbbbaa..", "...aaaaaa..."),
		Drawn(10246184u, 14723168u, 16316664u, "...aaaa.....", "...aaaa.....", "...abba.....", "...abba.....", "...abba.cc..", "...aabaccc..", "..aaabacccc.", ".aaaaaaaacc.", "aaaaaaaaaa..", "abbbbbbbaaa.", "aaaaaaaaaaaa", "bb.......bbb"),
		Drawn(14692400u, 16287880u, 16777215u, "............", "..aaa..aaa..", ".aabaaaaaaa.", "aabcbaaaaaaa", "aabbaaaaaaaa", "aaaaaaaaaaaa", "aaaaaaaaaaaa", ".aaaaaaaaaa.", "..aaaaaaaa..", "...aaaaaa...", "....aaaa....", ".....aa....."),
		Drawn(15767728u, 16769216u, 12118271u, "cc...aa...cc", "ccc.aaaa.ccc", "cccc.bb.cccc", ".cccabbaccc.", "..ccaaaacc..", "...caaaac...", "..ccaaaacc..", ".ccc.aa.ccc.", ".cc..aa..cc.", ".....bb.....", ".....bb.....", "....b..b...."),
		Drawn(15222808u, 16293936u, 16773272u, ".....a......", ".....aa.....", "....aaa..a..", "..a.aaaa.aa.", ".aaaabaaaaa.", ".aaabbbabaa.", "aaabbbbbbaaa", "aabbbccbbbaa", "aabbccccbbaa", ".abbccccbba.", ".aabbccbbaa.", "..aaabbaaa.."),
		Drawn(5798088u, 11063544u, 16777215u, "...aaaaaa...", "..abbbbbba..", ".abbccbbbba.", ".abccbbbbba.", ".abcbbbbbba.", ".abbbbbbbba.", ".abbbbbbcba.", ".abbbbbccba.", "..abbbbbba..", "...aaaaaa...", ".....aa.....", "...aaaaaa..."),
		Drawn(13148256u, 16313544u, 7358504u, ".aaaaaaaaaa.", "aabbbbbbbbaa", ".abccccccba.", ".abbbbbbbba.", ".abccccbbba.", ".abbbbbbbba.", ".abcccccbba.", ".abbbbbbbba.", ".abcccbbbba.", ".abbbbbbbba.", "aabbbbbbbbaa", ".aaaaaaaaaa."),
		Drawn(16306208u, 16775344u, 16291872u, "......aaaa..", ".....aaaa...", "....aaaa....", "...aabaa....", "..aabbaaaaa.", "..aaaabbaa..", ".....abaa...", "....aabaa...", "....abaa....", "...abaa.....", "...aba......", "..aa........")
	};

	private IReadOnlyList<ClassicFeat>? _feats;

	public string Name => "Zelda II: The Adventure of Link";

	public Zelda2Code Code => _code;

	internal byte[] R => _code.R;

	private int Mode => R[1846];

	private bool OnMap => Mode == 5;

	private bool InPlace
	{
		get
		{
			int mode = Mode;
			if (mode >= 9)
			{
				return mode <= 13;
			}
			return false;
		}
	}

	private int World => R[1799];

	private int Region => R[1798];

	public bool Playing
	{
		get
		{
			if (R[1900] == 1)
			{
				int mode = Mode;
				if (mode >= 5 && mode < 21)
				{
					return true;
				}
			}
			return OnMap;
		}
	}

	public bool CanSave
	{
		get
		{
			if (Playing)
			{
				if (!OnMap)
				{
					return InPlace;
				}
				return true;
			}
			return false;
		}
	}

	public bool Again
	{
		get
		{
			return _code.Sound.Quiet;
		}
		set
		{
			_code.Sound.Quiet = value;
		}
	}

	public int File
	{
		get
		{
			if (!Playing)
			{
				return 0;
			}
			return R[1906] + 1;
		}
	}

	public bool Begun
	{
		get
		{
			if (R[1911] + R[1912] + R[1913] == 3 && R[1909] + R[1910] == 0 && Enumerable.Range(1915, 8).All((int at) => R[at] == 0) && World == 0 && Region == 0)
			{
				return !OnMap;
			}
			return false;
		}
	}

	public ClassicScene Scene { get; } = new ClassicScene();


	public bool Modern { get; set; } = true;


	private WorldArt Map
	{
		get
		{
			int num = (((_code.Kept.Length == 0 || Region != 2) && (Region != 1 || R[1802] != 2)) ? 1 : 2);
			int num2 = ((Region == 1) ? 2 : 0);
			int num3 = num * 4 + num2;
			if (!_maps.TryGetValue(num3, out WorldArt value))
			{
				int num4 = (num << 14) | (1288 + num2);
				int num5 = (_prg[num4] | (_prg[num4 + 1] << 8)) & 0x3FFF;
				value = (_maps[num3] = new WorldArt(_prg, (num << 14) | num5, num3));
			}
			return value;
		}
	}

	public ClassicPanel? Panel
	{
		get
		{
			if (!Playing)
			{
				return null;
			}
			if (_thingPictures == null)
			{
				_thingPictures = (from i in Enumerable.Range(0, 8)
					select SpritePicture(140 + 2 * i, s_thing)).ToArray();
			}
			if ((object)_keyPicture == null)
			{
				_keyPicture = SpritePicture(102, s_thing);
			}
			if ((object)_dollPicture == null)
			{
				_dollPicture = SpritePicture(168, s_doll);
			}
			if (OnMap)
			{
				_lastOnMap = (X: R[116], Y: R[115] - 30);
			}
			WorldArt map = Map;
			if (!_smallMaps.TryGetValue(map, out (int, ClassicImage) value) || value.Item1 != map.Version)
			{
				value = (_smallMaps[map] = (map.Version, map.Small(4)));
			}
			if (_shownMap != value.Item2)
			{
				ClassicImage item = value.Item2;
				int mapVersion = _mapVersion + 1;
				_shownMap = item;
				_mapVersion = mapVersion;
			}
			ClassicItem[] array = new ClassicItem[8];
			for (int j = 0; j < 8; j++)
			{
				bool flag = R[1915 + j] != 0;
				array[j] = new ClassicItem(j, flag ? s_spells[j] : null, null, flag && R[1865] == j, flag && InPlace);
			}
			ClassicItem[] array2 = new ClassicItem[8];
			for (int k = 0; k < 8; k++)
			{
				array2[k] = new ClassicItem(k, (R[1925 + k] != 0) ? _thingPictures[k] : null, null, false, false);
			}
			return new ClassicPanel
			{
				Hearts = R[1908] * 8,
				MostHearts = R[1924],
				Magic = R[1907] * 8,
				MostMagic = R[1923],
				Rupees = ((R[1909] << 8) | R[1910]),
				Bombs = R[1792],
				MostBombs = 9,
				Keys = R[1939],
				AnyKey = (R[1932] != 0),
				RupeePicture = s_star,
				BombPicture = _dollPicture,
				KeyPicture = _keyPicture,
				Items = array,
				Gear = array2,
				Map = value.Item2,
				MapVersion = _mapVersion,
				MapX = ((float)_lastOnMap.X + 0.5f) / 64f,
				MapY = ((float)_lastOnMap.Y + 0.5f) / 75f,
				Crystals = 6 - Math.Min(R[1940], (byte)6),
				MostCrystals = 6,
				Attack = R[1911],
				MagicLevel = R[1912],
				LifeLevel = R[1913]
			};
		}
	}

	public static IReadOnlyList<ClassicFeat> FeatTexts => MakeFeats(null);

	public IReadOnlyList<ClassicFeat> Feats => _feats ?? (_feats = MakeFeats(this));

	public event Action<int>? Erased
	{
		add
		{
		}
		remove
		{
		}
	}

	public Zelda2Game(byte[] prg, byte[] chr, string? saves, int soundRate)
	{
		_prg = prg;
		_chr = chr;
		_code = new Zelda2Code(prg, chr, soundRate);
		Task.Run((Action)SideArt.Ready);
		if (saves == null)
		{
			return;
		}
		Directory.CreateDirectory(saves);
		_file = Path.Combine(saves, "zelda2.sav");
		if (System.IO.File.Exists(_file))
		{
			byte[] array = System.IO.File.ReadAllBytes(_file);
			if (array != null && array.Length == 8192)
			{
				array.CopyTo(_code.Kept, 0);
			}
		}
	}

	public void Frame(ClassicButtons buttons)
	{
		_code.Pad = (byte)((buttons.HasFlag(ClassicButtons.A) ? 128u : 0u) | (buttons.HasFlag(ClassicButtons.B) ? 64u : 0u) | (buttons.HasFlag(ClassicButtons.Select) ? 32u : 0u) | (buttons.HasFlag(ClassicButtons.Start) ? 16u : 0u) | (buttons.HasFlag(ClassicButtons.Up) ? 8u : 0u) | (buttons.HasFlag(ClassicButtons.Down) ? 4u : 0u) | (buttons.HasFlag(ClassicButtons.Left) ? 2u : 0u) | (buttons.HasFlag(ClassicButtons.Right) ? 1u : 0u));
		NextSpell(buttons);
		BeforeFrame();
		Step();
		AfterFrame();
		_frame++;
		if (_code.KeptChanged && _frame % 60 == 0)
		{
			WriteFile();
		}
	}

	private void Step()
	{
		if (_frame % 120 == 0)
		{
			byte[] better = _better;
			byte[] better2 = TakeState();
			_good = better;
			_better = better2;
		}
		try
		{
			_code.Frame();
		}
		catch (InvalidOperationException) when (_good != null && (_lost == 0 || _frame - _lost > 600))
		{
			_lost = _frame;
			GiveState(_good, false);
		}
	}

	private void BeforeFrame()
	{
		bool besideNext = _besideNext;
		int moved = _moved;
		_besideNow = besideNext;
		_movedNow = moved;
		if (_besideNext)
		{
			byte[][] beside = _beside;
			byte[][] beside2 = _beside;
			byte[][] beside3 = _beside;
			byte[][] beside4 = _beside;
			byte[] array = _beside[2];
			byte[] array2 = _beside[3];
			byte[] array3 = _beside[0];
			byte[] array4 = _beside[1];
			beside[0] = array;
			beside2[1] = array2;
			beside3[2] = array3;
			beside4[3] = array4;
		}
		_asked = (R[1157] << 16) | (R[1834] << 8) | R[1836];
		_gone = _side > 0 && Mode == 11 && R[181] != 0 && _code.Beside(-_side, _beside[2]) && _code.Beside(_side, _beside[3]);
	}

	private void AfterFrame()
	{
		if (Mode != 11 || _side == 0)
		{
			_besideNext = false;
		}
		else if (R[1157] == _asked >> 16 || !_gone)
		{
			_beside[0].CopyTo(_beside[2], 0);
			_beside[1].CopyTo(_beside[3], 0);
			bool besideNow = _besideNow;
			int movedNow = _movedNow;
			_besideNext = besideNow;
			_moved = movedNow;
		}
		else
		{
			int movedNow = (short)(((R[1834] << 8) | R[1836]) - (_asked & 0xFFFF));
			_besideNext = true;
			_moved = movedNow;
		}
	}

	private byte[] PicturesOf(int bank)
	{
		byte[] array = new byte[1024];
		for (int i = 0; i < 4; i++)
		{
			int num = _prg[(bank << 14) | (1280 + i * 2)] | (_prg[(bank << 14) | (1281 + i * 2)] << 8);
			int num2 = ((num >= 49152) ? (0x1C000 | (num & 0x3FFF)) : ((bank << 14) | (num & 0x3FFF)));
			for (int j = 0; j < 256; j++)
			{
				array[(i << 8) | j] = _prg[Math.Min(num2 + j, _prg.Length - 1)];
			}
		}
		return array;
	}

	private Screen.Place PlaceNow()
	{
		int num = R[1897] & 7;
		int num2 = R[209] & 3;
		int num3 = R[1834] & 3;
		if (num != _placeBank)
		{
			_placeBank = num;
			PicturesOf(num).CopyTo(_place.Pictures, 0);
		}
		int num4 = ((num2 == 0) ? num3 : Math.Min(_code.Kept[2497 + num2] & 3, num3));
		int num5 = ((num2 == 0) ? num3 : Math.Max(_code.Kept[2500 + num2] & 3, num3));
		int num6 = (short)((R[1834] << 8) | R[1836]);
		Screen.Place place = _place;
		Screen.Place place2 = _place;
		Screen.Place place3 = _place;
		byte[] kept = _code.Kept;
		int from = num4 << 8;
		int to = num5 + 1 << 8;
		place.Squares = kept;
		place2.From = from;
		place3.To = to;
		_place.View = num6 + ((_code.Screen.ScrollX - num6) % 512 + 512 + 256) % 512 - 256;
		return _place;
	}

	private void NextSpell(ClassicButtons buttons)
	{
		ClassicButtons classicButtons = buttons & ~_before;
		_before = buttons;
		int num = (classicButtons.HasFlag(ClassicButtons.ItemAfter) ? 1 : (classicButtons.HasFlag(ClassicButtons.ItemBefore) ? (-1) : 0));
		if (num == 0 || !InPlace)
		{
			return;
		}
		for (int i = 1; i < 8; i++)
		{
			int num2 = (R[1865] + num * i % 8 + 8) % 8;
			if (R[1915 + num2] != 0)
			{
				R[1865] = (byte)num2;
				break;
			}
		}
	}

	public void Sound(short[] to, int frames, int channels)
	{
		_code.Sound.Take(to, frames, channels);
	}

	public void Save()
	{
		if (CanSave)
		{
			_code.SaveGame();
		}
		WriteFile();
	}

	private void WriteFile()
	{
		_code.KeptChanged = false;
		if (_file != null)
		{
			System.IO.File.WriteAllBytes(_file + ".new", _code.Kept);
			System.IO.File.Move(_file + ".new", _file, true);
		}
	}

	public byte[]? TakeState()
	{
		if (!Playing)
		{
			return null;
		}
		Zelda2Code.Held held = new Zelda2Code.Held(null);
		_code.State(held);
		byte b = 50;
		byte[] made = held.Made;
		int num = 0;
		byte[] array = new byte[1 + made.Length];
		array[num] = b;
		num++;
		ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(made);
		readOnlySpan.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan.Length));
		num += readOnlySpan.Length;
		return array;
	}

	public bool GiveState(byte[] state, bool back)
	{
		if (_stateSize == 0)
		{
			Zelda2Code.Held held = new Zelda2Code.Held(null);
			_code.State(held);
			_stateSize = held.Made.Length + 1;
		}
		if (state.Length != _stateSize || state[0] != 50)
		{
			return false;
		}
		_code.State(new Zelda2Code.Held(state[1..]));
		_besideNow = false;
		_besideNext = false;
		return true;
	}

	public void Reset()
	{
		if (_code.KeptChanged)
		{
			WriteFile();
		}
		_code.Start();
	}

	private (int X, int Y) MapView()
	{
		return (X: Near(R[116] * 16 - 128, _code.Screen.ScrollX, 512), Y: Near((R[115] - 30) * 16 - 112, _code.Screen.ScrollY, 240));
		static int Near(int about, int scroll, int round)
		{
			return about + ((scroll - about) % round + round + round / 2) % round - round / 2;
		}
	}

	public void Draw(ClassicPicture picture)
	{
		Screen screen = _code.Screen;
		bool flag = OnMap && !screen.HasCounters;
		int num;
		int mode;
		if (R[1900] == 0)
		{
			mode = Mode;
			num = ((mode >= 1 && mode <= 4) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool flag2 = (byte)num != 0;
		picture.Modern = Modern && (Playing || flag2);
		_look.Past = (flag2 ? Screen.Sides.Turned : ((!OnMap && !screen.HasCounters) ? Screen.Sides.Nothing : Screen.Sides.More));
		_look.Frame = _frame;
		_look.Behind = ((Modern && flag2) ? SideArt.Behind.Title : ((Modern && InPlace) ? BehindPlace(screen.BackColour) : SideArt.Behind.Flat));
		_look.Ground = null;
		_look.OnMap = flag;
		_side = picture.Side;
		_look.Place = ((InPlace && screen.HasCounters && (_side > 0 || Modern)) ? PlaceNow() : null);
		_look.Land = null;
		if (Modern && _look.Place != null)
		{
			_land.Take(_placeBank, _place.Pictures, _west ?? (_west = PicturesOf(1)));
			_land.Update(_place);
			_land.Colours(screen.Colours);
			_look.Land = _land;
		}
		Screen.Look look = _look;
		Screen.Look look2 = _look;
		Screen.Look look3 = _look;
		if (!_besideNow || _look.Place == null)
		{
			look.Left = null;
			look2.Right = null;
			look3.Moved = 0;
		}
		else
		{
			byte[] left = _beside[0];
			byte[] right = _beside[1];
			mode = _movedNow;
			look.Left = left;
			look2.Right = right;
			look3.Moved = mode;
		}
		int x;
		int y;
		if (flag)
		{
			(x, y) = MapView();
		}
		else
		{
			mode = screen.ScrollX;
			y = 0;
			x = mode;
		}
		mode = x;
		int worldY = y;
		picture.WorldX = mode;
		picture.WorldY = worldY;
		if (flag)
		{
			Compare(x, y);
			if (Modern)
			{
				_look.Ground = delegate(ClassicPicture p)
				{
					Map.Draw(p, x - p.Side, y);
				};
			}
		}
		screen.Draw(picture, _look);
		picture.Finish();
		Describe(flag, x, y);
	}

	private bool OpenAbove()
	{
		Screen.Place place = PlaceNow();
		int num = 0;
		int num2 = 0;
		int num3 = place.From;
		while (num3 < place.To)
		{
			int num4 = place.At(num3, 0);
			if (_code.Screen.IsBlank(place.Pictures[num4 << 2]) && _code.Screen.IsBlank(place.Pictures[(num4 << 2) | 3]))
			{
				num++;
			}
			num3 += 16;
			num2++;
		}
		return num * 3 > num2;
	}

	private bool UnderLeaves()
	{
		Screen.Place place = PlaceNow();
		_land.Take(_placeBank, place.Pictures, _west ?? (_west = PicturesOf(1)));
		if (_land.Of(place.At(place.From, 0)) != SideLand.Kind.Leaves)
		{
			return _land.Of(place.At(place.To - 1, 0)) == SideLand.Kind.Leaves;
		}
		return true;
	}

	private SideArt.Behind BehindPlace(int colour)
	{
		int num = colour & 0xF;
		bool flag = (((uint)(num - 1) <= 1u || num == 12) ? true : false);
		if (flag && colour >= 16)
		{
			return SideArt.Behind.Sky;
		}
		bool flag2 = (((uint)(colour - 13) <= 2u || colour == 29) ? true : false);
		return flag2 ? ((World >= 3 || (World == 0 && Region == 0 && R[1377] == 0)) ? SideArt.Behind.Wall : ((World != 0) ? SideArt.Behind.Rock : (OpenAbove() ? SideArt.Behind.Night : (UnderLeaves() ? SideArt.Behind.Wood : SideArt.Behind.Rock)))) : SideArt.Behind.Flat;
	}

	private void Compare(int left, int top)
	{
		if ((left | top) % 16 != 0 || _frame % 8 != 0)
		{
			return;
		}
		WorldArt map = Map;
		for (int i = 1; i < 14; i++)
		{
			for (int j = 1; j < 15; j++)
			{
				int num = left + j * 16;
				int num2 = top + i * 16;
				int num3 = num >> 4;
				int num4 = num2 >> 4;
				if (num3 >= 0 && num4 >= 0 && num3 < 64 && num4 < 75)
				{
					int key = _code.Screen.SquareAt(num, (num2 % 240 + 240) % 240) | (_code.Screen.SquareAt(num + 8, ((num2 + 8) % 240 + 240) % 240) << 8);
					int num5 = (int)map.LandOf(num3, num4);
					if (!_seen.TryGetValue(key, out int[] value))
					{
						value = (_seen[key] = new int[16]);
					}
					if (value[num5] < 1000)
					{
						value[num5]++;
					}
					int num6 = Array.IndexOf(value, value.Max());
					if (num6 != num5 && value[num6] > 24 && value[num6] > 6 * value[num5])
					{
						map.Change(num3, num4, (Land)num6);
					}
				}
			}
		}
	}

	private void Describe(bool map, int left, int top)
	{
		Scene.Clear();
		if (!Playing || (!map && !InPlace))
		{
			return;
		}
		Scene.Shown = true;
		Scene.Place = (Region << 16) | (World << 12) | (map ? 4095 : R[1377]);
		if (map)
		{
			Scene.Outdoors = true;
			if (Modern)
			{
				WorldArt map2 = Map;
				Scene.Water = map2.Water;
				Scene.WaterColours.Add(WorldArt.WaterColour);
			}
			Scene.Feet.Add((_code.Screen.SpriteX(LinkOnMap()) + 8, _code.Screen.SpriteY(LinkOnMap()) + 16));
			return;
		}
		Scene.FromAbove = false;
		Scene.Outdoors = _look.Behind == SideArt.Behind.Sky || (!Modern && BehindPlace(_code.Screen.BackColour) == SideArt.Behind.Sky);
		if (!Scene.Outdoors)
		{
			int num = R[204];
			int num2 = R[41];
			bool flag = World == 0;
			bool flag2 = R[1925] != 0;
			Scene.Ambient = ((!flag) ? 0.64f : (flag2 ? 0.6f : 0.34f));
			Scene.Lights.Add((num + 8, num2 + 14, (flag && !flag2) ? 64 : 104, 1f));
		}
	}

	private int LinkOnMap()
	{
		for (int i = 0; i < 64; i++)
		{
			if (Math.Abs(_code.Screen.SpriteX(i) - 120) <= 8 && Math.Abs(_code.Screen.SpriteY(i) - 111) <= 8)
			{
				return i;
			}
		}
		return 0;
	}

	public void Visit(int place)
	{
		if (OnMap && place < 63)
		{
			R[1864] = (byte)place;
			R[1846] = 6;
		}
	}

	public void Choose(int item)
	{
		if (InPlace && (uint)item < 8u && R[1915 + item] != 0)
		{
			R[1865] = (byte)item;
		}
	}

	private ClassicImage SpritePicture(int tile, uint[] colours)
	{
		byte[] array = new byte[128];
		for (int i = 0; i < 16; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				int num = ((tile & 1) << 12) | (((tile & 0xFE) | (i >> 3)) << 4) | (i & 7);
				array[i * 8 + j] = (byte)(((uint)(_chr[num] >> 7 - j) & 1u) | (uint)(((_chr[num | 8] >> 7 - j) & 1) << 1));
			}
		}
		return Shaded(array, 8, 16, colours);
	}

	private static ClassicImage Shaded(byte[] points, int w, int h, uint[] colours)
	{
		int num = w + 2;
		int num2 = h + 2;
		bool[] array = new bool[num * num2];
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				array[(i + 1) * num + j + 1] = points[i * w + j] != 0;
			}
		}
		float[] array2 = Paint.Relief(array, num, num2, 4);
		uint[][] array3 = colours.Select(Paint.Ramp).ToArray();
		ClassicImage classicImage = new ClassicImage(num, num2, new uint[num * num2]);
		for (int k = 0; k < num2; k++)
		{
			for (int l = 0; l < num; l++)
			{
				int num3 = k * num + l;
				if (array[num3])
				{
					classicImage.Pixels[num3] = array3[points[(k - 1) * w + l - 1]][Math.Clamp((int)MathF.Round(3.2f + array2[num3] * 2.2f), 1, 6)];
				}
				else if ((l > 0 && array[num3 - 1]) || (l < num - 1 && array[num3 + 1]) || (k > 0 && array[num3 - num]) || (k < num2 - 1 && array[num3 + num]))
				{
					classicImage.Pixels[num3] = 4279767064u;
				}
			}
		}
		return classicImage;
	}

	private static ClassicImage Drawn(uint a, uint b, uint c, params string[] rows)
	{
		int length = rows[0].Length;
		byte[] array = new byte[length * rows.Length];
		for (int i = 0; i < rows.Length; i++)
		{
			for (int j = 0; j < length; j++)
			{
				byte[] array2 = array;
				int num = i * length + j;
				array2[num] = rows[i][j] switch
				{
					'a' => 1, 
					'b' => 2, 
					'c' => 3, 
					_ => 0, 
				};
			}
		}
		return Shaded(array, length, rows.Length, new uint[4]
		{
			0u,
			Paint.Hex(a),
			Paint.Hex(b),
			Paint.Hex(c)
		});
	}

	private static List<ClassicFeat> MakeFeats(Zelda2Game g)
	{
		Zelda2Game g2 = g;
		int num = 34;
		List<ClassicFeat> list = new List<ClassicFeat>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<ClassicFeat> span = CollectionsMarshal.AsSpan(list);
		int num2 = 0;
		span[num2] = A("begin", "The Sleeping Princess", "Leave the palace where Zelda sleeps.", () => g2.OnMap);
		num2++;
		span[num2] = A("town", "Good Day, Stranger", "Visit a town.", delegate
		{
			bool flag3 = g2.InPlace;
			if (flag3)
			{
				int world2 = g2.World;
				bool flag4 = (uint)(world2 - 1) <= 1u;
				flag3 = flag4;
			}
			return flag3;
		});
		num2++;
		span[num2] = A("palace", "The First Stone", "Enter one of the palaces.", delegate
		{
			bool flag = g2.InPlace;
			if (flag)
			{
				int world = g2.World;
				bool flag2 = (uint)(world - 3) <= 1u;
				flag = flag2;
			}
			return flag;
		});
		num2++;
		span[num2] = M("crystals", "Six Statues", "Set the six crystals in the statues of the palaces.", 6, () => (g2.Playing && g2.R[1911] > 0) ? (6 - Math.Min(g2.R[1940], (byte)6)) : 0);
		num2++;
		span[num2] = A("great_palace", "The Valley of Death", "Enter the Great Palace.", () => g2.InPlace && g2.World == 5);
		num2++;
		span[num2] = A("won", "The Princess Wakes", "Win the third Triforce and wake Zelda.", delegate
		{
			int mode = g2.Mode;
			return mode >= 21 && mode <= 24 && g2.R[1900] >= 3;
		});
		num2++;
		span[num2] = Spell(0, "shield", "Red Tunic", "Learn the Shield spell.");
		num2++;
		span[num2] = Spell(1, "jump", "Over the Wall", "Learn the Jump spell.");
		num2++;
		span[num2] = Spell(2, "life", "A Second Breath", "Learn the Life spell.");
		num2++;
		span[num2] = Spell(3, "fairy", "Through the Keyhole", "Learn the Fairy spell.");
		num2++;
		span[num2] = Spell(4, "fire", "Burning Blade", "Learn the Fire spell.");
		num2++;
		span[num2] = Spell(5, "reflect", "Return to Sender", "Learn the Reflect spell.");
		num2++;
		span[num2] = Spell(6, "spell", "Say the Word", "Learn the Spell spell.");
		num2++;
		span[num2] = Spell(7, "thunder", "The Sky Answers", "Learn the Thunder spell.");
		num2++;
		span[num2] = M("spells", "Magician of Hyrule", "Learn all eight spells.", 8, () => Known(1915, 8));
		num2++;
		span[num2] = Thing(0, "candle", "Let There Be Light", "Find the candle.");
		num2++;
		span[num2] = Thing(1, "glove", "Stone Breaker", "Find the handy glove.");
		num2++;
		span[num2] = Thing(2, "raft", "Across the Sea", "Find the raft.");
		num2++;
		span[num2] = Thing(3, "boots", "Walking on Water", "Find the boots.");
		num2++;
		span[num2] = Thing(4, "flute", "Wake the Spider", "Find the flute.");
		num2++;
		span[num2] = Thing(5, "cross", "Seeing the Unseen", "Find the cross.");
		num2++;
		span[num2] = Thing(6, "hammer", "Moving Mountains", "Find the hammer.");
		num2++;
		span[num2] = Thing(7, "key", "Every Door", "Find the magical key.");
		num2++;
		span[num2] = M("things", "The Full Bag", "Find all eight items.", 8, () => Known(1925, 8));
		num2++;
		span[num2] = A("down", "From Above", "Learn the downward thrust.", () => (g2.R[1942] & 0x10) != 0);
		num2++;
		span[num2] = A("up", "From Below", "Learn the upward thrust.", () => (g2.R[1942] & 4) != 0);
		num2++;
		span[num2] = M("attack", "Master of the Sword", "Reach attack level 8.", 8, () => g2.R[1911]);
		num2++;
		span[num2] = M("magic", "Master of Magic", "Reach magic level 8.", 8, () => g2.R[1912]);
		num2++;
		span[num2] = M("life_level", "Master of Life", "Reach life level 8.", 8, () => g2.R[1913]);
		num2++;
		span[num2] = M("hearts", "A Great Heart", "Have eight heart containers.", 8, () => g2.R[1924]);
		num2++;
		span[num2] = M("containers", "Deep Wells", "Have eight magic containers.", 8, () => g2.R[1923]);
		num2++;
		span[num2] = A("east", "The Other Shore", "Reach eastern Hyrule.", () => g2.Playing && g2.Region == 2);
		num2++;
		span[num2] = A("death", "Death Mountain", "Reach Death Mountain.", () => g2.OnMap && g2.Region == 1);
		num2++;
		span[num2] = A("dolls", "Spare Lives", "Have five Link dolls.", delegate
		{
			if (g2.Playing)
			{
				byte b = g2.R[1792];
				if (b >= 5)
				{
					return b < 100;
				}
				return false;
			}
			return false;
		});
		return list;
		static ClassicFeat A(string id, string name, string description, Func<bool> done, bool hidden = false)
		{
			Func<bool> done2 = done;
			return new ClassicFeat("z2_" + id, name, description, 1, () => done2() ? 1 : 0, hidden);
		}
		int Known(int from, int many)
		{
			int num3 = 0;
			for (int j = 0; j < many; j++)
			{
				if (g2.R[from + j] != 0)
				{
					num3++;
				}
			}
			return num3;
		}
		static ClassicFeat M(string id, string name, string description, int goal, Func<int> now)
		{
			return new ClassicFeat("z2_" + id, name, description, goal, now);
		}
		ClassicFeat Spell(int i, string id, string name, string description)
		{
			return A(id, name, description, () => g2.R[1915 + i] != 0);
		}
		ClassicFeat Thing(int i, string id, string name, string description)
		{
			return A(id, name, description, () => g2.R[1925 + i] != 0);
		}
	}

	public void Cheer()
	{
		if (Playing)
		{
			R[239] = 4;
		}
	}
}
