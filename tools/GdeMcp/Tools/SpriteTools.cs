using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json.Nodes;
using GdeMcp.Art;

namespace GdeMcp;

internal static class SpriteTools
{
    internal static string FileOf(string name) => $"Art/{Project.Name(name, "The sprite")}.aseprite";
    internal static Drawing Load(string name)
    {
        string f = FileOf(name);
        if (!Project.Has(f)) throw new ToolException($"There is no sprite \"{name}\" (there are: {string.Join(", ", Names())})");
        return Drawing.Load(Project.Read(f));
    }
    internal static string[] Names() => Project.Files("Art", "*.aseprite").Select(Path.GetFileNameWithoutExtension).ToArray();
    private static void Save(string name, Drawing d) => Project.Write(FileOf(name), d.Save());

    private static string Lost(Drawing d) => d.Lost.Count == 0 ? "" : "\nNot kept from the artist's file (the old file is in the history): " + string.Join("; ", d.Lost);

    [Tool("sprite_create", "Makes a new, empty drawing (Art/NAME.aseprite, opened by Aseprite too): its size, palette ramps, layers and frames in named animations. A creature stands on the canvas's bottom row, in the middle.")]
    [Arg("name", "string", "letters, digits, _")]
    [Arg("width", "integer", "canvas, pixels: an enemy 24-40, a boss 64-128, an effect 16-48, a spell's icon 16")]
    [Arg("height", "integer", "canvas, pixels")]
    [Arg("ramps", "object?", "palette: { \"copper\": [\"#2A1210\", ..., lightest] , \"eye\": \"#FFFFFF\" }: each list a ramp from dark to light, used as copper.0, copper.1...; 4-6 colours each, dark ones shifted to blue or purple, light ones to yellow")]
    [Arg("layers", "array?", "names, the back first; default [\"body\"]")]
    [Arg("tags", "array?", "animations: [{ \"name\": \"idle\", \"frames\": 4, \"ms\": 160, \"times\": [..], \"once\": false }]. A creature: idle, walk, attack..., hurt, death (once); an npc: idle, talk, fidget; a boss also sleep")]
    internal static Answer Create(Args a)
    {
        string name = a.Text("name");
        if (Project.Has(FileOf(name))) throw new ToolException($"\"{name}\" is there already: sprite_draw changes it, sprite_delete takes it away.");
        int w = a.Int("width"), h = a.Int("height");
        if (w is < 4 or > 256 || h is < 4 or > 256) throw new ToolException("a canvas is 4 to 256 pixels a side");
        var d = new Drawing(w, h);
        foreach (var l in a.List("layers")?.Select(x => (string)x) ?? new[] { "body" }) d.Layers.Add(new() { Name = l, Cels = Array.Empty<uint[]>() });
        if (a.Object("ramps") is { } r) SetRamps(d, r);
        if (a.List("tags") is { } tags) foreach (var t in tags) AddTag(d, t as JsonObject);
        if (d.Frames == 0) d.AddFrame(0, 100);
        Save(name, d);
        return Describe(name, d);
    }

    private static void AddTag(Drawing d, JsonObject t)
    {
        string n = (string)t?["name"] ?? throw new ToolException("a tag needs a \"name\"");
        if (d.FindTag(n) != null) throw new ToolException($"the tag \"{n}\" is there twice");
        var times = (t["times"] as JsonArray)?.Select(x => (int)x).ToArray();
        int count = times?.Length ?? (int?)t["frames"] ?? 1, ms = (int?)t["ms"] ?? 120, from = d.Frames;
        if (count is < 1 or > 64) throw new ToolException($"\"{n}\": 1 to 64 frames");
        for (int i = 0; i < count; i++) d.AddFrame(d.Frames, Math.Clamp(times?[i] ?? ms, 10, 10000));
        d.Tags.Add(new() { Name = n, From = from, To = from + count - 1, Repeat = (bool?)t["once"] == true ? 1 : 0, Direction = (bool?)t["pingpong"] == true ? 2 : 0 });
    }

    private static void SetRamps(Drawing d, JsonObject ramps)
    {
        foreach (var (n, v) in ramps)
        {
            // a colour of the palette that changes changes in the pictures too
            var made = v is JsonArray l ? l.Select((c, i) => (Color.Parse((string)c), $"{n}.{i}")).ToList() : new() { (Color.Parse((string)v), n) };
            var old = d.Palette.Where(p => p.Name != null && (p.Name == n || p.Name.StartsWith(n + "."))).ToList();
            var map = new Dictionary<uint, uint>();
            foreach (var (c, name) in old) if (made.FirstOrDefault(m => m.Item2 == name) is { Item2: not null } to && to.Item1 != c && !d.Palette.Any(p => p.Colour == c && p.Name != name)) map[c] = to.Item1;
            if (map.Count > 0) foreach (var lay in d.Layers.Where(x => !x.IsGroup)) foreach (var cel in lay.Cels.Where(c => c != null)) for (int i = 0; i < cel.Length; i++) if (map.TryGetValue(cel[i], out uint to)) cel[i] = to;
            int at = old.Count > 0 ? d.Palette.IndexOf(old[0]) : d.Palette.Count;
            d.Palette.RemoveAll(old.Contains);
            d.Palette.InsertRange(Math.Min(at, d.Palette.Count), made);
        }
        if (d.Palette.Count > 255) throw new ToolException("256 colours at most");
    }

    private static string Describe(string name, Drawing d)
    {
        var o = new StringBuilder($"{name}: {d.W} x {d.H}, {d.Frames} frames, layers (back first): {string.Join(", ", d.Layers.Select(l => (l.IsGroup ? $"[group {l.Name}]" : l.Name) + (l.Visible ? "" : " (hidden)")))}\n");
        foreach (var t in d.Tags) o.Append($"  {t.Name}: frames {t.From}-{t.To}, ms {string.Join(" ", Enumerable.Range(t.From, t.To - t.From + 1).Select(i => d.Times[i]))}{(t.Repeat > 0 ? ", once" : "")}{(t.Direction >= 2 ? ", there and back" : t.Direction == 1 ? ", backwards" : "")}\n");
        o.Append("palette: " + (Pen.Names(d) is { Length: > 0 } n ? n : $"{d.Palette.Count} colours without names: {string.Join(" ", d.Palette.Take(48).Select(p => Color.Hex(p.Colour)))}"));
        foreach (var s in d.Slices) o.Append($"\nslice {s.Name}: {s.X},{s.Y} {s.W} x {s.H}{(s.Pivot is { } p ? $", pivot {p.X},{p.Y}" : "")}");
        return o + Lost(d);
    }

    [Tool("sprite_info", "A drawing's size, layers, animations and palette, and what its measures say (colours, lone pixels, cut-off frames, dark edge...).", ReadOnly = true)]
    [Arg("name", "string", "the sprite")]
    internal static Answer Info(Args a) { var d = Load(a.Text("name")); return Describe(a.Text("name"), d) + "\nMeasured:\n  " + string.Join("\n  ", Critic.Look(d)); }

    [Tool("sprite_draw", "Draws. cels: which frames of which layer, and the operations (guide, topic drawing). All of them or none are done. Then look with sprite_preview.")]
    [Arg("name", "string", "the sprite")]
    [Arg("cels", "array", "[{ \"frame\": 3 | \"frames\": [0, 1] | \"tag\": \"walk\", \"layer\": \"body\", \"clear\": true, \"ops\": [{ \"op\": \"ball\", ... }] }]; drawn in this order")]
    [Arg("light", "array?", "where the light comes from, [x, y, z]; default [-0.55, -0.7, 0.55]: top left. The same for the whole mod")]
    internal static Answer Draw(Args a)
    {
        string name = a.Text("name");
        var d = Load(name);
        int n = 0;
        foreach (var c in a.List("cels"))
        {
            if (c is not JsonObject o) throw new ToolException($"cels[{n}]: not an object");
            if (o.Select(k => k.Key).FirstOrDefault(k => k is not ("frame" or "frames" or "tag" or "layer" or "clear" or "ops")) is { } odd) throw new ToolException($"cels[{n}] has no \"{odd}\" (frame, frames, tag, layer, clear, ops)");
            string ln = (string)o["layer"] ?? d.Layers.First(l => !l.IsGroup).Name;
            var layer = d.FindLayer(ln) ?? throw new ToolException($"cels[{n}]: there is no layer \"{ln}\" (there are: {string.Join(", ", d.Layers.Where(l => !l.IsGroup).Select(l => l.Name))})");
            foreach (int f in FramesOf(d, o, $"cels[{n}]"))
            {
                var px = (bool?)o["clear"] == true || layer.Cels[f] == null ? new uint[d.W * d.H] : (uint[])layer.Cels[f].Clone();
                var pen = new Pen(d, f, layer.Name, px, a["light"]);
                pen.Run(o["ops"] as JsonArray ?? new());
                layer.Cels[f] = pen.Result;
            }
            n++;
        }
        Save(name, d);
        return $"Drawn: {n} cel(s) of {name}. Look at it: sprite_preview." + Lost(d);
    }

    private static List<int> FramesOf(Drawing d, JsonObject o, string where)
    {
        var l = new List<int>();
        if (o["frame"] != null) l.Add((int)o["frame"]);
        if (o["frames"] is JsonArray fs) l.AddRange(fs.Select(f => (int)f));
        if ((string)o["tag"] is { } tag) { var t = d.FindTag(tag) ?? throw new ToolException($"{where}: there is no tag \"{tag}\""); l.AddRange(Enumerable.Range(t.From, t.To - t.From + 1)); }
        if (l.Count == 0) throw new ToolException($"{where}: which frame? (frame, frames or tag)");
        foreach (int f in l) if (f < 0 || f >= d.Frames) throw new ToolException($"{where}: there is no frame {f} (0 to {d.Frames - 1})");
        return l;
    }

    [Tool("sprite_frames", "Changes a drawing's frames, animations, layers, palette, slices or canvas. The pictures stay as they are.")]
    [Arg("name", "string", "the sprite")]
    [Arg("addTags", "array?", "new animations at the end, as in sprite_create")]
    [Arg("retime", "object?", "{ \"walk\": 100 } or { \"walk\": [80, 120, 80, 120] }: ms")]
    [Arg("setTags", "array?", "animations of frames that are there: [{ \"name\", \"from\", \"to\", \"once\", \"pingpong\" }] (the same name: replaced)")]
    [Arg("removeTags", "array?", "names (their frames stay)")]
    [Arg("removeFrames", "array?", "numbers")]
    [Arg("insert", "object?", "{ \"at\": 4, \"copyOf\": 3, \"ms\": 80 }: a frame more, inside the tag it falls in")]
    [Arg("ramps", "object?", "palette ramps set or changed: a changed colour changes in the pictures")]
    [Arg("addLayers", "array?", "[\"glow\"] on top, or [{ \"name\": \"tail\", \"below\": \"body\" }]")]
    [Arg("removeLayers", "array?", "names")]
    [Arg("layer", "object?", "{ \"name\": \"glow\", \"opacity\": 0.6, \"visible\": true, \"blend\": \"add\" } (normal, multiply, screen, add)")]
    [Arg("canvas", "object?", "{ \"width\", \"height\" }: the pictures stay at the bottom middle")]
    [Arg("foot", "array?", "[x, y] on the canvas: where it stands (default the bottom middle; an effect: its middle)")]
    internal static Answer Frames(Args a)
    {
        string name = a.Text("name");
        var d = Load(name);
        if (a.List("removeTags") is { } rt) foreach (var t in rt) if (d.Tags.RemoveAll(x => x.Name == (string)t) == 0) throw new ToolException($"there is no tag \"{t}\"");
        if (a.List("removeFrames") is { } rf) foreach (int f in rf.Select(x => (int)x).Distinct().OrderByDescending(x => x)) { if (f < 0 || f >= d.Frames || d.Frames == 1) throw new ToolException($"frame {f} cannot be taken away"); d.RemoveFrame(f); }
        if (a.Object("insert") is { } ins) { int at = (int)ins["at"], of = (int?)ins["copyOf"] ?? -1; if (at < 0 || at > d.Frames || of >= d.Frames) throw new ToolException("insert: there is no such frame"); d.AddFrame(at, (int?)ins["ms"] ?? 100, of); }
        if (a.List("addTags") is { } at2) foreach (var t in at2) AddTag(d, t as JsonObject);
        if (a.List("setTags") is { } st)
            foreach (var t in st)
            {
                string n = (string)t["name"];
                int f = (int)t["from"], to = (int)t["to"];
                if (n == null || f < 0 || to < f || to >= d.Frames) throw new ToolException($"setTags \"{n}\": from {f} to {to} is not in 0 to {d.Frames - 1}");
                d.Tags.RemoveAll(x => x.Name == n);
                d.Tags.Add(new() { Name = n, From = f, To = to, Repeat = (bool?)t["once"] == true ? 1 : 0, Direction = (bool?)t["pingpong"] == true ? 2 : 0 });
            }
        if (a.Object("retime") is { } re)
            foreach (var (n, v) in re)
            {
                var t = d.FindTag(n) ?? throw new ToolException($"there is no tag \"{n}\"");
                for (int i = t.From; i <= t.To; i++) d.Times[i] = Math.Clamp(v is JsonArray l ? (int)l[(i - t.From) % l.Count] : (int)v, 10, 10000);
            }
        if (a.Object("ramps") is { } r) SetRamps(d, r);
        if (a.List("removeLayers") is { } rl) foreach (var l in rl) { var x = d.FindLayer((string)l) ?? throw new ToolException($"there is no layer \"{l}\""); if (d.Layers.Count(y => !y.IsGroup) == 1) throw new ToolException("a drawing keeps one layer"); d.Layers.Remove(x); }
        if (a.List("addLayers") is { } al)
            foreach (var l in al)
            {
                string n = l is JsonObject lo ? (string)lo["name"] : (string)l;
                if (n == null || d.FindLayer(n) != null) throw new ToolException($"the layer \"{n}\" is there already");
                int at = d.Layers.Count;
                if (l is JsonObject b && (string)b["below"] is { } below) at = d.Layers.IndexOf(d.FindLayer(below) ?? throw new ToolException($"there is no layer \"{below}\""));
                d.Layers.Insert(at, new() { Name = n, Cels = new uint[d.Frames][], Level = at < d.Layers.Count ? d.Layers[at].Level : 0 });
            }
        if (a.Object("layer") is { } ly)
        {
            var x = d.FindLayer((string)ly["name"]) ?? throw new ToolException($"there is no layer \"{ly["name"]}\"");
            if (ly["opacity"] is { } op) x.Opacity = (int)Math.Clamp((double)op * 255, 0, 255);
            if (ly["visible"] is { } vi) x.Visible = (bool)vi;
            if ((string)ly["blend"] is { } bl) x.Blend = bl switch { "normal" => 0, "multiply" => 1, "screen" => 2, "add" => 16, _ => throw new ToolException("blend: normal, multiply, screen or add") };
        }
        if (a.Object("canvas") is { } ca)
        {
            int w = (int?)ca["width"] ?? d.W, h = (int?)ca["height"] ?? d.H, ox = (w - d.W) / 2, oy = h - d.H;
            if (w is < 4 or > 256 || h is < 4 or > 256) throw new ToolException("a canvas is 4 to 256 pixels a side");
            foreach (var l in d.Layers.Where(l => !l.IsGroup))
                for (int f = 0; f < d.Frames; f++)
                    if (l.Cels[f] is { } c)
                    {
                        var to = new uint[w * h];
                        for (int y = 0; y < d.H; y++) for (int x = 0; x < d.W; x++) if ((uint)(x + ox) < (uint)w && (uint)(y + oy) < (uint)h) to[(y + oy) * w + x + ox] = c[y * d.W + x];
                        l.Cels[f] = to;
                    }
            foreach (var s in d.Slices) { s.X += ox; s.Y += oy; if (s.Pivot is { } p) s.Pivot = (p.X + ox, p.Y + oy); }
            (d.W, d.H) = (w, h);
        }
        if (a.List("foot") is { Count: 2 } ft)
        {
            d.Slices.RemoveAll(s => s.Name == "foot");
            d.Slices.Add(new() { Name = "foot", X = Math.Clamp((int)ft[0], 0, d.W - 1), Y = Math.Clamp((int)ft[1], 0, d.H - 1), W = 1, H = 1, Pivot = ((int)ft[0], (int)ft[1]) });
        }
        Save(name, d);
        return Describe(name, d);
    }

    [Tool("sprite_preview", "SEE a drawing: every animation as a row of numbered frames, enlarged; or a few frames big. Look at it after each change: shape first (would the outline alone say what it is?), then light, then motion.", ReadOnly = true)]
    [Arg("name", "string", "the sprite")]
    [Arg("tags", "array?", "only these animations")]
    [Arg("frames", "array?", "only these frames, side by side, big")]
    [Arg("zoom", "integer?", "times (default: as big as fits)")]
    [Arg("ground", "string?", "behind it", OneOf = new[] { "checks", "dark", "light", "grass", "stone" })]
    [Arg("layer", "string?", "this layer alone")]
    [Arg("shape", "boolean?", "the outline alone, filled black: is it readable?")]
    [Arg("gif", "boolean?", "also write the animation as a GIF (its path is told)")]
    internal static Answer Preview(Args a)
    {
        string name = a.Text("name"), ground = a.Text("ground", "checks");
        var d = Load(name);
        if (a.Flag("shape")) foreach (var l in d.Layers.Where(l => !l.IsGroup)) foreach (var c in l.Cels.Where(c => c != null)) for (int i = 0; i < c.Length; i++) if (c[i] >> 24 > 0) c[i] = 0xff181010;
        Func<Drawing.Layer, bool> only = a.Text("layer") is { } ln ? l => l == (d.FindLayer(ln) ?? throw new ToolException($"there is no layer \"{ln}\"")) : null;
        var tags = a.List("tags") is { } t ? t.Select(x => d.FindTag((string)x) ?? throw new ToolException($"there is no tag \"{x}\" (there are: {string.Join(", ", d.Tags.Select(y => y.Name))})")).ToList() : d.Tags;
        Sheet s;
        if (a.List("frames") is { } fs)
        {
            var pick = fs.Select(x => (int)x).ToList();
            foreach (int f in pick) if (f < 0 || f >= d.Frames) throw new ToolException($"there is no frame {f}");
            int z = a.Int("zoom", Math.Clamp(1400 / (pick.Count * d.W), 2, 16));
            if (z is < 1 or > 64 || (long)pick.Count * (d.W * z + 6) * (d.H * z + 24) > 9_000_000) throw new ToolException("too big to look at: fewer frames, or a smaller zoom");
            s = new Sheet(pick.Count * (d.W * z + 6) + 6, d.H * z + 24, Color.Parse("#2B2A33"));
            for (int i = 0; i < pick.Count; i++)
            {
                int x = 6 + i * (d.W * z + 6);
                var g = Sheet.Ground(ground);
                for (int v = 0; v < d.H; v += 8) for (int u = 0; u < d.W; u += 8) s.Rect(x + u * z, 6 + v * z, Math.Min(8, d.W - u) * z, Math.Min(8, d.H - v) * z, g[(u + v) / 8 & 1]);
                s.Put(d.Frame(pick[i], only), d.W, d.H, x, 6, z);
                s.Text($"{pick[i]}", x, d.H * z + 10, Color.Parse("#E9E4D8"), 2);
            }
        }
        else
        {
            int wide = tags.Count > 0 ? tags.Max(x => x.To - x.From + 1) : Math.Min(8, d.Frames);
            s = Sheet.Contact(d, ground, Math.Clamp(a.Int("zoom", Math.Clamp(1300 / (Math.Min(wide, 10) * d.W + 1), 1, 5)), 1, 16), tags, only);
        }
        if ((long)s.W * s.H > 9_000_000) throw new ToolException("too big to look at: fewer tags, or a smaller zoom");
        var png = s.Png();
        string said = $"{name}: {Project.Scratch($"previews/{name}.png", png)}";
        if (a.Flag("gif")) said += $"\nGIF: {Project.Scratch($"previews/{name}.gif", Sheet.Animation(d, tags, ground is "checks" ? "stone" : ground, Math.Clamp(a.Int("zoom", 4), 1, 8)))}";
        return new Answer(said).Picture(png);
    }

    [Tool("sprite_import", "Brings in somebody's own art: an .aseprite/.ase file as it is (layers, tags, palette), or a PNG (one picture, or a sheet cut in frames). Read only, from anywhere; written into the project.")]
    [Arg("name", "string", "what it is called here (it replaces one of that name: project_undo takes it back)")]
    [Arg("path", "string", "the file, .aseprite, .ase or .png")]
    [Arg("frameWidth", "integer?", "a PNG sheet: a frame's width")]
    [Arg("frameHeight", "integer?", "a PNG sheet: a frame's height")]
    [Arg("tags", "array?", "a PNG sheet: [{ \"name\": \"walk\", \"from\": 0, \"to\": 3, \"ms\": 100, \"once\": false }]")]
    internal static Answer Import(Args a)
    {
        string name = a.Text("name"), path = Path.GetFullPath(Path.Combine(Project.Folder, a.Text("path"))), ext = Path.GetExtension(path).ToLowerInvariant();
        if (a.Text("path").Replace('/', '\\').StartsWith(@"\\")) throw new ToolException("a file of this computer only: copy it here first, then give that path");
        if (ext is not (".png" or ".aseprite" or ".ase")) throw new ToolException("only .aseprite, .ase and .png files are read: save it as one of these first");
        if (!File.Exists(path)) throw new ToolException($"There is no file {path}: give its full path, with /.");
        if (new FileInfo(path).Length > 32 << 20) throw new ToolException("more than 32 MB");
        var bytes = File.ReadAllBytes(path);
        Drawing d;
        if (ext != ".png")
        {
            d = Drawing.Load(bytes);
            Project.Write(FileOf(name), bytes);   // the artist's file itself, not a copy written again
        }
        else
        {
            var (px, w, h) = Png.Read(bytes);
            int fw = a.Int("frameWidth", w), fh = a.Int("frameHeight", h);
            if (fw < 1 || fh < 1 || w % fw != 0 || h % fh != 0) throw new ToolException($"the picture is {w} x {h}: not a whole number of {fw} x {fh} frames");
            if (fw > 256 || fh > 256) throw new ToolException($"a frame of {fw} x {fh}: 256 a side at most (frameWidth and frameHeight cut a sheet)");
            if (w / fw * (h / fh) > 512) throw new ToolException("more than 512 frames");
            d = new Drawing(fw, fh);
            d.Layers.Add(new() { Name = "body", Cels = Array.Empty<uint[]>() });
            for (int i = 0; i < w / fw * (h / fh); i++)
            {
                var f = new uint[fw * fh];
                int x0 = i % (w / fw) * fw, y0 = i / (w / fw) * fh;
                for (int y = 0; y < fh; y++) Array.Copy(px, (y0 + y) * w + x0, f, y * fw, fw);
                d.AddFrame(d.Frames, 100);
                d.Layers[0].Cels[i] = f;
            }
            foreach (uint c in px.Where(c => c >> 24 != 0).GroupBy(c => c).OrderByDescending(g => g.Count()).Take(255).Select(g => g.Key).OrderBy(Color.Light)) d.Palette.Add((c, null));
            foreach (var t in a.List("tags") ?? new())
            {
                int f = (int)t["from"], to = (int)t["to"];
                if (f < 0 || to < f || to >= d.Frames) throw new ToolException($"tag {t["name"]}: {f} to {to} is not in 0 to {d.Frames - 1}");
                d.Tags.Add(new() { Name = (string)t["name"], From = f, To = to, Repeat = (bool?)t["once"] == true ? 1 : 0 });
                if (t["ms"] is { } ms) for (int i = f; i <= to; i++) d.Times[i] = (int)ms;
            }
            Save(name, d);
        }
        return Describe(name, d);
    }

    [Tool("sprite_export", "Writes a drawing for another program into the project's Export folder: the .aseprite, a PNG sheet (all frames in a row, with a JSON of the animations), or a GIF of each animation.")]
    [Arg("name", "string", "the sprite")]
    [Arg("as", "string", "the kind", OneOf = new[] { "aseprite", "png", "gif" })]
    internal static Answer Export(Args a)
    {
        string name = a.Text("name");
        var d = Load(name);
        switch (a.Text("as"))
        {
            case "aseprite": Project.Write($"Export/{name}.aseprite", Project.Read(FileOf(name))); return Project.PathOf($"Export/{name}.aseprite");
            case "gif":
                var made = new List<string>();
                foreach (var t in d.Tags.DefaultIfEmpty(new() { Name = "all", From = 0, To = d.Frames - 1 })) { string f = $"Export/{name}_{Regex.Replace(t.Name, "[^A-Za-z0-9_-]", "_")}.gif"; Project.Write(f, Sheet.Animation(d, new[] { t }, "stone", 4)); made.Add(Project.PathOf(f)); }
                return string.Join("\n", made);
            default:
                var strip = new uint[d.W * d.Frames * d.H];
                for (int i = 0; i < d.Frames; i++) { var f = d.Frame(i); for (int y = 0; y < d.H; y++) Array.Copy(f, y * d.W, strip, y * d.W * d.Frames + i * d.W, d.W); }
                Project.Write($"Export/{name}.png", Png.Write(strip, d.W * d.Frames, d.H));
                Project.WriteJson($"Export/{name}.json", new JsonObject
                {
                    ["frameWidth"] = d.W, ["frameHeight"] = d.H, ["ms"] = new JsonArray(d.Times.Select(t => (JsonNode)t).ToArray()),
                    ["tags"] = new JsonArray(d.Tags.Select(t => (JsonNode)new JsonObject { ["name"] = t.Name, ["from"] = t.From, ["to"] = t.To, ["once"] = t.Repeat > 0 }).ToArray()),
                });
                return Project.PathOf($"Export/{name}.png");
        }
    }

    [Tool("sprite_delete", "Takes a drawing out of the project (project_undo brings it back).")]
    [Arg("name", "string", "the sprite")]
    internal static Answer Delete(Args a)
    {
        string name = a.Text("name");
        var users = new[] { "creature", "effect", "spell" }.SelectMany(t => ModTools.Names(t).Where(n => ModTools.Read(t, n) is var o && ((string)o["sprite"] == name || (string)o["icon"] == name)).Select(n => t + " " + n)).ToList();
        Project.Remove(FileOf(name));
        return "Taken away: " + name + (users.Count == 0 ? "" : $"\nStill used by {string.Join(", ", users)}: draw or import one of that name, or give them another.");
    }
}
