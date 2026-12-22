# CLATR — Chris Lane Audio Tool Repo

A script library of audio tools for Unity: samplers, envelopes, modulation, DSP,
music playback, analysis, and audio triggers.

- **Namespace:** `CLATR`
- **Requires:** Unity 6000.3 or later
- **Developed against:** Unity 6 (6000.3.31f1)
- **License:** MIT

## Installation

In Unity, open **Window → Package Manager → + → Install package from git URL…** and enter:

```
https://github.com/chrisofthelane/CLATR.git?path=Packages/com.christopherlane.clatr
```

To pin a specific release, append a tag:

```
https://github.com/chrisofthelane/CLATR.git?path=Packages/com.christopherlane.clatr#v2.0.0
```

Prefer a plain download? Grab `CLATR_AudioTools_v<version>.unitypackage` from the
repository's **Releases** page and use **Assets → Import Package → Custom
Package…**; it installs to `Assets/CLATR/`. Use one route or the other, not both —
they share asset GUIDs, so a project with both will not compile.

Precompiled DLLs are on the same page as `CLATR_AudioTools_DLL_v<version>.unitypackage`,
which installs to `Assets/Plugins/CLATR/`. Don't combine them with the source, and
note that switching a project between the DLLs and the source loses its component
references.

Or add the git URL directly to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.christopherlane.clatr": "https://github.com/chrisofthelane/CLATR.git?path=Packages/com.christopherlane.clatr"
  }
}
```

## Package layout

| Path | Contents |
| --- | --- |
| `Runtime/` | Runtime library (`CLATR.Runtime` assembly) |
| `Editor/` | Custom inspectors and property drawers (`CLATR.Editor` assembly) |
| `Prefabs/` | Ready-made sampler voice and music channel prefabs |

### Runtime modules

| Folder | Area |
| --- | --- |
| `Samplers` | Sampler voices, voice pools, and zone maps |
| `Envelopes` | AHDSR envelope data, assets, and components |
| `Modulation` | Modulation routing and pitch modulation |
| `DSP` | Envelope processing and signal work |
| `MusicPlayer` | Playlists, transitions, music channels |
| `MusicBasics` | Musical primitives (keys, intervals, time signatures) |
| `Analysis` | Amplitude, pitch, and velocity tracking |
| `Triggers` | Audio trigger components |
| `Variables` | Runtime variable assets |
| `AssetCreation` | Zone map and layered one-shot assets |
| `Utilities` | Shared helpers, enums, attributes |

## Assembly definitions

The package ships two assemblies:

- `CLATR.Runtime` — all platforms, auto-referenced, so scripts in `Assets/` see the
  `CLATR` namespace without adding an assembly reference.
- `CLATR.Editor` — Editor platform only, references `CLATR.Runtime`.

If your own code lives in an assembly definition, add a reference to `CLATR.Runtime`.

## Dependencies

No third-party dependencies. Requires the built-in `com.unity.modules.audio` and
`com.unity.modules.physics` modules (collision-based triggers use 3D physics).

## Documentation

See the [user guide](../../Documentation/Guide.md) at the repository root. The original
quick guide PDF is in the same folder.

## License

MIT — see [LICENSE.md](LICENSE.md).
