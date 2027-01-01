using Triforge.Classic;
using Triforge.Zelda2.Art;

namespace Triforge.Zelda2;

/// <summary>Zelda II: The Adventure of Link (1987), as the engine plays it.</summary>
public sealed partial class Zelda2Game : IClassicGame
{
    private readonly Zelda2Code _code;
    private readonly byte[] _prg, _chr;
    private readonly string? _file;
    private uint _frame;

    /// <param name="prg">the cartridge's program (NesRom.Prg)</param>
    /// <param name="chr">its pictures (NesRom.Chr)</param>
    /// <param name="saves">the folder of the game files (null: nothing kept)</param>
    /// <param name="soundRate">samples a second (0: no sound)</param>
    public Zelda2Game(byte[] prg, byte[] chr, string? saves, int soundRate)
    {
        (_prg, _chr) = (prg, chr);
        _look.MapSquares = prg[MapSquares..(MapSquares + 80)];
        _code = new Zelda2Code(prg, chr, soundRate);
        Task.Run(SideArt.Ready);
        if (saves != null)
        {
            Directory.CreateDirectory(saves);
            _file = Path.Combine(saves, "zelda2.sav");
            if (System.IO.File.Exists(_file) && System.IO.File.ReadAllBytes(_file) is { Length: 0x2000 } kept)
                kept.CopyTo(_code.Kept, 0);
        }
    }

    public string Name => "Zelda II: The Adventure of Link";

    /// <summary>The game's own logic and memory.</summary>
    public Zelda2Code Code => _code;

    internal byte[] R => _code.R;

    // ---- What the game is doing: its own number (Mode), and where Link is

    private int Mode => R[0x736];
    // In the program: the four squares of each land of the map, then which of the four groups of colours each has.
    private const int MapSquares = 0x7A3;

    private bool OnMap => Mode == 5;
    /// <summary>A place seen from its side: a field, a cave, a town, a palace.</summary>
    private bool InPlace => Mode is >= 0x09 and <= 0x0D;
    private int World => R[0x707];
    private int Region => R[0x706];

    public bool Playing => R[0x76C] == 1 && Mode is >= 5 and < 0x15 || OnMap;

    public void Frame(ClassicButtons buttons)
    {
        _code.Pad = (byte)((buttons.HasFlag(ClassicButtons.A) ? 0x80 : 0) | (buttons.HasFlag(ClassicButtons.B) ? 0x40 : 0) | (buttons.HasFlag(ClassicButtons.Select) ? 0x20 : 0)
            | (buttons.HasFlag(ClassicButtons.Start) ? 0x10 : 0) | (buttons.HasFlag(ClassicButtons.Up) ? 8 : 0) | (buttons.HasFlag(ClassicButtons.Down) ? 4 : 0)
            | (buttons.HasFlag(ClassicButtons.Left) ? 2 : 0) | (buttons.HasFlag(ClassicButtons.Right) ? 1 : 0));
        NextSpell(buttons);
        BeforeFrame();
        Step();
        HelpAlong();
        AfterFrame();
        _frame++;
        if (_code.KeptChanged && _frame % 60 == 0)
            WriteFile();
    }

    // The game's own frame. Should it ever come where none of its routines is (the original would run into nonsense there and hang), it is again where it was
    // two seconds before.
    private byte[]? _good, _better;
    private uint _lost;

    private void Step()
    {
        if (_frame % 120 == 0) (_good, _better) = (_better, TakeState());
        try { _code.Frame(); }
        catch (InvalidOperationException) when (_good != null && (_lost == 0 || _frame - _lost > 600))
        {
            _lost = _frame;
            GiveState(_good, back: false);
        }
    }

    // What the player has made easier, beside what the code itself asks of it.
    private void HelpAlong()
    {
        if (!Playing || R[0x774] == 0 && InPlace) return;
        int life = R[0x784] * 32 - 1, magic = R[0x783] * 32 - 1;
        bool goes = Mode == 0x0B && R[0x485] != _asked >> 16 || OnMap;
        void Back(int at, int most, int how) { if (how != 0 && goes && _frame % ClassicHelp.Pace(how) == 0) R[at] = (byte)Math.Max(R[at], Math.Min(most, R[at] + 16)); }
        Back(0x774, life, Help.HeartsBack);
        Back(0x773, magic, Help.MagicBack);
        if (Help.EndlessMagic && R[0x773] < magic && goes) R[0x773] = (byte)magic;
        if (Help.EndlessLives && R[0x700] is > 0 and < 3) R[0x700] = 3;
    }

    // ---- What is past the screen's sides: the enemies there (asked of the game's own routine, before it moves them itself)

    /// <summary>How far past the original's screen the picture goes on each side.</summary>
    private int _side;
    private readonly byte[][] _beside = [new byte[0x100], new byte[0x100], new byte[0x100], new byte[0x100]];
    private int _asked, _moved, _movedNow;
    private bool _besideNow, _besideNext, _gone;

    private void BeforeFrame()
    {
        // (the sprites shown are those of the frame before, as the console's)
        (_besideNow, _movedNow) = (_besideNext, _moved);
        if (_besideNext) (_beside[0], _beside[1], _beside[2], _beside[3]) = (_beside[2], _beside[3], _beside[0], _beside[1]);
        _asked = R[0x485] << 16 | R[0x72A] << 8 | R[0x72C];
        _gone = _side > 0 && Mode == 0x0B && R[0xB5] != 0 && _code.Beside(-_side, _beside[2]) && _code.Beside(_side, _beside[3]);
    }

    private void AfterFrame()
    {
        if (Mode != 0x0B || _side == 0) { _besideNext = false; return; }
        // the game stands still (a window open): what was there stays
        if (R[0x485] == _asked >> 16 || !_gone)
        {
            _beside[0].CopyTo(_beside[2], 0); _beside[1].CopyTo(_beside[3], 0);
            (_besideNext, _moved) = (_besideNow, _movedNow);
            return;
        }
        (_besideNext, _moved) = (true, (short)((R[0x72A] << 8 | R[0x72C]) - (_asked & 0xFFFF)));
    }

    private readonly SideLand _land = new();
    private byte[]? _west;

    // The four pictures of each square, in one of the program's banks: four tables, one for each group of colours.
    private byte[] PicturesOf(int bank)
    {
        var pictures = new byte[4 * 64 * 4];
        for (int group = 0; group < 4; group++)
        {
            int at = _prg[bank << 14 | 0x500 + group * 2] | _prg[bank << 14 | 0x501 + group * 2] << 8;
            int from = at >= 0xC000 ? 0x1C000 | at & 0x3FFF : bank << 14 | at & 0x3FFF;
            for (int i = 0; i < 256; i++) pictures[group << 8 | i] = _prg[Math.Min(from + i, _prg.Length - 1)];
        }
        return pictures;
    }

    // The place Link is in, for the picture's sides.
    private readonly Screen.Place _place = new();
    private int _placeBank = -1;

    private Screen.Place PlaceNow()
    {
        int bank = R[0x769] & 7, width = R[0xD1] & 3, page = R[0x72A] & 3;
        if (bank != _placeBank)
        {
            _placeBank = bank;
            PicturesOf(bank).CopyTo(_place.Pictures, 0);
        }
        int first = width == 0 ? page : Math.Min(_code.Kept[0x9C1 + width] & 3, page), last = width == 0 ? page : Math.Max(_code.Kept[0x9C4 + width] & 3, page);
        int about = (short)(R[0x72A] << 8 | R[0x72C]);
        (_place.Squares, _place.From, _place.To) = (_code.Kept, first << 8, last + 1 << 8);
        _place.View = about + ((_code.Screen.ScrollX - about) % 512 + 512 + 256) % 512 - 256;
        return _place;
    }

    // L and R: the spell before the one chosen, the one after it, among those Link knows.
    private ClassicButtons _before;

    private void NextSpell(ClassicButtons buttons)
    {
        var pressed = buttons & ~_before;
        _before = buttons;
        int way = pressed.HasFlag(ClassicButtons.ItemAfter) ? 1 : pressed.HasFlag(ClassicButtons.ItemBefore) ? -1 : 0;
        if (way == 0 || !InPlace)
            return;
        for (int n = 1; n < Spells; n++)
        {
            int spell = (R[SpellChosen] + way * n % Spells + Spells) % Spells;
            if (R[SpellsKnown + spell] == 0) continue;
            R[SpellChosen] = (byte)spell;
            return;
        }
    }

    public void Sound(short[] to, int frames, int channels) => _code.Sound.Take(to, frames, channels);

    // ---- The game files

    public bool CanSave => Playing && (OnMap || InPlace);

    public void Save()
    {
        if (CanSave) _code.SaveGame();
        WriteFile();
    }

    private void WriteFile()
    {
        _code.KeptChanged = false;
        if (_file == null) return;
        // (written beside, then put in its place: never half of it)
        System.IO.File.WriteAllBytes(_file + ".new", _code.Kept);
        System.IO.File.Move(_file + ".new", _file, true);
    }

    // ---- Its states

    public byte[]? TakeState()
    {
        if (!Playing) return null;
        var held = new Zelda2Code.Held(null);
        _code.State(held);
        return [(byte)'2', .. held.Made];
    }

    private int _stateSize;

    public bool GiveState(byte[] state, bool back)
    {
        if (_stateSize == 0) { var one = new Zelda2Code.Held(null); _code.State(one); _stateSize = one.Made.Length + 1; }
        if (state.Length != _stateSize || state[0] != '2') return false;
        _code.State(new Zelda2Code.Held(state[1..]));
        (_besideNow, _besideNext) = (false, false);
        return true;
    }

    public bool Again { get => _code.Sound.Quiet; set => _code.Sound.Quiet = value; }

    public void Reset()
    {
        if (_code.KeptChanged) WriteFile();
        _code.Start();
    }

    public int File => Playing ? R[0x772] + 1 : 0;

    public bool Begun => R[0x777] + R[0x778] + R[0x779] == 3 && R[0x775] + R[0x776] == 0 && Enumerable.Range(SpellsKnown, Spells).All(at => R[at] == 0) && World == 0 && Region == 0 && !OnMap;

    // (the game keeps its three files' places: one erased leaves its own empty)
    public event Action<int>? Erased { add { } remove { } }

    // ---- The picture

    public ClassicHelp Help => _code.Help;

    public ClassicScene Scene { get; } = new();
    public bool Modern { get; set; } = true;
    public bool CountersAway { get; set; }

    private readonly Dictionary<int, WorldArt> _maps = new();
    private readonly Screen.Look _look = new();

    // Where each of the four maps is in the cartridge: the lands of the west in one bank, those of the east in the other; the mountain of the south and the island of the maze second in each.
    private int MapAt(int id)
    {
        int bank = (id >> 1) + 1, table = bank << 14 | 0x508 + (id & 1) * 2;
        return bank << 14 | (_prg[table] | _prg[table + 1] << 8) & 0x3FFF;
    }

    private int _held;
    private byte[] _keptMap = [];
    private int _mapId = -1;

    /// <summary>The map of the land Link is in.</summary>
    private WorldArt Map
    {
        get
        {
            int id = Region == 2 || Region == 1 && R[0x70A] == 2 ? 2 : 0;
            if (Region == 1) id++;
            if (!OnMap) return MapOf(id);
            // on it, the game has it in its own memory, with what has become of it: that says which it is, and what is on each square
            var kept = _code.Kept.AsSpan(0x7C00 - 0x6000, WorldArt.Kept);
            if (_mapId < 0 || !kept.SequenceEqual(_keptMap))
            {
                _keptMap = kept.ToArray();
                int Apart(int of) { int at = MapAt(of), n = 0; for (int i = 0; i < 0x300; i++) if (_prg[at + i] != _keptMap[i]) n++; return n; }
                _mapId = id;
                for (int of = 0; of < 4; of++) if (Apart(of) < Apart(_mapId)) _mapId = of;
            }
            return _maps[_mapId] = MapOf(_mapId).Now(kept);
        }
    }

    private WorldArt MapOf(int id) => _maps.TryGetValue(id, out var map) ? map : _maps[id] = new WorldArt(_prg, MapAt(id), ((id >> 1) + 1) * 4 + (id & 1) * 2) { Id = id };

    // Where the view is on the map: Link's square says about where, how far the picture has gone says it to the point.
    private (int X, int Y) MapView()
    {
        int Near(int about, int scroll, int round) => about + ((scroll - about) % round + round + round / 2) % round - round / 2;
        return (Near(R[0x74] * 16 - 128, _code.Screen.ScrollX, 256), Near((R[0x73] - 30) * 16 - 112, _code.Screen.ScrollY, 240));
    }

    public void Draw(ClassicPicture picture)
    {
        var screen = _code.Screen;
        bool map = OnMap && !screen.HasCounters;
        // (before the game: its title and its story, then the choice of the game file, which is not a picture)
        bool title = R[0x76C] == 0 && Mode is >= 1 and <= 4;
        picture.Modern = Modern && (Playing || title);
        _look.Past = title ? Screen.Sides.Turned : OnMap || screen.HasCounters ? Screen.Sides.More : Screen.Sides.Nothing;
        _look.Frame = _frame;
        _look.Behind = Modern && title ? SideArt.Behind.Title : !Modern || !InPlace ? SideArt.Behind.Flat : BehindPlace(screen.BackColour);
        // (a town's rooms have a roof over them, and so has what is under its earth: in three dimensions one sees it)
        if (picture.KeepCards && Modern && _look.Behind != SideArt.Behind.Title && InPlace && _placeBank == 3 && PlaceNow().Squares[0] is 0xCB or 0x55) _look.Behind = SideArt.Behind.Wall;
        // (a graveyard's sky is of one dark colour: it is night there)
        else if (picture.KeepCards && Modern && _look.Behind == SideArt.Behind.Flat && InPlace) _look.Behind = OpenAbove() ? SideArt.Behind.Night : SideArt.Behind.Rock;
        _look.Ground = null;
        _look.OnMap = map;
        _look.CountersAway = CountersAway && InPlace && Playing;
        _look.Map = null;
        _side = picture.Side;
        _look.Place = InPlace && screen.HasCounters && (_side > 0 || Modern) ? PlaceNow() : null;
        _look.Land = null;
        if (Modern && _look.Place != null)
        {
            _land.Take(_placeBank, _place.Pictures, _west ??= PicturesOf(1));
            _land.Update(_place);
            _land.Colours(screen.Colours);
            _look.Land = _land;
        }
        (_look.Left, _look.Right, _look.Moved) = _besideNow && _look.Place != null ? (_beside[0], _beside[1], _movedNow) : (null, null, 0);
        var (x, y) = map ? MapView() : (screen.ScrollX, 0);
        (picture.WorldX, picture.WorldY) = (x, y);
        if (map)
        {
            (_look.Map, _look.MapX, _look.MapY) = (Map, x, y);
            if (Modern) _look.Ground = p => Map.Draw(p, x - p.Side, y);
        }
        // between two places: what was there a moment longer, then the dark until the next is ready
        bool between = Modern && Playing && !map && (screen.IsOff || _look.Place == null);
        if (between && !screen.IsOff && picture.KeepCards && Stage.Shown && _held++ < 4) return;
        if (!between) _held = 0;
        picture.Cards.Clear();
        if (between && screen.IsOff)
        {
            Stage.Clear();
            picture.Unclip();
            picture.Into = ClassicLayer.Ground;
            picture.Fill(0xFF000000);
            picture.Finish();
            Scene.Clear();
            return;
        }
        if (picture.KeepCards && Modern && !map && Describe(Stage, _look.Behind))
        {
            screen.DrawOver(picture, _look);
            picture.Finish(signsOnly: true);
        }
        else if (picture.KeepCards && Modern && map && Playing)
        {
            screen.DrawOnMap(picture);
            picture.Finish(signsOnly: true);
            DescribeMap(Stage, picture, Map, x, y);
        }
        else
        {
            Stage.Clear();
            bool cards = picture.KeepCards;
            picture.KeepCards = false;
            screen.Draw(picture, _look);
            picture.Finish();
            picture.KeepCards = cards;
        }
        Describe(map, x, y);
    }

    // A dark place with nothing over it is under the sky, at night; a cave has its rock there.
    private bool OpenAbove()
    {
        var place = PlaceNow();
        int empty = 0, all = 0;
        for (int x = place.From; x < place.To; x += 16, all++)
        {
            int code = place.At(x, 0);
            if (_code.Screen.IsBlank(place.Pictures[code << 2]) && _code.Screen.IsBlank(place.Pictures[code << 2 | 3])) empty++;
        }
        return empty * 3 > all;
    }

    private bool UnderLeaves()
    {
        var place = PlaceNow();
        _land.Take(_placeBank, place.Pictures, _west ??= PicturesOf(1));
        return _land.Of(place.At(place.From, 0)) == SideLand.Kind.Leaves || _land.Of(place.At(place.To - 1, 0)) == SideLand.Kind.Leaves;
    }

    private SideArt.Behind BehindPlace(int colour) => (colour & 15) is 1 or 2 or 12 && colour >= 0x10 ? SideArt.Behind.Sky : colour is 0x0F or 0x0E or 0x1D or 0x0D ? World >= 3 || World == 0 && Region == 0 && R[0x561] == 0 ? SideArt.Behind.Wall : World != 0 ? _placeBank == 3 && PlaceNow().Squares[0] is not (0xCB or 0x55) ? SideArt.Behind.Night : SideArt.Behind.Rock : OpenAbove() ? SideArt.Behind.Night : UnderLeaves() ? SideArt.Behind.Wood : SideArt.Behind.Rock : SideArt.Behind.Flat;

    private void Describe(bool map, int left, int top)
    {
        Scene.Clear();
        if (!Playing || !map && !InPlace) return;
        Scene.Shown = true;
        Scene.Place = Region << 16 | World << 12 | (map ? 0xFFF : R[0x561]);
        if (map)
        {
            Scene.Outdoors = true;
            if (Modern)
            {
                var art = Map;
                Scene.Water = art.Water;
                Scene.WaterColours.Add(WorldArt.WaterColour);
            }
            Scene.Feet.Add((_code.Screen.SpriteX(LinkOnMap()) + 8, _code.Screen.SpriteY(LinkOnMap()) + 16));
            return;
        }
        Scene.FromAbove = false;
        Scene.Outdoors = _look.Behind == SideArt.Behind.Sky || !Modern && BehindPlace(_code.Screen.BackColour) == SideArt.Behind.Sky;
        if (Scene.Outdoors) return;
        int x = R[0xCC], y = R[0x29];
        bool cave = World == 0, candle = R[0x785] != 0;
        if (Stage.Shown && _form is { Room: true }) { Scene.Ambient = 1; return; }
        Scene.Ambient = cave ? candle ? 0.6f : 0.34f : 0.64f;
        Scene.Lights.Add((x + 8, y + 14, cave && !candle ? 64 : 104, 1f));
        if (_look.Behind != SideArt.Behind.Night) return;
        // (under the sky at night: its moon lights it)
        Scene.Ambient = Math.Max(Scene.Ambient, 0.62f);
        Scene.Lights.Add((SideArt.MoonAt(_code.Screen.ScrollX), SideArt.MoonHigh, 96, 1f));
    }

    // Link is the first of the sprites in the middle of the map.
    private int LinkOnMap()
    {
        for (int n = 0; n < 64; n++)
            if (Math.Abs(_code.Screen.SpriteX(n) - 120) <= 8 && Math.Abs(_code.Screen.SpriteY(n) - 111) <= 8) return n;
        return 0;
    }

    public void Visit(int place)
    {
        // a place of the map (its number among the map's 63), entered at the next step on it
        if (OnMap && place < 63) { R[0x748] = (byte)place; R[0x736] = 6; }
        // (from 0x10000: another square of it, as near as the picture's sides let it be; 0x2, 0x3, 0x4....: of another of the four)
        else if (OnMap && place >= 0x10000)
        {
            if (place >> 16 is > 1 and < 5 and var of) _prg.AsSpan(MapAt(of - 1), WorldArt.Kept).CopyTo(_code.Kept.AsSpan(0x7C00 - 0x6000));
            R[0x74] = (byte)(R[0x74] + (int)Math.Round(((place & 255) - R[0x74]) / 16f) * 16);
            R[0x73] = (byte)(R[0x73] + (int)Math.Round(((place >> 8 & 255) + 30 - R[0x73]) / 15f) * 15);
        }
        // (from 0x100: a room of the town, the palace, the land he is in)
        else if (place >= 0x100 && InPlace) { R[0x561] = (byte)(place & 63); R[0x736] = 0x14; }
    }
}
