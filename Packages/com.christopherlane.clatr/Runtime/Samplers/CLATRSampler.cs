// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public abstract class CLATRSampler : MonoBehaviour, ISampler, IEventPitchModulationDestination, IPitchModulationDestination, IVolumeModulationDestination
	{
        public event OnInitialize OnSamplerInitialized;
        //Runtime-only: holds event delegates, which Unity cannot serialize. Assigned in the subclass Awake().
        [System.NonSerialized]
        public SamplerEventDispatcher samplerEventDispatcher;
        protected double currentScheduledStart;
		protected double currentScheduledStop;
		protected float externalEventStartDelay;
		protected float externalEventStopDelay;
		protected IntensityRating intensityRating = new IntensityRating();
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
        protected bool isPlaying;
        
        public bool IsInitialized { get { return isInitialized; } }
        
        public virtual GameObject GetGameObject()
        {
	        return gameObject;
        }
        public virtual bool IsPlaying() { return isPlaying; }
        public virtual void SetMasterPitch(float pitch) { masterPitch = pitch; }
        public virtual void SetMasterVolume(float volume) { masterVolume = volume; }
		public virtual void SetVolumeVariation(float amount) { randomVolume = amount; }
		public virtual void SetPitchVariation(float amount) { randomPitch = amount; }
		public virtual void SetReverseChance(float chance) { reverseChance = chance; }
		public virtual void SetStartDelayRange(float min, float max)
		{
			minStartDelay = min;
			maxStartDelay = max;
		}
		public virtual void SendOnSamplerInitialized()
		{
			if (OnSamplerInitialized != null)
			{
				OnSamplerInitialized();
			}
		}
		public virtual double GetScheduledStart() { return currentScheduledStart; }
		public virtual double GetScheduledStop() { return currentScheduledStop; }
		public virtual void AddEventStartDelay(float delayInSeconds)
		{
			externalEventStartDelay += delayInSeconds;	
		}
		public virtual void AddEventStopDelay(float delayInSeconds)
		{
			externalEventStopDelay += delayInSeconds;
		}
		
		/// <summary>
		/// Set the Intensity value between 0-100
		/// </summary>
		/// <param name="newIntensity"></param>
		public virtual void SetIntensity(int newIntensity) { intensityRating.Value = newIntensity; }
		
		public abstract void LoadClip(AudioClip clip);
		public abstract void Play(float volumeScale = 1, float pitchScale = 1, double scheduledTime = 0, bool randomClipPosition = false);
		public abstract void Stop(double scheduledTime = 0, float releaseTimeOverride = 0);
		public abstract void SetLoopMode(bool loopState);
		public abstract bool GetLoopMode();
		public abstract void SetPanPosition(float panning);
		public abstract void SetStartPositionRange(float min, float max);
		public abstract void RegisterEventPitchModulator(CLATRModulator<float> modulator);
        public abstract void RegisterPitchModulator(CLATRModulator<float> modulator);
        public abstract void RegisterVolumeModulator(CLATRModulator<float> modulator);
		public abstract void UnregisterEventPitchModulator(CLATRModulator<float> modulator);
		public abstract void UnregisterPitchModulator(CLATRModulator<float> modulator);
		public abstract void UnregisterVolumeModulator(CLATRModulator<float> modulator);
		public abstract void CancelPendingStopRequests();
	}
}
