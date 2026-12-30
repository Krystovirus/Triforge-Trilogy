#!/bin/sh
# What zig needs to build for Android without the NDK: android_sysroot.sh BIONIC FOLDER
# BIONIC: a checkout of https://github.com/aosp-mirror/platform_bionic (only its headers are used); the libraries made here hold names alone, the real ones are on the device.
set -e
B=$1; S=$2; Z="python3 -m ziglang cc -target aarch64-linux-android.26"; mkdir -p "$S/include" "$S/lib" "$S/src"
cp -r "$B"/libc/include/* "$B"/libc/kernel/uapi/* "$B"/libc/kernel/android/uapi/* "$S/include/"; cp -r "$B"/libc/kernel/uapi/asm-arm64/asm "$S/include/"
printf 'include_dir=%s/include\nsys_include_dir=%s/include\ncrt_dir=%s/lib\nmsvc_lib_dir=\nkernel32_lib_dir=\ngcc_dir=%s/lib\ndarwin_sdk_dir=\n' "$S" "$S" "$S" "$S" > "$S/libc.txt"
export ZIG_LIBC="$S/libc.txt"
cat > "$S/src/crtbegin_so.c" <<'C'
extern void __cxa_finalize(void *);
__attribute__((visibility("hidden"))) void *__dso_handle = &__dso_handle;
__attribute__((destructor)) static void on_dlclose(void) { __cxa_finalize(&__dso_handle); }
C
echo 'typedef int nothing;' > "$S/src/crtend_so.c"
for c in crtbegin_so crtend_so; do $Z -fPIC -c "$S/src/$c.c" -o "$S/lib/$c.o"; done
for l in c m dl log; do echo "void hd_names_of_$l(void) {}" > "$S/src/$l.c"; $Z -fPIC -c "$S/src/$l.c" -o "$S/src/$l.o"
  python3 -m ziglang ld.lld -shared -soname lib$l.so -o "$S/lib/lib$l.so" "$S/src/$l.o"; done
