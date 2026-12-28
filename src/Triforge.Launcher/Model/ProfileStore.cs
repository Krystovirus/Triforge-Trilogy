using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// Every profile: the game's Profiles\&lt;id&gt;\ folders (the debug profile, a mod maker's, is left out), or those of the
/// folder the player chose for them, a cloud drive's shared by their computers (<see cref="Use"/>). The launcher's
/// own files are beside them in LauncherData\: launcher.json (the profile chosen last) and deleted\ (what was removed,
/// kept there, never lost by a click).
/// </summary>
public static class ProfileStore
{
    private sealed class State
    {
        public string Selected { get; set; }
        /// <summary>The folder chosen for the profiles; null: this computer's own.</summary>
        public string Folder { get; set; }
    }

    private static string Root => GameInstall.DataFolder;
    public static string LauncherFolder => Path.Combine(Root, "LauncherData");   // (never "launcher": the program's Launcher folder, on Windows)
    private static string StatePath => Path.Combine(LauncherFolder, "launcher.json");
    /// <summary>This computer's own folder of profiles.</summary>
    public static string OwnFolder => Path.Combine(Root, "Profiles");
    /// <summary>Where the profiles are: this computer's own folder, or the one the player chose.</summary>
    public static string ProfilesFolder => s_chosen ?? OwnFolder;
    /// <summary>The player chose a folder for them: other computers may play them too.</summary>
    public static bool IsShared => s_chosen != null;
    /// <summary>The folder chosen is not there (a drive unplugged, a cloud drive not started).</summary>
    public static bool IsMissing => s_chosen != null && !Directory.Exists(s_chosen);
    private static string s_chosen;

    /// <summary>How many profiles of a shared folder the cloud drive has not brought whole yet.</summary>
    public static int Coming => IsShared ? ComingIn(s_chosen) : 0;

    private static int ComingIn(string folder) => !Directory.Exists(folder) ? 0
        : Directory.GetDirectories(folder).Count(d => !Path.GetFileName(d).StartsWith('.') && !Profile.IsWhole(d)
                                                      && new[] { "Mods", "saves", "backups" }.Any(x => Directory.Exists(Path.Combine(d, x))));

    /// <summary>
    /// The game was closed, or stopped short, on this computer: the other ones sharing the profile are told (the game says so itself
    /// when it ends well), and what the game files are now, when the launcher changed them (<paramref name="changed"/>).
    /// </summary>
    public static void TellOthers(Profile p, bool changed = false)
    {
        if (IsShared && (changed || SharedProfile.LeftBy(p.Folder, LauncherSettings.ThisComputer())))
            SharedProfile.Ends(p.Folder, LauncherSettings.ThisComputer());
    }

    /// <summary>The debug profile's folder name (the game's GameFolders.DebugProfileName).</summary>
    public const string DebugName = "Debug";

    public static IReadOnlyList<Profile> All { get; private set; } = Array.Empty<Profile>();

    public static Profile Selected { get; private set; }

    public static Profile Find(string id) => All.FirstOrDefault(p => p.Id == id);

    public static void Load()
    {
        State state = null;
        try
        {
            if (File.Exists(StatePath))
                state = JsonSerializer.Deserialize<State>(File.ReadAllText(StatePath), Profile.Json);
        }
        catch (JsonException) { }
        catch (IOException) { }
        s_chosen = state?.Folder;
        // the very first start only: the player who deletes every profile keeps none
        if (GameInstall.Folder != null && !Folders(ProfilesFolder).Any() && !File.Exists(StatePath))
            FirstProfile(importOld: true);
        All = In(ProfilesFolder);
        Selected = Find(state?.Selected) ?? All.FirstOrDefault();
    }

    private static List<Profile> In(string folder) => Folders(folder).Select(Profile.Load).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    // (in a folder shared by several computers, one whose profile.json is not there or not whole yet is still coming: not a profile
    // yet, and nothing may be written in its place)
    private static IEnumerable<string> Folders(string folder) =>
        Directory.Exists(folder)
            ? Directory.GetDirectories(folder).Where(d => !string.Equals(Path.GetFileName(d), DebugName, StringComparison.OrdinalIgnoreCase)
                                                        && !Path.GetFileName(d).StartsWith('.') && (folder == OwnFolder || Profile.IsWhole(d)))
            : Enumerable.Empty<string>();

    // The very first start: one profile, "My game", with what the game's folder held before profiles (its saves\, Mods\
    // and settings.json, copied: the originals stay where they were).
    private static void FirstProfile(bool importOld)
    {
        var p = Create("My game");
        Select(p);
        if (!importOld)
            return;
        string game = GameInstall.Folder;
        CopyFolder(Path.Combine(game, "saves"), p.SavesFolder, skip: d => Path.GetFileName(d) == "ref");
        CopyFolder(Path.Combine(game, "Mods"), p.ModsFolder);
        if (File.Exists(Path.Combine(game, "settings.json")))
            File.Copy(Path.Combine(game, "settings.json"), Path.Combine(p.Folder, "settings.json"), true);
    }

    public static void Select(Profile p)
    {
        Selected = p;
        Remember();
    }

    private static void Remember()
    {
        try
        {
            Directory.CreateDirectory(LauncherFolder);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(new State { Selected = Selected?.Id, Folder = s_chosen }, Profile.Json));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Reads the profiles again (after a change of folders), keeping the one chosen.</summary>
    public static void Reload()
    {
        string id = Selected?.Id;
        Load();
        Selected = Find(id) ?? Selected;
    }

    // ------------------------------------------------------------------ making, copying, removing

    /// <summary>A new empty profile (its folder named from its name).</summary>
    public static Profile Create(string name)
    {
        string folder = NewFolder(name);
        Directory.CreateDirectory(Path.Combine(folder, "Mods"));
        Directory.CreateDirectory(Path.Combine(folder, "saves"));
        var p = new Profile { Id = Path.GetFileName(folder), Folder = folder, Name = name.Trim() };
        p.Save();
        return p;
    }

    /// <summary>A copy of a profile: its mods, game files, settings and notes.</summary>
    public static Profile Duplicate(Profile from)
    {
        string name = FreeName(from.Name + " (copy)");
        string folder = NewFolder(name);
        CopyProfile(from.Folder, folder, d => Path.GetFileName(d) is "backups" or "backups-zelda1" or "backups-zelda2");
        var p = Profile.Load(folder);
        p.Name = name;
        p.LastPlayed = null;
        p.Save();
        return Profile.Load(folder);
    }

    /// <summary>Deletes a profile: its folder goes to the launcher's deleted things.</summary>
    public static void Delete(Profile p) => PutAway(p.Folder, "profile-" + p.Id);

    /// <summary>Moves a folder to LauncherData\deleted\ (named with the time), out of the game's way.</summary>
    public static void PutAway(string path, string name)
    {
        string to = Path.Combine(LauncherFolder, "deleted", $"{DateTime.Now:yyyyMMdd-HHmmss}-{name}");
        for (int n = 2; File.Exists(to) || Directory.Exists(to); n++)   // (the same thing removed twice in a second)
            to = Path.Combine(LauncherFolder, "deleted", $"{DateTime.Now:yyyyMMdd-HHmmss}-{n}-{name}");
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if (File.Exists(path))
            File.Move(path, to);
        else
            MoveFolder(path, to);
    }

    // A folder moved, to another drive too (a profile of a cloud drive's folder deleted): copied there, then taken away.
    private static void MoveFolder(string from, string to)
    {
        try { Directory.Move(from, to); }
        catch (IOException ex) when (!string.Equals(Path.GetPathRoot(Path.GetFullPath(from)), Path.GetPathRoot(Path.GetFullPath(to)), StringComparison.OrdinalIgnoreCase)
                                     || ex.HResult is 18 or unchecked((int)0x80070011))   // (EXDEV, ERROR_NOT_SAME_DEVICE)
        {
            CopyFolder(from, to);
            Directory.Delete(from, true);
        }
    }

    // ------------------------------------------------------------------ their folder

    /// <summary>What there is in a folder the player thinks of for their profiles: the folder they would be in, the names of those there already, how many are still coming.</summary>
    public sealed record Place(string Folder, IReadOnlyList<string> There, int Coming);

    /// <summary>
    /// Looks at a folder the player chose for their profiles; why it cannot be, as an exception. A folder that holds other things gets a
    /// "Triforge" folder of its own; one with profiles in it is taken as it is (another computer put them there).
    /// </summary>
    public static Place LookAt(string folder)
    {
        folder = Path.GetFullPath(folder);
        if (SamePath(folder, OwnFolder))
            return new Place(OwnFolder, In(OwnFolder).Select(p => p.Name).ToList(), 0);
        string sub = Path.Combine(folder, "Triforge");
        if (!Folders(folder).Any() && ComingIn(folder) == 0 && (Directory.Exists(sub) || Directory.EnumerateFileSystemEntries(folder).Any(f => !Path.GetFileName(f).StartsWith('.') && Path.GetFileName(f) != "desktop.ini")))
            folder = sub;
        foreach (string ours in new[] { Root, GameInstall.Folder })
            if (ours != null && Inside(folder, ours))
                throw new InvalidOperationException("Choose a folder outside Triforge's own.");
        if (Inside(folder, ProfilesFolder) && !SamePath(folder, ProfilesFolder))
            throw new InvalidOperationException("Choose a folder that is not inside a profile.");
        if (!SharedFolders.Keeps(folder) || !MayWrite(Directory.Exists(folder) ? folder : Path.GetDirectoryName(folder)))
            throw new InvalidOperationException("Triforge cannot write in this folder. Choose another one.");
        return new Place(folder, In(folder).Select(p => p.Name).ToList(), ComingIn(folder));
    }

    /// <summary>
    /// The profiles are in that folder from now on (<see cref="LookAt"/>'s; <see cref="OwnFolder"/>: this computer's own again). With
    /// <paramref name="copy"/>, those shown now are copied there first, beside the ones it has. This computer's own, once copied, go to the
    /// removed things; those of a shared folder stay there, for the other computers.
    /// </summary>
    public static void Use(string folder, bool copy, Action<double> progress = null)
    {
        if (SamePath(folder, ProfilesFolder))
            return;
        bool own = SamePath(folder, OwnFolder), fromOwn = !IsShared;
        Directory.CreateDirectory(folder);
        var here = copy ? All.ToList() : new List<Profile>();
        var names = In(folder).Select(p => p.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var made = new List<string>();
        string selected = Selected?.Id, coming = null;
        long all = Math.Max(1, here.Sum(p => Bytes(p.Folder))), done = 0;
        try
        {
            foreach (var p in here)
            {
                // under a name no computer takes for a profile until it is whole
                coming = Path.Combine(folder, ".coming-" + Guid.NewGuid().ToString("N")[..8]);
                CopyProfile(p.Folder, coming, null, n => progress?.Invoke((done += n) / (double)all));
                var there = Profile.Load(coming);
                string name = p.Name;
                for (int i = 2; !names.Add(name); i++)
                    name = $"{p.Name} {i}";
                there.Name = name;
                there.Save();
                string at = Path.Combine(folder, p.Id);
                if (Directory.Exists(at))
                    at = Path.Combine(folder, FreeId(name, folder));
                Directory.Move(coming, at);
                coming = null;
                made.Add(at);
                if (p.Id == Selected?.Id)
                    selected = Path.GetFileName(at);
            }
        }
        catch
        {
            foreach (string f in made.Append(coming).Where(f => f != null && Directory.Exists(f)))
                try { Directory.Delete(f, true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw;
        }
        s_chosen = own ? null : folder;
        All = In(folder);
        Selected = Find(selected) ?? All.FirstOrDefault();
        Remember();
        if (fromOwn)
            foreach (var p in here)
                try { Delete(p); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // (one of its files is open: it stays there, unused)
    }

    // a new profile's folder
    private static string NewFolder(string name) => IsMissing
        ? throw new InvalidOperationException($"Your profiles' folder cannot be found: {s_chosen}")
        : Path.Combine(ProfilesFolder, FreeId(name));

    private static bool SamePath(string a, string b) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
        OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);

    private static bool Inside(string folder, string of) => SamePath(folder, of)
        || Path.GetFullPath(folder).StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(of)) + Path.DirectorySeparatorChar, OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);

    private static bool MayWrite(string folder)
    {
        string probe = Path.Combine(folder, $".write-{Guid.NewGuid():N}");
        try
        {
            using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static long Bytes(string folder) => new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);

    // A profile's folder copied, its profile.json last: until then no computer takes it for a profile.
    private static void CopyProfile(string from, string to, Func<string, bool> skip, Action<long> copied = null)
    {
        CopyFolder(from, to, skip, f => Path.GetFileName(f) is Profile.FileName or SharedProfile.NoteName && Path.GetDirectoryName(f) == from, copied);
        string info = Path.Combine(from, Profile.FileName);
        if (File.Exists(info))
            File.Copy(info, Path.Combine(to, Profile.FileName), true);
    }

    /// <summary>A profile to share: one .zip with its mods, settings and notes (no game file, no backup).</summary>
    public static void Export(Profile p, Stream to)
    {
        using var zip = new ZipArchive(to, ZipArchiveMode.Create, true);
        foreach (string f in Directory.EnumerateFiles(p.Folder, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(p.Folder, f).Replace('\\', '/');
            if (rel.StartsWith("saves-", StringComparison.OrdinalIgnoreCase) || rel.StartsWith("backups-", StringComparison.OrdinalIgnoreCase) || rel.StartsWith("saves/", StringComparison.Ordinal) || rel.StartsWith("backups/", StringComparison.Ordinal) || rel is "Mods/mods.log" or SharedProfile.NoteName)
                continue;
            zip.CreateEntryFromFile(f, rel);
        }
    }

    /// <summary>The most a shared profile may hold: files, and bytes once unpacked.</summary>
    private const int MaxSharedFiles = 20000;
    private const long MaxSharedBytes = 2L * 1024 * 1024 * 1024;

    /// <summary>A mod a shared profile brings; whether it is, file for file, a version the catalogue lists.</summary>
    public sealed record SharedMod(string Id, string Name, string Version, bool FromCatalogue, bool Off);

    /// <summary>What a shared profile is, before it is imported: its name and the mods it brings.</summary>
    public sealed record Shared(string Name, List<SharedMod> Mods);

    private static readonly string[] s_code = { ".dll", ".exe", ".so", ".dylib", ".bat", ".cmd", ".ps1", ".sh" };

    /// <summary>
    /// Reads a shared profile without importing it: its name and its mods. A mod is "from the catalogue" only when its
    /// .tfmod is in the profile, is the very file the catalogue lists, and the mod's folder holds that package's
    /// files unchanged and no other program; a mod's folder is a program the game will run, whatever its mod.json says.
    /// </summary>
    public static Shared Inspect(Stream from)
    {
        using var zip = new ZipArchive(from, ZipArchiveMode.Read, true);
        var info = zip.GetEntry(Profile.FileName) ?? throw new InvalidDataException("this file is not a Triforge profile (no profile.json in it)");
        Profile shared;
        try { shared = JsonSerializer.Deserialize<Profile>(ModInfo.ReadEntry(info, ModInfo.MaxManifest), Profile.Json) ?? new Profile(); }
        catch (JsonException) { throw new InvalidDataException("this file is not a Triforge profile (its profile.json cannot be read)"); }
        CheckSize(zip);
        var mods = new List<SharedMod>();
        string work = Path.Combine(LauncherFolder, "downloads", $"shared-{Guid.NewGuid():N}");
        try
        {
            foreach (var (dir, off) in new[] { ("Mods/", false), ("Mods.off/", true) })
            {
                var inDir = zip.Entries.Where(e => e.FullName.StartsWith(dir, StringComparison.Ordinal) && !e.FullName.EndsWith('/')).ToList();
                // the packages there, each read once: what it says it is, its files, whether the catalogue lists it
                var packages = new List<(ModInfo Info, bool Listed)>();
                foreach (var e in inDir.Where(e => e.FullName.IndexOf('/', dir.Length) < 0 && e.FullName.EndsWith(".tfmod", StringComparison.OrdinalIgnoreCase)))
                {
                    if (e.Length > Net.MaxPackage)
                        continue;
                    Directory.CreateDirectory(work);
                    string tmp = Path.Combine(work, $"{Guid.NewGuid():N}.tfmod");
                    try
                    {
                        File.WriteAllBytes(tmp, ModInfo.ReadEntry(e, Net.MaxPackage));
                        packages.Add((ModInfo.OfPackage(tmp), Catalog.BySha(Net.Sha256(tmp)) != null));
                    }
                    catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException) { }
                }
                var folders = inDir.Where(e => e.FullName.IndexOf('/', dir.Length) > 0)
                    .GroupBy(e => e.FullName[dir.Length..e.FullName.IndexOf('/', dir.Length)], StringComparer.OrdinalIgnoreCase);
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var folder in folders)
                {
                    if (folder.Key.StartsWith('.'))
                        continue;
                    string root = dir + folder.Key + "/";
                    ModInfo said = null;
                    try
                    {
                        if (folder.FirstOrDefault(e => e.FullName == root + "mod.json") is { } mj)
                            said = JsonSerializer.Deserialize<ModInfo>(ModInfo.ReadEntry(mj, ModInfo.MaxManifest), Profile.Json);
                    }
                    catch (Exception ex) when (ex is JsonException or InvalidDataException) { }
                    if (said == null && !folder.Any(e => e.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                        continue;
                    string id = said?.Id ?? folder.Key;
                    seen.Add(id);
                    var pkg = packages.FirstOrDefault(x => x.Listed && string.Equals(x.Info.Id, id, StringComparison.OrdinalIgnoreCase)
                                                           && Versions.Same(x.Info.Version, said?.Version));
                    bool listed = pkg.Info != null && folder.All(e =>
                    {
                        string rel = e.FullName[root.Length..];
                        if (pkg.Info.Files.TryGetValue(rel, out string sha))
                            return e.Length <= Net.MaxPackage && string.Equals(sha, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ModInfo.ReadEntry(e, Net.MaxPackage))), StringComparison.OrdinalIgnoreCase);
                        return Array.IndexOf(s_code, Path.GetExtension(rel).ToLowerInvariant()) < 0;
                    });
                    mods.Add(new SharedMod(id, said?.Name ?? id, said?.Version, listed, off));
                }
                // a package with no folder yet: the game installs it at its first start
                foreach (var (pi, isListed) in packages.Where(x => !seen.Contains(x.Info.Id)))
                    mods.Add(new SharedMod(pi.Id, pi.Name, pi.Version, isListed, off));
            }
        }
        finally
        {
            try { if (Directory.Exists(work)) Directory.Delete(work, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return new Shared(string.IsNullOrWhiteSpace(shared.Name) ? "Shared profile" : shared.Name.Trim(),
            mods.OrderBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase).ToList());
    }

    private static void CheckSize(ZipArchive zip)
    {
        if (zip.Entries.Count > MaxSharedFiles || zip.Entries.Sum(e => e.Length) > MaxSharedBytes)
            throw new InvalidDataException("this profile is too big to be imported");
    }

    /// <summary>
    /// A profile shared as a .zip (Export) made a profile here; the reason it cannot, as an exception. Its mods are
    /// programs: the player is shown them first (<see cref="Inspect"/>).
    /// </summary>
    public static Profile Import(Stream from)
    {
        using var zip = new ZipArchive(from, ZipArchiveMode.Read, true);
        var info = zip.GetEntry(Profile.FileName) ?? throw new InvalidDataException("this file is not a Triforge profile (no profile.json in it)");
        Profile shared;
        try { shared = JsonSerializer.Deserialize<Profile>(ModInfo.ReadEntry(info, ModInfo.MaxManifest), Profile.Json) ?? new Profile(); }
        catch (JsonException) { throw new InvalidDataException("this file is not a Triforge profile (its profile.json cannot be read)"); }
        CheckSize(zip);
        string name = FreeName(string.IsNullOrWhiteSpace(shared.Name) ? "Shared profile" : shared.Name);
        string folder = NewFolder(name);
        string root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        long left = MaxSharedBytes;
        try
        {
            foreach (var e in zip.Entries.Where(e => !e.FullName.EndsWith('/')))
            {
                string to = Path.GetFullPath(Path.Combine(folder, e.FullName));
                if (!to.StartsWith(root, StringComparison.Ordinal))
                    throw new InvalidDataException($"a file outside the profile: {e.FullName}");
                // (a shared profile never holds game files or copies: none is taken from one)
                if (e.FullName.StartsWith("saves-", StringComparison.OrdinalIgnoreCase) || e.FullName.StartsWith("backups-", StringComparison.OrdinalIgnoreCase) || e.FullName.StartsWith("saves/", StringComparison.OrdinalIgnoreCase) || e.FullName.StartsWith("backups/", StringComparison.OrdinalIgnoreCase))
                    continue;
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                // the bytes counted as they come: what the zip says of its sizes is not trusted
                using var s = e.Open();
                using var file = File.Create(to);
                byte[] buffer = new byte[81920];
                int n;
                while ((n = s.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if ((left -= n) < 0)
                        throw new InvalidDataException("this profile is too big to be imported");
                    file.Write(buffer, 0, n);
                }
            }
        }
        catch
        {
            try { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw;
        }
        Directory.CreateDirectory(Path.Combine(folder, "saves"));
        var p = Profile.Load(folder);
        p.Name = name;
        p.LastPlayed = null;
        p.Save();
        return Profile.Load(folder);
    }

    public static string FreeName(string name)
    {
        string n = name.Trim();
        for (int i = 2; All.Any(p => string.Equals(p.Name, n, StringComparison.CurrentCultureIgnoreCase)); i++)
            n = $"{name.Trim()} {i}";
        return n;
    }

    // A folder name from a profile's name: letters, digits and dashes, not taken yet, never the debug profile's.
    private static string FreeId(string name, string folder = null)
    {
        folder ??= ProfilesFolder;
        var sb = new StringBuilder();
        foreach (char c in name.Trim().ToLowerInvariant())
            sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : '-');
        string id = string.Join("-", sb.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (id.Length == 0)
            id = "profile";
        if (id.Length > 40)
            id = id[..40];
        string free = id;
        for (int i = 2; Directory.Exists(Path.Combine(folder, free)) || string.Equals(free, DebugName, StringComparison.OrdinalIgnoreCase); i++)
            free = $"{id}-{i}";
        return free;
    }

    internal static void CopyFolder(string from, string to, Func<string, bool> skip = null, Func<string, bool> skipFile = null, Action<long> copied = null)
    {
        if (!Directory.Exists(from))
            return;
        Directory.CreateDirectory(to);
        foreach (string f in Directory.GetFiles(from))
            if (skipFile == null || !skipFile(f))
            {
                File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
                copied?.Invoke(new FileInfo(f).Length);
            }
        foreach (string d in Directory.GetDirectories(from))
            if (skip == null || !skip(d))
                CopyFolder(d, Path.Combine(to, Path.GetFileName(d)), skip, skipFile, copied);
    }
}
