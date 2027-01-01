#!/usr/bin/env python3
"""The small pictures of the launcher's new look (src/Triforge.Launcher/ui/img): the frames, the cards' insides, what drifts over them and
Triforge's three triangles. All of them are drawn here, nothing comes from the game; UiStyle.cs draws the same for the game's menus.

Usage: python tools/launcher_look.py        (needs numpy and Pillow; writes the pictures again)
"""
import os
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'src', 'Triforge.Launcher', 'ui', 'img')
INK = (8, 6, 10)

# each style: its main metal and its other one (light, middle, dark), the plate's line, the insides (cards, then pages and questions), its corners
STYLES = {
    'night': dict(main=((255, 236, 90), (226, 160, 32), (140, 88, 18)), side=((232, 150, 88), (164, 94, 50), (88, 48, 30)), plate=((250, 190, 96), (120, 74, 34)),
                  card=((9, 10, 20), (20, 23, 40)), page=((10, 10, 34), (26, 28, 84)), drift=(120, 140, 255), corner='stud'),
    'dark': dict(main=((238, 214, 255), (158, 112, 222), (78, 42, 132)), side=((188, 160, 206), (110, 84, 138), (56, 40, 78)), plate=((214, 170, 255), (92, 56, 140)),
                 card=((13, 7, 22), (30, 14, 46)), page=((18, 6, 34), (56, 20, 88)), drift=(214, 96, 255), corner='spike'),
    'forest': dict(main=((226, 200, 128), (146, 110, 52), (72, 54, 26)), side=((164, 176, 104), (92, 104, 52), (46, 56, 28)), plate=((222, 200, 120), (88, 80, 38)),
                   card=((8, 15, 10), (18, 34, 20)), page=((8, 20, 10), (28, 62, 28)), drift=(150, 220, 90), corner='leaf'),
}
CORNERS = {   # D the dark line, W white, L light, M middle, G a leaf's green, H its light
    'stud': ['DDDDDD', 'DWMLMD', 'DMWWLD', 'DLWWM.', 'DMLM..', 'DD....'],
    'spike': ['DDDDDD', 'DWWLMD', 'DWLMD.', 'DLMD..', 'DMD...', 'DD....'],
    'leaf': ['DDDDDD', 'DHHGGD', 'DHGHGD', 'DGHGGD', 'DGGGD.', 'DDDD..'],
}


def save(name, a):
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)


def cloudy(n, cells, seed, flat=1):
    """Soft noise that goes on into itself, 0 to 1; `flat`: how much longer than high its shapes are."""
    rnd, a = np.random.default_rng(seed), np.zeros((n, n))
    def way(o):
        x = np.linspace(0, o, n, endpoint=False); i = x.astype(int); f = x - i
        return i, f * f * (3 - 2 * f)
    for k, w in ((1, 1), (2, .5), (4, .25)):
        g = np.pad(rnd.random((cells * flat * k, cells * k)), ((0, 1), (0, 1)), mode='wrap')
        (i, f), (j, e) = way(cells * k), way(cells * flat * k)
        a += w * ((g[np.ix_(j, i)] * (1 - f)[None] + g[np.ix_(j, i + 1)] * f[None]) * (1 - e)[:, None]
                  + (g[np.ix_(j + 1, i)] * (1 - f)[None] + g[np.ix_(j + 1, i + 1)] * f[None]) * e[:, None])
    return (a - a.min()) / (a.max() - a.min())


def frame(name, metal, corner):
    """48 x 48, its edge 6: a dark line, two rows of worked metal, a pale line, a shade inside; the style's sign at each corner."""
    n = 48
    hi, mid, lo = (np.array(c, float) for c in metal)
    yy, xx = np.mgrid[0:n, 0:n]
    d = np.minimum(np.minimum(xx, yy), np.minimum(n - 1 - xx, n - 1 - yy))
    top, left = yy == d, (xx == d) & (yy != d)
    foot = (n - 1 - yy == d) & ~top & ~left
    grain = np.array([0, 0, .1, .1, -.06, -.06, .05, 0, -.1, -.1, 0, .08])[np.where(top | foot, xx, yy) % 12]
    t = np.clip(np.where(top, .86, np.where(left, .68, np.where(foot, .34, .44))) + grain, 0, 1)[..., None]
    c = np.where(t > .5, mid + (hi - mid) * (t * 2 - 1), lo + (mid - lo) * t * 2)
    im = np.zeros((n, n, 4))
    im[d == 0] = (*INK, 255)
    for k, light in ((1, 1.12), (2, .86)):
        im[d == k, :3] = np.minimum(c[d == k] * light, 255); im[d == k, 3] = 255
    im[d == 3, :3] = np.array((236, 228, 214)) * np.where(top | left, 1, .86)[d == 3][:, None]; im[d == 3, 3] = 255
    im[d == 4] = (0, 0, 0, 110); im[d == 5] = (0, 0, 0, 45)
    ink = {'D': INK, 'W': (255, 255, 255), 'L': np.minimum(hi * 1.1, 255), 'M': mid, 'G': (58, 132, 50), 'H': (150, 214, 96)}
    for y, row in enumerate(CORNERS[corner]):
        for x, sign in enumerate(row):
            if sign != '.':
                for Y in (y, n - 1 - y):
                    for X in (x, n - 1 - x):
                        im[Y, X] = (*ink[sign], 255)
    save(name, im)


def plate(name, line):
    n = 24
    yy, xx = np.mgrid[0:n, 0:n]
    d = np.minimum(np.minimum(xx, yy), np.minimum(n - 1 - xx, n - 1 - yy))
    g = (1 - (yy + xx) / (2 * n))[..., None]
    im = np.zeros((n, n, 4))
    im[d == 0] = (*INK, 255); im[d == 2] = (0, 0, 0, 90)
    im[d == 1, :3] = (np.array(line[0]) * g + np.array(line[1]) * (1 - g))[d == 1]; im[d == 1, 3] = 255
    save(name, im)


def leaves(n, seed, count):
    """Where leaves are, light at their ribs: 0 none, 1 a leaf, 2 its rib."""
    rnd, a = np.random.default_rng(seed), np.zeros((n, n), int)
    for _ in range(count):
        x, y, w, way = rnd.integers(0, n), rnd.integers(0, n), rnd.integers(9, 17), rnd.choice([-1, 1])
        for i in range(w):
            half = int(round(np.sin(np.pi * (i + .5) / w) * w * .26))
            for j in range(-half, half + 1):
                a[(y + j + way * i // 2) % n, (x + i) % n] = 2 if j == 0 and i < w - 2 else 1
    return a


def inside(name, colors, seed, stars=0, flat=1, leafy=False):
    n = 160
    level = np.floor(cloudy(n, 4 if flat == 1 else 2, seed, flat) * 7)[..., None] / 6
    if leafy:   # (some in the light, some as shadows)
        for k, by in ((1, .34), (2, -.42), (3, .2)):
            a = leaves(n, seed + k, 34)[..., None]
            level = np.where(a == 2, level + by * 1.7, np.where(a == 1, level + by, level))
        level = np.clip(level, 0, 1.15)
    im = np.array(colors[0]) + (np.array(colors[1], float) - colors[0]) * np.minimum(level, 1.15)
    rnd = np.random.default_rng(seed)
    for i in range(stars):
        y, x = rnd.integers(0, n, 2)
        v = .7 if i % 20 == 0 else .45 if i % 3 == 0 else .25
        im[y, x] = im[y, x] * (1 - v) + np.array((196, 206, 255)) * v
    save(name, im)


def drift(name, color, style, page):
    """What moves over an inside, see-through: thin clouds, or the light between leaves; on the page stars and fireflies too (none behind words)."""
    n = 160
    im = np.zeros((n, n, 4)); im[..., :3] = color
    if style == 'forest':
        rnd = np.random.default_rng(5)
        im[..., 3] = np.floor(np.clip(cloudy(n, 5, 21) * 2.2 - 1.05, 0, 1) * 6) / 6 * 40 * (leaves(n, 9, 40) == 0)
        for _ in range(8 if page else 0):
            x, y = rnd.integers(0, n, 2)
            for dx, dy, v in ((0, 0, 230), (1, 0, 80), (-1, 0, 80), (0, 1, 80), (0, -1, 80)):
                im[(y + dy) % n, (x + dx) % n] = (236, 255, 130, v)
    elif style == 'dark':
        im[..., 3] = np.floor(np.clip(cloudy(n, 2, 47, 5) * 2 - .85, 0, 1) * 8) / 8 * 66
    else:
        im[..., 3] = np.floor(np.clip(cloudy(n, 3, 31, 2) * 1.9 - .75, 0, 1) * 8) / 8 * 46
        for x, y in () if not page else ((21, 40), (77, 118), (130, 66), (104, 14), (52, 88)):
            im[y, x] = (226, 232, 255, 150)
    if not page:
        im[..., 3] *= .7
    save(name, im)


def triangles(name, w, h, edge):
    """Triforge's sign: three equal-sided triangles, gold, teal and amber, as in its logo. A triangle is w x h pixels, h = 0.87 w."""
    W, H = 2 * w + 1, 2 * h + 1
    im = np.zeros((H, W, 4), np.uint8)
    inks = [((255, 248, 170), (248, 208, 56), (196, 128, 22)), ((190, 255, 250), (52, 198, 204), (14, 116, 132)), ((255, 214, 140), (236, 142, 36), (160, 78, 14))]
    for (cx, top), (hi, mid, lo) in zip(((w, 0), (w // 2, h + 1), (w + 1 + w // 2, h + 1)), inks):
        for y in range(h):
            half = int(w // 2 * y / (h - 1) + .5)
            for x in range(-half, half + 1):
                im[top + y, cx + x] = (*(lo if y == h - 1 or half - x < edge and x > 0 else hi if x + half < edge else mid), 255)
    Image.fromarray(im).save(os.path.join(OUT, name + '.png'), optimize=True)


if __name__ == '__main__':
    for style, s in STYLES.items():
        frame(f'{style}-main', s['main'], s['corner']); frame(f'{style}-side', s['side'], s['corner']); plate(f'{style}-plate', s['plate'])
        shape = dict(flat=4 if style == 'dark' else 1, leafy=style == 'forest')
        inside(f'{style}-card', s['card'], 7, **shape); inside(f'{style}-page', s['page'], 11, stars={'night': 70, 'dark': 24}.get(style, 0), **shape)
        drift(f'{style}-drift', s['drift'], style, False); drift(f'{style}-flow', s['drift'], style, True)
    for name, metal in (('green', ((110, 226, 96), (44, 150, 44), (20, 88, 30))), ('red', ((255, 96, 72), (206, 30, 28), (118, 10, 18))),
                        ('blue', ((130, 176, 255), (56, 92, 196), (26, 44, 116))), ('stone', ((150, 150, 166), (96, 98, 116), (52, 54, 70)))):
        frame('fr-' + name, metal, 'stud')
    triangles('px-tri', 15, 13, 2); triangles('px-tri-s', 7, 6, 1)
