"""Refresh DML's Qt Linguist sources, including descriptions embedded from catalog.json."""
import argparse
import json
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parent
folder = root / "translations"
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("locale", nargs="?", help="create or update one locale, e.g. de or pt_BR")
parser.add_argument("--lupdate", default="lupdate", help="path to Qt 6 lupdate")
args = parser.parse_args()
folder.mkdir(exist_ok=True)
targets = [folder / f"dml_{args.locale}.ts"] if args.locale else sorted(folder.glob("dml_*.ts"))
mods = json.loads((root.parent / "catalog.json").read_text(encoding="utf-8-sig"))
with tempfile.TemporaryDirectory() as work:
    # lupdate needs literal strings; the running app uses qsTranslate on the JSON values.
    catalog = Path(work) / "catalog.cpp"
    catalog.write_text("".join(
        f'QT_TRANSLATE_NOOP("Catalog", {json.dumps(mod["description"], ensure_ascii=False)})\n'
        for mod in mods if mod.get("description")
    ), encoding="utf-8")
    for target in targets:
        subprocess.run([args.lupdate, *sorted(root.glob("*.qml")), catalog,
                        "-locations", "none", "-source-language", "en",
                        "-target-language", target.stem[4:], "-ts", target], check=True)
