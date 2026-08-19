# C-to-C# port notes

This rewrite branch intentionally starts from the last all-C# historical revision before the upstream migration to C. The new tree removes the old product/namespace branding from runtime code and uses `TedorBox` throughout.

The modern C branch remains the behavioral reference. The rewritten runtime currently covers the core playable voxel loop: generated worlds, classic block palette, textured voxel rendering, movement/gravity/collision, mouse/touch look, block picking, breaking/placing, texture-atlas loading, cross-platform launchers, and asset packaging.

## Port matrix

| Area | C# rewrite status |
| --- | --- |
| World storage/generation | Implemented |
| Block palette | Implemented |
| Meshing/rendering | Implemented |
| Player movement/gravity/collision | Implemented |
| Mouse + touch camera/input | Implemented |
| Picking/break/place | Implemented |
| `.pk` asset packaging + SHA-256 verification | Implemented |
| Windows/Linux/macOS packaging | Implemented in GitHub Actions |
| Android APK/AAB packaging | Implemented in GitHub Actions |
| UPX | Windows/Linux enabled; macOS best-effort |
| Binary signing | Production-secret support + development fallback |
| Classic/CPE multiplayer parity | Not yet ported into the new runtime |
| Full launcher/server-list parity | Not yet ported into the new runtime |
| Every modern plugin/audio/map-format feature | Not yet at feature parity |

Legal attributions are not renamed because their original names are part of license notices.
