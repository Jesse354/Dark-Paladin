#!/usr/bin/env python3
"""Measure a Windows build folder against the Dark Paladin jam limits.

Usage: python3 tools/measure_build.py <build-folder> [--zip path]

Reports unpacked size and compressed ZIP size. Limits use decimal MB
(1 MB = 1,000,000 bytes): 512 MB ZIP, 2048 MB unpacked. Warns at 90%.
Also prints the proposed per-category ZIP budget from breakdown.md and an
estimated category split of the unpacked files.
"""
import os
import sys
import zipfile
import tempfile

MB = 1_000_000
ZIP_LIMIT = 512 * MB
UNPACKED_LIMIT = 2048 * MB
WARN = 0.90

BUDGET = [
    ("Engine and code", 120),
    ("Models and textures", 220),
    ("Lighting", 40),
    ("Animations", 30),
    ("Audio", 60),
    ("Reserve", 30),
]


def status(size, limit):
    if limit <= 0 or size > limit:
        return "OVER LIMIT"
    if size >= limit * WARN:
        return "WARNING"
    return "OK"


def categorize(rel):
    p = rel.replace("\\", "/").lower()
    ext = os.path.splitext(p)[1]
    if ext in (".exe", ".dll", ".pdb", ".mdb") or "monobleedingedge/" in p:
        return "Engine and code"
    if ext in (".wav", ".ogg", ".mp3", ".bank", ".fsb"):
        return "Audio"
    if ext == ".lighting" or "lighting" in p or "lightmap" in p:
        return "Lighting"
    if ext == ".anim" or "animation" in p:
        return "Animations"
    if ext in (".assets", ".ress", ".resource", ".bundle") or "_data/" in p:
        return "Models, textures and packed data"
    return "Other"


def dir_size(folder):
    total = 0
    cats = {}
    for root, _dirs, files in os.walk(folder):
        for name in files:
            path = os.path.join(root, name)
            try:
                size = os.path.getsize(path)
            except OSError:
                continue
            total += size
            rel = os.path.relpath(path, folder)
            cat = categorize(rel)
            cats[cat] = cats.get(cat, 0) + size
    return total, cats


def zip_folder(folder, zip_path):
    parent = os.path.basename(os.path.normpath(folder))
    with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
        for root, _dirs, files in os.walk(folder):
            for name in files:
                path = os.path.join(root, name)
                arc = os.path.join(parent, os.path.relpath(path, folder))
                zf.write(path, arc)


def main(argv):
    if len(argv) < 2 or argv[1] in ("-h", "--help"):
        print(__doc__)
        return 2
    folder = argv[1]
    if not os.path.isdir(folder):
        print("Not a folder:", folder)
        return 2
    zip_path = None
    if "--zip" in argv:
        i = argv.index("--zip")
        if i + 1 >= len(argv):
            print("--zip needs a path")
            return 2
        zip_path = argv[i + 1]

    tmp = None
    if zip_path is None:
        tmp = tempfile.NamedTemporaryFile(suffix=".zip", delete=False)
        tmp.close()
        zip_path = tmp.name
    zip_folder(folder, zip_path)

    unpacked, cats = dir_size(folder)
    zsize = os.path.getsize(zip_path)

    print("Build folder:", os.path.abspath(folder))
    print("Unpacked: %.2f MB (%.1f%% of 2048 MB) %s" % (unpacked / MB, unpacked * 100.0 / UNPACKED_LIMIT, status(unpacked, UNPACKED_LIMIT)))
    print("ZIP:      %.2f MB (%.1f%% of 512 MB) %s" % (zsize / MB, zsize * 100.0 / ZIP_LIMIT, status(zsize, ZIP_LIMIT)))
    print("Proposed ZIP budget (breakdown.md):")
    total = 0
    for name, mb in BUDGET:
        total += mb
        print("  %-22s %4d MB" % (name, mb))
    print("  %-22s %4d MB" % ("Total", total))
    print("Estimated unpacked categories (Unity packs content, so this is approximate):")
    for name in sorted(cats):
        print("  %-36s %8.2f MB" % (name, cats[name] / MB))

    if tmp is not None:
        os.unlink(zip_path)
    worst = status(zsize, ZIP_LIMIT) == "OVER LIMIT" or status(unpacked, UNPACKED_LIMIT) == "OVER LIMIT"
    return 1 if worst else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
