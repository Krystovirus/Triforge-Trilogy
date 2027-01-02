// Made by gde-mcp: only in the build that its "play" tool tries (GDE_TEST), never in a package.
#if GDE_TEST
using Triforge.Api;

namespace GdeKit;

/// <summary>--GDE_DO=FRAME:WHAT:ARGS;... frames counted from when Link can walk. spawn:Id:dx:dy, hp:Id:n, give:Spell, talk:Id, hit:Id:n, face:right; --GDE_FORCE=Id:Move;...</summary>
internal static class Probe
{
    private static readonly List<(int At, string[] Do)> s_do = new();
    private static readonly Dictionary<string, string> s_forced = new();
    private static int s_frame = -1, s_settled;

    public static string Forced(string id) => s_forced.GetValueOrDefault(id);

    private static string Arg(string name) => Game.Launch.Get(name);

    public static void Start()
    {
        foreach (var d in (Arg("GDE_DO") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)) { var p = d.Split(':'); s_do.Add((int.Parse(p[0]), p[1..])); }
        foreach (var f in (Arg("GDE_FORCE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)) { var p = f.Split(':'); s_forced[p[0]] = p[1]; }
        // the game's test start goes to the place asked from a first room: counted from there on
        var to = (Arg("TF_TESTHERE") ?? "").Split(':');
        bool there = to.Length < 2;
        Game.Events.World.RoomEntered.Subscribe(e => { if (to[0] == "r") there |= (int)e.Room.Id == Convert.ToInt32(to[1], 16); });
        Game.Events.World.AreaEntered.Subscribe(_ => { if (to[0] == "a") there = true; });
        int from = int.TryParse(Arg("GDE_FROM"), out int first) ? first : 0;   // (a world's test counts from a frame of its own, as its pictures do)
        bool safe = Arg("GDE_SAFE") != null;
        Game.Events.Frame.Ended.Subscribe(f =>
        {
            if (s_frame < 0)
            {
                if (to[0] == "m") there |= Game.World.Project.CurrentMap != null;
                s_settled = there && Game.World.IsPlaying ? s_settled + 1 : 0;
                if (s_settled < 20 || f.Frame < from) return;
                s_frame = 0;
                Kit.Context.Log($"gde: ready at game frame {f.Frame}, Link at {Game.Link.X},{Game.Link.Y}");
            }
            if (safe && Game.Link.Health > 0) Game.Link.Health = Game.Link.MaxHealth;
            foreach (var (at, what) in s_do) if (at == s_frame) Do(what);
            s_frame++;
        });
    }

    private static void Do(string[] p)
    {
        try
        {
            switch (p[0])
            {
                case "spawn": var s = Kit.Creatures[p[1]].Spawn(Game.Link.X + int.Parse(p[2]), Game.Link.Y + 8 + int.Parse(p[3])); Kit.Context.Log($"gde: {p[1]} {(s == null ? "NOT " : "")}spawned"); break;
                case "hp": foreach (var o in Game.Actors.ModSprites) if (o.ModType is Creature c && c.Id == p[1]) o.Data<Mind>().Hits = int.Parse(p[2]); break;
                case "hit": foreach (var o in Game.Actors.ModSprites.ToList()) if (o.ModType is Creature c && c.Id == p[1]) c.Hit(o, o.Data<Mind>(), int.Parse(p[2])); break;
                case "talk": foreach (var o in Game.Actors.ModSprites.ToList()) if (o.ModType is Creature c && c.Id == p[1]) c.TalkTo(o); break;
                case "give": Game.Items.Mods.Give(Kit.Spells[p[1]]); Game.Items.Mods.Equip(Kit.Spells[p[1]]); break;
                case "face": Game.Link.Facing = Enum.Parse<Facing>(p[1], true); break;
                default: Kit.Context.LogError("gde: no such thing to do: " + p[0]); break;
            }
        }
        catch (Exception e) { Kit.Context.LogError("gde: " + string.Join(":", p), e); }
    }
}
#endif
