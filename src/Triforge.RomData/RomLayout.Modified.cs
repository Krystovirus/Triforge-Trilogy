using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Triforge.RomData;

public sealed partial class RomLayout
{
    /// <summary>
    /// A version's ROM with a patch Triforge does not know: everything where that ROM's code says it is (a patch that needs more
    /// room moves a table and changes the instructions that name it), else at the version's own place; the tables of the code it
    /// changes. The parts of <paramref name="fromOriginal"/> are the version's own.
    /// </summary>
    internal static RomLayout OfPatched(Rom rom, GameParts fromOriginal)
    {
        Rom original = rom.Base;
        RomLayout own = original.Version.Layout;
        var code = CodePlaces.Of(original);
        var followed = new HashSet<int>(UsaCode.Select(code.Its).Where(o => o != 0));

        // An address of the version's layout in this ROM: what the instructions that name it say, when all say the same.
        int At(int address) => (address & 0x8000) != 0 ? Named(address, code.Naming(address)) : address;
        int Named(int address, int[] named)
        {
            int moved = -1;
            followed.UnionWith(named);
            foreach (int operand in named)
            {
                byte instruction = original.GetByte(operand - 1);
                if (rom.GetByte(operand - 1) != instruction)
                    return address;   // (other code there)
                int here = (instruction & 0x0f) == 0x0f ? rom.Get24(operand) & 0x7fffff | address & 0x800000 : address & ~0xffff | rom.GetWord(operand);
                if ((here & 0x8000) == 0 || rom.Offset(here) >= rom.Length || moved >= 0 && moved != here)
                    return address;
                moved = here;
            }
            return moved >= 0 ? moved : address;
        }
        // An address its code writes one byte at a time (UsaCode: the low byte's instruction, the high one's, the bank's).
        int AtBytes(int address, int low, int high, int bank)
        {
            (low, high, bank) = (code.Its(low), code.Its(high), code.Its(bank));
            if (new[] { low, high, bank }.Any(o => o == 0 || rom.GetByte(o - 1) != original.GetByte(o - 1)))
                return address;
            int here = rom.GetByte(bank) << 16 | rom.GetByte(high) << 8 | rom.GetByte(low) | address & 0x800000;
            return (here & 0x8000) != 0 && rom.Offset(here) < rom.Length ? here : address;
        }

        var L = (RomLayout)own.MemberwiseClone();
        bool Its(GameParts part)
        {
            rom.Reading = part;   // (said for a part that cannot be read)
            return (fromOriginal & part) == 0;
        }
        if (Its(GameParts.Music))
        {
            L.SoundBankIntro = AtBytes(own.SoundBankIntro, 0x808902, 0x808906, 0x80890A);
            L.SoundBankIndoor = AtBytes(own.SoundBankIndoor, 0x808926, 0x80892A, 0x80892E);
            L.SoundBankEnding = AtBytes(own.SoundBankEnding, 0x808932, 0x808936, 0x80893A);
            // other songs than the game's: its banks as they are, for the game's own sound driver
            L.RawSoundBanks = Music.Songs.Any(s => !Music.RawBank(rom, L, s).AsSpan().SequenceEqual(Music.RawBank(original, own, s)));
        }
        if (Its(GameParts.World))
        {
            L.OwAreaHeads = At(L.OwAreaHeads); L.OwIsSmall = At(L.OwIsSmall); L.OwAuxTileTheme = At(L.OwAuxTileTheme); L.OwBgPalettes = At(L.OwBgPalettes);
            L.OwSignText = At(L.OwSignText); L.OwMusicSets = At(L.OwMusicSets); L.OwMusicSets2 = At(L.OwMusicSets2); L.OwSecretsOffs = At(L.OwSecretsOffs);
            L.OwSpritesBeginning = At(L.OwSpritesBeginning); L.OwSpritesFirstPart = At(L.OwSpritesFirstPart); L.OwSpritesSecondPart = At(L.OwSpritesSecondPart);
            L.OwSpriteGfx = At(L.OwSpriteGfx); L.OwSpritePalettes = At(L.OwSpritePalettes);
            L.OwEntranceArea = At(L.OwEntranceArea); L.OwEntrancePos = At(L.OwEntrancePos); L.OwEntranceId = At(L.OwEntranceId);
            L.OwHolePos = At(L.OwHolePos); L.OwHoleArea = At(L.OwHoleArea); L.OwHoleEntrance = At(L.OwHoleEntrance);
            L.OwHibytesPtrs = At(L.OwHibytesPtrs); L.OwLobytesPtrs = At(L.OwLobytesPtrs);
            L.Map8DataToTileAttr = At(L.Map8DataToTileAttr); L.SomeTileAttr = At(L.SomeTileAttr);
            L.Map32ToMap16 = own.Map32ToMap16.Select(At).ToArray();
            var e = own.OwExits;
            L.OwExits = new ExitTables
            {
                Room = At(e.Room), ScreenIndex = At(e.ScreenIndex), LoadOffs = At(e.LoadOffs), ScrollY = At(e.ScrollY), ScrollX = At(e.ScrollX),
                PosY = At(e.PosY), PosX = At(e.PosX), CameraY = At(e.CameraY), CameraX = At(e.CameraX), Unk1 = At(e.Unk1), Unk3 = At(e.Unk3),
                NormalDoor = At(e.NormalDoor), FancyDoor = At(e.FancyDoor),
            };
            var s = own.OwSpecialExits;
            L.OwSpecialExits = new SpecialExitTables
            {
                Dir = At(s.Dir), SprGfx = At(s.SprGfx), AuxGfx = At(s.AuxGfx), PalBg = At(s.PalBg), PalSpr = At(s.PalSpr), Top = At(s.Top), Bottom = At(s.Bottom),
                Left = At(s.Left), Right = At(s.Right), LeftEdgeOfMap = At(s.LeftEdgeOfMap), Unk4 = At(s.Unk4), Unk6 = At(s.Unk6), Unk5 = At(s.Unk5), Unk7 = At(s.Unk7),
            };
            var t = own.OwTravel;
            L.OwTravel = new TravelTables
            {
                ScreenIndex = At(t.ScreenIndex), LoadOffs = At(t.LoadOffs), ScrollY = At(t.ScrollY), ScrollX = At(t.ScrollX), PosY = At(t.PosY), PosX = At(t.PosX),
                CameraY = At(t.CameraY), CameraX = At(t.CameraX), Unk1 = At(t.Unk1), Unk3 = At(t.Unk3), WhirlpoolSrcArea = At(t.WhirlpoolSrcArea),
            };
        }
        if (Its(GameParts.Dungeons))
        {
            L.RoomData = At(L.RoomData); L.RoomHeaderOffs = At(L.RoomHeaderOffs); L.RoomHeaderZeros = At(L.RoomHeaderZeros);
            if (code.Its(0x81B5E7) is not 0 and var bank && rom.GetByte(bank - 1) == original.GetByte(bank - 1))
                L.RoomHeaderBank = rom.GetByte(bank) << 16;
            L.RoomSprites = At(L.RoomSprites); L.RoomTeleMsg = At(L.RoomTeleMsg); L.RoomSecrets = At(L.RoomSecrets);
            L.Chests = At(L.Chests); L.PitsHurtPlayer = At(L.PitsHurtPlayer); L.OverlayRooms = At(L.OverlayRooms); L.DefaultRooms = At(L.DefaultRooms);
            L.StartingPointEntrance = At(L.StartingPointEntrance);
            L.DungAttrsForTileOffs = At(L.DungAttrsForTileOffs); L.DungAttrsForTile = At(L.DungAttrsForTile);
            L.MovableBlockDataInit = At(L.MovableBlockDataInit); L.TorchDataInit = At(L.TorchDataInit);
            L.Entrances = Moved(own.Entrances); L.StartingPoints = Moved(own.StartingPoints);
            EntranceTables Moved(EntranceTables e) => new()
            {
                Room = At(e.Room), RelativeCoords = At(e.RelativeCoords), ScrollX = At(e.ScrollX), ScrollY = At(e.ScrollY), PlayerY = At(e.PlayerY), PlayerX = At(e.PlayerX),
                CameraX = At(e.CameraX), CameraY = At(e.CameraY), Blockset = At(e.Blockset), Floor = At(e.Floor), Palace = At(e.Palace),
                DoorwayOrientation = e.DoorwayOrientation == 0 ? 0 : At(e.DoorwayOrientation), StartingBg = At(e.StartingBg), Quadrant1 = At(e.Quadrant1),
                Quadrant2 = At(e.Quadrant2), DoorSettings = At(e.DoorSettings), Music = At(e.Music),
            };
        }
        if (Its(GameParts.Maps))
        {
            L.DungMapFloorLayout = At(L.DungMapFloorLayout); L.DungMapTiles = At(L.DungMapTiles);
        }
        if (Its(GameParts.Pictures))
            L.GfxPtrTable = At(L.GfxPtrTable);
        L.Misc = own.Misc.Select(m => Its(PartOf(m.Name)) ? new Raw(m.Name, m.Words, At(m.Addr), m.Count) : m).ToArray();

        if (Its(GameParts.Ending))
        {
            if (own.Ending is { } end)
                L.Ending = new EndingWords { CreditsText = At(end.CreditsText), CreditsOffs = At(end.CreditsOffs), Ending0Offs = At(end.Ending0Offs), Ending0Data = At(end.Ending0Data), FillWord = end.FillWord };
            else
                L.Misc = EndingWhere(rom, L.Misc);
        }

        // a text of the version's own kind is read by the version's own code: one with other code writes its text another way
        if (own.OwnText is { } text && Its(GameParts.Texts)
            && text.Code.Any(c => !rom.GetBytes(c.From, c.To - c.From).AsSpan().SequenceEqual(original.GetBytes(c.From, c.To - c.From))))
            throw new InvalidDataException("Its texts are kept another way.");
        if (own.FontSecondHalf != 0 && Its(GameParts.Texts))
            L.FontSecondHalf = own.FontSecondHalf + TextLanguages.LettersMoved(rom);

        // the tables of its code: the version's own list, and the USA's own that the patch changes
        if (Its(GameParts.Screens))
        {
            var changed = new HashSet<string>();
            bool ownFont = Its(GameParts.Texts) && TextLanguages.HasPortugueseLetters(rom);   // (its file screens' tiles are put in order: Font.InOrder)
            rom.Reading = GameParts.Screens;
            // where a table is now, and whether the patch changes it; null: it is not what it was
            Raw Now(Raw t)
            {
                int size = t.Count * (t.Words ? 2 : 1);
                if (size <= 2 && rom.GetByte(t.Addr - 1) != original.GetByte(t.Addr - 1))
                    return null;   // (a number in an instruction: other code there)
                int at = t.Addr;
                for (int before = 0; size > 2 && before < 3; before++)   // (a loop that counts down to 1 names it one byte before, or two)
                    if (code.Naming(t.Addr - before) is { Length: > 0 and <= 4 } named)
                    {
                        at = Named(t.Addr - before, named) + before;
                        break;
                    }
                int count = Stripes.Contains(t.Name) ? StripesLength(rom, at) : t.Count;
                if (count < 0)
                    return null;
                int read = count * (t.Words ? 2 : 1);
                if (!rom.GetBytes(at, read).AsSpan().SequenceEqual(original.GetBytes(t.Addr, read)))
                    changed.Add(t.Name);
                else
                    count = t.Count;
                return new Raw(t.Name, t.Words, at, count);
            }
            Raw NowOrOwn(Raw t) => Now(t) ?? t with { Original = true };
            var others = code.Tables.Select(Now).Where(t => t != null && (changed.Contains(t.Name) || ownFont && IsFileScreen(t.Name))).ToList();
            L.CodeTables = [.. (own.CodeTables ?? []).Select(NowOrOwn), .. others];
            L.CodeOperands = own.CodeOperands?.Select(NowOrOwn).ToArray();
            L.CodeTablePrefixes = own.CodeTablePrefixes?.Select(NowOrOwn).ToArray();
            var constants = (own.CodeConstants ?? []).ToList();
            foreach (var (name, usa) in UsaWordsInCode)
            {
                int[] at = usa.Select(code.Its).ToArray();
                if (constants.Any(c => c.Name == name) || at.Contains(0) || at.Any(a => rom.GetByte(a - 1) != original.GetByte(a - 1)) || at.All(a => rom.GetWord(a) == original.GetWord(a)))
                    continue;
                constants.Add((name, at.SelectMany(a => rom.GetBytes(a, 2)).ToArray()));
                changed.Add(name);
            }
            L.CodeConstants = constants;
            L.PatchedTables = changed;
        }
        L.Followed = followed;
        return L;
    }

    /// <summary>The operands of the version's code <see cref="OfPatched"/> followed.</summary>
    internal IReadOnlyCollection<int> Followed = [];

    /// <summary>The names of the tables of the code a patch changes (<see cref="OfPatched"/>).</summary>
    internal IReadOnlyCollection<string> PatchedTables = [];

    /// <summary>Where a version's ROM has the tables of its code the game takes: in its file, how many bytes; its name screen's too.</summary>
    internal static IEnumerable<(int At, int Length)> TablesAt(Rom original)
    {
        var L = original.Version.Layout;
        return CodePlaces.Of(original).Tables.Concat(L.CodeTables ?? []).Concat(L.CodeOperands ?? []).Concat(L.CodeTablePrefixes ?? [])
            .Select(t => (original.Offset(t.Addr), t.Count * (t.Words ? 2 : 1))).Append((original.Offset(L.NameFileRom), L.NameFileRomLength));
    }

    /// <summary>Where a version's code names the game's data: the instructions a patch changes when it moves it.</summary>
    internal sealed class CodePlaces
    {
        private static CodePlaces s_last;
        private readonly string _sha1;
        private readonly Dictionary<int, List<int>> _naming = [];
        private readonly Dictionary<int, int> _its;

        /// <summary>The tables of the USA's code that are the same in this version, at its places.</summary>
        public Raw[] Tables { get; }

        public static CodePlaces Of(Rom original) => s_last is { } last && last._sha1 == original.Sha1 ? last : s_last = new CodePlaces(original);

        private CodePlaces(Rom original)
        {
            _sha1 = original.Sha1;
            string version = original.Version.Layout.CodeRevision;
            Tables = version == "us" ? UsaTables : UsaTables.Zip(TablesOfOthers[version], (t, at) => at == 0 ? null : t with { Addr = at }).Where(t => t != null).ToArray();
            _its = UsaCode.Zip(version == "us" ? UsaCode : CodeOfOthers[version]).ToDictionary(p => p.First, p => p.Second);
            // every operand of an instruction that reads an address, in the banks that hold code: what looks like one in data is harmless
            byte[] rom = original.ToArray();
            foreach (int bank in new[] { 0x00, 0x01, 0x02, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0a, 0x0b, 0x0c, 0x0d, 0x0e, 0x1b, 0x1d, 0x1e })
                for (int i = bank * 0x8000 + 1; i < (bank + 1) * 0x8000 - 2; i++)
                {
                    // (a 24-bit address, or a 16-bit one in the code's own bank)
                    int its = rom[i - 1] is 0xaf or 0xbf or 0xcf or 0xdf or 0x6f or 0x7f or 0xef or 0xff or 0x0f or 0x1f or 0x2f or 0x3f ? rom[i + 2] & 0x7f
                        : rom[i - 1] is 0xbd or 0xb9 or 0xad or 0xbc or 0xbe or 0xdd or 0xd9 or 0xcd or 0x7d or 0x79 or 0x3d or 0x39 or 0x1d or 0x19 ? bank : -1;
                    if (its < 0 || rom[i + 1] < 0x80)
                        continue;
                    int address = its << 16 | rom[i + 1] << 8 | rom[i];
                    if (!_naming.TryGetValue(address, out var all))
                        _naming[address] = all = [];
                    all.Add(0x800000 | bank << 16 | 0x8000 | i % 0x8000);
                }
        }

        /// <summary>The operands of its code that name an address.</summary>
        public int[] Naming(int address) => _naming.TryGetValue(address & 0x7fffff, out var all) ? [.. all] : [];

        /// <summary>An instruction of <see cref="UsaCode"/> in this version; 0: it has none.</summary>
        public int Its(int usa) => _its[usa];
    }

    // The words of the end are where their own lists say, as long as they say (a patch may have moved them elsewhere in the bank: its
    // lists count from the same place). Read as the game reads them: a list that leads to something else would stop it, so the
    // original's are kept (InvalidDataException).
    private static IReadOnlyList<Raw> EndingWhere(Rom rom, IReadOnlyList<Raw> misc)
    {
        rom.Reading = GameParts.Ending;
        Raw Of(string name) => misc.First(m => m.Name == name);
        static InvalidDataException Wrong() => new("The words of its end are kept another way.");
        // the places' names: sixteen texts one after the other, each of lines (where, how long, its letters)
        Raw offs = Of("kEnding0_Offs"), data = Of("kEnding0_Data");
        int[] at = rom.GetWords(offs.Addr, offs.Count).Select(o => data.Addr & ~0xffff | data.Addr + o & 0xffff).ToArray();
        for (int k = 0; k + 1 < at.Length; k++)
        {
            int p = at[k], written = 3;
            while (p < at[k + 1] && written < 0x200)
            {
                int letters = (rom.GetByte(p + 3) >> 1 & 0x7f) + 1;
                p += 4 + letters;
                written += 2 + letters;
            }
            if (p != at[k + 1] || written >= 0x200)
                throw Wrong();
        }
        // the credits: each line where it begins, how long, its letters; or 0xFF, an empty one
        Raw lines = Of("kEnding_Credits_Offs"), text = Of("kEnding_Credits_Text");
        int first = 0xffffff, end = 0;
        foreach (int o in rom.GetWords(lines.Addr, lines.Count))
        {
            int line = text.Addr & ~0xffff | text.Addr + o & 0xffff, letters = rom.GetByte(line) == 0xff ? -1 : rom.GetByte(line + 1) + 1 >> 1;
            if (letters is 0 or > 32)
                throw Wrong();
            first = Math.Min(first, line);
            end = Math.Max(end, line + 2 + letters);
        }
        if (end - first > 0x4000)
            throw Wrong();
        return misc.Select(m => m.Name switch
        {
            "kEnding0_Data" => m with { Addr = at[0], Count = at[^1] - at[0] },
            "kEnding0_Offs" => m with { From = at[0] - data.Addr },
            "kEnding_Credits_Text" => m with { Addr = first, Count = end - first },
            "kEnding_Credits_Offs" => m with { From = first - text.Addr },
            _ => m,
        }).ToArray();
    }

    /// <summary>What part of the game a table of the code is.</summary>
    internal static GameParts PartOfTable(string name)
    {
        bool Is(params string[] first) => first.Any(f => name.StartsWith(f, StringComparison.Ordinal));
        return Is("kHud", "kProgress", "kSelectFile", "kCopyFile", "kKILLFile", "kName", "kAttract", "kGameOver", "kEnding", "kFile", "FileSelect", "CopyFile", "KILL", "NameFile") ? GameParts.Screens
            : Is("kSetFixedCol", "kGetOwBgColor", "kPolyhedralPalette") ? GameParts.Colors
            : Is("kMainTilesets", "kAuxTilesets", "kSpriteTilesets", "kPoly", "kIntro") ? GameParts.Pictures
            : Is("kOwMap", "kDungMap") ? GameParts.Maps : GameParts.Rules;
    }

    /// <summary>What part of the game a block of <see cref="Misc"/> is.</summary>
    internal static GameParts PartOf(string misc) =>
        misc.StartsWith("kPalette", StringComparison.Ordinal) || misc is "kHudPalData" or "kOverworldMapPaletteData" ? GameParts.Colors
        : misc.StartsWith("kEnding", StringComparison.Ordinal) ? GameParts.Ending
        : misc is "kOverworldMapGfx" or "kLightOverworldTilemap" or "kDarkOverworldTilemap" ? GameParts.Maps : GameParts.World;

    /// <summary>The instructions of the USA's code read here and in TextLanguages.Modified.cs (their operands); in the other versions:
    /// CodeOfOthers, found by the code around them.</summary>
    private static readonly int[] UsaCode = new[]
    {
        0x808902, 0x808906, 0x80890A, 0x808926, 0x80892A, 0x80892E, 0x808932, 0x808936, 0x80893A,   // the sound banks (Sound_LoadIntroSongBank...)
        0x81B5E7,   // the rooms' headers' bank
        0x8DE46D, 0x8DE473, 0x8DE7A9, 0x8DE7AF, 0x8BFEA9, 0x8BFEB3, 0x8BFE75, 0x8ED645, 0x8ED64F, 0x8ED640, 0x8ED625,   // UsaWordsInCode
        0x8EC6ED, 0x8ED3EF, 0x8ED3F5, 0x8ED43C, 0x8ED437, 0x8ECBB8, 0x8ECBB3, 0x8ECB8D,   // its text: words, messages, letters, widths
    };

    /// <summary>The words the USA's code holds in its instructions: the place of each (the game's tables of the same names).</summary>
    private static readonly (string Name, int[] At)[] UsaWordsInCode =
    {
        ("kHudItemLabel", new[] { 0x8DE46D, 0x8DE473 }), ("kHudDoLabel", new[] { 0x8DE7A9, 0x8DE7AF }),
        ("kSetFixedCol_Light", new[] { 0x8BFEA9 }), ("kSetFixedCol_Dark", new[] { 0x8BFEB3 }), ("kSetFixedCol_Special", new[] { 0x8BFE75 }),
        ("kGetOwBgColor_Light", new[] { 0x8ED645 }), ("kGetOwBgColor_Dark", new[] { 0x8ED64F }), ("kGetOwBgColor_Special", new[] { 0x8ED640 }),
        ("kGetOwBgColor_Default", new[] { 0x8ED625 }),
    };

    // the file screens' tables and the introduction's: VRAM uploads, as long as they say
    private static readonly string[] Stripes =
    {
        "kSelectFile_Func3_Data", "kCopyFile_SelectionAndBlinker_Tab", "kCopyFile_SelectionAndBlinker_Tab1",
        "kCopyFile_TargetSelectionAndBlink_Tab0", "kCopyFile_TargetSelectionAndBlink_Tab2", "kKILLFile_ChooseTarget_Tab", "kKILLFile_ChooseTarget_Tab2",
        "kAttract_Legendgraphics_0", "kAttract_Legendgraphics_1", "kAttract_Legendgraphics_2", "kAttract_Legendgraphics_3",
    };

    /// <summary>A file screen's words: VRAM uploads to the text's layer.</summary>
    internal static bool IsFileScreen(string table) => Stripes.Contains(table) && !table.StartsWith("kAttract", StringComparison.Ordinal);

    // How long a table of VRAM uploads is, its end byte included; -1: it is no such table.
    private static int StripesLength(Rom rom, int at)
    {
        int p = 0;
        while (p < 0x400)
        {
            if ((rom.GetByte(at + p) & 0x80) != 0)
                return p == 0 ? -1 : p + 1;
            int flags = rom.GetByte(at + p + 2), count = ((flags & 0x3f) << 8 | rom.GetByte(at + p + 3)) + 1;
            p += 4 + ((flags & 0x40) != 0 ? 2 : count);
        }
        return -1;
    }
}
