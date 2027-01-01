using Triforge.Classic;
using Triforge.Zelda2.Art;

namespace Triforge.Zelda2;

// The places for a world in three dimensions (ClassicStage).
public sealed partial class Zelda2Game
{
    public ClassicStage Stage { get; } = new() { RoomWidth = 256, RoomHeight = SideForm.High, RoomTop = Screen.Place.Top };

    private ClassicSheet? _sheet;
    private SideForm? _form;
    private readonly Dictionary<int, ClassicPlace> _pieces = new();
    private byte[] _formSquares = [], _sheetColours = [];
    private (int Bank, int From, int To, SideArt.Behind Behind, int Pictures) _formOf = (-1, 0, 0, 0, 0);
    private ClassicSheet? _far, _farAtNight;

    // A square no one goes through: the game's own limits, one for each group of them, in each bank of places.
    private bool IsSolid(int code)
    {
        int at = _placeBank << 14 | 0x517, table = _prg[at] | _prg[at + 1] << 8;
        return code >= _prg[_placeBank << 14 | table + (byte)((code >> 6) - 1) & 0x3FFF];
    }

    // The lines of the map shown at least: all but a little over and under (it is seen from nearer).
    private const int MapTop = 14, MapHigh = 212;

    /// <summary>The map as a stage.</summary>
    private void DescribeMap(ClassicStage stage, ClassicPicture picture, WorldArt map, int x, int y)
    {
        stage.Clear();
        (stage.RoomHeight, stage.RoomTop, stage.Shown, stage.Bare) = (MapHigh, MapTop, true, true);
        (stage.ViewX, stage.ViewZ) = (x, y + MapTop);
        int link = LinkOnMap();
        (stage.HeroX, stage.HeroZ) = (_code.Screen.SpriteX(link) + 8, _code.Screen.SpriteY(link) + 17 - MapTop);
        int beside = 100 + picture.Side * 5 / 4;
        map.Stand(stage, x - beside, y - 76, 256 + 2 * beside, 240 + 76 + 30);
        foreach (var card in picture.Cards.OrderBy(c => MathF.Abs(c.X + c.Width / 2f - stage.HeroX) + MathF.Abs(c.FootZ - MapTop - stage.HeroZ)).Take(4))
            stage.Among.Add((card.X + card.Width / 2f, card.FootZ - MapTop));
        // (who wanders over the mountains goes on them, not in them)
        foreach (var card in picture.Cards)
        {
            float at = card.X + card.Width / 2f + x, foot = card.FootZ + y, high = 0;
            foreach (int d in new[] { 0, -4, 4 }) high = MathF.Max(high, map.HighAt(at + d, foot - 2));
            if (high > 3) card.Up = high;
        }
        // (a fire burns in its houses at night)
        map.Hearths(stage.Hearths, x - 40, y - 30, 336, 290);
    }

    /// <summary>The place Link is in as a stage; false: there is none to show so now.</summary>
    private bool Describe(ClassicStage stage, SideArt.Behind behind)
    {
        stage.Clear();
        (stage.RoomHeight, stage.RoomTop) = (SideForm.High, Screen.Place.Top);
        if (_look.Place is not { } place || place.To <= place.From || _look.Land == null) return false;
        var screen = _code.Screen;
        int wide = place.To - place.From + 2 * SideForm.Beyond;
        var of = (_placeBank, place.From, place.To, behind, screen.PlacePictures);
        bool other = of != _formOf || _sheet == null || _sheet.Width != wide;
        if (other)
        {
            _formOf = of;
            if (_sheet == null || _sheet.Width != wide) _sheet = new ClassicSheet(wide, SideForm.High + SideForm.Strip);
            _pieces.Clear();
            _formSquares = [];
        }
        var squares = place.Squares.AsSpan(0, Screen.Place.Screens * 16 * Screen.Place.Down);
        bool changed = !squares.SequenceEqual(_formSquares);
        if (changed || !screen.Colours[..16].SequenceEqual(_sheetColours)) PaintSheet(place);
        if (changed)
        {
            // (the pieces with a square that is another, or beside one)
            if (_formSquares.Length > 0)
                for (int i = 0; i < squares.Length; i++)
                    if (squares[i] != _formSquares[i])
                    {
                        int column = i / (16 * Screen.Place.Down) * 16 + i % 16;
                        for (int c = column - 1; c <= column + 1; c++) _pieces.Remove((int)Math.Floor(c / (float)SideForm.Across));
                        if (column * 16 == place.From) foreach (int k in _pieces.Keys.Where(k => k * SideForm.Across * 16 < place.From).ToArray()) _pieces.Remove(k);
                        if (column * 16 + 16 == place.To) foreach (int k in _pieces.Keys.Where(k => (k + 1) * SideForm.Across * 16 > place.To).ToArray()) _pieces.Remove(k);
                    }
            _formSquares = squares.ToArray();
            var kept = new Screen.Place { Squares = _formSquares, From = place.From, To = place.To };
            place.Pictures.CopyTo(kept.Pictures, 0);
            var (sheet, from) = (_sheet!, place.From);
            _form = new SideForm(kept, _land, IsSolid, code => screen.IsBlankSquare(kept, code), (x, y) => sheet.Points[y * sheet.Width + Math.Clamp(x - from + SideForm.Beyond, 0, sheet.Width - 1)] != 0, behind) { Things = SideForm.ThingsOf(_placeBank, place.Pictures, _west ??= PicturesOf(1)), Town = _placeBank == 3, Room = behind == SideArt.Behind.Wall && _placeBank == 3 && place.Squares[0] == 0xCB };
        }
        int first = (int)Math.Floor((place.From - 208) / 16f / SideForm.Across), last = (int)Math.Floor((place.To + 207) / 16f / SideForm.Across);
        var missing = Enumerable.Range(first, last - first + 1).Where(k => !_pieces.ContainsKey(k)).ToArray();
        if (missing.Length > 0)
        {
            // (each maker works on its own: a form holds what it is making)
            var made = new ClassicPlace[missing.Length];
            var form = _form!;
            Parallel.For(0, missing.Length, i => made[i] = form.Another().Make(missing[i] * SideForm.Across, _sheet!));
            for (int i = 0; i < missing.Length; i++) _pieces[missing[i]] = made[i];
        }
        stage.Shown = stage.FromSide = true;
        stage.ViewX = place.View;
        (stage.HeroX, stage.HeroZ) = (R[0xCC] + 8, R[0x29] + 32 - Screen.Place.Top);
        foreach (var piece in _pieces.Values)
            if (piece.Right > place.View - 260 && piece.Left < place.View + 516) stage.Places.Add((piece, 0, 0, 1));
        stage.Air = SideForm.Inside(behind) ? ClassicAir.Inside : behind == SideArt.Behind.Night ? ClassicAir.Night : behind == SideArt.Behind.Wood ? ClassicAir.Wood : ClassicAir.Day;
        stage.Along = _form!.Along;
        if (_form.Level is { } level) stage.WaterLevel = level;
        if (stage.Air != ClassicAir.Inside)
        {
            stage.Far = PaintFar(ref _far, behind, place.View);
            if (stage.Air == ClassicAir.Day) stage.FarAtNight = PaintFar(ref _farAtNight, SideArt.Behind.Night, place.View);
        }
        return true;
    }

    private void PaintSheet(Screen.Place place)
    {
        var screen = _code.Screen;
        _sheetColours = screen.Colours[..16].ToArray();
        var sheet = _sheet!;
        var (w, from) = (sheet.Width, place.From);
        var squares = place.Squares;
        Parallel.For(0, SideForm.High, y =>
        {
            for (int i = 0; i < w; i++)
            {
                int x = i - SideForm.Beyond + from, code = place.At(x, y >> 4);
                var kind = _land.Of(code);
                sheet.Points[y * w + i] = kind switch
                {
                    SideLand.Kind.Tile => screen.PlacePoint(place, code, x, y),
                    SideLand.Kind.Gone or SideLand.Kind.Water or SideLand.Kind.WaterTop => 0,
                    _ => _land.ColourAt(x, y, code),
                };
            }
        });
        // (under it, tones of each group of its colours: what has no picture takes them)
        for (int y = 0; y < SideForm.Strip; y++)
            for (int i = 0; i < w; i++)
            {
                int n = Math.Min(i / 4, 39);
                uint tone = _land.ToneOf(n / 8, n % 8 * 8 + 4);
                // (the second of its three lines: as what is painted, or burnt of clay, has them; the third: as stone has them)
                if (y >= 8)
                {
                    uint light = ((tone & 255) * 3 + (tone >> 8 & 255) * 5 + (tone >> 16 & 255) * 2) / 10;
                    tone = Paint.Mix(tone, Paint.Rgb((int)Math.Min(255, light * 1.06f), (int)light, (int)(light * 0.90f)), y < 16 ? 0.34f : 0.72f);
                }
                sheet.Points[(SideForm.High + y) * w + i] = tone;
            }
        sheet.Version++;
    }

    private ClassicSheet PaintFar(ref ClassicSheet? sheet, SideArt.Behind what, int scroll)
    {
        int w = 256 + 2 * Math.Max(_side, 1);
        if (sheet == null || sheet.Width != w) sheet = new ClassicSheet(w, 240);
        var to = sheet;
        int side = _side;
        uint frame = _frame;
        Parallel.For(0, 240, y => SideArt.Line(what, to.Points.AsSpan(y * w, w), side, y, scroll, frame));
        to.Version++;
        return to;
    }
}
