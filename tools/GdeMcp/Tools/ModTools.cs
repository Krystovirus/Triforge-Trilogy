using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GdeMcp.Art;
using GdeMcp.Bridge;

namespace GdeMcp;

internal static class ModTools
{
    private static string Folder(string type) => type switch { "creature" => "Creatures", "effect" => "Effects", _ => "Spells" };
    private static string FileOf(string type, string id) => $"{Folder(type)}/{Project.Name(id, "The " + type)}.json";
    internal static string[] Names(string type) => Project.Files(Folder(type), "*.json").Select(Path.GetFileNameWithoutExtension).ToArray();
    internal static bool Has(string type, string id) => Project.Has(FileOf(type, id));
    internal static JsonObject Read(string type, string id) => Has(type, id) ? Project.ReadJson(FileOf(type, id)) : throw new ToolException($"There is no {type} \"{id}\" (there are: {string.Join(", ", Names(type))})");

    private static ICollection<string> There(string kind) => kind switch
    {
        "sprite" => SpriteTools.Names(), "sound" => EditorBridge.Sounds, "weapon" => EditorBridge.Weapons, _ => Names(kind),
    };

    // Written even when a name it uses is not made yet (an effect made after its creature): validate tells what is still missing.
    private static Answer Write(string type, Args a)
    {
        string id = a.Text("id");
        var said = a.Object("data");
        var now = a.Flag("merge") ? Read(type, id) : new JsonObject();
        foreach (var (k, v) in said) { if (v == null) now.Remove(k); else now[k] = v.DeepClone(); }
        var wrong = Schema.Check(type, now, id, _ => null).ToList();
        if (type == "spell" && ((string)now["name"] is not { Length: > 0 and <= 16 } n || !Regex.IsMatch(n, "^[A-Z0-9 ]+$"))) wrong.Add($"{id}.name: capitals, digits and spaces, 16 at most");
        if (wrong.Count > 0) throw new ToolException($"Not written, {wrong.Count} mistake(s):\n" + string.Join("\n", wrong));
        Project.WriteJson(FileOf(type, id), now);
        var later = Schema.Check(type, now, id, There);
        return $"Written: {FileOf(type, id)}" + (later.Count > 0 ? "\nStill missing:\n" + string.Join("\n", later) : "");
    }

    [Tool("creature_set", "Writes a creature: monster, boss, person or thing (guide, topic creatures): looks, health, phases with moves of steps, what it says.", Half = "mod")]
    [Arg("id", "string", "letters, digits, _")]
    [Arg("data", "object", "the creature")]
    [Arg("merge", "boolean?", "true: only what is given changes (null takes a field away)")]
    internal static Answer CreatureSet(Args a) => Write("creature", a);

    [Tool("effect_set", "Writes an effect: a shot, a puff of dust, an explosion, a wave (guide, topic effects). Creatures and spells use it by its id.", Half = "mod")]
    [Arg("id", "string", "letters, digits, _")]
    [Arg("data", "object", "the effect")]
    [Arg("merge", "boolean?", "true: only what is given changes")]
    internal static Answer EffectSet(Args a) => Write("effect", a);

    [Tool("spell_set", "Writes a spell: an item for the Y button that uses magic and throws effects (guide, topic effects).", Half = "mod")]
    [Arg("id", "string", "letters, digits, _")]
    [Arg("data", "object", "the spell")]
    [Arg("merge", "boolean?", "true: only what is given changes")]
    internal static Answer SpellSet(Args a) => Write("spell", a);

    [Tool("part_get", "Reads a creature, an effect or a spell.", ReadOnly = true, Half = "mod")]
    [Arg("type", "string", "", OneOf = new[] { "creature", "effect", "spell" })]
    [Arg("id", "string", "its id")]
    internal static Answer Get(Args a) => Read(a.Text("type"), a.Text("id")).ToJsonString(Project.Indented);

    [Tool("part_delete", "Takes a creature, an effect or a spell out of the project (project_undo brings it back). A creature's places go too.", Half = "mod")]
    [Arg("type", "string", "", OneOf = new[] { "creature", "effect", "spell" })]
    [Arg("id", "string", "its id")]
    internal static Answer Delete(Args a)
    {
        Project.Remove(FileOf(a.Text("type"), a.Text("id")));
        if (a.Text("type") == "creature") { var p = Project.About; var l = p["places"] as JsonArray ?? new(); foreach (var x in l.Where(x => (string)x["creature"] == a.Text("id")).ToList()) l.Remove(x); Project.WriteJson(Project.FileName, p); }
        return "Taken away.";
    }

    [Tool("place", "Puts a creature in a room or an area of the game, or on a map or in a room of a world of one's own (or takes it away): it is there each time Link comes in. Tiles of 16 pixels, as the pictures' grid numbers them.", Half = "mod")]
    [Arg("creature", "string", "its id")]
    [Arg("room", "string?", "hexadecimal; 128 and more: a room of one's own world")]
    [Arg("area", "string?", "hexadecimal")]
    [Arg("map", "any?", "a map of one's own world, its number or name (world_status)")]
    [Arg("x", "integer", "tile")]
    [Arg("y", "integer", "tile (its feet)")]
    [Arg("remove", "boolean?", "true: takes it away from there")]
    internal static Answer Place(Args a)
    {
        string c = a.Text("creature");
        if (!a.Flag("remove")) Read("creature", c);
        if (new[] { "room", "area", "map" }.Count(a.Has) != 1) throw new ToolException("Give room, area or map, one of them (game_list, maps, has the game's, world_status one's own world's).");
        string kind = a.Has("room") ? "room" : a.Has("area") ? "area" : "map";
        string own = kind == "map" ? a["map"].ToString().Trim() is var t && t.StartsWith("map:") ? t[4..].Trim() : t : null;
        if (own == "") throw new ToolException("map: its number or name (world_status)");
        int id = own != null ? 0 : ProjectTools.Hex(a.Text(kind), 0xfff), x = a.Int("x"), y = a.Int("y"), most = kind == "room" ? 31 : kind == "area" ? 63 : 255;
        if (kind == "area" && id > 0x7f) throw new ToolException($"the game has no {kind} {id:X}: game_list, maps, has them.");
        if (x < 0 || y < 0 || x > most || y > most) throw new ToolException($"x and y: 0 to {most}");
        var p = Project.About;
        if (p["places"] is not JsonArray l) p["places"] = l = new();
        var there = l.Where(o => (string)o["creature"] == c && (string)o[kind] is { } at && (own != null ? at.Equals(own, StringComparison.OrdinalIgnoreCase) : ProjectTools.Hex(at, 0xfff) == id) && (int)o["x"] == x && (int)o["y"] == y).ToList();
        foreach (var o in there) l.Remove(o);
        if (a.Flag("remove")) { if (there.Count == 0) throw new ToolException("It is not there: project_status lists the places."); }
        else l.Add(new JsonObject { ["creature"] = c, [kind] = own ?? id.ToString("X"), ["x"] = x, ["y"] = y });
        Project.WriteJson(Project.FileName, p);
        return $"{l.Count} place(s) now." + (own != null || kind == "room" && id > 0x127 ? " It is there only when the mod is played with that world: world_play with \"mod\": true tries both together." : "");
    }

    // ---------------------------------------------------------------- is it right?

    [Tool("validate", "Looks at the whole project: missing sprites, tags, effects; art the game cannot show; moves without a rest, a boss without phases... Errors stop mod_build.", ReadOnly = true, Half = "mod")]
    internal static Answer Validate(Args a)
    {
        var (bad, odd) = Look();
        return bad.Count + odd.Count == 0 ? "Nothing wrong." : (bad.Count > 0 ? $"{bad.Count} error(s):\n  {string.Join("\n  ", bad)}\n" : "No errors.\n") + (odd.Count > 0 ? $"{odd.Count} remark(s):\n  {string.Join("\n  ", odd)}" : "");
    }

    private static (List<string> Bad, List<string> Odd) Look()
    {
        var bad = new List<string>(); var odd = new List<string>();
        var art = new Dictionary<string, Drawing>();
        foreach (string s in SpriteTools.Names())
            try { art[s] = SpriteTools.Load(s); } catch (Exception e) when (e is FormatException or ToolException) { bad.Add($"sprite {s}: {e.Message}"); }
        foreach (var (s, d) in art)
        {
            if (d.W > 256 || d.H > 256) bad.Add($"sprite {s}: {d.W} x {d.H}, 256 a side at most");
            foreach (string m in Critic.Look(d).Where(m => m.StartsWith("empty") || m.StartsWith("touches") || m.Contains("every frame is the same") || m.StartsWith("Nothing"))) odd.Add($"sprite {s}: {m}");
        }
        var creatures = Names("creature").ToDictionary(n => n, n => Read("creature", n));
        var used = new HashSet<string>();
        foreach (var (id, c) in creatures)
        {
            bad.AddRange(Schema.Check("creature", c, id, There));
            if ((string)c["sprite"] is not { } sp) { bad.Add($"{id}: no sprite"); continue; }
            used.Add(sp);
            if (!art.TryGetValue(sp, out var d)) continue;
            string kind = (string)c["kind"] ?? "enemy";
            bool Tag(string t) => d.FindTag(t) != null || new[] { "_side", "_up", "_down" }.Any(x => d.FindTag(t + x) != null);
            if (d.Tags.Count == 0) bad.Add($"{id}: its sprite {sp} has no animation (tag)");
            foreach (string t in kind is "npc" or "prop" ? new[] { "idle" } : new[] { "idle", "walk", "hurt", "death" }) if (!Tag(t)) odd.Add($"{id}: its sprite has no \"{t}\"");
            if (kind == "npc" && !Tag("talk")) odd.Add($"{id}: no \"talk\" animation");
            if (kind == "npc" && c["talk"] is not JsonArray { Count: > 0 }) odd.Add($"{id}: a person who says nothing");
            var phases = c["phases"] as JsonArray ?? new();
            if (kind is "enemy" or "boss" && phases.Count == 0) odd.Add($"{id}: no phases: it stands there");
            if (kind == "boss" && phases.Count == 1) odd.Add($"{id}: a boss with one phase");
            double last = 2;
            foreach (var p in phases)
            {
                double below = (double?)p["below"] ?? 1;
                if (below >= last) bad.Add($"{id}: phases go from the healthiest down (\"below\" 1, 0.5, ...)");
                last = below;
                foreach (var m in p["moves"] as JsonArray ?? new()) if (m["steps"] is not JsonArray { Count: > 0 }) bad.Add($"{id}: a move without steps ({m["name"]})");
            }
            foreach (var step in Deep(c, "anim")) if (!Tag(step)) bad.Add($"{id}: its sprite has no animation \"{step}\"");
            foreach (var t in (c["talk"] as JsonArray ?? new()).OfType<JsonObject>())
            {
                if (t["ask"] != null && t["answers"] is not JsonArray { Count: 2 or 3 }) bad.Add($"{id}: a question needs 2 or 3 answers");
                if ((string)t["when"] is { } w && !Regex.IsMatch(w, "^(first|again|always|(flag|notflag|beaten):[A-Za-z0-9_]+)$")) bad.Add($"{id}: when \"{w}\" is not first, again, always, flag:NAME, notflag:NAME or beaten:CREATURE");
            }
            if (d.W < 12 || d.H < 12) odd.Add($"{id}: {d.W} x {d.H} is tiny beside Link (16 x 24)");
        }
        foreach (string id in Names("effect"))
        {
            var e = Read("effect", id);
            bad.AddRange(Schema.Check("effect", e, id, There));
            if ((string)e["sprite"] is not { } sp) { bad.Add($"effect {id}: no sprite"); continue; }
            if (used.Contains(sp)) bad.Add($"effect {id}: the sprite {sp} is a creature's too (it stands on its foot, an effect turns about its middle): give it its own");
            if (art.TryGetValue(sp, out var d))
            {
                if (d.Tags.Count == 0) bad.Add($"effect {id}: its sprite {sp} has no animation (tag)");
                if ((string)e["tag"] is { } t && d.FindTag(t) == null) bad.Add($"effect {id}: its sprite has no animation \"{t}\"");
            }
            bool Back(string at, HashSet<string> seen) => new[] { "trail", "end" }.Select(k => (string)Read("effect", at)[k]).Any(n => n == id || n != null && Has("effect", n) && seen.Add(n) && Back(n, seen));
            if (Back(id, new())) bad.Add($"effect {id}: its trail or end comes back to it");
        }
        foreach (string id in Names("spell"))
        {
            var s = Read("spell", id);
            bad.AddRange(Schema.Check("spell", s, id, There));
            if ((string)s["icon"] is not { } ic) bad.Add($"spell {id}: no icon");
            else if (art.TryGetValue(ic, out var d) && (d.W != 16 || d.H != 16)) bad.Add($"spell {id}: its icon {ic} is {d.W} x {d.H}, 16 x 16 is wanted");
            if ((string)s["given"] != "start" && !creatures.Values.Any(c => Deep(c, "spell").Contains(id))) odd.Add($"spell {id}: nobody gives it (\"given\": \"start\", or a gift)");
        }
        foreach (var p in Project.About["places"] as JsonArray ?? new()) if (!creatures.ContainsKey((string)p["creature"])) bad.Add($"place: there is no creature \"{p["creature"]}\"");
        return (bad, odd);
    }

    private static IEnumerable<string> Deep(JsonNode n, string key) => n switch
    {
        JsonObject o => o.SelectMany(k => k.Key == key && k.Value is JsonValue v ? new[] { (string)v } : Deep(k.Value, key)),
        JsonArray l => l.SelectMany(x => Deep(x, key)),
        _ => Array.Empty<string>(),
    };

    // ---------------------------------------------------------------- the mod

    internal static int Ticks(int ms) => Math.Max(1, (int)Math.Round(ms * 60 / 1000.0));

    internal static (int X, int Y) Foot(Drawing d, bool effect) =>
        d.Slices.FirstOrDefault(s => s.Name.Equals("foot", StringComparison.OrdinalIgnoreCase)) is { } f ? f.Pivot ?? (f.X, f.Y) : effect ? (d.W / 2, d.H / 2) : (d.W / 2, d.H);

    /// <summary>The project's files as the game reads them: each drawing a PNG sheet, everything else one gde.json.</summary>
    private static void Bake()
    {
        var (bad, _) = Look();
        if (bad.Count > 0) throw new ToolException($"Nothing was built: {bad.Count} error(s) to correct first (validate looks again):\n  " + string.Join("\n  ", bad));
        JsonObject All(string type) { var o = new JsonObject(); foreach (string n in Names(type)) o[n] = Read(type, n).DeepClone(); return o; }
        var (creatures, effects, spells) = (All("creature"), All("effect"), All("spell"));
        var used = creatures.Concat(effects).Select(x => (string)x.Value["sprite"]).Concat(spells.Select(s => (string)s.Value["icon"])).ToHashSet();
        var ofEffects = effects.Select(e => (string)e.Value["sprite"]).ToHashSet();
        var sprites = new JsonObject();
        string content = Project.PathOf("Content/gde");
        if (Directory.Exists(content)) foreach (string old in Directory.GetFiles(content, "*.png")) if (!used.Contains(Path.GetFileNameWithoutExtension(old))) File.Delete(old);
        foreach (string s in used.OrderBy(s => s, StringComparer.Ordinal))
        {
            var d = SpriteTools.Load(s);
            int per = Math.Min(d.Frames, Math.Max(1, 1024 / d.W)), rows = (d.Frames + per - 1) / per;
            var px = new uint[per * d.W * rows * d.H];
            for (int f = 0; f < d.Frames; f++) { var p = d.Frame(f); for (int y = 0; y < d.H; y++) Array.Copy(p, y * d.W, px, (f / per * d.H + y) * per * d.W + f % per * d.W, d.W); }
            Project.Made($"Content/gde/{s}.png", Png.Write(px, per * d.W, rows * d.H));
            var tags = new JsonObject();
            foreach (var t in d.Tags.Count > 0 ? d.Tags : new() { new() { Name = "still", From = 0, To = d.Frames - 1 } })
                tags[t.Name] = new JsonObject { ["frames"] = new JsonArray(Drawing.Order(t).Select(f => (JsonNode)f).ToArray()), ["times"] = new JsonArray(Drawing.Order(t).Select(f => (JsonNode)Ticks(d.Times[f])).ToArray()), ["once"] = t.Repeat > 0 };
            var foot = Foot(d, ofEffects.Contains(s));
            sprites[s] = new JsonObject { ["file"] = $"gde/{s}.png", ["w"] = d.W, ["h"] = d.H, ["footX"] = foot.X, ["footY"] = foot.Y, ["tags"] = tags };
        }
        var about = Project.About;
        Project.Made("Content/gde.json", Encoding.UTF8.GetBytes(new JsonObject { ["sprites"] = sprites, ["creatures"] = creatures, ["effects"] = effects, ["spells"] = spells, ["places"] = about["places"]?.DeepClone() ?? new JsonArray() }.ToJsonString(Rpc.Json)));
        foreach (string f in new[] { "GdeKit.cs", "GdeProbe.cs" })
            using (var s = typeof(ModTools).Assembly.GetManifestResourceStream(f)) { var ms = new MemoryStream(); s.CopyTo(ms); Project.Made("Kit/" + f, ms.ToArray()); }
        string Q(string k) => System.Text.Json.JsonSerializer.Serialize((string)about[k] ?? "", Rpc.Json);
        var v = Version.Parse((string)about["version"]);
        Project.Made($"{about["id"]}Mod.cs", Encoding.UTF8.GetBytes($$"""
            // Made by gde-mcp from gde.json: written over by the next build.
            using Triforge.Api;

            namespace {{about["id"]}};

            public sealed partial class {{about["id"]}}Mod : Mod
            {
                public override string Id => {{Q("id")}};
                public override string Name => {{Q("title")}};
                public override Version Version => new({{v.Major}}, {{v.Minor}}, {{Math.Max(0, v.Build)}});
                public override string Author => {{Q("author")}};
                public override string Description => {{Q("description")}};

                // written in the Code folder (code_set), or nowhere: then they are nothing
                partial void OnLoad(ModContext context);
                partial void OnLoadServer(ModServer server);

                public override void LoadServer(ModServer server) => OnLoadServer(server);

                public override void Load(ModContext context) { GdeKit.Kit.Load(context); OnLoad(context); }
            }

            """.Replace("\r\n", "\n")));
    }

    private static (int Exit, string Said) Run(IEnumerable<string> command, int seconds, string at)
    {
        var l = command.ToList();
        var p = new ProcessStartInfo(l[0]) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, WorkingDirectory = at, StandardOutputEncoding = Encoding.UTF8 };
        foreach (string a in l.Skip(1)) p.ArgumentList.Add(a);
        Process run;
        try { run = Process.Start(p); }
        catch (System.ComponentModel.Win32Exception e) { throw l[0] == "dotnet" ? Setup.Error(".NET") : new ToolException($"{l[0]} cannot be started: {e.Message} (the config's \"build\" and \"play\" name it: gde-mcp --check looks at them)"); }
        using (run)
        {
            run.StandardInput.Close();
            var o = run.StandardOutput.ReadToEndAsync(); var e = run.StandardError.ReadToEndAsync();
            if (!run.WaitForExit(seconds * 1000)) { run.Kill(true); throw new ToolException($"Stopped after {seconds} seconds: {string.Join(" ", l.Take(6))}. Try once more; if it happens again, ask for fewer frames, or look whether a window waits on the screen."); }
            return (run.ExitCode, o.GetAwaiter().GetResult() + e.GetAwaiter().GetResult());
        }
    }

    private static string GameFolder => Settings.Game is { } g && File.Exists(Path.Combine(g, "Triforge.Api.dll")) ? g : throw Setup.Error("game");

    private static string Build(bool test, bool pack)
    {
        Bake();
        string id = Project.Id;
        var args = Settings.BuildPrefix.Concat(new[]
        {
            "dotnet", pack ? "publish" : "build", Project.PathOf(id + ".csproj"), "-nologo", "-nodeReuse:false", "-v:m", "-clp:NoSummary", $"-p:TriforgeDir={GameFolder.TrimEnd('\\', '/')}{Path.DirectorySeparatorChar}",
            "-p:_TfNewer=false", $"-p:TriforgeModsDir={Project.PathOf(".triforge/Mods")}{Path.DirectorySeparatorChar}",
            "-p:_TfNoData=false",   // (the setup window is not wanted: the data is given at play)
            pack ? "-p:PublishProfile=Triforge" : "-c:Release", $"-p:GdeTest={(test ? "true" : "false")}",
        });
        Progress.Now("building the mod");
        var (exit, said) = Run(args, 600, Project.Folder);
        var lines = said.Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToList();
        if (exit == 75) throw new ToolException("The PC is busy (another build runs): nothing was built, try again later.");
        if (exit != 0 && !said.Contains("error CS")) Setup.Need(".NET");
        if (exit != 0) throw new ToolException($"The build failed ({exit}):\n" + string.Join("\n", (lines.Any(x => x.Contains("error")) ? lines.Where(x => x.Contains("error") || x.Contains("TFPACK")) : lines.TakeLast(15)).Take(20)));
        return string.Join("\n", lines.Where(x => x.Contains("warning CS") || x.Contains("TFPACK")).Take(10));
    }

    [Tool("mod_build", "Builds the mod: the drawings made into sheets, the code compiled against the game given at the start. When the person wants to play it or give it away: package true, which makes its one file (.tfmod). Without it only a build to see whether it compiles (play builds by itself).", Half = "mod")]
    [Arg("package", "boolean?", "true: the .tfmod, the file to play and to share")]
    internal static Answer BuildTool(Args a)
    {
        bool pack = a.Flag("package");
        string said = Build(false, pack);
        string at = Project.PathOf(pack ? ".triforge/Packages" : $".triforge/Mods/{Project.Id}");
        return $"Built.{(said == "" ? "" : "\n" + said)}\n" + (pack
            ? $"The mod's one file: {Directory.GetFiles(at, "*.tfmod").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault()}\nTo play it: Triforge's launcher, My mods, \"+ Add a .tfmod\", this file, then \"Install...\" into a profile. To share it: give this file away."
            : $"It compiles ({at}). This is not the file to play or to share: for that, mod_build with \"package\": true makes one .tfmod, which the launcher adds under My mods.");
    }

    [Tool("play", "Tries the mod in the real game (in a window, unless the config's \"play\" hides it) and SHOWS pictures of it: put Link somewhere, spawn creatures, force a boss's move, cast a spell, hold buttons; pictures at the frames asked for, and a GIF.", Half = "mod")]
    [Arg("at", "string", "where: r:ROOM:X:Y or a:AREA:X:Y, hexadecimal map, tiles (e.g. r:115:7:13)")]
    [Arg("do", "array?", "what happens, frames counted from when Link can walk: [\"10 spawn Kettlecrab 40 -20\", \"60 hp Boss 20\", \"90 hit Boss 5\", \"30 give Spell\", \"30 face right\", \"40 talk Snail\"]")]
    [Arg("force", "object?", "{ \"Boss\": \"slam\" }: the only move it picks")]
    [Arg("hold", "array?", "buttons: [\"20-40 right\", \"50-52 B\"] (A B X Y L R up down left right)")]
    [Arg("shots", "array?", "frames to take a picture of, 6 at most are shown")]
    [Arg("gif", "object?", "{ \"from\": 60, \"to\": 180, \"every\": 3, \"crop\": [x, y, w, h] in the game's pixels, \"name\": \"slam\" }")]
    [Arg("safe", "boolean?", "true: Link does not run out of hearts")]
    [Arg("kit", "string?", "what he carries, the game's TF_TESTKIT (default hearts=10;magic=128;sword=2;shield=2)")]
    internal static Answer Play(Args a)
    {
        Setup.Need("assets");
        string where = a.Text("at");
        if (!Regex.IsMatch(where, "^[ra]:[0-9A-Fa-f]{1,3}:[0-9]{1,2}:[0-9]{1,2}$")) throw new ToolException("at: r:ROOM:X:Y or a:AREA:X:Y, like r:115:7:13 (game_map shows a room with its tiles numbered).");
        if (!Regex.IsMatch(a.Text("kit", ""), @"^[A-Za-z0-9=;:,]*\z")) throw new ToolException("kit: name=number;name=number");
        if (a.Object("force") is { } fo && fo.Any(f => !Regex.IsMatch($"{f.Key}:{f.Value}", @"^[A-Za-z0-9_]+:[A-Za-z0-9_ ]+\z"))) throw new ToolException("force: { \"Boss\": \"move\" }");
        var does = Does(a);
        var shots = (a.List("shots") ?? new()).Select(s => (int)s).ToList();
        var film = new List<int>();
        var g = a.Object("gif");
        if (g != null)
        {
            int from = (int)g["from"], to = (int)g["to"], every = Math.Max(1, (int?)g["every"] ?? 3);
            if (from < 0 || to < from || to > 7200 || (to - from) / every >= 160) throw new ToolException("gif: frames 0 to 7200, 160 pictures at most");
            for (int f = from; f <= to; f += every) film.Add(f);
        }
        if (film.Count > 160) throw new ToolException($"a GIF of {film.Count} pictures: 160 at most");
        var wanted = shots.Concat(film).Distinct().OrderBy(f => f).ToList();
        if (wanted.Count == 0) wanted.Add(60);
        if (wanted[0] < 0 || wanted[^1] > 7200) throw new ToolException("frames are 0 to 7200");
        Build(true, false);

        string profile = Project.PathOf(".gde/profile"), mods = Path.Combine(profile, "Mods", Project.Id), pictures = Project.PathOf(".gde/shots");
        if (Directory.Exists(profile)) Directory.Delete(profile, true);
        if (Directory.Exists(pictures)) Directory.Delete(pictures, true);
        Directory.CreateDirectory(pictures);
        Directory.CreateDirectory(Path.Combine(profile, "saves"));
        CopyAll(Project.PathOf($".triforge/Mods/{Project.Id}"), mods);
        File.WriteAllText(Path.Combine(profile, "settings.json"), "{ \"display\": { \"fullscreen\": false, \"windowScale\": 2, \"aspectRatio\": \"4:3\" }, \"audio\": { \"volume\": 0 } }");

        // the run's first frame Link can walk in: known from the last one there, else found by a first run
        string readyFile = Project.PathOf(".gde/ready.json");
        var known = File.Exists(readyFile) ? JsonNode.Parse(File.ReadAllText(readyFile)) as JsonObject : new();
        string log = Path.Combine(profile, "Mods", "mods.log");
        List<string> common = new() { $"--TF_TESTHERE={where}:1", $"--TF_TESTKIT={a.Text("kit", "hearts=10;magic=128;sword=2;shield=2")}", "--TF_NOTOASTS=1", "--TF_NOAUDIO=1" };
        if (a.Flag("safe")) common.Add("--GDE_SAFE=1");
        if (does.Count > 0) common.Add("--GDE_DO=" + string.Join(";", does));
        if (a.Object("force") is { } force) common.Add("--GDE_FORCE=" + string.Join(";", force.Select(f => $"{f.Key}:{f.Value}")));
        int ready = (int?)known[where] ?? 0;
        for (int turn = 0; ; turn++)
        {
            var args = common.ToList();
            args.Add($"--TF_SHOT=-1,{(ready == 0 ? "1500" : string.Join(";", wanted.Select(f => f + ready)))},{pictures}");
            if (ready > 0 && a.List("hold") is { } hold) args.Add("--TF_HOLD=" + string.Join(";", hold.Select(h => Held((string)h, ready))));
            if (File.Exists(log)) File.Delete(log);
            Start(profile, args, 60 + wanted[^1] / 40);
            if (!File.Exists(log) && !File.Exists(Path.Combine(profile, "crash-report.txt"))) throw new ToolException(NotStarted);
            string l = File.Exists(log) ? File.ReadAllText(log) : "";
            var m = Regex.Match(l, @"gde: ready at game frame (\d+)");
            if (!m.Success)
                throw new ToolException("The game did not get there. Its log:\n" + string.Join("\n", l.Split('\n').Where(x => x.Contains("rror") || x.Contains("xception") || x.Contains(Project.Id)).TakeLast(12)) + (File.Exists(Path.Combine(profile, "crash-report.txt")) ? "\ncrash: " + string.Concat(File.ReadAllText(Path.Combine(profile, "crash-report.txt")).Take(600)) : ""));
            int found = int.Parse(m.Groups[1].Value);
            if (found == ready) break;
            if (turn == 2) throw new ToolException($"The game is not ready at the same frame twice ({ready}, then {found}): try again.");
            ready = found;
            known[where] = found;
            File.WriteAllText(readyFile, known.ToJsonString());
        }
        string text = File.ReadAllText(log);
        var said = text.Split('\n').Where(x => x.Contains("gde:") || x.Contains("rror") || x.Contains("xception")).Select(x => Regex.Replace(x.Trim(), @"^.*?\] (?=gde)", "")).ToList();
        var answer = new Answer();
        if (g != null)
        {
            var got = film.Select(f => Path.Combine(pictures, $"shot_{f + ready}.png")).Where(File.Exists).ToList();
            var frames = new List<(uint[], int)>();
            int gw = 0, gh = 0;
            foreach (string f in got)
            {
                var (px, w, h) = Picture(f);
                const int z = 2;
                var crop = (g["crop"] as JsonArray)?.Select(x => (int)x * z).ToArray() ?? new[] { 0, 0, w, h };
                (gw, gh) = (Math.Min(crop[2], w - crop[0]), Math.Min(crop[3], h - crop[1]));
                if (gw < 8 || gh < 8) throw new ToolException($"the crop is outside the picture ({w / z} x {h / z})");
                var c = new uint[gw * gh];
                for (int y = 0; y < gh; y++) Array.Copy(px, (crop[1] + y) * w + crop[0], c, y * gw, gw);
                frames.Add((c, 1000 * Math.Max(1, (int?)g["every"] ?? 3) / 60));
            }
            if (frames.Count > 0) answer.Text("GIF: " + Project.Scratch($"previews/play_{Project.Name((string)g["name"] ?? "run", "The GIF")}.gif", Gif.Write(frames, gw, gh)));
        }
        foreach (int f in shots.Take(6))
            if (Path.Combine(pictures, $"shot_{f + ready}.png") is var file && File.Exists(file)) { var (px, w, h) = Picture(file); var png = Png.Write(px, w, h); answer.Text($"frame {f}: {Project.Scratch($"previews/play_{f}.png", png)}").Picture(png); }
            else answer.Text($"frame {f}: no picture was made");
        return answer.Text($"The run's log (Kit.Clock counts from the start of the game, ready at {ready}):\n" + string.Join("\n", said.Take(60)));
    }

    /// <summary>The world the editor has open, tried in the game: the test's own copy of the data and its own profile; "mod": with the project's mod.</summary>
    internal static Answer PlayWorld(string root, List<string> editorArgs, Args a)
    {
        if (!Regex.IsMatch(a.Text("kit", ""), @"^[A-Za-z0-9=;:,]*\z")) throw new ToolException("kit: name=number;name=number");
        var shots = (a.List("shots") ?? new()).Select(s => (int)s).ToList();
        var film = new List<int>();
        var g = a.Object("gif");
        int every = 4;
        if (g != null)
        {
            int from = (int)g["from"], to = (int)g["to"];
            every = Math.Max(1, (int?)g["every"] ?? 4);
            if (from < 0 || to < from || to > 7200 || (to - from) / every >= 200) throw new ToolException("gif: frames 0 to 7200, 200 pictures at most");
            for (int f = from; f <= to; f += every) film.Add(f);
        }
        if (shots.Count == 0 && film.Count == 0) shots.Add(60);
        var wanted = shots.Concat(film).Distinct().OrderBy(f => f).ToList();
        if (wanted[0] < 0 || wanted[^1] > 7200) throw new ToolException("frames are 0 to 7200");
        string profile = Path.Combine(root, "profile"), data = Path.Combine(root, "data", "zelda3_assets.dat"), pictures = Path.Combine(root, "shots"), log = Path.Combine(profile, "testhere.log"), readyFile = Path.Combine(root, "ready.json");
        Directory.CreateDirectory(profile);
        File.WriteAllText(Path.Combine(profile, "settings.json"), $"{{ \"display\": {{ \"fullscreen\": false, \"windowScale\": 2, \"aspectRatio\": \"{(a.Flag("wide") ? "16:9" : "4:3")}\" }}, \"audio\": {{ \"volume\": 0 }} }}");
        if (Directory.Exists(pictures)) Directory.Delete(pictures, true);
        Directory.CreateDirectory(pictures);
        // (the place asked for, as the first frame Link can walk is the same there every time)
        string where = editorArgs.First(x => x.StartsWith("--TF_TESTHERE="))[14..];
        bool mod = a.Flag("mod");
        string mods = Path.Combine(profile, "Mods"), modLog = Path.Combine(mods, "mods.log");
        if (Directory.Exists(mods)) Directory.Delete(mods, true);
        var does = new List<string>();
        if (mod)
        {
            if (!Project.IsOpen) throw new ToolException("mod: no mod project is open (project_open).");
            does = Does(a);
            Build(true, false);
            CopyAll(Project.PathOf($".triforge/Mods/{Project.Id}"), Path.Combine(mods, Project.Id));
            where += "+mod";
        }
        else if (a.Has("do")) throw new ToolException("do: what a mod's creatures do, so only with \"mod\": true.");
        var known = File.Exists(readyFile) ? JsonNode.Parse(File.ReadAllText(readyFile)) as JsonObject : new();
        int ready = (int?)known[where] ?? 0;
        for (int turn = 0; ; turn++)
        {
            // each run a new file: the saves of the one before would be read at the title
            string saves = Path.Combine(profile, "saves");
            if (Directory.Exists(saves)) Directory.Delete(saves, true);
            var args = editorArgs.Where((x, i) => x.StartsWith("--TF_") && !(a.Has("kit") && x.StartsWith("--TF_TESTKIT="))).ToList();
            args.Add("--TF_NOAUDIO=1");
            if (does.Count > 0) args.Add("--GDE_DO=" + string.Join(";", does));
            if (mod && ready > 0) args.Add($"--GDE_FROM={ready}");
            if (a.Has("kit")) args.Add("--TF_TESTKIT=" + a.Text("kit"));
            args.Add($"--TF_SHOT=-1,{(ready == 0 ? "1500" : string.Join(";", wanted.Select(f => f + ready)))},{pictures}");
            if (ready > 0 && a.List("hold") is { } hold) args.Add("--TF_HOLD=" + string.Join(";", hold.Select(h => Held((string)h, ready))));
            if (File.Exists(log)) File.Delete(log);
            Start(profile, args, 60 + wanted[^1] / 40, data);
            string l = File.Exists(log) ? File.ReadAllText(log) : "", crash = Path.Combine(profile, "crash-report.txt");
            var m = Regex.Match(l, @"testhere: ready: .* at frame (\d+)");
            if (l == "" && !File.Exists(crash)) throw new ToolException(NotStarted);
            if (!m.Success) throw new ToolException("The game did not get there: look at its words below; world_check finds what is wrong in the world, and another place (map, x, y) shows whether it is this one.\n" + string.Join("\n", l.Split('\n').TakeLast(8)) + (File.Exists(crash) ? "\ncrash: " + string.Concat(File.ReadAllText(crash).Take(700)) : ""));
            int found = int.Parse(m.Groups[1].Value) + 45;   // (the loading picture has gone by then)
            if (found == ready) break;
            if (turn == 2) throw new ToolException($"The game is not ready at the same frame twice ({ready}, then {found}): try again.");
            known[where] = ready = found;
            File.WriteAllText(readyFile, known.ToJsonString());
        }
        var answer = new Answer();
        if (g != null)
        {
            var frames = new List<(uint[], int)>();
            int gw = 0, gh = 0;
            foreach (string f in film.Select(f => Path.Combine(pictures, $"shot_{f + ready}.png")).Where(File.Exists))
            {
                var (px, w, h) = a.Flag("wide") ? Png.Read(File.ReadAllBytes(f), solid: true) : Picture(f);
                (gw, gh) = (w, h);
                frames.Add((px, 1000 * every / 60));
            }
            if (frames.Count > 0) answer.Text("GIF: " + WorldHost.Keep($"previews/world_{Project.Name((string)g["name"] ?? "walk", "The GIF")}.gif", Gif.Write(frames, gw, gh)));
        }
        foreach (int f in shots.Take(8))
            if (Path.Combine(pictures, $"shot_{f + ready}.png") is var file && File.Exists(file))
            {
                var (px, w, h) = a.Flag("wide") ? Png.Read(File.ReadAllBytes(file), solid: true) : Picture(file);
                var png = Png.Write(px, w, h);
                answer.Text($"frame {f}: {WorldHost.Keep($"previews/world_{f}.png", png)}").Picture(png);
            }
            else answer.Text($"frame {f}: no picture was made");
        return answer.Text(string.Join("\n", File.ReadAllText(log).Split('\n').Where(x => x.Contains("ready") || x.Contains("failed") || x.Contains(" into ") || x.Contains("rror")).Take(20))
            + (mod && File.Exists(modLog) ? "\nThe mod: " + string.Join("\n", File.ReadAllText(modLog).Split('\n').Where(x => x.Contains("gde:") || x.Contains("rror") || x.Contains("xception")).Select(x => x.Trim()).Take(30)) : ""));
    }

    // what is asked to happen in a test, as the kit's probe reads it
    private static List<string> Does(Args a)
    {
        var does = (a.List("do") ?? new()).Select(d => (string)d).Select(d => Regex.IsMatch(d, "^[0-9]+ [a-z]+( [A-Za-z0-9_-]+)*$") ? d.Replace(' ', ':') : throw new ToolException($"do: \"{d}\" is not understood (\"10 spawn Kettlecrab 40 -20\")")).ToList();
        foreach (string d in does) if (d.Split(':') is { Length: > 2 } p && p[1] is "spawn" or "hp" or "hit" or "talk") Read("creature", d.Split(':')[2]);
        return does;
    }

    /// <summary>The game's picture (256 x 224, twice as big) without the window's black round it.</summary>
    private static (uint[] Px, int W, int H) Picture(string file)
    {
        var (px, w, h) = Png.Read(File.ReadAllBytes(file), solid: true);   // the game's shots have no alpha worth reading
        if (w < 512 || h < 448 || w == 512 && h == 448) return (px, w, h);
        var c = new uint[512 * 448];
        for (int y = 0; y < 448; y++) Array.Copy(px, ((h - 448) / 2 + y) * w + (w - 512) / 2, c, y * 512, 512);
        return (c, 512, 448);
    }

    private static string Held(string h, int ready)
    {
        var m = Regex.Match(h, @"^(\d+)-(\d+) ([A-Za-z+]+)$");
        if (!m.Success) throw new ToolException($"hold: \"{h}\" is not understood (\"20-40 right\")");
        int mask = m.Groups[3].Value.ToLowerInvariant().Split('+').Sum(b => b switch { "b" => 1, "y" => 2, "select" => 4, "start" => 8, "up" => 16, "down" => 32, "left" => 64, "right" => 128, "a" => 256, "x" => 512, "l" => 1024, "r" => 2048, _ => throw new ToolException($"no button \"{b}\"") });
        return $"{int.Parse(m.Groups[1].Value) + ready}-{int.Parse(m.Groups[2].Value) + ready}:{mask}";
    }

    private static string NotStarted => $"Triforge did not start. Is the one in {Settings.Game} open already? One copy per folder runs at a time: the person closes it, then this again.";

    /// <summary>The game run to its end. <paramref name="assets"/>: a world's (no mod project is needed then).</summary>
    private static void Start(string profile, List<string> args, int seconds, string assets = null)
    {
        string exe = Path.Combine(GameFolder, OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge"), at = assets == null ? Project.Folder : profile;
        if (!File.Exists(exe)) throw Setup.Error("game");
        assets ??= Settings.Assets;
        Progress.Now("the game runs");
        var line = Settings.PlayCommand != null
            ? Settings.PlayCommand.Select(w => w.Replace("{exe}", exe).Replace("{profile}", profile).Replace("{assets}", assets).Replace("{seconds}", $"{seconds}")).Concat(args)
            : new[] { exe, "--profile", profile, "--assets", assets }.Concat(args);
        var (exit, said) = Run(line, seconds + 700, at);
        if (exit == 75) throw new ToolException("The PC is busy (another build or game runs): nothing was run, try again later.\n" + said.Trim());
        if (exit != 0 && said.Contains("refused")) throw new ToolException(said.Trim());
    }

    private static void CopyAll(string from, string to)
    {
        foreach (string f in Directory.GetFiles(from, "*", SearchOption.AllDirectories)) { string t = Path.Combine(to, Path.GetRelativePath(from, f)); Directory.CreateDirectory(Path.GetDirectoryName(t)); File.Copy(f, t, true); }
    }

    // ---------------------------------------------------------------- the GD Editor

    [Tool("editor_export", "Puts a creature's looks into a GD Editor project (a folder with zelda3_assets.dat under the server's root, or in the config's \"folders\"): an enemy of that project's own, with the rules of a game creature, to place and change in the editor. Its moves, talk and effects stay in the mod: the editor has no place for them.", Half = "mod")]
    [Arg("creature", "string", "its id")]
    [Arg("editorProject", "string", "the editor project's folder, from the root")]
    [Arg("like", "string", "the game creature whose behaviour it has there, hexadecimal (game_list, sprites)")]
    [Arg("placeAt", "string?", "r:ROOM:X:Y or a:AREA:X:Y where the map has that creature: it is this one there")]
    internal static Answer EditorExport(Args a)
    {
        string id = a.Text("creature"), folder = Project.Known(a.Text("editorProject")), data = Path.Combine(folder, "zelda3_assets.dat");
        if (!File.Exists(data)) throw new ToolException($"{folder} is not a project of the editor (no zelda3_assets.dat in it).");
        WorldTools.Free(folder);
        if (a.Text("placeAt") is { } at && !Regex.IsMatch(at, "^[ra]:[0-9A-F]{1,3}:[0-9]{1,2}:[0-9]{1,2}$")) throw new ToolException("placeAt: r:ROOM:X:Y or a:AREA:X:Y");
        var c = Read("creature", id);
        var d = SpriteTools.Load((string)c["sprite"]);
        if (d.W > 128 || d.H > 128) throw new ToolException($"{d.W} x {d.H}: the editor takes 128 a side at most");
        // what the editor's code is about to write over is kept
        string keep = Project.PathOf($".gde/editor-backup/{DateTime.Now:yyyyMMdd-HHmmss}");
        foreach (string f in Directory.GetFiles(folder, "zelda3_database.json").Concat(Directory.Exists(Path.Combine(folder, "zelda3_database")) ? Directory.GetFiles(Path.Combine(folder, "zelda3_database")) : Array.Empty<string>()))
        { string t = Path.Combine(keep, Path.GetRelativePath(folder, f)); Directory.CreateDirectory(Path.GetDirectoryName(t)); File.Copy(f, t, true); }
        var foot = Foot(d, false);
        var look = new EditorBridge.Look(d.W, d.H, foot.X, foot.Y, Enumerable.Range(0, d.Frames).Select(f => d.Frame(f)).ToList(),
            d.Tags.Select(t => (t.Name, Drawing.Order(t).ToArray(), Drawing.Order(t).Select(f => Ticks(d.Times[f])).ToArray())).ToList(), (d.FindTag("walk") ?? d.FindTag("idle") ?? d.Tags[0]).Name);
        string name = (string)c["name"] ?? id;
        int n = EditorBridge.Put(data, name, ProjectTools.Hex(a.Text("like")), Math.Max(1, (int?)c["health"] ?? 4), (int?)c["damage"] ?? 1, look, a.Text("placeAt"));
        // read again by the editor's own code: the same pictures?
        var back = EditorBridge.Get(data, n) ?? throw new ToolException("The editor does not find it again: what was there before is in the project's .gde/editor-backup.");
        bool same = back.W == look.W && back.H == look.H && back.Pictures.Count == look.Pictures.Count && back.Pictures.Zip(look.Pictures).All(p => p.First.AsSpan().SequenceEqual(p.Second)) && back.Animations.Count == look.Animations.Count;
        return $"\"{name}\" is the project's own creature #{n} (Sprites tab). Read back by the editor's code: {(same ? "the same pictures and animations" : "NOT the same")}, {back.Pictures.Count} frames, {string.Join(", ", back.Animations.Select(x => x.Name))}.\nWhat was there before: {(Directory.Exists(keep) ? keep : "nothing")}";
    }
}
