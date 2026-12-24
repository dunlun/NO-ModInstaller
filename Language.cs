using System;
using System.Collections.Generic;
using System.Windows.Forms;

static class Lang {
    public static bool Russian;
    public static string Profile(string name) {
        return name==Profiles.Original ? Text("My original setup") : name;
    }
    public static string Text(string key,params object[] args) {
        string value;
        if(!Russian || !Translations.TryGetValue(key,out value)) value=key;
        return args.Length==0?value:String.Format(value,args);
    }
    public static string Error(string message) {
        if(!Russian) return message;
        foreach(var prefix in ErrorPrefixes)
            if(message.StartsWith(prefix.Key,StringComparison.Ordinal))
                return prefix.Value+Error(message.Substring(prefix.Key.Length));
        return Text(message);
    }
    static readonly Dictionary<string,string> ErrorPrefixes=new Dictionary<string,string>{
        {"Missing: ","Отсутствует: "},
        {"Checksum failed: ","Не совпадает контрольная сумма: "},
        {"No matching release ZIP in ","В релизе нет подходящего ZIP-архива: "},
        {"Unexpected release layout: ","Неизвестный формат релиза: "},
        {"Pack update failed: ","Не удалось обновить сборку: "},
        {"Frame Generation setup exited with code ","Установка генерации кадров завершилась с кодом "},
        {"Linked backup directory: ","Папка резервных копий является ссылкой: "},
        {"Linked directory: ","Папка является ссылкой: "},
        {"Linked file: ","Файл является ссылкой: "},
        {"Rollback incomplete. Check ","Восстановление не завершено. Проверьте "},
        {"Cannot manage a linked file or folder: ","Нельзя использовать ссылку на файл или папку: "},
        {"Inspect ","Проверьте "}
    };
    static readonly Dictionary<string,string> Translations=new Dictionary<string,string>{
        {"Browse","Обзор"},
        {"GAME FOLDER","ПАПКА ИГРЫ"},
        {"Mod selection","Выбор модов"},
        {"New packs activate immediately. Plugins and settings switch together.","Новая сборка сразу станет активной. Плагины и настройки меняются вместе."},
        {"Quick guide","Руководство"},
        {"Mod","Мод"},
        {"Installed","Установлено"},
        {"Latest","Доступно"},
        {"Status","Статус"},
        {"Update","Обновить"},
        {"Install","Установить"},
        {"Update all","Обновить все"},
        {"Updates available: {0}","Доступно обновлений: {0}"},
        {"Update available","Есть обновление"},
        {"Not installed","Не установлен"},
        {"Enable first","Сначала включите"},
        {"Local only","Локальный мод"},
        {"Unknown version","Версия неизвестна"},
        {"Newer local build","Локальная версия новее"},
        {"Up to date","Актуальная версия"},
        {"Enable a compatible version of {0} first.","Сначала включите совместимую версию {0}."},
        {"Use Check updates to compare installed and available versions.","Нажмите «Проверить обновления» для сравнения версий."},
        {"Using bundled catalog. Check your connection.","Используется встроенный каталог. Проверьте подключение."},
        {"Some GitHub checks failed. Using catalog versions.","GitHub доступен частично. Используются версии из каталога."},
        {"Full screen","На весь экран"},
        {"Exit full screen","Выйти из режима"},
        {"ACTIVE MODPACK","АКТИВНАЯ СБОРКА"},
        {"NEW MODPACK NAME","НАЗВАНИЕ НОВОЙ СБОРКИ"},
        {"My original setup","Исходная сборка"},
        {"Select game folder","Укажите папку игры"},
        {"Switch modpack","Переключить сборку"},
        {"Manage modpacks","Управление сборками"},
        {"Custom order","Свой порядок"},
        {"Name: A to Z","По имени: А–Я"},
        {"Name: Z to A","По имени: Я–А"},
        {"Move up","Выше"},
        {"Move down","Ниже"},
        {"Deleted","Удалённые"},
        {"New pack","Новая сборка"},
        {"Rename","Переименовать"},
        {"Duplicate","Копировать"},
        {"Delete","Удалить"},
        {"Restore","Восстановить"},
        {"Back","Назад"},
        {"Close","Закрыть"},
        {"Cancel","Отмена"},
        {"Active","Активна"},
        {"Enabled mods: {0}","Включено модов: {0}"},
        {"No deleted modpacks","Нет удалённых сборок"},
        {"Move {0} to Deleted? You can restore it later.","Переместить «{0}» в удалённые сборки? Её можно будет восстановить."},
        {"Updating modpacks...","Обновляем список сборок..."},
        {"Switch to another pack before deleting the active pack.","Чтобы удалить активную сборку, сначала переключитесь на другую."},
        {"New and duplicated packs stay inactive until you switch.","Новые сборки и копии остаются неактивными, пока вы их не выберете."},
        {"Restoring a pack keeps the current pack active.","При восстановлении активная сборка не изменится."},
        {"Start empty","Создать пустую"},
        {"Clone active","Копировать"},
        {"Creating a pack activates it. Plugins, patchers and settings switch together. The loader and native game files stay shared.",
         "Новая сборка сразу станет активной. Плагины, патчеры и настройки у каждой сборки свои. Загрузчик и файлы игры общие."},
        {"Add mods","Добавить моды"},
        {"Active pack: {0}","Активная сборка: {0}"},
        {"Drop DLL or ZIP files here, or click Add mods.","Перетащите DLL или ZIP сюда либо нажмите «Добавить моды»."},
        {"Only import trusted plugins. Switches apply immediately to this pack. Close the game before switching. Install BepInEx from the main window if needed.","Добавляйте только проверенные плагины. Переключатели сразу меняют активную сборку. Сначала закройте игру. При необходимости установите BepInEx в главном окне."},
        {"Imported: {0}. Turn on a mod to enable it for this pack.","Импортировано: {0}. Включите нужные моды для этой сборки."},
        {"Enabled: {0}","Включён: {0}"},
        {"Disabled: {0}","Отключён: {0}"},
        {"Already installed: {0}","Уже установлен: {0}"},
        {"Disable the imported copy of {0} before installing the built-in version.","Перед установкой встроенной версии отключите импортированную копию {0}."},
        {"Mod archive is too large.","Архив слишком большой."},
        {"Invalid ZIP path.","Недопустимый путь в ZIP-архиве."},
        {"Choose a plugin-only archive.","Выберите архив только с плагинами."},
        {"No plugin DLL found in the ZIP.","В архиве не найдены DLL плагина."},
        {"Select a DLL or ZIP file.","Выберите DLL или ZIP."},
        {"Already imported. Use a distinct file name for another version.","Мод уже добавлен. Для другой версии используйте другое имя файла."},
        {"Open active plugins","Открыть папку плагинов"},
        {"Only add mods you trust.","Добавляйте проверенные моды."},
        {"NO-GPD   /   Map and cockpit markers","NO-GPD   /   Метки на карте и в кабине"},
        {"CNO-Extensions   /   Cockpit displays  (test build)","CNO-Extensions   /   Экраны в кабине (тестовая версия)"},
        {"Frame Generation","Генерация кадров"},
        {"Skip graphics setup","Пропустить настройку графики"},
        {"FSR only","Только FSR"},
        {"DLSS + FSR (downloads NVIDIA files)","DLSS + FSR (загрузка файлов NVIDIA)"},
        {"CNO-Extensions   /   Test","CNO-Extensions   /   Тест"},
        {"Disable NO-GPD and CNO-Extensions first.","Сначала отключите NO-GPD и CNO-Extensions."},
        {"Graphics setup","Настройка графики"},
        {"Local mods switch immediately. Use Install selected for downloads.","Локальные моды переключаются сразу. Для загрузок нажмите «Установить выбранное»."},
        {"Check updates","Проверить версии"},
        {"Install selected","Установить выбранное"},
        {"Play via Steam","Играть через Steam"},
        {"Enter a new modpack name.","Введите название новой сборки."},
        {"Keep the current pack and activate {0}?","Сохранить текущую сборку и активировать «{0}»?"},
        {"Saving {0} and switching packs...","Сохраняем «{0}» и переключаем сборку..."},
        {"BepInEx plugin (*.dll)|*.dll","Плагин BepInEx (*.dll)|*.dll"},
        {"Add trusted DLL to {0}","Добавить проверенную DLL в «{0}»"},
        {"{0} added to {1}.","Файл {0} добавлен в «{1}»."},
        {"Update {0} with BepInEx 5 if missing and selected mods? Previous matching DLLs will be backed up and replaced.",
         "Установить выбранные моды в «{0}» и при необходимости добавить BepInEx 5? Перед заменой DLL будут созданы резервные копии."},
        {"This changes your original setup. Cancel and choose Clone active to keep it intact.",
         "Исходная сборка изменится. Чтобы сохранить её, нажмите «Отмена», затем «Копировать»."},
        {"Then run Talon-One-Fighter-Squadron's Setup.cmd for {0}? Graphics setup manages its own files separately.",
         "Затем запустить Setup.cmd от Talon-One-Fighter-Squadron для {0}? Установщик графики управляет своими файлами отдельно."},
        {"Checking files and installing...","Проверяем файлы и устанавливаем моды..."},
        {"Core mods installed. Running Frame Generation setup...","Моды установлены. Запускаем установку генерации кадров..."},
        {"Installed. Choose DirectX 12 for DLSS or Vulkan for FSR in Steam launch options.","Готово. В параметрах запуска Steam выберите DirectX 12 для DLSS или Vulkan для FSR."},
        {"Core mods installed. Graphics setup failed: ","Моды установлены. Ошибка настройки графики: "},
        {"Checking GitHub releases...","Проверяем релизы на GitHub..."},
        {"Downloading and verifying packages...","Загружаем и проверяем файлы..."},
        {"Pack","Сборка"},{"Custom selection","Свой набор"},
        {"Add local plugins or install selected mods. Install also sets up BepInEx if missing.",
         "Добавьте свои плагины или установите выбранные моды. При необходимости установится BepInEx."},
        {"Using bundled personal mods. No public pack release found.","Публичный релиз сборки не найден. Используются встроенные версии авторских модов."},
        {"Packages verified. Select Install to apply.","Файлы проверены. Нажмите «Установить выбранное»."},
        {"Frame Generation {0} ready for setup.","Генерация кадров {0} готова к установке."},
        {"Download unavailable","Загрузка недоступна"},
        {"NO-ModInstaller is already open.","NO-ModInstaller уже запущен."},
        {"Selected files are up to date.","Выбранные файлы уже обновлены."},
        {"Updated {0} files.","Обновлено файлов: {0}."},
        {" Originals saved in NO-ModInstaller-backups."," Оригиналы сохранены в NO-ModInstaller-backups."},
        {" Ready to launch."," Можно запускать игру."},
        {"Missing GitHub SHA-256","GitHub не предоставил контрольную сумму SHA-256."},
        {"GitHub update limit reached. Try later. You can still switch local packs.","Лимит запросов GitHub исчерпан. Повторите позже. Локальные сборки можно переключать."},
        {"Missing Frame Generation Setup.cmd","Не найден Setup.cmd для генерации кадров."},
        {"Unexpected graphics ZIP path","Недопустимый путь в архиве графики."},
        {"Unsupported characters in game path for Setup.cmd","Путь к игре содержит символы, которые не поддерживает Setup.cmd."},
        {"Close Nuclear Option first.","Сначала закройте Nuclear Option."},
        {"Select the folder containing NuclearOption.exe and NuclearOption_Data.","Выберите папку с NuclearOption.exe и NuclearOption_Data."},
        {"Check existing BepInEx 5 installation.","Проверьте установку BepInEx 5."},
        {"Existing loader files found. Check {0} before installing.","Найдены файлы загрузчика. Перед установкой проверьте {0}."},
        {"Check downloads first.","Сначала проверьте загруженные файлы."},
        {"These builds require CNO-EVIL.","Для этих версий нужен CNO-EVIL."},
        {"Close Nuclear Option before changing modpacks.","Закройте Nuclear Option перед сменой сборки."},
        {"Browse to your game folder first.","Сначала выберите папку игры."},
        {"Select the game folder first.","Сначала выберите папку игры."},
        {"Use 1-48 letters, numbers, spaces, underscores or hyphens for the pack name.","Название: от 1 до 48 символов. Допустимы буквы, цифры, пробелы, дефисы и подчёркивания."},
        {"Select the Nuclear Option game folder.","Выберите папку игры Nuclear Option."},
        {"A modpack with that name already exists.","Сборка с таким названием уже существует."},
        {"Unknown modpack.","Сборка не найдена."},
        {"Unexpected profile layout for {0}. No switch made.","Неверная структура папки {0}. Сборка не изменена."},
        {"Select a plugin DLL.","Выберите DLL-файл плагина."}
    };
}

// Keep the message template so changing languages doesn't have to repeat any operation.
class MessageLabel : Label {
    Func<string> render=()=>String.Empty;
    public void Set(Func<string> message) { render=message; Translate(); }
    public void Set(string key) { Set(()=>Lang.Text(key)); }
    public void Error(string message) { Set(()=>Lang.Error(message)); }
    public void Translate() { Text=render(); }
}
