#!/usr/bin/env bash
# Android launcher smoke test for an isolated, disposable Linux SDK runner.
# Runs without cartridges and does not target a USB device.
set -euo pipefail
export DOTNET_CLI_TELEMETRY_OPTOUT=1
: "$ANDROID_HOME" "$JAVA_HOME"
test -n "$RUNNER_TEMP"
archive="$(realpath "$1")"
sdkmanager "platforms;android-37.0" "build-tools;36.0.0" "emulator" "system-images;android-35;google_apis;x86_64"
dotnet workload install android --skip-manifest-update
# Use the eight Android XNBs from the local build to avoid recompiling effects with Wine.
mkdir -p src/Triforge.Android/Assets
unzip -q "$archive" -d src/Triforge.Android/Assets
test "$(find src/Triforge.Android/Assets/Content -name '*.xnb' | wc -l)" = 8
sed -i '/<MonoGameContentReference /d; /<PackageReference Include="MonoGame.Content.Builder.Task"/d' src/Triforge.Android/Triforge.Android.csproj
dotnet build src/Triforge.Android -c Release -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME" -p:AndroidSdkBuildToolsVersion=36.0.0 -p:AndroidKeyStore=false
apk=$(find src/Triforge.Android/bin/Release -name '*-Signed.apk' -print -quit)
test -s "$apk"
"$ANDROID_HOME/build-tools/36.0.0/apksigner" verify "$apk"
export ANDROID_AVD_HOME="$RUNNER_TEMP/avd"
mkdir -p "$ANDROID_AVD_HOME"
echo no | avdmanager create avd --name trilogy --package "system-images;android-35;google_apis;x86_64" --device pixel_6
test -r /dev/kvm && test -w /dev/kvm
"$ANDROID_HOME/emulator/emulator" -avd trilogy -port 5580 -no-window -no-snapshot -no-boot-anim -no-audio -no-metrics -gpu swiftshader_indirect >"$RUNNER_TEMP/boot.log" 2>&1 &
emu=$!
device() { adb -s emulator-5580 "$@"; }
trap 'device emu kill || true; tail -30 "$RUNNER_TEMP/boot.log"' EXIT
for n in {1..120}; do
    kill -0 "$emu"
    if [[ "$(device shell getprop sys.boot_completed 2>/dev/null | tr -d "\r")" == 1 ]]; then break; fi
    sleep 2
done
test "$(device shell getprop sys.boot_completed | tr -d '\r')" = 1
device install "$apk"
pkg=io.github.krystovirus.trilogy
device shell input keyevent 82
component=$(device shell cmd package resolve-activity --brief "$pkg" | tail -1 | tr -d '\r')
device shell am start -W -n "$component"
sleep 12
device logcat -d -b crash | tail -40
device shell pidof "$pkg"
device shell dumpsys activity activities | grep 'ResumedActivity.*trilogy.*LauncherActivity'
device shell uiautomator dump /sdcard/launcher.xml
device shell cat /sdcard/launcher.xml | grep -q 'android.webkit.WebView'
echo "PASS launcher activity and WebView visible"
