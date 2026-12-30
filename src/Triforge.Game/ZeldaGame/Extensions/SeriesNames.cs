using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (option "Names of the later games", <see cref="Features.kFeatures0_SeriesNames"/>): the English game's texts and its item
/// menu with the names the later games gave: the ocarina, the fairies, the golden bee, the Pegasus Boots, the sages, the potions,
/// the blue pendant of Wisdom and the red one of Power. The game's own text is changed as it is shown, word by word, its lines cut
/// again where they became too long; a mod's text is as its author wrote it.
/// </summary>
public static class SeriesNames
{
    private const int kLineWidth = 168;                    // a line of the text box, in pixels
    private const char kSign = '\ue000', kCommand = '\uf000';   // a sign of the font that is not one letter; a command (its number in the list)
    private const string Gap = "[ \uf000-\uf8ff]+";        // between two words: a space, or a new line

    private static readonly (Regex What, MatchEvaluator Named)[] s_words =
    {
        (new("(?<=[Ff])aerie(s?)\\b"), m => m.Groups[1].Length != 0 ? "airies" : "airy"),
        (new("\\bFlute\\b"), _ => "Ocarina"), (new("\\bflute\\b"), _ => "ocarina"),
        (new($"(?<=\\bPegasus{Gap})Shoes\\b"), _ => "Boots"),
        (new($"\\bwise({Gap})men('s)?"), m => (m.Groups[2].Length != 0 ? "sages'" : "sages") + m.Groups[1].Value.Replace(" ", "")),
        (new("\\bMedicine\\b"), _ => "Potion"), (new("\\bmedicine\\b"), _ => "potion"),
        (new($"(?<=\\bPendant{Gap}[Oo]f{Gap})(Power|Wisdom)\\b"), m => m.Value == "Power" ? "Wisdom" : "Power"),
    };

    // The names of the item menu: a line of eight letters each.
    private static readonly (string Line, string Named)[] s_menu =
    {
        ("FLUTE", "OCARINA"), ("FAERIE", "FAIRY"), ("MEDICINE", "POTION"),
    };

    private static readonly Dictionary<int, byte[]> s_texts = new();
    private static (byte[] Data, int At) s_of;   // the game's text they were made from

    /// <summary>The game played has English texts of its own to name anew (not a Japanese, French... one, nor Parallel Worlds).</summary>
    public static bool Exist => !JapaneseMessages.InUse && !ParallelWorlds.On && DialogueAlphabets.Language is null or "us" or "en";

    private static bool On => (Features.enhanced_features0 & Features.kFeatures0_SeriesNames) != 0 && Exist;

    /// <summary>One of the game's messages with these names, as the text box reads it (one byte more at its end); null: as the game has it.</summary>
    internal static byte[] Text(int message)
    {
        if (!On)
            return null;
        var from = (ZeldaRtl.Env.dialogueData, ZeldaRtl.Env.dialogueDataOffset);
        if (s_of != from)
        {
            s_texts.Clear();
            s_of = from;
        }
        if (!s_texts.TryGetValue(message, out var text))
            s_texts[message] = text = Named(message);
        return text;
    }

    private static byte[] Named(int message)
    {
        var m = TypeHelpers.FindIndexInMemblk(TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 1), message);
        if (m.ptr == null)
            return null;
        string[] letters = DialogueAlphabets.Current;
        var commands = new List<(byte[] Code, bool EndsLine)>();
        var read = new StringBuilder();
        Read(m, TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 0));
        string own = read.ToString(), named = own;
        foreach (var (what, name) in s_words)
            named = what.Replace(named, name);
        if (named == own)
            return null;
        named = Lines(named);
        var o = new List<byte>();
        foreach (char c in named)
        {
            if (c >= kCommand)
                o.AddRange(commands[c - kCommand].Code);
            else
                o.Add((byte)(c >= kSign ? c - kSign : Array.IndexOf(letters, c.ToString())));
        }
        o.Add(0);
        return o.ToArray();

        void Read(MemBlk from, MemBlk dictionary)
        {
            for (int i = from.offset, end = from.offset + from.size; i < end;)
            {
                byte c = from.ptr[i++];
                if (c >= Messaging.DictionaryStart)
                {
                    Read(TypeHelpers.FindIndexInMemblk(dictionary, c - Messaging.DictionaryStart), dictionary);
                    continue;
                }
                var (command, value, endsLine) = Messaging.ReadCode(c, i < end ? from.ptr[i] : (byte)0);
                if (!command)
                    read.Append(c < letters.Length && letters[c].Length == 1 ? letters[c][0] : (char)(kSign + c));
                else
                {
                    read.Append((char)(kCommand + commands.Count));
                    commands.Add((value ? new[] { c, from.ptr[i++] } : new[] { c }, endsLine));
                }
            }
        }

        // A line that became too long gives its last word to the next one.
        string Lines(string text)
        {
            byte[] widths = Widths(out int at);
            var sb = new StringBuilder(text);
            int start = 0, width = 0, space = -1;
            for (int i = 0; i < sb.Length; i++)
            {
                char c = sb[i];
                if (c >= kCommand)
                {
                    if (commands[c - kCommand].EndsLine)
                        (start, width, space) = (i + 1, 0, -1);
                    continue;
                }
                if (c == ' ' && i > start)
                    space = i;
                width += widths[at + (c >= kSign ? c - kSign : Array.IndexOf(letters, c.ToString()))];
                if (width <= kLineWidth || space < 0)
                    continue;
                int next = i;
                while (next < sb.Length && !(sb[next] >= kCommand && commands[sb[next] - kCommand].EndsLine))
                    next++;
                if (next == sb.Length)
                    break;   // (the last line: nowhere to go)
                string word = sb.ToString(space + 1, next - space - 1);
                while (next < sb.Length && sb[next] >= kCommand)
                    next++;
                sb.Insert(next, word + " ").Remove(space, word.Length + 1);
                i = start - 1;   // (this line again, then the next one)
                (width, space) = (0, -1);
            }
            return sb.ToString();
        }
    }

    /// <summary>A line of the ending's scenes ("flute boy plays again") with these names, still in the middle.</summary>
    /// <param name="at">Where its first letter goes in the background.</param>
    /// <param name="codes">Its letters, in the ending's own codes; what is not one of the small letters is left alone.</param>
    internal static byte[] EndingLine(ref ushort at, byte[] codes)
    {
        const int kA = 0x1a, kSpace = 0x9f;
        if (!On)
            return codes;
        string own = string.Concat(Array.ConvertAll(codes, c => c is >= kA and < kA + 26 ? (char)('a' + c - kA) : c == kSpace ? ' ' : (char)(kSign + c)));
        string named = own.Replace("flute", "ocarina").Replace("faerie", "fairie");
        if (named == own)
            return codes;
        at = (ushort)((at << 8 | at >> 8) - (named.Length - own.Length) / 2);   // (the picture chip's order: the high byte first)
        at = (ushort)(at << 8 | at >> 8);
        return Array.ConvertAll(named.ToCharArray(), c => (byte)(c >= kSign ? c - kSign : c == ' ' ? kSpace : kA + c - 'a'));
    }

    private static byte[] Widths(out int at)
    {
        var widths = ExtFont.GameFont().widths;
        at = widths.offset;
        return widths.ptr;
    }

    /// <summary>A name of the item menu (two lines of eight letters) with these names.</summary>
    internal static (ushort[] Text, int At) MenuName(ushort[] text, int at)
    {
        if (!On)
            return (text, at);
        string up = Letters(at), down = Letters(at + 8);
        if (down == "GOOD BEE")
            return (Tiles("GOLDEN", "BEE"), 0);
        string up2 = Of(up), down2 = Of(down);
        return up2 == up && down2 == down ? (text, at) : (Tiles(up2, down2), 0);

        static string Of(string line) => Array.Find(s_menu, n => n.Line == line).Named ?? line;

        // (the letters are the tiles 0x50 to 0x69; anything else is a drawing, left alone)
        string Letters(int from)
        {
            var sb = new StringBuilder();
            for (int i = from; i < from + 8 && i < text.Length; i++)
                sb.Append((text[i] & 0x3ff) is >= 0x150 and <= 0x169 and var t ? (char)('A' + t - 0x150) : (text[i] & 0x3ff) == 0xf5 ? ' ' : '\ue000');
            return sb.ToString().TrimEnd();
        }

        static ushort[] Tiles(string a, string b)
        {
            var o = new ushort[16];
            for (int i = 0; i < 16; i++)
            {
                string s = i < 8 ? a : b;
                o[i] = (ushort)((i & 7) < s.Length && s[i & 7] != ' ' ? 0x2550 + s[i & 7] - 'A' : 0x24f5);
            }
            return o;
        }
    }
}
