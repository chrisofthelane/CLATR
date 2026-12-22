# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.0.0] - 2026-12-22

Packaging and review release. CLATR is now a Unity package (UPM) installed by git
URL, and this release also fixes many bugs, removes deprecated components, adds doc
comments for the whole public API, a user guide, automated tests and precompiled
DLL builds. Read **Breaking** before upgrading.

### Breaking

- CLATR now requires Unity 6000.3 or later (it was 6000.0). 6000.3 is the oldest
  Unity line whose Apple silicon Editor runs without Rosetta 2, so it is the oldest
  one the package is built and tested on.
- Projects that keep their own code in an assembly definition must now add an
  explicit reference to `CLATR.Runtime`. Scripts in `Assets/` outside any assembly
  definition are unaffected, since `CLATR.Runtime` is auto-referenced.
- The main installation route is now the Package Manager, by git URL. Remove any
  previously imported copy of the library from `Assets/` before installing the
  package, or the duplicate types will collide. A source `.unitypackage` and a
  precompiled DLL `.unitypackage` are also attached to each release.
- The precompiled DLLs are now built by `Tools/build_dlls.py` and have new, fixed
  GUIDs. Projects that used the DLLs from earlier versions lose their CLATR
  component references when they switch to these.
- `VolumeControlVariable.Value` is now linear gain in both directions. Before, the
  getter returned linear gain but the setter expected decibels, so
  `v.Value = v.Value` changed the volume. Code that set `Value` in decibels must
  now use the new `Decibels` property instead. The Inspector minimum of -80 dB now
  means silence: `Value` reads 0 there, and `Value = 0` stores -80 dB.
- `LayeredMusicPlayer.Stop(double scheduledTime, float releaseTimeOverride = 0)`
  now treats a release time of `0` as "use the configured fade" instead of a hard
  cut, so `Stop()` fades out as the asset specifies. Call `Stop(0f)` (the
  `float fadeTime` overload) to cut immediately.
- Play-on-awake on `SimpleSampler` and `LayeredOneShotSampler` now waits for
  `Start`, so modulators registered in other components' `Awake` apply to the
  first note. Like `AudioSource.playOnAwake`, it also plays again each time the
  component is re-enabled. If something calls `Play` before `Start` (for example
  code that plays a voice right after instantiating it), that play is kept and
  play-on-awake is skipped.
- Envelope segment timers, sampler stop, release, and attack delays, and music
  fades now run on unscaled (real) time, matching the DSP clock they schedule
  against. Pausing with `Time.timeScale = 0` no longer freezes a note's release
  while its audio keeps playing. `EnvelopeToFloatProcessing` now does the same,
  like `EnvelopeToSamplerMods`.
- `SingleAudioSourceSampler`, `SyncedSamplersPlayer` and `CLATRStatics` moved from
  the global namespace into `CLATR`, like every other CLATR type. Scripts that use
  them need `using CLATR;`. Script GUIDs are unchanged, so scenes and prefabs keep
  their references.
- `SimpleMusicPlayer` and `SamplerMusicPlayer` now turn intensity into volume
  through the same curve as `MusicPlaylistPlayer`
  (`CLMath.NormalizedFloatToVolumeCurve`) instead of linearly. Intensities 0 and
  100 are unchanged, but the ones in between are quieter (50 plays at about 31%
  instead of 50%).
- `CLATREditorTools`: parameters that were ignored are gone.
  `ShowArrayWithRemovableItems` loses `countName` (its second parameter),
  `ShowCompactArray` loses `itemLabel`, and `PercentageSlider` and
  `DrawerPercentageSlider` lose `roundingString`. `ShowCompactArray` now uses
  `countName` as the size field's label.

### Removed

- The deprecated `MultiLevelSampler`, `PolySampler`, and `SimpleZoneSampler`
  components and their inspectors. Use `SimplePoolSampler` (polyphony and zone
  maps) or `SimpleSampler` (single voice, zone maps through its Zone Map clip
  source) instead.
- The deprecated `CLATRSoundBank` type and its drawer. Use `SamplerZone` assets.

### Added

- `VolumeControlVariable.Decibels`, for getting and setting the volume in dB.
- `Tools/build_dlls.py` builds precompiled `CLATR.Runtime.dll` and
  `CLATR.Editor.dll`, with their doc-comment `.xml` files, the prefabs and a
  `.unitypackage`. `Tools/release.py --dlls` runs it as part of a release. By
  default it compiles with the newest installed Editor of the oldest supported
  Unity line (6000.3).
- The built `.unitypackage` files and DLLs in `Build/` are now committed. Both
  builders give byte-identical files when nothing has changed, so a rebuild doesn't
  show up as a change.
- `SimpleSampler` and `LayeredOneShotSampler` play sampler zones set to
  OneShotOnStop when they are stopped. `SimpleSampler` has one AudioSource, so its
  stop clip replaces the current note at the stop time. A `SimpleSampler` whose
  single zone is set to OneShotOnStop no longer plays that zone on `Play`.
- `SamplerZone.IsOneShotOnStart()` and `PlaysOnStop()`, and
  `ZoneIsOneShotOnStart()` on the zone sample loaders.
- `LerpingFloatSmoother.useUnscaledTime`, to keep smoothing while the game is
  paused.
- `DestroyAfterPlayingSampler.maxSecondsToWaitForPlay` (default 5 s). If the
  sampler was asked to play but never starts, the object is destroyed instead of
  living forever. The wait only begins once a play has been requested and its
  scheduled start has passed, so samplers waiting for gameplay and deliberately
  delayed sounds are not affected.
- `VoicePool.OnVoiceCreated`, raised for every voice the pool creates.
- `AudioEnvelopeBase.CancelPendingStop()`, to take back a delayed envelope stop.
- `AHDSREnvelopeProcessor.GetAttackHoldDecayTime()` and `GetSustainAmount()`.
- Automated tests in `Tests/` (EditMode and PlayMode, Unity Test Framework). They
  cover the math helpers, value filters, cyclers, interval parsing, the volume
  control variable, the envelope modulation processor, the volume fader's audio
  hand-off and voice pool voice management. They compile only in projects that
  list the package under `testables`.

### Fixed

Samplers

- The `BasicPolySamplerVoice` and `MusicChannelPrefab` prefabs had two missing
  scripts each: their volume envelope (`AHDSRAudioEnvelope`) and its envelope data
  (`AHDSREnvelopeDataComponent`) pointed at old script IDs. They now point at the
  current scripts, with their saved settings intact.
- `SimpleSampler` played reversed notes from the wrong end of the clip, because
  the start position was computed before the playback direction was known.
- `SimpleSampler` notes that were scheduled to stop and then retriggered with
  legato stopped at the old scheduled end time. Legato retriggers now clear the
  pending end and restart a releasing envelope.
- A newer `Play` or `Stop` on `SimpleSampler` and `AHDSRAudioEnvelope` now cancels
  stale delayed starts, stops, and releases, which before could stop a fresh note.
- `SimpleSampler.CancelPendingStopRequests` no longer logs a Unity warning when the
  sampler has no clip loaded.
- `SimplePoolSampler.PlayOnObject` passed `randomClipPosition` into the
  `worldPositionStays` parameter. Its modulators now also reach voices created
  after registration.
- `SimplePoolSampler` with a stop zone stops the other playing voices before it
  plays the stop clip, no longer plays a play-zone clip on stop, plays the stop
  clip once even when the play zone loops, and plays nothing (rather than the
  previous clip) when the stop zone has no samples.
- `SimplePoolSampler` and `Sampler2D` apply "override prefab settings" to voices
  the pool creates later, and to a pool assigned with `SetVoicePool`.
- `VoicePool` builds its voices on demand if `Play` runs before `Awake`, replaces
  voices that were destroyed (for example along with an object they were attached
  to), and cleans up voices parented elsewhere when it is destroyed. `Voices()`
  now returns only live voices and never creates objects, and the pool creates
  no voices while a scene unloads or the application quits.
- `SimplePoolSampler.CancelPendingStopRequests` and the same method on `Sampler2D`
  only revive the voices their last `Stop` stopped, instead of every voice
  (which brought back notes released earlier).
- `Sampler2D` override clips now respect the loop mode, and `randomClipPosition`
  is forwarded to the voice.
- `LayeredOneShotSampler`: `Play(int)` uses the given intensity, `Stop` cancels
  layers that are still waiting on their delay, and delayed layers keep the
  pitch of the event that started them.
- `SyncedSamplersPlayer` reports its scheduled start and stop times, includes
  external event delays, tolerates destroyed samplers in its list, no longer
  cancels its own initialization when stopped early, and cancels a pending
  play-on-awake when the component is disabled. `IsPlaying()` now reports whether
  any of its samplers is playing (it always returned false).
- `AudioParticleEmitter` and `AudioParticlePooledEmitter` no longer run two
  emission loops at once after a quick stop and start, no longer require a
  sampler zone for zone volume and pitch, and no longer send duplicate
  play and stop events. `DidRequestStop` is sent once, when the stop is
  requested, so listeners can schedule a release ahead of it. The pooled
  emitter's lifespan now counts from the scheduled start.
- `AudioParticleEmitter` and `AudioParticlePooledEmitter` now apply continuous
  pitch modulators (before, they were registered but never applied), and volume
  modulators keep applying while particles play instead of being read once at
  spawn. The pooled emitter passes them to its voice pool, so they apply to every
  voice in that pool. The emitters' start delay (an override prefab setting) now
  delays each particle; before, it had no effect. A PlayTimeInSeconds lifespan
  counts from the delayed start.
- Pooled particles at Emitter Position or World Position with no collection
  object stay where they were placed; before, they were moved when re-parented
  under the pool.
- Parent To Other with no transform set now logs a warning (once per emitter) and
  doesn't attach the particle to anything. Before, the pooled emitter threw an
  exception in that case.

Envelopes and modulation

- `AHDSRAudioEnvelope` and the envelope processors re-read their envelope data on
  every start, so edits to a shared envelope asset take effect and a per-note
  release override no longer leaks into the shared asset or the next note.
- `SetReleaseTimeOverride` during the release segment now retimes that release.
- `AHDSRAudioEnvelope.DoesNotSustain()` and `AttackHoldDecayTime()` report the
  values the envelope is actually using, and `SetAttack`/`SetHold`/`SetDecay`/
  `SetSustain`/`SetRelease` no longer throw when no envelope data is assigned.
- `EnvelopeToSamplerMods`: a stop now cancels a delayed start that has not
  happened yet.
- `MusicalPitchModulator` in local mode now applies its transposition.
- `FloatToHPFilterMod` and `FloatToLPFilterMod` no longer override the clamp
  setting chosen in the inspector.
- `LerpingFloatSmoother.SetTarget` respects its input filter. A value rejected only
  as a repeat still counts as held input, so the smoother does not head home while
  the input is held, and returns to a held value it was leaving.
- `SmoothVolumeFader` hands each new fade to the audio thread in one atomic step
  (it could previously see a half-updated fade and click), and jumps straight to
  the target when the fade is shorter than one sample.
- `AHDSRAudioEnvelope`: a delayed stop cancels a delayed start due at or after it.
  Disabling the component stops its pending timers instead of letting them act
  on a later note, and deactivating its GameObject resets it so the next note
  attacks from silence. Start and stop delays now also work while only the
  component is disabled.
- `SimpleSampler`: a note scheduled to stop after its delayed start now plays and
  releases normally, a legato retrigger cancels the envelope's pending stop, an
  aborted synced play no longer changes the pitch of the note already playing, and
  the previous note's envelope finishing can no longer cancel a new note that is
  waiting on a delayed start. A stop that comes before a pending note starts
  cancels that note cleanly.
- `AudioParticleEmitter` and `AudioParticlePooledEmitter` can play override clips
  without a sampler zone, and `SetSamplerZone(null)` no longer throws.
- `EnvelopeToFloatProcessing` remaps from 0 to the envelope's `MaxValue()`, like
  `EnvelopeToSamplerMods`. Before, it used `Peak()`, so a ranged envelope reached
  the output end on every note. The value written when the envelope ends is now
  remapped too (it used to jump to the raw envelope value). With no envelope data
  it disables itself with a warning instead of throwing.
- `ControlEnvelope` holds `releaseEndValue` after its release, instead of jumping
  to 0.
- `RangedAHDSREnvelopeData.SetBaseEnvelopeData` no longer logs "no data".
- `EnvelopeToSamplerMods` in FixedUpdate mode now uses real time, like Update mode.

Music

- `LayeredMusicPlayer` skips layers with no clip, falls back to the standard
  channel prefab when no ambisonic prefab is assigned, and fully destroys old
  channels on `LoadMusic`. Old channels that are still sounding (a fade-out
  from `Stop()`, or a OneShotOnStop layer) are kept until they go quiet.
- `PlaybackChannel` finds transition players on child objects, never destroys its
  own channel object when removing a transitions player, and a new fade cancels
  any pending scheduled fade or post-fade stop.
- `MusicPlaylistPlayer`: Stop After Playing now plays exactly once,
  `PlayByScenarioTag` no longer skips a track when nothing is playing,
  track length uses the clip's own sample rate, Playlist Position intensity is
  clamped to the playlist, and an empty or missing playlist no longer throws.
- `SimpleMusicPlayer` applies `SetVolume` and `SetIntensity` immediately, honours
  a scheduled `Stop` time (a later `Play` cancels it), and no longer treats the
  default scheduled time of 0 as a sync point.
- `SamplerMusicPlayer` reloads its clip before each play and recomputes volume
  on `SetVolume`.
- `MusicTransitionsPlayer` uses the transitions asset's Clip Cycle Mode. Before, it
  always cycled in order. The default, Cycle, behaves as before.
- Intensity above 100 or below 0 no longer pushes music player volume outside 0–1.

Utilities and triggers

- `TimeSignature` presets had duplicate ids.
- `IntervalSet` parsing tolerates extra whitespace and skips invalid entries
  instead of throwing. `SharedIntervalSet` returns 0 when it has no intervals.
- `CLMathWindowedAverage` clamps its window size and resets correctly.
- `CLMath.ScaleValue` and `ApplyPowerCurveToRange` with a power curve no longer
  return NaN for negative ranges with fractional powers. Results are unchanged
  wherever they were previously defined.
- Cyclers with a count of zero no longer throw.
- Repeated-value filters no longer treat the first input as a repeat of `0`.
- `CLATRRuntimeTools.FindNearbyInstanceOfClass` treats destroyed Unity objects as
  missing.
- `PlaySoundOnStartOrDestroy` no longer spawns objects while the application is
  quitting or a scene is unloading, and its 2D option now applies on the sampler
  path.
- `DestroyAfterPlayingSampler` finds its sampler in `Start`, after the sampler has
  initialized.
- `SamplerZoneMap` and `Sampler2DZoneMap` distribute commands no longer throw on
  an empty map.
- `PitchTracker` clamps its frequency bins and resets its output when stopped.

Editor

- The `TriggerSamplerByFastDirectionChange` inspector no longer throws in
  Velocity Scaled mode. It drew "Output Start"/"End" sliders bound to top-level
  `outputMin`/`outputMax` fields the component never had. That range already lives
  inside its `inputFilter`, and `ScaledValueFilter`'s own drawer renders it as
  "Scaled Output Range", so the broken duplicates were removed rather than rebound.
- Sampler inspectors no longer throw a `NullReferenceException` when drawn.
  `CLATRSampler.masterVolume` and `masterPitch` were `protected` without
  `[SerializeField]`, so Unity did not serialize them and `FindProperty` returned
  null. This affected the inspectors for `AudioParticleEmitter`,
  `AudioParticlePooledEmitter`, `Sampler2D`, and `SimplePoolSampler`. Existing
  prefabs and scenes pick up the default of `1.0`, which is what they already used
  at runtime.
- The ranged AHDSR envelope drawer finds its data when it is stored as a sibling
  `envelopeData` field.
- Percentage sliders respect a non-zero minimum.
- Music player transport buttons are disabled outside Play Mode, where they had
  no effect.

### Changed

- Restructured the library as a Unity package (UPM) installable by git URL. The
  library previously shipped only as a `.unitypackage` and as precompiled DLLs.
- Runtime scripts now build into the `CLATR.Runtime` assembly and editor scripts
  into `CLATR.Editor`, replacing the single predefined `Assembly-CSharp`.
- Sampler zones set to OneShotOnStart now play to their end when the sampler is
  stopped. Before, they behaved like NonLooping. `SimpleSampler`,
  `SimplePoolSampler` and `Sampler2D` leave these notes playing on `Stop`.
  `LayeredOneShotSampler` plays everything on one AudioSource, so its `Stop` still
  cuts them. The audio particle emitters never cut particles on `Stop`.
- Documentation and contributor guides point to GitHub (`main` branch, Releases
  page) instead of the old Bitbucket repository.
- `Tools/release.py` targets `main` and rejects malformed `--date` values.

### Notes

- Script GUIDs were preserved through the restructure, so existing scenes and
  prefabs keep their component references.

## [1.6.1] - 2024-11-09

Last release published as a `.unitypackage` and DLL set, before the UPM
restructure. Earlier release history was not carried over to this repository.
