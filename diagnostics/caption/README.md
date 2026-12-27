# Windows caption diagnostic (Qt 6.11.3 / MinGW 13.1 x64)

This is a separate qmake application. The comparison uses the same cached
plugin as DML. Use a Windows 11 desktop, not a service session, for visual checks.
Run `qt\setup-build.ps1` first if the DML SDK is missing.

```powershell
.\diagnostics\caption\build.ps1
$lab="$env:TEMP\opencode\dml-qt6113-caption-lab"
& "$lab\stock\run.cmd"
```

The stock probe starts with the two Qt client-area hints, opaque backgrounds,
the Basic controls style and no native event interception. The sidebar is the
same color as Nord; `--light` uses GitHub Light. Close the window between runs.
The console prints the loaded plugin path. The probe identifies the loaded DLL
by SHA-256 against `plugins.txt` and shows STOCK, PATCHED or UNKNOWN in the
window. UNKNOWN means the manifest is missing or the DLL was not recognized.
Try these arguments in order:

| Arguments | Comparison |
|---|---|
| none | Qt defaults, including system color scheme and safe area |
| `--imperative` | Previous C++ `setProperty` before the safe area changes |
| `--zero` | Explicit QML padding override |
| `--zero --theme` | Request the application color scheme via Qt style hints |
| `--zero --theme --dwm` | Additionally request the matching DWM frame treatment |
| `--dml` | Use DML's actual controller instead of the stock flag setup |

Add `--light` for light colors. DML has no stylesheet or global palette override.
The controller is optional: copying this folder out of the repo omits `--dml`.
`--pixels` runs only the bitmap comparison; `--check` exits after logging layout.
For the prebuilt `CaptionProbe.exe`, use the exact Qt 6.11.3 DML SDK:

```powershell
$sdk="$env:LOCALAPPDATA\DML-Build\qt-6.11.3"
$env:PATH="$sdk\bin;$sdk\Tools\mingw1310_64\bin;$env:PATH"
.\CaptionProbe.exe --dml
```

## What the tests establish

On the Windows build host the safe top was 31 logical pixels. The stock and
imperative cases both put the sidebar at y=31. `--zero` and `--dml` put it at
y=0. `ApplicationWindow` installs a binding on `topPadding`; replacing that
binding in QML leaves the workspace header free to apply its own inset. QWidget
attributes do not apply. DML's `--test --decoration-test` checks both top-edge
colors in the client image, not just the position of the heading.

Qt's Windows plugin paints the caption glyphs and hover rectangles in a separate
layered window. `NoTitleBarBackgroundHint` skips the full background fill. The
minimize/maximize brush uses white alpha 64 or black alpha 32, selected via Qt's
dark frame support and style hints. There is no separate pressed brush here.
The probe samples the **raw BGRA DIB section** returned by `toHBITMAP()` and
uses Win32 `AlphaBlend` with `AC_SRC_ALPHA` over an opaque background. Observed:

| Brush | Straight RGBA → output | Premultiplied RGBA → output |
|---|---|---|
| White over `#242933` | `(255,255,255,64)` → `#1B1F25` | `(64,64,64,64)` → `#5B5F66` |
| Black over `#EFF2F5` | `(0,0,0,32)` → `#D1D4D6` | `(0,0,0,32)` → `#D1D4D6` |

Straight white violates the premultiplied input contract. The invalid input
wrapped in this GDI test; it need not produce the same color in desktop
composition. Premultiplication corrects white blending. It cannot change a
pure black sample. This does not prove a fix for every hover state.

Sources: [Qt caption renderer](https://github.com/qt/qtbase/blob/v6.11.3/src/plugins/platforms/windows/qwindowswindow.cpp#L3541),
[bitmap conversion](https://github.com/qt/qtbase/blob/v6.11.3/src/gui/image/qpixmap_win.cpp),
[Qt Quick padding](https://github.com/qt/qtdeclarative/blob/v6.11.3/src/quicktemplates/qquickapplicationwindow.cpp#L807),
[Win32 blend contract](https://learn.microsoft.com/windows/win32/api/wingdi/ns-wingdi-blendfunction).

## Isolated plugin comparison

With 7-Zip, curl and Windows tar installed, use a fresh lab directory:

```powershell
.\diagnostics\caption\build.ps1 -ComparePlugin
& "$lab\stock\run.cmd" --dml
& "$lab\patched\run.cmd" --dml
```

The build downloads verified source archives and changes only the caption image
format in a temporary source tree. The diagnostic uses qmake against the SDK's
private headers rather than rebuilding QtBase. The SDK and launcher deployment
are not touched. Confirm the printed plugin path for each run. Repeat with
`--zero --theme` and with `--light`, using opposite Windows and app themes.
Capture the actual desktop with the pointer visible (screen recording is best).
Check restored/maximized, active/inactive, each button hovered and held down,
pointer exit, maximize/restore, Snap Layouts, drag, system menu, edge resize,
and transitions between DPI scales. A Qt client grab does not include this overlay.

The [plugin notes](../../qt/platform-plugin/README.md) record interactive A/B
results and retirement criteria. The format change adds no pressed state and
does not change hover opacity or event handling.
