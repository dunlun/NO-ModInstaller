# DML Windows platform plugin — Qt 6.11.3

`QWindowsWindow::updateCustomTitlebar()` paints the expanded caption into a
straight ARGB32 image. `toHBITMAP()` preserves those bytes, but `UpdateLayeredWindow`
with `AC_SRC_ALPHA` requires premultiplied RGB. For white at alpha 64 this
means 64,64,64 rather than 255,255,255. The first patch hunk changes the image
format before painting. No palette setting controls this internal allocation.

The second hunk skips title and icon painting when the window sets
`_dmlHideCaptionBranding`. Integrated mode supplies its own branding while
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
13.1.0 x64. Use Windows PowerShell 5.1, curl.exe and tar.exe. In the repository,
run `.\qt\setup-build.ps1` from the root, then `.\qt\platform-plugin\build.ps1`.
Alternatively, extract the installed `licenses\qwindows-source.zip` to a
writable directory. From that directory run:

```powershell
$tools="$env:LOCALAPPDATA\DML-Build"
New-Item "$tools\downloads" -ItemType Directory -Force | Out-Null
Copy-Item Vulkan-Headers-1.4.321.tar.gz "$tools\downloads"
.\setup-build.ps1 -ToolsRoot $tools -StockPlatformPlugin
$plugin = .\build.ps1 -ToolsRoot $tools
$plugin.Path
```

The setup step only prepares tools; `build.ps1` builds the modified plugin.
Close DML, back up `platforms\qwindows.dll` and replace it with `$plugin.Path`.
Pass `-Sdk` and `-Mingw` for other SDK/compiler locations. The build verifies
the Vulkan headers, compiles `src` directly with qmake and caches the result
under `patched-plugins`. The cache key covers the source paths and contents,
recipe, project, stock DLL, Qt Core/Gui and compiler binaries.
Delete the reported cache entry to force a rebuild. A missing or corrupt DLL
or checksum stops deployment. No SDK files are replaced.

## Source provenance

`src/plugins/platforms/windows` and `src/3rdparty/wintab` come from
[QtBase 6.11.3](https://download.qt.io/archive/qt/6.11/6.11.3/submodules/qtbase-everywhere-src-6.11.3.tar.xz)
(SHA-256 `46de0710b594945a5d446ae44354daa386141c6903c53781b2ca547bc62f8f8f`).
Only `qwindowswindow.cpp` was changed. The patch records the difference for
review; do not apply it again. See `NOTICE.txt`, `LICENSES` and the Wintab
headers for licensing. DML distributes its Qt plugin changes under LGPLv3.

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
