**[Download DNL 0.9.2 Beta for Windows x64](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.2/DNL-Setup.exe)** · [Guide](https://github.com/dunlun/NO-ModInstaller#diagnose-a-modpack)

- **Diagnostics** checks the active pack for possible duplicate DLLs, missing catalog dependencies and an incomplete BepInEx 5 installation.
- **Find mod** opens the browser with the missing dependency selected for search. Review duplicate paths before making changes: shared libraries can have matching names.
- **Log errors** and **Log warnings** read the last 1 MiB of the local BepInEx log, showing up to 100 matches per tab. The log may be from an earlier session. DNL does not upload it or automatically change your plugins.

![Example scan of a test pack](https://raw.githubusercontent.com/dunlun/NO-ModInstaller/v0.9.2/qt/diagnostics.png)

In DNL Beta, press **Update launcher**. Earlier 2.x users should close DNL and run the installer once. The Windows build is unsigned.

**Русский:** раздел **Диагностика** проверяет загрузчик, возможные дубликаты DLL и зависимости активной сборки. Кнопка **Найти мод** открывает каталог. Ошибки и предупреждения из журнала BepInEx отображаются отдельно. Журнал остаётся на компьютере.
