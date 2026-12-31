using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using PlaceKind = Triforge.Modding.PlaceKind;

namespace GdeMcp;

/// <summary>Dungeons, houses and caves with their rooms; what is in a room; what stands on the game's own areas.</summary>
internal static class RoomTools
{
    private static Triforge.Editor.Views.MainWindow W => WorldHost.W;
    private static readonly string[] kTemplates = Enum.GetNames<RoomTemplates.Template>();

    private static int Room(JsonNode v) => v.GetValueKind() == JsonValueKind.Number ? (int)v : ProjectTools.Hex(((string)v).Replace("room:", ""), 0xffff);

    [Tool("place_set", "Dungeons, houses and caves of the project's own: makes one with its first room, names it, adds floors and rooms, joins rooms by stairs and holes, says which is the boss's.", World = true)]
    [Arg("place", "integer?", "the place to change; none: a new one")]
    [Arg("name", "string?", "its name")]
    [Arg("kind", "string?", "for a new one", OneOf = new[] { "Dungeon", "House", "Cave" })]
    [Arg("look", "string?", "for a new one: the game room whose walls and colours it has, hexadecimal (a wrong or no value takes the first the editor offers and lists the others)")]
    [Arg("folder", "integer?", "a folder of the map tree")]
    [Arg("floor", "string?", "adds a floor", OneOf = new[] { "above", "below" })]
    [Arg("room", "object?", "adds a room: {\"floor\": 0, \"x\": 0-15, \"y\": 0-15 (its place on the floor plan: beside another room), \"template\": \"Empty\", \"copyOf\": ROOM, \"doors\": true (doors to the rooms beside it)}")]
    [Arg("rename", "object?", "{ROOM: \"name\"}")]
    [Arg("bossRoom", "string?", "the boss's room")]
    [Arg("way", "object?", "{\"room\": ROOM, \"by\": 0 (its holes) or 1-4 (its stairs), \"to\": ROOM or null}")]
    internal static Answer PlaceSet(Args a)
    {
        var said = new List<string>();
        int id = a.Int("place");
        if (id != 0 && W.RemotePlaces.Place(id) == null) throw new ToolException($"no place {id}: {string.Join(", ", W.RemotePlaces.Places.Select(p => $"{p.Id} {p.Name}"))}");
        if (id == 0)
        {
            if (!a.Has("name")) throw new ToolException("A new place needs a name and a kind.");
            var kind = Enum.Parse<PlaceKind>(a.Text("kind", "House"));
            var looks = W.TestLooks((int)kind);
            int look = a.Has("look") ? ProjectTools.Hex(a.Text("look"), 0xffff) : -1;
            if (look < 0 || !W.RemoteHasRoom(look)) look = looks[0].Room;
            int template = a.Object("room") is { } r0 && (string)r0["template"] is { } t0 ? Template(t0) : 0;
            int room = WorldHost.Run(() => Task.FromResult(W.TestMakePlace(a.Text("name"), (int)kind, look, template, a.Int("folder"))));
            if (room < 0) throw new ToolException(W.RemoteState);
            id = W.RemotePlaces.Room(room).Place;
            return $"place {id} \"{a.Text("name")}\" made, its first room {room:X} (look of {look:X}). Looks: {string.Join(", ", looks.Select(l => $"{l.Room:X} {l.Name}"))}";
        }
        if (a.Has("name")) { WorldHost.Run(() => { W.TestRenamePlace(id, a.Text("name")); return Task.CompletedTask; }); said.Add("named"); }
        if (a.Has("floor")) said.Add($"floor {WorldHost.Run(() => Task.FromResult(W.TestAddFloor(id, a.Text("floor") == "above")))} added");
        if (a.Object("room") is { } r)
        {
            int made = WorldHost.Run(() => Task.FromResult(W.RemoteMakeRoom(id, (int?)r["floor"] ?? 0, (int?)r["x"] ?? 0, (int?)r["y"] ?? 0, (RoomTemplates.Template)Template((string)r["template"] ?? kTemplates[0]), r["copyOf"] is { } c ? Room(c) : -1, (bool?)r["doors"] ?? true)));
            if (made < 0) throw new ToolException("No room was made: " + W.RemoteState);
            said.Add($"room {made:X} made");
        }
        foreach (var (k, v) in a.Object("rename") ?? new()) WorldHost.Run(() => { W.TestRenameRoom(Room(JsonValue.Create(k)), (string)v); return Task.CompletedTask; });
        if (a.Has("bossRoom")) { WorldHost.Run(() => { W.TestSetBoss(id, Room(a["bossRoom"])); return Task.CompletedTask; }); said.Add("boss's room set"); }
        if (a.Object("way") is { } way) { WorldHost.Run(() => W.RemoteWay(Room(way["room"]), (int)way["by"], way["to"] is { } to ? Room(to) : -1)); said.Add(W.RemoteState); }
        return $"place {id}: {string.Join(", ", said.DefaultIfEmpty("done"))}";
    }

    private static int Template(string s) => Array.FindIndex(kTemplates, k => k.Equals(s, StringComparison.OrdinalIgnoreCase)) is >= 0 and var i ? i : throw new ToolException("template: " + string.Join(", ", kTemplates));

    [Tool("place_delete", "Deletes a place with its rooms, or one room of it.", World = true)]
    [Arg("place", "integer?", "the place")]
    [Arg("room", "string?", "or one room, hexadecimal")]
    internal static Answer PlaceDelete(Args a)
    {
        if (a.Has("room")) WorldHost.Run(() => { W.TestDeleteRoom(Room(a["room"])); return Task.CompletedTask; });
        else if (a.Has("place")) WorldHost.Run(() => { W.TestDeletePlace(a.Int("place")); return Task.CompletedTask; });
        else throw new ToolException("place or room");
        return "Deleted. " + W.RemoteState;
    }

    [Tool("room_pieces", "The pieces a room is built of (walls, floors, pots, stairs, furniture...) by name: family 1 stretches (sx, sy 0-3), 2 and 3 are single things. The templates and layouts too.", ReadOnly = true)]
    [Arg("find", "string?", "words: table, stairs, carpet...")]
    internal static Answer Pieces(Args a)
    {
        var l = new List<string>();
        for (int f = 1; f <= 3; f++) for (int i = 0; i < 0x100; i++)
            if (PieceNames.Of(f, i) is { } p && (a.Text("find") is not { } w || $"{p.Name} {p.Kind} {p.Words}".Contains(w, StringComparison.OrdinalIgnoreCase))) l.Add($"{f}-{i:X2} {p.Name} ({p.Kind})");
        return $"{l.Count} pieces\n{string.Join("\n", l)}\nTemplates: {string.Join(", ", kTemplates)}\nLayouts: {string.Join(", ", RoomTemplates.LayoutNames.Select((n, i) => $"{i} {n}"))}\nDoors: {string.Join(", ", Enum.GetValues<RoomDoorType>().Select(d => $"{(int)d} {d}"))}";
    }

    [Tool("room_get", "All that is in a room, as JSON (as room_set takes it): layout, floors, pieces of its three layers, doors, creatures, pots, chests, its settings.", ReadOnly = true, World = true)]
    [Arg("room", "string", "hexadecimal")]
    internal static Answer RoomGet(Args a)
    {
        int r = Room(a["room"]);
        if (!W.RemoteHasRoom(r)) throw new ToolException($"no room {r:X}");
        var s = W.RemoteRooms.Get(r);
        var o = new JsonObject
        {
            ["floors"] = new JsonArray(s.FloorByte & 15, s.FloorByte >> 4), ["layout"] = s.LayoutByte >> 2 & 7, ["layoutByte"] = s.LayoutByte,
            ["layers"] = new JsonArray(s.Objects.Select(l => (JsonNode)new JsonArray(l.Select(p =>
            {
                int f = RoomObjectBytes.Family(p), i = RoomObjectBytes.Id(p);
                var j = new JsonObject { ["piece"] = $"{f}-{i:X2}", ["name"] = PieceNames.Of(f, i)?.Name, ["x"] = X(p), ["y"] = Y(p) };
                if (f == 1) { j["sx"] = RoomObjectBytes.SizeX(p); j["sy"] = RoomObjectBytes.SizeY(p); }
                if (p.Look != null) j["look"] = p.Look.ToString();
                return (JsonNode)j;
            }).ToArray())).ToArray()),
            ["doors"] = new JsonArray(s.Doors.SelectMany((l, i) => l.Select(d => (JsonNode)new JsonObject { ["layer"] = i, ["side"] = d.Side.ToString(), ["position"] = d.Position, ["type"] = (int)d.Type, ["name"] = d.DoorType.ToString() })).ToArray()),
            ["blocks"] = new JsonArray(s.Blocks.Select(b => (JsonNode)(int)b).ToArray()), ["torches"] = new JsonArray(s.Torches.Select(b => (JsonNode)(int)b).ToArray()),
            ["sprites"] = new JsonArray(W.RemoteRoomEvents.Sprites(r).Select(p => (JsonNode)new JsonObject { ["type"] = $"{p.Type:X2}", ["x"] = p.X, ["y"] = p.Y, ["b0"] = p.B0, ["b1"] = p.B1, ["variant"] = p.Variant }).ToArray()),
            ["pots"] = new JsonArray(W.RemoteRoomEvents.Secrets(r).Select(p => (JsonNode)new JsonObject { ["x8"] = p.X8, ["y8"] = p.Y8, ["what"] = p.Data }).ToArray()),
            ["chests"] = new JsonArray(W.RemoteRoomEvents.ChestsOf(r).Select(p => (JsonNode)new JsonObject { ["big"] = p.Big, ["item"] = p.Item }).ToArray()),
            ["header"] = Convert.ToHexString(W.RemoteProperties.Header(r)),
        };
        return o.ToJsonString(Project.Indented);
    }

    private static int X(RoomObject o) => RoomObjectBytes.Family(o) == 2 ? (o.B0 & 3) << 4 | o.B1 >> 4 : o.B0 >> 2;
    private static int Y(RoomObject o) => RoomObjectBytes.Family(o) == 2 ? (o.B1 & 15) << 2 | o.B2 >> 6 : o.B1 >> 2;

    [Tool("room_set", "Changes what is in a room (what is not given stays). The room's tiles are 8 pixels here, 0 to 63 each way; creatures' tiles 16 pixels, 0 to 31. world_picture shows it.", World = true)]
    [Arg("room", "string", "hexadecimal")]
    [Arg("floors", "array?", "[lower, upper]: the two floor patterns, 0-15")]
    [Arg("layout", "integer?", "0-7 (room_pieces lists them)")]
    [Arg("layers", "array?", "the three layers' pieces, each a list of {\"piece\": \"1-33\", \"x\": n, \"y\": n, \"sx\": 0-3, \"sy\": 0-3}; null leaves that layer")]
    [Arg("add", "array?", "pieces added to a layer: [{\"layer\": 0-2, \"piece\": ..}]")]
    [Arg("doors", "array?", "[{\"layer\": 0-2, \"side\": \"Up\"/\"Down\"/\"Left\"/\"Right\", \"position\": 0-11, \"type\": n}]")]
    [Arg("sprites", "array?", "[{\"type\": \"6A\", \"x\": n, \"y\": n, \"variant\": own look}]")]
    [Arg("pots", "array?", "[{\"x8\": n, \"y8\": n, \"what\": code}]: what a pot hides")]
    [Arg("chests", "array?", "[{\"big\": false, \"item\": n}], in the order of the room's chests")]
    [Arg("header", "string?", "the room's 14 settings, hexadecimal (light, colours, effects, tags, stairs)")]
    internal static Answer RoomSet(Args a)
    {
        int r = Room(a["room"]);
        if (!W.RemoteHasRoom(r)) throw new ToolException($"no room {r:X}");
        var s = W.RemoteRooms.Get(r).Clone();
        bool shape = false;
        RoomObject Piece(JsonNode p)
        {
            var k = ((string)p["piece"]).Split('-');
            var o = RoomObjectBytes.Make(int.Parse(k[0]), Convert.ToInt32(k[1], 16), (int)p["x"], (int)p["y"], (int?)p["sx"] ?? 0, (int?)p["sy"] ?? 0);
            return (string)p["look"] is { } l && TileLook.TryParse(l, out var look) ? o with { Look = look } : o;
        }
        if (a.List("floors") is { } f) { s.FloorByte = (byte)((int)f[0] & 15 | (int)f[1] << 4); shape = true; }
        if (a.Has("layout")) { s.LayoutByte = (byte)(s.LayoutByte & ~0x1c | (a.Int("layout") & 7) << 2); shape = true; }
        if (a.List("layers") is { } layers) for (int i = 0; i < 3 && i < layers.Count; i++) if (layers[i] is JsonArray l) { s.Objects[i].Clear(); s.Objects[i].AddRange(l.Select(Piece)); shape = true; }
        if (a.List("add") is { } add) foreach (var p in add) { s.Objects[(int?)p["layer"] ?? 0].Add(Piece(p)); shape = true; }
        if (a.List("doors") is { } doors)
        {
            foreach (var l in s.Doors) l.Clear();
            foreach (var d in doors) s.Doors[(int?)d["layer"] ?? 0].Add(new RoomDoor(Enum.Parse<Facing>((string)d["side"], true), (int)d["position"], (RoomDoorType)(int)d["type"]));
            shape = true;
        }
        var sprites = a.List("sprites")?.Select(p => new RmSprite((byte)((int?)p["b0"] ?? 0), (byte)((int?)p["b1"] ?? 0), (byte)ProjectTools.Hex((string)p["type"])) { Variant = (int?)p["variant"] ?? 0 }.At((int)p["x"], (int)p["y"])).ToList();
        var pots = a.List("pots")?.Select(p => new RmSecret((ushort)(((int)p["y8"] * 64 + (int)p["x8"]) * 2), (byte)(int)p["what"])).ToList();
        var chests = a.List("chests")?.Select(p => new RmChest(r, (bool?)p["big"] ?? false, (int)p["item"])).ToList();
        byte[] header = a.Has("header") ? Convert.FromHexString(a.Text("header")) : null;
        if (header != null && header.Length != W.RemoteProperties.Header(r).Length) throw new ToolException($"header: {W.RemoteProperties.Header(r).Length} bytes");
        WorldHost.Run(() => W.RemoteRoom(r, shape ? s : null, header, sprites, pots, chests));
        return $"Room {r:X} changed. {W.RemoteState}";
    }

    [Tool("area_get", "What stands on one of the game's own areas: creatures at the story's three steps, what is hidden under bushes, doors and holes, and its settings.", ReadOnly = true, World = true)]
    [Arg("area", "string", "hexadecimal")]
    internal static Answer AreaGet(Args a)
    {
        int n = ProjectTools.Hex(a.Text("area"));
        var (doors, holes) = W.RemoteAreas.AllDoors();
        JsonArray Doors(List<OverworldDoor> l) => new(l.Where(d => d.Area == n).Select(d => (JsonNode)new JsonObject { ["x"] = d.X, ["y"] = d.Y, ["entrance"] = d.Entrance }).ToArray());
        return new JsonObject
        {
            ["sprites"] = new JsonArray(Enumerable.Range(0, 3).Select(k => (JsonNode)new JsonArray(W.RemoteAreas.Sprites(n, k).Select(s => (JsonNode)new JsonObject { ["type"] = $"{s.Type:X2}", ["x"] = s.X, ["y"] = s.Y, ["variant"] = s.Variant }).ToArray())).ToArray()),
            ["secrets"] = new JsonArray(W.RemoteAreas.Secrets(n).Select(s => (JsonNode)new JsonObject { ["x"] = s.X, ["y"] = s.Y, ["what"] = s.What.ToString() }).ToArray()),
            ["doors"] = Doors(doors), ["holes"] = Doors(holes),
        }.ToJsonString(Project.Indented);
    }

    [Tool("area_set", "Changes what stands on one of the game's own areas (what is not given stays). Its tiles: tiles_paint with \"area:2C\".", World = true)]
    [Arg("area", "string", "hexadecimal")]
    [Arg("sprites", "array?", "three lists (the story's steps: the start, Zelda rescued, Agahnim beaten; null leaves one) of {\"type\": \"6A\", \"x\": n, \"y\": n, \"variant\": own look}")]
    [Arg("secrets", "array?", "[{\"x\": n, \"y\": n, \"what\": SecretKind}]: under its bushes and rocks")]
    [Arg("doors", "array?", "[{\"x\": n, \"y\": n, \"entrance\": n}]")]
    [Arg("holes", "array?", "the same, to fall into")]
    internal static Answer AreaSet(Args a)
    {
        int n = ProjectTools.Hex(a.Text("area"));
        WorldHost.Run(() => W.RemoteChange($"Change area {n:X2}", new[] { $"ow:{n}", "doors" }, () =>
        {
            if (a.List("sprites") is { } sp) for (int k = 0; k < 3 && k < sp.Count; k++) if (sp[k] is JsonArray l) W.RemoteAreas.SetSprites(n, k, l.Select(s => new OverworldSprite((int)s["x"], (int)s["y"], ProjectTools.Hex((string)s["type"])) { Variant = (int?)s["variant"] ?? 0 }));
            if (a.List("secrets") is { } se) W.RemoteAreas.SetSecrets(n, se.Select(s => new OverworldSecret((int)s["x"], (int)s["y"], Enum.TryParse<SecretKind>((string)s["what"], true, out var w) ? w : throw new ToolException("what: " + string.Join(", ", Enum.GetNames<SecretKind>())))));
            foreach (bool holes in new[] { false, true })
                if (a.List(holes ? "holes" : "doors") is { } d) W.RemoteAreas.SetDoors(holes, n, d.Select(x => new OverworldDoor(n, (int)x["x"], (int)x["y"], (int)x["entrance"])));
            return Task.CompletedTask;
        }, new[] { (MapKind.Area, n) }));
        return $"Area {n:X2} changed. {W.RemoteState}";
    }
}
