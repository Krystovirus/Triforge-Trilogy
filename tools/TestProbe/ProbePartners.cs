using System;
using System.Linq;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Probe;

/// <summary>
/// Several Links on one computer. PPARTNERS=N: N players once Link walks (or from frame PPARTNERSAT of play); PPARTNERKEYS="2:FROM-TO:BUTTONS;..." what
/// each other player holds, by frames counted from then on (JoypadButtons' bits: B1 Y2 Select4 Start8 Up16 Down32 Left64 Right128 A256 X512 L1024 R2048);
/// PPARTNERNEAR="2:DX:DY;...": put there from the first living enemy instead (again at each PPARTNERNEARAGAIN frames); PPARTNERITEM="2:N;...": the item on his Y
/// (the game's number: 1 bombs, 2 boomerang, 3 bow, 4 hammer, 5 and 6 rods); PPARTNERSEEN=N: the game goes on with that player (its camera, its HUD), PPARTNERZOOM=Z: its camera that near (0.5: twice as far),
/// PPARTNERON=switch or lock: player 2 on the room's floor switch, or before its first door with a small lock (with a key).
/// PPARTNERDO="FRAME:WHAT:...;...": done at that frame (Do says what can be).
/// PPARTNERWEAPON=1: a weapon, a roll and a companion of a mod's own, for each of them (Weapon); PPARTNERPERK=N: and three cards at frame N.
/// PPARTNERGONE="FROM-TO": the last player leaves the game between those frames.
/// PPARTNERHEARTS="2:N;..." eighths of a heart; PPARTNEREVERY=N: their places logged every N frames. PPARTNERPUT="2:DX:DY;..." (:FACING, 0 up 2 down 4 left 6 right): where each is put, from the first one; PPARTNERHURT=1: they may hurt each other.
/// </summary>
internal static class ProbePartners
{
    // PPARTNERWEAPON=1: a mod's weapon on B (two strokes, a third charged), a roll on L (each player's, asked by code) and a companion told what to do with R:
    // whose stroke, whose roll and which order, at each change.
    private static void Weapon(ModContext ctx)
    {
        var w = ctx.AddWeapon("blade", "Blade");
        w.Strokes.Add(WeaponStroke.Thrust(reach: 40));
        w.Strokes.Add(WeaponStroke.Slash(reach: 34, degrees: 220));
        w.Charged = WeaponStroke.Spin(reach: 36, turns: 2);
        w.Equip();
        w.Hit = (swing, foe) => ctx.Log($"weapon: player {Partners.Here + 1} hits {foe.Type} at {foe.X},{foe.Y}");
        var roll = ctx.AddMove("roll");
        roll.Started = m => m.Steer(3, always: true);
        roll.Moving = m => { if (m.Frame == 16) m.End(); };
        var friend = ctx.AddCompanion("friend", "Friend");
        Game.Companions.OrderButton = Buttons.R;
        int cards = int.TryParse(Game.Launch.Get("PPARTNERPERK"), out int c) ? c : -1;   // (three cards at that frame)
        PerkSet gifts = null;
        if (cards >= 0)
        {
            gifts = ctx.AddPerkSet("gifts", "Gifts");
            foreach (string id in new[] { "one", "two", "three" })
                gifts.Perks.Add(ctx.AddPerk(id, id));
        }
        int perks = 0;
        string said = "";
        CompanionOrder order = null;
        var held = new int[Partners.Most];
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            for (int i = 0; i < Partners.Count; i++)
            {
                int now = i == 0 ? (int)Game.Controls.Held : Partners.Held(i), pressed = now & ~held[i];
                held[i] = now;
                if ((pressed & (int)Buttons.L) == 0)
                    continue;
                int home = Partners.Turn(i);
                try { ctx.Log($"roll: asked by player {i + 1}: {roll.Start()}"); }
                finally { Partners.Turn(home); }
            }
        });
        Game.Events.Frame.Ended.Subscribe(f =>
        {
            if (!friend.IsWithLink && Game.World.IsPlaying)
                friend.Join();
            if (friend.Order != order)
                ctx.Log($"companion: f{f.Frame} order {(order = friend.Order)?.Id}");
            if (f.Frame == cards)
            {
                gifts.Start();
                gifts.Offer();
                ctx.Log($"perks: f{f.Frame} the cards");
            }
            if (gifts != null && gifts.Owned.Count != perks)
                ctx.Log($"perks: f{f.Frame} {perks = gifts.Owned.Count} taken");
            string now = "";
            int home = Partners.Here;
            try
            {
                for (int i = 0; i < Partners.Count; i++)
                {
                    Partners.Turn(i);
                    now += $" P{i + 1}:{(w.Swing is { } s ? s.Stroke == w.Charged ? "charged" : "stroke" + s.Index : "-")}{(w.Charge > 0 ? w.Charge >= 1 ? " full" : " charging" : "")}{(roll.IsRunning ? " rolls" : "")}";
                }
            }
            finally { Partners.Turn(home); }
            if (now != said)
                ctx.Log($"weapon: f{f.Frame}{said = now}");
        });
    }

    public static void Start(ModContext ctx)
    {
        int seen = 1;
        Game.Events.Frame.Ended.Subscribe(_ =>   // who plays, each time that changes (on every device of the network)
        {
            if (Game.Players.Links.Count == seen)
                return;
            seen = Game.Players.Links.Count;
            ctx.Log("players here: " + string.Join(", ", Game.Players.Links.Select(l => $"\"{l.Name}\"")));
        });
        if (Game.Launch.Get("PPARTNERWEAPON") == "1")
            Weapon(ctx);
        if (!int.TryParse(Game.Launch.Get("PPARTNERS"), out int players))
            return;
        var keys = (Game.Launch.Get("PPARTNERKEYS") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s =>
        {
            var p = s.Split(':');
            var f = p[1].Split('-');
            return (Player: int.Parse(p[0]) - 1, From: int.Parse(f[0]), To: int.Parse(f[1]), Buttons: int.Parse(p[2]));
        }).ToArray();
        var put = (Game.Launch.Get("PPARTNERPUT") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => Array.ConvertAll(s.Split(':'), int.Parse)).ToArray();
        int every = int.TryParse(Game.Launch.Get("PPARTNEREVERY"), out int n) ? n : 30, at = int.TryParse(Game.Launch.Get("PPARTNERSAT"), out int a) ? a : 0;
        int frame = -1, played = 0, again = int.TryParse(Game.Launch.Get("PPARTNERNEARAGAIN"), out int g) ? g : 0;
        int[][] Pairs(string given) => (given ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => Array.ConvertAll(s.Split(':'), int.Parse)).ToArray();
        var near = Pairs(Game.Launch.Get("PPARTNERNEAR"));
        void Near()
        {
            int foe = Enumerable.Range(0, 16).FirstOrDefault(k => Ram.sprite_state[k] == 9 && Ram.sprite_health[k] is > 0 and < 0x80, -1);
            foreach (var p in near)
                if (foe >= 0)
                {
                    int home = Partners.Turn(p[0] - 1);
                    Game.Memory.link_x_coord = (ushort)((Ram.sprite_x_lo[foe] | Ram.sprite_x_hi[foe] << 8) + p[1]);
                    Game.Memory.link_y_coord = (ushort)((Ram.sprite_y_lo[foe] | Ram.sprite_y_hi[foe] << 8) + p[2]);
                    Partners.Turn(home);
                }
        }
        int Held(int i) => keys.Where(k => k.Player == i && frame >= k.From && frame <= k.To).Aggregate(0, (b, k) => b | k.Buttons);
        var gone = Game.Launch.Get("PPARTNERGONE") is { Length: > 0 } away ? Array.ConvertAll(away.Split('-'), int.Parse) : null;
        var todo = (Game.Launch.Get("PPARTNERDO") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s =>
        {
            var w = s.Split(':');
            return (At: int.Parse(w[0]), What: w[1..]);
        }).ToArray();
        bool asked = false, hurt = Game.Launch.Get("PPARTNERHURT") == "1", one = Game.Launch.Get("PPARTNERONE") == "1";
        Triforge.Engine.Play.LocalPlayers.Scripted = () =>
        {
            if (!asked)
                return null;
            ulong Word(int i) => i >= players || gone != null && i == players - 1 && frame >= gone[0] && frame <= gone[1] ? 0 : Triforge.Engine.Play.LocalPlayers.Plays | (hurt ? Triforge.Engine.Play.LocalPlayers.Strikes : 0) | (one ? Triforge.Engine.Play.LocalPlayers.OneScreen : 0) | (uint)Held(i);
            return new Triforge.Engine.Play.OtherPlayers(Word(1), Word(2), Word(3));
        };
        Game.Events.Input.Read.Subscribe(e => { if (frame >= 0) e.Held |= (Buttons)Held(0); });   // (the first player, whoever the game follows)
        Game.Events.Frame.Starting.Subscribe(_ =>
        {
            if (frame < 0)
            {
                if (!Game.World.IsPlaying || played++ < at)
                    return;
                if (Partners.Count < players)
                {
                    asked = true;   // (they come in before the next frame)
                    return;
                }
                frame = 0;
                foreach (var p in put)
                {
                    int home = Partners.Turn(p[0] - 1);
                    Game.Memory.link_x_coord = (ushort)(Game.Memory.link_x_coord + p[1]);
                    Game.Memory.link_y_coord = (ushort)(Game.Memory.link_y_coord + p[2]);
                    if (p.Length > 3) Game.Memory.link_direction_facing = (byte)p[3];
                    Ram.is_standing_in_doorway = 0;
                    Quarter();
                    Partners.Turn(home);
                }
                if (Game.Launch.Get("PPARTNERON") is { Length: > 0 } on)
                    PutOn(on, ctx);
                Near();
                foreach (var p in Pairs(Game.Launch.Get("PPARTNERHEARTS")))
                {
                    int home = Partners.Turn(p[0] - 1);
                    Ram.link_health_current = (byte)p[1];
                    Partners.Turn(home);
                }
                foreach (var p in Pairs(Game.Launch.Get("PPARTNERITEM")))
                {
                    if (p[1] == 14) Ram.g_ram[0xF342] = 1;   // (nobody had the hookshot yet)
                    if (p[1] == 20) Ram.g_ram[0xF353] = 2;   // (nor the mirror)
                    int home = Partners.Turn(p[0] - 1);
                    (Ram.hud_cur_item, Ram.current_item_y) = ((byte)p[^1], (byte)p[1]);   // (2:14:3, the hookshot: its number, its place in the menu)
                    Partners.Turn(home);
                }
                if (int.TryParse(Game.Launch.Get("PPARTNERSEEN"), out int seen))
                    Partners.Turn(seen - 1);
                if (double.TryParse(Game.Launch.Get("PPARTNERZOOM"), System.Globalization.CultureInfo.InvariantCulture, out double zoom))
                    Game.Camera.ZoomTo(zoom, 1);
                ctx.Log($"partners: {Partners.Count} players");
                ctx.Log($"partners camera: at {Ram.BG2HOFS_copy2:X},{Ram.BG2VOFS_copy2:X} low {Ram.camera_x_coord_scroll_low:X},{Ram.camera_y_coord_scroll_low:X} hi {Ram.camera_x_coord_scroll_hi:X},{Ram.camera_y_coord_scroll_hi:X} Link {Ram.link_x_coord:X},{Ram.link_y_coord:X}");
            }
            if (again > 0 && frame > 0 && frame % again == 0)
                Near();
            foreach (var d in todo)
                if (d.At == frame)
                    Do(d.What, ctx);
            if (one && Partners.ShowsAll)   // (where the picture is in the world, each frame: it must not tremble)
            {
                Partners.ViewAll(out int l, out int r, out int b, out int shiftX, out int shiftY);
                ctx.Log($"picture {frame} {Ram.BG2HOFS_copy2 + shiftX} {Ram.BG2VOFS_copy2 - shiftY} {string.Join(" ", Enumerable.Range(0, Partners.Count).Select(i => $"{Partners.X(i)} {Partners.Y(i)}"))}");
            }
            if (frame % every == 0)
                ctx.Log($"partners {frame}: " + string.Join(" | ", Enumerable.Range(0, Partners.Count).Select(i =>
                    $"{i + 1}{(Partners.IsSpectator(i) ? $" watches {Partners.Watched(i) + 1}{(Partners.LooksAround(i) ? " looks" : "")}" : Partners.IsDown(i) ? " lies" : "")} at {Partners.X(i):X4},{Partners.Y(i):X4} state {Partners.Of(i, 0x5D):X} hearts {Partners.Of(i, 0xF36D):X} item {Partners.Of(i, 0x202)} held {Partners.Of(i, 0x2E4):X}.{Partners.Of(i, 0xF0):X}.{Partners.Of(i, 0xB7B):X} lifts {Partners.Of(i, 0x308):X2}{Partners.Of(i, 0x309):X2}{Partners.Of(i, 0x30A):X2}")) + $" here {Partners.Here + 1} module {Game.Memory.main_module_index:X}.{Game.Memory.submodule_index:X}"
                    + $" room {Game.Memory.dungeon_room_index:X} foes {string.Join(" ", Enumerable.Range(0, 16).Where(k => Ram.sprite_state[k] != 0).Select(k => $"{k}:{Ram.sprite_type[k]:X}/{Ram.sprite_state[k]:X} hp {Ram.sprite_health[k]:X} at {Ram.sprite_x_lo[k] | Ram.sprite_x_hi[k] << 8:X4},{Ram.sprite_y_lo[k] | Ram.sprite_y_hi[k] << 8:X4}"))}"
                    + $" weapons {string.Join(" ", Enumerable.Range(0, 10).Where(k => Ram.ancilla_type[k] != 0).Select(k => $"{k}:{Ram.ancilla_type[k]:X} at {Ram.ancilla_x_lo[k] | Ram.ancilla_x_hi[k] << 8:X4},{Ram.ancilla_y_lo[k] | Ram.ancilla_y_hi[k] << 8:X4}"))}");
            frame++;
        });
    }

    // Player 2 on something of the room.
    private static void PutOn(string what, ModContext ctx)
    {
        int home = Partners.Turn(1), roomX = Ram.link_x_coord & 0xfe00, roomY = Ram.link_y_coord & 0xfe00;
        int At(int p) => Ram.g_ram[0x12000 + p];
        if (what == "madeswitch")   // (one under his feet)
        {
            int p = ((Ram.link_x_coord - 1 & 0x1f8) >> 3) + ((Ram.link_y_coord + 14 & 0x1f8) << 3);
            foreach (int at in new[] { p, p + 1, p + 64, p + 65 })
                Ram.g_ram[0x12000 + at] = 0x23;
        }
        else if (what == "switch")
        {
            for (int p = 0; p < 0x1f80; p++)
                if (At(p) is 0x23 or 0x24 && At(p + 1) == At(p) && At(p + 64) == At(p) && At(p + 65) == At(p))
                {
                    (Ram.link_x_coord, Ram.link_y_coord) = ((ushort)(roomX + p % 64 * 8 + 4), (ushort)(roomY + p / 64 % 64 * 8 - 10));
                    Ram.link_is_on_lower_level = Ram.link_is_on_lower_level_mirror = (byte)(p >> 12);
                    ctx.Log($"partners switch: found {p:X}");
                    break;
                }
        }
        else
            for (int k = 0; k < 16; k++)
                if ((Ram.Get_door_type_and_slot(k) & 0xfe) is 0x1c or 0x26 && (Ram.Get_dung_door_direction(k) & 3) is var side)
                {
                    int a = Ram.Get_dung_door_tilemap_address(k), x = (a & 0x7e) * 4, y = (a & 0x1f80) >> 4;
                    (int dx, int dy) = side switch { 0 => (8, 36), 1 => (8, -36), 2 => (36, 4), _ => (-28, 4) };
                    (Ram.link_x_coord, Ram.link_y_coord, Ram.link_direction_facing, Ram.link_num_keys) = ((ushort)(roomX + x + dx), (ushort)(roomY + y + dy), (byte)(side * 2), 1);
                    ctx.Log($"partners lock: door {k} side {side}");
                    break;
                }
        ctx.Log($"partners on {what}: {Ram.link_x_coord:X},{Ram.link_y_coord:X} tag {Ram.Get_dung_hdr_tag(0)} {Ram.Get_dung_hdr_tag(1)}");
        Quarter();
        Partners.Turn(home);
    }

    // warp:AA:X:Y (area, 16-pixel tiles)  tile:N:TT:SIDE (player N, 0 all, beside the room's first floor of that kind: u, d, l, r of it; o: on it)  tilehere:N:TT (under
    // their feet)  block:N:SIDE[:SKIP] (beside a block to push: u above it, d, l, r)  ram:ADDR:VV[:N] (hex; of player N)  foes:N (only N left)  weak (one blow is enough for all of them)
    // sprite:N:TT:DX:DY (player N there, from the first one of that kind)  tags  kinds (what floors the room has)  item:N:NUMBER:PLACE  put:N:X:Y (pixels, hex)
    private static void Do(string[] w, ModContext ctx)
    {
        ctx.Log("do " + string.Join(":", w));
        int Hex(int i) => Convert.ToInt32(w[i], 16);
        int home = 0, roomX = Ram.link_x_coord & 0xfe00, roomY = Ram.link_y_coord & 0xfe00;
        int At(int p) => Ram.g_ram[0x12000 + p];
        switch (w[0])
        {
            case "warp":
                Game.World.ModWorlds.Warp(null, Hex(1), int.Parse(w[2]), int.Parse(w[3]));
                break;
            case "ram":
                if (w.Length > 3) home = Partners.Turn(int.Parse(w[3]) - 1);
                Ram.g_ram[Hex(1)] = (byte)Hex(2);
                if (w.Length > 3) Partners.Turn(home);
                break;
            case "limits":   // limits:EIGHTHS: hearts lent, the game's limits lifted (each one's hearts and magic are their own all the same)
                Game.Link.SetBonusHealth(ctx, "partners", int.Parse(w[1]));
                break;
            case "health":   // health:HEARTS_MOST:N:EIGHTHS:MAGIC
                Game.Link.MaxHealth = int.Parse(w[1]) * 8;
                Game.Players.Links[int.Parse(w[2]) - 1].Do(link => (link.Health, link.Magic) = (int.Parse(w[3]), int.Parse(w[4])));
                break;
            case "hurt":     // hurt:N:EIGHTHS
                Game.Players.Links[int.Parse(w[1]) - 1].Do(link => link.Damage(int.Parse(w[2])));
                break;
            case "heal":     // heal:N:EIGHTHS
                Game.Players.Links[int.Parse(w[1]) - 1].Do(link => link.Heal(int.Parse(w[2])));
                break;
            case "players":  // what a mod is told of each one
                foreach (var one in Game.Players.Links)
                    ctx.Log($"players: {one} at {one.X:X},{one.Y:X} {one.Facing} floor {one.Floor} hearts {one.Health}/{Game.Link.MaxHealth} magic {one.Magic} down {one.IsDown} current {one.IsCurrent}");
                ctx.Log($"players: current {Game.Players.Current}, nearest to 1 {Game.Players.Nearest(Game.Players.Links[0].X + 8, Game.Players.Links[0].Y + 16)}, link {Game.Link.X:X},{Game.Link.Y:X} {Game.Link.Health}");
                break;
            case "item":
                home = Partners.Turn(int.Parse(w[1]) - 1);
                (Ram.current_item_y, Ram.hud_cur_item) = (byte.Parse(w[2]), byte.Parse(w[3]));
                Partners.Turn(home);
                break;
            case "put":
                home = Partners.Turn(int.Parse(w[1]) - 1);
                (Ram.link_x_coord, Ram.link_y_coord) = ((ushort)Hex(2), (ushort)Hex(3));
                Quarter();
                if (Partners.Here == home && Ram.player_is_indoors != 0)
                    ProbeWalk.PictureOnHisQuarter();   // (the one the game follows)
                if (w.Length > 4)   // (put:N:X:Y:LEVEL)
                    Ram.link_is_on_lower_level = Ram.link_is_on_lower_level_mirror = (byte)Hex(4);
                Partners.Turn(home);
                break;
            case "foes":
                int left = int.Parse(w[1]);
                for (int k = 0; k < 16; k++)
                    if (Ram.sprite_state[k] == 9 && --left < 0)
                        Ram.sprite_state[k] = 0;
                break;
            case "platform":   // platform:N:SKIP: a moving platform on the room's rails, from one of their ends, and player N on it
                for (int p = 0, skips = int.Parse(w[2]); p < 0x1000; p++)
                {
                    if (At(p) is not (0xbe or 0xb6 or 0xbc) || skips-- > 0)
                        continue;
                    int px = roomX + p % 64 * 8 + 4, py = roomY + p / 64 * 8 + 4;
                    int made = Triforge.ZeldaGame.Sprite.Sprite_SpawnDynamically(0, 0xed, out _);
                    if (made < 0) return;
                    Triforge.ZeldaGame.Sprite.Sprite_SetX(made, (ushort)px);
                    Triforge.ZeldaGame.Sprite.Sprite_SetY(made, (ushort)py);
                    bool Rail(int d) => (At(p + d) & 0xf0) == 0xb0;
                    (Ram.sprite_D[made], Ram.sprite_floor[made]) = ((byte)(Rail(-64) ? 1 : Rail(64) ? 0 : Rail(-1) ? 3 : 2), 0);
                    for (int n = 0; n < Partners.Count; n++)
                        if (w[1] == "0" || w[1] == $"{n + 1}")
                        {
                            home = Partners.Turn(n);
                            (Ram.link_x_coord, Ram.link_y_coord, Ram.player_on_somaria_platform, Ram.is_standing_in_doorway) = ((ushort)(px - 8 + 4 * n), (ushort)(py - 16 + 2 * n), 1, 0);
                            Quarter();
                            if (Partners.Here == home) ProbeWalk.PictureOnHisQuarter();
                            Partners.Turn(home);
                        }
                    ctx.Log($"platform {made} at {px:x},{py:x} on {At(p):x}");
                    return;
                }
                ctx.Log("platform: none");
                break;
            case "sprite":
                for (int k = 0; k < 16; k++)
                    if (Ram.sprite_state[k] != 0 && Ram.sprite_type[k] == Hex(2))
                    {
                        home = Partners.Turn(int.Parse(w[1]) - 1);
                        (Ram.link_x_coord, Ram.link_y_coord) = ((ushort)(Triforge.ZeldaGame.Sprite.Sprite_GetX(k) + int.Parse(w[3])), (ushort)(Triforge.ZeldaGame.Sprite.Sprite_GetY(k) + int.Parse(w[4])));
                        if (Ram.player_is_indoors != 0) Ram.is_standing_in_doorway = 0;
                        ctx.Log($"sprite {k}: {w[1]} at {Ram.link_x_coord:x},{Ram.link_y_coord:x}");
                        Quarter();
                        if (Partners.Here == home && Ram.player_is_indoors != 0) ProbeWalk.PictureOnHisQuarter();
                        Partners.Turn(home);
                        return;
                    }
                ctx.Log("sprite: none");
                break;
            case "weak":
                for (int k = 0; k < 16; k++)
                    if (Ram.sprite_state[k] == 9 && Ram.sprite_health[k] is > 1 and < 0x80)
                        Ram.sprite_health[k] = 1;
                break;
            case "tags":
                ctx.Log($"tags {Ram.Get_dung_hdr_tag(0):x} {Ram.Get_dung_hdr_tag(1):x} doors {Ram.dung_door_opened_incl_adjacent:x} trap {Ram.dung_flag_trapdoors_down}");
                break;
            case "kinds":
                ctx.Log("kinds " + string.Join(" ", Enumerable.Range(0, 0x2000).GroupBy(At).OrderBy(g => g.Key).Select(g => $"{g.Key:x2}x{g.Count()}")));
                break;
            case "tilehere":
                home = Partners.Turn(int.Parse(w[1]) - 1);
                int here = ((Ram.link_x_coord - 1 & 0x1f8) >> 3) + ((Ram.link_y_coord + 14 & 0x1f8) << 3);
                foreach (int at in new[] { here, here + 1, here + 2, here + 64, here + 65, here + 66 })
                    Ram.g_ram[0x12000 + at] = (byte)Hex(2);
                Partners.Turn(home);
                break;
            case "block":
                for (int i = 0, skips = w.Length > 3 ? int.Parse(w[3]) : 0; i < 16; i++)
                {
                    int at = Ram.Get_dung_object_tilemap_pos(i) >> 1;
                    if (at == 0 || Ram.Get_dung_replacement_tile_state(i) != 0 || At(at & 0x1fff) >> 4 != 7 || skips-- > 0)
                        continue;
                    (int bx, int by) = w[2] switch { "u" => (0, -24), "d" => (0, 8), "l" => (-16, -8), _ => (16, -8) };
                    home = Partners.Turn(int.Parse(w[1]) - 1);
                    (Ram.link_x_coord, Ram.link_y_coord, Ram.is_standing_in_doorway) = ((ushort)(roomX + at % 64 * 8 + bx), (ushort)(roomY + at / 64 % 64 * 8 + by), 0);
                    Ram.link_is_on_lower_level = Ram.link_is_on_lower_level_mirror = (byte)(at >> 12 & 1);
                    Quarter();
                    ctx.Log($"block {i} at {at:x4}: {w[1]} at {Ram.link_x_coord:x},{Ram.link_y_coord:x}");
                    Partners.Turn(home);
                    return;
                }
                ctx.Log("block: none");
                break;
            case "tile":
                int kind = Hex(2), skip = w.Length > 4 ? int.Parse(w[4]) : 0;   // (tile:N:TT:SIDE:SKIP: not the first ones)
                (int dx, int dy) = w[3] switch { "u" => (0, -26), "d" => (0, 10), "l" => (-20, -8), "r" => (20, -8), _ => (0, -8) };
                for (int p = 0; p < 0x1f80; p++)
                {
                    if (At(p) != kind || At(p + 1) != kind || At(p + 64) != kind || At(p + 65) != kind)
                        continue;
                    int x = p % 64 * 8 + dx, y = p / 64 % 64 * 8 + dy, f = (p & 0x1000) + ((x + 4 & 0x1f8) >> 3) + ((y + 14 & 0x1f8) << 3);
                    if (w[3] != "o" && (At(f) != 0 || At(f + 1) != 0 || At(f + 64) != 0 || At(f + 65) != 0))
                        continue;   // (no floor to stand on, that side)
                    if (skip-- > 0)
                        continue;
                    for (int n = 0; n < Partners.Count; n++)
                        if (w[1] == "0" || w[1] == $"{n + 1}")
                        {
                            home = Partners.Turn(n);
                            (Ram.link_x_coord, Ram.link_y_coord, Ram.is_standing_in_doorway) = ((ushort)(roomX + x), (ushort)(roomY + y), 0);
                            Ram.link_is_on_lower_level = Ram.link_is_on_lower_level_mirror = (byte)(p >> 12);
                            Quarter();
                            Partners.Turn(home);
                        }
                    ctx.Log($"tile {kind:x2} at {p:x4}: {w[1]} at {roomX + x:x},{roomY + y:x}");
                    return;
                }
                ctx.Log($"tile {kind:x2}: none");
                break;
        }
    }

    // The quarter of the room he is in, which the game counts as he walks.
    private static void Quarter()
    {
        if (Ram.player_is_indoors == 0)
            return;
        if ((Ram.link_x_coord >> 8 & 1) != Ram.link_quadrant_x)
            (Ram.link_quadrant_x == 0 ? (Action)Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_right : Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_left)();
        if ((Ram.link_y_coord >> 8 & 1) << 1 != Ram.link_quadrant_y)
            (Ram.link_quadrant_y == 0 ? (Action)Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_down : Triforge.ZeldaGame.Dungeon.AdjustQuadrantAndCamera_up)();
    }
}
