using Avalonia;
using Avalonia.Headless;
using Triforge.Editor;
using Triforge.Editor.Engine;

namespace GdeMcp.Bridge;

/// <summary>
/// The only file that calls the editor (src/Triforge.Editor) and the API: its engine draws the rooms and the game's sprites, and its own
/// code writes an editor project. What it gives back is plain (numbers, texts, pixels 0xAABBGGRR). A change of the editor is met here.
/// </summary>
internal static class EditorBridge
{
    private static string s_started;
    private static List<MapNode> s_maps;

    /// <summary>Damage as it is said here (0 none, 1 half a heart, 2 one, 3 two, 4 three, 5 four, 6 eight) as the game's damage class, which is no amount (ModSpriteType.ContactDamage).</summary>
    public static int DamageClass(int damage) => new[] { 2, 1, 3, 5, 8, 6, 9 }[Math.Clamp(damage, 0, 6)];
    /// <summary>A damage class in hearts, for who reads it.</summary>
    public static string Hearts(int damageClass) => new[] { "a quarter of a heart", "half a heart", "none", "1 heart", "1 heart", "2 hearts", "4 hearts", "4 hearts", "3 hearts", "8 hearts" }.ElementAtOrDefault(damageClass & 15) ?? "?";

    private static void Start(string assets)
    {
        if (assets == null || assets == Settings.Assets) Setup.Need("assets");
        else if (!File.Exists(assets)) throw new ToolException($"There is no editor project (no {assets}): world_open without a folder lists those there are.");
        if (s_started != null) return;   // (one engine a run: it draws from the data it was started with; an editor project's own sprites are read from its folder)
        assets = File.Exists(Settings.Assets) ? Settings.Assets : assets;
        AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        GameEngine.Start(assets).GetAwaiter().GetResult();
        s_started = assets;
    }

    public static string[] Sounds => Enum.GetNames<Triforge.Api.SoundEffect>();
    public static string[] Weapons => Enum.GetNames<Triforge.Api.Weapon>();

    // ---------------------------------------------------------------- the maps

    public static List<(string Kind, int Id, string Path)> Maps(string assets)
    {
        Start(assets);
        s_maps ??= Flatten(GameEngine.Run(() => MapCatalog.Build()).GetAwaiter().GetResult());
        return s_maps.Select(n => (n.Kind == MapKind.Room ? "room" : "area", n.Id, Path(n))).ToList();
    }

    private static List<MapNode> Flatten(object made)
    {
        var all = new List<MapNode>();
        void Go(MapNode n) { if (n.Kind is MapKind.Room or MapKind.Area) all.Add(n); foreach (var c in n.Children) Go(c); }
        if (made is MapNode one) Go(one); else foreach (var n in (IEnumerable<MapNode>)made) Go(n);
        return all;
    }

    private static string Path(MapNode n) { var p = new List<string>(); for (; n != null; n = n.Parent) if (!string.IsNullOrEmpty(n.Name)) p.Insert(0, n.Name); return string.Join(" / ", p); }

    public static (uint[] Px, int W, int H) Map(string assets, bool room, int id)
    {
        Start(assets);
        var p = (room ? GameEngine.Room(id) : GameEngine.Area(id)).GetAwaiter().GetResult()?.Picture ?? throw new ToolException($"The game shows nothing for {(room ? "room" : "area")} {id:X}.");
        var px = new uint[p.Width * p.Height];
        for (int i = 0; i < px.Length; i++) px[i] = Art.Png.Rgba(p.Bgra[i * 4 + 2], p.Bgra[i * 4 + 1], p.Bgra[i * 4]);
        return (px, p.Width, p.Height);
    }

    /// <summary>The game's own creatures of a map: tile and type (an area's as the story has them once Link has his sword).</summary>
    public static List<(int X, int Y, int Type)> Placed(string assets, bool room, int id)
    {
        Start(assets);
        var file = new Triforge.Api.GameDataFile(assets);
        return room ? new RoomEvents(file).Sprites(id).Where(s => !s.IsOverlord && !s.IsKeyDrop).Select(s => (s.X, s.Y, (int)s.Type)).ToList()
            : new Triforge.Api.OverworldPlaces(file).Sprites(id, 1).Select(s => (s.X, s.Y, (int)s.Type)).ToList();
    }

    // ---------------------------------------------------------------- the game's sprites (to look at: never copied into a mod)

    public sealed record GameSprite(int Id, int Variant, string Name, string Kind, int Health, int Damage, string[] Animations);

    public static List<GameSprite> Sprites(string assets)
    {
        Start(assets);
        var g = GameSprites.Load(assets).GetAwaiter().GetResult();
        return g.All.Concat(g.Variants).Select(s => new GameSprite(s.Id, s.Variant, s.Name, s.Kind.ToString(), s.Health, s.Damage, s.Look?.Animations.Select(a => $"{a.Name} ({a.Frames.Count})").ToArray() ?? Array.Empty<string>())).ToList();
    }

    public static List<(uint[] Px, int W, int H, string Label)> Frames(string assets, int id)
    {
        Start(assets);
        return GameSprites.Load(assets).GetAwaiter().GetResult().Frames(id).GetAwaiter().GetResult().Select(f => (f.Pixels, f.Width, f.Height, f.Label)).ToList();
    }

    public sealed record Look(int W, int H, int FootX, int FootY, List<uint[]> Pictures, List<(string Name, int[] Frames, int[] Times)> Animations, string First);

    /// <summary>
    /// Puts a look into an editor project (a folder with zelda3_assets.dat): an enemy of the project's own, with the rules of a game
    /// type; written by the editor's own code. Its number.
    /// </summary>
    public static int Put(string assets, string name, int like, int health, int damage, Look look, string placeAt)
    {
        Start(assets);
        var g = GameSprites.Load(assets).GetAwaiter().GetResult();
        var from = g.All.FirstOrDefault(s => s.Id == like) ?? throw new ToolException($"The game has no sprite type {like:X2}.");
        var own = g.Variants.FirstOrDefault(v => v.Name == name && v.Id == like) ?? g.Duplicate(from);
        own.Name = name;
        own.Health = Math.Clamp(health, 1, 255);
        own.Damage = DamageClass(damage);
        own.Look = new LookModel
        {
            FrameWidth = look.W, FrameHeight = look.H, OriginX = look.FootX - 8, OriginY = look.FootY - 16, Pictures = look.Pictures, Otherwise = look.First,
            Animations = look.Animations.Select(a => new AnimationModel { Name = a.Name, Frames = a.Frames.ToList(), Times = a.Times.ToList() }).ToList(),
        };
        if (placeAt != null) g.Placed[placeAt] = own.Variant;
        g.WriteTo(assets);
        return own.Variant;
    }

    /// <summary>A look read back from an editor project, by the editor's own code.</summary>
    public static Look Get(string assets, int number)
    {
        Start(assets);
        var l = GameSprites.Load(assets).GetAwaiter().GetResult().Variants.FirstOrDefault(v => v.Variant == number)?.Look;
        return l == null ? null : new(l.FrameWidth, l.FrameHeight, l.OriginX + 8, l.OriginY + 16, l.Pictures, l.Animations.Select(a => (a.Name, a.Frames.ToArray(), a.Times.ToArray())).ToList(), l.Otherwise);
    }
}
