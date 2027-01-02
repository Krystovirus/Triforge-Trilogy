using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace GdeMcp;

/// <summary>The names of the numbers that stand for a choice: a command's, the database's, a room's. Given by name they are found here, told by name from here.</summary>
internal static class Choices
{
    internal sealed class Names(IEnumerable<(int N, string Name)> all, bool closed = true)
    {
        public readonly List<(int N, string Name)> All = all.ToList();
        /// <summary>No other number has a sense.</summary>
        public readonly bool Closed = closed;
        /// <summary>A name's number: whatever its case, its spaces and signs; what stands in brackets may be left out.</summary>
        public int? Find(string s)
        {
            s = s.Trim();
            foreach (var (n, name) in All) if (name.Equals(s, StringComparison.OrdinalIgnoreCase)) return n;
            string k = Plain(s);
            if (k != "") foreach (var (n, name) in All) if (Plain(name) == k || name.Contains('(') && Plain(name[..name.IndexOf('(')]) == k) return n;
            return null;
        }
        public bool Has(int n) => All.Any(x => x.N == n);
        public string Name(int n) => All.FirstOrDefault(x => x.N == n).Name;
        public string Tell(int most = 300) => string.Join(", ", All.Take(most).Select(x => $"{x.N} {x.Name}")) + (All.Count > most ? $", ... ({All.Count})" : "");
    }

    internal static string Plain(string s) => Regex.Replace(s, "[^A-Za-z0-9]", "").ToLowerInvariant();
    private static Names List(params string[] names) => new(names.Select((x, i) => (i, x)));
    private static Names Enum<T>(bool closed = true) where T : struct, Enum => new(System.Enum.GetValues<T>().Distinct().Select(x => (Convert.ToInt32(x), x.ToString())).OrderBy(x => x.Item1), closed);
    private static Names More(Names l, params (int, string)[] first) => new(first.Concat(l.All.Where(x => !first.Any(f => f.Item1 == x.N))), l.Closed);

    internal static readonly Names Receipts = Enum<ReceiptId>(), Items = Enum<ItemId>(), Gear = Enum<Equipment>(), Sprites = Enum<SpriteId>(), Sounds = Enum<SoundEffect>(false), Music = More(Enum<MusicTrack>(false), (-1, "fades out")),
        Followers = Enum<Follower>(false), Bottles = Enum<BottleContent>(), Weathers = List("None", "Rain", "Snow"), Shots = new(EventCombat.Shots), PlanShots = More(Shots, (-3, "Planned bullets")), Tactics = List(EventCombat.Tactics), Traits = List(EventCombat.Traits),
        Wares = More(Enum<ShopWareKind>(), (0, "the game's"), (-1, "empty")), Hud = Enum<HudPart>(), Effects = Enum<AncillaId>(), Dungeons = Enum<DungeonId>(), Progress = Enum<StoryProgress>(), DoorTypes = Enum<RoomDoorType>(false),
        Hurts = new(new[] { 2, 1, 3, 5, 8, 6, 9, 0 }.Select(c => (c, EditorBridge.Hearts(c))), false), Entrances = new(Enumerable.Range(0, GameNames.Entrances.Length).Select(e => (e, Events.EntranceName(e))), false),
        Pots = new(RoomEvents.PotCodes.Select(c => (c, RoomEvents.PotName(c))), false),
        OnOff = List("off", "on"), YesNo = List("no", "yes"), Ways = List(EventCommands.Ways), Scenes = Enum<CreditsScene>();
    private static readonly Names s_not = List("off", "on", "the other way");

    private static Triforge.Editor.Views.MainWindow W => Settings.World == null ? null : WorldHost.W;
    private static Names Switches(bool variables) => W?.RemoteBook is { } b ? new((variables ? b.Variables : b.Switches).Select((x, i) => (i + 1, x)).Where(x => !string.IsNullOrWhiteSpace(x.x)), false) : new([], false);
    private static IEnumerable<(int, string)> EventNames => W?.RemoteBook.Events.Where(e => e.Name != "").Select(e => (e.Id, e.Name)) ?? [];
    /// <summary>The world's own creatures and people.</summary>
    internal static Names Looks => new(W == null ? [] : WorldHost.Run(() => W.RemoteDatabase()).Variants.Select(v => (v.Variant, v.Name ?? "")), false);
    private static IEnumerable<(int, string)> Foes => Sprites.All.Where(x => x.N < SpriteCatalog.Types.Length && SpriteCatalog.Types[x.N].Kind is ActorKind.Enemy or ActorKind.Boss);
    private static IEnumerable<(int, string)> OwnFoes => W == null ? [] : Looks.All.Select(v => (EventCombat.VariantOffset + v.N, v.Name));

    /// <summary>The choices of a command's number (null: a number as it is).</summary>
    internal static Names Of(CommandKind k, int i, IReadOnlyList<int> n)
    {
        if (k.Op == "if") return If(i, n);
        switch ((k.Op, i))
        {
            case ("variable", 2): return List(EventCommands.VarOps);
            case ("variable", 3): return List(EventCommands.Operands);
            case ("variable", 4): return n != null && n.Count > 3 && n[3] == 1 ? Switches(true) : null;
            case ("doors", 0): return List("Open", "Close");
            case ("chest", 1): return List("Closed", "Opened");
            case ("boss", 0): return List("Not beaten", "Beaten");
            case ("story", 0): return List(EventCommands.StorySteps);
            case ("dungeonitem", 0): return More(Dungeons, (-1, "the dungeon Link is in"));
            case ("dungeonitem", 1): return List(EventCommands.DungeonItems);
            case ("dungeonitem", 2) or ("prize", 2): return List("Take", "Give");
            case ("prize", 0): return List("Pendant", "Crystal");
            case ("prize", 1): return Prize(n, 0);
            case ("transfer", 0): return List("Area", "Entrance", "Room", "Map");
            case ("transfer", 4): return List("as he is", "Up", "Down", "Left", "Right");
            case ("transfer", 5): return List("as the game goes", "fade");
            case ("timer", 0): return List("Start", "Stop");
            case ("route", 1 or 2 or 3): return YesNo;
            case ("musicvolume", 0): return List("Full", "Half");
            case ("musicfile", 0): return List("Play the file", "The game's music back");
            case ("picture", 3): return List("Its top left corner", "Its middle");
            case ("camera", 0): return List("A tile", "Back to Link");
            case ("fade", 0): return List("Dark", "Back");
            case ("enemyanimation", 3): return List("Named", "Native motion", "Native pose", "Restore");
            case ("actorexplode", 1): return List("It stays", "It is gone");
            case ("visualeffect", 1): return new(EventCues.EffectNames.Select((x, j) => (j, x)), false);
        }
        return k.Params.Length <= i ? null : k.Params[i].Kind switch
        {
            ParamKind.Switch => Switches(false), ParamKind.Variable => Switches(true), ParamKind.SwitchValue => s_not, ParamKind.SelfSwitch => List("A", "B", "C", "D"), ParamKind.YesNo => YesNo,
            ParamKind.Receipt => Receipts, ParamKind.Item => new(Items.All, false), ParamKind.Equipment => Gear, ParamKind.Sprite => Sprites, ParamKind.Sound => Sounds, ParamKind.Music => Music,
            ParamKind.Button => List(EventCommands.ButtonNames), ParamKind.Balloon => List(EventBalloon.Names), ParamKind.Weather => Weathers, ParamKind.Follower => Followers,
            ParamKind.OwnItem => new(EventCommands.OwnItemNames.OrderBy(x => x.Key).Select(x => (x.Key, x.Value)), false),
            ParamKind.Common => new(W?.RemoteBook.Common.Select(c => (c.Id, c.Name)) ?? [], false), ParamKind.Event => new(EventNames.Prepend((0, "this event")), false),
            ParamKind.Target => new(EventNames.Prepend((0, "Link")).Prepend((-1, "this event")), false), ParamKind.EnemyTarget or ParamKind.CueTarget => new(EventNames.Prepend((-1, "this event")).Prepend((-2, "the selected enemy")), false),
            ParamKind.EnemyType => new(Foes.Prepend((-1, "any enemy"))), ParamKind.EnemyTemplate => new(OwnFoes.Concat(Foes)), ParamKind.EnemyAppearance => new(OwnFoes.Concat(Foes).Prepend((-1, "as before"))),
            ParamKind.EnemyBehavior => List(EventCombat.Behaviors), ParamKind.EnemyShot => Shots, ParamKind.EnemyAim => List(EventCombat.Aims), ParamKind.EnemyTrait => Traits, ParamKind.TraitChange => List(EventCombat.TraitChanges),
            ParamKind.EnemyTactic => Tactics, ParamKind.EnemyPattern => List(EventCombat.Patterns), ParamKind.PaletteChange => List("Change", "Restore"),
            _ => null,
        };
    }

    private static Names Prize(IReadOnlyList<int> n, int at) => n == null || n.Count <= at ? null : n[at] == 0 ? List(EventCommands.Pendants.Select((x, i) => i == 0 ? "the dungeon's own" : x).ToArray()) : List(Enumerable.Range(0, 8).Select(i => i == 0 ? "the dungeon's own" : $"Crystal {i}").ToArray());

    // ---- "if": what each kind's numbers are

    private static readonly string[] kIf =
    {
        "switch, on/off", "variable, compare, number (or a variable, with a 1 after it)", "self switch, on/off", "item", "rupees", "eighths of a heart (or \"3 hearts\")", "answer", "way", "\"MAP\"", "chest from 0, \"room:104\" (none: the room he is in)",
        "\"room:104\" (none: the room he is in)", "step", "dungeon, what", "Pendant/Crystal, which", "Pendants/Crystals, how many", "how many", "button", "at most/at least, seconds", "equipment, level (sword 1-4, shield 1-3, mail 1-3)", "what, how many", "event, way", "event (or \"this event\", \"the selected enemy\"), percent of its full health",
    };
    private static readonly string[] kIfNames = { "switch", "variable", "selfswitch", "item", "rupees", "health", "answer", "facing", "map", "chest", "boss", "story", "dungeonitem", "prize", "prizes", "enemies", "button", "timer", "equipment", "count", "eventfaces", "enemyhealth" };
    private static Names IfKinds => new(EventCommands.IfKinds.Select((x, i) => (i, x)).Concat(kIfNames.Select((x, i) => (i, x))));
    private static Names If(int i, IReadOnlyList<int> n) => i == 0 ? IfKinds : n == null || n.Count == 0 ? null : (n[0], i) switch
    {
        (0, 1) => Switches(false), (0, 2) or (2, 2) => new(OnOff.All, false), (1, 1) => Switches(true), (1, 2) => List(EventCommands.Compare), (1, 3) => Switches(true) is { All.Count: > 0 } v ? v : null, (2, 1) => List("A", "B", "C", "D"), (3, 1) => new(Items.All, false),
        (6, 1) => new(List("first", "second", "third").All, false), (7, 1) or (20, 2) => Ways, (11, 1) => List(EventCommands.StorySteps), (12, 1) => More(Dungeons, (-1, "the dungeon Link is in")), (12, 2) => List(EventCommands.DungeonItems), (13, 1) => List("Pendant", "Crystal"), (13, 2) => Prize(n, 1),
        (14, 1) => List("Pendants", "Crystals"), (16, 1) => List(EventCommands.ButtonNames), (17, 1) => List("at most", "at least"), (18, 1) => List(EventCommands.Equipment), (19, 1) => List(EventCommands.Counts), (20, 1) => new(EventNames.Prepend((-1, "this event")), false), (21, 1) => new(EventNames.Prepend((-1, "this event")).Prepend((-2, "the selected enemy")), false),
        _ => null,
    };

    internal static string TellIf() => "if: [\"if\", what, numbers or names...]. What is asked, then what follows it:\n" + string.Join("\n", kIfNames.Select((x, i) =>
    {
        string lists = string.Join("", Enumerable.Range(1, 2).Select(p => (i, p) is (0 or 1 or 20 or 21, 1) or (0 or 2, 2) ? null : If(p, new[] { i, 0, 0 })).Where(l => l != null).Select(l => $"; {l.Tell()}"));
        return $"  {i} {x} ({EventCommands.IfKinds[i]}): {kIf[i]}{lists}";
    }));

    /// <summary>A command's numbers, each with its choices by name.</summary>
    internal static string Tell(CommandKind k)
    {
        if (k.Op == "if") return TellIf() + "\n";
        var l = new List<string>();
        for (int i = 0; i < k.Params.Length; i++)
        {
            if ((k.Op, i) == ("prize", 1)) { l.Add($"{k.Params[i].Label}: 0 the dungeon's own; pendants {string.Join(", ", EventCommands.Pendants.Skip(1).Select((x, j) => $"{j + 1} {x}"))}; crystals 1-7"); continue; }
            if (Of(k, i, null) is { All.Count: > 0 } c) l.Add($"{k.Params[i].Label}: " + (c.All.Count > 130 ? $"{c.All.Count} choices, by name too: game_list, what \"sprites\"" : c.Tell()));
            else if (k.Params[i].Kind is ParamKind.Switch or ParamKind.Variable or ParamKind.Common or ParamKind.OwnItem) l.Add($"{k.Params[i].Label}: the world's own, by number or name ({(k.Params[i].Kind == ParamKind.OwnItem ? "data_get database ownItems" : "event_get with common")})");
        }
        return l.Count == 0 ? "" : "By number or by name:\n  " + string.Join("\n  ", l) + "\n";
    }

    // ---- words

    /// <summary>"half a heart", "2 hearts", "1.5 hearts", "none" as hearts.</summary>
    internal static double? Hearts(string s)
    {
        s = s.Trim().ToLowerInvariant();
        if (s is "none" or "nothing") return 0;
        var m = Regex.Match(s, @"^(half a|a quarter of a|an eighth of a|one|a|two|three|four|five|six|seven|eight|\d+(?:\.\d+)?) hearts?$");
        if (!m.Success) return null;
        string w = m.Groups[1].Value;
        int k = Array.IndexOf(new[] { "one", "two", "three", "four", "five", "six", "seven", "eight" }, w);
        return k >= 0 ? k + 1 : w switch { "half a" => 0.5, "a quarter of a" => 0.25, "an eighth of a" => 0.125, "a" => 1, _ => double.Parse(w, CultureInfo.InvariantCulture) };
    }

    /// <summary>A JSON number, whoever made it; null: none.</summary>
    internal static double? Number(JsonNode v) => v?.GetValueKind() == JsonValueKind.Number && double.TryParse(v.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : null;

    /// <summary>"12", "0x29".</summary>
    internal static int? Number(string s) => s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? int.TryParse(s[2..], NumberStyles.HexNumber, null, out int h) ? h : null : int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int n) ? n : null;

    /// <summary>The names most like it, the best first.</summary>
    internal static List<string> Near(string s, IEnumerable<string> names, int most = 3)
    {
        string k = Plain(s);
        return names.Distinct().Select(x => (x, Far: Far(k, Plain(x)))).Where(x => x.Far <= Math.Max(1, k.Length / 3) || k.Length > 2 && (Plain(x.x).Contains(k) || Plain(x.x).Length > 2 && k.Contains(Plain(x.x)))).OrderBy(x => x.Far).Take(most).Select(x => x.x).ToList();
    }

    internal static string Meant(string s, IEnumerable<string> names) => Near(s, names) is { Count: > 0 } l ? $": did you mean {string.Join(", ", l.Select(x => $"\"{x}\""))}?" : ".";

    internal static int Far(string a, string b)
    {
        var d = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            int was = d[0]; d[0] = i;
            for (int j = 1; j <= b.Length; j++) (was, d[j]) = (d[j], Math.Min(Math.Min(d[j], d[j - 1]) + 1, was + (a[i - 1] == b[j - 1] ? 0 : 1)));
        }
        return d[b.Length];
    }
}
