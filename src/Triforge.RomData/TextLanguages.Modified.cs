using System.Collections.Generic;

namespace Triforge.RomData;

internal static partial class TextLanguages
{
    /// <summary>Where a version's ROM keeps its text's words and the messages after its first bank: in its file, how many bytes.</summary>
    public static IEnumerable<(int At, int Length)> TextAt(Rom original)
    {
        if (OfPatched(Rom.From(original.ToArray(), original), GameParts.None) is not { } its)
            yield break;
        int end = its.DictionaryPointers & 0xff0000 | original.GetWord(its.DictionaryPointers + its.DictionaryCount * 2);
        yield return (original.Offset(its.DictionaryPointers), end - its.DictionaryPointers);
        int last = its.RomAddrs[1];
        while (original.GetByte(last) != its.Finish) last++;
        yield return (original.Offset(its.RomAddrs[1]), last + 1 - its.RomAddrs[1]);
    }

    /// <summary>
    /// The text of a version's ROM with a patch on it: the version's codes, its messages, words, letters and widths where its code
    /// says they are. Its letters may be another alphabet's: nothing here names them, its messages are taken as they are. Null: a
    /// version whose text is of its own kind (RomLayout.OwnText).
    /// </summary>
    public static TextLanguage OfPatched(Rom rom, GameParts fromOriginal)
    {
        Rom original = rom.Base;
        if (original.Version.Layout.OwnText != null)
            return null;
        var own = All[original.Version.Language];
        var code = RomLayout.CodePlaces.Of(original);
        bool its = (fromOriginal & GameParts.Texts) == 0;
        // an operand of its code, if the instruction is the version's still
        int Word(int usa)
        {
            int operand = code.Its(usa);
            return its && rom.GetByte(operand - 1) == original.GetByte(operand - 1) && (rom.GetWord(operand) & 0x8000) != 0 ? rom.GetWord(operand) : original.GetWord(operand);
        }
        int Bank(int usa)
        {
            int operand = code.Its(usa);
            return ((its && rom.GetByte(operand - 1) == original.GetByte(operand - 1) ? rom : original).GetByte(operand) | 0x80) << 16;
        }
        // the messages after the first bank's: named by an instruction, or (France, Germany, Canada) in a list of the code
        int Second()
        {
            if (code.Its(0x8ED437) != 0)
                return Bank(0x8ED43C) | Word(0x8ED437);
            int there = rom.Get24(kSecondBankOfEuropeans) | 0x800000;
            return its && (there & 0x8000) != 0 && rom.Offset(there) < rom.Length ? there : original.Get24(kSecondBankOfEuropeans) | 0x800000;
        }
        int words = code.Its(0x8EC6ED) & 0xff0000 | Word(0x8EC6ED);
        // (the pointers of the words end where the first word begins)
        Rom from = its ? rom : original;
        int count = ((from.GetWord(words) - (words & 0xffff)) >> 1) - 1;
        if (count is <= 0 || count > 0xff - own.DictBaseDec)
            count = ((original.GetWord(words) - (words & 0xffff)) >> 1) - 1;
        return new TextLanguage
        {
            CommandLengths = own.CommandLengths, CommandNames = own.CommandNames,
            DictionaryPointers = words, DictionaryCount = count,
            RomAddrs = new[] { Bank(0x8ED3EF) | Word(0x8ED3F5), Second() },
            Letters = Bank(0x8ECBB8) | Word(0x8ECBB3), Widths = code.Its(0x8ECB8D) & 0xff0000 | Word(0x8ECB8D),
            CommandStart = own.CommandStart, SwitchBank = own.SwitchBank, Finish = own.Finish, DictBaseEnc = own.DictBaseEnc, DictBaseDec = own.DictBaseDec,
            EscapeCharacter = -1, NewEncoder = false,
            ReadAs = its && HasPortugueseLetters(rom) ? "pt" : null,
        };
    }

    // The French, German and Canadian versions' list of where their text goes on: 24 bits (9F:FE6A + 0x88 * 2, beside Text_GenerateMessagePointers).
    private const int kSecondBankOfEuropeans = 0x9FFF7A;

    /// <summary>How far a patch moved the letters of a version's text.</summary>
    internal static int LettersMoved(Rom rom) =>
        OfPatched(rom, GameParts.None).Letters - OfPatched(Rom.From(rom.Base.ToArray(), rom.Base), GameParts.None).Letters;

    // The Portuguese translation's code for its letters with accents: where the USA's asks whether a byte is a command (8E:C50F,
    // CMP #$67), a long branch to its own, which takes the byte after 0x62 for one of 121 letters (their widths and tiles: Font).
    internal static bool HasPortugueseLetters(Rom rom)
    {
        if (rom.Base.Version.Language != "us" || rom.GetByte(0x8EC50F) != 0x82)
            return false;
        int to = 0x8E0000 | ((rom.GetWord(0x8EC510) + 0xC512) & 0xffff);
        return to is >= 0x8E8000 and < 0x8EFFF0 && rom.GetWord(to) == 0x67c9 && rom.GetWord(to + 7) == ((LangPT.EscapeCharacter << 8) | 0xc9);
    }
}
