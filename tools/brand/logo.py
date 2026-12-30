#!/usr/bin/env python3
"""Triforge Trilogy's own logo: logo.py. Its name alone. Letters: Vollkorn and Nunito (OFL, in the launcher)."""
import os
import cairosvg
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'src'); F = R + '/Triforge.Launcher/ui/fonts/'

def text(font, s, size, x, y, gap=0.0):
    g, m, k = font.getGlyphSet(), font.getBestCmap(), size / font['head'].unitsPerEm
    d, at = '', x
    for i, c in enumerate(s):
        n = m[ord(c)]; p = SVGPathPen(g); g[n].draw(TransformPen(p, (k, 0, 0, -k, at, y))); d += p.getCommands()
        at += g[n].width * k + (gap if i < len(s) - 1 else 0)
    return d, at

big = TTFont(F + 'Vollkorn-Bold.ttf')
small = TTFont(F + 'Nunito.ttf')
if 'fvar' in small: small = instantiateVariableFont(small, {'wght': 800})

DEFS = '<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff0a8"/><stop offset=".5" stop-color="#f8bf3c"/><stop offset="1" stop-color="#d97a14"/></linearGradient></defs>'

def wide():
    a, end = text(big, 'TRIFORGE', 330, 40, 330, 6); size = 172
    n = text(small, 'TRILOGY', size, 0, 0)[1]; b, _ = text(small, 'TRILOGY', size, 54, 525, (end - 64 - n) / 6)
    w = end + 40
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w:.0f} 600">{DEFS}<path d="{a}" fill="none" stroke="#3a1f05" stroke-width="22" stroke-linejoin="round" opacity=".55"/><path d="{a}" fill="url(#g)"/><path d="{b}" fill="none" stroke="#062a2c" stroke-width="14" stroke-linejoin="round" opacity=".5"/><path d="{b}" fill="#6be4da"/></svg>', w

svg, w = wide()
open(R + '/../tools/brand/logo.svg', 'w').write(svg)
cairosvg.svg2png(svg.encode(), write_to=R + '/Triforge/Branding/triforge_logo.png', output_height=600)
cairosvg.svg2png(svg.encode(), write_to=R + '/Triforge.Launcher/ui/img/logo.png', output_height=300)
inner = svg[svg.index('>') + 1:-6]
k = 260 / w
banner = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 320 180"><rect width="320" height="180" fill="#231910"/><g transform="translate(30 {90 - 600 * k / 2:.1f}) scale({k:.4f})">{inner}</g></svg>'
cairosvg.svg2png(banner.encode(), write_to=R + '/Triforge.Android/Resources/drawable-xhdpi/banner.png', output_width=320)
print(w)
