// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Base class for samplers that play through a single AudioSource on the same GameObject. Takes its starting volume and pitch from the AudioSource, and defers the AudioSource's Play On Awake until Start so modulators registered in other components' Awake apply to the first note.
	/// </summary>
	[RequireComponent(typeof(AudioSource))]
	public abstract class SingleAudioSourceSampler : CLATRSampler
	{
		/// <summary>The AudioSource on this GameObject. Set in Awake.</summary>
		protected AudioSource audioSource;
	    /// <summary>
	    /// Whether the AudioSource's Play On Awake was set. It is turned off in Awake and done in Start instead.
	    /// </summary>
	    protected bool playOnAwake;
    
	    /// <summary>
	    /// The clip for the next play: the AudioSource's clip, or one set with <see cref="LoadClip"/>.
	    /// </summary>
	    protected AudioClip clipToPlay;
		/// <summary>True when <see cref="LoadClip"/> set the next clip; cleared once it plays.</summary>
		protected bool clipOverride;
	
		/// <summary>Pitch modulators read once at the start of each play.</summary>
		protected FloatModulationDestination eventPitchModulators;
		/// <summary>Pitch modulators applied continuously.</summary>
		protected FloatModulationDestination pitchModulators;
		/// <summary>Volume modulators applied continuously.</summary>
		protected FloatModulationDestination volumeModulators;

		#region UnityEvents
		/// <summary>
		/// Sets up the modulators, reads the starting volume and pitch from the AudioSource, defers its Play On Awake to Start, and marks the sampler initialized. Overrides must call the base method.
		/// </summary>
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
        
	        /// <summary>The AudioSource this sampler plays through.</summary>
	        /// <returns>The AudioSource on this GameObject. Null before Awake.</returns>
	        public AudioSource AudioSource()
	        {
	            return audioSource;	
	        }
        
		#endregion
		#region Implementing CLATRSampler
		/// <summary>
		/// Sets the clip for the next play only. The next <see cref="ISampler.Play"/> uses it instead of choosing a clip from the configured source.
		/// </summary>
		/// <param name="clip">The clip to play next.</param>
		public override void LoadClip(AudioClip clip)
		{
			clipToPlay = clip;
			clipOverride = true;
		}

		/// <inheritdoc/>
		public override void RegisterEventPitchModulator(CLATRModulator<float> modulator)
	    {
	        eventPitchModulators.AddModulator(modulator);
	    }

	    /// <inheritdoc/>
	    public override void RegisterPitchModulator(CLATRModulator<float> modulator)
	    {
	        pitchModulators.AddModulator(modulator);
	    }

	    /// <inheritdoc/>
	    public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
	    {
	        volumeModulators.AddModulator(modulator);
	    }

	    /// <inheritdoc/>
	    public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
	    {
	        eventPitchModulators.RemoveModulator(modulator);
	    }

	    /// <inheritdoc/>
	    public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
	    {
	        pitchModulators.RemoveModulator(modulator);
	    }

	    /// <inheritdoc/>
	    public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
	    {
	        volumeModulators.RemoveModulator(modulator);
	    }

	    /// <inheritdoc/>
	    public override void SetPanPosition(float panning)
	    {
	        audioSource.panStereo = panning;
	    }

	    #endregion
	}
}
