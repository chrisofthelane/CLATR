// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using CLATR;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public abstract class SingleAudioSourceSampler : CLATRSampler
{
	protected AudioSource audioSource;
    protected bool playOnAwake;
    
    protected AudioClip clipToPlay;
	protected bool clipOverride;
	
	protected FloatModulationDestination eventPitchModulators;
	protected FloatModulationDestination pitchModulators;
	protected FloatModulationDestination volumeModulators;

	#region UnityEvents
	protected virtual void Awake()
	{
		samplerEventDispatcher = new SamplerEventDispatcher();
		audioSource = GetComponent<AudioSource>();
		clipToPlay = audioSource.clip;

		eventPitchModulators = new FloatModulationDestination();
		pitchModulators = new FloatModulationDestination();
		volumeModulators = new FloatModulationDestination();
			         
		//Get the current volume & pitch from the AudioSource
		masterVolume = audioSource.volume;
		masterPitch = audioSource.pitch;

		//Store the play on awake request, but actually execute on Start, to allow outside modulators to be connected during Awake
		if (audioSource.playOnAwake)
		{
			playOnAwake = true;
			audioSource.playOnAwake = false;
			audioSource.Stop();            
		}

		isInitialized = true;
		SendOnSamplerInitialized();
	}
	
	#endregion
	
	#region PublicInterface
        
        public AudioSource AudioSource()
        {
            return audioSource;	
        }
        
	#endregion
	#region Implementing CLATRSampler
	public override void LoadClip(AudioClip clip)
	{
		clipToPlay = clip;
		clipOverride = true;
	}

	public override void RegisterEventPitchModulator(CLATRModulator<float> modulator)
    {
        eventPitchModulators.AddModulator(modulator);
    }

    public override void RegisterPitchModulator(CLATRModulator<float> modulator)
    {
        pitchModulators.AddModulator(modulator);
    }

    public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
    {
        volumeModulators.AddModulator(modulator);
    }

    public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
    {
        eventPitchModulators.RemoveModulator(modulator);
    }

    public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
    {
        pitchModulators.RemoveModulator(modulator);
    }

    public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
    {
        volumeModulators.RemoveModulator(modulator);
    }

    public override void SetPanPosition(float panning)
    {
        audioSource.panStereo = panning;
    }

    #endregion
}
