#!/usr/bin/env python3
# CLATR - CL Audio Tools for Unity
# Copyright (c) 2018-2026 Christopher Lane
# Licensed under the MIT License. See LICENSE at the repository root.

"""Build a .unitypackage from the UPM package, for people who import manually.

    python3 Tools/build_unitypackage.py              # -> Build/CLATR_AudioTools_v2.0.0.unitypackage
    python3 Tools/build_unitypackage.py --list       # show what would go in

A .unitypackage is a gzipped tar with one directory per asset, named by that
asset's GUID:

    <guid>/asset        the file itself (absent for folders)
    <guid>/asset.meta   the .meta file, which is where the GUID comes from
    <guid>/pathname     where the asset lands on import, e.g. Assets/CLATR/...

This builds the archive directly rather than driving Unity's exporter. Copying the
package into Assets/ to export it would put two assets with identical GUIDs in one
project, and Unity resolves that by reassigning one set — which would silently break
scene references for anyone upgrading. Reading the committed .meta files keeps every
GUID exactly as published.
"""

import argparse
import io
import json
import os
import pathlib
import re
import subprocess
import sys
import gzip
import tarfile

PACKAGE_DIR = pathlib.Path("Packages/com.christopherlane.clatr")
OUTPUT_DIR = pathlib.Path("Build")

# Where the contents land inside a consuming project when imported.
IMPORT_ROOT = "Assets/CLATR"

GUID_RE = re.compile(r"^guid:\s*([0-9a-fA-F]{32})\s*$", re.M)


class BuildError(Exception):
    """A problem that should stop the build cleanly."""


def repo_root():
    try:
        out = subprocess.run(
            ["git", "rev-parse", "--show-toplevel"],
            capture_output=True, text=True, check=True,
        )
    except (subprocess.CalledProcessError, FileNotFoundError):
        raise BuildError("Not inside a git repository.")
    return pathlib.Path(out.stdout.strip())


def package_version():
    try:
        return json.loads((PACKAGE_DIR / "package.json").read_text(encoding="utf-8"))["version"]
    except FileNotFoundError:
        raise BuildError(f"{PACKAGE_DIR / 'package.json'} not found.")
    except (json.JSONDecodeError, KeyError) as exc:
        raise BuildError(f"Could not read a version from package.json ({exc}).")


def read_guid(meta_path):
    """Pull the GUID out of a .meta file."""
    match = GUID_RE.search(meta_path.read_text(encoding="utf-8", errors="replace"))
    if not match:
        raise BuildError(f"{meta_path}: no guid field found.")
    return match.group(1).lower()


def collect():
    """Gather every asset to ship, as (guid, import_path, meta_path, file_path).

    file_path is None for folders. Anything without a .meta is a hard error: the
    GUID lives in the .meta, and inventing one would break references on the next
    release.
    """
    entries = []
    seen_guids = {}
    missing = []

    paths = sorted(
        p for p in PACKAGE_DIR.rglob("*")
        if p.suffix != ".meta" and not p.name.startswith(".")
    )

    for path in paths:
        meta = path.with_name(path.name + ".meta")
        if not meta.is_file():
            missing.append(path)
            continue

        rel = path.relative_to(PACKAGE_DIR).as_posix()
        guid = read_guid(meta)

        if guid in seen_guids:
            raise BuildError(
                f"Duplicate GUID {guid}:\n"
                f"    {seen_guids[guid]}\n    {rel}\n"
                f"  Two assets cannot share a GUID. Delete one .meta and let Unity "
                f"regenerate it."
            )
        seen_guids[guid] = rel

        entries.append((
            guid,
            f"{IMPORT_ROOT}/{rel}",
            meta,
            None if path.is_dir() else path,
        ))

    if missing:
        raise BuildError(
            "These files have no .meta, so their GUIDs are unknown:\n"
            + "\n".join(f"    {p}" for p in missing)
            + "\n  Open the project in Unity to generate them, then commit them "
              "alongside the assets."
        )

    return entries


def add_bytes(tar, name, payload, mtime):
    info = tarfile.TarInfo(name)
    info.size = len(payload)
    info.mtime = mtime
    info.mode = 0o644
    tar.addfile(info, io.BytesIO(payload))


# One fixed timestamp (2000-01-01 UTC) for every entry and the gzip header, so the same
# files always give a byte-identical archive. The archives are committed, so a rebuild
# with no changes must not show up as a change. SOURCE_DATE_EPOCH overrides it.
FIXED_MTIME = 946684800


def build(entries, output_path):
    mtime = int(os.environ.get("SOURCE_DATE_EPOCH", FIXED_MTIME))
    output_path.parent.mkdir(parents=True, exist_ok=True)

    # gzip.GzipFile directly, not tarfile's "w:gz", which stamps the gzip header with
    # the current time and the output file's name.
    with open(output_path, "wb") as raw, \
            gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=mtime) as gz, \
            tarfile.open(fileobj=gz, mode="w", format=tarfile.GNU_FORMAT) as tar:
        for guid, import_path, meta_path, file_path in entries:
            add_bytes(tar, f"{guid}/pathname", import_path.encode("utf-8"), mtime)
            add_bytes(tar, f"{guid}/asset.meta", meta_path.read_bytes(), mtime)
            # Folders carry a .meta and a pathname but no asset payload.
            if file_path is not None:
                add_bytes(tar, f"{guid}/asset", file_path.read_bytes(), mtime)

    return output_path


def verify(output_path, expected):
    """Re-open the archive and confirm it round-trips to what we intended."""
    found = {}
    with tarfile.open(output_path, "r:gz") as tar:
        for member in tar.getmembers():
            guid, _, kind = member.name.partition("/")
            found.setdefault(guid, set()).add(kind)
            if kind == "pathname":
                path = tar.extractfile(member).read().decode("utf-8")
                if not path.startswith("Assets/"):
                    raise BuildError(
                        f"{guid}: pathname '{path}' is outside Assets/. Unity would "
                        f"refuse to import it."
                    )

    if len(found) != len(expected):
        raise BuildError(
            f"Archive has {len(found)} assets but {len(expected)} were collected."
        )

    for guid, kinds in found.items():
        if "pathname" not in kinds or "asset.meta" not in kinds:
            raise BuildError(f"{guid}: incomplete entry {sorted(kinds)}.")

    return len(found)


def main():
    parser = argparse.ArgumentParser(
        description="Build a .unitypackage from the CLATR UPM package."
    )
    parser.add_argument("--list", action="store_true",
                        help="list the assets that would be included, then stop")
    parser.add_argument("--output", default=None,
                        help="output path (defaults to Build/CLATR_AudioTools_v<version>.unitypackage)")
    args = parser.parse_args()

    os.chdir(repo_root())

    version = package_version()
    entries = collect()

    if args.list:
        for _, import_path, _, file_path in entries:
            print(f"  {'dir ' if file_path is None else 'file'}  {import_path}")
        print(f"\n{len(entries)} assets, importing to {IMPORT_ROOT}/")
        return

    output_path = pathlib.Path(
        args.output or OUTPUT_DIR / f"CLATR_AudioTools_v{version}.unitypackage"
    )

    build(entries, output_path)
    count = verify(output_path, entries)

    size_mb = output_path.stat().st_size / (1024 * 1024)
    print(f"Built {output_path}")
    print(f"  version   {version}")
    print(f"  assets    {count}")
    print(f"  imports   {IMPORT_ROOT}/")
    print(f"  size      {size_mb:.2f} MB")


if __name__ == "__main__":
    try:
        main()
    except BuildError as exc:
        print(f"error: {exc}", file=sys.stderr)
        sys.exit(1)
