using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The self test's part about the save editor and the saves of emulators (SaveEditor, EmulatorSaves, ModSaves), in a profile of its own, with game
/// files made here: no game's are needed. --TF_SAVES: a folder of emulators' real ones, each said with what was found in it.
/// </summary>
internal static class SelfTestSaves
{
    public static void Run(Action<string, bool> check, string realOnes)
    {
        var p = ProfileStore.Create("Save editor test");
        string hack = Path.Combine(GameData.RomsFolder, "self-test-pw");
        try
        {
            Emulators(check);
            InProfile(check, p);
            Edited(check, p);
            Mods(check, p);
            Page(check, p);
            // Parallel Worlds, by a stand-in for its data
            Directory.CreateDirectory(hack);
            File.WriteAllText(Path.Combine(hack, "rom.json"), """{"sha1":"self-test-pw","label":"Parallel Worlds 1.23","language":"pw","edited":true}""");
            File.WriteAllText(Path.Combine(hack, "zelda3_assets.dat"), "");
            p.Rom = "self-test-pw";
            Hack(check, p);
            if (!string.IsNullOrEmpty(realOnes))
                foreach (string f in Directory.GetFiles(realOnes).Order(StringComparer.Ordinal))
                    check($"{Path.GetFileName(f)}: {Found(f)}", true);
        }
        finally
        {
            ProfileStore.Delete(p);
            if (Directory.Exists(hack))
                Directory.Delete(hack, true);
        }
    }

    /// <summary>A game file as a ROM of that kind writes it.</summary>
    private static byte[] Make(GameFileData.Kind kind, string name, int hearts, int rupees)
    {
        var f = new byte[GameFileData.Size];
        GameFileData.SetName(f, name);
        GameFileData.SetWord(f, GameFileData.MarkAt, 0x55AA);
        GameFileData.SetWord(f, GameFileData.DeathsAt, 0xFFFF);
        f[0x36C] = f[0x36D] = (byte)(hearts * 8);
        GameFileData.SetWord(f, 0x360, rupees);
        GameFileData.SetWord(f, 0x362, rupees);
        return GameFileData.FromTriforge(f, kind);
    }

    private static byte[] Memory(params byte[][] files)
    {
        var m = new byte[GameFileData.MemorySize];
        for (int i = 0; i < files.Length; i++)
            if (files[i] != null)
                GameFileData.Put(m, i + 1, files[i]);
        return m;
    }

    private static string Why(Action a)
    {
        try { a(); return null; }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException) { return ex.Message; }
    }

    private static string Found(string path)
    {
        try
        {
            var r = EmulatorSaves.Read(File.ReadAllBytes(path));
            return string.Join("; ", r.Games.Select(g => $"{g.Kind} slot {g.Slot}{(g.Playing ? " being played" : "")} {GameFileData.NameOf(g.Bytes)} {g.Bytes[0x36D] / 8.0}/{g.Bytes[0x36C] / 8} hearts, {GameFileData.Word(g.Bytes, 0x360)} rupees")) + (r.Randomizer ? "; a randomizer's" : "");
        }
        catch (InvalidDataException ex) { return "refused, " + ex.Message; }
    }

    private static void Emulators(Action<string, bool> check)
    {
        byte[] one = Make(GameFileData.Kind.Usual, "Zelda", 5, 321), three = Make(GameFileData.Kind.Usual, "LINK", 20, 999);
        byte[] srm = Memory(one, null, three);
        var r = EmulatorSaves.Read(srm);
        check("an .srm: its games 1 and 3, each once, with their names", r.Games is [{ Slot: 1 } a, { Slot: 3 } b] && GameFileData.NameOf(a.Bytes) == "Zelda" && GameFileData.NameOf(b.Bytes) == "LINK" && !r.Randomizer);
        var damaged = (byte[])srm.Clone();
        damaged[0x20]++;
        check("the first copy damaged: the second one is read, at its place", EmulatorSaves.Read(damaged).Games is [{ } x, { } y] && new[] { x.Slot, y.Slot }.Order().SequenceEqual(new[] { 1, 3 }));
        var state = new byte[300_001];
        srm.CopyTo(state, 12_345);
        check("inside a save state, at any place", EmulatorSaves.Read(state).Games.Count == 2);

        var zip = new MemoryStream();
        using (var z = new ZipArchive(zip, ZipArchiveMode.Create, true))
        using (var s = z.CreateEntry("my saves/game.srm").Open())
            s.Write(srm);
        check("in a .zip", EmulatorSaves.Read(zip.ToArray()).Games.Count == 2);
        var gz = new MemoryStream();
        using (var g = new GZipStream(gz, CompressionLevel.Optimal, true))
            g.Write(srm);
        check("in a .gz", EmulatorSaves.Read(gz.ToArray()).Games.Count == 2);
        byte[] Z(byte[] data) { var m = new MemoryStream(); using (var s = new ZLibStream(m, CompressionLevel.Optimal, true)) s.Write(data); return m.ToArray(); }
        byte[] piece = Z(srm);
        check("in RetroArch's own packing", EmulatorSaves.Read("#RZIPv"u8.ToArray().Append((byte)1).Append((byte)'#').Concat(BitConverter.GetBytes(0x20000)).Concat(BitConverter.GetBytes((long)srm.Length)).Concat(BitConverter.GetBytes(piece.Length)).Concat(piece).ToArray()).Games.Count == 2);
        check("packed inside a state", EmulatorSaves.Read(Encoding.ASCII.GetBytes("MSS and more").Concat(Z(state)).ToArray()).Games.Count == 2);

        r = EmulatorSaves.Read(Memory(Make(GameFileData.Kind.ParallelWorlds, "Zelda", 3, 5)));
        check("Parallel Worlds' own mark: known, and made Triforge's", r.Games is [{ Kind: GameFileData.Kind.ParallelWorlds } w] && GameFileData.Word(w.Bytes, GameFileData.MarkAt) == 0x55AA && GameFileData.SumIsRight(w.Bytes));
        r = EmulatorSaves.Read(Memory(Make(GameFileData.Kind.Japanese, "AB", 3, 5)));
        check("the Japanese game's: its mark and deaths at their places", r.Games is [{ Kind: GameFileData.Kind.Japanese } j] && GameFileData.Word(j.Bytes, GameFileData.DeathsAt) == 0xFFFF && GameFileData.Word(j.Bytes, GameFileData.MarkAt) == 0x55AA);
        check("a ROM: said to be one", Why(() => EmulatorSaves.Read(new byte[0x100000]))?.StartsWith("This is a ROM") == true);
        var junk = new byte[200_000];
        new Random(5).NextBytes(junk);
        check("any other file: refused", Why(() => EmulatorSaves.Read(junk))?.StartsWith("No saved game") == true && Why(() => EmulatorSaves.Read(Array.Empty<byte>())) != null
            && Why(() => EmulatorSaves.Read("PK\u0003\u0004 not a zip at all"u8.ToArray())) != null);
    }

    private static void InProfile(Action<string, bool> check, Profile p)
    {
        var games = EmulatorSaves.Read(Memory(Make(GameFileData.Kind.Usual, "Zelda", 5, 321), null, Make(GameFileData.Kind.Usual, "LINK", 20, 999))).Games;
        int copies = Backups.Of(p).Count;
        string old = Path.Combine(p.SavesFolder, "mods", "tf.someone", "file2.json");
        Directory.CreateDirectory(Path.GetDirectoryName(old));
        File.WriteAllText(old, "{}");
        SaveEditor.Import(p, new[] { (games[1], 2) });
        var files = SaveFile.Read(p.SavesFolder);
        check("a game put in file 2, alone", files[0] == null && files[1]?.Name == "LINK" && files[2] == null);
        check("what a mod kept of the game before is gone", !File.Exists(old));
        check("two games in one file: refused, nothing changed", Why(() => SaveEditor.Import(p, new[] { (games[0], 1), (games[1], 1) })) != null && SaveFile.Read(p.SavesFolder)[0] == null);
        SaveEditor.Import(p, new[] { (games[0], 1) });
        check("a second one beside it; a copy made of the files before", SaveFile.Read(p.SavesFolder) is [{ Name: "Zelda" }, { Name: "LINK" }, null] && Backups.Of(p).Count >= copies);
        byte[] srm = SaveEditor.ForEmulator(p);
        check("and back for an emulator: the same two games", srm.Length == 0x2000 && EmulatorSaves.Read(srm).Games is [{ Slot: 1 }, { Slot: 2 }]);
    }

    private static IEnumerable<SaveField> Fields(SaveEditor.Opened o) => o.Pages.SelectMany(x => x.Groups).SelectMany(g => g.Fields);

    // Another value it may have.
    private static string Another(SaveField f) => f.Type switch
    {
        "switch" => f.Get() == "1" ? "0" : "1",
        "choice" => f.Choices.Select(c => c.Value).LastOrDefault(v => v != f.Get()),
        "number" => (f.Get() == f.Max.ToString() ? f.Min : f.Max).ToString(),
        "text" => f.Id == "name" ? "Ganon" : "other",
        _ => f.Choices[^1].Value,
    };

    // Every field changed alone: it reads back so, no other one moves (but those named), and the game file's sum is right.
    private static string Wrong(Profile p, params string[] together)
    {
        foreach (string id in Fields(SaveEditor.Open(p, 1)).Select(f => f.Id).ToArray())
        {
            var o = SaveEditor.Open(p, 1);
            var before = Fields(o).ToDictionary(f => f.Id, f => f.Get());
            string value = Another(Fields(o).First(f => f.Id == id));
            SaveEditor.Save(p, 1, o.Print, new Dictionary<string, string> { [id] = value });
            o = SaveEditor.Open(p, 1);
            var now = Fields(o).ToDictionary(f => f.Id, f => f.Get());
            if (now[id] != value)
                return $"{id} is {now[id]}, not {value}";
            if (now.Keys.FirstOrDefault(k => k != id && before.TryGetValue(k, out string was) && was != now[k] && !together.Contains(k)) is { } moved)
                return $"{id} moved {moved}";
            if (SaveFile.Read(p.SavesFolder)[0] == null)
                return $"{id}: the file is no game file any more";
            SaveEditor.Save(p, 1, o.Print, new Dictionary<string, string> { [id] = before[id] });
        }
        return null;
    }

    private static void Edited(Action<string, bool> check, Profile p)
    {
        bool Marked() => File.Exists(Path.Combine(p.SavesFolder, "file1.edited"));
        void Change(params (string Id, string Value)[] c) => SaveEditor.Save(p, 1, SaveEditor.Open(p, 1).Print, c.ToDictionary(x => x.Id, x => x.Value));
        string hearts = Fields(SaveEditor.Open(p, 1)).First(x => x.Id == "hearts").Get();
        Change(("name", "Malon"));
        check("only the name changed: not marked as edited", SaveFile.Read(p.SavesFolder)[0].Name == "Malon" && !Marked());
        Change(("name", "Zelda"), ("hearts", hearts == "3" ? "4" : "3"));
        check("the name and something else: marked", Marked());
        Change(("name", "Malon"));
        check("the name of an edited file: it stays marked", Marked());
        Change(("name", "Zelda"), ("hearts", hearts));
        string wrong = Wrong(p);
        check($"every field of the editor changed and read back: {wrong ?? "all right"}", wrong == null);
        var o = SaveEditor.Open(p, 1);
        SaveEditor.Save(p, 1, o.Print, new Dictionary<string, string> { ["name"] = "Ilia", ["hearts"] = "9", ["b355"] = "1" });
        byte[] f = SaveEditor.Open(p, 1).File;
        check("the shoes come with A's dash, new hearts come full", (f[0x379] & 4) != 0 && f[0x36D] == 72 && SaveFile.Read(p.SavesFolder)[0].Name == "Ilia");
        check("file 2 is as it was", SaveFile.Read(p.SavesFolder)[1].Name == "LINK");
        check("the file is marked as edited, for the game", File.Exists(Path.Combine(p.SavesFolder, "file1.edited")) && !File.Exists(Path.Combine(p.SavesFolder, "file2.edited")));
        check("changed meanwhile: refused", Why(() => SaveEditor.Save(p, 1, o.Print, new Dictionary<string, string> { ["hearts"] = "3" }))?.Contains("changed since") == true);
        o = SaveEditor.Open(p, 1);
        check("what cannot be: refused, nothing written", new[] { ("hearts", "21"), ("hearts", "x"), ("b355", "2"), ("b359", "9"), ("name", "  "), ("name", "é"), ("nothing", "1") }
            .All(c => Why(() => SaveEditor.Save(p, 1, o.Print, new Dictionary<string, string> { [c.Item1] = c.Item2 })) != null) && SaveEditor.Open(p, 1).Print == o.Print);
        check("an empty file: refused", Why(() => SaveEditor.Open(p, 3)) != null);

        string state = Path.Combine(p.SavesFolder, "save0.sav"), settings = Path.Combine(p.Folder, "settings.json");
        File.WriteAllText(state, "");
        File.WriteAllText(settings, """{"system":{"autosave":false}}""");
        bool off = SaveEditor.Save(p, 1, o.Print, new Dictionary<string, string> { ["b343"] = "7" });
        bool there = File.Exists(state);
        File.WriteAllText(settings, """{"system":{"autosave":true}}""");
        bool on = SaveEditor.Save(p, 1, SaveEditor.Open(p, 1).Print, new Dictionary<string, string> { ["b343"] = "8" });
        check("the autosave put away when it is on, only then", !off && there && on && !File.Exists(state));
    }

    private static void Mods(Action<string, bool> check, Profile p)
    {
        string mod = Path.Combine(p.ModsFolder, "Sample"), says = Path.Combine(mod, "Content", ModSaves.FileName), kept = Path.Combine(p.SavesFolder, "mods", "tf.sample", "file1.json");
        Directory.CreateDirectory(Path.GetDirectoryName(says));
        Directory.CreateDirectory(Path.GetDirectoryName(kept));
        File.WriteAllText(Path.Combine(mod, "mod.json"), """{"id":"tf.sample","name":"Sample","version":"1.0.0","author":"x","api":"14.0"}""");
        string mark = GameFileData.MarkOf(SaveEditor.Open(p, 1).File);
        File.WriteAllText(kept, $$"""{"$savedAs":"{{mark}}","gems":3,"class":"mage","met":["a","z"],"place":{"room":5},"steps":[1,2],"long":1.5}""");
        SavePage Page() => SaveEditor.Open(p, 1).Pages.FirstOrDefault(x => x.Mod == "tf.sample");
        check("a mod that says nothing: its values by their names", Page() is { Groups: [{ Look: "raw", Fields: [{ Label: "gems" }, { Label: "class" }, { Label: "place › room" }] }] });
        File.WriteAllText(says, """
            {
              "note": "The gems of the sample.",   // notes may be written in it
              "groups": [ { "name": "Gems", "fields": [
                { "key": "gems", "label": "Gems", "type": "number", "min": 0, "max": 50 },
                { "key": "class", "label": "Class", "type": "choice", "choices": { "knight": "Knight", "mage": "Mage" } },
                { "key": "met", "label": "Met", "type": "list", "choices": { "a": "Ann", "b": "Ben" } },
                { "key": "place", "path": [ "room" ], "label": "Room", "type": "number", "max": 9 },
                { "key": "hard", "label": "Hard", "type": "switch" },
              ] } ],
              "hide": [ "steps", "long" ],
              "game": [ { "at": "0x34D", "label": "Bug Cannon" }, { "at": "0x34E", "hide": true }, { "at": "0x355", "label": "Shoes", "choices": { "0": "None", "1": "Shoes", "2": "Skates" } },
                { "at": "0x3F0", "bit": 2, "label": "The gate is open" } ]
            }
            """);
        string edited = Path.Combine(p.SavesFolder, "file1.edited");
        File.Delete(edited);
        SaveEditor.Save(p, 1, SaveEditor.Open(p, 1).Print, new Dictionary<string, string> { ["name"] = "Malon" });
        check("only the name changed, with a mod's values beside it: not marked, and they are still this file's", !File.Exists(edited) && (string)JsonNode.Parse(File.ReadAllText(kept))["$savedAs"] == GameFileData.MarkOf(SaveEditor.Open(p, 1).File));
        SaveEditor.Save(p, 1, SaveEditor.Open(p, 1).Print, new Dictionary<string, string> { ["mod:tf.sample/gems"] = "4" });
        check("only a mod's value changed: marked", File.Exists(edited));
        SaveEditor.Save(p, 1, SaveEditor.Open(p, 1).Print, new Dictionary<string, string> { ["mod:tf.sample/gems"] = "3", ["name"] = "Zelda" });
        mark = GameFileData.MarkOf(SaveEditor.Open(p, 1).File);
        var o = SaveEditor.Open(p, 1);
        check($"its save-editor.json: its groups, nothing left over ({Page()?.Note})", Page() is { Note: "The gems of the sample.", Groups: [{ Name: "Gems", Fields.Count: 5 }, { Fields: [{ Label: "The gate is open" }] }] });
        check("the game's items it renames, hides and adds to", Fields(o).Any(f => f.Label == "Bug Cannon") && Fields(o).All(f => f.Id != "b34E") && Fields(o).First(f => f.Id == "b355").Choices?.Length == 3);
        string id = "mod:tf.sample/";
        SaveEditor.Save(p, 1, o.Print, new Dictionary<string, string> { [id + "gems"] = "50", [id + "class"] = "knight", [id + "met"] = "b", [id + "place/room"] = "9", [id + "hard"] = "1", ["hearts"] = "12" });
        var now = JsonNode.Parse(File.ReadAllText(kept));
        check("its values written as the mod wrote them: " + now.ToJsonString(), (int)now["gems"] == 50 && (string)now["class"] == "knight" && now["met"].ToJsonString() == """["z","b"]""" && (int)now["place"]["room"] == 9
            && (bool)now["hard"] && (double)now["long"] == 1.5 && now["steps"].ToJsonString() == "[1,2]");
        check("they are still those of this game file, for the game", (string)now["$savedAs"] == GameFileData.MarkOf(SaveEditor.Open(p, 1).File) && (string)now["$savedAs"] != mark);
        string wrong = Wrong(p, "b355");
        check($"every field again, the mod's too: {wrong ?? "all right"}", wrong == null);
        foreach (var (text, why) in new[] { ("{ \"groups\": [ { \"fields\": [ { \"key\": \"gems\" } ] } ] }", "no \"type\""), ("{", ""), ("[]", "{"), ("{ \"game\": [ { \"at\": \"0x3E5\", \"label\": \"x\" } ] }", "0x3E5"), ("{ \"groups\": 3 }", "groups") })
        {
            File.WriteAllText(says, text);
            check($"one badly written ({Page()?.Note}): said, its values shown all the same", Page() is { Groups: [{ Look: "raw" }] } page && page.Note.StartsWith(ModSaves.FileName) && page.Note.Contains(why));
        }
        Directory.Delete(mod, true);
        check("the mod gone: what it kept is shown", Page()?.Note?.Contains("not in this profile") == true);
    }

    // The page's requests, as the page sends them.
    private static void Page(Action<string, bool> check, Profile p)
    {
        string to = Path.Combine(p.Folder, "out.srm");
        JsonNode Ask(string what, JsonObject a) => System.Text.Json.JsonSerializer.SerializeToNode(SavesBridge.Answer(what, a, p, new Window(to), () => "the state"), State.Json);
        byte[] srm = Memory(null, Make(GameFileData.Kind.Usual, "Saria", 7, 77));
        JsonObject Piece(int at, int n, bool last) => new() { ["token"] = "t", ["name"] = "a.srm", ["data"] = Convert.ToBase64String(srm, at, n), ["last"] = last };
        check("the page: a file dropped, its first piece answers nothing", Ask("emu.drop", Piece(0, 5000, false)) == null);
        var found = Ask("emu.drop", Piece(5000, srm.Length - 5000, true));
        check("its game told", found["games"].AsArray() is [{ } g] && (string)g["name"] == "Saria" && (int)g["slot"] == 2 && (int)g["rupees"] == 77);
        check("put in file 3", (string)Ask("emu.import", new() { ["token"] = (string)found["token"], ["games"] = new JsonArray(new JsonObject { ["game"] = 0, ["slot"] = 3 }) })["state"] == "the state" && SaveFile.Read(p.SavesFolder)[2]?.Name == "Saria");
        check("twice: refused", Why(() => Ask("emu.import", new() { ["token"] = (string)found["token"] })) != null);
        var open = Ask("save.open", new() { ["slot"] = 3 });
        var saved = Ask("save.write", new() { ["slot"] = 3, ["print"] = (string)open["print"], ["changes"] = new JsonObject { ["hearts"] = "8" } });
        check("opened, changed, told again", saved["save"]["pages"][0]["groups"][0]["fields"].AsArray().Any(f => (string)f["id"] == "hearts" && (string)f["value"] == "8") && !(bool)saved["autosave"]);
        check("for an emulator: written where the player says", (string)Ask("emu.export", new()) == "out.srm" && EmulatorSaves.Read(File.ReadAllBytes(to)).Games.Count == SaveFile.Read(p.SavesFolder).Count(f => f != null));
    }

    // A window whose player always saves there.
    private sealed class Window(string to) : ILauncherWindow
    {
        public string SaveFile(string title, string name, params (string Name, string[] Patterns)[] kinds) => to;
        public string[] OpenFiles(string title, bool several, params (string Name, string[] Patterns)[] kinds) => null;
        public string OpenFolder(string title) => null;
        public void Saved(string file) { }
        public void Send(string json) { }
        public void Move(int dx, int dy) { }
        public void Grow(int dw, int dh) { }
        public void Minimize() { }
        public void Restore() { }
        public void ToggleMaximized() { }
        public void Close() { }
    }

    private static void Hack(Action<string, bool> check, Profile p)
    {
        check("Parallel Worlds has its own files", p.SavesFolder.EndsWith("parallel-worlds") && SaveFile.Read(p.SavesFolder).All(f => f == null));
        var usual = EmulatorSaves.Read(Memory(Make(GameFileData.Kind.Usual, "Zelda", 5, 321)));
        var theirs = EmulatorSaves.Read(Memory(null, Make(GameFileData.Kind.ParallelWorlds, "Zelda", 5, 321)));
        check("a game of the other one: told", SaveEditor.Warning(p, usual) != null && SaveEditor.Warning(p, theirs) == null);
        SaveEditor.Import(p, new[] { (theirs.Games[0], 1) });
        string wrong = Wrong(p);
        check($"its fields changed and read back: {wrong ?? "all right"}", wrong == null);
        check("its own names", SaveEditor.Open(p, 1).Pages.SelectMany(x => x.Groups).Any(g => g.Name == "Nayru's Bay"));
        check("for an emulator, with its own mark", GameFileData.Word(SaveEditor.ForEmulator(p), GameFileData.MarkAt) == 0x9210);
    }
}
