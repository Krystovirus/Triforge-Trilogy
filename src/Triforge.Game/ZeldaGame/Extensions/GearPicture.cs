using System;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port addition: a mail, a sword or a shield shown by itself, in the colors the player chose for it (<see cref="LinkColors"/>,
/// <see cref="LinkGear"/>): the one Link finds and holds up, the one of the item menu, the one a shop sells. Only the picture: the game
/// draws them as always, in colors of the sprites and of the HUD that other things have too. With the game's own colors nothing here runs.
/// </summary>
public static class GearPicture
{
    private static bool On => GameHost.PortAdditions && !ParallelWorlds.On;   // (other pictures there)

    // ---------------------------------------------------------------- a mail

    private const int kCloth = 11, kShine = 12;   // of the sprite's 15 colors: the cloth and where the light falls on it; the rest is its belt, its collar

    // The color chosen for the tunic of a mail (0 green, 1 blue, 2 red); -1: the game's own, or a Link of other graphics, which has his.
    private static int Tunic(int mail) => (uint)mail < LinkColors.kMails && LinkColors.Chosen(LinkPart.Tunic, mail) is >= 0 and var c && LinkColors.IsGameLook(mail) ? c : -1;

    // (between the cloth and white, as far as the game's own is)
    private static ushort Lighter(int c)
    {
        static int Of(int five) => five + (31 - five) * 2 / 5;
        return (ushort)(Of(c & 31) | Of(c >> 5 & 31) << 5 | Of(c >> 10 & 31) << 10);
    }

    // ---------------------------------------------------------------- what Link gets

    /// <summary>The colors of a receipt (an item Link gets) that is a piece of his gear, by their place in its palette (BGR555 | 0x8000; 0: the palette's own); null: none chosen.</summary>
    public static ushort[] ColorsOfReceipt(int item)
    {
        if (!On)
            return null;
        if (item is 0x22 or 0x23 && Tunic(item - 0x21) is >= 0 and var cloth)
        {
            var colors = new ushort[16];
            (colors[kCloth], colors[kShine]) = ((ushort)(cloth | 0x8000), (ushort)(Lighter(cloth) | 0x8000));
            return colors;
        }
        return PieceOf(item) is { } piece ? LinkGear.RowOf(piece) : null;
    }

    private static GearPiece? PieceOf(int item) => item switch
    {
        0 or 0x49 => GearPiece.FighterSword, 1 or 0x50 => GearPiece.MasterSword, 2 => GearPiece.TemperedSword, 3 => GearPiece.GoldenSword,
        4 => GearPiece.FighterShield, 5 => GearPiece.RedShield, 6 => GearPiece.MirrorShield, _ => null,
    };

    /// <summary>The player's picture on a receipt that is a shield (<see cref="LinkGear.Picture"/>), where it is in its sprite; null: none.</summary>
    public static ushort[] PictureOfReceipt(int item) => !On ? null : item switch
    {
        4 => LinkGear.Moved(LinkGear.Picture(GearPiece.FighterShield), -4, 2),   // (the narrow one: in the first tiles)
        5 => LinkGear.Moved(LinkGear.Picture(GearPiece.RedShield), 0, 1),
        6 => LinkGear.Picture(GearPiece.MirrorShield),
        _ => null,
    };

    /// <summary>A receipt was drawn with the sprite at <paramref name="oam"/>, <paramref name="lower"/>: the second tile of a narrow one.</summary>
    internal static void Drawn(int oam, int item, bool lower = false) => Drawn(oam, ColorsOfReceipt(item), LinkGear.Moved(PictureOfReceipt(item), 0, lower ? -8 : 0));

    private static void Drawn(int oam, ushort[] colors, ushort[] picture)
    {
        if ((colors != null || picture != null) && ZeldaRtl.Env.ppu is { } ppu && oam - 0x800 >> 2 is >= 0 and < 128 and var entry)
            LinkGear.Give(ppu, entry, colors, picture);
    }

    // ---------------------------------------------------------------- what a shop sells

    // The shields sold: their tile, how much lower they are in it than when Link holds them, and where their edge's, their face's and their
    // pattern's colors are in the palette they are sold in.
    private static readonly (int Ware, GearPiece Piece, byte Tile, int Lower, int[] Places)[] kWares =
        { (8, GearPiece.FighterShield, 0xce, 2, new[] { 9, 11, 12 }), (9, GearPiece.RedShield, 0xcc, 1, new[] { 14, 10, 15 }) };

    /// <summary>A ware of a shop was drawn, its sprites from the current one on.</summary>
    internal static void OnWare(int ware)
    {
        int i = Array.FindIndex(kWares, w => w.Ware == ware);
        if (i < 0 || !On || !LinkGear.IsGameLook(kWares[i].Piece))
            return;
        var (_, piece, tile, lower, places) = kWares[i];
        ushort[] colors = null;
        for (int part = 0; part < LinkGear.kParts; part++)
            if (LinkGear.Chosen(piece, (GearPart)part) is >= 0 and var c)
                (colors ??= new ushort[16])[places[part]] = (ushort)(c | 0x8000);
        var picture = LinkGear.Moved(LinkGear.Picture(piece), 0, lower);
        for (int oam = Oam.GetOamCurPtr(), n = 0; n < 5 && (colors ?? picture) != null; n++, oam += 4)
            if (g_ram[oam + 2] == tile && g_ram[oam + 1] != 0xf0)
                Drawn(oam, colors, picture);
    }

    // ---------------------------------------------------------------- the file select

    /// <summary>A game file's Link was drawn on the file select, his sword and his shield (as the save has them) with the sprites from that one on.</summary>
    internal static void OnFile(int entry, int sword, int shield)
    {
        if (sword is >= 1 and <= LinkGear.kSwords && LinkGear.RowOf((GearPiece)(sword - 1)) is { } blade)
            for (int e = entry; e < entry + 2; e++)
                Drawn(0x800 + e * 4, blade, null);
        if (shield is >= 1 and <= LinkGear.kShields && (GearPiece)(LinkGear.kSwords + shield - 1) is var held)
            Drawn(0x800 + (entry + 2) * 4, LinkGear.RowOf(held), LinkGear.Picture(held));
    }

    // ---------------------------------------------------------------- the item menu

    // The first of the four tiles of each picture, as the item menu writes it: the swords, the shields, the mails.
    private static readonly ushort[] kIcons = { 0x2c64, 0x2c8a, 0x248a, 0x288a, 0x2cfd, 0x34ff, 0x2880, 0x3c68, 0x2c68, 0x2468 };
    private const int kShields = 4, kMirror = 6, kMails = 7;

    /// <summary>
    /// The color chosen for what a tile of a picture of the item menu shows, -1: as the menu has it. <paramref name="first"/>: the picture's first
    /// tile, <paramref name="quarter"/>: which of its four, <paramref name="place"/>: the color's in its palette (1 to 3).
    /// </summary>
    public static int InMenu(ushort first, int quarter, int place)
    {
        int icon = Array.IndexOf(kIcons, first);
        if (icon < 0 || place is not (1 or 2) || !On)
            return -1;
        if (icon >= kMails)
            return place == 1 ? Tunic(icon - kMails) : -1;
        var piece = (GearPiece)icon;
        GearPart? part = icon >= kShields ? place == 2 ? GearPart.Edge : icon == kMirror ? GearPart.Pattern : GearPart.Face
            : quarter == 3 ? null                                        // (its number)
            : icon == 0 ? place == 2 ? GearPart.Blade : GearPart.Hilt    // (the first sword is thin: its blade is the white)
            : quarter == 2 ? place == 1 ? GearPart.Hilt : null
            : place == 1 ? GearPart.Blade : quarter == 1 ? GearPart.Shine : null;
        return part is { } p && LinkGear.Chosen(piece, p) is >= 0 and var c && LinkGear.IsGameLook(piece) ? c : -1;
    }

    /// <summary>The picture whole that takes the place of one of the item menu: a shield with the player's own on it (BGR555 | 0x8000, 16 x 16); null: none.</summary>
    public static ushort[] WholeInMenu(ushort first) =>
        On && Array.IndexOf(kIcons, first) is >= kShields and < kMails and var icon && LinkGear.Picture((GearPiece)icon) is { } own
            ? LinkGear.Whole((GearPiece)icon, own, LinkGear.AllChosen) : null;

    /// <summary>A picture begins, the item menu on it: its sword, its shield and its mail are laid over the game's (<see cref="Ppu.hudPieces"/>).</summary>
    internal static void OnMenu(Ppu ppu)
    {
        ppu.menuPieces = false;
        if (main_module_index != 0x0e || submodule_index != 1 || !On)
            return;
        // (the menu is the lower half of the HUD's layer, which comes down)
        const int kColumns = 32, kMenu = 32;
        int map = ppu.bgLayer[2].tilemapAdr + (ppu.bgLayer[2].tilemapWider ? 2 : 1) * kMenu * kColumns;
        for (int at = 0; at < 31 * kColumns; at++)
            if (at % kColumns != kColumns - 1 && Array.IndexOf(kIcons, ppu.vram[map + at & 0x7fff]) >= 0 && IconAt(ppu, map + at, kColumns) is { } image)
            {
                ppu.hudPieces.Add(new Ppu.ExtObj { X = at % kColumns * 8, Y = (at / kColumns + kMenu) * 8 - 512, Width = 16, Height = 16, Image = image });
                ppu.menuPieces = true;
            }
    }

    // The picture of the menu whose first tile is there, in the colors chosen; null: nothing of it is.
    private static Ppu.ExtImage IconAt(Ppu ppu, int at, int columns)
    {
        ushort first = ppu.vram[at & 0x7fff];
        if (WholeInMenu(first) is { } whole)
        {
            var black = new ushort[256];
            for (int i = 0; i < 256; i++)
                black[i] = whole[i] != 0 ? whole[i] : (ushort)0x8000;   // (the game's own is under it)
            return new Ppu.ExtImage(16, 16, black);
        }
        var image = new Ppu.ExtImage(16, 16, new ushort[256]);
        bool any = false;
        for (int q = 0; q < 4; q++)
        {
            int tile = ppu.vram[at + (q >> 1) * columns + (q & 1) & 0x7fff];
            for (int y = 0; y < 8; y++)
            {
                int bits = (int)ppu.Row2bpp(ppu.bgLayer[2].tileAdr + (tile & 0x3ff) * 8 + ((tile & 0x8000) != 0 ? 7 - y : y));
                for (int x = 0; x < 8; x++)
                {
                    int bit = (tile & 0x4000) != 0 ? x : 7 - x, v = bits >> bit & 1 | (bits >> 8 + bit & 1) << 1;
                    if (v == 0 || InMenu(first, q, v) is not (>= 0 and var c))
                        continue;
                    image.Pixels[((q >> 1) * 8 + y) * 16 + (q & 1) * 8 + x] = (ushort)(c | 0x8000);
                    any = true;
                }
            }
        }
        return any ? image : null;
    }
}
