# DML 0.9.4 Beta • DunluN's Mod Launcher

Windows x64. The Qt Quick interface uses a native C++17 backend. The [published 0.9.4 beta](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.4/DNL-Setup.exe) uses the earlier DNL name. The instructions below describe the current DML build.

Choose a writable installation folder or accept `%LOCALAPPDATA%\Programs\DML`. Upgrades reuse the installed location. Start **DML** from the Start menu or run `DML.exe` from its installed directory. Keep the Qt DLLs and `qml` directory together. Run `Uninstall.exe` there to remove the launcher.

![Qt library](library.png)

## Getting started

1. Close the game and any older launcher, then run the beta installer. Check the detected game folder under **Settings**, where you can also change the language and color scheme. On a clean install, **Install BepInEx** installs only BepInEx 5.4.23.6 x64.
2. DML reuses existing profiles, disabled mods, imported files and cached downloads. Back up `BepInEx` and `NO-ModInstaller-profiles` before testing. **Modpacks → Clone** creates an inactive copy; switch to that copy before trying changes.
3. Use **Add mods** for the catalog, GitHub releases or local DLL/ZIP files. Imported files are initially disabled. Select **Mod updates** to check the active pack. **Update launcher** checks for newer 0.x betas.
4. **Modpacks → dunlun pack** previews the nine plugins and links to their repositories. Frame Generation has a separate setup under **Add mods → Browse catalog**. The author's setup script can change files outside your pack.

![Download and verification progress](progress.png)

![Pack preview](preview.png)

![Compact Russian view](packs-ru.png)

## Languages

DML starts in a supported system language or falls back to English. Choose a language in the quick guide or **Settings → Language** to save it. To install a language pack, put `dml_<locale>.qm` in `translations` beside `DML.exe` and restart DML. [Contribute a translation](translations/README.md).

## Build

Use Windows 10/11 x64 with Windows PowerShell 5.1, `curl.exe` and `tar.exe`. Run from the repository root:

```powershell
# Prepare the tools only
powershell -NoProfile -ExecutionPolicy Bypass -File .\qt\setup-build.ps1

# Compile and package using the prepared tools
powershell -NoProfile -ExecutionPolicy Bypass -File .\qt\build.ps1 -Package
```

Add `-Build` to the setup command to do both steps at once. `-Test` on setup includes the build, packaging and automated tests. For subsequent builds with tests, run `.\qt\build.ps1 -Package -Test`.

After packaging, run `.\qt\TestUpgrade.ps1` separately to test a silent installation in a temporary folder, run the installed application tests and verify that an upgrade refreshes the executable used by earlier Qt shortcuts.

Setup downloads about 265 MiB of tool archives plus 3 MiB of Vulkan header sources. It verifies SHA-256 before extraction and reuses verified downloads on subsequent runs. The Windows plugin sources are in `platform-plugin/src`. No administrator access, permanent PATH changes or game installation are needed. The execution policy override applies only to that PowerShell process.

Tools and downloads live in `%LOCALAPPDATA%\DML-Build`. To change this location, pass the same `-ToolsRoot C:\DMLTools` to both scripts. Use a dedicated directory; deleting it removes the downloaded environment. Choose a short ASCII path without spaces if MinGW has trouble with your profile path.

To use an existing toolchain instead:

```powershell
.\qt\build.ps1 -Sdk C:\Qt\6.11.3\mingw_64 -Mingw C:\Qt\Tools\mingw1310_64 -Nsis 'C:\Program Files (x86)\NSIS' -Package -Test
```

The script downloads and checks miniz 3.1.2 and renders `jet-icon.svg` into a multi-size ICO for the application and installer. The Qt executable has no .NET runtime dependency. Outputs are `dist\qt\DML.exe` and `dist\DML-Setup.exe`. The installer is unsigned.

### Window decoration

Setup caches the [patched Windows platform plugin](platform-plugin/README.md).
The build also prepares it on demand, verifies it after `windeployqt` and uses
it for every default package. For diagnostics only, run
`.\qt\build.ps1 -StockPlatformPlugin -Package -Test` to use the SDK plugin in
`dist\stock\qt` and `dist\stock\DML-Setup.exe`. Setup accepts the same switch.
See the [standalone probe](../diagnostics/caption/README.md) for A/B testing.

Run setup again when upgrading from Qt 6.8.2. The new SDK installs alongside the old one.
Settings → Appearance → Window decoration changes the main window immediately. Integrated
uses Qt's Windows expanded-client-area caption overlay on an opaque background, with
Windows non-client hit testing. Native uses the standard system title bar and buttons.
The selection is independent of the color scheme. High contrast,
older Windows and Qt 6.8 builds use Native.

For interactive testing, check both modes with Gruvbox, Nord, Rosé Pine, Solarized Light
and GitHub Light. Test native button hover and Snap Layouts, right-click, double-click,
dragging from maximized, edge resizing, Alt+Space, Alt+F4 and Win+Arrow. Check
restored, maximized and snapped layouts at 100–200% scaling, including moving between
monitors and taskbar auto-hide. Qt client-area screenshots alone cannot confirm DWM rendering.
Run `dist\qt\DML.exe --test --decoration-test` to cycle those themes in restored and
maximized windows using isolated sample data. Client images go to `%TEMP%\opencode\decoration`;
`%TEMP%\opencode\no-qt-test.log` reports which modes were available.

Local builds use the committed `qt/versions.json`. For release maintenance, run `.\qt\RefreshVersions.ps1` with an authenticated GitHub CLI to refresh it. Review changes to the filenames and digests. The bundled history supplements the live release list when GitHub is unavailable. Installing an uncached version still requires a network connection.

For publication use `.\qt\build.ps1 -Package -Test -ReleaseTag v0.x.y` with the actual new tag in a clean Git checkout and 7-Zip installed. Publish `dist\DML-Setup.exe` as a GitHub pre-release. The installer contains the modified plugin source in `licenses\qwindows-source.zip`. Follow the [source and notice instructions](licenses/README.md), including the release description links. Keep launcher versions below 1.0 until the maintainer explicitly approves graduation from beta. Earlier updaters only query stable releases.

Tests create a temporary game folder and use checksum-verified cached release assets, downloading any missing ones. Set `$env:NO_QT_LIVE='1'` for live GitHub checks or `$env:NO_QT_TRANSFER_TEST='1'` to test progress with a fresh v0.9.0 installer download in an isolated cache. UI snapshots and the log go to `%TEMP%\opencode`. These tests do not start the game or execute graphics setup.
