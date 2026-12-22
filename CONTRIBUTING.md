# Contributing to CLATR

Thanks for your interest in improving CLATR.

## Developer Certificate of Origin

CLATR accepts contributions under the [Developer Certificate of Origin 1.1](https://developercertificate.org/).
The DCO is a lightweight alternative to a Contributor License Agreement: instead of
signing a separate document, you certify the origin of your contribution with a
sign-off line in each commit.

Sign off by adding `-s` when you commit:

```
git commit -s -m "Your commit message"
```

This appends a line to your commit message:

```
Signed-off-by: Your Name <your.email@example.com>
```

By signing off, you certify the DCO's terms — in short, that you wrote the
contribution or otherwise have the right to submit it under the project's MIT
license, and that you understand the contribution and its sign-off are public
and permanent.

## What this means for licensing

Contributions are made under the same [MIT License](LICENSE) that covers the rest
of the project. Contributors retain copyright in their own contributions.

Note that the DCO does **not** grant the maintainer the right to relicense your
contribution under different terms. If CLATR ever needs to change licenses, that
would require agreement from everyone who has contributed code still present in
the project.

## Guidelines

- Match the surrounding code style — the codebase uses tabs for indentation and
  the `CLATR` namespace for runtime code.
- Include the license header at the top of new source files:

```csharp
// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.
```

- Do not commit third-party audio, art, or code unless its license explicitly
  permits redistribution under MIT. When in doubt, leave it out.
- Commit Unity `.meta` files alongside the assets they describe. They carry the
  asset GUIDs, and dropping them breaks references for everyone else.

## Tests

The package's tests live in `Packages/com.christopherlane.clatr/Tests/`
(`Editor/` for EditMode, `Runtime/` for PlayMode). The development project
lists the package under `testables` in `Packages/manifest.json`, so they show
up in its Test Runner window (**Window > General > Test Runner**). Run them
from the command line with the Unity CLI:

```sh
unity test "UnityDevelopment/CLATR Development" --mode EditMode
unity test "UnityDevelopment/CLATR Development" --mode PlayMode
```

Add tests for new logic where you can, especially code that does not need an
audio device.

## Releasing

This section is for maintainers cutting a release.

CLATR ships as source through the Unity Package Manager, so there is no build or
export step — a release is a version bump, a commit, and a tag.

### Version numbers

`Packages/com.christopherlane.clatr/package.json` is the single source of truth for
the version. Four other places mirror it, and `Tools/release.py` updates all five:

| File | What it holds |
| --- | --- |
| `package.json` | The `version` field UPM actually reads |
| `Runtime/Utilities/CLATRVersion.cs` | `Version` and `ReleaseDate` constants, readable at runtime |
| `CHANGELOG.md` | The release section |
| `Packages/.../README.md` | The `#vX.Y.Z` example in the install URL |
| `README.md` | Current version, and the tag example |

The `CLATRVersion` inspector reads `package.json` directly through the Package Manager
API and warns if the constants have drifted, so a missed bump shows up rather than
going unnoticed.

### Cutting a release

1. Record your changes under `## [Unreleased]` in the package changelog as you go.
2. Open the project in Unity and confirm it compiles with no console errors.
3. Bump the version:

```
python3 Tools/release.py 2.1.0 --dry-run
python3 Tools/release.py 2.1.0 --commit --unitypackage --dlls
```

`--dry-run` prints the exact edits without writing. `--commit` writes them, commits
with a DCO sign-off, and creates an annotated `v2.1.0` tag. Without `--commit` the
files are rewritten and the git commands are printed for you to run yourself.
`--unitypackage` and `--dlls` also build the downloads described below.

4. Push the commit *and* the tag:

```
git push origin main --follow-tags
```

A plain `git push` does not send tags. Every install URL pinned to `#v2.1.0` fails
until the tag reaches the remote.

5. Create a GitHub Release for the `v2.1.0` tag and attach
   `Build/CLATR_AudioTools_v2.1.0.unitypackage` to it, so the manual-install route has
   something to point at. Attach
   `Build/DLL/2.1.0/CLATR_AudioTools_DLL_v2.1.0.unitypackage` too, for the DLL route.

6. Verify the published package installs from a scratch project, using the git URL
   from the README. The development project consumes the package through a local
   `file:` path, so it never exercises the real install route.

### The .unitypackage

Not everyone wants the Package Manager, so each release also ships a single
importable file built by `Tools/build_unitypackage.py`:

```
python3 Tools/build_unitypackage.py           # -> Build/CLATR_AudioTools_v<version>.unitypackage
python3 Tools/build_unitypackage.py --list    # show what would be included
```

It writes the archive directly from the package folder rather than driving Unity's
exporter, for a specific reason: exporting the normal way means copying the package
into `Assets/` first, which puts two assets with identical GUIDs in one project.
Unity resolves that collision by reassigning one set of GUIDs, which would silently
break scene references for everyone upgrading. Reading the committed `.meta` files
keeps every GUID exactly as published.

Consequences worth knowing:

- Every asset needs a committed `.meta`, because that is where its GUID comes from.
  The builder refuses to run if any are missing — open the project in Unity to
  generate them first.
- The archive imports to `Assets/CLATR/`. The build output lives in `Build/`, which
  is committed (`release.py --commit` includes it in the release commit), and is also
  attached to the GitHub Release.
- The two routes install the same GUIDs, so they **cannot be used together** in one
  project. Installing both produces duplicate types and a GUID clash. Anyone
  switching between them must remove the old copy first, and this belongs in the
  release notes for any version where it might catch someone out.

### The DLLs

For projects that want the library precompiled, `Tools/build_dlls.py` builds
`CLATR.Runtime.dll` (all platforms) and `CLATR.Editor.dll` (Editor only), each with
an `.xml` file of the doc comments, so IDEs still show the code hints:

```
python3 Tools/build_dlls.py                          # -> Build/DLL/<version>/
python3 Tools/build_dlls.py --unity /path/to/Unity.app
```

It writes a loose `CLATR/` folder (every file with its `.meta`) and
`CLATR_AudioTools_DLL_v<version>.unitypackage`, which imports to
`Assets/Plugins/CLATR/`. Both include the prefabs and the license.

It runs the C# compiler that ships inside a Unity install, with Unity's compiler
settings, so it doesn't start Unity or need a license, and it takes about a second.
The DLLs are compiled against that Editor's API, so by default it uses the newest
installed Editor of the oldest line the package supports (`"unity"` in package.json,
currently 6000.3), so they use nothing newer Editors added. If none is installed it
falls back to the development project's Editor and prints a note; install a 6000.3
Editor before building a release. `--unity` picks a specific Editor.

Consequences worth knowing:

- The DLL files keep fixed GUIDs, listed at the top of the script. Never change them:
  they are what lets a project upgrade from one DLL release to the next without
  losing component references.
- Unity identifies a script inside a DLL by the DLL's GUID and a hash of the class's
  namespace and name, not by the script file's GUID. So the prefab copies are
  rewritten to point at the DLLs, and a project that switches between the source
  package and the DLLs loses its component references. Say so in the release notes.
- Renaming or moving a component class to another namespace breaks references for
  DLL users, just as a GUID change does for source users.
- Runtime code can't use `#if UNITY_EDITOR`, because one Runtime DLL serves the
  Editor and every player. The build stops if it finds any.

### Choosing the version

Standard semver, with one Unity-specific wrinkle: changes that are source-compatible
can still break a user's *data*.

- **Patch** — bug fixes, no API or serialized-field changes.
- **Minor** — new components or public API, backward compatible.
- **Major** — removed or renamed public API, changed assembly layout, or any change
  that invalidates data in existing scenes and prefabs.

Renaming a serialized field is the one to watch. It is not a compile error for
anyone: Unity simply deserializes the old data into nothing, and a user's tuned
settings are silently lost. Always keep the old name mapped:

```csharp
using UnityEngine.Serialization;

[FormerlySerializedAs("attackTime")]
[SerializeField] private float attack;
```

Similarly, when renaming a component class, rename its `.cs` file to match and keep
the existing `.meta`. The GUID in that file is what every user's scenes point at.

### What consumers see

Unity records the resolved commit in each project's `packages-lock.json`, so an
existing user does not pick up a new release automatically — even one tracking the
branch rather than a tag. They update by changing the tag in their `manifest.json`,
or by removing the `com.christopherlane.clatr` entry from their lock file. Worth
mentioning in release notes for anything urgent.
