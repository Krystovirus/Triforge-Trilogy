# The world in 3D

A Link to the Past in the UHD 3D style is drawn by this library. Triforge plays the game; after each frame it hands over a copy of the game's
memory (`bridge.h`), and the library draws what it finds there: it never changes the game.

`upstream/` is the 3D view and the game code of [Zelda 3 HD-2D](https://github.com/promptnpray/zelda-a-link-to-the-past-3d-remaster) by promptnpray
(commit f568ee6, MIT, see `upstream/LICENSE.txt`), itself made on [snesrev/zelda3](https://github.com/snesrev/zelda3). What differs from it is
marked `Triforge` in the files: the owners of the sprites come from outside, a shader that cannot be used is reported instead of ending the program, and
on OpenGL ES what hides Link is asked for piece by piece. No game data is in it.

- `bridge.cpp`: between Triforge and the view. The state of OpenGL is as before after each picture.
- `gl_load.c`: OpenGL's functions, and the few differences of OpenGL ES 3.2 (phones).
- `check_shaders.py`: every shader read as OpenGL ES does (needs `glslangValidator`).

## Build

`python3 build.py linux` makes `out/linux/libhd2d.so`: put it beside the program.

For Android, without the NDK:

    pip install ziglang
    git clone https://github.com/aosp-mirror/platform_bionic bionic
    sh android_sysroot.sh "$PWD/bionic" "$PWD/sys"
    ZIG_LIBC="$PWD/sys/libc.txt" python3 build.py android

The app takes `out/android/libhd2d.so` when it is there. Without the library the UHD 3D style is the relief on the flat picture.
