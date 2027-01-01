using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The page's requests about what is in a game file (ui/saves.js): one opened in the save editor and written back (save.open, save.write), the
/// games found in an emulator's file (emu.pick, or emu.drop: one dropped on the window) put in the profile's (emu.import), and the profile's
/// for an emulator (emu.export).
/// </summary>
internal static class SavesBridge
{
    // what was last found in an emulator's file, until the player says where it goes
    private static (string Token, EmulatorSaves.Result Found) s_found;

    public static object Answer(string what, JsonObject a, Profile p, ILauncherWindow window, Func<object> state)
    {
        // (the two NES games keep theirs in another form)
        if (GameData.Of(p)?.IsNes == true)
            throw new InvalidOperationException("This is for the game files of A Link to the Past: this profile plays another game.");
        switch (what)
        {
            case "save.open":
                return Tell(p, Whole(a, "slot"));
            case "save.write":
            {
                int slot = Whole(a, "slot");
                var changes = (a["changes"] as JsonObject ?? new()).ToDictionary(c => c.Key, c => c.Value?.GetValue<string>() ?? "");
                bool autosave = SaveEditor.Save(p, slot, a["print"]?.GetValue<string>(), changes);
                ProfileStore.TellOthers(p, changed: true);
                return new { save = Tell(p, slot), autosave, state = state() };
            }
            case "emu.pick":
            {
                var files = window.OpenFiles(Language.Say("A save of an emulator"), false, (Language.Say("Saves of an emulator"), EmulatorSaves.Patterns));
                return files is { Length: > 0 } ? Found(p, files[0]) : null;
            }
            case "emu.drop":
            {
                if (ModsBridge.Received(a, EmulatorSaves.Most) is not { } file)
                    return null;
                try { return Found(p, file); }
                finally { File.Delete(file); }
            }
            case "emu.import":
            {
                if (s_found.Found is not { } found || s_found.Token != a["token"]?.GetValue<string>())
                    throw new InvalidOperationException("Choose the file again.");
                var games = (a["games"] as JsonArray ?? new()).Select(g => (found.Games[g["game"].GetValue<int>()], g["slot"].GetValue<int>())).ToList();
                bool autosave = SaveEditor.Import(p, games);
                s_found = default;
                ProfileStore.TellOthers(p, changed: true);
                return new { autosave, state = state() };
            }
            case "emu.export":
            {
                byte[] memory = SaveEditor.ForEmulator(p);
                string to = window.SaveFile(Language.Say("Export for an emulator"), p.Name + ".srm", (Language.Say("Save of an emulator"), new[] { "*.srm" }));
                if (string.IsNullOrEmpty(to))
                    return null;
                File.WriteAllBytes(to, memory);
                window.Saved(to);
                return Path.GetFileName(to);
            }
        }
        throw new InvalidOperationException($"Unknown request: {what}");
    }

    private static int Whole(JsonObject a, string key) => a[key]?.GetValue<int>() is { } n and >= 1 and <= 3 ? n : throw new InvalidOperationException("There is no game in this file.");

    private static object Found(Profile p, string path)
    {
        if (new FileInfo(path).Length > EmulatorSaves.Most)
            throw new InvalidDataException("This file is too big to be a save.");
        var r = EmulatorSaves.Read(File.ReadAllBytes(path));
        s_found = (Guid.NewGuid().ToString("N"), r);
        return new
        {
            token = s_found.Token, warning = SaveEditor.Warning(p, r),
            games = r.Games.Select(g => new
            {
                name = g.Kind == GameFileData.Kind.Japanese ? "" : GameFileData.NameOf(g.Bytes), slot = g.Slot, playing = g.Playing, hearts = g.Bytes[0x36D] >> 3, max = g.Bytes[0x36C] >> 3,
                rupees = (int)GameFileData.Word(g.Bytes, 0x362), pendants = BitOperations.PopCount((uint)g.Bytes[0x374] & 7), crystals = BitOperations.PopCount((uint)g.Bytes[0x37A] & 0x7F),
            }).ToArray(),
        };
    }

    /// <summary>A game file as the editor's page shows it.</summary>
    internal static object Tell(Profile p, int slot)
    {
        var o = SaveEditor.Open(p, slot);
        return new
        {
            name = SaveFile.Read(p.SavesFolder)[slot - 1]?.Name ?? "", print = o.Print,
            pages = o.Pages.Select(x => new
            {
                id = x.Id, name = x.Name, note = x.Note, mod = x.Mod,
                groups = x.Groups.Select(g => new
                {
                    name = g.Name, look = g.Look,
                    fields = g.Fields.Select(f => new { id = f.Id, label = f.Label, help = f.Help, type = f.Type, min = f.Min, max = f.Max, value = f.Get(), choices = f.Choices?.Select(c => new[] { c.Value, c.Label }).ToArray() }).ToArray(),
                }).ToArray(),
            }).ToArray(),
        };
    }
}
