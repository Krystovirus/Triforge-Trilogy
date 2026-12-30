using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Triforge.RomData;

namespace Triforge.Launcher.Model;

/// <summary>
/// A profile's patches: a list, each one turned on or off, those that are on played together (PatchedGame.Together: what two of them change is
/// the higher one's). Their files are in the profile's folder (patches), so they follow it when it is copied or shared. What they make
/// with the player's ROM is a game data of its own (<see cref="Entry.Own"/>), made again when the list changes, never shown among the player's.
/// </summary>
public static partial class GameData
{
    /// <summary>A patch of a profile's list (<see cref="Profile.Patches"/>, the first one above the others).</summary>
    public sealed class PatchItem
    {
        /// <summary>The SHA-1 of its file, its name in the profile's folder.</summary>
        public string Id { get; set; }
        public string Name { get; set; }
        public bool On { get; set; }
        /// <summary>The version of the game it is put on: its ROM's SHA-1, its name for the player.</summary>
        public string Rom { get; set; }
        public string Label { get; set; }
        /// <summary>The language of its texts, when it changes them.</summary>
        public string Language { get; set; }
        /// <summary>The parts of the game it changes, those Triforge could not read, how much of the game's program.</summary>
        public string[] Changed { get; set; } = Array.Empty<string>();
        public string[] NotRead { get; set; } = Array.Empty<string>();
        public int Program { get; set; }

        internal PatchItem Copy() => (PatchItem)MemberwiseClone();
        internal bool Translates => Language != null && Language != RomVersions.All.FirstOrDefault(v => v.Sha1 == Rom)?.Language;
    }

    /// <summary>A list read in a profile (someone else's, maybe): what is no patch of a version of the game is left out; null: nothing in it.</summary>
    internal static List<PatchItem> Read(List<PatchItem> list)
    {
        var r = (list ?? new()).Where(i => i?.Id is { Length: 40 } id && id.All(char.IsAsciiHexDigit) && RomVersions.All.Any(v => v.Sha1 == i.Rom)).ToList();
        foreach (var i in r)
            (i.Name, i.Changed, i.NotRead) = (i.Name ?? "", i.Changed ?? [], i.NotRead ?? []);
        return r.Count == 0 ? null : r;
    }

    /// <summary>A patch cannot be on together with these ones; <see cref="Places"/>: they change the game's places too; else they are made for
    /// another version of the game.</summary>
    public sealed class PatchClashException(PatchItem patch, PatchItem[] with, bool places) : InvalidOperationException("These patches cannot be on together.")
    {
        public PatchItem Patch { get; } = patch;
        public PatchItem[] With { get; } = with;
        public bool Places { get; } = places;
    }

    /// <summary>A file with a patch, or one it can be downloaded in: given to a profile, it goes in its list.</summary>
    public static bool HoldsPatch(byte[] file) => Triforge.RomData.Rom.IsPatch(file) || IsArchive(file);

    private static string PatchesFolder(Profile p) => Path.Combine(p.Folder, "patches");

    // (the name of a shared profile's patch is never taken as it is: it is a file's)
    private static string PatchPath(Profile p, string id) =>
        id is { Length: 40 } && id.All(char.IsAsciiHexDigit) ? Path.Combine(PatchesFolder(p), id + ".patch") : throw new InvalidDataException("This patch is not in the profile.");

    private static byte[] PatchFile(Profile p, PatchItem item)
    {
        string path = PatchPath(p, item.Id);
        return File.Exists(path) && new FileInfo(path).Length <= kLargestPatch ? File.ReadAllBytes(path)
            : throw new InvalidDataException($"“{item.Name}” is no longer in this profile: add it again.");
    }

    /// <summary>The game data the player chose for a profile: the one its patches are put on.</summary>
    public static Entry ChosenOf(Profile p) => Find(p.RomBefore) ?? (Find(p.Rom) is { Own: false } e ? e : null);

    /// <summary>
    /// A patch added to a profile's list and turned on: above the others, but under the translations (their words stay). A patch that is
    /// there already is turned on. <paramref name="hack"/>: one Triforge has everything of (Parallel Worlds): a game of its own, which the
    /// profile plays then. PatchClashException: it is in the list, off.
    /// </summary>
    public static PatchItem AddPatch(Profile p, byte[] file, string name, string pick, out Entry hack, out bool existed, Action<double, string> progress = null)
    {
        lock (s_lock)
        {
            hack = null;
            existed = false;
            var given = PatchOf(p, file, name, pick);
            if (given.Hack != null)
            {
                hack = Make(new Given(given.Hack), progress);
                Choose(p, hack);
                return null;
            }
            string id = Convert.ToHexString(SHA1.HashData(given.Patch));
            var list = Patches(p);
            if (list.Exists(i => i.Id == id))
            {
                existed = true;
                Turn(p, id, true);
                return p.Patches.Find(i => i.Id == id);
            }
            var item = given.Item;
            item.Id = id;
            Directory.CreateDirectory(PatchesFolder(p));
            File.WriteAllBytes(PatchPath(p, id), given.Patch);
            Keep(item, given.Made);
            int at = item.Translates ? 0 : list.TakeWhile(i => i.Translates).Count();
            list.Insert(at, item);
            p.Patches = list;
            p.Save();
            progress?.Invoke(0.5, "pictures");
            Turn(p, id, true);
            progress?.Invoke(1, "done");
            return p.Patches.Find(i => i.Id == id);
        }
    }

    // Not every game takes a patch.
    private static void NoPatchOn(Entry chosen)
    {
        if (chosen is { Edited: true })
            throw new InvalidDataException("This game was changed with the GD Editor: a patch cannot be put on it.");
        if (chosen is { IsNes: true })
            throw new InvalidDataException("Patches are for A Link to the Past: this profile plays another game.");
    }

    // The patch in a file given to a profile: its own bytes, what it does, on the version it goes on. The version of the patches that are on
    // first, then the one the profile plays.
    private static (byte[] Patch, PatchItem Item, PatchedGame Made, byte[] Hack) PatchOf(Profile p, byte[] file, string name, string pick)
    {
        var chosen = ChosenOf(p);
        NoPatchOn(chosen);
        string first = p.Patches?.Find(i => i.On)?.Rom;
        var originals = Originals(chosen).OrderByDescending(o => o.Sha1 == first).ToList();
        var given = Read(file, name, pick, originals);
        if (given.Patches == null)
            return (null, null, null, given.Hack ?? throw new InvalidDataException("This file is a ROM, not a patch: add it with “Add game data”."));
        var (its, patch, original, rom) = given.Patches[0];
        var made = PatchedGame.Make(original, rom, its);
        return (patch, Told(made, its, original), made, null);
    }

    private static PatchItem Told(PatchedGame game, string name, Rom original) => new()
    {
        Name = name, Rom = original.Sha1, Label = original.Version.Label, Changed = Names(game.Changed), NotRead = Names(game.NotRead), Program = game.Program.Sum(x => x.Length),
        Language = (game.Changed & GameParts.Texts) != 0 ? PatchedGame.LanguageOf(original, game.Rom) : null,
    };

    private static List<PatchItem> Patches(Profile p) => (p.Patches ?? new()).Select(i => i.Copy()).ToList();

    /// <summary>
    /// A patch turned on or off. <paramref name="alone"/>: those that cannot be on with it are turned off; else PatchClashException says
    /// which ones, and nothing changes.
    /// </summary>
    public static void Turn(Profile p, string id, bool on, bool alone = false)
    {
        lock (s_lock)
        {
            var list = Patches(p);
            var item = list.Find(i => i.Id == id) ?? throw new InvalidOperationException("This patch is no longer there.");
            if (on)
                NoPatchOn(ChosenOf(p));
            item.On = on;
            while (true)
                try
                {
                    if (on)
                        SameVersion(p, list, item);
                    Play(p, list);
                    return;
                }
                catch (PatchClashException ex)
                {
                    // (told for the one just turned on, wherever it is in the list)
                    var others = ex.With.Append(ex.Patch).Where(i => i.Id != id).ToArray();
                    if (!on || !alone)
                        throw new PatchClashException(item, others, ex.Places);
                    foreach (var other in others)
                        list.Find(i => i.Id == other.Id).On = false;
                }
        }
    }

    // The patches that are on are all for one version of the game: an .ips, which does not say its own, goes on the others' when it can.
    private static void SameVersion(Profile p, List<PatchItem> list, PatchItem item)
    {
        var others = list.Where(i => i.On && i.Id != item.Id && i.Rom != item.Rom).ToArray();
        if (others.Length == 0 || MoveTo(p, item, others[0].Rom))
            return;
        var moved = others.Select(o => o.Copy()).ToArray();
        if (!moved.All(o => MoveTo(p, o, item.Rom)))
            throw new PatchClashException(item, others, false);
        foreach (var m in moved)
            list[list.FindIndex(i => i.Id == m.Id)] = m;
    }

    // That patch on another version, when it can be read there as well.
    private static bool MoveTo(Profile p, PatchItem item, string rom)
    {
        byte[] patch = PatchFile(p, item);
        if (!Ips.Is(patch) || OriginalRom(rom) is not { } to || OriginalRom(item.Rom) is not { } from)
            return false;
        try
        {
            var (original, patched) = PatchedGame.For([to, from], patch);
            if (original.Sha1 != rom)
                return false;
            var made = PatchedGame.Make(original, patched, item.Name);
            var told = Told(made, item.Name, original);
            (item.Rom, item.Label, item.Language, item.Changed, item.NotRead, item.Program) = (told.Rom, told.Label, told.Language, told.Changed, told.NotRead, told.Program);
            Keep(item, made);
            return true;
        }
        catch (InvalidDataException) { return false; }
    }

    // A version's ROM as it was sold: among the player's, else kept with a game data made from it.
    private static Rom OriginalRom(string sha1)
    {
        foreach (var e in All().Where(e => !e.IsNes))
            foreach (string path in new[] { e.Sha1 == sha1 ? e.RomPath : null, e.Patch != null ? e.OriginalPath : null })
                if (path != null && File.Exists(path) && new Rom(File.ReadAllBytes(path)) is { } rom && rom.Sha1 == sha1)
                    return rom;
        return null;
    }

    /// <summary>A patch one place higher (-1) or lower (1) in the list.</summary>
    public static void MovePatch(Profile p, string id, int by)
    {
        lock (s_lock)
        {
            var list = Patches(p);
            int at = list.FindIndex(i => i.Id == id), to = Math.Clamp(at + Math.Sign(by), 0, list.Count - 1);
            if (at < 0 || to == at)
                return;
            (list[at], list[to]) = (list[to], list[at]);
            Play(p, list);
        }
    }

    public static void RenamePatch(Profile p, string id, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || p.Patches?.Find(i => i.Id == id) is not { } item)
            return;
        name = name.Trim();
        item.Name = name.Length > 48 ? name[..48].TrimEnd() : name;
        p.Save();
    }

    /// <summary>A patch taken out of the list; its file goes to the launcher's deleted things.</summary>
    public static void RemovePatch(Profile p, string id)
    {
        lock (s_lock)
        {
            var list = Patches(p);
            if (list.RemoveAll(i => i.Id == id) == 0)
                return;
            Play(p, list);
            if (PatchPath(p, id) is var path && File.Exists(path))
                ProfileStore.PutAway(path, $"patch-{id}.patch");
        }
    }

    // The profile plays that list from now on.
    private static void Play(Profile p, List<PatchItem> list)
    {
        var chosen = ChosenOf(p);
        if (list.Any(i => i.On))
        {
            var e = Together(p, list.Where(i => i.On).ToList());
            chosen ??= Find(p.Rom) is { Own: true } now ? WithoutPatch(now) : null;
            (p.Rom, p.RomBefore) = (e.Sha1, chosen?.Sha1 ?? list.Find(i => i.On).Rom);
        }
        else if ((chosen ?? (Find(p.Rom) is { } now ? WithoutPatch(now) : null)) is { } back)
            (p.Rom, p.RomBefore) = (back.Sha1, null);
        p.Patches = list.Count == 0 ? null : list;
        p.Save();
        TakeUnusedAway(p);
    }

    // The game data of the patches that are on, made when it is not there yet.
    private static Entry Together(Profile p, List<PatchItem> on)
    {
        string rom = on[0].Rom;
        string id = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes($"patches {rom} {string.Join(' ', on.Select(i => i.Id))}")));
        if (Read(id) is { Current: true } there && File.Exists(there.DataPath) && File.Exists(there.OriginalPath))
            return there;
        var original = OriginalRom(rom) ?? throw new InvalidDataException($"“{on[0].Name}” is made for the {on[0].Label} version of A Link to the Past: add that ROM first.");
        var each = on.Select(i => Alone(p, i, original)).ToList();
        byte[] data = each[0].Data, tables = each[0].Tables;
        IReadOnlyList<PatchedGame.Hidden> hidden = [];
        if (each.Count > 1)
            try { (data, tables, hidden) = PatchedGame.Together(original, each); }
            catch (PatchedGame.PlacesException ex) { throw new PatchClashException(on.Find(i => i.Id == ex.One), on.Where(i => i.Id == ex.Other).ToArray(), true); }
        // (the translation whose words are played: another look can be above it)
        string language = on.Find(i => i.Translates && !hidden.Any(h => h.Of == i.Id && h.What == "Texts"))?.Language ?? original.Version.Language;
        var e = new Entry
        {
            Sha1 = id, Own = true, Label = original.Version.Label, Language = original.Version.Language, Builder = GameDataBuilder.PatchedVersion, Added = DateTime.Now,
            Name = language != original.Version.Language && s_languages.TryGetValue(language, out string its) ? $"A Link to the Past ({its})" : DefaultName(original.Version.Label),
            Patch = new PatchInfo
            {
                Names = on.Select(i => i.Name).ToList(), On = original.Version.Label, Language = language, Hidden = hidden.ToArray(),
                Changed = on.SelectMany(i => i.Changed).Distinct().ToArray(), NotRead = on.SelectMany(i => i.NotRead).Distinct().ToArray(), Program = on.Sum(i => i.Program),
            },
        };
        Directory.CreateDirectory(e.Folder);
        File.WriteAllBytes(e.OriginalPath, original.ToArray());
        Write(e, null, data, tables);
        // (its picture until the profile has its own: the version's title)
        if (Read(rom) is { } version && File.Exists(version.TitleClipPath))
            File.Copy(version.TitleClipPath, e.TitleClipPath, true);
        return e;
    }

    // What each patch makes alone on its version, kept in the launcher's folder (never in the profile, which can be shared): one turned on or
    // off is put with the others at once, on a phone too.
    private static string KeptFolder => Path.Combine(ProfileStore.LauncherFolder, "patched");
    private static string KeptPath(PatchItem i) => Path.Combine(KeptFolder, $"{i.Id}-{i.Rom[..8]}-{GameDataBuilder.PatchedVersion}");

    private static void Keep(PatchItem item, PatchedGame made)
    {
        try
        {
            Directory.CreateDirectory(KeptFolder);
            File.WriteAllBytes(KeptPath(item) + ".tables", made.Tables ?? []);
            File.WriteAllBytes(KeptPath(item) + ".new", made.Data);
            File.Move(KeptPath(item) + ".new", KeptPath(item) + ".dat", true);   // (last, and at once: whole, or not there)
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // (made again each time)
    }

    private static PatchedGame.Layer Alone(Profile p, PatchItem item, Rom original)
    {
        byte[] patch = PatchFile(p, item);
        string kept = KeptPath(item);
        try
        {
            if (File.Exists(kept + ".dat") && File.Exists(kept + ".tables"))
                return new(item.Id, File.ReadAllBytes(kept + ".dat"), File.ReadAllBytes(kept + ".tables") is { Length: > 0 } tables ? tables : null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var made = PatchedGame.Make(original, patch, item.Name);
        Keep(item, made);
        return new(item.Id, made.Data, made.Tables);
    }

    // A profile whose own game data is not there (another computer's, or taken away): made again from its patches.
    private static Entry MadeAgain(Profile p)
    {
        if (p.Rom == null || p.Patches?.Any(i => i.On) != true || s_cannot.Contains(p.Rom))
            return null;
        lock (s_lock)
            try { return Together(p, p.Patches.Where(i => i.On).ToList()); }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                if (ex is not InvalidDataException || OriginalRom(p.Patches.Find(i => i.On).Rom) != null)   // (its ROM may be added later)
                    s_cannot.Add(p.Rom);
                return null;
            }
    }

    private static readonly HashSet<string> s_cannot = new();

    // The game data made for the profiles' patches that none of them plays any more.
    public static void TakeUnusedAway(Profile changed = null)
    {
        var played = ProfileStore.All.Where(x => x.Id != changed?.Id).Append(changed).Select(x => x?.Rom).ToHashSet();
        foreach (var e in Entries().Where(e => e.Own && !played.Contains(e.Sha1)).ToList())
            try
            {
                File.Delete(Path.Combine(e.Folder, "rom.json"));   // (first: without it, it is no game data)
                Directory.Delete(e.Folder, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var listed = ProfileStore.All.Where(x => x.Id != changed?.Id).Append(changed).SelectMany(x => x?.Patches ?? []).Select(i => Path.GetFileName(KeptPath(i))).ToHashSet();
        if (Directory.Exists(KeptFolder))
            foreach (string f in Directory.GetFiles(KeptFolder).Where(f => !listed.Contains(Path.GetFileNameWithoutExtension(f))))
                try { File.Delete(f); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// That game data is the one the profile plays from now on. Its patches that go on it too stay on, the others are turned off; the patches
    /// of a game data made of one join the list.
    /// </summary>
    public static void Choose(Profile p, Entry e)
    {
        lock (s_lock)
        {
            var list = Patches(p);
            if (e is { Patch: not null, Own: false, Edited: false } && File.Exists(e.RomPath) && File.Exists(e.OriginalPath))
            {
                var original = new Rom(File.ReadAllBytes(e.OriginalPath));
                byte[] patch = Ips.Between(original.ToArray(), File.ReadAllBytes(e.RomPath));
                string id = Convert.ToHexString(SHA1.HashData(patch));
                if (list.All(i => i.Id != id))
                {
                    Directory.CreateDirectory(PatchesFolder(p));
                    File.WriteAllBytes(PatchPath(p, id), patch);
                    list.Insert(0, new PatchItem
                    {
                        Id = id, Name = string.Join(" + ", e.Patch.Names), Rom = original.Sha1, Label = e.Patch.On, Changed = e.Patch.Changed, NotRead = e.Patch.NotRead, Program = e.Patch.Program,
                        Language = e.Patch.Changed.Contains(nameof(GameParts.Texts)) ? e.Patch.Language : null,
                    });
                }
                foreach (var i in list)
                    i.On = false;
                (p.Rom, p.RomBefore, p.Patches) = (WithoutPatch(e).Sha1, null, list);
                Turn(p, id, true);
                return;
            }
            foreach (var i in list.Where(i => i.On && i.Rom != e.Sha1))
                i.On = !e.Edited && !e.IsNes && e.Hack == null && MoveTo(p, i, e.Sha1);
            (p.Rom, p.RomBefore) = (e.Sha1, null);
            try { Play(p, list); }
            catch (Exception ex) when (ex is InvalidDataException or PatchClashException)
            {
                foreach (var i in list)
                    i.On = false;
                Play(p, list);
            }
        }
    }

    /// <summary>The game without its patches: its version's game data (added again from the original kept, if the player removed it).</summary>
    public static Entry WithoutPatch(Entry e)
    {
        lock (s_lock)
        {
            if (!File.Exists(e.OriginalPath))
                throw new InvalidOperationException("The game without its patch is no longer there: add your ROM again.");
            byte[] original = File.ReadAllBytes(e.OriginalPath);
            return Find(new Rom(original).Sha1) ?? Make(new Given(original), null);
        }
    }
}
