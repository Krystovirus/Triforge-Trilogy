using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// Everything the page shows, as one object: the game found or not, the profile chosen, each profile with its mods,
/// game files and copies. Pictures inline (data: addresses): the page has no address of its own to load files from.
/// </summary>
internal static class State
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static object Of(Profile playing, bool inline)
    {
        var lib = Library.All();
        return new
        {
        game = GameInstall.Folder != null,
            roms = GameData.All().Select(e => new
            {
                sha1 = e.Sha1, name = e.Shown, label = e.Label, language = e.Patch?.Language ?? e.Language, hack = e.Hack != null, patch = e.Patch, added = e.Added, bytes = e.Bytes,
                edited = e.Edited, nes = e.IsNes, game = e.Game, baseName = e.Edited ? GameData.Find(e.Base)?.Shown : null, project = e.Edited ? GameData.ProjectKind(e) : null,
                usedBy = ProfileStore.All.Where(p => string.Equals(p.RomBefore ?? p.Rom, e.Sha1, StringComparison.OrdinalIgnoreCase)).Select(p => p.Name).ToArray(),
            }).ToArray(),
        playable = GameData.Playable,
        hacks = GameData.Hacks,
        selected = ProfileStore.Selected?.Id,
        playing = playing?.Id,
        profiles = ProfileStore.All.Select(p => Profile(p, inline, lib)).ToArray(),
        launcher = Launcher(),
        };
    }

    /// <summary>The launcher's own settings and what its Settings page shows about it.</summary>
    public static object Launcher()
    {
        var s = LauncherSettings.Current;
        string deleted = Path.Combine(ProfileStore.LauncherFolder, "deleted");
        long bytes = 0;
        int count = 0;
        try
        {
            if (Directory.Exists(deleted))
            {
                count = Directory.GetDirectories(deleted).Length;
                bytes = Directory.EnumerateFiles(deleted, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
            }
        }
        catch (IOException) { }
        return new
        {
            whilePlaying = s.WhilePlaying, copyBeforeGame = s.CopyBeforeGame, copiesKept = s.CopiesKept, startPage = s.StartPage, reduceMotion = s.ReduceMotion,
            copiesChoices = LauncherSettings.CopiesChoices,
            version = News.OwnVersion, trial = News.Trial, updated = ProgramUpdate.JustDone, updateTold = LauncherSettings.Current.UpdateTold,
            system = GameSystem.Current.Name, tv = GameSystem.Current.IsTv,
            gameApi = GameApi.Version?.ToString(2),
            links = new { github = Links.GitHub, wiki = Links.Wiki, catalog = Links.CatalogRepository },
            license = Bridge.LicenseFile("license") != null, notices = Bridge.LicenseFile("notices") != null,
            gameFolder = GameInstall.Folder, profilesFolder = ProfileStore.ProfilesFolder,
            profilesShared = ProfileStore.IsShared, profilesMissing = ProfileStore.IsMissing, profilesComing = ProfileStore.Coming,
            deletedCount = count, deletedBytes = bytes,
        };
    }

    // The game data a profile plays, for the page: the one the player chose (sha1); with patches on it, the name and the language of what they make.
    private static object RomOf(Profile p)
    {
        if (GameData.Of(p) is not { } r)
            return null;
        var chosen = GameData.ChosenOf(p) ?? r;
        return new { sha1 = chosen.Sha1, name = r.Shown, label = r.Label, language = r.Patch?.Language ?? r.Language, chosen = chosen.Shown };
    }

    private static object[] PatchesOf(Profile p)
    {
        if (p.Patches is not { Count: > 0 } list)
            return [];
        var hidden = GameData.Of(p)?.Patch?.Hidden ?? [];
        return list.Select(i => (object)new
        {
            id = i.Id, name = i.Name, on = i.On, label = i.Label, language = i.Translates ? i.Language : null, changed = i.Changed, notRead = i.NotRead, program = i.Program,
            hidden = hidden.Where(h => i.On && h.Of == i.Id).Select(h => new { what = h.What, by = list.Find(b => b.Id == h.By)?.Name }).ToArray(),
        }).ToArray();
    }

    private static object Profile(Profile p, bool inline) => Profile(p, inline, Library.All());

    private static object Profile(Profile p, bool inline, System.Collections.Generic.IReadOnlyList<ModInfo> lib) => new
    {
        id = p.Id,
        name = p.Name,
        notes = p.Notes,
        confirms = p.Confirms,
        rom = RomOf(p),
        // its patches, the first one above the others; hidden: what of one is not played, another above it (by) changing it too
        patches = PatchesOf(p),
        remake = p.PlaysRemake, canRemake = GameData.ForRemake(p) != null,
        lastPlayed = p.LastPlayed,
        frames = p.Frames,
        mods = p.Mods.Select(m => new
        {
            folder = Path.GetFileName(m.Folder), id = m.Id, name = m.Name, version = m.Version, author = m.Author, description = m.Description, off = m.Off, bytes = m.Bytes,
            icon = Picture(m.Icon, inline),
            // the newest version this game loads, from the library or the catalogue; none for a mod kept at its version
            update = ModsBridge.UpdateFor(p, m, lib)?.Version,
            kept = p.KeptAt(m.Id) != null,
            // false: made for another version of Triforge, the game will not load it (null: not known)
            loads = GameApi.Loads(m.Api), wants = GameApi.Wants(m.Api),
            // the hack it stays off with (it is made for the original game), or null
            offWith = m.OriginalOnly ? GameData.Of(p)?.Hack?.Hack : null,
            inLibrary = lib.Any(l => string.Equals(l.Id, m.Id, StringComparison.OrdinalIgnoreCase)),
        }).ToArray(),
        files = p.Files.Select(f => f == null ? null : new
        {
            slot = f.Slot, name = f.Name, hearts = f.Hearts, max = f.MaxHearts, frames = f.Frames, pendants = f.Pendants,
            crystals = f.Crystals, place = f.Place, lastPlayed = f.LastPlayed,
        }).ToArray(),
        moments = Moments.Of(p).Select(c => new { scene = c.Scene, at = c.At, still = Moments.Still(c) }).ToArray(),
        cover = Moments.Cover(p)?.Scene,
        achievement = Achievements.Of(p) is var ach && ach.Where(e => e.At != null).OrderByDescending(e => e.At).FirstOrDefault() is { } last
            ? new { name = last.Name, description = last.Description, at = last.At, source = Achievements.SourceName(p, last.Source), done = ach.Count(e => e.At != null), total = ach.Count }
            : null,
        achievements = new
        {
            done = ach.Count(e => e.At != null), total = ach.Count,
            recent = ach.Where(e => e.At != null).OrderByDescending(e => e.At).Take(3).Select(e => new { name = e.Name, at = e.At }).ToArray(),
        },
        copies = Backups.Of(p).Select(c => new { name = Path.GetFileName(c.Path), at = c.At, bytes = c.Bytes }).ToArray(),
    };

    private static string Picture(string path, bool inline)
    {
        if (path == null)
            return null;
        try { return new FileInfo(path).Length <= ModInfo.MaxPicture ? Net.PictureData(File.ReadAllBytes(path)) : null; }
        catch (IOException) { return null; }
    }

    /// <summary>
    /// The tests' pages: the state as a script (window.TF_MOCK_STATE = ...), pictures inline, and what the program
    /// would answer about the mods, the catalogue (--CATALOG), the news (--NEWS) and the language (--LANGUAGE): window.TF_MOCK.
    /// </summary>
    public static void Dump(string path)
    {
        string options = "null";
        try
        {
            if (ProfileStore.Selected != null)
                options = GameOptions.Read(ProfileStore.Selected).ToJsonString();
        }
        catch (Exception) { }
        Catalog.Refresh(now: true);
        var details = new System.Collections.Generic.Dictionary<string, object>();
        var ids = Library.All().Select(m => m.Id).Concat(ProfileStore.All.SelectMany(p => p.Mods.Select(m => m.Id)))
            .Concat(Catalog.Current?.Mods.Select(m => m.Id) ?? Array.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (string id in ids)
        {
            try { details[id] = ModsBridge.Details(id); }
            catch (InvalidOperationException) { }
        }
        // (the catalogue's pictures, as the program would give them one by one)
        var pictures = new System.Collections.Generic.Dictionary<string, string>();
        foreach (var m in Catalog.Current?.Mods ?? new System.Collections.Generic.List<CatalogMod>())
        {
            foreach (string kind in new[] { "icon", "banner" })
            {
                if (ModsBridge.Picture(m.Id, kind, 0) is { } picture)
                    pictures[$"{m.Id}|{kind}|0"] = picture;
            }
        }
        var mock = new { mods = ModsBridge.List(), catalog = ModsBridge.CatalogList(false), details, pictures, news = News.Read(),
            language = LaunchArgs.Get("LANGUAGE") is { } po ? Languages.Tell(Language.In(Path.GetDirectoryName(po)).First(l => l.File == po)) : null };
        File.WriteAllText(path, "window.TF_MOCK_STATE = " + JsonSerializer.Serialize(Of(null, true), Json) + ";\nwindow.TF_MOCK_OPTIONS = " + options
            + ";\nwindow.TF_MOCK = " + JsonSerializer.Serialize(mock, Json) + ";\n");
    }
}
