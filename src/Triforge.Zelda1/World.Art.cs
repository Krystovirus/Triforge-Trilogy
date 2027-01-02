using Triforge.Classic;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Art;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

// The new pictures of the places (Art), in place of the original's tiles.
internal sealed unsafe partial class World
{
    [Triforge.Classic.Unkept] private LandArt? _land;
    [Triforge.Classic.Unkept] private readonly Dictionary<(int Room, int Tiles), uint[]> _landPictures = new();
    [Triforge.Classic.Unkept] private readonly byte[] _landTiles = new byte[TileMap.Size];

    /// <summary>Where the picture's first point is in the world (as a place scrolls into the next, on the one that comes).</summary>
    public (int X, int Y) Origin => ((CurRoomId & 15) * TileMapWidth - (_curMode == GameMode.Scroll ? _state.Scroll.OffsetX : 0),
        (CurRoomId >> 4) * TileMapHeight - TileMapBaseY - (_curMode == GameMode.Scroll ? _state.Scroll.OffsetY : 0));

    /// <summary>What the light and the water need to know of the picture just drawn.</summary>
    public void Describe(ClassicScene scene)
    {
        scene.Clear();
        bool cave = IsPlayingCave(), cellar = !IsOverworld() && IsUWCellar(CurRoomId);
        bool played = _curMode is GameMode.Play or GameMode.Scroll or GameMode.Leave or GameMode.Enter or GameMode.PlayCave or GameMode.PlayCellar or GameMode.PlayShortcuts or GameMode.Stairs or GameMode.EndLevel;
        if (!played || _submenu != 0)
            return;
        scene.Shown = true;
        scene.Outdoors = IsOverworld() && !cave;
        scene.Place = (IsOverworld() ? 0 : _infoBlock.LevelNumber) * 256 + (cave ? 0x8000 : 0) + (IsOverworld() ? 0 : 1);
        if (scene.Outdoors)
        {
            scene.Water = WaterAt;
            scene.WaterColours.Add(LandArt.WaterColour);
        }
        else if (!cave && !cellar)
            scene.Water = DungeonWaterAt;
        var link = Game.Link;
        if (_curMode == GameMode.Scroll)
            return;
        scene.Feet.Add((link.X + 8, link.Y + 16));
        foreach (var one in _objects)
            if (one is { IsDeleted: false } and not (IBlocksPlayer or ItemObjActor) && one.ObjType is > ObjType.None and < ObjType.PersonEnd)
                scene.Feet.Add((one.X + 8, one.Y + 16));
        if (scene.Outdoors)
            return;
        // a dungeon: half-dark, a light around the hero; its dark rooms, nearly none until the candle burns
        bool dark = IsUWMain(CurRoomId) && !cave && !cellar && _darkRoomFadeStep > 0;
        scene.Ambient = dark && !Open ? 0.35f : cave ? 0.55f : cellar ? 0.5f : 0.66f;
        scene.Lights.Add((link.X + 8, link.Y + 8, dark ? 60 : 96, dark ? 0.8f : 1f));
        foreach (var one in _objects)
            if (one is { IsDeleted: false } and (FireActor or StandingFireActor or GuardFireActor))
                scene.Lights.Add((one.X + 8, one.Y + 8, 88, 1f));
    }

    /// <summary>A place outside (0x00 to 0x7F), the dungeon of that number (0x101 to 0x109), a cellar (from 0x200) or a room (from 0x400) of the dungeon he is in. For the tests.</summary>
    public void Visit(int place)
    {
        if (place >= 0x400)   // (that room of the dungeon he is in, come to from its left)
        {
            (Game.Link.X, Game.Link.Y, Game.Link.Facing) = (0xF0, 0x8D, Direction.Right);
            GotoScroll(Direction.Right, (place & 127) - 1);
        }
        else if (place >= 0x200)   // (the cellar of that number of the dungeon he is in)
        {
            var cellars = Enumerable.Range(0, _roomAttrs.Length).Where(r => IsUWCellar(r)).ToArray();
            LoadRoom(cellars[(place & 255) % cellars.Length], 0);
            (Game.Link.X, Game.Link.Y, Game.Link.Facing, _state.PlayCellar.TargetY) = (0x30, 0x44, Direction.Down, 0x60);
            (_state.PlayCellar.Substate, _state.PlayCellar.FadeTimer, _state.PlayCellar.FadeStep, _curMode) = (PlayCellarState.Substates.FadeIn, 35, 3, GameMode.InitPlayCellar);
        }
        else if (place > 0x100) GotoLoadLevel(place & 15, false);
        else LoadOverworldRoom(place & 15, place >> 4);
    }

    // The water of a dungeon's room.
    private const int DungeonWater = 0xF4;

    private int DungeonWaterAt(int x, int y)
    {
        x -= (CurRoomId & 15) * TileMapWidth;
        y -= (CurRoomId >> 4) * TileMapHeight;
        return x is >= 32 and < TileMapWidth - 32 && y is >= 32 and < TileMapHeight - 32 && _tileMaps[_curTileMapIndex].Refs(y / 8 * Columns + x / 8) == DungeonWater ? 2 : 0;
    }

    /// <summary>The whole land outside, four points for each place's side, for the counters.</summary>
    public void DrawSmallMap(int x, int y)
    {
        if (_smallMap == null)
        {
            const int w = WorldWidth * 4, h = WorldHeight * 4;
            _smallMap = new uint[w * h];
            for (int at = 0; at < w * h; at++)
            {
                int mx = at % w, my = at / w, room = MakeRoomId(my / 4, mx / 4), r = (my % 4 * 2 + 1) * Rows / 8, c = (mx % 4 * 2 + 1) * Columns / 8;
                _smallMap[at] = LandArt.MapColour(SideRoom(room)[r * Columns + c], (int)_roomAttrs[room].GetOuterPalette());
            }
        }
        Graphics.Picture.Into = ClassicLayer.Sign;
        Graphics.Picture.Lay(_smallMap, WorldWidth * 4, WorldHeight * 4, x, y);
    }

    [Triforge.Classic.Unkept] private uint[]? _smallMap;

    // The water at a point of the world outside: a whole tile of it only (its edges are found by their colour).
    private int WaterAt(int x, int y)
    {
        // (past the world's end, its last tiles go on: DrawLandEdge)
        if (x < 0 || x >= WorldWidth * TileMapWidth) x = x < 0 ? x & 15 : WorldWidth * TileMapWidth - 16 + (x & 15);
        if (y < 0) y &= 15;
        y = Math.Min(y, WorldHeight * TileMapHeight - 1);
        int room = MakeRoomId(y / TileMapHeight, x / TileMapWidth), at = y % TileMapHeight / 8 * Columns + x % TileMapWidth / 8;
        int tile = room == CurRoomId ? _tileMaps[_curTileMapIndex].Refs(at) : SideRoom(room)[at];
        return LandArt.WholeWater(tile) ? 2 : 0;
    }

    /// <summary>The game is at another moment (Zelda1Game.GiveState).</summary>
    public void TakenUp()
    {
        (_gameMenu, _nextGameMenu, _land) = (null, null, null);
        _mapOf = -1;
    }

    /// <summary>A place outside, painted anew; false: the original's look is wanted, or it is no such place.</summary>
    private bool DrawLand(int room, TileMap map, int offsetX, int offsetY)
    {
        if (!Graphics.Modern || !IsOverworld() || IsPlayingCave())
            return false;
        for (int i = 0; i < _landTiles.Length; i++)
            _landTiles[i] = map.Refs(i);
        return DrawLand(room, _landTiles, offsetX, offsetY);
    }

    /// <summary>Behind the counters, the land goes on: the place above this one, a little dark. False: nothing of it there (they are on black).</summary>
    public bool DrawAbove(int offsetY)
    {
        if (!Graphics.Modern || offsetY != 0 || !IsOverworld() || !(_curMode is GameMode.Play && _submenu == 0 || _curMode is GameMode.Scroll or GameMode.Leave or GameMode.Enter or GameMode.Stairs or GameMode.EndLevel or GameMode.Unfurl or GameMode.Death))
            return false;
        if (_curMode == GameMode.Unfurl && _state.Unfurl.Substate == UnfurlState.Substates.Start || _curMode == GameMode.Death && _state.Death.Substate >= DeathState.Substates.GameOver)
            return false;   // (dark, as the picture under it)
        if (_curMode == GameMode.Scroll && _state.Scroll.Substate is ScrollState.Substates.Scroll or ScrollState.Substates.FadeOut)
        {
            // it goes along with the picture under it: the two places last, for in a maze their neighbours are not each other's
            ref var scroll = ref _state.Scroll;
            var (oldX, oldY) = (scroll.OffsetX + scroll.OldMapToNewMapDistX, scroll.OffsetY + scroll.OldMapToNewMapDistY);
            foreach (int way in (ReadOnlySpan<int>)[-1, 1, 0])
                for (int down = -1; down <= 0; down++)   // (0: a place that comes or goes up passes behind the counters)
                {
                    DrawLandRow(scroll.OldRoomId, way, down, oldX, oldY);
                    DrawLandRow(CurRoomId, way, down, scroll.OffsetX, scroll.OffsetY);
                }
        }
        else
            for (int way = -1; way <= 1; way++)
                DrawLandRow(CurRoomId, way, -1, 0, 0);
        if (_curMode == GameMode.Unfurl)
        {
            // (the curtain that opens on the place opens on this too: as wide as Graphics.SetClip has it)
            int left = _state.Unfurl.Left * Graphics.Picture.Width / TileMapWidth, open = (_state.Unfurl.Right - _state.Unfurl.Left) * Graphics.Picture.Width / TileMapWidth;
            Graphics.Picture.Dim(-Graphics.Side, 0, left, TileMapBaseY, 0);
            Graphics.Picture.Dim(left + open - Graphics.Side, 0, Graphics.Picture.Width - left - open, TileMapBaseY, 0);
        }
        FadeLand(0, TileMapBaseY);
        if (!Graphics.CountersAway) Graphics.Picture.Dim(-Graphics.Side, 0, 256 + 2 * Graphics.Side, TileMapBaseY, 150);
        return true;
    }

    // Link falls: the land painted anew turns red, then dark, as the original's colours do (DieWait1, DieFade).
    private void FadeLand(int y, int height)
    {
        if (!Graphics.Modern || !IsOverworld() || _curMode != GameMode.Death || _state.Death.Substate < DeathState.Substates.Turn)
            return;
        int left = _state.Death.Substate == DeathState.Substates.Turn ? 4 : _state.Death.Substate == DeathState.Substates.Fade ? _state.Death.Step : 0;
        Graphics.Picture.Redden(-Graphics.Side, y, TileMapWidth + 2 * Graphics.Side, height, 48 * left);
    }

    // The land one place to a side and so many down from that place, which is drawn at that point.
    private void DrawLandRow(int from, int way, int down, int x, int y)
    {
        int row = (from >> 4) + down, col = (from & 15) + way;
        (x, y) = (x + way * TileMapWidth, y + down * TileMapHeight);
        if (x >= TileMapWidth + Graphics.Side || x + TileMapWidth <= -Graphics.Side || y >= 0 || y + TileMapHeight + TileMapBaseY <= 0)
            return;
        if (row >= 0 && col is >= 0 and < WorldWidth) DrawLand(MakeRoomId(row, col), SideRoom(MakeRoomId(row, col)), x, y);
        else DrawLandEdge(row, Math.Clamp(col, 0, WorldWidth - 1), x, y);
    }

    // Past the world's end: the land of its last row goes on (nobody goes there).
    private void DrawLandEdge(int row, int col, int offsetX, int offsetY)
    {
        int near = MakeRoomId(Math.Clamp(row, 0, WorldHeight - 1), col);
        var tiles = SideRoom(near);
        var made = new byte[tiles.Length];
        bool above = row < 0;
        int side = offsetX < 0 ? 0 : Columns - 2;
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
                made[r * Columns + c] = above ? tiles[(r & 1) * Columns + c] : tiles[r * Columns + side + (c & 1)];
        DrawLand(1000 + near * 4 + (above ? 1 : 0) + (offsetX < 0 ? 2 : 0), made, offsetX, offsetY);
    }

    private static (int, int) LandKey(int room, byte[] tiles)
    {
        var hash = new HashCode();
        hash.AddBytes(tiles);
        return (room, hash.ToHashCode());
    }

    // The places around, painted while Link is not there yet: one at a time, beside the game, from what is known of them now.
    [Triforge.Classic.Unkept] private Task<((int, int) Key, uint[] Picture)>? _landAhead;

    private void PaintAhead()
    {
        if (_land == null || _landAhead is { IsCompleted: false } || _landPictures.Count > 90) return;
        if (_landAhead is { IsFaulted: true }) _landAhead = null;
        int row = CurRoomId >> 4, col = CurRoomId & 15;
        for (int r = row - 2; r <= row + 1; r++)
            for (int c = col - 2; c <= col + 2; c++)
            {
                if (r is < 0 or >= WorldHeight || c is < 0 or >= WorldWidth) continue;
                int room = MakeRoomId(r, c);
                var tiles = SideRoom(room);
                var key = LandKey(room, tiles);
                if (_landPictures.ContainsKey(key)) continue;
                var make = LandOf(room);
                _landAhead = Task.Run(() => (key, make()));
                return;
            }
    }

    // What paints a place, from what is known now of it and of those around it: to be run beside the game.
    private Func<uint[]> LandOf(int room)
    {
        int r = room >> 4, c = room & 15;
        var around = new Dictionary<int, byte[]>();
        for (int y = Math.Max(0, r - 1); y <= Math.Min(WorldHeight - 1, r + 1); y++)
            for (int x = Math.Max(0, c - 1); x <= Math.Min(WorldWidth - 1, c + 1); x++)
                around[y << 4 | x] = SideRoom(MakeRoomId(y, x));
        var palettes = around.Keys.ToDictionary(k => k, k => (int)_roomAttrs[k].GetOuterPalette());
        var (points, stride) = Graphics.SheetOf(TileSheet.Background);
        return () => new LandArt(k => around.GetValueOrDefault(k), k => palettes.GetValueOrDefault(k), points, stride).Make(room, around[room]);
    }

    private bool DrawLand(int room, byte[] tiles, int offsetX, int offsetY)
    {
        if (!Graphics.Modern || !IsOverworld())
            return false;
        if (Graphics.Picture.KeepCards)   // (its shape is shown, not its picture: World.Stage)
            return true;
        var key = LandKey(room, tiles);
        if (_landAhead is { IsCompletedSuccessfully: true } made)
        {
            _landPictures[made.Result.Key] = made.Result.Picture;
            _landAhead = null;
        }
        if (!_landPictures.TryGetValue(key, out var picture))
        {
            if (_land == null)
            {
                var (points, stride) = Graphics.SheetOf(TileSheet.Background);
                _land = new LandArt(SideRoom, r => (int)_roomAttrs[r].GetOuterPalette(), points, stride);
            }
            if (_landPictures.Count > 96)
                _landPictures.Clear();
            _landPictures[key] = picture = _land.Make(room >= 1000 ? (room - 1000) / 4 : room, tiles);
        }
        PaintAhead();
        Graphics.Picture.Into = Classic.ClassicLayer.Ground;
        Graphics.Picture.Lay(picture, TileMapWidth, TileMapHeight, offsetX, TileMapBaseY + offsetY, !Graphics.IsColoured);
        return true;
    }
}
