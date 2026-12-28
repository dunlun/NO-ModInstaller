# <img src="qt/ifrit-logo.svg" width="46" alt=""> DML — DunluN's Mod Launcher

Manage BepInEx mods for Nuclear Option on Windows x64. Switch between modpacks, import your own plugins, and check for updates directly from the authors’ GitHub releases.

**DML 0.9.5 Beta for Windows x64** · [Installer](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.5/DML-Setup.exe) · [Portable ZIP](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.5/DML-Portable.zip) · [Release notes](https://github.com/dunlun/NO-ModInstaller/releases/tag/v0.9.5) · [Русский](#русский)

**Upgrading from DNL 0.9.4?** Close DNL and install or extract DML separately. The old updater cannot find DML. Check the game folder in **Settings** to access your existing modpacks. For sharing between versions, use [JSON export](#preview-and-share-modpacks). It transfers mod names without exact versions; `DNL1-` codes cannot be imported into DML.

**Upgrading from Qt 2.x?** Close the launcher and run the [DNL 0.9.4 installer](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.4/DNL-Setup.exe) once before following the DNL instructions above. Version numbering restarted at 0.9.0. GitHub’s “Latest” link excludes pre-releases.

![Qt launcher showing local mods, versions and switches for the active pack](qt/library.png)

![KR-67 Ifrit flying across the full width of the active modpack banner](qt/flight.gif)

The preview shows all four flight paths back to back. In DML, the Ifrit pauses for 15 seconds between passes.

## Get started

1. Close Nuclear Option and run the installer. Choose an empty folder for the launcher on first install. Open the launcher from the Start menu and check the separate game folder under **Settings**. Updates reuse your existing installation.
2. Select **Install BepInEx** if needed. This installs only the loader. Existing plugins appear in **My mods**.
3. Open **Browse mods** for the catalog. For other mods, use **Add mods** to enter a public GitHub repository or drop one local DLL or ZIP into DML. Confirm the import, then enable it in **My mods**.

Before changing an existing setup, back up `BepInEx` and `NO-ModInstaller-profiles` in your game folder.

The Windows build is unsigned. DML downloads plugins separately. Plugins run code on your PC, so only install files from authors you trust.

## Browse mods

Search by name, GitHub owner, description or dependency. Filter by availability, installed copies or updates. **Details** shows the file, requirements, connected packs and release notes when GitHub provides them. **Install** and **Update** work directly from the browser. Check the target pack before confirming.

![Search and filter the mod browser](qt/browser.png)

**Mod authors:** [Submit a repository for review](https://github.com/dunlun/NO-ModInstaller/issues/new?template=mod-submission.yml). Include the release file, requirements, installation paths and licensing information. Submissions are public GitHub issues. Maintainers review new sources and include accepted mods in a future launcher build.

## Organize your mods

Choose **Tiles** or **List** beside the search field. DML remembers your choice. Each entry shows the detected version beside the name and lists the packs containing a copy. The original profile appears as **default**.

Installed versions can differ between packs and from the [bundled catalog](catalog.json). A plugin may also report a different version from its release filename. For example, Aryx Weapons Pack 1.1.4 reports 1.0.0.

Click **A → Z** to cycle through alphabetical, reverse alphabetical, enabled-first and version sorting. The **ⓘ** button opens details without toggling the plugin.

Use the switch to disable a mod temporarily. To delete it, click the trash icon and check the pack named in the confirmation. **Yes permanently deletes that copy.** DML uses the active pack when possible, otherwise the first pack listed. Copies in other packs stay intact.

![Single-column list showing mod versions, connected packs and removal controls](qt/list.png)

## Choose a mod version

Close Nuclear Option and select the pack you want to change. In **Browse mods → Details → Versions**, choose a release and confirm the installation. DML lists stable releases matching the catalog's file naming rules and verifies the download against its SHA-256 checksum. Older versions can be incompatible with your game or other plugins. **Update all** can replace your selection.

![NO-GPD version picker with the installed version and earlier releases](qt/versions.png)

**Roll back to…** in Details restores the previous plugin files from a local backup made when DML 0.9.3 or later replaced that version in this pack. It works offline and leaves settings alone. DML checks both the backup and installed files before restoring. This does not undo a deletion or a first install.

The picker excludes imported files and Frame Generation. Enable disabled catalog mods first. If another active mod requires a dependency you want to downgrade, disable that mod before proceeding.

## Diagnose a modpack

Open **Diagnostics → Active pack** to check BepInEx 5, duplicate DLL names and missing catalog dependencies. **Find mod** searches the browser for the requirement. If you already have a copy, enable it in **My mods**. Use **Scan again** after changes.

![Example diagnostics for a test pack with two Blueprinter versions and a missing dependency](qt/diagnostics.png)

Duplicate names are clues: two plugins may legitimately bundle the same library. The scan does not disable or delete files. A clean scan cannot rule out every incompatibility.

**Log errors** and **Log warnings** show the last 100 matching lines per tab from the final 1 MiB of `BepInEx/LogOutput.log`. The log stays on your PC. Check the timestamp, since the last game session may have used another pack.

## Downloads and updates

The top bar tracks the current file. It shows bytes received and a percentage when the server provides the size. For multiple files, the second bar counts files that passed SHA-256 verification, including cached downloads.

![Example download showing the fourth file at 60% and three of nine files verified](qt/progress.png)

| What to update | Where to click |
| --- | --- |
| Mods in the active pack | **Mod updates** → **Update** or **Update all** |
| Released DML | **Update launcher** at the bottom left. Portable copies open the ZIP download. |
| DNL 0.9.4 → DML | Close DNL and install or extract DML separately. |
| Earlier Qt 2.x releases | [Run the beta installer](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.4/DNL-Setup.exe) once |

## Preview and share modpacks

1. In **Modpacks**, click **Share** on an active or inactive pack.
2. Choose **Match versions** to include detected versions or **Current catalog** for a shorter code. Click **Copy code** and send it to a friend.
3. Your friend opens **Modpacks → Import pack**, pastes the `DML1-` code and clicks **Preview**. If a release is unavailable, choose **Use current versions instead** and preview again.
4. Review the mods, versions and filenames. **Download pack** creates a new inactive pack. Select **Switch** when ready to play.

![Share a modpack with a DML code](qt/share.png)

The code contains the pack name, enabled catalog plugins and optional version numbers. Anyone with the code can read it. Local imports, settings, paths and binaries stay on your PC. DML looks up the files in its own catalog and verifies the downloads. No sharing account or hosting service is needed.

For older launchers, **Share → Export JSON** saves a names-only list. Open it with **Import pack → Import JSON**. Use **Clone** to try changes in a local copy.

Open **Modpacks → dunlun pack** to review nine optional plugins. Click **GitHub** beside any mod to read its documentation. **Download pack** creates a separate, inactive pack. Click **Switch** when you’re ready. Frame Generation has its own setup under **Add mods → Browse catalog**.

![Pack preview with descriptions, dependencies, release filenames and GitHub links](qt/preview.png)

## Русский

**DML 0.9.5 Beta для Windows x64** · [Установщик](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.5/DML-Setup.exe) · [Портативная версия](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.5/DML-Portable.zip) · [Что нового](https://github.com/dunlun/NO-ModInstaller/releases/tag/v0.9.5)

**Переход с DNL 0.9.4:** закройте DNL и установите или распакуйте DML в отдельную папку. Старый лаунчер не найдёт обновление автоматически. Коды `DNL1-` несовместимы с DML. Для обмена сборками используйте JSON: он сохраняет названия модов без точных версий.

Если у вас версия 2.x на базе Qt, сначала закройте лаунчер и один раз запустите [установщик DNL 0.9.4](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.4/DNL-Setup.exe), затем следуйте инструкции выше. Проверьте путь к папке Nuclear Option в разделе **Настройки**. Кнопка **Установить BepInEx** устанавливает только загрузчик.

Перед изменением существующей сборки сохраните копии папок `BepInEx` и `NO-ModInstaller-profiles` из каталога игры. DML скачивает плагины отдельно. Установленные версии могут отличаться от версий в [каталоге](catalog.json) и в других сборках.

**Сборки → Поделиться → Копировать код**: выберите исходные версии или версии каталога. Получателю нужно открыть **Сборки → Импорт**, вставить код и нажать **Просмотр**. После скачивания новая сборка останется неактивной до переключения. Для обмена со старыми версиями доступен экспорт JSON.

В разделе **Каталог модов** ищите моды по названию, автору и зависимостям. Нажмите **Подробнее**, чтобы проверить версию, требования и список изменений. Для импорта перетащите один DLL или ZIP в окно DML. Кнопка **Предложить мод** открывает публичную форму на GitHub.

Рядом с поиском выберите **Плитка** или **Список**. Для временного отключения мода используйте переключатель. Чтобы удалить мод, нажмите на корзину и проверьте название сборки. **Да** удалит эту копию навсегда. Чтобы обновить DML, нажмите **Обновить лаунчер** слева внизу.

Чтобы сменить версию мода, закройте игру и откройте **Каталог модов → Подробнее → Версии**. Если доступна локальная копия предыдущей версии, нажмите **Откатить до…**. Откат относится только к активной сборке. **Обновить всё** может заменить выбранную версию.

В разделе **Диагностика** проверьте загрузчик, возможные дубликаты DLL и зависимости активной сборки. **Найти мод** откроет каталог. Ошибки и предупреждения из локального журнала BepInEx показаны отдельно: они могут относиться к другой сборке.

![Управление сборками на русском языке в компактном окне](qt/packs-ru.png)

**Портативная версия DML:** распакуйте `DML-Portable.zip` в отдельную папку с правом записи. Оставьте `portable.flag` рядом с `DML.exe`. Настройки и кэш хранятся в `data`, а сборки и резервные копии — в папке игры. Для обновления закройте DML и распакуйте новый архив поверх старой версии, сохранив `data`.

## Build from source

On Windows x64, run this from the repository root to provision `.build/` and create `dist\DML-Setup.exe`, `dist\DML-Portable.zip` and `dist\SHA256SUMS.txt`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

For portable use, extract the ZIP into its own writable folder. Keep `portable.flag` beside `DML.exe`. Preferences and downloads stay in `data/`; profiles and backups stay with the game. To update, close DML and extract the new ZIP over the old files, keeping `data/`. Development builds do not check for launcher updates.

[Build options and tests](qt/README.md#build) · [Releasing](docs/RELEASING.md) · [Mod catalog](catalog.json) · [Translations](qt/translations/README.md) · [Licenses and Qt sources](qt/licenses/README.md)
