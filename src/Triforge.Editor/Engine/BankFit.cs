using Avalonia;

namespace Triforge.Editor.Engine;

/// <summary>
/// Lays a whole bank at once. The cells are taken one after the other around the shape, and the best beginnings are kept
/// for every way the open end can look: so two ends always meet, which choosing tile after tile cannot promise.
/// </summary>
internal static class BankFit
{
    internal sealed record Result(Dictionary<PixelPoint, int> Pieces, int Broken);
    private const float kOther = 1, kUnsure = 4, kBroken = 1000;
    /// <summary>How hard to look: how far behind the best one a beginning may be and still go on, and how many go on.</summary>
    internal readonly record struct Effort(float Behind, int Keep);
    internal static readonly Effort Quick = new(60, 1500), Thorough = new(400, 8000);
    private const int kRoots = 12;
    private static readonly PixelPoint[] kSides = { new(1, 0), new(0, 1), new(-1, 0), new(0, -1) };

    /// <summary>
    /// Fits <paramref name="cells"/>. <paramref name="inside"/>: the wanted lake or height; <paramref name="inner"/>: a cell well
    /// inside (<see cref="BankTiles.Inner"/>); <paramref name="around"/>: the pieces a cell that stays can count as (none: it does not matter);
    /// <paramref name="strict"/>: nothing at all rather than a bank with a gap (null).
    /// </summary>
    internal static Result Fit(BankTiles bank, IReadOnlyCollection<PixelPoint> cells, Func<PixelPoint, bool> inside, Func<PixelPoint, bool> inner,
        Func<PixelPoint, IReadOnlyList<int>> around, Effort effort, bool strict)
    {
        var found = new Dictionary<PixelPoint, int>();
        int broken = 0;
        if (cells.Count == 0) return new(found, 0);
        var depth = Depth(cells, inside);
        var left = cells.ToHashSet();
        foreach (var start in cells.OrderBy(p => p.Y).ThenBy(p => p.X))
        {
            if (!left.Remove(start)) continue;
            var part = new List<PixelPoint> { start };
            for (int i = 0; i < part.Count; i++)
                foreach (var d in kSides) if (left.Remove(part[i] + d)) part.Add(part[i] + d);
            broken += Part(bank, part, depth, inside, inner, around, found, effort, strict);
            if (strict && broken > 0) return null;
        }
        return new(found, broken);
    }

    private static int Part(BankTiles bank, List<PixelPoint> cells, Func<PixelPoint, float[]> depth, Func<PixelPoint, bool> inside,
        Func<PixelPoint, bool> inner, Func<PixelPoint, IReadOnlyList<int>> around, Dictionary<PixelPoint, int> found, Effort effort, bool strict)
    {
        int n = cells.Count, m = bank.Count;
        var at = new Dictionary<PixelPoint, int>();
        for (int i = 0; i < n; i++) at[cells[i]] = i;
        var next = new int[n * 4];
        var can = new ulong[n * 2];
        var cost = new float[n * m];
        var held = new bool[n * 4];   // a bank that stays is beside it there
        for (int c = 0; c < n; c++)
        {
            var d = depth(cells[c]);
            bool mine = inside(cells[c]), middle = inner(cells[c]);
            for (int k = 0; k < m; k++)
            {
                if (middle && !bank.Inner[k]) continue;
                can[c * 2 + (k >> 6)] |= 1UL << (k & 63);
                cost[c * m + k] = Cost(bank, k, d) + (bank.Lake && mine && k == bank.Ground ? 6 : 0);
            }
            for (int s = 0; s < 4; s++)
            {
                next[c * 4 + s] = at.TryGetValue(cells[c] + kSides[s], out int o) ? o : -1;
                if (next[c * 4 + s] >= 0) continue;
                var fix = around(cells[c] + kSides[s]);
                if (fix == null || fix.Count == 0) continue;
                // What stays: the pieces that fit it, those that surely do before those known by their edge.
                held[c * 4 + s] = fix.All(f => f != bank.Ground && f != bank.Fill);
                ulong a = 0, b = 0, sa = 0, sb = 0, ma = 0, mb = 0;
                foreach (int f in fix)
                {
                    int o2 = (((s + 2) & 3) * m + f) * 2;
                    a |= bank.May[o2]; b |= bank.May[o2 + 1]; sa |= bank.Sure[o2]; sb |= bank.Sure[o2 + 1]; ma |= bank.Meant[o2]; mb |= bank.Meant[o2 + 1];
                }
                for (int k = 0; k < m; k++)
                {
                    ulong bit = 1UL << (k & 63);
                    if (((k < 64 ? a : b) & bit) == 0) cost[c * m + k] += kBroken;
                    else if (((k < 64 ? sa : sb) & bit) == 0) cost[c * m + k] += ((k < 64 ? ma : mb) & bit) != 0 ? kOther : kUnsure;
                }
            }
        }
        if (!Narrow(bank, n, next, can, cost) && strict) return 1;
        // Two ways to go: from one place both ways (good for plain shapes), and once around (good for winding ones).
        var best = Walk(bank, n, next, can, cost, Both(n, next), 0, effort, strict, out int broken, out float sum);
        var order = Around(cells, at, next, held, out int cut);
        var other = Walk(bank, n, next, can, cost, order, cut, effort, strict, out int gaps, out float total);
        if (best == null && other == null) return 1;
        if (best == null || other != null && (gaps < broken || gaps == broken && total < sum - .01f)) { best = other; broken = gaps; sum = total; }
        for (int c = 0; c < n; c++) found[cells[c]] = best[c];
        return broken;
    }

    // How far a piece is from what was drawn: water outside, ground inside, and rock far from the line between them.
    private static float Cost(BankTiles bank, int piece, float[] depth)
    {
        var share = bank.Share[piece];
        float sum = 0;
        for (int i = 0; i < 16; i++)
        {
            float s = depth[i];
            int o = i * BankTiles.Kinds;
            float rock = Math.Max(0, s - .5f) * 1.5f + Math.Max(0, s - 2) * 8 + Math.Max(0, -s - .5f) * (bank.Lake ? .7f : 2);
            sum += share[o + BankTiles.Rock] * rock;
            if (bank.Lake)
                sum += share[o + BankTiles.Wet] * Math.Max(0, -s) * 2.5f +
                       (share[o + BankTiles.High] + share[o + BankTiles.Low] + share[o + BankTiles.Either]) * Math.Max(0, s) * 1.5f;
            else
                sum += share[o + BankTiles.High] * Math.Max(0, -s) * 2 + share[o + BankTiles.Low] * (Math.Max(0, s) + Math.Max(0, s - 1)) * 2;
        }
        return sum * 10;
    }

    // Takes out the pieces that no neighbour can follow. Where that would leave a cell with nothing, all is kept as it was:
    // the bank cannot be closed there, and the walk below finds the least bad place for the gap.
    private static bool Narrow(BankTiles bank, int n, int[] next, ulong[] can, float[] cost)
    {
        int m = bank.Count;
        var was = (ulong[])can.Clone();
        for (int c = 0; c < n; c++)
            for (int k = 0; k < m; k++)
                if (cost[c * m + k] >= kBroken) can[c * 2 + (k >> 6)] &= ~(1UL << (k & 63));
        var queue = new Queue<int>(Enumerable.Range(0, n));
        var waits = Enumerable.Repeat(true, n).ToArray();
        while (queue.TryDequeue(out int c))
        {
            waits[c] = false;
            for (int s = 0; s < 4; s++)
            {
                int o = next[c * 4 + s];
                if (o < 0) continue;
                ulong a = 0, b = 0;
                int back = ((s + 2) & 3) * m;
                for (int w = 0; w < 2; w++)
                    for (ulong bits = can[o * 2 + w]; bits != 0; bits &= bits - 1)
                    {
                        int i = (back + w * 64 + System.Numerics.BitOperations.TrailingZeroCount(bits)) * 2;
                        a |= bank.May[i]; b |= bank.May[i + 1];
                    }
                ulong na = can[c * 2] & a, nb = can[c * 2 + 1] & b;
                if (na == can[c * 2] && nb == can[c * 2 + 1]) continue;
                can[c * 2] = na; can[c * 2 + 1] = nb;
                if ((na | nb) == 0) { Array.Copy(was, can, can.Length); return false; }
                for (int q = 0; q < 4; q++)
                {
                    int u = next[c * 4 + q];
                    if (u >= 0 && !waits[u]) { waits[u] = true; queue.Enqueue(u); }
                }
                if (!waits[c]) { waits[c] = true; queue.Enqueue(c); }
            }
        }
        return true;
    }

    // The order that keeps the open end short.
    private static int[] Both(int n, int[] next)
    {
        var order = new List<int>(n);
        var done = new bool[n];
        var open = new int[n];   // its neighbours still to come
        var since = new int[n];
        for (int c = 0; c < n; c++) for (int s = 0; s < 4; s++) if (next[c * 4 + s] >= 0) open[c]++;
        var edge = new List<int>();
        int clock = 0;
        int first = Enumerable.Range(0, n).OrderBy(c => open[c]).First();
        edge.Add(first); since[first] = ++clock;
        while (edge.Count > 0)
        {
            int best = -1, score = int.MaxValue;
            foreach (int c in edge)
            {
                int grow = open[c] > 0 ? 1 : 0;
                for (int s = 0; s < 4; s++) { int o = next[c * 4 + s]; if (o >= 0 && done[o] && open[o] == 1) grow--; }
                int v = grow * 65536 + since[c];
                if (v < score) { score = v; best = c; }
            }
            edge.Remove(best); done[best] = true; order.Add(best);
            for (int s = 0; s < 4; s++)
            {
                int o = next[best * 4 + s];
                if (o < 0) continue;
                open[o]--;
                if (!done[o] && since[o] == 0) { since[o] = ++clock; edge.Add(o); }
            }
        }
        return order.ToArray();
    }

    // The order: once around, from a bank that stays or else from a straight piece where it is thinnest. Going both ways at the same time would
    // double the open end, and with it square the number of beginnings to keep.
    private static int[] Around(List<PixelPoint> cells, Dictionary<PixelPoint, int> at, int[] next, bool[] held, out int start)
    {
        int n = cells.Count;
        List<int> cut = null;
        int side = 0, best = int.MaxValue;
        for (int c = 0; c < n; c++)
            for (int s = 0; s < 2; s++)
            {
                if (next[c * 4 + s + 2] >= 0) continue;   // (only where a row begins)
                var row = Row(c, s);
                int even = 0;
                for (int way = -1; way <= 1; way += 2)
                    for (int i = 1; i <= 4; i++, even++)
                        if (!at.TryGetValue(new PixelPoint(cells[c].X + kSides[1 - s].X * i * way, cells[c].Y + kSides[1 - s].Y * i * way), out int o) || next[o * 4 + s + 2] >= 0 || Row(o, s).Count != row.Count) break;
                int score = row.Count * 2 - even;
                for (int way = 0; way < 4; way += 2)
                {
                    int from = (1 - s + way + 2) & 3, here = row.Any(o => held[o * 4 + from]) ? score - 100 : score;
                    if (here < best) { best = here; cut = row; side = (from + 2) & 3; }
                }
            }
        List<int> Row(int c, int s)
        {
            var r = new List<int>();
            for (; c >= 0; c = next[c * 4 + s]) r.Add(c);
            return r;
        }
        // How far each cell is from the cut, going round; then what lies on the cut's other side only.
        var far = Enumerable.Repeat(-1, n).ToArray();
        var queue = new Queue<int>();
        foreach (int c in cut) far[c] = 0;
        foreach (int c in cut) if (next[c * 4 + side] is >= 0 and var o) { far[o] = 1; queue.Enqueue(o); }
        int last = 0;
        for (int turn = 0; turn < 2; turn++)
        {
            while (queue.TryDequeue(out int c))
                for (int s = 0; s < 4; s++)
                    if (next[c * 4 + s] is >= 0 and var o && far[o] < 0) { far[o] = far[c] + 1; last = Math.Max(last, far[o]); queue.Enqueue(o); }
            foreach (int c in cut) if (next[c * 4 + ((side + 2) & 3)] is >= 0 and var o && far[o] < 0) { far[o] = last + 1; queue.Enqueue(o); }
        }
        // Along that way, first the cells that close others.
        var order = new List<int>(cut);
        start = cut.Count;
        var done = new bool[n]; var open = new int[n]; var seen = new bool[n];
        for (int c = 0; c < n; c++) for (int s = 0; s < 4; s++) if (next[c * 4 + s] >= 0) open[c]++;
        var edge = new List<int>();
        foreach (int c in cut) Take(c);
        void Take(int c)
        {
            done[c] = true; seen[c] = true; edge.Remove(c);
            for (int s = 0; s < 4; s++)
                if (next[c * 4 + s] is >= 0 and var o) { open[o]--; if (!seen[o]) { seen[o] = true; edge.Add(o); } }
        }
        while (edge.Count > 0)
        {
            int pick = -1, score = int.MaxValue;
            foreach (int c in edge)
            {
                int grow = open[c] > 0 ? 1 : 0;
                for (int s = 0; s < 4; s++) if (next[c * 4 + s] is >= 0 and var o && done[o] && open[o] == 1) grow--;
                int v = (far[c] * 2 + grow * 3) * 4096 + c;
                if (v < score) { score = v; pick = c; }
            }
            if (edge.Count > 0 && done[pick]) { edge.Remove(pick); continue; }
            order.Add(pick); Take(pick);
        }
        return order.ToArray();
    }

    private static int[] Walk(BankTiles bank, int n, int[] next, ulong[] can, float[] cost, int[] order, int cut, Effort effort, bool strict, out int broken, out float total)
    {
        int m = bank.Count;
        // Each cell holds a place in the open end from when it is laid until its last neighbour is.
        var turn = new int[n];
        for (int i = 0; i < n; i++) turn[order[i]] = i;
        var place = new int[n];
        var free = new SortedSet<int>();
        int places = 0;
        var leaves = new List<int>[n];
        for (int i = 0; i < n; i++)
        {
            int c = order[i];
            if (free.Count > 0) { place[c] = free.Min; free.Remove(place[c]); } else place[c] = places++;
            var gone = leaves[i] = new();
            for (int s = 0; s < 4; s++)
            {
                int o = next[c * 4 + s];
                if (o >= 0 && turn[o] < i && Last(o) == i) gone.Add(o);
            }
            if (Last(c) <= i) gone.Add(c);
            foreach (int o in gone) free.Add(place[o]);
        }
        int Last(int c)
        {
            int r = -1;
            for (int s = 0; s < 4; s++) if (next[c * 4 + s] is >= 0 and var o) r = Math.Max(r, turn[o]);
            return r;
        }
        static ulong Mix(int c, int k)
        {
            ulong z = unchecked((ulong)(c * 256 + k + 1) * 0x9E3779B97F4A7C15UL);
            z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
            return z ^ (z >> 27);
        }
        var from = new int[n][]; var took = new byte[n][];
        var ends = new byte[places]; var sum = new float[1]; var gaps = new int[1]; var mark = new ulong[1];
        int count = 1;
        // The best few ways to begin each go all around: only at the end it shows which of them the other end fits.
        // (chosen a few rows on, when only real banks are left of them)
        int chosen = Math.Min(n, cut * 4) - 1;
        var root = new byte[1];
        // The ways on from the beginnings so far; two that leave the same open end are one (found by its mark).
        var newCost = new float[1024]; var newFrom = new int[1024]; var newPiece = new byte[1024]; var newMark = new ulong[1024]; var newGaps = new int[1024];
        var table = new int[1 << 12]; var used = new int[1 << 12]; int age = 0;
        var laid = new (int Side, int Place)[4];
        for (int i = 0; i < n; i++)
        {
            int c = order[i], ways = 0, before = 0;
            age++;
            for (int s = 0; s < 4; s++) if (next[c * 4 + s] is >= 0 and var o && turn[o] < i) laid[before++] = (((s + 2) & 3) * m, place[o]);
            bool stays = !leaves[i].Contains(c);
            var gone = leaves[i].Where(o => o != c).ToArray();
            for (int e = 0; e < count; e++)
            {
                int at = e * places;
                ulong a = can[c * 2], b = can[c * 2 + 1];
                for (int l = 0; l < before; l++)
                {
                    int q = (laid[l].Side + ends[at + laid[l].Place]) * 2;
                    a &= bank.May[q]; b &= bank.May[q + 1];
                }
                if ((a | b) == 0) { a = can[c * 2]; b = can[c * 2 + 1]; }   // no way on: the least bad gap
                ulong rest = mark[e];
                foreach (int o in gone) rest ^= Mix(o, ends[at + place[o]]);
                for (int w = 0; w < 2; w++)
                    for (ulong bits = w == 0 ? a : b; bits != 0; bits &= bits - 1)
                    {
                        int bit = System.Numerics.BitOperations.TrailingZeroCount(bits), k = w * 64 + bit;
                        float v = sum[e] + cost[c * m + k];
                        int g = gaps[e] + (cost[c * m + k] >= kBroken ? 1 : 0);
                        for (int l = 0; l < before; l++)
                        {
                            int q = (laid[l].Side + ends[at + laid[l].Place]) * 2 + w;
                            if ((bank.Sure[q] >> bit & 1) != 0) continue;
                            if ((bank.May[q] >> bit & 1) == 0) { v += kBroken; g++; }
                            else v += (bank.Meant[q] >> bit & 1) != 0 ? kOther : kUnsure;
                        }
                        ulong h = stays ? rest ^ Mix(c, k) : rest;
                        int at2 = (int)(h & (ulong)(table.Length - 1)), old = -1;
                        while (used[at2] == age)
                        {
                            if (newMark[table[at2]] == h) { old = table[at2]; break; }
                            at2 = (at2 + 1) & (table.Length - 1);
                        }
                        if (old < 0)
                        {
                            old = ways++;
                            used[at2] = age; table[at2] = old;
                            if (ways == newCost.Length)
                            {
                                int more = ways * 2;
                                Array.Resize(ref newCost, more); Array.Resize(ref newFrom, more); Array.Resize(ref newPiece, more); Array.Resize(ref newMark, more); Array.Resize(ref newGaps, more);
                            }
                        }
                        else if (v >= newCost[old]) continue;
                        newCost[old] = v; newFrom[old] = e; newPiece[old] = (byte)k; newMark[old] = h; newGaps[old] = g;
                        if (ways * 2 > table.Length)
                        {
                            table = new int[table.Length * 2]; used = new int[table.Length];
                            for (int j = 0; j < ways; j++)
                            {
                                int p = (int)(newMark[j] & (ulong)(table.Length - 1));
                                while (used[p] == age) p = (p + 1) & (table.Length - 1);
                                used[p] = age; table[p] = j;
                            }
                        }
                    }
            }
            int left = 0;
            var least = new float[kRoots]; Array.Fill(least, float.MaxValue);
            for (int j = 0; j < ways; j++) { int x = root[newFrom[j]]; least[x] = Math.Min(least[x], newCost[j]); }
            float first = least.Min();
            var pick = new int[ways]; var by = new double[ways];
            for (int j = 0; j < ways; j++)
            {
                float l = least[root[newFrom[j]]];
                if (newCost[j] > l + effort.Behind || l > first + effort.Behind * 2) continue;
                // (the same cost: the one found first, so that the same stroke always gives the same bank)
                by[left] = Math.Round(newCost[j], 3) + j * 1e-9; pick[left++] = j;
            }
            if (strict && first >= kBroken) { broken = 1; total = first; return null; }
            if (left > effort.Keep || i == chosen)
            {
                Array.Sort(by, pick, 0, left);
                if (i != chosen)
                {
                    var each = new int[kRoots]; int alive = least.Count(l => l <= first + effort.Behind * 2), good = 0;
                    for (int j = 0; j < left; j++) if (each[root[newFrom[pick[j]]]]++ < effort.Keep / alive) pick[good++] = pick[j];
                    left = good;
                }
            }
            var nextRoot = new byte[left];
            if (i == chosen)
            {
                var kinds = new Dictionary<ulong, int>();
                var stay = order.Take(cut).Where(o => Last(o) > i).ToArray();
                int good = 0;
                for (int j = 0; j < left; j++)
                {
                    ulong h = 0;
                    foreach (int o in stay) h ^= Mix(o, o == c ? newPiece[pick[j]] : ends[newFrom[pick[j]] * places + place[o]]);
                    if (!kinds.TryGetValue(h, out int kind)) { if (kinds.Count == kRoots) continue; kinds[h] = kind = kinds.Count; }
                    pick[good] = pick[j]; nextRoot[good++] = (byte)kind;
                }
                left = good;
            }
            else for (int j = 0; j < left; j++) nextRoot[j] = root[newFrom[pick[j]]];
            var nextEnds = new byte[left * places]; var nextSum = new float[left]; var nextGaps = new int[left]; var nextMark = new ulong[left];
            from[i] = new int[left]; took[i] = new byte[left];
            for (int j = 0; j < left; j++)
            {
                int x = pick[j];
                Array.Copy(ends, newFrom[x] * places, nextEnds, j * places, places);
                nextEnds[j * places + place[c]] = newPiece[x];
                nextSum[j] = newCost[x]; nextGaps[j] = newGaps[x]; nextMark[j] = newMark[x];
                from[i][j] = newFrom[x]; took[i][j] = newPiece[x];
            }
            ends = nextEnds; sum = nextSum; gaps = nextGaps; mark = nextMark; root = nextRoot; count = left;
        }
        int end = 0;
        for (int j = 1; j < count; j++) if (sum[j] < sum[end]) end = j;
        broken = gaps[end]; total = sum[end];
        var r = new int[n];
        for (int i = n - 1; i >= 0; i--) { r[order[i]] = took[i][end]; end = from[i][end]; }
        return r;
    }

    // How deep each of a cell's 16 parts lies inside the line, in tiles (below 0: outside). The line runs half a tile inside
    // what was drawn, where the bank's middle belongs.
    private static Func<PixelPoint, float[]> Depth(IReadOnlyCollection<PixelPoint> cells, Func<PixelPoint, bool> inside)
    {
        const int margin = 5;
        int x0 = cells.Min(p => p.X) - margin, y0 = cells.Min(p => p.Y) - margin;
        int w = cells.Max(p => p.X) + margin + 1 - x0, h = cells.Max(p => p.Y) + margin + 1 - y0;
        var full = new bool[w * 4, h * 4];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!inside(new(x0 + x, y0 + y))) continue;
                for (int j = 0; j < 16; j++) full[x * 4 + (j & 3), y * 4 + (j >> 2)] = true;
            }
        var to = Away(full, false); var of = Away(full, true);
        return p =>
        {
            var r = new float[16];
            for (int j = 0; j < 16; j++)
            {
                int x = (p.X - x0) * 4 + (j & 3), y = (p.Y - y0) * 4 + (j >> 2);
                float d = full[x, y] ? MathF.Sqrt(to[x, y]) * 4 - 2 : 2 - MathF.Sqrt(of[x, y]) * 4;
                r[j] = (d - 8) / 16;
            }
            return r;
        };
    }

    // The square of the way to the nearest point that is (or is not) inside, for all points: rows, then columns.
    private static float[,] Away(bool[,] full, bool value)
    {
        int w = full.GetLength(0), h = full.GetLength(1);
        const float far = 1e6f;
        var r = new float[w, h];
        for (int y = 0; y < h; y++)
        {
            float d = 1000;
            for (int x = 0; x < w; x++) { d = full[x, y] == value ? 0 : d + 1; r[x, y] = d; }
            d = 1000;
            for (int x = w - 1; x >= 0; x--) { d = full[x, y] == value ? 0 : d + 1; r[x, y] = Math.Min(r[x, y], d); }
        }
        var line = new float[h]; var v = new int[h]; var z = new float[h + 1];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++) line[y] = Math.Min(far, r[x, y] * r[x, y]);
            int k = 0; v[0] = 0; z[0] = -far * 4; z[1] = far * 4;
            for (int q = 1; q < h; q++)
            {
                float s;
                while ((s = (line[q] + q * q - line[v[k]] - v[k] * v[k]) / (2 * q - 2 * v[k])) <= z[k]) k--;
                v[++k] = q; z[k] = s; z[k + 1] = far * 4;
            }
            k = 0;
            for (int q = 0; q < h; q++)
            {
                while (z[k + 1] < q) k++;
                r[x, q] = (q - v[k]) * (q - v[k]) + line[v[k]];
            }
        }
        return r;
    }
}
