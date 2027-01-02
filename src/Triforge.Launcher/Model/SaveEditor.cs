using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Triforge.RomData;

namespace Triforge.Launcher.Model;

/// <summary>
/// A profile's game files changed by the launcher: one edited (<see cref="Open"/>, <see cref="Save"/>), or taken from an emulator
/// (<see cref="Import"/>). A copy of them all is made first, each time (Backups).
/// </summary>
public static class SaveEditor
{
    /// <summary>The mark the game reads (AchievementBook): more than the name of this file was changed outside the game, its achievements are not clean.</summary>
    private static string EditedMark(string saves, int slot) => Path.Combine(saves, $"file{slot}.edited");

    private static RomVersion Hack(Profile p) => GameData.Of(p)?.Hack;

    // The letters of the version it plays: the USA's for those that share them.
    private static string LanguageOf(Profile p) => GameData.Of(p)?.Language is { } l && l is not ("pw" or "pr" or "en" or "redux") ? l : "us";

    /// <summary>A game file opened: its bytes, its pages.</summary>
    public sealed class Opened
    {
        public byte[] File { get; init; }
        public List<SavePage> Pages { get; init; }
        internal List<ModSaves.Data> Mods { get; } = new();
        /// <summary>What was opened, to see that nothing else changed it meanwhile.</summary>
        public string Print { get; init; }
        internal SaveField Name => Pages[0].Groups[0].Fields.FirstOrDefault(f => f.Id == "name");
        internal string NewName;
    }

    public static Opened Open(Profile p, int slot)
    {
        byte[] file = GameFileData.Of(GameFileData.ReadMemory(p.SavesFolder), slot) ?? throw new InvalidOperationException("There is no game in this file.");
        bool canName = LanguageOf(p) is not ("ja" or "zh" or "ru");   // (letters this page does not write)
        var pages = new GameFields(file, Hack(p)?.OwnSaves).Pages(canName).ToList();
        var o = new Opened { File = file, Pages = pages, Print = PrintOf(p, slot) };
        if (o.Name is { } name)
        {
            string noted = SaveFile.Read(p.SavesFolder)[slot - 1]?.Name ?? "";
            name.Get = () => o.NewName ?? noted;
            name.Set = v =>
            {
                v = v.TrimEnd();
                if (v.Trim().Length == 0 || v.Any(c => c != ' ' && !GameFileData.Letters.Contains(c)))
                    throw new InvalidOperationException("The name can have letters, digits and ! ? - . , only.");
                o.NewName = v;
            };
        }
        pages.AddRange(ModSaves.Pages(p, slot, file, pages.ToArray(), o.Mods));
        pages.RemoveAll(x => { x.Groups.RemoveAll(g => g.Fields.Count == 0); return x.Groups.Count == 0 && x.Note == null; });
        return o;
    }

    private static string PrintOf(Profile p, int slot)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var files = new List<string> { Path.Combine(p.SavesFolder, "sram.dat") };
        string mods = Path.Combine(p.SavesFolder, "mods");
        if (Directory.Exists(mods))
            files.AddRange(Directory.GetDirectories(mods).OrderBy(d => d, StringComparer.Ordinal).Select(d => Path.Combine(d, $"file{slot}.json")));
        foreach (string f in files.Where(File.Exists))
            sha.AppendData(File.ReadAllBytes(f));
        return Convert.ToHexString(sha.GetHashAndReset());
    }

    /// <summary>Writes these changes (field, value). True: the autosave was put away (the game would have gone on from before them).</summary>
    public static bool Save(Profile p, int slot, string print, IReadOnlyDictionary<string, string> changes)
    {
        var o = Open(p, slot);
        if (o.Print != print)
            throw new InvalidOperationException("This game file changed since you opened it. Open it again.");
        string was = GameFileData.MarkOf(o.File);
        byte[] before = (byte[])o.File.Clone();
        var fields = o.Pages.SelectMany(x => x.Groups).SelectMany(g => g.Fields).ToDictionary(f => f.Id);
        foreach (var (id, value) in changes)
            (fields.GetValueOrDefault(id) ?? throw new InvalidOperationException("This value is no longer there. Open the file again.")).Change(value);
        bool onlyName = o.File.AsSpan().SequenceEqual(before) && !o.Mods.Any(d => d.Changed);
        if (o.NewName != null)
            GameFileData.SetName(o.File, o.NewName);
        GameFileData.FixSum(o.File);

        Backups.Make(p);
        byte[] memory = GameFileData.ReadMemory(p.SavesFolder);
        GameFileData.Put(memory, slot, o.File);
        GameFileData.WriteMemory(p.SavesFolder, memory);
        if (o.NewName != null)
            GameFileData.NoteName(p.SavesFolder, slot, "us", o.NewName);
        foreach (var d in o.Mods.Where(d => d.Changed))
            d.Write();
        ModSaves.Follow(p.SavesFolder, slot, was, GameFileData.MarkOf(o.File));
        if (!onlyName)   // (another name helps nobody win: a clean file stays clean, an edited one edited)
            File.WriteAllText(EditedMark(p.SavesFolder, slot), "");
        return PutAutosaveAway(p);
    }

    /// <summary>
    /// With Autosave on, the game goes on from saves\save0.sav, which holds the game files as they were: it goes (the copy just made has it).
    /// </summary>
    private static bool PutAutosaveAway(Profile p)
    {
        string state = Path.Combine(p.SavesFolder, "save0.sav");
        try
        {
            if (!File.Exists(state))
                return false;
            using var s = JsonDocument.Parse(File.ReadAllText(Path.Combine(p.Folder, "settings.json")));
            if (!s.RootElement.TryGetProperty("system", out var system) || !system.TryGetProperty("autosave", out var on) || on.ValueKind != JsonValueKind.True)
                return false;
            File.Delete(state);
            return true;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException) { return false; }
    }

    // ------------------------------------------------------------------ from an emulator, and to one

    /// <summary>What the player should know before these games go in this profile, or null.</summary>
    public static string Warning(Profile p, EmulatorSaves.Result r)
    {
        bool theirs = r.Games.Any(g => g.Kind == GameFileData.Kind.ParallelWorlds), here = Hack(p) != null;
        string plays = GameData.Of(p)?.Label ?? "A Link to the Past";
        return theirs && !here ? $"These games are Parallel Worlds', and this profile plays {plays}. Cancel, choose Parallel Worlds in its game data, then import them again."
            : !theirs && here ? $"These games do not look like Parallel Worlds', which this profile plays ({plays}). In them Link would be in the wrong places."
            : r.Randomizer ? "This looks like a randomizer's save. Only what Link has comes over: the seed does not, and the places go back to the original game's."
            : null;
    }

    /// <summary>The games put in the profile's files (the slot of each). True: the autosave was put away.</summary>
    public static bool Import(Profile p, IReadOnlyList<(EmulatorSaves.Found Game, int Slot)> games)
    {
        if (games.Count == 0 || games.Any(g => g.Slot is < 1 or > 3) || games.Select(g => g.Slot).Distinct().Count() != games.Count)
            throw new InvalidOperationException("Choose a different file for each game.");
        Backups.Make(p);
        byte[] memory = GameFileData.ReadMemory(p.SavesFolder);
        foreach (var (game, slot) in games)
        {
            // what Triforge and the mods kept of the game that was there is not this one's
            Erase(p.SavesFolder, slot);
            byte[] file = (byte[])game.Bytes.Clone();
            string language = game.Kind == GameFileData.Kind.Japanese ? "ja" : LanguageOf(p) == "ja" ? "us" : LanguageOf(p), letters = null;
            if (language == "ja" && LanguageOf(p) != "ja")   // (kana: no other version has them)
            {
                (language, letters) = ("us", "Link");
                GameFileData.SetName(file, letters);
                GameFileData.FixSum(file);
            }
            GameFileData.Put(memory, slot, file);
            GameFileData.NoteName(p.SavesFolder, slot, language, letters);
        }
        GameFileData.WriteMemory(p.SavesFolder, memory);
        return PutAutosaveAway(p);
    }

    private static void Erase(string saves, int slot)
    {
        if (!Directory.Exists(saves))
            return;
        foreach (string f in Directory.GetFiles(saves, $"file{slot}.*"))
            File.Delete(f);
        string mods = Path.Combine(saves, "mods");
        if (Directory.Exists(mods))
            foreach (string f in Directory.GetDirectories(mods).Select(d => Path.Combine(d, $"file{slot}.json")).Where(File.Exists))
                File.Delete(f);
    }

    /// <summary>The profile's three game files as its ROM's own save memory (.srm); throws for a game whose own mark is not known.</summary>
    public static byte[] ForEmulator(Profile p)
    {
        if (Hack(p) is { OwnSaves: not "parallel-worlds" } other)
            throw new InvalidOperationException($"The game files of {other.Hack} cannot be made for an emulator.");
        var kind = Hack(p) != null ? GameFileData.Kind.ParallelWorlds : LanguageOf(p) is "ja" or "zh" ? GameFileData.Kind.Japanese : GameFileData.Kind.Usual;
        byte[] memory = GameFileData.ReadMemory(p.SavesFolder), made = new byte[GameFileData.MemorySize];
        int n = 0;
        for (int slot = 1; slot <= 3; slot++)
            if (GameFileData.Of(memory, slot) is { } file)
            {
                GameFileData.Put(made, slot, GameFileData.FromTriforge(file, kind));
                n++;
            }
        return n != 0 ? made : throw new InvalidOperationException("This profile has no game file yet.");
    }
}
