using Avalonia;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The hands of another program (tools/GdeMcp runs this window without showing it): the project read and changed by its parts. Every
/// change is one step of the journal, as a person's: Ctrl+Z, the maps' dots, the check of the game's tables and the save are the same.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Where a window run by a program keeps the editor's own settings and recovery copies: never the player's folder.</summary>
    internal static void RemoteHome(string folder) => s_playerFiles = folder;

    internal string RemoteState { get => _state.Text ?? ""; set => _state.Text = value; }
    /// <summary>Something is still going on (a map drawn, a change, a test being made).</summary>
    internal bool RemoteBusy => _gate.CurrentCount == 0 || _roomDrawing > 0 || _testMaking || _state.Text == "Drawing the map...";
    internal bool RemoteUnsaved => Unsaved;
    internal string RemoteFolder => DataFolder;
    internal string RemoteDataPath => _data.DataPath;

    internal EventBook RemoteBook => _book;
    internal RoomBook RemotePlaces => _places;
    internal DecorBook RemoteMarks => _decor;
    internal RoomEvents RemoteRoomEvents => _rm;
    internal RoomObjects RemoteRooms => _ro;
    internal MapProperties RemoteProperties => _props;
    internal OverworldPlaces RemoteAreas => _ow;
    internal EventTables RemoteTables => _tables;
    internal GameTexts RemoteTexts => _texts;
    internal OverworldTiles RemoteTileKinds => _tiles;
    internal bool RemoteHasRoom(int room) => _ro.Has(room);

    internal async Task<GameSprites> RemoteDatabase() => _sprites ??= await GameSprites.Load(_data.DataPath);

    /// <summary>The size of a work key's map in tiles (an area's number, a project map's FieldBase + id).</summary>
    internal int[,] RemoteTiles(int key, bool upper)
    {
        var t = upper ? UpperOf(key) : _work.TryGetValue(key, out var w) ? w : LoadTiles(key);
        return (int[,])t.Clone();
    }

    /// <summary>A change made by a program: one step to undo. What goes wrong puts everything back and is thrown.</summary>
    internal async Task RemoteChange(string label, IEnumerable<string> parts, Func<Task> change, IEnumerable<(MapKind, int)> maps = null, bool draw = true)
    {
        await _gate.WaitAsync();
        try
        {
            long at = Position;
            var s = Begin(label, parts, MapNode.None, session: false);
            if (maps != null) s.Maps.UnionWith(maps);
            try { await change(); }
            catch { await Revert(s); throw; }
            End(s);
            if (s.Before.Count > 0 && Position == at) throw new InvalidOperationException(_state.Text);   // (a table of the game is full: taken back)
            foreach (var m in s.Maps) { _drawn.Remove(m); _thumbs.Remove(m); }
        }
        finally { _gate.Release(); }
        if (draw) await RemoteShow();
    }

    /// <summary>The map open drawn again, its events and panels too.</summary>
    internal async Task RemoteShow(bool all = false)
    {
        if (all) { _drawn.Clear(); _thumbs.Clear(); }
        if (_open != null) await Redraw();
    }

    // ---------------------------------------------------------------- the project's books, as the files hold them

    internal string RemoteJson(string part) => (string)Capture(part);   // world, book, rooms, decor

    /// <summary>A book put in whole (world, book, rooms, decor): the maps whose tiles it changes are changed in the work too.</summary>
    internal Task RemotePutJson(string label, string part, string json)
    {
        if (part != "world") return RemoteChange(label, new[] { part }, () => Put(part, json));
        var next = WorldBook.FromJson(json);
        SyncWorldTiles();
        var other = new List<int>();
        foreach (var m in next.Maps)
        {
            if (m.Width is < WorldBook.MinWidth or > WorldBook.MaxSize || m.Height is < WorldBook.MinHeight or > WorldBook.MaxSize)
                throw new InvalidDataException($"map {m.Id}: {m.Width} x {m.Height} tiles; a map is {WorldBook.MinWidth} x {WorldBook.MinHeight} to {WorldBook.MaxSize} x {WorldBook.MaxSize}");
            if (_project.Map(m.Id) is { } old && old.Width == m.Width && old.Height == m.Height
                && (old.Tiles != m.Tiles || old.Own != m.Own || old.Looks != m.Looks || old.Upper != m.Upper)) other.Add(FieldKey(m.Id));
        }
        return RemoteChange(label, other.SelectMany(k => new[] { $"tiles:{k}", $"upper:{k}" }).Prepend("world"), () =>
        {
            LoadWorldJson(json);
            foreach (int k in other) { _work.Remove(k); _upper.Remove(k); }
            FillWorldTiles();
            return Task.CompletedTask;
        }, next.Maps.Select(m => (MapKind.Field, m.Id)));
    }

    /// <summary>Changes of the world's book made in place (a tileset, the start, a map's region...).</summary>
    internal Task RemoteWorld(string label, Action<WorldBook> change, bool draw = true) => RemoteChange(label, new[] { "world" }, () =>
    {
        change(_project);
        DropStaleUppers();
        TilesetsChanged();
        FieldsInTree();
        return Task.CompletedTask;
    }, draw: draw);

    internal Task RemoteEvents(string label, Action<EventBook> change) => RemoteChange(label, new[] { "book" }, () => { change(_book); return Task.CompletedTask; });

    /// <summary>A map's tiles (either layer; null: left as they are) and the marks on its cells (water, depth: null as well), one step.</summary>
    internal Task RemotePaint(string label, int key, int[,] lower, int[,] upper, Action<DecorBook> marks = null)
    {
        var parts = new List<string>();
        if (lower != null) parts.Add($"tiles:{key}");
        if (upper != null) parts.Add($"upper:{key}");
        if (marks != null) parts.Add("decor");
        return RemoteChange(label, parts, async () =>
        {
            if (lower != null) await Put($"tiles:{key}", lower);
            if (upper != null) await Put($"upper:{key}", upper);
            if (marks != null) { var d = DecorBook.FromJson(_decor.ToJson()); marks(d); _decor = d; BuildPalette(); }
        }, new[] { DrawnKey(key) });
    }

    /// <summary>A map as the game shows it: its lower layer, then its upper one.</summary>
    internal async Task<Picture> RemotePicture(MapKind kind, int id)
    {
        if (kind != MapKind.Room) return await LayeredMapPicture(id, kind == MapKind.Field);
        return (await GameEngine.Room(id, _props.Header(id), _ro.Has(id) ? _ro.Get(id) : null)).Picture;
    }

    // ---------------------------------------------------------------- places and rooms

    /// <summary>A room at a place's floor, beside the others; -1: that cell is taken or the place has no such floor.</summary>
    internal int RemoteMakeRoom(int place, int floor, int x, int y, RoomTemplates.Template template, int copyOf, bool doors)
    {
        if (_places.Place(place) is not { } p) return -1;
        ShowFloor(KeyOf(p), floor);
        return MakeRoom(x, y, template, copyOf, doors);
    }

    /// <summary>A room's pieces, doors, header, sprites, pots, chests (each null: left as it is), one step.</summary>
    internal Task RemoteRoom(int room, RoomShape shape, byte[] header, List<RmSprite> sprites, List<RmSecret> pots, List<RmChest> chests) =>
        RemoteChange($"Change {MapCatalog.Title(room)}", new[] { $"ro:{room}", $"rm:{room}", "props", "tables" }, () =>
        {
            if (shape != null && !_ro.Set(room, shape)) throw new InvalidOperationException("The game's table of blocks or torches is full.");
            if (header != null) _props.SetHeader(room, header);
            if (sprites != null) _rm.SetSprites(room, sprites);
            if (pots != null) _rm.SetSecrets(room, pots);
            if (chests != null) _rm.SetChests(room, chests);
            return Task.CompletedTask;
        }, new[] { (MapKind.Room, room) });

    /// <summary>A stairs' or a hole's way of a room (Ways: 0 the hole, 1-4 the stairs).</summary>
    internal Task RemoteWay(int room, int way, int to) => SetWay(room, way, to);

    // ---------------------------------------------------------------- the database

    /// <summary>The database as the game data's file holds it (GameDatabase's JSON).</summary>
    internal async Task<string> RemoteDatabaseJson() => (await RemoteDatabase()).Database().ToJson();

    /// <summary>The database changed (one step). <paramref name="change"/> gets the open one's model.</summary>
    internal async Task RemoteDatabaseChange(string label, Func<GameSprites, Task> change)
    {
        var g = await RemoteDatabase();
        await RemoteChange(label, new[] { "db" }, () => change(g));
        await RemoteShow(all: true);
    }

    // ---------------------------------------------------------------- the test

    /// <summary>The game data with every change (the unsaved too) and a new profile written under a folder; the game's arguments.
    /// At the project's start, or on a tile of a map (it is opened).</summary>
    internal async Task<List<string>> RemoteTest(string root, MapNode at, PixelPoint? tile)
    {
        if (at == null) { if (StartProblem() is { } why) throw new InvalidOperationException(why); }
        else await Open(at);
        (_testFromStart, _testAt, _testRoom) = (at == null, tile, null);
        if (at != null) { var (room, _, x, y) = TestTarget(); if (WallAt(room, x, y) is { } wall) throw new InvalidOperationException(wall); }
        PrepareTest(root);
        return TestArguments.ToList();
    }
}

public sealed partial class MainWindow
{
    /// <summary>A tileset made (id 0) or changed: its picture (null: the one it has), its name. Tiles keep their number and type. Its id.</summary>
    internal async Task<int> RemoteTileset(int id, string png, string name)
    {
        await RemoteWorld(id == 0 ? $"New tileset {name}" : "Change a tileset", w =>
        {
            if (id == 0) { id = NewTileset(png, string.IsNullOrWhiteSpace(name) ? "Tiles" : name.Trim()); if (id < 0) throw new InvalidDataException("Not a picture of 16 x 16 tiles."); return; }
            var ts = w.Tilesets.First(t => t.Id == id);
            if (!string.IsNullOrWhiteSpace(name)) ts.Name = name.Trim();
            if (png == null) return;
            int count = CutTiles(png).Count;
            if (count == 0) throw new InvalidDataException("Not a picture of 16 x 16 tiles.");
            int most = w.Maps.Where(m => m.Tileset == id).SelectMany(m => FieldTilesNow(m.Id).Cast<int>().Concat(UpperOf(FieldKey(m.Id)).Cast<int>()))
                .Where(t => t >= BookMap.OwnBase && t < BookMap.KeptBase).Select(t => t - BookMap.OwnBase).DefaultIfEmpty(-1).Max();
            if (most >= count) throw new InvalidDataException($"The new picture has {count} tiles: tile {most} is used on a map.");
            (ts.Surfaces, ts.Picture) = (null, BookTileset.PictureOf(id));
            var types = ts.Types ?? Array.Empty<int>();
            Array.Resize(ref types, count);
            ts.Types = types;
            _tilesetSources[id] = png;
        });
        return id;
    }
}

public sealed partial class MainWindow
{
    /// <summary>The open map, or its events, written to a file (Share, without its window).</summary>
    internal Task RemoteExport(string path, bool events)
    {
        if (!events)
        {
            var m = ShareOpen() ?? throw new InvalidOperationException("No map is open.");
            File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(m, m.Marks != null ? kShareLong : kShareJson));
            return Task.CompletedTask;
        }
        var l = _book.Events.Where(e => e.Map == OpenMapKey).ToList();
        if (l.Count == 0) throw new InvalidOperationException("This map has no events.");
        File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(new SharedMap { Kind = "events", Name = OpenName, Events = l.Select(ScriptEvent).ToList() }, kShareJson));
        return Task.CompletedTask;
    }
}
