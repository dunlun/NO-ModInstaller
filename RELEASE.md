## NO-ModInstaller 1.4.2

**[Download NO-ModInstaller.exe](https://github.com/dunlun/NO-ModInstaller/releases/download/v1.4.2/NO-ModInstaller.exe)** (Windows x64, unsigned). Close Nuclear Option, replace the launcher, select your active modpack and click **Check updates**.

The online catalog and the launcher's fallback catalog now include:

- [NO-HOTAS 0.7.0](https://github.com/dunlun/NO-HOTAS/releases/tag/v0.7.0) (test build): **airbrakes stay retracted at idle by default**. Hold Backslash to deploy or bind a button in **Settings → HOTAS → Flight**. To restore automatic deployment, set `SeparateAirbrake = false` under `[Flight]` in `BepInEx/config/local.nuclearoption.hotas.cfg` and restart.
- [NO-GPD 0.9.0](https://github.com/dunlun/NO-GPD/releases/tag/v0.9.0): bind marker actions under **Settings → HOTAS → Mods** with NO-HOTAS 0.7.0. The launcher selects the CNO-EVIL build with or without Aryx. Multiplayer markers remain local.
- [CNO-Extensions 0.4.4](https://github.com/dunlun/CNO-Extensions/releases/tag/v0.4.4) (test build): live RWR warnings on EOTS, separate threat summaries and smoother HMD markings.

**Русский:** закройте игру, замените установщик, выберите активную сборку и проверьте обновления. В NO-HOTAS 0.7.0 воздушный тормоз на малом газу по умолчанию убран. Для выпуска удерживайте `\`. Чтобы вернуть автоматический выпуск, задайте `SeparateAirbrake = false` в разделе `[Flight]` файла `BepInEx/config/local.nuclearoption.hotas.cfg` и перезапустите игру.
