"""Refresh local release outputs. Never downloads, installs or publishes anything."""

from pathlib import Path
import argparse
import copy
import hashlib
import re
import shutil
import zipfile
import zlib

ROOT = Path(__file__).resolve().parents[1]
SKILLS = ROOT / "skills"
FULL = "contour-to-3d"
LITE = FULL + "-lite"
VERSION = (ROOT / "VERSION").read_text("ascii").strip()
if not re.fullmatch(r"\d+\.\d+\.\d+", VERSION):
    raise ValueError("Expected x.y.z")


def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()


def write(f, s, bom=False):
    f.write_text(s, encoding="utf-8-sig" if bom else "utf-8", newline="\n")


def sync():
    for key in [FULL, LITE]:
        write(SKILLS / key / "VERSION", VERSION + "\n")
    write(
        SKILLS / LITE / "src/version.h",
        '// Generated from VERSION by tools/sync_release.py.\n#define CT3_VERSION "'
        + VERSION
        + '"\n#define CT3_VERSION_RC '
        + VERSION.replace(".", ",")
        + ",0\n",
    )


def grid():
    binary = SKILLS / LITE / "terrain.exe"
    shutil.copyfile(binary, SKILLS / FULL / "terrain-grid.exe")
    target = ROOT / "tools/map-check/Package.cs"
    result, n = re.subn(
        r'Hash\(grid\)=="[A-F0-9]{64}"',
        'Hash(grid)=="' + sha(binary).upper() + '"',
        target.read_text("utf8"),
    )
    if n != 1:
        raise ValueError("Missing renderer digest")
    write(target, result)


def emit(out, info, packed):
    """Copy bounded, already-deflated members; no re-encoding of models/runtime.

    Only called for the two pinned archives or freshly compressed local data.
    This fast path needs the stdlib ZipFile writer in CPython 3.11.
    """
    if info.flag_bits & 9 or len(packed) != info.compress_size:
        raise ValueError("Unexpected ZIP layout")
    info.header_offset = out.fp.tell()
    out.fp.write(info.FileHeader(False))
    out.fp.write(packed)
    out.start_dir = out.fp.tell()
    out.filelist.append(info)
    out.NameToInfo[info.filename] = info
    out._didModify = True


def reuse(z, out, k):
    info = copy.copy(z.getinfo(k))
    # Local headers can have their own file-name and extra field lengths.
    z.fp.seek(info.header_offset)
    header = z.fp.read(30)
    if header[:4] != b"PK\x03\x04":
        raise ValueError("Bad ZIP member")
    z.fp.seek(int.from_bytes(header[26:28], "little") + int.from_bytes(header[28:30], "little"), 1)
    emit(out, info, z.fp.read(info.compress_size))


def changed(out, member, data):
    if len(data) >= 2000:
        try:
            from zopfli.zlib import compress
        except ImportError:
            pass
        else:
            packed = compress(data, numiterations=8)[2:-4]
            if zlib.decompress(packed, -15) != data:
                raise ValueError("Deflate mismatch")
            member.file_size = len(data)
            member.compress_size = len(packed)
            member.CRC = zlib.crc32(data)
            member.compress_type = zipfile.ZIP_DEFLATED
            return emit(out, member, packed)
    out.writestr(member, data, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)


def parcel(directory, output, edition):
    # Keep the unmodified 2.0 embedded runtimes; only update the skill files.
    name = edition + "-Win64.zip"
    old = directory / name
    pinned = {
        LITE: "784c464b2fb9505a48dbd2fea55797fb01fea15a6369f5337c6a773a95f37ec8",
        FULL: "0c05e21200c0a93b0ec0e25cf93d73a8992c31a629304164638dd1435b8f5525",
    }
    if sha(old) != pinned[edition] or output.resolve() == directory.resolve():
        raise ValueError("Need unmodified 2.0 archives in a separate directory")
    output.mkdir(exist_ok=True, parents=True)
    dst = output / name
    fields = {
        "Program": "terrain.exe",
        "Controller": "map-check.exe",
        "Viewer": "assets/viewer.html",
        "Labels": "assets/labels.js",
        "Tools": "scene-tools.html",
        "Guide": "SKILL.md",
        "Handbook": "workflow.md",
        "Modes": "multi-map.md",
    }
    if edition == FULL:
        fields["Grid"] = "terrain-grid.exe"
    # A fixed member order and time make local repacking reproducible.
    shared = [
        "map-check.exe",
        "assets/viewer.html",
        "assets/labels.js",
        "SKILL.md",
        "workflow.md",
        "multi-map.md",
        "map-admission.md",
        "scene-tools.html",
    ]
    replace = shared + (
        ["terrain.exe"]
        if edition == LITE
        else [
            "terrain-grid.exe",
            "scripts/terrain.py",
            "scripts/portable_app.py",
            "scripts/terrain_window.py",
            "README.md",
        ]
    )
    changes = {edition + "/" + k: (SKILLS / edition / k).read_bytes() for k in replace + ["VERSION"]}
    with zipfile.ZipFile(old) as z, zipfile.ZipFile(dst, "w") as out:
        if not all(edition + "/" + x in z.namelist() for x in replace):
            raise ValueError("incomplete package")
        if (SKILLS / edition / "VERSION").read_text("ascii").strip() != VERSION:
            raise ValueError("Run --sync before packaging")
        for k in z.namelist() + [edition + "/VERSION"]:
            # Prevent stale assets in the runtime base from masking local source edits.
            local = SKILLS / k
            if k not in changes and local.is_file() and z.read(k) != local.read_bytes():
                raise ValueError("Review and add to the release overlay: " + k)
            member = zipfile.ZipInfo(k, (2026, 12, 18, 0, 0, 0))
            if k in changes and (k not in z.namelist() or z.read(k) != changes[k]):
                changed(out, member, changes[k])
            else:
                reuse(z, out, k)
    with zipfile.ZipFile(dst) as z:
        if z.testzip():
            raise ValueError("corrupt output")
        with zipfile.ZipFile(old) as source:
            for entry in source.infolist():
                check = z.getinfo(entry.filename)
                if entry.filename not in changes and (entry.CRC, entry.file_size) != (
                    check.CRC,
                    check.file_size,
                ):
                    raise ValueError("Unexpected member change")
            for name, data in changes.items():
                if z.read(name) != data:
                    raise ValueError("Mismatch " + name)
        result = {
            key: hashlib.sha256(z.read(edition + "/" + k)).hexdigest() for key, k in fields.items()
        }
        if len(z.namelist()) != len(set(z.namelist())):
            raise ValueError("duplicate archive member")
    result["Archive"] = sha(dst)
    print(
        edition,
        dst.stat().st_size,
        round(dst.stat().st_size / 1048576, 3),
        result["Archive"],
        flush=True,
    )
    return result


def release(directory, output):
    if sha(SKILLS / LITE / "terrain.exe") != sha(SKILLS / FULL / "terrain-grid.exe"):
        raise ValueError("Run --grid first")
    if sha(SKILLS / LITE / "map-check.exe") != sha(SKILLS / FULL / "map-check.exe"):
        raise ValueError("Controller mismatch")
    path = ROOT / "install.ps1"
    txt = path.read_text("utf-8-sig")
    txt = re.sub(r"\$version = 'v[^']+'", "$version = 'v" + VERSION + "'", txt)
    manifest = {}
    for k in [LITE, FULL]:
        fields = parcel(directory, output, k)
        start = txt.index("Name='" + k + "'")
        end = txt.index("}", start)
        block = txt[start:end]
        for field, digest in fields.items():
            block, n = re.subn(field + r"='[0-9a-f]{64}'", field + "='" + digest + "'", block)
            if n != 1:
                raise ValueError("Missing pin " + field)
        txt = txt[:start] + block + txt[end:]
        manifest[k + "-Win64.zip"] = fields["Archive"]
    write(path, txt, path.read_bytes().startswith(b"\xef\xbb\xbf"))
    shutil.copyfile(path, output / "install.ps1")
    write(output / "SHA256SUMS.txt", "".join(v + "  " + k + "\n" for k, v in manifest.items()))


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    group = ap.add_mutually_exclusive_group(required=True)
    group.add_argument("--sync", action="store_true")
    group.add_argument("--grid", action="store_true")
    group.add_argument("--package", nargs=2, type=Path, metavar=("BASE_2_0", "OUTPUT"))
    args = ap.parse_args()
    if args.sync:
        sync()
    if args.grid:
        grid()
    if args.package:
        release(*args.package)
