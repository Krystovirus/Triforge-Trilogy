using System;
using System.Collections.Generic;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>A sword or a shield of Link's whose colors the player can choose (<see cref="LinkGear"/>).</summary>
public enum GearPiece { FighterSword, MasterSword, TemperedSword, GoldenSword, FighterShield, RedShield, MirrorShield }

/// <summary>What of it has a color of its own: a sword's blade, the light on it and its hilt; a shield's edge, its face and what is drawn on that.</summary>
public enum GearPart { Blade, Shine, Hilt, Edge = Blade, Face = Shine, Pattern = Hilt }

/// <summary>
/// Port addition: Link's swords and shields in the colors the player chose (the options' "Link's look", <see cref="Config.LinkGear"/>),
/// and each of the shields with a picture of their own (<see cref="Config.ShieldPictures"/>). Only the picture: the game draws them as
/// always, from its own palettes, and the sprites of his sword and of his shield are given their colors after
/// (<see cref="Ppu.oamColors"/>). A mod's graphics in their place keep their own. With nothing chosen, nothing here runs.
/// </summary>
public static class LinkGear
{
    public const int kPieces = 7, kSwords = 4, kShields = 3, kParts = 3;
    public const int kColors = kPieces * kParts;

    /// <summary>The side of a picture of <see cref="Config.ShieldPictures"/>: as the sprite of a shield.</summary>
    public const int kSide = 16;

    // The colors' places in the sprites' palette they have (row 5, its upper half: the sword's three, then the shield's four; the
    // shield's second is the outline of both, left as it is).
    private static readonly int[] kSwordPlaces = { 9, 10, 11 }, kShieldPlaces = { 12, 15, 14 };
    private const int kFirst = 9, kOutline = 13;

    private static readonly ushort[] s_original = new ushort[kPieces * kFirst];
    private static bool s_known;

    private static bool IsSword(GearPiece piece) => (int)piece < kSwords;

    /// <summary>After the game's data loaded (Assets.LoadAssets, before other graphics may replace its palettes).</summary>
    public static void RememberOriginal()
    {
        for (int piece = 0; piece < kPieces; piece++)
            for (int place = kFirst; place < 16; place++)
                s_original[piece * kFirst + place - kFirst] = Now((GearPiece)piece, place);
        s_known = true;
        s_tiles.Clear();
        Array.Clear(s_fronts);
    }

    // That place's color in the game's data now; the sword's for the sword, the shield's for the shield (0: the other's).
    private static ushort Now(GearPiece piece, int place) => (ushort)(0x7fff & (IsSword(piece)
        ? place < 12 ? Assets.GetAssetU16(Assets.kPalette_Sword_idx, (int)piece * 3 + place - 9) : 0
        : place >= 12 ? Assets.GetAssetU16(Assets.kPalette_Shield_idx, ((int)piece - kSwords) * 4 + place - 12) : 0));

    private static int PlaceOf(GearPiece piece, GearPart part) => (IsSword(piece) ? kSwordPlaces : kShieldPlaces)[(int)part];

    /// <summary>The game's own color of it, BGR555.</summary>
    public static ushort Original(GearPiece piece, GearPart part) => s_original[(int)piece * kFirst + PlaceOf(piece, part) - kFirst];

    /// <summary>Where its color is in <see cref="Config.LinkGear"/>.</summary>
    public static int IndexOf(GearPiece piece, GearPart part) => (int)piece * kParts + (int)part;

    /// <summary>The colors chosen for all of them (<see cref="Config.LinkGear"/>).</summary>
    public static int[] AllChosen => Config.Instance?.LinkGear ?? s_none;

    /// <summary>The color chosen for it, BGR555; -1: the game's own.</summary>
    public static int Chosen(GearPiece piece, GearPart part) => AllChosen[IndexOf(piece, part)];

    /// <summary>Its colors are the game's own, not a mod's nor another Link's: it can take the colors chosen.</summary>
    public static bool IsGameLook(GearPiece piece)
    {
        if (!s_known)
            return false;
        for (int place = kFirst; place < 16; place++)
            if (Now(piece, place) != s_original[(int)piece * kFirst + place - kFirst])
                return false;
        return true;
    }

    private static readonly int[] s_none = None();

    /// <summary>No color chosen.</summary>
    public static int[] None()
    {
        var none = new int[kColors];
        Array.Fill(none, -1);
        return none;
    }

    // ---------------------------------------------------------------- what Link holds

    private static readonly Dictionary<(GearPiece, int), ushort[]> s_rows = new();
    private static int[] s_rowsOf;

    /// <summary>The colors of a sprite of it, by their place in its palette (BGR555 | 0x8000; 0: the palette's own); null: none chosen.</summary>
    internal static ushort[] RowOf(GearPiece piece)
    {
        if (!GameHost.PortAdditions || Config.Instance is not { } config || !IsGameLook(piece))
            return null;
        if (s_rowsOf != config.LinkGear)
        {
            s_rows.Clear();
            s_rowsOf = config.LinkGear;
        }
        if (s_rows.TryGetValue((piece, 0), out var row))
            return row;
        for (int part = 0; part < kParts; part++)
            if (Chosen(piece, (GearPart)part) is >= 0 and var c)
                (row ??= new ushort[16])[PlaceOf(piece, (GearPart)part)] = (ushort)(c | 0x8000);
        return s_rows[(piece, 0)] = row;
    }

    // A swordless Link, or one whose sword is with the smiths: none.
    private static GearPiece? Sword => link_sword_type is >= 1 and <= kSwords and var s ? (GearPiece)(s - 1) : null;
    private static GearPiece? Shield => link_shield_type is >= 1 and <= 3 and var s ? (GearPiece)(kSwords + s - 1) : null;

    /// <summary>Link was drawn: his sword's sprites and his shield's are given their colors.</summary>
    internal static void Drawn()
    {
        if (link_electrocute_on_touch != 0 || ZeldaRtl.Env.ppu is not { } ppu)
            return;
        var sword = Sword is { } s ? RowOf(s) : null;
        var shield = Shield is { } d ? RowOf(d) : null;
        var picture = Shield is { } held ? Shown(held, ShieldSeen()) : null;
        if (sword == null && shield == null && picture == null)
            return;
        bool swings = (button_mask_b_y & 0x80) != 0 && button_b_frames < 9;   // (the longer swords have then a point of their own)
        for (int e = 0; e < 128; e++)
        {
            int o = 0x800 + e * 4, flags = g_ram[o + 3];
            if (g_ram[o + 1] == 0xf0 || (flags & 1) != 0 || (flags >> 1 & 7) is not (3 or 5))
                continue;   // (his gear's row, or the one it is in while the palettes are swapped)
            switch (g_ram[o + 2])
            {
                case 0x05 or 0x06 or 0x15 or 0x16:
                case 0x2f or 0x3e or 0x3f when swings:
                    Give(ppu, e, sword, null);
                    break;
                case 0x07 when (g_ram[0xa20 + e] & 2) != 0:
                    Give(ppu, e, shield, picture);
                    break;
            }
        }
    }

    internal static void Give(Ppu ppu, int entry, ushort[] colors, ushort[] picture)
    {
        if (colors != null)
            (ppu.oamColors[entry], ppu.oamColorsStamp[entry]) = (colors, ppu.oamStamp);
        if (picture != null)
            (ppu.oamPicture[entry], ppu.oamPictureStamp[entry]) = (picture, ppu.oamStamp);
    }

    // ---------------------------------------------------------------- the shields' pictures

    /// <summary>A side of a shield as the game draws it: from the front, from behind, from beside.</summary>
    public enum Seen { Front, Back, Side, None }

    private static Seen ShieldSeen() => link_dma_var4 == 0x8b ? Seen.None : (Misc.kLinkDmaSources5[link_dma_var4 >> 1] - 0x9300) switch
    {
        0 => Seen.Front, 0x40 => Seen.Back, 0x80 => Seen.Side, _ => Seen.None,
    };

    private static readonly ushort[][] s_noPictures = NoPictures();

    /// <summary>No picture on any shield.</summary>
    public static ushort[][] NoPictures() => new ushort[kShields][];

    /// <summary>The player's pictures, one for each shield (null: none).</summary>
    public static ushort[][] AllPictures => Config.Instance?.ShieldPictures ?? s_noPictures;

    /// <summary>The player's picture on a shield, <see cref="kSide"/> pixels a side (BGR555 | 0x8000; 0: the shield's own); null: none.</summary>
    public static ushort[] Picture(GearPiece shield) =>
        GameHost.PortAdditions && !IsSword(shield) && IsGameLook(shield) ? AllPictures[(int)shield - kSwords] : null;

    private static readonly ushort[][] s_sides = new ushort[kShields][], s_sidesOf = new ushort[kShields][];

    /// <summary>What of that picture is seen on that side; null: nothing.</summary>
    public static ushort[] Shown(GearPiece shield, Seen seen)
    {
        if (Picture(shield) is not { } picture || seen is not (Seen.Front or Seen.Side))
            return null;
        int i = (int)shield - kSwords;
        if (seen == Seen.Side && s_sidesOf[i] != picture)
            (s_sidesOf[i], s_sides[i]) = (picture, SideOf(shield, picture));
        return seen == Seen.Front ? picture : s_sides[i];
    }

    /// <summary>A picture of a shield's front as it is seen from beside: its left and its right half, a pixel each.</summary>
    public static ushort[] SideOf(GearPiece shield, ushort[] front)
    {
        var side = new ushort[kSide * kSide];
        var (own, from) = (Places(shield, Seen.Side), Front(shield));
        for (int y = 0; y < kSide; y++)
        {
            int left = Array.FindIndex(own, y * kSide, kSide, v => v != 0) - y * kSide, right = Array.FindLastIndex(own, y * kSide + kSide - 1, kSide, v => v != 0) - y * kSide;
            int a = Array.FindIndex(from, y * kSide, kSide, v => v != 0) - y * kSide, b = Array.FindLastIndex(from, y * kSide + kSide - 1, kSide, v => v != 0) - y * kSide;
            if (left < 0 || a < 0)
                continue;
            for (int x = left; x <= right; x++)
                if (own[y * kSide + x] is not (0 or kOutline))
                    side[y * kSide + x] = front[y * kSide + a + (b - a) * (2 * (x - left) + 1) / (2 * (right - left + 1))];
        }
        return side;
    }

    /// <summary>A picture laid that far to the right and down (the shield is elsewhere in its sprite: held up, on sale).</summary>
    public static ushort[] Moved(ushort[] picture, int right, int down)
    {
        if (picture == null || right == 0 && down == 0)
            return picture;
        var moved = new ushort[kSide * kSide];
        for (int i = 0; i < moved.Length; i++)
            if (i % kSide - right is >= 0 and < kSide and var x && i / kSide - down is >= 0 and < kSide and var y)
                moved[i] = picture[y * kSide + x];
        return moved;
    }

    private static bool IsNone(ushort[] picture) => picture == null || Array.TrueForAll(picture, c => (c & 0x8000) == 0);

    /// <summary>The pictures of a setting's text, "fighterShield=..., mirrorShield=..." (<see cref="Write(ushort[][])"/>); null: not such a text.</summary>
    public static ushort[][] ReadPictures(string text)
    {
        var pictures = NoPictures();
        foreach (var one in (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = one.Split('=', 2, StringSplitOptions.TrimEntries);
            int shield = Array.FindIndex(kPieceNames, kSwords, n => n.Equals(kv[0], StringComparison.OrdinalIgnoreCase)) - kSwords;
            var bytes = new byte[kSide * kSide * 2];
            if (kv.Length != 2 || shield < 0 || !Convert.TryFromBase64String(kv[1], bytes, out int read) || read != bytes.Length)
                return null;
            var picture = new ushort[kSide * kSide];
            Buffer.BlockCopy(bytes, 0, picture, 0, bytes.Length);
            pictures[shield] = IsNone(picture) ? null : picture;
        }
        return pictures;
    }

    /// <summary>Those pictures as a setting's text; "" with none.</summary>
    public static string Write(ushort[][] pictures)
    {
        var said = new List<string>();
        for (int i = 0; i < kShields; i++)
        {
            if (IsNone(pictures[i]))
                continue;
            var bytes = new byte[kSide * kSide * 2];
            Buffer.BlockCopy(pictures[i], 0, bytes, 0, bytes.Length);
            said.Add($"{kPieceNames[kSwords + i]}={Convert.ToBase64String(bytes)}");
        }
        return string.Join(", ", said);
    }

    // ---------------------------------------------------------------- the game's pictures of them

    private static readonly Dictionary<(bool Sword, int Kind), byte[]> s_tiles = new();
    private static readonly byte[][] s_fronts = new byte[kShields][];

    /// <summary>
    /// A tile of a sword or of a shield, where the game has it in RAM once it is the one Link has (0x9000 the sword's, 0x9300 the
    /// shield's): each pixel's place in the palette row of his gear, 0 none; 8 x 8. Null: not one of theirs.
    /// </summary>
    public static byte[] Tile(int ram, GearPiece sword, GearPiece shield)
    {
        bool ofSword = ram is >= 0x9000 and < 0x9300;
        if (!ofSword && ram is not (>= 0x9300 and < 0x9480))
            return null;
        var piece = ofSword ? sword : shield;
        int kind = ofSword ? (int)piece : (int)piece - kSwords, wide = ofSword ? 12 : 6, tile = (ram - (ofSword ? 0x9000 : 0x9300)) / 32;
        if (!s_tiles.TryGetValue((ofSword, kind), out var all))
            s_tiles[(ofSword, kind)] = all = Tiles(ofSword ? LoadGfx.SwordGraphicsAt(kind + 1) : LoadGfx.ShieldGraphicsAt(kind + 1), wide);
        return all[(tile * 64)..(tile * 64 + 64)];
    }

    // Two rows of that many tiles, 3 bits a pixel: colors 9 to 15 (LoadGfx.Expand3To4High).
    private static byte[] Tiles(int from, int wide)
    {
        var raw = new byte[0x2000];
        LoadGfx.Decomp_spr(raw, 0x600, 0x5f);
        LoadGfx.Decomp_spr(raw, 0, 0x5e);
        var tiles = new byte[wide * 2 * 64];
        for (int t = 0; t < wide * 2; t++)
            for (int y = 0; y < 8; y++)
            {
                int at = from + (t >= wide ? 0x180 : 0) + t % wide * 24, a = raw[at + y * 2], b = raw[at + y * 2 + 1], c = raw[at + 16 + y];
                for (int x = 0; x < 8; x++)
                    if ((a >> 7 - x & 1 | (b >> 7 - x & 1) << 1 | (c >> 7 - x & 1) << 2) is > 0 and var v)
                        tiles[t * 64 + y * 8 + x] = (byte)(8 + v);
            }
        return tiles;
    }

    /// <summary>A shield whole, seen from that side: each pixel's place in the palette row of his gear (0 none), <see cref="kSide"/> a side.</summary>
    public static byte[] Places(GearPiece shield, Seen seen)
    {
        var places = new byte[kSide * kSide];
        for (int t = 0; t < 4; t++)
        {
            var tile = Tile(0x9300 + (int)seen * 0x40 + (t & 1) * 32 + (t >> 1) * 0xc0, GearPiece.FighterSword, shield);
            for (int i = 0; i < 64; i++)
                places[((t >> 1) * 8 + i / 8) * kSide + (t & 1) * 8 + i % 8] = tile[i];
        }
        return places;
    }

    /// <summary>A shield's front, where the player's picture goes: each pixel's place in its palette row, 0 outside of it.</summary>
    public static byte[] Front(GearPiece shield) => s_fronts[(int)shield - kSwords] ??= Places(shield, Seen.Front);

    /// <summary>
    /// The pixels of a shield's front a picture is laid on: all of it but its outline, or only what is inside its frame.
    /// </summary>
    public static bool[] Room(GearPiece shield, bool whole)
    {
        var room = new bool[kSide * kSide];
        var front = Front(shield);
        if (!whole && shield == GearPiece.MirrorShield)   // (its frame has a line of its own)
        {
            Reach(room, 8 * kSide + 7, i => front[i] is not (0 or kOutline));
            return room;
        }
        var outside = new bool[kSide * kSide];
        for (int i = 0; i < kSide; i++)
            foreach (int from in new[] { i, (kSide - 1) * kSide + i, i * kSide, i * kSide + kSide - 1 })
                if (front[from] == 0)
                    Reach(outside, from, at => front[at] == 0);
        for (int i = 0; i < room.Length; i++)
            room[i] = front[i] != 0 && !(front[i] == kOutline && Around(i).Exists(at => at < 0 || outside[at]));
        return whole ? room : Inner(room);
    }

    // What is not beside the edge of it.
    private static bool[] Inner(bool[] room)
    {
        var inner = new bool[room.Length];
        for (int i = 0; i < room.Length; i++)
            inner[i] = room[i] && Around(i).TrueForAll(at => at >= 0 && room[at]);
        return inner;
    }

    // The pixels beside one (-1: outside of the picture).
    private static List<int> Around(int i) => new()
    {
        i % kSide > 0 ? i - 1 : -1, i % kSide < kSide - 1 ? i + 1 : -1, i >= kSide ? i - kSide : -1, i < (kSide - 1) * kSide ? i + kSide : -1,
    };

    /// <summary>Every pixel reached from one, side by side, by those that are of it.</summary>
    public static void Reach(bool[] reached, int from, Predicate<int> ofIt)
    {
        var next = new Stack<int>();
        next.Push(from);
        while (next.Count > 0)
            if (next.Pop() is >= 0 and var i && !reached[i] && ofIt(i))
            {
                reached[i] = true;
                Around(i).ForEach(next.Push);
            }
    }

    /// <summary>The color a place of a piece's palette row is shown in with those colors chosen, BGR555.</summary>
    public static ushort ColorOf(GearPiece sword, GearPiece shield, int place, int[] chosen)
    {
        var piece = place < 12 ? sword : shield;
        int part = Array.IndexOf(IsSword(piece) ? kSwordPlaces : kShieldPlaces, place);
        int c = part < 0 || !IsGameLook(piece) ? -1 : chosen[(int)piece * kParts + part];
        return c >= 0 ? (ushort)c : Now(piece, place);
    }

    /// <summary>A shield's front with its colors and a picture on it: BGR555 | 0x8000, 0 outside of it.</summary>
    public static ushort[] Whole(GearPiece shield, ushort[] picture, int[] chosen)
    {
        var (whole, front) = (new ushort[kSide * kSide], Front(shield));
        for (int i = 0; i < whole.Length; i++)
            whole[i] = picture?[i] is > 0 and var own ? own
                : front[i] == 0 ? (ushort)0 : (ushort)(ColorOf(GearPiece.FighterSword, shield, front[i], chosen) | 0x8000);
        return whole;
    }

    // ---------------------------------------------------------------- the settings' text

    private static readonly string[] kPieceNames = { "fighterSword", "masterSword", "temperedSword", "goldenSword", "fighterShield", "redShield", "mirrorShield" };
    private static readonly string[] kSwordParts = { "Blade", "Shine", "Hilt" }, kShieldParts = { "Edge", "Face", "Pattern" };

    private static string NameOf(int i) => kPieceNames[i / kParts] + (i / kParts < kSwords ? kSwordParts : kShieldParts)[i % kParts];

    /// <summary>The colors of a setting's text, "masterSwordBlade=#RRGGBB, redShieldFace=#RRGGBB..."; null: not such a text.</summary>
    public static int[] Read(string text)
    {
        var chosen = None();
        foreach (var one in (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = one.Split('=', StringSplitOptions.TrimEntries);
            int at = 0;
            while (at < kColors && !NameOf(at).Equals(kv[0], StringComparison.OrdinalIgnoreCase))
                at++;
            if (kv.Length != 2 || at == kColors || !LinkColors.TryColor(kv[1], out chosen[at]))
                return null;
        }
        return chosen;
    }

    /// <summary>Those colors as a setting's text; "" with none chosen.</summary>
    public static string Write(int[] chosen)
    {
        var said = new List<string>();
        for (int i = 0; i < kColors; i++)
            if (chosen[i] >= 0)
                said.Add($"{NameOf(i)}={LinkColors.Hex(chosen[i])}");
        return string.Join(", ", said);
    }
}
