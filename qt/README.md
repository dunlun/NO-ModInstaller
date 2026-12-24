# NO-ModInstaller 2.0 • Qt 6

Windows x64. The Qt Quick interface uses a native C++17 backend. [Download the installer](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/NO-ModInstaller-Qt-Setup.exe). It installs per user under `%LOCALAPPDATA%\Programs\NO-ModInstaller-Qt`. Start it from the Start menu or run `NO-ModInstaller-Qt.exe` from its installed directory. Keep the Qt DLLs and `qml` directory together. Run `Uninstall.exe` there to remove the launcher.

![Qt library](library.png)

## Getting started

1. Close the game. In v1.5.0 use **Check launcher → Update launcher**. In Qt use the version button at bottom left. For earlier versions, close the old launcher and run the installer. Check the detected folder. On a clean install, **Install BepInEx** installs only BepInEx 5.4.23.6 x64.
2. The two launchers share live files, profiles, disabled mods, imported files and the download cache. Back up `BepInEx` and `NO-ModInstaller-profiles` before testing. **Modpacks → Clone** creates an inactive copy; switch to that copy before trying changes.
3. Use **Add mods** for the catalog, GitHub releases or local DLL/ZIP files. Imported files are initially disabled. Select **Check updates** to check the active pack. The version button checks for stable Qt launcher updates with the `NO-ModInstaller-Qt-Setup.exe` asset.
4. **Modpacks → dunlun pack** previews the nine plugins and links to their repositories. Frame Generation has a separate setup under **Add mods → Browse catalog**. The author's setup script can change files outside your pack.

![Download and verification progress](progress.png)

![Pack preview](preview.png)

![Compact Russian view](packs-ru.png)

## Build

Use Qt 6.8.2 for MinGW x64, MinGW 13.1, Windows PowerShell, tar, curl and Unicode NSIS 3. Run from the repository root:

```powershell
.\qt\build.ps1 -Sdk C:\Qt\6.8.2\mingw_64 -Mingw C:\Qt\Tools\mingw1310_64 -Nsis 'C:\Program Files (x86)\NSIS' -Package -Test
```

The script downloads and checks miniz 3.1.2. If the launcher icon is missing, it runs the legacy build once to generate it. The Qt executable has no .NET runtime dependency. Outputs are `dist\qt\NO-ModInstaller-Qt.exe` and `dist\NO-ModInstaller-Qt-Setup.exe`. The installer is unsigned.

The build also creates `dist\upgrade\NO-ModInstaller.exe`, a .NET Framework compatibility launcher with the setup embedded for v1.5.0. Publish both EXEs. Run `.\qt\TestUpgrade.ps1 -Legacy <path-to-public-1.5.0-exe>` to test the old updater protocol and installed Qt app separately.

Tests create a temporary game folder and use checksum-verified cached release assets, downloading any missing ones. Set `$env:NO_QT_LIVE='1'` for live GitHub checks or `$env:NO_QT_TRANSFER_TEST='1'` to test progress with a fresh v2.0.0 installer download in an isolated cache. UI snapshots and the log go to `%TEMP%\opencode`. These tests do not start the game or execute graphics setup.
