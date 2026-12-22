#!/usr/bin/env python3
# CLATR - CL Audio Tools for Unity
# Copyright (c) 2018-2026 Christopher Lane
# Licensed under the MIT License. See LICENSE at the repository root.

"""Build precompiled CLATR DLLs, for projects that want the library without its source.

    python3 Tools/build_dlls.py                              # -> Build/DLL/<version>/
    python3 Tools/build_dlls.py --unity /path/to/Unity.app   # build with a specific Editor
    python3 Tools/build_dlls.py --output SomeFolder          # write somewhere else

Writes two things to Build/DLL/<version>/:

    CLATR/                                          loose files, each with its .meta. Copy
                                                    the folder anywhere under Assets/.
    CLATR_AudioTools_DLL_v<version>.unitypackage    the same files, importing to
                                                    Assets/Plugins/CLATR/.

The CLATR folder holds:

    Runtime/CLATR.Runtime.dll   all platforms    (+ .xml doc comments for IDE hints, .pdb)
    Editor/CLATR.Editor.dll     Editor only      (+ .xml, .pdb)
    Prefabs/                    the package prefabs, with script references pointed at the DLLs
    LICENSE.md, README.md, CHANGELOG.md

How it builds: it runs the C# compiler that ships inside a Unity Editor install,
against that Editor's own engine and .NET Standard assemblies, with Unity's compiler
settings. Unity itself never starts, so no license is needed and a build takes
seconds. The DLLs are compiled against that Editor's API, so by default it uses the
newest installed Editor of the oldest line the package supports (package.json
"unity", e.g. any 6000.3.x). That guarantees they don't call anything newer Editors
added. If none is installed, it falls back to the development project's version and
says so. --unity picks a specific Editor.

Things worth knowing:

- Unity identifies a script inside a DLL by the DLL's GUID plus a hash of the class's
  namespace and name, not by the script file's GUID. Projects that switch between the
  source package and these DLLs lose their component references. Upgrading from one
  DLL release to the next keeps them, because the DLLs' GUIDs below never change.
- The package prefabs reference scripts by their source GUIDs, so their copies here
  are rewritten to point at the DLLs instead.
- One CLATR.Runtime.dll serves the Editor and every player platform, so Runtime code
  can't use #if UNITY_EDITOR. The build stops if it finds any.
"""

import argparse
import json
import os
import pathlib
import platform
import re
import shutil
import struct
import subprocess
import sys
import tempfile

sys.dont_write_bytecode = True  # importing the sibling script would otherwise leave Tools/__pycache__
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import build_unitypackage as unitypackage  # noqa: E402  (shared archive writer)

BuildError = unitypackage.BuildError

PACKAGE_DIR = pathlib.Path("Packages/com.christopherlane.clatr")
DEV_PROJECT = pathlib.Path("UnityDevelopment/CLATR Development")
OUTPUT_ROOT = pathlib.Path("Build/DLL")

# Where the files land when the .unitypackage is imported, and the loose folder's name.
IMPORT_ROOT = "Assets/Plugins/CLATR"
FOLDER_NAME = "CLATR"

# Fixed forever. A project keeps its references to the DLLs (and to every component
# inside them) across upgrades only if these GUIDs stay the same from release to release.
GUIDS = {
    "root": "facf27c784aa4416a0b37180d1ecf09f",
    "Runtime": "e7e3eeb033d747af8cbee3236b035938",
    "Editor": "4d33bb2b0c6046be9b7359b3b282ee14",
    "Prefabs": "fd5f38cf3ebf4de694e3b7822ceffead",
    "Runtime.dll": "1a01b04e105740148ec26af09754aa39",
    "Runtime.xml": "bc56e1b0fd2b4d87a9c3c4af34216170",
    "Runtime.pdb": "5ad023dec5154617883fc3296ebc40ca",
    "Editor.dll": "21f2efdfc5ac4917a5da3a60e5ff8f52",
    "Editor.xml": "26ef9ed8806646c092eeddb1ff6470e7",
    "Editor.pdb": "73b0a9a1f6ba4e2fb9bd7f74e93a5c00",
}

# Package files shipped alongside the DLLs, with their committed .meta files.
TEXT_FILES = ("LICENSE.md", "README.md", "CHANGELOG.md")

# Matches Unity's own compile, except that Unity's source generators are left out:
# they only add an index of MonoBehaviours that Unity needs for source assemblies.
COMPILER_FLAGS = [
    "-nologo", "-noconfig", "-nostdlib", "-target:library",
    "-langversion:9.0", "-deterministic", "-optimize+", "-debug:portable",
    "-utf8output", "-RuntimeMetadataVersion:v4.0.30319",
    "-nowarn:0169,0649,0282,1701,1702",
]

SCRIPT_REF = re.compile(r"m_Script: \{fileID: 11500000, guid: ([0-9a-fA-F]{32}), type: 3\}")


# --------------------------------------------------------------------------- Unity

def project_unity_version():
    path = DEV_PROJECT / "ProjectSettings/ProjectVersion.txt"
    try:
        match = re.search(r"^m_EditorVersion:\s*(\S+)", path.read_text(encoding="utf-8"), re.M)
    except OSError:
        match = None
    if not match:
        raise BuildError(f"Could not read the Editor version from {path}. Pass --unity.")
    return match.group(1)


def hub_editor_folders():
    """Folders where Unity Hub installs Editors, one subfolder per version."""
    home = pathlib.Path.home()
    system = platform.system()
    if system == "Darwin":
        folders = [pathlib.Path("/Applications/Unity/Hub/Editor")]
        secondary = home / "Library/Application Support/UnityHub/secondaryInstallPath.json"
    elif system == "Windows":
        folders = [pathlib.Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Unity/Hub/Editor"]
        secondary = pathlib.Path(os.environ.get("APPDATA", "")) / "UnityHub/secondaryInstallPath.json"
    else:
        folders = [home / "Unity/Hub/Editor"]
        secondary = home / ".config/UnityHub/secondaryInstallPath.json"
    try:
        extra = json.loads(secondary.read_text(encoding="utf-8"))
        if extra:
            folders.insert(0, pathlib.Path(extra))
    except (OSError, ValueError):
        pass
    return folders


class Toolchain:
    """The compiler and reference assemblies inside one Unity Editor install."""

    def __init__(self, scripting):
        self.scripting = scripting
        self.dotnet = scripting / "NetCoreRuntime" / ("dotnet.exe" if os.name == "nt" else "dotnet")

        sdk_compilers = sorted(
            scripting.glob("DotNetSdk/sdk/*/Roslyn/bincore/csc.dll"),
            key=lambda p: [int(n) for n in re.findall(r"\d+", p.parts[-4])],
        )
        candidates = sdk_compilers[::-1] + [scripting / "DotNetSdkRoslyn/csc.dll"]
        self.csc = next((p for p in candidates if p.is_file()), None)

        netstandard = scripting / "NetStandard/ref/2.1.0/netstandard.dll"
        missing = [str(p) for p in (self.dotnet, netstandard) if not p.is_file()]
        if self.csc is None:
            missing.append(str(scripting / "DotNetSdk/sdk/*/Roslyn/bincore/csc.dll"))
        if missing:
            raise BuildError(
                "This Unity install is missing parts of its compiler toolchain:\n"
                + "\n".join(f"    {m}" for m in missing)
            )

        self.bcl = [netstandard]
        for pattern in ("NetStandard/compat/2.1.0/shims/netfx/*.dll",
                        "NetStandard/compat/2.1.0/shims/netstandard/*.dll",
                        "NetStandard/Extensions/2.0.0/*.dll"):
            self.bcl += sorted(scripting.glob(pattern))
        # Unity 6000.5 and later moved some engine types (such as PreserveAttribute) into
        # Unity.Scripting. Older Editors don't have it, so the glob matches nothing there.
        self.engine = (sorted(scripting.glob("Managed/UnityEngine/UnityEngine*.dll"))
                       + sorted(scripting.glob("Managed/UnityEngine/Unity.Scripting.dll")))
        # The UnityEditor*.dll files one folder up are the older all-in-one assemblies,
        # which clash with these modules.
        self.editor = sorted(scripting.glob("Managed/UnityEngine/UnityEditor*.dll"))


def find_toolchain(root):
    """Accepts a version folder, Unity.app, its Contents, an Editor folder, or Editor/Data."""
    root = pathlib.Path(root).expanduser()
    for base in (root, root / "Unity.app/Contents", root / "Contents", root / "Editor/Data", root / "Data"):
        for sub in ("Resources/Scripting", "Scripting", "."):
            scripting = base / sub
            if (scripting / "Managed/UnityEngine/UnityEngine.CoreModule.dll").is_file():
                return Toolchain(scripting.resolve())
    return None


def version_key(version):
    """Sort key for an Editor version such as 6000.3.31f1."""
    match = re.match(r"(\d+)\.(\d+)\.(\d+)([a-z]+)(\d+)", version)
    if not match:
        return None
    major, minor, patch, stream, build = match.groups()
    return int(major), int(minor), int(patch), stream, int(build)


def newest_installed_in_line(line):
    """The newest installed Editor whose version starts with line (e.g. "6000.3")."""
    found = []
    for folder in hub_editor_folders():
        try:
            entries = list(folder.iterdir())
        except OSError:
            continue
        for entry in entries:
            key = version_key(entry.name)
            if key and entry.name.startswith(line + "."):
                found.append((key, entry))
    for _, entry in sorted(found, reverse=True):
        toolchain = find_toolchain(entry)
        if toolchain is not None:
            return toolchain, entry.name
    return None


def locate_unity(explicit, minimum_line):
    if explicit:
        toolchain = find_toolchain(explicit)
        if toolchain is None:
            raise BuildError(f"No Unity Editor install found at {explicit}.")
        return toolchain, explicit

    if minimum_line:
        found = newest_installed_in_line(minimum_line)
        if found:
            return found

    version = project_unity_version()
    searched = []
    for folder in hub_editor_folders():
        candidate = folder / version
        searched.append(candidate)
        toolchain = find_toolchain(candidate)
        if toolchain is not None:
            return toolchain, version
    raise BuildError(
        f"Unity {version} (the development project's version) was not found in:\n"
        + "\n".join(f"    {p}" for p in searched)
        + "\n  Install it, or pass --unity with the path to another Editor."
    )


# --------------------------------------------------------------------------- sources

def read_asmdef(folder):
    found = sorted(folder.rglob("*.asmdef"))
    if len(found) != 1 or found[0].parent != folder:
        raise BuildError(
            f"{folder}: expected exactly one .asmdef, at the top of the folder; found "
            f"{[str(p) for p in found]}. Nested assemblies would need their own DLLs."
        )
    return json.loads(found[0].read_text(encoding="utf-8-sig"))


def source_files(folder):
    """C# files Unity would compile: it skips folders starting with '.' or ending in '~'."""
    files = []
    for path in sorted(folder.rglob("*.cs")):
        parts = path.relative_to(folder).parts[:-1]
        if any(p.startswith(".") or p.endswith("~") for p in parts):
            continue
        files.append(path)
    return files


def check_conditionals(name, files, runtime):
    """Runtime code compiled once for every platform can't branch on UNITY_EDITOR."""
    editor_only, other = [], []
    for path in files:
        for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
            if re.match(r"\s*#\s*(if|elif)\b", line):
                where = f"{path}:{number}: {line.strip()}"
                (editor_only if runtime and "UNITY_EDITOR" in line else other).append(where)
    if editor_only:
        raise BuildError(
            f"{name} uses UNITY_EDITOR, but one precompiled DLL serves both the Editor and "
            f"players, so that code can't be included correctly:\n"
            + "\n".join(f"    {w}" for w in editor_only)
            + "\n  Move editor-only code into the Editor assembly."
        )
    for where in other:
        print(f"  warning: {where}\n    built without Unity's platform defines, so this branch is fixed at build time.")


# --------------------------------------------------------------------------- compile

def assembly_info(name, version, product, copyright_line):
    def quote(text):
        return text.replace("\\", "\\\\").replace('"', '\\"')
    return (
        "// Generated by Tools/build_dlls.py\n"
        f'[assembly: System.Reflection.AssemblyTitle("{quote(name)}")]\n'
        f'[assembly: System.Reflection.AssemblyProduct("{quote(product)}")]\n'
        f'[assembly: System.Reflection.AssemblyCopyright("{quote(copyright_line)}")]\n'
        f'[assembly: System.Reflection.AssemblyVersion("{version}.0")]\n'
        f'[assembly: System.Reflection.AssemblyFileVersion("{version}.0")]\n'
        f'[assembly: System.Reflection.AssemblyInformationalVersion("{version}")]\n'
    )


def compile_assembly(toolchain, name, sources, references, defines, unsafe, work, info_text):
    """Compile one assembly into the work folder. Returns (dll, xml, pdb, warnings)."""
    info = work / f"{name}.AssemblyInfo.cs"
    info.write_text(info_text, encoding="utf-8")
    dll, xml, pdb = (work / f"{name}{ext}" for ext in (".dll", ".xml", ".pdb"))

    package = PACKAGE_DIR.resolve()
    args = COMPILER_FLAGS + [
        f"-out:{dll}", f"-doc:{xml}", f"-pdb:{pdb}",
        # Keep this machine's folder names out of the .pdb and the DLL's debug entry.
        f"-pathmap:{package}{os.sep}=/_/{PACKAGE_DIR.name}/,{work}{os.sep}=/_/build/",
    ]
    args += [f"-define:{d}" for d in defines]
    if unsafe:
        args.append("-unsafe")
    args += [f"-r:{r}" for r in references]
    args += [str(p.resolve()) for p in sources] + [str(info)]

    # A response file, because the reference list is longer than Windows allows on a command line.
    rsp = work / f"{name}.rsp"
    rsp.write_text("\n".join('"' + a.replace('"', '\\"') + '"' for a in args), encoding="utf-8")

    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
    result = subprocess.run([str(toolchain.dotnet), str(toolchain.csc), f"@{rsp}"],
                            capture_output=True, text=True, env=env)
    lines = [l for l in (result.stdout + result.stderr).splitlines() if l.strip()]
    errors = [l for l in lines if ": error " in l or l.startswith("error ")]
    warnings = [l for l in lines if ": warning " in l]
    if result.returncode != 0 or errors:
        shown = (errors or lines)[:20]
        more = len(errors or lines) - len(shown)
        raise BuildError(f"{name} failed to compile:\n" + "\n".join(f"    {l}" for l in shown)
                         + (f"\n    ... and {more} more" if more > 0 else ""))
    return dll, xml, pdb, warnings


def check_no_local_paths(paths, work):
    """Refuse to ship a file that still names a folder on this machine."""
    needles = {str(pathlib.Path.home()), str(work)}
    needles = {n for n in needles if len(n) > 3}
    for path in paths:
        data = path.read_bytes()
        for needle in needles:
            if needle.encode("utf-8") in data or needle.encode("utf-16-le") in data:
                raise BuildError(f"{path.name} contains the local path {needle}. Check the -pathmap setting.")


# --------------------------------------------------------------------------- script references

def md4(data):
    """MD4 (RFC 1320). Unity hashes class names with it, and hashlib often lacks it."""
    def rotl(x, n):
        x &= 0xFFFFFFFF
        return ((x << n) | (x >> (32 - n))) & 0xFFFFFFFF

    message = bytearray(data) + b"\x80"
    while len(message) % 64 != 56:
        message.append(0)
    message += struct.pack("<Q", (8 * len(data)) & 0xFFFFFFFFFFFFFFFF)

    a, b, c, d = 0x67452301, 0xEFCDAB89, 0x98BADCFE, 0x10325476
    for offset in range(0, len(message), 64):
        x = struct.unpack("<16I", message[offset:offset + 64])
        aa, bb, cc, dd = a, b, c, d
        for i in (0, 4, 8, 12):
            a = rotl(a + ((b & c) | (~b & d)) + x[i], 3)
            d = rotl(d + ((a & b) | (~a & c)) + x[i + 1], 7)
            c = rotl(c + ((d & a) | (~d & b)) + x[i + 2], 11)
            b = rotl(b + ((c & d) | (~c & a)) + x[i + 3], 19)
        for i in (0, 1, 2, 3):
            a = rotl(a + ((b & c) | (b & d) | (c & d)) + x[i] + 0x5A827999, 3)
            d = rotl(d + ((a & b) | (a & c) | (b & c)) + x[i + 4] + 0x5A827999, 5)
            c = rotl(c + ((d & a) | (d & b) | (a & b)) + x[i + 8] + 0x5A827999, 9)
            b = rotl(b + ((c & d) | (c & a) | (d & a)) + x[i + 12] + 0x5A827999, 13)
        for i in (0, 2, 1, 3):
            a = rotl(a + (b ^ c ^ d) + x[i] + 0x6ED9EBA1, 3)
            d = rotl(d + (a ^ b ^ c) + x[i + 8] + 0x6ED9EBA1, 9)
            c = rotl(c + (d ^ a ^ b) + x[i + 4] + 0x6ED9EBA1, 11)
            b = rotl(b + (c ^ d ^ a) + x[i + 12] + 0x6ED9EBA1, 15)
        a, b, c, d = ((a + aa) & 0xFFFFFFFF, (b + bb) & 0xFFFFFFFF,
                      (c + cc) & 0xFFFFFFFF, (d + dd) & 0xFFFFFFFF)
    return struct.pack("<4I", a, b, c, d)


def script_file_id(namespace, class_name):
    """The fileID Unity gives a MonoBehaviour or ScriptableObject class inside a DLL."""
    return struct.unpack("<i", md4(("s\0\0\0" + namespace + class_name).encode("utf-8"))[:4])[0]


def script_references(folder, dll_guid):
    """Map each script's source GUID to its reference inside the DLL."""
    mapping = {}
    for path in source_files(folder):
        meta = path.with_name(path.name + ".meta")
        if not meta.is_file():
            continue
        text = path.read_text(encoding="utf-8-sig")
        if not re.search(rf"\bclass\s+{re.escape(path.stem)}\b", text):
            continue  # Unity only links a script file to the class named after it.
        namespace = re.search(r"^\s*namespace\s+([A-Za-z_][\w.]*)", text, re.M)
        file_id = script_file_id(namespace.group(1) if namespace else "", path.stem)
        mapping[unitypackage.read_guid(meta)] = f"m_Script: {{fileID: {file_id}, guid: {dll_guid}, type: 3}}"
    return mapping


def remap_scripts(text, mapping):
    unresolved = set()

    def replace(match):
        guid = match.group(1).lower()
        if guid in mapping:
            return mapping[guid]
        unresolved.add(guid)
        return match.group(0)

    return SCRIPT_REF.sub(replace, text), unresolved


# --------------------------------------------------------------------------- output

def folder_meta(guid):
    return (f"fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n"
            "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


def plugin_meta(guid, editor_only):
    any_platform, editor = (0, 1) if editor_only else (1, 1)
    return (
        f"fileFormatVersion: 2\nguid: {guid}\nPluginImporter:\n"
        "  externalObjects: {}\n  serializedVersion: 2\n  iconMap: {}\n  executionOrder: {}\n"
        "  defineConstraints: []\n  isPreloaded: 0\n  isOverridable: 0\n"
        "  isExplicitlyReferenced: 0\n  validateReferences: 1\n  platformData:\n"
        f"  - first:\n      Any: \n    second:\n      enabled: {any_platform}\n      settings: {{}}\n"
        f"  - first:\n      Editor: Editor\n    second:\n      enabled: {editor}\n"
        "      settings:\n        DefaultValueInitialized: true\n"
        "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    )


def plain_meta(guid, importer):
    return (f"fileFormatVersion: 2\nguid: {guid}\n{importer}:\n"
            "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


class Layout:
    """Writes the loose files and records each one for the .unitypackage."""

    def __init__(self, root):
        self.root = root
        self.entries = []

    def add(self, rel, guid, meta_text=None, data=None, meta_source=None, folder=False):
        path = self.root / rel if rel else self.root
        meta = path.with_name(path.name + ".meta")
        if folder:
            path.mkdir(parents=True, exist_ok=True)
        else:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
        if meta_source is not None:
            shutil.copyfile(meta_source, meta)
        else:
            meta.write_text(meta_text, encoding="utf-8", newline="\n")
        import_path = f"{IMPORT_ROOT}/{rel}" if rel else IMPORT_ROOT
        self.entries.append((guid, import_path, meta, None if folder else path))


def main():
    parser = argparse.ArgumentParser(description="Build precompiled CLATR DLLs and a .unitypackage of them.")
    parser.add_argument("--unity", default=None,
                        help="Unity Editor install to compile with (defaults to the newest installed "
                             "Editor of package.json's \"unity\" line, then the development project's version)")
    parser.add_argument("--output", default=None,
                        help="output folder (defaults to Build/DLL/<version>)")
    args = parser.parse_args()

    os.chdir(unitypackage.repo_root())
    version = unitypackage.package_version()
    package_json = json.loads((PACKAGE_DIR / "package.json").read_text(encoding="utf-8"))
    product = package_json.get("displayName", "CLATR")
    license_text = (PACKAGE_DIR / "LICENSE.md").read_text(encoding="utf-8-sig")
    copyright_line = next((l.strip() for l in license_text.splitlines() if l.startswith("Copyright")), "")

    taken = {unitypackage.read_guid(m) for m in PACKAGE_DIR.rglob("*.meta")}
    clashes = sorted(set(GUIDS.values()) & taken)
    if clashes:
        raise BuildError(f"Fixed DLL GUIDs also used by package assets: {clashes}")

    minimum = package_json.get("unity")
    toolchain, unity_label = locate_unity(args.unity, minimum)
    print(f"CLATR {version} DLLs, compiled with Unity {unity_label}")

    output_dir = pathlib.Path(args.output) if args.output else OUTPUT_ROOT / version
    loose_root = output_dir / FOLDER_NAME
    package_path = output_dir / f"CLATR_AudioTools_DLL_v{version}.unitypackage"
    # Only replace what this script writes, in case --output points at a shared folder.
    if loose_root.exists():
        shutil.rmtree(loose_root)
    for stale in (output_dir / f"{FOLDER_NAME}.meta", package_path):
        if stale.exists():
            stale.unlink()

    layout = Layout(loose_root)
    layout.add("", GUIDS["root"], folder_meta(GUIDS["root"]), folder=True)

    script_maps = {}
    warnings = []
    with tempfile.TemporaryDirectory(prefix="clatr-dll-") as temp:
        work = pathlib.Path(temp).resolve()
        built_runtime = None
        for folder_name, editor_only in (("Runtime", False), ("Editor", True)):
            folder = PACKAGE_DIR / folder_name
            asmdef = read_asmdef(folder)
            name = asmdef["name"]
            references = [r for r in asmdef.get("references", [])]
            if asmdef.get("precompiledReferences") or asmdef.get("defineConstraints") \
                    or any(r != "CLATR.Runtime" for r in references) \
                    or (references and not editor_only):
                raise BuildError(
                    f"{name}.asmdef references other assemblies or defines "
                    f"({references}, {asmdef.get('precompiledReferences')}, {asmdef.get('defineConstraints')}). "
                    f"Teach build_dlls.py where to find them."
                )
            sources = source_files(folder)
            check_conditionals(name, sources, runtime=not editor_only)

            refs = toolchain.bcl + toolchain.engine
            defines = []
            if editor_only:
                refs = refs + toolchain.editor + [built_runtime]
                defines = ["UNITY_EDITOR"]
            dll, xml, pdb, assembly_warnings = compile_assembly(
                toolchain, name, sources, refs, defines, asmdef.get("allowUnsafeCode", False),
                work, assembly_info(name, version, product, copyright_line))
            check_no_local_paths((dll, pdb), work)
            warnings += assembly_warnings
            if not editor_only:
                built_runtime = dll

            layout.add(folder_name, GUIDS[folder_name], folder_meta(GUIDS[folder_name]), folder=True)
            layout.add(f"{folder_name}/{dll.name}", GUIDS[f"{folder_name}.dll"],
                       plugin_meta(GUIDS[f"{folder_name}.dll"], editor_only), dll.read_bytes())
            layout.add(f"{folder_name}/{xml.name}", GUIDS[f"{folder_name}.xml"],
                       plain_meta(GUIDS[f"{folder_name}.xml"], "TextScriptImporter"), xml.read_bytes())
            layout.add(f"{folder_name}/{pdb.name}", GUIDS[f"{folder_name}.pdb"],
                       plain_meta(GUIDS[f"{folder_name}.pdb"], "DefaultImporter"), pdb.read_bytes())
            script_maps.update(script_references(folder, GUIDS[f"{folder_name}.dll"]))

    # Prefabs (and any other serialized assets there), pointed at the DLLs.
    unresolved = {}
    prefabs = PACKAGE_DIR / "Prefabs"
    if prefabs.is_dir():
        layout.add("Prefabs", GUIDS["Prefabs"], folder_meta(GUIDS["Prefabs"]), folder=True)
        for path in sorted(prefabs.rglob("*")):
            if path.suffix == ".meta" or path.name.startswith("."):
                continue
            rel = path.relative_to(PACKAGE_DIR).as_posix()
            meta = path.with_name(path.name + ".meta")
            if not meta.is_file():
                raise BuildError(f"{path} has no .meta file.")
            guid = unitypackage.read_guid(meta)
            if path.is_dir():
                layout.add(rel, guid, meta_source=meta, folder=True)
                continue
            data = path.read_bytes()
            if path.suffix in (".prefab", ".asset", ".unity"):
                text, missing = remap_scripts(data.decode("utf-8"), script_maps)
                data = text.encode("utf-8")
                if missing:
                    unresolved[rel] = missing
            layout.add(rel, guid, data=data, meta_source=meta)

    for name in TEXT_FILES:
        source = PACKAGE_DIR / name
        layout.add(name, unitypackage.read_guid(source.with_name(name + ".meta")),
                   data=source.read_bytes(), meta_source=source.with_name(name + ".meta"))

    unitypackage.build(layout.entries, package_path)
    count = unitypackage.verify(package_path, layout.entries)

    for line in warnings:
        print(f"  warning: {line}")
    for rel, guids in sorted(unresolved.items()):
        print(f"  warning: {rel} references scripts that aren't in the package "
              f"(already missing in the source version): {', '.join(sorted(guids))}")

    print(f"Built {loose_root}/")
    print(f"Built {package_path}")
    print(f"  assets    {count}, importing to {IMPORT_ROOT}/")
    print(f"  size      {package_path.stat().st_size / (1024 * 1024):.2f} MB")

    match = re.match(r"(\d+)\.(\d+)", unity_label) if not args.unity else None
    if minimum and match and tuple(map(int, match.groups())) > tuple(map(int, minimum.split(".")[:2])):
        print(f"  note      compiled against Unity {unity_label}; the package supports {minimum}+. "
              f"Install a {minimum} Editor (or pass --unity) to be sure the DLLs "
              f"use nothing newer.")


if __name__ == "__main__":
    try:
        main()
    except BuildError as exc:
        print(f"error: {exc}", file=sys.stderr)
        sys.exit(1)
