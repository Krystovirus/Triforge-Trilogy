using System;
using System.IO;
using System.Linq;
using System.Text;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The tests' check of what the profiles' buttons do, with no window (--TF_SELFTEST=&lt;log&gt;, on a test copy given by
/// --GAME): a ROM refused or read (--TF_ROM), new, rename, notes, duplicate, turn a mod off and on, remove it, backups (make, bring back), game files
/// exported and imported, a profile shared and imported, delete; the news, the catalogue and the mods' protections
/// (--TF_PATCH: a hack's patch, put on --TF_ROM's; SelfTestCatalog; --TF_TFMOD2: a newer version of --TF_TFMOD's mod, for the updates); the profiles' folder chosen on a cloud
/// drive (SelfTestFolder); the save editor (SelfTestSaves, alone with --TF_ONLY=saves). Each step logged OK or FAIL.
/// </summary>
internal static class SelfTest
{
    public static int Run(string logPath)
    {
        var log = new StringBuilder();
        int fails = 0;
        void Check(string what, bool ok)
        {
            log.AppendLine($"{(ok ? "OK  " : "FAIL")} {what}");
            if (!ok)
                fails++;
        }
        try
        {
            if (LaunchArgs.Get("TF_ONLY") == "saves")   // (that part alone: it needs neither a ROM nor the game)
            {
                SelfTestSaves.Run(Check, LaunchArgs.Get("TF_SAVES"));
                goto end;
            }
            int page = System.Text.Encoding.UTF8.GetByteCount(Assets.Page()), phonePage = System.Text.Encoding.UTF8.GetByteCount(Assets.Page(phone: true));
            Check($"the page is not too big for Windows' web view: {page / 1000} KB, a phone's {phonePage / 1000}", page is > 100_000 and <= Assets.MostOfPage && phonePage <= Assets.MostOfPage);
            // the game's data: a file that is not a ROM refused; the ROM given (--TF_ROM) read, its data the game's own
            bool refused = false;
            try { GameData.Add(File.ReadAllBytes(Path.Combine(GameInstall.Folder, "Triforge.deps.json")), null); }
            catch (InvalidDataException) { refused = true; }
            Check("a file that is not a ROM: refused", refused);
            string patchFile = LaunchArgs.Get("TF_PATCH");
            if (!string.IsNullOrEmpty(patchFile) && GameData.All().Count == 0)
                Check("a patch with no USA ROM yet: " + Refused(File.ReadAllBytes(patchFile)), Refused(File.ReadAllBytes(patchFile))?.Contains("USA ROM first") == true);
            string romFile = LaunchArgs.Get("TF_ROM");
            if (!string.IsNullOrEmpty(romFile))
            {
                double seen = -1;
                var e = GameData.Add(File.ReadAllBytes(romFile), (f, what) => seen = f);
                Check($"the ROM read: {e.Label}", e.Label == "USA" && seen == 1);
                string ownDat = Path.Combine(GameInstall.Folder, "Assets", "zelda3_assets.dat");
                if (File.Exists(ownDat))
                    Check("its data: the game's own zelda3_assets.dat, byte for byte", File.ReadAllBytes(e.DataPath).AsSpan().SequenceEqual(File.ReadAllBytes(ownDat)));
                Check("the ROM listed", GameData.Find(e.Sha1) != null);
                Check("its letters as fonts, for the launcher's own (GameLetters)", GameLetters.Read() != null);
                Check("the USA data: its tables beside it (its name screen's bank)", File.Exists(Path.Combine(e.Folder, Triforge.RomData.GameDataBuilder.TablesFileName)));
            }
            if (GameData.Find(Triforge.RomData.RomVersions.UsaSha1) is { Edited: false } u && File.Exists(u.RomPath))
                Patches(Check);
            if (!string.IsNullOrEmpty(patchFile))
                Hack(Check, File.ReadAllBytes(patchFile));
            // another version's ROM (--TF_ROM2, the France one): added beside the first, its tables beside its data
            string rom2 = LaunchArgs.Get("TF_ROM2");
            if (!string.IsNullOrEmpty(rom2))
            {
                var e2 = GameData.Add(File.ReadAllBytes(rom2), null, out bool existed2);
                Check($"a second ROM added: {e2.Label}", !existed2 || GameData.All().Count >= 2);
                Check("its tables beside its data", File.Exists(Path.Combine(e2.Folder, Triforge.RomData.GameDataBuilder.TablesFileName)));
                GameData.Add(File.ReadAllBytes(rom2), null, out bool again);
                Check("the same ROM again: seen as there", again);
                // a data made by an older Triforge (its Builder, a byte of its own): made again when it is next needed,
                // but not where nothing changed for its version (GameDataBuilder.IsCurrent)
                foreach (var e in new[] { GameData.Find(e2.Sha1), GameData.All().FirstOrDefault(x => x.Label == "USA") })
                {
                    if (e == null) continue;
                    byte[] made = File.ReadAllBytes(e.DataPath), old = (byte[])made.Clone();
                    old[^1] ^= 0x5a;
                    int now = e.Builder;
                    e.Builder = Triforge.RomData.GameDataBuilder.Version - 1;
                    e.Save();
                    File.WriteAllBytes(e.DataPath, old);
                    bool keep = Triforge.RomData.GameDataBuilder.IsCurrent(e.Builder, e.Language);
                    var got = File.ReadAllBytes(GameData.DataOf(GameData.Find(e.Sha1)));
                    Check($"{e.Label}, made by the Triforge before: {(keep ? "kept, nothing changed for it" : "made again")}",
                        got.AsSpan().SequenceEqual(keep ? old : made) && GameData.Find(e.Sha1).Builder == (keep ? e.Builder : now) && GameData.Find(e.Sha1).Shown == e.Shown);
                    File.WriteAllBytes(e.DataPath, made);
                    e.Builder = now;
                    e.Save();
                }
            }
            Check("SteamOS known by its name, a Steam Deck by its machine, another Linux not",
                GameSystem.OnSteamOS("NAME=\"SteamOS\"\nID=steamos\nID_LIKE=arch\n", "") && GameSystem.OnSteamOS("ID=\"steamos\"", "") && GameSystem.OnSteamOS("ID=bazzite", "Galileo\n")
                && !GameSystem.OnSteamOS("ID=arch\nVARIANT_ID=steamos-like\n", "20XX") && !GameSystem.OnSteamOS("", ""));
            Check("A weak device is told by its processors, its memory or its name", GameSystem.TooSmall(4, 16L << 30) && GameSystem.TooSmall(8, 4L << 30) && !GameSystem.TooSmall(6, 8L << 30)
                && GameSystem.IsHandheld("ASUSTeK COMPUTER INC. ROG Ally RC71L_RC71L") && GameSystem.IsHandheld("LENOVO 83E1") && !GameSystem.IsHandheld("Dell Inc. XPS 15 9520") && !GameSystem.IsHandheld(""));
            bool weak = GameSystem.Current.IsWeak;
            Check("The light look on a weak device until one is chosen", new LauncherSettings().StyleNow == (weak ? "light" : "classic") && new LauncherSettings { Style = "forest", StyleChosen = true }.StyleNow == "forest"
                && new LauncherSettings { StyleChosen = true }.StyleNow == "classic");
            Check("a profile at least", ProfileStore.All.Count > 0);
            var first = ProfileStore.All.FirstOrDefault(x => File.Exists(Path.Combine(x.SavesFolder, "sram.dat")) && x.Mods.Any(m => !m.Off)) ?? ProfileStore.All[0];
            Check($"first profile '{first.Name}' has its saves", File.Exists(Path.Combine(first.SavesFolder, "sram.dat")));

            var p = ProfileStore.Create(ProfileStore.FreeName("Self test"));
            ProfileStore.Reload();
            Check("new profile listed", ProfileStore.Find(p.Id) != null);
            p = ProfileStore.Find(p.Id);
            // a file opened with Triforge: only for a profile whose mods say they open it, left where the game looks
            {
                string opener = Path.Combine(p.ModsFolder, "Opener"), file = Path.Combine(Path.GetTempPath(), "tf_selftest.aplttp");
                Directory.CreateDirectory(opener);
                File.WriteAllText(Path.Combine(opener, "mod.json"), """{"id":"Opener","name":"Opener","version":"1.0.0","opens":[".aplttp",".yaml"]}""");
                File.WriteAllText(file, "a seed");
                Check("a kind of file a mod opens", OpenedFiles.Mods(p, "x.APLTTP").SequenceEqual(new[] { "Opener" }) && OpenedFiles.Mods(p, "x.png").Length == 0 && OpenedFiles.Mods(p, "x").Length == 0);
                for (int i = 0; i < 2; i++)
                    OpenedFiles.Give(OpenedFiles.Add(file, false), p);
                var given = Directory.GetFiles(Path.Combine(p.Folder, OpenedFiles.Folder)).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
                Check("given to the profile, one of the same name beside it: " + string.Join(", ", given), given.SequenceEqual(new[] { "tf_selftest (2).aplttp", "tf_selftest.aplttp" }) && File.Exists(file) && OpenedFiles.All.Length == 0);
                Directory.Delete(Path.Combine(p.Folder, OpenedFiles.Folder), true);
                Check("the first launcher keeps its files", !OpenedFiles.LeftToTheOther(new[] { file }) && OpenedFiles.All.Length == 1);
                OpenedFiles.Forget(OpenedFiles.All[0]);
                Check("a second one leaves them to it", OpenedFiles.LeftToTheOther(new[] { file }) && !OpenedFiles.LeftToTheOther(Array.Empty<string>()));
                Check("the first one finds them", OpenedFiles.Look() == 1 && OpenedFiles.All is [{ Name: "tf_selftest.aplttp" }] && OpenedFiles.Look() == 0);
                OpenedFiles.Forget(OpenedFiles.All[0]);
                File.Delete(file);
                Directory.Delete(opener, true);
            }
            Check("a new profile has no ROM: no game started", GameData.DataFor(p) == null && GameInstall.Play(p, out string noRom) == null && noRom.Contains("ROM"));
            {
                string asked = LaunchArgs.Get("play");
                LaunchArgs.Read(new[] { "--play", "Self test", "--NEWS=x" });
                Check("a profile asked for at the start, by its name or its folder's", DirectStart.Asked == "Self test" && DirectStart.Find(p.Name.ToUpperInvariant()) == p && DirectStart.Find(p.Id) == p && DirectStart.For(p).Arguments == "--play=" + p.Id);
                Check("one that cannot be played: why, and the window opens", DirectStart.Play(p.Id, out string why) == null && why.Contains("ROM") && DirectStart.Play("no such profile", out string none) == null && none.Contains("no such profile"));
                LaunchArgs.Set("play", asked);
                LaunchArgs.Set("NEWS", null);
            }
            if (GameData.All().FirstOrDefault() is { } rom)
            {
                p.Rom = rom.Sha1;
                p.Save();
                ProfileStore.Reload();
                p = ProfileStore.Find(p.Id);
                Check("its ROM chosen: kept in profile.json, its data found", p.Rom == rom.Sha1 && GameData.DataFor(p) == rom.DataPath);
                // the GD Editor's New project: an empty game (one map of the size asked, Link in its middle), the real game
                var empty = GameData.CreateProject(rom.Sha1, "Self test project", true, 40, 20);
                var world = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(empty.Folder, GameData.WorldFile)))!;
                Check("New project, empty: a copy with its project file, one 40 x 20 map, Link in its middle",
                    File.Exists(empty.DataPath) && (string)world["Kind"]! == "Empty" && (int)world["Maps"]![0]!["Width"]! == 40 && (int)world["Maps"]![0]!["Height"]! == 20
                    && (int)world["Start"]!["X"]! == 20 && (int)world["Start"]!["Y"]! == 10 && GameData.ProjectKind(empty) == "Empty");
                var real = GameData.CreateProject(rom.Sha1, "Self test real", false, 30, 30);
                Check("New project, the real game: its kind, no map of its own", GameData.ProjectKind(real) == "Game" && GameData.ProjectKind(rom) == null);
                var copyOf = GameData.CreateFrom(empty.Sha1, "Self test copy");
                Check("a copy of a project keeps its project file", GameData.ProjectKind(copyOf) == "Empty");
                // a game shared with the GD Editor (Share my game): made from the empty project changed, added back from the ROM
                {
                    byte[] dat = File.ReadAllBytes(empty.DataPath);
                    dat[^1] ^= 0x5a;   // (the last asset's last byte: the game data changed, as the editor would)
                    File.WriteAllBytes(empty.DataPath, dat);
                    string tf = Path.Combine(Path.GetTempPath(), "tf_selftest_shared" + Triforge.RomData.SharedGame.Extension);
                    var info = new Triforge.RomData.SharedGame.Info { Name = "Self test shared", Kind = "Empty", Rom = rom.Sha1, RomLabel = rom.Label, Language = rom.Language };
                    Triforge.RomData.SharedGame.Make(tf, info, empty.DataPath, GameData.DataOf(rom), null, null, empty.Folder, new[] { GameData.WorldFile });
                    var added = GameData.AddShared(tf);
                    Check("a shared game added: rebuilt from the ROM, the author's data byte for byte, its project file",
                        File.ReadAllBytes(added.DataPath).AsSpan().SequenceEqual(dat) && GameData.ProjectKind(added) == "Empty" && added.Shown == "Self test shared" && added.Edited && added.Base == rom.Sha1);
                    var bad = new Triforge.RomData.SharedGame.Info { Name = "No ROM", Rom = new string('0', 40), RomLabel = "Japan 1.0" };
                    Triforge.RomData.SharedGame.Make(tf, bad, empty.DataPath, GameData.DataOf(rom), null, null, empty.Folder, Array.Empty<string>());
                    string said = null;
                    try { GameData.AddShared(tf); } catch (InvalidDataException ex) { said = ex.Message; }
                    Check("a shared game of a ROM not added: refused, the version named: " + said, said != null && said.Contains("Japan 1.0"));
                    File.Delete(tf);
                    GameData.Remove(added.Sha1);
                }
                var example = GameData.CreateExample(rom.Sha1, "Self test example");
                var ew = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(example.Folder, GameData.WorldFile)))!;
                Check("New project, the example: its two maps, its events, its tileset and item icon, the name given",
                    (string)ew["Name"]! == "Self test example" && ew["Maps"]!.AsArray().Count == 2 && File.Exists(Path.Combine(example.Folder, "zelda3_events.json"))
                    && File.Exists(Path.Combine(example.Folder, "zelda3_tilesets", "1.png")) && File.Exists(Path.Combine(example.Folder, "zelda3_database", "items", "own_1.png")) && GameData.ProjectKind(example) == "Empty");
                GameData.Remove(example.Sha1);
                foreach (var x in new[] { empty, real, copyOf }) GameData.Remove(x.Sha1);
                Check("the projects removed", GameData.Find(empty.Sha1) == null && GameData.Find(real.Sha1) == null);
            }
            // a new profile's game options, through the game: the defaults (60 pictures a second), then one changed
            var opts = GameOptions.Read(p);
            var fps = opts["tabs"]!.AsArray().First(t => (string)t!["tab"] == "VIDEO")!["settings"]!.AsArray().First(x => (string)x!["key"] == "FpsLimit")!;
            Check($"new profile's FPS limit: {fps["choices"]![(int)fps["current"]!]} (60 expected)", (string)fps["choices"]![(int)fps["current"]!] == "60");
            // the screen's sizes: all of them, and one chosen by its name kept
            System.Text.Json.Nodes.JsonNode Sizes(System.Text.Json.Nodes.JsonNode o) => o["tabs"]!.AsArray().First(t => (string)t!["tab"] == "VIDEO")!["settings"]!.AsArray().First(x => (string)x!["key"] == "WindowSize")!;
            var sizes = Sizes(opts)["choices"]!.AsArray().Select(c => (string)c!).ToList();
            Check($"the screen's sizes offered ({sizes.Count}: {string.Join(" ", sizes.TakeLast(3))})", sizes.Count > (OperatingSystem.IsWindows() ? 3 : 1));
            opts = GameOptions.Write(p, new[] { "VIDEO/WindowSize=" + sizes[^2] });
            Check($"a size chosen is kept: {sizes[^2]}", (string)Sizes(opts)["choices"]![(int)Sizes(opts)["current"]!]! == sizes[^2]);
            GameOptions.Write(p, new[] { "VIDEO/WindowSize=Auto" });
            opts = GameOptions.Write(p, new[] { "AUDIO/Volume=5" });
            var vol = opts["tabs"]!.AsArray().First(t => (string)t!["tab"] == "AUDIO")!["settings"]!.AsArray().First(x => (string)x!["key"] == "Volume")!;
            Check("an option stored in the profile's settings.json", (int)vol["current"]! == 5 && File.Exists(Path.Combine(p.Folder, "settings.json")));
            p.Name = "Self test renamed";
            p.Notes = "line one\nline two";
            p.Save();
            ProfileStore.Reload();
            p = ProfileStore.Find(p.Id);
            Check("renamed and notes kept", p.Name == "Self test renamed" && p.Notes == "line one\nline two");

            // a mod and game files from the first profile
            var mod = first.Mods.FirstOrDefault(m => !m.Off);
            Check("first profile has a mod", mod != null);
            ProfileStore.CopyFolder(mod.Folder, Path.Combine(p.ModsFolder, Path.GetFileName(mod.Folder)));
            ProfileStore.CopyFolder(first.SavesFolder, p.SavesFolder);
            var m = p.Mods.Single();
            p.SetOn(m, false);
            Check("mod turned off (in Mods.off)", p.Mods.Single().Off && Directory.Exists(Path.Combine(p.OffFolder, Path.GetFileName(mod.Folder))));
            p.SetOn(p.Mods.Single(), true);
            Check("mod turned on again", !p.Mods.Single().Off);

            var files = p.Files.Count(f => f != null);
            Check("game files read", files > 0);
            var copy = Backups.Make(p);
            Check("backup made", copy != null && File.Exists(copy.Path));
            File.Delete(Path.Combine(p.SavesFolder, "sram.dat"));
            Check("game files gone", p.Files.All(f => f == null));
            using (var fs = File.OpenRead(copy.Path))
                Backups.Restore(p, fs);
            Check("backup brought back", p.Files.Count(f => f != null) == files);
            Check("a copy of the files there was made first", Backups.Of(p).Count == 2);

            string zip = Path.Combine(Path.GetTempPath(), "tf_selftest_saves.zip");
            using (var fs = File.Create(zip))
                Backups.Write(p, fs);
            using (var fs = File.OpenRead(zip))
                Backups.Restore(p, fs);
            Check("game files exported and imported", p.Files.Count(f => f != null) == files);
            File.Delete(zip);

            var dup = ProfileStore.Duplicate(p);
            ProfileStore.Reload();
            Check("duplicated with its mod, files and notes", dup.Mods.Count == 1 && dup.Files.Count(f => f != null) == files && dup.Notes == p.Notes && !Directory.Exists(Path.Combine(dup.Folder, "backups")));

            p.Skip("some.mod", "2.0.0");
            p.Without = new() { ["some.mod"] = "1.0.0" };
            p.Save();
            Check("what was answered before playing is kept", Profile.Load(p.Folder) is { } readAgain && readAgain.SkippedAt("some.mod") == "2.0.0" && readAgain.Without?.Count == 1);
            string shared = Path.Combine(Path.GetTempPath(), "tf_selftest_profile.zip");
            using (var fs = File.Create(shared))
                ProfileStore.Export(p, fs);
            Profile imported;
            using (var fs = File.OpenRead(shared))
                imported = ProfileStore.Import(fs);
            ProfileStore.Reload();
            Check("shared profile imported: its mod, no game file", imported.Mods.Count == 1 && imported.Files.All(f => f == null) && imported.Name != p.Name);
            Check("not what the other player answered before playing", imported.Skipped == null && imported.Without == null);
            (p.Skipped, p.Without) = (null, null);
            p.Save();
            File.Delete(shared);

            p.Remove(p.Mods.Single());
            Check("mod removed (put away)", p.Mods.Count == 0);

            // a .tfmod (--TF_TFMOD): into the library, into the profile through the game, off, on, removed
            if (LaunchArgs.Get("TF_TFMOD") is { Length: > 0 } tfmod)
            {
                var (added, _) = Library.Add(tfmod);
                Check($"library: {added.Name} {added.Version} added", Library.Find(added.Id) != null);
                string problem = Library.InstallInto(p, added);
                var inst = p.Mods.FirstOrDefault(x => x.Id == added.Id);
                Check($"installed by the game ({problem ?? "no problem"})", problem == null && inst != null && inst.Version == added.Version);
                p.SetOn(inst, false);
                Check("turned off: folder and .tfmod in Mods.off", p.Mods.Single(x => x.Id == added.Id).Off && !p.PackagesOf(added.Id).Any()
                      && p.PackagesOf(added.Id, p.OffFolder).Any());
                Check("installing again turns it on", Library.InstallInto(p, added) == null && !p.Mods.Single(x => x.Id == added.Id).Off);
                p.Remove(p.Mods.Single(x => x.Id == added.Id));
                Check("removed: no folder, no .tfmod left", !p.Mods.Any(x => x.Id == added.Id) && !p.PackagesOf(added.Id).Any());
                Library.Remove(added.Id);
                Check("library: removed", Library.Find(added.Id) == null);
            }

            // the news, the catalogue (read from a file, its packages served by this program), what protects the player
            SelfTestCatalog.Run(Check, p, LaunchArgs.Get("TF_TFMOD"), LaunchArgs.Get("TF_TFMOD2"));

            foreach (var x in new[] { p, dup, imported })
                ProfileStore.Delete(x);
            ProfileStore.Reload();
            Check("profiles deleted (put away)", ProfileStore.Find(p.Id) == null && ProfileStore.Find(dup.Id) == null && ProfileStore.Find(imported.Id) == null);
            Check("the deleted things kept", Directory.GetDirectories(Path.Combine(ProfileStore.LauncherFolder, "deleted")).Length >= 4);
            SelfTestSend.Run(Check, Path.Combine(ProfileStore.LauncherFolder, "sent"));
            SelfTestFolder.Run(Check);
            SelfTestLanguage.Run(Check);
            SelfTestSaves.Run(Check, LaunchArgs.Get("TF_SAVES"));
        }
        catch (Exception ex)
        {
            log.AppendLine("FAIL exception: " + ex);
            fails++;
        }
    end:
        log.AppendLine(fails == 0 ? "ALL OK" : $"{fails} FAILED");
        File.WriteAllText(logPath, log.ToString());
        return fails == 0 ? 0 : 1;
    }

    // What a file is refused for, null: it is not.
    private static string Refused(byte[] file)
    {
        try { GameData.Recognise(file); return null; }
        catch (InvalidDataException ex) { return ex.Message; }
    }

    private const string kPatchRar = "UmFyIRoHAM+QcwAADQAAAAAAAABcG3QAgDMAKwAAACsAAAACKJa/tCEAAFodMBMAIAAAAGZyXEJsdWVfY2xvdGhlcy5pcHNQQVRDSA3TCAAeQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBARU9GxD17AEAHAA==",
        kPatch7z = "N3q8ryccAARTYWofhQAAAAAAAAAhAAAAAAAAAG2OHQjgACoAFV0AKBBGzYyBD6a2Tk+GJVqcb3GHMzEAAAAAgTMHrg/P2W+8D+vqnL82Pf6M+wX0lKgCkrnuMANg+DfZy8xNAtPSaL8HzLFNMKpbr2bCnhEa1kyguHHPxbH6S7Xx4BSG+tF7MKX+8mBVWI3G5q7EXE4zmhPIT79bDE1f8KM/iAAAFwYdAQloAAcLAQABIwMBAQVdABAAAAyAhgoBDOnx8QAA";

    // Patches Triforge does not know, put on the USA's ROM: each a game data of its own (GameData.Patches).
    private static void Patches(Action<string, bool> check)
    {
        static byte[] Ips(int at, int n, byte v) => [.. "PATCH"u8, (byte)(at >> 16), (byte)(at >> 8), (byte)at, 0, (byte)n, .. Enumerable.Repeat(v, n), .. "EOF"u8];
        static byte[] Zip(params (string Name, byte[] Data)[] files)
        {
            var m = new MemoryStream();
            using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true))
                foreach (var (name, data) in files)
                    using (var s = z.CreateEntry(name).Open())
                        s.Write(data);
            return m.ToArray();
        }
        static string Refused(Action what) { try { what(); return null; } catch (InvalidDataException ex) { return ex.Message; } }
        var usa = GameData.Find(Triforge.RomData.RomVersions.UsaSha1);
        byte[] before = File.ReadAllBytes(usa.DataPath), clothes = Ips(0xdd308, 30, 0x40), more = Ips(0xdd326, 30, 0x20);   // (Link's colors)
        var e = GameData.Add(clothes, null, out _, @"C:\Somewhere\Blue_clothes.ips");
        check($"a patch: {e.Shown}, {e.Label}: {string.Join(", ", e.Patch.Changed)}", e.Shown == "A Link to the Past + Blue clothes" && e.Label == "USA + Blue clothes" && e.Patch.Changed.SequenceEqual(["Colors"])
            && e.Patch.NotRead.Length == 0 && e.Patch.Program == 0 && e.Hack == null && e.OwnSaves == null);
        check("its data is not the USA's, which stays as it was", !File.ReadAllBytes(e.DataPath).AsSpan().SequenceEqual(before) && File.ReadAllBytes(usa.DataPath).AsSpan().SequenceEqual(before));
        var same = GameData.Add(File.ReadAllBytes(e.RomPath), null, out bool existed, "Already patched.sfc");
        check("the ROM already patched: the same game", existed && same.Sha1 == e.Sha1);
        byte[] zip = Zip(("a/First.ips", clothes), ("b/Second.ips", more), ("readme.txt", more));
        string[] asked = null;
        try { GameData.Recognise(zip, "both.zip"); } catch (GameData.SeveralPatchesException ex) { asked = ex.Names; }
        check("a .zip with two: which one is asked", asked != null && asked.SequenceEqual(["First", "Second"]) && GameData.Recognise(zip, "both.zip", "First").Name == e.Shown);
        check("a .zip with one: named after it", GameData.Recognise(Zip(("Red clothes.ips", Ips(0xdd308, 30, 0x11))), "x.zip").Name == "A Link to the Past + Red clothes");
        // (the same patch, "fr/Blue_clothes.ips", as other programs pack it)
        foreach (var (kind, text) in new[] { ("rar", kPatchRar), ("7z", kPatch7z) })
        {
            byte[] packed = Convert.FromBase64String(text);
            check($"a .{kind}: the same game", GameData.Recognise(packed, "x." + kind).Name == e.Shown);
            check($"a .{kind} cut short: " + Refused(() => GameData.Recognise(packed[..70])), Refused(() => GameData.Recognise(packed[..70]))?.Contains("damaged") == true);
        }
        check("a music pack: " + Refused(() => GameData.Recognise(Zip(("x.ips", clothes), ("x-1.pcm", more)))), Refused(() => GameData.Recognise(Zip(("x.ips", clothes), ("x-1.pcm", more))))?.Contains("music pack") == true);
        // (the overworld's maps somewhere else, as another version's patch leaves them)
        string broken = Refused(() => GameData.Add(Ips(0x1794d, 240, 0x55), null, out _, "Other version.ips"));
        check("a patch most of which cannot be read: " + broken, broken?.Contains("another version") == true);
        // (a .bps that copies the whole ROM, and says it is Europe's: the versions are all as long)
        static byte[] Number(long n) { var b = new System.Collections.Generic.List<byte>(); for (; ; n = (n >> 7) - 1) { b.Add((byte)(n & 0x7f | (n >> 7 == 0 ? 0x80 : 0))); if (n >> 7 == 0) return [.. b]; } }
        byte[] europe = [.. "BPS1"u8, .. Number(0x100000), .. Number(0x100000), .. Number(0), .. Number(0xfffffL << 2), 0x12, 0x5e, 0xd5, 0x04, .. new byte[8]];
        if (!GameData.All().Any(x => x.Label.StartsWith("Europe")))
            check("a .bps for the Europe version, which the player does not have: " + Refused(() => GameData.Recognise(europe, "pal.bps")), Refused(() => GameData.Recognise(europe, "pal.bps"))?.Contains("made for the Europe version") == true);
        // made again when Triforge makes it another way, with its name
        GameData.Rename(e.Sha1, "Mine");
        e = GameData.Find(e.Sha1);
        byte[] data = File.ReadAllBytes(e.DataPath);
        e.Builder = 0;
        e.Save();
        File.WriteAllBytes(e.DataPath, [1]);
        check("made again from the two ROMs kept, its name too", File.ReadAllBytes(GameData.DataOf(e)).AsSpan().SequenceEqual(data) && GameData.Find(e.Sha1) is { Shown: "Mine", Patch.Names: ["Blue clothes"] });
        check("the game without its patch: the USA's", GameData.WithoutPatch(e).Sha1 == usa.Sha1);
        PatchList(check, usa, e, clothes, more, Ips, before);
    }

    // A profile's list of patches: several together, each one on or off, the higher one's kept; what cannot be together; the list copied with
    // the profile, its game made again.
    private static void PatchList(Action<string, bool> check, GameData.Entry usa, GameData.Entry single, byte[] clothes, byte[] more, Func<int, int, byte, byte[]> ips, byte[] original)
    {
        static string Refused(Action what) { try { what(); return null; } catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException) { return ex.Message; } }
        var p = ProfileStore.Create(ProfileStore.FreeName("Self test patches"));
        GameData.Choose(p, usa);
        int games = GameData.All().Count;
        byte[] Data() => File.ReadAllBytes(GameData.DataFor(p));
        string List() => string.Join(", ", (p.Patches ?? new()).Select(i => (i.On ? "" : "off ") + i.Name));
        GameData.PatchItem Add(byte[] patch, string name) => GameData.AddPatch(p, patch, name, null, out _, out _);

        var blue = Add(clothes, "Blue_clothes.ips");
        check($"a profile's patch: {List()}", p.Patches is [{ On: true, Name: "Blue clothes", Label: "USA" }] && GameData.Of(p) is { Own: true } && p.RomBefore == usa.Sha1 && Data().AsSpan().SequenceEqual(File.ReadAllBytes(single.DataPath)));
        check("its game is not among the player's own", GameData.All().Count == games && File.ReadAllBytes(usa.DataPath).AsSpan().SequenceEqual(original));
        byte[] first = Data();
        var second = Add(more, "more.ips");
        byte[] both = Data();
        int Differ(byte[] a, byte[] b) => a.Length != b.Length ? -1 : a.Zip(b).Count(x => x.First != x.Second);
        check($"two of them together: {List()}", List() == "more, Blue clothes" && Differ(both, original) == Differ(first, original) + Differ(both, first) && Differ(both, first) > 0);
        GameData.AddPatch(p, more, "again.ips", null, out _, out bool there);
        check("the same one given again: nothing more", there && List() == "more, Blue clothes");
        GameData.Turn(p, blue.Id, false);
        check($"one turned off: {List()}", List() == "more, off Blue clothes" && Differ(Data(), original) == Differ(both, first));
        GameData.Turn(p, second.Id, false);
        check("both off: the game as it was", p.Rom == usa.Sha1 && p.RomBefore == null && p.Patches.Count == 2);
        GameData.Turn(p, blue.Id, true);
        GameData.Turn(p, second.Id, true);
        check("both on again: the same game", Data().AsSpan().SequenceEqual(both));

        var red = Add(ips(0xdd308, 30, 0x11), "Red clothes.ips");
        byte[] redFirst = Data();
        check("the same colors twice: the higher one's, and it is told", GameData.Of(p).Patch.Hidden.Any(h => h.Of == blue.Id && h.By == red.Id && h.What == "Colors") && Differ(redFirst, both) > 0);
        GameData.MovePatch(p, red.Id, 1);
        GameData.MovePatch(p, red.Id, 1);
        check($"moved under the other: {List()}", List() == "more, Blue clothes, Red clothes" && Data().AsSpan().SequenceEqual(both) && GameData.Of(p).Patch.Hidden.Any(h => h.Of == red.Id));

        // two that change where the same doors of the world lead
        var one = Add(ips(kDoors, 2, 0x10), "One world.ips");
        GameData.PatchClashException clash = null;
        try { Add(ips(kDoors, 2, 0x20), "Another world.ips"); } catch (GameData.PatchClashException ex) { clash = ex; }
        var other = p.Patches.Find(i => i.Name == "Another world");
        check($"two that change the same places: not together ({List()})", clash is { Places: true, With: [{ Name: "One world" }] } && other is { On: false } && one.On);
        GameData.Turn(p, other.Id, true, alone: true);
        check($"the other one turned off in its place: {List()}", p.Patches.Find(i => i.Id == one.Id) is { On: false } && p.Patches.Find(i => i.Id == other.Id) is { On: true } && blue != null && p.Patches.Find(i => i.Id == blue.Id).On);

        clash = null;
        try { GameData.Turn(p, one.Id, true); } catch (GameData.PatchClashException ex) { clash = ex; }
        GameData.Turn(p, one.Id, true, alone: true);
        check($"the same for the one under it: {List()}", clash is { Patch.Name: "One world", With: [{ Name: "Another world" }] } && p.Patches.Find(i => i.Id == one.Id).On && !p.Patches.Find(i => i.Id == other.Id).On);
        GameData.Turn(p, other.Id, true, alone: true);
        var third = Add(ips(kDoors + 40, 2, 0x20), "Third world.ips");   // (above them, on other places)
        clash = null;
        try { GameData.Turn(p, one.Id, true); } catch (GameData.PatchClashException ex) { clash = ex; }
        check("with three: the one it really clashes with", clash is { With: [{ Name: "Another world" }] });
        GameData.RemovePatch(p, third.Id);

        string made = GameData.Of(p).Folder;
        byte[] now = Data();
        Directory.Delete(made, true);
        check("its game taken away: made again", GameData.Of(p) != null && Data().AsSpan().SequenceEqual(now));
        var copy = ProfileStore.Duplicate(p);
        foreach (var i in copy.Patches.Where(i => i.Id != blue.Id && i.On).ToArray())
            GameData.Turn(copy, i.Id, false);
        check("a copy of the profile has its own list", File.ReadAllBytes(GameData.DataFor(copy)).AsSpan().SequenceEqual(first) && Data().AsSpan().SequenceEqual(now));
        ProfileStore.Delete(copy);
        var file = new MemoryStream();
        ProfileStore.Export(p, file);
        file.Position = 0;
        Directory.Delete(GameData.Of(p).Folder, true);   // (as on the computer it is given to)
        var given = ProfileStore.Import(file);
        ProfileStore.Reload();
        given = ProfileStore.Find(given.Id);
        check($"the profile shared: its patches with it ({string.Join(", ", given.Patches.Select(i => i.Name))})", given.Patches.Count == p.Patches.Count && File.ReadAllBytes(GameData.DataFor(given)).AsSpan().SequenceEqual(now));
        ProfileStore.Delete(given);
        ProfileStore.Reload();
        p = ProfileStore.Find(p.Id);
        GameData.TakeUnusedAway();
        check("the games of the profiles deleted are gone, its own stays", Data().AsSpan().SequenceEqual(now) && GameData.OwnCount == 1);

        GameData.RenamePatch(p, blue.Id, " My blue ");
        GameData.RemovePatch(p, other.Id);
        check($"renamed, removed: {List()}", List().Contains("My blue") && !List().Contains("Another"));
        foreach (var i in p.Patches.ToArray())
            GameData.RemovePatch(p, i.Id);
        check("all removed: the original game", p.Patches == null && p.Rom == usa.Sha1 && !Directory.EnumerateFiles(Path.Combine(p.Folder, "patches")).Any());

        GameData.Choose(p, single);
        check($"a patched game data chosen: its patch in the list ({List()})", p.Patches is [{ On: true, Name: "Blue clothes" }] && p.RomBefore == usa.Sha1 && Data().AsSpan().SequenceEqual(first));
        // an .ips goes on the version the profile plays, when it can be read there
        if (GameData.All().FirstOrDefault(x => x is { Edited: false, Patch: null, Hack: null } && x.Sha1 != usa.Sha1) is { } version)
        {
            GameData.Choose(p, version);
            check($"another version chosen, {version.Label}: {List()}, {GameData.Of(p).Label}", GameData.Of(p).Patch?.On == version.Label && p.RomBefore == version.Sha1 && GameData.Of(p).Language == version.Language);
            GameData.Turn(p, p.Patches[0].Id, false);
            check("off: that version", p.Rom == version.Sha1);
        }
        var project = GameData.CreateFrom(single.Sha1, "Self test patched project");
        GameData.Choose(p, project);
        string why = Refused(() => Add(more, "more.ips"));
        check($"changed with the editor: no patch on it: {why}", why?.Contains("GD Editor") == true && p.Rom == project.Sha1);
        ProfileStore.Delete(p);
        foreach (var x in new[] { project, single }) GameData.Remove(x.Sha1);
    }

    // The USA ROM's file: where the first door of the world leads (kOverworld_Entrance_Id).
    private const int kDoors = 0xdbb73;

    // A hack given as its patch (alone or in its .zip): made from the USA ROM added, its saves apart from the game's.
    private static void Hack(Action<string, bool> check, byte[] patch)
    {
        var usa = GameData.Find(Triforge.RomData.RomVersions.UsaSha1);
        byte[] before = File.ReadAllBytes(usa.DataPath);
        var (name, label, _) = GameData.Recognise(patch);
        var e = GameData.Add(patch, null);
        check($"a patch added: {name}, {label}", e.Shown == name && e.Hack != null && e.Label == label && File.Exists(e.DataPath) && File.Exists(Path.Combine(e.Folder, Triforge.RomData.GameDataBuilder.TablesFileName)));
        check("the USA's data as it was", File.ReadAllBytes(usa.DataPath).AsSpan().SequenceEqual(before));
        byte[] made = File.ReadAllBytes(e.RomPath), data = File.ReadAllBytes(e.DataPath);
        var same = GameData.Add(made, null, out bool existed);
        check("the ROM already patched: the same game", existed && same.Sha1 == e.Sha1 && File.ReadAllBytes(same.DataPath).AsSpan().SequenceEqual(data));
        check("not among the versions of the game", !GameData.Playable.Contains(label) && GameData.Hacks.Contains(label));
        byte[] otherPatch = [.. "PATCH"u8, 0, 0x80, 0, 0, 1, 33, .. "EOF"u8];
        string Why(byte[] file) { try { GameData.Add(file, null); return null; } catch (InvalidDataException ex) { return ex.Message; } }
        check("a patch of the program alone: " + Why(otherPatch), Why(otherPatch)?.Contains("only changes the game's program") == true);
        check("a patch cut short: " + Refused(otherPatch[..9]), Refused(otherPatch[..9])?.Contains("damaged") == true);
        byte[] broken = (byte[])made.Clone();
        broken[0x1234] ^= 1;
        check("a changed ROM of that hack: " + Refused(broken[..0x90000]), Refused(broken[..0x90000])?.Contains("not one Triforge knows") == true);
        byte[] Zip(string entry)
        {
            var m = new MemoryStream();
            using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true))
            using (var s = z.CreateEntry(entry).Open())
                s.Write(otherPatch);
            return m.ToArray();
        }
        check("a .zip with no patch: " + Refused(Zip("readme.txt")), Refused(Zip("readme.txt"))?.Contains("no patch") == true);
        check("a .zip with another patch", Refused(Zip("x.IPS")) == null);
        byte[] otherUps = [.. "UPS1"u8, 1, 0x80, 1, 0x80, 0, 5, 0, .. new byte[12]];
        check("a UPS patch for another file: " + Refused(otherUps), Refused(otherUps)?.Contains("another version") == true);
        check("a .zip cut short: " + Refused(Zip("x.ips")[..40]), Refused(Zip("x.ips")[..40])?.Contains("damaged") == true);

        // one profile playing both: each its own game files
        var p = ProfileStore.Create(ProfileStore.FreeName("Self test hack"));
        p.Rom = usa.Sha1;
        string game = p.SavesFolder;
        p.Rom = e.Sha1;
        string hack = p.SavesFolder;
        check($"its saves apart from the game's: {Path.GetRelativePath(p.Folder, hack)}", game == p.AllSavesFolder && hack != game && hack.StartsWith(game, StringComparison.Ordinal));
        Directory.CreateDirectory(hack);
        File.WriteAllText(Path.Combine(hack, "sram.dat"), "hack");
        var copy = Backups.Make(p);
        File.Delete(Path.Combine(hack, "sram.dat"));
        using (var from = File.OpenRead(copy.Path))
            Backups.Restore(p, from);
        check("a copy holds the hack's game files", File.ReadAllText(Path.Combine(hack, "sram.dat")) == "hack" && !File.Exists(Path.Combine(game, "sram.dat")));
        // a file with one game's only: the other's stay; a whole saves folder in a .zip is not one, and nothing is lost
        string Bring(string entry, string text)
        {
            var m = new MemoryStream();
            using (var z = new System.IO.Compression.ZipArchive(m, System.IO.Compression.ZipArchiveMode.Create, true))
            using (var w = new StreamWriter(z.CreateEntry(entry).Open()))
                w.Write(text);
            m.Position = 0;
            try { Backups.Restore(p, m); }
            catch (InvalidDataException) { return "refused"; }
            string Now(string folder) => File.Exists(Path.Combine(folder, "sram.dat")) ? File.ReadAllText(Path.Combine(folder, "sram.dat")) : "none";
            return $"{Now(game)}, {Now(hack)}";
        }
        string told = Bring("sram.dat", "game");
        check("the game's files brought back: the hack's stay: " + told, told == "game, hack");
        told = Bring(e.Hack.OwnSaves + "/sram.dat", "hack 2");
        check("the hack's brought back: the game's stay: " + told, told == "game, hack 2");
        told = Bring("saves/sram.dat", "lost");
        check("a whole folder in a .zip: refused, nothing lost", told == "refused" && File.ReadAllText(Path.Combine(game, "sram.dat")) == "game" && File.ReadAllText(Path.Combine(hack, "sram.dat")) == "hack 2");
        var changed = GameData.CreateFrom(e.Sha1, "Self test hack changed");
        p.Rom = changed.Sha1;
        check("changed in the editor: still the hack, its saves too", changed.Hack != null && p.SavesFolder == hack);
        GameData.Remove(changed.Sha1);
        ProfileStore.Delete(p);
        ProfileStore.Reload();
    }
}
