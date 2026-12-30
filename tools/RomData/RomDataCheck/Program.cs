using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Triforge.RomData;

// RomDataCheck [rom] [reference zelda3_assets.dat] [out.dat]: makes the game's data from the ROM and compares it, asset
// by asset, with the asset tool's (default: external/zelda3-reference's zelda3.sfc and zelda3_assets.dat).
// RomDataCheck --versions <rom A> <rom B> [outB.dat]: the data of two versions side by side, how much of each asset is
// the same (another version's RomLayout is right where its data is the USA's; what differs is its own: text, colours...).
// RomDataCheck <rom> x <dir> --dump-music: the sound banks' texts (the tool's sound_*.txt, sfx.txt).
// RomDataCheck --languages [rom]: the data made as on a system in each language of the world (they write numbers in different ways): the same everywhere.
// RomDataCheck --patched <original rom> <patch.ips or .ups, or a .zip holding one> <out.dat>: the data of a hack (Rom.Patched).
// RomDataCheck --patchable <roms...> [patches of the USA's]: each version as it was sold, read as a ROM with a patch that changes one colour; then
// with one that moves its songs, its letters and some tables elsewhere (its data must be the same); then with one that changes every
// letter of its text. And the version each patch is made for, found whatever the order of the player's ROMs.
// RomDataCheck --together <original rom> <out.dat> <patches...>: several patches on one version, the first one above the others (PatchedGame.Together).
string repo = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
string refDir = Path.Combine(repo, "external", "zelda3-reference");

if (args.Length > 3 && args[0] == "--together")
{
    var clock = Stopwatch.StartNew();
    var original = Rom.Load(args[1]);
    var layers = args.Skip(3).Select(p => (Name: Path.GetFileNameWithoutExtension(p), Game: PatchedGame.Make(original, File.ReadAllBytes(p), Path.GetFileNameWithoutExtension(p)))).ToArray();
    foreach (var (name, game) in layers)
        Console.WriteLine($"{name}: {game.Changed}");
    Console.WriteLine($"each alone: {clock.ElapsedMilliseconds} ms");
    clock.Restart();
    var (data, tables, hidden) = PatchedGame.Together(original, layers.Select(l => new PatchedGame.Layer(l.Name, l.Game.Data, l.Game.Tables)).ToArray());
    Console.WriteLine($"together: {clock.ElapsedMilliseconds} ms");
    foreach (var h in hidden)
        Console.WriteLine($"  {h.What} of {h.Of}: {h.By}'s are played");
    if (layers.Length == 1)
        Console.WriteLine(data.AsSpan().SequenceEqual(layers[0].Game.Data) && (tables ?? []).AsSpan().SequenceEqual(layers[0].Game.Tables ?? []) ? "one alone: the same data" : "one alone: ANOTHER data");
    File.WriteAllBytes(args[2], data);
    if (tables != null)
        File.WriteAllBytes(Path.ChangeExtension(args[2], ".tables"), tables);
    return 0;
}
if (args.Length >= 1 && args[0] == "--languages")
{
    var any = Rom.Load(args.Length > 1 ? args[1] : Path.Combine(refDir, "zelda3.sfc"));
    CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    var right = GameDataBuilder.Build(any);
    var ways = CultureInfo.GetCultures(CultureTypes.SpecificCultures).GroupBy(c =>
        (c.NumberFormat.NegativeSign, c.NumberFormat.PositiveSign, c.NumberFormat.NumberDecimalSeparator, c.Calendar.GetType(), c.TextInfo.ToLower('I'))).ToList();
    int wrong = 0;
    Parallel.ForEach(ways, new ParallelOptions { MaxDegreeOfParallelism = 6 }, way =>
    {
        CultureInfo.CurrentCulture = way.First();
        string failed = null;
        try { if (!GameDataBuilder.Build(any).AsSpan().SequenceEqual(right)) failed = "other data"; }
        catch (Exception e) { failed = e.Message; }
        if (failed == null)
            return;
        System.Threading.Interlocked.Add(ref wrong, way.Count());
        Console.WriteLine($"{string.Join(" ", way.Select(c => c.Name))}: {failed}");
    });
    Console.WriteLine(wrong == 0 ? $"ALL OK: the same data in {ways.Sum(w => w.Count())} languages" : $"{wrong} languages without their data");
    return wrong == 0 ? 0 : 1;
}

if (args.Length >= 3 && args[0] == "--text")
{
    // RomDataCheck --text <rom> <message number>...: its messages as the text tool reads them
    var textRom = Rom.Load(args[1]);
    var strings = Text.ReadStrings(textRom, textRom.Version?.Language ?? "us");
    Console.WriteLine($"{textRom.Version?.Name}: {strings.Count} messages");
    foreach (string number in args.Skip(2))
    {
        int i = Convert.ToInt32(number, 16);
        Console.WriteLine($"{i:X3}: {strings[i]}");
    }
    return 0;
}

if (args.Length >= 2 && args[0] == "--credits")
{
    // RomDataCheck --credits <rom>: the credits' words (kEnding_MapData), the staff roll's lines and the scenes'
    // captions as word numbers: where each version keeps its credits' letters.
    var cr = Rom.Load(args[1]);
    var assets = GameDataBuilder.Read(GameDataBuilder.Build(cr)).ToDictionary(x => x.Name, x => x.Data);
    var md = assets["kEnding_MapData"];
    Console.WriteLine("map " + string.Join(" ", Enumerable.Range(0, md.Length / 2).Select(i => $"{md[i * 2] | md[i * 2 + 1] << 8:x4}")));
    var co = assets["kEnding_Credits_Offs"];
    var ct = assets["kEnding_Credits_Text"];
    for (int i = 0; i < co.Length / 2; i++)
    {
        int o = co[i * 2] | co[i * 2 + 1] << 8;
        if (o >= ct.Length || ct[o] == 0xff) continue;
        int n = ct[o + 1];
        Console.WriteLine($"staff {i} " + BitConverter.ToString(ct, o + 2, (n + 1) >> 1));
    }
    var eo = assets["kEnding0_Offs"];
    var ed = assets["kEnding0_Data"];
    for (int sc = 0; sc + 1 < eo.Length / 2; sc++)
    {
        int a0 = eo[sc * 2] | eo[sc * 2 + 1] << 8, b0 = eo[sc * 2 + 2] | eo[sc * 2 + 3] << 8;
        while (a0 < b0)
        {
            int w1 = ed[a0 + 2] | ed[a0 + 3] << 8;
            int m = (w1 >> 9) & 0x7f;
            Console.WriteLine($"scene {sc} " + BitConverter.ToString(ed, a0 + 4, m + 1));
            a0 += 4 + m + 1;
        }
    }
    return 0;
}

if (args.Length >= 3 && args[0] == "--sheets")
{
    // RomDataCheck --sheets <rom A> <rom B> [dump folder]: each graphics sheet of the two versions, decompressed, compared (the
    // numbers a mod gives a sheet must mean the same pictures in every version).
    var ra = Rom.Load(args[1]);
    var rb = Rom.Load(args[2]);
    Console.WriteLine($"A: {ra.Version?.Name}\nB: {rb.Version?.Name}");
    byte[] Sheet(Rom r, int i, bool sprite)
    {
        var lay = r.Version.Layout;
        if (sprite && i < 12) return r.GetBytes(lay.CompSpritePtrs(r)[i], 0x600);
        int ptr = sprite ? lay.CompSpritePtrs(r)[i] : lay.CompBgPtrs(r)[i];
        return Decompress.Run(r, ptr, false, out _);
    }
    foreach (bool sprite in new[] { true, false })
    {
        int n = sprite ? RomLayout.SpriteGfxCount : RomLayout.BgGfxCount;
        for (int i = 0; i < n; i++)
        {
            byte[] sa = Sheet(ra, i, sprite), sb = Sheet(rb, i, sprite);
            if (sa.AsSpan().SequenceEqual(sb)) continue;
            int m = Math.Min(sa.Length, sb.Length);
            int eq = Enumerable.Range(0, m).Count(k => sa[k] == sb[k]);
            // where it went: the same pictures under another number?
            int moved = -1;
            for (int j = 0; j < n && moved < 0; j++)
                if (j != i && Sheet(rb, j, sprite).AsSpan().SequenceEqual(sa)) moved = j;
            if (args.Length > 3)   // [dump folder]: both sheets' bytes, to look at
            {
                File.WriteAllBytes(Path.Combine(args[3], $"{(sprite ? "spr" : "bg")}{i}_a.bin"), sa);
                File.WriteAllBytes(Path.Combine(args[3], $"{(sprite ? "spr" : "bg")}{i}_b.bin"), sb);
            }
            Console.WriteLine($"{(sprite ? "sprite" : "bg"),-6} sheet {i,3}: {sa.Length,5} / {sb.Length,5} bytes, {100.0 * eq / Math.Max(sa.Length, sb.Length),5:0.0}% the same{(moved >= 0 ? $", A's pictures are B's sheet {moved}" : "")}");
        }
    }
    return 0;
}

if (args.Length >= 2 && args[0] == "--patchable")
{
    int wrong = 0;
    bool IsPatchFile(string f) => Rom.PatchExtensions.Any(x => f.EndsWith(x, StringComparison.OrdinalIgnoreCase));
    var versions = args.Skip(1).Where(f => !IsPatchFile(f)).Select(Rom.Load).ToList();
    var patches = args.Skip(1).Where(IsPatchFile).ToList();
    // which version a patch is made for (an .ips does not say), whatever the player's order
    void For(string what, byte[] patch, Rom right)
    {
        var chosen = versions.Select(first => PatchedGame.For(versions.OrderByDescending(v => v == first).ToList(), patch).Original.Version.Label).ToList();
        // (Canada's French is France's but for a few words, Japan's three versions have the same text)
        bool ok = chosen.All(c => c == right.Version.Label || c.Contains("French") && right.Version.Language == "fr" || c == "France" && right.Version.Language == "fr-c" || c.StartsWith("Japan") && right.Version.Language == "ja");
        if (!ok) wrong++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} the version it is made for, {what}: {string.Join(", ", chosen.Distinct())}");
    }
    // the patches given after them (made for the USA's)
    foreach (string patch in patches)
        For(Path.GetFileName(patch), File.ReadAllBytes(patch), versions.First(v => v.Version.Language == "us"));
    foreach (var original in versions)
    {
        var L = original.Version.Layout;
        var right = GameDataBuilder.Read(GameDataBuilder.Build(original)).ToDictionary(a => a.Name, a => a.Data);
        var rightTables = Tables(GameDataBuilder.BuildTables(original));
        foreach (int trial in new[] { 0, 1, 2 })
        {
            bool moved = trial == 1, words = trial == 2;
            byte[] hacked = original.ToArray();
            int colour = original.Offset(L.Misc.First(m => m.Name == "kPalette_DungBgMain").Addr) + 2;
            hacked[colour] ^= 1;
            var where = "";
            if (moved)
            {
                Array.Resize(ref hacked, 0x200000);
                var code = RomLayout.CodePlaces.Of(original);
                // the first sound bank to bank 20, its address written one byte at a time
                Array.Copy(hacked, original.Offset(L.SoundBankIntro), hacked, 0x100000, 0x20000);
                foreach (var (usa, value) in new[] { (0x808902, 0x00), (0x808906, 0x80), (0x80890A, 0x20) })
                    hacked[original.Offset(code.Its(usa))] = (byte)value;
                // the letters to bank 24, or where the version's own text code reads them
                if (code.Its(0x8ECBB3) != 0)
                {
                    int letters = (original.GetByte(code.Its(0x8ECBB8)) | 0x80) << 16 | original.GetWord(code.Its(0x8ECBB3));
                    Array.Copy(hacked, original.Offset(letters), hacked, 0x120000, 0x2000);
                    hacked[original.Offset(code.Its(0x8ECBB8))] = 0x24;
                    (hacked[original.Offset(code.Its(0x8ECBB3))], hacked[original.Offset(code.Its(0x8ECBB3)) + 1]) = (0x00, 0x80);
                    where += $" letters {letters:X6}";
                }
                // every table named by 24-bit addresses alone, to banks 28 and on (what is there now: spoilt)
                int to = 0x140000;
                foreach (var (name, at, length) in new[] { ("Chests", L.Chests, 0x1f8), ("OwEntranceArea", L.OwEntranceArea, 0x102), ("OwEntrancePos", L.OwEntrancePos, 0x102), ("OwEntranceId", L.OwEntranceId, 0x81),
                    ("GfxPtrTable", L.GfxPtrTable, 223 * 3), ("OwHolePos", L.OwHolePos, 0x26), ("Entrances.Room", L.Entrances.Room, 0x10a), ("OwExits.Room", L.OwExits.Room, 0x9e) })
                {
                    var named = code.Naming(at);
                    if (named.Length == 0 || named.Any(o => (original.GetByte(o - 1) & 0x0f) != 0x0f))
                        continue;
                    Array.Copy(hacked, original.Offset(at), hacked, to, length);
                    hacked.AsSpan(original.Offset(at), length).Fill(0x55);
                    foreach (int o in named)
                        (hacked[original.Offset(o)], hacked[original.Offset(o) + 1], hacked[original.Offset(o) + 2]) = ((byte)to, (byte)(to >> 8 & 0x7f | 0x80), (byte)(to >> 15));
                    where += " " + name;
                    to += 0x1000;
                }
            }
            if (words)
            {
                // every letter another one, as a translation does (the commands, the words of its list and the spaces stay)
                var text = L.OwnText == null ? TextLanguages.OfPatched(Rom.From(hacked, original), GameParts.None) : null;
                int at = original.Offset(L.OwnText?.Messages ?? text.RomAddrs[0]);
                for (int banks = 0; ; )
                {
                    int c = hacked[at];
                    if (text == null ? at >= original.Offset(L.OwnText.MessagesEnd) : c == text.Finish)
                        break;
                    if (text != null && c == text.SwitchBank)
                    {
                        at = original.Offset(text.RomAddrs[++banks]);
                        continue;
                    }
                    if (c < 0x34)
                        hacked[at] = (byte)((c + 7) % 0x34);
                    // (Japan's: every byte from 0xF6 on is a command, some with a number after them)
                    at += text == null ? c >= 0xf6 ? 2 : 1 : c >= text.CommandStart && c < text.SwitchBank ? text.CommandLengths[c - text.CommandStart] : 1;
                }
            }
            var game = PatchedGame.Make(original, new Rom(hacked), "test");
            var mine = GameDataBuilder.Read(game.Data).ToDictionary(a => a.Name, a => a.Data);
            var myTables = Tables(game.Tables);
            var other = right.Keys.Union(mine.Keys).Where(n => !right.TryGetValue(n, out var one) || !mine.TryGetValue(n, out var two) || !(L.OwnText == null ? Same(n, one, two) : one.AsSpan().SequenceEqual(two) || n == "kEnding_Credits_Text" && Same(n, one, two)))
                .Concat(rightTables.Keys.Union(myTables.Keys).Where(n => !rightTables.TryGetValue(n, out var one) || !myTables.TryGetValue(n, out var two) || !one.AsSpan().SequenceEqual(two)).Select(n => "table " + n)).ToList();
            bool ok = other.Order().SequenceEqual(words ? new[] { "kDialogue", "kPalette_DungBgMain" } : new[] { "kPalette_DungBgMain" }) && game.NotRead == GameParts.None && !game.ChangesProgram;
            if (!ok) wrong++;
            Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {original.Version.Label}{(moved ? ", moved:" + where : words ? ", its words" : "")}: {string.Join(", ", other)}; changed {game.Changed}, not read {game.NotRead}, program {game.Program.Sum(p => p.Length)} "
                + string.Join(" ", game.Program.Take(8).Select(p => $"{0x80 + p.At / 0x8000:X2}:{0x8000 + p.At % 0x8000:X4}/{p.Length}")) + $", language {PatchedGame.LanguageOf(original, new Rom(hacked))}");
            if (words)
                For(original.Version.Label + "'s words", IpsOf(original.ToArray(), hacked), original);
        }
    }
    Console.WriteLine(wrong == 0 ? "ALL OK" : $"{wrong} wrong");
    return wrong;

    // the .ips between two ROMs
    static byte[] IpsOf(byte[] from, byte[] to)
    {
        var ips = new MemoryStream();
        ips.Write("PATCH"u8);
        bool Differs(int k) => k >= from.Length ? to[k] != 0 || k == to.Length - 1 : from[k] != to[k];
        for (int i = 0; i < to.Length; i++)
            if (Differs(i))
            {
                int n = 1;
                while (n < 0xffff && i + n < to.Length && Differs(i + n)) n++;
                ips.Write([(byte)(i >> 16), (byte)(i >> 8), (byte)i, (byte)(n >> 8), (byte)n]);
                ips.Write(to, i, n);
                i += n;
            }
        ips.Write("EOF"u8);
        return ips.ToArray();
    }

    static byte[][] Unpacked(byte[] packed)
    {
        int last = BitConverter.ToUInt16(packed, packed.Length - 2), size = last < 8192 ? 2 : 4, count = last & 8191, from = count * size;
        int At(int i) => i == 0 ? 0 : i > count ? packed.Length - 2 - from : size == 2 ? BitConverter.ToUInt16(packed, (i - 1) * 2) : BitConverter.ToInt32(packed, (i - 1) * 4);
        return Enumerable.Range(0, count + 1).Select(i => packed[(from + At(i))..(from + At(i + 1))]).ToArray();
    }

    // (the patched reading keeps every word of the ROM's list, those no message uses too, and only the lines of the credits that are shown)
    static bool Same(string name, byte[] one, byte[] two)
    {
        if (name == "kEnding_Credits_Text")
            return one.AsSpan().StartsWith(two);
        if (name != "kDialogue" || one.AsSpan().SequenceEqual(two))
            return one.AsSpan().SequenceEqual(two);
        byte[][] a = Unpacked(Unpacked(one)[0]), b = Unpacked(Unpacked(two)[0]);
        return a[1].AsSpan().SequenceEqual(b[1]) && Unpacked(a[0]).Zip(Unpacked(b[0])).All(w => w.First.AsSpan().SequenceEqual(w.Second));
    }

    static System.Collections.Generic.Dictionary<string, byte[]> Tables(byte[] file)
    {
        var r = new System.Collections.Generic.Dictionary<string, byte[]>();
        if (file == null) return r;
        using var reader = new BinaryReader(new MemoryStream(file));
        reader.ReadBytes(5);
        r["language"] = reader.ReadBytes(reader.ReadByte());
        r["code"] = reader.ReadBytes(reader.ReadByte());
        for (int n = reader.ReadInt32(); n > 0; n--)
        {
            string name = System.Text.Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadByte()));
            r[name] = reader.ReadBytes(reader.ReadInt32());
        }
        return r;
    }
}

if (args.Length >= 4 && args[0] == "--patched")
{
    byte[] patch;
    if (args[2].EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
    {
        using var zip = System.IO.Compression.ZipFile.OpenRead(args[2]);
        using var entry = zip.Entries.Single(e => Rom.PatchExtensions.Any(x => e.Name.EndsWith(x, StringComparison.OrdinalIgnoreCase))).Open();
        var ms = new MemoryStream();
        entry.CopyTo(ms);
        patch = ms.ToArray();
    }
    else
        patch = File.ReadAllBytes(args[2]);
    var hack = Rom.Patched(Rom.Load(args[1]), patch);
    Console.WriteLine($"{hack.Version?.Name ?? "not known"} ({hack.Sha1})");
    if (hack.Version is not { Supported: true })   // what of it Triforge plays
    {
        var game = PatchedGame.Make(Rom.Load(args[1]), patch, Path.GetFileNameWithoutExtension(args[2]));
        Console.WriteLine($"{game.Rom.Sha1}, {game.Rom.Length} bytes\nchanged: {game.Changed}\nnot read: {game.NotRead}\nprogram: {game.ChangesProgram}, {game.Program.Sum(p => p.Length)} bytes");
        Console.WriteLine($"odd: {game.Odd}");
        foreach (string why in game.Why)
            Console.WriteLine($"  why {why}");
        foreach (var (at, length) in game.Program.Take(args.Length > 4 ? int.Parse(args[4]) : 20))
            Console.WriteLine($"  {0x80 + at / 0x8000:X2}:{0x8000 + at % 0x8000:X4} {length}");
        foreach (var t in game.Rom.Version.Layout.CodeTables ?? [])
            Console.WriteLine($"  table {t.Name} {t.Addr:X6} {t.Count}");
        File.WriteAllBytes(args[3], game.Data);
        File.WriteAllBytes(Path.ChangeExtension(args[3], ".tables"), game.Tables);
        return 0;
    }
    File.WriteAllBytes(args[3], GameDataBuilder.Build(hack));
    if (GameDataBuilder.BuildTables(hack) is { } hackTables)
        File.WriteAllBytes(Path.ChangeExtension(args[3], ".tables"), hackTables);
    return 0;
}

// --unknown USA_ROM PATCH_OR_ROM : a hack Triforge knows, read as if it did not know it (PatchedGame): where the two readings differ
if (args.Length >= 3 && args[0] == "--unknown")
{
    var original = Rom.Load(args[1]);
    byte[] file = File.ReadAllBytes(args[2]);
    var right = Rom.IsPatch(file) ? Rom.Patched(original, file) : new Rom(file);
    var game = PatchedGame.Make(original, new Rom(right.ToArray()), "unknown");
    Console.WriteLine($"{right.Version?.Name}\nchanged: {game.Changed}\nnot read: {game.NotRead}\nprogram: {game.Program.Sum(p => p.Length)} bytes in {game.Program.Count} places");
    var wanted = GameDataBuilder.Read(GameDataBuilder.Build(right));
    var mineData = GameDataBuilder.Read(game.Data).ToDictionary(x => x.Name, x => x.Data);
    int identical = 0;
    foreach (var (name, data) in wanted)
        if (mineData.TryGetValue(name, out var its) && its.AsSpan().SequenceEqual(data)) identical++;
        else Console.WriteLine($"  {name,-34} {data.Length,7} / {its?.Length ?? -1,7} bytes");
    Console.WriteLine($"{identical} of {wanted.Count} assets identical");
    var L = game.Rom.Version.Layout;
    foreach (var t in right.Version.Layout.CodeTables ?? [])
        if (L.CodeTables.FirstOrDefault(x => x.Name == t.Name) is not { } mine) Console.WriteLine($"  {t.Name}: not taken (as the USA's, or not known)");
        else if (!game.Rom.GetBytes(mine.Addr, mine.Count).AsSpan().SequenceEqual(right.GetBytes(t.Addr, mine.Count))) Console.WriteLine($"  {t.Name}: {t.Addr:X6} {t.Count} / {mine.Addr:X6} {mine.Count}");
    return 0;
}

if (args.Length >= 3 && args[0] == "--versions")
{
    var ra = Rom.Load(args[1]);
    var rb = Rom.Load(args[2]);
    Console.WriteLine($"A: {ra.Version?.Name ?? ra.Sha1}\nB: {rb.Version?.Name ?? rb.Sha1}");
    var da = GameDataBuilder.Read(GameDataBuilder.Build(ra));
    byte[] fileB = GameDataBuilder.Build(rb);
    if (args.Length > 3)
    {
        File.WriteAllBytes(args[3], fileB);
        if (GameDataBuilder.BuildTables(rb) is { } tables)
            File.WriteAllBytes(Path.ChangeExtension(args[3], ".tables"), tables);
    }
    var db = GameDataBuilder.Read(fileB);
    int same = 0;
    for (int i = 0; i < da.Count; i++)
    {
        var (name, va) = da[i];
        var vb = db[i].Data;
        if (db[i].Name != name) { Console.WriteLine($"#{i}: name {name} != {db[i].Name}"); continue; }
        if (va.AsSpan().SequenceEqual(vb)) { same++; continue; }
        int n = Math.Min(va.Length, vb.Length);
        int eq = Enumerable.Range(0, n).Count(k => va[k] == vb[k]);
        Console.WriteLine($"{name,-34} {va.Length,7} / {vb.Length,7} bytes, {100.0 * eq / Math.Max(1, Math.Max(va.Length, vb.Length)),5:0.0}% the same");
    }
    Console.WriteLine($"{same} of {da.Count} assets identical");
    return 0;
}

string romPath = args.Length > 0 ? args[0] : Path.Combine(refDir, "zelda3.sfc");
string refPath = args.Length > 1 ? args[1] : Path.Combine(refDir, "zelda3_assets.dat");
var rom = Rom.Load(romPath);
Console.WriteLine($"ROM {rom.Sha1}: {rom.Version?.Name ?? "unknown"}");
if (args.Length > 3 && args[3] == "--dump-music")
{
    foreach (string song in Music.Songs)
    {
        var e = Music.Extract(rom, RomLayout.Us, song);
        File.WriteAllText(Path.Combine(args[2], $"sound_{song}.txt"), e.SongText);
        if (e.SfxText != null) File.WriteAllText(Path.Combine(args[2], "sfx.txt"), e.SfxText);
    }
    return 0;
}
if (rom.Version?.Layout == RomLayout.Us)
{
    // the graphics' addresses the game's own table gives: the asset tool's (tables.py)
    bool ptrs = RomLayout.Us.CompSpritePtrs(rom).SequenceEqual(Names.CompSpritePtrsUs) && RomLayout.Us.CompBgPtrs(rom).SequenceEqual(Names.CompBgPtrsUs);
    Console.WriteLine(ptrs ? "graphics' table: the asset tool's kCompSpritePtrs / kCompBgPtrs" : "graphics' table: DIFFERENT from the asset tool's");
}
var sw = Stopwatch.StartNew();
byte[] made = GameDataBuilder.Build(rom, null, (f, what) => { });
Console.WriteLine($"made {made.Length} bytes in {sw.ElapsedMilliseconds} ms");
if (args.Length > 2)
    File.WriteAllBytes(args[2], made);
byte[] reference = File.ReadAllBytes(refPath);
var a = GameDataBuilder.Read(made);
var b = GameDataBuilder.Read(reference);
int bad = 0;
for (int i = 0; i < Math.Max(a.Count, b.Count); i++)
{
    if (i >= a.Count || i >= b.Count) { Console.WriteLine($"#{i}: missing ({(i < a.Count ? a[i].Name : "-")} / {(i < b.Count ? b[i].Name : "-")})"); bad++; continue; }
    if (a[i].Name != b[i].Name) { Console.WriteLine($"#{i}: name {a[i].Name} != {b[i].Name}"); bad++; continue; }
    if (!a[i].Data.AsSpan().SequenceEqual(b[i].Data))
    {
        int at = Enumerable.Range(0, Math.Min(a[i].Data.Length, b[i].Data.Length)).FirstOrDefault(k => a[i].Data[k] != b[i].Data[k], -1);
        Console.WriteLine($"#{i} {a[i].Name}: {a[i].Data.Length} / {b[i].Data.Length} bytes, first difference at {at}");
        bad++;
    }
}
bool same2 = made.AsSpan().SequenceEqual(reference);
Console.WriteLine(same2 ? "OK: identical to the asset tool's file" : $"DIFFERENT: {bad} asset(s)");
return same2 ? 0 : 1;
