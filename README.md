# NO-ModInstaller

**[Download the Qt 6 installer for Windows x64](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/NO-ModInstaller-Qt-Setup.exe)** · [Screenshots and instructions](qt/README.md) · [Release notes](https://github.com/dunlun/NO-ModInstaller/releases/latest)

**Upgrading from v1.5.0?** Close Nuclear Option, click **Check launcher** beside the version, then **Update launcher to v2.0.0** and confirm. If the update is already shown, just select it. **Check updates** is for mods. The old `NO-ModInstaller.exe` link also works and includes the installer. Versions before 1.5 need the installer above once.

The Qt edition shares your existing game folders and modpacks. Back up `BepInEx` and `NO-ModInstaller-profiles` before switching. The sections below document the legacy Windows Forms interface.

## Windows Forms v1.5.0

For Steam's Nuclear Option on Windows x64 (.NET Framework 4.8 recommended). Download the EXE, close the game and confirm the game folder. The launcher downloads plugins directly from their authors' public GitHub releases. No GitHub account is required. This build is unsigned. Plugins run code on your computer, so only use trusted projects.

### First launch

Click **Install BepInEx** to install only the shared loader. Skip this step if BepInEx 5 is already installed. No mod is selected or downloaded on first launch. The main list shows only plugins already on your PC. You can preview a pack before installing the loader.

![Fresh installation](clean-install.png)

### Choose a pack

- **Your own:** Enter a pack name, choose **Start empty**, then open **Add mods → Browse catalog**. Click **Install** beside a plugin and review its dependencies. Use **Add mods** for other public GitHub repositories or local files.
- **dunlun's preset:** Open **Manage modpacks → dunlun pack**, review the preview, name your pack and click **Download pack**. Choose **Switch modpack** after import. It includes [NO-GPD](https://github.com/dunlun/NO-GPD), [CNO-Extensions](https://github.com/dunlun/CNO-Extensions), [NO-HOTAS](https://github.com/dunlun/NO-HOTAS), [Input Device Lock](https://github.com/dunlun/NOInputDeviceLock), [Loadout Camera](https://github.com/hangarworkshopmods-maker/Nuclear-Option-LoadoutCamera), [NOControllerVibration](https://github.com/pauel3312/NOControllerVibration) (DLL), CNO-EVIL, Aryx and Blueprinter. Frame Generation requires a separate choice in **Add mods → Browse catalog → Frame Generation → Setup** after switching.
- **Share a pack:** Select a profile in **Manage modpacks → Export pack** and send the JSON file. Your friend chooses **Import pack**, reviews the list and saves it under a new name. The file contains catalog names only. It excludes settings, binaries, custom imports and local-only mods. The launcher lists omissions before export. Imports resolve current versions and dependencies and keep the current pack active until you switch.

**Скачать:** нужен только [NO-ModInstaller.exe](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/NO-ModInstaller.exe). Закройте игру и проверьте папку. **Установить BepInEx** устанавливает только загрузчик. Для модов выберите **Добавить моды → Каталог модов**. Нажмите **Управление сборками → Сборка dunlun**, просмотрите список и выберите **Скачать сборку**. После загрузки переключитесь на новую сборку. Графика настраивается отдельно.

Click **GitHub** in any preview row to open the author's repository in your browser before downloading. Select the row to see the exact release filename. Canceling leaves profiles untouched.

![Preview before downloading](pack-preview.png)

## Updating the launcher / Обновление установщика

**Using 1.4.2 or earlier?** [Download the EXE once](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/NO-ModInstaller.exe) and replace your old copy. Keep it in a writable folder.

Starting with 1.5.0, the launcher checks GitHub for a stable release in the background on startup. Click **Update launcher to …** under the title and confirm to download, verify the GitHub SHA-256 checksum, and restart in place. Click **Check launcher** to check manually. Offline checks never block local modpack management. Your game folder, active pack and settings carry over.

**Версия 1.4.2 или старше?** Один раз скачайте новый EXE и замените старый файл в папке с правом записи. Начиная с 1.5.0 установщик проверяет обновления при запуске. Нажмите **Обновить до …** под заголовком и подтвердите перезапуск. Для ручной проверки нажмите **Проверить версию**. Выбранная папка игры, сборка и настройки сохранятся.

## Updating mods / Обновление модов

Open **Check updates** to compare installed plugins in the active pack with the [catalog](catalog.json). Select a row for its description and dependencies. **Update** updates one mod. **Update all** selects installed, outdated mods and any required dependencies. Review the list before confirming. The launcher backs up replaced files and leaves other profiles untouched.

Disabled, imported, unknown-version and newer local builds stay untouched. Enable a disabled mod before updating it. Use **Graphics setup** separately for Frame Generation. Local-only plugins require an author-provided download. A warning indicates when bundled or cached catalog versions are shown instead of live results.

Нажмите **Проверить версии**, чтобы сравнить версии модов активной сборки. Выберите строку для просмотра описания и зависимостей. Нажмите **Обновить** для одного мода или **Обновить все** для всех устаревших модов. Проверьте перечень перед подтверждением. Отключённые моды сначала нужно включить.

![Update window](updates.png)

**Window controls:** Drag the edges or maximize the launcher. The mod grid changes its column count with the available width. Click **Full screen** or press **F11** for borderless fullscreen on the current monitor. Press **Esc** or **F11** to restore the previous window or maximized view.

**Размер окна:** Потяните за край окна или разверните его. Число столбцов в списке модов изменится автоматически. Нажмите **На весь экран** или **F11** для полноэкранного режима. Нажмите **Esc** или **F11**, чтобы вернуться к прежнему размеру.

**Language / Язык:** On first launch choose **ENG** or **RUS**, read the quick guide and click **Open launcher**. Reopen it with **Quick guide** beside the language selector. При первом запуске выберите **ENG** или **RUS**, прочитайте краткое руководство и нажмите «Открыть установщик». Чтобы вернуться к инструкции, нажмите «Руководство» рядом с выбором языка. Windows dialogs and third-party installers use their own language settings.

1. Close Nuclear Option, open the launcher and check the detected Steam folder.
2. To preserve your existing setup, enter a new name and choose **Clone active** or **Start empty** before installing anything. Your existing pack is called **My original setup**.
3. Use **Install BepInEx** for BepInEx 5.4.23.6 x64. Existing BepInEx 5 is retained. Use **Add mods** for plugins. NO-GPD and CNO-Extensions require [CNO-EVIL](https://github.com/croezus/CNO-EVIL). The launcher checks its latest stable GitHub release and uses the standard versioned ZIP. Check compatibility with your other plugins before upgrading. Downloads are checked against SHA-256 and cached under `%LOCALAPPDATA%\NO-ModInstaller\cache`.
4. Test in single player first. CNO-EVIL changes gameplay. Check multiplayer rules and agree on versions. Play via Steam launches Steam's installed copy.

## Local modpacks

Close the game before switching. **Start empty** creates and activates a blank pack. **Clone active** copies the current plugins, patchers and configuration into a separate pack.

### Manage modpacks / Управление сборками

Open **Manage modpacks** in the right sidebar. The manager shows the enabled mods in each pack. Close Nuclear Option before changing packs or files.

- Sort by name in either direction, or select a pack and use **↑ / ↓** for a custom order. The launcher dropdown follows this order. Returning to **Custom order** restores your manual order.
- **New pack** creates an empty profile. **Duplicate** copies the selected profile, including its settings and disabled mods, without its caches. Both stay inactive until you choose **Switch modpack**.
- **Rename** works for active and saved packs. Profile names must be unique.
- **Delete** asks for confirmation and moves an inactive profile into `NO-ModInstaller-profiles/.trash`. Switch to another pack before removing the active one. **Deleted → Restore** lets you recover a pack under an available name. Deleted packs still use disk space.

В правой панели нажмите **Управление сборками**. Выберите сборку, чтобы увидеть включённые моды. Стрелки **↑ / ↓** задают свой порядок. Новые сборки и копии остаются неактивными до переключения. Чтобы удалить активную сборку, сначала выберите другую. Для восстановления откройте **Удалённые → Восстановить**.

### Mod selection

One alphabetical list combines imported files and plugins found in the active and saved packs. A standalone DLL or a top-level plugin directory is one package, so bundled runtime libraries stay with their mod. Hover over a discovered mod to see its filename and source pack. **Check updates** also rescans these directories.

In **Add mods**, paste a public GitHub repository URL, click **Find release**, choose a plugin-only DLL or ZIP and click **Add mod**. This uses the latest stable release and requires a GitHub SHA-256 digest (128 MiB maximum). For projects already in the catalog use the main switches. GitHub limits anonymous requests; on errors, retry later or use **Local DLL / ZIP** or drag and drop.

Custom imports start disabled. Close the game before switching local mods. Enabling one from another pack copies its files and any matching patcher into the active pack. Disabling it stores the files in the profile for restoration. Active files take priority over disabled copies, then other profiles. Imported files are stored in `NO-ModInstaller-profiles/.mods`. They are not bundled into the EXE or updated automatically.

Each file becomes one entry named after the file. Import plugin-only ZIPs (up to 2,048 entries and 512 MiB extracted). For archives containing `BepInEx/plugins/`, only that subtree is imported. Other plugin archives retain their directory layout. Use the author's installer for mods requiring patchers, native game files or setup scripts. Check dependencies yourself. Import another version under a distinct filename and disable the previous version first.

Choose a saved pack from the dropdown and click **Switch modpack**. No reinstall is required. Any edits made directly in the active folders travel with the pack. Local switches act immediately. **My original setup** is editable, so keep it untouched if you want to return to the exact original files.

The active pack uses `BepInEx/plugins`, `config`, `patchers`, `cache` and `Blueprinter_Cache`. Switching moves these directories into and out of `NO-ModInstaller-profiles` beside the game EXE. Keep that folder intact. Back up both it and BepInEx before uninstalling the game. If interrupted, reopen the launcher with the game closed to recover. BepInEx core, native graphics files, game settings and files outside those five folders are shared. An empty profile still loads any installed BepInEx core.

## Optional GitHub releases

- [Aryx Weapons Pack](https://github.com/Aryx3D/AryxWeaponryPack) selects [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) automatically. Selecting Aryx switches the selected NO-GPD build to the Aryx + CNO-EVIL profile. Keep Aryx checked if you use it; otherwise NO-GPD installs the CNO-EVIL profile. Previous versioned DLLs directly under `BepInEx/plugins` are backed up and removed during upgrade.
- [Frame Generation](https://github.com/Talon-One-Fighter-Squadron/nuclear-option-frame-generation) is optional. Choosing FSR or DLSS + FSR downloads about 100 MB. After confirmation the launcher runs the author's `Setup.cmd` separately, outside the launcher backup and rollback system. DLSS setup also downloads NVIDIA components. In Steam select DirectX 12 for DLSS or Vulkan for FSR. For first Vulkan use reach the main menu, exit and restart.
- Startup reads local files. Browsing the catalog, previewing a pack or checking updates fetches current release metadata. Plugin downloads require confirmation.

Check for duplicate DLLs in other plugin folders before installing. The launcher only manages specific paths. Changed originals are saved under `NO-ModInstaller-backups` in the game directory; to restore, close the game, remove replacement DLLs, copy the corresponding files back to their relative paths and remove the final `.bak` extension. New files have no previous copy. There is no automated uninstall.

## Publishing personal mod updates

1. Publish a new stable release on the **mod's own repository**, marked latest, with tag `vX.Y.Z`. Keep asset names and ZIP layouts consistent with [catalog.json](catalog.json), replacing only the version. Include both NO-GPD variants. Never replace an asset under an existing version.
2. Verify with **Check updates**. The launcher queries all upstream release APIs. Update the fallback `version`, `url` and lowercase `sha256` in `catalog.json` on `main` for clients affected by GitHub rate limits. For NO-GPD also update `aryxUrl` and `aryxSha256`.
3. Keep the manager repository's latest release for the EXE. The catalog is trusted: protect write access. Only supported owners, dependencies and installation paths are accepted. New managed mod types or changed layouts require a launcher update.

For a launcher release, build on Windows with .NET Framework. No sibling projects or mod archives are required. Tests use temporary game folders and download any missing release assets.

```powershell
.\build.ps1 -Repository dunlun/NO-ModInstaller -Version 1.5.0 -Test
```

For launcher updates, publish `NO-ModInstaller.exe` on the configured repository as a stable `vX.Y.Z` release matching the embedded build version. Keep the `--apply-update` and `--updated` startup protocol compatible with previous launchers.

Attach only `dist/NO-ModInstaller.exe` and mark the release latest. Verify that GitHub reports the matching SHA-256 digest.
