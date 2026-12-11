# AGENTS.md — Kodu on macOS (MonoGame port)

This repository is the Kodu Game Lab source, ported to MonoGame 3.8 / .NET 8 and
targeting macOS. The upstream source is `microsoft/KoduGameLab` (MIT), commit
`e8c9e4c86fa50051d98d37d47dc3278ff029ece3` (2020-07-17).

Everything below was verified on Linux, which runs the same code path as macOS.
The macOS build has been produced but never executed on a Mac. That is the
first task.

## Current status (2026-12-11)

Works on Linux:

- Boots to the main menu.
- Sign-in dialog, New World dialog, live 3D world previews, news feed.
- Mouse and keyboard input.
- Text rendering through SkiaSharp.
- 25-second runs without exceptions or assertions.

Built but unverified:

- `dist/kodu-osx-arm64` and `dist/kodu-osx-x64` (not in git, see below).
- `build/KoduSpike.MacHost.csproj` builds with 0 errors for both RIDs.

Known visual gap:

- The `_SURF` shader path is still broken; surface colors are approximated
  through the standard shaders (see "Known issues" 2).

## Repository layout

| Path | What it is |
|---|---|
| `src/main/Boku/` | The game (329k LOC) |
| `build/MacHost.cs` | macOS host: MonoGame `Game`, content manager, entry point |
| `build/MacStubs.cs` | WinForms / XNA / Win32 stubs for the Mac build |
| `build/MacProgram2.cs` | `Program2` fields the host needs |
| `build/FontStyle.cs` | `Boku.Common.FontStyle`, replaces `System.Drawing.FontStyle` |
| `build/gen_csproj.py` | Generates the `.csproj` files from `src/main/Boku/boku.csproj` |
| `build/fxcshim/` | HLSL→DXBC shim used only when compiling shaders on Linux |
| `build/built-content/` | Built `.xnb` files this port needs (shaders + one texture) |
| `build/placeholders/` | Source PNG and `.mgcb` for the placeholder texture |
| `docs/STATUS.md` | Longer engineering report |
| `content/` | Extracted game assets, **gitignored** (248 MB) |
| `dist/` | Published macOS bundles, **gitignored** (≈350 MB each) |

`src/` is a plain directory. The upstream `.git` was removed on purpose.

## Environment

- .NET 8 SDK (this machine uses `~/.dotnet`; on macOS use the official installer
  or `~/.dotnet` the same way).
- MonoGame.Framework.DesktopGL 3.8.6.1 (NuGet).
- SkiaSharp 3.119.4 + `SkiaSharp.NativeAssets.macOS` (NuGet).

Nothing else. No Wine, no Mono, no Homebrew packages are needed to build or run
the macOS app.

## Build

```sh
cd build
export PATH="$HOME/.dotnet:$PATH"          # if the SDK is there
dotnet build KoduSpike.MacHost.csproj -c Release
```

If you add or remove a source file under `src/`, regenerate the project first:

```sh
python3 build/gen_csproj.py
```

`gen_csproj.py` reads the compile list from `src/main/Boku/boku.csproj` and
writes `build/KoduSpike.{Windows,Mac,MacHost,MacHost6}.csproj`. Only
`KoduSpike.MacHost.csproj` matters now.

Two defines are set for the Mac host: `KODU_MAC` and `KODU_SKIA`.

The assembly name must stay `Boku`. The shipped XNB files reference
`Boku.Common.*Reader, Boku`; renaming the assembly breaks every custom reader.

## Run

The game loads assets from `Content/` next to the executable
(`AppContext.BaseDirectory`). For a dev build:

```sh
ln -sfn /path/to/Content build/bin/Release/net8.0/Content
./build/bin/Release/net8.0/Boku
```

Saves and settings go to `~/SavedGames/Boku/Player1`.

## Content

The assets come from the official Kodu 1.6.18.0 MSI, not from git:

```sh
msiextract KoduSetup.msi
# → "Program Files/InfiniteInstant/Kodu Game Lab/Content"
```

Then replace the two things this port changes:

```sh
cp -R build/built-content/* "<Content>/"
```

That copies 34 rebuilt shader `.xnb` files and one placeholder texture
(`Textures/LoadLevel/SharingBackground.xnb`, missing from the 1.6.18 installer).

`Storage4` resolves paths case-insensitively, so the mixed casing in Kodu's data
works on case-sensitive volumes too.

## Shaders — read this before touching them

Kodu ships XNA/DX9 `.fx` effects. MonoGame cannot load those `.xnb` files. All
34 effects were recompiled from source with `mgcb` 3.8.5.1 (MGFX v11, DesktopGL
profile). The results are in `build/built-content/Shaders/`.

Rules:

1. Prefer the committed `.xnb` files. You only need to recompile when you edit a
   `.fx` file.
2. Kodu's shaders contain XNA-only syntax. These were edited and must stay
   edited:
   - `Terrain_FD_Color.fx`, `Terrain_FA_Color.fx`, `Terrain_FD_Edit.fx`,
     `Terrain_FA_Edit.fx`: shader arrays with runtime indexing
     (`VertexShader = (ColorVS[VSIndex])`) replaced by fixed compiles
     (`compile vs_2_0 ColorL10VS_SM2()`). MonoGame's parser rejects the array
     form.
   - `Terrain.cs` and `UIGridMaterialElement.cs`: the `VSIndex`/`PSIndex`
     parameter writes are skipped under `KODU_SKIA` because those parameters no
     longer exist.
3. `Standard.fx` and `Road.fx` exceed shader model 2's 12 temp registers when
   compiled by modern DXC. Compile those two as `vs_3_0`. The Linux shim retries
   automatically; with the stock `mgfxc` you must edit the failing
   `compile vs_2_0` lines to `vs_3_0` by hand.
4. `#include "Skin.fx"` refers to a file stored as `skin.fx`. macOS is normally
   case-insensitive so it resolves. On a case-sensitive volume, create
   `Shaders/Skin.fx` as a symlink to `skin.fx` (do not commit it — it collides
   with `skin.fx` on case-insensitive file systems).

Rebuild helper (Linux, needs the Wine shim):

```sh
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
export MGFXC_WINE_PATH="$HOME/.winemonogame" WINEPREFIX="$HOME/.winemonogame" WINEDEBUG=-all
cd src/main/Boku/Content
mgcb shaders-all.mgcb    # output dir is set at the top of that file
```

On Linux, `mgfxc` runs the Windows DXC under Wine and needs a `wine64`
wrapper that allocates a pty (see `build/fxcshim`). This is why the built
`.xnb` files are committed.

On macOS try the stock tool first:

```sh
dotnet tool install --global dotnet-mgcb --version 3.8.5.1
mgcb src/main/Boku/Content/shaders-all.mgcb
```

## Code changes versus upstream

Every change is guarded or justified. Do not revert these without reading why.

| File | Change |
|---|---|
| `build/MacHost.cs` | New host: `MacGame : Game`, `MacContentManager` (backslash + case-insensitive resolution), `MacProgram.Main`. Calls `Unicode.Init()` before the game. Forwards `GameWindow.TextInput` to `winKeyboard.CharacterEntered`, since macOS has no `WM_CHAR`. |
| `build/MacStubs.cs`, `build/MacProgram2.cs`, `build/FontStyle.cs` | New support files for the host. |
| `SysFont.cs`, `SystemFont.cs`, `SysFont.BatchEntry.cs`, `SysFont.CacheEntry.cs` | `#if KODU_SKIA` SkiaSharp text path. GDI+ path kept for Windows. |
| `SysFont` cache | Skia bitmap is premultiplied BGRA, so the manual premultiply step is skipped under `KODU_SKIA`. |
| `UI2D/Shared.cs`, `TextBlob.cs` | Use `Boku.Common.FontStyle` under `KODU_SKIA`. |
| `Storage4.cs` | `ResolveCase` makes reads case-insensitive; `SavedGames/Boku/Player1` built with `Path.Combine`. |
| `BokuSettings.cs` | `PreferReach` returns true under `KODU_SKIA` (the build uses the SM2 shader variants). |
| `EffectCache.cs` | `EffectParameterExtensions.Set` (null-safe writes); assert suppressed under `KODU_SKIA`. 245 call sites use `.Set(...)`. |
| `FBXModel.cs` | Under `KODU_SKIA`, surface colors are drawn with the standard shaders; each part's triangles are grouped by material index so bots and foliage keep their surface colors. The `_SURF` techniques themselves are still not used (see known issue 2). |
| `RoadStdRenderObj.cs` | Sets `LightWrap` explicitly for the road/wall shader; MonoGame leaves the shared global at zero, which made walls render black. |
| `TerrainMaterial.cs`, `Terrain.cs` | Fall back to the base layer when a material has no top layer, and set `LightWrap`/`ShadowAttenuation` explicitly so terrain is not black. |
| `Billboard.cs` | Removed the unused `WorldMatrix` parameter (MonoGame strips it). |
| `TitleScreen.cs` | Missing `MicrosoftLogo` asset falls back to a transparent texture. |
| `WinStoreHelpers.cs` | `IsRunningAsUwp` returns false on non-Windows. |
| `PerfTimer.cs` | `Stopwatch` instead of `kernel32.dll` P/Invoke. |
| `ShaderGlobals.cs` | Null-safe global writes. |

MonoGame's effect compiler drops globals that a shader never reads. Any
`EffectParameter` may be null at runtime. Always write through
`Parameter(...).Set(value)` (the extension) or check for null first.

## Known issues, in priority order

1. **Never run on macOS.** Run `dist/kodu-osx-arm64/Kodu.command` (or the debug
   build) on a Mac and fix the first failure. Expect the first issues around
   SDL/Metal or the .NET runtime, not in game code.
2. **Surface shaders are still broken.** The `_SURF` techniques produce wrong
   colors (solid red/black) and bad geometry under MonoGame. `FBXModel` now
   keeps `SurfaceSet = null`, reads the material index from each vertex color,
   splits the part's triangles into per-material index buffers, and draws them
   with the standard shaders and the surface diffuse/specular/emissive values.
   Actors therefore keep their colors, but surface bump/dirt detail and the
   `BokuFace` eye shader are not applied. To fix properly: compare
   `ColorWithSkinVS_SURF_SM2` (broken) with `ColorWithSkinVS_SM2` (works) in
   `Standard_SM2.fx` / `Surface_SM2.fx`, and check the `_SURF` technique's
   vertex input layout and the `MaterialIndex(input.color.rgb)` path. Until it
   is fixed, keep `_SURF` off.
3. **MicrosoftLogo placeholder.** `Content/Textures/MicrosoftLogo.xnb` does not
   exist in the 1.6.18 installer. The loading screen uses a 1×1 transparent
   texture.
4. **Untested on macOS:** audio (OpenAL), the in-game editor, community/news
   networking, gamepad input, Retina resolution.
5. **Fonts.** Calibri is not on macOS. `FontLookup` maps "Calibri" to
   `Fonts/Carlito-{Regular,Bold}.ttf` under the app directory if present,
   otherwise Skia falls back to a system face. Bundling Carlito would restore
   Calibri metrics.
6. **Unsigned app.** Gatekeeper blocks first launch: right-click → Open, or
   `xattr -dr com.apple.quarantine .`.

## Debugging playbook

- Run from a terminal to see `Console.Error` output.
- `COMPlus_JitNoInline=1` gives accurate stack traces when a NRE hides in an
  inlined getter. It found several issues here.
- `ContentLoadException: The content file was not found` prints the resolved
  path. Check casing first.
- `Assertion failed` in `Debug` builds aborts the process. The Mac build keeps
  some asserts; treat them as bugs, not noise.
- If the window is black, capture it with `import -window <id>` (scrot on the
  root window can miss the GL surface).

## Verification before you claim success

- `dotnet build build/KoduSpike.MacHost.csproj -c Release` → 0 errors.
- The game reaches the main menu and stays up for at least 20 seconds.
- Screenshot: KODU logo, NEWS panel, sign-in dialog, text rendered by Skia.
- Dismiss the dialog (Enter or click OK) and confirm the New World dialog shows
  three world thumbnails.

## Do not

- Do not add `System.Drawing` to the Mac build. Use SkiaSharp.
- Do not re-enable surface sets without fixing issue 2.
- Do not commit `content/`, `dist/`, `bin/`, `obj/`, or `.log` files.
- Do not rename the assembly from `Boku`.
- Do not "fix" the terrain shader edits back to `ColorVS[VSIndex]`; MonoGame
  cannot parse that syntax.
