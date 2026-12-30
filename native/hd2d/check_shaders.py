#!/usr/bin/env python3
"""Every shader of the view, as OpenGL ES reads it (needs glslangValidator)."""
import re, glob, subprocess, os, sys, tempfile
os.chdir(os.path.dirname(os.path.abspath(__file__)))
files = ['upstream/hd2d/' + x for x in ('filters.h', 'shaders.h', 'effects.h', 'stage_draw.h', 'diorama.h', 'renderer.cpp')]
text = '\n'.join(open(f).read() for f in files)
macros = {}
for m in re.finditer(r'#define (HD2D_\w+GLSL) ((?:.*\\\n)*.*)', text):
    macros[m[1]] = m[2]
def strings(code):
    out = ''
    for m in re.finditer(r'R"\((.*?)\)"|"((?:\\.|[^"\\])*)"|(HD2D_\w+GLSL)', code, re.S):
        out += m[1] if m[1] is not None else (strings(macros[m[3]]) if m[3] else m[2].replace('\\n', '\n').replace('\\"', '"'))
    return out
bad = 0
for m in re.finditer(r'const char \*?(\w+)(?:\[\])? = ((?:\s|R"\(.*?\)"|"(?:\\.|[^"\\])*"|HD2D_\w+GLSL)+);', text, re.S):
    src = strings(m[2])
    if '#version 330 core' not in src: continue
    variants = [(m[1], src)] + ([(m[1] + ' (diorama)', src.replace('#version 330 core', '#version 330 core\n#define TOY', 1))] if '#ifdef TOY' in src else [])
    for name, src in variants:
        src = src.replace('#version 330 core', '#version 300 es\nprecision highp float; precision highp int; precision highp sampler2D; precision highp sampler2DShadow; precision highp sampler2DArrayShadow;', 1)
        src = src.replace('uTint = vec3(1);', 'uTint;')  # (gl_load.c)
        kind = 'vert' if 'gl_Position' in src else 'frag'
        p = os.path.join(tempfile.gettempdir(), name + '.' + kind); open(p, 'w').write(src)
        r = subprocess.run(['glslangValidator', p], capture_output=True, text=True)
        errors = [l for l in r.stdout.splitlines() if l.startswith('ERROR: ') and 'compilation' not in l]
        print(name, kind, 'ok' if not errors else ''); bad += bool(errors)
        for l in errors[:int(sys.argv[1]) if len(sys.argv) > 1 else 3]:
            n = re.match(r'ERROR: .*?:(\d+): (.*)', l); print('   ', n[1], n[2][:150]) ; print('       ', src.split('\n')[int(n[1]) - 1].strip()[:300])
sys.exit(bad > 0)
