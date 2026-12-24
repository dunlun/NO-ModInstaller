# <img src="qt/ifrit-logo.svg" width="46" alt=""> DNL — DunluN's Mod Launcher

Manage BepInEx mods for Nuclear Option on Windows x64. Switch between modpacks, import your own plugins, and check for updates directly from the authors’ GitHub releases.

**[Download DNL 0.9.0 Beta for Windows x64](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.0/DNL-Setup.exe)** · [Beta notes](https://github.com/dunlun/NO-ModInstaller/releases/tag/v0.9.0) · [Русский](#русский)

**Coming from 2.x?** Close DNL and run the beta installer once. Version numbering has restarted at 0.9.0. Your settings and modpacks carry over. GitHub’s “Latest” link still points to the older stable build.

![Qt launcher showing local mods, versions and switches for the active pack](qt/library.png)

![KR-67 Ifrit flying across the full width of the active modpack banner](qt/flight.gif)

The preview shows all four flight paths back to back. In DNL, the Ifrit pauses for 15 seconds between passes.

## Get started

1. Close Nuclear Option and run **DNL-Setup.exe**. Choose an empty folder for DNL on first install. Open **DNL** from the Start menu and check the separate game folder. Updates reuse your existing installation.
2. Select **Install BepInEx** if needed. This installs only the loader. Existing plugins appear in **My mods**.
3. Open **Add mods** to browse the catalog, enter a public GitHub repository, or import a local DLL or ZIP. Enable imported files in **My mods**.

The Windows build is unsigned. Plugins run code on your PC, so only install files from authors you trust.

## Organize your mods

Choose **Tiles** or **List** beside the search field. DNL remembers your choice. Each entry shows the detected version beside the name and lists the packs containing a copy. The original profile appears as **default**.

Use the switch to disable a mod temporarily. To delete it, click the trash icon and check the pack named in the confirmation. **Yes permanently deletes that copy.** DNL uses the active pack when possible, otherwise the first pack listed. Copies in other packs stay intact.

![Single-column list showing mod versions, connected packs and removal controls](qt/list.png)

## Downloads and updates

The top bar tracks the current file. It shows bytes received and a percentage when the server provides the size. For multiple files, the second bar counts files that passed SHA-256 verification, including cached downloads.

![Example download showing the fourth file at 60% and three of nine files verified](qt/progress.png)

| What to update | Where to click |
| --- | --- |
| Mods in the active pack | **Mod updates** → **Update** or **Update all** |
| DNL 0.x Beta | **Update launcher** at the bottom left |
| DNL 2.x or NO-ModInstaller | [Run the beta installer](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.0/DNL-Setup.exe) once |

## Preview and share modpacks

Open **Modpacks → dunlun pack** to review nine optional plugins. Click **GitHub** beside any mod to read its documentation. **Download pack** creates a separate, inactive pack. Click **Switch** when you’re ready. Frame Generation has its own setup under **Add mods → Browse catalog**.

![Pack preview with descriptions, dependencies, release filenames and GitHub links](qt/preview.png)

Use **Clone** to try changes in a copy of your current pack. **Export** shares a JSON list of catalog mods. Personal settings, custom imports and binaries stay on your PC. Friends can open **Import JSON** to preview the list.

The Qt and Windows Forms editions share the same profiles. Back up `BepInEx` and `NO-ModInstaller-profiles` before changing an existing setup.

## Русский

**[Скачать DNL 0.9.0 Beta для Windows x64](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.0/DNL-Setup.exe)**. Для перехода с 2.x закройте лаунчер и запустите установщик вручную. При первой установке выберите отдельную папку для DNL. В лаунчере проверьте путь к папке Nuclear Option. Кнопка **Установить BepInEx** устанавливает только загрузчик. Для модов выберите **Добавить моды**, а для просмотра готовой сборки — **Сборки → Сборка dunlun**.

Рядом с поиском выберите **Плитка** или **Список**. Для временного отключения мода используйте переключатель. Чтобы удалить мод, нажмите на корзину и проверьте название сборки. **Да** удалит эту копию навсегда. Чтобы обновить DNL, нажмите **Обновить лаунчер** слева внизу.

![Управление сборками на русском языке в компактном окне](qt/packs-ru.png)

[Build the Qt launcher](qt/README.md#build) · [Mod catalog](catalog.json) · [Windows Forms archive](LEGACY.md)
