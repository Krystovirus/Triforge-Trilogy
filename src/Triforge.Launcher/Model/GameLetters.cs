using System;
using System.IO;
using System.Linq;
using Triforge.RomData;

namespace Triforge.Launcher.Model;

/// <summary>
/// The letters of the player's own game for the launcher's pages (LauncherSettings.Letters "game"): read from a ROM they
/// added each time they are asked for, given to the page in memory, written nowhere.
/// </summary>
internal static class GameLetters
{
    /// <summary>The titles' and the texts' fonts (base64), of the first ROM that has our alphabet; null: none is there yet.</summary>
    public static object Read()
    {
        foreach (var e in GameData.All().Where(e => !e.Edited).OrderBy(e => e.Patch != null).ThenBy(e => e.Added))
            try
            {
                if (File.Exists(e.RomPath) && PlayerLetters.Of(File.ReadAllBytes(e.RomPath)) is var (titles, texts))
                    return new { titles = Convert.ToBase64String(titles), texts = Convert.ToBase64String(texts) };
            }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        return null;
    }
}
