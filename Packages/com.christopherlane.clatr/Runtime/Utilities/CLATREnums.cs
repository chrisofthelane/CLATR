// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    public delegate void OnInitialize();
	public delegate void SamplerWillRequestPlay();
	public delegate void SamplerDidRequestPlay();
	public delegate void SamplerWillRequestStop();
	public delegate void SamplerDidRequestStop();
	public delegate void EnvelopeDidStop();
	public delegate void EnvelopeDidRestart();

    /// <summary>
    /// Whether a sampler modulation occurs only at each new play event, or continuously.
    /// </summary>
    public enum SamplerModulationType
	{
		Event,
        Continuous
	}

    /// <summary>
    /// Loop versus Oneshot playback modes for samplers.
    /// </summary>
	public enum PlaybackMode
    {
        Loop,
        OneShot
    }

    public enum FeatureMode
	{
		Simple,
        Advanced
	}

    public enum TransitionSource
	{
		None,
        Shared,
		LayerSpecific
	}

	public enum MusicalScales
    {
        Chromatic,
        Major,
        Minor,
        Pentatonic,
        Lydian,
        WholeTone,
        Octatonic,
        MajorChord,
        MinorChord,
        OpenPerfects,
        CUSTOM,
    }

	public enum LetteredGroup
    {
        None,
        A,
        B,
        C,
        D
    }

	public enum UpdateRate
    {
        Update,
        FixedUpdate
    }

    public enum MusicScenarioTag
	{
		None,
		Default,
		Intro,
		StartCountdown,
        MainA,
        MainB,
        MainC,
        MainD,
        ActionA,
        ActionB,
        ActionC,
        ActionD,
		StopCountdown,
        BossA,
        BossB,
        Win,
        Lose,
        Outro     
	}

	public enum FloatReferenceSelection
	{
		LocalFloat,
		FloatVariableAsset,
		FloatProcessor
	}

	public enum IntReferenceSelection
    {
        LocalInt,
        IntVariableAsset,
        IntProcessor
    }

	public enum AHDSREnvelopeState
    {
        Off,
        Attack,
        Hold,
        Decay,
        Sustain,
        Release
    };

	public enum EnvelopeInterpolationStyle
    {
	    Linear,
        FastExponential,
        CustomCurves
    }
}