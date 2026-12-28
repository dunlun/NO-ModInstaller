"""Refresh offline third-party notices from Qt's module attribution pages."""
from concurrent.futures import ThreadPoolExecutor
from html import unescape
from pathlib import Path
import re
import subprocess
import sys


def fetch(url):
    return subprocess.check_output(
        ["curl", "-q", "-fsSL", "--retry", "3", "--max-time", "60", url]
    ).decode("utf-8")


def notice(url):
    page = fetch(url)
    title = re.search(r'<h1 class="title">(.*?)</h1>', page).group(1)
    blocks = re.findall(r"<pre\b[^>]*>(.*?)</pre>", page, re.S)
    if not blocks:
        raise ValueError(f"Check license manually: {url}")
    parts = [title, url, *blocks]
    return "\n\n".join(unescape(re.sub("<[^>]+>", "", part)).strip() for part in parts)


for version in sys.argv[1:]:
    base = f"https://doc.qt.io/qt-{version}/"
    index = fetch(base + "licenses-used-in-qt.html")
    modules = r"qt(?:core|gui|network|qml|quick|quickcontrols|svg)?"
    pages = sorted(set(re.findall(fr'href="({modules}-attribution-[^"]+\.html)"', index)))
    if len(pages) < 40:
        raise ValueError("Check Qt attribution index format")
    with ThreadPoolExecutor(5) as pool:
        entries = list(pool.map(notice, [base + page for page in pages]))
    header = (f"Qt {version} third-party license and copyright notices\n"
              "Includes optional components that may not be present in this build.")
    text = "\n\n".join([header, *entries])
    output = Path(__file__).with_name(f"Qt-{version}-third-party.txt")
    output.write_bytes(("\n".join(line.rstrip() for line in text.splitlines()) + "\n").encode())
    print(output, len(entries))
