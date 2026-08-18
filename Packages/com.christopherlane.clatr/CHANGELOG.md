# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `MultiLevelSampler` now has a serialized `intensity` field, the starting intensity
  used when Intensity Source is set to Manual. Its inspector already drew this field
  but the component never declared it, so the inspector threw when opened. It
  defaults to `100`, matching `IntensityRating`, so existing prefabs and scenes keep
  their current behaviour. Runtime changes still go through `SetIntensity()`.

### Fixed

- The `TriggerSamplerByFastDirectionChange` inspector no longer throws in
  Velocity Scaled mode. It drew "Output Start"/"End" sliders bound to top-level
  `outputMin`/`outputMax` fields the component never had. That range already lives
  inside its `inputFilter`, and `ScaledValueFilter`'s own drawer renders it as
  "Scaled Output Range", so the broken duplicates were removed rather than rebound.
- Sampler inspectors no longer throw a `NullReferenceException` when drawn.
  `CLATRSampler.masterVolume` and `masterPitch` were `protected` without
  `[SerializeField]`, so Unity did not serialize them and `FindProperty` returned
  null. This affected the inspectors for `AudioParticleEmitter`,
  `AudioParticlePooledEmitter`, `MultiLevelSampler`, `PolySampler`, `Sampler2D`,
  and `SimplePoolSampler`. Existing prefabs and scenes pick up the default of
  `1.0`, which is what they already used at runtime.

## [2.0.0] - 2026-08-11

Distribution and packaging release. No runtime behaviour changed — the major version
reflects the breaking change to how the library is consumed.

### Changed

- Restructured the library as a Unity package (UPM) installable by git URL. The
  library previously shipped as a `.unitypackage` and as precompiled DLLs.
- Runtime scripts now build into the `CLATR.Runtime` assembly and editor scripts
  into `CLATR.Editor`, replacing the single predefined `Assembly-CSharp`.

### Breaking

- Projects that keep their own code in an assembly definition must now add an
  explicit reference to `CLATR.Runtime`. Scripts in `Assets/` outside any assembly
  definition are unaffected, since `CLATR.Runtime` is auto-referenced.
- Installation is now by git URL rather than importing a `.unitypackage`. Remove any
  previously imported copy of the library from `Assets/` before installing the
  package, or the duplicate types will collide.

### Notes

- Script GUIDs were preserved through the restructure, so existing scenes and
  prefabs keep their component references.

## [1.6.1] - 2024-11-09

Last release published as a `.unitypackage` and DLL set. Release history prior to
the UPM restructure is recorded in the `DLL/` directory at the repository root.
