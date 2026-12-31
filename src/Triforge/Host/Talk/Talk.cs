using System.Linq;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Talk;

/// <summary>One thing said: a small picture, a phrase each one reads in their own language, or a few words of one's own.</summary>
/// <param name="What">the picture's or the phrase's number (<see cref="Phrase"/> and on), or <see cref="Typed"/></param>
internal readonly record struct Words(byte What, string Text = "")
{
    public const byte Phrase = 128, Typed = 255;
    /// <summary>The letters of one's own words, at most: they are read over a Link, while playing.</summary>
    public const int Most = 40;

    public static readonly EngineText[] Phrases =
    {
        EngineTexts.TalkHello, EngineTexts.TalkFollow, EngineTexts.TalkHere, EngineTexts.TalkThanks,
        EngineTexts.TalkHelp, EngineTexts.TalkSorry, EngineTexts.TalkWait, EngineTexts.TalkWellDone,
    };

    public bool IsPicture => What < Phrase;
    /// <summary>What is read; "" for a picture.</summary>
    public string Said => What == Typed ? Text : IsPicture ? "" : Phrases[What - Phrase].Text;

    /// <summary>As it may be shown, whoever it comes from: something there is, in one line, not too long. Null: nothing.</summary>
    public Words? Clean()
    {
        if (What != Typed)
            return (IsPicture ? What < Emojis.All.Length : What - Phrase < Phrases.Length) ? new Words(What) : null;
        string text = new string((Text ?? "").Select(c => char.IsControl(c) || char.IsSurrogate(c) ? ' ' : c).ToArray()).Trim();
        if (text.Length > Most)
            text = text[..Most].TrimEnd();
        return text.Length == 0 ? null : new Words(Typed, text);
    }
}
