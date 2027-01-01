using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>What the game gives a mod: its folder, a log, saved settings and data, and the ways to add content.</summary>
public sealed partial class ModContext
{
    /// <summary>The mod.</summary>
    public Mod Mod { get; }

    /// <summary>The mod's own folder (Mods/ModId): its pictures, data and settings.</summary>
    public string Folder { get; }

    /// <summary>Settings kept between plays (saved in the mod's folder, settings.json).</summary>
    public ModSettings Settings { get; }

    /// <summary>
    /// Data of the game file being played (quest progress, things found...): saved when the game saves the
    /// file, read back when the file is played again, empty for a new file. Like the game's own progress, what
    /// was not saved is lost when Link dies or the game is quit without saving.
    /// </summary>
    public ModFileData FileData { get; }

    /// <summary>The mod's own achievements: add them here (or in its Content/achievements.json), unlock them as it likes.</summary>
    public ModAchievementSet Achievements => _achievements ??= new ModAchievementSet(Mod);
    private ModAchievementSet _achievements;

    internal readonly List<ModMenuEntry> Menus = new();

    /// <summary>The file of its code.</summary>
    internal string CodeFile { get; init; } = "";

    internal ModContext(Mod mod, string folder)
    {
        Mod = mod;
        Folder = folder;
        Settings = new ModSettings(Path.Combine(folder, "settings.json"), mod.Id);
        FileData = new ModFileData(mod.Id);
        Logger = new ModLogger(mod);
        (ServerPart, Server) = ServerHub.Of(mod);
    }

    /// <summary>The player's part's line to the mod's double on the server (what it shares and says, applied here).</summary>
    public ServerLink Server { get; }

    /// <summary>The mod's server part (given to <see cref="Mod.LoadServer"/>).</summary>
    internal ModServer ServerPart { get; }

    // the mod's channel in the mods' log (Mods/mods.log, every line under the mod's id)
    internal ModLogger Logger { get; }

    /// <summary>Writes a line to Mods/mods.log under the mod's id.</summary>
    public void Log(string message) => Logger.Info(message);

    /// <summary>A warning in the mods' log (shown on the loading screen while the mods load).</summary>
    public void LogWarning(string message) => Logger.Warning(message);

    /// <summary>An error in the mods' log, with the exception's stack if given (shown on the loading screen while the mods load).</summary>
    public void LogError(string message, Exception exception = null) => Logger.Error(message, exception);

    /// <summary>
    /// What the mod is doing now, shown under its name on the loading screen ("Building the rooms", "Music"...)
    /// while it loads; <paramref name="done"/> of <paramref name="total"/> moves its part of the progress bar.
    /// </summary>
    public void Progress(string step, int done = 0, int total = 0) => ModLoading.Report(Mod, step, done, total);

    /// <summary>Full path of a file of the mod's folder.</summary>
    public string PathOf(string relativePath) => Path.Combine(Folder, relativePath);

    /// <summary>
    /// Shows a folder of the mod's in the window the player's system has for files (the Files app on a phone), for them to put files in
    /// it or take some; it is made when it is not there. False when the system has nothing to show it with: tell the player where it
    /// is (<see cref="PathOf"/>).
    /// </summary>
    /// <param name="relativePath">The folder in the mod's own ("Packs"); "": the mod's own.</param>
    /// <exception cref="ArgumentException">It is not in the mod's folder.</exception>
    public bool OpenFolder(string relativePath = "")
    {
        string own = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Folder)), folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(own, relativePath ?? "")));
        if (folder != own && !folder.StartsWith(own + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException($"{relativePath} is not in the mod's folder", nameof(relativePath));
        Directory.CreateDirectory(folder);
        return Presentation.Input.FolderWindow.Open(folder);
    }

    /// <summary>Loads a PNG of the mod's folder, cut in frames of frameWidth x frameHeight (0 = whole picture).</summary>
    public ModImage LoadImage(string relativePath, int frameWidth = 0, int frameHeight = 0) =>
        ModImage.Load(PathOf(relativePath), frameWidth, frameHeight);

    /// <summary>Reads a drawing of Aseprite in the mod's folder: its layers, its frames with their times, its tags as animations (<see cref="AsepriteFile"/>).</summary>
    public AsepriteFile LoadAseprite(string relativePath) => AsepriteFile.Load(PathOf(relativePath));

    /// <summary>Reads a Link drawn whole, a picture for each pose, from a drawing of Aseprite or a .json file in the mod's folder: for <see cref="PlayerCharacter.Body"/> (<see cref="LinkBody.Load"/>).</summary>
    public LinkBody LoadLinkBody(string relativePath) => LinkBody.Load(PathOf(relativePath));

    /// <summary>Reads a map of Tiled in the mod's folder, to put into a room or an overworld or to make a world of (<see cref="TiledMap"/>).</summary>
    public TiledMap LoadTiledMap(string relativePath) => TiledMap.Load(PathOf(relativePath), Mod.Id);

    /// <summary>
    /// Adds a shader of the mod to the game's picture, in place of one of its steps, before it or after it. When several mods take the
    /// same step's place, the last one added that is on is drawn. See <see cref="ModShader"/>.
    /// </summary>
    /// <param name="relativePath">The compiled shader in the mod's folder ("Shaders/Water.mgfx").</param>
    public ModShader AddShader(string relativePath, ShaderStep step, ShaderPlace place = ShaderPlace.Instead) => new(Mod, Folder, relativePath, step, place, null);

    /// <summary>
    /// Adds a picture that a shader of the mod draws before the game's picture goes through its steps, for its other shaders to read
    /// (<see cref="ShaderMap"/>), drawn in the order they are added.
    /// </summary>
    /// <param name="scale">Its size: 1 as many pixels as the game's picture, 0.5 half as many each way...</param>
    /// <param name="precise">16-bit numbers, below 0 and above 1 too, rather than 8 bits from 0 to 1.</param>
    public ShaderMap AddShaderMap(string relativePath, float scale = 1f, bool precise = false) =>
        scale is > 0f and <= 8f ? new ShaderMap(Mod, Folder, relativePath, new Presentation.Hd.FxMap { Scale = scale, Precise = precise })
        : throw new ArgumentOutOfRangeException(nameof(scale), "above 0, up to 8");

    /// <summary>The same with a size of its own, in pixels, whatever the game's picture is.</summary>
    public ShaderMap AddShaderMap(string relativePath, int width, int height, bool precise = false) =>
        width is >= 1 and <= 4096 && height is >= 1 and <= 4096 ? new ShaderMap(Mod, Folder, relativePath, new Presentation.Hd.FxMap { Width = width, Height = height, Precise = precise })
        : throw new ArgumentException("1 to 4096 pixels each way");

    /// <summary>Loads a PNG of the mod's folder for its shaders, its four channels as they are.</summary>
    /// <param name="mipmaps">Smaller copies are made too, for a picture drawn smaller than it is.</param>
    public ShaderTexture LoadShaderTexture(string relativePath, bool mipmaps = false) =>
        new(new Presentation.Hd.FxTexture(File.ReadAllBytes(PathOf(relativePath)), mipmaps));

    /// <summary>Registers a new kind of sprite; put sprites of it with its <see cref="ModSpriteType.Spawn"/>.</summary>
    public T RegisterSprite<T>(T type) where T : ModSpriteType
    {
        ModSpriteRunner.Instance.Register(Mod, type);
        return type;
    }

    /// <summary>Creates a new overworld of the mod (see <see cref="ModWorld"/>).</summary>
    public ModWorld CreateWorld(string id) => ModWorldRegistry.Instance.Create(Mod, id);

    /// <summary>Creates a dungeon of the mod with its own keys, big key, map and compass (see <see cref="ModDungeon"/>).</summary>
    public ModDungeon CreateDungeon(string id) => DungeonRegistry.Instance.Create(Mod, id);

    /// <summary>Registers a new item for Link's item menu; give it with <see cref="ModItemRegistry.Give"/>.</summary>
    public T RegisterItem<T>(T item) where T : ModItemType
    {
        ModItemRegistry.Instance.Register(Mod, item);
        return item;
    }

    /// <summary>
    /// Gives the player a benchmark to run (Options, System, Benchmark): a .tfbench file of the mod's folder, recorded from a
    /// new game (one made from a replay is for its maker only). Those of its <c>Benchmarks</c> folder are found by themselves; this adds one from elsewhere, or with a
    /// <paramref name="help"/> of its own shown beside the list.
    /// </summary>
    public Benchmark AddBenchmark(string relativePath, string help = null)
    {
        var b = new Benchmark(Path.GetFullPath(PathOf(relativePath)), Mod, help);
        GameBenchmarks.Instance.Added.Add(b);
        return b;
    }

    /// <summary>
    /// A setting of the mod's that a benchmark may weigh: it is turned off and on again while the benchmark plays, and the results tell
    /// what it costs and advise to turn it off where the device needs it. For what only changes the picture (grass, rain, shadows):
    /// one that changes how the game plays would make Link leave the recorded path. It is not a line of the options: the mod shows it in
    /// its menu as ever. A setting that is in the mod's <see cref="ModMenu"/> needs no code: it is chosen in the game (Options, System,
    /// Benchmark, For mod makers).
    /// <code>
    /// ctx.AddBenchmarkSetting("Standing grass", () =&gt; ctx.Settings.Get("Grass", true), v =&gt; ctx.Settings.Set("Grass", v));
    /// </code>
    /// </summary>
    /// <param name="name">Its name in the mod's menu.</param>
    /// <param name="get">Is it on?</param>
    /// <param name="set">Turns it on or off, at once; called again and again. What goes to <see cref="Settings"/> meanwhile is not written.</param>
    /// <param name="enabled">False while it has no effect (another setting it needs is off); null: always.</param>
    public void AddBenchmarkSetting(string name, Func<bool> get, Action<bool> set, Func<bool> enabled = null)
    {
        ArgumentNullException.ThrowIfNull(get);
        ArgumentNullException.ThrowIfNull(set);
        AddBenchmarkSetting(name, new[] { "Off", "On" }, () => get() ? 1 : 0, v => set(v != 0), 0, enabled);
    }

    /// <summary>The same for a setting with several choices, weighed against <paramref name="lightest"/>, the one that costs the least.</summary>
    /// <param name="get">The choice now, its number in <paramref name="choices"/>.</param>
    public void AddBenchmarkSetting(string name, string[] choices, Func<int> get, Action<int> set, int lightest = 0, Func<bool> enabled = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(get);
        ArgumentNullException.ThrowIfNull(set);
        if (choices == null || choices.Length < 2)
            throw new ArgumentException("A setting to weigh needs two choices at least", nameof(choices));
        ArgumentOutOfRangeException.ThrowIfNegative(lightest);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(lightest, choices.Length);
        var line = Weighed(name, name, choices, get, set, enabled);
        if (GameBenchmarks.Instance.Given.Exists(w => w.Line.Key == line.Key))
            throw new ArgumentException($"the setting '{name}' is there already", nameof(name));
        GameBenchmarks.Instance.Given.Add((Mod, line, lightest));
    }

    // One a benchmark can read and change (path: what tells it from the mod's others).
    internal Presentation.Settings.Setting Weighed(string path, string name, string[] choices, Func<int> get, Action<int> set, Func<bool> enabled) => new()
    {
        Key = $"mod:{Mod.Id}.{path}", Label = name, Group = Mod.Name, Choices = choices,
        Get = () => Math.Clamp(Safe(name, get, 0), 0, choices.Length - 1),
        Set = v => Safe(name, () => { set(v); return 0; }, 0),
        Applies = enabled == null ? null : () => Safe(name, enabled, false),
    };

    // (a mod's own code: what it throws is told in the mods' log, and stops nothing)
    private T Safe<T>(string label, Func<T> f, T otherwise)
    {
        try { return f(); }
        catch (Exception ex)
        {
            ModLog.Error(Mod, $"option '{label}'", ex);
            return otherwise;
        }
    }

    /// <summary>
    /// Adds an entry to the mod's page (the options' MODS tab, title screen and in game). Choosing it pauses the
    /// game and shows the screen <paramref name="open"/> returns, until that screen closes itself.
    /// </summary>
    public void AddMenu(string label, Func<ModScreen> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        Menus.Add(new ModMenuEntry(Mod, label, open, null, null));
    }

    /// <summary>A line on the mod's page (Options > Mods > the mod) opening an HD screen the mod draws itself.</summary>
    public void AddMenu(string label, Func<ModHdScreen> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        Menus.Add(new ModMenuEntry(Mod, label, null, open, null));
    }

    /// <summary>
    /// A line on the mod's page (Options > Mods > the mod) opening a menu the mod describes (switches, choices,
    /// sliders, buttons, submenus...) and the engine draws and runs (see <see cref="ModMenu"/>). Built each time it opens.
    /// </summary>
    public void AddMenu(string label, Func<ModMenu> build)
    {
        ArgumentNullException.ThrowIfNull(build);
        Menus.Add(new ModMenuEntry(Mod, label, null, null, build));
    }

    /// <summary>
    /// A control of the mod's own: a key and a controller input (null: none) that do something of the mod's. The options' Change
    /// buttons shows it under the mod's name, <paramref name="help"/> telling what it does, and the player changes it there; what
    /// they chose is kept with the mod's settings. A key the game or another mod already has is left to it
    /// (<see cref="ModControl.Keyboard"/> is empty then), until the player gives one.
    /// </summary>
    /// <param name="id">Its name in the settings: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">What the player reads ("Open the journal").</param>
    public ModControl AddControl(string id, string name, string help, ControlInput key, ControlInput controller) =>
        AddControl(id, name, help, key == null ? null : new[] { key }, controller == null ? null : new[] { controller });

    /// <summary>The same with several inputs held together on a side (up to four; null or empty: none).</summary>
    public ModControl AddControl(string id, string name, string help, ControlInput[] keyboard, ControlInput[] controller)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (System.Linq.Enumerable.Any(ModControls.All, c => c.Mod == Mod && c.Id == id))
            throw new ArgumentException($"the control '{id}' is there already", nameof(id));
        if (Array.Exists(keyboard ?? Array.Empty<ControlInput>(), i => i is { IsKeyboard: false }) || Array.Exists(controller ?? Array.Empty<ControlInput>(), i => i is { IsKeyboard: true }))
            throw new ArgumentException("the keyboard's inputs first, then the controller's");
        var control = new ModControl(Mod, Settings, id, name, help, keyboard, controller);
        ModControls.Add(control);
        return control;
    }

    /// <summary>
    /// The controller of a second player (or a third, or a fourth), read by itself: a companion, a rival, a helper's cursor
    /// (<see cref="PlayerController"/>). While the mod has it, it no longer moves Link. Nobody asks: every controller is Link's, as
    /// ever.
    /// <code>
    /// var second = ctx.AddPlayer();
    /// Game.Events.Frame.Starting.Subscribe(_ =>
    /// {
    ///     if (second.IsPressed(Buttons.A)) Game.Sound.PlayEffect(SoundEffect.Chime);
    /// });
    /// </code>
    /// </summary>
    /// <param name="player">2, 3 or 4 (Link is the first player).</param>
    public PlayerController AddPlayer(int player = 2) => PlayerControllers.Add(new PlayerController(player));

    /// <summary>
    /// A move of the mod's own for Link: a jump, a roll, a climb (<see cref="LinkMove"/>). The mod says when it starts, how he moves
    /// and in which pose; the game keeps him out of walls, and pits, water and enemies take him as ever.
    /// <code>
    /// using Microsoft.Xna.Framework.Input;
    ///
    /// var jump = ctx.AddMove("jump");
    /// jump.Control = ctx.AddControl("jump", "Jump", "Link jumps.", ControlInput.OfKey(Keys.Space), ControlInput.OfController("R3"));
    /// jump.Started = m => m.Rise = 2.5;
    /// jump.Moving = m => m.Steer(1.5);
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states: letters, digits and '_', never changed once the mod is out.</param>
    public LinkMove AddMove(string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        return LinkMoves.Add(new LinkMove(Mod, id));
    }

    /// <summary>
    /// A trait of the mod's own, to put on any creature (<see cref="Trait"/>): give it its numbers, its colors and what it does.
    /// <code>
    /// var ghostly = ctx.AddTrait("ghostly");
    /// (ghostly.Name, ghostly.Speed, ghostly.Hover) = ("Ghostly", 1.3, 6);
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and data files: letters, digits and '_', never changed once the mod is out.</param>
    public Trait AddTrait(string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        return TraitRegistry.Instance.Add(Mod, id);
    }

    /// <summary>
    /// An effect of the mod's own, to put on creatures and on Link (<see cref="StatusEffect"/>): say how long it lasts and what it does.
    /// <code>
    /// var rooted = ctx.AddStatus("rooted");
    /// (rooted.Name, rooted.Duration, rooted.Holds) = ("Rooted", 90, true);
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and data files: letters, digits and '_', never changed once the mod is out.</param>
    public StatusEffect AddStatus(string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        return StatusRegistry.Instance.Add(Mod, id);
    }

    /// <summary>
    /// An element of the mod's own (<see cref="Element"/>): say which weapons are of it, and give it to effects.
    /// <code>
    /// var wind = ctx.AddElement("wind");
    /// wind.Weapons.Add(Weapon.Boomerang);
    /// Game.Traits.Flying.Against(wind, 2);
    /// </code>
    /// </summary>
    /// <param name="id">Its name in data files: letters, digits and '_', never changed once the mod is out.</param>
    public Element AddElement(string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        return ElementRegistry.Instance.Add(Mod, id);
    }

    /// <summary>
    /// A kind of creature of the mod's own, made of another and of traits (<see cref="Breed"/>).
    /// <code>var terror = ctx.AddBreed("terror", Game.Enemies[EnemyId.Octorok], Game.Traits.Huge, Game.Traits.Fire);</code>
    /// </summary>
    /// <param name="id">Its name in save states and data files: letters, digits and '_', never changed once the mod is out.</param>
    public Breed AddBreed(string id, CreatureType type, params Trait[] traits)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(traits);
        return BreedRegistry.Instance.Add(new Breed(Mod, id, type, traits));
    }

    /// <summary>
    /// A fight in waves (<see cref="WaveSet"/>): add its waves, then start it, or give it to a room (<see cref="RoomTypeRegistry.Waves"/>).
    /// <code>
    /// var pit = ctx.AddWaves("pit");
    /// pit.Add().With(Game.Enemies[EnemyId.Octorok], 4);
    /// pit.Add().With(Game.Enemies[EnemyId.Octorok], 2, Game.Traits.Elite);
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and data files: letters, digits and '_', never changed once the mod is out.</param>
    public WaveSet AddWaves(string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        return WaveRegistry.Instance.Add(Mod, id);
    }

    /// <summary>
    /// A perk of the mod's own (<see cref="Perk"/>): give it the parts that do something, then put it in a set (<see cref="AddPerkSet"/>).
    /// <code>
    /// var sharp = ctx.AddPerk("sharp", "Sharper sword");
    /// sharp.Texts.Add("Your blows take a tenth more.");
    /// sharp.Parts.Add(PerkPart.Times(Game.Perks.Damage, n =&gt; 1 + 0.1 * n));
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and game files: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">Its name to show; null: its id.</param>
    public Perk AddPerk(string id, string name = null) => PerkRegistry.Instance.Add(Mod, Checked(id), name);

    /// <summary>
    /// The perks of a run (<see cref="PerkSet"/>): which there are, which Link has, and the choice of cards.
    /// <code>
    /// var gifts = ctx.AddPerkSet("gifts", "Gifts");
    /// gifts.Perks.Add(ctx.AddPerk("sharp", "Sharper sword"));
    /// gifts.Start();
    /// gifts.Offer();
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and game files: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">Its name to show; null: its id.</param>
    public PerkSet AddPerkSet(string id, string name = null) => PerkRegistry.Instance.AddSet(this, Checked(id), name);

    /// <summary>A number of the mod's that perks may change (<see cref="PerkNumber"/>): prices, the size of its bombs...</summary>
    /// <param name="id">Its name: letters, digits and '_'.</param>
    /// <param name="start">What it is without perks.</param>
    /// <param name="name">Its name to show; null: its id.</param>
    public PerkNumber AddPerkNumber(string id, double start = 1, string name = null) => PerkRegistry.Instance.Add(Mod, Checked(id), name, start);

    /// <summary>
    /// A table of what may come out of enemies, pots, chests, waves... by chance (<see cref="LootTable"/>).
    /// <code>
    /// var loot = ctx.AddLootTable("pots");
    /// loot.Nothing = 4;
    /// loot.Add(SpriteId.Heart);
    /// loot.On(LootSource.Pot, replaces: true);
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and game files: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">Its name to show; null: its id.</param>
    public LootTable AddLootTable(string id, string name = null) => LootRegistry.Instance.Add(Mod, Checked(id), name);

    /// <summary>
    /// A weapon of the mod's own for Link (<see cref="ModWeapon"/>): give it a picture and its strokes, then put it in his hands.
    /// <code>
    /// var axe = ctx.AddWeapon("axe", "Axe");
    /// axe.Strokes.Add(WeaponStroke.Slash(degrees: 200));
    /// axe.Strokes.Add(WeaponStroke.Slam());
    /// axe.Equip();
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and game files: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">Its name to show; null: its id.</param>
    public ModWeapon AddWeapon(string id, string name = null) => WeaponRegistry.Instance.Add(Mod, Checked(id), name);

    /// <summary>
    /// A tool of the mod's own (<see cref="Tool"/>): what it does to the world, for anything to use anywhere.
    /// <code>
    /// var stomp = ctx.AddTool("stomp", "Stomp");
    /// stomp.Works = ToolWork.Pegs | ToolWork.Pots | ToolWork.CrackedWalls;
    /// stomp.Use(Game.Link.X, Game.Link.Y, reach: 32);
    /// </code>
    /// </summary>
    /// <param name="id">Its name: letters, digits and '_'.</param>
    /// <param name="name">Its name to show; null: its id.</param>
    public Tool AddTool(string id, string name = null) => ToolRegistry.Instance.Add(Mod, Checked(id), name);

    /// <summary>
    /// A kind of thing that answers to Link: a floor plate, a switch only fire works... (<see cref="SpotKind"/>). Say what starts it and what it does, then place it as
    /// often as wished.
    /// </summary>
    public SpotKind AddSpot(string id, string name = null) => SpotRegistry.Instance.Add(Mod, Checked(id), name);

    /// <summary>
    /// A quest of the mod's own (<see cref="Quest"/>): steps with goals, and what Link gets for it.
    /// <code>
    /// var quest = ctx.AddQuest("hunt", "The great hunt");
    /// quest.Step("Beat ten enemies", QuestGoal.Beat(null, 10, ""));
    /// quest.Reward(LootThing.Item(ReceiptId.OneHundredRupees));
    /// quest.Offered = true;                       // the player takes it on in the log
    /// ctx.AddMenu("Quests", () => new QuestLog());
    /// </code>
    /// </summary>
    /// <param name="id">Its name in game files: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">Its title; null: its id.</param>
    public Quest AddQuest(string id, string name = null) => QuestRegistry.Instance.Add(Mod, Checked(id), name);

    /// <summary>
    /// Someone who goes with Link (<see cref="Companion"/>): he follows him through doors, fights beside him, does as he is told and can be helped up.
    /// <code>
    /// var guard = ctx.AddCompanion("guard", "Bram");
    /// guard.Attacks.Add(CompanionAttack.Strike());
    /// guard.Join();
    /// </code>
    /// </summary>
    /// <param name="id">His name in game files: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">His name to show; null: his id.</param>
    public Companion AddCompanion(string id, string name = null) => CompanionRegistry.Instance.Add(Mod, Checked(id), name);

    /// <summary>
    /// A class for companions of your own (<see cref="CompanionClass"/>): its health, attacks, tactics, pull and behaviour, and numbers of your own.
    /// Other mods find it as "YourMod.id" in <see cref="CompanionRegistry.Classes"/>.
    /// </summary>
    /// <param name="id">Its name for other mods.</param>
    /// <param name="made">What it is: <c>new CompanionClass { … }</c>, or <c>CompanionClass.Tank with { … }</c>.</param>
    public CompanionClass AddCompanionClass(string id, CompanionClass made) => CompanionRegistry.Instance.Classes.Add(Mod, Checked(id), made);

    /// <summary>
    /// Lets the other mods use an object of this one: all its public methods and properties, by their names (<see cref="GameMods.Get{T}"/>).
    /// They need no reference to this mod, and do without when it is not there.
    /// <code>
    /// public sealed class TowerForOthers      // given with ctx.Offer(new TowerForOthers());
    /// {
    ///     public int FloorNow => 3;
    ///     public void AddGift(string name, Action take) { }
    /// }
    /// </code>
    /// </summary>
    public void Offer(object it)
    {
        ArgumentNullException.ThrowIfNull(it);
        foreach (var m in it.GetType().GetMethods())
            if (m.DeclaringType != typeof(object) && m.GetBaseDefinition().DeclaringType != typeof(object) && !m.IsStatic && !m.ContainsGenericParameters)
                ModOffers.Add(Mod, m.Name, it, m, again: false);
    }

    /// <summary>
    /// Lets the other mods use one function of this one by its name. Offered again, the new one takes its place.
    /// <code>ctx.Offer("FloorNow", () => ctx.FileData.Get("floor", 1));</code>
    /// </summary>
    public void Offer(string name, Delegate function)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(function);
        ModOffers.Add(Mod, name, function, function.GetType().GetMethod("Invoke"), again: true);
    }

    /// <summary>
    /// An event of this mod's that the others find by its name, "ModId.Name" (<see cref="GameMods.Event{T}"/>): raise it when it happens.
    /// <code>
    /// var cleared = ctx.OfferEvent&lt;int&gt;("FloorCleared");
    /// cleared.Raise(3);      // floor 3 is cleared
    /// </code>
    /// </summary>
    public GameEvent<T> OfferEvent<T>(string name) { ArgumentException.ThrowIfNullOrEmpty(name); return ModOffers.Event<T>($"{Mod.Id}.{name}", own: true); }

    /// <summary>
    /// A value of this mod's as the others want it: each of those that change it (<see cref="GameMods.Change{T}"/>) is given it in turn.
    /// <code>int price = ctx.Ask("Price", 100);</code>
    /// </summary>
    /// <param name="name">Its name; the others know it as "ModId.Name".</param>
    /// <param name="value">What it is when nobody changes it.</param>
    public T Ask<T>(string name, T value) { ArgumentException.ThrowIfNullOrEmpty(name); return ModOffers.Value<T>($"{Mod.Id}.{name}", own: true).Of(value); }

    /// <summary>Floors that are different each time, put together of the mod's rooms by its rules (<see cref="RandomFloor"/>).</summary>
    /// <param name="id">Its name in game files: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="topLeft">The first of the new rooms it uses (<see cref="RoomRegistry.NewId"/>).</param>
    /// <param name="name">Its name to show; null: its id.</param>
    public RandomFloor AddRandomFloor(string id, RoomId topLeft, string name = null) => RandomFloorRegistry.Instance.Add(Mod, Checked(id), name, topLeft);

    /// <summary>
    /// Health bars for enemies, over them or in a list on the HUD (<see cref="HealthBars"/>): say for whom, where, and what is shown with the health.
    /// <code>
    /// var bars = ctx.AddHealthBars("enemies");
    /// bars.Show = BarsFor.All;
    /// bars.Parts.Add(BarPart.Elements());
    /// </code>
    /// </summary>
    /// <param name="id">Its name in the player's settings: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">Its name as the player reads it where the HUD is moved; null: the mod's.</param>
    public HealthBars AddHealthBars(string id, string name = null) => new(this, Checked(id), name);

    /// <summary>Numbers that jump up where someone is hurt (<see cref="DamageNumbers"/>): say for whom.</summary>
    public DamageNumbers AddDamageNumbers() => new(Mod);

    /// <summary>The wave and who is left, on the HUD while waves run (<see cref="WaveCounter"/>).</summary>
    /// <param name="id">Its name in the player's settings: letters, digits and '_', never changed once the mod is out.</param>
    /// <param name="name">Its name as the player reads it where the HUD is moved; null: the mod's.</param>
    public WaveCounter AddWaveCounter(string id = "waves", string name = null) => new(Mod, Checked(id), name);

    private static string Checked(string id) => Mod.IsValidId(id) ? id : throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));

    /// <summary>
    /// A way to score fights (<see cref="Scoring"/>): give it its rules, then give it to waves (<see cref="WaveSet.Scoring"/>) or a room (<see cref="Room.Scoring"/>), or
    /// start it by hand. With no rule, the usual ones count: time, hits taken, accuracy, combo, weapons used.
    /// <code>
    /// var arena = ctx.AddScoring("arena");
    /// arena.Rules.Add(ScoreRule.Time(par: 45));
    /// arena.Rules.Add(ScoreRule.Hits(points: 3000));
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states, game files and data files: letters, digits and '_', never changed once the mod is out.</param>
    public Scoring AddScoring(string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        return ScoringRegistry.Instance.Add(Mod, id);
    }

    /// <summary>
    /// A kind of room of the mod's own (<see cref="RoomType"/>): when it is won or lost, and what happens in it. Any room may have it, with settings of its own.
    /// <code>
    /// var untouched = ctx.AddRoomType("untouched");
    /// untouched.Name = "Not a scratch";
    /// untouched.LostWhen = part => part.Hits > part.Get("hits", 0);
    /// </code>
    /// </summary>
    /// <param name="id">Its name in save states and data files: letters, digits and '_', never changed once the mod is out.</param>
    public RoomType AddRoomType(string id)
    {
        if (!Mod.IsValidId(id))
            throw new ArgumentException($"invalid id '{id}' (letters, digits and '_', starting with a letter)", nameof(id));
        return RoomTypeRegistry.Instance.Add(Mod, id);
    }

    /// <summary>
    /// A line of the mod's in one of the options' pages, under the mod's name, that opens its screen: for what the player looks for
    /// there (its keys in Controls, its picture in Video). The mod's other settings are on its own page (<see cref="AddMenu(string, Func{ModMenu})"/>).
    /// </summary>
    /// <param name="help">What it is for, shown beside the list when the line is chosen.</param>
    public void AddOption(OptionsPage page, string label, string help, Func<ModHdScreen> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        AddOption(page, label, help, new ModMenuEntry(Mod, label, null, open, null));
    }

    /// <summary>The same, opening a menu the mod describes.</summary>
    public void AddOption(OptionsPage page, string label, string help, Func<ModMenu> build)
    {
        ArgumentNullException.ThrowIfNull(build);
        AddOption(page, label, help, new ModMenuEntry(Mod, label, null, null, build));
    }

    private void AddOption(OptionsPage page, string label, string help, ModMenuEntry entry) => AddOption(new Presentation.Settings.Setting
    {
        Choices = new[] { "Open" }, Get = () => 0, Set = _ => { }, Run = () => ModScreens.Instance.Open(entry),
    }, page, label, help);

    /// <summary>A line of the mod's in one of the options' pages, changed there: one of several choices.</summary>
    /// <param name="get">The choice now, its number in <paramref name="choices"/>.</param>
    /// <param name="set">Keeps the choice (in the mod's settings).</param>
    public void AddOption(OptionsPage page, string label, string help, string[] choices, Func<int> get, Action<int> set)
    {
        ArgumentNullException.ThrowIfNull(get);
        ArgumentNullException.ThrowIfNull(set);
        if (choices == null || choices.Length == 0)
            throw new ArgumentException("A choice needs at least one value", nameof(choices));
        AddOption(new Presentation.Settings.Setting
        {
            Choices = choices,
            Get = () => Math.Clamp(Safe(label, get, 0), 0, choices.Length - 1),
            Set = v => Safe(label, () => { set(v); return 0; }, 0),
        }, page, label, help);
    }

    /// <summary>A line of the mod's in one of the options' pages, changed there: off or on.</summary>
    public void AddOption(OptionsPage page, string label, string help, Func<bool> get, Action<bool> set)
    {
        ArgumentNullException.ThrowIfNull(get);
        ArgumentNullException.ThrowIfNull(set);
        AddOption(page, label, help, new[] { "Off", "On" }, () => get() ? 1 : 0, v => set(v != 0));
    }

    private void AddOption(Presentation.Settings.Setting line, OptionsPage page, string label, string help)
    {
        ArgumentException.ThrowIfNullOrEmpty(label);
        line.Tab = page switch
        {
            OptionsPage.GameFile => Presentation.Settings.GameSettings.GameFileTab, OptionsPage.Touch => "TOUCH", OptionsPage.Video => "VIDEO",
            OptionsPage.HdEffects => "HD EFFECTS", OptionsPage.Audio => "AUDIO", OptionsPage.Controls => "CONTROLS", OptionsPage.System => "SYSTEM",
            _ => throw new ArgumentOutOfRangeException(nameof(page)),
        };
        (line.Label, line.Help, line.Group, line.Key) = (label, help ?? "", Mod.Name, $"{Mod.Id}.{label}");
        Presentation.Settings.GameSettings.AddModOption(line);
    }

    internal readonly List<ModMenuEntry> StartupScreens = new();

    /// <summary>
    /// A screen in the game's startup: once every mod is loaded, before the title screen, the game waits until it
    /// closes (the mods' startup screens come one after the other, in load order). For what must be chosen before
    /// playing (a mode, a seed, a difficulty) and then holds for the whole run.
    /// </summary>
    public void AddStartupScreen(Func<ModHdScreen> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        StartupScreens.Add(new ModMenuEntry(Mod, "startup", null, open, null));
    }

    /// <summary>Same as <see cref="AddStartupScreen(Func{ModHdScreen})"/> with a menu the mod describes (Back closes it).</summary>
    public void AddStartupScreen(Func<ModMenu> build)
    {
        ArgumentNullException.ThrowIfNull(build);
        StartupScreens.Add(new ModMenuEntry(Mod, "startup", null, null, build));
    }
}

/// <summary>The options' pages (<see cref="ModContext.AddOption(OptionsPage, string, string, Func{ModMenu})"/>).</summary>
public enum OptionsPage
{
    /// <summary>What belongs to the game file played.</summary>
    GameFile,
    /// <summary>The buttons on the screen of a phone or a tablet: the page is not there on a computer.</summary>
    Touch,
    /// <summary>The window, the picture, what is shown on it.</summary>
    Video,
    /// <summary>The HD effects.</summary>
    HdEffects,
    /// <summary>The sound.</summary>
    Audio,
    /// <summary>The keys, the controllers, the game's speed.</summary>
    Controls,
    /// <summary>The rest.</summary>
    System,
}

/// <summary>An entry of a mod's page: a retro screen (Open), an HD one the mod draws (OpenHd), or a described menu (Build).</summary>
internal sealed record ModMenuEntry(Mod Mod, string Label, Func<ModScreen> Open, Func<ModHdScreen> OpenHd, Func<ModMenu> Build);

/// <summary>Named values (anything System.Text.Json can write: numbers, strings, lists, simple classes - their
/// public properties and their public fields).</summary>
public abstract class ModValues
{
    private protected readonly Dictionary<string, JsonElement> Values = new();
    internal static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    /// <summary>The value under <paramref name="key"/>, or <paramref name="fallback"/>.</summary>
    public T Get<T>(string key, T fallback = default)
    {
        if (!Values.TryGetValue(key, out var e))
            return VersionDefault(key) is T of ? of : fallback;
        try { return e.Deserialize<T>(Json); }
        catch (JsonException) { return fallback; }
    }

    /// <summary>Keeps a value under a key.</summary>
    public void Set<T>(string key, T value)
    {
        Values[key] = JsonSerializer.SerializeToElement(value, Json);
        Changed();
    }

    /// <summary>A value is kept under that key.</summary>
    public bool Has(string key) => Values.ContainsKey(key);

    /// <summary>Nothing stored.</summary>
    internal bool IsEmpty => Values.Count == 0;

    /// <summary>All of them, for another device that plays the same game; and those of another taken in their place, written nowhere.</summary>
    internal Dictionary<string, JsonElement> Copy() => new(Values);
    internal void Take(Dictionary<string, JsonElement> values)
    {
        Values.Clear();
        foreach (var (key, value) in values)
            Values[key] = value;
    }

    /// <summary>Forgets the value under that key.</summary>
    public void Remove(string key)
    {
        if (Values.Remove(key))
            Changed();
    }

    private protected abstract void Changed();

    // the value a key without one has in the game version played (null: the fallback asked for)
    private protected virtual object VersionDefault(string key) => null;

    private protected void Read(string path)
    {
        Values.Clear();
        try
        {
            if (File.Exists(path))
                foreach (var kv in JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(path)))
                    Values[kv.Key] = kv.Value;
        }
        catch (Exception ex) when (ex is IOException or JsonException) { }
    }

    private protected void Write(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonSerializer.Serialize(Values, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (IOException) { }
    }
}

/// <summary>A mod's settings, in its folder (settings.json); written at once when changed.</summary>
public sealed class ModSettings : ModValues
{
    private readonly string _path, _modId;
    internal ModSettings(string path, string modId) { _path = path; _modId = modId; Read(path); }
    private protected override object VersionDefault(string key) => ModsPerVersion.Default(Triforge.ZeldaGame.GameCode.Revision.Name, _modId, key);

    private static HashSet<ModSettings> s_held;   // changed since (Hold)

    /// <summary>How many times a mod's settings were changed since the start.</summary>
    internal static int Changes { get; private set; }

    private protected override void Changed()
    {
        Changes++;
        if (s_held != null)
            s_held.Add(this);
        else
            Write(_path);
    }

    /// <summary>
    /// While others than the player's are tried (a benchmark), nothing is written: a program stopped meanwhile starts with the player's
    /// own. Then what was changed is, as it is by then.
    /// </summary>
    internal static void Hold(bool on)
    {
        if (on)
        {
            s_held ??= new();
            return;
        }
        var changed = s_held;
        s_held = null;
        foreach (var s in changed ?? new())
            s.Write(s._path);
    }
}

/// <summary>A mod's data for the game file played (saves/mods/ModId/fileN.json), written when the game saves it.</summary>
public sealed class ModFileData : ModValues
{
    private readonly string _modId;
    internal ModFileData(string modId) { _modId = modId; }

    internal string Id => _modId;

    /// <summary>Game file played (1-3), 0 before one is picked.</summary>
    public int File { get; private set; }

    private string PathOf(int file) =>
        Path.Combine(Triforge.ZeldaGame.GameFolders.Saves, "mods", _modId, $"file{file}.json");

    private protected override void Changed() { }   // written with the game file

    /// <summary>The game file played is a new one, played for the first time (named on the file select, or made with what was won in another).</summary>
    public bool IsNewFile { get; private set; }

    /// <summary>
    /// The version of this mod the game file played was last saved with ("1.2.0"), null when unknown (a new file, a
    /// file saved before this was recorded, or by a game without the mod): to convert the data an older version kept.
    /// </summary>
    public string SavedVersion => ModLoader.CoreFileData.Get<System.Collections.Generic.List<SaveMods.Used>>("Mods")
        ?.Find(u => string.Equals(u.Id, _modId, StringComparison.OrdinalIgnoreCase))?.Version;

    /// <summary>
    /// The game file was played without this mod since the mod last kept something in it: turned off for a while, or every mod was. To ask as
    /// the file starts (<c>Game.Events.Game.FileStarted</c>). Always false for a file the mod kept nothing in.
    /// </summary>
    public bool WasPlayedWithout { get; private set; }

    private const string SavedAs = "$savedAs";   // (in its file only: what the game file was as this was written)

    /// <summary>
    /// False in a game that is not this player's own: a replay watched, a game joined from this device. The mod plays its part in it as
    /// everywhere (or the two would not be the same game any more); nothing of it is written here, and nothing of it is to be counted for
    /// this player.
    /// </summary>
    public bool IsOwn => !Triforge.ZeldaGame.ZeldaRtl.ForeignGame;

    internal void Open(int file, bool newFile)
    {
        File = file;
        IsNewFile = newFile;
        if (newFile)
            Values.Clear();
        else
            Read(PathOf(file));
        WasPlayedWithout = Values.Remove(SavedAs, out var mark) && mark.ValueKind == JsonValueKind.String && mark.GetString() != SaveMods.Mark(file);
    }

    internal void Save(int file)
    {
        if (file is < 1 or > 3 || Triforge.ZeldaGame.ZeldaRtl.ForeignGame)   // (a replay, another player's game: not the player's)
            return;
        if (!IsEmpty)
            Values[SavedAs] = JsonSerializer.SerializeToElement(SaveMods.Mark(file));
        Write(PathOf(file));
        Values.Remove(SavedAs);
    }

    /// <summary>
    /// Writes the mod's data of the game file played now, without waiting for the game to save it: for a choice
    /// that is not progress (a look, a preference of that file). All the mod's values of the file are written.
    /// </summary>
    public void Save() => Save(File);

    /// <summary>
    /// The value under <paramref name="key"/> of game file 1-3 as last written (by the game saving it, or
    /// <see cref="Save()"/>), or <paramref name="fallback"/>: to show something of each file on the file select.
    /// </summary>
    public T GetOf<T>(int file, string key, T fallback = default)
    {
        if (file < 1 || file > 3)
            return fallback;
        try
        {
            string path = PathOf(file);
            if (!System.IO.File.Exists(path))
                return fallback;
            var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(System.IO.File.ReadAllText(path));
            return values != null && values.TryGetValue(key, out var e) ? e.Deserialize<T>(ModValues.Json) : fallback;
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException) { return fallback; }
    }

    // The file select copied a game file: its data goes with it (or the target's goes, the source having none).
    internal void CopyFile(int from, int to)
    {
        try
        {
            if (System.IO.File.Exists(PathOf(from)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathOf(to)));
                System.IO.File.Copy(PathOf(from), PathOf(to), true);
            }
            else
                System.IO.File.Delete(PathOf(to));
        }
        catch (IOException) { }
    }

    // The file select erased a game file: its data goes too.
    internal void EraseFile(int file)
    {
        try { System.IO.File.Delete(PathOf(file)); }
        catch (IOException) { }
    }

    // A save state keeps the data as it was at that moment (saved to its file or not).
    internal Dictionary<string, JsonElement> Export() => new(Values);

    internal void Import(int file, Dictionary<string, JsonElement> values)
    {
        File = file;
        IsNewFile = false;
        Values.Clear();
        foreach (var kv in values)
            Values[kv.Key] = kv.Value;
    }
}
