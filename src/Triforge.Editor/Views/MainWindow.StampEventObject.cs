using Avalonia;
using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using System.Runtime.CompilerServices;
using System.Globalization;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // The scratch brush can also be kept without painting it anywhere on the map.
    private Control StampEventObjectButton()
    {
        var button = Ui.IconButton(Ui.Marquee, "Make event object", "Keep the selected ground tiles (or current brush) as a reusable object. Event commands can stamp it over ground.", () => _ = KeepStampForEvent());
        button.Name = "StampEventObject";
        return button;
    }

    private async Task KeepStampForEvent()
    {
        if (!CanPaint || !OpenPaints || EventsOn || UpperPainting || _after || _openPicture == null || _painting || Shapes != null)
        { _state.Text = "Open an outdoor map's lower layer to make an event object."; return; }
        var map = _open;
        int look = _openPicture.Look;
        int[,] stamp = _selTiles is { } r ? BrushWindow.Crop(Painted, r) : (int[,])_brush.Clone();
        var item = new EventTileStamp("", look, DecorBook.Item.Rows(stamp));
        if (!item.Valid(_tiles.GameCount))
        { _state.Text = "Event objects need 1–16 native ground tiles per side (no custom art or borrowed looks)."; return; }
        string name = await Dialogs.AskText(this, "Make event object", "Name this group of ground tiles. In Events choose “Change map area with object” to use it.", $"Map object {_decor.Objects.Count + 1}", "Keep");
        if (string.IsNullOrWhiteSpace(name) || _open != map) return;
        KeepEventObject(item with { Name = name.Trim() });
    }

    internal bool KeepEventObject(EventTileStamp stamp)
    {
        if (stamp?.Valid(_tiles.GameCount) != true || string.IsNullOrWhiteSpace(stamp.Name)) return false;
        DecorStep("Keep event object", () => _decor.Objects.Insert(0, new DecorBook.Item { Name = stamp.Name, Look = stamp.Look, Tiles = stamp.Tiles.Select(r => r.ToArray()).ToArray() }));
        _state.Text = $"{stamp.Name} saved in My objects. Add Change map area with object to an event.";
        return true;
    }

    private (int key,int width,int height,int look)? StampDestination(string map)
    {
        if (map == null || !int.TryParse(map[(map.IndexOf(':') + 1)..],NumberStyles.HexNumber,null,out int id)) return null;
        if (map.StartsWith("map:") && _project.Map(id) is { } field && field.Width <= 64 && field.Height <= 64 && field.Look >= 0 && field.Look < _areaLooks.Length)
            return (FieldKey(id),field.Width,field.Height,_areaLooks[field.Look]);
        if (map.StartsWith("area:") && id >= 0 && id < _areaLooks.Length)
        { int size = MapCatalog.IsLarge(id) ? 64 : 32; return (id,size,size,_areaLooks[id]); }
        return null;
    }
    private string StampProblem(string map, EventTileStamp stamp, int x, int y)
    {
        if (StampDestination(map) is not { } destination) return "Choose an outdoor map at most 64 × 64 tiles.";
        if (stamp?.Valid(_tiles.GameCount) != true) return "Choose a native tile object first.";
        if (stamp.Look != destination.look) return "The object and destination must share the same native tileset.";
        if (x < 0 || y < 0 || x + stamp.Width > destination.width || y + stamp.Height > destination.height) return "The entire object must fit inside the map.";
        var ground = _work.TryGetValue(destination.key,out var work) ? work : LoadTiles(destination.key);
        var upper = UpperOf(destination.key);
        for (int j = 0; j < stamp.Height; j++) for (int i = 0; i < stamp.Width; i++)
            if (stamp.Tiles[j][i] >= 0 && (ground[y+j,x+i] < 0 || ground[y+j,x+i] >= _tiles.GameCount || upper[y+j,x+i] >= 0))
                return "The object overlaps custom art, a borrowed look or an upper-layer tile. Choose clear native ground.";
        return null;
    }

    private void StampCommandSettings(EventWindow w, StackPanel panel, ScriptEvent ev, List<int> n, StrongBox<string> text)
    {
        var map = ev?.Map ?? OpenMapKey;
        var destination = StampDestination(map);
        var previous = EventTileStamp.Decode(text.Value);
        var options = new List<EventTileStamp>();
        if (previous != null) options.Add(previous);
        options.AddRange(_decor.Objects.Select(it => new EventTileStamp(it.Name,it.Look,it.Tiles)).Where(s => s.Valid(_tiles.GameCount) && s.Look == destination?.look));
        var combo = new ComboBox { Name = "StampEventObjectChoice", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            ItemsSource = new[] { "Choose an object…" }.Concat(options.Select((s,i) => $"{s.Name} · {s.Width} × {s.Height}" + (i == 0 && previous != null ? " (saved snapshot)" : ""))).ToArray(),
            SelectedIndex = previous != null ? 1 : 0 };
        combo.SelectionChanged += (_,_) =>
        {
            text.Value = combo.SelectedIndex > 0 ? options[combo.SelectedIndex - 1].Encode() : "";
        };
        panel.Children.Add(EventWindow.Head("Object to stamp"));
        panel.Children.Add(combo);
        panel.Children.Add(EventWindow.Note("Choose a native ground object from My objects. The event keeps its exact tiles, even if the original object is renamed or deleted."));
        int maxX = Math.Max(0,(destination?.width ?? 1)-1), maxY = Math.Max(0,(destination?.height ?? 1)-1);
        panel.Children.Add(EventWindow.Head("Destination top-left"));
        var choose = EventWindow.Action("Choose on the map…", async () =>
        {
            var pic = await MapPictureOf(map);
            if (pic == null) return;
            var pick = new PlacePickWindow("Stamp object top-left",pic,16,new PixelPoint(n[0],n[1]));
            if (TestPlacePick != null) TestPlacePick(pick); else await pick.ShowDialog(w);
            if (pick.Chosen is { } point) { n[0] = Math.Clamp(point.X,0,maxX); n[1] = Math.Clamp(point.Y,0,maxY); w.Rebuild(); }
        }, "Click the top-left tile of the new object's footprint.");
        panel.Children.Add(EventWindow.Row("X",w.Number(n[0],0,maxX,v=>n[0]=v),null,choose));
        panel.Children.Add(EventWindow.Row("Y",w.Number(n[1],0,maxY,v=>n[1]=v)));
        panel.Children.Add(EventWindow.Note("Changes native ground appearance and collision. Transparent cells leave the map untouched. The change persists in the player's save. Add another stamp with different tiles to restore or replace it later. Outdoor lower layers only."));
        w.OkCheck = () => StampProblem(map,EventTileStamp.Decode(text.Value),n[0],n[1]);
    }

    internal string TestStampProblem(string map,EventTileStamp stamp,int x,int y) => StampProblem(map,stamp,x,y);
}
