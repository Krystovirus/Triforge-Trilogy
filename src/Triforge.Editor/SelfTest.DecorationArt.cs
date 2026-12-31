using Avalonia;
using Avalonia.Input;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private sealed record DecorSample(RoomPiece Piece, int X, int Y);

    private static void DecorationArtTest(MainWindow w, string folder, Action<string> log)
    {
        void Check(bool passed, string name)
        {
            if (!passed) throw new InvalidOperationException("Decoration art: " + name);
            log("PASS Decoration " + name);
        }
        int room = w.EmptyProject ? w.TestMakePlace("Decoration gallery", 0, 0x91) : 0x91;
        Pump(w.Open(Find(w.Maps, MapKind.Room, room)));
        w.SetLayer(EditLayer.Lower);
        w.FitMap();
        void Wait()
        {
            for (int i = 0; i < 300 && (i < 5 || w.RoomBusy); i++) Pump(Task.Delay(15));
        }
        Wait();
        var lines = new List<string>();
        int total = 0;
        foreach (int style in new[] { room, 0xc9, 0x104, 0x07 })
        {
            var header = w.PropsModel.Header(style).ToArray();
            header[0] = header[4] = header[5] = header[6] = 0;
            var baseShape = new RoomShape { LayoutByte = 7 << 2, FloorByte = 0xe0 };
            var data = RoomLook.Palette(style, header, 0);
            Pump(data);
            var samples = data.Result.Where(p => (p.Kind == RoomLook.Kinds[6] || (p.Family, p.Id) is (1, 0x5e or 0x89 or 0x22 or 0x69) or (2, 0x1c) or (3, 0x48))
                && p.W <= 20 && p.H <= 16).OrderByDescending(p => p.H).ThenByDescending(p => p.W).ToList();
            int batch = 0;
            while (samples.Count > 0)
            {
                var shape = baseShape.Clone();
                var shown = new List<DecorSample>();
                int x = 5, y = 6, height = 0;
                foreach (var p in samples.ToList())
                {
                    if (x + p.W > 28) { y += height + 1; x = 5; height = 0; }
                    if (y + p.H > 22) continue;
                    shape.Objects[0].Add(RoomObjectBytes.Make(p.Family, p.Id, x - p.X0, y - p.Y0, p.Sx, p.Sy) with { Look = p.Look });
                    shown.Add(new(p, x, y));
                    x += p.W + 1;
                    height = Math.Max(height, p.H);
                    samples.Remove(p);
                }
                if (shown.Count == 0) throw new Exception("No space for " + samples.First().Name);
                var render = GameEngine.Room(style, header, shape);
                Pump(render);
                var pic = render.Result.Picture;
                string id = $"{style:X}-{batch++}";
                uint[] editPixels = new uint[512 * 512];
                for (int n = 0; n < editPixels.Length; n++) editPixels[n] = 0xff000000u | (uint)(pic.Bgra[n * 4 + 2] | pic.Bgra[n * 4 + 1] << 8 | pic.Bgra[n * 4] << 16);
                Controls.Png.Write(Path.Combine(folder, id + "-edit.png"), editPixels, 512, 512);
                var play = GameEngine.Run(() => DecorationFrame(style, header, shape, folder, id));
                Pump(play);
                var (game, dx, dy) = play.Result;
                lines.Add($"{id} camera {dx},{dy}");
                foreach (var (p, u, v) in shown)
                {
                    int ink = 0, swatch = 0, screen = 0, missing = 0;
                    for (int i = 0; i < p.Rgba.Length; i++)
                    {
                        uint c = p.Rgba[i];
                        int px = u * 8 + i % (8 * p.W), py = v * 8 + i / (8 * p.W);
                        int b = 4 * (py * 512 + px);
                        uint editor = (uint)(pic.Bgra[b + 2] | pic.Bgra[b + 1] << 8 | pic.Bgra[b] << 16);
                        // Swatches have transparent gaps. The two room renders must agree there too.
                        if ((c >> 24) != 0)
                        {
                            ink++;
                            if (((editor ^ c) & 0xf8f8f8) != 0) swatch++;
                        }
                        if ((uint)(px - dx) >= 256 || (uint)(py - dy) >= 224) { missing++; continue; }
                        if (((editor ^ game[(py - dy) * 256 + px - dx]) & 0xf8f8f8) != 0) screen++;
                    }
                    total++;
                    lines.Add($"{id} {p.Family}-{p.Id:X2} {u},{v} {p.W}x{p.H} ink={ink} swatch={swatch} screen={screen} clipped={missing} {p.Name} {p.Look}");
                    Check(ink > 0 && swatch + screen + missing == 0, lines[^1]);
                }
                File.WriteAllLines(Path.Combine(folder, "decoration-audit.txt"), lines);
            }
        }
        Check(total >= 4 * 60, $"{total} swatch, editor and in-game comparisons across four styles");
        int home = w.TestMakePlace("Source furniture", 0, 0x104);
        Pump(w.Open(Find(w.Maps, MapKind.Room, home))); Wait();
        w.SetLayer(EditLayer.Lower);
        var bed = w.RoomPieces.Single(p => p.Family == 2 && p.Id == 0x28);
        var prev = w.RoomModel.Get(home).Objects[0].Count;
        var drag = new MainWindow.PlaceBrush(MainWindow.PlaceKind.RoomPiece, bed.Id, bed.Name) { Piece = bed };
        Check(bed.Here && bed.Look == null && bed.LocalArt != null &&
            w.TestDropPlacement(drag, new PixelPoint(6, 6)).Drop == DragDropEffects.Copy, "dragged local furniture");
        Wait();
        var chosen = w.RoomItems.Single(i => i.Kind == RoomItemKind.Object && i.Layer == 0 && i.Index == prev);
        w.TestGroupSelection([chosen]);
        if (!w.CopySelection()) throw new Exception("Could not copy a decoration");
        Pump(w.CaptureGroup("Cottage bed")); Wait();
        var group = w.ActiveGroup;
        Check(group != null && RoomLook.Art(group.Parts.Single().Look) == bed.LocalArt, "stamp captures the original colors");
        Pump(w.Open(Find(w.Maps, MapKind.Room, room))); Wait();
        w.SetLayer(EditLayer.Lower);
        int original = w.RoomModel.Get(room).Objects[0].Count;
        Pump(w.Paste(new PixelPoint(10, 10))); Wait();
        int Same(RoomPiece p, Picture map, int tx, int ty)
        {
            int different = 0;
            for (int i = 0; i < p.Rgba.Length; i++)
            {
                uint c = p.Rgba[i]; if ((c >> 24) == 0) continue;
                int b = 4 * ((ty * 8 + i / (8 * p.W)) * 512 + tx * 8 + i % (8 * p.W));
                uint editor = (uint)(map.Bgra[b + 2] | map.Bgra[b + 1] << 8 | map.Bgra[b] << 16);
                if (((editor ^ c) & 0xf8f8f8) != 0) different++;
            }
            return different;
        }
        Check(w.RoomModel.Get(room).Objects[0].Last().Look == bed.LocalArt &&
            Same(bed, w.OpenPicture.Picture, 10, 10) == 0, "pasted bed matches the source room");
        Snap(w, Path.Combine(folder, "pasted.png"));
        Pump(w.UndoStep(true)); Wait();
        Check(w.RoomModel.Get(room).Objects[0].Count == original, "undo removes only the pasted piece");
        Pump(w.UndoStep(false)); Wait();
        Check(Same(bed, w.OpenPicture.Picture, 10, 10) == 0, "redo keeps the source colors");
        var shelf = w.RoomPieces.Single(p => p.Family == 3 && p.Id == 0x5c);
        var brush = new MainWindow.PlaceBrush(MainWindow.PlaceKind.RoomPiece, shelf.Id, shelf.Name) { Piece = shelf };
        w.FitMap();
        var drop = w.TestDropPlacement(brush, new PixelPoint(9, 5), () =>
        {
            Check(w.FloatingShown, "shows the bookshelf while dragging");
            Snap(w, Path.Combine(folder, "drag.png"));
        });
        Wait();
        Check(drop == (DragDropEffects.Copy, DragDropEffects.Copy) && !w.FloatingShown &&
            Same(shelf, w.OpenPicture.Picture, 18, 10) == 0, "bookshelf lands at the preview with its own artwork");
        var edge = w.TestDropPlacement(brush, new PixelPoint(31, 31));
        Check(edge == (DragDropEffects.None, DragDropEffects.None) && !w.FloatingShown &&
            w.RoomModel.Get(room).Objects[0].Count == original + 2, "oversize edge drop cannot wrap onto the next row");
        Check(w.Save(), "saved the room");
        var fresh = new MainWindow(new GameDataChoice("Decorations", "", w.DataPath)) { Width = 1240, Height = 820 };
        try
        {
            fresh.Show(); Pump(fresh.Ready); Pump(fresh.Open(Find(fresh.Maps, MapKind.Room, room)));
            Check(Same(bed, fresh.OpenPicture.Picture, 10, 10) == 0 && Same(shelf, fresh.OpenPicture.Picture, 18, 10) == 0,
                "reopened editor matches both original swatches");
            Check(fresh.DecorModel.Groups.Any(g => g.Name == group.Name && RoomLook.Art(g.Parts[0].Look) == bed.LocalArt),
                "saved stamp retains the original colors");
            var path = fresh.DataPath;
            var game = GameEngine.Run(() =>
            {
                RoomBook.Apply(path);
                var drawing = Game.Graphics.RoomDrawing(Game.World.Rooms[room].Definition);
                return drawing.LookAt(11, 11) == bed.LocalArt && drawing.LookAt(19, 11) == shelf.Look;
            });
            Pump(game);
            Check(game.Result, "game loader restores the artwork at both destinations");
        }
        finally { fresh.Close(); }
    }

    private static (uint[], int, int) DecorationFrame(int room, byte[] header, RoomShape shape, string folder, string id)
    {
        var snapshot = ZeldaRtl.CaptureState();
        var runner = MapEventRunner.Instance;
        var target = Game.World.Rooms[room];
        var before = target.Definition;
        bool changed = target.IsChanged;
        void Frame()
        {
            GraphicsRegistry.Instance.BeginFrame();
            ZeldaRtl.RunFrame(0);
            runner.AfterFrame();
            TextRegistry.Instance.AfterFrame();
            GraphicsRegistry.Instance.SortForDrawing();
        }
        try
        {
            runner.Use(new());
            Ram.sram_progress_indicator = 2;
            Ram.sram_progress_flags = 0x10;
            Game.World.ModWorlds.Warp(null, 0x2c, 18, 12);
            for (int i = 0; i < 500 && !(i > 45 && Ram.main_module_index == 9 && Ram.submodule_index == 0); i++) Frame();
            Game.Link.MaxHealth = 160; Game.Link.Health = 160; Ram.link_player_handler_state = 0;
            var d = Game.World.Rooms[0].Original;
            header.CopyTo(d.Header, 0);
            d.Sprites.Clear(); d.Secrets.Clear(); d.Chests.Clear();
            GameEngine.ShapeInto(d, shape);
            target.Set(d);
            Game.World.Rooms.Enter(room, 2, 6);
            string map = EventBook.MapKey(true, room);
            for (int i = 0; i < 600 && !(i > 60 && Ram.main_module_index == 7 && MapEventRunner.MapNow() == map && Ram.submodule_index == 0); i++) Frame();
            if (!Game.World.IsIndoors || MapEventRunner.MapNow() != map) throw new InvalidOperationException("Failed to enter gallery " + id);
            for (int i = 0; i < 35; i++) Frame();
            int side = ZeldaRtl.Env.ppu.extraLeftRight, width = 256 + side * 2;
            var buffer = new byte[width * 240 * 4];
            // Only scenery. Keep the player's sprites, text and HUD out of the comparison.
            var ppu = ZeldaRtl.Env.ppu;
            ppu.screenEnabled[0] &= 3;
            ppu.screenEnabled[1] &= 3;
            ZeldaRtl.DrawPpuFrame(buffer, width * 4, Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var pixels = new uint[256 * 224];
            for (int y = 0; y < 224; y++) for (int x = 0; x < 256; x++)
            {
                int at = (y * width + x + side - ppu.viewShiftX) * 4;
                pixels[y * 256 + x] = 0xff000000u | (uint)buffer[at + 2] | (uint)buffer[at + 1] << 8 | (uint)buffer[at] << 16;
            }
            Controls.Png.Write(Path.Combine(folder, id + ".png"), pixels, 256, 224);
            // The first PPU scanline is line 1. Horizontal widescreen padding was removed above.
            return (pixels, Ram.BG2HOFS_copy2 - Game.World.Rooms.WorldX((RoomId)room, 0), Ram.BG2VOFS_copy2 - Game.World.Rooms.WorldY((RoomId)room, 0) + 1 + ppu.viewShiftY);
        }
        finally
        {
            if (changed) target.Set(before); else target.Reset();
            runner.Use(new()); ZeldaRtl.RestoreState(snapshot);
        }
    }
}
