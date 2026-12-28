using Triforge.Host.Adventure;
using Triforge.RomData;
using Triforge.Launcher.Model;
using FirstQuest;

static void Check(bool success, string label)
{
    if (!success) throw new Exception(label);
}
static void Reject(Action action)
{
    try { action(); } catch (InvalidDataException) { return; }
    throw new Exception("Invalid input accepted");
}
Check(Cartridge.Read(Array.Empty<byte>()) == null, "empty input");
Reject(() => Cartridge.Read("NES\x1a"u8.ToArray()));
var artificial = new byte[16 + 131072];
"NES\x1a"u8.CopyTo(artificial);
artificial[4] = 8;
artificial[6] = 16;
Reject(() => Cartridge.Read(artificial));
var encoded = new byte[] { 0xf1, 0xf2, 0xf3, 0xf4 };
var row = World.DecodeMap(encoded, 1);
Check(row.Length == 64 && row.Select((v,i) => v == 1 + i/16).All(b => b), "map RLE");
Reject(() => World.DecodeMap(encoded[..3], 1));
Reject(() => World.DecodeMap(encoded.Concat(new byte[] {0}).ToArray(), 1));
Check(RomReader.Open(artificial, out _) == null, "empty world");
Console.WriteLine("PASS header, unknown revision, RLE, truncation, overflow, invalid world");
if (args.Length == 0) return;

var capture = new Capture();
GameSystem.Current = capture;
Check(Path.GetFullPath(GameData.RomsFolder).StartsWith(AppContext.BaseDirectory), "Use an isolated writable build folder");
var copies = new Dictionary<string,byte[]>();
foreach (string path in Directory.GetFiles(args[0]))
{
    if (Path.GetExtension(path).ToLowerInvariant() is not (".sfc" or ".smc" or ".nes")) continue;
    var file = File.ReadAllBytes(path);
    var cart = Cartridge.Read(file);
    string game = cart?.Game ?? "alttp";
    var display = GameData.Recognise(file);
    Console.WriteLine($"{game} -> {display.Name}");
    copies.Add(game,file);
    if (cart == null) continue;
    var change = file.ToArray();
    change[^1] ^= 1;
    Reject(() => GameData.Add(change,null));
    change = file.ToArray();
    change[6] |= 4;
    Reject(() => Cartridge.Read(change));
    var item = GameData.Add(file,null);
    Check(GameData.Add(file,null,out bool existed).Sha1 == item.Sha1 && existed, "duplicate");
    var profile = new Profile { Id="trial", Name="Trial", Folder=Path.Combine(AppContext.BaseDirectory,"trial") };
    string original = profile.SavesFolder;
    profile.Rom = item.Sha1;
    Check(profile.SavesFolder == original+"-"+game && GameData.Of(profile).Game == game, "isolation");
    profile.Rom = null;
    Check(profile.SavesFolder == original, "return to alttp");
}
Check(copies.Count==3,"three cartridges");
var quest = RomReader.Open(copies[Cartridge.First],out var why) ?? throw new Exception(why);
for (int i=0;i<128;i++)
{
    Check(quest.SquaresOf(i).Length==176, "first quest collision grid");
    var screen = quest.Screen(i);
    Check(screen.Length==704 && quest.Draw(screen,i).Length==256*176,"screen");
}
for(int i=1;i<=9;i++)
{
    foreach (var id in new[]{quest.FirstRoomOf(i),quest.BossRoomOf(i)})
    {
        var room = quest.RoomOf(i,id);
        var map = quest.DungeonMap(room,_ => false);
        Check(quest.DrawDungeon(i,map,room.Rim,room.Middle).Length==256*176,"dungeon");
    }
}
Console.WriteLine("PASS profiles, duplicate import, 128 screens, entrances and bosses of 9 dungeons");
var world = new World(copies[Cartridge.Second]);
Check(world.Maps.Sum(m=>m.Length)==17280 && world.X==23 && world.Y==22, "region data");
Check(world.Player.Distinct().Order().SequenceEqual(new byte[] {0,1,2,3}), "sprite");
int moves=0,walls=0;
for (int r=0;r<4;r++)
{
    world.Visit(r);
    Check(world.Walkable(world.X,world.Y) && !world.Walkable(-1,0) && !world.Walkable(64,0), "entry/bounds");
    var saved = world.Snapshot();
    Check(!world.Restore([1,4,0,0]) && !world.Restore([1,0,255,255]) &&
        !world.Restore([]) && world.Snapshot().SequenceEqual(saved), "bad save changed state");
    for(int y=0;y<world.Height;y++) for(int x=0;x<64;x++)
    {
        if(!world.Walkable(x,y)) continue;
        foreach(var (dx,dy) in new[]{(0,1),(1,0),(0,-1),(-1,0)})
        {
            Check(world.Restore([1,(byte)r,(byte)x,(byte)y]),"restore");
            world.Tick(dx,dy);
            bool can=world.Walkable(x+dx,y+dy);
            for (int i=0;i<32;i++) world.Tick(0,0);
            Check(world.Remaining==0 && world.PixelX==(can?x+dx:x)*16 &&
                world.PixelY==(can?y+dy:y)*16,"movement");
            if(can) moves++; else walls++;
        }
    }
    Check(world.Restore(saved) && world.Snapshot().SequenceEqual(saved), "restore region");
}
Console.WriteLine($"PASS 4 regions, {moves} moves, {walls} blocks, save/restore");

var frames=Traveler.Frames();
Check(frames.Length==18*23*6 && frames.Distinct().Count()>10, "traveler frames");
var journal=new Exploration();
Check(!journal.Restore([0]),"invalid exploration");
for(int region=0;region<4;region++)
{
    world.Visit(region);
    var before=world.Snapshot();
    var art=new Landscape(world.Maps[region]);
    Check(art.Pixels.Length==Landscape.Width*world.Height*Landscape.Unit &&
        art.Pixels.All(c=>(c>>24)==255) && art.Pixels.Distinct().Count()>50,"terrain");
    journal.Reveal(world);
    var cover = new uint[Exploration.Width*world.Height*Exploration.Scale];
    journal.Cover(world,cover);
    Check(cover[(world.Y*Exploration.Scale+3)*Exploration.Width+world.X*Exploration.Scale+3]==0 &&
        cover.Any(c=>c>>24==255) && cover.Any(c=>c>>24 is >0 and <255),"map visibility");
    var copy=new Exploration();
    Check(copy.Restore(journal.Snapshot()), "load exploration");
    var again=new uint[cover.Length];
    copy.Cover(world,again);
    Check(cover.SequenceEqual(again) && world.Snapshot().SequenceEqual(before),"map persistence and isolation");
    if (args.Length>1 && args[1]=="--art" && region==0)
    {
        using var output=new BinaryWriter(File.Create(Path.Combine(AppContext.BaseDirectory,"landscape.rgba")));
        foreach (var color in art.Pixels) output.Write(color);
        foreach (var color in frames) output.Write(color);
    }
}
Console.WriteLine("PASS 4 landscapes, hero frames, exploration, cloud edges, save isolation");

var profileTest = new Profile { Id="switch", Name="Switch", Folder=Path.Combine(AppContext.BaseDirectory,"switch") };
var baseGame = GameData.Add(copies["alttp"], null);
var assets = Path.Combine(GameData.RomsFolder,baseGame.Sha1,"zelda3_assets.dat");
Triforge.ZeldaGame.Assets.LoadAssets(assets);
Triforge.ZeldaGame.LoadGfx.InitializeStaticTilesetData();
Triforge.ZeldaGame.ZeldaRtl.Initialize();
var look=new Look(quest);
for(int i=0;i<128;i++)
{
    var picture=look.Draw(i);
    Check(picture.Length==256*176 && picture.Distinct().Take(3).Count()>=3, $"first quest landscape {i}");
    if(args.Length>1 && args[1]=="--art" && i==quest.StartScreen)
    {
        using var output=new BinaryWriter(File.Create(Path.Combine(AppContext.BaseDirectory,"first.rgba")));
        foreach (var color in picture) output.Write(color);
    }
}
Console.WriteLine("PASS 128 first quest screens using Triforge art");
foreach (string title in new[]{"alttp", Cartridge.First, Cartridge.Second, "alttp"})
{
    profileTest.Rom = title == "alttp" ? baseGame.Sha1 : Cartridge.Read(copies[title]).Sha1;
    profileTest.Save();
    var run = GameInstall.Play(profileTest, out var error);
    Check(run != null, "launch " + title + " " + error);
    Check(capture.Args.Contains("--assets") == (title!=Cartridge.Second), "asset routing");
    Check(capture.Args.Contains("--cartridge") == (title!="alttp"), "cartridge routing");
    if (title!="alttp")
    {
        var path = capture.Args[capture.Args.IndexOf("--cartridge")+1];
        Check(Cartridge.Read(File.ReadAllBytes(path)).Game==title,"cartridge identity");
    }
}
Console.WriteLine("PASS launcher dispatch, base assets, profile switching");

sealed class Capture : GameSystem, IGameRun
{
    internal List<string> Args = new();
    public override bool HasGame(string path) => Path.GetFullPath(path) == AppContext.BaseDirectory;
    public override IGameRun Play(IReadOnlyList<string> args) { Args = args.ToList(); return this; }
    public bool HasExited => true;
    public void WhenOver(Action callback) => callback();
}
