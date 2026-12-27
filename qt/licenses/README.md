# Qt distribution materials

## Publishing

After updating `launcher.pro` and the launcher version, tag the exact commit
and build with `-Package -Test -ReleaseTag v0.x.y`. Push that same tag. The
build checks the version, tag and working tree and writes the tagged plugin
URL to `NOTICES.txt`. Untagged test builds only reference the installed copy.
Use this in the release description, substituting the actual tag:

> Qt 6.11.3 (LGPLv3): [Qt sources](https://download.qt.io/archive/qt/6.11/6.11.3/submodules/)
> (qtbase, qtdeclarative, qtsvg) and [modified Windows plugin and build instructions](https://github.com/dunlun/NO-ModInstaller/tree/v0.x.y/qt/platform-plugin).
> The installed `licenses` directory contains the plugin source and license texts.

Keep the tag and corresponding sources available without charge while hosting
the binaries. Verify source links at publication and periodically afterwards;
retain copies of the matching upstream archives and mirror them with the
release if upstream access changes. Preserve existing source assets for past releases.

`runtime-dlls.txt` lists the reviewed Qt 6.11.3 and MinGW DLL paths. Review
any differences against the [Qt module licenses](https://doc.qt.io/qt-6.11/licensing.html)
and actual source headers before changing it. For Qt upgrades, check QML
licenses, SDK configuration, source URLs and the attribution page selection.
`python qt/licenses/refresh-notices.py 6.11` regenerates the offline notices
from Qt's published copyright and license blocks. Review against the exact
shipped version because the online documentation tracks the minor series.

## v0.9.4 correction

Run `python qt/licenses/prepare-094.py` from the repository root. Attach
`dist/DNL-0.9.4-licenses.zip` to the **existing** v0.9.4 release and prominently
link it for existing users. The original installer omitted its referenced
license directory. The supplement supplies those texts; for ongoing downloads
also distribute a corrected installer built from v0.9.4 with the missing
files included. Coordinate checksum updates with `qt/versions.json` and any
clients pinned to the original binary. Do not silently replace the asset.

Suggested release note:

> **License correction:** The original DNL 0.9.4 installer omitted the license
> directory. [Download the missing license texts and notices](https://github.com/dunlun/NO-ModInstaller/releases/download/v0.9.4/DNL-0.9.4-licenses.zip)
> and extract into the DNL installation folder. [Qt 6.8.2 source](https://download.qt.io/archive/qt/6.8/6.8.2/single/).
