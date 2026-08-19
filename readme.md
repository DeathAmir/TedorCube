# TedorBox

TedorBox is reconstructed from the original all-C# client history instead of translating the current C tree line by line.

## Historical core

The desktop/client source under `ClassicalSharp/`, `OpenTK/`, `Launcher2/`, and `InteropPatcher/` comes from upstream commit `787a6a2a5a09b31e98dfdec98b6b541a314fae6f`, the last complete C# revision immediately before the C migration started. Game logic, Classic/CPE/WoM networking, map formats, survival/creative logic, entities, physics, renderer, OpenGL/OpenGLES, launcher, texture packs, and utilities are preserved from that revision.

Only public TedorBox branding/entry-point text is changed in the historical desktop tree. Internal `ClassicalSharp` namespaces are intentionally retained so the old source remains structurally faithful and does not break protocol/plugin/type relationships.

## Mobile

`mobile/legacy-android-source/` contains the Android-ready historical C# source snapshot from upstream commit `7ff1575effffedabe6e1c7a79ed1c50b3e768d34`, after the original project had fixed the Android backend compile errors and added the Android/OpenGLES conditionals.

`src/TedorBox.Android/` and `src/TedorBox.Core/` provide the maintained .NET Android phone target used to produce current APK/AAB packages. The historical Android snapshot remains beside it as the source/behavior reference.

## Build

The GitHub Actions Android workflow builds `TedorBox.pk`, then builds and signs APK/AAB packages. Without production signing secrets it creates a development keystore. Production signing can use:

- `ANDROID_KEYSTORE_BASE64`
- `ANDROID_KEYSTORE_PASSWORD`
- `ANDROID_KEY_ALIAS`
- `ANDROID_KEY_PASSWORD`

## Historical attribution

Original copyright and license notices are retained. See `license.txt` and `credits.txt`.
