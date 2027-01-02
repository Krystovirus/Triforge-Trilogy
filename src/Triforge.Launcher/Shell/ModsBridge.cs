using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The page's requests about mods: the mods of this computer (the library and the profiles'), the catalogue (its
/// list, a mod's page, its pictures read by the program, downloading a version and the mods it needs), adding a
/// .tfmod by hand (the system's file picker, or files dropped on the window, sent in pieces; one not listed by the
/// catalogue is added only once the player said yes), installing a mod into profiles, updating, removing.
/// </summary>
internal static class ModsBridge
{
    // a file dropped on the window, as its pieces come: where it is written, how much came
    private static readonly Dictionary<string, (string Path, long Bytes)> s_drops = new();
    // a .tfmod the player is asked about before it is added: its file, its SHA-256, whether the file is the launcher's own copy
    private static readonly Dictionary<string, (string Path, string Sha, bool Temp)> s_asked = new();

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // ------------------------------------------------------------------ updates

    /// <summary>
    /// The version a profile's mod can be brought to: the newest this game loads among the library's and the
    /// catalogue's, when it is newer than the one installed; none for a mod the player keeps at a version.
    /// </summary>
    public static (string Version, bool FromCatalogue)? UpdateFor(Profile p, InstalledMod m, IReadOnlyList<ModInfo> lib)
    {
        if (m.Version == null || p.KeptAt(m.Id) != null)
            return null;
        string best = null;
        bool fromCatalogue = false;
        if (lib.FirstOrDefault(l => Same(l.Id, m.Id)) is { } l && GameApi.Loads(l.Api) != false)
            best = l.Version;
        if (Catalog.Find(m.Id)?.Latest(loadable: true) is { } c && (best == null || Versions.Compare(c.Version, best) > 0))
        {
            best = c.Version;
            fromCatalogue = true;
        }
        return best != null && Versions.Compare(best, m.Version) > 0 ? (best, fromCatalogue) : null;
    }

    /// <summary>
    /// The newest version of a mod when only a newer Triforge loads it, newer than <paramref name="have"/>: said wherever the mod is listed, never
    /// left out (a player waited for a correction that their list did not tell). Null: none.
    /// </summary>
    public static string WaitingFor(string id, string have)
    {
        if (have == null || Catalog.Find(id) is not { } m || m.Latest() is not { } last || GameApi.Wants(last.Api) != "triforge")
            return null;
        return Versions.Compare(last.Version, have) > 0 ? last.Version : null;
    }

    /// <summary>
    /// What to ask about before a profile is played: its mods turned on that have an update - not one the player skipped, nor
    /// one that needs a mod that cannot be had - with what it brings, and those the game will not load that no update mends.
    /// With what is known of the catalogue: a game never waits for the internet. With no internet, only the library's.
    /// </summary>
    public static object BeforePlay(Profile p)
    {
        var lib = Library.All();
        var on = p.Mods.Where(m => !m.Off).ToList();
        var updates = on.Select(m => (m, to: UpdateFor(p, m, lib)?.Version, stuck: GameApi.Loads(m.Api) == false))
            .Where(x => x.to != null && (x.stuck || p.SkippedAt(x.m.Id) is not { } skipped || Versions.Compare(x.to, skipped) > 0) && CanHave(x.m.Id, x.to)).ToList();
        object Of(InstalledMod m, string to) => new
        {
            folder = Path.GetFileName(m.Folder), id = m.Id, name = m.Name, version = m.Version, to,
            icon = m.Icon != null ? DataOf(m.Icon) : null,
            wants = GameApi.Wants(m.Api),
            size = to == null ? 0 : Catalog.Find(m.Id)?.Find(to)?.Size ?? Library.Find(m.Id, to)?.Bytes ?? 0,
            versions = to == null ? Array.Empty<object>() : Brings(m, to),
        };
        return new
        {
            updates = updates.Select(x => Of(x.m, x.to)).ToArray(),
            stuck = on.Where(m => GameApi.Loads(m.Api) == false && updates.All(x => x.m != m)).Select(m => Of(m, null)).ToArray(),
        };
    }

    // the notes of the versions between the one installed and the one offered, the newest first
    private static object[] Brings(InstalledMod m, string to)
    {
        var listed = (Catalog.Find(m.Id)?.Versions ?? new()).Select(v => (v.Version, v.Changes)).ToList();
        if (Library.Find(m.Id, to) is { } mine && !listed.Any(v => Versions.Same(v.Version, to)))
            listed.Add((mine.Version, mine.Changes));
        return listed.Where(v => !string.IsNullOrWhiteSpace(v.Changes) && Versions.Compare(v.Version, m.Version) > 0 && Versions.Compare(v.Version, to) <= 0)
            .OrderByDescending(v => v.Version, Comparer<string>.Create(Versions.Compare)).Select(v => (object)new { version = v.Version, changes = v.Changes }).ToArray();
    }

    // whether that version of a mod and everything it needs can be had
    private static bool CanHave(string id, string version)
    {
        if (Library.Find(id, version) == null && Catalog.Offline)
            return false;
        if (Catalog.Find(id) is not { } m || m.Find(version) is not { } v)
            return true;
        Catalog.Plan(m, v, out var missing, out var newer);
        return missing.Count == 0 && newer.Count == 0;
    }

    // ------------------------------------------------------------------ the mods of this computer

    /// <summary>Every mod of this computer: the library's, then those only some profile has (built here...).</summary>
    public static object List()
    {
        var lib = Library.All();
        var profiles = ProfileStore.All;
        var ids = lib.Select(m => m.Id)
            .Concat(profiles.SelectMany(p => p.Mods.Select(m => m.Id)))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return ids.Select(id =>
        {
            var pkg = lib.FirstOrDefault(m => Same(m.Id, id));
            var inProfiles = profiles.SelectMany(p => p.Mods.Where(m => Same(m.Id, id)).Select(m => new { p, m })).ToList();
            var info = pkg ?? inProfiles.Select(x => ModInfo.OfFolder(x.m.Folder)).FirstOrDefault(i => i != null);
            var first = inProfiles.FirstOrDefault()?.m;
            var listed = Catalog.Find(id)?.Latest(loadable: true);
            return new
            {
                id,
                name = info?.Name ?? first?.Name ?? id,
                version = info?.Version ?? first?.Version,
                author = info?.Author ?? first?.Author,
                description = info?.Description,
                tags = info?.Tags ?? Array.Empty<string>(),
                inLibrary = pkg != null,
                origin = pkg != null ? Library.OriginOf(pkg.Source) : null,
                loads = GameApi.Loads(info?.Api ?? first?.Api), wants = GameApi.Wants(info?.Api ?? first?.Api),
                // a newer version in the catalogue than the library's own
                newer = pkg != null && listed != null && Versions.Compare(listed.Version, pkg.Version) > 0 ? listed.Version : null,
                // its newest one, when it takes a newer Triforge
                waits = WaitingFor(id, info?.Version ?? first?.Version),
                bytes = pkg?.Bytes ?? first?.Bytes ?? 0,
                icon = pkg != null ? pkg.Picture(pkg.Icon ?? "icon.png") : first?.Icon is { } ic ? DataOf(ic) : null,
                profiles = inProfiles.Select(x => new
                {
                    id = x.p.Id, name = x.p.Name, version = x.m.Version, off = x.m.Off,
                    update = UpdateFor(x.p, x.m, lib)?.Version,
                    kept = x.p.KeptAt(x.m.Id) != null,
                    loads = GameApi.Loads(x.m.Api),
                }).ToArray(),
            };
        }).OrderBy(m => m.name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    /// <summary>
    /// A mod's page: what its package says (the library's, else a profile's), and what the catalogue says of it (its
    /// versions, its repository); a mod only the catalogue has: the catalogue's words, its pictures asked one by one
    /// (<see cref="Picture"/>).
    /// </summary>
    public static object Details(string id)
    {
        var pkg = Library.Find(id);
        var info = pkg ?? ProfileStore.All.SelectMany(p => p.Mods).Where(m => Same(m.Id, id)).Select(m => ModInfo.OfFolder(m.Folder)).FirstOrDefault(i => i != null);
        var listed = Catalog.Find(id);
        var lib = Library.Every();
        if (info == null && listed == null)
        {
            var built = ProfileStore.All.SelectMany(p => p.Mods).FirstOrDefault(m => Same(m.Id, id)) ?? throw new InvalidOperationException("This mod is no longer there.");
            return new
            {
                id, name = built.Name, version = built.Version, author = built.Author, builtHere = true, inLibrary = false, inCatalogue = false,
                tags = Array.Empty<string>(), screenshots = Array.Empty<string>(), needs = Array.Empty<object>(), versions = Array.Empty<object>(),
            };
        }
        var mine = lib.Where(m => Same(m.Id, id)).ToList();
        // every version known: the catalogue's, and the library's own that it does not list
        var versions = (listed?.Versions ?? new()).Select(v => new
            {
                version = v.Version, date = v.Date, api = v.Api, size = v.Size, changes = v.Changes, loads = GameApi.Loads(v.Api), wants = GameApi.Wants(v.Api),
                inLibrary = mine.Any(m => Versions.Same(m.Version, v.Version)), inCatalogue = true,
            })
            .Concat(mine.Where(m => listed?.Find(m.Version) == null).Select(m => new
            {
                version = m.Version, date = (string)null, api = m.Api, size = m.Bytes, changes = m.Changes, loads = GameApi.Loads(m.Api), wants = GameApi.Wants(m.Api),
                inLibrary = true, inCatalogue = false,
            }))
            .OrderByDescending(v => v.version, Comparer<string>.Create(Versions.Compare)).ToArray();
        var best = listed?.Latest(loadable: true) ?? listed?.Latest();
        IEnumerable<(string Id, Version Min)> needs = info != null ? info.Needs() : best.Needs();
        var libLast = Library.All();
        object Needs() => needs.Select(n => new
        {
            id = n.Id, min = n.Min?.ToString(3),
            name = libLast.FirstOrDefault(m => Same(m.Id, n.Id))?.Name ?? Catalog.Find(n.Id)?.Name ?? n.Id,
            inLibrary = libLast.Any(m => Same(m.Id, n.Id) && (n.Min == null || Versions.Parse(m.Version) is { } v && v >= n.Min)),
            inCatalogue = Catalog.Find(n.Id) != null,
        }).ToArray();
        if (info == null)
            return new
            {
                id = listed.Id, name = listed.Name, version = best.Version, author = listed.Author, description = listed.Description,
                website = listed.Website, repository = listed.Repository, api = best.Api, license = listed.License, changes = best.Changes,
                tags = listed.Tags, bytes = best.Size, files = 0, inLibrary = false, builtHere = false, inCatalogue = true, origin = (string)null,
                loads = GameApi.Loads(best.Api), wants = GameApi.Wants(best.Api), latest = best.Version, downloads = listed.Downloads,
                icon = Catalog.Picture(listed.Icon, keptOnly: true), banner = Catalog.Picture(listed.Banner, keptOnly: true),
                screenshots = Array.Empty<string>(),
                remote = new { icon = listed.Icon != null, banner = listed.Banner != null, screenshots = listed.Screenshots.Length },
                needs = Needs(), versions,
            };
        string icon = info.IsPackage ? info.Picture(info.Icon ?? "icon.png") : info.Picture(info.Icon != null ? "package/" + Path.GetFileName(info.Icon) : "package/icon.png") ?? info.Picture(info.Icon);
        string banner = info.IsPackage ? info.Picture(info.Banner) : info.Picture(info.Banner != null ? "package/" + Path.GetFileName(info.Banner) : null) ?? info.Picture(info.Banner);
        var shots = (info.Screenshots ?? Array.Empty<string>()).Select(s => info.IsPackage ? info.Picture(s) : info.Picture("package/" + s) ?? info.Picture(s)).Where(x => x != null).ToArray();
        return new
        {
            id = info.Id, name = info.Name, version = info.Version, author = info.Author, description = info.Description,
            website = info.Website ?? listed?.Website, repository = listed?.Repository,
            api = info.Api, license = info.License ?? listed?.License, changes = info.Changes, tags = info.Tags ?? Array.Empty<string>(),
            bytes = info.IsPackage ? info.Bytes : ProfileStore.All.SelectMany(p => p.Mods).FirstOrDefault(m => Same(m.Id, id))?.Bytes ?? 0,
            files = info.Files?.Count ?? 0, inLibrary = pkg != null, builtHere = false, inCatalogue = listed != null,
            origin = pkg != null ? Library.OriginOf(pkg.Source) : null,
            loads = GameApi.Loads(info.Api), wants = GameApi.Wants(info.Api), latest = best?.Version, downloads = listed?.Downloads ?? 0,
            icon, banner, screenshots = shots,
            remote = (object)null, waits = WaitingFor(info.Id, info.Version),
            needs = Needs(), versions,
        };
    }

    // ------------------------------------------------------------------ the catalogue

    /// <summary>The catalogue's mods as the Browse page lists them, with what this computer has of each.</summary>
    public static object CatalogList(bool refresh)
    {
        Catalog.Refresh(refresh);
        var index = Catalog.Current;
        var lib = Library.All();
        var installed = ProfileStore.All.SelectMany(p => p.Mods).ToList();
        return new
        {
            known = index != null, offline = Catalog.Offline, problem = Catalog.Problem, updated = index?.Updated,
            menu = (index?.Menu ?? new()).Select(l => new { id = l.Id, group = l.Group, title = l.Title, hidden = l.Hidden }).ToArray(),
            mods = (index?.Mods ?? new()).Select(m =>
            {
                var best = m.Latest(loadable: true);
                var shown = best ?? m.Latest();
                string have = lib.FirstOrDefault(l => Same(l.Id, m.Id))?.Version
                    ?? installed.Where(i => Same(i.Id, m.Id) && i.Version != null).Select(i => i.Version).OrderByDescending(v => v, Comparer<string>.Create(Versions.Compare)).FirstOrDefault();
                return new
                {
                    id = m.Id, name = m.Name, author = m.Author, description = m.Description, tags = m.Tags,
                    version = shown.Version, date = shown.Date, size = shown.Size, downloads = m.Downloads,
                    own = m.Own, first = m.Versions.Select(v => v.Date).Where(d => !string.IsNullOrEmpty(d)).Min(StringComparer.Ordinal),
                    wants = GameApi.Wants(shown.Api),
                    state = best == null ? "incompatible" : have == null ? null : Versions.Compare(best.Version, have) > 0 ? "update" : "installed",
                    icon = Catalog.Picture(m.Icon, keptOnly: true), hasIcon = m.Icon != null,
                };
            }).ToArray(),
        };
    }

    /// <summary>One of a catalogue mod's pictures ("icon", "banner", "shot" and its number), read by the program; null: none.</summary>
    public static string Picture(string id, string kind, int index)
    {
        var m = Catalog.Find(id);
        if (m == null)
            return null;
        string url = kind switch
        {
            "icon" => m.Icon,
            "banner" => m.Banner,
            "shot" => index >= 0 && index < m.Screenshots.Length ? m.Screenshots[index] : null,
            _ => null,
        };
        return Catalog.Picture(url);
    }

    private static (CatalogMod Mod, CatalogVersion Version) Listed(string id, string version)
    {
        var m = Catalog.Find(id) ?? throw new InvalidOperationException("This mod is not in the catalogue.");
        var v = (string.IsNullOrEmpty(version) ? m.Latest(loadable: true) ?? m.Latest() : m.Find(version))
            ?? throw new InvalidOperationException("The catalogue does not list this version.");
        return (m, v);
    }

    /// <summary>What installing a catalogue's version will download: itself and the mods it needs; those it needs that the catalogue does not list.</summary>
    public static object Plan(string id, string version)
    {
        var (m, v) = Listed(id, version);
        var plan = Catalog.Plan(m, v, out var missing, out var newer);
        return new
        {
            id = m.Id, name = m.Name, version = v.Version, loads = GameApi.Loads(v.Api),
            downloads = plan.Select(x => new { id = x.Mod.Id, name = x.Mod.Name, version = x.Version.Version, size = x.Version.Size, self = Same(x.Mod.Id, m.Id) }).ToArray(),
            missing, newer, bytes = plan.Sum(x => x.Version.Size),
        };
    }

    /// <summary>
    /// A catalogue's version and the mods it needs downloaded into the library, each checked against the index
    /// (<see cref="Catalog.Fetch"/>); <paramref name="tell"/>: the page told how far it is. Throws with what to tell
    /// the player when one is refused: nothing more is downloaded then.
    /// </summary>
    public static object Fetch(string id, string version, Action<string, object> tell)
        => Fetch(id, version, (name, v, f, index, count) => tell?.Invoke("download", new { name, version = v, f, index, count }));

    private static object Fetch(string id, string version, Action<string, string, double, int, int> tell)
    {
        var (m, v) = Listed(id, version);
        Refuse(m.Name, v.Version, v.Api);
        var plan = Catalog.Plan(m, v, out _);
        // the mods it needs first: the one asked comes last, when everything it needs is there
        plan = plan.Where(x => !Same(x.Mod.Id, m.Id)).Concat(plan.Where(x => Same(x.Mod.Id, m.Id))).ToList();
        long total = Math.Max(1, plan.Sum(x => Math.Max(1, x.Version.Size))), done = 0;
        var added = new List<object>();
        for (int i = 0; i < plan.Count; i++)
        {
            var (mod, ver) = plan[i];
            long size = Math.Max(1, ver.Size), before = done;
            double last = -1;
            void Told(double f)
            {
                if (f - last < 0.01 && f < 1)
                    return;
                last = f;
                tell(mod.Name, ver.Version, (before + f * size) / total, i + 1, plan.Count);
            }
            Told(0);
            var got = Catalog.Fetch(mod, ver, Told);
            done += size;
            added.Add(new { id = got.Id, name = got.Name, version = got.Version });
        }
        tell(m.Name, v.Version, 1.0, plan.Count, plan.Count);
        return new { id = m.Id, version = v.Version, added };
    }

    // A mod this game does not load is not installed, whatever the page asks.
    private static void Refuse(string name, string version, string api)
    {
        if (GameApi.Wants(api) is { } wants)
            throw new InvalidDataException(wants == "triforge" ? $"{name} {version} needs a newer Triforge." : $"{name} {version} needs an update from its author.");
    }

    // ------------------------------------------------------------------ what waits for a newer Triforge

    private static string WaitingFolder => Path.Combine(ProfileStore.LauncherFolder, "waiting");

    /// <summary>
    /// Triforge is about to be updated for a mod: the catalogue's (its id and version), or a .tfmod the player gave (the
    /// <paramref name="token"/> it waits under, its file kept). Gone on with by the newer Triforge (<see cref="Next"/>).
    /// </summary>
    public static void KeepForNewer(string id, string version, string token)
    {
        ForgetNext();
        var next = new LauncherSettings.AfterUpdate { From = News.OwnVersion, At = DateTime.UtcNow, Id = id, Version = version };
        if (!string.IsNullOrEmpty(token))
        {
            (string Path, string Sha, bool Temp) held;
            lock (s_asked)
                if (!s_asked.TryGetValue(token, out held))
                    return;
            Directory.CreateDirectory(WaitingFolder);
            next.File = Shown(held.Path);
            File.Copy(held.Path, Path.Combine(WaitingFolder, next.File), true);
        }
        else if (string.IsNullOrEmpty(id))
            return;
        LauncherSettings.Current.Next = next;
        LauncherSettings.Current.Save();
    }

    /// <summary>
    /// What the player was installing when Triforge had to be updated, once, by the newer Triforge: the catalogue's mod
    /// ("id", "version"), or the .tfmod offered again ("offer", <see cref="Offer"/>). Null: nothing, or the update is not done.
    /// </summary>
    public static object Next()
    {
        if (LauncherSettings.Current.Next is not { } next)
            return null;
        bool old = DateTime.UtcNow - next.At > TimeSpan.FromDays(1);
        if (!old && Versions.Compare(News.OwnVersion, next.From) <= 0)
            return null;   // (a phone: the system may still be installing it)
        object offer = null;
        if (!old && next.File != null)
        {
            // (its own copy, offered as a dropped file is: deleted once added or refused)
            string kept = Path.Combine(WaitingFolder, Path.GetFileName(next.File)), given = Path.Combine(Path.GetTempPath(), Temporary(Path.GetFileName(next.File)));
            if (File.Exists(kept))
            {
                File.Move(kept, given);
                offer = Offer(new[] { given }, temp: true);
            }
        }
        ForgetNext();
        return old || next.File != null && offer == null ? null : new { id = next.Id, version = next.Version, offer };
    }

    /// <summary>Nothing waits any more (the update was not made).</summary>
    public static void ForgetNext()
    {
        try
        {
            if (Directory.Exists(WaitingFolder))
                Directory.Delete(WaitingFolder, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        if (LauncherSettings.Current.Next == null)
            return;
        LauncherSettings.Current.Next = null;
        LauncherSettings.Current.Save();
    }

    // ------------------------------------------------------------------ a .tfmod added by hand

    /// <summary>
    /// .tfmod files the player gave: those the catalogue lists (the very file), those that come with Triforge and
    /// those the player already said yes to are added at once; the others wait for the player's answer
    /// (<see cref="Confirm"/>), and so does one this game does not load, whatever its origin ("wants": GameApi.Wants), which
    /// is never added. What was added, what is asked, the problems.
    /// </summary>
    public static object Offer(IEnumerable<string> files, bool temp) => Offer(files.Select(f => (f, temp)));

    /// <summary>The same, some of them temporary: those go once they are added or refused.</summary>
    public static object Offer(IEnumerable<(string File, bool Temporary)> files)
    {
        var added = new List<object>();
        var asked = new List<object>();
        var problems = new List<string>();
        foreach (var (f, temp) in files)
        {
            bool held = false;
            try
            {
                if (new FileInfo(f).Length > Net.MaxPackage)
                    throw new InvalidDataException("this file is too big to be a mod");
                var m = ModInfo.OfPackage(f);
                string sha = Net.Sha256(f);
                string wants = GameApi.Wants(m.Api);
                if (wants == null && (Catalog.BySha(sha) != null || Library.Accepted(sha) || Library.OriginOf(f) == "included"))
                {
                    var (a, before) = Library.Add(f);
                    added.Add(new { id = a.Id, name = a.Name, version = a.Version, before });
                    continue;
                }
                string token = Guid.NewGuid().ToString("N");
                lock (s_asked)
                    s_asked[token] = (f, sha, temp);
                held = true;
                asked.Add(new { token, file = Shown(f), name = m.Name, version = m.Version, author = m.Author, wants, api = m.Api });
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
            {
                problems.Add($"{Shown(f)}: {ex.Message}");
            }
            finally
            {
                if (temp && !held)
                    Delete(f);
            }
        }
        return new { added, asked, problems };
    }

    /// <summary>The player's answer about a .tfmod not listed by the catalogue: added (and not asked again for that very file), or left.</summary>
    public static object Confirm(string token, bool yes)
    {
        (string Path, string Sha, bool Temp) held;
        lock (s_asked)
        {
            if (!s_asked.Remove(token ?? "", out held))
                throw new InvalidOperationException("This file is no longer waiting.");
        }
        var added = new List<object>();
        var problems = new List<string>();
        try
        {
            if (yes)
            {
                // the file is the one the player was asked about, not one put in its place meanwhile
                if (!File.Exists(held.Path) || Net.Sha256(held.Path) != held.Sha)
                    throw new InvalidDataException("this file changed since it was chosen");
                var said = ModInfo.OfPackage(held.Path);
                Refuse(said.Name, said.Version, said.Api);
                Library.Accept(held.Sha);
                var (a, before) = Library.Add(held.Path);
                added.Add(new { id = a.Id, name = a.Name, version = a.Version, before });
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            problems.Add($"{Shown(held.Path)}: {ex.Message}");
        }
        finally
        {
            if (held.Temp)
                Delete(held.Path);
        }
        return new { added, asked = Array.Empty<object>(), problems };
    }

    // (a dropped file is kept as "triforge-drop-<number>-<its name>")
    private static string Shown(string file)
    {
        string name = Path.GetFileName(file);
        return name.StartsWith("triforge-drop-", StringComparison.Ordinal) && name.Length > 47 ? name[47..] : name;
    }

    /// <summary>A temporary file's name, which <see cref="Shown"/> knows.</summary>
    public static string Temporary(string name) => $"triforge-drop-{Guid.NewGuid():N}-{string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c))}";

    private static void Delete(string file)
    {
        try { File.Delete(file); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// A piece of a file dropped on the window (base64); with the last one, the file is offered to the library
    /// (<see cref="Offer"/>). Never more than a package may weigh, nor many files at once.
    /// </summary>
    public static object Drop(JsonObject a)
    {
        string name = Path.GetFileName(a["name"]?.GetValue<string>() ?? "");
        if (!name.EndsWith(".tfmod", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"{name} is not a .tfmod.");
        return Received(a, Net.MaxPackage) is { } file ? Offer(new[] { file }, temp: true) : null;
    }

    /// <summary>A piece of a file dropped on the window; the file (a temporary one) once its last piece is there, null before.</summary>
    public static string Received(JsonObject a, long most)
    {
        string token = a["token"]?.GetValue<string>() ?? "", name = Path.GetFileName(a["name"]?.GetValue<string>() ?? "");
        if (token.Length == 0 || name.Length == 0)
            throw new InvalidOperationException("This file could not be read.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(a["data"]?.GetValue<string>() ?? ""); }
        catch (FormatException) { throw new InvalidDataException($"{name} could not be read."); }
        (string Path, long Bytes) drop;
        lock (s_drops)
        {
            if (!s_drops.TryGetValue(token, out drop))
            {
                if (s_drops.Count >= 16)
                    throw new InvalidOperationException("Too many files at once: add them a few at a time.");
                drop = (Path.Combine(Path.GetTempPath(), $"triforge-drop-{Guid.NewGuid():N}.part"), 0);
            }
            drop.Bytes += bytes.Length;
            s_drops[token] = drop;
        }
        bool last = a["last"]?.GetValue<bool>() == true;
        try
        {
            if (drop.Bytes > most)
                throw new InvalidDataException($"{name} is too big.");
            using (var fs = new FileStream(drop.Path, FileMode.Append, FileAccess.Write))
                fs.Write(bytes);
        }
        catch
        {
            lock (s_drops)
                s_drops.Remove(token);
            Delete(drop.Path);
            throw;
        }
        if (!last)
            return null;
        lock (s_drops)
            s_drops.Remove(token);
        string named = Path.Combine(Path.GetDirectoryName(drop.Path)!, Temporary(name));
        File.Move(drop.Path, named);
        return named;
    }

    // ------------------------------------------------------------------ into profiles

    /// <summary>
    /// The library's mod (that version; none given: its last) into those profiles (and a new one, named after it, with
    /// newProfile); first the mods it needs that the library has. With <paramref name="keep"/> the profiles keep that
    /// version (no update offered). What was done and the problems.
    /// </summary>
    public static object Install(string id, string version, IEnumerable<string> profileIds, bool newProfile, bool keep)
    {
        var m = Library.Find(id, version) ?? throw new InvalidOperationException("This mod is not in the library: add its .tfmod first.");
        Refuse(m.Name, m.Version, m.Api);
        var targets = profileIds.Select(ProfileStore.Find).Where(p => p != null).ToList();
        if (newProfile)
        {
            targets.Add(ProfileStore.Create(ProfileStore.FreeName(m.Name)));
            ProfileStore.Reload();
        }
        var problems = new List<string>();
        var done = new List<string>();
        foreach (var p in targets)
        {
            foreach (var (needId, min) in Library.Missing(p, m))
            {
                var need = Library.VersionsOf(needId).FirstOrDefault(n => GameApi.Loads(n.Api) != false && (min == null || Versions.Parse(n.Version) is { } v && v >= min));
                if (need == null)
                {
                    problems.Add($"{p.Name}: {m.Name} needs {needId}{(min != null ? " " + min.ToString(3) + " or newer" : "")}, which the library does not have.");
                    continue;
                }
                string pb = Library.InstallInto(p, need);
                if (pb != null)
                    problems.Add($"{p.Name}: {pb}");
            }
            string problem = Library.InstallInto(p, m);
            if (problem != null)
                problems.Add($"{p.Name}: {problem}");
            else
            {
                p.Keep(m.Id, keep ? m.Version : null);
                done.Add(p.Name);
            }
        }
        ProfileStore.Reload();
        return new { done, problems, newProfile = newProfile ? targets.Last().Id : null };
    }

    /// <summary>
    /// A profile's mod brought to the newest version this game loads: the library's, or the catalogue's (downloaded
    /// first, <paramref name="tell"/> told how far it is); one turned off stays off. The problem, or null.
    /// </summary>
    public static string Update(Profile p, string modFolder, Action<string, object> tell)
    {
        var installed = p.Mods.FirstOrDefault(x => Path.GetFileName(x.Folder) == modFolder) ?? throw new InvalidOperationException("This mod is no longer there.");
        p.Keep(installed.Id, null);   // (asked by the player: the mod is no longer kept at its version)
        var update = UpdateFor(p, installed, Library.All()) ?? throw new InvalidOperationException("There is no newer version of this mod.");
        ModInfo m;
        if (update.FromCatalogue)
        {
            try { Fetch(installed.Id, update.Version, tell); }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException) { return ex.Message; }
            m = Library.Find(installed.Id, update.Version);
        }
        else
            m = Library.Find(installed.Id, update.Version);
        if (m == null)
            return "The newer version could not be found.";
        var problems = new List<string>();
        foreach (var (needId, min) in Library.Missing(p, m))
        {
            var need = Library.VersionsOf(needId).FirstOrDefault(n => GameApi.Loads(n.Api) != false && (min == null || Versions.Parse(n.Version) is { } v && v >= min));
            if (need == null)
                problems.Add($"{m.Name} needs {needId}{(min != null ? " " + min.ToString(3) + " or newer" : "")}, which the library does not have.");
            else if (Library.InstallInto(p, need) is { } pb)
                problems.Add(pb);
        }
        if (Library.InstallInto(p, m) is { } problem)
            problems.Add(problem);
        // (the game installs only what is turned on: InstallInto turned it on)
        if (installed.Off && p.Mods.FirstOrDefault(x => !x.Off && Same(x.Id, m.Id)) is { } on)
        {
            try { p.SetOn(on, false); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { problems.Add(ex.Message); }
        }
        return problems.Count == 0 ? null : string.Join("\n", problems);
    }

    /// <summary>
    /// Every mod of a profile that has an update, updated (those kept at a version are left) - only those of <paramref name="folders"/>
    /// when given (<see cref="BeforePlay"/>) -; what was done and the problems.
    /// </summary>
    public static object UpdateAll(Profile p, Action<string, object> tell, IReadOnlyCollection<string> folders = null)
    {
        var lib = Library.All();
        var done = new List<string>();
        var problems = new List<string>();
        foreach (var m in p.Mods.Where(m => (folders == null || !m.Off && folders.Contains(Path.GetFileName(m.Folder))) && UpdateFor(p, m, lib) != null).ToList())
        {
            string problem;
            try { problem = Update(p, Path.GetFileName(m.Folder), tell); }
            catch (InvalidOperationException ex) { problem = ex.Message; }
            if (problem == null)
                done.Add(m.Name);
            else
                problems.Add(problem);
        }
        return new { done, problems };
    }

    /// <summary>
    /// Every mod of this computer that has an update, updated in every profile (My mods' "Update all"): what the catalogue has
    /// newer is downloaded once, then put in the profiles. A profile that keeps a mod at a version is left; so is the library's
    /// own copy of a mod some profile keeps, unless another profile takes the newer one. What was done and the problems.
    /// </summary>
    public static object UpdateEverywhere(Action<string, object> tell)
    {
        var lib = Library.All();
        var profiles = ProfileStore.All;
        var work = profiles.SelectMany(p => p.Mods.Select(m => (p, m, to: UpdateFor(p, m, lib)))).Where(x => x.to != null).ToList();
        var downloads = work.Where(x => x.to.Value.FromCatalogue).Select(x => (x.m.Id, x.m.Name, x.to.Value.Version))
            .Concat(lib.Where(l => !profiles.Any(p => p.KeptAt(l.Id) != null))
                .Select(l => (l.Id, l.Name, Version: Catalog.Find(l.Id)?.Latest(loadable: true)?.Version, Mine: l.Version))
                .Where(x => x.Version != null && Versions.Compare(x.Version, x.Mine) > 0).Select(x => (x.Id, x.Name, x.Version)))
            .DistinctBy(x => x.Id, StringComparer.OrdinalIgnoreCase).ToList();
        var done = new List<string>();
        var problems = new List<string>();
        var failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int step = 0, steps = downloads.Count + work.Count;
        void Told(string name, string version, double f) => tell?.Invoke("download", new { name, version, f = (step + f) / steps, index = step + 1, count = steps });
        foreach (var (id, name, version) in downloads)
        {
            try
            {
                Fetch(id, version, (n, v, f, _, _) => Told(n, v, f));
                if (!work.Any(x => Same(x.m.Id, id)))
                    done.Add(name);
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                failed.Add(id);   // (said once, whatever the number of profiles)
                problems.Add(ex.Message);
            }
            step++;
        }
        foreach (var (p, m, to) in work)
        {
            if (!failed.Contains(m.Id))
            {
                Told(m.Name, to.Value.Version, 0);
                string problem;
                try { problem = Update(p, Path.GetFileName(m.Folder), null); }
                catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException) { problem = ex.Message; }
                if (problem == null)
                    done.Add(m.Name);
                else
                    problems.Add($"{p.Name}: {problem}");
            }
            step++;
        }
        return new { done = done.Distinct().ToList(), problems };
    }

    /// <summary>A replay the game left, for the page: its mods, and what each takes. The catalogue is read when it could have one.</summary>
    public static object OfReplay(ReplayWithMods.Waiting w)
    {
        var plan = ReplayWithMods.Plan(w);
        if (plan.Any(m => m.Why == "unlisted"))
        {
            Catalog.Refresh(now: true);
            plan = ReplayWithMods.Plan(w);
        }
        return new
        {
            name = w.Name, profile = w.Profile.Name, offline = Catalog.Offline,
            mods = plan.Select(m => new
            {
                name = m.Name, version = m.Version, from = m.From.ToString().ToLowerInvariant(), size = m.Size, why = m.Why,
                off = m.Mine?.Off == true, mine = m.Mine?.Version, icon = m.Mine?.Icon is { } icon ? DataOf(icon) : null,
            }).ToArray(),
        };
    }

    /// <summary>The player said yes: its profile made (ReplayWithMods.Make), each download told to the page.</summary>
    public static (Profile Profile, string Replay, List<string> Problems) MakeReplay(Action<string, object> tell)
    {
        try { return ReplayWithMods.Make((m, index, count, f) => tell("download", new { id = m.Id, name = m.Name, version = m.Version, index, count, f })); }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException) { throw new InvalidOperationException(ex.Message); }
    }

    /// <summary>An address of the internet opened in the system's browser (http and https only).</summary>
    public static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("Not a web address.");
        GameSystem.Current.OpenWeb(u.AbsoluteUri);
    }

    private static string DataOf(string png)
    {
        try { return new FileInfo(png).Length <= ModInfo.MaxPicture ? Net.PictureData(File.ReadAllBytes(png)) : null; }
        catch (IOException) { return null; }
    }
}
