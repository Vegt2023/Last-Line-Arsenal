"""Packs a release zip: dist/Arsenal-<version>.zip, laid out like the game folder (unzip it into the game's folder).

    BepInEx/patchers/Arsenal.Patcher.dll
    BepInEx/plugins/Arsenal/Arsenal.dll
    BepInEx/plugins/Arsenal/icons/...   (from assets/icons)
    BepInEx/plugins/Arsenal/sounds/...  (from assets/sounds)
    BepInEx/plugins/Arsenal/README.md, LICENSE.md

Build both projects in Release first (see README). Usage: python tools/pack.py
"""
import re
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def version() -> str:
    text = (ROOT / "src" / "Arsenal" / "Plugin.cs").read_text(encoding="utf-8")
    match = re.search(r'Version\s*=\s*"([^"]+)"', text)
    if not match:
        sys.exit("Can't find the version in src/Arsenal/Plugin.cs")
    return match.group(1)


def main() -> None:
    plugin = ROOT / "src" / "Arsenal" / "bin" / "Release" / "Arsenal.dll"
    patcher = ROOT / "src" / "Arsenal.Patcher" / "bin" / "Release" / "Arsenal.Patcher.dll"
    for dll in (plugin, patcher):
        if not dll.is_file():
            sys.exit(f"Missing {dll.relative_to(ROOT)}: build it in Release first.")

    out = ROOT / "dist" / f"Arsenal-{version()}.zip"
    out.parent.mkdir(exist_ok=True)
    count = 0
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as zf:
        zf.write(patcher, "BepInEx/patchers/Arsenal.Patcher.dll")
        zf.write(plugin, "BepInEx/plugins/Arsenal/Arsenal.dll")
        zf.write(ROOT / "README.md", "BepInEx/plugins/Arsenal/README.md")
        zf.write(ROOT / "LICENSE.md", "BepInEx/plugins/Arsenal/LICENSE.md")
        count += 4
        for folder in ("icons", "sounds"):
            for path in sorted((ROOT / "assets" / folder).rglob("*")):
                if path.is_file():
                    zf.write(path, f"BepInEx/plugins/Arsenal/{folder}/{path.relative_to(ROOT / 'assets' / folder).as_posix()}")
                    count += 1
    print(f"{out.relative_to(ROOT)}: {count} files, {out.stat().st_size / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
