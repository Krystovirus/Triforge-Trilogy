using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private SurfacesPart _surfaceBefore;
    private List<SurfaceRecipe> _surfaceRecipes;
    private Dictionary<SurfaceRecipe,int> _surfaceIds;
    private HashSet<(int X,int Y)> _surfaceCells, _surfaceProtected;
    private Dictionary<(int,int),uint[]> _surfacePixels;
    private int _surfaceGround, _surfaceMaterial, _surfaceLook, _surfaceSetId;
    private int _surfaceKnown;      // the recipes there before the stroke
    private int[] _surfaceTypes;    // the tiles' types, in the recipes' order
    private bool _surfaceRefreshed, _surfaceFailed, _surfaceBusy;
    private Dictionary<(int X,int Y),int> _regionOwners;
    private uint[][] _regionPalette;
    internal readonly ComboBox SurfacePicker = new() { ItemsSource=RegionMaterial.Names, SelectedIndex=0, MinWidth=150, IsVisible=false, Margin=new Thickness(10,2,10,8), HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Stretch };
    private bool RegionSurface => SurfacePicker.SelectedIndex > 0;
    private int RegionMaterialCode => RegionMaterial.Codes[SurfacePicker.SelectedIndex];

    private void SurfacePickerChanged()
    {
        if(_openPicture==null)return;
        _map.HoverSize=new PixelSize(3,3);
        UpdateGhost();
        UpdateHint();
    }

    private BookTileset SurfaceSet => _project?.Tilesets?.FirstOrDefault(t => t.Id == _project.Map(_open.Id)?.Tileset);
    private bool CanSurface => !VanillaOnly && CanTerrain && _open?.Kind == MapKind.Field && !_worldBroken &&
        (_project.Map(_open.Id)?.Tileset == 0 || SurfaceSet?.Surfaces != null &&
            !_project.Maps.Any(m => m.Id != _open.Id && m.Tileset == SurfaceSet.Id));

    // Only walkable native ground and soft ground in the map's own palette.
    // No water, ledges, wall, entrances, or custom pictures are converted.
    private bool SurfaceTile(int tile) => tile >= 0 && tile < _tiles.Count && _openPicture != null &&
        _openPicture.TilePictures.ContainsKey(tile) &&
        _tiles.Types(tile).All(t => t is 0 or 4 or 0x40 or 0x48 or 0x4a);
    private int SurfaceGround => _brush.GetLength(0)==1 && _brush.GetLength(1)==2 && !RegionSurface ? _brush[0,0] : AreaGround(LookArea);
    private int SurfaceMaterial => _brush[0,_brush.GetLength(1)-1];
    private bool SurfaceSource(int tile) => tile>=0 && tile<_tiles.Count && _openPicture.TilePictures.ContainsKey(tile) && !_openPicture.AnimTiles.ContainsKey(tile);
    private bool SurfaceSampleReady => CanSurface && SurfaceTile(SurfaceGround) && (RegionSurface ||
        _brush.GetLength(0)==1 && _brush.GetLength(1) is 1 or 2 && SurfaceGround!=SurfaceMaterial && SurfaceSource(SurfaceMaterial));

    private bool BeginSurface()
    {
        if (!SurfaceSampleReady) return false;
        _surfaceBefore = SurfacesOf(_open.Id);
        _surfaceGround = SurfaceGround;
        _surfaceMaterial = RegionSurface ? RegionMaterialCode : SurfaceMaterial;
        _surfaceLook = LookArea & 0x7f;
        var set = SurfaceSet;
        _surfaceSetId = set?.Id ?? ((_project.Tilesets?.Select(s => s.Id).DefaultIfEmpty().Max() ?? 0) + 1);
        _surfaceRecipes = set?.Surfaces?.ToList() ?? new();
        _surfaceKnown = _surfaceRecipes.Count;
        _surfaceTypes = set?.Types ?? Array.Empty<int>();
        // Reserve room for every possible mask and parity of the pair.
        if (_surfaceRecipes.Count > SurfaceRecipe.MaxTiles - 512)
        {
            _state.Text = "The surface tileset is almost full.";
            ClearSurfaceStroke(); return false;
        }
        _surfaceIds = new();
        for(int i=0;i<_surfaceRecipes.Count;i++) _surfaceIds.TryAdd(_surfaceRecipes[i],i);
        try
        {
            var sources = (RegionSurface ? new[]{_surfaceGround,52,171,198} : new[]{_surfaceGround,_surfaceMaterial})
                .Select(t=>(Look:_surfaceLook,Tile:t));
            if(RegionSurface && (RegionMaterial.BiomeCode(_surfaceMaterial) || _surfaceRecipes.Any(r=>r.Algorithm==3)))
                sources=sources.Concat(BiomeMaterial.Sources);
            var selected=sources.Distinct().ToArray();
            var loaded = GameEngine.RunFirst(() => (
                selected.ToDictionary(t=>(t.Look,t.Tile),t=>SurfaceRecipe.LocalTile(t.Look,t.Tile)),
                RegionSurface ? SurfaceRecipe.LocalPalette(_surfaceLook) : null
            )).GetAwaiter().GetResult();
            _surfacePixels=loaded.Item1;_regionPalette=loaded.Item2;
        }
        catch (Exception ex)
        {
            _state.Text = "Cannot read local surface materials: "+ex.Message;
            ClearSurfaceStroke(); return false;
        }
        _surfaceCells = new(); _surfaceProtected = new();
        _regionOwners=RegionSurface?new():null;
        foreach (var ev in _events) _surfaceProtected.Add((ev.X,ev.Y));
        if (_project.Start is { Room:null } start && start.Map == _open.Id) _surfaceProtected.Add((start.X,start.Y));
        var up = UpperOf(OpenKey);
        var t = Painted;
        // (tiles of a tileset the map no longer has: the ground they show, the new tileset's numbers are other pictures)
        if(set==null)
            Apply((from y in Enumerable.Range(0,t.GetLength(0)) from x in Enumerable.Range(0,t.GetLength(1))
                where t[y,x] is >=BookMap.OwnBase and <BookMap.KeptBase select (x,y,GroundOf(OpenKey))).ToList());
        for(int y=0;y<t.GetLength(0);y++)for(int x=0;x<t.GetLength(1);x++)
        {
            if(up[y,x]>=0)_surfaceProtected.Add((x,y));
            if(RegionSurface && t[y,x]==_surfaceGround) _regionOwners[(x,y)]=0;
            if(t[y,x]-BookMap.OwnBase is int i && i>=0 && i<_surfaceRecipes.Count)
            {
                var r = _surfaceRecipes[i];
                if(r.Look==_surfaceLook && r.Ground==_surfaceGround)
                {
                    if(RegionSurface && r.Algorithm is 2 or 3)_regionOwners[(x,y)]=r.Material;
                    if(!RegionSurface && r.Algorithm==1 && r.Material==_surfaceMaterial)_surfaceCells.Add((x,y));
                }
            }
        }
        return true;
    }

    private void GrowSurface(PixelPoint at)
    {
        if(_surfaceCells==null || _surfaceFailed)return;
        if(_regionOwners!=null){GrowRegionSurface(at);return;}
        var t = Painted;
        var dirty = new HashSet<(int X,int Y)>();
        for(int y=Math.Max(at.Y,0);y<Math.Min(at.Y+3,t.GetLength(0));y++)
            for(int x=Math.Max(at.X,0);x<Math.Min(at.X+3,t.GetLength(1));x++)
                if (t[y,x] == _surfaceGround && !_surfaceProtected.Contains((x,y)) && _surfaceCells.Add((x,y)))
                    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)dirty.Add((x+i,y+j));
        var output = new List<(int X,int Y,int Tile)>();
        foreach(var p in dirty.OrderBy(p=>p.Y).ThenBy(p=>p.X))
        {
            if(!_surfaceCells.Contains(p) || _surfaceProtected.Contains(p))continue;
            int mask=0;
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                if(_surfaceCells.Contains((p.X+x,p.Y+y)))mask|=1<<((y+1)*3+x+1);
            var r = new SurfaceRecipe(_surfaceLook,_surfaceGround,_surfaceMaterial,mask,(p.X^p.Y)&1);
            if(!_surfaceIds.TryGetValue(r,out int id))
            {
                id=_surfaceRecipes.Count;_surfaceRecipes.Add(r);_surfaceIds.Add(r,id);
            }
            int tile = BookMap.OwnBase+id;
            _openPicture.TilePictures[tile] = r.Render((look,source) => _surfacePixels[(look,source)]);
            output.Add((p.X,p.Y,tile));
        }
        Apply(output);
    }

    private void GrowRegionSurface(PixelPoint at)
    {
        var t=Painted;
        int width=t.GetLength(1), height=t.GetLength(0);
        var dirty=new HashSet<(int X,int Y)>();
        for(int y=Math.Max(0,at.Y);y<Math.Min(height,at.Y+3);y++)
            for(int x=Math.Max(0,at.X);x<Math.Min(width,at.X+3);x++)
                if(_regionOwners.TryGetValue((x,y),out int old) && old!=_surfaceMaterial && !_surfaceProtected.Contains((x,y)))
                {
                    _regionOwners[(x,y)]=_surfaceMaterial;
                    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)dirty.Add((x+i,y+j));
                }
        var output=new List<(int X,int Y,int Tile)>();
        foreach(var p in dirty.OrderBy(p=>p.Y).ThenBy(p=>p.X))
        {
            if(!_regionOwners.TryGetValue(p,out int center) || _surfaceProtected.Contains(p))continue;
            var around=new int[9];int fixedEdges=0;
            for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
            {
                int i=(y+1)*3+x+1;
                var q=(Math.Clamp(p.X+x,0,width-1),Math.Clamp(p.Y+y,0,height-1));
                if(!_regionOwners.TryGetValue(q,out around[i]))fixedEdges|=1<<i;
            }
            bool uniform=around.All(v=>v==center);
            if(uniform && center==0){output.Add((p.X,p.Y,_surfaceGround));continue;}
            bool biome=around.Any(RegionMaterial.BiomeCode);
            int variant=RegionMaterial.Fleck(p.X,p.Y,13)%(biome?256:6);
            var r=new SurfaceRecipe(_surfaceLook,_surfaceGround,center,uniform?0:fixedEdges,0,biome?3:2,
                string.Join(",",around),uniform?0:p.X,uniform?0:p.Y,variant);
            if(!_surfaceIds.TryGetValue(r,out int id))
            {
                if(_surfaceRecipes.Count>=SurfaceRecipe.MaxTiles){AbortSurface();return;}
                id=_surfaceRecipes.Count;_surfaceRecipes.Add(r);_surfaceIds.Add(r,id);
            }
            int tile=BookMap.OwnBase+id;
            if(!_openPicture.TilePictures.ContainsKey(tile) || tile-BookMap.OwnBase >= (SurfaceSet?.Surfaces?.Count??0))
                _openPicture.TilePictures[tile]=r.Render((look,source)=>_surfacePixels[(look,source)],_=>_regionPalette);
            output.Add((p.X,p.Y,tile));
        }
        Apply(output);
    }

    private void AbortSurface()
    {
        var changes=new List<(int X,int Y,int Tile)>();
        for(int y=0;y<_strokeBefore.GetLength(0);y++)for(int x=0;x<_strokeBefore.GetLength(1);x++)
            if(Painted[y,x]!=_strokeBefore[y,x]) changes.Add((x,y,_strokeBefore[y,x]));
        Apply(changes);
        _surfaceFailed=true;
        _state.Text="The surface tileset is full. The stroke was not applied.";
    }

    /// <summary>The recipes the map shows nowhere forgotten at the end of a stroke (a tile goes through several while the
    /// mouse grows the surface): those the stroke made, the ones from before keeping their numbers. Of a tileset half
    /// full, all of them: its tiles get other numbers.</summary>
    private void ForgetUnusedSurfaces()
    {
        if (_surfaceRecipes == null || _surfaceFailed) return;
        bool all = _surfaceRecipes.Count > SurfaceRecipe.MaxTiles / 2;
        int from = all ? 0 : _surfaceKnown;
        var t = Painted;
        var used = new SortedSet<int>();
        foreach (int tile in t) if (tile - BookMap.OwnBase is int id && id >= from && id < _surfaceRecipes.Count) used.Add(id);
        if (used.Count == _surfaceRecipes.Count - from) return;
        var kept = _surfaceRecipes.Take(from).ToList();
        var types = Enumerable.Range(0, from).Select(TypeOf).ToList();
        var to = new Dictionary<int, int>();
        foreach (int id in used) { to[id] = kept.Count; kept.Add(_surfaceRecipes[id]); types.Add(TypeOf(id)); }
        var pictures = to.ToDictionary(p => p.Value, p => _openPicture.TilePictures.GetValueOrDefault(BookMap.OwnBase + p.Key));
        for (int y = 0; y < t.GetLength(0); y++)
            for (int x = 0; x < t.GetLength(1); x++)
                if (to.TryGetValue(t[y, x] - BookMap.OwnBase, out int n)) t[y, x] = BookMap.OwnBase + n;
        foreach (var (n, px) in pictures) if (px != null) _openPicture.TilePictures[BookMap.OwnBase + n] = px;
        _surfaceRecipes = kept;
        _surfaceTypes = types.ToArray();
        if (all && _brush.Cast<int>().Any(b => b >= BookMap.OwnBase)) _brush = new[,] { { _surfaceGround } };
        int TypeOf(int id) => id < _surfaceTypes.Length ? _surfaceTypes[id] : 0;
    }

    private void FinishSurface(Step step)
    {
        if (_surfaceRecipes == null || _surfaceFailed || _tool != PaintTool.Surface) return;
        _project.Tilesets ??= new();
        var set = SurfaceSet;
        if(set == null)
        {
            set = new BookTileset { Id=_surfaceSetId, Name="Surface blends - "+_open.Name };
            _project.Tilesets.Add(set);
            _project.Map(_open.Id).Tileset = set.Id;
        }
        set.Surfaces = _surfaceRecipes;
        set.Types = new int[_surfaceRecipes.Count];
        Array.Copy(_surfaceTypes,set.Types,Math.Min(_surfaceTypes.Length,set.Types.Length));
        step.Before[$"surfaces:{_open.Id}"] = _surfaceBefore;
        step.After[$"surfaces:{_open.Id}"] = SurfacesOf(_open.Id);
        _drawn.Remove((MapKind.Field,_open.Id));
        _thumbs.Remove((MapKind.Field,_open.Id));
        _surfaceRefreshed = true;
    }

    /// <summary>The undo's part <c>surfaces:ID</c>: a map's tileset of recipes, as it is. A stroke makes new lists and changes
    /// none: the steps share the recipes (as the whole book in text, hundreds of strokes took gigabytes).</summary>
    private sealed record SurfacesPart(int Id, string Name, List<SurfaceRecipe> Recipes, int[] Types);

    private SurfacesPart SurfacesOf(int map) =>
        _project.Tilesets?.FirstOrDefault(t => t.Id == _project.Map(map)?.Tileset) is { Surfaces: not null } s ? new(s.Id, s.Name, s.Surfaces, s.Types) : null;

    private void PutSurfaces(int map, SurfacesPart part)
    {
        if (_project.Map(map) is not { } m) return;
        m.Tileset = part?.Id ?? 0;
        if (part != null)
        {
            _project.Tilesets ??= new();
            var set = _project.Tilesets.FirstOrDefault(t => t.Id == part.Id);
            if (set == null) _project.Tilesets.Add(set = new BookTileset { Id = part.Id });
            set.Name = part.Name; set.Surfaces = part.Recipes; set.Types = part.Types;
        }
        DropLostSurfaces();
        _drawn.Remove((MapKind.Field, map));
        _thumbs.Remove((MapKind.Field, map));
    }

    /// <summary>A tileset of recipes belongs to one map: the copy of its map takes a copy of it.</summary>
    private void OwnSurfaces(BookMap copy)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == copy.Tileset) is not { Surfaces: not null } set) return;
        var own = new BookTileset { Id = _project.Tilesets.Max(t => t.Id) + 1, Name = "Surface blends - " + copy.Name, Surfaces = set.Surfaces.ToList(), Types = set.Types?.ToArray() };
        _project.Tilesets.Add(own);
        copy.Tileset = own.Id;
    }

    /// <summary>The tilesets of recipes no map has any more taken away (a map deleted, or given another tileset).</summary>
    private void DropLostSurfaces()
    {
        _project.Tilesets?.RemoveAll(t => t.Surfaces != null && !_project.Maps.Any(m => m.Tileset == t.Id));
        if (_project.Tilesets?.Count == 0) _project.Tilesets = null;
    }

    private void ClearSurfaceStroke()
    {
        _surfaceTypes=null;_surfaceBefore=null;_surfaceRecipes=null;_surfaceIds=null;_surfaceCells=null;_surfaceProtected=null;_surfacePixels=null;
        _regionOwners=null;_regionPalette=null;_surfaceFailed=false;
    }

    // The preview has already painted the map; now rebuild the palette from the
    // committed recipes, in the same way the map would look after reopening.
    private async Task RefreshSurface()
    {
        if(!_surfaceRefreshed)return;
        _surfaceRefreshed=false;
        _surfaceBusy=true;
        try { await Redraw(); }
        finally { _surfaceBusy=false; }
    }
}
