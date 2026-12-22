# CLATR — Chris Lane Audio Tool Repo

A script library of audio tools for Unity: samplers, envelopes, modulation, DSP,
music playback, analysis, and audio triggers.

- **Current version:** 2.0.0
- **Requires:** Unity 6000.3 or later
- **Developed against:** Unity 6 (6000.3.31f1)
- **Namespace:** `CLATR`
- **User guide:** [`Documentation/Guide.md`](Documentation/Guide.md)

## Modules

The library is packaged for the Unity Package Manager at
[`Packages/com.christopherlane.clatr`](Packages/com.christopherlane.clatr), with runtime
code under `Runtime/` and editor code under `Editor/`:

| Folder | Area |
| --- | --- |
| `Samplers` | Sampler voices and zone maps |
| `Envelopes` | AHDSR envelopes |
| `Modulation` | Modulation system and pitch modulation |
| `DSP` | Envelope processing and signal work |
| `MusicPlayer` | Playlists, transitions, music channels |
| `MusicBasics` | Musical primitives |
| `Analysis` | Amplitude and velocity tracking |
| `Triggers` | Audio trigger components |
| `Variables` | Runtime variable assets |
| `AssetCreation` | Asset creation helpers |
| `Utilities` | Shared helpers, enums, attributes |

Editor tooling (custom inspectors and property drawers) lives alongside in `Editor/`.

## Installation

In Unity, open **Window → Package Manager → + → Install package from git URL…** and enter:

```
https://github.com/chrisofthelane/CLATR.git?path=Packages/com.christopherlane.clatr
```

To pin a specific release, append a tag (for example `#v2.0.0`). You can also add the
same URL directly to your project's `Packages/manifest.json` under `dependencies`.

### Manual install

If you would rather not use the Package Manager, download
`CLATR_AudioTools_v<version>.unitypackage` from this repository's **Releases** page
and import it with **Assets → Import Package → Custom Package…**. It installs to
`Assets/CLATR/`.

Pick one route or the other. Both install the same files with the same asset GUIDs,
so a project containing both gets duplicate types and will not compile — if you are
switching between them, delete the old copy first.

### Precompiled DLLs

For the library without its source, download
`CLATR_AudioTools_DLL_v<version>.unitypackage` from the **Releases** page and import
it the same way. It installs `CLATR.Runtime.dll`, `CLATR.Editor.dll` (with their
code hints) and the prefabs to `Assets/Plugins/CLATR/`. The same files are in the
repository under `Build/DLL/<version>/`.

Don't combine the DLLs with either source route. Unity also identifies components
in a DLL differently from components in source files, so a project that switches
between the DLLs and the source loses its component references. Upgrading from
one DLL release to the next keeps them.

### Either way

CLATR builds two assemblies: `CLATR.Runtime` (all platforms, auto-referenced) and
`CLATR.Editor` (editor only). Scripts in `Assets/` can use the `CLATR` namespace
without extra setup; if your code lives in its own assembly definition, add a
reference to `CLATR.Runtime`.

## Usage

### A sound in three steps

1. Add an `AudioSource` and **Add Component → CLATR → Samplers → Simple Sampler**
   to a GameObject.
2. Set the sampler's **Clip Source** to **AudioClip** and assign a clip.
3. Call it from a script:

```csharp
using CLATR;
using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] CLATRSampler creak;

    public void Open()  => creak.Play();
    public void Close() => creak.Stop();
}
```

### Going further

- **Variation:** set Random Volume, Random Pitch and Reverse Chance on the sampler,
  or assign a **Sampler Zone** asset to pick from several clips.
- **Overlapping one-shots:** use **Simple Pool Sampler** with a **Voice Pool** and
  `Prefabs/SimpleSamplerVoice.prefab`.
- **Shape and release:** add an **AHDSR Audio Envelope** next to the `AudioSource`
  and assign it as the sampler's Volume Envelope.
- **No code:** add a trigger such as **Trigger Sampler By Collision** or
  **Trigger Sampler By Velocity**, which call `Play`/`Stop` for you.
- **Music:** **Layered Music Player** for intensity-driven stems, **Music Playlist
  Player** for gapless track sequences.

The [user guide](Documentation/Guide.md) covers every component, scripting
examples, and the timing rules (DSP-scheduled playback, unscaled time, audio-thread
processing).

## Contributing

Contributions are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) — contributions
are accepted under the DCO, so commits need a `Signed-off-by` line.

## License

CLATR is released under the [MIT License](LICENSE) — free for commercial use,
including in closed-source games, with no obligation to open-source your own code.

The only requirement is attribution: the copyright notice and license text must be
included with copies or substantial portions of the software. In practice, keeping
the header comment at the top of the source files satisfies this.

"CLATR" (Chris Lane Audio Tool Repo) and "CL Audio Tools" are names of this project. The MIT license covers the
code, not the project name — see [Trademark](#trademark).

### Third-party content

CLATR has no third-party code dependencies. The bundled test audio in
`TestAssets/AudioFiles` (`PinkNoise.wav`, `WhiteNoise.wav`) was generated
procedurally for this project and is covered by the same MIT license.

### Trademark

The MIT license grants rights to the code. It does not grant rights to the CLATR
or CL Audio Tools names or branding. Forks and derivative works are welcome, but
please distribute them under a different name to avoid confusion about origin
and support.
