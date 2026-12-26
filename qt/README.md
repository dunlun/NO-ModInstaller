# DNL 0.9.4 Beta • DunluN's Mod Launcher

Windows x64. The Qt Quick interface uses a native C++17 backend. [Download DNL Beta](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.4/DNL-Setup.exe). Choose a writable installation folder or accept `%LOCALAPPDATA%\Programs\DNL`. Upgrades reuse the installed location. Start **DNL** from the Start menu or run `DNL.exe` from its installed directory. Keep the Qt DLLs and `qml` directory together. Run `Uninstall.exe` there to remove the launcher.

![Qt library](library.png)

## Getting started

1. Close the game and any older launcher, then run the beta installer. Check the detected game folder under **Settings**, where you can also change the language and color scheme. On a clean install, **Install BepInEx** installs only BepInEx 5.4.23.6 x64.
2. The two launchers share live files, profiles, disabled mods, imported files and the download cache. Back up `BepInEx` and `NO-ModInstaller-profiles` before testing. **Modpacks → Clone** creates an inactive copy; switch to that copy before trying changes.
3. Use **Add mods** for the catalog, GitHub releases or local DLL/ZIP files. Imported files are initially disabled. Select **Mod updates** to check the active pack. **Update launcher** checks for newer 0.x betas.
4. **Modpacks → dunlun pack** previews the nine plugins and links to their repositories. Frame Generation has a separate setup under **Add mods → Browse catalog**. The author's setup script can change files outside your pack.

![Download and verification progress](progress.png)

![Pack preview](preview.png)

![Compact Russian view](packs-ru.png)

## Build

Use Windows 10/11 x64 with Windows PowerShell 5.1, `curl.exe`, `tar.exe` and the Windows .NET Framework 4.x compiler (`csc.exe`, used for the compatibility launcher). Run from the repository root:

```powershell
# Prepare the tools only
powershell -NoProfile -ExecutionPolicy Bypass -File .\qt\setup-build.ps1

# Compile and package using the prepared tools
powershell -NoProfile -ExecutionPolicy Bypass -File .\qt\build.ps1 -Package
```

Add `-Build` to the setup command to do both steps at once. `-Test` on setup includes the build, packaging and automated tests. For subsequent builds with tests, run `.\qt\build.ps1 -Package -Test`. The root `build.ps1` builds the archived Windows Forms launcher.

Setup downloads about 255 MiB of archives for Qt 6.8.2, MinGW 13.1 x64, NSIS 3 and miniz 3.1.2. It verifies SHA-256 before extraction and reuses verified downloads on subsequent runs. No administrator access, permanent PATH changes or game installation are needed. The execution policy override applies only to that PowerShell process.

Tools and downloads live in `%LOCALAPPDATA%\DNL-Build`. To change this location, pass the same `-ToolsRoot C:\DNLTools` to both scripts. Use a dedicated directory; deleting it removes the downloaded environment. Choose a short ASCII path without spaces if MinGW has trouble with your profile path.

To use an existing toolchain instead:

```powershell
.\qt\build.ps1 -Sdk C:\Qt\6.8.2\mingw_64 -Mingw C:\Qt\Tools\mingw1310_64 -Nsis 'C:\Program Files (x86)\NSIS' -Package -Test
```

The script downloads and checks miniz 3.1.2 and renders `jet-icon.svg` into a multi-size ICO for the application and installer. The Qt executable has no .NET runtime dependency. Outputs are `dist\qt\DNL.exe` and `dist\DNL-Setup.exe`. The installer is unsigned.

Local builds use the committed `qt/versions.json`. For release maintenance, run `.\qt\RefreshVersions.ps1` with an authenticated GitHub CLI to refresh it. Review changes to the filenames and digests. The bundled history supplements the live release list when GitHub is unavailable. Installing an uncached version still requires a network connection.

Publish `dist\DNL-Setup.exe` as a GitHub pre-release tagged `v0.x.y`. Keep launcher versions below 1.0 until the maintainer explicitly approves graduation from beta. Earlier updaters only query stable releases.

Tests create a temporary game folder and use checksum-verified cached release assets, downloading any missing ones. Set `$env:NO_QT_LIVE='1'` for live GitHub checks or `$env:NO_QT_TRANSFER_TEST='1'` to test progress with a fresh v0.9.0 installer download in an isolated cache. UI snapshots and the log go to `%TEMP%\opencode`. These tests do not start the game or execute graphics setup.
