# TedorBox

TedorBox is the C# rewrite branch of the voxel client in this repository. The runtime is split into a platform-neutral game/core project and thin DesktopGL and Android launchers, using MonoGame 3.8.5 and .NET 9.

## What is in this branch

- `TedorBox.Core` — voxel world, player/camera, collision, block editing, ray picking, mesh generation, HUD, desktop input, touch input, and texture loading.
- `TedorBox.Pack` — deterministic `.pk` asset container with Brotli compression and SHA-256 integrity verification.
- `TedorBox.Desktop` — Windows/Linux/macOS launcher.
- `TedorBox.Android` — Android launcher and APK/AAB target.
- `TedorBox.Packer` — command-line asset pack builder.
- GitHub Actions — builds Windows x64, Linux x64, macOS arm64 and Android; packages artifacts, applies UPX where supported, and signs packages/binaries.

## Build locally

```bash
dotnet run --project tools/TedorBox.Packer -- assets dist/TedorBox.pk
dotnet run --project src/TedorBox.Desktop
```

Android:

```bash
dotnet workload install android
dotnet build src/TedorBox.Android/TedorBox.Android.csproj -c Release
```

## Asset pack

All distributable game assets are consumed through `TedorBox.pk`. The source asset folder is packed by `TedorBox.Packer`; each entry is independently Brotli-compressed and protected by SHA-256. See `docs/PK_FORMAT.md`.

## Signing

CI can use production signing secrets when configured. Without them, Windows and Android builds are still signed with automatically generated development certificates/keystores so the produced binaries are internally signed, but they are **not** publicly trusted publisher signatures. macOS receives an ad-hoc signature when no Apple signing identity is supplied.

Production secrets supported by the workflow:

- `WINDOWS_PFX_BASE64`, `WINDOWS_PFX_PASSWORD`
- `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`

## Licensing

The original upstream legal notices are retained verbatim in `THIRD_PARTY_LICENSES.txt`. Names in legal notices are intentionally not rebranded.
