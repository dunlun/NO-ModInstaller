# NO-ModInstaller

**[Download NO-ModInstaller.exe](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/NO-ModInstaller.exe)** · [All releases and manual ZIP](https://github.com/dunlun/NO-ModInstaller/releases/latest)

For Steam's Nuclear Option on Windows x64 (.NET Framework 4.8 recommended). Download just the EXE, close the game, confirm the game folder, select **CNO-EVIL**, **NO-GPD** and **CNO-Extensions**, then click **Install selected**. Internet access is required for dependencies. The build is unsigned. Only run copies from a trusted source.

**Скачать:** нужен только [NO-ModInstaller.exe](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/NO-ModInstaller.exe). Закройте игру, проверьте папку, выберите **CNO-EVIL**, **NO-GPD** и **CNO-Extensions**, затем нажмите **Установить выбранное**. Для скачивания зависимостей нужен интернет.

**Manual install:** The `NO-ModPack-1.1.1.zip` release asset includes NO-GPD 0.6.3 and CNO-Extensions 0.3.3 test. Install BepInEx 5 x64 and CNO-EVIL 1.1.9 separately. Back up your plugins, then merge the ZIP's `BepInEx` folder into the game directory. Only if you use Aryx, replace `BepInEx/plugins/NO-GPD/NO-GPD.dll` with `Profiles/Aryx/NO-GPD.dll` from the ZIP. GitHub's source archives are for developers.

**Window controls:** Drag the edges or maximize the launcher. The mod grid changes its column count with the available width. Click **Full screen** or press **F11** for borderless fullscreen on the current monitor. Press **Esc** or **F11** to restore the previous window or maximized view.

**Размер окна:** Потяните за край окна или разверните его. Число столбцов в списке модов изменится автоматически. Нажмите **На весь экран** или **F11** для полноэкранного режима. Нажмите **Esc** или **F11**, чтобы вернуться к прежнему размеру.

**Language / Язык:** On first launch choose **ENG** or **RUS**, read the quick guide and click **Open launcher**. Reopen it with **Quick guide** beside the language selector. При первом запуске выберите **ENG** или **RUS**, прочитайте краткое руководство и нажмите «Открыть установщик». Чтобы вернуться к инструкции, нажмите «Руководство» рядом с выбором языка. Windows dialogs and third-party installers use their own language settings.

1. Close Nuclear Option, open the launcher and check the detected Steam folder.
2. To preserve your existing setup, enter a new name and choose **Clone active** or **Start empty** before installing anything. Your existing pack is called **My original setup**.
3. Select CNO-EVIL to enable NO-GPD 0.6.3 and CNO-Extensions 0.3.3 test. CNO-EVIL is pinned to 1.1.9. Click **Install selected** to apply. BepInEx 5.4.23.6 x64 downloads from BepInEx/BepInEx on first install if needed. Existing BepInEx 5 is retained. Downloads are checked against SHA-256 and cached under `%LOCALAPPDATA%\NO-ModInstaller\cache`.
4. Test in single player first. CNO-EVIL changes gameplay. Check multiplayer rules and agree on versions. Play via Steam launches Steam's installed copy.

## Local modpacks

Close the game before switching. **Start empty** creates and activates a blank pack. **Clone active** copies the current plugins, patchers and configuration into a separate pack. If BepInEx is missing, click **Install selected** even with all mods unchecked to install the loader alone.

### Manage modpacks / Управление сборками

Open **Manage modpacks** in the right sidebar. The manager shows the enabled mods in each pack. Close Nuclear Option before changing packs or files.

- Sort by name in either direction, or select a pack and use **↑ / ↓** for a custom order. The launcher dropdown follows this order. Returning to **Custom order** restores your manual order.
- **New pack** creates an empty profile. **Duplicate** copies the selected profile, including its settings and disabled mods, without its caches. Both stay inactive until you choose **Switch modpack**.
- **Rename** works for active and saved packs. Profile names must be unique.
- **Delete** asks for confirmation and moves an inactive profile into `NO-ModInstaller-profiles/.trash`. Switch to another pack before removing the active one. **Deleted → Restore** lets you recover a pack under an available name. Deleted packs still use disk space.

В правой панели нажмите **Управление сборками**. Выберите сборку, чтобы увидеть включённые моды. Стрелки **↑ / ↓** задают свой порядок. Новые сборки и копии остаются неактивными до переключения. Чтобы удалить активную сборку, сначала выберите другую. Для восстановления откройте **Удалённые → Восстановить**.

### Mod selection

One alphabetical list combines built-in downloads, imported files and plugins found in the active and saved packs. The count includes available mods. A standalone DLL or a top-level plugin directory is one package, so bundled runtime libraries stay with their mod. Hover over a discovered mod to see its filename and source pack. **Check updates** also rescans these directories.

Drop trusted DLLs or ZIPs onto the launcher, or click **+ Add mods** to choose files. Imports start disabled. Close the game before switching local mods. Enabling one from another pack copies its files and any matching patcher into the active pack. Disabling it stores the files in the profile for restoration. Active files take priority over disabled copies, then other profiles. Imported files are stored in `NO-ModInstaller-profiles/.mods`. They are not bundled into the EXE or updated automatically.

Each file becomes one entry named after the file. Import plugin-only ZIPs (up to 2,048 entries and 512 MiB extracted). For archives containing `BepInEx/plugins/`, only that subtree is imported. Other plugin archives retain their directory layout. Use the author's installer for mods requiring patchers, native game files or setup scripts. Check dependencies yourself. Import another version under a distinct filename and disable the previous version first.

Choose a saved pack from the dropdown and click **Switch modpack**. No reinstall is required. Any edits made directly in the active folders travel with the pack. Local switches act immediately. For downloads, click **Install selected** to apply the selection. **My original setup** is editable, so keep it untouched if you want to return to the exact original files.

The active pack uses `BepInEx/plugins`, `config`, `patchers`, `cache` and `Blueprinter_Cache`. Switching moves these directories into and out of `NO-ModInstaller-profiles` beside the game EXE. Keep that folder intact. Back up both it and BepInEx before uninstalling the game. If interrupted, reopen the launcher with the game closed to recover. BepInEx core, native graphics files, game settings and files outside those five folders are shared. An empty profile still loads any installed BepInEx core.

## Optional GitHub releases

- [Aryx Weapons Pack](https://github.com/Aryx3D/AryxWeaponryPack) selects [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) automatically. Selecting Aryx switches the selected NO-GPD build to the Aryx + CNO-EVIL profile. Keep Aryx checked if you use it; otherwise NO-GPD installs the CNO-EVIL profile. Previous versioned DLLs directly under `BepInEx/plugins` are backed up and removed during upgrade.
- [Frame Generation](https://github.com/Talon-One-Fighter-Squadron/nuclear-option-frame-generation) is optional. Choosing FSR or DLSS + FSR downloads about 100 MB. After confirmation the launcher runs the author's `Setup.cmd` separately, outside the launcher backup and rollback system. DLSS setup also downloads NVIDIA components. In Steam select DirectX 12 for DLSS or Vulkan for FSR. For first Vulkan use reach the main menu, exit and restart.
- The launcher saves selections per profile on install and switch. It checks selected releases on startup and reuses release information during the session. **Check updates** requests fresh data. Graphics setup runs again each time you install with graphics selected. To skip it choose Skip graphics setup.

Check for duplicate DLLs in other plugin folders before installing. The launcher only manages specific paths. Changed originals are saved under `NO-ModInstaller-backups` in the game directory; to restore, close the game, remove replacement DLLs, copy the corresponding files back to their relative paths and remove the final `.bak` extension. New files have no previous copy. There is no automated uninstall.

## Publishing personal mod updates

The default build embeds the two personal mods and checks [dunlun/NO-ModInstaller](https://github.com/dunlun/NO-ModInstaller/releases) for releases. A missing repository or latest release (HTTP 404) falls back to the bundled versions, which may be older than installed files. Build command:

```powershell
.\build.ps1 -Repository dunlun/NO-ModInstaller -Version 1.1.1 -Test
```

Attach both `dist/NO-ModInstaller.exe` and `dist/NO-ModPack-1.1.1.zip` to a stable GitHub release marked latest. For subsequent releases update the input archive names in `build.ps1`, increment `-Version`, rebuild and attach the EXE and new `NO-ModPack-X.Y.Z.zip` to the new latest release. Keep one matching archive per release. Publish only files you may redistribute.

On startup the configured launcher downloads a newer pack automatically from that repository. Installation requires confirmation. GitHub must provide SHA-256 digests. Network or API failures can block installation. The EXE itself is updated manually. Changes to required filenames, dependencies or version pins require a new launcher. The bundled ZIP excludes third-party plugins; the build includes the CNO-Extensions font license and testing notes.

Run `.\build.ps1 -Test` for a local build and temporary-folder integration checks with live GitHub downloads. Keep the two sibling source projects in place.
