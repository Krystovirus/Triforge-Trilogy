using Triforge.RomData;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The page and the program talking: the page sends {id, do, args} (a button's request), the program does it and
/// answers {id, ok, data} or {id, ok: false, error}; it also tells the page {event: "state"} when things changed by
/// themselves (the game closed). Every request is checked here: the page asks, the program decides.
/// </summary>
internal sealed class Bridge
{
    private readonly ILauncherWindow _window;
    private IGameRun _game;
    private Profile _playing;
    private News.Update _update;

    public Bridge(ILauncherWindow window) => _window = window;

    /// <summary>What happens with the page's first message (the tests' --TF_BRIDGETEST): its text, once.</summary>
    public Action<string> OnReady { get; set; }

    /// <summary>Said to the player once the page is there: why the profile asked for (DirectStart) did not start.</summary>
    public string Notice { get; set; }

    public void Receive(object sender, string message)
    {
        // a message that is no request has no number to answer to: left; any other gets its answer, whatever happens
        int id;
        string what;
        JsonObject args;
        try
        {
            var req = JsonNode.Parse(message);
            id = req?["id"]?.GetValue<int>() ?? 0;
            what = req?["do"]?.GetValue<string>() ?? "";
            args = req?["args"] as JsonObject ?? new JsonObject();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException) { return; }
        if (what == "rendered")   // the page drew itself (what it drew, for the tests)
        {
            var ready = OnReady;
            OnReady = null;
            ready?.Invoke(args.ToJsonString());
            Answer(id, true, null);
            if (Notice is { } notice)
                Tell("notice", notice);
            Notice = null;
            return;
        }
        // the work in the background (copies, zips); the answer on the window's thread
        Task.Run(() =>
        {
            try
            {
                var data = Do(what, args);
                Answer(id, true, data);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException or JsonException)
            {
                Answer(id, false, null, ex.Message);
            }
            catch (Exception ex)
            {
                // not foreseen (a request ill formed, a fault of the program): the page still gets its answer, in
                // plain words; what happened is kept in LauncherData\launcher-error.log
                Note(what, ex);
                Answer(id, false, null, "Something went wrong. Nothing was changed.");
            }
        });
    }

    private static void Note(string what, Exception ex)
    {
        try
        {
            Directory.CreateDirectory(ProfileStore.LauncherFolder);
            File.AppendAllText(Path.Combine(ProfileStore.LauncherFolder, "launcher-error.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} request '{what}': {ex}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private void Answer(int id, bool ok, object data, string error = null)
    {
        string json;
        try { json = JsonSerializer.Serialize(new { id, ok, data, error }, State.Json); }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or JsonException)
        {
            Note("answer", ex);
            json = JsonSerializer.Serialize(new { id, ok = false, data = (object)null, error = "Something went wrong." }, State.Json);
        }
        _window.Send(json);
    }

    /// <summary>A game is being played: the launcher leaves it the controllers.</summary>
    public bool IsPlaying => _game is { HasExited: false };

    public void Tell(string evt, object data)
    {
        string json = JsonSerializer.Serialize(new { @event = evt, data }, State.Json);
        _window.Send(json);
    }

    private static string Str(JsonObject a, string key) => a[key]?.GetValue<string>();

    /// <summary>Whether a GD Editor has a game data's folder open (its editor.lock, its process still there).</summary>
    private static bool EditorHolds(string folder)
    {
        string path = Path.Combine(folder, "editor.lock");
        try
        {
            if (!File.Exists(path) || !int.TryParse(File.ReadAllText(path).Trim(), out int pid)) return false;
            using var p = System.Diagnostics.Process.GetProcessById(pid);
            return !p.HasExited && p.ProcessName.StartsWith("TriforgeEditor", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    // The files the player chose in the system's own dialogs: the page may only name one of these (it never makes the
    // program read another file of this computer).
    private readonly System.Collections.Generic.HashSet<string> _chosen = new(StringComparer.OrdinalIgnoreCase);
    private readonly System.Collections.Generic.Dictionary<string, string> _sharedProfiles = new();

    private string Chosen(string[] files)
    {
        if (files == null || files.Length == 0)
            return null;
        lock (_chosen)
            _chosen.Add(Path.GetFullPath(files[0]));
        return files[0];
    }

    // A file the page names: one the player chose, still there, of that kind and no bigger than it can be.
    private string ChosenFile(JsonObject a, long max, params string[] extensions)
    {
        string file = Str(a, "file");
        bool chosen;
        lock (_chosen)
            chosen = !string.IsNullOrEmpty(file) && _chosen.Contains(Path.GetFullPath(file));
        if (!chosen || !File.Exists(file))
            throw new InvalidDataException("This file is no longer there.");
        if (Array.IndexOf(extensions, Path.GetExtension(file).ToLowerInvariant()) < 0 || new FileInfo(file).Length > max)
            throw new InvalidDataException("This file is not one that can be added here.");
        return file;
    }

    private const long MaxRom = 0x800000 + 0x200, MaxSharedGame = 512L * 1024 * 1024;
    private static readonly string[] s_romExtensions = [".sfc", ".smc", ".nes", .. GameData.PatchExtensions];   // (a ROM, or the patch of a hack)

    private Profile ProfileOf(JsonObject a) =>
        ProfileStore.Find(Str(a, "profile")) ?? throw new InvalidOperationException("This profile is no longer there.");

    private InstalledMod ModOf(Profile p, JsonObject a) =>
        p.Mods.FirstOrDefault(m => Path.GetFileName(m.Folder) == Str(a, "mod")) ?? throw new InvalidOperationException("This mod is no longer there.");

    // The files waiting, each with the profiles whose mods open it. A ROM of the game itself is a game data to add (its path is
    // given, as if it had been chosen); any other one (a seed's) is for the mods.
    private object Waiting() => OpenedFiles.All.Select(w => new
    {
        key = w.Key, name = w.Name, mod = w.Name.EndsWith(".tfmod", StringComparison.OrdinalIgnoreCase),
        rom = IsGame(w) ? Chosen(new[] { w.Path }) : null,
        profiles = ProfileStore.All.Select(p => new { id = p.Id, name = p.Name, mods = OpenedFiles.Mods(p, w.Name) }).Where(p => p.mods.Length > 0).ToArray(),
    }).ToArray();

    /// <summary>Another start of the launcher may have left files to this one ("Open with"): the page is told, in front.</summary>
    public void LookForFiles()
    {
        int found;
        try { found = OpenedFiles.Look(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
        if (found > 0)
            FilesCame();
    }

    private static bool IsGame(OpenedFiles.Waiting w)
    {
        if (Array.IndexOf(s_romExtensions, Path.GetExtension(w.Name).ToLowerInvariant()) < 0 || !File.Exists(w.Path) || new FileInfo(w.Path).Length > MaxRom)
            return false;
        try
        {
            GameData.Recognise(File.ReadAllBytes(w.Path), w.Name);
            return true;
        }
        catch (GameData.SeveralPatchesException) { return true; }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { return false; }
    }

    private bool Playing(Profile p) => _game is { HasExited: false } && _playing?.Id == p.Id;

    /// <summary>
    /// Files wait: the game being played takes those its mods open, at once; for the others the page asks the player.
    /// </summary>
    public void FilesCame()
    {
        var files = OpenedFiles.All;
        if (_playing is { } p && Playing(p) && files.All(f => OpenedFiles.Mods(p, f.Name).Length > 0 && !IsGame(f)))
        {
            try
            {
                foreach (var f in files)
                    OpenedFiles.Give(f, p);
                _game.Show();
                Tell("files.given", files.Select(f => f.Name).ToArray());
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // (the page says why)
        }
        _window.Restore();
        Tell("files", null);
    }

    private void NotWhilePlaying()
    {
        if (_game is { HasExited: false })
            throw new InvalidOperationException("Close the game before changing its files.");
    }

    private object Do(string what, JsonObject a)
    {
        switch (what)
        {
            // ------------------------------------------------------------ a profile's ROM (GameData)
            case "files.go" or "files.done":
                return PageFiles.Receive(what, a);
            case "send.here" or "send.cancel":
                return SentFiles.Receive(what);
            case "rom.pick":
            {
                return Chosen(_window.OpenFiles(Language.Say("Your ROM"), false, (Language.Say("SNES or NES ROM, or a patch"), s_romExtensions.Select(x => "*" + x).ToArray())));
            }
            case "patch.pick":
                return Chosen(_window.OpenFiles(Language.Say("A patch of A Link to the Past"), false, (Language.Say("Patch"), GameData.PatchExtensions.Select(x => "*" + x).ToArray())));
            // a ROM or a patch, chosen (file) or dropped (data, its name); a patch given to a profile goes in its list
            case "rom.recognise":
            {
                var p = Str(a, "profile") is { Length: > 0 } ? ProfileOf(a) : null;
                var (bytes, fileName) = RomGiven(a);
                try
                {
                    var (name, label, language) = GameData.Recognise(bytes, fileName, Str(a, "pick"), ForItsPatches(p, bytes, a) ? p : null);
                    return new { name, label, language, game = GameData.GameOf(bytes) };
                }
                catch (GameData.SeveralPatchesException several) { return new { several = several.Names }; }
            }
            case "rom.add" or "rom.drop":
            {
                var p = Str(a, "profile") is { Length: > 0 } ? ProfileOf(a) : null;
                var (bytes, fileName) = RomGiven(a);
                return ForItsPatches(p, bytes, a) ? AddPatch(p, bytes, fileName, Str(a, "pick")) : UseRom(p, bytes, fileName, Str(a, "pick"));
            }
            // a profile's list of patches (GameData.PatchList)
            case "patch.set" or "patch.move" or "patch.remove" or "patch.rename":
            {
                var p = ProfileOf(a);
                NotWhilePlayingProfile(p);
                string id = Str(a, "id");
                ClashTold clash = null;
                switch (what)
                {
                    case "patch.set":
                        clash = Clash(() => GameData.Turn(p, id, a["on"]?.GetValue<bool>() == true, a["alone"]?.GetValue<bool>() == true));
                        break;
                    case "patch.move":
                        clash = Clash(() => GameData.MovePatch(p, id, a["by"]?.GetValue<int>() ?? 0));
                        break;
                    case "patch.remove":
                        GameData.RemovePatch(p, id);
                        break;
                    default:
                        GameData.RenamePatch(p, id, Str(a, "name"));
                        break;
                }
                ProfileStore.Reload();
                return new { state = State.Of(_playing, true), clash };
            }
            case "data.rename":
                GameData.Rename(Str(a, "sha1"), Str(a, "name"));
                return State.Of(_playing, true);
            case "data.folder":
            {
                var entry = GameData.Find(Str(a, "sha1")) ?? throw new InvalidOperationException("This project is no longer there.");
                if (!Directory.Exists(entry.Folder)) throw new InvalidOperationException("The project folder cannot be found.");
                OpenFolder(entry.Folder);
                return null;
            }
            case "data.remove":
            {
                string sha = Str(a, "sha1");
                if (GameData.Find(sha) is { } entry && EditorHolds(entry.Folder))
                    throw new InvalidOperationException("Close this project in the GD Editor before removing it.");
                if (_game is { HasExited: false } && _playing != null && string.Equals(_playing.RomBefore ?? _playing.Rom, sha, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Close the game before taking its data away.");
                GameData.Remove(sha);
                return State.Of(_playing, true);
            }
            case "profile.remake":   // The Legend of Zelda: the game itself, or remade on A Link to the Past's engine
            {
                var p = ProfileOf(a);
                NotWhilePlayingProfile(p);
                p.Zelda1Remake = a["on"]?.GetValue<bool>() ?? false;
                p.Save();
                return State.Of(_playing, true);
            }
            case "rom.use":
            {
                var p = ProfileOf(a);
                var e = GameData.Find(Str(a, "sha1")) ?? throw new InvalidOperationException("This ROM is no longer there.");
                NotWhilePlayingProfile(p);
                GameData.Choose(p, e);
                ProfileStore.Reload();
                return State.Of(_playing, true);
            }
            case "news":
            {
                var n = News.Read();
                _update = n.Update;
                return new { n.Items, n.Update, canUpdate = n.Update != null && GameSystem.Current.UpdateFile != null };
            }
            // Triforge itself updated: the version the news announced (never one the page names)
            case "update.install":
            {
                NotWhilePlaying();
                var u = _update ?? throw new InvalidOperationException("Triforge is up to date.");
                int told = -1;
                // the mod that needs it, gone on with by the new version
                ModsBridge.KeepForNewer(Str(a, "id"), Str(a, "version"), Str(a, "token"));
                bool closes;
                try
                {
                    closes = ProgramUpdate.Run(u.Version, f =>
                    {
                        if ((int)(f * 100) is var pc && pc != told)
                            Tell("update.progress", new { f, done = (told = pc) >= 90 });
                    });
                }
                catch
                {
                    ModsBridge.ForgetNext();
                    throw;
                }
                if (closes)
                    _window.Close();
                return closes;
            }
            case "update.next":
                return ModsBridge.Next();
            case "asset":
                return Assets.Read(Str(a, "name")) ?? throw new InvalidOperationException("No such picture.");
            case "letters":
                return GameLetters.Read();
            case "ready":
                FilmMissingTitles();
                ReadCatalogue();
                ProfileStore.Reload();
                return State.Of(_playing, true);
            case "state":
                ReadCatalogue();   // (behind the page, when it was not read lately: the page is seen again)
                ProfileStore.Reload();
                return State.Of(_playing, true);

            // ------------------------------------------------------------ the language (asked first, before the page is drawn)
            case "language":
                Languages.System = Str(a, "system") ?? "en";
                return Languages.Tell();
            case "language.set":
                Languages.Choose(Str(a, "code"));
                return Languages.Tell();
            case "language.add":   // (a translator's file, dropped on the window)
                if (ModsBridge.Received(a, 8 * 1024 * 1024) is not { } words)
                    return null;
                try { Languages.Add(words, Str(a, "name")); }
                finally { File.Delete(words); }
                return Languages.Tell();
            case "language.remove":
                Languages.RemoveOwn();
                return Languages.Tell();

            // ------------------------------------------------------------ the window (its own title bar)
            case "window.drag":
                _window.Move(a["dx"]!.GetValue<int>(), a["dy"]!.GetValue<int>());
                return null;
            case "window.resize":
                _window.Grow(a["dw"]!.GetValue<int>(), a["dh"]!.GetValue<int>());
                return null;
            case "window.minimize":
                _window.Minimize();
                return null;
            case "window.maximize":
                _window.ToggleMaximized();
                return null;
            case "window.close":
                _window.Close();
                return null;

            // ------------------------------------------------------------ the tools (each works on a whole game data)
            case "data.createFrom":
            {
                var e = GameData.CreateFrom(Str(a, "base"), Str(a, "name"));
                return new { sha1 = e.Sha1, name = e.Shown, state = State.Of(_playing, true) };
            }
            case "data.pickShared":
            {
                return Chosen(_window.OpenFiles(Language.Say("A game shared with the GD Editor"), false, (Language.Say("Triforge game"), new[] { "*" + SharedGame.Extension })));
            }
            case "data.addShared":
            {
                var e = GameData.AddShared(ChosenFile(a, MaxSharedGame, SharedGame.Extension.ToLowerInvariant()));
                return new { sha1 = e.Sha1, name = e.Shown, state = State.Of(_playing, true) };
            }
            case "data.createProject":
            {
                var e = Str(a, "kind") == "example" ? GameData.CreateExample(Str(a, "base"), Str(a, "name"))
                    : GameData.CreateProject(Str(a, "base"), Str(a, "name"), Str(a, "kind") == "empty", a["width"]?.GetValue<int>() ?? 30, a["height"]?.GetValue<int>() ?? 30);
                return new { sha1 = e.Sha1, name = e.Shown, state = State.Of(_playing, true) };
            }
            case "editor.open":
            {
                var e = GameData.Find(Str(a, "sha1")) ?? throw new InvalidOperationException("This game data is no longer there.");
                if (EditorHolds(e.Folder)) throw new InvalidOperationException("This game data is already open in the GD Editor.");
                var editor = GameInstall.OpenEditor(e, out string problem) ?? throw new InvalidOperationException(problem);
                // the editor closed: its game data may have changed, or a new one been saved (Save as): the lists again
                editor.EnableRaisingEvents = true;
                editor.Exited += (_, _) => Tell("state", State.Of(_playing, true));
                return State.Of(_playing, true);
            }
            // ------------------------------------------------------------ profiles
            case "select":
                ProfileStore.Select(ProfileOf(a));
                return State.Of(_playing, true);
            case "play.before":
                ReadCatalogue();   // (behind the page, when it was not read lately: for the next time)
                return ModsBridge.BeforePlay(ProfileOf(a));
            case "play":
            {
                var p = ProfileOf(a);
                // (the player chose to play without the mods that do not load: a shortcut no longer stops at them)
                if (a["without"]?.GetValue<bool>() == true)
                {
                    p.Without = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var m in p.NotLoading)
                        p.Without[m.Id] = m.Version;
                    p.Save();
                }
                return Play(p);
            }
            case "create":
            {
                var p = ProfileStore.Create(ProfileStore.FreeName(Str(a, "name") ?? "New profile"));
                ProfileStore.Reload();
                return p.Id;
            }
            case "rename":
            {
                var p = ProfileOf(a);
                string name = Str(a, "name")?.Trim();
                if (!string.IsNullOrEmpty(name))
                {
                    p.Name = name;
                    p.Save();
                }
                ProfileStore.Reload();
                return State.Of(_playing, true);
            }
            case "notes":
            {
                var p = ProfileOf(a);
                p.Notes = Str(a, "text") ?? "";
                p.Save();
                return null;
            }
            // ------------------------------------------------------------ the launcher's own settings
            case "launcher.set":
            {
                var s = LauncherSettings.Current;
                string key = Str(a, "key");
                var v = a["value"];
                switch (key)
                {
                    case "whilePlaying": s.WhilePlaying = v!.GetValue<string>(); break;
                    case "copyBeforeGame": s.CopyBeforeGame = v!.GetValue<bool>(); break;
                    case "copiesKept": s.CopiesKept = v!.GetValue<int>(); break;
                    case "startPage": s.StartPage = v!.GetValue<string>(); break;
                    case "reduceMotion": s.ReduceMotion = v!.GetValue<bool>(); break;
                    case "style": s.Style = v!.GetValue<string>(); s.StyleChosen = true; break;
                    case "moving": s.Moving = v!.GetValue<bool>(); break;
                    case "cardEffects": s.CardEffects = v!.GetValue<bool>(); break;
                    case "letters": s.Letters = v!.GetValue<string>(); break;
                    case "updateTold": s.UpdateTold = v!.GetValue<string>(); break;
                    default: throw new InvalidOperationException($"Unknown setting: {key}");
                }
                s.Save();
                return State.Of(_playing, true);
            }
            case "look.answer":   // (the first start's question)
                LauncherSettings.Current.AnswerLook(Str(a, "look"), a["moving"]!.GetValue<bool>());
                return State.Of(_playing, true);
            // ------------------------------------------------------------ the profiles' folder (a cloud drive's, shared by the player's computers)
            case "profiles.may":
                return GameSystem.Current.MayUseFolders;
            case "profiles.allow":
                return GameSystem.Current.AskForFolders();
            case "profiles.look":
            {
                string folder = _window.OpenFolder(Language.Say("Choose a folder for your profiles"));
                if (string.IsNullOrEmpty(folder))
                    return null;
                var place = ProfileStore.LookAt(folder);
                lock (_chosen)
                    _chosen.Add(place.Folder);
                return new { folder = place.Folder, there = place.There, coming = place.Coming, same = place.Folder == ProfileStore.ProfilesFolder, own = place.Folder == ProfileStore.OwnFolder };
            }
            case "profiles.use":
            {
                if (_game is { HasExited: false })
                    throw new InvalidOperationException("Close the game first.");
                string folder = Str(a, "folder") ?? ProfileStore.OwnFolder;
                lock (_chosen)
                    if (folder != ProfileStore.OwnFolder && !_chosen.Contains(folder))
                        throw new InvalidOperationException("Choose the folder again.");
                int told = -1;
                ProfileStore.Use(folder, a["copy"]?.GetValue<bool>() == true, f =>
                {
                    if ((int)(f * 100) is var percent && percent != told)
                        Tell("profiles.progress", new { f = (told = percent) / 100.0 });
                });
                return State.Of(_playing, true);
            }
            // (a profile of a shared folder, about to be played: open on another computer, or not all come from it?)
            case "play.elsewhere":
            {
                if (!ProfileStore.IsShared)
                    return null;
                var (trouble, at, files) = SharedProfile.Look(ProfileOf(a).Folder, LauncherSettings.ThisComputer());
                return trouble == SharedProfile.Trouble.None ? null : new { what = trouble == SharedProfile.Trouble.Open ? "open" : "coming", at, files };
            }
            case "steam":
            {
                var (program, arguments) = DirectStart.For(ProfileOf(a));
                return new { program, arguments };
            }
            case "launcher.folder":
            {
                string which = Str(a, "which");
                string folder = which switch
                {
                    "game" => GameInstall.Folder,
                    "profiles" => ProfileStore.ProfilesFolder,
                    "deleted" => Path.Combine(ProfileStore.LauncherFolder, "deleted"),
                    _ => null,
                } ?? throw new InvalidOperationException("No such folder.");
                if (which == "profiles" && ProfileStore.IsMissing)
                    throw new InvalidOperationException("Your profiles' folder cannot be found.");
                Directory.CreateDirectory(folder);
                OpenFolder(folder);
                return null;
            }
            case "launcher.emptyDeleted":
            {
                string deleted = Path.Combine(ProfileStore.LauncherFolder, "deleted");
                if (Directory.Exists(deleted))
                    Directory.Delete(deleted, true);
                return State.Of(_playing, true);
            }
            case "title.scene":   // (the home page's, null while there is none)
                return GameData.TitleScene is { } scene ? HomeScene.Read(scene) : null;
            case "clip":
            {
                var p = ProfileOf(a);
                var c = Moments.Of(p).FirstOrDefault(x => x.Scene == Str(a, "scene")) ?? throw new InvalidOperationException("This clip is no longer there.");
                return Moments.Read(c);
            }
            case "cover":
            {
                var p = ProfileOf(a);
                p.Cover = Str(a, "scene");
                p.Save();
                return State.Of(_playing, true);
            }
            // ------------------------------------------------------------ RetroAchievements
            case "retro.choose":
            {
                var p = ProfileOf(a);
                p.Achievements = Str(a, "which") == RetroAchievements.Chosen ? RetroAchievements.Chosen : null;
                p.Save();
                return State.Of(_playing, true);
            }
            case "retro.withMods":
            {
                var p = ProfileOf(a);
                p.RetroWithMods = a["on"]!.GetValue<bool>() ? true : null;
                p.Save();
                return State.Of(_playing, true);
            }
            case "retro.login":
                RetroAchievements.LogIn(Str(a, "user"), Str(a, "password"));
                return State.Of(_playing, true);
            case "retro.logout":
                RetroAchievements.LogOut();
                return State.Of(_playing, true);
            case "retro.refresh":
                RetroAchievements.Refresh(ProfileOf(a), a["now"]?.GetValue<bool>() == true);
                return State.Of(_playing, true);
            case "retro.pictures":
                return RetroAchievements.Pictures((a["urls"] as JsonArray ?? []).Take(24).Select(u => u?.GetValue<string>()).ToArray());
            case "achievements" when ProfileOf(a) is { } p && RetroAchievements.Has(p):
            {
                string print = RetroAchievements.PrintOf(p);
                var set = RetroAchievements.Kept(print);
                var earned = RetroAchievements.Earned(print, set);
                return new
                {
                    retro = true, points = set?.Items.Sum(i => i.Points) ?? 0, pointsDone = set?.Items.Where(i => earned.ContainsKey(i.Id)).Sum(i => i.Points) ?? 0,
                    list = (set?.Items ?? []).Select(i => new
                    {
                        id = i.Id, name = i.Name, description = i.Description, points = i.Points, rarity = i.Rarity, done = earned.ContainsKey(i.Id),
                        at = earned.GetValueOrDefault(i.Id), badge = earned.ContainsKey(i.Id) ? i.Badge : i.Locked ?? i.Badge,
                    }).ToArray(),
                };
            }
            case "achievements":
            {
                var p = ProfileOf(a);
                var list = Achievements.Of(p);
                return new
                {
                    sources = list.Select(x => x.Source).Distinct().OrderBy(x => x == "game" ? 0 : 1).ThenBy(x => x).Select(x => new
                    {
                        id = x, name = Achievements.SourceName(p, x), total = list.Count(e => e.Source == x), done = list.Count(e => e.Source == x && e.At != null),
                    }).ToArray(),
                    known = File.Exists(Path.Combine(p.SavesFolder, "achievements.json")),
                    list = list.Select(e => new { e.Id, e.Source, e.Name, e.Description, e.Hidden, e.Goal, e.At, e.Progress, e.Clean, e.Files }).ToArray(),
                };
            }
            case "duplicate":
            {
                var copy = ProfileStore.Duplicate(ProfileOf(a));
                ProfileStore.Reload();
                return copy.Id;
            }
            case "delete":
            {
                NotWhilePlaying();
                var p = ProfileOf(a);
                ProfileStore.Delete(p);
                ProfileStore.Reload();
                GameData.TakeUnusedAway();
                if (ProfileStore.Selected?.Id == p.Id || ProfileStore.Selected == null)
                    ProfileStore.Select(ProfileStore.All.FirstOrDefault());
                return State.Of(_playing, true);
            }
            case "share":
            {
                var p = ProfileOf(a);
                string to = _window.SaveFile(Language.Say("Share the profile (its mods and settings, no game file)"), p.Name + ".zip", Zip(Language.Say("Triforge profile")));
                if (string.IsNullOrEmpty(to))
                    return null;
                using (var fs = File.Create(to))
                    ProfileStore.Export(p, fs);
                _window.Saved(to);
                return Path.GetFileName(to);
            }
            case "importProfile":
            {
                // the file is only read here: its name and the mods it brings, shown to the player before anything is made
                var files = _window.OpenFiles(Language.Say("Import a profile"), false, Zip(Language.Say("Triforge profile")));
                if (files == null || files.Length == 0)
                    return null;
                ProfileStore.Shared shared;
                using (var fs = File.OpenRead(files[0]))
                    shared = ProfileStore.Inspect(fs);
                string token = Guid.NewGuid().ToString("N");
                lock (_sharedProfiles)
                {
                    _sharedProfiles.Clear();
                    _sharedProfiles[token] = files[0];
                }
                return new { token, name = shared.Name, mods = shared.Mods.Select(m => new { id = m.Id, name = m.Name, version = m.Version, fromCatalogue = m.FromCatalogue, off = m.Off }).ToArray() };
            }
            case "importProfile.confirm":
            {
                string file;
                lock (_sharedProfiles)
                    if (!_sharedProfiles.Remove(Str(a, "token") ?? "", out file))
                        throw new InvalidOperationException("This profile is no longer waiting to be imported.");
                Profile p;
                using (var fs = File.OpenRead(file))
                    p = ProfileStore.Import(fs);
                ProfileStore.Reload();
                return p.Id;
            }
            case "folder":
                OpenFolder(ProfileOf(a).Folder);
                return null;
            // the game that stopped on an error since the last time: its report, or null
            case "crash.next":
                return CrashReports.Next() is { } crash ? new { profile = crash.Profile.Id, name = crash.Profile.Name, file = CrashReports.FileName, text = crash.Text } : null;

            // a replay the game left to be opened with its own mods (ReplayWithMods): what each takes, or null
            case "replay.next":
                return ReplayWithMods.Next() is { } replay ? ModsBridge.OfReplay(replay) : null;
            case "replay.open":
            {
                NotWhilePlaying();
                var (p, file, problems) = ModsBridge.MakeReplay(Tell);
                ReplayWithMods.Forget();
                return problems.Count > 0 ? new { problems, state = State.Of(_playing, true) } : new { problems, state = Play(p, file) };
            }
            case "replay.leave":
                ReplayWithMods.Forget();
                return null;

            // ------------------------------------------------------------ a profile's game options (through the game)
            case "options.read":
                return GameOptions.Read(ProfileOf(a));
            case "options.write":
            {
                var p = ProfileOf(a);
                if (_game is { HasExited: false } && _playing?.Id == p.Id)
                    throw new InvalidOperationException("This profile is being played: change its options in the game (Select in the item menu).");
                var changes = new System.Collections.Generic.List<string>();
                if (a["changes"] is JsonArray arr)
                    foreach (var c in arr)
                        changes.Add(c!.GetValue<string>());
                return GameOptions.Write(p, changes);
            }

            // ------------------------------------------------------------ the mods of this computer
            case "mods.list":
                ReadCatalogue();   // (behind the page: a launcher left open tells the updates that came since)
                return ModsBridge.List();
            case "mod.details":
                return ModsBridge.Details(Str(a, "id"));
            case "library.addFile":
            {
                var files = _window.OpenFiles(Language.Say("Add mods to the library"), true, (Language.Say("Triforge mod"), new[] { "*.tfmod" }));
                return files == null || files.Length == 0 ? null : ModsBridge.Offer(files, temp: false);
            }
            case "library.drop":
                return ModsBridge.Drop(a);

            // ------------------------------------------------------------ files for the mods (OpenedFiles)
            case "files.waiting":
                return Waiting();
            case "files.drop":   // (one dropped on the window: its bytes, then as the others)
            {
                if (ModsBridge.Received(a, OpenedFiles.Most) is not { } dropped)
                    return null;
                OpenedFiles.Add(dropped, true, Path.GetFileName(Str(a, "name") ?? "file"));
                return Waiting();
            }
            case "files.give":
            {
                var file = OpenedFiles.Of(Str(a, "key"));
                var p = ProfileOf(a);
                if (OpenedFiles.Mods(p, file.Name).Length == 0)
                    throw new InvalidOperationException($"{p.Name} has no mod that opens {file.Name}.");
                OpenedFiles.Give(file, p);
                if (Playing(p))
                    _game.Show();
                return null;
            }
            case "files.mods":   // (.tfmod: added as when they are chosen)
            {
                var files = (a["keys"] as JsonArray ?? new()).Select(k => OpenedFiles.Of(k!.GetValue<string>())).ToArray();
                foreach (var f in files)
                    OpenedFiles.Left(f);
                return ModsBridge.Offer(files.Select(f => (f.Path, f.Temporary)));
            }
            case "files.forget":
                foreach (var k in a["keys"] as JsonArray ?? new())
                    if (OpenedFiles.All.FirstOrDefault(w => w.Key == k!.GetValue<string>()) is { } file)
                        OpenedFiles.Forget(file);
                return null;
            case "library.confirm":
                return ModsBridge.Confirm(Str(a, "token"), a["yes"]?.GetValue<bool>() == true);

            // ------------------------------------------------------------ the catalogue
            case "catalog.list":
                return ModsBridge.CatalogList(a["refresh"]?.GetValue<bool>() == true);
            case "catalog.picture":
                return ModsBridge.Picture(Str(a, "id"), Str(a, "kind"), a["index"]?.GetValue<int>() ?? 0);
            case "catalog.plan":
                return ModsBridge.Plan(Str(a, "id"), Str(a, "version"));
            case "catalog.fetch":
                return ModsBridge.Fetch(Str(a, "id"), Str(a, "version"), Tell);
            case "license.text":   // (shown by the page: a file inside a Flatpak or an application opens in no other program)
                return new JsonObject { ["text"] = File.ReadAllText(LicenseFile(Str(a, "which")) ?? throw new InvalidOperationException("This file is not there.")) };
            case "library.remove":
                Library.Remove(Str(a, "id"));
                return null;
            case "mod.install":
            {
                NotWhilePlaying();
                var ids = new System.Collections.Generic.List<string>();
                if (a["profiles"] is JsonArray arr)
                    foreach (var x in arr)
                        ids.Add(x!.GetValue<string>());
                return ModsBridge.Install(Str(a, "id"), Str(a, "version"), ids, a["newProfile"]?.GetValue<bool>() == true, a["keep"]?.GetValue<bool>() == true);
            }
            case "mod.update":
            {
                NotWhilePlaying();
                var p = ProfileOf(a);
                string problem = ModsBridge.Update(p, Str(a, "mod"), Tell);
                ProfileStore.Reload();
                if (problem != null)
                    throw new InvalidOperationException(problem);
                return State.Of(_playing, true);
            }
            case "mod.updateAll":
            {
                NotWhilePlaying();
                var done = ModsBridge.UpdateAll(ProfileOf(a), Tell, (a["mods"] as JsonArray)?.Select(m => m!.GetValue<string>()).ToArray());
                ProfileStore.Reload();
                return new { result = done, state = State.Of(_playing, true) };
            }
            case "mods.updateAll":   // (in every profile)
            {
                NotWhilePlaying();
                var done = ModsBridge.UpdateEverywhere(Tell);
                ProfileStore.Reload();
                return new { result = done, state = State.Of(_playing, true) };
            }
            case "mod.skip":
            {
                var p = ProfileOf(a);
                foreach (var m in a["mods"] as JsonArray ?? new())
                    p.Skip(m!["id"]!.GetValue<string>(), m["version"]!.GetValue<string>());
                return null;
            }
            case "open.url":
                ModsBridge.OpenUrl(Str(a, "url"));
                return null;

            // ------------------------------------------------------------ a profile's mods
            case "mod.toggle":
            {
                NotWhilePlaying();
                var p = ProfileOf(a);
                var m = ModOf(p, a);
                p.SetOn(m, m.Off);
                return State.Of(_playing, true);
            }
            case "mod.remove":
            {
                NotWhilePlaying();
                var p = ProfileOf(a);
                p.Remove(ModOf(p, a));
                return State.Of(_playing, true);
            }
            case "mod.log":
            {
                var p = ProfileOf(a);
                return p.LogOf(ModOf(p, a));
            }

            // ------------------------------------------------------------ a profile's game files and their copies
            case "backup.make":
            {
                var copy = Backups.Make(ProfileOf(a));
                if (copy == null)
                    throw new InvalidOperationException("This profile has no game file yet.");
                return State.Of(_playing, true);
            }
            case "backup.restore":
            {
                NotWhilePlaying();
                var p = ProfileOf(a);
                var copy = Backups.Of(p).FirstOrDefault(c => Path.GetFileName(c.Path) == Str(a, "copy")) ?? throw new InvalidOperationException("This copy is no longer there.");
                using (var fs = File.OpenRead(copy.Path))
                    Backups.Restore(p, fs);
                ProfileStore.TellOthers(p, changed: true);
                return State.Of(_playing, true);
            }
            case "log.save":
            {
                string log = SentFiles.LogFile;
                if (!File.Exists(log))
                    throw new InvalidOperationException("The game has not written a log yet.");
                string to = _window.SaveFile(Language.Say("Save the game's log"), "zelda_debug.txt", (Language.Say("Text"), new[] { "*.txt" }));
                if (string.IsNullOrEmpty(to))
                    return null;
                using (var from = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var fs = File.Create(to))
                    from.CopyTo(fs);
                _window.Saved(to);
                return Path.GetFileName(to);
            }
            case "saves.export":
            {
                var p = ProfileOf(a);
                string to = _window.SaveFile(Language.Say("Export the game files"), p.Name + " - game files.zip", Zip(Language.Say("Game files")));
                if (string.IsNullOrEmpty(to))
                    return null;
                using (var fs = File.Create(to))
                    Backups.Write(p, fs);
                _window.Saved(to);
                return Path.GetFileName(to);
            }
            case "saves.import":
            {
                NotWhilePlaying();
                var p = ProfileOf(a);
                var files = _window.OpenFiles(Language.Say("Import game files"), false, Zip(Language.Say("Game files")));
                if (files == null || files.Length == 0)
                    return null;
                using (var fs = File.OpenRead(files[0]))
                    Backups.Restore(p, fs);
                ProfileStore.TellOthers(p, changed: true);
                return State.Of(_playing, true);
            }
            case string s when s.StartsWith("save.") || s.StartsWith("emu."):
                NotWhilePlaying();
                return SavesBridge.Answer(what, a, ProfileOf(a), _window, () => State.Of(_playing, true));
        }
        throw new InvalidOperationException($"Unknown request: {what}");
    }

    private static (string, string[])[] Zip(string name) => new[] { (name, new[] { "*.zip" }) };

    private void NotWhilePlayingProfile(Profile p)
    {
        if (_game is { HasExited: false } && _playing?.Id == p.Id)
            throw new InvalidOperationException("Close the game before changing its ROM.");
    }

    /// <summary>
    /// The game data added before their title screen was filmed get theirs, one after the other, behind the page (the
    /// page is told the state again after each one: the profiles' pictures).
    /// </summary>
    private void FilmMissingTitles()
    {
        var missing = GameData.All().Where(e => e.LacksTitle && File.Exists(e.DataPath)).ToList();
        if (missing.Count == 0 || _filming)
            return;
        _filming = true;
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                foreach (var e in missing)
                    if (_game is not { HasExited: false } && GameInstall.FilmTitle(e, _ => { }, () => !_played))
                        Tell("state", State.Of(_playing, true));
            }
            finally { _filming = false; }
        });
    }

    private volatile bool _filming, _played;   // (_played: Play was pressed since the launcher started, no film behind the game)

    /// <summary>
    /// The catalogue read behind the page (a few seconds at most, not at every request): when it changed, the page is
    /// told the state again (the updates it offers) and that the catalogue is there.
    /// </summary>
    private void ReadCatalogue()
    {
        Task.Run(() =>
        {
            try
            {
                if (Catalog.Refresh())
                {
                    Tell("state", State.Of(_playing, true));
                    Tell("catalog", null);
                }
            }
            catch (Exception ex) { Note("catalogue", ex); }
        });
    }

    /// <summary>The license texts beside the game ("license", "notices"), or null when the file is not there.</summary>
    internal static string LicenseFile(string which)
    {
        string name = which switch { "license" => "LICENSE.txt", "notices" => "THIRD-PARTY-NOTICES.txt", _ => null };
        if (name == null || GameInstall.Folder == null)
            return null;
        string file = Path.Combine(GameInstall.Folder, name);
        return File.Exists(file) ? file : null;
    }

    private static byte[] FromBase64(string data)
    {
        // (a ROM is 1 MB, 2 at most with a header: nothing bigger is even decoded)
        if (data != null && data.Length > MaxRom * 4 / 3 + 16)
            throw new InvalidDataException("This file is not a ROM of a game Triforge plays.");
        try { return Convert.FromBase64String(data ?? ""); }
        catch (FormatException) { throw new InvalidDataException("This file could not be read."); }
    }

    /// <summary>
    /// A ROM the player chose: read, its data made (its progress told to the page), and the profile's when one is given.
    /// The state, the data's SHA-1 and whether it was there already.
    /// </summary>
    // The file given to add: its bytes, its name, the game data a patch is put on (null: the version it is made for).
    private (byte[] Bytes, string Name) RomGiven(JsonObject a)
    {
        string file = Str(a, "file") is { Length: > 0 } ? ChosenFile(a, MaxRom, s_romExtensions) : null;
        return (file != null ? File.ReadAllBytes(file) : FromBase64(Str(a, "data")), file ?? Str(a, "name"));
    }

    private static bool ForItsPatches(Profile p, byte[] bytes, JsonObject a) => p != null && (a["patch"]?.GetValue<bool>() == true || GameData.HoldsPatch(bytes));

    private sealed record ClashTold(string Id, string Name, string Label, bool Places, object[] With);

    // What a change to the patches could not do, for the page: the patches that cannot be on together (null: done).
    private static ClashTold Clash(Action change)
    {
        try
        {
            change();
            return null;
        }
        catch (GameData.PatchClashException ex)
        {
            return new ClashTold(ex.Patch.Id, ex.Patch.Name, ex.Patch.Label, ex.Places, ex.With.Select(w => (object)new { id = w.Id, name = w.Name, label = w.Label }).ToArray());
        }
    }

    // The steps told to the page: how much is done, what is being made.
    private Action<double, string> ToldSteps()
    {
        double last = -1;
        string lastStep = null;
        return (f, step) =>
        {
            if (f - last >= 0.02 || f >= 1 || step != lastStep)
            {
                last = f;
                lastStep = step;
                Tell("rom.progress", new { f, step });
            }
        };
    }

    /// <summary>
    /// A patch the player gave to a profile: in its list, on. The state, the patch's id; <c>clash</c>: it is in the list, off, these ones being on.
    /// </summary>
    private object AddPatch(Profile p, byte[] bytes, string name, string pick)
    {
        NotWhilePlayingProfile(p);
        var told = ToldSteps();
        told(0, "rom");
        GameData.PatchItem item = null;
        GameData.Entry hack = null;
        bool existed = false;
        var clash = Clash(() => item = GameData.AddPatch(p, bytes, name, pick, out hack, out existed, (f, _) => told(f * 0.8, "pictures")));
        told(0.8, "loading");
        if (hack != null && !File.Exists(hack.TitleClipPath))
            GameInstall.FilmTitle(hack, f => told(0.8 + f * 0.2, "loading"));
        told(1, "loading");
        ProfileStore.Reload();
        return new { state = State.Of(_playing, true), patched = true, id = item?.Id ?? clash?.Id, existed, name = item?.Name ?? hack?.Shown ?? clash?.Name, hack = hack != null, clash };
    }

    private object UseRom(Profile p, byte[] bytes, string name, string pick)
    {
        if (p != null)
            NotWhilePlayingProfile(p);
        // its steps for the player: the ROM read, the world, the pictures and the text, then the title filmed
        var Told = ToldSteps();
        Told(0, "rom");
        var e = GameData.Add(bytes, (f, what) =>
            Told(f * 0.8, what is "overworld" or "dungeons" or "music" ? "world" : what == null ? "rom" : "pictures"), out bool existed, name, pick);
        Told(0.8, "loading");
        GameInstall.FilmTitle(e, f => Told(0.8 + f * 0.2, "loading"));
        Told(1, "loading");
        if (p != null)
            GameData.Choose(p, e);
        ProfileStore.Reload();
        return new { state = State.Of(_playing, true), sha1 = e.Sha1, existed, name = e.Shown };
    }

    private object Play(Profile p, string replay = null)
    {
        if (_game is { HasExited: false })
            throw new InvalidOperationException("The game is running already.");
        _played = true;
        if (replay == null)
            ProfileStore.Select(p);
        string mode = GameSystem.Current.Name == "android" ? "stay" : LauncherSettings.Current.WhilePlaying;   // (a phone: the game covers it)
        bool comeBack = mode == "minimize";
        bool gameOpensIt = comeBack && GameSystem.Current.IsSteamDeck;   // hidden there: closed, and opened again by the game as it ends
        GameSystem.ListensToGame = mode != "close" && !gameOpensIt;
        var game = GameInstall.Play(p, out string problem, gameOpensIt, replay);
        if (game == null)
            throw new InvalidOperationException(problem);
        _game = game;
        _playing = p;
        var started = DateTime.UtcNow;
        if (mode == "close" || gameOpensIt)
        {
            _window.Close();   // the game goes on alone
            return State.Of(_playing, true);
        }
        if (comeBack)
            _window.Minimize();
        game.WhenOver(() =>
        {
            CrashReports.GameOver(p, started, game.ExitCode, game.LastWords);
            ProfileStore.TellOthers(p);
            _game = null;
            _playing = null;
            ProfileStore.Reload();
            if (comeBack)
                _window.Restore();
            Tell("state", State.Of(null, true));
            Tell("game.over", null);
        });
        ProfileStore.Reload();
        return State.Of(_playing, true);
    }

    private static void OpenFolder(string folder) => GameSystem.Current.OpenFolder(folder);
}
