#!/usr/bin/env python3
"""Triforge's own texts - the launcher's and the game's menus - for their translation.

One file per language, src/Triforge/Languages/<code>.po (the translators' usual format: Poedit opens it, so does any text editor): the
English text, then the translation; one file serves the launcher and the game. This tool gathers the English texts from the sources, writes
the empty file they start from (Triforge.pot), and brings every language up to date: what is translated stays, the new texts are added
empty, those that are gone are taken away.

Usage: python tools/texts.py [--check]        (after a build of the game: it says its own texts, --texts-export)
  --check: writes nothing; says what each language misses. Refused (exit code 1): a text whose {0} are not the English one's, or a
           Triforge.pot that is no longer the sources' (run this tool again, commit).
"""
import argparse, os, re, subprocess, sys, tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOLDER = os.path.join(ROOT, 'src', 'Triforge', 'Languages')
UI = os.path.join(ROOT, 'src', 'Triforge.Launcher', 'ui')
HOLE = '\ue000'          # where a text has something put in it


# ---- the page's sources (JavaScript): every string and template, the expressions in a template looked through too

def literals(src):
    """(said, text) of each string or template (said: given to T); ${...} is HOLE, and what it holds is looked through in its turn."""
    out, i, n, last = [], 0, len(src), ''
    while i < n:
        c = src[i]
        if src.startswith('//', i):
            i = src.find('\n', i) if src.find('\n', i) >= 0 else n
        elif src.startswith('/*', i):
            i = src.index('*/', i) + 2
        elif c == '/' and (not last or last in '(,=:[!&|?{};>+'):      # a regular expression
            i += 1
            inside = False
            while src[i] != '/' or inside:
                if src[i] == '\\': i += 1
                elif src[i] == '[': inside = True
                elif src[i] == ']': inside = False
                i += 1
            i += 1
            last = '/'
        elif c in '\'"':
            j, text = i + 1, ''
            while src[j] != c:
                if src[j] == '\\': text += escape(src[j + 1]); j += 2
                else: text += src[j]; j += 1
            out.append((src.endswith('T(', 0, i), text)); i = j + 1; last = c
        elif c == '`':
            said = src.endswith('T(', 0, i)
            i, text, inner = template(src, i + 1)
            out.append((said, text)); out += inner; last = '`'
        else:
            if not c.isspace(): last = c
            i += 1
    return out


def escape(c):
    return {'n': '\n', 't': '\t'}.get(c, c)


def template(src, i):
    text, inner = '', []
    while src[i] != '`':
        if src[i] == '\\': text += escape(src[i + 1]); i += 2
        elif src.startswith('${', i):
            depth, j = 1, i + 2
            while depth:                                            # the end of the expression, its own strings jumped over
                c = src[j]
                if c in '\'"':
                    j += 1
                    while src[j] != c: j += 2 if src[j] == '\\' else 1
                elif c == '`': j = template(src, j + 1)[0] - 1
                elif c == '{': depth += 1
                elif c == '}': depth -= 1
                j += 1
            code = src[i + 2:j - 1]
            inner += literals(code)
            text += '<i>' if re.fullmatch(r'P?I\.\w+', code) else HOLE     # (an icon stands between texts, as a tag does)
            i = j
        else: text += src[i]; i += 1
    return i + 1, text, inner


ENTITIES = {'&amp;': '&', '&lt;': '<', '&gt;': '>', '&quot;': '"', '&nbsp;': '\u00a0'}
ATTRIBUTE = re.compile(r'(?:aria-label|title|placeholder|data-tip)="([^"]*)"')
TAG = re.compile(r'<[/!a-zA-Z][^<>]*>')


def pieces(text):
    """The texts a piece of the page shows: between its tags, and in the attributes that are read."""
    if '<' in text or '>' in text:
        for a in ATTRIBUTE.findall(text): yield a, True
        for t in re.split(r'<[/!a-zA-Z][^<>]*>|<[/!a-zA-Z][^<>]*$|^[^<>]*"\s*/?>', text): yield t, True
    else:
        yield text, False


NOT_TEXTS = set('''Escape Enter Tab Backspace Delete End Shift Nunito Fraunces'''.split())


def shown(t, page):
    """A text a player reads (page: found between tags), rather than a name of the code."""
    t = t.replace(HOLE, '')
    if not re.search(r'[A-Za-z]{2}', t) or re.search(r'[{}]|=[^ ]|[^ ]=|;($|[a-z-]+:)|\d+px\b|\\|^\.\w+-', t): return False
    if page: return True
    if t in NOT_TEXTS or re.fullmatch(r'[A-Z]+', t): return False
    if re.fullmatch(r'\S+', t): return re.fullmatch(r"[A-Z][a-z’']+[.…:!?]?", t) is not None
    return re.match(r'[A-Z“"0-9✓+⏱]', t.strip()) is not None or (' ' in t.strip() and re.search(r'[.?…]$|^ +(will|does|is|are) ', t) is not None)


def tidy(text):
    """The text as the page shows it, its holes numbered {0}, {1}...; '' if there is nothing to translate."""
    for k, v in ENTITIES.items(): text = text.replace(k, v)
    text = re.sub(r'[ \t\r\n]+', ' ', text).strip(' ')
    for n in range(text.count(HOLE)): text = text.replace(HOLE, '{%d}' % n, 1)
    return text


def launcher():
    found = []
    for name in ('app.js', 'saves.js', 'phone.js', 'pad.js'):
        with open(os.path.join(UI, name), encoding='utf-8-sig') as f: src = f.read()
        for one, more in re.findall(r"\bplural\((?:[^()']|\([^()]*\))*,\s*'([^']+)'(?:,\s*'([^']+)')?\)", src):      # "1 mod", "2 mods"
            found += [('{0} ' + one, 'the launcher'), ('{0} ' + (more or one + 's'), 'the launcher')]
        for said, text in literals(src):
            if said: found.append((tidy(text), 'the launcher'))
            for t, page in pieces(text):
                for paragraph in t.split('\n\n'):
                    if shown(paragraph, page):
                        found += [(tidy(part), 'the launcher') for part in paragraph.split(' · ') if re.search(r'[A-Za-z]{2}', part.replace(HOLE, ''))]
    # what the program itself says (a refusal, a failure): the sentences of its code
    said = re.compile(r'(?:Language\.Say|(?<![\w.])T)\("([^"\\]*)"[,)]')      # (T: the remake's, Host/FirstQuest/Said.cs)
    code = os.path.join(ROOT, 'src', 'Triforge.Launcher')
    for folder in (os.path.join(code, 'Model'), os.path.join(code, 'Shell'), os.path.join(ROOT, 'src', 'Triforge.Android')):
        for name in sorted(os.listdir(folder)):
            if not name.endswith('.cs') or name.startswith('SelfTest'): continue
            with open(os.path.join(folder, name), encoding='utf-8-sig') as f: src = f.read()
            src = re.sub(r'(?m)^\s*//.*$', '', src)
            found += [(t, 'the launcher') for t in said.findall(src)]
            for m in re.finditer(r'(\$?)"((?:[^"\\]|\\.)*)"', src):
                t = re.sub(r'\{[^{}]*\}', HOLE, m[2]) if m[1] else m[2]
                if '{' in t: continue
                t = t.replace('\\"', '"').replace('\\n', '\n')
                if re.match(r"^[A-Z“" + HOLE + r"][^<>=|]* [^<>=|]*[.?!…]$", t, re.S) or re.search(r'Exception\(\$?$', src[max(0, m.start() - 12):m.start()]) and t.count(' ') > 1:
                    if re.search(r'[A-Za-z]{2}', t.replace(HOLE, '')): found.append((tidy(t), 'the launcher'))
    # the game's own, written where they are said
    for project in ('Triforge.Engine', 'Triforge.Presentation', 'Triforge.Api', 'Triforge'):
        for folder, folders, names in os.walk(os.path.join(ROOT, 'src', project)):
            folders.sort(key=str.lower)                             # (the same order on every system)
            if re.search(r'[\\/](bin|obj)([\\/]|$)', folder): continue
            for name in sorted(n for n in names if n.endswith('.cs')):
                with open(os.path.join(folder, name), encoding='utf-8-sig') as f:
                    found += [(t, 'the game') for t in said.findall(f.read())]
    return found


def game():
    """The texts of the game's own screens, as the game says them (EngineTexts): on a computer, then those of a phone (--TF_TOUCH)."""
    built = [os.path.join(ROOT, 'src', 'Triforge', 'bin', conf, 'net9.0', 'Triforge' + ('.exe' if os.name == 'nt' else '')) for conf in ('Debug', 'Release')]
    built = [exe for exe in built if os.path.exists(exe)]
    if not built: sys.exit('Build the game first: dotnet build src/Triforge')
    found = []
    for on in ([], ['--TF_TOUCH=1']):
        out = os.path.join(tempfile.mkdtemp(), 'texts.txt')
        subprocess.run([max(built, key=os.path.getmtime), '--texts-export', out, *on], check=True)
        with open(out, encoding='utf-8') as f: found += [tuple(line.split('\x1f')) for line in f.read().split('\x1e') if line]
    return found


# ---- the files

def quote(t):
    q = lambda s: '"' + s.replace('\\', '\\\\').replace('"', '\\"').replace('\n', '\\n').replace('\t', '\\t') + '"'
    if '\n' not in t: return q(t)
    return '""\n' + '\n'.join(q(p) for p in t.splitlines(True))


def read(path):
    """The translations of a .po: {English: translation}, and its first lines (the header)."""
    entries, header, cur, field, fuzzy = {}, '', {}, None, False
    def end():
        nonlocal cur, fuzzy, header
        if 'msgid' in cur:
            if cur['msgid'] == '': header = cur.get('msgstr', '')
            elif cur.get('msgstr') and not fuzzy: entries[cur['msgid']] = cur['msgstr']
        cur, fuzzy = {}, False
    with open(path, encoding='utf-8-sig') as f:
        for line in f:
            line = line.strip()
            m = re.match(r'(msgid|msgstr)\s+(".*")$', line)
            if line.startswith('#') or not line:
                if 'msgstr' in cur: end()
                if line.startswith('#,') and 'fuzzy' in line: fuzzy = True
                continue
            if m:
                if m[1] == 'msgid' and 'msgstr' in cur: end()
                field = m[1]; cur[field] = unquote(m[2])
            elif line.startswith('"') and field: cur[field] += unquote(line)
    end()
    return entries, header


def unquote(s):
    return re.sub(r'\\(.)', lambda m: escape(m[1]), s[1:-1])


def write(path, header, texts, done):
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('msgid ""\nmsgstr ' + quote(header) + '\n')
        for t, where in texts:
            f.write('\n#. ' + where + '\nmsgid ' + quote(t) + '\nmsgstr ' + quote(done.get(t, '')) + '\n')


def letters():
    """The letters the game's fonts have (Content/Fonts/*.spritefont): those of its menus' text, a Chinese one's too."""
    out = set()
    for name in ('LoadingText', 'HanText'):
        with open(os.path.join(ROOT, 'src', 'Triforge', 'Content', 'Fonts', name + '.spritefont'), encoding='utf-8-sig') as f:
            for a, b in re.findall(r'<Start>&#(\d+);</Start><End>&#(\d+);</End>', f.read()): out.update(map(chr, range(int(a), int(b) + 1)))
    return out


def holes(t): return re.findall(r'\{\d+(?::[^{}]*)?\}', t)


def main():
    a = argparse.ArgumentParser(); a.add_argument('--check', action='store_true'); check = a.parse_args().check
    seen, texts = {}, []
    for t, where in launcher() + game():
        if not re.search(r'[A-Za-z]{2}', t): continue
        if t in seen:
            if where not in texts[seen[t]][1].split('; '): texts[seen[t]] = (t, texts[seen[t]][1] + '; ' + where) if len(texts[seen[t]][1]) < 120 else texts[seen[t]]
            continue
        seen[t] = len(texts); texts.append((t, where))
    os.makedirs(FOLDER, exist_ok=True)
    start = 'Project-Id-Version: Triforge\nMIME-Version: 1.0\nContent-Type: text/plain; charset=UTF-8\nContent-Transfer-Encoding: 8bit\nLanguage: \nX-Name: \n'
    pot, bad = os.path.join(FOLDER, 'Triforge.pot'), 0
    if not check: write(pot, start, texts, {})
    else:
        now = os.path.join(tempfile.mkdtemp(), 'Triforge.pot'); write(now, start, texts, {})
        if not os.path.exists(pot) or open(pot, encoding='utf-8').read() != open(now, encoding='utf-8').read():
            print('Triforge.pot is not up to date: python tools/texts.py, then commit'); bad = 1
    print(f'{len(texts)} texts')
    for name in sorted(os.listdir(FOLDER)):
        if not name.endswith('.po'): continue
        done, header = read(os.path.join(FOLDER, name))
        wrong = [t for t in done if t in seen and not set(holes(done[t])) <= set(holes(t))]      # (one may be left out)
        missing = sum(1 for t, _ in texts if t not in done)
        print(f'{name}: {len(texts) - missing} translated, {missing} to do' + (f', {len(wrong)} whose {{0}} are not the English ones' if wrong else ''))
        for t in wrong: print('   ', repr(t), '->', repr(done[t]))
        bad += len(wrong)
        lost = {c for t, where in texts if where != 'the launcher' for c in done.get(t, '') if c > ' '} - letters()
        if lost: print(f'    letters the game has no font for: {"".join(sorted(lost))} (Chinese ones: python tools/han_fonts.py)')
        if not check: write(os.path.join(FOLDER, name), header, texts, done)
    sys.exit(1 if bad else 0)


if __name__ == '__main__': main()
