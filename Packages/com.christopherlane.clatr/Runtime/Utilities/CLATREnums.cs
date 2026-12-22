// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>Raised by a sampler once it has finished initializing and is ready to play.</summary>
    public delegate void OnInitialize();
	/// <summary>
	/// Raised just before a sampler schedules a play. Listeners can still add a start delay with <see cref="ISampler.AddEventStartDelay"/>.
	/// </summary>
	public delegate void SamplerWillRequestPlay();
	/// <summary>
	/// Raised after a sampler has scheduled a play. <see cref="ISampler.GetScheduledStart"/> holds the DSP time the note starts.
	/// </summary>
	public delegate void SamplerDidRequestPlay();
	/// <summary>
	/// Raised just before a sampler schedules a stop. Listeners can still add a stop delay with <see cref="ISampler.AddEventStopDelay"/>.
	/// </summary>
	public delegate void SamplerWillRequestStop();
	/// <summary>
	/// Raised after a sampler has scheduled a stop. <see cref="ISampler.GetScheduledStop"/> holds the DSP time playback stops.
	/// </summary>
	public delegate void SamplerDidRequestStop();
	/// <summary>Raised when an envelope finishes its release and turns off.</summary>
	public delegate void EnvelopeDidStop();
	/// <summary>Raised each time an envelope starts its attack.</summary>
	public delegate void EnvelopeDidRestart();

    /// <summary>
    /// Whether a sampler modulation occurs only at each new play event, or continuously.
    /// </summary>
    public enum SamplerModulationType
	{
		/// <summary>Read once, when each new note starts.</summary>
		Event,
        /// <summary>Applied continuously while notes play.</summary>
        Continuous
	}

    /// <summary>
    /// Loop versus Oneshot playback modes for samplers. Not used by CLATR's own components.
    /// </summary>
	public enum PlaybackMode
    {
        /// <summary>Plays in a loop.</summary>
        Loop,
        /// <summary>Plays once.</summary>
        OneShot
    }

    /// <summary>
    /// How many settings a music asset exposes: Simple uses one shared fade time, Advanced uses per-layer settings.
    /// </summary>
    public enum FeatureMode
	{
		/// <summary>One shared fade time for all layers.</summary>
		Simple,
        /// <summary>Per-layer fade times and settings.</summary>
        Advanced
	}

    /// <summary>Where a music layer gets its transition clips (start, stop, fade up, fade down) from.</summary>
    public enum TransitionSource
	{
		/// <summary>No transition clips.</summary>
		None,
        /// <summary>Use the transition clips shared by the whole music asset.</summary>
        Shared,
		/// <summary>Use this layer's own transition clips.</summary>
		LayerSpecific
	}

    /// <summary>Names of musical scales and chords. Not used by CLATR's own components.</summary>
	public enum MusicalScales
    {
        /// <summary>All twelve semitones.</summary>
        Chromatic,
        /// <summary>The major scale.</summary>
        Major,
        /// <summary>The minor scale.</summary>
        Minor,
        /// <summary>The pentatonic scale.</summary>
        Pentatonic,
        /// <summary>The Lydian mode.</summary>
        Lydian,
        /// <summary>The whole-tone scale.</summary>
        WholeTone,
        /// <summary>The octatonic (diminished) scale.</summary>
        Octatonic,
        /// <summary>The notes of a major chord.</summary>
        MajorChord,
        /// <summary>The notes of a minor chord.</summary>
        MinorChord,
        /// <summary>Open perfect intervals.</summary>
        OpenPerfects,
        /// <summary>A custom scale.</summary>
        CUSTOM,
    }

	/// <summary>
	/// A named group (A-D) that music layers can be assigned to, so their volume can be controlled together.
	/// </summary>
	public enum LetteredGroup
    {
        /// <summary>Not in a volume group.</summary>
        None,
        /// <summary>Volume group A.</summary>
        A,
        /// <summary>Volume group B.</summary>
        B,
        /// <summary>Volume group C.</summary>
        C,
        /// <summary>Volume group D.</summary>
        D
    }

	/// <summary>Which Unity update loop a component does its work in.</summary>
	public enum UpdateRate
    {
        /// <summary>Every rendered frame (Update).</summary>
        Update,
        /// <summary>Every physics step (FixedUpdate).</summary>
        FixedUpdate
    }

    /// <summary>
    /// Tags a music playlist entry with the game situation it is for, so a playlist can pick music by situation.
    /// </summary>
    public enum MusicScenarioTag
	{
		/// <summary>No scenario assigned.</summary>
		None,
		/// <summary>General-purpose music.</summary>
		Default,
		/// <summary>An introduction.</summary>
		Intro,
		/// <summary>A countdown before play starts.</summary>
		StartCountdown,
        /// <summary>Main gameplay music, variation A.</summary>
        MainA,
        /// <summary>Main gameplay music, variation B.</summary>
        MainB,
        /// <summary>Main gameplay music, variation C.</summary>
        MainC,
        /// <summary>Main gameplay music, variation D.</summary>
        MainD,
        /// <summary>Action or combat music, variation A.</summary>
        ActionA,
        /// <summary>Action or combat music, variation B.</summary>
        ActionB,
        /// <summary>Action or combat music, variation C.</summary>
        ActionC,
        /// <summary>Action or combat music, variation D.</summary>
        ActionD,
		/// <summary>A countdown before play ends.</summary>
		StopCountdown,
        /// <summary>Boss music, variation A.</summary>
        BossA,
        /// <summary>Boss music, variation B.</summary>
        BossB,
        /// <summary>A win.</summary>
        Win,
        /// <summary>A loss.</summary>
        Lose,
        /// <summary>An ending.</summary>
        Outro     
	}

	/// <summary>Where a <see cref="FloatReference"/> reads its value from.</summary>
	public enum FloatReferenceSelection
	{
		/// <summary>A value stored on the reference itself.</summary>
		LocalFloat,
		/// <summary>A shared <see cref="FloatVariable"/> asset.</summary>
		FloatVariableAsset,
		/// <summary>The output of a <see cref="FloatProcessor"/> component.</summary>
		FloatProcessor
	}

	/// <summary>Where an <see cref="IntReference"/> reads its value from.</summary>
	public enum IntReferenceSelection
    {
        /// <summary>A value stored on the reference itself.</summary>
        LocalInt,
        /// <summary>A shared <see cref="IntVariable"/> asset.</summary>
        IntVariableAsset,
        /// <summary>The output of an <see cref="IntProcessor"/> component.</summary>
        IntProcessor
    }

	/// <summary>The segment an AHDSR envelope is currently in.</summary>
	public enum AHDSREnvelopeState
    {
        /// <summary>Silent and idle.</summary>
        Off,
        /// <summary>Rising from the current level to the peak.</summary>
        Attack,
        /// <summary>Holding at the peak.</summary>
        Hold,
        /// <summary>Falling from the peak to the sustain level.</summary>
        Decay,
        /// <summary>Holding at the sustain level until stopped.</summary>
        Sustain,
        /// <summary>Falling to silence after a stop.</summary>
        Release
    };

	/// <summary>How an envelope moves between values during its attack, decay and release segments.</summary>
	public enum EnvelopeInterpolationStyle
    {
	    /// <summary>Straight-line ramps.</summary>
	    Linear,
        /// <summary>Built-in exponential ramps. These sound smoother for volume than linear ramps and need no curve setup.</summary>
        FastExponential,
        /// <summary>Ramps shaped by the envelope's attack, decay and release AnimationCurves.</summary>
        CustomCurves
    }
}