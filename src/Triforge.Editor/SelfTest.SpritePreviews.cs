using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void SpritePreviewsTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException("Sprite previews: " + name); log($"PASS Sprite previews {++count:00}: {name}"); }
        void Settle() => Pump(Task.Delay(150));
        T Control<T>(Control root, string name) where T : Control => root.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        bool Shows(Control root, WriteableBitmap bitmap) => root.GetVisualDescendants().OfType<Image>()
            .Any(image => image.IsEffectivelyVisible && ReferenceEquals(image.Source, bitmap));
        void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        byte[] Pixels(WriteableBitmap bitmap)
        {
            using var image = bitmap.Lock();
            var data = new byte[bitmap.PixelSize.Width * bitmap.PixelSize.Height * 4];
            for (int y = 0; y < bitmap.PixelSize.Height; y++) Marshal.Copy(image.Address + y * image.RowBytes, data, y * bitmap.PixelSize.Width * 4, bitmap.PixelSize.Width * 4);
            return data;
        }
        int ColorCount(WriteableBitmap bitmap, byte r, byte g, byte b)
        {
            var data = Pixels(bitmap); int n = 0;
            for (int i = 0; i < data.Length; i += 4) if (data[i + 3] != 0 && data[i] == b && data[i + 1] == g && data[i + 2] == r) n++;
            return n;
        }
        WriteableBitmap Preview(int sprite, int variant = 0) { var task = w.SpritePreview(sprite, variant); Pump(task); Settle(); return task.Result; }
        void Edit(Action change, bool keep = true)
        {
            w.TestDatabaseWindow = win => { win.Show(); Settle(); change(); if (keep) win.Accept(); else win.Close(); };
            try { Pump(w.EditDatabase()); Settle(); } finally { w.TestDatabaseWindow = null; }
        }

        Edit(() => { });
        var model = w.SpritesModel;
        int sprite = (int)EnemyId.Buzzblob, variantId = 0, id = 0;
        int journal = w.JournalAt;
        SpriteEntry Variant() => model.Variants.Single(v => v.Variant == variantId);
        var native = Preview(sprite);
        Check(native != null && native.PixelSize.Width > 0, "unchanged enemies still have native previews");
        byte[] nativePixels = Pixels(native);
        var map = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
        try
        {
            Edit(() =>
            {
                var variant = model.Duplicate(model.All.Single(s => s.Id == sprite));
                variantId = variant.Variant; variant.Name = "Preview test enemy";
                variant.Colors = Enumerable.Repeat(0x7c1f, 15).ToArray(); variant.Size = 100;
            });
            var pink = Preview(sprite, variantId);
            Check(pink != null && ColorCount(pink, 255, 0, 255) > 20, "a native-art variant displays its own palette");
            Check(Pixels(Preview(sprite)).SequenceEqual(nativePixels), "the variant palette never leaks into its base enemy");
            Edit(() => model.All.Single(s => s.Id == sprite).Colors = Enumerable.Repeat(0x03e0, 15).ToArray());
            Check(ColorCount(Preview(sprite), 0, 255, 0) > 20, "editing a base enemy's palette updates its preview too");
            Check(ColorCount(Preview(sprite, variantId), 255, 0, 255) > 20, "a variant's own palette takes precedence over the edited base palette");
            Edit(() => Variant().Colors = null);
            Check(ColorCount(Preview(sprite, variantId), 0, 255, 0) > 20, "a variant without its own palette inherits the base enemy's colours");
            Pump(w.UndoStep(true)); Pump(w.UndoStep(true)); Settle();
            Check(Pixels(Preview(sprite)).SequenceEqual(nativePixels), "Undo restores the original base appearance without a stale cached recolour");
            Edit(() => Variant().Size = 200);
            var large = Preview(sprite, variantId);
            Check(large.PixelSize.Width == pink.PixelSize.Width * 2 && large.PixelSize.Height == pink.PixelSize.Height * 2,
                "authored size changes the preview footprint rather than auto-fitting it away");
            Check(ReferenceEquals(large, Preview(sprite, variantId)), "repeated preview requests reuse the current image");
            Pump(w.UndoStep(true)); Settle();
            Check(Preview(sprite, variantId).PixelSize == pink.PixelSize, "Undo refreshes the variant's size immediately");
            Pump(w.UndoStep(false)); Settle();
            Check(Preview(sprite, variantId).PixelSize == large.PixelSize, "Redo restores the larger preview");

            LookModel Art() => new()
            {
                FrameWidth = 12, FrameHeight = 20, OriginX = 6, OriginY = 16,
                Pictures = [Enumerable.Repeat(0xff0000ffu, 240).ToArray(), Enumerable.Range(0, 240).Select(i => i % 12 < 2 ? 0u : 0xffffff00u).ToArray()],
                Animations = [new() { Name = "Imported idle", Frames = [1, 0], Times = [8, 8] }], Otherwise = "Imported idle"
            };
            Edit(() => Variant().Look = Art());
            var custom = Preview(sprite, variantId);
            Check(custom.PixelSize == new PixelSize(24, 40) && ColorCount(custom, 0, 255, 255) == 800,
                "assigned custom art uses the animation's first step, its own colours, transparency and size");
            Check(ColorCount(custom, 255, 0, 255) == 0, "native palette overrides do not tint imported RGBA art");
            Check(Pixels(Preview(sprite)).SequenceEqual(nativePixels), "custom art stays isolated from the base enemy");
            var framesTask = model.Frames(sprite); Pump(framesTask);
            var frame = framesTask.Result.First(f => f.Width > 0 && f.Height > 0);
            Edit(() => Variant().Look.Shows[$"{frame.Graphics}:{frame.Direction}"] = "");
            Check(ColorCount(Preview(sprite, variantId), 255, 0, 255) > 20,
                "an explicitly unmapped native pose falls back to native art and the custom palette");
            Pump(w.UndoStep(true)); Settle(); custom = Preview(sprite, variantId);
            Check(ColorCount(custom, 0, 255, 255) == 800, "Undo restores the imported-pose assignment");
            Edit(() => { Variant().Size = 300; Variant().Look.Pictures[1] = Enumerable.Repeat(0xff0000ffu, 240).ToArray(); }, false);
            custom = Preview(sprite, variantId);
            Check(custom.PixelSize == new PixelSize(24, 40) && ColorCount(custom, 0, 255, 255) == 800,
                "cancelling database edits restores both custom pixels and scale");
            Check(Pixels(Preview(sprite, 999999)).SequenceEqual(nativePixels), "a missing variant falls back to its base image");
            int other = (int)EnemyId.Octorok;
            Check(Pixels(Preview(other, variantId)).SequenceEqual(Pixels(Preview(other))), "a variant cannot leak onto a different enemy type");

            Pump(w.Open(map)); Pump(w.EnterMapEvents()); Settle();
            w.TestBook(book =>
            {
                id = book.NewEventId();
                book.Events.Add(new() { Id = id, Name = "Preview test encounter", Map = w.EmptyProject ? EventBook.FieldKey(1) : EventBook.MapKey(false, 0x2c), X = 10, Y = 10,
                    Pages = [new() { Sprite = sprite, EnemyVariant = variantId, GameBehavior = true }, new() { Sprite = other, SelfSwitch = "A", GameBehavior = true }] });
            });
            Pump(w.Open(map)); Settle();
            MapEvent Mark() => w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == id);
            ToggleButton EventRow() => w.GetVisualDescendants().OfType<ToggleButton>()
                .Single(button => button.Name == "MapEventRow" && button.Tag is MapEvent { Source: ScriptRef reference } && reference.Id == id);
            Border InspectorPortrait() => Control<Border>(w, "EventInspectorPortrait");
            Check(w.MarkersShown.Any(m => m.X == 10 && m.Y == 10 && ReferenceEquals(m.Picture, custom)),
                "the actual map marker uses the custom enemy image and size");
            Control<ComboBox>(w, "MapDockView").SelectedIndex=1; Settle(); w.TestSearch("Preview test enemy"); Settle();
            Check(Shows(w, custom), "the searchable placement palette displays the custom enemy's art");
            Snap(w, Path.Combine(folder, "custom-enemy-palette.png"));
            w.TestSearch(""); Control<ComboBox>(w, "MapDockView").SelectedIndex=0; Settle(); w.FocusMapEvent(Mark()); Settle();
            Check(Shows(EventRow(), custom), "the event row displays the placed variant instead of the base sprite");
            Check(Shows(InspectorPortrait(), custom) && Control<TextBlock>(w, "EventInspectorAppearance").Inlines
                .OfType<Avalonia.Controls.Documents.Run>().Any(run => run.Text == "Preview test enemy · 200% size"),
                "the inspector displays the selected variant's art, name and size");
            Snap(w, Path.Combine(folder, "custom-enemy-map.png"));
            ToggleButton State(string label) => w.GetVisualDescendants().OfType<ToggleButton>().Single(b => Equals(b.Content, label));
            Click(State("2 · Local switch A"));
            Check(Shows(InspectorPortrait(), Preview(other)) && Shows(EventRow(), custom)
                && w.MarkersShown.Any(m => m.X == 10 && m.Y == 10 && ReferenceEquals(m.Picture, custom)),
                "the inspector shows the selected state while the browser and marker keep the first page");
            Click(State("1 · Default"));
            w.TestEventWindow = win =>
            {
                win.Show(); Settle();
                Check(ReferenceEquals(Control<EventMapPreview>(win, "EventMapPreview").Actor, custom),
                    "the draft map preview shows the selected custom enemy");
                Check(Control<TextBlock>(win, "EventAppearanceCaption").Text.Contains("Preview test enemy · 200%"),
                    "the collapsed appearance section names the variant and its authored size");
                Control<Expander>(win, "EventAppearance").IsExpanded = true; Settle();
                Check(ReferenceEquals(Control<Image>(win, "EventGraphicPreview").Source, custom),
                    "the expanded appearance section uses the same custom image");
                Check(Control<TextBlock>(win, "EventGraphicCaption").Text.Contains("Still preview"),
                    "the appearance explains that Test draft is needed to see movement");
                Snap(win, Path.Combine(folder, "custom-enemy-event.png")); win.CloseNow();
            };
            Pump(w.EditEvent(Mark())); w.TestEventWindow = null;
            Edit(() => Variant().Size = 100); var smaller = Preview(sprite, variantId); Settle();
            Check(w.MarkersShown.Any(m => m.X == 10 && m.Y == 10 && ReferenceEquals(m.Picture, smaller) && m.Picture.Size.Width == 12)
                && Shows(EventRow(), smaller) && Shows(InspectorPortrait(), smaller),
                "applying database changes refreshes the already-visible map marker, event row and inspector");
            Pump(w.UndoStep(true)); Settle(); var restored = Preview(sprite, variantId);
            Check(w.MarkersShown.Any(m => m.X == 10 && m.Y == 10 && ReferenceEquals(m.Picture, restored) && m.Picture.Size.Width == 24)
                && Shows(EventRow(), restored) && Shows(InspectorPortrait(), restored),
                "Undo refreshes the already-visible map marker, event row and inspector");
            Task<WriteableBitmap> pending = null;
            Edit(() => { pending = w.SpritePreview(sprite, 123456); Variant().Size = 150; });
            Pump(pending);
            Check(pending.Result == null && Preview(sprite, variantId).PixelSize == new PixelSize(18, 30), "an in-flight old request cannot repopulate a superseded preview cache");
        }
        finally
        {
            w.TestDatabaseWindow = null; w.TestEventWindow = null; w.TestSearch("");
            while (w.JournalAt > journal) Pump(w.UndoStep(true));
        }
        log($"Sprite previews: {count} passed");
    }
}
