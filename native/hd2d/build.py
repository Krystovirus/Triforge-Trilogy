#!/usr/bin/env python3
"""Builds libhd2d.so: build.py linux | android [folder].  android: with zig (pip install ziglang) and Android's headers (BIONIC=their checkout)."""
import glob, os, subprocess, sys, concurrent.futures as cf
H = os.path.dirname(os.path.abspath(__file__)); os.chdir(H)
what = sys.argv[1]; out = os.path.join(sys.argv[2] if len(sys.argv) > 2 else H + '/out', what); os.makedirs(out + '/o', exist_ok=True)
D = ['-DSDL_GL_GetProcAddress=hd_gl_proc', '-DSDL_GetTicks=hd_ticks', '-DSYSTEM_VOLUME_MIXER_AVAILABLE=0', '-DNDEBUG']
F = ['-O2', '-g0', '-fPIC', '-fvisibility=hidden', '-ffunction-sections', '-fdata-sections', '-fno-strict-aliasing', '-fsigned-char', '-ffp-contract=off', '-w', '-I.', '-Iupstream', '-Icompat', '-include', 'compat/hd.h'] + D
if what == 'android':
    cc = [sys.executable, '-m', 'ziglang', 'cc', '-target', 'aarch64-linux-android.26', '-mcpu=generic+v8a']; cxx = cc[:3] + ['c++'] + cc[4:]
else:
    cc, cxx = ['gcc'], ['g++']
src = ['gl_load.c', 'bridge.cpp', 'journal.cpp', 'upstream/third_party/gl_core/gl_core_3_1.c'] + sorted(glob.glob('upstream/hd2d/*.c*') + glob.glob('upstream/src/*.c') + glob.glob('upstream/snes/*.c'))
def one(f):
    o = out + '/o/' + f.replace('/', '_') + '.o'
    if os.path.exists(o) and all(os.path.getmtime(o) > os.path.getmtime(x) for x in [f] + HEAD): return o
    d = F
    subprocess.check_call((cxx + ['-std=c++17'] if f.endswith('cpp') else cc) + d + ['-c', f, '-o', o]); return o
HEAD = glob.glob('*.h') + glob.glob('upstream/**/*.h', recursive=True) + glob.glob('compat/**/*.h', recursive=True)
with cf.ThreadPoolExecutor(os.cpu_count()) as ex: objs = list(ex.map(one, src))
link = ['-shared', '-Wl,--gc-sections', '-Wl,-Bsymbolic', '-s']
link += ['-Wl,-z,defs', '-static-libstdc++', '-static-libgcc', '-ldl', '-lm'] if what == 'linux' else ['-Wl,-soname,libhd2d.so', '-Wl,-z,max-page-size=16384', '-Wl,-z,undefs', '-L' + os.path.join(os.path.dirname(os.environ['ZIG_LIBC']), 'lib'), '-Wl,--no-as-needed', '-lc', '-ldl', '-lm']
subprocess.check_call(cxx + link + objs + ['-o', out + '/libhd2d.so']); print(out + '/libhd2d.so', os.path.getsize(out + '/libhd2d.so'))
