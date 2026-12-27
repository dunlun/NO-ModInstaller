# DNL Windows platform plugin — Qt 6.11.3

`QWindowsWindow::updateCustomTitlebar()` paints the expanded caption into a
straight ARGB32 image. `toHBITMAP()` preserves those bytes, but `UpdateLayeredWindow`
with `AC_SRC_ALPHA` requires premultiplied RGB. For white at alpha 64 this
means 64,64,64 rather than 255,255,255. The first patch hunk changes the image
format before painting. No palette setting controls this internal allocation.

The second hunk skips title and icon painting when the window sets
`_dnlHideCaptionBranding`. Integrated mode supplies its own branding while
keeping `WindowTitleHint` for the native `WS_CAPTION` style and DWM transitions.
Stock Qt ignores the property, so the diagnostic build can show duplicate branding.

Interactive Windows 11 A/B results (Integrated mode):

| Reported version and build | Stock Qt | Premultiplied |
|---|---|---|
| 22H2, 22621.2134 | White hover rectangle obscures glyph | Correct |
| 26H2, 26300.10251 | Correct | Visually identical to stock |

These are observations on two machines, not a build cutoff. One plugin is
deployed for all Windows versions and both decoration preferences.

## Rebuild

Use the Windows x64 Qt 6.11.3 MinGW SDK including private headers and MinGW
13.1.0 x64. Use Windows PowerShell 5.1, curl.exe, tar.exe and 7-Zip (needed
where tar lacks xz). In the repository `qt\setup-build.ps1` prepares the SDK.
From the extracted release source bundle, run in its directory:

```powershell
$tools="$env:LOCALAPPDATA\DNL-Build"
New-Item "$tools\downloads" -ItemType Directory -Force | Out-Null
Copy-Item *.tar.xz,*.tar.gz "$tools\downloads"
$plugin = .\build.ps1 -ToolsRoot $tools
$plugin.Path
```

Pass `-Sdk` and `-Mingw` for other SDK/compiler locations. The script checks
the archives, extracts fresh sources, applies the single exact diff, builds
with qmake and places the result under `patched-plugins`. The cache key covers
the recipe, project, patch, stock DLL, Qt Core/Gui and compiler binaries.
Delete the reported cache entry to force a rebuild. A missing or corrupt DLL
or checksum stops deployment. No SDK files are replaced.

## Upgrade and retirement

1. Inspect upstream `src/plugins/platforms/windows/qwindowswindow.cpp` and
   the Windows bitmap conversion. Check for an official fix that supplies
   premultiplied data or replaces this rendering path.
2. Test the new official DLL with `-StockPlatformPlugin` and the caption
   probe on an affected and a previously unaffected desktop. Check dark and
   light theme hover, press, maximize/restore, Snap Layouts and Native mode.
   Client grabs and a clean build cannot establish overlay correctness.
3. If still needed, re-pin source URLs/digests, SDK, compiler and patch context,
   review plugin sources, features, resources and libraries against upstream
   CMake, update notices, rebuild and compare both variants before release.
   Private Qt ABI makes reusing a DLL across Qt versions unsafe.
4. Once the official fix passes those checks, return to `windeployqt`'s DLL,
   remove the helper, setup and packaging hooks, variant switch and probe
   comparison hook. Keep the standalone reproducer and previous release sources.
