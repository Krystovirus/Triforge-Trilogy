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
        else throw new ToolException("Give place (its number, world_status lists them) or room (hexadecimal).");
        return "Deleted. " + W.RemoteState;
    }

    [Tool("room_pieces", "The pieces a room is built of (walls, floors, pots, stairs, furniture...) by name: family 1 stretches (sx, sy 0-3), 2 and 3 are single things. The templates and layouts too.", ReadOnly = true, Half = "world")]
    [Arg("find", "string?", "words: table, stairs, carpet...")]
    internal static Answer Pieces(Args a)
    {
        var l = new List<string>();
        for (int f = 1; f <= 3; f++) for (int i = 0; i < 0x100; i++)
            if (PieceNames.Of(f, i) is { } p && (a.Text("find") is not { } w || $"{p.Name} {p.Kind} {p.Words}".Contains(w, StringComparison.OrdinalIgnoreCase))) l.Add($"{f}-{i:X2} {p.Name} ({p.Kind})");
        return $"{l.Count} pieces\n{string.Join("\n", l)}\nTemplates: {string.Join(", ", kTemplates)}\nLayouts: {string.Join(", ", RoomTemplates.LayoutNames.Select((n, i) => $"{i} {n}"))}\nDoor types: {Choices.DoorTypes.Tell()}\n{kDoors}\nsettings: background {Names<RoomBackground>()}; collision {Names<RoomCollision>()}; effect {Names<RoomEffect>()}; tag1, tag2 {Names<RoomTag>()}\nIn pots: {Choices.Pots.Tell()}";
    }
    private static string Names<T>() where T : struct, Enum => string.Join("/", Enum.GetNames<T>());

    // (RoomLook.DoorPlaces: the game's twelve places a side)
    private static readonly string kDoors = "Door positions (x, y: its top left, in the room's 8-pixel tiles; a door is 4 wide, 3 deep):\n" + string.Join("\n", Enumerable.Range(0, 4).Select(side =>
    {
        string At(int first) => string.Join(", ", Enumerable.Range(first, 3).Select(i => RoomLook.DoorPlaces[side][i] / 2 is var t ? $"{first + i - first} at {t % 64},{t / 64}" : ""));
        bool near = side is 0 or 2;
        return $"  {(Facing)side}: the outer wall {At(near ? 0 : 6)}, set deeper {At(near ? 3 : 9)}; the wall across the middle, in layouts that have one, {At(near ? 6 : 0)}, {At(near ? 9 : 3)}";
    })) + "\n  Or by name: \"first\", \"middle\", \"last\" of the outer wall (from the left, from the top).";

    [Tool("room_get", "All that is in a room, as JSON (as room_set takes it): layout, floors, pieces of its three layers, doors, creatures, pots, chests, its settings.", ReadOnly = true, World = true)]
    [Arg("room", "string", "hexadecimal")]
    internal static Answer RoomGet(Args a)
    {
        int r = Room(a["room"]);
        if (!W.RemoteHasRoom(r)) throw new ToolException($"no room {r:X}: world_status lists those made here, game_list (maps) the game's");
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
            ["blocks"] = new JsonArray(s.Blocks.Select(b => Spot(b)).ToArray()), ["torches"] = new JsonArray(s.Torches.Select(b => Spot(b, true)).ToArray()),
            ["sprites"] = new JsonArray(W.RemoteRoomEvents.Sprites(r).Select(p => (JsonNode)new JsonObject { ["type"] = $"{p.Type:X2}", ["x"] = p.X, ["y"] = p.Y, ["b0"] = p.B0, ["b1"] = p.B1, ["variant"] = p.Variant }).ToArray()),
            ["pots"] = new JsonArray(W.RemoteRoomEvents.Secrets(r).Select(p => (JsonNode)new JsonObject { ["x8"] = p.X8, ["y8"] = p.Y8, ["what"] = p.Data }).ToArray()),
            ["chests"] = new JsonArray(W.RemoteRoomEvents.ChestsOf(r).Select(p => (JsonNode)new JsonObject { ["big"] = p.Big, ["item"] = p.Item }).ToArray()),
            ["header"] = Convert.ToHexString(W.RemoteProperties.Header(r)), ["settings"] = Settings_(r, W.RemoteProperties.Header(r)),
        };
        return o.ToJsonString(Project.Indented);
    }

    // a pushable block's or a torch's place, as the game's tables have it: the tile, 0x4000 the upper layer, 0x8000 lit from the start
    private static JsonNode Spot(ushort v, bool torch = false)
    {
        int t = (v & 0x1fff) / 2;
        var o = new JsonObject { ["x"] = t % 64, ["y"] = t / 64 };
        if ((v & 0x4000) != 0) o["upper"] = true;
        if (torch) o["lit"] = (v & 0x8000) != 0;
        return o;
    }

    private static ushort Spot(JsonNode v, string what)
    {
        if (v?.GetValueKind() == JsonValueKind.Number) return (ushort)(int)v;
        if (v is not JsonObject o || o["x"] == null || o["y"] == null) throw new ToolException($"{what}: {{\"x\": n, \"y\": n{(what == "torches" ? ", \"lit\": true" : "")}, \"upper\": true for the upper layer}} each, in 8-pixel tiles");
        int x = (int)o["x"], y = (int)o["y"];
        if (x is < 0 or > 62 || y is < 0 or > 62) throw new ToolException($"{what}: {x},{y} is outside the room (8-pixel tiles, 0 to 62: it is two wide and high)");
        return (ushort)((y * 64 + x) * 2 | ((bool?)o["upper"] ?? false ? 0x4000 : 0) | (what == "torches" && ((bool?)o["lit"] ?? false) ? 0x8000 : 0));
    }

    // the 14 bytes of a room's header by name; its ways (the hole's, the stairs' rooms): the low byte, of the room's own bank if the place does not say another
    private static readonly string[] kPlanes = { "hole", "stairs1", "stairs2", "stairs3", "stairs4" };
    private static JsonObject Settings_(int room, byte[] h)
    {
        var high = W.RemotePlaces.Room(room)?.TravelHigh;
        string To(int i) => $"{(high != null && high.Length > i && high[i] >= 0 ? high[i] << 8 : room & ~0xff) | h[9 + i]:X}";
        return new JsonObject
        {
            ["background"] = $"{(RoomBackground)(h[0] >> 5)}", ["collision"] = $"{(RoomCollision)(h[0] >> 2 & 7)}", ["dark"] = (h[0] & 1) != 0, ["colours"] = h[1], ["graphics"] = h[2], ["spriteGraphics"] = h[3],
            ["effect"] = $"{(RoomEffect)h[4]}", ["tag1"] = $"{(RoomTag)h[5]}", ["tag2"] = $"{(RoomTag)h[6]}",
            ["layers"] = new JsonObject(kPlanes.Select((k, i) => KeyValuePair.Create(k, (JsonNode)((i < 4 ? h[7] >> i * 2 : h[8]) & 3)))), ["leads"] = new JsonObject(kPlanes.Select((k, i) => KeyValuePair.Create(k, (JsonNode)To(i)))),
        };
    }

    private static byte[] Settings_(int room, byte[] h, JsonObject to)
    {
        foreach (var (k, v) in to)
        {
            byte One<T>() where T : struct, Enum => v?.GetValueKind() == JsonValueKind.Number && (int)v is >= 0 and < 256 and var n ? (byte)n
                : v?.GetValueKind() == JsonValueKind.String && Enum.TryParse<T>((string)v, true, out var e) && Enum.IsDefined(e) ? Convert.ToByte(e) : throw new ToolException($"{k}: there is no {v?.ToJsonString() ?? "null"}{Choices.Meant($"{v}", Enum.GetNames<T>())} There are: {Names<T>()}");
            byte Byte() => v?.GetValueKind() == JsonValueKind.Number && (int)v is >= 0 and < 256 and var n ? (byte)n : throw new ToolException($"{k}: 0 to 255");
            switch (k.ToLowerInvariant())
            {
                case "background": h[0] = (byte)(h[0] & 0x1f | (One<RoomBackground>() & 7) << 5); break;
                case "collision": h[0] = (byte)(h[0] & ~0x1c | (One<RoomCollision>() & 7) << 2); break;
                case "dark": h[0] = (byte)(h[0] & ~1 | (v?.GetValueKind() is JsonValueKind.True or JsonValueKind.False ? (bool)v ? 1 : 0 : throw new ToolException("dark: true or false"))); break;
                case "colours" or "colors": h[1] = Byte(); break;
                case "graphics": h[2] = Byte(); break;
                case "spritegraphics": h[3] = Byte(); break;
                case "effect": h[4] = One<RoomEffect>(); break;
                case "tag1": h[5] = One<RoomTag>(); break;
                case "tag2": h[6] = One<RoomTag>(); break;
                case "layers" when v is JsonObject planes:
                    foreach (var (name, p) in planes)
                    {
                        int i = Array.FindIndex(kPlanes, x => x.Equals(name, StringComparison.OrdinalIgnoreCase)), at = i == 4 ? 8 : 7, by = i == 4 ? 0 : i * 2;
                        if (i < 0 || p?.GetValueKind() != JsonValueKind.Number || (int)p is < 0 or > 3) throw new ToolException($"layers: {string.Join(", ", kPlanes)}, each 0 to 3");
                        h[at] = (byte)(h[at] & ~(3 << by) | (int)p << by);
                    }
                    break;
                case "leads" when v is JsonObject ways:
                    foreach (var (name, p) in ways)
                    {
                        int i = Array.FindIndex(kPlanes, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
                        if (i < 0) throw new ToolException($"leads: {string.Join(", ", kPlanes)}");
                        int want = Room(p), now = Convert.ToInt32((string)Settings_(room, h)["leads"][kPlanes[i]], 16);
                        if (want == now) continue;
                        if (!W.RemoteHasRoom(want)) throw new ToolException($"leads, {name}: there is no room {want:X}");
                        if (W.RemotePlaces.Room(room) != null || want >> 8 != room >> 8) throw new ToolException($"leads, {name}: to room {want:X}: place_set, \"way\": {{\"room\": \"{room:X}\", \"by\": {i}, \"to\": \"{want:X}\"}}");
                        h[9 + i] = (byte)want;
                    }
                    break;
                default: throw new ToolException($"settings have no \"{k}\" like that: {string.Join(", ", Settings_(room, h).Select(x => x.Key))} (room_get shows them)");
            }
        }
        return h;
    }

    private static RoomDoor Door(JsonNode d)
    {
        if (d is not JsonObject || d["side"]?.GetValueKind() != JsonValueKind.String || !Enum.TryParse<Facing>((string)d["side"], true, out var side)) throw new ToolException("doors: {\"side\": \"Up\", \"Down\", \"Left\" or \"Right\", \"position\": n, \"type\": n} each");
        bool near = side is Facing.Up or Facing.Left;
        int place = d["position"]?.GetValueKind() == JsonValueKind.String && Array.IndexOf(new[] { "first", "middle", "last" }, ((string)d["position"]).ToLowerInvariant()) is >= 0 and var i ? (near ? 0 : 6) + i
            : d["position"]?.GetValueKind() == JsonValueKind.Number && (int)d["position"] is >= 0 and < 12 and var n ? n : throw new ToolException("a door's position: 0 to 11, or \"first\", \"middle\", \"last\" of its outer wall.\n" + kDoors);
        int type = d["type"]?.GetValueKind() == JsonValueKind.Number ? (int)d["type"] : d["type"]?.GetValueKind() == JsonValueKind.String ? Choices.DoorTypes.Find((string)d["type"]) ?? throw new ToolException($"there is no door type {d["type"]}: {Choices.DoorTypes.Tell()}") : d["type"] == null ? 0 : throw new ToolException("a door's type: " + Choices.DoorTypes.Tell());
        return new RoomDoor(side, place, (RoomDoorType)type);
    }

    private static int Tile(JsonNode p, string key) => Choices.Number((p as JsonObject)?[key]) is >= 0 and < 64 and var n ? (int)n : throw new ToolException("pots: {\"x8\": n, \"y8\": n, \"what\": code or name} each, in 8-pixel tiles (0 to 63)");

    private static int Item(JsonNode v, Choices.Names all, string what) => v?.GetValueKind() == JsonValueKind.Number ? (int)v : v?.GetValueKind() == JsonValueKind.String && (all.Find((string)v) ?? Choices.Number((string)v)) is { } n ? n : throw new ToolException($"{what}: there is no {v?.ToJsonString() ?? "null"}{Choices.Meant($"{v}", all.All.Select(x => x.Name))} There are: {all.Tell()}");

    private static int X(RoomObject o) => RoomObjectBytes.Family(o) == 2 ? (o.B0 & 3) << 4 | o.B1 >> 4 : o.B0 >> 2;
    private static int Y(RoomObject o) => RoomObjectBytes.Family(o) == 2 ? (o.B1 & 15) << 2 | o.B2 >> 6 : o.B1 >> 2;

    [Tool("room_set", "Changes what is in a room (what is not given stays). The room's tiles are 8 pixels here, 0 to 63 each way; creatures' tiles 16 pixels, 0 to 31. world_picture shows it.", World = true)]
    [Arg("room", "string", "hexadecimal")]
    [Arg("floors", "array?", "[lower, upper]: the two floor patterns, 0-15")]
    [Arg("layout", "integer?", "0-7 (room_pieces lists them)")]
    [Arg("layers", "array?", "the three layers' pieces, each a list of {\"piece\": \"1-33\", \"x\": n, \"y\": n, \"sx\": 0-3, \"sy\": 0-3}; null leaves that layer")]
    [Arg("add", "array?", "pieces added to a layer: [{\"layer\": 0-2, \"piece\": ..}]")]
    [Arg("doors", "array?", "[{\"layer\": 0-2, \"side\": \"Up\"/\"Down\"/\"Left\"/\"Right\", \"position\": 0-11 or \"middle\" of the outer wall, \"type\": n or name}]: room_pieces explains them")]
    [Arg("sprites", "array?", "[{\"type\": \"6A\", \"x\": n, \"y\": n, \"variant\": own look}]")]
    [Arg("pots", "array?", "[{\"x8\": n, \"y8\": n, \"what\": code or name}]: what a pot hides")]
    [Arg("chests", "array?", "[{\"big\": false, \"item\": n or name}], in the order of the room's chests")]
    [Arg("blocks", "array?", "pushable blocks: [{\"x\": n, \"y\": n}]")]
    [Arg("torches", "array?", "[{\"x\": n, \"y\": n, \"lit\": true}]: lit from the start; \"upper\": true: the upper layer")]
    [Arg("settings", "object?", "by name, as room_get shows them: {\"dark\": true, \"tag1\": \"ClearRoomToOpen\", \"effect\": .., \"collision\": ..}")]
    [Arg("header", "string?", "the same as its 14 bytes, hexadecimal")]
    internal static Answer RoomSet(Args a)
    {
        int r = Room(a["room"]);
        if (!W.RemoteHasRoom(r)) throw new ToolException($"no room {r:X}: world_status lists those made here, game_list (maps) the game's");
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
            foreach (var d in doors) s.Doors[(int?)d["layer"] ?? 0].Add(Door(d));
            shape = true;
        }
        if (a.List("blocks") is { } blocks) { s.Blocks.Clear(); s.Blocks.AddRange(blocks.Select(b => Spot(b, "blocks"))); shape = true; }
        if (a.List("torches") is { } torches) { s.Torches.Clear(); s.Torches.AddRange(torches.Select(b => Spot(b, "torches"))); shape = true; }
        var sprites = a.List("sprites")?.Select(p => new RmSprite((byte)((int?)p["b0"] ?? 0), (byte)((int?)p["b1"] ?? 0), (byte)ProjectTools.Hex((string)p["type"])) { Variant = (int?)p["variant"] ?? 0 }.At((int)p["x"], (int)p["y"])).ToList();
        var pots = a.List("pots")?.Select(p => new RmSecret((ushort)((Tile(p, "y8") * 64 + Tile(p, "x8")) * 2), (byte)Item(p["what"], Choices.Pots, "a pot's \"what\""))).ToList();
        var chests = a.List("chests")?.Select(p => new RmChest(r, (bool?)p["big"] ?? false, Item(p["item"], Choices.Receipts, "a chest's \"item\""))).ToList();
        byte[] header = a.Has("header") ? Convert.FromHexString(a.Text("header")) : null;
        if (header != null && header.Length != W.RemoteProperties.Header(r).Length) throw new ToolException($"header: {W.RemoteProperties.Header(r).Length} bytes");
        if (a.Object("settings") is { } settings) header = Settings_(r, header ?? W.RemoteProperties.Header(r), settings);
        WorldHost.Run(() => W.RemoteRoom(r, shape ? s : null, header, sprites, pots, chests));
        string off = a.Has("doors") ? string.Concat(s.Doors.SelectMany(l => l).Select(d => Checks.Door(s, d)).Where(x => x != null).Distinct().Select(x => "\nNote: " + x)) : "";
        return $"Room {r:X} changed. {W.RemoteState}{off}";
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
