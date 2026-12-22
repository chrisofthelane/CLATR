# CLATR User Guide

This guide covers the building blocks of CLATR (Chris Lane Audio Tool Repo), how they
fit together, and the timing rules that keep them sample-accurate. For
installation, see the [README](../README.md). For what changed between versions,
see the [CHANGELOG](../Packages/com.christopherlane.clatr/CHANGELOG.md).

Every component is under **Add Component → CLATR**. Every asset is under
**Assets → Create → CLATR**. All types live in the `CLATR` namespace.

- [Core ideas](#core-ideas)
- [Samplers](#samplers)
- [Sample content: zones and zone maps](#sample-content-zones-and-zone-maps)
- [Envelopes](#envelopes)
- [Modulation](#modulation)
- [Triggers](#triggers)
- [Music](#music)
- [Variables](#variables)
- [Scripting](#scripting)
- [Timing and threading](#timing-and-threading)
- [Component reference](#component-reference)

## Core ideas

CLATR is modular. Instead of one large audio component, you build a sound by
putting small components on a GameObject:

- A **sampler** decides what to play and when. It wraps one or more `AudioSource`s.
- An **envelope** shapes a note's volume over time (attack, hold, decay, sustain,
  release).
- **Modulators** feed changing values, such as speed, an envelope, or a float
  variable, into a sampler's pitch or volume or into a filter.
- **Triggers** call `Play` and `Stop` in response to game events: collisions,
  velocity, timers, floats, start or destroy.
- **Music players** sequence longer tracks, layers, playlists and transitions.

Most components look for their partners automatically. If a reference field (for
example a trigger's **Sampler**) is left empty, the component searches its own
GameObject, then its children, then its parent. Assign the field explicitly when
more than one candidate is nearby.

Most components also have an **Implementation Notes** text box. It does nothing at
runtime. Use it to note what that instance is for, which helps when an object
carries a stack of similar components.

### Intensity

Samplers and music players accept an integer **intensity** from 0 to 100 through
`SetIntensity(int)`. What intensity does depends on the component. It can select
zones in a zone map, enable music layers, scale volume, or move through a
playlist. Values are clamped to 0–100.

## Samplers

All samplers derive from `CLATRSampler` and share one interface:

| Member | Purpose |
| --- | --- |
| `Play(volumeScale, pitchScale, scheduledTime, randomClipPosition)` | Start a note. All arguments are optional. |
| `Stop(scheduledTime, releaseTimeOverride)` | Stop or release a note. All arguments are optional. |
| `LoadClip(AudioClip)` | Set the clip for the next note. |
| `SetIntensity(int)` | Set intensity, 0–100. |
| `SetMasterVolume`, `SetMasterPitch` | Base gain and pitch. |
| `SetVolumeVariation`, `SetPitchVariation`, `SetReverseChance`, `SetStartDelayRange` | Per-note randomisation. |
| `SetLoopMode(bool)`, `SetPanPosition(float)`, `SetStartPositionRange(min, max)` | Playback options. |
| `IsPlaying()`, `GetScheduledStart()`, `GetScheduledStop()` | State. |
| `samplerEventDispatcher` | `OnSamplerWillRequestPlay`/`DidRequestPlay`/`WillRequestStop`/`DidRequestStop` events. |

`scheduledTime` is a DSP time (`AudioSettings.dspTime`). Pass `0` to mean "now".
See [Timing and threading](#timing-and-threading).

### Which sampler to use

| Component | Use it for |
| --- | --- |
| **Simple Sampler** | One voice on one `AudioSource`: loops, engines, single hits. Supports envelopes, legato, and every clip source. |
| **Simple Pool Sampler** | Overlapping one-shots (footsteps, impacts, gunfire) through a `VoicePool`. Can play voices at the sampler, at a world position, or attached to another object. |
| **Sampler 2D** | Picks zones from a 2D zone map using two control values, X and Y. Each value is set manually or derived from the note's volume or pitch. |
| **Layered OneShot Sampler** | Plays several layers of a `LayeredOneShotAsset` together. Each layer has its own zone map, delay range, volume variation and optional intensity-to-volume curve. |
| **Audio Particle Emitter** / **Audio Particle Pooled Emitter** | Emits a stream of short sounds at a set rate, like a particle system for audio (rain, gravel, crackle). |
| **SyncedSamplersPlayer** | Starts and stops a group of samplers on the same DSP time. |

### Simple Sampler

**Simple Sampler** requires an `AudioSource` on the same GameObject. Its
**Clip Source** decides what it plays:

- **AudioSource** plays the clip already assigned to the `AudioSource`.
- **AudioClip** plays the sampler's own **Audio Clip** field.
- **SamplerZone** plays from a single [Sampler Zone](#sample-content-zones-and-zone-maps).
- **ZoneMap** picks a zone from a Sampler Zone Map using the **Zone Control
  Source**: an Int Reference, the intensity, or the note's volume or pitch.

To play on start, tick **Play On Awake** on the `AudioSource`. The sampler turns
that flag off on the `AudioSource` and plays the note itself in `Start`. Waiting
for `Start` means modulators that register in other components' `Awake` already
apply to the first note. As with `AudioSource`, the sampler plays again each time
the component is re-enabled.

To shape notes with an envelope, assign **Volume Envelope** (see
[Envelopes](#envelopes)). Tick **Envelope Stops Sampler** to stop the
`AudioSource` when the envelope's release ends.

**Legato Mode** controls what happens when `Play` is called while a note is still
sounding. The note can restart, or it can continue with a pitch or volume change
and an optional envelope or modulator retrigger.

### Simple Pool Sampler and Voice Pool

**Simple Pool Sampler** sends each note to the next free voice of a **Voice Pool**.
The pool needs a **Voice Prefab**; use `Prefabs/SimpleSamplerVoice.prefab` or your
own prefab with a CLATR sampler (such as Simple Sampler) and an `AudioSource`.
**Max Voices** is the polyphony. Voices are used in rotation, so once every voice
has played, the next note takes over the voice that played longest ago. Tick
**Stop Next Voice Early** to stop the next voice in line as soon as a note plays.
That gives its envelope time to release before the voice is reused.

**Play Location** controls where each voice sounds:

| Play Location | Where the voice sounds |
| --- | --- |
| Pool | On the pool's own voice objects. |
| SamplerPosition / SamplerObject | At, or attached to, the sampler. |
| WorldPosition | At the point given by `SetWorldPositionEmitter(Vector3)`. |
| EmittingObject | Attached to the object given by `SetEmitterObject(GameObject)`. |

Modulators registered on the sampler apply to every voice. This includes voices
the pool creates later, for example to replace a voice destroyed along with an
object it was attached to.

## Sample content: zones and zone maps

| Asset | Contents |
| --- | --- |
| **Sampler Zone** | A list of clips plus a selection mode (Cycle, Shuffle, Random, UpAndDown), a zone volume and pitch, and a playback mode (NonLooping, Looping, OneShotOnStart, OneShotOnStop). |
| **Sampler Zone Map** | A list of zones, each assigned to a 0–100 range. The sampler plays the zone whose range contains the control value. |
| **Sampler2D Zone Map** | Zones on a 2D grid, used by Sampler 2D. |
| **Layered OneShot Asset** | The layers played by Layered OneShot Sampler. |

The playback modes:

- **NonLooping** plays once. Stopping the sampler stops it.
- **Looping** loops until the sampler stops.
- **OneShotOnStart** plays once and always plays to its end, even if the sampler
  is stopped. The exception is Layered OneShot Sampler, which plays every sound on
  one AudioSource, so its `Stop` cuts these too.
- **OneShotOnStop** plays each time the sampler is stopped, instead of when it is
  played. Use it for a release sound, such as a door latch at the end of a creak
  or the tail of an engine. Simple Sampler has one AudioSource, so its stop clip
  replaces the current note at the stop time. The audio particle emitters don't
  support this mode and play the zone for every particle.

The zone map inspectors have buttons that spread the zones evenly across the
0–100 range (across X and Y for a Sampler2D Zone Map).

## Envelopes

An **AHDSR Audio Envelope** applies attack, hold, decay, sustain and release to the
audio on its GameObject. It processes audio in `OnAudioFilterRead`, so put it on
the same GameObject as the `AudioSource` it shapes. Point a sampler at it through
the sampler's **Volume Envelope** field.

The envelope settings can come from:

- **AHDSR Envelope Data**: an asset you can share between many sounds.
- **AHDSR Envelope Data Component**: settings stored on the GameObject.
- **Ranged AHDSR Envelope Data** (asset or component): each segment is a range,
  and a new value is rolled from it.

The envelope re-reads its data each time it starts. Edits to a shared asset
therefore take effect on the next note. A per-note release override, from
`Stop(…, releaseTimeOverride)` or `SetReleaseTimeOverride`, applies only to the
current note.

**Envelope to Sampler Mods** and **Envelope to Float Processor** run the same
AHDSR shape as a control signal instead of on the audio. Envelope to Sampler Mods
sweeps a sampler's pitch or volume, and by default it starts whenever that sampler
plays. Envelope to Float Processor drives any float input and is started from
script or a trigger with `StartEnvelope()`.

## Modulation

A modulator adds a value to a destination's pitch or volume. The modulators on
one destination are summed, then applied in the sampler's `LateUpdate`.
Modulators can therefore update in any order during `Update`.

| Component | Input → output |
| --- | --- |
| **Float to Sampler Mods** | Float → sampler pitch or volume. |
| **Float to VoicePool Mods** | Float → pool pitch or volume. |
| **Velocity To Sampler Mod** | Rigidbody or transform speed → pitch or volume. |
| **Float to / Velocity To LowPass, HighPass Filter Mod** | Float or speed → filter cutoff. |
| **Float to / Velocity To Smooth Fader** | Float or speed → a click-free volume fader. |
| **Musical Pitch Modulator** | Steps pitch through the intervals of an **Interval Set** (local, or a shared asset). Use it for melodic variation on repeated sounds. |
| **Float to Float / Float to Int / Int to Float Processing** | Converts and rescales values between components. |

Most inputs are a **Float Reference**. It can read a local value, a **Float
Variable** asset, or a float processor component such as **Float Tracker**,
**Lerping Float Smoother** or **Float to Float Processor**. The velocity
components read a **Velocity Tracker** instead. The **Input Filter** on most
modulators maps an input range to an output range, and can clamp or cull values
outside it and apply a curve.

**Lerping Float Smoother** smooths a jumpy value before it reaches a modulator.
Tick **Use Unscaled Time** to keep it smoothing while the game is paused.

## Triggers

| Component | Plays when |
| --- | --- |
| **Trigger Sampler By Collision** | A collision exceeds **Velocity Threshold**. In **OnEnter** mode it plays one shot per hit; in **Continuous** mode it plays while the contact lasts. Volume, pitch and filter can scale with impact speed. Requires a `Rigidbody`; add **Filter Collisions By Tag** to limit which objects count. |
| **Trigger Sampler By Velocity** | Speed crosses **Start Threshold**. It must fall below **Reset Threshold** before it can trigger again. Unless **Oneshot** is ticked, the sampler stops at that point. |
| **Trigger Sampler By Fast Direction Change** | The object changes direction sharply, for example swishes and whooshes. |
| **Trigger Sampler By Float** | A Float Reference crosses a start threshold. Like the velocity trigger, it re-arms (and, unless set to one-shots, stops) below a reset threshold. |
| **Trigger Sampler By Timer** | A fixed or random interval elapses. Can move the sound to a random position around the object each time. |
| **Trigger Envelope Sampler Mods By Float** | A float crosses a threshold; starts an Envelope to Sampler Mods. |
| **Musical Sampler Trigger** | `TriggerStart()` is called. Each call plays the sampler at the next pitch of an Interval Set. |
| **Play Sampler On Start Or Destroy** | The object starts, is enabled, or is disabled or destroyed. Plays and stops a sampler that already exists. |
| **Play Sound On Start Or Destroy** | The same events, but it spawns a voice object to play the sound, so the sound can outlive the object. Nothing is spawned while the application is quitting or the scene is unloading. |
| **Destroy After Playing Sampler** / **Destroy After Playing Sound** | Destroys the object once its sound finishes. For the sampler version, once the sampler has been asked to play, if it hasn't started within **Max Seconds To Wait For Play** of its scheduled start, the object is destroyed anyway. |

## Music

| Component or asset | Purpose |
| --- | --- |
| **Simple Music Player** | Plays one clip on an `AudioSource`, with scheduled start and stop. |
| **Sampler Music Player** | Plays a clip through any CLATR sampler. |
| **Layered Music Player** + **Layered Music Asset** | Stems that start together and fade in or out by intensity. |
| **Music Playlist Player** + **Music Playlist Asset** | A sequence of tracks with scheduled, gapless hand-offs. |
| **Music Transitions Player** + **Music Transitions Asset** | Stingers and transition clips played when layers or tracks change. |

All music players share `Play(scheduledTime)`, `Stop(scheduledTime,
releaseTimeOverride)`, `SetVolume`, `GetVolume`, `SetIntensity` and
`ResetPlayer`. The transport buttons in their inspectors work in Play Mode only.

### Layered music

In a **Layered Music Asset**, each layer has a clip, a playback mode, and one or
more **intensity ranges** in which it is audible. It can also scale its volume
across a range with a curve. All layers start on the same DSP time and stay in
sync. Changing the intensity fades layers in and out instead of restarting them.
Layers can also belong to lettered volume groups, set with `SetGroupVolume`.

The player builds one playback channel per layer from **Playback Channel Prefab**
(`Prefabs/MusicChannelPrefab.prefab`, or `MusicChannelPrefab_noTransitions.prefab`
if you don't use transitions).

`LayeredMusicPlayer` has two kinds of `Play` and `Stop` overloads:

```csharp
music.Stop();             // fades out over the asset's configured fade time
music.Stop(0f);           // the float overload: cut immediately
music.Stop(3f);           // fade out over 3 seconds
music.Stop(dspTime, 0);   // the double overload: stop at dspTime with the configured fade
```

C# picks the overload by argument type. A `float` (such as `3f`) is a fade time; a
`double` is a DSP time. Use the `f` suffix to make the intent clear.

### Playlists

A **Music Playlist Asset** is a list of entries. Each entry has a clip, a looping
flag, a BPM, a volume, and a **scenario tag**. **Music Playlist Player** options:

- **Track Selection Mode**: follow the playlist's cycle mode, pick by tag, or pick
  manually (`ManualPlaylistIndex`).
- **Track End Behavior**: loop the current track, progress to the next, or stop
  after one play.
- **Intensity Destination**: what `SetIntensity` drives. It can drive volume, the
  playlist position, a float or int variable, or nothing.
- **Change Lookahead Time**: how early, before a track ends, the next track is
  prepared and scheduled. Raise it if hand-offs click on slower devices.

From script, use `PlayByScenarioTag(tag)`, `PlayByPlaylistEntryName(name)`,
`QueueNextTrack()`, `LoadPlaylist(asset)` and `StopAll()`.

## Variables

Variables are ScriptableObject assets that several components can share, such as
a "Music Volume" slider read by every music player.

| Asset | Purpose |
| --- | --- |
| **Basic Float Variable** / **Basic Int Variable** | A shared value. |
| **Ranged Float Variable** / **Ranged Int Variable** | A shared value with a min and max. |
| **Volume Control Variable** | A volume. `Value` is linear gain (0–1); `Decibels` is the same volume in dB. The minimum, -80 dB, is silence (`Value` 0). `OnValueChanged` fires when either changes. |

Add **Shared Volume Control** to an `AudioSource`'s GameObject to apply one or more
Volume Control Variables to it. This builds a mixer-like bus without an
`AudioMixer`.

```csharp
musicVolume.Value = 0.5f;        // linear gain
musicVolume.Decibels = -6f;      // the same thing in dB
```

> **Changed after 2.0.0:** `Value` used to expect decibels when set. Scripts that
> set it in dB should switch to `Decibels`.

## Scripting

### Play a one-shot

```csharp
using CLATR;
using UnityEngine;

public class Footsteps : MonoBehaviour
{
    [SerializeField] CLATRSampler sampler;   // e.g. a Simple Pool Sampler

    // Called from an animation event.
    public void Step(float weight)
    {
        sampler.Play(volumeScale: Mathf.Lerp(0.6f, 1f, weight));
    }
}
```

### Hold and release a loop

```csharp
sampler.SetLoopMode(true);
sampler.Play();                              // attack → sustain
// …later…
sampler.Stop(releaseTimeOverride: 1.5f);     // release over 1.5 s for this note only
```

### Start two things on the same sample

```csharp
double start = AudioSettings.dspTime + 0.1;  // leave headroom for scheduling
drums.Play(scheduledTime: start);
bass.Play(scheduledTime: start);
```

### Drive a sampler from your own value

Use **Float to Sampler Mods** with a **Float Variable** input, and set the
variable from code:

```csharp
[SerializeField] FloatVariable engineRpm;
void Update() => engineRpm.Value = car.Rpm;
```

### React to sampler events

```csharp
sampler.samplerEventDispatcher.OnSamplerDidRequestStop += OnStopped;
```

Subscribe in `OnEnable` and unsubscribe in `OnDisable`.

## Timing and threading

**DSP time.** `scheduledTime` arguments are on the audio clock
(`AudioSettings.dspTime`), not `Time.time`. Use `0` for "as soon as possible". To
line up several sounds, schedule them all for the same DSP time a little in the
future. 50–100 ms is a safe margin.

**Unscaled time.** Timers that line up with scheduled audio use real time, not
scaled game time. These include envelope segments, stop and release delays, and
music fades. Setting `Time.timeScale = 0` therefore does not freeze a release
while the audio keeps playing. To pause audio as well, use
`AudioListener.pause` or pause the sources themselves. Audio particle emission
rates deliberately use scaled time, so they slow down with the game.

**Audio thread.** AHDSR Audio Envelope, Smooth Volume Fader and Shared Volume
Control process samples in `OnAudioFilterRead`, which runs on Unity's audio
thread. Change them only through their public methods. Don't change their data
assets from a background thread.

**Initialization.** Samplers raise `OnSamplerInitialized` when they are ready.
Components that register modulators wait for that event, so you can add them in
any order.

## Component reference

### Components (Add Component → CLATR)

| Menu | Components |
| --- | --- |
| Samplers | Simple Sampler, Simple Pool Sampler, Sampler 2D, Layered OneShot Sampler, Audio Particle Emitter, Audio Particle Pooled Emitter, SyncedSamplersPlayer |
| Envelopes | AHDSR Audio Envelope, AHDSR Envelope Data Component, Ranged AHDSR Envelope Data Component |
| Modulation | Envelope to Float Processor, Envelope to Sampler Mods, Float to Float Processor, Float to Int Processor, Int to Float Processing, Float to Sampler Mods, Float to VoicePool Mods, Float to Smooth Fader, Float to LowPass/HighPass Filter Mod, Velocity To Sampler Mod, Velocity To Smooth Fader, Velocity to LowPass/HighPass Filter Mod, Musical Pitch Modulator |
| Analysis | Amplitude Tracker, Float Tracker, Lerping Float Smoother, Pitch Tracker, Velocity Tracker |
| Triggers | Trigger Sampler By Collision, Trigger Sampler By Velocity, Trigger Sampler By Fast Collision Change, Trigger Sampler By Float, Trigger Sampler By Timer, Trigger Envelope Sampler Mods By Float, Musical Sampler Trigger, Play Sampler On Start Or Destroy, Play Sound On Start Or Destroy, Destroy After Playing Sampler, Destroy After Playing Sound |
| Music | Simple Music Player, Sampler Music Player, Layered Music Player, Music Playlist Player, Music Transitions Player |
| Volume | Shared Volume Control, SmoothVolumeFader |
| Utility | Filter Collisions By Tag |

### Assets (Assets → Create → CLATR)

| Menu | Assets |
| --- | --- |
| Sampler | Sampler Zone, Sampler Zone Map, Sampler2D Zone Map, Layered OneShot Asset |
| Envelopes | AHDSR Envelope Data, Ranged AHDSR Envelope Data |
| Music | Layered Music Asset, Music Playlist Asset, Music Transitions Asset |
| MusicBasics | Interval Set |
| Variables | Basic Float Variable, Basic Int Variable, Ranged Float Variable, Ranged Int Variable, Volume Control Variable |

### Prefabs (`Packages/com.christopherlane.clatr/Prefabs`)

| Prefab | Use |
| --- | --- |
| `SimpleSamplerVoice` | Voice prefab for a Voice Pool. |
| `MusicChannelPrefab` / `MusicChannelPrefab_noTransitions` | Playback channel for Layered Music Player. |
| `TransitionsPlayerPrefab` | A ready-made Music Transitions Player. |
| `BasicPolySamplerVoice` | Legacy voice prefab from the removed Poly Sampler. Prefer `SimpleSamplerVoice`. |
