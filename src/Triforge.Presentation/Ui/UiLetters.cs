using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Presentation.Ui;

/// <summary>The letters the menus' texts are written with: those a font has, and where a line may be cut.</summary>
internal static class UiLetters
{
    private static readonly ConditionalWeakTable<SpriteFont, HashSet<char>> s_letters = new();

    // (a font's own list is looked through letter by letter: thousands, with Chinese characters)
    private static HashSet<char> Of(SpriteFont f) => s_letters.GetValue(f, static font => new(font.Characters));

    /// <summary>The font has every letter of that text.</summary>
    public static bool Has(SpriteFont f, string text)
    {
        var letters = Of(f);
        foreach (char c in text)
            if (!letters.Contains(c))
                return false;
        return true;
    }

    /// <summary>The text, the letters the font lacks (other scripts) shown as '?' rather than failing.</summary>
    public static string Safe(SpriteFont f, string text)
    {
        if (Has(f, text))
            return text;
        var letters = Of(f);
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
            sb.Append(letters.Contains(c) ? c : '?');
        return sb.ToString();
    }

    // Chinese characters and their own signs: written without spaces between the words
    private static bool IsWide(char c) => c is (>= '\u2e80' and <= '\u9fff') or (>= '\uf900' and <= '\ufaff') or (>= '\uff00' and <= '\uffef');

    // what never begins a line, what never ends one
    private const string kCloses = "、。，．！？：；）】》〉」』〕］｝・～％…—”’,.!?:;)]}%›»", kOpens = "（【《〈「『〔［｛“‘([{‹«";

    private static bool Parted(string text, int i) => (IsWide(text[i]) || IsWide(text[i - 1])) && !kCloses.Contains(text[i]) && !kOpens.Contains(text[i - 1]);

    /// <summary>A line may end before that letter of a text, by the same rules as <see cref="Parts"/> (the spaces stay at the line's end).</summary>
    public static bool MayCut(string text, int i) => text[i] != ' ' && (text[i - 1] == ' ' || Parted(text, i));

    /// <summary>
    /// What is never cut in a line, and whether a space comes before it: its words; in a text written with Chinese characters, each of
    /// them, with the signs that stay beside it.
    /// </summary>
    public static IEnumerable<(string Text, bool Space)> Parts(string line)
    {
        foreach (string word in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int from = 0;
            for (int i = 1; i < word.Length; i++)
                if (Parted(word, i))
                {
                    yield return (word[from..i], from == 0);
                    from = i;
                }
            yield return (word[from..], from == 0);
        }
    }
}
