#!/usr/bin/env python3
# CLATR - CL Audio Tools for Unity
# Copyright (c) 2018-2026 Christopher Lane
# Licensed under the MIT License. See LICENSE at the repository root.

"""Bump the CLATR version everywhere it appears, and optionally commit and tag.

package.json is the single source of truth for the version; every other file this
touches is a mirror of it. Run from anywhere in the repository:

    python3 Tools/release.py 2.1.0              # rewrite the files
    python3 Tools/release.py 2.1.0 --dry-run    # show what would change
    python3 Tools/release.py 2.1.0 --commit     # rewrite, commit, and tag
    python3 Tools/release.py 2.1.0 --unitypackage --dlls   # also build the downloads

Pushing is always left to you:

    git push origin main --follow-tags
"""

import argparse
import datetime as dt
import difflib
import json
import os
import pathlib
import re
import subprocess
import sys

PACKAGE_DIR = pathlib.Path("Packages/com.christopherlane.clatr")
PACKAGE_JSON = PACKAGE_DIR / "package.json"
VERSION_CS = PACKAGE_DIR / "Runtime/Utilities/CLATRVersion.cs"
CHANGELOG = PACKAGE_DIR / "CHANGELOG.md"
PACKAGE_README = PACKAGE_DIR / "README.md"
ROOT_README = pathlib.Path("README.md")

SEMVER = re.compile(r"^\d+\.\d+\.\d+$")


class ReleaseError(Exception):
    """A problem that should stop the release cleanly."""


def repo_root():
    """Return the repository root, so the script works from any directory."""
    try:
        out = subprocess.run(
            ["git", "rev-parse", "--show-toplevel"],
            capture_output=True, text=True, check=True,
        )
    except (subprocess.CalledProcessError, FileNotFoundError):
        raise ReleaseError("Not inside a git repository.")
    return pathlib.Path(out.stdout.strip())


def read(path):
    """Read a file, returning its text and whether it carried a UTF-8 BOM."""
    raw = path.read_bytes()
    has_bom = raw.startswith(b"\xef\xbb\xbf")
    return raw.decode("utf-8-sig" if has_bom else "utf-8"), has_bom


def write(path, text, has_bom):
    """Write text back, restoring the BOM if the file originally had one."""
    data = text.encode("utf-8")
    path.write_bytes(b"\xef\xbb\xbf" + data if has_bom else data)


def substitute(path, replacements, current, new, changes):
    """Apply (pattern, replacement) pairs to a file, recording the result.

    Each pattern must match at least once, otherwise the file has drifted from
    what this script knows how to rewrite and the release stops.
    """
    text, has_bom = read(path)
    updated = text

    for pattern, replacement in replacements:
        updated, count = re.subn(
            pattern.format(current=re.escape(current)),
            replacement.format(new=new),
            updated,
            count=1,
        )
        if count == 0:
            raise ReleaseError(
                f"{path}: expected to find /{pattern.format(current=current)}/ but did not.\n"
                f"  The file has drifted from the layout release.py expects. Fix it by hand,\n"
                f"  or update the pattern in Tools/release.py."
            )

    if updated != text:
        changes.append((path, text, updated, has_bom))


def bump_changelog(current_date, version, changes):
    """Convert the [Unreleased] heading into a released section, and add a fresh one."""
    text, has_bom = read(CHANGELOG)

    if "## [Unreleased]" not in text:
        raise ReleaseError(
            f"{CHANGELOG}: no '## [Unreleased]' heading found. Add one before releasing."
        )

    # Everything currently under [Unreleased] becomes the body of this release,
    # so retitle that heading and open a new empty [Unreleased] above it.
    updated = text.replace(
        "## [Unreleased]",
        f"## [Unreleased]\n\n## [{version}] - {current_date}",
        1,
    )

    if updated != text:
        changes.append((CHANGELOG, text, updated, has_bom))

    # An empty [Unreleased] means the release has no recorded notes. Worth a warning,
    # but not worth blocking a deliberate no-notes release.
    body = text.split("## [Unreleased]", 1)[1]
    next_heading = body.find("\n## ")
    if body[:next_heading if next_heading != -1 else None].strip() == "":
        print("  warning: [Unreleased] is empty — this release will have no notes.")


def current_version():
    """Read the authoritative version out of package.json."""
    try:
        return json.loads(PACKAGE_JSON.read_text(encoding="utf-8"))["version"]
    except FileNotFoundError:
        raise ReleaseError(f"{PACKAGE_JSON} not found.")
    except (json.JSONDecodeError, KeyError) as exc:
        raise ReleaseError(f"{PACKAGE_JSON}: could not read a version field ({exc}).")


def as_tuple(version):
    return tuple(int(part) for part in version.split("."))


def check_working_tree():
    out = subprocess.run(
        ["git", "status", "--porcelain"], capture_output=True, text=True, check=True
    )
    return out.stdout.strip()


def main():
    parser = argparse.ArgumentParser(
        description="Bump the CLATR version across package.json, the C# constants, "
                    "the changelog, and both READMEs."
    )
    parser.add_argument("version", help="new version, e.g. 2.1.0")
    parser.add_argument("--dry-run", action="store_true",
                        help="show what would change without writing anything")
    parser.add_argument("--commit", action="store_true",
                        help="commit the changes and create an annotated tag")
    parser.add_argument("--allow-dirty", action="store_true",
                        help="proceed even if the working tree has other changes")
    parser.add_argument("--date", default=None,
                        help="release date as YYYY-MM-DD (defaults to today)")
    parser.add_argument("--unitypackage", action="store_true",
                        help="also build the .unitypackage for manual installs")
    parser.add_argument("--dlls", action="store_true",
                        help="also build the precompiled DLLs and their .unitypackage (Tools/build_dlls.py)")
    args = parser.parse_args()

    if not SEMVER.match(args.version):
        raise ReleaseError(f"'{args.version}' is not a MAJOR.MINOR.PATCH version.")

    os.chdir(repo_root())

    try:
        release_date = (
            dt.date.fromisoformat(args.date) if args.date else dt.date.today()
        )
    except ValueError:
        raise ReleaseError(f"'{args.date}' is not a valid date. Use YYYY-MM-DD.")
    iso_date = release_date.isoformat()
    display_date = f"{release_date:%b} {release_date.day}, {release_date.year}"

    current = current_version()

    if args.version == current:
        raise ReleaseError(f"Version is already {current}.")
    if as_tuple(args.version) < as_tuple(current):
        raise ReleaseError(
            f"Refusing to go backwards: {current} -> {args.version}. "
            f"Consumers pin by tag, and a lower version breaks their upgrade path."
        )

    if args.commit and not args.allow_dirty:
        dirty = check_working_tree()
        if dirty:
            raise ReleaseError(
                "Working tree has uncommitted changes, so --commit would sweep them "
                "into the release commit:\n"
                + "\n".join(f"    {line}" for line in dirty.splitlines()[:10])
                + "\n  Commit or stash them first, or pass --allow-dirty."
            )

    print(f"CLATR {current} -> {args.version}  ({iso_date})\n")

    changes = []

    substitute(
        PACKAGE_JSON,
        [(r'"version":\s*"{current}"', '"version": "{new}"')],
        current, args.version, changes,
    )
    substitute(
        VERSION_CS,
        [
            (r'Version = "{current}"', 'Version = "{new}"'),
            (r'ReleaseDate = "[^"]*"', f'ReleaseDate = "{display_date}"'),
        ],
        current, args.version, changes,
    )
    substitute(
        PACKAGE_README,
        [(r"#v{current}", "#v{new}")],
        current, args.version, changes,
    )
    substitute(
        ROOT_README,
        [
            (r"\*\*Current version:\*\* {current}", "**Current version:** {new}"),
            (r"#v{current}", "#v{new}"),
        ],
        current, args.version, changes,
    )
    bump_changelog(iso_date, args.version, changes)

    for path, before, after, _ in changes:
        print(f"  {path}")
        for line in unified(before, after):
            print(f"      {line}")

    if args.dry_run:
        print("\nDry run — nothing written.")
        return

    for path, _, after, has_bom in changes:
        write(path, after, has_bom)

    print(f"\nUpdated {len(changes)} files.")

    if args.unitypackage:
        print()
        # Run after the version bump so the artifact is named for, and contains,
        # the version just written.
        subprocess.run(
            [sys.executable, "Tools/build_unitypackage.py"], check=True
        )

    if args.dlls:
        print()
        # Also after the bump, so the DLLs carry the new version (CLATRVersion and
        # the assembly version) and land in Build/DLL/<new version>/.
        subprocess.run([sys.executable, "Tools/build_dlls.py"], check=True)

    if not args.commit:
        print(
            "\nNext:\n"
            f"    git add -A && git commit -s -m 'Release {args.version}'\n"
            f"    git tag -a v{args.version} -m 'CLATR {args.version}'\n"
            "    git push origin main --follow-tags"
        )
        return

    subprocess.run(["git", "add", "-A"], check=True)
    # Signed off to match the DCO policy in CONTRIBUTING.md.
    subprocess.run(["git", "commit", "-s", "-m", f"Release {args.version}"], check=True)
    subprocess.run(
        ["git", "tag", "-a", f"v{args.version}", "-m", f"CLATR {args.version}"],
        check=True,
    )
    print(f"\nCommitted and tagged v{args.version}. Push with:")
    print("    git push origin main --follow-tags")


def unified(before, after):
    """Yield the changed lines between two texts, for a compact preview."""
    diff = difflib.unified_diff(
        before.splitlines(), after.splitlines(), lineterm="", n=0
    )
    for line in diff:
        if line.startswith(("---", "+++", "@@")):
            continue
        yield line


if __name__ == "__main__":
    try:
        main()
    except ReleaseError as exc:
        print(f"error: {exc}", file=sys.stderr)
        sys.exit(1)
