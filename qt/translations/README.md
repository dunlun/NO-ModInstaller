# Translating DML

English is built in. Each additional language is one Qt Linguist `.ts` file covering both the interface and the embedded mod catalog. Backend errors, logs, plugin names and user data are displayed as received.

## Create or update a translation

Run these commands from the repository root with Python 3 and Qt 6.11's `bin` directory on `PATH`. The Windows build SDK includes the Qt tools. Python is only needed to refresh source catalogs.

```powershell
python qt/update-translations.py de
linguist qt/translations/dml_de.ts
```

Replace `de` with a Qt locale such as `fr`, `pt_BR` or `zh_Hant_TW`. Use underscores and the indicated case. To refresh all existing languages after editing QML or `catalog.json`, omit the locale. Use `--lupdate <path>` if `lupdate` is outside `PATH`.

- Check the disambiguation comment for repeated labels. For example, “Installed” can be a filter for several mods or a status on one version.
- Keep `%1`, `%2`, line breaks and file patterns such as `*.json`. Move placeholders as needed for word order.
- Keep compact labels short. Check the guide, settings, catalog and modpacks at the minimum window size.
- Mark reviewed translations as finished. Unfinished entries use the English source.

## Try it locally

```powershell
lrelease -nounfinished -fail-on-invalid qt/translations/dml_de.ts -qm dml_de.qm
```

Copy the `.qm` into `translations` alongside `DML.exe`, then restart the launcher. Switch languages in Settings and try a search using translated catalog text. The normal Windows build compiles and packages all `dml_*.ts` files automatically.

Submit the `.ts` file only. No registration list or application code change is needed.
