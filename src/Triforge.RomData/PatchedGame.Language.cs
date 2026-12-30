using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Triforge.RomData;

public sealed partial class PatchedGame
{
    // Short words each language says all the time, written without the letters of its own (the patch may keep those anywhere).
    private static readonly (string Language, string[] Words)[] kOften =
    {
        ("us", new[] { "the", "you", "and", "of", "is", "this", "with", "your", "have", "it" }),
        ("es", new[] { "que", "los", "una", "con", "por", "las", "del", "eres", "puedes", "muy" }),
        ("pt", new[] { "que", "uma", "com", "os", "voc", "seu", "para", "isso", "mas", "pode" }),
        ("fr", new[] { "les", "des", "vous", "une", "est", "dans", "pour", "avec", "votre", "tu" }),
        ("de", new[] { "der", "die", "und", "das", "ist", "ich", "nicht", "ein", "du", "mit" }),
        ("it", new[] { "che", "il", "di", "per", "non", "della", "sono", "gli", "con", "questo" }),
        ("nl", new[] { "het", "een", "van", "je", "niet", "ik", "dat", "met", "deze", "naar" }),
        ("sv", new[] { "och", "att", "det", "som", "jag", "med", "har", "inte", "den", "av" }),
        ("pl", new[] { "nie", "jest", "na", "do", "to", "ja", "tego", "jak", "ale", "od" }),
        ("fi", new[] { "on", "ja", "ei", "se", "sinun", "olen", "sen", "mutta", "ovat", "jos" }),
        ("id", new[] { "yang", "dan", "ini", "kau", "itu", "untuk", "dengan", "aku", "ada", "tidak" }),
    };

    /// <summary>The language the patched ROM's dialogue is written in, by its short words; its version's when no other one is plain.</summary>
    public static string LanguageOf(Rom original, Rom patched)
    {
        string text;
        try
        {
            var rom = Rom.From(patched.ToArray(), original);
            // (its texts alone: a part that cannot be read does not hide the language)
            rom.Version = RomVersions.Modified(rom, null, GameParts.All & ~GameParts.Texts);
            if (rom.Version.Text?.ReadAs is { } own)   // (letters written in a way of its own: the Portuguese translation's)
                return own;
            if (rom.Version.Text == null)   // (Japan's: no letters of ours)
                return original.Version.Language;
            text = Plain(rom);
        }
        catch (Exception ex) when (ex is InvalidDataException or IndexOutOfRangeException or ArgumentException) { return original.Version.Language; }
        var count = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
        int said = count.Values.Sum();
        var best = kOften.Select(k => (k.Language, Found: k.Words.Sum(count.GetValueOrDefault))).OrderByDescending(k => k.Found).ToArray();
        // (plain: one word in twenty, and well before the next language)
        string its = original.Version.Language, seen = best[0].Found * 20 > said && best[0].Found * 5 > best[1].Found * 6 ? best[0].Language : its;
        return (seen, its) is ("us", "en") or ("fr", "fr-c") ? its : seen;   // (Europe's English, Canada's French)
    }

    // Its messages in small letters, a space for everything that is none.
    private static string Plain(Rom rom)
    {
        var info = rom.Version.Text;
        var words = Text.ReadRawDictionary(rom, info);
        var said = new StringBuilder();
        void Say(int c) => said.Append(c < 26 ? (char)('a' + c) : c is >= 26 and < 52 ? (char)('a' + c - 26) : ' ');
        foreach (byte[] m in Text.ReadRawMessages(rom, rom.Version.Language))
        {
            for (int i = 0; i < m.Length; i++)
            {
                int c = m[i];
                if (c >= info.DictBaseDec)
                {
                    if (c - info.DictBaseDec < words.Count)
                        foreach (byte w in words[c - info.DictBaseDec])
                            Say(w);
                }
                else if (c >= info.CommandStart && c - info.CommandStart < info.CommandLengths.Length)
                {
                    said.Append(' ');
                    i += info.CommandLengths[c - info.CommandStart] - 1;
                }
                else
                    Say(c);
            }
            said.Append(' ');
        }
        return said.ToString();
    }
}
