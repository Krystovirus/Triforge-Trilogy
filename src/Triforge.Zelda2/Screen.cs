using Triforge.Classic;

namespace Triforge.Zelda2;

/// <summary>
/// What Zelda II shows: the two screens of squares it writes its places into, its colours and its 64 sprites, and how it asks for them
/// (the numbers it writes at $2000 to $2007). The picture is drawn from that once a frame.
/// </summary>
public sealed partial class Screen
{
    private readonly byte[] _chr;
    private readonly byte[] _squares = new byte[0x800];
    private readonly byte[] _colours = new byte[32];
    private readonly byte[] _sprites = new byte[0x100];

    internal int Mirroring;                   // 2: the two screens side by side, 3: one over the other, 0 and 1: one alone
    internal bool Halves;                     // the two halves of the pictures are put in each on its own
    internal int LowPictures, HighPictures;

    private int _control, _show, _address, _asked;
    private bool _second;
    private byte _held;

    // The picture of a frame has two parts: over the line sprite 0 is on the numbers and the hearts, which stay; under it the place, which goes along.
    private struct Part { public int X, Y, Control; public bool Straight; }
    private Part _top, _under;
    private bool _split;

    internal bool CallsFrames => (_control & 0x80) != 0;

    internal Screen(byte[] chr) => _chr = chr;

    internal void Reset()
    {
        Array.Clear(_squares); Array.Clear(_colours); Array.Clear(_sprites);
        (_control, _show, _address, _asked, _second, _split) = (0, 0, 0, 0, false, false);
        (_top, _under) = (default, default);
    }

    // All of it, written or read back.
    internal void State(Zelda2Code.Held held)
    {
        held.Bytes(_squares); held.Bytes(_colours); held.Bytes(_sprites);
        held.Number(ref Mirroring); held.Flag(ref Halves); held.Number(ref LowPictures); held.Number(ref HighPictures);
        held.Number(ref _control); held.Number(ref _show); held.Number(ref _address); held.Number(ref _asked); held.Flag(ref _second); held.Byte(ref _held); held.Flag(ref _split);
        StateOf(held, ref _top); StateOf(held, ref _under);
    }

    private static void StateOf(Zelda2Code.Held held, ref Part part) { held.Number(ref part.X); held.Number(ref part.Y); held.Number(ref part.Control); held.Flag(ref part.Straight); }

    internal void BeginFrame()
    {
        // what is still asked for goes on as it was
        if (_split) { _top.X = _under.X; _top.Control = _under.Control; }
        _split = false;
    }

    internal void TakeSprites(ReadOnlySpan<byte> from) => from.CopyTo(_sprites);

    internal byte Read(int which)
    {
        if (which == 2)
        {
            // the game waits for the line of sprite 0: from here on it asks for what is under it
            _second = false;
            return 0x80;
        }
        if (which != 7) return 0;
        byte v = _held;
        int at = _address & 0x3FFF;
        _held = at < 0x2000 ? _chr[Picture(at)] : _squares[Square(at)];
        if (at >= 0x3F00) v = _colours[Colour(at)];
        Along();
        return v;
    }

    /// <summary>The game waited for the line under its counters.</summary>
    internal byte AfterCounters()
    {
        _second = false;
        if (!_split) { _split = true; _under = _top; _under.Straight = false; }
        return 0xC0;
    }

    internal void Write(int which, byte v)
    {
        ref Part part = ref _split ? ref _under : ref _top;
        switch (which)
        {
            case 0: _control = part.Control = v; break;
            case 1: _show = v; break;
            case 5:
                if (!_second) part.X = v; else if (!_split) part.Y = v;
                _second = !_second;
                break;
            case 6:
                if (!_second) { _asked = v; _second = true; break; }
                _address = _asked << 8 & 0x3F00 | v;
                _second = false;
                if (_split)
                {
                    // asked for so, the place is where that square is
                    part.Control = part.Control & ~3 | _address >> 10 & 3;
                    part.X = (_address & 31) << 3 | part.X & 7;
                    part.Y = (_address >> 5 & 31) << 3 | _address >> 12 & 3;
                    part.Straight = true;
                }
                break;
            case 7:
                int at = _address & 0x3FFF;
                if (at >= 0x3F00) _colours[Colour(at)] = (byte)(v & 63);
                else if (at >= 0x2000) _squares[Square(at)] = v;
                Along();
                break;
        }
    }

    private void Along() => _address = _address + ((_control & 4) != 0 ? 32 : 1) & 0x7FFF;

    private static int Colour(int at) => (at & 3) == 0 ? at & 15 : at & 31;

    private int Square(int at) => Mirroring switch
    {
        0 => at & 0x3FF, 1 => 0x400 | at & 0x3FF, 2 => at & 0x7FF, _ => (at & 0x800) >> 1 | at & 0x3FF,
    };

    private int Picture(int at) => (Halves ? (at < 0x1000 ? LowPictures : HighPictures) << 12 | at & 0xFFF : (LowPictures & 30) << 12 | at) % _chr.Length;

    // ---- The picture

    /// <summary>The line the counters end at: under sprite 0.</summary>
    private int SplitLine => Math.Min(240, _sprites[0] + 1 + Tall);
    private int Tall => (_top.Control & 0x20) != 0 ? 16 : 8;

    internal enum Sides { More, Turned, Nothing }

    /// <summary>What the original's picture is drawn with, or over.</summary>
    internal sealed class Look
    {
        /// <summary>Behind it, where the original has its one flat colour.</summary>
        public Art.SideArt.Behind Behind;
        /// <summary>All of its ground is drawn by another (the map); its sprites and its counters go over it.</summary>
        public Action<ClassicPicture>? Ground;
        public uint Frame;
        public bool OnMap;
        /// <summary>The counters are shown elsewhere: only what is behind them.</summary>
        public bool CountersAway;
        /// <summary>The map past the screen's sides, in the original pictures: its land, where the view is on it, and the four squares of each land with their colours.</summary>
        public Art.WorldArt? Map;
        public int MapX, MapY;
        public byte[] MapSquares = [];
        /// <summary>What a picture of one screen's width has on its sides: what the console has there, itself turned over, nothing.</summary>
        public Sides Past;
        public Place? Place;
        /// <summary>The place's ground painted anew.</summary>
        public Art.SideLand? Land;
        /// <summary>The sprites past the left side and the right, their places counted from there.</summary>
        public byte[]? Left, Right;
        public int Moved;
    }

    /// <summary>
    /// A place whole, as the game keeps it: four screens of 16 x 13 squares, each a number for four pictures. The two screens the console draws hold only
    /// what is near the view: a wide picture's sides are drawn from this.
    /// </summary>
    internal sealed class Place
    {
        public byte[] Squares = [];
        public int From, To;                              // its first column of points, and the one after its last
        public int View;                                  // where the view is in it
        public readonly byte[] Pictures = new byte[4 * 64 * 4];

        public const int Down = 13, Top = 32, Screens = 4;
        public byte At(int x, int row) { x = Math.Clamp(x, From, To - 1); return Squares[(x >> 8) * 16 * Down + row * 16 + (x >> 4 & 15)]; }
    }

    /// <summary>How far the place's view has gone, from its first screen.</summary>
    internal int ScrollX => _split ? _under.X + (_under.Control & 1) * 256 : _top.X + (_top.Control & 1) * 256;
    internal int ScrollY => _split && _under.Straight ? _under.Y : _top.Y;
    /// <summary>The counters are over the place, on their own lines.</summary>
    internal bool HasCounters => _split;
    /// <summary>The colour behind all, one of the console's 64.</summary>
    internal int BackColour => _colours[0];
    internal ReadOnlySpan<byte> Colours => _colours;
    /// <summary>A square with nothing drawn in it.</summary>
    internal bool IsBlank(int square)
    {
        int at = Picture((_top.Control & 16) << 8 | square << 4);
        for (int i = 0; i < 16; i++) if (_chr[at + i] != 0) return false;
        return true;
    }
    // ---- for the place in three dimensions

    /// <summary>Which pictures the place's squares are drawn with now.</summary>
    internal int PlacePictures => (_split ? _under.Control : _top.Control) & 16 | (Halves ? HighPictures << 8 | LowPictures << 16 : LowPictures << 16);

    /// <summary>A point of one of the place's squares, in the original's picture (0: nothing).</summary>
    internal uint PlacePoint(Place place, int code, int x, int y)
    {
        int tile = ((_split ? _under.Control : _top.Control) & 16) << 8 | place.Pictures[code << 2 | x >> 2 & 2 | y >> 3 & 1] << 4 | y & 7, bit = 7 - (x & 7);
        int p = _chr[Picture(tile)] >> bit & 1 | (_chr[Picture(tile | 8)] >> bit & 1) << 1;
        return p == 0 ? 0 : ClassicColours.Swapped[_colours[code >> 6 << 2 | p]];
    }

    internal bool IsBlankSquare(Place place, int code) => IsBlank(place.Pictures[code << 2]) && IsBlank(place.Pictures[code << 2 | 1]) && IsBlank(place.Pictures[code << 2 | 2]) && IsBlank(place.Pictures[code << 2 | 3]);

    /// <summary>What stands over the place: the counters, a window, and who is in it, each apart (ClassicPicture.Cards).</summary>
    internal void DrawOver(ClassicPicture picture, Look look)
    {
        picture.Unclip();
        picture.Into = ClassicLayer.Ground;
        picture.Fill(0xFF000000);
        var place = look.Place!;
        Span<bool> none = stackalloc bool[picture.Width];
        int line = SplitLine;
        if (!look.CountersAway)
        {
            // (what is left of a bar is a sprite behind it)
            if ((_show & 16) != 0) Figures(picture, _sprites, 1, 0, 0, 256, true, false, over: line);
            for (int y = 0; y < line; y++) Line(picture, y, _top.Y + y, _top, none, true, look);
        }
        // a window: where the screen has another square than the place
        int pictures = (_under.Control & 16) << 8;
        if ((_show & 8) != 0)
            for (int row = Place.Top >> 3; row < 30; row++)
                for (int i = 16; i < 240;)
                {
                    int on = i + place.View, n = Math.Min(8 - (on & 7), 240 - i), y0 = row << 3;
                    int square = _squares[Square(0x2000 | (_under.Control >> 1 & 1) << 11 | ((i + _under.X + (_under.Control & 1) * 256 & 511) & 256) << 2 | row << 5 | (i + _under.X & 255) >> 3)];
                    int code = place.At(on, y0 - Place.Top >> 4);
                    if (square != place.Pictures[code << 2 | on >> 2 & 2 | row & 1])
                    {
                        int table = 0x2000 | (_under.Control >> 1 & 1) << 11 | ((i + _under.X + (_under.Control & 1) * 256 & 511) & 256) << 2, column = (i + _under.X & 255) >> 3;
                        int four = _squares[Square(table | 0x3C0 | row >> 2 << 3 | column >> 2)] >> ((row & 2) << 1 | column & 2) & 3;
                        picture.Into = ClassicLayer.Sign;
                        for (int y = 0; y < 8; y++)
                            for (int k = 0; k < n; k++)
                            {
                                int bit = 7 - (on + k & 7), tile = pictures | square << 4 | y, p = _chr[Picture(tile)] >> bit & 1 | (_chr[Picture(tile | 8)] >> bit & 1) << 1;
                                picture.Put((y0 + y) * picture.Width + picture.Side + i + k, p == 0 ? 0xFF080410 : ClassicColours.Swapped[_colours[four << 2 | p]], false);
                            }
                    }
                    i += n;
                }
        if ((_show & 16) == 0) return;
        // who goes behind what is drawn, then the others, then each flame
        foreach (bool behind in new[] { true, false })
        {
            picture.Stands(240, deep: behind ? -22 : 0);
            Figures(picture, _sprites, 1, 0, 0, 256, behind, false);
            if (look.Left != null) Figures(picture, look.Left, 0, -picture.Side - look.Moved, -picture.Side, 0, behind, false);
            if (look.Right != null) Figures(picture, look.Right, 0, picture.Side - look.Moved, 256, 256 + picture.Side, behind, false);
            picture.Stood();
        }
        for (int n = 1; n < 64; n++)
            if (Tall == 16 && _sprites[n * 4] < 240 && Burning(_sprites[n * 4 + 1]))
            {
                picture.Stands(240);
                Figures(picture, _sprites, n, 0, 0, 256, false, true, n + 1);
                picture.Stood();
            }
    }

    /// <summary>Who goes on the map, each apart: the squares of one touch.</summary>
    internal void DrawOnMap(ClassicPicture picture)
    {
        picture.Unclip();
        picture.Into = ClassicLayer.Ground;
        picture.Fill(0xFF000000);
        if ((_show & 16) == 0) return;
        int tall = Tall;
        Span<int> of = stackalloc int[64];
        for (int n = 0; n < 64; n++) of[n] = _sprites[n * 4] < 239 && SpriteX(n) < 248 ? n : -1;      // (past that, the original hides the edge its map comes in by)
        for (bool more = true; more;)
        {
            more = false;
            for (int a = 0; a < 64; a++)
                for (int b = a + 1; b < 64; b++)
                    if (of[a] >= 0 && of[b] >= 0 && of[a] != of[b] && Math.Abs(SpriteX(a) - SpriteX(b)) <= 8 && Math.Abs(SpriteY(a) - SpriteY(b)) <= (SpriteX(a) == SpriteX(b) ? tall : 2))
                    {
                        of[a] = of[b] = Math.Min(of[a], of[b]);
                        more = true;
                    }
        }
        for (int k = 0; k < 64; k++)
        {
            if (of[k] != k) continue;
            picture.Stands(null);
            for (int n = 63; n >= k; n--)
                if (of[n] == k) foreach (bool behind in new[] { true, false }) Figures(picture, _sprites, n, 0, 0, 256, behind, false, n + 1);
            picture.Stood();
        }
    }

    private void Figures(ClassicPicture picture, byte[] sprites, int first, int along, int from, int to, bool behind, bool flames, int last = 64, int over = 0)
    {
        int tall = Tall;
        for (int n = last - 1; n >= first; n--)
        {
            int top = sprites[n * 4] + 1, tile = sprites[n * 4 + 1], how = sprites[n * 4 + 2], x = sprites[n * 4 + 3] + along;
            bool burns = tall == 16 && Burning(tile);
            if (top > 240 || burns != flames || (how & 0x20) != 0 != behind || behind && top < SplitLine != over > 0) continue;
            picture.Into = over > 0 ? ClassicLayer.Sign : burns ? ClassicLayer.Fire : ClassicLayer.Being;
            for (int j = 0; j < tall && top + j < 240; j++)
            {
                int row = (how & 0x80) != 0 ? tall - 1 - j : j, at = tall == 16 ? (tile & 1) << 12 | (tile & 0xFE | row >> 3) << 4 | row & 7 : (_top.Control & 8) << 9 | tile << 4 | row;
                int low = _chr[Picture(at)], high = _chr[Picture(at | 8)];
                for (int i = 0; i < 8; i++)
                {
                    if (x + i < from || x + i >= to) continue;
                    int bit = (how & 0x40) != 0 ? i : 7 - i, p = low >> bit & 1 | (high >> bit & 1) << 1;
                    if (p != 0) picture.Put((top + j) * picture.Width + x + i + picture.Side, ClassicColours.Swapped[_colours[16 | (how & 3) << 2 | p]], true);
                }
            }
        }
    }

    /// <summary>Nothing is shown now: another place is being made ready.</summary>
    internal bool IsOff => (_show & 24) == 0;

    internal int SpriteX(int n) => _sprites[n * 4 + 3];
    internal int SpriteY(int n) => _sprites[n * 4];

    internal void Draw(ClassicPicture picture, Look look)
    {
        picture.Unclip();
        picture.Into = ClassicLayer.Ground;
        picture.Fill(ClassicColours.All[_colours[0]]);
        look.Ground?.Invoke(picture);
        Span<uint> behind = stackalloc uint[picture.Width];
        Span<bool> solid = stackalloc bool[picture.Width];
        int line = _split ? SplitLine : 240;
        for (int y = 0; y < 240; y++)
        {
            ref Part part = ref y < line ? ref _top : ref _under;
            solid.Clear();
            int from = y < line || !part.Straight ? _top.Y + y : part.Y + y - line, at = y * picture.Width;
            if (look.Behind != Art.SideArt.Behind.Flat && look.Ground == null)
            {
                Art.SideArt.Line(look.Behind, behind, picture.Side, y, ScrollX, look.Frame);
                picture.Into = look.Behind is Art.SideArt.Behind.Sky or Art.SideArt.Behind.Night or Art.SideArt.Behind.Title ? ClassicLayer.Sky : ClassicLayer.Ground;
                for (int i = 0; i < behind.Length; i++) picture.Put(at + i, behind[i], false);
            }
            if (look.CountersAway && _split && y < line)
                continue;
            if ((_show & 8) != 0 && (look.Ground == null || _split && y < line))
                Line(picture, y, from, part, solid, _split && y < line, look);
            if (look.Place != null && (_show & 8) != 0 && y >= line) Beyond(picture, y, look.Place, part.Control, solid, look);
            if ((_show & 16) == 0) continue;
            Sprites(picture, y, solid, look.OnMap, _sprites, _split ? 1 : 0, 0, 0, 256);      // (the first is only the mark the game waits for)
            if (y < line) continue;
            if (look.Left != null) Sprites(picture, y, solid, false, look.Left, 0, -picture.Side - look.Moved, -picture.Side, 0);
            if (look.Right != null) Sprites(picture, y, solid, false, look.Right, 0, picture.Side - look.Moved, 256, 256 + picture.Side);
        }
    }

    private void Line(ClassicPicture picture, int y, int from, in Part part, Span<bool> solid, bool counters, Look look)
    {
        int tableY = part.Control >> 1 & 1;
        while (from >= 240) { from -= 240; tableY ^= 1; }
        int pictures = (part.Control & 16) << 8, width = picture.Width, to = y * width;
        // (the counters are a screen's width: nothing of them on its sides)
        int first = counters || look.Place != null ? picture.Side : 0, last = counters || look.Place != null ? picture.Side + 256 : width;
        for (int i = first; i < last; i++)
        {
            int inside = i - picture.Side;
            if ((uint)inside > 255 && look.Past != Sides.More && !counters)
            {
                if (look.Past == Sides.Nothing) continue;
                inside = inside < 0 ? -1 - inside : 511 - inside;
            }
            // (from the screen's outermost squares on: as it goes along, the console writes the next column over those)
            if (picture.Side > 0 && inside is < 16 or >= 240 && look.Map is { } map)
            {
                solid[i] = OfMap(picture, to + i, look.MapX + inside, look.MapY + y, pictures, map, look.MapSquares);
                continue;
            }
            int x = inside + part.X + (part.Control & 1) * 256 & 511;
            int table = 0x2000 | tableY << 11 | (x & 256) << 2;
            int column = x >> 3 & 31, row = from >> 3, square = _squares[Square(table | row << 5 | column)];
            if (!counters && look.Land != null && look.Place is { } place && y - Place.Top is >= 0 and < Place.Down * 16)
            {
                // the ground painted anew, where the screen shows the square that is there (a window over it does not)
                int on = i - picture.Side + place.View, code = place.At(on, y - Place.Top >> 4);
                if (look.Land.Of(code) != Art.SideLand.Kind.Tile && place.Pictures[code << 2 | on >> 2 & 2 | y >> 3 & 1] == square)
                {
                    solid[i] = Painted(picture, to + i, on, y - Place.Top, code, look);
                    continue;
                }
            }
            int tile = pictures | square << 4 | from & 7;
            int bit = 7 - (x & 7), p = _chr[Picture(tile)] >> bit & 1 | (_chr[Picture(tile | 8)] >> bit & 1) << 1;
            if (p == 0) continue;
            int four = _squares[Square(table | 0x3C0 | row >> 2 << 3 | column >> 2)] >> ((row & 2) << 1 | column & 2) & 3;
            uint c = ClassicColours.Swapped[_colours[four << 2 | p]];
            picture.Into = counters ? ClassicLayer.Sign : ClassicLayer.Ground;
            picture.Put(to + i, c, true);
            solid[i] = true;
        }
    }

    // A point of the map as the console would show it, had it come there (it keeps one screen, and would show the other side of that); whether something is there.
    private bool OfMap(ClassicPicture picture, int at, int x, int y, int pictures, Art.WorldArt map, byte[] squares)
    {
        int land = (int)map.LandOf(x >> 4, y >> 4), tile = pictures | squares[land << 2 | x >> 2 & 2 | y >> 3 & 1] << 4 | y & 7;
        int bit = 7 - (x & 7), p = _chr[Picture(tile)] >> bit & 1 | (_chr[Picture(tile | 8)] >> bit & 1) << 1;
        if (p == 0) return false;
        picture.Into = ClassicLayer.Ground;
        picture.Put(at, ClassicColours.Swapped[_colours[squares[64 + land] << 2 | p]], true);
        return true;
    }

    // A point of the place's painted ground; whether something is there.
    private static bool Painted(ClassicPicture picture, int at, int x, int y, int code, Look look)
    {
        var kind = look.Land!.Of(code);
        bool burns = false;
        uint c = kind is Art.SideLand.Kind.Water or Art.SideLand.Kind.WaterTop ? look.Land.WaterAt(x, y, code, kind == Art.SideLand.Kind.WaterTop, look.Frame, out burns)
            : kind == Art.SideLand.Kind.Gone ? 0 : look.Land.ColourAt(x, y, code);
        if (c == 0) return false;
        picture.Into = burns ? ClassicLayer.Fire : ClassicLayer.Ground;
        picture.Put(at, c, false);
        return true;
    }

    // A flame, a ball of fire: those give light (the ball's number is another's picture in some places).
    private const int Flame = 0x52, FireBall = 0xCE;

    private bool Burning(int tile) => tile == Flame || tile == FireBall && _chr.AsSpan(Picture(FireBall << 4), 16).SequenceEqual(_chr.AsSpan(FireBall << 4, 16));

    // A line of the place on both sides of the screen.
    private void Beyond(ClassicPicture picture, int y, Place place, int control, Span<bool> solid, Look look)
    {
        int row = y - Place.Top >> 4;
        if ((uint)row >= Place.Down) return;
        int pictures = (control & 16) << 8, to = y * picture.Width, side = picture.Side;
        for (int i = 0; i < picture.Width; i++)
        {
            if (i == side) i += 256;
            if (i >= picture.Width) break;
            int x = i - side + place.View, code = place.At(x, row), square = place.Pictures[code << 2 | x >> 2 & 2 | y >> 3 & 1], tile = pictures | square << 4 | y & 7;
            if (look.Land != null && look.Land.Of(code) != Art.SideLand.Kind.Tile)
            {
                solid[i] = Painted(picture, to + i, x, y - Place.Top, code, look);
                continue;
            }
            int bit = 7 - (x & 7), p = _chr[Picture(tile)] >> bit & 1 | (_chr[Picture(tile | 8)] >> bit & 1) << 1;
            if (p == 0) continue;
            picture.Into = ClassicLayer.Ground;
            picture.Put(to + i, ClassicColours.Swapped[_colours[code >> 6 << 2 | p]], true);
            solid[i] = true;
        }
    }

    private void Sprites(ClassicPicture picture, int y, Span<bool> solid, bool map, byte[] sprites, int first, int along, int from, int to)
    {
        int tall = Tall, width = picture.Width;
        picture.Into = ClassicLayer.Being;
        for (int n = 63; n >= first; n--)
        {
            int row = y - sprites[n * 4] - 1;
            if ((uint)row >= (uint)tall) continue;
            int tile = sprites[n * 4 + 1], how = sprites[n * 4 + 2], x = sprites[n * 4 + 3];
            if (map && x >= 248) continue;                // (the original hides so the edge its map comes in by)
            if ((how & 0x80) != 0) row = tall - 1 - row;
            int at = tall == 16 ? (tile & 1) << 12 | (tile & 0xFE | row >> 3) << 4 | row & 7 : (_top.Control & 8) << 9 | tile << 4 | row;
            int low = _chr[Picture(at)], high = _chr[Picture(at | 8)];
            picture.Into = tall == 16 && Burning(tile) ? ClassicLayer.Fire : ClassicLayer.Being;
            for (int i = 0; i < 8; i++)
            {
                if (x + i + along < from || x + i + along >= to) continue;
                int bit = (how & 0x40) != 0 ? i : 7 - i, p = low >> bit & 1 | (high >> bit & 1) << 1, on = x + i + along + picture.Side;
                if (p == 0 || (how & 0x20) != 0 && solid[on]) continue;
                picture.Put(y * width + on, ClassicColours.Swapped[_colours[16 | (how & 3) << 2 | p]], true);
            }
        }
    }
}
