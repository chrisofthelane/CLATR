// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Base class for CLATR sampler components. Holds the settings every sampler shares (per-note volume, pitch, reverse and start-delay variation, base volume and pitch) and implements <see cref="ISampler"/>.
	/// </summary>
	public abstract class CLATRSampler : MonoBehaviour, ISampler, IEventPitchModulationDestination, IPitchModulationDestination, IVolumeModulationDestination
	{
        /// <summary>
        /// Raised once the sampler has finished initializing (at the end of Awake). Components that register modulators with the sampler wait for this. Check <see cref="IsInitialized"/> first: if the sampler is already initialized, the event will not be raised again.
        /// </summary>
        public event OnInitialize OnSamplerInitialized;
        //Runtime-only: holds event delegates, which Unity cannot serialize. Assigned in the subclass Awake().
        /// <summary>
        /// Events raised around each play and stop request. Created in Awake, so it is null before then.
        /// </summary>
        [System.NonSerialized]
        public SamplerEventDispatcher samplerEventDispatcher;
        /// <summary>DSP time of the most recent scheduled start. Returned by <see cref="GetScheduledStart"/>.</summary>
        protected double currentScheduledStart;
		/// <summary>DSP time of the most recent scheduled stop. Returned by <see cref="GetScheduledStop"/>.</summary>
		protected double currentScheduledStop;
		/// <summary>
		/// Extra start delay added by listeners through <see cref="AddEventStartDelay"/> for the current play request.
		/// </summary>
		protected float externalEventStartDelay;
		/// <summary>
		/// Extra stop delay added by listeners through <see cref="AddEventStopDelay"/> for the current stop request.
		/// </summary>
		protected float externalEventStopDelay;
		/// <summary>The current intensity, set by <see cref="SetIntensity"/>.</summary>
		protected IntensityRating intensityRating = new IntensityRating();
        /// <summary>Backing field for <see cref="IsInitialized"/>. Subclasses set it once they are ready.</summary>
        protected bool isInitialized;
        
        /// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        protected string implementationNotes;      

        /// <summary>
        /// Set amount of random volume variation of the sampler.
        /// </summary>
        [Range(0.0f, 1.0f)]
        public float randomVolume;

        /// <summary>
        /// Set amount of random pitch variation of the sampler.
        /// </summary>
        [Range(0.0f, 1.0f)]
        public float randomPitch;

        /// <summary>
        /// Set the chances of playing a sound in reverse.
        /// </summary>
        [Range(0.0f, 1.0f)]
        public float reverseChance;

        /// <summary>
        /// The minimum time in seconds to wait to start playing the sound when triggered.
        /// </summary>
        public float minStartDelay;

        /// <summary>
        /// The maximum time in seconds to wait to start playing the sound when triggered.
        /// </summary>
        public float maxStartDelay;

        /// <summary>
        /// Overall volume applied to the played sound. Serialized so sampler
        /// inspectors can expose it as a prefab override.
        /// </summary>
        [SerializeField] protected float masterVolume = 1.0f;

        /// <summary>
        /// Overall pitch applied to the played sound. Serialized so sampler
        /// inspectors can expose it as a prefab override.
        /// </summary>
        [SerializeField] protected float masterPitch = 1.0f;
        /// <summary>Backing field for <see cref="IsPlaying"/>.</summary>
        protected bool isPlaying;
        
        /// <summary>True once the sampler has finished initializing and can accept play and stop requests.</summary>
        public bool IsInitialized { get { return isInitialized; } }
        
        /// <inheritdoc/>
        public virtual GameObject GetGameObject()
        {
	        return gameObject;
        }
        /// <inheritdoc/>
        public virtual bool IsPlaying() { return isPlaying; }
        /// <inheritdoc/>
        public virtual void SetMasterPitch(float pitch) { masterPitch = pitch; }
        /// <inheritdoc/>
        public virtual void SetMasterVolume(float volume) { masterVolume = volume; }
		/// <inheritdoc/>
		public virtual void SetVolumeVariation(float amount) { randomVolume = amount; }
		/// <inheritdoc/>
		public virtual void SetPitchVariation(float amount) { randomPitch = amount; }
		/// <inheritdoc/>
		public virtual void SetReverseChance(float chance) { reverseChance = chance; }
		/// <inheritdoc/>
		public virtual void SetStartDelayRange(float min, float max)
		{
			minStartDelay = min;
			maxStartDelay = max;
		}
		/// <summary>
		/// Raises <see cref="OnSamplerInitialized"/>. Called by sampler implementations when they finish initializing.
		/// </summary>
		public virtual void SendOnSamplerInitialized()
		{
			if (OnSamplerInitialized != null)
			{
				OnSamplerInitialized();
			}
		}
		/// <inheritdoc/>
		public virtual double GetScheduledStart() { return currentScheduledStart; }
		/// <inheritdoc/>
		public virtual double GetScheduledStop() { return currentScheduledStop; }
		/// <inheritdoc/>
		public virtual void AddEventStartDelay(float delayInSeconds)
		{
			externalEventStartDelay += delayInSeconds;	
		}
		/// <inheritdoc/>
		public virtual void AddEventStopDelay(float delayInSeconds)
		{
			externalEventStopDelay += delayInSeconds;
		}
		
		/// <summary>
		/// Sets the intensity rating (0-100) used to choose which zones or layers play. Values outside 0-100 are clamped.
		/// </summary>
		/// <param name="newIntensity">The new intensity, 0 to 100.</param>
		public virtual void SetIntensity(int newIntensity) { intensityRating.Value = newIntensity; }
		
		/// <inheritdoc/>
		public abstract void LoadClip(AudioClip clip);
		/// <inheritdoc/>
		public abstract void Play(float volumeScale = 1, float pitchScale = 1, double scheduledTime = 0, bool randomClipPosition = false);
		/// <inheritdoc/>
		public abstract void Stop(double scheduledTime = 0, float releaseTimeOverride = 0);
		/// <inheritdoc/>
		public abstract void SetLoopMode(bool loopState);
		/// <inheritdoc/>
		public abstract bool GetLoopMode();
		/// <summary>Sets the stereo pan position.</summary>
		/// <param name="panning">Pan position, from -1 (fully left) through 0 (center) to 1 (fully right).</param>
		public abstract void SetPanPosition(float panning);
		/// <inheritdoc/>
		public abstract void SetStartPositionRange(float min, float max);
		/// <inheritdoc/>
		public abstract void RegisterEventPitchModulator(CLATRModulator<float> modulator);
        /// <inheritdoc/>
        public abstract void RegisterPitchModulator(CLATRModulator<float> modulator);
        /// <inheritdoc/>
        public abstract void RegisterVolumeModulator(CLATRModulator<float> modulator);
		/// <inheritdoc/>
		public abstract void UnregisterEventPitchModulator(CLATRModulator<float> modulator);
		/// <inheritdoc/>
		public abstract void UnregisterPitchModulator(CLATRModulator<float> modulator);
		/// <inheritdoc/>
		public abstract void UnregisterVolumeModulator(CLATRModulator<float> modulator);
		/// <summary>
		/// Takes back stop requests that have not finished yet: delayed stops are cancelled, a release already under way restarts the envelope, and any scheduled end of playback is cleared. Used to keep a note going, for example when the same music is requested again while it is fading out.
		/// </summary>
		public abstract void CancelPendingStopRequests();
	}
}
