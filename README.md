# DNL — DunluN's Mod Launcher

Manage BepInEx mods for Nuclear Option on Windows x64. Switch between modpacks, import your own plugins, and check for updates directly from the authors’ GitHub releases.

**[Download DNL for Windows x64](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/DNL-Setup.exe)** · [Release notes](https://github.com/dunlun/NO-ModInstaller/releases/latest) · [Русский](#русский)

![Qt launcher showing local mods, versions and switches for the active pack](qt/library.png)

## Get started

1. Close Nuclear Option and run **DNL-Setup.exe**. Choose an empty folder for DNL on first install. Open **DNL** from the Start menu and check the separate game folder. Updates reuse your existing installation.
2. Select **Install BepInEx** if needed. This installs only the loader. Existing plugins appear in **My mods**.
3. Open **Add mods** to browse the catalog, enter a public GitHub repository, or import a local DLL or ZIP. Enable imported files in **My mods**.

The Windows build is unsigned. Plugins run code on your PC, so only install files from authors you trust.

## Organize your mods

Choose **Tiles**, **List** or **Compact** beside the search field. DNL remembers your choice. Each entry shows the detected version beside the name and lists the packs containing a copy. The original profile now appears as **default**.

The switch enables or disables a plugin in the active pack. The trash button removes a copy after confirmation. If several packs contain it, choose one. DNL backs up the removed files under `NO-ModInstaller-backups` in the game folder. Removing the last copy of an imported mod also removes its library entry unless a deleted pack still needs it.

![Compact view showing versions, connected packs and removal controls](qt/compact.png)

[See the single-column list](qt/list.png)

## Downloads and updates

The top bar tracks the current file. It shows bytes received and a percentage when the server provides the size. For multiple files, the second bar counts files that passed SHA-256 verification, including cached downloads.

![Example download showing the fourth file at 60% and three of nine files verified](qt/progress.png)

| What to update | Where to click |
| --- | --- |
| Mods in the active pack | **Mod updates** → **Update** or **Update all** |
| DNL | **Update launcher** at the bottom left |
| NO-ModInstaller Qt 2.0.x | Click the version at the bottom left and confirm |
| Windows Forms v1.5.0 | **Check launcher** → **Update launcher** |
| Earlier launchers | [Download the installer](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/DNL-Setup.exe) once |

## Preview and share modpacks

Open **Modpacks → dunlun pack** to review nine optional plugins. Click **GitHub** beside any mod to read its documentation. **Download pack** creates a separate, inactive pack. Click **Switch** when you’re ready. Frame Generation has its own setup under **Add mods → Browse catalog**.

![Pack preview with descriptions, dependencies, release filenames and GitHub links](qt/preview.png)

Use **Clone** to try changes in a copy of your current pack. **Export** shares a JSON list of catalog mods. Personal settings, custom imports and binaries stay on your PC. Friends can open **Import JSON** to preview the list.

The Qt and Windows Forms editions share the same profiles. Back up `BepInEx` and `NO-ModInstaller-profiles` before changing an existing setup.

## Русский

**[Скачать DNL для Windows x64](https://github.com/dunlun/NO-ModInstaller/releases/latest/download/DNL-Setup.exe)**. Закройте игру. При первой установке выберите отдельную папку для DNL. В лаунчере проверьте путь к папке Nuclear Option. Кнопка **Установить BepInEx** устанавливает только загрузчик. Для модов выберите **Добавить моды**, а для просмотра готовой сборки — **Сборки → Сборка dunlun**.

Рядом с поиском выберите вид списка: **Плитка**, **Список** или **Компактно**. Корзина удаляет мод из выбранной сборки с резервным копированием. Чтобы обновить DNL, нажмите **Обновить лаунчер** слева внизу.

![Управление сборками на русском языке в компактном окне](qt/packs-ru.png)

[Build the Qt launcher](qt/README.md#build) · [Mod catalog](catalog.json) · [Windows Forms archive](LEGACY.md)
