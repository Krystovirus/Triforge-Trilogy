using Triforge.Classic;
using Triforge.Zelda1.Art;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

// The game's places for a world in three dimensions (ClassicStage): what was just drawn, each place with its shape.
internal sealed unsafe partial class World
{
    private readonly record struct ShapeKey(int Kind, int Room, int Look);

    [Triforge.Classic.Unkept] private readonly Dictionary<ShapeKey, Task<ClassicPlace>> _shapes = new();
    [Triforge.Classic.Unkept] private readonly List<(int Room, int Map, int X, int Y)> _drawnMaps = new();
    [Triforge.Classic.Unkept] private ClassicPicture? _roomPicture;

    /// <summary>A picture begins: nothing of it is drawn yet.</summary>
    public void BeginPicture() => _drawnMaps.Clear();

    public void Describe(ClassicStage stage)
    {
        stage.Clear();
        bool cave = IsPlayingCave();
        if (_drawnMaps.Count == 0)
            return;
        (stage.HeroX, stage.HeroZ) = (Game.Link.X + 8, Game.Link.Y + 16 - TileMapBaseY);
        stage.Shown = true;
        stage.FromSide = !IsOverworld() && IsUWCellar(CurRoomId);
        stage.Roofed = !IsOverworld() && !cave && !stage.FromSide;
        stage.Curtain = _submenu != 0 ? TileMapBaseY + _submenuOffsetY : 0;
        if (_curMode == GameMode.Unfurl) stage.Fade = Math.Clamp((_state.Unfurl.Right - _state.Unfurl.Left) / (float)TileMapWidth, 0, 1);
        else if (_curMode == GameMode.EndLevel && _state.EndLevel.Substate >= EndLevelState.Substates.Furl) stage.Fade = Math.Clamp((_state.EndLevel.Right - _state.EndLevel.Left) / (float)TileMapWidth, 0, 1);
        else if (_curMode == GameMode.Death && _state.Death.Substate >= DeathState.Substates.Turn)
            (stage.Red, stage.Fade) = (1, _state.Death.Substate == DeathState.Substates.Turn ? 1 : _state.Death.Substate == DeathState.Substates.Fade ? _state.Death.Step / 4f : 0);
        if (stage.FromSide) Cellar(stage);
        else if (IsOverworld() && !cave) Outside(stage);
        else if (Open) OneDungeon(stage);
        else foreach (var (room, map, x, y) in _drawnMaps)
        {
            if (cave) { stage.Places.Add((CaveShape(room, map).Result, x, y, 1)); continue; }
            float light = _curMode == GameMode.Scroll ? 1 - 0.62f * Math.Min(1, Math.Abs(x) / (float)TileMapWidth) : 1;
            stage.Places.Add((RoomShapeOf(room, map, null), x, y, light));
        }
    }

    // The line the ground is at where someone goes down into it: the end of the opening he is in.
    private int GroundLine(int x, int y)
    {
        int col = Math.Clamp(x / 16 * 2, 0, Columns - 1), row = Math.Clamp((y - TileMapBaseY) / 16, 0, Rows / 2 - 1);
        for (int r = row; r >= Math.Max(0, row - 1); r--)
            if (_tileMaps[_curTileMapIndex].Refs(r * 2, col) is 0x24 or 0xF3 or >= 0x70 and <= 0x73) return TileMapBaseY + r * 16 + 16;
        return y + 8;
    }

    // ---- outside: the place, and those around it

    private void Outside(ClassicStage stage)
    {
        var taken = new HashSet<(int, int)>();
        foreach (var (room, map, x, y) in _drawnMaps)
        {
            for (int i = 0; i < _landTiles.Length; i++) _landTiles[i] = _tileMaps[map].Refs(i);
            stage.Places.Add((LandShapeOf(room >> 4, room & 15, (byte[])_landTiles.Clone()).Result, x, y, 1));
            for (int r = 0; r < Rows; r += 2)
                for (int c = 0; c < Columns; c += 2)
                    if (_landTiles[r * Columns + c] == RoomShape.Void) stage.Hearths.Add((x + c * 8 + 8, y + r * 8 + 16));
            taken.Add((x, y));
        }
        var wanted = new List<(Task<ClassicPlace> Place, int X, int Y)>();
        foreach (var (room, _, x, y) in _drawnMaps)
            for (int r = -1; r <= 1; r++)
                for (int c = -1; c <= 1; c++)
                    if (taken.Add((x + c * TileMapWidth, y + r * TileMapHeight)))
                        wanted.Add((LandShapeOf((room >> 4) + r, (room & 15) + c, null), x + c * TileMapWidth, y + r * TileMapHeight));
        foreach (var (place, x, y) in wanted) stage.Places.Add((place.Result, x, y, 1));
        // those one step further, beside the game
        if (_curMode == GameMode.Play && _shapes.Count(s => !s.Value.IsCompleted) < 2)
            for (int r = -2; r <= 2; r++)
                for (int c = -2; c <= 2; c++)
                    if ((CurRoomId >> 4) + r is >= 0 and < WorldHeight && (CurRoomId & 15) + c is >= 0 and < WorldWidth) LandShapeOf((CurRoomId >> 4) + r, (CurRoomId & 15) + c, null);
    }

    private Task<ClassicPlace> LandShapeOf(int row, int col, byte[]? tiles)
    {
        // past the world's end its last land goes on
        int r = Math.Clamp(row, 0, WorldHeight - 1), c = Math.Clamp(col, 0, WorldWidth - 1), near = MakeRoomId(r, c);
        bool beyond = r != row || c != col;
        tiles ??= beyond ? Beyond(SideRoom(near), row - r, col - c) : SideRoom(near);
        return Shape(new ShapeKey(0, (row + 8) * 64 + col + 8, LandKey(0, tiles).Item2), () =>
        {
            var around = new Dictionary<int, byte[]>();
            if (!beyond)
                for (int y = Math.Max(0, r - 1); y <= Math.Min(WorldHeight - 1, r + 1); y++)
                    for (int x = Math.Max(0, c - 1); x <= Math.Min(WorldWidth - 1, c + 1); x++) around[y << 4 | x] = SideRoom(MakeRoomId(y, x));
            var palettes = Enumerable.Range(0, WorldWidth * WorldHeight).Select(k => (int)_roomAttrs[k].GetOuterPalette()).ToArray();
            var (points, stride) = Graphics.SheetOf(TileSheet.Background);
            return () => new LandArt(k => around.GetValueOrDefault(k), k => palettes[k], points, stride) { Afar = beyond }.MakeShape(near, tiles, col, row);
        });
    }

    private static byte[] Beyond(byte[] tiles, int down, int right)
    {
        var made = new byte[tiles.Length];
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
                made[r * Columns + c] = tiles[(down < 0 ? r & 1 : down > 0 ? Rows - 2 + (r & 1) : r) * Columns + (right < 0 ? c & 1 : right > 0 ? Columns - 2 + (c & 1) : c)];
        return made;
    }

    private Task<ClassicPlace> CaveShape(int room, int map)
    {
        var tiles = new byte[TileMap.Size];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = _tileMaps[map].Refs(i);
        return Shape(new ShapeKey(1, 0, LandKey(0, tiles).Item2), () =>
        {
            var (points, stride) = Graphics.SheetOf(TileSheet.Background);
            return () => new LandArt(_ => null, _ => 3, points, stride) { Cave = true }.MakeShape(0, tiles, 0, 0);
        });
    }

    private Task<ClassicPlace> Shape(ShapeKey key, Func<Func<ClassicPlace>> how)
    {
        if (_shapes.TryGetValue(key, out var made)) return made;
        if (_shapes.Count > 120)
            foreach (var old in _shapes.Keys.Take(60).ToArray()) _shapes.Remove(old);
        var make = how();
        return _shapes[key] = Task.Run(make);
    }

    // ---- a dungeon's room

    private ClassicPlace RoomShapeOf(int room, int map, byte[]? tiles) => RoomShapeMade(room, map, tiles, default).Result;

    // (tiles: of a room that is not the one he is in)
    private Task<ClassicPlace> RoomShapeMade(int room, int map, byte[]? tiles, RoomSides sides)
    {
        bool away = tiles != null;
        if (tiles == null)
        {
            tiles = new byte[TileMap.Size];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = _tileMaps[map].Refs(i);
        }
        var look = new HashCode();
        look.AddBytes(tiles);
        foreach (int p in new[] { (int)_roomAttrs[room].GetOuterPalette(), (int)_roomAttrs[room].GetInnerPalette() }) look.AddBytes(Graphics.GetPalette((Palette)p));
        look.Add(Graphics.IsColoured); look.Add(Graphics.Modern); look.Add(sides);
        var open = new bool[4];
        for (int i = 0; i < 4; i++) look.Add(open[i] = DoorIsOpen(room, i));
        var key = new ShapeKey(2 + _infoBlock.LevelNumber, room, look.ToHashCode());
        if (_shapes.TryGetValue(key, out var made)) return made;
        uint[] picture = PictureOf(room, map, away ? tiles : null);
        return Shape(key, () => () => RoomShape.Make(picture, tiles, open, (room & 15) * TileMapWidth, (room >> 4) * TileMapHeight, sides));
    }

    // The room as it is drawn, without who is in it.
    private uint[] PictureOf(int room, int map, byte[]? tiles = null)
    {
        _roomPicture ??= new ClassicPicture();
        _picturesMade++;
        var (was, signs) = (Graphics.Picture, Graphics.OnSigns);
        (Graphics.Picture, Graphics.OnSigns) = (_roomPicture, false);
        uint[] picture = new uint[TileMapWidth * TileMapHeight];
        try
        {
            _roomPicture.Modern = Graphics.Modern;
            _roomPicture.Unclip();
            (_roomPicture.WorldX, _roomPicture.WorldY) = ((room & 15) * TileMapWidth, (room >> 4) * TileMapHeight - TileMapBaseY);
            _roomPicture.Into = ClassicLayer.Ground;
            _roomPicture.Fill(Colours.Black);
            if (tiles == null) DrawMap(room, map, 0, 0);
            else
            {
                Graphics.DrawImage(_wallsBmp, 0, 0, TileMapWidth, TileMapHeight, 0, TileMapBaseY, _roomAttrs[room].GetOuterPalette(), 0);
                DrawTiles(room, tiles, 0, 0);
                DrawDoors(room, false, 0, 0);
            }
            if (!IsUWCellar(room)) DrawDoors(room, true, 0, 0);
            _roomPicture.Finish();
            Array.Copy(_roomPicture.Pixels, TileMapBaseY * TileMapWidth, picture, 0, picture.Length);
        }
        finally { (Graphics.Picture, Graphics.OnSigns) = (was, signs); }
        return picture;
    }

    // ---- a cellar, seen from its side

    private void Cellar(ClassicStage stage)
    {
        var (room, map, x, _) = _drawnMaps[0];
        var tiles = new byte[TileMap.Size];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = _tileMaps[map].Refs(i);
        var look = new HashCode();
        look.AddBytes(tiles);
        foreach (int p in new[] { (int)_roomAttrs[room].GetOuterPalette(), (int)_roomAttrs[room].GetInnerPalette() }) look.AddBytes(Graphics.GetPalette((Palette)p));
        look.Add(Graphics.IsColoured); look.Add(Graphics.Modern);
        var key = new ShapeKey(100 + _infoBlock.LevelNumber, room, look.ToHashCode());
        if (!_shapes.TryGetValue(key, out var made))
        {
            uint[] picture = PictureOf(room, map);
            made = Shape(key, () => () => CellarOf(picture, tiles));
        }
        stage.Places.Add((made.Result, x, 0, 1));
        // the light of the room over it comes down its ladders
        for (int c = 0; c < Columns; c += 2)
            if (tiles[2 * Columns + c] == RoomShape.Ladder) stage.Lamps.Add((c * 8 + 8, TileMapHeight - 14, 4, 104, 0.85f, 0.95f, 1.15f));
    }

    private static ClassicPlace CellarOf(uint[] picture, byte[] tiles)
    {
        // (the picture is black over its stones: they go on up to the room over it, its ladders too)
        Array.Copy(picture, 16 * TileMapWidth, picture, 0, 16 * TileMapWidth);
        uint ladder = 0;
        int most = -1;
        for (int y = 16; y < TileMapHeight; y++)
            for (int x = 0; x < TileMapWidth; x++)
                if (tiles[y / 8 * Columns + x / 8] == RoomShape.Ladder && picture[y * TileMapWidth + x] is var p && (int)((p & 255) * 3 + (p >> 8 & 255) * 6 + (p >> 16 & 255)) is var light && light > most) (ladder, most) = (p, light);
        // (its stones' colour, two cells by two)
        var colours = new uint[Columns / 2 * (Rows / 2)];
        for (int i = 0; i < colours.Length; i++)
            colours[i] = RoomShape.Quiet(Paint.Dim(RoomShape.Middle(picture, i % (Columns / 2) * 16, i / (Columns / 2) * 16, 16, 16), 1.12f));
        uint ColourAt(int c, int r) => colours[Math.Clamp(r, 2, Rows - 1) / 2 * (Columns / 2) + Math.Clamp(c, 0, Columns - 1) / 2];
        return new SideShape(picture, TileMapWidth, TileMapHeight, (c, r) =>
        {
            if (c < 0 || c >= Columns || r >= Rows) return SideCell.Solid;
            byte tile = tiles[Math.Max(r, 2) * Columns + c];
            return tile == RoomShape.Ladder ? SideCell.Ladder : r >= 2 && tile is RoomShape.Void or RoomShape.Hollow ? SideCell.Open : SideCell.Solid;
        }, (72, 40, 16, 64), 26, 12, 7)
        {
            Brick = ColourAt,
            Rock = Paint.Mix(Paint.Dim(ColourAt(8, 6), 0.8f), Paint.Rgb(104, 86, 78), 0.55f),
        }.Make(0, 0, Ladder());

        // (its own colour; of wood where that is the stones' too, or one would not see it)
        uint Ladder()
        {
            uint own = Paint.Dim(ladder, 0.9f), stone = ColourAt(8, 6);
            int apart = Math.Abs((int)(own & 255) - (int)(stone & 255)) + Math.Abs((int)(own >> 8 & 255) - (int)(stone >> 8 & 255)) + Math.Abs((int)(own >> 16 & 255) - (int)(stone >> 16 & 255));
            int grey = Math.Max((int)(own & 255), Math.Max((int)(own >> 8 & 255), (int)(own >> 16 & 255))) - Math.Min((int)(own & 255), Math.Min((int)(own >> 8 & 255), (int)(own >> 16 & 255)));
            return apart < 70 || grey < 24 ? Paint.Rgb(168, 104, 52) : own;
        }
    }

    // (as DrawDoors tells it)
    private bool DoorIsOpen(int room, int i)
    {
        var dir = i.GetOrdDirection();
        var type = GetUWRoomAttrs(room).GetDoor(i);
        bool open = GetDoorState(room, dir);
        if (type == DoorType.Shutter && _tempShutterRoomId == room && (_tempShutters || _tempShutterDoorDir != 0 && dir == _tempShutterDoorDir)) open = true;
        return type == DoorType.Open || open && type is DoorType.Bombable or DoorType.Key or DoorType.Key2 or DoorType.Shutter && open;
    }
}
