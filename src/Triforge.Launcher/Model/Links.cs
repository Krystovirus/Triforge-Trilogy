namespace Triforge.Launcher.Model;

/// <summary>Every address of the internet the launcher knows, in one place.</summary>
public static class Links
{
    /// <summary>This fork's page.</summary>
    public const string GitHub = "https://github.com/Krystovirus/Triforge-Trilogy";
    /// <summary>The guides (playing, making mods): Triforge's own.</summary>
    public const string Wiki = "https://github.com/Lejiww/Triforge/wiki";
    /// <summary>The news and the last version announced (this repository's: a version of Triforge itself is never offered in place of this fork).</summary>
    public const string News = "https://raw.githubusercontent.com/Krystovirus/Triforge-Trilogy/main/src/Triforge.Launcher/news.json";
    /// <summary>Where each version's files are (then v1.0.1/ and the file's name): ProgramUpdate.</summary>
    public const string Releases = "https://github.com/Krystovirus/Triforge-Trilogy/releases/download/";
    /// <summary>The mod catalogue's index (its own repository: see its README).</summary>
    public const string Catalog = "https://raw.githubusercontent.com/Lejiww/Triforge-mods/main/index.json";
    /// <summary>This fork's own catalogue, read beside it: mods for Triforge Trilogy alone, and the mod menu's words (see catalog/README.md).</summary>
    public const string OwnCatalog = "https://raw.githubusercontent.com/Krystovirus/Triforge-Trilogy/main/catalog/index.json";
    /// <summary>Where a mod's author proposes it to the catalogue.</summary>
    public const string CatalogRepository = "https://github.com/Lejiww/Triforge-mods";
    /// <summary>RetroAchievements: its home, an account made there, a player's page (then the name), a game's (then its number).</summary>
    public const string Retro = "https://retroachievements.org";
    public const string RetroNew = Retro + "/createaccount.php";
    public const string RetroPlayer = Retro + "/user/";
    public const string RetroGame = Retro + "/game/";
}
