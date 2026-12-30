# The tables of the code a patch may change, in each version: src/Triforge.RomData/RomLayout.Modified.Places.cs.
#   python -I tools/RomData/gen_modified_layout.py <USA rom> <the other versions' roms...>
# 1. The tables of the code the game can take from its data (VersionTables): the port's own values looked for in the USA's ROM.
# 2. The same in each other version: the same bytes, with the same code around them (its own list in RomLayout.cs has those that differ).
# 3. The instructions of the USA's code RomLayout.Modified.cs reads (UsaCode there), found in each other version by the code around them.
# Run it again after a table is added to VersionTables; what it cannot place it prints.
import collections, glob, hashlib, os, re, sys

os.chdir(os.path.dirname(os.path.abspath(__file__)) + '/../..')
rom = open(sys.argv[1], 'rb').read()
rom = rom[0x200:] if len(rom) & 0x7fff == 0x200 else rom
def off(a): return ((a >> 16) & 0x7f) * 0x8000 + (a & 0x7fff)
def ea(o): return 0x800000 | (o // 0x8000) << 16 | 0x8000 + o % 0x8000

src = {}
for f in glob.glob('src/Triforge.Game/**/*.cs', recursive=True):
    g = f.replace('\\', '/')
    if '/obj/' not in g and '/bin/' not in g:
        src[g] = open(f, encoding='utf-8-sig', errors='replace').read()

known = {}
for l in open('tools/RomData/code_operands.txt', encoding='utf-8'):
    m = re.match(r'(k\w+)\s+([0-9A-F]{2}):([0-9A-F]{4})\s+(\d+)(w?)\s', l)
    if m:
        known[m[1]] = (0x800000 | int(m[2], 16) << 16 | int(m[3], 16), int(m[4]), m[5] == 'w')
for f in ('src/Triforge.RomData/RomLayout.Russian.cs', 'src/Triforge.RomData/RomLayout.cs'):
    t = open(f, encoding='utf-8-sig').read()
    if f.endswith('RomLayout.cs'):
        t = t[t.index('RomLayout MakeParallelWorlds()'):t.index('public static readonly RomLayout Jp ')]
    for m in re.finditer(r'new\("(\w+)", (true|false), (0x[0-9a-fA-F]+), (\d+|0x[0-9a-fA-F]+|\d+ \* \d+)\)', t):
        known.setdefault(m[1], (int(m[3], 16), eval(m[4]), m[2] == 'true'))
# tables whose own values the port has in another form (or only a part of the ROM's): their place read in the disassembly
GIVEN = {
    'kHudTilemapRightPart': (0x8DFE9D, 12, True), 'kAttract_Legendgraphics_0': (0x8CFAC2, 158, False), 'kAttract_Legendgraphics_1': (0x8CFB5F, 238, False),
    'kMainTilesets': (0x80E073, 296, False), 'kAuxTilesets': (0x80DD97, 328, False), 'kSpriteTilesets': (0x80DB57, 576, False), 'kPoly_Models': (0x89FF8C, 116, False),
    'kAttract_Legendgraphics_2': (0x8CFC4C, 200, False), 'kAttract_Legendgraphics_3': (0x8CFD13, 266, False), 'kDungPalinfos': (0x8ED460, 164, False), 'kSpotlight_delta_size': (0x80F29F, 4, True),
}
# not here: the port's own names, tables only some versions have, words in the code's instructions (RomLayout.Modified.cs)
SKIP = {'kCredits_Letters', 'kEnding_Credits_DigitChar', 'kMap16ToOwnNumber', 'kSpeedMod', 'kHudItemLabel'}

def number(x):
    x = re.sub(r'\((?:u?short|s?byte|int|uint)\)', '', x.strip()).rstrip('uU')
    try: return eval(x, {'__builtins__': {}}, {})
    except Exception: return None

def values(own, f):
    x = number(own)
    if isinstance(x, int): return [x]
    m = re.search(r'\{([^{}]*)\}', own, re.S)
    if not m and re.fullmatch(r'[\w.]+', own):
        n = own.split('.')[-1]
        for g in [f] + [k for k in src if k != f]:
            m = re.search(r'[\]\s]' + n + r'\s*(?:=>|=)\s*(?:new\s*[\w]*\s*\[[^\]]*\]\s*)?\{([^{}]*)\}', src.get(g, ''), re.S)
            if m: break
    if not m: return None
    v = [number(p) for p in re.sub(r'//[^\n]*|/\*.*?\*/', '', m[1], flags=re.S).split(',') if p.strip()]
    return v if v and all(isinstance(x, int) for x in v) else None

uses = collections.OrderedDict()
for f, t in src.items():
    for m in re.finditer(r'VersionTables\.(Bytes|SBytes|Words|Shorts|LowBytes|BytesPrefix|WordsPrefix|Byte|Word)\(\s*"(\w+)"\s*,\s*', t):
        i = j = m.end()
        d = 0
        while not (t[j] == ')' and d == 0):
            d += t[j] in '([{'
            d -= t[j] in ')]}'
            j += 1
        uses.setdefault(m[2], []).append((m[1], re.sub(r'//[^\n]*', '', t[i:j]).strip(), f))
tables, unplaced = [], []
for n in GIVEN:
    uses.setdefault(n, [])
for n, u in uses.items():
    if n in SKIP or n.startswith('kPw_'):
        continue
    if n in GIVEN:
        tables.append((n, *GIVEN[n]))
        continue
    v = None
    for kind, own, f in u:
        v = values(own, f)
        if v: break
    if not v:
        unplaced.append(n)
        continue
    words = kind in ('Word', 'Words', 'Shorts', 'LowBytes', 'WordsPrefix')
    b = b''.join((x & (0xffff if words else 0xff)).to_bytes(2 if words else 1, 'little') for x in v)
    if n in known:
        a, c, w = known[n]
        r = rom[off(a):off(a) + c * (2 if w else 1)]
        if r == b[:len(r)] and len(r) == len(b):
            tables.append((n, a, c, w))
            continue
    h, i = [], -1
    if len(b) >= 4:
        while (i := rom.find(b, i + 1)) >= 0: h.append(ea(i))
    if len(h) == 1: tables.append((n, h[0], len(v), words))
    else: unplaced.append(n)
print('not placed:', ' '.join(unplaced))


# ---- the other versions
VERSIONS = {'E7E852F0': ('jp10', 'Jp', None), '52F470C8': ('jp11', 'Jp11', None), '6D9FA900': ('jp12', 'Jp12', None), '7C073A22': ('eu', 'Eu', 'Europe'),
            '229364A1': ('fr', 'Fr', 'France'), '2E624949': ('de', 'De', 'Germany'), 'C1C6C7F7': ('fc', 'Fc', 'Canada')}
layouts = open('src/Triforge.RomData/RomLayout.cs', encoding='utf-8-sig').read()
operands = open('src/Triforge.RomData/RomLayout.Operands.cs', encoding='utf-8-sig').read()
code = [int(x, 16) for x in re.findall(r'0x[0-9A-F]{6}', re.search(r'UsaCode =>? ?new\[\]\s*\{(.*?)\};', open('src/Triforge.RomData/RomLayout.Modified.cs', encoding='utf-8-sig').read(), re.S)[1])]

# Japan's Palette_GetOwBgColor, twice in its code: the one that ends as the USA's (the other, 0x32 before, goes on in its caller)
GIVEN_CODE = {0x8ED625: 0x8CFFC6, 0x8ED640: 0x8CFFE1, 0x8ED645: 0x8CFFE6, 0x8ED64F: 0x8CFFF0}

def between(text, start, end):
    i = text.index(start)
    j = text.find(end, i + len(start))
    return text[i:j if j > 0 else len(text)]

def own_lists(layout, own_operands):
    """The names a version has in its own lists: read there, not here."""
    t = between(layouts, 'public static readonly RomLayout %s = new()' % layout, 'public static readonly RomLayout ')
    if own_operands: t += between(operands, 'Raw[] %sOperands' % own_operands, 'public static Raw[]')
    return set(re.findall(r'(?:new)?\("(\w+)", ', t))

def around(d, p, k, size):
    """How many of the 24 bytes on each side are the same."""
    return sum(rom[p - j] == d[k - j] for j in range(1, 25)) + sum(rom[p + size + j] == d[k + size + j] for j in range(24) if k + size + j < len(d))

def same_place(d, a, size, bytes_too, least):
    """Where the thing at a in the USA's is in d: the best place by the code around it; None when it is not sure."""
    p, found, i = off(a), [], -1
    w = rom[p:p + size] if bytes_too else rom[p - 1:p]   # (an operand: its instruction's first byte)
    while (i := d.find(w, i + 1)) >= 0:
        k = i if bytes_too else i + 1
        if k >= 24 and rom[p - 1] == d[k - 1] or bytes_too and size >= 8: found.append((around(d, p, k, size), -abs(k - p), k))
        if len(found) > 200000: break
    found.sort(reverse=True)
    # (the code around it, well before the next one's)
    if not found or found[0][0] < least or len(found) > 1 and size < 8 and found[0][0] - found[1][0] < 8: return None
    return found[0][2]

others = []
for path in sys.argv[2:]:
    d = open(path, 'rb').read()
    d = d[0x200:] if len(d) & 0x7fff == 0x200 else d
    v = VERSIONS.get(hashlib.sha1(d).hexdigest()[:8].upper())
    if not v:
        print('not a version:', path)
        continue
    own = own_lists(v[1], v[2])
    its, missing = [], []
    for n, a, c, w in sorted(tables, key=lambda t: t[1]):
        size = c * (2 if w else 1)
        k = None if n in own else same_place(d, a, size, True, 8 if size >= 8 else 20)
        its.append(ea(k) if k is not None else 0)
        if k is None and n not in own: missing.append(n)
    where = [off(GIVEN_CODE[a]) if v[0].startswith('jp') and a in GIVEN_CODE else None if v[0] in ('fr', 'de', 'fc') and a >> 16 == 0x8D
        else same_place(d, a, 2, False, 20) for a in code]   # (these three have no ITEM and DO in the item menu)
    print(v[0], 'tables not placed:', ' '.join(missing) or 'none', '| code not placed:', ' '.join('%06X' % a for a, k in zip(code, where) if k is None) or 'none')
    others.append((v[0], its, [ea(k) if k is not None else 0 for k in where]))

def lines(v):
    return ''.join('            ' + ', '.join('0x%06X' % x if x else '0' for x in v[i:i + 14]) + ',\n' for i in range(0, len(v), 14))

out = """// Generated by tools/RomData/gen_modified_layout.py from the player's ROMs: the tables of the code the game can take from its data
// (VersionTables) and the instructions a patch changes when it moves the data, in each version (RomLayout.Modified.cs).
using System.Collections.Generic;

namespace Triforge.RomData;

public sealed partial class RomLayout
{
    /// <summary>The tables of the USA's code the game can take from its data: at their place in the USA's ROM.</summary>
    private static Raw[] UsaTables => new Raw[]
    {
"""
for n, a, c, w in sorted(tables, key=lambda t: t[1]):
    out += '        new("%s", %s, 0x%06X, %d),\n' % (n, 'true' if w else 'false', a, c)
out += """    };

    /// <summary>These tables in the other versions, where they are the USA's own (0: that version's list has it, or it has none), by the
    /// version's code.</summary>
    private static Dictionary<string, int[]> TablesOfOthers => new()
    {
"""
for v, t, _ in sorted(others): out += '        ["%s"] = new[]\n        {\n%s        },\n' % (v, lines(t))
out += """    };

    /// <summary>The instructions of <see cref="UsaCode"/> in the other versions (0: that version has none).</summary>
    private static Dictionary<string, int[]> CodeOfOthers => new()
    {
"""
for v, _, c in sorted(others): out += '        ["%s"] = new[]\n        {\n%s        },\n' % (v, lines(c))
out += '    };\n}\n'
open('src/Triforge.RomData/RomLayout.Modified.Places.cs', 'w', encoding='utf-8', newline='\n').write(out)
print(len(tables), 'tables,', len(others), 'other versions')
