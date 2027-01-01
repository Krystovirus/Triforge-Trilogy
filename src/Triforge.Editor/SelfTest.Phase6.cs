using Avalonia;
using Avalonia.Input;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--phase6</c> (GD Editor 2, phase 6): the database's new pages on an empty project - System (the project's name,
/// its title: simple, then a picture of its own), Common events, an own item (Items), a new enemy (New... on the
/// Enemies, its own look), a tileset from a PNG (Tilesets: its tiles' types) - then the tileset given to the project's
/// map, one of its tiles painted, all saved and read back from the files.
/// </summary>
internal static partial class SelfTest
{
    private static void Phase6(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"phase6 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        var g = w.MapGrid;
        void Click(PixelPoint c) { g.TestMove(c); g.TestButton(MouseButton.Left, c); g.TestUp(c); Settle(); }
        Settle(40);

        // pictures of the test's own: a title (256 x 224), an icon (16 x 16), a tileset of 3 tiles (48 x 16: red, blue, a cross)
        string pics = Path.Combine(folder, "phase6_pics");
        Directory.CreateDirectory(pics);
        uint Rgb(int r, int gg, int b) => (uint)(r | gg << 8 | b << 16 | 0xff << 24);
        var title = new uint[256 * 224];
        for (int i = 0; i < title.Length; i++) title[i] = Rgb(40 + i % 256 / 2, 20, 90 + i / 256 / 3);
        string titlePng = Path.Combine(pics, "title.png"); Png.Write(titlePng, title, 256, 224);
        var icon = Enumerable.Repeat(Rgb(250, 200, 40), 256).ToArray();
        string iconPng = Path.Combine(pics, "wand.png"); Png.Write(iconPng, icon, 16, 16);
        var set = new uint[48 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 48; x++)
                set[y * 48 + x] = x < 16 ? Rgb(200, 40, 40) : x < 32 ? Rgb(40, 80, 220) : (x - 32 == y || 47 - x == y) ? Rgb(255, 255, 255) : Rgb(20, 120, 40);
        string setPng = Path.Combine(pics, "tiles.png"); Png.Write(setPng, set, 48, 16);

        SpriteEntry made = null;
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            // ---- System
            win.ShowCategory("System"); Settle(20);
            Check("System: an empty project's title is the simple one, its name shown", win.TabShown == "System" && win.TestTitleMode == "", win.TabShown);
            win.TestProjectName("Le Test"); Settle(5);
            Check("the project's name changed from the page", w.World.Name == "Le Test", w.World.Name);
            Snap(win, Path.Combine(folder, "phase6_system.png"));
            Pump(win.TestChooseTitlePicture(titlePng)); Settle(10);
            Check("a picture of its own chosen: the title is that picture", win.TestTitleMode == "picture" && win.SpritesModel.More.TitlePicture == titlePng);
            Snap(win, Path.Combine(folder, "phase6_system_picture.png"));
            // ---- Common events
            win.ShowCategory("Common events"); Settle(20);
            Check("Common events: a page of the database", win.TabShown == "Common events");
            // ---- an own item
            win.ShowCategory("Items"); Settle(20);
            var wand = win.TestNewOwnItem("Wand", "firerod", 0, iconPng); Settle(10);
            Check("an own item: Wand, the fire rod's shot, its icon; in the events' lists", wand.Id == 1 && Triforge.Api.EventCommands.OwnItemNames.TryGetValue(1, out var wn) && wn == "Wand");
            Snap(win, Path.Combine(folder, "phase6_items.png"));
            // ---- a new enemy: New... on the Enemies, then its own look
            win.ShowCategory("Enemies"); Settle(20);
            var octo = win.SpritesModel.All.First(x => x.Id == 0x08);
            made = win.TestNewFrom(octo); Settle(30);
            Check("New... made an enemy of its own behaving as the Octorok, named New Octorok", made != null && made.Variant > 0 && made.Id == 0x08 && made.Name.StartsWith("New Octorok"), made?.Name);
            Pump(win.TestLookOf(made)); Settle(20);
            win.MakeLook(); Settle(20);
            Check("its own look made (the type's pictures copied, to draw over)", made.Look != null && made.Look.Pictures.Count > 0 && octo.Look == null, $"{made.Look?.Pictures.Count} pictures");
            // (its pictures turned red, where opaque: to be told from the game's in the game)
            foreach (var pic in made.Look.Pictures) for (int i = 0; i < pic.Length; i++) if ((pic[i] >> 24) >= 128) pic[i] = 0xff2020e0u;
            win.Checkpoint();
            Snap(win, Path.Combine(folder, "phase6_enemy.png"));
            // ---- a tileset from a PNG
            win.ShowCategory("Tilesets"); Settle(20);
            Pump(win.TestImportTileset(setPng)); Settle(20);
            var ts = w.World.Tilesets?.FirstOrDefault();
            Check("a tileset from a PNG: 3 tiles, all ground", ts != null && ts.Types.Length == 3 && ts.Types.All(t => t == 0) && ts.Name == "tiles", $"{ts?.Name} {ts?.Types?.Length}");
            w.SetTilesetType(ts.Id, 1, 0x08); win.Checkpoint(); Settle(5);
            Check("its blue tile given deep water", ts.Types[1] == 0x08);
            win.ShowCategory("Tilesets"); Settle(20);
            Snap(win, Path.Combine(folder, "phase6_tilesets.png"));
            win.Accept();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;

        // ---- the map takes the tileset, its blue tile painted
        var fm = w.World.Map(1);
        w.ChangeField(1, fm.Name, fm.Folder, fm.Width, fm.Height, fm.Look, fm.Music, fm.Weather, 1); Settle(20);
        Pump(w.Open(FindNode(w, MapKind.Field, 1))); Settle(30);
        w.ShowTab(SideTab.Place); Settle();
        w.ShowPalette(false); Settle();
        w.ChooseTiles(0, new PixelRect(1, 0, 1, 1));
        int brush = w.Brush?[0, 0] ?? -1;
        Check("the palette's first family: the tileset's tiles", brush == BookMap.OwnBase + 1, $"{brush:X}");
        w.SetTool(PaintTool.Pencil);
        Click(new PixelPoint(3, 3));
        Check("its blue tile painted on the map", w.OpenTiles[3, 3] == BookMap.OwnBase + 1, $"{w.OpenTiles[3, 3]:X}");
        w.TestTypesView(true); Settle(10);
        Check("the Types view shows it deep water", w.TestTypesAt(3, 3) == 0x08);
        w.TestTypesView(false); Settle(5);
        Snap(w, Path.Combine(folder, "phase6_map.png"));

        // ---- the new enemy put where the game has an Octorok (an area's list, the story's middle)
        var ow = w.EventsModel;
        (int Area, int Index) at = (-1, -1);
        for (int a = 0; a < 0x40 && at.Area < 0; a++) { var l = ow.Sprites(a, 1); for (int i = 0; i < l.Count; i++) if (l[i].Type == 0x08) { at = (a, i); break; } }
        if (at.Area >= 0)
        {
            var list = ow.Sprites(at.Area, 1).ToList();
            list[at.Index] = list[at.Index] with { Variant = made.Variant };
            ow.SetSprites(at.Area, 1, list);
        }
        var oct = at.Area >= 0 ? ow.Sprites(at.Area, 1)[at.Index] : null;
        Check("the new enemy put in place of an Octorok", oct?.Variant == made?.Variant, $"area {at.Area:X2} tile {oct?.X},{oct?.Y}");
        Log($"phase6 octorok at a:{at.Area:X2}:{oct?.X}:{oct?.Y}");

        // ---- saved, read back
        Check("saved", w.Save());
        string dir = Path.GetDirectoryName(assets);
        var db = Triforge.Modding.GameDatabase.Read(assets);
        Check("the database: the title a picture, its file beside", db.Project?.Title == "picture" && db.Project.TitlePicture == "system/title.png" && File.Exists(Path.Combine(dir, "zelda3_database", "system", "title.png")));
        Check("the database: the own item and its icon", db.OwnItems?.Count == 1 && db.OwnItems[0].Does == "firerod" && File.Exists(Path.Combine(dir, "zelda3_database", "items", "own_1.png")));
        Check("the database: the new enemy and its look's pictures, where it is put", db.Variants?.Values.Any(v => v.Base == 0x08 && v.Look != null) == true && File.Exists(Path.Combine(dir, "zelda3_database", $"own_{made?.Variant}.png"))
            && db.Placed?.ContainsValue(made.Variant) == true, string.Join(",", db.Placed?.Keys ?? Enumerable.Empty<string>()));
        var book = WorldBook.Beside(assets);
        Check("the project: its name, its tileset and its picture, the map's tile", book.Name == "Le Test" && book.Tilesets?.Count == 1 && File.Exists(Path.Combine(dir, "zelda3_tilesets", "1.png"))
            && book.Map(1)?.Tileset == 1 && book.Map(1).GetTiles()[3 * book.Map(1).Width + 3] == BookMap.OwnBase + 1);
        // ---- its PNG drawn further, then taken again: the same number, its types, its map; Undo; the file chosen deleted before the save
        string Beside(BookTileset t) => Path.Combine(dir, t.Picture);
        var more = new uint[48 * 32];
        for (int i = 0; i < more.Length; i++) more[i] = i < set.Length ? i % 48 is >= 16 and < 32 ? Rgb(250, 250, 40) : set[i] : Rgb(150, 60, 200);
        string morePng = Path.Combine(pics, "more.png"); Png.Write(morePng, more, 48, 32);
        string fewPng = Path.Combine(pics, "few.png"); Png.Write(fewPng, new uint[16 * 16].Select(_ => Rgb(1, 2, 3)).ToArray(), 16, 16);
        string widePng = Path.Combine(pics, "wide.png"); Png.Write(widePng, new uint[96 * 16].Select(_ => Rgb(1, 2, 3)).ToArray(), 96, 16);
        byte[] first = File.ReadAllBytes(Path.Combine(dir, "zelda3_tilesets", "1.png"));
        void OnTilesets(Action<DatabaseWindow> act) { w.TestDatabaseWindow = win => { win.Show(); Settle(30); win.ShowCategory("Tilesets"); Settle(10); act(win); win.Accept(); Settle(); }; Pump(w.EditDatabase()); Settle(30); w.TestDatabaseWindow = null; }
        BookTileset One() => w.World.Tilesets.First(t => t.Id == 1);
        string asked = null;
        OnTilesets(win =>
        {
            win.TestConfirm = q => { asked = q; return true; };
            Pump(win.TestImportAgain(1, fewPng)); Settle(5);
            Check("too few tiles for its map: said, nothing changed", asked?.Contains("uses tile 2") == true && One().Types.Length == 3, asked);
            win.TestConfirm = q => { asked = q; return false; };
            asked = null; Pump(win.TestImportAgain(1, morePng)); Settle(10);
            Check("re-imported: the same tileset, six tiles, its deep water kept", asked == null && w.World.Tilesets.Count == 1 && One().Types.Length == 6 && One().Types[1] == 0x08 && One().Name == "tiles", $"{asked} {One().Types.Length}");
            Snap(win, Path.Combine(folder, "phase6_reimport.png"));
            asked = null; Pump(win.TestImportAgain(1, widePng)); Settle(5);
            Check("another width: asked first", asked?.Contains("wide") == true && One().Types.Length == 6, asked);
            asked = null; Pump(win.TestImportTileset(setPng)); Settle(10);
            Check("the same name imported again: asked, another one when wanted", asked?.Contains("already") == true && w.World.Tilesets.Count == 2, $"{asked} {w.World.Tilesets.Count}");
        });
        uint Seen(int tile) => MainWindow.CutTiles(w.TilesetFile(One()))[tile][0];
        Check("the map keeps it, with its new picture", w.World.Map(1).Tileset == 1 && Seen(1) == Rgb(250, 250, 40) && Seen(3) == Rgb(150, 60, 200), $"{Seen(1):X8}");
        File.Delete(morePng);
        Check("saved with the file chosen deleted", w.Save() && File.Exists(Beside(One())) && MainWindow.CutTiles(Beside(One())).Count == 6 && w.TilesetsWithoutPicture().Count == 0 && Directory.GetFiles(Path.Combine(dir, "zelda3_tilesets")).Length == 2, One().Picture);
        Pump(w.UndoStep(true)); Settle(20);
        Check("Undo: the picture before, though the save took it away", w.World.Tilesets.Count == 1 && One().Types.Length == 3 && Seen(1) == Rgb(40, 80, 220), $"{One().Picture} {Seen(1):X8}");
        Check("saved: that picture back beside the game data", w.Save() && File.ReadAllBytes(Beside(One())).AsSpan().SequenceEqual(first) && Directory.GetFiles(Path.Combine(dir, "zelda3_tilesets")).Length == 1);
        // ---- a project whose picture is lost (made with an older editor): said, then taken again
        w.TestForgetTilesets(); File.Delete(Beside(One())); Settle(5);
        var wrong = w.Problems(); Pump(wrong);
        Check("its picture lost: Check my game says it", wrong.Result.Count(p => p.Group == "Tilesets" && p.Map == 1) == 1);
        Check("and the save does", w.Save() && w.TestState.Contains("missing"), w.TestState);
        OnTilesets(win => { Snap(win, Path.Combine(folder, "phase6_lost.png")); win.TestConfirm = q => { asked = q; return true; }; Pump(win.TestImportTileset(setPng)); Settle(10); });
        Check("re-imported from its PNG: back on its map", w.World.Tilesets.Count == 1 && One().Types[1] == 0x08 && w.Save() && File.Exists(Beside(One())) && w.TilesetsWithoutPicture().Count == 0, One().Picture);
        Log($"phase6: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
