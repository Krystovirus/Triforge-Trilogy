using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.RomData;

namespace Triforge.Launcher.Model;

/// <summary>
/// The game's data, made from the player's own ROM (nothing of the game comes with Triforge). Each profile names its
/// ROM (profile.json's rom: its SHA-1), so profiles may play different versions of the game. Each ROM added is kept
/// once for all profiles in LauncherData\roms\&lt;SHA-1&gt;\: rom.sfc (the player's file), rom.json (which version) and
/// the data the game reads, zelda3_assets.dat (Triforge.RomData, made once; again from rom.sfc when Triforge makes it
/// another way), and for a version that is not the USA's zelda3_assets.tables beside it (its own tables of the game's
/// code, VersionTables). The game is given it with --assets.
/// A game data may also be made with one of the launcher's tools (Tools: the Map Editor): a whole copy of another game
/// data (its data file and tables), under a name of its own, changed by the tool and played as any other (the engine
/// and the mods read it as they read the original). It has an id of its own in place of a ROM's SHA-1, no ROM, and is
/// never made again from a ROM (that would undo its changes).
/// </summary>
public static partial class GameData
{
    /// <summary>A ROM added: the game's data made from it.</summary>
    public sealed class Entry
    {
        public string Sha1 { get; set; }
        /// <summary>The player's name for it (shown where the data is chosen); by default its version's.</summary>
        public string Name { get; set; }
        /// <summary>The version, for the player (USA, Europe...).</summary>
        public string Label { get; set; }
        public string Language { get; set; }
        /// <summary>The game: null, A Link to the Past; else an NES one (ZeldaGameId), whose data is the player's ROM itself.</summary>
        public string Game { get; set; }
        /// <summary>An NES one whose tables are not where the USA's version has them (NesRom.AsIs): the remake cannot be made from it.</summary>
        public bool Moved { get; set; }
        /// <summary>The way its data was made (GameDataBuilder.Version).</summary>
        public int Builder { get; set; }
        /// <summary>Made with one of the launcher's tools (a copy of another game data, changed): never made again from a ROM.</summary>
        public bool Edited { get; set; }
        /// <summary>The game data it was made from (its id), for a tool's.</summary>
        public string Base { get; set; }
        public DateTime Added { get; set; }
        /// <summary>The patches the player put on the game to make it (GameData.Patches); null: none.</summary>
        public PatchInfo Patch { get; set; }

        /// <summary>Made for a profile from its list of patches (GameData.PatchList): not one of the player's own game data.</summary>
        public bool Own { get; set; }

        /// <summary>The own folder in a profile's saves of a hack or of another game (their game files are not the game's); null: A Link to the Past itself.</summary>
        internal string OwnSaves => IsNes ? NesRom.OwnSavesOf(Enum.TryParse<ZeldaGameId>(Game, out var id) ? id : default) : Hack?.OwnSaves;
        internal RomVersion Hack => RomVersions.Hacks.FirstOrDefault(v => v.Language == Language);

        // (a file added here that is no part of the game: named in SessionFingerprint's s_beside too, or two devices that have the same game refuse each other)
        internal string Folder => Path.Combine(RomsFolder, Sha1);
        [System.Text.Json.Serialization.JsonIgnore] public bool IsNes => Game != null;
        internal string DataPath => IsNes ? RomPath : Path.Combine(Folder, GameDataBuilder.FileName);
        internal string RomPath => Path.Combine(Folder, IsNes ? "rom.nes" : "rom.sfc");
        /// <summary>The ROM its patches were put on, kept with it.</summary>
        internal string OriginalPath => Path.Combine(Folder, "original.sfc");
        /// <summary>Its data is as Triforge makes it now (a tool's is never made again).</summary>
        internal bool Current => Edited || IsNes || (Patch != null ? Builder == GameDataBuilder.PatchedVersion : GameDataBuilder.IsCurrent(Builder, Language));
        internal long Bytes => File.Exists(DataPath) ? new FileInfo(DataPath).Length : 0;
        internal string Shown => string.IsNullOrWhiteSpace(Name) ? IsNes && Enum.TryParse<ZeldaGameId>(Game, out var game) ? DefaultName(game, Label) : DefaultName(Label) : Name;
        /// <summary>Its title screen filmed when it was added (GameInstall.FilmTitle): the picture of the profiles
        /// that have no clip of their own yet.</summary>
        internal string TitleClipPath => Path.Combine(Folder, "title.tfclip");
        /// <summary>What the home page draws its moving scene from (the game's Host/TitleView.cs), made with that clip; empty when its title is another.</summary>
        internal string TitleScenePath => Path.Combine(Folder, "title-scene.bin");
        /// <summary>The title is still to be filmed, or its scene to be read (not of a patched or changed game: its version's does).</summary>
        internal bool LacksTitle => !IsNes && (!File.Exists(TitleClipPath) || Patch == null && !Edited && !File.Exists(TitleScenePath));   // (the NES games have none)

        internal void Save() => File.WriteAllText(Path.Combine(Folder, "rom.json"), JsonSerializer.Serialize(this, Profile.Json));
    }

    /// <summary>The name a data gets at first: its version's, a hack's own.</summary>
    public static string DefaultName(string label) => RomVersions.Hacks.FirstOrDefault(v => v.Label == label)?.Hack ?? DefaultName(ZeldaGameId.LinkToThePast, label);
    private static string DefaultName(ZeldaGameId game, string label) => $"{NesRom.NameOf(game)} ({label})";

    public static string RomsFolder => Path.Combine(ProfileStore.LauncherFolder, "roms");

    /// <summary>A scene for the home page, of whichever game data has one; null: none.</summary>
    internal static string TitleScene => All().Select(e => e.TitleScenePath).FirstOrDefault(f => new FileInfo(f) is { Exists: true, Length: > 0 });

    private static readonly object s_lock = new();

    /// <summary>Every ROM added (those whose data can be had), the newest first.</summary>
    public static IReadOnlyList<Entry> All() => Entries().Where(e => !e.Own).ToList();

    /// <summary>How many were made for the profiles' patches.</summary>
    internal static int OwnCount => Entries().Count(e => e.Own);

    // The same with those made for the profiles' patches.
    private static List<Entry> Entries()
    {
        var list = new List<Entry>();
        if (!Directory.Exists(RomsFolder))
            return list;
        foreach (string dir in Directory.GetDirectories(RomsFolder))
        {
            var e = Read(Path.GetFileName(dir));
            if (e != null && (File.Exists(e.DataPath) || File.Exists(e.RomPath)))
                list.Add(e);
        }
        return list.OrderByDescending(e => e.Added).ToList();
    }

    public static Entry Find(string sha1) => string.IsNullOrEmpty(sha1) ? null : Entries().FirstOrDefault(e => string.Equals(e.Sha1, sha1, StringComparison.OrdinalIgnoreCase));

    private static Entry Read(string sha1)
    {
        try
        {
            string json = Path.Combine(RomsFolder, sha1, "rom.json");
            return File.Exists(json) ? JsonSerializer.Deserialize<Entry>(File.ReadAllText(json), Profile.Json) : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException) { return null; }
    }

    /// <summary>The ROM a profile plays, or null when it has none yet.</summary>
    public static Entry Of(Profile p) => Find(p.Rom) ?? MadeAgain(p);

    /// <summary>
    /// The data the game reads for that profile, made again first when Triforge now makes it another way; null when
    /// the profile has no ROM (the player chooses one).
    /// </summary>
    public static string DataFor(Profile p)
    {
        var e = Of(p);
        return e == null ? null : DataOf(e);
    }

    /// <summary>
    /// The A Link to the Past the remake of The Legend of Zelda plays on: one in that ROM's language if there is one, else the first; never
    /// a hack or a game changed in the editor. Null: none, or the profile plays another game (or a version of it that cannot be remade).
    /// </summary>
    public static Entry ForRemake(Profile p)
    {
        if (Of(p) is not { Game: nameof(ZeldaGameId.Zelda1), Moved: false } rom)
            return null;
        var playable = All().Where(e => !e.IsNes && !e.Edited && e.Hack == null && e.Patch == null).ToList();
        return playable.Find(e => e.Language == rom.Language) ?? playable.FirstOrDefault();
    }

    /// <summary>The data file of a game data, ready (made again first from its ROM when Triforge makes it another way).</summary>
    public static string DataOf(Entry e)
    {
        lock (s_lock)
        {
            if (File.Exists(e.DataPath) && e.Current)
                return e.DataPath;
            if (e.Own)
                return ProfileStore.All.FirstOrDefault(p => p.Rom == e.Sha1) is { } its && MadeAgain(its) is { } made ? made.DataPath : null;
            if (!File.Exists(e.RomPath) || e.Patch != null && !File.Exists(e.OriginalPath))
                return null;
            Make(e.Patch == null ? new Given(File.ReadAllBytes(e.RomPath)) : new Given(File.ReadAllBytes(e.RomPath), File.ReadAllBytes(e.OriginalPath), e.Patch.Names), null);
            return File.Exists(e.DataPath) ? e.DataPath : null;
        }
    }

    /// <summary>
    /// A new game data for a tool: a whole copy of <paramref name="baseId"/>'s (its data file and its tables), named
    /// <paramref name="name"/> (another game data's name: a number added), with an id of its own. The original stays
    /// as it is.
    /// </summary>
    public static Entry CreateFrom(string baseId, string name)
    {
        var b = Find(baseId) ?? throw new InvalidOperationException("This game data is no longer there.");
        if (b.IsNes)
            throw new InvalidOperationException("The GD Editor makes games from A Link to the Past.");
        string data = DataOf(b) ?? throw new InvalidOperationException("This game data could not be read.");
        lock (s_lock)
        {
            name = string.IsNullOrWhiteSpace(name) ? b.Shown : name.Trim();
            var names = All().Select(x => x.Shown).ToHashSet(StringComparer.OrdinalIgnoreCase);
            string free = name;
            for (int i = 2; names.Contains(free); i++) free = $"{name} ({i})";
            var e = new Entry
            {
                Sha1 = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(20)),
                Name = free, Label = b.Label, Language = b.Language, Builder = b.Edited || b.Patch != null ? b.Builder : GameDataBuilder.VersionOf(b.Language),
                Added = DateTime.Now, Edited = true, Base = b.Sha1,
            };
            Directory.CreateDirectory(e.Folder);
            File.Copy(data, e.DataPath + ".new", true);
            File.Move(e.DataPath + ".new", e.DataPath, true);
            string tables = Path.Combine(b.Folder, GameDataBuilder.TablesFileName);
            if (File.Exists(tables))
                File.Copy(tables, Path.Combine(e.Folder, GameDataBuilder.TablesFileName), true);
            if (File.Exists(b.TitleClipPath))
                File.Copy(b.TitleClipPath, e.TitleClipPath, true);
            // the map editor's events with commands, part of a changed game data (beside its zelda3_assets.dat)
            string events = Path.Combine(b.Folder, "zelda3_events.json");
            if (File.Exists(events))
                File.Copy(events, Path.Combine(e.Folder, "zelda3_events.json"), true);
            string database = Path.Combine(b.Folder, "zelda3_database.json");   // and its database's numbers
            if (File.Exists(database))
                File.Copy(database, Path.Combine(e.Folder, "zelda3_database.json"), true);
            string pictures = Path.Combine(b.Folder, "zelda3_database");   // its looks' pictures, its music and sounds
            if (Directory.Exists(pictures)) CopyTree(pictures, Path.Combine(e.Folder, "zelda3_database"));
            string tilesets = Path.Combine(b.Folder, "zelda3_tilesets");   // its own tilesets' pictures
            if (Directory.Exists(tilesets)) CopyTree(tilesets, Path.Combine(e.Folder, "zelda3_tilesets"));
            foreach (var own in new[] { "zelda3_rooms.json", "zelda3_objects.json", WorldFile })   // its places, its decor, its own maps
                if (File.Exists(Path.Combine(b.Folder, own))) File.Copy(Path.Combine(b.Folder, own), Path.Combine(e.Folder, own), true);
            e.Save();
            return e;
        }
    }

    /// <summary>
    /// A game another player made with the GD Editor and shared (a .tfgame: only what they made), rebuilt from the
    /// player's own ROM of the same version: a new game data of its own, in the list like a project. Throws
    /// InvalidDataException with what to tell the player (not a shared game, its ROM not added, made another way).
    /// </summary>
    public static Entry AddShared(string file)
    {
        var info = SharedGame.Read(file);
        var b = All().FirstOrDefault(x => !x.Edited && string.Equals(x.Sha1, info.Rom, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException($"This game is played with {DefaultName(string.IsNullOrEmpty(info.RomLabel) ? "another version" : info.RomLabel)}. Add that ROM first (Game data), then this game.");
        string data = DataOf(b) ?? throw new InvalidDataException("The game data of your ROM could not be made.");
        lock (s_lock)
        {
            string name = string.IsNullOrWhiteSpace(info.Name) ? Path.GetFileNameWithoutExtension(file) : info.Name.Trim();
            var names = All().Select(x => x.Shown).ToHashSet(StringComparer.OrdinalIgnoreCase);
            string free = name;
            for (int i = 2; names.Contains(free); i++) free = $"{name} ({i})";
            var e = new Entry
            {
                Sha1 = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(20)),
                Name = free, Label = b.Label, Language = b.Language, Builder = GameDataBuilder.VersionOf(b.Language),
                Added = DateTime.Now, Edited = true, Base = b.Sha1,
            };
            string making = e.Folder + ".making";
            if (Directory.Exists(making)) Directory.Delete(making, true);
            try
            {
                SharedGame.Install(file, data, Path.Combine(b.Folder, GameDataBuilder.TablesFileName), making, GameDataBuilder.FileName, GameDataBuilder.TablesFileName);
                if (File.Exists(b.TitleClipPath)) File.Copy(b.TitleClipPath, Path.Combine(making, "title.tfclip"), true);
                Directory.Move(making, e.Folder);
            }
            catch
            {
                if (Directory.Exists(making)) Directory.Delete(making, true);
                throw;
            }
            e.Save();
            return e;
        }
    }

    /// <summary>The GD Editor's project file beside a game data (its own maps, what it began as).</summary>
    public const string WorldFile = "zelda3_world.json";

    /// <summary>
    /// A new GD Editor project, like the start of an RPG Maker project: a whole copy of <paramref name="baseId"/>'s
    /// game data (as <see cref="CreateFrom"/>), and its project file. An empty game: one map of its own of
    /// <paramref name="width"/> x <paramref name="height"/> tiles (16 pixels each) of the Light World's grass, Link
    /// starting in its middle, no story; the real game: the game's maps, its scenes made events.
    /// </summary>
    public static Entry CreateProject(string baseId, string name, bool empty, int width, int height)
    {
        var e = CreateFrom(baseId, name);
        width = Math.Clamp(width, 16, 256);
        height = Math.Clamp(height, 15, 256);
        var project = empty
            ? new System.Text.Json.Nodes.JsonObject
            {
                ["Version"] = 1, ["Kind"] = "Empty", ["Name"] = e.Shown,
                ["Maps"] = new System.Text.Json.Nodes.JsonArray(new System.Text.Json.Nodes.JsonObject
                {
                    ["Id"] = 1, ["Name"] = "Field", ["Folder"] = 0, ["Width"] = width, ["Height"] = height, ["Look"] = 0x2c,
                }),
                ["Start"] = new System.Text.Json.Nodes.JsonObject { ["Map"] = 1, ["X"] = width / 2, ["Y"] = height / 2 },
                ["NextMapId"] = 2, ["NextFolderId"] = 1,
            }
            : new System.Text.Json.Nodes.JsonObject { ["Version"] = 1, ["Kind"] = "Game", ["Name"] = e.Shown, ["NextMapId"] = 1, ["NextFolderId"] = 1 };
        File.WriteAllText(Path.Combine(e.Folder, WorldFile), project.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return e;
    }

    /// <summary>
    /// The GD Editor's example project ("The Lost Gem", made with the editor from an empty project: two maps of its own
    /// tileset, an elder, a cave, a chest, an item of its own, a common event): an empty project (as
    /// <see cref="CreateProject"/>) given the example's files, kept inside the launcher (only what the example made:
    /// nothing of the game). Named <paramref name="name"/> (its title shows it).
    /// </summary>
    public static Entry CreateExample(string baseId, string name)
    {
        var e = CreateProject(baseId, name, true, 40, 30);
        var asm = typeof(GameData).Assembly;
        foreach (var res in asm.GetManifestResourceNames().Where(r => r.StartsWith("example/", StringComparison.Ordinal)))
        {
            string rel = res["example/".Length..].Replace('\\', '/');
            string to = Path.GetFullPath(Path.Combine(e.Folder, rel));
            if (!to.StartsWith(Path.GetFullPath(e.Folder), StringComparison.OrdinalIgnoreCase)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            using var from = asm.GetManifestResourceStream(res)!;
            using var file = File.Create(to);
            from.CopyTo(file);
        }
        // its name: the one given
        string world = Path.Combine(e.Folder, WorldFile);
        if (File.Exists(world) && System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(world)) is System.Text.Json.Nodes.JsonObject o)
        {
            o["Name"] = e.Shown;
            File.WriteAllText(world, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        return e;
    }

    /// <summary>What a game data's GD Editor project began as ("Empty", "Game"), null: none.</summary>
    public static string ProjectKind(Entry e)
    {
        try
        {
            string path = Path.Combine(e.Folder, WorldFile);
            return File.Exists(path) ? System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))?["Kind"]?.GetValue<string>() ?? "Game" : null;
        }
        catch { return null; }
    }

    private static void CopyTree(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
    }

    /// <summary>
    /// Reads a ROM the player chose: which version it is, the game's data made from it, kept with it. The ROM added;
    /// InvalidDataException with what to tell the player when it cannot be played.
    /// </summary>
    public static Entry Add(byte[] file, Action<double, string> progress) => Add(file, progress, out _);

    /// <summary>
    /// The same; <paramref name="existed"/>: this ROM had been added already (its data is made again). <paramref name="name"/>: the
    /// file's, for a patch's; <paramref name="pick"/>: the one chosen in a .zip with several patches.
    /// </summary>
    public static Entry Add(byte[] file, Action<double, string> progress, out bool existed, string name = null, string pick = null)
    {
        lock (s_lock)
        {
            if (NesRom.Is(file))
                return AddNes(file, out existed);
            var given = RomOf(file, name, pick);
            existed = Find(new Rom(given.Rom).Sha1) != null;
            return Make(given, progress);
        }
    }

    /// <summary>
    /// Which version a file is, before its data is made (the name it will get, its version, its language); throws
    /// InvalidDataException with what to tell the player when it is not a ROM Triforge plays. <paramref name="on"/>: the profile a patch is for.
    /// </summary>
    public static (string Name, string Label, string Language) Recognise(byte[] file, string name = null, string pick = null, Profile on = null)
    {
        if (NesRom.Is(file))
        {
            var (version, id, _) = NesVersionOf(file);
            return (Find(id)?.Shown ?? DefaultName(version.Game, version.Label), version.Label, version.Language);
        }
        if (on != null && PatchOf(on, file, name, pick) is { Item: { } item })
            return (item.Name, item.Label, item.Language ?? RomVersions.All.FirstOrDefault(v => v.Sha1 == item.Rom)?.Language);
        var given = RomOf(file, name, pick);
        var rom = new Rom(given.Rom);
        if (given.Original != null)
        {
            var original = new Rom(given.Original);
            string language = PatchedGame.LanguageOf(original, rom);
            return (Find(rom.Sha1)?.Shown ?? DefaultName(given.Patches, language, original.Version), LabelOf(original.Version, given.Patches), language);
        }
        var v = VersionOf(given.Rom);
        return (Find(rom.Sha1)?.Shown ?? DefaultName(v.Label), v.Label, v.Language);
    }

    private static RomVersion VersionOf(byte[] file)
    {
        if (file.Length == 0)
            throw new InvalidDataException("This file is empty: it holds no game.");
        if (file.Length < 0x80000 || file.Length > 0x800000)
            throw new InvalidDataException("This file is not a ROM of a game Triforge plays.");
        var v = new Rom(file).Version;
        if (v == null)
            throw new InvalidDataException(Originals(null).Count == 0
                ? $"This ROM is not one Triforge knows: an unmodified A Link to the Past is needed first ({PlayableText}). A changed one can be added after the version it was made from."
                : $"This ROM is not one Triforge knows. It needs an unmodified A Link to the Past: {PlayableText}.");
        if (!v.Supported)
            throw new InvalidDataException($"This is A Link to the Past ({v.Label}). Triforge cannot play this version yet: choose {PlayableText}.");
        return v;
    }

    /// <summary>The name of the game of a file that was recognised (<see cref="Recognise"/>).</summary>
    public static string GameOf(byte[] file) => NesRom.NameOf(NesRom.Is(file) ? NesVersionOf(file).Version.Game : ZeldaGameId.LinkToThePast);

    // Which NES game a file is, and what it is known by here: the cartridge alone, whatever the file's header says.
    private static (NesVersion Version, string Id, bool AsIs) NesVersionOf(byte[] file)
    {
        var rom = new NesRom(file);
        var v = rom.Version ?? throw new InvalidDataException("This NES ROM is not one Triforge can play. It needs The Legend of Zelda or Zelda II: The Adventure of Link: the USA version, or another one that keeps the game's data.");
        return (v, rom.Sha1, rom.AsIs);
    }

    // An NES ROM kept as it is: the game reads it at each start (a tenth of a second), nothing is made from it.
    private static Entry AddNes(byte[] file, out bool existed)
    {
        var (v, id, asIs) = NesVersionOf(file);
        var before = Read(id);
        existed = before != null;
        var e = new Entry { Sha1 = id, Name = before?.Name, Label = v.Label, Language = v.Language, Game = v.Game.ToString(), Moved = !asIs, Added = before?.Added ?? DateTime.Now };
        Directory.CreateDirectory(e.Folder);
        File.WriteAllBytes(e.RomPath, file);
        e.Save();
        return e;
    }

    /// <summary>Gives a data the name the player chose (empty: its version's).</summary>
    public static Entry Rename(string sha1, string name)
    {
        var e = Find(sha1) ?? throw new InvalidOperationException("This game data is no longer there.");
        e.Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        e.Save();
        return e;
    }

    /// <summary>
    /// Takes a data away (to the launcher's deleted things, kept there); the profiles that played it choose another
    /// before they play.
    /// </summary>
    public static void Remove(string sha1)
    {
        var e = Find(sha1) ?? throw new InvalidOperationException("This game data is no longer there.");
        lock (s_lock)
            ProfileStore.PutAway(e.Folder, $"gamedata-{e.Sha1}");
    }

    /// <summary>The versions Triforge plays (their labels), as RomVersions knows them.</summary>
    public static string[] Playable =>
        RomVersions.All.Where(v => v.Supported && v.Hack == null).Select(v => v.Label).Distinct().ToArray();

    /// <summary>The hacks Triforge plays (their labels): added as a patch of the USA's ROM.</summary>
    public static string[] Hacks => RomVersions.Hacks.Select(v => v.Label).Distinct().ToArray();

    /// <summary>The playable versions in words: "USA, France or Japan 1.0".</summary>
    private static string PlayableText => Listed(Playable);

    private static string Listed(string[] p) => p.Length == 1 ? p[0] : string.Join(", ", p[..^1]) + " or " + p[^1];

    private static Entry Make(Given given, Action<double, string> progress)
    {
        if (given.Original != null)
            return MakePatched(given, progress);
        byte[] file = given.Rom;
        var v = VersionOf(file);
        var rom = new Rom(file);
        byte[] data, tables;
        try
        {
            data = GameDataBuilder.Build(rom, null, progress);
            tables = GameDataBuilder.BuildTables(rom);   // the version's own tables of the game's code (the USA's: its name screen's bank)
        }
        catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or IndexOutOfRangeException or KeyNotFoundException)
        {
            throw new InvalidDataException("The game's data could not be made from this ROM: " + ex.Message);
        }
        var before = Read(rom.Sha1);
        var e = new Entry { Sha1 = rom.Sha1, Name = before?.Name, Label = v.Label, Language = v.Language, Builder = GameDataBuilder.VersionOf(v.Language), Added = before?.Added ?? DateTime.Now };
        Directory.CreateDirectory(e.Folder);
        Write(e, file, data, tables);
        return e;
    }

    // A game data's files, in its folder.
    private static void Write(Entry e, byte[] rom, byte[] data, byte[] tables)
    {
        if (rom != null)
            File.WriteAllBytes(e.RomPath, rom);
        string tmp = e.DataPath + ".new";
        File.WriteAllBytes(tmp, data);
        File.Move(tmp, e.DataPath, true);
        string tablesPath = Path.Combine(e.Folder, GameDataBuilder.TablesFileName);
        if (tables != null)
            File.WriteAllBytes(tablesPath, tables);
        else if (File.Exists(tablesPath))
            File.Delete(tablesPath);
        e.Save();
    }
}
