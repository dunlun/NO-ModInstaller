# NO-ModInstaller • Qt 6 preview

Windows x64. The Qt Quick interface uses a native C++17 backend. The preview installs per user under `%LOCALAPPDATA%\Programs\NO-ModInstaller-Qt`. Start it from the Start menu or run `NO-ModInstaller-Qt.exe` from its installed directory. Keep the Qt DLLs and `qml` directory together. Run `Uninstall.exe` there to remove the preview.

![Qt library](library.png)

## Trying the preview

1. Close the game and the old launcher. Check the detected folder. On a clean install, **Install BepInEx** installs only BepInEx 5.4.23.6 x64.
2. The two launchers share live files, profiles, disabled mods, imported files and the download cache. Back up `BepInEx` and `NO-ModInstaller-profiles` before testing. **Modpacks → Clone** creates an inactive copy; switch to that copy before trying changes.
3. Use **Add mods** for the catalog, GitHub releases or local DLL/ZIP files. Imported files are initially disabled. Select **Check updates** to check the active pack. The version button checks for stable Qt launcher updates with the `NO-ModInstaller-Qt-Setup.exe` asset.
4. **Modpacks → dunlun pack** previews the nine plugins and links to their repositories. Frame Generation has a separate setup under **Add mods → Browse catalog**. The author's setup script can change files outside your pack.

![Pack preview](preview.png)

![Compact Russian view](packs-ru.png)

## Build

Use Qt 6.8.2 for MinGW x64, MinGW 13.1, Windows PowerShell, tar, curl and Unicode NSIS 3. Run from the repository root:

```powershell
.\qt\build.ps1 -Sdk C:\Qt\6.8.2\mingw_64 -Mingw C:\Qt\Tools\mingw1310_64 -Nsis 'C:\Program Files (x86)\NSIS' -Package -Test
```

The script downloads and checks miniz 3.1.2. If the launcher icon is missing, it runs the legacy build once to generate it. The Qt executable has no .NET runtime dependency. Outputs are `dist\qt\NO-ModInstaller-Qt.exe` and `dist\NO-ModInstaller-Qt-Setup.exe`. The installer is unsigned.

Tests create a temporary game folder and use checksum-verified cached release assets, downloading any missing ones. Set `$env:NO_QT_LIVE='1'` for live GitHub checks. UI snapshots and the log go to `%TEMP%\opencode`. These tests do not start the game, execute graphics setup or perform a launcher upgrade.
