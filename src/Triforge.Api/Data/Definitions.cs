using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Content described in JSON, with no C#: every loaded mod's <c>Data/*.json</c> files are read once every mod is
/// loaded, applied through the API, and read again whenever one changes while the game runs (or a picture of the mod's
/// Content folder): what a file applied is undone first, so a file always gives what it says now.
/// <code>
/// {
///   "types":   { "Octorok": { "health": 12, "contactDamage": 3, "look": { "image": "Content/slime.png", "frameWidth": 16 },
///                             "behavior": { "chase": { "speed": 16 } } },
///                "Arrow":   { "look": { "image": "Content/bolt.png", "frameWidth": 8, "offsetX": -4 } } },
///   "enemies": { "Slime": { "health": 5, "contactDamage": 1, "look": { "image": "Content/slime.png", "frameWidth": 16 },
///                           "behavior": { "wander": { "speed": 8, "radius": 48 } } } },
///   "spawns":  [ { "room": "LinksHouse", "type": "Slime", "x": 120, "y": 140 }, { "area": "LinksHouse", "type": "Octorok", "x": 300, "y": 200 } ],
///   "maps":    [ { "file": "Maps/cellar.tmx", "room": "LinksHouse" } ],
///   "texts":   { "SignLostWoods": "Ah, [Name]!" },
///   "engineTexts": { "pause.continue": "Back to it" },
///   "palettes": { "MainSprites": { "3": "#FF0000" } },
///   "sheets":  { "sprite Moldorm": { "image": "Content/sheet.png", "colors": ["#000000", "#202020", "..."] } }
/// }
/// </code>
/// See the modding reference ("JSON definitions") for every key.
/// </summary>
internal static class Definitions
{
    private sealed class FileState
    {
        public ModContext Context;
        public string Path;
        public readonly List<Action> Undo = new();
        public readonly List<string> Problems = new();
    }

    private static readonly Dictionary<string, FileState> s_files = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<(string Mod, string Id), JsonEnemyType> s_enemies = new();
    private static readonly List<FileSystemWatcher> s_watchers = new();
    private static readonly ConcurrentDictionary<string, ModContext> s_changed = new(StringComparer.OrdinalIgnoreCase);
    private static bool s_started;

    internal static readonly GameEvent<DefinitionsArgs> Applied = new("Data.Definitions.Applied");

    /// <summary>The files applied, by path.</summary>
    public static IReadOnlyCollection<string> Files => s_files.Keys;

    /// <summary>The problems a file had the last time it was applied (empty: none).</summary>
    public static IReadOnlyList<string> ProblemsOf(string path) => s_files.TryGetValue(path, out var f) ? f.Problems.ToList() : new List<string>();

    /// <summary>Every mod's definitions read again and applied now.</summary>
    public static void ReloadAll()
    {
        foreach (var f in s_files.Values.ToList())
            Apply(f.Context, f.Path);
    }

    /// <summary>The engine's start, once every mod is loaded: the files applied and watched.</summary>
    internal static void Start()
    {
        if (s_started)
            return;
        s_started = true;
        foreach (var ctx in ModLoader.Contexts)
        {
            string dir = ctx.PathOf("Data");
            if (!Directory.Exists(dir))
                continue;
            foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                Apply(ctx, file);
            Watch(ctx, dir, "*.json");
            if (Directory.Exists(ctx.PathOf("Content")))
                Watch(ctx, ctx.PathOf("Content"), "*.*");
        }
        EventHub.Instance.Frame.Ended.Subscribe(_ => ApplyChanged());
    }

    // ---- hot reload: the watchers note, the next frame applies (on the game's thread) ----

    private static void Watch(ModContext ctx, string dir, string filter)
    {
        try
        {
            var w = new FileSystemWatcher(dir, filter) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
            void Note(object _, FileSystemEventArgs e) => s_changed[e.FullPath] = ctx;
            w.Changed += Note;
            w.Created += Note;
            w.Renamed += (o, e) => Note(o, e);
            w.Deleted += Note;
            w.EnableRaisingEvents = true;
            s_watchers.Add(w);
        }
        catch (Exception ex) { ModLog.Error(ctx.Mod, $"api: watching {dir}", ex); }
    }

    private static int s_quiet;

    private static void ApplyChanged()
    {
        if (s_changed.IsEmpty)
            return;
        if (++s_quiet < 15)
            return;   // a quarter second after the last change: the editor has finished writing
        s_quiet = 0;
        var changed = s_changed.ToArray();
        s_changed.Clear();
        var mods = new HashSet<ModContext>();
        foreach (var (path, ctx) in changed)
        {
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetDirectoryName(path), ctx.PathOf("Data"), StringComparison.OrdinalIgnoreCase))
            {
                if (File.Exists(path))
                    Apply(ctx, path);
                else
                    Remove(path);
            }
            else
                mods.Add(ctx);   // a picture or another file of the mod: its definitions applied again
        }
        foreach (var ctx in mods)
            foreach (var f in s_files.Values.Where(f => f.Context == ctx).ToList())
                Apply(ctx, f.Path);
    }

    private static void Remove(string path)
    {
        if (!s_files.Remove(path, out var f))
            return;
        Undo(f);
        ModLog.Write(f.Context.Mod.Id, $"api: {Short(f)} gone: what it gave undone");
    }

    private static void Undo(FileState f)
    {
        for (int i = f.Undo.Count - 1; i >= 0; i--)
        {
            try { f.Undo[i](); }
            catch (Exception ex) { ModLog.Error(f.Context.Mod, $"api: undoing {Short(f)}", ex); }
        }
        f.Undo.Clear();
    }

    private static string Short(FileState f) => Path.GetRelativePath(f.Context.Folder, f.Path);

    // ---- applying a file ----

    private static void Apply(ModContext ctx, string path)
    {
        if (!s_files.TryGetValue(path, out var f))
            s_files[path] = f = new FileState { Context = ctx, Path = path };
        Undo(f);
        f.Problems.Clear();
        JsonObject root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })?.AsObject()
                ?? throw new FormatException("not a JSON object");
        }
        catch (Exception ex)
        {
            Problem(f, $"cannot be read: {ex.Message}");
            Done(f, 0);
            return;
        }
        int entries = 0;
        foreach (var (section, node) in root.OrderBy(s => s.Key switch { "statuses" => 0, "traits" => 1, "enemies" => 2, "breeds" => 3, "scorings" => 4, "waves" => 5, "roomTypes" => 6, "rooms" => 7, _ => 8 }))   // (the others may name them)
        {
            try
            {
                entries += section switch
                {
                    "enemies" => Each(f, node, "enemies", (k, v) => Enemy(f, k, v)),
                    "statuses" => Each(f, node, "statuses", (k, v) => StatusEntry(f, k, v)),
                    "traits" => Each(f, node, "traits", (k, v) => TraitEntry(f, k, v)),
                    "breeds" => Each(f, node, "breeds", (k, v) => BreedEntry(f, k, v)),
                    "scorings" => Each(f, node, "scorings", (k, v) => ScoringEntry(f, k, v)),
                    "waves" => Each(f, node, "waves", (k, v) => WavesEntry(f, k, v)),
                    "roomTypes" => Each(f, node, "roomTypes", (k, v) => RoomTypeEntry(f, k, v)),
                    "rooms" => Each(f, node, "rooms", (k, v) => RoomEntry(f, k, v)),
                    "types" => Each(f, node, "types", (k, v) => TypeEntry(f, k, v)),
                    "spawns" => Spawns(f, node),
                    "maps" => Maps(f, node),
                    "texts" => Each(f, node, "texts", (k, v) => TextEntry(f, k, v)),
                    "engineTexts" => Each(f, node, "engineTexts", (k, v) => EngineTextEntry(f, k, v)),
                    "palettes" => Each(f, node, "palettes", (k, v) => PaletteEntry(f, k, v)),
                    "sheets" => Each(f, node, "sheets", (k, v) => SheetEntry(f, k, v)),
                    _ => throw new FormatException($"unknown section \"{section}\" (statuses, traits, enemies, breeds, scorings, waves, roomTypes, rooms, types, spawns, maps, texts, engineTexts, palettes, sheets)"),
                };
            }
            catch (Exception ex) { Problem(f, $"{section}: {ex.Message}"); }
        }
        Done(f, entries);
    }

    private static void Done(FileState f, int entries)
    {
        if (f.Problems.Count == 0)
            ModLog.Write(f.Context.Mod.Id, $"api: {Short(f)} applied ({entries} entries)");
        try { Applied.Raise(new DefinitionsArgs(f.Path, f.Problems.ToList())); }
        catch (Exception ex) { ModLog.Error(f.Context.Mod, "api: Definitions.Applied", ex); }
    }

    private static void Problem(FileState f, string what)
    {
        f.Problems.Add(what);
        ModLog.Write(f.Context.Mod.Id, ModLogLevel.Error, $"api: {Short(f)}: {what}");
    }

    // An object's entries one by one: a bad one is told and skipped, the others applied.
    private static int Each(FileState f, JsonNode node, string section, Action<string, JsonNode> entry)
    {
        int n = 0;
        foreach (var (k, v) in node.AsObject())
        {
            try
            {
                entry(k, v);
                n++;
            }
            catch (Exception ex) { Problem(f, $"{section}.{k}: {ex.Message}"); }
        }
        return n;
    }

    // ---- enemies: a mod's new sprite types ----

    private static void Enemy(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var key = (f.Context.Mod.Id, id);
        if (!s_enemies.TryGetValue(key, out var type))
        {
            s_enemies[key] = type = new JsonEnemyType(id);
            ModSpriteRunner.Instance.Register(f.Context.Mod, type);
        }
        type.HealthValue = Int(o["health"], 4);
        type.Damage = Int(o["contactDamage"], 1);
        type.Rules = o["rulesFrom"] == null ? (byte)0x8f : (byte)Id<SpriteId>(o["rulesFrom"]);
        type.Shape = o["hitBoxShape"] is { } shape ? Id<HitBoxShape>(shape) : (HitBoxShape?)null;
        type.OwnBody = o["body"] is { } body ? BodyOf(body) : null;
        type.Away = Bool(o["staysOffScreen"], false);
        var actorType = Game.ModTypes.Of(type);
        if (o["look"] is { } look)
            SetLook(f, actorType, Look(f, look));
        if (o["behavior"] is { } b)
            SetBehavior(f, actorType, Behavior(f, b));
    }

    private static Box BodyOf(JsonNode v) => v is JsonArray { Count: 4 } b
        ? new Box(Int(b[0]), Int(b[1]), Int(b[2]), Int(b[3]))
        : throw new FormatException("\"body\" is [x, y, width, height], from the sprite's place");

    /// <summary>A sprite type of a JSON file: its numbers from the file, its behavior and look the API's.</summary>
    private sealed class JsonEnemyType : ModSpriteType
    {
        private readonly string _id;
        public int HealthValue = 4, Damage = 1;
        public HitBoxShape? Shape;
        public Box? OwnBody;
        public byte Rules = 0x8f;
        public bool Away;

        public JsonEnemyType(string id) => _id = id;

        public override string Id => _id;
        public override int Health => HealthValue;
        public override int ContactDamage => Damage;
        public override SpriteId RulesFrom => (SpriteId)Rules;
        public override HitBoxShape? HitBoxShape => Shape;
        public override Box? Body => OwnBody;
        public override bool StaysOffScreen => Away;

        // with no behavior: it stays, it hurts and is hurt as the game's
        public override void Update(Sprite sprite) => sprite.CheckContactWithLink();
    }

    // ---- types: the game's (by name), the ancillas', the mods' ----

    private static void TypeEntry(FileState f, string name, JsonNode v)
    {
        var type = FindType(f, name);
        var o = v.AsObject();
        if (type is SpriteType st)
        {
            if (o["health"] is { } h)
            {
                int before = st.Health;
                st.Health = Int(h);
                f.Undo.Add(() => st.Health = before);
            }
            if (o["contactDamage"] is { } d)
            {
                int before = st.ContactDamage;
                st.ContactDamage = Int(d);
                f.Undo.Add(() => st.ContactDamage = before);
            }
        }
        else if (o["health"] != null || o["contactDamage"] != null)
            throw new FormatException("health and contactDamage are for the game's sprite types (a mod's: its \"enemies\" entry)");
        if (o["traits"] is { } traits)
        {
            var creature = type as CreatureType ?? throw new FormatException("only sprites have traits");
            foreach (var t in TraitsOf(f, traits).Where(t => !creature.Traits.Contains(t)))
            {
                creature.Traits.Add(t);
                f.Undo.Add(() => creature.Traits.Remove(t));
            }
        }
        if (o["look"] is { } look)
            SetLook(f, type, Look(f, look));
        if (o["behavior"] is { } b)
            SetBehavior(f, type, Behavior(f, b));
    }

    // ---- traits, and the creatures made of them ----

    private static readonly Dictionary<(string Mod, string Id), Trait> s_traits = new();
    private static readonly Dictionary<(string Mod, string Id), Breed> s_breeds = new();

    // (the same trait again when the file is read again: what has it keeps it)
    private static void TraitEntry(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var key = (f.Context.Mod.Id, id);
        if (!s_traits.TryGetValue(key, out var t))
            s_traits[key] = t = f.Context.AddTrait(id);
        t.Name = (string)o["name"] ?? id;
        (t.Health, t.Speed, t.Damage, t.Scale) = (Number(o["health"], 1), Number(o["speed"], 1), Number(o["damage"], 1), Number(o["scale"], 1));
        t.Hover = Int(o["hover"], 0);
        t.PrizePack = o["prizePack"] is { } p ? Int(p) : null;
        (t.Gives, t.Takes) = (AbilitiesOf(o["gives"]), AbilitiesOf(o["takes"]));
        t.Color = o["tint"] is { } c ? Trait.Tint(Color(c), Number(o["tintStrength"], 0.75)) : null;
        t.Shoots = o["shoots"] is { } s ? ShotOf(f, (string)s) : null;
        (t.ShootEvery, t.ShootSpeed, t.ShootRange) = (Int(o["shootEvery"], 120), Int(o["shootSpeed"], 24), Int(o["shootRange"], 160));
        (t.RushSpeed, t.RushRange, t.RushWindup, t.RushRest) = (Int(o["rushSpeed"], 0), Int(o["rushRange"], 112), Int(o["rushWindup"], 18), Int(o["rushRest"], 90));
        t.Shield = FlagsOf<ShieldSides>(o["shield"], default);
        t.ShieldStops = FlagsOf(o["shieldStops"], new Trait(null, "x").ShieldStops);
        t.ShieldBreaks = FlagsOf<BlowKind>(o["shieldBreaks"], default);
        t.ShowsShield = (bool?)o["showsShield"] ?? true;
        t.Summons = o["summons"] is { } summons ? KindOf(f, (string)summons) : null;
        (t.SummonEvery, t.SummonMost, t.SummonRange) = (Int(o["summonEvery"], 240), Int(o["summonMost"], 3), Int(o["summonRange"], 160));
        (t.SummonedGoWithIt, t.SummonedCount) = ((bool?)o["summonedGoWithIt"] ?? true, (bool?)o["summonedCount"] ?? false);
        (t.SplitsInto, t.SplitsAs) = (Int(o["splitsInto"], 0), o["splitsAs"] is { } parts ? KindOf(f, (string)parts) : null);
        (t.BurstDamage, t.BurstRange, t.TakesMagic, t.TakesRupees) = (Int(o["burstDamage"], 0), Int(o["burstRange"], 40), Int(o["takesMagic"], 0), Int(o["takesRupees"], 0));
        Array.Clear(t.Resists);
        t.ForgetEffects();
        foreach (var (effect, frames) in o["inflicts"] as JsonObject ?? new JsonObject())
            t.Inflict(StatusOf(f, effect), frames == null ? null : Int(frames));
        foreach (var (weapon, times) in o["against"] as JsonObject ?? new JsonObject())
            _ = weapon.ToLowerInvariant() switch
            {
                "sword" => t.AgainstSword(Number(times, 1)),
                "hammer" => t.AgainstHammer(Number(times, 1)),
                "thrown" => t.AgainstThrown(Number(times, 1)),
                _ when Enum.TryParse<Weapon>(weapon, true, out var w) => t.Against(w, Number(times, 1)),
                _ when ElementOf(f, weapon) is { } element => t.Against(element, Number(times, 1)),
                _ => t.Against(StatusOf(f, weapon, "no weapon, element or effect"), Number(times, 1)),
            };
        t.Includes.Clear();
        foreach (var other in TraitsOf(f, o["includes"]))
            t.Includes.Add(other);
    }

    // "Front", ["Front", "Back"]
    private static T FlagsOf<T>(JsonNode v, T otherwise) where T : struct, Enum
    {
        if (v == null)
            return otherwise;
        string text = v is JsonArray list ? string.Join(",", list.Select(x => (string)x)) : (string)v;
        return Enum.TryParse<T>(text, true, out var flags) ? flags : throw new FormatException($"\"{text}\" is no {typeof(T).Name}: {string.Join(", ", Enum.GetNames<T>())}");
    }

    private static readonly Dictionary<(string Mod, string Id), StatusEffect> s_statuses = new();

    private static void StatusEntry(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var key = (f.Context.Mod.Id, id);
        if (!s_statuses.TryGetValue(key, out var e))
            s_statuses[key] = e = f.Context.AddStatus(id);
        e.Name = (string)o["name"] ?? id;
        e.Element = o["element"] is { } of ? ElementOf(f, (string)of) ?? throw new FormatException($"no element \"{(string)of}\"") : null;
        (e.Duration, e.Rest, e.MaxStacks) = (Int(o["duration"], 180), Int(o["rest"], 0), Int(o["maxStacks"], 1));
        e.DurationOnLink = o["durationOnLink"] is { } d ? Int(d) : null;
        (e.Every, e.Damage, e.DamageOnLink) = (Int(o["every"], 0), Int(o["damage"], 0), Int(o["damageOnLink"], 0));
        (e.Speed, e.Harm) = (Number(o["speed"], 1), Number(o["harm"], 1));
        (e.Kills, e.Holds, e.HoldsBosses) = ((bool?)o["kills"] ?? true, (bool?)o["holds"] ?? false, (bool?)o["holdsBosses"] ?? false);
        (e.HoldEvery, e.HoldFrames) = (Int(o["holdEvery"], 0), Int(o["holdFrames"], 0));
        e.Color = o["tint"] is { } c ? Trait.Tint(Color(c), Number(o["tintStrength"], 0.6)) : null;
        e.PutsOut.Clear();
        foreach (var other in o["putsOut"] as JsonArray ?? new JsonArray())
            e.PutsOut.Add(StatusOf(f, (string)other));
    }

    private static StatusEffect StatusOf(FileState f, string name, string none = "no effect") =>
        Game.Statuses.Find($"{f.Context.Mod.Id}.{name}") ?? Game.Statuses.Find(name) ?? throw new FormatException($"{none} \"{name}\"");

    private static Element ElementOf(FileState f, string name) => Game.Elements.Find($"{f.Context.Mod.Id}.{name}") ?? Game.Elements.Find(name);

    private static void BreedEntry(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var type = FindType(f, (string)o["type"] ?? throw new FormatException("a breed needs \"type\"")) as CreatureType
            ?? throw new FormatException("a breed's type must be a sprite type");
        var traits = TraitsOf(f, o["traits"]);
        var key = (f.Context.Mod.Id, id);
        if (!s_breeds.TryGetValue(key, out var b))
            s_breeds[key] = b = f.Context.AddBreed(id, type);
        (b.Type, b.Name) = (type, (string)o["name"]);
        b.Traits.Clear();
        foreach (var t in traits)
            b.Traits.Add(t);
        b.Behavior = o["behavior"] is { } own ? Behavior(f, own) : null;
        b.Look = o["look"] is { } look ? Look(f, look) : null;
    }

    // ---- fights in waves, and the kinds of rooms

    private static readonly Dictionary<(string Mod, string Id), WaveSet> s_waves = new();
    private static readonly Dictionary<(string Mod, string Id), RoomType> s_roomTypes = new();

    private static void WavesEntry(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var list = new List<Wave>();
        foreach (var node in o["list"] as JsonArray ?? new JsonArray())
        {
            var its = node.AsObject();
            var wave = new Wave
            {
                Name = (string)its["name"], Rest = Maybe(its["rest"]), MaxAtOnce = Maybe(its["atOnce"]), Every = Maybe(its["every"]), TimeLimit = Maybe(its["timeLimit"]),
                Where = its["where"] is { } w ? WhereOf(w) : null, Behavior = its["behavior"] is { } b ? Behavior(f, b) : null,
            };
            foreach (var g in its["enemies"] as JsonArray ?? throw new FormatException("a wave needs \"enemies\": [ ... ]"))
                wave.With(KindOf(f, g), Int(g["count"], 1), TraitsOf(f, g["traits"]).ToArray());
            list.Add(wave);
        }
        WaveBudget budget = null;
        if (o["budget"] is JsonObject money)
        {
            budget = new WaveBudget(Int(money["points"], 6), Int(money["grow"], 3)) { MaxCount = Int(money["maxCount"], 40) };
            foreach (var c in money["choices"] as JsonArray ?? throw new FormatException("a budget needs \"choices\": [ ... ]"))
                budget.Choice(KindOf(f, c), Int(c["cost"], 1), Int(c["fromWave"], 1), Int(c["weight"], 1), TraitsOf(f, c["traits"]).ToArray());
        }
        if (list.Count == 0 && budget == null)
            throw new FormatException("waves need a \"list\" or a \"budget\"");
        var where = o["where"] is { } at ? WhereOf(at) : WavePlaces.Anywhere();
        var behavior = o["behavior"] is { } mind ? Behavior(f, mind) : null;
        var scoring = ScoringOf(f, o["scoring"]);
        var key = (f.Context.Mod.Id, id);
        if (!s_waves.TryGetValue(key, out var set))
            s_waves[key] = set = f.Context.AddWaves(id);
        (set.Name, set.Rest, set.MaxAtOnce, set.Every, set.Warning) = ((string)o["name"] ?? id, Int(o["rest"], 120), Int(o["atOnce"], 8), Int(o["every"], 15), Int(o["warning"], 40));
        (set.TimeLimit, set.Total, set.InOrder, set.Where, set.Behavior, set.Budget) = (Maybe(o["timeLimit"]), Maybe(o["total"]), Bool(o["inOrder"], false), where, behavior, budget);
        set.Scoring = scoring;
        set.List.Clear();
        foreach (var w in list)
            set.List.Add(w);
    }

    private static readonly Dictionary<(string Mod, string Id), Scoring> s_scorings = new();

    private static Scoring ScoringOf(FileState f, JsonNode v) => v == null ? null
        : Game.Scorings.Find($"{f.Context.Mod.Id}.{(string)v}") ?? Game.Scorings.Find((string)v) ?? throw new FormatException($"no scoring \"{(string)v}\"");

    // "rules": [ { "time": 60, "last": 180, "points": 2000 }, { "hits": 250 }, "accuracy", { "combo": 10 } ], "grades": { "S": 90, "A": 75 }
    private static void ScoringEntry(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var rules = (o["rules"] as JsonArray ?? new JsonArray()).Select(RuleOf).ToList();
        var grades = (o["grades"] as JsonObject)?.Select(g => new ScoreGrade(g.Key, (double)g.Value / 100)).ToList();
        var key = (f.Context.Mod.Id, id);
        if (!s_scorings.TryGetValue(key, out var scoring))
            s_scorings[key] = scoring = f.Context.AddScoring(id);
        var plain = new Scoring(f.Context.Mod, id);
        (scoring.Name, scoring.ComboTime, scoring.HurtEndsCombo) = ((string)o["name"] ?? id, Int(o["comboTime"], plain.ComboTime), Bool(o["hurtEndsCombo"], true));
        scoring.Rules.Clear();
        foreach (var r in rules)
            scoring.Rules.Add(r);
        scoring.Grades.Clear();
        foreach (var g in grades ?? plain.Grades)
            scoring.Grades.Add(g);
    }

    private static ScoreRule RuleOf(JsonNode v)
    {
        var o = v as JsonObject ?? new JsonObject { [(string)v] = null };
        var (kind, n) = o.FirstOrDefault(x => x.Key is not ("points" or "last" or "name"));   // (in any order)
        int? points = Maybe(o["points"]);
        double? last = o["last"] is { } l ? (double)l : null;
        var rule = kind switch
        {
            "time" => ScoreRule.Time(n == null ? 60 : (double)n, last, points ?? 2000),
            "hits" => ScoreRule.Hits(points ?? 2000, Int(n, 250)),
            "damage" => ScoreRule.Damage(points ?? 2000, Int(n, 200)),
            "accuracy" => ScoreRule.Accuracy(points ?? 1500),
            "combo" => ScoreRule.Combo(Int(n, 10), points ?? 1500),
            "blocks" => ScoreRule.Blocks(Int(n, 5), points ?? 500),
            "variety" => ScoreRule.Variety(Int(n, 4), points ?? 1000),
            "beaten" => ScoreRule.Beaten(Int(n, 10), points ?? 1000),
            _ => throw new FormatException($"no rule \"{kind}\" (time, hits, damage, accuracy, combo, blocks, variety, beaten)"),
        };
        rule.Name = (string)o["name"] ?? rule.Name;
        return rule;
    }

    private static int? Maybe(JsonNode v) => v == null ? null : Int(v);

    private static ICreatureKind KindOf(FileState f, JsonNode v) => FindKind(f, (string)v["type"] ?? throw new FormatException("who comes needs \"type\""));

    // "anywhere", { "anywhere": 64 }, { "around": 88 }, { "at": [[120, 140], ...] }
    private static WavePlaces WhereOf(JsonNode v)
    {
        var o = v as JsonObject ?? new JsonObject { [(string)v] = null };
        if (o.Count != 1)
            throw new FormatException("\"where\" is one of anywhere, around, at");
        var (kind, n) = o.First();
        return kind switch
        {
            "anywhere" => WavePlaces.Anywhere(Int(n, 64)),
            "around" => WavePlaces.Around(Int(n, 88)),
            "at" => WavePlaces.At((n as JsonArray ?? throw new FormatException("\"at\" is a list of [x, y]")).Select(p => (Int(p.AsArray()[0]), Int(p.AsArray()[1]))).ToArray()),
            _ => throw new FormatException($"no place \"{kind}\" (anywhere, around, at)"),
        };
    }

    private static void RoomTypeEntry(FileState f, string id, JsonNode v)
    {
        var o = v.AsObject();
        var with = (o["with"] as JsonArray ?? throw new FormatException("a room type needs \"with\": [ ... ], what it is made of")).Select(x => RoomTypeOf(f, x)).ToList();
        var key = (f.Context.Mod.Id, id);
        if (!s_roomTypes.TryGetValue(key, out var type))
            s_roomTypes[key] = type = f.Context.AddRoomType(id);
        if (with.Any(w => w.Type == type || w.Type.All().Contains(type)))
            throw new FormatException("a type cannot come with itself");
        (type.Name, type.ShutsDoors, type.HidesChests) = ((string)o["name"] ?? id, Bool(o["shutsDoors"], false), Bool(o["hidesChests"], false));
        type.Included.Clear();
        type.Included.AddRange(with);
    }

    // "survive", or { "type": "survive", "seconds": 30 }
    private static (RoomType Type, RoomValues Settings) RoomTypeOf(FileState f, JsonNode v)
    {
        var o = v as JsonObject ?? new JsonObject { ["type"] = (string)v };
        string name = (string)o["type"] ?? throw new FormatException("a room's type needs \"type\"");
        var type = Game.RoomTypes.Find($"{f.Context.Mod.Id}.{name}") ?? Game.RoomTypes.Find(name) ?? throw new FormatException($"no room type \"{name}\"");
        var settings = new RoomValues();
        foreach (var (k, x) in o)
            if (k != "type")
                settings.Set(k, k == "waves" && x is JsonValue ? JsonValue.Create(WavesId((string)x)) : x);
        return (type, settings);

        // (this mod's, even when the file they are in is read later)
        string WavesId(string its) => Game.Waves.Find($"{f.Context.Mod.Id}.{its}") is { } mine ? mine.FullId : its.Contains('.') ? its : $"{f.Context.Mod.Id}.{its}";
    }

    private static void RoomEntry(FileState f, string room, JsonNode v)
    {
        var o = v.AsObject();
        var list = Game.World.Rooms[Id<RoomId>(JsonValue.Create(room))].Types;
        var types = (o["types"] as JsonArray ?? throw new FormatException("a room needs \"types\": [ ... ]")).Select(x => RoomTypeOf(f, x)).ToList();
        var place = Game.World.Rooms[Id<RoomId>(JsonValue.Create(room))];
        var scoring = ScoringOf(f, o["scoring"]);
        var before = (list.Entries.ToList(), list.Once, list.WhenLost, place.Scoring);
        place.Scoring = scoring;
        list.Clear();
        foreach (var (type, settings) in types)
            list.Add(type, settings);
        (list.Once, list.WhenLost) = (Bool(o["once"], false), Bool(o["staysLost"], false) ? RoomLoss.StayLost : RoomLoss.StartOver);
        f.Undo.Add(() =>
        {
            list.Clear();
            foreach (var (type, settings) in before.Item1)
                list.Add(type, settings);
            (list.Once, list.WhenLost, place.Scoring) = (before.Once, before.WhenLost, before.Scoring);
        });
    }

    private static List<Trait> TraitsOf(FileState f, JsonNode v) => (v as JsonArray ?? new JsonArray()).Select(x =>
        Game.Traits.Find($"{f.Context.Mod.Id}.{(string)x}") ?? Game.Traits.Find((string)x) ?? throw new FormatException($"no trait \"{(string)x}\"")).ToList();

    private static Abilities AbilitiesOf(JsonNode v) => (v as JsonArray ?? new JsonArray()).Select(x =>
        Enum.TryParse<Abilities>((string)x, true, out var a) ? a : throw new FormatException($"no ability \"{(string)x}\"")).Aggregate(Abilities.None, (a, b) => a | b);

    private static Shot ShotOf(FileState f, string name) => name.ToLowerInvariant() switch
    {
        "fireball" => Shot.Fireball,
        "bone" => Shot.Bone,
        _ => FindType(f, name) as CreatureType ?? throw new FormatException("what is shot must be a sprite type"),
    };

    // What can be put in the world: a type, or a breed.
    private static ICreatureKind FindKind(FileState f, string name) =>
        Game.Breeds.Find($"{f.Context.Mod.Id}.{name}") ?? Game.Breeds.Find(name) ?? (ICreatureKind)(FindType(f, name) as CreatureType)
            ?? throw new FormatException($"{name} cannot be spawned (a sprite type or a breed)");

    private static double Number(JsonNode v, double otherwise) =>
        v == null ? otherwise : v is JsonValue j && j.TryGetValue<double>(out double d) ? d : throw new FormatException($"not a number: {v.ToJsonString()}");

    private static ActorType FindType(FileState f, string name)
    {
        if (Game.Sprites.Find(name) is { } s)
            return s;
        if (Game.Ancillas.Find(name) is { } a)
            return a;
        if (Game.ModTypes.Find(name) is { } m || Game.ModTypes.Find($"{f.Context.Mod.Id}.{name}") is { } m2 && (m = m2) != null)
            return m;
        throw new FormatException($"no type \"{name}\" (a game sprite's or ancilla's name, a mod's full id, or this mod's enemy)");
    }

    private static void SetLook(FileState f, ActorType type, ILook look)
    {
        var before = type.Look;
        type.Look = look;
        f.Undo.Add(() => type.Look = before);
    }

    private static void SetBehavior(FileState f, ActorType type, IBehavior b)
    {
        var before = type.Behavior;
        type.Behavior = b;
        f.Undo.Add(() => type.Behavior = before);
    }

    private static Look Look(FileState f, JsonNode v)
    {
        var o = v.AsObject();
        string image = (string)o["image"] ?? throw new FormatException("a look needs \"image\"");
        string path = f.Context.PathOf(image);
        if (!File.Exists(path))
            throw new FormatException($"no picture {image}");
        if (AsepriteFile.IsOne(path))
        {
            var file = AsepriteFile.Load(path);
            string tag = (string)o["tag"];
            if (tag != null && !file.Tags.Any(t => t.Name.StartsWith(tag, StringComparison.OrdinalIgnoreCase)))   // (or "walk" for "walk-down", "walk-up"...)
                throw new FormatException($"{image} has no tag \"{tag}\" (it has: {string.Join(", ", file.Tags.Select(t => t.Name))})");
            var its = file.Look(tag);
            its.Layers = (o["layers"] as JsonArray)?.Select(l => (string)l).ToArray();
            its.Shadow = Bool(o["shadow"], false);
            its.MirrorWhenFacingLeft = Bool(o["mirror"], false);
            its.OffsetX += Int(o["offsetX"], 0);
            its.OffsetY += Int(o["offsetY"], 0);
            return its;
        }
        int fw = Int(o["frameWidth"], 0), fh = Int(o["frameHeight"], fw);
        return new Look(ModImage.Load(path, fw, fh))
        {
            FrameTime = Int(o["frameTime"], 8),
            Frames = o["frames"] is JsonArray a ? a.Select(x => Int(x)).ToArray() : null,
            OffsetX = Int(o["offsetX"], 0),
            OffsetY = Int(o["offsetY"], 0),
            MirrorWhenFacingLeft = Bool(o["mirror"], false),
            Shadow = Bool(o["shadow"], false),
        };
    }

    // ---- behaviors: the ready ones by name ----

    private static IBehavior Behavior(FileState f, JsonNode v)
    {
        if (v is JsonValue s && s.TryGetValue<string>(out var name))
            return Behavior(f, new JsonObject { [name] = new JsonObject() });
        if (v is JsonArray all)
            return Behaviors.All(all.Select(x => Behavior(f, x)).ToArray());
        var o = v.AsObject();
        if (o.Count != 1)
            throw new FormatException("a behavior is one name with its numbers: { \"chase\": { \"speed\": 16 } }");
        var (kind, node) = o.First();
        var p = node as JsonObject ?? new JsonObject();
        MoveBehavior Look(MoveBehavior m) { m.GameLook = Bool(p["gameLook"], true); return m; }
        return kind switch
        {
            "original" => Behaviors.Original,
            "still" => Look(Behaviors.Still()),
            "chase" => Look(Behaviors.Chase(Int(p["speed"], 16))),
            "hunt" => Look(Behaviors.Hunt(Int(p["speed"], 16), null, Int(p["reach"], 512))),
            "flee" => Look(Behaviors.Flee(Int(p["speed"], 16))),
            "keepDistance" => Look(Behaviors.KeepDistance(Int(p["min"], 48), Int(p["max"], 96), Int(p["speed"], 16))),
            "wander" => Look(Behaviors.Wander(Int(p["speed"], 8), Int(p["radius"], 64), Int(p["turnEvery"], 60))),
            "patrol" => Look(Behaviors.Patrol(Int(p["speed"], 16), Bool(p["loop"], true),
                (p["points"] as JsonArray ?? throw new FormatException("patrol needs \"points\": [[x, y], ...]"))
                    .Select(pt => (Int(pt.AsArray()[0]), Int(pt.AsArray()[1]))).ToArray())),
            "shoot" => Behaviors.Shoot(FindType(f, (string)p["type"] ?? throw new FormatException("shoot needs \"type\"")) as CreatureType
                    ?? throw new FormatException("shoot's type must be a sprite type"),
                Int(p["every"], 60), Int(p["speed"], 24), Int(p["range"], 0)),
            "all" => Behaviors.All((p["parts"] as JsonArray ?? throw new FormatException("all needs \"parts\": [ ... ]")).Select(x => Behavior(f, x)).ToArray()),
            "near" => Behaviors.Near(Int(p["range"], 64), Behavior(f, p["near"] ?? throw new FormatException("near needs \"near\"")),
                p["far"] is { } far ? Behavior(f, far) : null),
            _ => throw new FormatException($"no behavior \"{kind}\" (original, still, chase, hunt, flee, keepDistance, wander, patrol, shoot, all, near)"),
        };
    }

    // ---- spawns: actors put in a place each time Link comes in ----

    private static int Spawns(FileState f, JsonNode node)
    {
        var list = new List<(IPlace Place, ICreatureKind Kind, Trait[] Traits, int X, int Y)>();
        int i = 0;
        foreach (var v in node.AsArray())
        {
            try
            {
                var o = v.AsObject();
                IPlace place = o["room"] is { } r ? Game.World.Rooms[Id<RoomId>(r)]
                    : o["area"] is { } a ? Game.World.Areas[Id<AreaId>(a)]
                    : throw new FormatException("a spawn needs \"room\" or \"area\"");
                var kind = FindKind(f, (string)o["type"] ?? throw new FormatException("a spawn needs \"type\""));
                list.Add((place, kind, TraitsOf(f, o["traits"]).ToArray(), Int(o["x"]), Int(o["y"])));
            }
            catch (Exception ex) { Problem(f, $"spawns[{i}]: {ex.Message}"); }
            i++;
        }
        void Enter(IPlace here)
        {
            if (ModHooks.SpritesAreBack)
                return;
            foreach (var (place, kind, traits, x, y) in list)
            {
                if (place != here)
                    continue;
                var (wx, wy) = place is Room room ? (room.WorldX(x), room.WorldY(y)) : AreaOrigin((Area)place, x, y);
                kind.Spawn(wx, wy)?.Traits.Add(traits);
            }
        }
        var rooms = EventHub.Instance.World.RoomReady.Subscribe(e => Enter(e.Room));
        var areas = EventHub.Instance.World.AreaEntered.Subscribe(e => Enter(e.Area));
        f.Undo.Add(() => { rooms.Dispose(); areas.Dispose(); });
        return list.Count;
    }

    // ---- maps: Tiled's, put in a room or an area ----

    private static int Maps(FileState f, JsonNode node)
    {
        int n = 0, i = 0;
        foreach (var v in node.AsArray())
        {
            try
            {
                var o = v.AsObject();
                string file = (string)o["file"] ?? throw new FormatException("a map needs \"file\"");
                if (!File.Exists(f.Context.PathOf(file)))
                    throw new FormatException($"no map {file}");
                var map = f.Context.LoadTiledMap(file);
                int x = Int(o["x"], 0), y = Int(o["y"], 0);
                TiledPlace place;
                if (o["room"] is { } r)
                    place = map.PutInRoom(Id<RoomId>(r), x, y);
                else if (o["area"] is { } a)
                {
                    var area = Game.World.Areas[Id<AreaId>(a)];
                    var (wx, wy) = AreaOrigin(area, x, y);
                    place = map.PutOutdoors(null, wx, wy, area.IsDarkWorld);
                }
                else
                    throw new FormatException("a map needs \"room\" or \"area\"");
                f.Undo.Add(place.Remove);
                n++;
            }
            catch (Exception ex) { Problem(f, $"maps[{i}]: {ex.Message}"); }
            i++;
        }
        return n;
    }

    // an area's pixel (x, y) in world pixels: the areas sit on a grid of 512-pixel cells, 8 a row
    internal static (int, int) AreaOrigin(Area area, int x, int y) => (((int)area.Id & 7) * 512 + x, (((int)area.Id & 0x3f) >> 3) * 512 + y);

    // ---- texts, engine texts ----

    private static void TextEntry(FileState f, string id, JsonNode v)
    {
        var m = Game.Texts.Find((int)Id<MessageId>(JsonValue.Create(id))) ?? throw new FormatException($"no message {id}");
        string before = m.IsChanged ? m.Text : null;
        m.Text = (string)v;
        f.Undo.Add(() => { if (before == null) m.Reset(); else m.Text = before; });
    }

    private static void EngineTextEntry(FileState f, string key, JsonNode v)
    {
        var t = Game.Texts.Engine.Find(key) ?? throw new FormatException($"no engine text \"{key}\"");
        string before = t.IsChanged ? t.Text : null;
        t.Text = (string)v;
        f.Undo.Add(() => { if (before == null) t.Reset(); else t.Text = before; });
    }

    // ---- graphics ----

    private static void PaletteEntry(FileState f, string name, JsonNode v)
    {
        var p = Game.Graphics.Palettes.Find(name) ?? throw new FormatException($"no palette \"{name}\"");
        foreach (var (k, c) in v.AsObject())
        {
            int i = Int(JsonValue.Create(k));
            uint before = p[i];
            bool wasChanged = p.IsChanged;
            p[i] = Color(c);
            f.Undo.Add(() => { if (!wasChanged) p.Reset(); else p[i] = before; });
        }
    }

    private static void SheetEntry(FileState f, string name, JsonNode v)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || parts[0] is not ("sprite" or "background"))
            throw new FormatException("a sheet is named \"sprite Moldorm\" or \"background KakarikoArea1\"");
        IReadOnlyList<GraphicsSheet> list = parts[0] == "sprite" ? Game.Graphics.SpriteSheets : Game.Graphics.BackgroundSheets;
        int n = parts[0] == "sprite" ? (int)Id<SpriteSheetId>(JsonValue.Create(parts[1])) : (int)Id<BackgroundSheetId>(JsonValue.Create(parts[1]));
        if (n < 0 || n >= list.Count)
            throw new FormatException($"no {name}");
        var sheet = list[n];
        var o = v.AsObject();
        string image = (string)o["image"] ?? throw new FormatException("a sheet needs \"image\"");
        string path = f.Context.PathOf(image);
        if (!File.Exists(path))
            throw new FormatException($"no picture {image}");
        var colors = (o["colors"] as JsonArray ?? throw new FormatException("a sheet needs \"colors\": 8 (or 4) colors, the first unused"))
            .Select(Color).ToArray();
        byte[] before = sheet.IsChanged ? sheet.Raw : null;
        sheet.Replace(ModImage.Load(path), colors);
        f.Undo.Add(() => { if (before == null) sheet.Reset(); else sheet.ReplaceRaw(before); });
    }

    // ---- values ----

    private static int Int(JsonNode v, int otherwise) => v == null ? otherwise : Int(v);

    // One of the API's names ("LinksHouse", "Octorok") or a number.
    private static T Id<T>(JsonNode v) where T : struct, Enum =>
        v is JsonValue j && j.TryGetValue<string>(out var s) && s.Trim() is { Length: > 0 } t && !char.IsDigit(t[0]) && Enum.TryParse<T>(t, true, out var e)
            ? e : (T)Enum.ToObject(typeof(T), Int(v));

    private static int Int(JsonNode v)
    {
        if (v is JsonValue j)
        {
            if (j.TryGetValue<int>(out int i)) return i;
            if (j.TryGetValue<string>(out var s))
            {
                s = s.Trim();
                if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && int.TryParse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out i)) return i;
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) return i;
            }
        }
        throw new FormatException($"not a number: {v?.ToJsonString() ?? "nothing"}");
    }

    private static bool Bool(JsonNode v, bool otherwise) =>
        v == null ? otherwise : v is JsonValue j && j.TryGetValue<bool>(out bool b) ? b : throw new FormatException($"not true / false: {v.ToJsonString()}");

    // "#RRGGBB", "#RRGGBBAA", or a number (0xAABBGGRR)
    private static uint Color(JsonNode v)
    {
        if (v is JsonValue j && j.TryGetValue<string>(out var s) && s.StartsWith('#') && (s.Length == 7 || s.Length == 9)
            && uint.TryParse(s[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint c))
        {
            uint r = c >> (s.Length == 9 ? 24 : 16) & 0xff, g = c >> (s.Length == 9 ? 16 : 8) & 0xff, b = c >> (s.Length == 9 ? 8 : 0) & 0xff;
            uint a = s.Length == 9 ? c & 0xff : 0xff;
            return a << 24 | b << 16 | g << 8 | r;
        }
        return (uint)Int(v);
    }
}
