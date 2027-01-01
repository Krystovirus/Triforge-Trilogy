using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>What a <see cref="Tool"/> can do. Put together as you like: <c>ToolWork.Pegs | ToolWork.Dig</c>.</summary>
[Flags]
public enum ToolWork
{
    /// <summary>Nothing of the game's.</summary>
    None = 0,
    /// <summary>Tall grass is cut.</summary>
    Grass = 1,
    /// <summary>Bushes are cut.</summary>
    Bushes = 1 << 1,
    /// <summary>Pots break.</summary>
    Pots = 1 << 2,
    /// <summary>Small rocks break (in the game only the gloves take them away).</summary>
    Rocks = 1 << 3,
    /// <summary>Big rocks burst (in the game only the stronger gloves take them away). Not in a mod's area larger than the game's.</summary>
    BigRocks = 1 << 4,
    /// <summary>Piles of rocks burst, as when Link runs into them. Not in a mod's area larger than the game's.</summary>
    RockPiles = 1 << 5,
    /// <summary>Pegs are driven in, the puzzles with pegs included.</summary>
    Pegs = 1 << 6,
    /// <summary>Cracked walls, hidden caves and cracked floors are blown open.</summary>
    CrackedWalls = 1 << 7,
    /// <summary>Torches are lit, and light a dark room.</summary>
    LightTorches = 1 << 8,
    /// <summary>Torches go out.</summary>
    PutOutTorches = 1 << 9,
    /// <summary>The earth is dug, and what is buried comes out.</summary>
    Dig = 1 << 10,
    /// <summary>What hangs in a tree or lies on a shelf falls, as when Link runs into it.</summary>
    Shake = 1 << 11,
    /// <summary>Crystal switches turn.</summary>
    Switches = 1 << 12,
    /// <summary>Enemies are hit, as <see cref="Tool.HitsAs"/> says.</summary>
    Enemies = 1 << 13,
    /// <summary>Rupees, hearts, keys and other things that lie there are Link's at once.</summary>
    Collect = 1 << 14,
    /// <summary>Opens what only a Super Bomb does in the game (the Pyramid's crack), with no Super Bomb there.</summary>
    SuperBombWalls = 1 << 15,
}

/// <summary>
/// What an item does to the world, without the item: the hammer drives in pegs, the fire lights torches, the shovel digs. Anything can use one,
/// anywhere on the area or in the room: Link, a companion, an enemy, a weapon, a trap (<see cref="Use(int, int, int, int?, IPlaced)"/>).
/// The game's are in <see cref="Game.Tools"/>, and can be changed; a mod adds its own (<see cref="ModContext.AddTool"/>).
/// <code>
/// Game.Tools.Hammer.Use(Game.Link.X, Game.Link.Y);   // drives in a peg, breaks a pot, cracks a frozen enemy
/// Game.Tools.Fire.UseAhead(Game.Link);               // lights the torch he faces
///
/// var stomp = ctx.AddTool("stomp", "Stomp");
/// stomp.Works = ToolWork.Pegs | ToolWork.Pots | ToolWork.CrackedWalls | ToolWork.Enemies;
/// stomp.HitsAs = Weapon.Quake;
/// stomp.Use(Game.Link.X + 8, Game.Link.Y + 16, reach: 40, by: Game.Link);
/// </code>
/// </summary>
public sealed class Tool
{
    /// <summary>A tool of nobody's, used by the code that made it and listed nowhere (a mod's own: <c>ctx.AddTool</c>).</summary>
    public Tool(string id, string name) : this(null, id, name) { }

    internal Tool(Mod mod, string id, string name) => (Mod, Id, Name) = (mod, id, name ?? id);

    /// <summary>The mod that added it; null: it is the game's.</summary>
    public Mod Mod { get; }
    /// <summary>Its name among the mod's, or the game's.</summary>
    public string Id { get; }
    /// <summary>Its name among all: "MyMod.stomp"; the game's: "hammer".</summary>
    public string FullId => Mod == null ? Id : $"{Mod.Id}.{Id}";
    /// <summary>Its name to show.</summary>
    public string Name { get; set; }

    /// <summary>What it does. The game's can be changed too, for every use of them by a mod (not for the item in Link's hand).</summary>
    public ToolWork Works { get; set; }
    /// <summary>With <see cref="ToolWork.Enemies"/>: the game's weapon it hits them as, by that weapon's own rules (stun, freeze, burn...); null: with <see cref="Damage"/>.</summary>
    public Weapon? HitsAs { get; set; }
    /// <summary>It hits them as the game's hammer: a frozen enemy breaks, a Terrorpin turns over, a mask cracks.</summary>
    public bool HitsAsHammer { get; set; }
    /// <summary>What it takes from them when neither <see cref="HitsAs"/> nor <see cref="HitsAsHammer"/> says so (the Fighter's Sword: 2).</summary>
    public int Damage { get; set; }
    /// <summary>What the game's weapon would take, times this (1).</summary>
    public double Power { get; set; } = 1;
    /// <summary>How hard they are pushed away, in 1/16 pixel a frame (32).</summary>
    public int Push { get; set; } = 32;
    /// <summary>What it puts on whom it hits; null: nothing.</summary>
    public StatusEffect Gives { get; set; }
    /// <summary>What is heard at each use; null: only what it does.</summary>
    public SoundEffect? Sound { get; set; }

    /// <summary>May it do this, here? Asked for each thing; null: always.</summary>
    public Func<ToolUse, ToolHit, bool> CanDo { get; set; }
    /// <summary>It is used: for what no <see cref="ToolWork"/> does, in <see cref="ToolUse.Area"/>.</summary>
    public Action<ToolUse> Used { get; set; }
    /// <summary>It did something to one thing.</summary>
    public Action<ToolUse, ToolHit> Did { get; set; }

    /// <summary>
    /// Used at a place (world pixels), on all that is within <paramref name="reach"/> pixels of it. What one frame cannot redraw is done over the
    /// next ones by itself.
    /// </summary>
    /// <param name="x">Where, x.</param>
    /// <param name="y">Where, y.</param>
    /// <param name="reach">How far around it, pixels (6).</param>
    /// <param name="floor">In a room: 0 the upper floor, 1 the lower; null: that of <paramref name="by"/>, or Link's.</param>
    /// <param name="by">Who uses it; it never hits itself, and enemies are pushed away from it.</param>
    public ToolUse Use(int x, int y, int reach = 6, int? floor = null, IPlaced by = null)
    {
        reach = Math.Clamp(reach, 0, 512);
        return Use(new Box(x - reach, y - reach, reach * 2 + 1, reach * 2 + 1), floor, by);
    }

    /// <summary>Used on all that a box touches (world pixels).</summary>
    public ToolUse Use(Box area, int? floor = null, IPlaced by = null) => ToolRunner.Begin(this, area, floor, by, Works);

    /// <summary>Used by somebody on what is in front of him, <paramref name="ahead"/> pixels from his middle.</summary>
    public ToolUse UseAhead(IPlaced by, int ahead = 16, int reach = 8)
    {
        ArgumentNullException.ThrowIfNull(by);
        var body = by is Actor { HitBox: { Width: > 0, Height: > 0 } box } ? box : new Box(by.X, by.Y, 16, 16);
        var facing = by switch { Creature c => c.Facing, Companion c => c.Facing, _ => (Facing?)null };
        var (dx, dy) = facing switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), Facing.Right => (1, 0), _ => (0, 0) };
        return Use(body.X + body.Width / 2 + dx * ahead, body.Y + body.Height / 2 + dy * ahead, reach, by.Floor, by);
    }

    /// <summary>What it would find to do in a box now, without doing it.</summary>
    public IReadOnlyList<ToolHit> Finds(Box area, int? floor = null) => ToolRunner.Find(new ToolUse(this, area, floor ?? Game.Link.Floor, null, Works));

    /// <summary>Its full id.</summary>
    public override string ToString() => FullId;
}

/// <summary>One thing a tool does something to.</summary>
/// <param name="Work">What it does to it.</param>
/// <param name="X">Where, x (world pixels).</param>
/// <param name="Y">Where, y.</param>
/// <param name="Sprite">The enemy, the switch or the thing taken; null: it is of the ground or of the room.</param>
public readonly record struct ToolHit(ToolWork Work, int X, int Y, Sprite Sprite = null);

/// <summary>A tool used once (<see cref="Tool.Use(Box, int?, IPlaced)"/>).</summary>
public sealed class ToolUse
{
    internal ToolUse(Tool tool, Box area, int floor, IPlaced by, ToolWork works) => (Tool, Area, Floor, By, Works) = (tool, area, floor, by, works);

    internal readonly List<ToolHit> Hits = new();
    internal readonly List<ToolHit> Found = new();
    internal readonly HashSet<(int, int)> Struck = new();
    internal readonly HashSet<(ToolWork, int, int)> Seen = new();
    internal int Frames;
    internal bool Shaken, Swings, Canceled;

    /// <summary>The tool.</summary>
    public Tool Tool { get; }
    /// <summary>Where it is used (world pixels).</summary>
    public Box Area { get; internal set; }
    /// <summary>On which floor of the room.</summary>
    public int Floor { get; }
    /// <summary>Who uses it; null: nobody.</summary>
    public IPlaced By { get; }
    /// <summary>What it does this time. <see cref="EventHub.WorldEvents.ToolUsing"/> can change it.</summary>
    public ToolWork Works { get; set; }
    /// <summary>What it did so far.</summary>
    public IReadOnlyList<ToolHit> Done => Hits;
    /// <summary>
    /// What it came to that was so already, and that it left as it was: a torch that burns (for <see cref="ToolWork.LightTorches"/>) or is out
    /// (<see cref="ToolWork.PutOutTorches"/>), a peg driven in, earth dug up. So a mod can tell "nothing there" from "done before".
    /// </summary>
    public IReadOnlyList<ToolHit> AlreadyDone => Found;
    /// <summary>Nothing is left for it to do.</summary>
    public bool IsOver { get; internal set; }
}

/// <summary>A tool about to be used (<see cref="EventHub.WorldEvents.ToolUsing"/>).</summary>
public sealed class ToolUsingArgs
{
    internal ToolUsingArgs(ToolUse use) => Use = use;
    /// <summary>The use: change its <see cref="ToolUse.Works"/>.</summary>
    public ToolUse Use { get; }
    /// <summary>Set: it is not used.</summary>
    public bool Cancel { get; set; }
}

/// <summary>What a tool did to one thing (<see cref="EventHub.WorldEvents.ToolDid"/>).</summary>
/// <param name="Use">The use.</param>
/// <param name="Hit">The thing, and what was done to it.</param>
public readonly record struct ToolDidArgs(ToolUse Use, ToolHit Hit);

/// <summary>A torch lit or gone out (<see cref="EventHub.WorldEvents.TorchChanged"/>).</summary>
/// <param name="X">Where, x (world pixels, its top left).</param>
/// <param name="Y">Where, y.</param>
/// <param name="IsLit">It burns now.</param>
public readonly record struct TorchArgs(int X, int Y, bool IsLit);

/// <summary>A peg driven in (<see cref="EventHub.WorldEvents.PegPounded"/>).</summary>
/// <param name="X">Where, x (world pixels, its middle).</param>
/// <param name="Y">Where, y.</param>
public readonly record struct PegArgs(int X, int Y);

/// <summary>The game's tools and those of all mods (<see cref="Game.Tools"/>).</summary>
public sealed class ToolRegistry : IEnumerable<Tool>
{
    internal static ToolRegistry Instance { get; } = new();
    private readonly List<Tool> _all = new();

    private const ToolWork kPlants = ToolWork.Grass | ToolWork.Bushes;

    private ToolRegistry()
    {
        Sword = Own("sword", "Sword", kPlants | ToolWork.Pots | ToolWork.Switches | ToolWork.Enemies);
        Sword.Damage = 2;
        Hammer = Own("hammer", "Hammer", kPlants | ToolWork.Pots | ToolWork.Pegs | ToolWork.Switches | ToolWork.Enemies);
        Hammer.HitsAsHammer = true;
        Fire = Own("fire", "Fire", ToolWork.LightTorches | ToolWork.Enemies);
        Fire.HitsAs = Weapon.FireRod;
        Ice = Own("ice", "Ice", ToolWork.PutOutTorches | ToolWork.Enemies);
        Ice.HitsAs = Weapon.IceRod;
        Shovel = Own("shovel", "Shovel", ToolWork.Dig);
        Bomb = Own("bomb", "Bomb", kPlants | ToolWork.CrackedWalls | ToolWork.Switches | ToolWork.Enemies);
        Bomb.HitsAs = Weapon.Bomb;
        Dash = Own("dash", "Dash", ToolWork.RockPiles | ToolWork.CrackedWalls | ToolWork.Shake);
        Gloves = Own("gloves", "Gloves", ToolWork.Bushes | ToolWork.Rocks | ToolWork.BigRocks | ToolWork.Pots);
        Boomerang = Own("boomerang", "Boomerang", ToolWork.Switches | ToolWork.Collect | ToolWork.Enemies);
        Boomerang.HitsAs = Weapon.Boomerang;
        Hookshot = Own("hookshot", "Hookshot", ToolWork.Switches | ToolWork.Collect | ToolWork.Enemies);
        Hookshot.HitsAs = Weapon.Hookshot;
        Powder = Own("powder", "Magic Powder", ToolWork.LightTorches | ToolWork.Enemies);
        Powder.HitsAs = Weapon.Powder;
    }

    private Tool Own(string id, string name, ToolWork works)
    {
        var tool = new Tool(null, id, name) { Works = works };
        _all.Add(tool);
        return tool;
    }

    /// <summary>Cuts plants, breaks pots, turns switches, hurts (2).</summary>
    public Tool Sword { get; }
    /// <summary>Drives in pegs, cuts plants, breaks pots and frozen enemies, turns switches, hurts.</summary>
    public Tool Hammer { get; }
    /// <summary>Lights torches, burns enemies.</summary>
    public Tool Fire { get; }
    /// <summary>Puts out torches, freezes enemies.</summary>
    public Tool Ice { get; }
    /// <summary>Digs.</summary>
    public Tool Shovel { get; }
    /// <summary>Opens cracked walls and floors, cuts plants, turns switches, hurts. No blast is seen: for the game's own bomb, <see cref="GameEffects.PlaceBomb"/>.</summary>
    public Tool Bomb { get; }
    /// <summary>Bursts piles of rocks, opens cracked walls, shakes trees: what Link does as he runs into things.</summary>
    public Tool Dash { get; }
    /// <summary>Takes away bushes, rocks, big rocks and pots.</summary>
    public Tool Gloves { get; }
    /// <summary>Stuns enemies, turns switches, brings Link what lies there.</summary>
    public Tool Boomerang { get; }
    /// <summary>As the boomerang, by the hookshot's rules.</summary>
    public Tool Hookshot { get; }
    /// <summary>Lights torches, and does to enemies what the magic powder does.</summary>
    public Tool Powder { get; }

    internal Tool Add(Mod mod, string id, string name)
    {
        var tool = new Tool(mod, id, name);
        if (Find(tool.FullId) != null)
            throw new ArgumentException($"the tool '{tool.FullId}' was already added", nameof(id));
        _all.Add(tool);
        return tool;
    }

    /// <summary>One by its full id ("hammer", "MyMod.stomp"), capitals or not: another mod's too, to change it. Null: there is none.</summary>
    public Tool Find(string id) => _all.FirstOrDefault(t => string.Equals(t.FullId, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>All of them.</summary>
    public IEnumerator<Tool> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
