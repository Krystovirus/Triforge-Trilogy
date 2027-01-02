using Triforge.Classic;
using Triforge.Zelda1.Art;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

// A dungeon as one place (the mod menu's "Open dungeons", with the world in three dimensions): the rooms he has been in stay there around the one he is in,
// the walls between two of them are cut where a way is open, and the eye goes with him. The game itself is the cartridge's: one room is alive at a time.
internal sealed unsafe partial class World
{
    public static bool OpenDungeons;

    private const float FarLight = 0.5f;    // of a room beside his
    private const float DarkLight = 0.045f;  // of one with no light in it, but for what he carries
    private const int FarRow = 2;           // how many rooms up one sees

    [Triforge.Classic.Unkept] private readonly Dictionary<int, float> _roomLight = new();
    [Triforge.Classic.Unkept] private readonly Dictionary<int, ClassicPlace> _roomNow = new();
    [Triforge.Classic.Unkept] private float _eyeX, _eyeZ;
    [Triforge.Classic.Unkept] private int _eyeIn = -1, _picturesMade;

    private bool Open => OpenDungeons && _infoBlock.LevelNumber != 0 && IsUWMain(CurRoomId);

    // From one room over into the next: at once as far as he stays where he is, then as he walks.
    private void WalkOver()
    {
        ref var s = ref _state.Scroll;
        var limits = Actors.Link.PlayerLimits;
        bool across = s.SpeedX != 0;
        int speed = Math.Sign(across ? s.SpeedX : s.SpeedY), at = across ? Game.Link.X : Game.Link.Y, end = across ? limits[speed < 0 ? 1 : 0] : limits[speed < 0 ? 3 : 2];
        int left = Math.Abs(across ? s.OffsetX : s.OffsetY), step = Math.Min(left, at == end ? 2 : Math.Abs(end - at));
        if (across)
        {
            s.OffsetX += speed * step;
            if (at != end) Game.Link.X += speed * step;
        }
        else
        {
            s.OffsetY += speed * step;
            if (at != end) Game.Link.Y += speed * step;
        }
        Game.Link.Animator.Advance();
    }

    private bool InDungeon(int room)
    {
        int c = (room & 15) + _infoBlock.DrawnMapOffset & 15;
        return (uint)room < 128 && c is >= DungeonFirstColumn and < DungeonFirstColumn + DungeonSide && (_infoBlock.DrawnMap[c] << (room >> 4) & 0x80) != 0 && IsUWMain(room);
    }

    // Once a step: where the eye is (in the whole dungeon), and how much light each room has.
    private void FollowEye()
    {
        if (!Open)
        {
            if (_eyeIn != -1) _roomNow.Clear();
            _eyeIn = -1;
            return;
        }
        var (fromX, fromY) = Origin;
        float x = fromX + Game.Link.X + 8, z = fromY + Game.Link.Y + 8;
        // (in the middle of a room it goes little, at a door with him: so it is at the same place for both rooms there)
        static float Near(float at, float room)
        {
            float middle = (MathF.Floor(at / room) + 0.5f) * room, off = (at - middle) / (room / 2);
            return middle + room / 2 * (0.35f * off + 0.65f * off * off * off);
        }
        float toX = Near(x, TileMapWidth), toZ = Near(z, TileMapHeight);
        bool anew = _eyeIn != _infoBlock.LevelNumber || Math.Abs(toX - _eyeX) > TileMapWidth || Math.Abs(toZ - _eyeZ) > TileMapHeight;
        if (_eyeIn != _infoBlock.LevelNumber) { _roomLight.Clear(); _roomNow.Clear(); }
        _eyeIn = _infoBlock.LevelNumber;
        (_eyeX, _eyeZ) = anew ? (toX, toZ) : (_eyeX + (toX - _eyeX) * 0.10f, _eyeZ + (toZ - _eyeZ) * 0.10f);
        foreach (var f in Profile.RoomFlags)
        {
            int room = f.RoomY << 4 | f.RoomX;
            if (f.VisitState && f.RoomMap == _currentRoomMap && room != CurRoomId && InDungeon(room)) Light(room, IsLightless(room) ? DarkLight : FarLight);
        }
        Light(CurRoomId, _darkRoomFadeStep > 0 ? DarkLight : 1);
        Glimpse();

        void Light(int room, float to)
        {
            float was = _roomLight.GetValueOrDefault(room, anew ? to : 0);
            _roomLight[room] = Math.Abs(to - was) < 0.01f ? to : was + (to - was) * 0.07f;
        }
    }

    // The room behind an open door he comes near: seen a little, before he is in it.
    private void Glimpse()
    {
        int next = -1;
        float near = 0;
        int x = Game.Link.X, y = Game.Link.Y - TileMapBaseY;
        if (_curMode is GameMode.Play or GameMode.Leave)
            for (int i = 0; i < 4; i++)
            {
                // how far he is from that wall, and from the door along it
                int to = i switch { 0 => TileMapWidth - 48 - x, 1 => x - 32, 2 => TileMapHeight - 48 - y, _ => y - 29 }, aside = i < 2 ? y - 77 : x - 120, room = NextTo(CurRoomId, i);
                float close = Math.Min(1, (64 - to) / 48f) * Math.Clamp((56 - Math.Abs(aside)) / 32f, 0, 1);
                if (close <= near || !InDungeon(room) || !DoorIsOpen(CurRoomId, i) || GetRoomFlags(room).VisitState) continue;
                (next, near) = (room, close);
            }
        if (next >= 0) _roomLight.TryAdd(next, 0.01f);
        foreach (int room in _roomLight.Keys.ToArray())
        {
            if (room == CurRoomId || GetRoomFlags(room).VisitState) continue;
            float light = _roomLight[room], to = room == next ? near * (IsLightless(room) ? DarkLight : FarLight) : 0;
            if (room != next && light < 0.02f) _roomLight.Remove(room);
            else _roomLight[room] = light + (to - light) * 0.07f;
        }
    }

    private bool IsLightless(int room) => GetUWRoomAttrs(room).IsDark() && !Profile.PreventDarkRooms(Game);

    private static int NextTo(int room, int side) => (side, room & 15) is (0, 15) or (1, 0) ? -1 : room + side switch { 0 => 1, 1 => -1, 2 => 16, _ => -16 };

    private static int Facing(int side) => side ^ 1;

    private void OneDungeon(ClassicStage stage)
    {
        var (fromX, fromY) = Origin;
        stage.Lit = true;
        (stage.GlideX, stage.GlideZ) = (_eyeX - fromX - TileMapWidth / 2, _eyeZ - fromY - TileMapBaseY - TileMapHeight / 2);
        int row = CurRoomId >> 4, col = CurRoomId & 15;
        _picturesMade = 0;
        bool Seen(int room) => _roomLight.ContainsKey(room);
        // (the dark is a want of light here, not other colours)
        bool gloom = _darkRoomFadeStep > 0;
        for (int i = 0; gloom && i < 2; i++) Graphics.SetPaletteIndexed((Palette)i + 2, _infoBlock.GetPalette(i + 2));
        foreach (var (room, map, x, y) in _drawnMaps)
            stage.Places.Add((Made(room, map, null, true)!, x, y, _roomLight.GetValueOrDefault(room, 1)));
        for (int r = row - FarRow; r <= row + 1; r++)
            for (int c = col - 1; c <= col + 1; c++)
            {
                int room = r << 4 | c;
                if (r is < 0 or > 7 || c is < 0 or > 15 || !Seen(room) || _drawnMaps.Exists(d => d.Room == room)) continue;
                if (Made(room, 0, SideRoom(room), false) is { } place)
                    stage.Places.Add((place, c * TileMapWidth - fromX, r * TileMapHeight - fromY - TileMapBaseY, _roomLight[room]));
            }
        for (int i = 0; gloom && i < 2; i++) Graphics.SetPaletteIndexed((Palette)i + 2, _infoBlock.DarkPalette(_darkRoomFadeStep - 1, i));

        // (another look of it is made beside the game: until it is there, the one it had)
        ClassicPlace? Made(int room, int map, byte[]? tiles, bool now)
        {
            byte beside = 0, ways = 0;
            for (int i = 0; i < 4; i++)
            {
                int next = NextTo(room, i);
                if (!InDungeon(next) || !Seen(next)) continue;
                beside |= (byte)(1 << i);
                if (DoorIsOpen(room, i) && DoorIsOpen(next, Facing(i))) ways |= (byte)(1 << i);
            }
            // (one new picture of a room at a time: no stop in the walk)
            if (tiles != null && _picturesMade > 0) return _roomNow.GetValueOrDefault(room);
            var task = RoomShapeMade(room, map, tiles, new RoomSides(beside, ways));
            if (task.IsCompleted) return _roomNow[room] = task.Result;
            return _roomNow.TryGetValue(room, out var had) ? had : now ? _roomNow[room] = task.Result : null;
        }
    }
}
