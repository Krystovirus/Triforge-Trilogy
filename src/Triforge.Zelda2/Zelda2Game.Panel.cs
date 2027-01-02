using System.Numerics;
using Triforge.Classic;
using Triforge.Zelda2.Art;

namespace Triforge.Zelda2;

// What is shown beside the game: Link's life and magic, his spells, what he found, the map; and what can be achieved.
public sealed partial class Zelda2Game
{
    private const int Spells = 8, SpellsKnown = 0x77B, SpellChosen = 0x749, Found = 0x785, FoundKinds = 8, MostContainers = 8, Palaces = 6;

    private ClassicImage?[]? _thingPictures;
    private ClassicImage? _keyPicture, _dollPicture;
    private readonly Dictionary<int, (int Version, ClassicImage Picture)> _smallMaps = new();
    private (int X, int Y) _lastOnMap = (23, 52);
    private int _mapVersion;
    private ClassicImage? _shownMap;

    public ClassicPanel? Panel
    {
        get
        {
            if (!Playing) return null;
            _thingPictures ??= Enumerable.Range(0, FoundKinds).Select(i => SpritePicture(0x8C + 2 * i, s_thing)).ToArray();
            _keyPicture ??= SpritePicture(0x66, s_thing);
            _dollPicture ??= SpritePicture(0xA8, s_doll);
            if (OnMap) _lastOnMap = (R[0x74], R[0x73] - 30);
            var map = Map;
            if (!_smallMaps.TryGetValue(map.Id, out var small) || small.Version != map.Version)
                _smallMaps[map.Id] = small = (map.Version, map.Small(4));
            if (_shownMap != small.Picture) (_shownMap, _mapVersion) = (small.Picture, _mapVersion + 1);
            var items = new ClassicItem[Spells];
            for (int i = 0; i < Spells; i++)
            {
                bool known = R[SpellsKnown + i] != 0;
                items[i] = new(i, known ? s_spells[i] : null, null, known && R[SpellChosen] == i, known && InPlace);
            }
            var gear = new ClassicItem[FoundKinds];
            for (int i = 0; i < FoundKinds; i++)
                gear[i] = new(i, R[Found + i] != 0 ? _thingPictures[i] : null, null, false, false);
            return new ClassicPanel
            {
                Hearts = R[0x774] * 8, MostHearts = R[0x784], Magic = R[0x773] * 8, MostMagic = R[0x783],
                Rupees = R[0x775] << 8 | R[0x776], Bombs = R[0x700], MostBombs = 9, Keys = R[0x793], AnyKey = R[Found + 7] != 0,
                RupeePicture = s_star, BombPicture = _dollPicture, KeyPicture = _keyPicture,
                Marks = WantsMarks ? Marks() : [],
                Items = items, Gear = gear, Map = small.Picture, MapVersion = _mapVersion, MapId = Map.Id,
                MapX = (_lastOnMap.X + 0.5f) / WorldArt.Across, MapY = (_lastOnMap.Y + 0.5f) / WorldArt.Down,
                Crystals = Palaces - Math.Min(R[0x794], (byte)Palaces), MostCrystals = Palaces, Attack = R[0x777], MagicLevel = R[0x778], LifeLevel = R[0x779],
            };
        }
    }

    public void Choose(int item)
    {
        if (!InPlace || (uint)item >= Spells || R[SpellsKnown + item] == 0) return;
        R[SpellChosen] = (byte)item;
    }

    // ---- pictures

    private static readonly uint[] s_thing = [0, Paint.Hex(0xC04828), Paint.Hex(0xF8B850), Paint.Hex(0xFFF0E0)], s_doll = [0, Paint.Hex(0x40A038), Paint.Hex(0xF0B060), Paint.Hex(0x885018)];

    // One of the cartridge's sprites, 8 x 16, with a little relief.
    private ClassicImage SpritePicture(int tile, uint[] colours)
    {
        var points = new byte[8 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 8; x++)
            {
                int at = (tile & 1) << 12 | (tile & 0xFE | y >> 3) << 4 | y & 7;
                points[y * 8 + x] = (byte)(_chr[at] >> 7 - x & 1 | (_chr[at | 8] >> 7 - x & 1) << 1);
            }
        return Shaded(points, 8, 16, colours);
    }

    private static ClassicImage Shaded(byte[] points, int w, int h, uint[] colours)
    {
        const int e = 1;
        int ww = w + 2 * e, hh = h + 2 * e;
        var inside = new bool[ww * hh];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) inside[(y + e) * ww + x + e] = points[y * w + x] != 0;
        var light = Paint.Relief(inside, ww, hh, 4);
        var ramps = colours.Select(Paint.Ramp).ToArray();
        var image = new ClassicImage(ww, hh, new uint[ww * hh]);
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < ww; x++)
            {
                int at = y * ww + x;
                if (inside[at]) image.Pixels[at] = ramps[points[(y - e) * w + x - e]][Math.Clamp((int)MathF.Round(3.2f + light[at] * 2.2f), 1, 6)];
                else if (x > 0 && inside[at - 1] || x < ww - 1 && inside[at + 1] || y > 0 && inside[at - ww] || y < hh - 1 && inside[at + ww]) image.Pixels[at] = 0xFF181018;
            }
        return image;
    }

    private static ClassicImage Drawn(uint a, uint b, uint c, params string[] rows)
    {
        int w = rows[0].Length;
        var points = new byte[w * rows.Length];
        for (int y = 0; y < rows.Length; y++) for (int x = 0; x < w; x++) points[y * w + x] = (byte)(rows[y][x] switch { 'a' => 1, 'b' => 2, 'c' => 3, _ => 0 });
        return Shaded(points, w, rows.Length, [0, Paint.Hex(a), Paint.Hex(b), Paint.Hex(c)]);
    }

    private static readonly ClassicImage s_star = Drawn(0xF8C030, 0xFFF0B0, 0xC08018, "....aa....", "....aa....", "...abba...", "aaaabbaaaa", ".aabbbbaa.", "..abbbba..", "..aabbaa..", ".aaa..aaa.", ".aa....aa.");

    // The spells have no picture in the original, only their names: shield, jump, life, fairy, fire, reflect, spell, thunder.
    private static readonly ClassicImage[] s_spells =
    [
        Drawn(0xD03828, 0xF0C050, 0xFFF0D0, "..aaaaaaaa..", ".abbbbbbbba.", "aabaaaaaabaa", "aabaaccaabaa", "aabaaccaabaa", "aabccccccbaa", "aabaaccaabaa", "aabaaccaabaa", ".abaaccaaba.", ".aabaaaabaa.", "..aabbbbaa..", "...aaaaaa..."),
        Drawn(0x9C5828, 0xE0A860, 0xF8F8F8, "...aaaa.....", "...aaaa.....", "...abba.....", "...abba.....", "...abba.cc..", "...aabaccc..", "..aaabacccc.", ".aaaaaaaacc.", "aaaaaaaaaa..", "abbbbbbbaaa.", "aaaaaaaaaaaa", "bb.......bbb"),
        Drawn(0xE03030, 0xF88888, 0xFFFFFF, "............", "..aaa..aaa..", ".aabaaaaaaa.", "aabcbaaaaaaa", "aabbaaaaaaaa", "aaaaaaaaaaaa", "aaaaaaaaaaaa", ".aaaaaaaaaa.", "..aaaaaaaa..", "...aaaaaa...", "....aaaa....", ".....aa....."),
        Drawn(0xF098B0, 0xFFE0C0, 0xB8E8FF, "cc...aa...cc", "ccc.aaaa.ccc", "cccc.bb.cccc", ".cccabbaccc.", "..ccaaaacc..", "...caaaac...", "..ccaaaacc..", ".ccc.aa.ccc.", ".cc..aa..cc.", ".....bb.....", ".....bb.....", "....b..b...."),
        Drawn(0xE84818, 0xF8A030, 0xFFF098, ".....a......", ".....aa.....", "....aaa..a..", "..a.aaaa.aa.", ".aaaabaaaaa.", ".aaabbbabaa.", "aaabbbbbbaaa", "aabbbccbbbaa", "aabbccccbbaa", ".abbccccbba.", ".aabbccbbaa.", "..aaabbaaa.."),
        Drawn(0x5878C8, 0xA8D0F8, 0xFFFFFF, "...aaaaaa...", "..abbbbbba..", ".abbccbbbba.", ".abccbbbbba.", ".abcbbbbbba.", ".abbbbbbbba.", ".abbbbbbcba.", ".abbbbbccba.", "..abbbbbba..", "...aaaaaa...", ".....aa.....", "...aaaaaa..."),
        Drawn(0xC8A060, 0xF8ECC8, 0x704828, ".aaaaaaaaaa.", "aabbbbbbbbaa", ".abccccccba.", ".abbbbbbbba.", ".abccccbbba.", ".abbbbbbbba.", ".abcccccbba.", ".abbbbbbbba.", ".abcccbbbba.", ".abbbbbbbba.", "aabbbbbbbbaa", ".aaaaaaaaaa."),
        Drawn(0xF8D020, 0xFFF8B0, 0xF89820, "......aaaa..", ".....aaaa...", "....aaaa....", "...aabaa....", "..aabbaaaaa.", "..aaaabbaa..", ".....abaa...", "....aabaa...", "....abaa....", "...abaa.....", "...aba......", "..aa........"),
    ];

    // ---- achievements

    /// <summary>What can be achieved, with no game: for their texts.</summary>
    public static IReadOnlyList<ClassicFeat> FeatTexts => MakeFeats(null!);

    public IReadOnlyList<ClassicFeat> Feats => _feats ??= MakeFeats(this);
    private IReadOnlyList<ClassicFeat>? _feats;

    private static List<ClassicFeat> MakeFeats(Zelda2Game g)
    {
        ClassicFeat A(string id, string name, string description, Func<bool> done, bool hidden = false) => new("z2_" + id, name, description, 1, () => done() ? 1 : 0, hidden);
        ClassicFeat M(string id, string name, string description, int goal, Func<int> now) => new("z2_" + id, name, description, goal, now);
        int Known(int from, int many) { int n = 0; for (int i = 0; i < many; i++) if (g.R[from + i] != 0) n++; return n; }
        ClassicFeat Spell(int i, string id, string name, string description) => A(id, name, description, () => g.R[SpellsKnown + i] != 0);
        ClassicFeat Thing(int i, string id, string name, string description) => A(id, name, description, () => g.R[Found + i] != 0);
        return
        [
            A("begin", "The Sleeping Princess", "Leave the palace where Zelda sleeps.", () => g.OnMap),
            A("town", "Good Day, Stranger", "Visit a town.", () => g.InPlace && g.World is 1 or 2),
            A("palace", "The First Stone", "Enter one of the palaces.", () => g.InPlace && g.World is 3 or 4),
            M("crystals", "Six Statues", "Set the six crystals in the statues of the palaces.", Palaces, () => g.Playing && g.R[0x777] > 0 ? Palaces - Math.Min(g.R[0x794], (byte)Palaces) : 0),
            A("great_palace", "The Valley of Death", "Enter the Great Palace.", () => g.InPlace && g.World == 5),
            A("won", "The Princess Wakes", "Win the third Triforce and wake Zelda.", () => g.Mode is >= 0x15 and <= 0x18 && g.R[0x76C] >= 3),
            Spell(0, "shield", "Red Tunic", "Learn the Shield spell."), Spell(1, "jump", "Over the Wall", "Learn the Jump spell."), Spell(2, "life", "A Second Breath", "Learn the Life spell."),
            Spell(3, "fairy", "Through the Keyhole", "Learn the Fairy spell."), Spell(4, "fire", "Burning Blade", "Learn the Fire spell."), Spell(5, "reflect", "Return to Sender", "Learn the Reflect spell."),
            Spell(6, "spell", "Say the Word", "Learn the Spell spell."), Spell(7, "thunder", "The Sky Answers", "Learn the Thunder spell."),
            M("spells", "Magician of Hyrule", "Learn all eight spells.", Spells, () => Known(SpellsKnown, Spells)),
            Thing(0, "candle", "Let There Be Light", "Find the candle."), Thing(1, "glove", "Stone Breaker", "Find the handy glove."), Thing(2, "raft", "Across the Sea", "Find the raft."),
            Thing(3, "boots", "Walking on Water", "Find the boots."), Thing(4, "flute", "Wake the Spider", "Find the flute."), Thing(5, "cross", "Seeing the Unseen", "Find the cross."),
            Thing(6, "hammer", "Moving Mountains", "Find the hammer."), Thing(7, "key", "Every Door", "Find the magical key."),
            M("things", "The Full Bag", "Find all eight items.", FoundKinds, () => Known(Found, FoundKinds)),
            A("down", "From Above", "Learn the downward thrust.", () => (g.R[0x796] & 0x10) != 0), A("up", "From Below", "Learn the upward thrust.", () => (g.R[0x796] & 0x04) != 0),
            M("attack", "Master of the Sword", "Reach attack level 8.", 8, () => g.R[0x777]), M("magic", "Master of Magic", "Reach magic level 8.", 8, () => g.R[0x778]), M("life_level", "Master of Life", "Reach life level 8.", 8, () => g.R[0x779]),
            M("hearts", "A Great Heart", "Have eight heart containers.", MostContainers, () => g.R[0x784]), M("containers", "Deep Wells", "Have eight magic containers.", MostContainers, () => g.R[0x783]),
            A("east", "The Other Shore", "Reach eastern Hyrule.", () => g.Playing && g.Region == 2), A("death", "Death Mountain", "Reach Death Mountain.", () => g.OnMap && g.Region == 1),
            A("dolls", "Spare Lives", "Have five Link dolls.", () => g.Playing && g.R[0x700] is >= 5 and < 100),
        ];
    }

    /// <summary>The sound of an item found.</summary>
    public void Cheer()
    {
        if (Playing) R[0xEF] = 4;
    }
}
