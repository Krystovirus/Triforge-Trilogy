using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GdeMcp.Art;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace GdeMcp;

/// <summary>The person's own files: music, sounds and pictures brought into a world; their own C# in a mod.</summary>
internal static class FileTools
{
    private static MainWindow W => WorldHost.W;

    [Tool("file_add", "Puts the person's own file into the world: music or a sound in place of the game's, an item's picture, the title screen, a picture or music for events. Without file: what is there now and where it is used.", World = true)]
    [Arg("kind", "string", "what", OneOf = new[] { "music", "sound", "item", "title", "event_picture", "event_music" })]
    [Arg("for", "string?", "music: the track (\"Light World\"); sound: the sound (\"Door open\"); item: one of your own items or the game's; event_...: the name events call it by (default: the file's)")]
    [Arg("file", "string?", "the file, under the server's root: .ogg, .mp3, .wav; pictures .png")]
    [Arg("volume", "integer?", "music, sound: percent of the file's own, 0 to 200")]
    [Arg("loop", "number?", "music: the second it goes back to at its end (default: the file's own mark, or its start); -1: plays once")]
    [Arg("remove", "boolean?", "true: the game's own back")]
    internal static Answer Add(Args a)
    {
        string kind = a.Text("kind");
        bool gone = a.Flag("remove");
        if (gone && a.Has("file")) throw new ToolException("file or remove, one of them");
        string file = a.Has("file") ? Given(a.Text("file"), kind is "music" or "sound" or "event_music" ? new[] { ".ogg", ".mp3", ".wav" } : new[] { ".png" }) : null;
        var g = WorldHost.Run(() => W.RemoteDatabase());
        return kind switch
        {
            "music" or "sound" => Sound(a, g, kind == "music", file, gone),
            "item" => Item(a, g, file, gone),
            "title" => Title(g, file, gone),
            _ => ForEvents(a, kind == "event_picture", file, gone),
        };
    }

    private static string Given(string path, string[] kinds)
    {
        string full = Project.InsideRoot(path), ext = Path.GetExtension(full).ToLowerInvariant();
        if (!File.Exists(full)) throw new ToolException($"There is no file {full}. A file from elsewhere on the computer: the person copies it under {Settings.Root} first.");
        if (!kinds.Contains(ext)) throw new ToolException($"{Path.GetFileName(full)}: the editor takes {string.Join(", ", kinds)} here, not {(ext == "" ? "a file without ending" : ext)}. Convert it first.");
        if (new FileInfo(full).Length > 64 << 20) throw new ToolException("more than 64 MB");
        return full;
    }

    // its own copy until the world is saved (then the editor keeps it beside the game data)
    private static string Keep(string name, byte[] bytes) => WorldHost.Keep($"given/{Guid.NewGuid():N}/{name}", bytes);

    private static string Heard(string file)
    {
        var s = WorldHost.Run(() => SoundPreview.MakeFile(file, 1200, 1));
        if (s == null || s.Length < 2) throw new ToolException($"{Path.GetFileName(file)} cannot be played: it is broken, or not what its ending says. Save it again as OGG, MP3 or WAV (16 bit).");
        double most = 0, sum = 0;
        foreach (short v in s) { most = Math.Max(most, Math.Abs((double)v)); sum += (double)v * v; }
        if (!SoundPreview.Loud(s)) throw new ToolException($"{Path.GetFileName(file)} is silent.");
        double loud = 20 * Math.Log10(Math.Sqrt(sum / s.Length) / 32768);
        return $"{s.Length / 64000.0:0.0} seconds, loudness {loud:0} dB{(most >= 32760 ? ", at full scale (may crackle)" : "")}{(loud < -32 ? ", quiet: volume up to 200" : "")}";
    }

    private static (int Id, string Name) One(List<(int Id, string Name)> all, string want, string what)
    {
        static string Plain(string s) => Regex.Replace(s, "[^A-Za-z0-9]", "").ToLowerInvariant();
        if (want == null) throw new ToolException($"for: which {what}? {string.Join(", ", all.Select(x => x.Name))}");
        var hit = all.Where(x => Plain(x.Name) == Plain(want)).ToList();
        if (hit.Count == 0) hit = all.Where(x => Plain(x.Name).Contains(Plain(want))).ToList();
        return hit.Count == 1 ? hit[0] : throw new ToolException($"{(hit.Count == 0 ? $"No {what}" : $"More than one {what}")} \"{want}\": {string.Join(", ", (hit.Count == 0 ? all : hit).Select(x => x.Name))}");
    }

    private static IEnumerable<string> Playing(Func<EventCommand, bool> which) => W.RemoteBook.Events.Where(e => e.Pages.Any(p => p.Commands.Any(which))).Select(e => $"event {e.Id} \"{e.Name}\" on {e.Map}")
        .Concat(W.RemoteBook.Common.Where(c => c.Commands.Any(which)).Select(c => $"common event \"{c.Name}\""));

    private static string Used(IEnumerable<string> l, string none) => l.Take(13).ToList() is { Count: > 0 } u ? $"used by {string.Join(", ", u.Take(12))}{(u.Count > 12 ? "..." : "")}" : none;

    private static Answer Sound(Args a, GameSprites g, bool music, string file, bool gone)
    {
        var all = music ? DatabaseWindow.Tracks : Enum.GetValues<SoundEffect>().Select(e => ((int)e, Triforge.Editor.Engine.Events.Words(e.ToString()))).DistinctBy(e => e.Item1).OrderBy(e => e.Item1).ToList();
        var volumes = music ? g.More.MusicVolumes : g.More.SoundVolumes;
        string Where(int id) => music ? Used(W.World.Maps.Where(m => m.Music == id).Select(m => $"map {m.Id} \"{m.Name}\"").Concat(Playing(c => c.Op == "music" && c.Arg(0) == id)), "no map or event of this world asks for it (the game itself may): map_set \"music\" gives it to a map")
            : Used(Playing(c => c.Op == "sound" && c.Arg(0) == id), "no event asks for it: it is heard where the game plays it");
        string Now(int id) => $"{all.First(x => x.Item1 == id).Item2}: {(music ? g.Music.TryGetValue(id, out var m) ? Path.GetFileName(m.File) + (m.Loop is { } l ? l < 0 ? ", plays once" : $", loops from {l:0.##} s" : "") : "the game's own" : g.Sounds.TryGetValue(id, out var f) ? Path.GetFileName(f) : "the game's own")}{(volumes.TryGetValue(id, out int v) ? $", volume {v} %" : "")}";
        if (file == null && !gone && !a.Has("for"))
        {
            var own = music ? g.Music.Keys : (IEnumerable<int>)g.Sounds.Keys;
            return $"{(own.Any() ? "Own files: " + string.Join("; ", own.Order().Select(i => $"{Now(i)}, {Where(i)}")) : "No file of one's own yet.")}\nThere are: {string.Join(", ", all.Select(x => x.Item2))}";
        }
        var (id, name) = One(all, a.Text("for"), music ? "track" : "sound");
        bool has = music ? g.Music.ContainsKey(id) : g.Sounds.ContainsKey(id);
        bool tune = a.Has("volume") || a.Has("loop");
        if (file == null && !gone && !tune) return $"{Now(id)}; {Where(id)}";
        if (gone && !has) throw new ToolException($"{name} is the game's own already.");
        if (file == null && !gone && !has) throw new ToolException($"volume and loop are of a file of one's own: {name} has none yet (give file).");
        if (a.Has("loop") && !music) throw new ToolException("loop is for music: a sound plays once.");
        if (a.Has("volume") && a.Int("volume") is < 0 or > 200) throw new ToolException("volume: 0 to 200");
        string heard = "";
        if (file != null) { heard = Heard(file); file = Keep(Path.GetFileName(file), File.ReadAllBytes(file)); }
        WorldHost.Run(() => W.RemoteDatabaseChange(gone ? $"{name}: the game's own again" : $"{name} from a file", d =>
        {
            var vol = music ? d.More.MusicVolumes : d.More.SoundVolumes;
            if (gone) { if (music) d.Music.Remove(id); else d.Sounds.Remove(id); vol.Remove(id); return Task.CompletedTask; }
            if (music) { var was = d.Music.GetValueOrDefault(id); d.Music[id] = (file ?? was.File, a.Has("loop") ? a.Number("loop") : was.Loop); }
            else if (file != null) d.Sounds[id] = file;
            if (a.Has("volume")) { if (a.Int("volume") == 100) vol.Remove(id); else vol[id] = a.Int("volume"); }
            return Task.CompletedTask;
        }));
        g = WorldHost.Run(() => W.RemoteDatabase());
        volumes = music ? g.More.MusicVolumes : g.More.SoundVolumes;
        return $"{Now(id)}{(heard == "" ? "" : $" ({heard})")}; {Where(id)}.\nOne step of world_undo; world_save keeps the file with the world, world_play has it in the game.";
    }

    private static (uint[] Px, int W, int H) Picture(string file)
    {
        try { return Art.Png.Read(File.ReadAllBytes(file)); }
        catch (Exception e) when (e is not ToolException) { throw new ToolException($"{Path.GetFileName(file)} is no PNG that can be read: {e.Message}"); }
    }

    private static Answer Item(Args a, GameSprites g, string file, bool gone)
    {
        var own = g.More.OwnItems.Select(o => (Id: o.Id, Name: o.Name)).ToList();
        string add = "An item of one's own is made with data_set (part \"database\", path \"ownItems/-\", value {\"id\": a new number, \"name\": ...}) or on the editor's Items page.";
        if (!a.Has("for")) return $"Own items: {(own.Count == 0 ? "none" : string.Join(", ", g.More.OwnItems.Select(o => $"{o.Name}{(o.Icon != null ? " (own picture)" : "")}")))}. {add}\nThe game's with an own picture (held up as Link gets it): {string.Join(", ", g.More.ItemPictures.Keys.Order().Select(People.ItemName).DefaultIfEmpty("none"))}";
        string want = a.Text("for");
        int mine = own.FindIndex(o => o.Name.Equals(want, StringComparison.OrdinalIgnoreCase));
        int id = mine >= 0 ? own[mine].Id : One(Enumerable.Range(0, People.ReceiptMessages.Length).Select(i => (i, People.ItemName(i))).Where(x => !string.IsNullOrEmpty(x.Item2)).Concat(own.Select(o => (-o.Id, o.Name))).ToList(), want, "item").Id;
        if (mine < 0 && id < 0) { mine = own.FindIndex(o => o.Id == -id); id = -id; }
        string name = mine >= 0 ? own[mine].Name : People.ItemName(id);
        if (file == null && !gone) return $"{name}: {((mine >= 0 ? g.More.OwnItems[mine].Icon : g.More.ItemPictures.GetValueOrDefault(id)) is { } p ? "a picture of one's own, " + Path.GetFileName(p) : "the game's own picture")}";
        string said = "";
        if (file != null)
        {
            var (px, w, h) = Picture(file);
            if (mine >= 0)
            {
                // as the editor's Import does: made to fit its 16 x 16
                px = DatabaseWindow.FitItemIcon(Triforge.Editor.Controls.Png.Read(file).Px, w, h);
                string to = Keep("icon.png", []);
                Triforge.Editor.Controls.Png.Write(to, px, 16, 16);
                said = $" from {w} x {h} pixels{(w == 16 && h == 16 ? "" : ", made to fit 16 x 16 (draw it at that size for clean edges)")}";
                file = to;
            }
            else { said = $", {w} x {h} pixels{(Math.Max(w, h) > 16 ? " (the game's are 16 x 16: this one is held up bigger)" : "")}"; file = Keep(Path.GetFileName(file), File.ReadAllBytes(file)); }
        }
        WorldHost.Run(() => W.RemoteDatabaseChange($"{name}: {(gone ? "the game's picture again" : "an own picture")}", d =>
        {
            if (mine >= 0) d.More.OwnItems[mine].Icon = file;
            else if (file == null) { if (!d.More.ItemPictures.Remove(id)) throw new ToolException($"{name} has the game's own picture already."); }
            else d.More.ItemPictures[id] = file;
            return Task.CompletedTask;
        }));
        return $"{name}: {(gone ? "the game's own picture again" : "the picture is in" + said)}; shown {(mine >= 0 ? "in the menu and as Link gets it" : "as Link gets it")}. One step of world_undo.";
    }

    private static Answer Title(GameSprites g, string file, bool gone)
    {
        string Now(GameSprites d) => d.More.TitleMode switch { "picture" => $"a picture, {Path.GetFileName(d.More.TitlePicture)}", "simple" => "the project's name on a plain screen", "game" => "the game's own", _ => "the usual one (a game of one's own: its name; the game changed: the game's)" };
        if (file == null && !gone) return "The title screen: " + Now(g);
        string said = "";
        if (file != null)
        {
            var (_, w, h) = Picture(file);
            said = $" ({w} x {h} pixels{(w == 256 && h == 224 ? "" : Math.Abs(w * 224.0 / (h * 256.0) - 1) < 0.02 ? "" : ": the screen is 256 x 224, another shape leaves edges or is cut")})";
            file = Keep("title.png", File.ReadAllBytes(file));
        }
        WorldHost.Run(() => W.RemoteDatabaseChange(gone ? "The usual title screen" : "A title picture", d => { d.More.TitlePicture = file; d.More.TitleMode = gone ? "" : "picture"; return Task.CompletedTask; }));
        return $"The title screen: {Now(WorldHost.Run(() => W.RemoteDatabase()))}{said}. One step of world_undo; seen in a game started from its title, not in world_play.";
    }

    private static Answer ForEvents(Args a, bool picture, string file, bool gone)
    {
        string sub = picture ? "pictures" : "music", op = picture ? "picture" : "musicfile", ext = file == null ? null : Path.GetExtension(file).ToLowerInvariant();
        string Where(string n) => Used(Playing(c => c.Op == op && string.Equals(c.T, n, StringComparison.OrdinalIgnoreCase)), $"no event shows it yet: event_set with the command \"{op}\" (event_commands says how)");
        var there = W.EventFiles.Keys.Where(k => k.StartsWith(sub + "/")).Select(k => k[(sub.Length + 1)..]).ToList();
        string dir = Path.Combine(W.RemoteFolder, GameDatabase.PicturesFolder, sub);
        if (Directory.Exists(dir)) there = there.Union(Directory.GetFiles(dir).Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase).ToList();
        if (file == null && !gone) return there.Count == 0 ? "None yet." : string.Join("\n", there.Select(n => $"{n}: {Where(n)}"));
        string name = a.Text("for") ?? (file == null ? throw new ToolException("for: which one to take out?") : Path.GetFileName(file));
        if (Path.GetExtension(name) == "" && ext != null) name += ext;
        if (!Regex.IsMatch(name, @"^[A-Za-z0-9_\- ().]{1,60}\z") || name.Contains("..") || ext != null && !name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) throw new ToolException($"for: a plain name{(ext == null ? "" : " ending in " + ext)}, letters, digits, spaces, _ and -");
        if (gone)
        {
            if (!there.Contains(name, StringComparer.OrdinalIgnoreCase)) throw new ToolException($"There is no {name}: {string.Join(", ", there.DefaultIfEmpty("none"))}");
            if (Playing(c => c.Op == op && string.Equals(c.T, name, StringComparison.OrdinalIgnoreCase)).Any()) throw new ToolException($"{name} is {Where(name)}: change that first.");
            W.EventFiles.Remove(sub + "/" + name);
            string at = Path.Combine(dir, name);
            if (File.Exists(at)) { WorldHost.Keep($"given/removed/{name}", File.ReadAllBytes(at)); File.Delete(at); }
            return $"{name} is out.";
        }
        string said;
        if (picture) { var (_, w, h) = Picture(file); said = $"{w} x {h} pixels (the screen is 256 x 224)"; } else said = Heard(file);
        bool again = there.Contains(name, StringComparer.OrdinalIgnoreCase);
        W.EventFiles[sub + "/" + name] = File.ReadAllBytes(file);
        return $"{name}: {said}; {(again ? "in place of the one of that name; " : "")}{Where(name)}.\nIt is written with the next world_save (not a step of world_undo: remove takes it out).";
    }

    // ---------------------------------------------------------------- the person's own C#

    private const string CodeFolder = "Code";

    private static string CodeAt(string file)
    {
        string n = (file ?? "").Replace('\\', '/');
        if (n.StartsWith(CodeFolder + "/", StringComparison.OrdinalIgnoreCase)) n = n[(CodeFolder.Length + 1)..];
        if (!Regex.IsMatch(n, @"^([A-Za-z0-9_]+/){0,3}[A-Za-z0-9_]+(\.[A-Za-z0-9_]+)*\.cs\z")) throw new ToolException($"file: a .cs file of the mod's Code folder, like \"Rules.cs\" or \"Magic/Frost.cs\", not \"{file}\". The others are written by this server: {Project.Id}Mod.cs, Kit/GdeKit.cs and Kit/GdeProbe.cs (again at every build), {Project.Id}.csproj.");
        return CodeFolder + "/" + n;
    }

    private static List<string> CodeFiles() => Directory.Exists(Project.PathOf(CodeFolder)) ? Directory.GetFiles(Project.PathOf(CodeFolder), "*.cs", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Project.Folder, f).Replace('\\', '/')).Order().ToList() : new();

    [Tool("code_get", "The mod's own C# (its Code folder): the files there are, or one of them with its lines numbered. With none yet: how to begin, and where the game's API is described.", ReadOnly = true, Half = "mod")]
    [Arg("file", "string?", "\"Rules.cs\"")]
    internal static Answer CodeGet(Args a)
    {
        if (a.Has("file")) return string.Join("\n", Encoding.UTF8.GetString(Project.Read(CodeAt(a.Text("file")))).TrimStart('\uFEFF').TrimEnd().Split('\n').Select((l, i) => $"{i + 1,4}  {l.TrimEnd('\r')}"));
        string id = Project.Id;
        var l = CodeFiles();
        string docs = Settings.Repo is { } r && Directory.Exists(Path.Combine(r, "docs")) ? Path.Combine(r, "docs").Replace('\\', '/') : null;
        string xml = Settings.Game is { } g && File.Exists(Path.Combine(g, "Triforge.Api.xml")) ? Path.Combine(g, "Triforge.Api.xml").Replace('\\', '/') : null;
        return $"Own code: {(l.Count == 0 ? "none yet" : string.Join(", ", l.Select(f => $"{f} ({File.ReadAllLines(Project.PathOf(f)).Length} lines)")))}\n" + $$"""
            It reaches the whole game through Triforge.Api (Game.Link, Game.World, Game.Events, Game.Items, Game.Sprites, Game.Sound...), nothing else of it.
            Described in: {{(docs == null ? "docs/MODDING-API.md of the Triforge repository" : $"{docs}/MODDING-API.md (explained), {docs}/api/Triforge.Api.md (every member; search it)")}}{{(xml == null ? "" : $", {xml}")}}
            {{(l.Count > 0 ? "mod_build compiles it; play shows it." : $$"""
            It begins in OnLoad, which the mod calls once after its creatures are in. One file has it:

            using Triforge.Api;

            namespace {{id}};

            public sealed partial class {{id}}Mod
            {
                partial void OnLoad(ModContext context)
                {
                    // cut grass gives a rupee
                    Game.Events.World.TerrainBroken.Subscribe(e => { if (e.Kind == Terrain.Grass) Game.Link.Rupees++; });
                }
            }
            """)}}
            """.Replace("\r\n", "\n");
    }

    [Tool("code_set", "Writes the mod's own C# (its Code folder), for what no other tool can do: rules, items, menus, anything of Triforge.Api (code_get says how to begin). A whole file, or a part of one. Then mod_build tells the compiler's errors by file and line. project_undo takes it back.", Half = "mod")]
    [Arg("file", "string", "\"Rules.cs\"")]
    [Arg("text", "string?", "the whole file's text")]
    [Arg("replace", "string?", "instead: a piece that is in it once ...")]
    [Arg("with", "string?", "... and what stands there then")]
    [Arg("remove", "boolean?", "true: deletes the file")]
    internal static Answer CodeSet(Args a)
    {
        string file = CodeAt(a.Text("file"));
        if (new[] { a.Has("text"), a.Has("replace"), a.Flag("remove") }.Count(x => x) != 1) throw new ToolException("one of text, replace (with \"with\") or remove");
        if (a.Flag("remove")) { Project.Remove(file); return $"{file} is deleted. project_undo brings it back."; }
        string text = a.Text("text");
        if (a.Has("replace"))
        {
            string was = Encoding.UTF8.GetString(Project.Read(file)).TrimStart('\uFEFF').Replace("\r\n", "\n"), piece = a.Text("replace").Replace("\r\n", "\n");
            int n = piece == "" ? 0 : was.Split(piece).Length - 1;
            if (n != 1) throw new ToolException($"replace: that piece is {(n == 0 ? "not in" : $"{n} times in")} {file} (code_get shows it)");
            text = was.Replace(piece, a.Text("with", "").Replace("\r\n", "\n"));
        }
        if (text.Length > 400_000) throw new ToolException("more than 400000 characters: make several files");
        Project.Write(file, new UTF8Encoding(false).GetBytes(text.EndsWith('\n') ? text : text + "\n"));
        return $"{file}: {text.TrimEnd().Split('\n').Length} lines. Next: mod_build.";
    }
}
