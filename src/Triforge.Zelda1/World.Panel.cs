using System.Numerics;
using Triforge.Classic;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

// What the panel beside the game shows: the counters, the items as large pictures, and the map made of the places themselves,
// a quarter of their size, where the player has been.
internal sealed unsafe partial class World
{
    private const int MapScale = 4, MapRoomW = TileMapWidth / MapScale, MapRoomH = TileMapHeight / MapScale;
    private const int DungeonSide = 8, DungeonFirstColumn = 4;

    [Triforge.Classic.Unkept] private readonly Dictionary<SideKey, uint[]> _mapRooms = new();
    [Triforge.Classic.Unkept] private ClassicImage? _map, _rupeePicture, _bombPicture, _keyPicture;
    [Triforge.Classic.Unkept] private long _mapOf = -1;
    [Triforge.Classic.Unkept] private int _mapVersion;

    /// <summary>The dungeon's number, 0 outside.</summary>
    public int Level => IsOverworld() ? 0 : _infoBlock.LevelNumber;

    /// <summary>The end is being shown.</summary>
    public bool IsWon => _curMode == GameMode.WinGame;

    /// <summary>How many places of the overworld the player was in.</summary>
    public int PlacesSeen
    {
        get
        {
            int seen = 0;
            foreach (var room in Profile.RoomFlags)
                if (room.VisitState && room.RoomMap == RoomMap.Overworld) seen++;
            return seen;
        }
    }

    /// <summary>What to show now; null before the first place is there. The pictures are made while the player plays, when the place's colours are its own.</summary>
    public ClassicPanel? MakePanel()
    {
        if (Game.Link == null || Profile == null)
            return null;
        bool shows = _curMode == GameMode.Play && !_brightenRoom && Graphics.IsColoured;
        if (_rupeePicture == null && !shows)
            return null;
        if (!shows && _panel != null)
        {
            _panel.Hearts = Profile.Hearts;
            return _panel;
        }
        return _panel = NewPanel();
    }

    [Triforge.Classic.Unkept] private ClassicPanel? _panel;
    public static bool WantsMarks;

    private ClassicPanel NewPanel()
    {
        var profile = Profile;
        int most = GetItem(ItemSlot.HeartContainers);
        var panel = new ClassicPanel
        {
            Hearts = profile.Hearts, MostHearts = most,
            Rupees = GetItem(ItemSlot.Rupees), Keys = GetItem(ItemSlot.Keys), AnyKey = GetItem(ItemSlot.MagicKey) != 0,
            Bombs = GetItem(ItemSlot.Bombs), MostBombs = GetItem(ItemSlot.MaxBombs),
            RupeePicture = _rupeePicture ??= ItemPicture(ItemId.Rupee), BombPicture = _bombPicture ??= ItemPicture(ItemId.Bomb), KeyPicture = _keyPicture ??= ItemPicture(ItemId.Key),
            Level = Level,
            Triforce = BitOperations.PopCount((uint)GetItem(ItemSlot.TriforcePieces)), TriforcePieces = GetItem(ItemSlot.TriforcePieces),
            HasMap = !IsOverworld() && HasCurrentMap(), HasCompass = !IsOverworld() && HasCurrentCompass(),
            Items = Menu.PanelItems().ToList(),
            Gear = Gear().ToList(),
        };
        int room = CurRoomId;
        if (IsOverworld())
        {
            panel.MapX = ((room & 15) + (Game.Link.X + 8) / (float)TileMapWidth) / WorldWidth;
            panel.MapY = ((room >> 4) + (Game.Link.Y + 8 - TileMapBaseY) / (float)TileMapHeight) / WorldHeight;
            panel.Seen = new bool[WorldWidth * WorldHeight];
            foreach (var f in profile.RoomFlags)
                if (f.VisitState && f.RoomMap == RoomMap.Overworld)
                    panel.Seen[f.RoomY * WorldWidth + f.RoomX] = true;
        }
        else
        {
            int col = ((room & 15) + _infoBlock.DrawnMapOffset & 15) - DungeonFirstColumn;
            panel.MapX = (col + 0.5f) / DungeonSide;
            panel.MapY = ((room >> 4) + 0.5f) / DungeonSide;
            if (!IsUWMain(room))
                panel.MapX = -1;   // (in a cellar: nowhere on it)
        }
        panel.Map = MakeMap();
        panel.MapVersion = _mapVersion;
        // (in a cave or a cellar the map is the one of before, and so are its marks)
        if (WantsMarks) panel.Marks = IsPlayingCave() || !IsOverworld() && !IsUWMain(CurRoomId) ? _panel?.Marks ?? [] : Marks();
        return panel;
    }

    private IEnumerable<ClassicItem> Gear()
    {
        foreach (var slot in new[] { ItemSlot.Sword, ItemSlot.MagicShield, ItemSlot.Ring, ItemSlot.Bracelet, ItemSlot.Raft, ItemSlot.Ladder, ItemSlot.Book, ItemSlot.MagicKey })
            if (GetItem(slot) is > 0 and var value)
                yield return new ClassicItem((int)slot, ItemPicture(slot == ItemSlot.MagicShield ? ItemId.MagicShield : GlobalFunctions.ItemValueToItemId(slot, value)), null, false, false);
        if (!IsOverworld() && HasCurrentMap()) yield return new ClassicItem((int)ItemSlot.Map, ItemPicture(ItemId.Map), null, false, false);
        if (!IsOverworld() && HasCurrentCompass()) yield return new ClassicItem((int)ItemSlot.Compass, ItemPicture(ItemId.Compass), null, false, false);
    }

    /// <summary>An item's picture alone, 16 x 16, nothing behind it.</summary>
    public ClassicImage ItemPicture(ItemId item)
    {
        const int side = 16;
        var shown = Graphics.Picture;
        var own = Graphics.Picture = new ClassicPicture();
        try { GlobalFunctions.DrawItemWide(Game, item, 0, 0); }
        finally { Graphics.Picture = shown; }
        own.Modern = shown.Modern;
        own.Finish();   // (it was drawn on the characters' layer)
        var made = new uint[side * side];
        for (int y = 0; y < side; y++)
            own.Pixels.AsSpan((y + 1) * own.Width, side).CopyTo(made.AsSpan(y * side));   // (sprites are a line lower)
        return new ClassicImage(side, side, made);
    }

    private ClassicImage? MakeMap()
    {
        // the rooms there are on it, and what the player did there: the same as before, the same picture
        bool outside = IsOverworld();
        long now = outside ? 1 : 2 + _infoBlock.LevelNumber;
        now = (now * 31 + Profile.Quest) * 2 + (Graphics.Modern ? 1 : 0);
        if (!outside)
            now = now * 4 + (HasCurrentMap() ? 1 : 0) + (HasCurrentCompass() ? 2 : 0);
        var rooms = Profile.RoomFlags.Where(f => f.RoomMap == _currentRoomMap && f.VisitState).ToDictionary(f => f.RoomY << 4 | f.RoomX);
        foreach (var (id, f) in rooms)
            now = now * 1000003 + id * 8 + (f.SecretState ? 1 : 0) + (f.ShortcutState ? 2 : 0) + (f.ItemState ? 4 : 0);
        if (IsPlayingCave() || !outside && !IsUWMain(CurRoomId))
            return _map;   // (its tiles are not the ones to draw with now: the map as it was)
        bool painted = outside && Graphics.Modern && PaintMapAhead(rooms.Keys);
        if (now == _mapOf && !painted)
            return _map;
        _mapOf = now;
        _mapVersion++;

        int across = outside ? WorldWidth : DungeonSide, down = outside ? WorldHeight : DungeonSide;
        var picture = new ClassicImage(across * MapRoomW, down * MapRoomH, new uint[across * MapRoomW * down * MapRoomH]);
        for (int row = 0; row < down; row++)
            for (int c = 0; c < across; c++)
            {
                int room = row << 4 | (outside ? c : c + DungeonFirstColumn - _infoBlock.DrawnMapOffset & 15);
                bool drawn = outside || (_infoBlock.DrawnMap[c + DungeonFirstColumn] << row & 0x80) != 0;
                if (drawn && rooms.ContainsKey(room) && (outside || IsUWMain(room)))
                    Put(picture, c, row, SmallRoom(room));
                else if (drawn && !outside && HasCurrentMap())
                    Box(picture, c, row, 0xff8a4a1a);
                if (drawn && !outside && HasCurrentCompass() && room == _infoBlock.TriforceRoomId && !GotItem(room))
                    Box(picture, c, row, 0xff28b8f8, small: true);
            }
        return _map = picture;
    }

    private uint[] SmallRoom(int room)
    {
        var flags = GetRoomFlags(room);
        var key = new SideKey(_currentRoomMap, _infoBlock.LevelNumber, Profile.Quest, room, flags.SecretState, flags.ShortcutState);
        if (Graphics.Modern && _mapLand.TryGetValue(key, out var made) || _mapRooms.TryGetValue(key, out made))
            return made;
        var shown = Graphics.Picture;
        var own = Graphics.Picture = new ClassicPicture();
        try
        {
            if (!IsOverworld())
                Graphics.DrawImage(_wallsBmp, 0, 0, TileMapWidth, TileMapHeight, 0, TileMapBaseY, _roomAttrs[room].GetOuterPalette(), 0);
            DrawTiles(room, SideRoom(room), 0, 0);
            if (!IsOverworld())
            {
                DrawDoors(room, false, 0, 0);
                DrawDoors(room, true, 0, 0);
            }
        }
        finally { Graphics.Picture = shown; }
        return _mapRooms[key] = Smaller(own.Pixels, own.Width, TileMapBaseY);
    }

    // The places as they are painted anew, for the map: one after the other beside the game; until its own is there, a place shows its tiles.
    [Triforge.Classic.Unkept] private readonly Dictionary<SideKey, uint[]> _mapLand = new();
    [Triforge.Classic.Unkept] private Task<(SideKey Key, uint[] Picture)>? _mapAhead;

    // Whether another one is there.
    private bool PaintMapAhead(IEnumerable<int> rooms)
    {
        if (_mapAhead is { IsCompleted: false })
            return false;
        bool made = _mapAhead is { IsCompletedSuccessfully: true };
        if (made)
            _mapLand[_mapAhead!.Result.Key] = _mapAhead.Result.Picture;
        _mapAhead = null;
        foreach (int room in rooms)
        {
            var flags = GetRoomFlags(room);
            var key = new SideKey(_currentRoomMap, _infoBlock.LevelNumber, Profile.Quest, room, flags.SecretState, flags.ShortcutState);
            if (_mapLand.ContainsKey(key))
                continue;
            var make = LandOf(room);
            _mapAhead = Task.Run(() => (key, Smaller(make(), TileMapWidth, 0)));
            break;
        }
        return made;
    }

    // A place's picture made small: the mean of each square of its points.
    private static uint[] Smaller(uint[] of, int stride, int top)
    {
        var made = new uint[MapRoomW * MapRoomH];
        for (int y = 0; y < MapRoomH; y++)
            for (int x = 0; x < MapRoomW; x++)
            {
                uint r = 0, g = 0, b = 0;
                for (int j = 0; j < MapScale; j++)
                    for (int i = 0; i < MapScale; i++)
                    {
                        uint c = of[(top + y * MapScale + j) * stride + x * MapScale + i];
                        (r, g, b) = (r + (c & 255), g + (c >> 8 & 255), b + (c >> 16 & 255));
                    }
                const uint n = MapScale * MapScale;
                made[y * MapRoomW + x] = 0xff000000 | b / n << 16 | g / n << 8 | r / n;
            }
        return made;
    }

    private static void Put(ClassicImage on, int col, int row, uint[] room)
    {
        for (int y = 0; y < MapRoomH; y++)
            room.AsSpan(y * MapRoomW, MapRoomW).CopyTo(on.Pixels.AsSpan((row * MapRoomH + y) * on.Width + col * MapRoomW));
    }

    // A room known only by the dungeon's map, or (small) the place the compass shows.
    private static void Box(ClassicImage on, int col, int row, uint colour, bool small = false)
    {
        int inX = small ? MapRoomW / 2 - 5 : 3, inY = small ? MapRoomH / 2 - 5 : 3;
        for (int y = inY; y < MapRoomH - inY; y++)
            on.Pixels.AsSpan((row * MapRoomH + y) * on.Width + col * MapRoomW + inX, MapRoomW - 2 * inX).Fill(colour);
    }
}
