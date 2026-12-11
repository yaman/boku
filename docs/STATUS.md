# Kodu to MonoGame spike

Date: 2026-12-11
Status: the game boots and renders on Linux. macOS builds are published, not yet run on a Mac.

## Question

Can the Kodu source build against MonoGame, and what blocks a macOS build?

## Result

Kodu now runs as a MonoGame app on .NET 8 with SkiaSharp text and recompiled shaders. It boots to the main menu, renders the New World dialog with live 3D previews, and accepts mouse and keyboard input.

| Item | State |
|---|---|
| Windows MonoGame build | 0 errors (not run) |
| macOS host, net8.0, MonoGame 3.8.6.1 | 0 errors |
| Run on Linux (same code path) | boots, main menu, dialogs, input |
| `osx-arm64` self-contained publish | built, 352 MB with content |
| `osx-x64` self-contained publish | built, 345 MB with content |
| macOS runtime test | not done |

## What was ported

- **Host.** `build/MacHost.cs`: a MonoGame `Game` that drives `BokuGame`. It replaces `MainForm`, `XNAControl`, and `GraphicsDeviceControl`.
- **Text.** `SysFont.cs`, `SystemFont.cs`, `SysFont.BatchEntry.cs`, and `SysFont.CacheEntry.cs` now have a SkiaSharp path (`KODU_SKIA`). `System.Drawing` is gone from the Mac build. `FontStyle` is a small local enum. Calibri maps to a bundled Carlito file when present, otherwise Skia picks a system fallback.
- **Shaders.** All 34 compiled effects were rebuilt from source with `mgcb` 3.8.5.1 and a SharpDX shim (`build/fxcshim`) running under Wine. MonoGame cannot load XNA/DX9 effects, so the shipped `.xnb` shaders are replaced.
- **Terrain shaders.** `ColorVS[VSIndex]` shader indexing is XNA-only. The four terrain effects now compile a fixed shader (L10 vertex, matching pixel shader), and `Terrain.cs` skips the index parameters.
- **Content paths.** `Storage4` resolves paths case-insensitively and uses native path separators. This matches Windows and default macOS file systems.
- **Startup order.** `Unicode.Init()` runs before the game, as `Program.cs` does on Windows.
- **Windows-only calls.** `WinStoreHelpers` returns false, `PerfTimer` uses `Stopwatch`, and the Microsoft logo load has a placeholder fallback.
- **Missing parameters.** MonoGame drops shader globals that an effect never reads. `EffectParameterExtensions.Set` makes those writes no-ops, and 245 call sites use it.
- **Settings.** `PreferReach` is forced true, matching the SM2 shader variants that are compiled.

## What still differs from Windows

1. **Surface-set shading is disabled.** `FBXModel.BindSurfaces` sets `SurfaceSet = null` under `KODU_SKIA`. With surfaces enabled, the skinned surface vertex shaders draw garbage geometry (the menu greeter fills the screen with a flat red shape). With them disabled the same model renders correctly but flat-shaded. This is the main visual gap.
2. **One asset is missing from the 1.6.18 installer.** `Textures/LoadLevel/SharingBackground.xnb` was generated as a flat placeholder. Every other content project asset exists in the MSI.
3. **No code signing.** macOS Gatekeeper needs a right-click Open or `xattr -dr com.apple.quarantine`.
4. **Untested on macOS:** audio, the in-game editor, the news feed, community sharing, controller input, and Retina scaling.

## How to run it

On Linux (development):

```sh
cd <repo>/build
export PATH="$HOME/.dotnet:$PATH"
dotnet build KoduSpike.MacHost.csproj -v q
ln -sfn "<Content>" bin/Debug/net8.0/Content
DISPLAY=:0 ./bin/Debug/net8.0/Boku
```

On macOS:

```
kodu-osx-arm64/          # Apple Silicon
  Kodu.command           # double-click launcher
  Boku                   # Mach-O arm64
  Content/               # 248 MB of game assets
kodu-osx-x64/            # Intel Macs
```

## Building the shaders

The effect build needs Wine and the `fxccs` shim:

```sh
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:<repo>/bin:$PATH"
export MGFXC_WINE_PATH="$HOME/.winemonogame"
export WINEPREFIX="$HOME/.winemonogame"
export WINEDEBUG=-all
cd <repo>/src/main/Boku/Content
mgcb shaders-all.mgcb
cp /tmp/opencode/kodu-shaders-all/Shaders/*.xnb \
   "<Content>/Shaders/"
```

The shim compiles each entry with `D3DCompile`. If SM2 fails (register limit), it retries as SM3. Only `Standard.fx` and `Road.fx` need the retry.

## Publishing

```sh
cd <repo>/build
export PATH="$HOME/.dotnet:$PATH"
dotnet publish KoduSpike.MacHost.csproj -c Release -r osx-arm64 --self-contained true -o ../dist/kodu-osx-arm64
dotnet publish KoduSpike.MacHost.csproj -c Release -r osx-x64  --self-contained true -o ../dist/kodu-osx-x64
```

Copy `Content/` into each output folder.

## Next steps

1. Run the arm64 build on the daughter's Mac. Record the first failure.
2. Fix surface-set shading: compare the skinned SURF vertex shader with the working non-surface one. Until then, models are flat-shaded.
3. Test audio and the editor on macOS.
4. Bundle Carlito (`Fonts/Carlito-Regular.ttf`, `Fonts/Carlito-Bold.ttf`) so Calibri metrics are exact. `FontLookup` already looks for those paths.
5. Code sign and notarize to remove the Gatekeeper step.

## Estimate

- Host, text, shaders, and runtime bring-up: done.
- macOS verification and remaining visual work: 1 to 2 weeks.
- Rust would be 6 to 18 months and a redesign of the entity system.

## Caveats

- The MIT license covers the code. The Kodu name and logo are trademarks. The art assets may have separate terms.
- The published app is unsigned.
- Content paths were made case-insensitive on purpose; a case-sensitive macOS volume still works because `Storage4` resolves names.

## Reproduce

```sh
cd <repo>
python3 build/gen_csproj.py
export PATH="$HOME/.dotnet:$PATH"
dotnet build build/KoduSpike.MacHost.csproj -v q
```

Paths:

- Spike root: `<repo>/`
- Host: `build/MacHost.cs`, `build/MacStubs.cs`, `build/FontStyle.cs`
- Text port: `src/main/Boku/Common/SysFont.cs`, `SystemFont.cs`
- Shader shim: `build/fxcshim/`
- Shader list: `src/main/Boku/Content/shaders-all.mgcb`
- Extracted content: `content/extracted_named/Program Files/InfiniteInstant/Kodu Game Lab/Content/`
- Official installer: `content/KoduSetup.msi`
- Publish output: `dist/kodu-osx-arm64`, `dist/kodu-osx-x64`
