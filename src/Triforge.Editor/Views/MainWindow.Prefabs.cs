using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly Dictionary<string,WriteableBitmap> _prefabArt=new();
    private WriteableBitmap PrefabArt(string id)
    {
        if(MapPrefabs.Find(id)==null)return null;
        if(!_prefabArt.TryGetValue(id,out var art))_prefabArt[id]=art=Bitmaps.From(Pic(MapPrefabs.Pixels(id),16,16));
        return art;
    }
    private IEnumerable<PlacementChoice> PrefabChoices()
    {
        for(int i=0;i<MapPrefabs.All.Count;i++)
        {
            var p=MapPrefabs.All[i];yield return new(new(PlaceKind.Prefab,i,p.Name),()=>Fitted(PrefabArt(p.Id),16,16,42));
        }
    }
    private async Task PutPrefab(PlaceBrush brush,PixelPoint cell)
    {
        if(_bookBroken||!CanEditEvents||brush.Value<0||brush.Value>=MapPrefabs.All.Count||!KitTileIsFree(cell))
        {_state.Text="Choose a clear tile for the decorative effect.";return;}
        var prop=MapPrefabs.All[brush.Value];
        var step=Snapshot(_open.Id,"Place "+prop.Name);
        var e=new ScriptEvent{Id=_book.NewEventId(),Map=OpenMapKey,Name=prop.Name,X=cell.X,Y=cell.Y,Pages=[MapPrefabs.Page(prop.Id)]};
        _book.Events.Add(e);
        PushEventStep(step);
        await RefreshEvents(true);
        _state.Text=$"Placed {prop.Name}. Select it to edit its effects or move it; Undo removes it.";
        if(!_repeatPlacement&&_events.FirstOrDefault(m=>m.Source is ScriptRef r&&r.Id==e.Id) is {} created)FocusMapEvent(created,false);
    }
    private void ShowPrefabArt(bool showMarkers)
    {
        _map.Prefabs=showMarkers&&_eventMode?null:_events.Where(e=>e.Source is ScriptRef r&&Script(r.Id)?.Pages.FirstOrDefault()?.Prefab!=null)
            .Select(e=>new PixelGrid.Prop(e.X,e.Y,PrefabArt(Script(((ScriptRef)e.Source).Id).Pages[0].Prefab)))
            .Where(p=>p.Art!=null).ToArray();
    }
}
