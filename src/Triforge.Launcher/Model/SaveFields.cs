using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Launcher.Model;

/// <summary>A value the save editor shows and changes: how it is shown, what it may be, and how it is read and written.</summary>
public sealed class SaveField
{
    /// <summary>Its name between the page and the program, one in all the editor.</summary>
    public string Id { get; init; }
    public string Label { get; set; }
    public string Help { get; set; }
    /// <summary>"number", "choice", "switch", "text" or "list" (several of its choices).</summary>
    public string Type { get; set; }
    public long Min { get; set; }
    public long Max { get; set; }
    public (string Value, string Label)[] Choices { get; set; }
    /// <summary>The byte of the game file it is (a mod may name it anew); -1: several, or none.</summary>
    public int At { get; init; } = -1;

    /// <summary>A number or a choice: a number; a switch: 0 or 1; a text: itself; a list: the values chosen, one a line.</summary>
    public Func<string> Get { get; set; }
    public Action<string> Set { get; set; }

    /// <summary>A value from the page, checked; throws when it is none of those it may be.</summary>
    public void Change(string value)
    {
        InvalidOperationException Wrong() => new($"{Label}: this value cannot be used.");
        switch (Type)
        {
            case "number":
                if (!long.TryParse(value, out long n) || n < Min || n > Max)
                    throw Wrong();
                break;
            case "switch":
                if (value is not ("0" or "1"))
                    throw Wrong();
                break;
            case "choice":
                if (!Choices.Any(c => c.Value == value))
                    throw Wrong();
                break;
            case "list":
                if (value.Split('\n', StringSplitOptions.RemoveEmptyEntries).Any(v => !Choices.Any(c => c.Value == v)))
                    throw Wrong();
                break;
            case "text":
                if (value.Length > Max || value.Any(char.IsControl))
                    throw Wrong();
                break;
            default:
                throw Wrong();
        }
        Set(value);
    }
}

public sealed record SaveGroup(string Name, List<SaveField> Fields, string Look = null);

/// <summary>A page of the editor: the game's own, or a mod's.</summary>
public sealed class SavePage
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Note { get; set; }
    /// <summary>The mod whose page it is; null: the game's.</summary>
    public string Mod { get; init; }
    public List<SaveGroup> Groups { get; } = new();
}

/// <summary>
/// The fields of the game's own file: what Link has and what he did, as the game keeps them (the API's FileField names the same places).
/// Parallel Worlds and Parallel Remodel use a few of them for something else, and have names of their own.
/// </summary>
public sealed class GameFields
{
    private readonly byte[] _f;
    private readonly bool _pw, _shovelApart;
    private readonly byte[] _bombs, _arrows;

    /// <param name="file">The game file's bytes, changed in place.</param>
    /// <param name="hack">Its game: RomVersion.OwnSaves, null for the original.</param>
    public GameFields(byte[] file, string hack)
    {
        _f = file;
        _pw = hack != null;
        _shovelApart = hack == "parallel-worlds";
        _bombs = _pw ? new byte[] { 10, 20, 30, 40, 50, 60, 80, 99 } : new byte[] { 10, 15, 20, 25, 30, 35, 40, 50 };
        _arrows = _pw ? new byte[] { 20, 30, 40, 50, 60, 70, 80, 99 } : new byte[] { 30, 35, 40, 45, 50, 55, 60, 70 };
    }

    // ------------------------------------------------------------------ the kinds of fields

    private SaveField Number(string label, int at, int max, int min = 0, string help = null, Action<int> then = null) => new()
    {
        Id = $"b{at:X3}", At = at, Label = label, Help = help, Type = "number", Min = min, Max = max,
        Get = () => _f[at].ToString(), Set = v => { _f[at] = byte.Parse(v); then?.Invoke(_f[at]); },
    };

    /// <summary>A byte's choices, by their numbers; what the file has and is none of them is a choice too, so that nothing changes by itself.</summary>
    internal static SaveField Choice(byte[] f, string label, int at, (int, string)[] choices, string help = null, Action<int> then = null)
    {
        var all = choices.Select(c => (c.Item1.ToString(), c.Item2)).ToList();
        if (!choices.Any(c => c.Item1 == f[at]))
            all.Add((f[at].ToString(), $"As it is ({f[at]})"));
        return new SaveField
        {
            Id = $"b{at:X3}", At = at, Label = label, Help = help, Type = "choice", Choices = all.ToArray(),
            Get = () => f[at].ToString(), Set = v => { f[at] = byte.Parse(v); then?.Invoke(f[at]); },
        };
    }

    // The choices 0, 1, 2... by their names.
    private SaveField Levels(string label, int at, params string[] names) => Choice(_f, label, at, names.Select((n, i) => (i, n)).ToArray());

    private SaveField Has(string label, int at, Action<int> then = null, string help = null) => new()
    {
        Id = $"b{at:X3}", At = at, Label = label, Help = help, Type = "switch",
        Get = () => _f[at] != 0 ? "1" : "0",
        Set = v => { if (v == "0") _f[at] = 0; else if (_f[at] == 0) _f[at] = 1; then?.Invoke(_f[at]); },
    };

    internal static SaveField Bit(byte[] f, string label, int at, int mask, string help = null) => new()
    {
        Id = $"b{at:X3}.{mask:X2}", Label = label, Help = help, Type = "switch", Get = () => (f[at] & mask) != 0 ? "1" : "0",
        Set = v => f[at] = (byte)(v == "1" ? f[at] | mask : f[at] & ~mask),
    };

    private SaveField Bit(string label, int at, int mask) => Bit(_f, label, at, mask);

    private SaveField Word(string label, int at, int max, string help = null, Action then = null) => new()
    {
        Id = $"w{at:X3}", At = at, Label = label, Help = help, Type = "number", Max = Math.Max(max, GameFileData.Word(_f, at)),
        Get = () => GameFileData.Word(_f, at).ToString(), Set = v => { GameFileData.SetWord(_f, at, int.Parse(v)); then?.Invoke(); },
    };

    private Action<int> Able(int flag) => v => _f[0x379] = (byte)(v != 0 ? _f[0x379] | flag : _f[0x379] & ~flag);   // (what A does with them)

    // ------------------------------------------------------------------ the pages

    public IEnumerable<SavePage> Pages(bool canName)
    {
        yield return Link(canName);
        yield return Items();
        yield return Dungeons();
        yield return Story();
    }

    private SavePage Link(bool canName)
    {
        var p = new SavePage { Id = "link", Name = "Link" };
        var him = new List<SaveField>();
        if (canName)
            him.Add(new SaveField { Id = "name", Label = "Name", Help = "Changing only the name keeps the achievements clean.", Type = "text", Max = 6, Get = () => GameFileData.NameOf(_f), Set = null });
        him.Add(new SaveField
        {
            Id = "hearts", Label = "Heart containers", Type = "number", Min = 1, Max = 20, Get = () => (_f[0x36C] >> 3).ToString(),
            Set = v => _f[0x36C] = _f[0x36D] = (byte)(int.Parse(v) * 8),   // (and all of them full)
        });
        him.Add(Levels("Pieces of heart", 0x36B, "None", "1 of 4", "2 of 4", "3 of 4"));
        him.Add(Number("Magic", 0x36E, 128, help: "128 is a full gauge."));
        him.Add(Levels("What magic costs", 0x37B, "The usual", "Half", "A quarter"));
        p.Groups.Add(new SaveGroup("Link", him));

        string Carries(byte[] of, int i) => of[i].ToString();
        int most = _pw ? 9999 : 999;
        p.Groups.Add(new SaveGroup("What he carries", new List<SaveField>
        {
            Word("Rupees", 0x360, most, _pw ? null : "More than 999 with the option for a larger purse.", () => GameFileData.SetWord(_f, 0x362, GameFileData.Word(_f, 0x360))),
            Number("Bombs", 0x343, 99),
            Choice(_f, "Bombs he can carry", 0x370, Enumerable.Range(0, 8).Select(i => (i, Carries(_bombs, i))).ToArray()),
            Number("Arrows", 0x377, 99),
            Choice(_f, "Arrows he can carry", 0x371, Enumerable.Range(0, 8).Select(i => (i, Carries(_arrows, i))).ToArray()),
        }));
        if (!_pw)   // (past 999, the option's purse: what the file has may stay)
            p.Groups[1].Fields[0].Max = 9999;

        p.Groups.Add(new SaveGroup("Equipment", new List<SaveField>
        {
            Choice(_f, "Sword", 0x359, _pw
                ? new[] { (0, "None"), (1, "Level 1"), (2, "Level 2"), (3, "Level 3"), (4, "Level 4, the Master Sword") }
                : new[] { (0, "None"), (1, "Fighter's Sword"), (2, "Master Sword"), (3, "Tempered Sword"), (4, "Golden Sword"), (255, "Left at the smithy") }),
            _pw ? Levels("Shield", 0x35A, "None", "Level 1", "Level 2", "Mirror Shield") : Levels("Shield", 0x35A, "None", "Fighter's Shield", "Red Shield", "Mirror Shield"),
            Levels("Mail", 0x35B, "Green clothes", "Blue Mail", "Red Mail"),
            _pw ? Levels("Bracelet", 0x354, "None", "Goron's Bracelet", "Biggoron's Bracelet") : Levels("Gloves", 0x354, "None", "Power Glove", "Titan's Mitt"),
            Has("Pegasus Shoes", 0x355, Able(4)),
            Has(_pw ? "Zora's Scales" : "Zora's Flippers", 0x356, Able(2)),
            Has("Moon Pearl", 0x357),
        }));
        return p;
    }

    private SavePage Items()
    {
        var p = new SavePage { Id = "items", Name = "Items" };
        var items = new List<SaveField>
        {
            // (with no arrow left the game keeps the bow's other picture: 1 and 3)
            new()
            {
                Id = "bow", At = 0x340, Label = "Bow", Type = "choice", Choices = new[] { ("0", "None"), ("1", "Bow"), ("2", "Bow and Silver Arrows") },
                Get = () => _f[0x340] switch { 0 => "0", 1 or 2 => "1", _ => "2" }, Set = v => _f[0x340] = (byte)(v == "0" ? 0 : int.Parse(v) * 2 - 1),
            },
            Levels("Boomerang", 0x341, "None", "Blue", "Red"),
            Has("Hookshot", 0x342),
            Levels("Mushroom or powder", 0x344, "None", "Mushroom", "Magic Powder"),
            Has("Fire Rod", 0x345), Has("Ice Rod", 0x346),
            Has("Bombos Medallion", 0x347), Has("Ether Medallion", 0x348), Has("Quake Medallion", 0x349),
            Has("Lamp", 0x34A), Has("Magic Hammer", 0x34B),
        };
        if (_shovelApart)
        {
            items.Add(Levels("Ocarina", 0x34C, "None", "As it is found", "Ocarina", "Ocarina, the bird awake"));
            items.Add(Has("Shovel", 0x34F));
        }
        else
            items.Add(Levels("Shovel or flute", 0x34C, "None", "Shovel", "Flute", "Flute, the bird awake"));
        items.AddRange(new[] { Has("Bug-Catching Net", 0x34D), Has("Book of Mudora", 0x34E), Has("Cane of Somaria", 0x350), Has("Cane of Byrna", 0x351), Has("Magic Cape", 0x352) });
        items.Add(Choice(_f, "Magic Mirror", 0x353, new[] { (0, "None"), (2, "Magic Mirror") }));
        p.Groups.Add(new SaveGroup("Items", items));

        string[] holds = { "No bottle", "Mushroom", "Empty", "Red medicine", "Green medicine", "Blue medicine", "A faerie", "A bee", "A good bee" };
        var choices = holds.Select((n, i) => (i, n)).Where(c => c.i != 1).ToArray();
        p.Groups.Add(new SaveGroup("Bottles", Enumerable.Range(0, 4).Select(i => Choice(_f, $"Bottle {i + 1}", 0x35C + i, choices, then: _ => Bottles())).ToList()));
        return p;
    }

    // The bottle in use is one he has (the original's place for it; Parallel Worlds keeps another).
    private void Bottles()
    {
        if (_shovelApart)
            return;
        int now = _f[0x34F];
        if (now is < 1 or > 4 || _f[0x35B + now] == 0)
            _f[0x34F] = (byte)(Array.FindIndex(_f, 0x35C, 4, b => b != 0) is var at && at < 0 ? 0 : at - 0x35B);
    }

    // The game's dungeons by their number: a pendant or a crystal's bit (kDungeonCrystalPendantBit).
    private static readonly (int Id, string Name, int Crystal)[] kDungeons =
    {
        (0, "Hyrule Castle", 0), (2, "Eastern Palace", 0), (3, "Desert Palace", 0), (10, "Tower of Hera", 0), (4, "Castle Tower", 0),
        (6, "Palace of Darkness", 2), (5, "Swamp Palace", 16), (8, "Skull Woods", 64), (11, "Thieves' Town", 32), (9, "Ice Palace", 4),
        (7, "Misery Mire", 1), (12, "Turtle Rock", 8), (13, "Ganon's Tower", 0),
    };
    // Parallel Worlds' own, as its status display names them (the Ancient Pyramid has three numbers).
    private static readonly (int Id, string Name, int Crystal)[] kParallelDungeons =
    {
        (2, "Nayru's Bay", 0), (3, "Din's Catacombs", 0), (10, "Farore's Isle", 0), (4, "Draegor's Castle", 0), (5, "Ruto's Fortress", 0),
        (6, "Rauru's Ruins", 0), (7, "Sheik's Hideout", 0), (9, "Saria's Gardens", 0), (11, "Darunia's Cavern", 0), (12, "Impa's Ways", 0),
        (0, "Ancient Pyramid, 1", 0), (8, "Ancient Pyramid, 2", 0), (13, "Ancient Pyramid, 3", 0),
    };

    private SavePage Dungeons()
    {
        var p = new SavePage { Id = "dungeons", Name = "Dungeons" };
        p.Groups.Add(new SaveGroup(_pw ? "Jewels" : "Pendants", _pw
            ? new List<SaveField> { Bit("Kokiri Emerald", 0x374, 1), Bit("Goron's Ruby", 0x374, 2), Bit("Zora's Sapphire", 0x374, 4) }
            : new List<SaveField> { Bit("Pendant of Courage, green", 0x374, 4), Bit("Pendant of Power, blue", 0x374, 2), Bit("Pendant of Wisdom, red", 0x374, 1) }));
        p.Groups.Add(new SaveGroup("Crystals", _pw
            ? Enumerable.Range(0, 7).Select(i => Bit($"Crystal {i + 1}", 0x37A, 1 << i)).ToList()
            : kDungeons.Where(d => d.Crystal != 0).Select(d => Bit(d.Name, 0x37A, d.Crystal)).ToList()));
        foreach (var (id, name, _) in _pw ? kParallelDungeons : kDungeons)
        {
            // (a word, its first dungeon the highest bit: two in the castle, its sewers and the castle itself)
            int high = 0x80 >> (id & 7), at = id < 8 ? 1 : 0;
            if (id == 0)
                high |= 0x40;
            p.Groups.Add(new SaveGroup(name, new List<SaveField>
            {
                new() { Id = $"k{id}", Label = "Small keys", Type = "number", Max = Math.Max((byte)9, _f[0x37C + id]), Get = () => _f[0x37C + id].ToString(), Set = v => _f[0x37C + id] = byte.Parse(v) },
                Bit("Big key", 0x366 + at, high),
                Bit(_pw ? "Big Chest Key" : "Compass", 0x364 + at, high),
                Bit(_pw ? "Tablet" : "Map", 0x368 + at, high),
            }, "dungeon"));
        }
        return p;
    }

    private SavePage Story()
    {
        var p = new SavePage
        {
            Id = "story", Name = "Story",
            Note = "These only say how far the story is. The doors opened, the chests emptied and the bosses beaten stay as they are: a step forward may leave something closed.",
        };
        var story = new List<SaveField>
        {
            Choice(_f, "How far the story is", 0x3C5, _pw
                ? new[] { (0, "The beginning"), (1, "First step"), (2, "Zelda was brought home"), (3, "Third step") }
                : new[] { (0, "Link wakes up"), (1, "He has his uncle's sword"), (2, "Zelda is in the Sanctuary"), (3, "Agahnim is beaten") }),
            Choice(_f, "The world he begins in", 0x3CA, new[] { (0, "Light World"), (0x40, "Dark World") }),
            Choice(_f, "Who follows him", 0x3CC, new[]
            {
                (0, "Nobody"), (1, "Zelda"), (4, "The old man"), (5, "Nobody, a voice calls him"), (7, "The frog"), (8, "The smith"), (12, "The thief's chest"),
            }, _pw ? "As in the original game: others may be something else here." : null),
        };
        if (_pw)
            story.Insert(1, new SaveField { Id = "b358", At = 0x358, Label = "Second quest", Type = "switch", Get = () => _f[0x358] != 0 ? "1" : "0", Set = v => _f[0x358] = (byte)(v == "1" ? 8 : 0) });
        if (GameFileData.Word(_f, GameFileData.DeathsAt) != 0xFFFF)   // (0xFFFF until the game is won: the game counts elsewhere before)
            story.Add(Word("Games played", GameFileData.DeathsAt, 999, "The number the file select shows beside a game that was won."));
        p.Groups.Add(new SaveGroup("Story", story));
        return p;
    }
}
