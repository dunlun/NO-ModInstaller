"""Create a license supplement for the original Qt 6.8.2 installer."""
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

here = Path(__file__).resolve().parent
licenses = here.parent / "platform-plugin" / "LICENSES"
output = here.parents[1] / "dist" / "DML-0.9.4-licenses.zip"
output.parent.mkdir(exist_ok=True)
with ZipFile(output, "w", ZIP_DEFLATED) as archive:
    archive.write(licenses / "GPL-3.0-only.txt", "licenses/COPYING3")
    archive.write(licenses / "LGPL-3.0-only.txt", "licenses/COPYING3.LIB")
    archive.write(here / "COPYING.RUNTIME", "licenses/COPYING.RUNTIME")
    archive.write(here / "Qt-6.8-third-party.txt", "licenses/Qt-6.8-third-party.txt")
    archive.writestr("licenses/README.txt", """DML v0.9.4 license supplement
For the original v0.9.4 installer, SHA-256:
73684e7fb33117ad3baf18fe5535238eec7d1b56d841e18dea3586d159b9b6aa

Extract this archive into the DML installation directory beside NOTICES.txt.
Qt 6.8.2 (The Qt Company Ltd. and contributors) is distributed under LGPLv3.
You may modify and replace the Qt libraries with compatible builds and
reverse engineer the application for debugging those changes.
Source: https://download.qt.io/archive/qt/6.8/6.8.2/single/
GPLv3: COPYING3. LGPLv3: COPYING3.LIB. GCC runtime exception: COPYING.RUNTIME.
Qt third-party notices: Qt-6.8-third-party.txt.
""")
print(output)
