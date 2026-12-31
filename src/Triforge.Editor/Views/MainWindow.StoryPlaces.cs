using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private string _storyMap;
    private int _storyRange, _storyLayout = 3;
    private bool _showStoryObjects = true;
    private readonly HashSet<string> _storyPins = new();
    private readonly Dictionary<int, Point> _storyPositions = new();
    private Action _cancelStoryGesture;
    private int _storyGeneration;
    private readonly Dictionary<string,Task<Picture>> _storyPictures = new();
    private readonly Dictionary<int,WriteableBitmap> _storyCrops = new();

    private static string StoryAddress(MapNode n) => n?.Kind switch
    {
        MapKind.Field => EventBook.FieldKey(n.Id),
        MapKind.Room => EventBook.MapKey(true,n.Id),
        MapKind.Area => EventBook.MapKey(false,n.Id),
        _ => null
    };

    private bool StoryWritable(MapNode n) => n?.Kind switch
    {
        MapKind.Field => _project.Map(n.Id) != null,
        MapKind.Room => _rm != null && _ro.Has(n.Id),
        MapKind.Area => _ow != null,
        _ => false
    };

    private static IEnumerable<MapNode> StoryMaps(IEnumerable<MapNode> nodes)
    {
        foreach (var n in nodes)
        {
            if (n.Kind != MapKind.Folder) yield return n;
            else foreach (var child in StoryMaps(n.Children)) yield return child;
        }
    }

    private static bool FixedScene(ScriptEvent e) => e.Pages.Any(p => p.Trigger == EventTrigger.Scene);
    private string StoryPlace(ScriptEvent e) => e.Id < 0 ? $"Common event C{-e.Id}" :
        $"{StoryMap(e.Map)?.Path ?? "Map missing"} · {e.Map} · ({e.X}, {e.Y})";

    private void EnterStory()
    {
        if (!LegacyStoryEnabled) { ShowCampaign(); return; }
        if (_storyView != null) { ShowStory(_storyId); return; }
        var focus = _overview?.View.FocusedStory;
        _storyMap = focus?.Map ?? StoryAddress(_overview?.View.Selected?.Node) ?? OpenMapKey;
        _storyRange = 0;
        _npcStudio = false;
        _storySearch = "";
        _storyScope = 0;
        ShowStory(focus?.Id ?? (_overview == null && _chosenEvent?.Source is ScriptRef r ? r.Id : 0));
    }

    private void ReleaseStoryPictures()
    {
        ++_storyGeneration;
        _storyPictures.Clear();
        foreach (var crop in _storyCrops.Values) crop.Dispose();
        _storyCrops.Clear();
        _cancelStoryGesture = null;
    }

    // Read the same live tiles as World Overview. Never open another map in the
    // editor just to render a thumbnail or discard work on the current map.
    private Task<Picture> StoryPicture(string key)
    {
        if (_storyPictures.TryGetValue(key,out var pending)) return pending;
        async Task<Picture> Read()
        {
            if (StoryMap(key) is not {} n) return null;
            if (n.Kind == MapKind.Room)
                return (await RoomPicture(n.Id))?.Picture;
            return (await ReadSheet(new Sheet(n.Id,n.Name,0,0,0,0,n))).art;
        }
        // Retain a couple of full sheets, never an entire world of full-size bitmaps.
        foreach (var done in _storyPictures.Where(x=>x.Value.IsCompleted).Select(x=>x.Key).SkipLast(1).ToList())
            _storyPictures.Remove(done);
        return _storyPictures[key] = Read();
    }

    private async Task PrepareStoryTile(ScriptEvent source, EventPage page, Control target)
    {
        int generation = _storyGeneration;
        int sprite = StoryPortrait(page);
        if (sprite >= 0)
        {
            if (page?.Sprite >= 0)
            {
                var picture = await SpritePreview(page.Sprite, page.EnemyVariant);
                target.InvalidateVisual();
                if (picture != null) return;
            }
            else
            {
                await LoadPortrait(sprite,target);
                if (_spritePictures.GetValueOrDefault(sprite) != null) return;
            }
        }
        if (source?.Id is not > 0 || string.IsNullOrEmpty(source.Map) || _storyCrops.ContainsKey(source.Id)) return;
        try
        {
            // Let the visible sheet render first. Superseded searches need no work.
            await Task.Yield();
            if (generation != _storyGeneration || _storyCrops.ContainsKey(source.Id)) return;
            var map = await StoryPicture(source.Map);
            if (generation != _storyGeneration || map == null) return;
            if (!_storyCrops.ContainsKey(source.Id))
            {
                const int side = 64;
                if (map.Width < side || map.Height < side) return;
                int x = Math.Clamp(source.X*16+8-side/2,0,map.Width-side);
                int y = Math.Clamp(source.Y*16+8-side/2,0,map.Height-side);
                var cut = new Picture(side,side);
                for (int i=0;i<side;i++)
                    Buffer.BlockCopy(map.Bgra,4*((y+i)*map.Width+x),cut.Bgra,4*i*side,4*side);
                _storyCrops[source.Id] = Bitmaps.From(cut);
            }
            target.InvalidateVisual();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); } // retain the command symbol
    }

    private async Task<List<MapEvent>> StoryObjects(MapNode n)
    {
        if (n == _open) return _events.Where(x=>x.Kind!=EventKind.Script).ToList();
        if (n.Kind == MapKind.Field) return FieldMarks(n.Id);
        var marks = await GameEngine.Run(() => n.Kind == MapKind.Area
            ? Events.OfArea(n.Id,MapCatalog.Title,_ow,_spriteStep,_tables)
            : Events.OfRoom(n.Id,MapCatalog.Title,_rm,_ro.Has(n.Id)?_ro.Get(n.Id):null,_tables));
        if (n.Kind == MapKind.Room) marks.AddRange(RoomStartMark(n.Id));
        marks.AddRange(WorldMarks(n));
        marks.AddRange(GateMarks(n,marks));
        return marks;
    }

    internal bool MoveStoryEvent(int id, string map, PixelPoint tile)
    {
        if (id<=0 || Script(id) is not {} e || FixedScene(e) || StoryMap(map) is not {} n || !StoryWritable(n)) return false;
        int side = n.Kind==MapKind.Area && MapCatalog.IsLarge(n.Id) ? 64 : 32;
        var field = n.Kind == MapKind.Field ? _project.Map(n.Id) : null;
        if (tile.X<0 || tile.Y<0 || tile.X >= (field?.Width ?? side) || tile.Y >= (field?.Height ?? side)) return false;
        if (e.Map==map && e.X==tile.X && e.Y==tile.Y) return false;
        var step = Begin("Move story event",new[]{"book"},MapNode.None);
        e.Map=map;
        e.X=tile.X;
        e.Y=tile.Y;
        End(step);
        return true;
    }

    // A persistent switch is the bridge between locations. Calling the commands
    // at the source instead would use the source room, actor and timing.
    private string StoryGateProblem(ScriptEvent source, int page, ScriptEvent target, int destination)
    {
        if (source == null || target == null || source.Id == target.Id ||
            (uint)page >= source.Pages.Count || (uint)destination >= target.Pages.Count)
            return "Select two different events and a page on each.";
        if (target.Id < 0 || FixedScene(target)) return "Choose a custom map event as the destination. The game controls original scene timing.";
        var p = target.Pages[destination];
        if (p.Switch1 > 0 && p.Switch2 > 0) return "Both switch conditions on that page are already used.";
        var start = source.Pages[page];
        if (start.Commands.Any(c=>c.Op=="switch" && c.Arg(2)==1 &&
            new[]{p.Switch1,p.Switch2}.Any(n=>n>0 && c.Arg(0)<=n && n<=Math.Max(c.Arg(0),c.Arg(1)))))
            return "This event already enables a required switch on that page.";
        if (start.Trigger == EventTrigger.Scene && !GameScenes.AtOnce(start.Commands))
            return "This scene has delayed commands. Review its timing first.";
        if (start.Commands.Any(c=>c.Op is "exit" or "jump" or "transfer" or "endgame" or "gameover" or "title"))
            return "This page can exit early. Put the switch before the exit in Advanced.";
        return null;
    }

    internal int GateStory(int from, int page, int to, int destination)
    {
        var nodes = StoryNodes();
        var source=nodes.FirstOrDefault(e=>e.Id==from);
        var target=nodes.FirstOrDefault(e=>e.Id==to);
        if (StoryGateProblem(source,page,target,destination) != null) return 0;
        var start=source.Pages[page];
        var end=target.Pages[destination];
        int number=_book.Switches.Count+1;
        while (number<=5000 && (UsesOf(false,number).Count != 0 ||
            _book.Gates?.Any(g=>g.Kind==GateKind.Switch && g.A==number)==true)) number++;
        if (number>5000) return 0;
        var step=Begin("Enable a story page after another event",new[]{"book"},MapNode.None);
        while (_book.Switches.Count < number-1) _book.Switches.Add("");
        _book.Switches.Add($"After {EventTitle(source)} {StoryKey(from)}");
        start.Commands.Add(EventCommand.SetSwitch(number,true));
        if (end.Switch1==0) end.Switch1=number; else end.Switch2=number;
        End(step);
        return number;
    }
}
