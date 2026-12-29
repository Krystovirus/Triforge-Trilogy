using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Triforge.Classic;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Art;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;
using Triforge.Zelda1.UI;

namespace Triforge.Zelda1;

internal sealed class World
{
	private readonly record struct EquipValue(byte Value, ItemSlot Slot);

	private readonly record struct DoorStateBehaviors(TileBehavior Closed, TileBehavior Open);

	private readonly record struct DoorStateFaces(byte Closed, byte Open);

	private delegate void TileActionDel(int row, int col, TileInteraction interaction);

	internal enum Secret
	{
		None,
		FoesDoor,
		Ringleader,
		LastBoss,
		BlockDoor,
		BlockStairs,
		MoneyOrLife,
		FoesItem
	}

	private delegate void LoadMobDelegate(ref TileMap map, int row, int col, int mobIndex);

	private enum PauseState
	{
		Unpaused,
		Paused,
		FillingHearts
	}

	private enum Cave
	{
		Items = 121,
		Shortcut
	}

	private enum TileScheme
	{
		Overworld,
		UnderworldMain,
		UnderworldCellar
	}

	private enum UniqueRoomIds
	{
		TopRightOverworldSecret = 15
	}

	private readonly record struct SideKey(RoomMap Map, int Level, int Quest, int Room, bool Secret, bool Shortcut);

	private static readonly ImmutableArray<byte> _levelGroups = ImmutableCollectionsMarshal.AsImmutableArray(new byte[9] { 0, 0, 1, 1, 0, 1, 0, 1, 2 });

	private static readonly ImmutableArray<EquipValue> _itemToEquipment = ImmutableCollectionsMarshal.AsImmutableArray(new EquipValue[36]
	{
		new EquipValue(4, ItemSlot.Bombs),
		new EquipValue(1, ItemSlot.Sword),
		new EquipValue(2, ItemSlot.Sword),
		new EquipValue(3, ItemSlot.Sword),
		new EquipValue(1, ItemSlot.Food),
		new EquipValue(1, ItemSlot.Recorder),
		new EquipValue(1, ItemSlot.Candle),
		new EquipValue(2, ItemSlot.Candle),
		new EquipValue(1, ItemSlot.Arrow),
		new EquipValue(2, ItemSlot.Arrow),
		new EquipValue(1, ItemSlot.Bow),
		new EquipValue(1, ItemSlot.MagicKey),
		new EquipValue(1, ItemSlot.Raft),
		new EquipValue(1, ItemSlot.Ladder),
		new EquipValue(1, ItemSlot.PowerTriforce),
		new EquipValue(5, ItemSlot.RupeesToAdd),
		new EquipValue(1, ItemSlot.Rod),
		new EquipValue(1, ItemSlot.Book),
		new EquipValue(1, ItemSlot.Ring),
		new EquipValue(2, ItemSlot.Ring),
		new EquipValue(1, ItemSlot.Bracelet),
		new EquipValue(1, ItemSlot.Letter),
		new EquipValue(1, ItemSlot.Compass9),
		new EquipValue(1, ItemSlot.Map9),
		new EquipValue(1, ItemSlot.RupeesToAdd),
		new EquipValue(1, ItemSlot.Keys),
		new EquipValue(1, ItemSlot.HeartContainers),
		new EquipValue(1, ItemSlot.TriforcePieces),
		new EquipValue(1, ItemSlot.MagicShield),
		new EquipValue(1, ItemSlot.Boomerang),
		new EquipValue(2, ItemSlot.Boomerang),
		new EquipValue(1, ItemSlot.Potion),
		new EquipValue(2, ItemSlot.Potion),
		new EquipValue(1, ItemSlot.Clock),
		new EquipValue(1, ItemSlot.Bombs),
		new EquipValue(3, ItemSlot.Bombs)
	});

	private static readonly ImmutableArray<DoorStateBehaviors> _doorBehaviors = ImmutableCollectionsMarshal.AsImmutableArray(new DoorStateBehaviors[8]
	{
		new DoorStateBehaviors(TileBehavior.Doorway, TileBehavior.Doorway),
		new DoorStateBehaviors(TileBehavior.Wall, TileBehavior.Wall),
		new DoorStateBehaviors(TileBehavior.Door, TileBehavior.Door),
		new DoorStateBehaviors(TileBehavior.Door, TileBehavior.Door),
		new DoorStateBehaviors(TileBehavior.Door, TileBehavior.Door),
		new DoorStateBehaviors(TileBehavior.Door, TileBehavior.Doorway),
		new DoorStateBehaviors(TileBehavior.Door, TileBehavior.Doorway),
		new DoorStateBehaviors(TileBehavior.Door, TileBehavior.Doorway)
	});

	private static readonly ImmutableArray<Point> _doorMiddles = ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
	{
		new Point(224, 152),
		new Point(32, 152),
		new Point(128, 208),
		new Point(128, 96)
	});

	private static readonly ImmutableArray<int> _doorSrcYs = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 64, 96, 0, 32 });

	private static readonly ImmutableArray<Point> _doorPos = ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
	{
		new Point(224, 136),
		new Point(0, 136),
		new Point(112, 208),
		new Point(112, 64)
	});

	private static readonly ImmutableArray<DoorStateFaces> _doorFaces = ImmutableCollectionsMarshal.AsImmutableArray(new DoorStateFaces[8]
	{
		new DoorStateFaces(0, 0),
		new DoorStateFaces(3, 3),
		new DoorStateFaces(3, 3),
		new DoorStateFaces(3, 3),
		new DoorStateFaces(3, 4),
		new DoorStateFaces(1, 0),
		new DoorStateFaces(1, 0),
		new DoorStateFaces(2, 0)
	});

	private static readonly ImmutableArray<Cell> _doorCorners = ImmutableCollectionsMarshal.AsImmutableArray(new Cell[4]
	{
		new Cell(10, 28),
		new Cell(10, 2),
		new Cell(18, 15),
		new Cell(2, 15)
	});

	private static readonly ImmutableArray<Cell> _behindDoorCorners = ImmutableCollectionsMarshal.AsImmutableArray(new Cell[4]
	{
		new Cell(10, 30),
		new Cell(10, 0),
		new Cell(20, 15),
		new Cell(0, 15)
	});

	[Unkept]
	private LandArt? _land;

	[Unkept]
	private readonly Dictionary<(int Room, int Tiles), uint[]> _landPictures = new Dictionary<(int, int), uint[]>();

	[Unkept]
	private readonly byte[] _landTiles = new byte[704];

	private const int DungeonWater = 244;

	[Unkept]
	private uint[]? _smallMap;

	[Unkept]
	private Task<((int, int) Key, uint[] Picture)>? _landAhead;

	public const int LevelGroups = 3;

	public const int MobColumns = 16;

	public const int Rows = 22;

	public const int Columns = 32;

	public const int MobTileWidth = 16;

	public const int MobTileHeight = 16;

	public const int TileWidth = 8;

	public const int TileHeight = 8;

	public const int TileMapWidth = 256;

	public const int WorldLimitTop = 64;

	public const int WorldLimitBottom = 240;

	public const int WorldMidX = 128;

	private const int WorldLimitLeft = 0;

	private const int WorldLimitRight = 256;

	public const int WorldWidth = 16;

	public const int WorldHeight = 8;

	private const int BaseRows = 8;

	public const int TileMapHeight = 176;

	private const int TileMapBaseY = 64;

	private const int Doors = 4;

	private const int StartX = 120;

	private const int FirstCaveIndex = 16;

	private const int TriforcePieceX = 120;

	private const int Rooms = 128;

	private const int UniqueRooms = 124;

	private const int ColumnTables = 16;

	private const int ScrollSpeed = 4;

	private const int MobTypes = 56;

	private const int TileTypes = 256;

	private const int TileActions = 16;

	private const int LoadingTileActions = 4;

	private const int SparseAttrs = 11;

	private const int RoomHistoryLength = 6;

	private const int Modes = 22;

	private const int OWMarginRight = 224;

	private const int OWMarginLeft = 16;

	private const int OWMarginTop = 77;

	private const int OWMarginBottom = 205;

	private const int UWMarginRight = 208;

	private const int UWMarginLeft = 32;

	private const int UWMarginTop = 93;

	private const int UWMarginBottom = 189;

	private const int UWBorderRight = 224;

	private const int UWBorderLeft = 32;

	private const int UWBorderTop = 96;

	private const int UWBorderBottom = 208;

	private const int UWBlockRow = 10;

	private const int DoorWidth = 32;

	private const int DoorHeight = 32;

	private const int DoorOverlayBaseY = 128;

	private const int DoorUnderlayBaseY = 0;

	private const int DoorHoleCoordH = 144;

	private const int DoorHoleCoordV = 120;

	private const int UWBombRadius = 32;

	private static readonly DebugLog _traceLog = new DebugLog("World", DebugLogDestination.DebugBuildsOnly);

	private static readonly DebugLog _log = new DebugLog("World", DebugLogDestination.DebugBuildsOnly);

	public int CurRoomId;

	public SubmenuType Menu;

	public int RoomObjCount;

	public Actor? RoomObj;

	public bool EnablePersonFireballs;

	public bool SwordBlocked;

	public byte WhirlwindTeleporting;

	public int CurObjSlot;

	public Direction DoorwayDir;

	public int FromUnderground;

	public int ActiveShots;

	public int RecorderUsed;

	public bool CandleUsed;

	private LevelDirectory _directory;

	private LevelInfoBlock _infoBlock;

	private RoomCols[] _roomCols = new RoomCols[124];

	private TableResource<byte> _colTables;

	private readonly TileMap[] _tileMaps = new TileMap[3]
	{
		new TileMap(),
		new TileMap(),
		new TileMap()
	};

	private RoomAttrs[] _roomAttrs = new RoomAttrs[128];

	private int _curTileMapIndex;

	private byte[] _tileAttrs = new byte[56];

	private byte[] _tileBehaviors = new byte[256];

	private TableResource<byte> _sparseRoomAttrs;

	private TableResource<byte> _extraData;

	private TableResource<byte> _objLists;

	private TableResource<byte> _textTable;

	private ListResource<byte> _primaryMobs;

	private ListResource<byte> _secondaryMobs;

	private LoadMobDelegate _loadMobFunc;

	private int _rowCount;

	private int _colCount;

	private int _startRow;

	private int _startCol;

	private int _tileTypeCount;

	public int MarginRight;

	public int MarginLeft;

	public int MarginBottom;

	public int MarginTop;

	private TileImage? _wallsBmp;

	private TileImage? _doorsBmp;

	private GameMode _lastMode;

	private GameMode _curMode;

	private readonly StatusBar _statusBar;

	private CreditsType? _credits;

	private TextBox? _textBox1;

	private TextBox? _textBox2;

	[Unkept]
	private Menu? _gameMenu;

	[Unkept]
	private Menu? _nextGameMenu;

	private readonly WorldState _state = new WorldState();

	private int _curColorSeqNum;

	private int _darkRoomFadeStep;

	private int _curMazeStep;

	private int _spotIndex;

	private int _tempShutterRoomId;

	private Direction _tempShutterDoorDir;

	private bool _tempShutters;

	private bool _prevRoomWasCellar;

	private int _savedOWRoomId;

	private int _edgeX;

	private int _edgeY;

	private int _nextRoomHistorySlot;

	private byte _worldKillCycle;

	private byte _worldKillCount;

	private byte _helpDropCounter;

	private byte _helpDropValue;

	private int _roomKillCount;

	private bool _roomAllDead;

	private bool _madeRoomItem;

	private byte _teleportingRoomIndex;

	private PauseState _pause;

	private SubmenuState _submenu;

	private int _submenuOffsetY;

	private bool _statusBarVisible;

	private readonly int[] _levelKillCounts = new int[128];

	private readonly byte[] _roomHistory = new byte[6];

	private bool _giveFakePlayerPos;

	private Point _fakePlayerPos;

	private readonly Actor?[] _objects = new Actor[26];

	private readonly Queue<Actor> _objectsToDelete = new Queue<Actor>();

	private readonly int[] _objectTimers = new int[26];

	private int _longTimer;

	private readonly int[] _stunTimers = new int[26];

	private readonly byte[] _placeholderTypes = new byte[26];

	private int _triggeredDoorCmd;

	private Direction _triggeredDoorDir;

	private bool _triggerShutters;

	private bool _summonedWhirlwind;

	private bool _powerTriforceFanfare;

	private bool _brightenRoom;

	private RoomMap _currentRoomMap;

	private int _ghostCount;

	private int _armosCount;

	private readonly Cell[] _ghostCells = Cell.MakeMobPatchCell();

	private readonly Cell[] _armosCells = Cell.MakeMobPatchCell();

	private static readonly ImmutableArray<ImmutableArray<byte>> _deathRedPals = ImmutableCollectionsMarshal.AsImmutableArray(new ImmutableArray<byte>[2]
	{
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 15, 23, 22, 38 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 15, 23, 22, 38 })
	});

	private const int MapScale = 4;

	private const int MapRoomW = 64;

	private const int MapRoomH = 44;

	private const int DungeonSide = 8;

	private const int DungeonFirstColumn = 4;

	[Unkept]
	private readonly Dictionary<SideKey, uint[]> _mapRooms = new Dictionary<SideKey, uint[]>();

	[Unkept]
	private ClassicImage? _map;

	[Unkept]
	private ClassicImage? _rupeePicture;

	[Unkept]
	private ClassicImage? _bombPicture;

	[Unkept]
	private ClassicImage? _keyPicture;

	[Unkept]
	private long _mapOf = -1L;

	[Unkept]
	private int _mapVersion;

	[Unkept]
	private ClassicPanel? _panel;

	private const int SideLight = 96;

	private const int FullLight = 256;

	[Unkept]
	private readonly Dictionary<SideKey, byte[]> _sideRooms = new Dictionary<SideKey, byte[]>();

	private static readonly byte[] _winGameStr1 = new byte[38]
	{
		29, 17, 10, 23, 20, 28, 36, 21, 18, 23,
		20, 40, 34, 24, 30, 42, 27, 142, 100, 29,
		17, 14, 36, 17, 14, 27, 24, 36, 24, 15,
		36, 17, 34, 27, 30, 21, 14, 236
	};

	private ImmutableArray<TileActionDel> ActionFuncs => ImmutableCollectionsMarshal.AsImmutableArray(new TileActionDel[12]
	{
		NoneTileAction, PushTileAction, BombTileAction, BurnTileAction, HeadstoneTileAction, LadderTileAction, RaftTileAction, CaveTileAction, StairsTileAction, GhostTileAction,
		ArmosTileAction, BlockTileAction
	});

	private ImmutableArray<TileActionDel> BehaviorFuncs => ImmutableCollectionsMarshal.AsImmutableArray(new TileActionDel[42]
	{
		NoneTileAction, NoneTileAction, NoneTileAction, StairsTileAction, NoneTileAction, NoneTileAction, NoneTileAction, CaveTileAction, GhostTileAction, GhostTileAction,
		GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction,
		GhostTileAction, GhostTileAction, GhostTileAction, GhostTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction,
		ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction, ArmosTileAction,
		DoorTileAction, NoneTileAction
	});

	public (int X, int Y) Origin => (X: (CurRoomId & 0xF) * 256 - ((_curMode == GameMode.Scroll) ? _state.Scroll.OffsetX : 0), Y: (CurRoomId >> 4) * 176 - 64 - ((_curMode == GameMode.Scroll) ? _state.Scroll.OffsetY : 0));

	public Game Game { get; }

	public bool DrawHitDetection { get; set; }

	public Link Player => Game.Link;

	public Point CurrentRoom => new Point(CurRoomId % 16, CurRoomId / 16);

	public ObjectSlot CurObjectSlot
	{
		get
		{
			return (ObjectSlot)CurObjSlot;
		}
		set
		{
			CurObjSlot = (int)value;
		}
	}

	public PlayerProfile? Profile { get; private set; }

	public UWRoomAttrs CurrentUWRoomAttrs => GetUWRoomAttrs(CurRoomId);

	public OWRoomAttrs CurrentOWRoomAttrs => GetOWRoomAttrs(CurRoomId);

	public bool IsPlayed
	{
		get
		{
			GameMode curMode = _curMode;
			bool flag = (((uint)curMode <= 1u || curMode == GameMode.ContinueQuestion || (uint)(curMode - 14) <= 1u) ? true : false);
			return !flag;
		}
	}

	public int Level
	{
		get
		{
			if (!IsOverworld())
			{
				return _infoBlock.LevelNumber;
			}
			return 0;
		}
	}

	public bool IsWon => _curMode == GameMode.WinGame;

	public int PlacesSeen
	{
		get
		{
			int num = 0;
			foreach (RoomFlags roomFlag in Profile.RoomFlags)
			{
				if (roomFlag.VisitState && roomFlag.RoomMap == RoomMap.Overworld)
				{
					num++;
				}
			}
			return num;
		}
	}

	private static ReadOnlySpan<byte> WinGameStr2 => new byte[68]
	{
		37, 37, 37, 37, 37, 37, 37, 37, 15, 18,
		23, 10, 21, 21, 34, 40, 165, 101, 25, 14,
		10, 12, 14, 36, 27, 14, 29, 30, 27, 23,
		28, 36, 29, 24, 36, 17, 34, 27, 30, 21,
		14, 44, 165, 101, 101, 37, 37, 29, 17, 18,
		28, 36, 14, 23, 13, 28, 36, 29, 17, 14,
		36, 28, 29, 24, 27, 34, 44, 229
	};

	private Action? GetUpdateFunction(GameMode mode)
	{
		return mode switch
		{
			GameMode.Demo => null, 
			GameMode.GameMenu => UpdateGameMenu, 
			GameMode.LoadLevel => UpdateLoadLevel, 
			GameMode.Unfurl => UpdateUnfurl, 
			GameMode.Enter => UpdateEnter, 
			GameMode.Play => UpdatePlay, 
			GameMode.Leave => UpdateLeave, 
			GameMode.Scroll => UpdateScroll, 
			GameMode.ContinueQuestion => UpdateContinueQuestion, 
			GameMode.PlayCellar => UpdatePlay, 
			GameMode.LeaveCellar => UpdateLeaveCellar, 
			GameMode.PlayCave => UpdatePlay, 
			GameMode.PlayShortcuts => null, 
			GameMode.UnknownD__ => null, 
			GameMode.Register => UpdateRegisterMenu, 
			GameMode.Elimination => UpdateEliminateMenu, 
			GameMode.Stairs => UpdateStairsState, 
			GameMode.Death => UpdateDie, 
			GameMode.EndLevel => UpdateEndLevel, 
			GameMode.WinGame => UpdateWinGame, 
			GameMode.InitPlayCellar => UpdatePlayCellar, 
			GameMode.InitPlayCave => UpdatePlayCave, 
			_ => throw new ArgumentOutOfRangeException("mode", mode, "Invalid game mode."), 
		};
	}

	private Action? GetDrawFunction(GameMode mode)
	{
		return mode switch
		{
			GameMode.Demo => null, 
			GameMode.GameMenu => DrawGameMenu, 
			GameMode.LoadLevel => DrawLoadLevel, 
			GameMode.Unfurl => DrawUnfurl, 
			GameMode.Enter => DrawEnter, 
			GameMode.Play => DrawPlay, 
			GameMode.Leave => DrawLeave, 
			GameMode.Scroll => DrawScroll, 
			GameMode.ContinueQuestion => DrawContinueQuestion, 
			GameMode.PlayCellar => DrawPlay, 
			GameMode.LeaveCellar => DrawLeaveCellar, 
			GameMode.PlayCave => DrawPlay, 
			GameMode.PlayShortcuts => null, 
			GameMode.UnknownD__ => null, 
			GameMode.Register => DrawGameMenu, 
			GameMode.Elimination => DrawGameMenu, 
			GameMode.Stairs => DrawStairsState, 
			GameMode.Death => DrawDie, 
			GameMode.EndLevel => DrawEndLevel, 
			GameMode.WinGame => DrawWinGame, 
			GameMode.InitPlayCellar => DrawPlayCellar, 
			GameMode.InitPlayCave => DrawPlayCave, 
			_ => throw new ArgumentOutOfRangeException("mode", mode, "Invalid game mode."), 
		};
	}

	public void Describe(ClassicScene scene)
	{
		scene.Clear();
		bool flag = IsPlayingCave();
		bool flag2 = !IsOverworld() && IsUWCellar(CurRoomId);
		bool flag3;
		switch (_curMode)
		{
		case GameMode.Enter:
		case GameMode.Play:
		case GameMode.Leave:
		case GameMode.Scroll:
		case GameMode.PlayCellar:
		case GameMode.PlayCave:
		case GameMode.PlayShortcuts:
		case GameMode.Stairs:
		case GameMode.EndLevel:
			flag3 = true;
			break;
		default:
			flag3 = false;
			break;
		}
		if (!flag3 || _submenu != 0)
		{
			return;
		}
		scene.Shown = true;
		scene.Outdoors = IsOverworld() && !flag;
		scene.Place = ((!IsOverworld()) ? _infoBlock.LevelNumber : 0) * 256 + (flag ? 32768 : 0) + ((!IsOverworld()) ? 1 : 0);
		if (scene.Outdoors)
		{
			scene.Water = WaterAt;
			scene.WaterColours.Add(LandArt.WaterColour);
		}
		else if (!flag && !flag2)
		{
			scene.Water = DungeonWaterAt;
		}
		Link link = Game.Link;
		if (_curMode == GameMode.Scroll)
		{
			return;
		}
		scene.Feet.Add((link.X + 8, link.Y + 16));
		Actor[] objects = _objects;
		foreach (Actor actor in objects)
		{
			if (actor != null && !actor.IsDeleted && !(actor is IBlocksPlayer) && !(actor is ItemObjActor))
			{
				ObjType objType = actor.ObjType;
				if (objType > ObjType.None && objType < ObjType.FlyingRock)
				{
					scene.Feet.Add((actor.X + 8, actor.Y + 16));
				}
			}
		}
		if (scene.Outdoors)
		{
			return;
		}
		bool flag4 = IsUWMain(CurRoomId) && !flag && !flag2 && _darkRoomFadeStep > 0;
		scene.Ambient = (flag4 ? 0.35f : (flag ? 0.55f : (flag2 ? 0.5f : 0.66f)));
		scene.Lights.Add((link.X + 8, link.Y + 8, flag4 ? 60 : 96, flag4 ? 0.8f : 1f));
		objects = _objects;
		foreach (Actor actor2 in objects)
		{
			if ((actor2 != null && !actor2.IsDeleted && (actor2 is FireActor || actor2 is StandingFireActor || actor2 is GuardFireActor)) ? true : false)
			{
				scene.Lights.Add((actor2.X + 8, actor2.Y + 8, 88, 1f));
			}
		}
	}

	public void Visit(int place)
	{
		if (place > 256)
		{
			GotoLoadLevel(place & 0xF);
		}
		else
		{
			LoadOverworldRoom(place & 0xF, place >> 4);
		}
	}

	private int DungeonWaterAt(int x, int y)
	{
		x -= (CurRoomId & 0xF) * 256;
		y -= (CurRoomId >> 4) * 176;
		if (x < 32 || x >= 224 || y < 32 || y >= 144 || _tileMaps[_curTileMapIndex].Refs(y / 8 * 32 + x / 8) != 244)
		{
			return 0;
		}
		return 2;
	}

	public void DrawSmallMap(int x, int y)
	{
		if (_smallMap == null)
		{
			_smallMap = new uint[2048];
			for (int i = 0; i < 2048; i++)
			{
				int num = i % 64;
				int num2 = i / 64;
				int num3 = MakeRoomId(num2 / 4, num / 4);
				int num4 = (num2 % 4 * 2 + 1) * 22 / 8;
				int num5 = (num % 4 * 2 + 1) * 32 / 8;
				_smallMap[i] = LandArt.MapColour(SideRoom(num3)[num4 * 32 + num5], (int)_roomAttrs[num3].GetOuterPalette());
			}
		}
		Graphics.Picture.Into = ClassicLayer.Sign;
		Graphics.Picture.Lay(_smallMap, 64, 32, x, y);
	}

	private int WaterAt(int x, int y)
	{
		if (x < 0 || x >= 4096)
		{
			x = ((x < 0) ? (x & 0xF) : (4080 + (x & 0xF)));
		}
		if (y < 0)
		{
			y &= 0xF;
		}
		y = Math.Min(y, 1407);
		int num = MakeRoomId(y / 176, x / 256);
		int num2 = y % 176 / 8 * 32 + x % 256 / 8;
		if (!LandArt.WholeWater((num == CurRoomId) ? _tileMaps[_curTileMapIndex].Refs(num2) : SideRoom(num)[num2]))
		{
			return 0;
		}
		return 2;
	}

	public void TakenUp()
	{
		_gameMenu = null;
		_nextGameMenu = null;
		_land = null;
		_mapOf = -1L;
	}

	private bool DrawLand(int room, TileMap map, int offsetX, int offsetY)
	{
		if (!Graphics.Modern || !IsOverworld() || IsPlayingCave())
		{
			return false;
		}
		for (int i = 0; i < _landTiles.Length; i++)
		{
			_landTiles[i] = map.Refs(i);
		}
		return DrawLand(room, _landTiles, offsetX, offsetY);
	}

	public bool DrawAbove(int offsetY)
	{
		bool flag = !Graphics.Modern || offsetY != 0 || !IsOverworld();
		if (!flag)
		{
			bool flag2 = _curMode == GameMode.Play && _submenu == SubmenuState.IdleClosed;
			if (!flag2)
			{
				GameMode curMode = _curMode;
				bool flag3 = (((uint)(curMode - 3) <= 1u || (uint)(curMode - 6) <= 1u || (uint)(curMode - 16) <= 2u) ? true : false);
				flag2 = flag3;
			}
			flag = !flag2;
		}
		if (flag)
		{
			return false;
		}
		int num = CurRoomId >> 4;
		int num2 = CurRoomId & 0xF;
		for (int num3 = -1; num3 <= 1; num3++)
		{
			int num5;
			if (num > 0)
			{
				int num4 = num2 + num3;
				if (num4 >= 0 && num4 < 16)
				{
					num5 = MakeRoomId(num - 1, num2 + num3);
					goto IL_00a2;
				}
			}
			num5 = -1;
			goto IL_00a2;
			IL_00a2:
			int num6 = num5;
			if (num6 >= 0)
			{
				DrawLand(num6, SideRoom(num6), num3 * 256, -176);
			}
			else
			{
				DrawLandEdge((num > 0) ? (num - 1) : (-1), Math.Clamp(num2 + num3, 0, 15), num3 * 256, -176);
			}
		}
		Graphics.Picture.Dim(-Graphics.Side, 0, 256 + 2 * Graphics.Side, 64, 150);
		return true;
	}

	private void DrawLandEdge(int row, int col, int offsetX, int offsetY)
	{
		int num = MakeRoomId(Math.Clamp(row, 0, 7), col);
		byte[] array = SideRoom(num);
		byte[] array2 = new byte[array.Length];
		bool flag = row < 0;
		int num2 = ((offsetX >= 0) ? 30 : 0);
		for (int i = 0; i < 22; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				array2[i * 32 + j] = (flag ? array[(i & 1) * 32 + j] : array[i * 32 + num2 + (j & 1)]);
			}
		}
		DrawLand(1000 + num * 4 + (flag ? 1 : 0) + ((offsetX < 0) ? 2 : 0), array2, offsetX, offsetY);
	}

	private static (int, int) LandKey(int room, byte[] tiles)
	{
		HashCode hashCode = default(HashCode);
		hashCode.AddBytes(tiles);
		return (room, hashCode.ToHashCode());
	}

	private void PaintAhead()
	{
		if (_land == null)
		{
			return;
		}
		Task<((int, int), uint[])> landAhead = _landAhead;
		if ((landAhead != null && !landAhead.IsCompleted) || _landPictures.Count > 90)
		{
			return;
		}
		landAhead = _landAhead;
		if (landAhead != null && landAhead.IsFaulted)
		{
			_landAhead = null;
		}
		int num = CurRoomId >> 4;
		int num2 = CurRoomId & 0xF;
		for (int i = num - 2; i <= num + 1; i++)
		{
			for (int j = num2 - 2; j <= num2 + 2; j++)
			{
				bool flag = ((i < 0 || i >= 8) ? true : false);
				bool flag2 = flag;
				if (!flag2)
				{
					bool flag3 = ((j < 0 || j >= 16) ? true : false);
					flag2 = flag3;
				}
				if (flag2)
				{
					continue;
				}
				int room = MakeRoomId(i, j);
				byte[] tiles = SideRoom(room);
				(int, int) key = LandKey(room, tiles);
				if (_landPictures.ContainsKey(key))
				{
					continue;
				}
				Dictionary<int, byte[]> around = new Dictionary<int, byte[]>();
				for (int l = Math.Max(0, i - 1); l <= Math.Min(7, i + 1); l++)
				{
					for (int m = Math.Max(0, j - 1); m <= Math.Min(15, j + 1); m++)
					{
						around[(l << 4) | m] = SideRoom(MakeRoomId(l, m));
					}
				}
				Dictionary<int, int> palettes = around.Keys.ToDictionary((int k) => k, (int k) => (int)_roomAttrs[k].GetOuterPalette());
				(byte[], int) tuple = Graphics.SheetOf(TileSheet.Background);
				byte[] points = tuple.Item1;
				int stride = tuple.Item2;
				_landAhead = Task.Run(() => (key: key, new LandArt((int k) => around.GetValueOrDefault(k), (int k) => palettes.GetValueOrDefault(k), points, stride).Make(room, tiles)));
				return;
			}
		}
	}

	private bool DrawLand(int room, byte[] tiles, int offsetX, int offsetY)
	{
		if (!Graphics.Modern || !IsOverworld())
		{
			return false;
		}
		(int, int) key = LandKey(room, tiles);
		Task<((int, int), uint[])> landAhead = _landAhead;
		if (landAhead != null && landAhead.IsCompletedSuccessfully)
		{
			_landPictures[landAhead.Result.Item1] = landAhead.Result.Item2;
			_landAhead = null;
		}
		if (!_landPictures.TryGetValue(key, out uint[] value))
		{
			if (_land == null)
			{
				(byte[] Points, int Stride) tuple = Graphics.SheetOf(TileSheet.Background);
				byte[] item = tuple.Points;
				int item2 = tuple.Stride;
				_land = new LandArt(SideRoom, (int r) => (int)_roomAttrs[r].GetOuterPalette(), item, item2);
			}
			if (_landPictures.Count > 96)
			{
				_landPictures.Clear();
			}
			value = (_landPictures[key] = _land.Make((room >= 1000) ? ((room - 1000) / 4) : room, tiles));
		}
		PaintAhead();
		Graphics.Picture.Into = ClassicLayer.Ground;
		Graphics.Picture.Lay(value, 256, 176, offsetX, 64 + offsetY, !Graphics.IsColoured);
		return true;
	}

	public PlayerProfile GetProfile()
	{
		return Profile ?? throw new Exception("Profile missing.");
	}

	private UWRoomAttrs GetUWRoomAttrs(int roomId)
	{
		return _roomAttrs[roomId];
	}

	private OWRoomAttrs GetOWRoomAttrs(int roomId)
	{
		return _roomAttrs[roomId];
	}

	public World(Game game)
	{
		Game = game;
		_statusBar = new StatusBar(this);
		Menu = new SubmenuType(game);
		_lastMode = GameMode.Demo;
		_curMode = GameMode.Play;
		_edgeY = 64;
		Init();
	}

	private void LoadOpenRoomContext()
	{
		_colCount = 32;
		_rowCount = 22;
		_startRow = 0;
		_startCol = 0;
		_tileTypeCount = 56;
		MarginRight = 224;
		MarginLeft = 16;
		MarginBottom = 205;
		MarginTop = 77;
	}

	private void LoadClosedRoomContext()
	{
		_colCount = 24;
		_rowCount = 14;
		_startRow = 4;
		_startCol = 4;
		_tileTypeCount = 9;
		MarginRight = 208;
		MarginLeft = 32;
		MarginBottom = 189;
		MarginTop = 93;
	}

	private void LoadMapResourcesFromDirectory(int uniqueRoomCount)
	{
		_roomCols = ListResource<RoomCols>.LoadList(_directory.RoomCols.ToAsset(), uniqueRoomCount).ToArray();
		_colTables = TableResource<byte>.Load(_directory.ColTables.ToAsset());
		_tileAttrs = ListResource<byte>.LoadList(_directory.TileAttrs.ToAsset(), _tileTypeCount).ToArray();
		Graphics.LoadTileSheet(TileSheet.Background, _directory.TilesImage.ToAsset());
	}

	private void LoadOverworldContext()
	{
		_prevRoomWasCellar = false;
		LoadOpenRoomContext();
		LoadMapResourcesFromDirectory(124);
		_primaryMobs = ListResource<byte>.Load(new Asset("owPrimaryMobs.list"));
		_secondaryMobs = ListResource<byte>.Load(new Asset("owSecondaryMobs.list"));
		_tileBehaviors = ListResource<byte>.LoadList(new Asset("owTileBehaviors.dat"), 256).ToArray();
	}

	private void LoadUnderworldContext()
	{
		_prevRoomWasCellar = false;
		LoadClosedRoomContext();
		LoadMapResourcesFromDirectory(64);
		_primaryMobs = ListResource<byte>.Load(new Asset("uwPrimaryMobs.list"));
		_tileBehaviors = ListResource<byte>.LoadList(new Asset("uwTileBehaviors.dat"), 256).ToArray();
	}

	private void LoadCellarContext()
	{
		_prevRoomWasCellar = true;
		LoadOpenRoomContext();
		_roomCols = ListResource<RoomCols>.LoadList("underworldCellarRoomCols.dat", 2).ToArray();
		_colTables = TableResource<byte>.Load("underworldCellarCols.tab");
		_tileAttrs = ListResource<byte>.LoadList("underworldCellarTileAttrs.dat", _tileTypeCount).ToArray();
		Graphics.LoadTileSheet(TileSheet.Background, new Asset("underworldTiles.png"));
		_primaryMobs = ListResource<byte>.Load("uwCellarPrimaryMobs.list");
		_secondaryMobs = ListResource<byte>.Load("uwCellarSecondaryMobs.list");
		_tileBehaviors = ListResource<byte>.LoadList("uwTileBehaviors.dat", 256).ToArray();
	}

	private void LoadLevel(int level)
	{
		PlayerProfile profile = GetProfile();
		string file = $"levelDir_{profile.Quest}_{level}.dat";
		_directory = ListResource<LevelDirectory>.LoadSingle(file);
		_infoBlock = ListResource<LevelInfoBlock>.LoadSingle(_directory.LevelInfoBlock.ToString());
		_wallsBmp?.Dispose();
		_wallsBmp = null;
		_doorsBmp?.Dispose();
		_doorsBmp = null;
		_tempShutterRoomId = 0;
		_tempShutterDoorDir = Direction.None;
		_tempShutters = false;
		_darkRoomFadeStep = 0;
		Array.Clear(_levelKillCounts);
		Array.Clear(_roomHistory);
		WhirlwindTeleporting = 0;
		if (level == 0)
		{
			LoadOverworldContext();
			_currentRoomMap = RoomMap.Overworld;
		}
		else
		{
			LoadUnderworldContext();
			_wallsBmp = Graphics.CreateImage(_directory.Extra2.ToAsset());
			_doorsBmp = Graphics.CreateImage(_directory.Extra3.ToAsset());
			_currentRoomMap = ((level < 7) ? RoomMap.UnderworldA : RoomMap.UnderworldB);
			TileMap[] tileMaps = _tileMaps;
			foreach (TileMap tileMap in tileMaps)
			{
				for (int j = 0; j < 704; j++)
				{
					tileMap.Refs(j) = 246;
				}
			}
		}
		Graphics.LoadTileSheet(TileSheet.PlayerAndItems, _directory.PlayerImage.ToAsset(), _directory.PlayerSheet.ToAsset());
		Graphics.LoadTileSheet(TileSheet.Npcs, _directory.NpcImage.ToAsset(), _directory.NpcSheet.ToAsset());
		if (!_directory.BossImage.IsNull)
		{
			Graphics.LoadTileSheet(TileSheet.Boss, _directory.BossImage.ToAsset(), _directory.BossSheet.ToAsset());
		}
		_roomAttrs = ListResource<RoomAttrs>.LoadList(_directory.RoomAttrs.ToAsset(), 128).ToArray();
		_extraData = TableResource<byte>.Load(_directory.LevelInfoEx.ToAsset());
		_objLists = TableResource<byte>.Load(_directory.ObjLists.ToAsset());
		_sparseRoomAttrs = TableResource<byte>.Load(_directory.Extra1.ToAsset());
		Direction facing = Game.Link?.Facing ?? Direction.Up;
		Game.Link = new Link(Game, facing);
		if (level == 0 && profile.Quest == 1)
		{
			ReadOnlySpan<byte> items = _sparseRoomAttrs.GetItems<byte>(Sparse.RoomReplacement);
			int num = items[0];
			ReadOnlySpan<SparseRoomAttr> readOnlySpan = MemoryMarshal.Cast<byte, SparseRoomAttr>(items.Slice(2, items.Length - 2));
			for (int k = 0; k < num; k++)
			{
				int roomId = readOnlySpan[k].roomId;
				_roomAttrs[roomId] = readOnlySpan[k].attrs;
			}
		}
	}

	private void Init()
	{
		Graphics.LoadSystemPalette(ListResource<int>.LoadList(new Asset("pal.dat"), 64).ToArray());
		Graphics.LoadTileSheet(TileSheet.Font, new Asset("font.png"));
		Graphics.LoadTileSheet(TileSheet.PlayerAndItems, new Asset("playerItem.png"), new Asset("playerItemsSheet.tab"));
		_textTable = TableResource<byte>.Load(new Asset("text.tab"));
		GotoFileMenu();
	}

	public void Start(PlayerProfile profile)
	{
		Profile = profile;
		Profile.Hearts = PlayerProfile.GetMaxHeartsValue(3);
		GotoLoadLevel(0, true);
	}

	public void Update()
	{
		GameMode mode = GetMode();
		if (_lastMode != mode)
		{
			if (IsPlaying(_lastMode) && mode != GameMode.WinGame)
			{
				CleanUpRoomItems();
				Graphics.DisableGrayscale();
				if (mode != GameMode.Unfurl)
				{
					OnLeavePlay();
					Game.Link?.Stop();
				}
			}
			_lastMode = mode;
			_gameMenu = _nextGameMenu;
			_nextGameMenu = null;
		}
		GetUpdateFunction(_curMode)();
	}

	public void Draw()
	{
		if (_statusBarVisible)
		{
			_statusBar.Draw(_submenuOffsetY);
		}
		GetDrawFunction(_curMode)();
	}

	private bool IsButtonPressing(GameButton button)
	{
		return Game.Input.IsButtonPressing(button);
	}

	private bool IsAnyButtonPressing(GameButton a, GameButton b)
	{
		return Game.Input.IsAnyButtonPressing(a, b);
	}

	private void DrawRoom()
	{
		DrawSides(CurRoomId, _curTileMapIndex, 0, 0);
		DrawMap(CurRoomId, _curTileMapIndex, 0, 0);
	}

	public void PauseFillHearts()
	{
		_pause = PauseState.FillingHearts;
	}

	public void LeaveRoom(Direction dir, int roomId)
	{
		GotoLeave(dir, roomId);
	}

	public void LeaveCellar()
	{
		GotoLeaveCellar();
	}

	public void LeaveCellarByShortcut(int targetRoomId)
	{
		CurRoomId = targetRoomId;
		TakeShortcut();
		LeaveCellar();
	}

	public void UnfurlLevel()
	{
		GotoUnfurl();
	}

	private bool IsPlaying()
	{
		return IsPlaying(_curMode);
	}

	private static bool IsPlaying(GameMode mode)
	{
		if (mode == GameMode.Play || mode == GameMode.PlayCellar || (uint)(mode - 11) <= 1u)
		{
			return true;
		}
		return false;
	}

	private bool IsPlayingCave()
	{
		return GetMode() == GameMode.PlayCave;
	}

	public GameMode GetMode()
	{
		return _curMode switch
		{
			GameMode.InitPlayCave => GameMode.PlayCave, 
			GameMode.InitPlayCellar => GameMode.PlayCellar, 
			_ => _curMode, 
		};
	}

	public Point GetObservedPlayerPos()
	{
		return _fakePlayerPos;
	}

	public LadderActor? GetLadder()
	{
		return GetObject<LadderActor>(ObjectSlot.Ladder);
	}

	public void SetLadder(LadderActor? ladder)
	{
		SetOnlyObject(ObjectSlot.Ladder, ladder);
	}

	public void UseRecorder()
	{
		Game.Sound.PushSong(SongId.Recorder);
		_objectTimers[23] = 152;
		if (!IsOverworld())
		{
			RecorderUsed = 1;
		}
		else if (IsPlaying() && _state.Play.RoomType == RoomType.Regular)
		{
			int num = ((ReadOnlySpan<byte>)new byte[11]
			{
				66, 6, 41, 43, 48, 58, 60, 88, 96, 110,
				114
			}).IndexOf((byte)CurRoomId);
			if ((num > 0) ? ((byte)Profile.Quest != 0) : (num == 0 && Profile.Quest == 0))
			{
				MakeFluteSecret();
			}
			else
			{
				SummonWhirlwind();
			}
		}
	}

	private void SummonWhirlwind()
	{
		if (!_summonedWhirlwind && WhirlwindTeleporting == 0 && IsOverworld() && IsPlaying() && _state.Play.RoomType == RoomType.Regular && GetItem(ItemSlot.TriforcePieces) != 0)
		{
			ObjectSlot objectSlot = FindEmptyMonsterSlot();
			if (objectSlot != ObjectSlot.NoneFound)
			{
				ReadOnlySpan<byte> readOnlySpan = "6;sD\n!Al"u8;
				WhirlwindActor whirlwindActor = new WhirlwindActor(Game, 0, Game.Link.Y);
				SetObject(objectSlot, whirlwindActor);
				_summonedWhirlwind = true;
				_teleportingRoomIndex = GetNextTeleportingRoomIndex();
				whirlwindActor.SetTeleportPrevRoomId(readOnlySpan[_teleportingRoomIndex]);
			}
		}
	}

	private void MakeFluteSecret()
	{
		if (!_state.Play.UncoveredRecorderSecret && FindSparseFlag(Sparse.Recorder, CurRoomId))
		{
			_state.Play.UncoveredRecorderSecret = true;
			_state.Play.AnimatingRoomColors = true;
			_state.Play.Timer = 88;
		}
	}

	private TileBehavior GetTileBehavior(int row, int col)
	{
		return _tileMaps[_curTileMapIndex].AsBehaviors(row, col);
	}

	private TileBehavior GetTileBehaviorXY(int x, int y)
	{
		int col = x / 8;
		int row = (y - 64) / 8;
		return GetTileBehavior(row, col);
	}

	public void SetMobXY(int x, int y, BlockObjType mobIndex)
	{
		int num = x / 8;
		int num2 = (y - 64) / 8;
		bool flag = ((num < 0 || num >= 32) ? true : false);
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3 = ((num2 < 0 || num2 >= 22) ? true : false);
			flag2 = flag3;
		}
		if (!flag2)
		{
			SetMob(num2, num, mobIndex);
		}
	}

	private void SetMob(int row, int col, BlockObjType mobIndex)
	{
		_loadMobFunc(ref _tileMaps[_curTileMapIndex], row, col, (byte)mobIndex);
		for (int i = row; i < row + 2; i++)
		{
			for (int j = col; j < col + 2; j++)
			{
				byte b = _tileMaps[_curTileMapIndex].Refs(i, j);
				_tileMaps[_curTileMapIndex].Behaviors(i, j) = _tileBehaviors[b];
			}
		}
	}

	public Palette GetInnerPalette()
	{
		return _roomAttrs[CurRoomId].GetInnerPalette();
	}

	public Cell GetRandomWaterTile()
	{
		Cell[] array = new Cell[704];
		int num = 0;
		for (int i = 0; i < 21; i++)
		{
			for (int j = 0; j < 31; j++)
			{
				if (GetTileBehavior(i, j) == TileBehavior.Water && GetTileBehavior(i, j + 1) == TileBehavior.Water && GetTileBehavior(i + 1, j) == TileBehavior.Water && GetTileBehavior(i + 1, j + 1) == TileBehavior.Water)
				{
					array[num] = new Cell((byte)i, (byte)j);
					num++;
				}
			}
		}
		if (num <= 0)
		{
			throw new Exception();
		}
		int num2 = Dice.Now.Next(0, num);
		Cell cell = array[num2];
		return new Cell((byte)(cell.Row + 8), cell.Col);
	}

	public bool HasObject(ObjectSlot slot)
	{
		return GetObject(slot) != null;
	}

	public T? GetObject<T>(ObjectSlot slot) where T : Actor
	{
		return GetObject(slot) as T;
	}

	public Actor? GetObject(ObjectSlot slot)
	{
		if (slot != ObjectSlot.Player)
		{
			return _objects[(int)slot];
		}
		return Game.Link;
	}

	public IEnumerable<T> GetObjects<T>() where T : Actor
	{
		for (ObjectSlot slot = ObjectSlot.Monster1; slot < ObjectSlot.MaxObjects; slot++)
		{
			if (GetObject(slot) is T val)
				yield return val;
		}
	}

	public IEnumerable<T> GetMonsters<T>(bool skipStart = false) where T : Actor
	{
		ObjectSlot start = (skipStart ? ObjectSlot.Monster2 : ObjectSlot.Monster1);
		ObjectSlot end = (skipStart ? ObjectSlot.Monster10 : ObjectSlot.Buffer);
		for (ObjectSlot slot = start; slot < end; slot++)
		{
			if (GetObject(slot) is T val)
				yield return val;
		}
	}

	public T? GetFirstObject<T>(ObjectSlot start, ObjectSlot end) where T : Actor
	{
		for (ObjectSlot objectSlot = start; objectSlot < end; objectSlot++)
		{
			T @object = GetObject<T>(objectSlot);
			if (@object != null)
			{
				return @object;
			}
		}
		return null;
	}

	public void ClearObject(ObjectSlot slot)
	{
		SetOnlyObject(slot, null);
	}

	public void SetObject(ObjectSlot slot, Actor obj)
	{
		SetOnlyObject(slot, obj);
	}

	public ObjectSlot FindEmptyFireSlot()
	{
		for (ObjectSlot objectSlot = ObjectSlot.Fire; objectSlot < ObjectSlot.Ladder; objectSlot++)
		{
			if (_objects[(int)objectSlot] == null)
			{
				return objectSlot;
			}
		}
		return ObjectSlot.NoneFound;
	}

	public ref int GetObjectTimer(ObjectSlot slot)
	{
		return ref _objectTimers[(int)slot];
	}

	public void SetObjectTimer(ObjectSlot slot, int value)
	{
		_objectTimers[(int)slot] = value;
	}

	public int GetStunTimer(ObjectSlot slot)
	{
		return _stunTimers[(int)slot];
	}

	public void SetStunTimer(ObjectSlot slot, int value)
	{
		_stunTimers[(int)slot] = value;
	}

	public void PushTile(int row, int col)
	{
		InteractTile(row, col, TileInteraction.Push);
	}

	private void TouchTile(int row, int col)
	{
		InteractTile(row, col, TileInteraction.Touch);
	}

	public void CoverTile(int row, int col)
	{
		InteractTile(row, col, TileInteraction.Cover);
	}

	private void InteractTile(int row, int col, TileInteraction interaction)
	{
		if (row >= 0 && col >= 0 && row < 22 && col < 32)
		{
			TileBehavior tileBehavior = GetTileBehavior(row, col);
			BehaviorFuncs[(int)tileBehavior](row, col, interaction);
		}
	}

	public static bool CollidesWall(TileBehavior behavior)
	{
		if (behavior == TileBehavior.Doorway || behavior - 40 <= TileBehavior.Sand)
		{
			return true;
		}
		return false;
	}

	private static bool CollidesTile(TileBehavior behavior)
	{
		return (int)behavior >= 4;
	}

	public TileCollision CollidesWithTileStill(int x, int y)
	{
		return CollidesWithTile(x, y, Direction.None, 0);
	}

	public TileCollision CollidesWithTileMoving(int x, int y, Direction dir, bool isPlayer)
	{
		TileCollision result = CollidesWithTile(x, y, dir, dir switch
		{
			Direction.Right => 16, 
			Direction.Down => 8, 
			_ => isPlayer ? (-8) : (-16), 
		});
		if (isPlayer && _infoBlock.LevelNumber == 0 && CurRoomId == 31 && dir.IsVertical() && x == 128 && y < 86)
		{
			result.Collides = false;
		}
		if (Triforge.Zelda1.Game.Cheats.NoClip && isPlayer)
		{
			result.Collides = false;
		}
		return result;
	}

	private TileCollision CollidesWithTile(int x, int y, Direction dir, int offset)
	{
		y += 11;
		if (dir.IsVertical())
		{
			if (dir == Direction.Up || y < 221)
			{
				y += offset;
			}
		}
		else if ((dir == Direction.Left && x >= 16) || (dir == Direction.Right && x < 240))
		{
			x += offset;
		}
		if (y < 64)
		{
			y = 64;
		}
		TileBehavior tileBehavior = TileBehavior.GenericWalkable;
		byte b = (byte)((y - 64) / 8);
		byte b2 = (byte)(x / 8);
		byte fineCol = b2;
		byte b3 = (dir.IsVertical() ? ((byte)((x + 8) / 8)) : b2);
		for (int i = b2; i <= b3; i++)
		{
			TileBehavior tileBehavior2 = GetTileBehavior(b, i);
			if (tileBehavior2 == TileBehavior.Water && _state.Play.AllowWalkOnWater)
			{
				tileBehavior2 = TileBehavior.GenericWalkable;
			}
			if ((int)tileBehavior2 > (int)tileBehavior)
			{
				tileBehavior = tileBehavior2;
				fineCol = (byte)i;
			}
		}
		return new TileCollision(CollidesTile(tileBehavior), tileBehavior, fineCol, b);
	}

	public TileCollision PlayerCoversTile(int x, int y)
	{
		y += 3;
		TileBehavior tileBehavior = TileBehavior.GenericWalkable;
		int num = (y - 64) / 8;
		int num2 = (y + 15 - 64) / 8;
		int num3 = x / 8;
		int num4 = (x + 15) / 8;
		int fineCol = num3;
		int fineRow = num;
		for (int i = num; i <= num2; i++)
		{
			for (int j = num3; j <= num4; j++)
			{
				TileBehavior tileBehavior2 = GetTileBehavior(i, j);
				if (tileBehavior2 == TileBehavior.Water && _state.Play.AllowWalkOnWater)
				{
					tileBehavior2 = TileBehavior.GenericWalkable;
				}
				if ((int)tileBehavior2 > (int)tileBehavior)
				{
					tileBehavior = tileBehavior2;
					fineCol = j;
					fineRow = i;
				}
			}
		}
		return new TileCollision(false, tileBehavior, fineCol, fineRow);
	}

	public void OnPushedBlock()
	{
		Game.Sound.PlayEffect(SoundEffect.Secret);
		if (IsOverworld())
		{
			if (!GotShortcut(CurRoomId) && FindSparseFlag(Sparse.Shortcut, CurRoomId))
			{
				TakeShortcut();
				ShowShortcutStairs(CurRoomId, _curTileMapIndex);
			}
			return;
		}
		switch (CurrentUWRoomAttrs.GetSecret())
		{
		case Secret.BlockDoor:
			_triggerShutters = true;
			break;
		case Secret.BlockStairs:
			AddUWRoomStairs();
			break;
		}
	}

	public void OnActivatedArmos(int x, int y)
	{
		SparsePos2? sparsePos = FindSparsePos2(Sparse.ArmosStairs, CurRoomId);
		if (sparsePos.HasValue && x == sparsePos.Value.x && y == sparsePos.Value.y)
		{
			SetMobXY(x, y, BlockObjType.MobStairs);
			Game.Sound.PlayEffect(SoundEffect.Secret);
		}
		else
		{
			SetMobXY(x, y, BlockObjType.MobGround);
		}
		if (!GotItem())
		{
			SparseRoomItem? sparseRoomItem = FindSparseItem(Sparse.ArmosItem, CurRoomId);
			if (sparseRoomItem.HasValue && x == sparseRoomItem.Value.x && y == sparseRoomItem.Value.y)
			{
				ItemObjActor obj = new ItemObjActor(Game, sparseRoomItem.Value.AsItemId, true, sparseRoomItem.Value.x, sparseRoomItem.Value.y);
				SetOnlyObject(ObjectSlot.Item, obj);
			}
		}
	}

	public void OnTouchedPowerTriforce()
	{
		_powerTriforceFanfare = true;
		Game.Link.SetState(PlayerState.Paused);
		Game.Link.ObjTimer = 192;
		ReadOnlySpan<byte> sysColors = new byte[4] { 0, 15, 16, 48 };
		Graphics.SetPaletteIndexed(Palette.SeaPal, sysColors);
		Graphics.UpdatePalettes();
	}

	private void CheckPowerTriforceFanfare()
	{
		if (_powerTriforceFanfare)
		{
			if (Game.Link.ObjTimer == 0)
			{
				_powerTriforceFanfare = false;
				Game.Link.SetState(PlayerState.Idle);
				AddItem(ItemId.PowerTriforce);
				GlobalFunctions.SetPilePalette();
				Graphics.UpdatePalettes();
				Game.Sound.PlaySong(SongId.Level9, SongStream.MainSong, true);
			}
			else if ((Game.Link.ObjTimer & 4) > 0)
			{
				SetFlashPalette();
			}
			else
			{
				SetLevelPalette();
			}
		}
	}

	private void AdjustInventory()
	{
		PlayerProfile profile = GetProfile();
		if (profile.SelectedItem == ItemSlot.Sword)
		{
			profile.SelectedItem = ItemSlot.Boomerang;
		}
		for (int i = 0; i < 10; i++)
		{
			ItemSlot selectedItem = profile.SelectedItem;
			if ((uint)(selectedItem - 2) <= 1u)
			{
				if (profile.Items[ItemSlot.Arrow] != 0 && profile.Items[ItemSlot.Bow] != 0)
				{
					break;
				}
			}
			else if (profile.Items[profile.SelectedItem] != 0)
			{
				break;
			}
			switch ((int)profile.SelectedItem)
			{
			case 7:
				profile.SelectedItem = ItemSlot.Letter;
				break;
			case 15:
				profile.SelectedItem = ItemSlot.Food;
				break;
			case 1:
				profile.SelectedItem = ItemSlot.Boomerang;
				break;
			case 27:
				profile.SelectedItem = ItemSlot.Rod;
				break;
			default:
				profile.SelectedItem--;
				break;
			}
		}
	}

	private void WarnLowHPIfNeeded()
	{
		if (GetProfile().Hearts < 256)
		{
			Game.Sound.PlayEffect(SoundEffect.LowHp);
		}
	}

	private RoomFlags GetCurrentRoomFlags()
	{
		return GetRoomFlags(CurRoomId);
	}

	public RoomFlags GetRoomFlags(int roomId)
	{
		return Profile.GetRoomFlags(_currentRoomMap, roomId);
	}

	private void PlayAmbientSounds()
	{
		bool flag = false;
		if (IsOverworld())
		{
			if (GetMode() == GameMode.Play && CurrentOWRoomAttrs.HasAmbientSound())
			{
				Game.Sound.PlayEffect(SoundEffect.Sea, true, 4);
				flag = true;
			}
		}
		else if (GetRoomFlags(_infoBlock.BossRoomId).ObjectCount == 0)
		{
			int ambientSound = CurrentUWRoomAttrs.GetAmbientSound();
			if (ambientSound != 0)
			{
				int id = 5 + ambientSound - 1;
				Game.Sound.PlayEffect((SoundEffect)id, true, 4);
				flag = true;
			}
		}
		if (!flag)
		{
			Game.Sound.StopEffects();
		}
	}

	public unsafe void ShowShortcutStairs(int roomId, int tileMapIndex)
	{
		int shortcutStairsIndex = GetOWRoomAttrs(roomId).GetShortcutStairsIndex();
		GetRoomCoord(_infoBlock.ShortcutPosition[shortcutStairsIndex], out var row, out var col);
		SetMob(row * 2, col * 2, BlockObjType.MobStairs);
	}

	private void DrawMap(int roomId, int mapIndex, int offsetX, int offsetY)
	{
		Graphics.Begin();
		Palette palette = _roomAttrs[roomId].GetOuterPalette();
		Palette palette2 = _roomAttrs[roomId].GetInnerPalette();
		TileMap tileMap = _tileMaps[mapIndex];
		if (DrawLand(roomId, tileMap, offsetX, offsetY))
		{
			return;
		}
		if (IsUWCellar(roomId) || IsPlayingCave())
		{
			palette = (Palette)3;
			palette2 = (Palette)2;
		}
		int num = _startCol + _colCount;
		int num2 = _startRow + _rowCount;
		int num3 = 64 + offsetY;
		if (IsUWMain(roomId) && !DrawHitDetection)
		{
			Graphics.DrawImage(_wallsBmp, 0, 0, 256, 176, offsetX, 64 + offsetY, palette, DrawingFlags.None);
		}
		int num4 = _startRow;
		int num5 = _startCol;
		if (DrawHitDetection)
		{
			num4 = 0;
			num = 32;
			num2 = 22;
			num5 = 0;
		}
		int num6 = 0;
		while (num6 < 22)
		{
			if (num6 >= num4 && num6 < num2)
			{
				int num7 = offsetX;
				int num8 = 0;
				while (num8 < 32)
				{
					if (num8 >= num5 && num8 < num)
					{
						byte num9 = (DrawHitDetection ? tileMap.TileBehaviorSharper(num6, num8) : tileMap.Refs(num6, num8));
						int srcX = (num9 & 0xF) * 8;
						int srcY = ((num9 & 0xF0) >> 4) * 8;
						bool flag = ((num6 < 4 || num6 >= 18) ? true : false);
						bool flag2 = flag;
						if (!flag2)
						{
							bool flag3 = ((num8 < 4 || num8 >= 28) ? true : false);
							flag2 = flag3;
						}
						Palette palette3 = (flag2 ? palette : palette2);
						Graphics.DrawTile(TileSheet.Background, srcX, srcY, 8, 8, num7, num3, palette3, DrawingFlags.None);
					}
					num8++;
					num7 += 8;
				}
			}
			num6++;
			num3 += 8;
		}
		if (IsUWMain(roomId))
		{
			DrawDoors(roomId, false, offsetX, offsetY);
		}
		Graphics.End();
	}

	private void DrawDoors(int roomId, bool above, int offsetX, int offsetY)
	{
		if (DrawHitDetection)
		{
			return;
		}
		Palette outerPalette = _roomAttrs[roomId].GetOuterPalette();
		int num = (above ? 128 : 0);
		UWRoomAttrs uWRoomAttrs = GetUWRoomAttrs(roomId);
		for (int i = 0; i < 4; i++)
		{
			Direction ordDirection = i.GetOrdDirection();
			DoorType door = uWRoomAttrs.GetDoor(i);
			bool state = GetDoorState(roomId, ordDirection);
			if (_tempShutterDoorDir != 0 && roomId == _tempShutterRoomId && door == DoorType.Shutter && ordDirection == _tempShutterDoorDir)
			{
				state = true;
			}
			if (door == DoorType.Shutter && _tempShutters && _tempShutterRoomId == roomId)
			{
				state = true;
			}
			int doorStateFace = GetDoorStateFace(door, state);
			Graphics.DrawImage(_doorsBmp, 32 * doorStateFace, _doorSrcYs[i] + num, 32, 32, _doorPos[i].X + offsetX, _doorPos[i].Y + offsetY, outerPalette, DrawingFlags.None);
		}
	}

	public bool HasItem(ItemSlot itemSlot)
	{
		return GetItem(itemSlot) > 0;
	}

	public int GetItem(ItemSlot itemSlot)
	{
		return GetProfile().Items[itemSlot];
	}

	public void SetItem(ItemSlot itemSlot, int value)
	{
		GetProfile().Items[itemSlot] = value;
	}

	private void PostRupeeChange(byte value, ItemSlot itemSlot)
	{
		PlayerProfile profile = GetProfile();
		int value2 = Math.Clamp(profile.Items[itemSlot] + value, 0, 255);
		switch (itemSlot)
		{
		case ItemSlot.RupeesToAdd:
			profile.Statistics.RupeesCollected += value;
			break;
		case ItemSlot.RupeesToSubtract:
			profile.Statistics.RupeesSpent += value;
			break;
		}
		profile.Items[itemSlot] = value2;
	}

	public void PostRupeeWin(byte value)
	{
		PostRupeeChange(value, ItemSlot.RupeesToAdd);
	}

	public void PostRupeeLoss(byte value)
	{
		PostRupeeChange(value, ItemSlot.RupeesToSubtract);
	}

	public void FillHearts(int heartValue)
	{
		PlayerProfile profile = GetProfile();
		int num = profile.Items[ItemSlot.HeartContainers] << 8;
		profile.Hearts += heartValue;
		if (profile.Hearts >= num)
		{
			profile.Hearts = num - 1;
		}
	}

	public void AddItem(ItemId itemId)
	{
		if (itemId >= ItemId.MAX)
		{
			return;
		}
		GlobalFunctions.PlayItemSound(Game, itemId);
		EquipValue equipValue = _itemToEquipment[(int)itemId];
		ItemSlot itemSlot = equipValue.Slot;
		byte b = equipValue.Value;
		if ((uint)(itemId - 34) <= 1u)
		{
			int heartValue = b << 8;
			FillHearts(heartValue);
			return;
		}
		if (itemSlot == ItemSlot.Bombs)
		{
			b += (byte)Profile.Items[ItemSlot.Bombs];
			if (b > Profile.Items[ItemSlot.MaxBombs])
			{
				b = (byte)Profile.Items[ItemSlot.MaxBombs];
			}
		}
		else if (((uint)(itemSlot - 22) <= 1u || itemSlot == ItemSlot.RupeesToAdd) ? true : false)
		{
			b += (byte)Profile.Items[itemSlot];
			if (b > byte.MaxValue)
			{
				b = byte.MaxValue;
			}
		}
		else
		{
			switch (itemId)
			{
			case ItemId.Compass:
				if (_infoBlock.LevelNumber < 9)
				{
					int num3 = 1 << _infoBlock.LevelNumber - 1;
					b = (byte)(Profile.Items[ItemSlot.Compass] | num3);
					itemSlot = ItemSlot.Compass;
				}
				break;
			case ItemId.Map:
				if (_infoBlock.LevelNumber < 9)
				{
					int num2 = 1 << _infoBlock.LevelNumber - 1;
					b = (byte)(Profile.Items[ItemSlot.Map] | num2);
					itemSlot = ItemSlot.Map;
				}
				break;
			case ItemId.TriforcePiece:
			{
				int num = 1 << _infoBlock.LevelNumber - 1;
				b = (byte)(Profile.Items[ItemSlot.TriforcePieces] | num);
				break;
			}
			}
		}
		Profile.Items[itemSlot] = b;
		if (itemSlot == ItemSlot.Ring)
		{
			Profile.SetPlayerColor();
			Graphics.UpdatePalettes();
		}
		if (itemSlot == ItemSlot.HeartContainers)
		{
			FillHearts(256);
		}
	}

	public void DecrementItem(ItemSlot itemSlot)
	{
		int item = GetItem(itemSlot);
		if (item != 0)
		{
			Profile.Items[itemSlot] = item - 1;
		}
	}

	public bool HasCurrentMap()
	{
		return HasCurrentLevelItem(ItemSlot.Map, ItemSlot.Map9);
	}

	public bool HasCurrentCompass()
	{
		return HasCurrentLevelItem(ItemSlot.Compass, ItemSlot.Compass9);
	}

	private bool HasCurrentLevelItem(ItemSlot itemSlot1To8, ItemSlot itemSlot9)
	{
		if (_infoBlock.LevelNumber == 0)
		{
			return false;
		}
		if (_infoBlock.LevelNumber < 9)
		{
			int num = Profile.Items[itemSlot1To8];
			int num2 = 1 << _infoBlock.LevelNumber - 1;
			return (num & num2) != 0;
		}
		return Profile.Items[itemSlot9] != 0;
	}

	private DoorType GetDoorType(Direction dir)
	{
		return GetDoorType(CurRoomId, dir);
	}

	public DoorType GetDoorType(int roomId, Direction dir)
	{
		int ordinal = dir.GetOrdinal();
		return GetUWRoomAttrs(roomId).GetDoor(ordinal);
	}

	private bool GetEffectiveDoorState(int roomId, Direction doorDir)
	{
		if (!GetDoorState(roomId, doorDir) && (GetDoorType(doorDir) != DoorType.Shutter || !_tempShutters || roomId != _tempShutterRoomId))
		{
			if (_tempShutterDoorDir == doorDir)
			{
				return roomId == _tempShutterRoomId;
			}
			return false;
		}
		return true;
	}

	private bool GetEffectiveDoorState(Direction doorDir)
	{
		return GetEffectiveDoorState(CurRoomId, doorDir);
	}

	public LevelInfoBlock GetLevelInfo()
	{
		return _infoBlock;
	}

	public bool IsOverworld()
	{
		return _infoBlock.LevelNumber == 0;
	}

	public bool DoesRoomSupportLadder()
	{
		return FindSparseFlag(Sparse.Ladder, CurRoomId);
	}

	private TileAction GetTileAction(int tileRef)
	{
		return TileAttr.GetAction(_tileAttrs[tileRef]);
	}

	public bool IsUWMain(int roomId)
	{
		if (!IsOverworld())
		{
			return _roomAttrs[roomId].GetUniqueRoomId() < 62;
		}
		return false;
	}

	public bool IsUWMain()
	{
		return IsUWMain(CurRoomId);
	}

	private bool IsUWCellar(int roomId)
	{
		if (!IsOverworld())
		{
			return _roomAttrs[roomId].GetUniqueRoomId() >= 62;
		}
		return false;
	}

	public bool IsUWCellar()
	{
		return IsUWCellar(CurRoomId);
	}

	private bool GotShortcut(int roomId)
	{
		return GetRoomFlags(roomId).ShortcutState;
	}

	private bool GotSecret()
	{
		return GetRoomFlags(CurRoomId).SecretState;
	}

	public ObjectSlot DebugSpawnItem(ItemId itemId)
	{
		if (TryFindEmptyMonsterSlot(out var slot))
		{
			_objects[(int)slot] = GlobalFunctions.MakeItem(Game, itemId, Game.Link.X, Game.Link.Y - 8, false);
			return slot;
		}
		return ObjectSlot.NoneFound;
	}

	public void DebugClearHistory()
	{
		Array.Clear(_levelKillCounts);
		Array.Clear(_roomHistory);
	}

	public ReadOnlySpan<byte> GetShortcutRooms()
	{
		ReadOnlySpan<byte> items = _sparseRoomAttrs.GetItems<byte>(Sparse.Shortcut);
		return items.Slice(2, 2 + items[0] - 2);
	}

	private void TakeShortcut()
	{
		GetRoomFlags(CurRoomId).ShortcutState = true;
	}

	public void TakeSecret()
	{
		GetRoomFlags(CurRoomId).SecretState = true;
	}

	public bool GotItem()
	{
		return GotItem(CurRoomId);
	}

	public bool GotItem(int roomId)
	{
		return GetRoomFlags(roomId).ItemState;
	}

	public void MarkItem()
	{
		GetRoomFlags(CurRoomId).ItemState = true;
	}

	private bool GetDoorState(int roomId, Direction door)
	{
		return GetRoomFlags(roomId).GetDoorState(door);
	}

	private void SetDoorState(int roomId, Direction door)
	{
		GetRoomFlags(roomId).SetDoorState(door);
	}

	public void LiftItem(ItemId itemId, short timer = 128)
	{
		if (IsPlaying())
		{
			if ((itemId == ItemId.Bomb || itemId == ItemId.MAX) ? true : false)
			{
				_state.Play.LiftItemTimer = 0;
				_state.Play.LiftItemId = ItemId.Bomb;
			}
			else
			{
				_state.Play.LiftItemTimer = (short)(Triforge.Zelda1.Game.Cheats.SpeedUp ? 1 : timer);
				_state.Play.LiftItemId = itemId;
				Game.Link.SetState(PlayerState.Paused);
			}
		}
	}

	public bool IsLiftingItem()
	{
		if (!IsPlaying())
		{
			return false;
		}
		return _state.Play.LiftItemId != ItemId.Bomb;
	}

	public void OpenShutters()
	{
		_tempShutters = true;
		_tempShutterRoomId = CurRoomId;
		Game.Sound.PlayEffect(SoundEffect.Door);
		for (int i = 0; i < 4; i++)
		{
			Direction ordDirection = i.GetOrdDirection();
			if (GetDoorType(ordDirection) == DoorType.Shutter)
			{
				UpdateDoorTileBehavior(i);
			}
		}
	}

	public void IncrementKilledObjectCount(bool allowBombDrop)
	{
		_worldKillCount++;
		if (_helpDropCounter < 10)
		{
			_helpDropCounter++;
			if (_helpDropCounter == 10 && allowBombDrop)
			{
				_helpDropValue++;
			}
		}
	}

	public void ResetKilledObjectCount()
	{
		_worldKillCount = 0;
		_helpDropCounter = 0;
		_helpDropValue = 0;
	}

	public void IncrementRoomKillCount()
	{
		_roomKillCount++;
	}

	public void SetBombItemDrop()
	{
		_helpDropCounter = 10;
		_helpDropValue = 10;
	}

	public void SetObservedPlayerPos(int x, int y)
	{
		_fakePlayerPos = new Point(x, y);
	}

	public void SetPersonWallY(int y)
	{
		_state.Play.PersonWallY = y;
	}

	public int GetFadeStep()
	{
		return _darkRoomFadeStep;
	}

	public void BeginFadeIn()
	{
		if (_darkRoomFadeStep > 0)
		{
			_brightenRoom = true;
		}
	}

	public void FadeIn()
	{
		if (_darkRoomFadeStep == 0)
		{
			_brightenRoom = false;
		}
		else if (GetObjectTimer(ObjectSlot.Buffer) == 0)
		{
			_darkRoomFadeStep--;
			for (int i = 0; i < 2; i++)
			{
				Graphics.SetPaletteIndexed((Palette)(i + 2), _infoBlock.DarkPalette(_darkRoomFadeStep, i));
			}
			Graphics.UpdatePalettes();
		}
	}

	private bool UseKey()
	{
		if (HasItem(ItemSlot.MagicKey))
		{
			return true;
		}
		if (GetItem(ItemSlot.Keys) == 0)
		{
			return false;
		}
		DecrementItem(ItemSlot.Keys);
		return true;
	}

	private bool IsRoomInHistory()
	{
		for (int i = 0; i < _roomHistory.Length; i++)
		{
			if (_roomHistory[i] == CurRoomId)
			{
				return true;
			}
		}
		return false;
	}

	private void AddRoomToHistory()
	{
		int i;
		for (i = 0; i < _roomHistory.Length && _roomHistory[i] != CurRoomId; i++)
		{
		}
		if (i == _roomHistory.Length)
		{
			_roomHistory[_nextRoomHistorySlot] = (byte)CurRoomId;
			_nextRoomHistorySlot++;
			if (_nextRoomHistorySlot >= _roomHistory.Length)
			{
				_nextRoomHistorySlot = 0;
			}
		}
	}

	private bool FindSparseFlag(Sparse attrId, int roomId)
	{
		return _sparseRoomAttrs.FindSparseAttr<SparsePos>(attrId, roomId).HasValue;
	}

	private SparsePos? FindSparsePos(Sparse attrId, int roomId)
	{
		return _sparseRoomAttrs.FindSparseAttr<SparsePos>(attrId, roomId);
	}

	private SparsePos2? FindSparsePos2(Sparse attrId, int roomId)
	{
		return _sparseRoomAttrs.FindSparseAttr<SparsePos2>(attrId, roomId);
	}

	private SparseRoomItem? FindSparseItem(Sparse attrId, int roomId)
	{
		return _sparseRoomAttrs.FindSparseAttr<SparseRoomItem>(attrId, roomId);
	}

	private ReadOnlySpan<ObjectAttr> GetObjectAttrs()
	{
		return _extraData.GetItems<ObjectAttr>(Extra.ObjAttrs);
	}

	public ObjectAttr GetObjectAttrs(ObjType type)
	{
		return GetObjectAttrs()[(int)type];
	}

	public int GetObjectMaxHP(ObjType type)
	{
		ReadOnlySpan<HPAttr> items = _extraData.GetItems<HPAttr>(Extra.HitPoints);
		int index = (int)type / 2;
		return items[index].GetHP((int)type);
	}

	public int GetPlayerDamage(ObjType type)
	{
		byte b = _extraData.GetItems<byte>(Extra.PlayerDamage)[(int)type];
		return ((b & 0xF) << 8) | (b & 0xF0);
	}

	public void LoadOverworldRoom(int x, int y)
	{
		LoadRoom(x + y * 16, _curTileMapIndex);
	}

	private void LoadRoom(int roomId, int tileMapIndex)
	{
		if (IsUWCellar(roomId))
		{
			LoadCellarContext();
		}
		else if (_prevRoomWasCellar)
		{
			LoadUnderworldContext();
		}
		CurRoomId = roomId;
		_curTileMapIndex = tileMapIndex;
		LoadMap(roomId, tileMapIndex);
		if (IsOverworld())
		{
			if (GotShortcut(roomId) && FindSparseFlag(Sparse.Shortcut, roomId))
			{
				ShowShortcutStairs(roomId, tileMapIndex);
			}
			if (!GotItem())
			{
				SparseRoomItem? sparseRoomItem = FindSparseItem(Sparse.Item, roomId);
				if (sparseRoomItem.HasValue)
				{
					ItemObjActor obj = new ItemObjActor(Game, sparseRoomItem.Value.AsItemId, true, sparseRoomItem.Value.x, sparseRoomItem.Value.y);
					SetOnlyObject(ObjectSlot.Item, obj);
				}
			}
		}
		else if (!GotItem())
		{
			Secret secret = GetUWRoomAttrs(roomId).GetSecret();
			if ((secret != Secret.LastBoss && secret != Secret.FoesItem) || 1 == 0)
			{
				AddUWRoomItem(roomId);
			}
		}
	}

	public void AddUWRoomItem()
	{
		AddUWRoomItem(CurRoomId);
	}

	private unsafe void AddUWRoomItem(int roomId)
	{
		UWRoomAttrs uWRoomAttrs = GetUWRoomAttrs(roomId);
		ItemId itemId = uWRoomAttrs.GetItemId();
		if (itemId != ItemId.MAX)
		{
			int itemPositionIndex = uWRoomAttrs.GetItemPositionIndex();
			Point roomItemPosition = GetRoomItemPosition(_infoBlock.ShortcutPosition[itemPositionIndex]);
			if (itemId == ItemId.TriforcePiece)
			{
				roomItemPosition.X = 120;
			}
			ItemObjActor obj = new ItemObjActor(Game, itemId, true, roomItemPosition.X, roomItemPosition.Y);
			SetOnlyObject(ObjectSlot.Item, obj);
			Secret secret = uWRoomAttrs.GetSecret();
			if ((secret == Secret.LastBoss || secret == Secret.FoesItem) ? true : false)
			{
				Game.Sound.PlayEffect(SoundEffect.RoomItem);
			}
		}
	}

	private void LoadCaveRoom(Cave uniqueRoomId)
	{
		_curTileMapIndex = 0;
		LoadLayout((int)uniqueRoomId, 0, TileScheme.Overworld);
	}

	private void LoadMap(int roomId, int tileMapIndex)
	{
		int num = _roomAttrs[roomId].GetUniqueRoomId();
		TileScheme tileScheme;
		if (IsOverworld())
		{
			tileScheme = TileScheme.Overworld;
		}
		else if (num >= 62)
		{
			tileScheme = TileScheme.UnderworldCellar;
			num -= 62;
		}
		else
		{
			tileScheme = TileScheme.UnderworldMain;
		}
		LoadLayout(num, tileMapIndex, tileScheme);
		if (tileScheme == TileScheme.UnderworldMain)
		{
			for (int i = 0; i < 4; i++)
			{
				UpdateDoorTileBehavior(roomId, tileMapIndex, i);
			}
		}
	}

	private void LoadOWMob(ref TileMap map, int row, int col, int mobIndex)
	{
		byte b = _primaryMobs[mobIndex];
		if (b == byte.MaxValue)
		{
			int num = mobIndex * 4;
			ListResource<byte> secondaryMobs = _secondaryMobs;
			map.Refs(row, col) = secondaryMobs[num];
			map.Refs(row, col + 1) = secondaryMobs[num + 2];
			map.Refs(row + 1, col) = secondaryMobs[num + 1];
			map.Refs(row + 1, col + 1) = secondaryMobs[num + 3];
		}
		else
		{
			map.Refs(row, col) = b;
			map.Refs(row, col + 1) = (byte)(b + 2);
			map.Refs(row + 1, col) = (byte)(b + 1);
			map.Refs(row + 1, col + 1) = (byte)(b + 3);
		}
	}

	private void LoadUWMob(ref TileMap map, int row, int col, int mobIndex)
	{
		byte b = _primaryMobs[mobIndex];
		if ((b < 112 || b > 242) ? true : false)
		{
			map.Refs(row, col) = b;
			map.Refs(row, col + 1) = b;
			map.Refs(row + 1, col) = b;
			map.Refs(row + 1, col + 1) = b;
		}
		else
		{
			map.Refs(row, col) = b;
			map.Refs(row, col + 1) = (byte)(b + 2);
			map.Refs(row + 1, col) = (byte)(b + 1);
			map.Refs(row + 1, col + 1) = (byte)(b + 3);
		}
	}

	private unsafe void LoadLayout(int uniqueRoomId, int tileMapIndex, TileScheme tileScheme)
	{
		_traceLog.CreateFunctionLog("LoadLayout");
		int num = (_colCount / 2 - 1) * _rowCount / 2;
		RoomCols roomCols = _roomCols[uniqueRoomId];
		TileMap map = _tileMaps[tileMapIndex];
		int num2 = _startRow + _rowCount;
		bool flag = ((tileScheme == TileScheme.Overworld || tileScheme == TileScheme.UnderworldCellar) ? true : false);
		bool flag2 = flag;
		_loadMobFunc = tileScheme switch
		{
			TileScheme.Overworld => LoadOWMob, 
			TileScheme.UnderworldMain => LoadUWMob, 
			TileScheme.UnderworldCellar => LoadOWMob, 
			_ => _loadMobFunc, 
		};
		OWRoomAttrs currentOWRoomAttrs = CurrentOWRoomAttrs;
		_ = CurrentOWRoomAttrs.Attrs;
		for (int i = 0; i < _colCount / 2; i++)
		{
			byte num3 = roomCols.ColumnDesc[i];
			byte index = (byte)((num3 & 0xF0) >> 4);
			byte b = (byte)(num3 & 0xFu);
			ReadOnlySpan<byte> item = _colTables.GetItem(index);
			int num4 = 0;
			int num5 = 0;
			for (num5 = 0; num5 <= num; num5++)
			{
				if ((item[num5] & 0x80u) != 0)
				{
					if (num4 == b)
					{
						break;
					}
					num4++;
				}
			}
			if (num5 > num)
			{
				throw new Exception();
			}
			int col = _startCol + i * 2;
			int num6 = _startRow;
			while (num6 < num2)
			{
				byte b2 = item[num5];
				byte b3 = (flag2 ? ((byte)(b2 & 0x3Fu)) : ((byte)(b2 & 7u)));
				_loadMobFunc(ref map, num6, col, b3);
				byte t = _tileAttrs[b3];
				TileAction tileAction = (currentOWRoomAttrs.IsInQuest(Profile.Quest) ? TileAttr.GetAction(t) : TileAction.None);
				TileActionDel tileActionDel = null;
				if (tileAction != 0)
				{
					tileActionDel = ActionFuncs[(int)tileAction];
					tileActionDel(num6, col, TileInteraction.Load);
				}
				num6 += 2;
				if (flag2)
				{
					if ((b2 & 0x40u) != 0 && num6 < num2)
					{
						_loadMobFunc(ref map, num6, col, b3);
						tileActionDel?.Invoke(num6, col, TileInteraction.Load);
						num6 += 2;
					}
				}
				else
				{
					int num7 = (b2 >> 4) & 7;
					for (int j = 0; j < num7; j++)
					{
						if (num6 >= num2)
						{
							break;
						}
						_loadMobFunc(ref map, num6, col, b3);
						tileActionDel?.Invoke(num6, col, TileInteraction.Load);
						num6 += 2;
					}
				}
				num5++;
			}
		}
		if (IsUWMain(CurRoomId) && CurrentUWRoomAttrs.HasBlock())
		{
			for (int k = _startCol; k < _startCol + _colCount; k += 2)
			{
				if (_tileMaps[_curTileMapIndex].Refs(10, k) == 176)
				{
					ActionFuncs[11](10, k, TileInteraction.Load);
					break;
				}
			}
		}
		for (int l = 0; l < 704; l++)
		{
			byte b4 = map.Refs(l);
			map.Behaviors(l) = _tileBehaviors[b4];
		}
		PatchTileBehaviors();
	}

	private void PatchTileBehaviors()
	{
		PatchTileBehavior(_ghostCount, _ghostCells, TileBehavior.Ghost0);
		PatchTileBehavior(_armosCount, _armosCells, TileBehavior.Armos0);
	}

	private void PatchTileBehavior(int count, Cell[] cells, TileBehavior baseBehavior)
	{
		for (int i = 0; i < count; i++)
		{
			byte row = cells[i].Row;
			byte col = cells[i].Col;
			byte b = (byte)((uint)(baseBehavior + 15) - (uint)i);
			_tileMaps[_curTileMapIndex].Behaviors(row, col) = b;
			_tileMaps[_curTileMapIndex].Behaviors(row, col + 1) = b;
			_tileMaps[_curTileMapIndex].Behaviors(row + 1, col) = b;
			_tileMaps[_curTileMapIndex].Behaviors(row + 1, col + 1) = b;
		}
	}

	private void UpdateDoorTileBehavior(int doorOrd)
	{
		UpdateDoorTileBehavior(CurRoomId, _curTileMapIndex, doorOrd);
	}

	private void UpdateDoorTileBehavior(int roomId, int tileMapIndex, int doorOrd)
	{
		TileMap tileMap = _tileMaps[tileMapIndex];
		Direction ordDirection = doorOrd.GetOrdDirection();
		Cell cell = _doorCorners[doorOrd];
		DoorType doorType = GetDoorType(roomId, ordDirection);
		byte b = (byte)(GetEffectiveDoorState(roomId, ordDirection) ? _doorBehaviors[(int)doorType].Open : _doorBehaviors[(int)doorType].Closed);
		tileMap.Behaviors(cell.Row, cell.Col) = b;
		tileMap.Behaviors(cell.Row, cell.Col + 1) = b;
		tileMap.Behaviors(cell.Row + 1, cell.Col) = b;
		tileMap.Behaviors(cell.Row + 1, cell.Col + 1) = b;
		if (b == 4)
		{
			cell = _behindDoorCorners[doorOrd];
			tileMap.Behaviors(cell.Row, cell.Col) = b;
			tileMap.Behaviors(cell.Row, cell.Col + 1) = b;
			tileMap.Behaviors(cell.Row + 1, cell.Col) = b;
			tileMap.Behaviors(cell.Row + 1, cell.Col + 1) = b;
		}
	}

	private void GotoPlay(RoomType roomType = RoomType.Regular)
	{
		_curMode = roomType switch
		{
			RoomType.Regular => GameMode.Play, 
			RoomType.Cave => GameMode.PlayCave, 
			RoomType.Cellar => GameMode.PlayCellar, 
			_ => throw new ArgumentOutOfRangeException("roomType", roomType, "Unknown room type."), 
		};
		_curColorSeqNum = 0;
		_tempShutters = false;
		RoomObjCount = 0;
		RoomObj = null;
		_roomKillCount = 0;
		_roomAllDead = false;
		_madeRoomItem = false;
		EnablePersonFireballs = false;
		_ghostCount = 0;
		_armosCount = 0;
		ActiveShots = 0;
		_state.Play.Substate = PlayState.Substates.Active;
		_state.Play.AnimatingRoomColors = false;
		_state.Play.AllowWalkOnWater = false;
		_state.Play.UncoveredRecorderSecret = false;
		_state.Play.RoomType = roomType;
		_state.Play.LiftItemTimer = 0;
		_state.Play.LiftItemId = ItemId.Bomb;
		_state.Play.PersonWallY = 0;
		if (IsOverworld() && FindSparseFlag(Sparse.Dock, CurRoomId))
		{
			ObjectSlot slot = FindEmptyMonsterSlot();
			DockActor obj = new DockActor(Game, 0, 0);
			SetObject(slot, obj);
		}
		SetLevelFgPalette();
		Graphics.UpdatePalettes();
		PlayAmbientSounds();
		ClearRoomItemData();
		GlobalFunctions.ClearRoomMonsterData();
		InitObjectTimers();
		InitStunTimers();
		InitPlaceholderTypes();
		MakeObjects(Game.Link.Facing);
		MakeWhirlwind();
		AddRoomToHistory();
		MoveRoomItem();
		GetCurrentRoomFlags().VisitState = true;
	}

	private void Pause()
	{
		_pause = PauseState.Paused;
		Game.Sound.Pause();
	}

	private void Unpause()
	{
		_pause = PauseState.Unpaused;
		Game.Sound.Unpause();
	}

	private void UpdatePlay()
	{
		if (_state.Play.Substate != 0)
		{
			return;
		}
		if (_brightenRoom)
		{
			FadeIn();
			DecrementObjectTimers();
			DecrementStunTimers();
			return;
		}
		if (Game.Input.AreBothButtonsDown(GameButton.Select, GameButton.Start))
		{
			GotoContinueQuestion();
			return;
		}
		if (_submenu != 0)
		{
			UpdateSubmenu();
			return;
		}
		if (_pause == PauseState.Unpaused)
		{
			if (IsButtonPressing(GameButton.ItemAfter))
			{
				Menu.SelectNextItem();
			}
			if (IsButtonPressing(GameButton.ItemBefore))
			{
				Menu.SelectPreviousItem();
			}
			if (IsButtonPressing(GameButton.Select))
			{
				Pause();
				return;
			}
			if (IsButtonPressing(GameButton.Start))
			{
				_submenu = SubmenuState.StartOpening;
				return;
			}
		}
		else if (_pause == PauseState.Paused)
		{
			if (IsButtonPressing(GameButton.Select))
			{
				Unpause();
			}
			return;
		}
		DecrementObjectTimers();
		DecrementStunTimers();
		if (_objectTimers[23] != 0)
		{
			return;
		}
		if (_pause == PauseState.FillingHearts)
		{
			FillHeartsStep();
			return;
		}
		if (_state.Play.AnimatingRoomColors)
		{
			UpdateRoomColors();
		}
		if (IsUWMain(CurRoomId))
		{
			CheckBombables();
		}
		UpdateRupees();
		UpdateLiftItem();
		CurObjSlot = 24;
		Game.Link.DecInvincibleTimer();
		Game.Link.Update();
		if (!IsPlaying())
		{
			return;
		}
		UpdateObservedPlayerPos();
		for (CurObjSlot = 25; CurObjSlot >= 0; CurObjSlot--)
		{
			Actor actor = _objects[CurObjSlot];
			if (actor != null && !actor.IsDeleted)
			{
				if (actor.DecoratedUpdate())
				{
					HandleNormalObjectDeath();
				}
			}
			else if (_placeholderTypes[CurObjSlot] != 0)
			{
				PutEdgeObject();
			}
		}
		DeleteDeadObjects();
		CheckSecrets();
		CheckShutters();
		UpdateDoors2();
		UpdateStatues();
		MoveRoomItem();
		CheckPowerTriforceFanfare();
		AdjustInventory();
		WarnLowHPIfNeeded();
	}

	private void UpdateSubmenu()
	{
		switch (_submenu)
		{
		case SubmenuState.StartOpening:
			Menu.Enable();
			_submenu++;
			_statusBar.EnableFeatures(StatusBarFeatures.Equipment, false);
			if (Triforge.Zelda1.Game.Cheats.SpeedUp)
			{
				_submenu = SubmenuState.EndOpening;
				_submenuOffsetY = 174;
			}
			break;
		case SubmenuState.EndOpening:
			_submenuOffsetY += 3;
			if (_submenuOffsetY >= 174)
			{
				_submenuOffsetY = 174;
				Menu.Activate();
				_submenu++;
			}
			break;
		case SubmenuState.IdleOpen:
			if (IsButtonPressing(GameButton.Start))
			{
				Menu.Deactivate();
				_submenu++;
				if (Triforge.Zelda1.Game.Cheats.SpeedUp)
				{
					_submenu = SubmenuState.StartClose;
					_submenuOffsetY = 0;
				}
			}
			break;
		case SubmenuState.StartClose:
			_submenuOffsetY -= 3;
			if (_submenuOffsetY <= 0)
			{
				Menu.Disable();
				_submenu = SubmenuState.IdleClosed;
				_statusBar.EnableFeatures(StatusBarFeatures.Equipment, true);
				_submenuOffsetY = 0;
			}
			break;
		default:
			_submenu++;
			break;
		}
		if (_submenu != 0)
		{
			Menu.Update();
		}
	}

	private void CheckShutters()
	{
		if (!_triggerShutters)
		{
			return;
		}
		_triggerShutters = false;
		Direction direction = Direction.None;
		for (int i = 0; i < 4; i++)
		{
			Direction ordDirection = i.GetOrdDirection();
			if (GetDoorType(ordDirection) == DoorType.Shutter && !GetEffectiveDoorState(ordDirection))
			{
				direction |= ordDirection;
			}
		}
		if (direction != 0 && _triggeredDoorCmd == 0)
		{
			_triggeredDoorCmd = 6;
			_triggeredDoorDir |= (Direction)16;
		}
	}

	private void UpdateDoors2()
	{
		if (GetMode() == GameMode.EndLevel || _objectTimers[25] != 0 || _triggeredDoorCmd == 0)
		{
			return;
		}
		if ((_triggeredDoorCmd & 1) == 0)
		{
			_triggeredDoorCmd++;
			_objectTimers[25] = 8;
			return;
		}
		if ((_triggeredDoorDir & (Direction)16) != 0)
		{
			OpenShutters();
		}
		int num = 1;
		int num2 = 0;
		while (num2 < 4)
		{
			if (((uint)_triggeredDoorDir & (uint)num) != 0)
			{
				Direction direction = (Direction)num;
				DoorType doorType = GetDoorType(direction);
				bool flag = (uint)(doorType - 4) <= 2u;
				if (flag && !GetDoorState(CurRoomId, direction))
				{
					Direction oppositeDirection = direction.GetOppositeDirection();
					int nextRoomId = GetNextRoomId(CurRoomId, direction);
					SetDoorState(CurRoomId, direction);
					SetDoorState(nextRoomId, oppositeDirection);
					if (doorType != DoorType.Bombable)
					{
						Game.Sound.PlayEffect(SoundEffect.Door);
					}
					UpdateDoorTileBehavior(num2);
				}
			}
			num2++;
			num <<= 1;
		}
		_triggeredDoorCmd = 0;
		_triggeredDoorDir = Direction.None;
	}

	private byte GetNextTeleportingRoomIndex()
	{
		Direction facing = Game.Link.Facing;
		bool flag = ((facing == Direction.Right || facing == Direction.Up) ? true : false);
		bool flag2 = flag;
		int item = GetItem(ItemSlot.TriforcePieces);
		byte b = _teleportingRoomIndex;
		int num = 1 << (int)_teleportingRoomIndex;
		if (item == 0)
		{
			return 0;
		}
		do
		{
			if (flag2)
			{
				b = (byte)((uint)(b + 1) & 7u);
				num <<= 1;
				if (num >= 256)
				{
					num = 1;
				}
			}
			else
			{
				b = (byte)((uint)(b - 1) & 7u);
				num >>= 1;
				if (num == 0)
				{
					num = 128;
				}
			}
		}
		while ((item & num) == 0);
		return b;
	}

	private void UpdateRoomColors()
	{
		if (_state.Play.Timer == 0)
		{
			_state.Play.AnimatingRoomColors = false;
			SparsePos? sparsePos = FindSparsePos(Sparse.Recorder, CurRoomId);
			if (sparsePos.HasValue)
			{
				GetRoomCoord(sparsePos.Value.pos, out var row, out var col);
				SetMob(row * 2, col * 2, BlockObjType.MobStairs);
				Game.Sound.PlayEffect(SoundEffect.Secret);
			}
			return;
		}
		if (_state.Play.Timer % 8 == 0)
		{
			ReadOnlySpan<byte> readOnlySpan = _extraData.ReadLengthPrefixedItem(0);
			if (_curColorSeqNum < readOnlySpan.Length - 1)
			{
				if (_curColorSeqNum == readOnlySpan.Length - 2)
				{
					_state.Play.AllowWalkOnWater = true;
				}
				int sysColor = readOnlySpan[_curColorSeqNum];
				_curColorSeqNum++;
				Graphics.SetColorIndexed((Palette)3, 3, sysColor);
				Graphics.UpdatePalettes();
			}
		}
		_state.Play.Timer--;
	}

	private void CheckBombables()
	{
		UWRoomAttrs currentUWRoomAttrs = CurrentUWRoomAttrs;
		for (ObjectSlot objectSlot = ObjectSlot.Bomb; objectSlot < ObjectSlot.Fire; objectSlot++)
		{
			BombActor @object = GetObject<BombActor>(objectSlot);
			if (@object == null || @object.BombState != BombState.Fading)
			{
				continue;
			}
			int num = @object.X + 8;
			int num2 = @object.Y + 8;
			for (int i = 0; i < 4; i++)
			{
				if (currentUWRoomAttrs.GetDoor(i) != DoorType.Bombable)
				{
					continue;
				}
				Direction ordDirection = i.GetOrdDirection();
				if (!GetDoorState(CurRoomId, ordDirection))
				{
					Point point = _doorMiddles[i];
					if (Math.Abs(num - point.X) < 32 && Math.Abs(num2 - point.Y) < 32)
					{
						_triggeredDoorCmd = 6;
						_triggeredDoorDir = ordDirection;
						GetProfile().Statistics.UWWallsBombed++;
						break;
					}
				}
			}
		}
	}

	public bool HasLivingObjects()
	{
		return !_roomAllDead;
	}

	private bool CalcHasLivingObjects()
	{
		foreach (Actor monster in GetMonsters<Actor>())
		{
			if (monster.CountsAsLiving)
			{
				return true;
			}
		}
		return false;
	}

	private void CheckSecrets()
	{
		if (IsOverworld())
		{
			return;
		}
		if (!_roomAllDead && !CalcHasLivingObjects())
		{
			Game.Link.ClearParalized();
			_roomAllDead = true;
		}
		switch (CurrentUWRoomAttrs.GetSecret())
		{
		default:
			return;
		case Secret.Ringleader:
			if (GetObject(ObjectSlot.Monster1) == null || GetObject(ObjectSlot.Monster1) is PersonActor)
			{
				KillAllObjects();
			}
			return;
		case Secret.LastBoss:
			if (GetItem(ItemSlot.PowerTriforce) != 0)
			{
				_triggerShutters = true;
			}
			return;
		case Secret.FoesItem:
			if (_roomAllDead && !_madeRoomItem && !GotItem())
			{
				_madeRoomItem = true;
				AddUWRoomItem(CurRoomId);
			}
			break;
		case Secret.FoesDoor:
			break;
		case Secret.BlockDoor:
		case Secret.BlockStairs:
		case Secret.MoneyOrLife:
			return;
		}
		if (_roomAllDead)
		{
			_triggerShutters = true;
		}
	}

	private void AddUWRoomStairs()
	{
		SetMobXY(208, 96, BlockObjType.MobUWStairs);
	}

	public void KillAllObjects()
	{
		foreach (Actor monster in GetMonsters<Actor>())
		{
			if (monster.ObjType < ObjType.FlyingRock && monster.Decoration == 0)
			{
				monster.Decoration = 16;
			}
		}
	}

	private void MoveRoomItem()
	{
		Actor @object = GetObject(ObjectSlot.Monster1);
		if (@object != null && @object.CanHoldRoomItem)
		{
			Actor object2 = GetObject(ObjectSlot.Item);
			if (object2 != null)
			{
				object2.X = @object.X;
				object2.Y = @object.Y;
			}
		}
	}

	private void UpdateStatues()
	{
		if (IsOverworld())
		{
			return;
		}
		int num = -1;
		if (EnablePersonFireballs)
		{
			num = 2;
		}
		else
		{
			ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 36, 35 });
			int uniqueRoomId = CurrentUWRoomAttrs.GetUniqueRoomId();
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				if (readOnlySpan[i] == uniqueRoomId)
				{
					num = i;
					break;
				}
			}
		}
		if (num >= 0)
		{
			Statues.Update(Game, num);
		}
	}

	private void OnLeavePlay()
	{
		if (_lastMode == GameMode.Play)
		{
			SaveObjectCount();
		}
	}

	private void ClearLevelData()
	{
		_curColorSeqNum = 0;
		_darkRoomFadeStep = 0;
		_curMazeStep = 0;
		_tempShutterRoomId = 0;
		_tempShutterDoorDir = Direction.None;
		_tempShutterRoomId = 0;
		_tempShutters = false;
		WhirlwindTeleporting = 0;
		ActiveShots = 0;
		_roomKillCount = 0;
		_roomAllDead = false;
		_madeRoomItem = false;
		EnablePersonFireballs = false;
	}

	private static bool IsRecurringFoe(ObjType type)
	{
		if (type < ObjType.OneDodongo || type >= ObjType.Trap || (uint)(type - 58) <= 1u)
		{
			return true;
		}
		return false;
	}

	private void SaveObjectCount()
	{
		RoomFlags currentRoomFlags = GetCurrentRoomFlags();
		if (IsOverworld())
		{
			int objectCount = currentRoomFlags.ObjectCount;
			int num;
			if (_roomKillCount >= RoomObjCount)
			{
				num = 7;
			}
			else
			{
				num = (_roomKillCount & 7) + objectCount;
				if (num > 7)
				{
					num = 7;
				}
			}
			currentRoomFlags.ObjectCount = num;
		}
		else if (RoomObjCount != 0 && (_roomKillCount == 0 || (RoomObj != null && RoomObj.IsReoccuring)) && _roomKillCount < RoomObjCount)
		{
			_levelKillCounts[CurRoomId] += _roomKillCount;
			int num2 = ((_levelKillCounts[CurRoomId] < 3) ? _levelKillCounts[CurRoomId] : 2);
			currentRoomFlags.ObjectCount = (byte)num2;
		}
		else
		{
			_levelKillCounts[CurRoomId] = 15;
			currentRoomFlags.ObjectCount = 3;
		}
	}

	private void CalcObjCountToMake(ref ObjType type, ref int count)
	{
		RoomFlags currentRoomFlags = GetCurrentRoomFlags();
		if (IsOverworld())
		{
			if (!IsRoomInHistory() && currentRoomFlags.ObjectCount == 7)
			{
				currentRoomFlags.ObjectCount = 0;
			}
			else if (currentRoomFlags.ObjectCount == 7)
			{
				type = ObjType.None;
				count = 0;
			}
			else if (currentRoomFlags.ObjectCount != 0)
			{
				int objectCount = currentRoomFlags.ObjectCount;
				if (count < objectCount)
				{
					type = ObjType.None;
					count = 0;
				}
				else
				{
					count -= objectCount;
				}
			}
		}
		else if (IsRoomInHistory() || currentRoomFlags.ObjectCount != 3)
		{
			if (count < _levelKillCounts[CurRoomId])
			{
				type = ObjType.None;
				count = 0;
			}
			else
			{
				count -= _levelKillCounts[CurRoomId];
			}
		}
		else if (IsRecurringFoe(type))
		{
			currentRoomFlags.ObjectCount = 0;
			_levelKillCounts[CurRoomId] = 0;
		}
		else
		{
			type = ObjType.None;
			count = 0;
		}
	}

	private void UpdateObservedPlayerPos()
	{
		if (!_giveFakePlayerPos)
		{
			_fakePlayerPos.X = Game.Link.X;
			_fakePlayerPos.Y = Game.Link.Y;
		}
		ref int reference = ref _stunTimers[12];
		if (reference == 0)
		{
			reference = Dice.Now.Next(0, 8);
			_giveFakePlayerPos = !_giveFakePlayerPos;
			if (_giveFakePlayerPos && _fakePlayerPos.X == Game.Link.X)
			{
				_fakePlayerPos.X ^= 255;
				_fakePlayerPos.Y ^= 255;
			}
		}
	}

	private void UpdateRupees()
	{
		if (((uint)Game.FrameCounter & (true ? 1u : 0u)) != 0)
		{
			return;
		}
		int num = Profile.Items[ItemSlot.RupeesToAdd];
		int num2 = Profile.Items[ItemSlot.RupeesToSubtract];
		if (num > 0 && num2 == 0)
		{
			if (Profile.Items[ItemSlot.Rupees] < 255)
			{
				Profile.Items[ItemSlot.Rupees]++;
			}
			else
			{
				Profile.Items[ItemSlot.RupeesToAdd] = 0;
			}
			Game.Sound.PlayEffect(SoundEffect.Character);
		}
		else if (num == 0 && num2 > 0)
		{
			if (Profile.Items[ItemSlot.Rupees] > 0)
			{
				Profile.Items[ItemSlot.Rupees]--;
			}
			else
			{
				Profile.Items[ItemSlot.RupeesToSubtract] = 0;
			}
			Game.Sound.PlayEffect(SoundEffect.Character);
		}
		if (Profile.Items[ItemSlot.RupeesToAdd] > 0)
		{
			Profile.Items[ItemSlot.RupeesToAdd]--;
		}
		if (Profile.Items[ItemSlot.RupeesToSubtract] > 0)
		{
			Profile.Items[ItemSlot.RupeesToSubtract]--;
		}
	}

	private void UpdateLiftItem()
	{
		if (_state.Play.LiftItemId != 0)
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.Play.LiftItemTimer, "_state.Play.LiftItemTimer");
			_state.Play.LiftItemTimer--;
			if (_state.Play.LiftItemTimer == 0)
			{
				_state.Play.LiftItemId = ItemId.Bomb;
				Game.Link.SetState(PlayerState.Idle);
			}
			else
			{
				Game.Link.SetState(PlayerState.Paused);
			}
		}
	}

	private void DrawPlay()
	{
		if (_submenu != 0)
		{
			DrawSubmenu();
			return;
		}
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			ClearScreen();
			DrawRoom();
		}
		DrawObjects(out Actor objOverPlayer);
		if (IsLiftingItem())
		{
			DrawLinkLiftingItem(_state.Play.LiftItemId);
		}
		else
		{
			Game.Link.Draw();
		}
		objOverPlayer?.DecoratedDraw();
		if (IsUWMain(CurRoomId))
		{
			DrawDoors(CurRoomId, true, 0, 0);
		}
	}

	private void DrawSubmenu()
	{
		using (Graphics.SetClip(0, 64 + _submenuOffsetY, 256, 176 - _submenuOffsetY))
		{
			ClearScreen();
			DrawSides(CurRoomId, _curTileMapIndex, 0, _submenuOffsetY);
			DrawMap(CurRoomId, _curTileMapIndex, 0, _submenuOffsetY);
		}
		if (IsUWMain(CurRoomId))
		{
			DrawDoors(CurRoomId, true, 0, _submenuOffsetY);
		}
		Menu.Draw(_submenuOffsetY);
	}

	private void DrawObjects(out Actor? objOverPlayer)
	{
		objOverPlayer = null;
		for (ObjectSlot objectSlot = ObjectSlot.Monster1; objectSlot < ObjectSlot.MaxObjects; objectSlot++)
		{
			CurObjectSlot = objectSlot;
			Actor actor = _objects[(int)objectSlot];
			if (actor != null && !actor.IsDeleted)
			{
				if (!actor.Flags.HasFlag(ActorFlags.DrawAbovePlayer) || objOverPlayer != null)
				{
					actor.DecoratedDraw();
				}
				else
				{
					objOverPlayer = actor;
				}
			}
		}
	}

	private void DrawZeldaLiftingTriforce(int x, int y)
	{
		Graphics.GetSpriteImage(TileSheet.Boss, AnimationId.LinkWalk_LittleShield_Down).Draw(TileSheet.Boss, x, y, Palette.Player);
		GlobalFunctions.DrawItem(Game, ItemId.TriforcePiece, x, y - 16, 0);
	}

	private void DrawLinkLiftingItem(ItemId itemId)
	{
		AnimationId id = ((itemId == ItemId.TriforcePiece) ? AnimationId.LinkLiftHeavy : AnimationId.LinkLiftLight);
		Graphics.GetSpriteImage(TileSheet.PlayerAndItems, id).Draw(TileSheet.PlayerAndItems, Game.Link.X, Game.Link.Y, Palette.Player);
		GlobalFunctions.DrawItem(Game, itemId, Game.Link.X, Game.Link.Y - 16, 0);
	}

	private void MakeObjects(Direction entryDir)
	{
		if (IsUWCellar(CurRoomId))
		{
			MakeCellarObjects();
			return;
		}
		if (_state.Play.RoomType == RoomType.Cave)
		{
			MakeCaveObjects();
			return;
		}
		RoomAttrs roomAttrs = _roomAttrs[CurRoomId];
		ObjectSlot objectSlot = ObjectSlot.Monster1;
		ObjType type = (ObjType)roomAttrs.MonsterListId;
		bool flag = false;
		bool flag2;
		switch (type)
		{
		case ObjType.Grumble:
		case ObjType.Person1:
		case ObjType.Person2:
		case ObjType.Person3:
		case ObjType.Person4:
		case ObjType.Person5:
		case ObjType.Person6:
		case ObjType.Person7:
		case ObjType.Person8:
			flag2 = true;
			break;
		default:
			flag2 = false;
			break;
		}
		if (flag2)
		{
			MakeUnderworldPerson(type);
			return;
		}
		if (IsOverworld())
		{
			flag = CurrentOWRoomAttrs.MonstersEnter();
		}
		int count = roomAttrs.GetMonsterCount();
		if (type >= ObjType.OneDodongo && type < ObjType.Rock)
		{
			count = 1;
		}
		CalcObjCountToMake(ref type, ref count);
		RoomObjCount = count;
		if (type > ObjType.None && count > 0)
		{
			bool num = type >= ObjType.Rock;
			byte[] array = new byte[11];
			ReadOnlySpan<byte> readOnlySpan;
			if (num)
			{
				int index = (int)(type - 98);
				readOnlySpan = _objLists.GetItem(index);
			}
			else
			{
				Array.Fill(array, (byte)type, 0, count);
				readOnlySpan = array;
			}
			int ordinal = entryDir.GetOrdinal();
			ReadOnlySpan<byte> readOnlySpan2 = _extraData.ReadLengthPrefixedItem(1);
			int num2 = readOnlySpan2.Length / 4;
			int num3 = num2 * ordinal;
			ReadOnlySpan<byte> spots = readOnlySpan2.Slice(num3, readOnlySpan2.Length - num3);
			int x = 0;
			int y = 0;
			int num4 = 0;
			while (num4 < count)
			{
				if (GetObject(objectSlot) == null)
				{
					CurObjSlot = (int)objectSlot;
					ObjType objType = (ObjType)readOnlySpan[(int)objectSlot];
					if (flag && objType != ObjType.Zora && objType != ObjType.Armos && objType != ObjType.StandingFire && objType != ObjType.Whirlwind)
					{
						_placeholderTypes[(int)objectSlot] = (byte)objType;
					}
					else if (FindSpawnPos(objType, spots, num2, ref x, ref y))
					{
						Actor obj = Actor.FromType(objType, Game, x, y);
						SetOnlyObject(objectSlot, obj);
					}
				}
				num4++;
				objectSlot++;
			}
		}
		Actor @object = GetObject(ObjectSlot.Monster1);
		if (@object != null)
		{
			RoomObj = @object;
		}
		if (IsOverworld() && CurrentOWRoomAttrs.HasZora())
		{
			CurObjSlot = (int)objectSlot;
			Actor obj2 = Actor.FromType(ObjType.Zora, Game, 0, 0);
			SetObject(objectSlot, obj2);
		}
	}

	private void MakeCellarObjects()
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 32, 96, 144, 208 });
		for (int i = 0; i < 4; i++)
		{
			CurObjSlot = i;
			Actor obj = Actor.FromType(ObjType.BlueKeese, Game, readOnlySpan[i], 157);
			SetObject((ObjectSlot)i, obj);
		}
	}

	private void MakeCaveObjects()
	{
		int num = CurrentOWRoomAttrs.GetCaveId() - 16;
		CaveSpecList caveSpecList = _extraData.LoadVariableLengthData<CaveSpecListStruct, CaveSpecList>(4);
		if (num >= caveSpecList.Count)
		{
			throw new Exception($"Invalid caveIndex. {num} >= {caveSpecList.Count}");
		}
		CaveSpec spec = caveSpecList[num];
		ObjType type = (ObjType)(106 + num);
		MakePersonRoomObjects(type, spec);
	}

	private void MakeUnderworldPerson(ObjType type)
	{
		CaveSpec caveSpec = default(CaveSpec);
		caveSpec.ItemA = 63;
		caveSpec.ItemB = 63;
		caveSpec.ItemC = 63;
		CaveSpec spec = caveSpec;
		Secret secret = CurrentUWRoomAttrs.GetSecret();
		if (type == ObjType.Grumble)
		{
			spec.StringId = 18;
			spec.DwellerType = ObjType.FriendlyMoblin;
		}
		else if (secret == Secret.MoneyOrLife)
		{
			spec.StringId = 27;
			spec.DwellerType = ObjType.OldMan;
			spec.ItemA = 26;
			spec.PriceA = 1;
			spec.ItemC = 24;
			spec.PriceC = 50;
			spec.SetShowNegative();
			spec.SetShowItems();
			spec.SetSpecial();
			spec.SetPickUp();
		}
		else
		{
			LevelPersonStrings item = _extraData.GetItem<LevelPersonStrings>(Extra.LevelPersonStringIds);
			int index = _infoBlock.EffectiveLevelNumber - 1;
			int levelTableIndex = _levelGroups[index];
			int index2 = (int)(type - 75);
			StringId stringId = (StringId)item.GetStringIds(levelTableIndex)[index2];
			spec.DwellerType = ObjType.OldMan;
			spec.StringId = (byte)stringId;
			if (stringId == StringId.MoreBombs)
			{
				spec.ItemB = 24;
				spec.PriceB = 100;
				spec.SetShowNegative();
				spec.SetShowItems();
				spec.SetSpecial();
				spec.SetPickUp();
			}
		}
		MakePersonRoomObjects(type, spec);
	}

	private void MakePersonRoomObjects(ObjType type, CaveSpec spec)
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 72, 168 });
		if (spec.DwellerType != 0)
		{
			CurObjSlot = 0;
			Actor obj = GlobalFunctions.MakePerson(Game, type, spec, 120, 128);
			SetObject(ObjectSlot.Monster1, obj);
		}
		for (int i = 0; i < 2; i++)
		{
			CurObjSlot++;
			StandingFireActor obj2 = new StandingFireActor(Game, readOnlySpan[i], 128);
			SetObject((ObjectSlot)CurObjSlot, obj2);
		}
	}

	private void MakeWhirlwind()
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 141, 173, 141, 141, 173, 141, 173, 93 });
		if (WhirlwindTeleporting != 0)
		{
			int y = readOnlySpan[_teleportingRoomIndex];
			WhirlwindTeleporting = 2;
			WhirlwindActor whirlwindActor = new WhirlwindActor(Game, 0, y);
			SetObject(ObjectSlot.Monster9, whirlwindActor);
			Game.Link.SetState(PlayerState.Paused);
			Game.Link.X = whirlwindActor.X;
			Game.Link.Y = 248;
		}
	}

	private bool FindSpawnPos(ObjType type, ReadOnlySpan<byte> spots, int len, ref int x, ref int y)
	{
		ReadOnlySpan<ObjectAttr> objectAttrs = GetObjectAttrs();
		int x2 = Game.Link.X;
		int y2 = Game.Link.Y;
		bool flag = !objectAttrs[(int)type].GetWorldCollision();
		int i;
		for (i = 0; i < 9; i++)
		{
			GetRSpotCoord(spots[_spotIndex], ref x, ref y);
			_spotIndex = (_spotIndex + 1) % len;
			if ((x2 != x || y2 != y) && (flag || !CollidesWithTileStill(x, y)))
			{
				break;
			}
		}
		if (x == 0 && y == 0)
		{
			throw new Exception();
		}
		return i != 9;
	}

	private void PutEdgeObject()
	{
		ref int reference = ref _stunTimers[13];
		if (reference == 0)
		{
			reference = Dice.Now.Next(0, 4) + 2;
			int num = _edgeX;
			int num2 = _edgeY;
			TileBehavior tileBehavior;
			do
			{
				int num3 = num2;
				num2 = num3 + num switch
				{
					0 => 16, 
					240 => -16, 
					_ => 0, 
				};
				int num4 = num;
				num = num4 + num2 switch
				{
					64 => -16, 
					224 => 16, 
					_ => 0, 
				};
				int row = num2 / 8 - 8;
				int col = num / 8;
				tileBehavior = GetTileBehavior(row, col);
			}
			while ((tileBehavior == TileBehavior.Sand || CollidesTile(tileBehavior)) && (num2 != _edgeY || num != _edgeX));
			_edgeX = num;
			_edgeY = num2;
			if (Math.Abs(Game.Link.X - num) >= 34 || Math.Abs(Game.Link.Y - num2) >= 34)
			{
				Actor actor = Actor.FromType((ObjType)_placeholderTypes[CurObjSlot], Game, num, num2 - 3);
				SetOnlyObject(CurObjectSlot, actor);
				_placeholderTypes[CurObjSlot] = 0;
				actor.Decoration = 0;
			}
		}
	}

	private void HandleNormalObjectDeath()
	{
		Actor actor = _objects[CurObjSlot] ?? throw new Exception("Missing object");
		int x = actor.X;
		int y = actor.Y;
		_objects[CurObjSlot] = null;
		ObjType objType = actor.ObjType;
		if ((objType != ObjType.ChildGel && objType != ObjType.RedKeese && objType != ObjType.DeadDummy) || 1 == 0)
		{
			int num = _worldKillCycle + 1;
			if (num == 10)
			{
				num = 0;
			}
			_worldKillCycle = (byte)num;
			if (!(actor is ZoraActor))
			{
				_roomKillCount++;
			}
		}
		TryDroppingItem(actor, x, y);
	}

	private void TryDroppingItem(Actor origType, int x, int y)
	{
		bool flag = CurObjSlot == 0;
		if (flag)
		{
			bool flag2 = ((origType is StalfosActor || origType is GibdoActor) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return;
		}
		int itemDropClass = origType.Attributes.GetItemDropClass();
		if (itemDropClass == 0)
		{
			return;
		}
		itemDropClass--;
		ItemId itemId;
		if (_worldKillCount == 16)
		{
			itemId = ItemId.Fairy;
			_helpDropCounter = 0;
			_helpDropValue = 0;
		}
		else if (_helpDropCounter >= 10)
		{
			itemId = ((_helpDropValue == 0) ? ItemId.FiveRupees : ItemId.Bomb);
			_helpDropCounter = 0;
			_helpDropValue = 0;
		}
		else
		{
			ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 0, 10, 20, 30 });
			ReadOnlySpan<int> readOnlySpan2 = ((ReadOnlySpan<int>)new int[] { 80, 152, 104, 104 });
			ReadOnlySpan<int> readOnlySpan3 = ((ReadOnlySpan<int>)new int[] { 34, 24, 34, 24, 35, 24, 34, 34, 24, 24, 15, 24, 34, 24, 15, 34, 33, 24, 24, 24, 34, 0, 24, 33, 24, 34, 0, 24, 0, 34, 34, 34, 35, 24, 34, 35, 34, 34, 34, 24 });
			byte @byte = Dice.Now.GetByte();
			int num = readOnlySpan2[itemDropClass];
			if (@byte >= num)
			{
				return;
			}
			int index = readOnlySpan[itemDropClass] + _worldKillCycle;
			itemId = (ItemId)readOnlySpan3[index];
		}
		_objects[CurObjSlot] = GlobalFunctions.MakeItem(Game, itemId, x, y, false);
	}

	private void FillHeartsStep()
	{
		Game.Sound.PlayEffect(SoundEffect.Character);
		int maxHeartsValue = Profile.GetMaxHeartsValue();
		FillHearts(6);
		if (Profile.Hearts == maxHeartsValue)
		{
			_pause = PauseState.Unpaused;
			SwordBlocked = false;
		}
	}

	private void GotoScroll(Direction dir)
	{
		if (dir == Direction.None)
		{
			throw new ArgumentOutOfRangeException("dir");
		}
		_state.Scroll.CurRoomId = CurRoomId;
		_state.Scroll.ScrollDir = dir;
		_state.Scroll.Substate = ScrollState.Substates.Start;
		_curMode = GameMode.Scroll;
	}

	private void GotoScroll(Direction dir, int currentRoomId)
	{
		GotoScroll(dir);
		_state.Scroll.CurRoomId = currentRoomId;
	}

	private bool CalcMazeStayPut(Direction dir)
	{
		if (!IsOverworld())
		{
			return false;
		}
		SparseMaze? sparseMaze = _sparseRoomAttrs.FindSparseAttr<SparseMaze>(Sparse.Maze, CurRoomId);
		if (!sparseMaze.HasValue)
		{
			return false;
		}
		SparseMaze value = sparseMaze.Value;
		if (dir == value.ExitDirection)
		{
			_curMazeStep = 0;
			return false;
		}
		ReadOnlySpan<Direction> paths = value.Paths;
		if (dir != paths[_curMazeStep])
		{
			_curMazeStep = 0;
			return true;
		}
		_curMazeStep++;
		if (_curMazeStep != paths.Length)
		{
			return true;
		}
		_curMazeStep = 0;
		Game.Sound.PlayEffect(SoundEffect.Secret);
		return false;
	}

	private void UpdateScroll()
	{
		switch (_state.Scroll.Substate)
		{
		case ScrollState.Substates.Start:
			ScrollStart();
			return;
		case ScrollState.Substates.AnimatingColors:
			ScrollAnimatingColors();
			return;
		case ScrollState.Substates.FadeOut:
			ScrollFadeOut();
			return;
		case ScrollState.Substates.LoadRoom:
			ScrollLoadRoom();
			return;
		case ScrollState.Substates.Scroll:
			ScrollScroll();
			return;
		}
		throw new Exception($"Unknown ScrollState \"{_state.Scroll.Substate}\"");
		void ScrollAnimatingColors()
		{
			if (_curColorSeqNum == 0)
			{
				_state.Scroll.Substate = ScrollState.Substates.LoadRoom;
			}
			else if (((uint)Game.FrameCounter & 4u) != 0)
			{
				_curColorSeqNum--;
				int sysColor = _extraData.ReadLengthPrefixedItem(0)[_curColorSeqNum];
				Graphics.SetColorIndexed((Palette)3, 3, sysColor);
				Graphics.UpdatePalettes();
				if (_curColorSeqNum == 0)
				{
					_state.Scroll.Substate = ScrollState.Substates.LoadRoom;
				}
			}
		}
		void ScrollFadeOut()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.Scroll.Timer, "_state.Scroll.Timer");
			if (_state.Scroll.Timer > 0)
			{
				_state.Scroll.Timer--;
			}
			else
			{
				for (int i = 0; i < 2; i++)
				{
					Graphics.SetPaletteIndexed((Palette)(i + 2), _infoBlock.DarkPalette(_darkRoomFadeStep, i));
				}
				Graphics.UpdatePalettes();
				_darkRoomFadeStep++;
				if (_darkRoomFadeStep == 4)
				{
					_state.Scroll.Substate = ScrollState.Substates.Scroll;
					_state.Scroll.Timer = 32;
				}
				else
				{
					_state.Scroll.Timer = 9;
				}
			}
		}
		void ScrollLoadRoom()
		{
			if (_state.Scroll.ScrollDir == Direction.Down && !IsOverworld() && CurRoomId == _infoBlock.StartRoomId)
			{
				GotoLoadLevel(0);
			}
			else
			{
				_state.Scroll.OffsetX = 0;
				_state.Scroll.OffsetY = 0;
				_state.Scroll.SpeedX = 0;
				_state.Scroll.SpeedY = 0;
				_state.Scroll.OldMapToNewMapDistX = 0;
				_state.Scroll.OldMapToNewMapDistY = 0;
				switch (_state.Scroll.ScrollDir)
				{
				case Direction.Left:
					_state.Scroll.OffsetX = -256;
					_state.Scroll.SpeedX = 4;
					_state.Scroll.OldMapToNewMapDistX = 256;
					break;
				case Direction.Right:
					_state.Scroll.OffsetX = 256;
					_state.Scroll.SpeedX = -4;
					_state.Scroll.OldMapToNewMapDistX = -256;
					break;
				case Direction.Up:
					_state.Scroll.OffsetY = -176;
					_state.Scroll.SpeedY = 4;
					_state.Scroll.OldMapToNewMapDistY = 176;
					break;
				case Direction.Down:
					_state.Scroll.OffsetY = 176;
					_state.Scroll.SpeedY = -4;
					_state.Scroll.OldMapToNewMapDistY = -176;
					break;
				}
				_state.Scroll.OldRoomId = CurRoomId;
				int nextRoomId2 = _state.Scroll.NextRoomId;
				int tileMapIndex = (_curTileMapIndex + 1) % 2;
				_state.Scroll.OldTileMapIndex = _curTileMapIndex;
				_tempShutterRoomId = nextRoomId2;
				_tempShutterDoorDir = _state.Scroll.ScrollDir.GetOppositeDirection();
				LoadRoom(nextRoomId2, tileMapIndex);
				if (GetUWRoomAttrs(nextRoomId2).IsDark() && _darkRoomFadeStep == 0 && !Profile.PreventDarkRooms(Game))
				{
					_state.Scroll.Substate = ScrollState.Substates.FadeOut;
					_state.Scroll.Timer = (Triforge.Zelda1.Game.Cheats.SpeedUp ? 1 : 9);
				}
				else
				{
					_state.Scroll.Substate = ScrollState.Substates.Scroll;
					_state.Scroll.Timer = (Triforge.Zelda1.Game.Cheats.SpeedUp ? 1 : 32);
				}
			}
		}
		void ScrollScroll()
		{
			if (_state.Scroll.Timer > 0)
			{
				_state.Scroll.Timer--;
			}
			else if (_state.Scroll.OffsetX == 0 && _state.Scroll.OffsetY == 0)
			{
				GotoEnter(_state.Scroll.ScrollDir);
				if (IsOverworld() && _state.Scroll.NextRoomId == 15)
				{
					Game.Sound.PlayEffect(SoundEffect.Secret);
				}
			}
			else
			{
				_ = Triforge.Zelda1.Game.Cheats.SpeedUp;
				_state.Scroll.OffsetX += _state.Scroll.SpeedX;
				_state.Scroll.OffsetY += _state.Scroll.SpeedY;
				ReadOnlySpan<byte> playerLimits = Link.PlayerLimits;
				if (_state.Scroll.SpeedX != 0)
				{
					Game.Link.X = Math.Clamp(Game.Link.X + _state.Scroll.SpeedX, playerLimits[1], playerLimits[0]);
				}
				else
				{
					Game.Link.Y = Math.Clamp(Game.Link.Y + _state.Scroll.SpeedY, playerLimits[3], playerLimits[2]);
				}
				Game.Link.Animator.Advance();
			}
		}
		void ScrollStart()
		{
			GetWorldCoord(_state.Scroll.CurRoomId, out var row, out var col);
			Actor.MoveSimple(ref col, ref row, _state.Scroll.ScrollDir, 1);
			int nextRoomId = (CalcMazeStayPut(_state.Scroll.ScrollDir) ? _state.Scroll.CurRoomId : MakeRoomId(row, col));
			_state.Scroll.NextRoomId = nextRoomId;
			_state.Scroll.Substate = ScrollState.Substates.AnimatingColors;
		}
	}

	private void DrawScroll()
	{
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			ClearScreen();
			ScrollState.Substates substate = _state.Scroll.Substate;
			if ((substate == ScrollState.Substates.FadeOut || substate == ScrollState.Substates.Scroll) ? true : false)
			{
				int offsetX = _state.Scroll.OffsetX + _state.Scroll.OldMapToNewMapDistX;
				int offsetY = _state.Scroll.OffsetY + _state.Scroll.OldMapToNewMapDistY;
				int oldRoomId = _state.Scroll.OldRoomId;
				DrawSides(CurRoomId, _curTileMapIndex, _state.Scroll.OffsetX, _state.Scroll.OffsetY, oldRoomId);
				DrawSides(oldRoomId, _state.Scroll.OldTileMapIndex, offsetX, offsetY, CurRoomId);
				DrawMap(CurRoomId, _curTileMapIndex, _state.Scroll.OffsetX, _state.Scroll.OffsetY);
				DrawMap(oldRoomId, _state.Scroll.OldTileMapIndex, offsetX, offsetY);
				DimScrolled(_state.Scroll.OffsetX, _state.Scroll.OffsetY);
				DimScrolled(offsetX, offsetY);
			}
			else
			{
				DrawRoom();
			}
		}
		if (IsOverworld())
		{
			Game.Link.Draw();
		}
	}

	private void GotoLeave(Direction dir)
	{
		if (dir == Direction.None)
		{
			throw new ArgumentOutOfRangeException("dir");
		}
		_state.Leave.CurRoomId = CurRoomId;
		_state.Leave.ScrollDir = dir;
		_state.Leave.Timer = 2;
		_curMode = GameMode.Leave;
	}

	private void GotoLeave(Direction dir, int currentRoomId)
	{
		GotoLeave(dir);
		_state.Leave.CurRoomId = currentRoomId;
	}

	private void UpdateLeave()
	{
		ReadOnlySpan<byte> playerLimits = Link.PlayerLimits;
		int ordinal = Game.Link.Facing.GetOrdinal();
		if ((Game.Link.Facing.IsVertical() ? Game.Link.Y : Game.Link.X) != playerLimits[ordinal])
		{
			Game.Link.MoveLinear(_state.Leave.ScrollDir, 96);
			Game.Link.Animator.Advance();
		}
		else if (_state.Leave.Timer == 0)
		{
			Game.Link.Animator.AdvanceFrame();
			GotoScroll(_state.Leave.ScrollDir, _state.Leave.CurRoomId);
		}
		else
		{
			_state.Leave.Timer--;
		}
	}

	private void DrawLeave()
	{
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			DrawRoomNoObjects();
		}
	}

	private void GotoEnter(Direction dir)
	{
		_state.Enter.Substate = EnterState.Substates.Start;
		_state.Enter.ScrollDir = dir;
		_state.Enter.Timer = 0;
		_state.Enter.PlayerPriority = SpritePriority.AboveBg;
		_state.Enter.PlayerSpeed = 96;
		_state.Enter.GotoPlay = false;
		Unpause();
		_curMode = GameMode.Enter;
	}

	private void MovePlayer(Direction dir, int speed, ref int fraction)
	{
		fraction += speed;
		int speed2 = fraction >> 8;
		fraction &= 255;
		int x = Game.Link.X;
		int y = Game.Link.Y;
		Actor.MoveSimple(ref x, ref y, dir, speed2);
		Game.Link.X = x;
		Game.Link.Y = y;
	}

	private void UpdateEnter()
	{
		switch (_state.Enter.Substate)
		{
		case EnterState.Substates.Start:
			EnterStart();
			break;
		case EnterState.Substates.Wait:
			EnterWait();
			break;
		case EnterState.Substates.FadeIn:
			EnterFadeIn();
			break;
		case EnterState.Substates.Walk:
			EnterWalk();
			break;
		case EnterState.Substates.WalkCave:
			EnterWalkCave();
			break;
		default:
			throw new Exception($"Unknown EnterState \"{_state.Enter.Substate}\"");
		}
		if (_state.Enter.GotoPlay)
		{
			Direction tempShutterDoorDir = _tempShutterDoorDir;
			_tempShutterDoorDir = Direction.None;
			if (IsUWMain(CurRoomId) && tempShutterDoorDir != 0 && GetDoorType(CurRoomId, tempShutterDoorDir) == DoorType.Shutter)
			{
				Game.Sound.PlayEffect(SoundEffect.Door);
				int ordinal = tempShutterDoorDir.GetOrdinal();
				UpdateDoorTileBehavior(ordinal);
			}
			_statusBar.EnableFeatures(StatusBarFeatures.All, true);
			if (IsOverworld() && FromUnderground != 0)
			{
				Game.Sound.PlaySong(_infoBlock.SongId, SongStream.MainSong, true);
			}
			GotoPlay();
		}
		else
		{
			Game.Link.Animator.Advance();
		}
		void EnterFadeIn()
		{
			if (_darkRoomFadeStep == 0)
			{
				_state.Enter.Substate = EnterState.Substates.Walk;
			}
			else
			{
				ArgumentOutOfRangeException.ThrowIfNegative(_state.Enter.Timer, "_state.Enter.Timer");
				if (_state.Enter.Timer > 0)
				{
					_state.Enter.Timer--;
				}
				else
				{
					_darkRoomFadeStep--;
					_state.Enter.Timer = 9;
					for (int i = 0; i < 2; i++)
					{
						Graphics.SetPaletteIndexed((Palette)(i + 2), _infoBlock.DarkPalette(_darkRoomFadeStep, i));
					}
					Graphics.UpdatePalettes();
				}
			}
		}
		void EnterStart()
		{
			_triggeredDoorCmd = 0;
			_triggeredDoorDir = Direction.None;
			if (IsOverworld())
			{
				if (GetTileBehaviorXY(Game.Link.X, Game.Link.Y + 3) == TileBehavior.Cave)
				{
					Game.Link.Y += 16;
					Game.Link.Facing = Direction.Down;
					_state.Enter.PlayerFraction = 0;
					_state.Enter.PlayerSpeed = 64;
					_state.Enter.PlayerPriority = SpritePriority.BelowBg;
					_state.Enter.ScrollDir = Direction.Up;
					_state.Enter.TargetX = Game.Link.X;
					_state.Enter.TargetY = Game.Link.Y - ((!Triforge.Zelda1.Game.Cheats.SpeedUp) ? 16 : 0);
					_state.Enter.Substate = EnterState.Substates.WalkCave;
					Game.Sound.StopAll();
					Game.Sound.PlayEffect(SoundEffect.Stairs);
				}
				else
				{
					_state.Enter.Substate = EnterState.Substates.Wait;
					_state.Enter.Timer = 2;
				}
			}
			else if (_state.Enter.ScrollDir != 0)
			{
				UWRoomAttrs currentUWRoomAttrs = CurrentUWRoomAttrs;
				int ordinal2 = _state.Enter.ScrollDir.GetOppositeDirection().GetOrdinal();
				DoorType door = currentUWRoomAttrs.GetDoor(ordinal2);
				bool flag = ((door == DoorType.Bombable || door == DoorType.Shutter) ? true : false);
				int speed = (flag ? 32 : 16);
				_state.Enter.TargetX = Game.Link.X;
				_state.Enter.TargetY = Game.Link.Y;
				Actor.MoveSimple(ref _state.Enter.TargetX, ref _state.Enter.TargetY, _state.Enter.ScrollDir, speed);
				if (!currentUWRoomAttrs.IsDark() && _darkRoomFadeStep > 0)
				{
					_state.Enter.Substate = EnterState.Substates.FadeIn;
					_state.Enter.Timer = 9;
				}
				else
				{
					_state.Enter.Substate = EnterState.Substates.Walk;
				}
				Game.Link.Facing = _state.Enter.ScrollDir;
			}
			else
			{
				_state.Enter.Substate = EnterState.Substates.Wait;
				_state.Enter.Timer = 2;
			}
			DoorwayDir = (IsUWMain(CurRoomId) ? _state.Enter.ScrollDir : Direction.None);
		}
		void EnterWait()
		{
			_state.Enter.Timer--;
			if (_state.Enter.Timer == 0)
			{
				_state.Enter.GotoPlay = true;
			}
		}
		void EnterWalk()
		{
			if (_state.Enter.HasReachedTarget(Game.Link))
			{
				_state.Enter.GotoPlay = true;
			}
			else
			{
				Game.Link.MoveLinear(_state.Enter.ScrollDir, _state.Enter.PlayerSpeed);
			}
		}
		void EnterWalkCave()
		{
			if (_state.Enter.HasReachedTarget(Game.Link))
			{
				_state.Enter.GotoPlay = true;
			}
			else
			{
				MovePlayer(_state.Enter.ScrollDir, _state.Enter.PlayerSpeed, ref _state.Enter.PlayerFraction);
			}
		}
	}

	private void DrawEnter()
	{
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			DrawRoomNoObjects(_state.Enter.PlayerPriority);
		}
	}

	public void GotoLoadLevel(int level, bool restartOW = false)
	{
		_state.LoadLevel.Level = level;
		_state.LoadLevel.Substate = LoadLevelState.Substates.Load;
		_state.LoadLevel.Timer = 0;
		_state.LoadLevel.RestartOW = restartOW;
		_curMode = GameMode.LoadLevel;
	}

	private void SetPlayerExitPosOW(int roomId)
	{
		byte exitPosition = GetOWRoomAttrs(roomId).GetExitPosition();
		int num = exitPosition & 0xF;
		int num2 = (exitPosition >> 4) + 4;
		Game.Link.X = num * 16;
		Game.Link.Y = num2 * 16 + 13;
	}

	public ReadOnlySpan<byte> GetString(StringId stringId)
	{
		return _textTable.GetItem((int)stringId);
	}

	private void UpdateLoadLevel()
	{
		switch (_state.LoadLevel.Substate)
		{
		case LoadLevelState.Substates.Load:
		{
			_state.LoadLevel.Timer = 18;
			_state.LoadLevel.Substate = LoadLevelState.Substates.Wait;
			int levelNumber = _infoBlock.LevelNumber;
			int curRoomId = CurRoomId;
			Game.Sound.StopAll();
			_statusBarVisible = false;
			LoadLevel(_state.LoadLevel.Level);
			if (_state.LoadLevel.Level == 0)
			{
				CurRoomId = _savedOWRoomId;
				_savedOWRoomId = -1;
				FromUnderground = 2;
				break;
			}
			CurRoomId = _infoBlock.StartRoomId;
			if (levelNumber == 0)
			{
				_savedOWRoomId = curRoomId;
			}
			break;
		}
		case LoadLevelState.Substates.Wait:
			if (_state.LoadLevel.Timer == 0)
			{
				GotoUnfurl(_state.LoadLevel.RestartOW);
			}
			else
			{
				_state.LoadLevel.Timer--;
			}
			break;
		}
	}

	private void DrawLoadLevel()
	{
		using (Graphics.SetClip(0, 0, 256, 240))
		{
			ClearScreen();
		}
	}

	private void GotoUnfurl(bool restartOW = false)
	{
		_state.Unfurl.Substate = UnfurlState.Substates.Start;
		_state.Unfurl.Timer = 11;
		_state.Unfurl.StepTimer = 0;
		_state.Unfurl.Left = 128;
		_state.Unfurl.Right = 128;
		_state.Unfurl.RestartOW = restartOW;
		ClearLevelData();
		_curMode = GameMode.Unfurl;
	}

	private void UpdateUnfurl()
	{
		if (_state.Unfurl.Substate == UnfurlState.Substates.Start)
		{
			_state.Unfurl.Substate = UnfurlState.Substates.Unfurl;
			_statusBarVisible = true;
			_statusBar.EnableFeatures(StatusBarFeatures.All, false);
			if (_infoBlock.LevelNumber == 0 && !_state.Unfurl.RestartOW)
			{
				LoadRoom(CurRoomId, 0);
				SetPlayerExitPosOW(CurRoomId);
			}
			else
			{
				LoadRoom(_infoBlock.StartRoomId, 0);
				Game.Link.X = 120;
				Game.Link.Y = _infoBlock.StartY;
			}
			for (int i = 0; i < 8; i++)
			{
				Graphics.SetPaletteIndexed((Palette)i, _infoBlock.GetPalette(i));
			}
			Profile.SetPlayerColor();
			Graphics.UpdatePalettes();
		}
		else if (_state.Unfurl.Timer > 0)
		{
			_state.Unfurl.Timer--;
		}
		else if (_state.Unfurl.Left == 0 || Triforge.Zelda1.Game.Cheats.SpeedUp)
		{
			_statusBar.EnableFeatures(StatusBarFeatures.EquipmentAndMap, true);
			if (!IsOverworld())
			{
				Game.Sound.PlaySong(_infoBlock.SongId, SongStream.MainSong, true);
			}
			GotoEnter(Direction.Up);
		}
		else if (_state.Unfurl.StepTimer == 0)
		{
			_state.Unfurl.Left -= 8;
			_state.Unfurl.Right += 8;
			_state.Unfurl.StepTimer = 4;
		}
		else
		{
			_state.Unfurl.StepTimer--;
		}
	}

	private void DrawUnfurl()
	{
		if (_state.Unfurl.Substate == UnfurlState.Substates.Start)
		{
			return;
		}
		int width = _state.Unfurl.Right - _state.Unfurl.Left;
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			ClearScreen();
		}
		using (Graphics.SetClip(_state.Unfurl.Left, 64, width, 176))
		{
			DrawRoomNoObjects(SpritePriority.None);
		}
	}

	public void EndLevel()
	{
		GotoEndLevel();
	}

	private void GotoEndLevel()
	{
		_state.EndLevel.Substate = EndLevelState.Substates.Start;
		_curMode = GameMode.EndLevel;
	}

	private void UpdateEndLevel()
	{
		switch (_state.EndLevel.Substate)
		{
		case EndLevelState.Substates.Start:
			EndLevelStart();
			return;
		case EndLevelState.Substates.Wait1:
			EndLevelWait();
			return;
		case EndLevelState.Substates.Flash:
			EndLevelFlash();
			return;
		case EndLevelState.Substates.FillHearts:
			EndLevelFillHearts();
			return;
		case EndLevelState.Substates.Wait2:
			EndLevelWait();
			return;
		case EndLevelState.Substates.Furl:
			EndLevelFurl();
			return;
		case EndLevelState.Substates.Wait3:
			EndLevelWait();
			return;
		}
		throw new Exception($"Unknown EndLevelState \"{_state.EndLevel.Substate}\"");
		void EndLevelFillHearts()
		{
			int maxHeartsValue = Profile.GetMaxHeartsValue();
			Game.Sound.PlayEffect(SoundEffect.Character);
			if (Profile.Hearts == maxHeartsValue)
			{
				_state.EndLevel.Substate++;
				_state.EndLevel.Timer = 128;
			}
			else
			{
				FillHearts(6);
			}
		}
		void EndLevelFlash()
		{
			if (_state.EndLevel.Timer == 0)
			{
				_state.EndLevel.Substate++;
			}
			else
			{
				ArgumentOutOfRangeException.ThrowIfNegative(_state.EndLevel.Timer, "_state.EndLevel.Timer");
				if (!Game.Enhancements.ReduceFlashing)
				{
					switch (_state.EndLevel.Timer & 7)
					{
					case 0:
						SetFlashPalette();
						break;
					case 3:
						SetLevelPalette();
						break;
					}
				}
				_state.EndLevel.Timer--;
			}
		}
		void EndLevelFurl()
		{
			if (_state.EndLevel.Left == 128)
			{
				_state.EndLevel.Substate++;
				_state.EndLevel.Timer = 128;
			}
			else if (_state.EndLevel.StepTimer == 0)
			{
				_state.EndLevel.Left += 8;
				_state.EndLevel.Right -= 8;
				_state.EndLevel.StepTimer = 4;
			}
			else
			{
				_state.EndLevel.StepTimer--;
			}
		}
		void EndLevelStart()
		{
			_state.EndLevel.Substate = EndLevelState.Substates.Wait1;
			_state.EndLevel.Timer = 48;
			_state.EndLevel.Left = 0;
			_state.EndLevel.Right = 256;
			_state.EndLevel.StepTimer = 4;
			_statusBar.EnableFeatures(StatusBarFeatures.Equipment, false);
			Game.Sound.PlaySong(SongId.Triforce, SongStream.MainSong, false);
		}
		void EndLevelWait()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.EndLevel.Timer, "_state.EndLevel.Timer");
			if (_state.EndLevel.Timer > 0)
			{
				_state.EndLevel.Timer--;
			}
			else if (_state.EndLevel.Substate == EndLevelState.Substates.Wait3)
			{
				GotoLoadLevel(0);
			}
			else
			{
				_state.EndLevel.Substate++;
				if (_state.EndLevel.Substate == EndLevelState.Substates.Flash)
				{
					_state.EndLevel.Timer = 48;
				}
			}
		}
	}

	private void DrawEndLevel()
	{
		int x = 0;
		int width = 256;
		if (_state.EndLevel.Substate >= EndLevelState.Substates.Furl)
		{
			x = _state.EndLevel.Left;
			width = _state.EndLevel.Right - _state.EndLevel.Left;
			using (Graphics.SetClip(0, 64, 256, 176))
			{
				ClearScreen();
			}
		}
		using (Graphics.SetClip(x, 64, width, 176))
		{
			DrawRoomNoObjects(SpritePriority.None);
		}
		DrawLinkLiftingItem(ItemId.TriforcePiece);
	}

	private void GotoStairs(TileBehavior behavior)
	{
		_state.Stairs.Substate = StairsState.Substates.Start;
		_state.Stairs.TileBehavior = behavior;
		_state.Stairs.PlayerPriority = SpritePriority.AboveBg;
		_curMode = GameMode.Stairs;
	}

	private void UpdateStairsState()
	{
		int caveId;
		switch (_state.Stairs.Substate)
		{
		case StairsState.Substates.Start:
			_state.Stairs.PlayerPriority = SpritePriority.BelowBg;
			if (IsOverworld())
			{
				Game.Sound.StopAll();
			}
			if (_state.Stairs.TileBehavior == TileBehavior.Cave)
			{
				Game.Link.Facing = Direction.Up;
				_state.Stairs.TargetX = Game.Link.X;
				_state.Stairs.TargetY = Game.Link.Y + ((!Triforge.Zelda1.Game.Cheats.SpeedUp) ? 16 : 0);
				_state.Stairs.ScrollDir = Direction.Down;
				_state.Stairs.PlayerSpeed = 64;
				_state.Stairs.PlayerFraction = 0;
				_state.Stairs.Substate = StairsState.Substates.WalkCave;
				Game.Sound.PlayEffect(SoundEffect.Stairs);
			}
			else
			{
				_state.Stairs.Substate = StairsState.Substates.Walk;
			}
			break;
		case StairsState.Substates.Walk:
			if (!IsOverworld())
			{
				GotoPlayCellar();
				break;
			}
			goto IL_0154;
		case StairsState.Substates.WalkCave:
			{
				if (!_state.Stairs.HasReachedTarget(Game.Link))
				{
					MovePlayer(_state.Stairs.ScrollDir, _state.Stairs.PlayerSpeed, ref _state.Stairs.PlayerFraction);
					Game.Link.Animator.Advance();
					break;
				}
				goto IL_0154;
			}
			IL_0154:
			caveId = CurrentOWRoomAttrs.GetCaveId();
			if (caveId <= 9)
			{
				GotoLoadLevel(caveId);
			}
			else
			{
				GotoPlayCave();
			}
			break;
		}
	}

	private void DrawStairsState()
	{
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			DrawRoomNoObjects(_state.Stairs.PlayerPriority);
		}
	}

	private void GotoPlayCellar()
	{
		_state.PlayCellar.Substate = PlayCellarState.Substates.Start;
		_state.PlayCellar.PlayerPriority = SpritePriority.None;
		_curMode = GameMode.InitPlayCellar;
	}

	private void UpdatePlayCellar()
	{
		switch (_state.PlayCellar.Substate)
		{
		case PlayCellarState.Substates.Start:
			PlayCellarStart();
			return;
		case PlayCellarState.Substates.FadeOut:
			PlayCellarFadeOut();
			return;
		case PlayCellarState.Substates.LoadRoom:
			PlayCellarLoadRoom();
			return;
		case PlayCellarState.Substates.FadeIn:
			PlayCellarFadeIn();
			return;
		case PlayCellarState.Substates.Walk:
			PlayCellarWalk();
			return;
		}
		throw new Exception($"Unknown PlayCellarState \"{_state.PlayCellar.Substate}\"");
		void PlayCellarFadeIn()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.PlayCellar.FadeTimer, "_state.PlayCellar.FadeTimer");
			if (_state.PlayCellar.FadeTimer > 0)
			{
				_state.PlayCellar.FadeTimer--;
			}
			else
			{
				for (int j = 0; j < 2; j++)
				{
					int fadeStep2 = _state.PlayCellar.FadeStep;
					Graphics.SetPaletteIndexed((Palette)(j + 2), _infoBlock.InCellarPalette(fadeStep2, j));
				}
				Graphics.UpdatePalettes();
				_state.PlayCellar.FadeTimer = 9;
				_state.PlayCellar.FadeStep--;
				if (_state.PlayCellar.FadeStep < 0)
				{
					_state.PlayCellar.Substate = PlayCellarState.Substates.Walk;
				}
			}
		}
		void PlayCellarFadeOut()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.PlayCellar.FadeTimer, "_state.PlayCellar.FadeTimer");
			if (_state.PlayCellar.FadeTimer > 0)
			{
				_state.PlayCellar.FadeTimer--;
			}
			else
			{
				for (int i = 0; i < 2; i++)
				{
					int fadeStep = _state.PlayCellar.FadeStep;
					Graphics.SetPaletteIndexed((Palette)(i + 2), _infoBlock.OutOfCellarPalette(fadeStep, i));
				}
				Graphics.UpdatePalettes();
				_state.PlayCellar.FadeTimer = 9;
				_state.PlayCellar.FadeStep++;
				if (_state.PlayCellar.FadeStep == 4)
				{
					_state.PlayCellar.Substate = PlayCellarState.Substates.LoadRoom;
				}
			}
		}
		void PlayCellarLoadRoom()
		{
			bool isLeft;
			int num = FindCellarRoomId(CurRoomId, out isLeft);
			if (num >= 0)
			{
				int x = (isLeft ? 48 : 192);
				LoadRoom(num, 0);
				Game.Link.X = x;
				Game.Link.Y = 68;
				Game.Link.Facing = Direction.Down;
				_state.PlayCellar.TargetY = 96;
				_state.PlayCellar.Substate = PlayCellarState.Substates.FadeIn;
				_state.PlayCellar.FadeTimer = 35;
				_state.PlayCellar.FadeStep = 3;
			}
			else
			{
				GotoPlay();
			}
		}
		void PlayCellarStart()
		{
			_state.PlayCellar.Substate = PlayCellarState.Substates.FadeOut;
			_state.PlayCellar.FadeTimer = 11;
			_state.PlayCellar.FadeStep = 0;
		}
		void PlayCellarWalk()
		{
			_state.PlayCellar.PlayerPriority = SpritePriority.AboveBg;
			if (Game.Link.Y >= _state.PlayCellar.TargetY)
			{
				FromUnderground = 1;
				GotoPlay(RoomType.Cellar);
			}
			else
			{
				Game.Link.MoveLinear(Direction.Down, 96);
				Game.Link.Animator.Advance();
			}
		}
	}

	private void DrawPlayCellar()
	{
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			DrawRoomNoObjects(_state.PlayCellar.PlayerPriority);
		}
	}

	private void GotoLeaveCellar()
	{
		_state.LeaveCellar.Substate = LeaveCellarState.Substates.Start;
		_curMode = GameMode.LeaveCellar;
	}

	private void UpdateLeaveCellar()
	{
		switch (_state.LeaveCellar.Substate)
		{
		case LeaveCellarState.Substates.Start:
			LeaveCellarStart();
			return;
		case LeaveCellarState.Substates.FadeOut:
			LeaveCellarFadeOut();
			return;
		case LeaveCellarState.Substates.LoadRoom:
			LeaveCellarLoadRoom();
			return;
		case LeaveCellarState.Substates.FadeIn:
			LeaveCellarFadeIn();
			return;
		case LeaveCellarState.Substates.Walk:
			LeaveCellarWalk();
			return;
		case LeaveCellarState.Substates.Wait:
			LeaveCellarWait();
			return;
		case LeaveCellarState.Substates.LoadOverworldRoom:
			LeaveCellarLoadOverworldRoom();
			return;
		}
		throw new Exception($"Unknown LeaveCellarState \"{_state.LeaveCellar.Substate}\"");
		void LeaveCellarFadeIn()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.LeaveCellar.FadeTimer, "_state.LeaveCellar.FadeTimer");
			if (_state.LeaveCellar.FadeTimer > 0)
			{
				_state.LeaveCellar.FadeTimer--;
			}
			else
			{
				for (int j = 0; j < 2; j++)
				{
					int fadeStep2 = _state.LeaveCellar.FadeStep;
					Graphics.SetPaletteIndexed((Palette)(j + 2), _infoBlock.OutOfCellarPalette(fadeStep2, j));
				}
				Graphics.UpdatePalettes();
				_state.LeaveCellar.FadeTimer = 9;
				_state.LeaveCellar.FadeStep--;
				if (_state.LeaveCellar.FadeStep < 0)
				{
					_state.LeaveCellar.Substate = LeaveCellarState.Substates.Walk;
				}
			}
		}
		void LeaveCellarFadeOut()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.LeaveCellar.FadeTimer, "_state.LeaveCellar.FadeTimer");
			if (_state.LeaveCellar.FadeTimer > 0)
			{
				_state.LeaveCellar.FadeTimer--;
			}
			else
			{
				for (int i = 0; i < 2; i++)
				{
					int fadeStep = _state.LeaveCellar.FadeStep;
					Graphics.SetPaletteIndexed((Palette)(i + 2), _infoBlock.InCellarPalette(fadeStep, i));
				}
				Graphics.UpdatePalettes();
				_state.LeaveCellar.FadeTimer = 9;
				_state.LeaveCellar.FadeStep++;
				if (_state.LeaveCellar.FadeStep == 4)
				{
					_state.LeaveCellar.Substate = LeaveCellarState.Substates.LoadRoom;
				}
			}
		}
		void LeaveCellarLoadOverworldRoom()
		{
			for (int k = 0; k < 2; k++)
			{
				Graphics.SetPaletteIndexed((Palette)(k + 2), _infoBlock.GetPalette(k + 2));
			}
			Graphics.UpdatePalettes();
			LoadRoom(CurRoomId, 0);
			SetPlayerExitPosOW(CurRoomId);
			GotoEnter(Direction.None);
			Game.Link.Facing = Direction.Down;
		}
		void LeaveCellarLoadRoom()
		{
			UWRoomAttrs currentUWRoomAttrs = CurrentUWRoomAttrs;
			int roomId = ((Game.Link.X < 128) ? currentUWRoomAttrs.GetLeftCellarExitRoomId() : currentUWRoomAttrs.GetRightCellarExitRoomId());
			LoadRoom(roomId, 0);
			Game.Link.X = 96;
			Game.Link.Y = 160;
			Game.Link.Facing = Direction.Down;
			_state.LeaveCellar.Substate = LeaveCellarState.Substates.FadeIn;
			_state.LeaveCellar.FadeTimer = 35;
			_state.LeaveCellar.FadeStep = 3;
		}
		void LeaveCellarStart()
		{
			if (IsOverworld())
			{
				_state.LeaveCellar.Substate = LeaveCellarState.Substates.Wait;
				_state.LeaveCellar.Timer = 29;
			}
			else
			{
				_state.LeaveCellar.Substate = LeaveCellarState.Substates.FadeOut;
				_state.LeaveCellar.FadeTimer = 11;
				_state.LeaveCellar.FadeStep = 0;
			}
		}
		void LeaveCellarWait()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.LeaveCellar.FadeTimer, "_state.LeaveCellar.FadeTimer");
			if (_state.LeaveCellar.Timer > 0)
			{
				_state.LeaveCellar.Timer--;
			}
			else
			{
				_state.LeaveCellar.Substate = LeaveCellarState.Substates.LoadOverworldRoom;
			}
		}
		void LeaveCellarWalk()
		{
			GotoEnter(Direction.None);
		}
	}

	private void DrawLeaveCellar()
	{
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			switch (_state.LeaveCellar.Substate)
			{
			case LeaveCellarState.Substates.Wait:
			case LeaveCellarState.Substates.LoadOverworldRoom:
				ClearScreen();
				break;
			default:
				DrawRoomNoObjects(SpritePriority.None);
				break;
			case LeaveCellarState.Substates.Start:
				break;
			}
		}
	}

	private void GotoPlayCave()
	{
		_state.PlayCave.Substate = PlayCaveState.Substates.Start;
		_curMode = GameMode.InitPlayCave;
	}

	private void UpdatePlayCave()
	{
		switch (_state.PlayCave.Substate)
		{
		case PlayCaveState.Substates.Start:
			PlayCaveStart();
			return;
		case PlayCaveState.Substates.Wait:
			PlayCaveWait();
			return;
		case PlayCaveState.Substates.LoadRoom:
			PlayCaveLoadRoom();
			return;
		case PlayCaveState.Substates.Walk:
			PlayCaveWalk();
			return;
		}
		throw new Exception($"Unknown PlayCaveState \"{_state.PlayCave.Substate}\"");
		void PlayCaveLoadRoom()
		{
			PaletteSet item = _extraData.GetItem<PaletteSet>(Extra.CavePalettes);
			Cave uniqueRoomId = (FindSparseFlag(Sparse.Shortcut, CurRoomId) ? Cave.Shortcut : Cave.Items);
			LoadCaveRoom(uniqueRoomId);
			_state.PlayCave.Substate = PlayCaveState.Substates.Walk;
			_state.PlayCave.TargetY = 213;
			Game.Link.X = 112;
			Game.Link.Y = 221;
			Game.Link.Facing = Direction.Up;
			for (int i = 0; i < 2; i++)
			{
				Graphics.SetPaletteIndexed((Palette)(i + 2), item.GetPalette(i));
			}
			Graphics.UpdatePalettes();
		}
		void PlayCaveStart()
		{
			_state.PlayCave.Substate = PlayCaveState.Substates.Wait;
			_state.PlayCave.Timer = 27;
		}
		void PlayCaveWait()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.PlayCave.Timer, "_state.PlayCave.Timer");
			if (_state.PlayCave.Timer > 0)
			{
				_state.PlayCave.Timer--;
			}
			else
			{
				_state.PlayCave.Substate = PlayCaveState.Substates.LoadRoom;
			}
		}
		void PlayCaveWalk()
		{
			if (Game.Link.Y <= _state.PlayCave.TargetY)
			{
				FromUnderground = 1;
				GotoPlay(RoomType.Cave);
			}
			else
			{
				Game.Link.MoveLinear(Direction.Up, 96);
				Game.Link.Animator.Advance();
			}
		}
	}

	private void DrawPlayCave()
	{
		using (Graphics.SetClip(0, 64, 256, 176))
		{
			switch (_state.PlayCave.Substate)
			{
			case PlayCaveState.Substates.Wait:
			case PlayCaveState.Substates.LoadRoom:
				ClearScreen();
				break;
			case PlayCaveState.Substates.Walk:
				DrawRoomNoObjects();
				break;
			}
		}
	}

	public void GotoDie()
	{
		_state.Death.Substate = DeathState.Substates.Start;
		_curMode = GameMode.Death;
	}

	private void UpdateDie()
	{
		if (_state.Death.Timer > 0)
		{
			_state.Death.Timer--;
		}
		switch (_state.Death.Substate)
		{
		case DeathState.Substates.Start:
			DieStart();
			return;
		case DeathState.Substates.Flash:
			DieFlash();
			return;
		case DeathState.Substates.Wait1:
			DieWait1();
			return;
		case DeathState.Substates.Turn:
			DieTurn();
			return;
		case DeathState.Substates.Fade:
			DieFade();
			return;
		case DeathState.Substates.GrayLink:
			DieGrayLink();
			return;
		case DeathState.Substates.Spark:
			DieSpark();
			return;
		case DeathState.Substates.Wait2:
			DieWait2();
			return;
		case DeathState.Substates.GameOver:
			DieGameOver();
			return;
		}
		throw new Exception($"Unknown DeathState \"{_state.Death.Substate}\"");
		void DieFade()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.Death.Step, "_state.Death.Step");
			if (_state.Death.Step > 0)
			{
				if (_state.Death.Timer == 0)
				{
					_state.Death.Timer = 10;
					_state.Death.Step--;
					int index = 3 - _state.Death.Step;
					SetLevelPalettes(_infoBlock.DeathPalettes(index));
				}
			}
			else
			{
				_state.Death.Substate = DeathState.Substates.GrayLink;
			}
		}
		void DieFlash()
		{
			Game.Link.DecInvincibleTimer();
			if (_state.Death.Timer == 0)
			{
				_state.Death.Timer = 6;
				_state.Death.Substate = DeathState.Substates.Wait1;
			}
		}
		void DieGameOver()
		{
			if (_state.Death.Timer == 0)
			{
				Profile.Deaths++;
				GotoContinueQuestion();
			}
		}
		void DieGrayLink()
		{
			ReadOnlySpan<byte> sysColors = new byte[4] { 0, 16, 48, 0 };
			Graphics.SetPaletteIndexed(Palette.Player, sysColors);
			Graphics.UpdatePalettes();
			_state.Death.Substate = DeathState.Substates.Spark;
			_state.Death.Timer = 24;
			_state.Death.Step = 0;
		}
		void DieSpark()
		{
			if (_state.Death.Timer == 0)
			{
				if (_state.Death.Step == 0)
				{
					_state.Death.Timer = 10;
					Game.Sound.PlayEffect(SoundEffect.Character);
				}
				else if (_state.Death.Step == 1)
				{
					_state.Death.Timer = 4;
				}
				else
				{
					_state.Death.Substate = DeathState.Substates.Wait2;
					_state.Death.Timer = 46;
				}
				_state.Death.Step++;
			}
		}
		void DieStart()
		{
			Game.Link.InvincibilityTimer = 16;
			_state.Death.Timer = 32;
			_state.Death.Substate = DeathState.Substates.Flash;
			Game.Sound.StopEffects();
			Game.Sound.PlaySong(SongId.Death, SongStream.MainSong, false);
		}
		void DieTurn()
		{
			if (_state.Death.Step == 0)
			{
				_state.Death.Step = 4;
				_state.Death.Timer = 0;
				_state.Death.Substate = DeathState.Substates.Fade;
			}
			else if (_state.Death.Timer == 0)
			{
				_state.Death.Timer = 5;
				_state.Death.Step--;
				Direction facing = ((ReadOnlySpan<Direction>)new Direction[] { (Direction)15, (Direction)42, (Direction)22, (Direction)18 })[_state.Death.Step & 3];
				Game.Link.Facing = facing;
			}
		}
		void DieWait1()
		{
			if (_state.Death.Timer == 0)
			{
				SetLevelPalettes(_deathRedPals);
				_state.Death.Step = 16;
				_state.Death.Timer = 0;
				_state.Death.Substate = DeathState.Substates.Turn;
			}
		}
		void DieWait2()
		{
			if (_state.Death.Timer == 0)
			{
				_state.Death.Substate = DeathState.Substates.GameOver;
				_state.Death.Timer = 96;
			}
		}
	}

	private void DrawDie()
	{
		if (_state.Death.Substate < DeathState.Substates.GameOver)
		{
			using (Graphics.SetClip(0, 64, 256, 176))
			{
				DrawRoomNoObjects(SpritePriority.None);
			}
			Link link = Game.Link;
			if (_state.Death.Substate == DeathState.Substates.Spark && _state.Death.Step > 0)
			{
				GlobalFunctions.DrawSparkle(link.X, link.Y, Palette.Blue, _state.Death.Step - 1);
			}
			else if (_state.Death.Substate <= DeathState.Substates.Spark)
			{
				Game.Link.Draw();
			}
		}
		else
		{
			GlobalFunctions.DrawString(Words.Say("game over"), 96, 144, Palette.WhiteBgPalette);
		}
	}

	public void GotoContinueQuestion()
	{
		_state.Continue.Substate = ContinueState.Substates.Start;
		_state.Continue.SelectedIndex = ContinueState.Indexes.Continue;
		_curMode = GameMode.ContinueQuestion;
	}

	private void UpdateContinueQuestion()
	{
		switch (_state.Continue.Substate)
		{
		case ContinueState.Substates.Start:
			_statusBarVisible = false;
			Game.Sound.PlaySong(SongId.GameOver, SongStream.MainSong, true);
			_state.Continue.Substate = ContinueState.Substates.Idle;
			break;
		case ContinueState.Substates.Idle:
			if (IsAnyButtonPressing(GameButton.Select, GameButton.Down))
			{
				_state.Continue.SelectedIndex++;
				if (_state.Continue.SelectedIndex > ContinueState.Indexes.Retry)
				{
					_state.Continue.SelectedIndex = ContinueState.Indexes.Continue;
				}
				Game.Sound.PlayEffect(SoundEffect.Cursor);
				break;
			}
			if (IsButtonPressing(GameButton.Up))
			{
				_state.Continue.SelectedIndex--;
				if (_state.Continue.SelectedIndex < ContinueState.Indexes.Continue)
				{
					_state.Continue.SelectedIndex = ContinueState.Indexes.Retry;
				}
				Game.Sound.PlayEffect(SoundEffect.Cursor);
			}
			if (IsButtonPressing(GameButton.Start))
			{
				_state.Continue.Substate = ContinueState.Substates.Chosen;
				_state.Continue.Timer = 64;
			}
			break;
		case ContinueState.Substates.Chosen:
			if (_state.Continue.Timer == 0)
			{
				_statusBarVisible = true;
				Game.Sound.StopAll();
				switch (_state.Continue.SelectedIndex)
				{
				case ContinueState.Indexes.Continue:
					FromUnderground = 2;
					Game.Link.Initialize();
					Profile.Hearts = PlayerProfile.GetMaxHeartsValue(3);
					Unpause();
					GotoUnfurl(true);
					break;
				case ContinueState.Indexes.Save:
					SaveFolder.SaveProfiles();
					GotoFileMenu();
					break;
				case ContinueState.Indexes.Retry:
					GotoFileMenu();
					break;
				}
			}
			else
			{
				_state.Continue.Timer--;
			}
			break;
		}
	}

	private void DrawContinueQuestion()
	{
		ReadOnlySpan<string> readOnlySpan = new string[3] { "Continue", "Save", "Retry" };
		ClearScreen();
		int num = 80;
		int num2 = 0;
		while (num2 < 3)
		{
			int palette = 0;
			if (_state.Continue.Substate == ContinueState.Substates.Chosen && _state.Continue.SelectedIndex == (ContinueState.Indexes)num2)
			{
				palette = (Game.FrameCounter / 4) & 1;
			}
			GlobalFunctions.DrawString(Words.Say(readOnlySpan[num2]), 80, num, (Palette)palette);
			num2++;
			num += 24;
		}
		num = 80 + (int)_state.Continue.SelectedIndex * 24;
		GlobalFunctions.DrawChar(Char.FullHeart, 64, num, Palette.Red);
	}

	private void GotoFileMenu()
	{
		GotoFileMenu(SaveFolder.Profiles.Profiles);
	}

	public void LeaveToFiles()
	{
		Game.Sound.StopAll();
		_submenu = SubmenuState.IdleClosed;
		_submenuOffsetY = 0;
		_statusBarVisible = false;
		_pause = PauseState.Unpaused;
		GotoFileMenu();
	}

	public void GotoFileMenu(List<PlayerProfile> summaries, int page = 0)
	{
		_nextGameMenu = new ProfileSelectMenu(Game, summaries, page);
		_curMode = GameMode.GameMenu;
	}

	public void GotoRegisterMenu(List<PlayerProfile> summaries)
	{
		_nextGameMenu = new RegisterMenu(Game, summaries);
		_curMode = GameMode.Register;
	}

	public void GotoEliminateMenu(List<PlayerProfile> summaries, int page)
	{
		_nextGameMenu = new EliminateMenu(Game, summaries, page);
		_curMode = GameMode.Elimination;
	}

	private void UpdateGameMenu()
	{
		_gameMenu.Update();
	}

	private void UpdateRegisterMenu()
	{
		_gameMenu.Update();
	}

	private void UpdateEliminateMenu()
	{
		_gameMenu.Update();
	}

	private void DrawGameMenu()
	{
		_gameMenu?.Draw();
	}

	private unsafe int FindCellarRoomId(int mainRoomId, out bool isLeft)
	{
		isLeft = false;
		for (int i = 0; i < 10; i++)
		{
			byte b = _infoBlock.CellarRoomIds[i];
			if (b >= 128)
			{
				break;
			}
			UWRoomAttrs uWRoomAttrs = GetUWRoomAttrs(b);
			if (mainRoomId == uWRoomAttrs.GetLeftCellarExitRoomId())
			{
				isLeft = true;
				return b;
			}
			if (mainRoomId == uWRoomAttrs.GetRightCellarExitRoomId())
			{
				isLeft = false;
				return b;
			}
		}
		return -1;
	}

	private void DrawRoomNoObjects(SpritePriority playerPriority = SpritePriority.AboveBg)
	{
		ClearScreen();
		if (playerPriority == SpritePriority.BelowBg)
		{
			Game.Link.Draw();
		}
		DrawRoom();
		if (playerPriority == SpritePriority.AboveBg)
		{
			Game.Link.Draw();
		}
		if (IsUWMain(CurRoomId))
		{
			DrawDoors(CurRoomId, true, 0, 0);
		}
	}

	private static void NoneTileAction(int row, int col, TileInteraction interaction)
	{
	}

	private void PushTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Load)
		{
			RockObj blockObj = new RockObj(Game, col * 8, 64 + row * 8);
			SetBlockObj(blockObj);
		}
	}

	private void BombTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Load)
		{
			if (GotSecret())
			{
				SetMob(row, col, BlockObjType.MobCave);
				return;
			}
			RockWallActor blockObj = new RockWallActor(Game, col * 8, 64 + row * 8);
			SetBlockObj(blockObj);
		}
	}

	private void BurnTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Load)
		{
			if (GotSecret())
			{
				SetMob(row, col, BlockObjType.MobStairs);
				return;
			}
			TreeActor blockObj = new TreeActor(Game, col * 8, 64 + row * 8);
			SetBlockObj(blockObj);
		}
	}

	private void HeadstoneTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Load)
		{
			HeadstoneObj blockObj = new HeadstoneObj(Game, col * 8, 64 + row * 8);
			SetBlockObj(blockObj);
		}
	}

	private void LadderTileAction(int row, int col, TileInteraction interaction)
	{
		_ = 2;
	}

	private void RaftTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Cover && GetItem(ItemSlot.Raft) != 0)
		{
			FindSparseFlag(Sparse.Dock, CurRoomId);
		}
	}

	private void CaveTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Cover && IsOverworld())
		{
			TileBehavior tileBehavior = GetTileBehavior(row, col);
			GotoStairs(tileBehavior);
		}
	}

	private void StairsTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Cover && GetMode() == GameMode.Play)
		{
			GotoStairs(TileBehavior.Stairs);
		}
	}

	public void GhostTileAction(int row, int col, TileInteraction interaction)
	{
		_ = 1;
		CommonMakeObjectAction(ObjType.FlyingGhini, row, col, interaction, ref _ghostCount, _ghostCells);
	}

	public void ArmosTileAction(int row, int col, TileInteraction interaction)
	{
		_ = 1;
		CommonMakeObjectAction(ObjType.Armos, row, col, interaction, ref _armosCount, _armosCells);
	}

	public void CommonMakeObjectAction(ObjType type, int row, int col, TileInteraction interaction, ref int patchCount, Cell[] patchCells)
	{
		switch (interaction)
		{
		case TileInteraction.Load:
			if (patchCount < 16)
			{
				patchCells[patchCount] = new Cell((byte)row, (byte)col);
				patchCount++;
			}
			break;
		case TileInteraction.Push:
		{
			TileMap tileMap = _tileMaps[_curTileMapIndex];
			int num = tileMap.Behaviors(row, col);
			if (row > 0 && tileMap.Behaviors(row - 1, col) == num)
			{
				row--;
			}
			if (col > 0 && tileMap.Behaviors(row, col - 1) == num)
			{
				col--;
			}
			MakeActivatedObject(type, row, col);
			break;
		}
		}
	}

	public void MakeActivatedObject(ObjType type, int row, int col)
	{
		row += 8;
		int x = col * 8;
		int y = row * 8;
		for (int num = 10; num >= 0; num--)
		{
			Actor actor = _objects[num];
			if (actor != null && actor.ObjType == type)
			{
				int num2 = actor.X / 8;
				int num3 = actor.Y / 8;
				if (num2 == col && num3 == row)
				{
					return;
				}
			}
		}
		ObjectSlot objectSlot = FindEmptyMonsterSlot();
		if (objectSlot >= ObjectSlot.Monster1)
		{
			Actor actor2 = Actor.FromType(type, Game, x, y);
			_objects[(int)objectSlot] = actor2;
			actor2.ObjTimer = 64;
		}
	}

	public void BlockTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction == TileInteraction.Load)
		{
			BlockObj blockObj = new BlockObj(Game, col * 8, 64 + row * 8);
			SetBlockObj(blockObj);
		}
	}

	public void DoorTileAction(int row, int col, TileInteraction interaction)
	{
		if (interaction != TileInteraction.Push)
		{
			return;
		}
		Link player = Player;
		switch (GetDoorType(player.MovingDirection))
		{
		case DoorType.FalseWall:
		case DoorType.FalseWall2:
			switch (player.ObjTimer)
			{
			case 0:
				player.ObjTimer = 24;
				break;
			case 1:
				LeaveRoom(player.Facing, CurRoomId);
				player.Stop();
				break;
			}
			break;
		case DoorType.Bombable:
			if (GetEffectiveDoorState(player.MovingDirection))
			{
				LeaveRoom(player.Facing, CurRoomId);
				player.Stop();
			}
			break;
		case DoorType.Key:
		case DoorType.Key2:
			if (_triggeredDoorDir == Direction.None && UseKey())
			{
				_triggeredDoorDir = player.MovingDirection;
				_triggeredDoorCmd = 8;
			}
			break;
		}
	}

	private static void GetWorldCoord(int roomId, out int row, out int col)
	{
		row = (roomId & 0xF0) >> 4;
		col = roomId & 0xF;
	}

	private static int MakeRoomId(int row, int col)
	{
		return (row << 4) | col;
	}

	private static int GetNextRoomId(int curRoomId, Direction dir)
	{
		GetWorldCoord(curRoomId, out var row, out var col);
		switch (dir)
		{
		case Direction.Left:
			if (col == 0)
			{
				return curRoomId;
			}
			col--;
			break;
		case Direction.Right:
			if (col == 15)
			{
				return curRoomId;
			}
			col++;
			break;
		case Direction.Up:
			if (row == 0)
			{
				return curRoomId;
			}
			row--;
			break;
		case Direction.Down:
			if (row == 7)
			{
				return curRoomId;
			}
			row++;
			break;
		}
		return MakeRoomId(row, col);
	}

	private static void GetRoomCoord(int position, out int row, out int col)
	{
		row = position & 0xF;
		col = (position & 0xF0) >> 4;
		row -= 4;
	}

	private static void GetRSpotCoord(int position, ref int x, ref int y)
	{
		x = (position & 0xF) << 4;
		y = (position & 0xF0) | 0xD;
	}

	private static Point GetRoomItemPosition(byte position)
	{
		return new Point(position & 0xF0, (byte)(position << 4));
	}

	private static int GetDoorStateFace(DoorType type, bool state)
	{
		DoorStateFaces doorStateFaces = _doorFaces[(int)type];
		if (!state)
		{
			return doorStateFaces.Closed;
		}
		return doorStateFaces.Open;
	}

	private static void ClearScreen()
	{
		Graphics.Clear(4278190080u);
	}

	private static void ClearScreen(int sysColor)
	{
		Graphics.Clear(Graphics.GetSystemColor(sysColor));
	}

	private void ClearDeadObjectQueue()
	{
		while (_objectsToDelete.Count > 0)
		{
			_objectsToDelete.Dequeue().Delete();
		}
	}

	private void SetOnlyObject(ObjectSlot slot, Actor? obj)
	{
		Actor actor = _objects[(int)slot];
		if (actor == obj)
		{
			return;
		}
		if (actor != null)
		{
			if (_objectsToDelete.Count >= 26)
			{
				ClearDeadObjectQueue();
			}
			_objectsToDelete.Enqueue(actor);
		}
		_objects[(int)slot] = obj;
	}

	private void SetBlockObj(Actor block)
	{
		SetOnlyObject(ObjectSlot.Buffer, block);
	}

	private void DeleteObjects()
	{
		for (int i = 0; i < 26; i++)
		{
			_objects[i]?.Delete();
			_objects[i] = null;
		}
		ClearDeadObjectQueue();
	}

	private void CleanUpRoomItems()
	{
		DeleteObjects();
		SetItem(ItemSlot.Clock, 0);
	}

	private void DeleteDeadObjects()
	{
		for (int i = 0; i < 26; i++)
		{
			ref Actor reference = ref _objects[i];
			if (reference != null && reference.IsDeleted)
			{
				reference = null;
			}
		}
		ClearDeadObjectQueue();
	}

	private void InitObjectTimers()
	{
		Array.Clear(_objectTimers);
	}

	private void DecrementObjectTimers()
	{
		for (int i = 0; i < 26; i++)
		{
			if (_objectTimers[i] != 0)
			{
				_objectTimers[i]--;
			}
			_objects[i]?.DecrementObjectTimer();
		}
		Game.Link.DecrementObjectTimer();
	}

	private void InitStunTimers()
	{
		_longTimer = 0;
		for (int i = 0; i < 26; i++)
		{
			_stunTimers[i] = 0;
		}
	}

	private void DecrementStunTimers()
	{
		if (_longTimer > 0)
		{
			_longTimer--;
			return;
		}
		_longTimer = 9;
		for (int i = 0; i < 26; i++)
		{
			if (_stunTimers[i] != 0)
			{
				_stunTimers[i]--;
			}
			_objects[i]?.DecrementStunTimer();
		}
		Game.Link.DecrementStunTimer();
	}

	private void InitPlaceholderTypes()
	{
		Array.Clear(_placeholderTypes);
	}

	public ObjectSlot FindEmptyMonsterSlot()
	{
		for (ObjectSlot objectSlot = ObjectSlot.Monster11; objectSlot >= ObjectSlot.Monster1; objectSlot--)
		{
			if (_objects[(int)objectSlot] == null)
			{
				return objectSlot;
			}
		}
		return ObjectSlot.NoneFound;
	}

	public bool TryFindEmptyMonsterSlot(out ObjectSlot slot)
	{
		slot = FindEmptyMonsterSlot();
		return slot != ObjectSlot.NoneFound;
	}

	private void ClearRoomItemData()
	{
		RecorderUsed = 0;
		CandleUsed = false;
		_summonedWhirlwind = false;
		_brightenRoom = false;
		ActiveShots = 0;
	}

	private void SetFlashPalette()
	{
		if (!Game.Enhancements.ReduceFlashing)
		{
			ReadOnlySpan<byte> sysColors = new byte[4] { 15, 48, 48, 48 };
			for (int i = 2; i < 4; i++)
			{
				Graphics.SetPaletteIndexed((Palette)i, sysColors);
			}
			Graphics.UpdatePalettes();
		}
	}

	private static void SetLevelPalettes(ImmutableArray<ImmutableArray<byte>> palettes)
	{
		for (int i = 0; i < 2; i++)
		{
			Graphics.SetPaletteIndexed((Palette)(2 + i), palettes[i]);
		}
		Graphics.UpdatePalettes();
	}

	private static void SetLevelPalettes(byte[][] palettes)
	{
		for (int i = 0; i < 2; i++)
		{
			Graphics.SetPaletteIndexed((Palette)(2 + i), palettes[i]);
		}
		Graphics.UpdatePalettes();
	}

	private void SetLevelPalette()
	{
		LevelInfoBlock levelInfo = GetLevelInfo();
		for (int i = 2; i < 4; i++)
		{
			Graphics.SetPaletteIndexed((Palette)i, levelInfo.GetPalette(i));
		}
		Graphics.UpdatePalettes();
	}

	private void SetLevelFgPalette()
	{
		Graphics.SetPaletteIndexed(Palette.SeaPal, GetLevelInfo().GetPalette(7));
	}

	public ClassicPanel? MakePanel()
	{
		if (Game.Link == null || Profile == null)
		{
			return null;
		}
		bool flag = _curMode == GameMode.Play && !_brightenRoom && Graphics.IsColoured;
		if (_rupeePicture == null && !flag)
		{
			return null;
		}
		if (!flag && _panel != null)
		{
			_panel.Hearts = Profile.Hearts;
			return _panel;
		}
		return _panel = NewPanel();
	}

	private ClassicPanel NewPanel()
	{
		PlayerProfile profile = Profile;
		int item = GetItem(ItemSlot.HeartContainers);
		ClassicPanel classicPanel = new ClassicPanel
		{
			Hearts = profile.Hearts,
			MostHearts = item,
			Rupees = GetItem(ItemSlot.Rupees),
			Keys = GetItem(ItemSlot.Keys),
			AnyKey = (GetItem(ItemSlot.MagicKey) != 0),
			Bombs = GetItem(ItemSlot.Bombs),
			MostBombs = GetItem(ItemSlot.MaxBombs),
			RupeePicture = (_rupeePicture ?? (_rupeePicture = ItemPicture(ItemId.Rupee))),
			BombPicture = (_bombPicture ?? (_bombPicture = ItemPicture(ItemId.Bomb))),
			KeyPicture = (_keyPicture ?? (_keyPicture = ItemPicture(ItemId.Key))),
			Level = Level,
			Triforce = BitOperations.PopCount((uint)GetItem(ItemSlot.TriforcePieces)),
			TriforcePieces = GetItem(ItemSlot.TriforcePieces),
			HasMap = (!IsOverworld() && HasCurrentMap()),
			HasCompass = (!IsOverworld() && HasCurrentCompass()),
			Items = Menu.PanelItems().ToList(),
			Gear = Gear().ToList()
		};
		int curRoomId = CurRoomId;
		if (IsOverworld())
		{
			classicPanel.MapX = ((float)(curRoomId & 0xF) + (float)(Game.Link.X + 8) / 256f) / 16f;
			classicPanel.MapY = ((float)(curRoomId >> 4) + (float)(Game.Link.Y + 8 - 64) / 176f) / 8f;
		}
		else
		{
			int num = (((curRoomId & 0xF) + _infoBlock.DrawnMapOffset) & 0xF) - 4;
			classicPanel.MapX = ((float)num + 0.5f) / 8f;
			classicPanel.MapY = ((float)(curRoomId >> 4) + 0.5f) / 8f;
			if (!IsUWMain(curRoomId))
			{
				classicPanel.MapX = -1f;
			}
		}
		classicPanel.Map = MakeMap();
		classicPanel.MapVersion = _mapVersion;
		return classicPanel;
	}

	private IEnumerable<ClassicItem> Gear()
	{
		ItemSlot[] slots = new ItemSlot[8]
		{
			ItemSlot.Sword,
			ItemSlot.MagicShield,
			ItemSlot.Ring,
			ItemSlot.Bracelet,
			ItemSlot.Raft,
			ItemSlot.Ladder,
			ItemSlot.Book,
			ItemSlot.MagicKey
		};
		foreach (ItemSlot itemSlot in slots)
		{
			int item = GetItem(itemSlot);
			if (item > 0)
			{
				yield return new ClassicItem((int)itemSlot, ItemPicture((itemSlot == ItemSlot.MagicShield) ? ItemId.MagicShield : GlobalFunctions.ItemValueToItemId(itemSlot, item)), null, false, false);
			}
		}
		if (!IsOverworld() && HasCurrentMap())
		{
			yield return new ClassicItem(17, ItemPicture(ItemId.Map), null, false, false);
		}
		if (!IsOverworld() && HasCurrentCompass())
		{
			yield return new ClassicItem(16, ItemPicture(ItemId.Compass), null, false, false);
		}
	}

	public ClassicImage ItemPicture(ItemId item)
	{
		ClassicPicture picture = Graphics.Picture;
		ClassicPicture classicPicture = (Graphics.Picture = new ClassicPicture());
		try
		{
			GlobalFunctions.DrawItemWide(Game, item, 0, 0);
		}
		finally
		{
			Graphics.Picture = picture;
		}
		uint[] array = new uint[256];
		for (int i = 0; i < 16; i++)
		{
			classicPicture.Pixels.AsSpan((i + 1) * classicPicture.Width, 16).CopyTo(array.AsSpan(i * 16));
		}
		return new ClassicImage(16, 16, array);
	}

	private unsafe ClassicImage? MakeMap()
	{
		bool flag = IsOverworld();
		long num = (flag ? 1 : (2 + _infoBlock.LevelNumber));
		num = num * 31 + Profile.Quest;
		if (!flag)
		{
			num = num * 4 + (HasCurrentMap() ? 1 : 0) + (HasCurrentCompass() ? 2 : 0);
		}
		Dictionary<int, RoomFlags> dictionary = Profile.RoomFlags.Where((RoomFlags f) => f.RoomMap == _currentRoomMap && f.VisitState).ToDictionary((RoomFlags f) => (f.RoomY << 4) | f.RoomX);
		foreach (KeyValuePair<int, RoomFlags> item in dictionary)
		{
			item.Deconstruct(out var key, out var value);
			int num2 = key;
			RoomFlags roomFlags = value;
			num = num * 1000003 + num2 * 8 + (roomFlags.SecretState ? 1 : 0) + (roomFlags.ShortcutState ? 2 : 0) + (roomFlags.ItemState ? 4 : 0);
		}
		if (num == _mapOf)
		{
			return _map;
		}
		if (IsPlayingCave() || (!flag && !IsUWMain(CurRoomId)))
		{
			return _map;
		}
		_mapOf = num;
		_mapVersion++;
		int num3 = (flag ? 16 : 8);
		int num4 = (flag ? 8 : 8);
		ClassicImage classicImage = new ClassicImage(num3 * 64, num4 * 44, new uint[num3 * 64 * num4 * 44]);
		for (int i = 0; i < num4; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				int num5 = (i << 4) | (flag ? j : ((j + 4 - _infoBlock.DrawnMapOffset) & 0xF));
				bool flag2 = flag || ((_infoBlock.DrawnMap[j + 4] << i) & 0x80) != 0;
				if (flag2 && dictionary.ContainsKey(num5) && (flag || IsUWMain(num5)))
				{
					Put(classicImage, j, i, SmallRoom(num5));
				}
				else if (flag2 && !flag && HasCurrentMap())
				{
					Box(classicImage, j, i, 4287253018u);
				}
				if (flag2 && !flag && HasCurrentCompass() && num5 == _infoBlock.TriforceRoomId && !GotItem(num5))
				{
					Box(classicImage, j, i, 4280858872u, true);
				}
			}
		}
		return _map = classicImage;
	}

	private uint[] SmallRoom(int room)
	{
		RoomFlags roomFlags = GetRoomFlags(room);
		SideKey key = new SideKey(_currentRoomMap, _infoBlock.LevelNumber, Profile.Quest, room, roomFlags.SecretState, roomFlags.ShortcutState);
		if (_mapRooms.TryGetValue(key, out uint[] value))
		{
			return value;
		}
		ClassicPicture picture = Graphics.Picture;
		ClassicPicture classicPicture = (Graphics.Picture = new ClassicPicture());
		try
		{
			if (!IsOverworld())
			{
				Graphics.DrawImage(_wallsBmp, 0, 0, 256, 176, 0, 64, _roomAttrs[room].GetOuterPalette(), DrawingFlags.None);
			}
			DrawTiles(room, SideRoom(room), 0, 0);
			if (!IsOverworld())
			{
				DrawDoors(room, false, 0, 0);
				DrawDoors(room, true, 0, 0);
			}
		}
		finally
		{
			Graphics.Picture = picture;
		}
		value = new uint[2816];
		for (int i = 0; i < 44; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				uint num = 0u;
				uint num2 = 0u;
				uint num3 = 0u;
				for (int k = 0; k < 4; k++)
				{
					for (int l = 0; l < 4; l++)
					{
						uint num4 = classicPicture.Pixels[(64 + i * 4 + k) * classicPicture.Width + j * 4 + l];
						uint num5 = num + (num4 & 0xFF);
						uint num6 = num2 + ((num4 >> 8) & 0xFF);
						num3 += (num4 >> 16) & 0xFF;
						num2 = num6;
						num = num5;
					}
				}
				value[i * 64 + j] = 0xFF000000u | (num3 / 16 << 16) | (num2 / 16 << 8) | (num / 16);
			}
		}
		return _mapRooms[key] = value;
	}

	private static void Put(ClassicImage on, int col, int row, uint[] room)
	{
		for (int i = 0; i < 44; i++)
		{
			room.AsSpan(i * 64, 64).CopyTo(on.Pixels.AsSpan((row * 44 + i) * on.Width + col * 64));
		}
	}

	private static void Box(ClassicImage on, int col, int row, uint colour, bool small = false)
	{
		int num = (small ? 27 : 3);
		int num2 = (small ? 17 : 3);
		for (int i = num2; i < 44 - num2; i++)
		{
			on.Pixels.AsSpan((row * 44 + i) * on.Width + col * 64 + num, 64 - 2 * num).Fill(colour);
		}
	}

	private void DrawSides(int roomId, int mapIndex, int offsetX, int offsetY, int except = -1)
	{
		if (Graphics.Side == 0)
		{
			return;
		}
		int row = roomId >> 4;
		int num = roomId & 0xF;
		for (int i = -1; i <= 1; i += 2)
		{
			int num2 = offsetX + i * 256;
			if (num2 >= 256 + Graphics.Side || num2 + 256 <= -Graphics.Side)
			{
				continue;
			}
			int num3 = num + i;
			int num4 = ((num3 >= 0 && num3 < 16) ? MakeRoomId(row, num + i) : (-1));
			if (Graphics.Modern && IsOverworld() && num4 < 0 && !IsPlayingCave())
			{
				DrawLandEdge(row, num, num2, offsetY);
			}
			else if (IsPlayingCave() || (!IsOverworld() && !IsUWMain(roomId)) || (IsOverworld() && num4 < 0))
			{
				DrawEdge(roomId, mapIndex, i, offsetX, offsetY);
			}
			else
			{
				if (num4 < 0 || num4 == except)
				{
					continue;
				}
				if (IsOverworld())
				{
					if (!DrawLand(num4, SideRoom(num4), num2, offsetY))
					{
						DrawTiles(num4, SideRoom(num4), num2, offsetY);
					}
				}
				else if (IsUWMain(num4) && GetRoomFlags(num4).VisitState)
				{
					Graphics.DrawImage(_wallsBmp, 0, 0, 256, 176, num2, 64 + offsetY, _roomAttrs[num4].GetOuterPalette(), DrawingFlags.None);
					DrawTiles(num4, SideRoom(num4), num2, offsetY);
					DrawDoors(num4, false, num2, offsetY);
					DrawDoors(num4, true, num2, offsetY);
					Graphics.Picture.Dim(num2, 64 + offsetY, 256, 176, 96);
				}
			}
		}
	}

	private void DimScrolled(int offsetX, int offsetY)
	{
		if (Graphics.Side != 0 && !IsOverworld() && offsetX != 0)
		{
			int num = Math.Min(Math.Abs(offsetX), 256);
			Graphics.Picture.Dim(offsetX, 64 + offsetY, 256, 176, 256 - 160 * num / 256);
		}
	}

	private void DrawEdge(int roomId, int mapIndex, int way, int offsetX, int offsetY)
	{
		TileMap tileMap = _tileMaps[mapIndex];
		Palette palette = ((IsUWCellar(roomId) || IsPlayingCave()) ? ((Palette)3) : _roomAttrs[roomId].GetOuterPalette());
		for (int i = 1; i * 2 * 8 < Graphics.Side + 16; i++)
		{
			for (int j = 0; j < 22; j++)
			{
				for (int k = 0; k < 2; k++)
				{
					int col = ((way < 0) ? k : (30 + k));
					int num = ((way < 0) ? (-i * 2) : (32 + (i - 1) * 2)) + k;
					DrawTile(tileMap.Refs(j, col), offsetX + num * 8, offsetY + j * 8, palette);
				}
			}
		}
	}

	private void DrawTiles(int roomId, byte[] tiles, int offsetX, int offsetY)
	{
		Palette outerPalette = _roomAttrs[roomId].GetOuterPalette();
		Palette innerPalette = _roomAttrs[roomId].GetInnerPalette();
		for (int i = _startRow; i < _startRow + _rowCount; i++)
		{
			for (int j = _startCol; j < _startCol + _colCount; j++)
			{
				byte tile = tiles[i * 32 + j];
				int x = offsetX + j * 8;
				int y = offsetY + i * 8;
				bool flag = ((i < 4 || i >= 18) ? true : false);
				bool flag2 = flag;
				if (!flag2)
				{
					bool flag3 = ((j < 4 || j >= 28) ? true : false);
					flag2 = flag3;
				}
				DrawTile(tile, x, y, flag2 ? outerPalette : innerPalette);
			}
		}
	}

	private static void DrawTile(int tile, int x, int y, Palette palette)
	{
		Graphics.DrawTile(TileSheet.Background, (tile & 0xF) * 8, (tile >> 4) * 8, 8, 8, x, 64 + y, palette, DrawingFlags.None);
	}

	private unsafe byte[] SideRoom(int roomId)
	{
		RoomFlags roomFlags = GetRoomFlags(roomId);
		SideKey key = new SideKey(_currentRoomMap, _infoBlock.LevelNumber, Profile.Quest, roomId, roomFlags.SecretState, roomFlags.ShortcutState);
		if (_sideRooms.TryGetValue(key, out byte[] value))
		{
			return value;
		}
		if (_sideRooms.Count > 256)
		{
			_sideRooms.Clear();
		}
		TileMap map = new TileMap();
		bool flag = IsOverworld();
		OWRoomAttrs oWRoomAttrs = GetOWRoomAttrs(roomId);
		RoomCols roomCols = _roomCols[_roomAttrs[roomId].GetUniqueRoomId()];
		for (int i = 0; i < _colCount / 2; i++)
		{
			byte b = roomCols.ColumnDesc[i];
			ReadOnlySpan<byte> item = _colTables.GetItem((byte)(b >> 4));
			int num = 0;
			int num2 = -1;
			while ((item[num] & 0x80) == 0 || ++num2 != (b & 0xF))
			{
				num++;
			}
			int col = _startCol + i * 2;
			int num3 = _startRow;
			while (num3 < _startRow + _rowCount)
			{
				byte b2 = item[num];
				int num4 = (flag ? (b2 & 0x3F) : (b2 & 7));
				int num5 = (flag ? (1 + ((b2 >> 6) & 1)) : (1 + ((b2 >> 4) & 7)));
				while (num5 > 0 && num3 < _startRow + _rowCount)
				{
					if (flag)
					{
						LoadOWMob(ref map, num3, col, num4);
					}
					else
					{
						LoadUWMob(ref map, num3, col, num4);
					}
					if (flag && roomFlags.SecretState && oWRoomAttrs.IsInQuest(Profile.Quest))
					{
						switch (TileAttr.GetAction(_tileAttrs[num4]))
						{
						case TileAction.Bomb:
							PutMob(map, num3, col, BlockObjType.MobCave);
							break;
						case TileAction.Burn:
							PutMob(map, num3, col, BlockObjType.MobStairs);
							break;
						}
					}
					num5--;
					num3 += 2;
				}
				num++;
			}
		}
		if (flag && roomFlags.ShortcutState && FindSparseFlag(Sparse.Shortcut, roomId))
		{
			GetRoomCoord(_infoBlock.ShortcutPosition[oWRoomAttrs.GetShortcutStairsIndex()], out var row, out var col2);
			PutMob(map, row * 2, col2 * 2, BlockObjType.MobStairs);
		}
		byte[] array = new byte[704];
		for (int j = 0; j < array.Length; j++)
		{
			array[j] = map.Refs(j);
		}
		return _sideRooms[key] = array;
	}

	private void PutMob(TileMap map, int row, int col, BlockObjType mob)
	{
		LoadOWMob(ref map, row, col, (int)mob);
	}

	public void WinGame()
	{
		GotoWinGame();
	}

	private void GotoWinGame()
	{
		_state.WinGame.Substate = WinGameState.Substates.Start;
		_state.WinGame.Timer = 162;
		_state.WinGame.Left = 0;
		_state.WinGame.Right = 256;
		_state.WinGame.StepTimer = 0;
		_state.WinGame.NpcVisual = WinGameState.NpcVisualState.Stand;
		_curMode = GameMode.WinGame;
	}

	private void UpdateWinGame()
	{
		switch (_state.WinGame.Substate)
		{
		case WinGameState.Substates.Start:
			WinGameStart();
			break;
		case WinGameState.Substates.Text1:
			WinGameText1();
			break;
		case WinGameState.Substates.Stand:
			WinGameStand();
			break;
		case WinGameState.Substates.Hold1:
			WinGameHold1();
			break;
		case WinGameState.Substates.Colors:
			WinGameColors();
			break;
		case WinGameState.Substates.Hold2:
			WinGameHold2();
			break;
		case WinGameState.Substates.Text2:
			WinGameText2();
			break;
		case WinGameState.Substates.Hold3:
			WinGameHold3();
			break;
		case WinGameState.Substates.NoObjects:
			WinGameNoObjects();
			break;
		case WinGameState.Substates.Credits:
			WinGameCredits();
			break;
		}
		void WinGameColors()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.WinGame.Timer, "_state.WinGame.Timer");
			_state.WinGame.Timer--;
			if (_state.WinGame.Timer == 0)
			{
				_state.WinGame.Substate = WinGameState.Substates.Hold2;
				_state.WinGame.Timer = 131;
				Game.Sound.PlaySong(SongId.Ending, SongStream.MainSong, true);
			}
		}
		void WinGameCredits()
		{
			if (_credits == null)
			{
				throw new Exception();
			}
			ReadOnlySpan<TextBox> readOnlySpan = new TextBox[2] { _textBox1, _textBox2 };
			ReadOnlySpan<int> readOnlySpan2 = ((ReadOnlySpan<int>)new int[] { 4, 2, 8, 1 });
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				TextBox textBox = readOnlySpan[i];
				if (textBox != null)
				{
					int num = 240 - readOnlySpan2[i];
					textBox.SetY(_credits.GetTop() - num);
					if (textBox.GetY() + textBox.GetHeight() <= 0)
					{
						switch (i)
						{
						case 0:
							_textBox1 = null;
							break;
						case 1:
							_textBox2 = null;
							break;
						}
					}
				}
			}
			_credits.Update();
			if (_credits.IsDone())
			{
				if (IsButtonPressing(GameButton.Start))
				{
					_credits = null;
					Game.Link = null;
					DeleteObjects();
					_submenuOffsetY = 0;
					_statusBarVisible = false;
					_statusBar.EnableFeatures(StatusBarFeatures.All, true);
					Profile.Quest = 1;
					Profile.Items[ItemSlot.HeartContainers] = 3;
					Profile.Items[ItemSlot.MaxBombs] = 8;
					SaveFolder.SaveProfiles();
					Game.Sound.StopAll();
					GotoFileMenu();
				}
			}
			else
			{
				int num2 = _credits.GetTop() - 240;
				int num3 = num2 + 64;
				_submenuOffsetY = ((num3 > 0) ? num2 : (-64));
			}
		}
		void WinGameHold1()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.WinGame.Timer, "_state.WinGame.Timer");
			_state.WinGame.NpcVisual = WinGameState.NpcVisualState.Lift;
			_state.WinGame.Timer--;
			if (_state.WinGame.Timer == 0)
			{
				_state.WinGame.Substate = WinGameState.Substates.Colors;
				_state.WinGame.Timer = 127;
			}
		}
		void WinGameHold2()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.WinGame.Timer, "_state.WinGame.Timer");
			_state.WinGame.Timer--;
			if (_state.WinGame.Timer == 0)
			{
				_state.WinGame.Substate = WinGameState.Substates.Text2;
				_textBox2 = new TextBox(Game, WinGameStr2.ToArray(), 8);
				_textBox2.SetY(168);
			}
		}
		void WinGameHold3()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.WinGame.Timer, "_state.WinGame.Timer");
			_state.WinGame.Timer--;
			if (_state.WinGame.Timer == 0)
			{
				_state.WinGame.Substate = WinGameState.Substates.NoObjects;
				_state.WinGame.Timer = 32;
			}
		}
		void WinGameNoObjects()
		{
			_state.WinGame.NpcVisual = WinGameState.NpcVisualState.None;
			_state.WinGame.Timer--;
			if (_state.WinGame.Timer == 0)
			{
				_credits = new CreditsType(Game);
				_state.WinGame.Substate = WinGameState.Substates.Credits;
			}
		}
		void WinGameStand()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.WinGame.Timer, "_state.WinGame.Timer");
			_state.WinGame.Timer--;
			if (_state.WinGame.Timer == 0)
			{
				_state.WinGame.Substate = WinGameState.Substates.Hold1;
				_state.WinGame.Timer = 64;
			}
		}
		void WinGameStart()
		{
			ArgumentOutOfRangeException.ThrowIfNegative(_state.WinGame.Timer, "_state.WinGame.Timer");
			if (_state.WinGame.Timer > 0)
			{
				_state.WinGame.Timer--;
			}
			else if (_state.WinGame.Left == 128)
			{
				_state.WinGame.Substate = WinGameState.Substates.Text1;
				_statusBar.EnableFeatures(StatusBarFeatures.EquipmentAndMap, false);
				_textBox1 = new TextBox(Game, _winGameStr1);
			}
			else if (_state.WinGame.StepTimer == 0)
			{
				_state.WinGame.Left += 8;
				_state.WinGame.Right -= 8;
				_state.WinGame.StepTimer = 4;
			}
			else
			{
				_state.WinGame.StepTimer--;
			}
		}
		void WinGameText1()
		{
			_textBox1.Update();
			if (_textBox1.IsDone())
			{
				_state.WinGame.Substate = WinGameState.Substates.Stand;
				_state.WinGame.Timer = 76;
			}
		}
		void WinGameText2()
		{
			if (_textBox2 == null)
			{
				throw new Exception();
			}
			_textBox2.Update();
			if (_textBox2.IsDone())
			{
				_state.WinGame.Substate = WinGameState.Substates.Hold3;
				_state.WinGame.Timer = 129;
			}
		}
	}

	private void DrawWinGame()
	{
		uint backColor;
		using (Graphics.SetClip(0, 0, 256, 240))
		{
			if (_state.WinGame.Substate == WinGameState.Substates.Colors)
			{
				ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 104, 168 });
				int index = _state.WinGame.Timer & 3;
				int sysColor = readOnlySpan[index];
				ClearScreen(sysColor);
				backColor = Graphics.GetSystemColor(sysColor);
			}
			else
			{
				ClearScreen();
				backColor = 4278190080u;
			}
		}
		_statusBar.Draw(_submenuOffsetY, backColor);
		if (_state.WinGame.Substate == WinGameState.Substates.Start)
		{
			int left = _state.WinGame.Left;
			int width = _state.WinGame.Right - _state.WinGame.Left;
			using (Graphics.SetClip(left, 64, width, 176))
			{
				DrawRoomNoObjects(SpritePriority.None);
			}
			Game.Link.Draw();
			DrawObjects(out Actor _);
			return;
		}
		ZeldaActor zeldaActor = GetObject<ZeldaActor>(ObjectSlot.Monster1) ?? throw new Exception();
		switch (_state.WinGame.NpcVisual)
		{
		case WinGameState.NpcVisualState.Stand:
			zeldaActor.Draw();
			Game.Link.Draw();
			break;
		case WinGameState.NpcVisualState.Lift:
			DrawZeldaLiftingTriforce(zeldaActor.X, zeldaActor.Y);
			DrawLinkLiftingItem(ItemId.TriforcePiece);
			break;
		}
		_credits?.Draw();
		_textBox1?.Draw();
		_textBox2?.Draw();
	}
}
