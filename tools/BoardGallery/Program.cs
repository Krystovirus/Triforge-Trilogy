using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Randomizer.Board;

// dotnet run --project tools/BoardGallery -- ART OUT GAME.jpg GAME2.jpg LIGHT.jpg DARK.jpg [PAGE.html]
string art = args[0], to = args[1], root = args.Length > 6 ? args[6] : "tools/BoardGallery/page.html";
Directory.CreateDirectory(to);
FontFile.Folder = "mods/Randomizer/Package/Fonts";
var state = BoardState.Sample();
var looks = new Looks { Words = "The Randomizer\nWe start in a few minutes", Name = "Your name" };

// --shots SCENE/DESIGN[@WIDTH] ...: the pictures as the game makes them (Raster), in OUT
if (args.Length > 6 && args[6] == "--shots")
{
    var pictures = new Dictionary<string, BoardPicture>();
    BoardPicture Read(string file) { var (w, h, p) = Png.Read(file); return new(w, h, p); }
    foreach (string f in Directory.GetFiles(art, "*.png")) pictures[Path.GetFileNameWithoutExtension(f)] = Read(f);
    BoardPicture light = Read(Path.ChangeExtension(args[2], null) + "_light.png"), dark = Read(Path.ChangeExtension(args[2], null) + "_dark.png");
    foreach (string shot in args[7..])
    {
        string[] parts = shot.Split('/', '@');
        var scene = Scenes.Of(parts[0]);
        int w = parts.Length > 2 ? int.Parse(parts[2]) : (int)scene.Width, h = (int)MathF.Round(w * scene.Height / scene.Width);
        var raster = new Raster(w, h, k => pictures.GetValueOrDefault(k), d => d ? dark : light);
        for (int k = 0; k < 4; k++)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var pen = Scenes.Draw(scene, Designs.Of(parts[1]), BoardState.Sample(k), looks);
            double drawn = clock.Elapsed.TotalMilliseconds;
            var zones = raster.Draw(pen, w / scene.Width, hole: 0x30383F);
            Console.WriteLine($"{shot} {k}: {pen.Strokes.Count} strokes in {drawn:0.0} ms, {zones.Count} zones of {zones.Sum(z => z.Width * z.Height):N0} pixels in {clock.Elapsed.TotalMilliseconds - drawn:0.0} ms");
        }
        Png.Write(Path.Combine(to, $"raster_{parts[0]}_{parts[1]}.png"), w, h, raster.Pixels);
    }
    return;
}

var data = new StringBuilder("const DATA={");
string Json(object o) => JsonSerializer.Serialize(o);
string File64(string file, string type) => $"data:{type};base64,{Convert.ToBase64String(File.ReadAllBytes(file))}";
string Pack(string text)
{
    using var memory = new MemoryStream();
    using (var deflate = new DeflateStream(memory, CompressionLevel.SmallestSize, true))
        deflate.Write(Encoding.UTF8.GetBytes(text));
    return Convert.ToBase64String(memory.ToArray());
}

data.Append("designs:").Append(Json(Designs.All.Select(d => new { id = d.Id, name = d.Name, kind = Designs.Name(d.Kind), accent = d.Accent.ToString(), back = d.Back.Middle.ToString() })));
data.Append(",\nscenes:").Append(Json(Scenes.All.Select(s => new { id = s.Id, name = s.Name, about = s.About, use = Scenes.Name(s.Use), w = s.Width, h = s.Height })));
data.Append(",\ncells:").Append(Json(Enum.GetValues<Cell>().Select(Cells.Name)));
data.Append(",\nframes:").Append(Json(Enum.GetValues<Edge>().Select(Edges.Name)));
data.Append(",\nclocks:").Append(Json(Enum.GetValues<Clock>().Select(Clocks.Name)));
data.Append(",\npictures:{").Append(string.Join(",", Directory.GetFiles(art, "*.png").Select(f => $"{Json(Path.GetFileNameWithoutExtension(f))}:\"{File64(f, "image/png")}\""))).Append('}');
data.Append(",\npatterns:{").Append(string.Join(",", Patterns.Names.Select(n => { var (side, strength) = Patterns.Of(n); return $"\"{n}\":[{side},\"{Pack(Convert.ToBase64String(strength))}\"]"; }))).Append('}');
data.Append(",\nfonts:[").Append(string.Join(",", FontFile.Files.Select(f => $"\"{Convert.ToBase64String(File.ReadAllBytes(Path.Combine(FontFile.Folder, f + ".ttf")))}\""))).Append(']');
data.Append($",\ngame:\"{File64(args[2], "image/jpeg")}\",game2:\"{File64(args[3], "image/jpeg")}\",light:\"{File64(args[4], "image/jpeg")}\",dark:\"{File64(args[5], "image/jpeg")}\"");

// every scene, design by design; then, for each design, the other cases, frames, clocks and colors it can take
var watch = System.Diagnostics.Stopwatch.StartNew();
int strokes = 0;
string[] packs = new string[Designs.All.Length];
Parallel.For(0, Designs.All.Length, i =>
{
    var d = Designs.All[i];
    string Draw(Scene s, Looks l) { var pen = Scenes.Draw(s, d, state, l); Interlocked.Add(ref strokes, pen.Strokes.Count); return PenText.Json(pen); }
    var text = new StringBuilder("{\"scenes\":[").AppendJoin(',', Scenes.All.Select(s => Draw(s, looks))).Append("],\"cells\":[");
    var square = Scenes.Of("square");
    text.AppendJoin(',', Enum.GetValues<Cell>().Select(c => Draw(square, looks with { Cell = c }))).Append("],\"frames\":[");
    var framed = new Scene("", "", "", SceneUse.Window, [new(Block.Camera, new(20, 20, 600, 360))]) { Width = 640, Height = 400 };
    text.AppendJoin(',', Enum.GetValues<Edge>().Select(e => Draw(framed, looks with { Frame = e }))).Append("],\"clocks\":[");
    text.AppendJoin(',', Enum.GetValues<Clock>().Select(c => Draw(Scenes.Of("time"), looks with { Clock = c }))).Append("],\"dungeons\":[");
    text.AppendJoin(',', Enum.GetValues<DungeonLook>().Select(c => Draw(Scenes.Of("dungeons"), looks with { Dungeons = c }))).Append("],\"colors\":[");
    text.AppendJoin(',', new int[] { 0xE04040, 0xF0A030, 0x50C050, 0x30C0C0, 0x4080F0, 0xA050E0, 0xF060B0 }.Select(c => Draw(Scenes.Of("column"), looks with { Color = (Ink)c }))).Append("]}");
    packs[i] = Pack(text.ToString());
});
data.Append(",\npacks:[").Append(string.Join(",\n", packs.Select(p => $"\"{p}\""))).Append("]};");

string page = File.ReadAllText(root).Replace("/*PEN*/", File.ReadAllText("mods/Randomizer/Board/Page/pen.js")).Replace("/*DATA*/", data.ToString());
File.WriteAllText(Path.Combine(to, "gallery.html"), page);
Console.WriteLine($"{Scenes.All.Length} scenes, {Designs.All.Length} designs, {strokes:N0} things drawn in {watch.ElapsedMilliseconds} ms; {page.Length / 1048576.0:0.0} MB");
