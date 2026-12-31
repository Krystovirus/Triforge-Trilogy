using System;
using System.Collections.Generic;
using System.Globalization;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>A piece of Link's clothes whose color the player can choose (<see cref="LinkColors"/>).</summary>
public enum LinkPart
{
    /// <summary>His tunic, one color for each mail.</summary>
    Tunic,
    /// <summary>His cap, one color for each mail.</summary>
    Cap,
    /// <summary>His sleeves, one color for each mail.</summary>
    Sleeves,
    /// <summary>The Power Glove, the same with every mail.</summary>
    PowerGlove,
    /// <summary>The Titan's Mitt, the same with every mail.</summary>
    TitansMitt,
}

/// <summary>
/// Port addition: Link in the colors the player chose, his hair (the options' "Hair color", <see cref="Config.LinkHairColor"/>)
/// and his clothes ("Link's clothes", <see cref="Config.LinkClothes"/>). His palette is the 15 colors of
/// kPalette_ArmorAndGloves loaded at CGRAM 0xF1, the file select's at 0x81 + 0x20 per file. Only the green, blue and red
/// mails' are touched: the bunny's and the electrocuted Link's have other things there. A Link of other graphics (a .zspr,
/// a mod's sprite) has colors of his own there too: they are left as they are. Without the port's additions, or with no
/// color chosen, nothing changes.
/// </summary>
public static class LinkColors
{
    /// <summary>The hair's place in a mail's 15 colors (CGRAM 0xF8 in the game).</summary>
    public const int kHair = 7;
    private const int kTunicDark = 8, kTunic = 9, kCapDark = 10, kCap = 11, kGloves = 12, kSleeves = 13;
    private const int kInGame = 0xf1;   // his first color's place in the palette buffers, in the game

    /// <summary>The mails: green, blue, red.</summary>
    public const int kMails = 3;
    private const int kColors = 15;

    /// <summary>How many colors of clothes can be chosen: three pieces for each mail, then the two gloves.</summary>
    public const int kClothes = kMails * 3 + 2;

    private static readonly int[] kPlaces = { kHair, kTunicDark, kTunic, kCapDark, kCap, kGloves, kSleeves };
    private static readonly ushort[] kGameGloves = { 0x52f6, 0x376 };   // (LoadGfx.kGlovesColor before another Link's graphics)

    // The game's own colors of each mail, taken from the game's data before any other Link's graphics.
    private static readonly ushort[] s_original = new ushort[kMails * kColors];
    private static bool s_known;

    // The palette places that hold Link's colors now (main_palette_buffer index): which color of which mail, his gloves'
    // level for theirs, and what was put there.
    private static readonly Dictionary<int, (int Mail, int Place, int Glove, ushort Color)> s_slots = new();

    /// <summary>After the game's data loaded (Assets.LoadAssets, before Link's graphics may replace his palettes).</summary>
    public static void RememberOriginal()
    {
        for (int i = 0; i < s_original.Length; i++)
            s_original[i] = Now(i / kColors, i % kColors);
        s_known = true;
        s_slots.Clear();
    }

    private static ushort Now(int mail, int place) => (ushort)(Assets.GetAssetU16(Assets.kPalette_ArmorAndGloves_idx, mail * kColors + place) & 0x7fff);

    /// <summary>The game's own hair color of a mail (0 green, 1 blue, 2 red), BGR555; 0 before the game's data is loaded.</summary>
    public static ushort OriginalHair(int mail) => (uint)mail < kMails ? s_original[mail * kColors + kHair] : (ushort)0;

    /// <summary>The game's own color of a piece of clothes, BGR555 (its light shade).</summary>
    public static ushort Original(LinkPart part, int mail) => part switch
    {
        LinkPart.PowerGlove => kGameGloves[0],
        LinkPart.TitansMitt => kGameGloves[1],
        _ => s_original[mail * kColors + LightOf(part)],
    };

    private static int LightOf(LinkPart part) => part == LinkPart.Tunic ? kTunic : part == LinkPart.Cap ? kCap : kSleeves;

    /// <summary>Where a piece's color is in <see cref="Config.LinkClothes"/>.</summary>
    public static int IndexOf(LinkPart part, int mail) => part >= LinkPart.PowerGlove ? kMails * 3 + (part - LinkPart.PowerGlove) : mail * 3 + (int)part;

    /// <summary>The colors chosen for all his clothes (<see cref="Config.LinkClothes"/>).</summary>
    public static int[] ClothesChosen => Config.Instance?.LinkClothes ?? NoClothes();

    /// <summary>The color chosen for a piece, BGR555 (its light shade); -1: the game's own.</summary>
    public static int Chosen(LinkPart part, int mail) => ClothesChosen[IndexOf(part, mail)];

    /// <summary>Link's hair is the game's own for that mail (not a .zspr's or a mod's sprite's): it can take the color chosen.</summary>
    public static bool IsGameHair(int mail) => s_known && (uint)mail < kMails && Now(mail, kHair) == OriginalHair(mail);

    /// <summary>All of Link's colors are the game's own for that mail: his clothes can take the colors chosen.</summary>
    public static bool IsGameLook(int mail)
    {
        if (!s_known || (uint)mail >= kMails)
            return false;
        for (int i = 0; i < kColors; i++)
            if (Now(mail, i) != s_original[mail * kColors + i])
                return false;
        return true;
    }

    /// <summary>
    /// The color Link is drawn with at a place of a mail's 15 colors, with the gloves he wears (0 none, 1, 2) and the colors
    /// chosen: <paramref name="clothes"/> (as <see cref="Config.LinkClothes"/>), the hair's as <see cref="Config.LinkHairColor"/>.
    /// </summary>
    public static ushort Shown(int mail, int place, int gloves, int[] clothes, int hair)
    {
        ushort own = Now(mail, place);
        if (place == kGloves && gloves is 1 or 2)
            own = LoadGfx.kGlovesColor[gloves - 1];
        int c = Wanted(mail, place, gloves, clothes, hair);
        return c >= 0 ? (ushort)c : own;
    }

    // The color of that place with those choices: the chosen one, else the game's. -1: not one the player chooses, or not
    // Link's own (the bunny's, the electrocuted Link's, another Link's graphics).
    private static int Wanted(int mail, int place, int gloves, int[] clothes, int hair)
    {
        if (place == kHair)
            return !IsGameHair(mail) ? -1 : hair >= 0 ? hair & 0x7fff : OriginalHair(mail);
        if (place == kGloves && gloves == 0 || !IsGameLook(mail))
            return -1;
        if (place == kGloves)
        {
            ushort game = kGameGloves[gloves - 1];
            int c = clothes[kMails * 3 + gloves - 1];
            return LoadGfx.kGlovesColor[gloves - 1] != game ? -1 : c >= 0 ? c : game;
        }
        ushort own = s_original[mail * kColors + place];
        return place switch
        {
            kTunic => Or(clothes[mail * 3], own),
            kCap => Or(clothes[mail * 3 + 1], own),
            kSleeves => Or(clothes[mail * 3 + 2], own),
            kTunicDark => Dark(clothes[mail * 3], own, s_original[mail * kColors + kTunic]),
            kCapDark => Dark(clothes[mail * 3 + 1], own, s_original[mail * kColors + kCap]),
            _ => -1,
        };
    }

    /// <summary>
    /// A color of Link as he is drawn now, as it is in the green mail: his tunic's and his cap's, whatever mail he wears, also while a
    /// fade darkens them (several players: each one's color is made from the game's green). Another color: itself.
    /// </summary>
    public static ushort InGreenMail(ushort c)
    {
        int mail = link_armor;
        int[] clothes = ClothesChosen;
        if (c == 0 || mail >= kMails || !IsGameLook(mail) || mail == 0 && clothes[0] < 0 && clothes[1] < 0)
            return c;
        int Of(int color, int i) => color >> 5 * i & 31;
        foreach (bool exact in new[] { true, false })
            for (int place = kTunicDark; place <= kCap; place++)
            {
                int now = Shown(mail, place, 0, clothes, -1), green = s_original[place];
                if (exact)
                {
                    if (now == c)
                        return (ushort)green;
                    continue;
                }
                float light = Math.Max(Of(c, 0), Math.Max(Of(c, 1), Of(c, 2))) / (float)Math.Max(1, Math.Max(Of(now, 0), Math.Max(Of(now, 1), Of(now, 2))));
                if (light > 1 || Math.Abs(Of(now, 0) * light - Of(c, 0)) > 1 || Math.Abs(Of(now, 1) * light - Of(c, 1)) > 1 || Math.Abs(Of(now, 2) * light - Of(c, 2)) > 1)
                    continue;
                return (ushort)((int)(Of(green, 0) * light) | (int)(Of(green, 1) * light) << 5 | (int)(Of(green, 2) * light) << 10);
            }
        return c;
    }

    private static int Wanted(int mail, int place, int gloves) => GameHost.PortAdditions && Config.Instance is { } c
        ? Wanted(mail, place, gloves, c.LinkClothes, c.LinkHairColor)
        : Wanted(mail, place, gloves, kNone, -1);

    private static readonly int[] kNone = NoClothes();

    /// <summary>No color chosen for any piece of clothes.</summary>
    public static int[] NoClothes()
    {
        var none = new int[kClothes];
        Array.Fill(none, -1);
        return none;
    }

    private static int Or(int chosen, ushort own) => chosen >= 0 ? chosen : own;

    // The dark shade that goes with a chosen light one: as much darker, and as much stronger or paler, as the game's own
    // dark shade is beside its light one.
    private static int Dark(int chosen, ushort ownDark, ushort ownLight)
    {
        if (chosen < 0)
            return ownDark;
        if (chosen == ownLight)
            return ownDark;
        var (ds, dv) = SatVal(ownDark);
        var (ls, lv) = SatVal(ownLight);
        var (s, v) = SatVal(chosen);
        float value = v * dv / lv, sat = Math.Clamp(s * ds / Math.Max(ls, 0.01f), 0, 1);
        if (v <= 0)
            return 0;
        float gray = s > 0 ? sat / s : 0;   // each channel's distance under the brightest, in the same proportions
        int Of(int shift)
        {
            float under = 1 - (chosen >> shift & 31) / 31f / v;
            return (int)Math.Round(value * (1 - under * gray) * 31);
        }
        return Of(0) | Of(5) << 5 | Of(10) << 10;
    }

    private static (float Sat, float Val) SatVal(int c)
    {
        int r = c & 31, g = c >> 5 & 31, b = c >> 10 & 31, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        return (max == 0 ? 0 : (max - min) / (float)max, max / 31f);
    }

    /// <summary>
    /// The game loaded a mail's palette with its first color at <paramref name="first"/> of the palette buffers
    /// (Palette_Load_LinkArmorAndGloves, LoadGearPalettes, Palette_LoadForFileSelect_Armor). His gloves' color, put after it
    /// where he wears some, is <see cref="GlovesLoaded"/>'s.
    /// </summary>
    public static void Loaded(int first, int mail, bool shownOnly = false)
    {
        if (!shownOnly && first == kInGame)
            s_slots.Clear();   // in the game: the file select's places hold other colors from now on
        foreach (int place in kPlaces)
            if (place != kGloves)
                Load(first + place, mail, place, 0, shownOnly);
            else if (!shownOnly)
                s_slots.Remove(first + place);
    }

    /// <summary>The game put the color of Link's gloves (1 the Power Glove, 2 the Titan's Mitt) in the palette whose first color is at <paramref name="first"/>.</summary>
    public static void GlovesLoaded(int first, int mail, int gloves)
    {
        if (gloves is 1 or 2)
            Load(first + kGloves, mail, kGloves, gloves, false);
    }

    private static void Load(int index, int mail, int place, int gloves, bool shownOnly)
    {
        int want = Wanted(mail, place, gloves);
        if (shownOnly)
        {
            // (a map opening: the colors Link comes back with are not touched)
            if (want >= 0)
                main_palette_buffer[index] = (ushort)want;
            return;
        }
        if (want < 0)
        {
            s_slots.Remove(index);
            return;
        }
        Put(index, (ushort)want);
        s_slots[index] = (mail, place, gloves, (ushort)want);
    }

    /// <summary>The colors chosen changed: the places still holding Link's take them at once.</summary>
    public static void Refresh()
    {
        bool changed = false;
        foreach (int index in new List<int>(s_slots.Keys))
        {
            var slot = s_slots[index];
            int want = Wanted(slot.Mail, slot.Place, slot.Glove);
            if (want < 0 || main_palette_buffer[index] != slot.Color || aux_palette_buffer[index] != slot.Color)
            {
                s_slots.Remove(index);   // the game put other colors there since
                continue;
            }
            if (want == slot.Color)
                continue;
            Put(index, (ushort)want);
            s_slots[index] = slot with { Color = (ushort)want };
            changed = true;
        }
        if (changed)
            flag_update_cgram_in_nmi++;
    }

    /// <summary>
    /// A saved state was loaded: its palettes hold Link's colors as they were chosen then. With his mail's colors in place,
    /// those he is drawn with now are put back.
    /// </summary>
    public static void AfterStateLoad()
    {
        s_slots.Clear();
        if (!s_known || main_module_index is not (7 or 9 or 11 or 14) || link_is_bunny != 0 || link_armor >= kMails)
            return;
        // his mail's palette is there, not a fade's nor an effect's: the colors nobody chooses are his own
        for (int i = 0; i < kColors; i++)
            if (Array.IndexOf(kPlaces, i) < 0 && (main_palette_buffer[kInGame + i] != Now(link_armor, i) || aux_palette_buffer[kInGame + i] != Now(link_armor, i)))
                return;
        s_changed = false;
        foreach (int place in kPlaces)
            if (place != kGloves)
                Load(kInGame + place, link_armor, place, 0, false);
        if (main_palette_buffer[kInGame + kGloves] != Now(link_armor, kGloves))
            GlovesLoaded(kInGame, link_armor, link_item_gloves);
        if (s_changed)   // (else the game is the state loaded, to the byte)
            flag_update_cgram_in_nmi++;
    }

    /// <summary>The state of another device's game came here, with the colors of the Link chosen there: this device's own take their place.</summary>
    public static void TakeOwnLook()
    {
        if (!s_known || main_module_index is not (7 or 9 or 11) || submodule_index != 0 || link_is_bunny != 0 || link_armor >= kMails)
            return;
        for (int i = 0; i < kColors; i++)   // (a fade, an effect: the next palette loaded is his own)
            if (main_palette_buffer[kInGame + i] != aux_palette_buffer[kInGame + i])
                return;
        LoadGfx.Palette_Load_LinkArmorAndGloves();
    }

    private static bool s_changed;   // by Put, since AfterStateLoad began

    private static void Put(int index, ushort color)
    {
        if (main_palette_buffer[index] == color && aux_palette_buffer[index] == color)
            return;
        s_changed = true;
        main_palette_buffer[index] = color;
        aux_palette_buffer[index] = color;
    }

    // ---------------------------------------------------------------- the settings' text

    private static readonly string[] kNames =
    {
        "greenTunic", "greenCap", "greenSleeves", "blueTunic", "blueCap", "blueSleeves", "redTunic", "redCap", "redSleeves", "powerGlove", "titansMitt",
    };

    /// <summary>The colors of a setting's text, "greenTunic=#RRGGBB, blueCap=#RRGGBB..."; null: not such a text.</summary>
    public static int[] Read(string text)
    {
        var clothes = NoClothes();
        foreach (var one in (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = one.Split('=', StringSplitOptions.TrimEntries);
            int at = Array.FindIndex(kNames, n => n.Equals(kv[0], StringComparison.OrdinalIgnoreCase));
            if (kv.Length != 2 || at < 0 || !TryColor(kv[1], out clothes[at]))
                return null;
        }
        return clothes;
    }

    /// <summary>Those colors as a setting's text; "" with none chosen.</summary>
    public static string Write(int[] clothes)
    {
        var said = new List<string>();
        for (int i = 0; i < kClothes; i++)
            if (clothes[i] >= 0)
                said.Add($"{kNames[i]}={Hex(clothes[i])}");
        return string.Join(", ", said);
    }

    /// <summary>#RRGGBB as the Super Nintendo's color (BGR555, 5 bits per channel); false, and -1: not one.</summary>
    public static bool TryColor(string text, out int color)
    {
        color = -1;
        string v = text.Trim().TrimStart('#');
        if (v.Length != 6 || !int.TryParse(v, NumberStyles.HexNumber, null, out int rgb))
            return false;
        color = (rgb >> 19 & 31) | (rgb >> 11 & 31) << 5 | (rgb >> 3 & 31) << 10;
        return true;
    }

    /// <summary>#RRGGBB of a BGR555 color, each channel as the screen shows it (read back as the same 5 bits).</summary>
    public static string Hex(int c)
    {
        static int Of(int five) => five << 3 | five >> 2;
        return $"#{Of(c & 31):X2}{Of(c >> 5 & 31):X2}{Of(c >> 10 & 31):X2}";
    }
}
