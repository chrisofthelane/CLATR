// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CLATR
{
	/* Audio Particle Pooled Emitter
	 * 
	 * 
	 * 
	 * 
	 * 
	 */

	[AddComponentMenu("CLATR/Samplers/Audio Particle Pooled Emitter")]
	public class AudioParticlePooledEmitter : CLATRSampler
	{
		/// <summary>
        /// Collection of zone maps this Sampler will play samples from.
        /// </summary>
		[SerializeField]
		private SamplerZone samplerZone;
          
        /// <summary>
        /// A voice prefab that contains a CLATR Sampler. Any object-specific behaviors, envelopes, or effects can also be on that prefab.
        /// </summary>
		public VoicePool emitterPool;

		[SerializeField]
		private bool playOnAwake;

		/// <summary>
        /// Whether to override the prefab's Sampler settings with custom ones.
        /// </summary>
        public bool overridePrefabSettings;
		
        /// <summary>
		/// Set the minimum file start position (in %)
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float minStartPosition;

		/// <summary>
        /// Set the maximum file start position (in %)
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float maxStartPosition;

		public float minEmitterRate = 0.5f;
		public float maxEmitterRate = 0.5f;

        public enum PlayLocation
		{
			EmitterPosition,
            ParentToEmitter,
            WorldPosition,
            ParentToOther
		}
        
		public PlayLocation playLocation;
		public Vector3 worldPositionPlayLocation;
		public Vector3 worldRotationPlayLocation;
		public GameObject unparentedCollectionObject;
		public Transform otherTransformPlayLocation;

        /// <summary>
		/// The conical spread of a spawned particle (in degrees). Use 360 for a full sphere/circle.
        /// </summary>
        [Range(0,360)]
		public float spreadInDegrees = 0;
  
		/// <summary>
        /// The minimum distance away from the play location of a spawned particle.
        /// </summary>
        public float distanceMin;

        /// <summary>
		/// The maximum distance away from the play location of a spawned particle.
        /// </summary>
        public float distanceMax;
        
        /// <summary>
		/// The minimum vertical angle of a spawned particle.
        /// </summary>
		[Range(-90, 90)]
		public float angleMin;

        /// <summary>
		/// The maximum vertical angle of a spawned particle.
        /// </summary>
        [Range(-90, 90)]
        public float angleMax;
        
        /// <summary>
        /// Whether to reset a particle's velocity to zero when repositioned.
        /// </summary>
        public bool resetVelocity = true;
        
		float currentEmitterVolume = 1.0f;
		float currentEmitterPitch = 1.0f;
		bool randomClipPositions;
		
        public enum PlayBehavior
		{
			Continuous,
            OnTriggerOnly
		}
		public PlayBehavior playBehavior;

		public enum StopBehavior
        {
            SoundDonePlaying,
            PlayTimeInSeconds
        }
        public StopBehavior stopBehavior;
        
        public float lifespan;

		bool emitterActive;

		float pan = 0.0f;
		bool panOverride = false;

		bool loopMode;

		AudioClip overrideClip;
        
		FloatModulationDestination eventPitchModulators;
		FloatModulationDestination pitchModulators;
		FloatModulationDestination volumeModulators;

		Coroutine nextParticleTimer = null;
		Coroutine emitterStartTimer = null;
		Coroutine emitterStopTimer = null;

		ICycleable<int> sampleCycler;
        
		void Awake()
		{
			if (emitterPool == null)
			{
				Debug.LogWarning("No pool assigned to emitter: " + gameObject.name);
				enabled = false;
				return;
			}
			
			samplerEventDispatcher = new SamplerEventDispatcher();
			eventPitchModulators = new FloatModulationDestination();
			pitchModulators = new FloatModulationDestination();
			volumeModulators = new FloatModulationDestination();

			if (samplerZone != null)
			{
				SetupZoneForPlayback();	
			}

			isInitialized = true;
            SendOnSamplerInitialized();
        }

		private void OnEnable()
		{
			if (playOnAwake)
			{
				TurnOnEmitter();
			}
		}

		private void OnDisable()
		{
			if (IsPlaying())
			{
				TurnOffEmitter();
			}
		}
		
		public void SetSamplerZone(SamplerZone newSamplerZone)
		{
			samplerZone = newSamplerZone;
			SetupZoneForPlayback();
		}

		void SetupZoneForPlayback()
		{
			sampleCycler = CycleModeFactory.CreateIntCycle(samplerZone.sampleSelectMode);
			sampleCycler.Init(samplerZone.samples.Count);         
		}

        AudioClip GetNextSample()
		{
			AudioClip sampleToPlay = null;

            // If we have an override clip loaded, use it.
			if (overrideClip != null)
			{
				sampleToPlay = overrideClip;
				overrideClip = null;
				return sampleToPlay;
			}
            
            // Otherwise, get the net sample from the SampleZone cycler.
			if (sampleCycler != null)
			{
				sampleToPlay = samplerZone.samples[sampleCycler.GetNext()];
			}

			return sampleToPlay;
		}

		#region Implementing ISampler

		public override void LoadClip(AudioClip clip)
		{
			overrideClip = clip;
		}
        
		public override void SetLoopMode(bool loopState)
		{
			loopMode = loopState;
		}

		public override bool GetLoopMode()
        {
			return loopMode;
        }

		public void PushSettingsToParticleSampler(CLATRSampler particleSampler)
		{         
            particleSampler.SetMasterPitch(masterPitch);
			particleSampler.SetMasterVolume(masterVolume);
			particleSampler.SetReverseChance(reverseChance);
			particleSampler.SetPitchVariation(randomPitch);
			particleSampler.SetVolumeVariation(randomVolume);
			particleSampler.SetStartPositionRange(minStartPosition, maxStartPosition);
			particleSampler.SetLoopMode(loopMode);
		}      

		void CreateAudioParticle()
		{
			externalEventStartDelay = 0;
            externalEventStopDelay = 0;
            if (samplerEventDispatcher == null)
            {
	            Debug.LogError("No sampler event dispatcher found on PooledEmitter: " + gameObject.name);
	            return;
            }
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();
			
			AudioClip sampleToPlay = GetNextSample();
			if (sampleToPlay == null)
			{
				//No sample to play. Abort without creating emitter.
				return;
			}

			//Get the next available voice from our voice pool. 
			var nextVoice = emitterPool.GetNextVoice();
			if (nextVoice == null) 
			{
				Debug.LogError("No voice available from PooledEmitter: " + gameObject.name);
				return;
			}
			SetParticlePlayLocation(nextVoice.GameObject().transform);

			// TODO: Apply velocity settings next

            // Find and setup the sampler on the particle.
            if (nextVoice.Sampler() == null)
            {
	            Debug.LogError("No sampler found on voice from PooledEmitter: " + gameObject.name);
	            return;
            }
            
			nextVoice.Sampler().LoadClip(sampleToPlay);

			if (overridePrefabSettings)
			{
				PushSettingsToParticleSampler(nextVoice.Sampler());
			}

			if (samplerZone == null) 
			{
				Debug.LogError("No samplerZone available from PooledEmitter: " + gameObject.name);
				return;
			}
			
			// Calculate the volume for this emitted sound
            float eventVolume = currentEmitterVolume * samplerZone.zoneVolume * volumeModulators.GetModulation();         
            float eventPitch = currentEmitterPitch * samplerZone.zonePitch * eventPitchModulators.GetModulation();

			currentScheduledStart = AudioSettings.dspTime + externalEventStartDelay;
            if (panOverride)
            {
				nextVoice.Sampler().SetPanPosition(pan);
            }
            
            //Use the appropriate play method for the given play location setting
            switch (playLocation)
            {
	            case PlayLocation.EmitterPosition:
	            case PlayLocation.WorldPosition:
		            if (unparentedCollectionObject != null)
		            {
			            emitterPool.PlayOnObject(unparentedCollectionObject, eventVolume, eventPitch, currentScheduledStart, worldPositionStays: true, looping: samplerZone.IsLooping(), randomClipPosition: randomClipPositions);
		            }
		            else
		            {
			            emitterPool.Play(eventVolume, eventPitch, currentScheduledStart, looping: samplerZone.IsLooping(), randomClipPosition: randomClipPositions);
		            }
		            break;
	            case PlayLocation.ParentToEmitter:
		            emitterPool.PlayOnObject(gameObject, eventVolume, eventPitch, currentScheduledStart, worldPositionStays: true, looping: samplerZone.IsLooping(), randomClipPosition: randomClipPositions);
		            break;
	            case PlayLocation.ParentToOther:
		            emitterPool.PlayOnObject(otherTransformPlayLocation.gameObject, eventVolume, eventPitch, currentScheduledStart, worldPositionStays: true, looping: samplerZone.IsLooping(), randomClipPosition: randomClipPositions);
					break;
            }
            
			switch (stopBehavior)
			{
				case StopBehavior.PlayTimeInSeconds:
					nextVoice.Sampler().Stop(currentScheduledStart + externalEventStartDelay + lifespan);
					break;
				case StopBehavior.SoundDonePlaying:
					//Don't do anything extra, just let the sound play until its programmed end.
					break;
			}

			if (playBehavior == PlayBehavior.Continuous)
			{
				float nextParticleDelay = Random.Range(minEmitterRate, maxEmitterRate);
				nextParticleTimer = StartCoroutine(StartNextParticleTimer(nextParticleDelay));
			}
            
			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to play a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			
			currentEmitterVolume = volumeScale;
			currentEmitterPitch = pitchScale;
			randomClipPositions = randomClipPosition;
			
			//Cancel any scheduled stop timer
			if (emitterStopTimer != null)
			{
				StopCoroutine(emitterStopTimer);
				emitterStopTimer = null;
			}
			
			if (scheduledTime > AudioSettings.dspTime)
			{
				float startDelay = (float)(scheduledTime - AudioSettings.dspTime);
				emitterStartTimer = StartCoroutine(DelayStartingEmitter(startDelay));
			}
			else
			{
				TurnOnEmitter();
			}
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to stop a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			samplerEventDispatcher.SendOnSamplerWillRequestStop();
			currentScheduledStop = scheduledTime;

			//Cancel any scheduled starting timer.
			if (emitterStartTimer != null)
			{
				StopCoroutine(emitterStartTimer);
				emitterStartTimer = null;
			}
			
			if (scheduledTime > AudioSettings.dspTime)
            {
				float stopDelay = (float)(scheduledTime - AudioSettings.dspTime);
				emitterStopTimer = StartCoroutine(DelayStoppingEmitter(stopDelay));
            }
            else
            {
                TurnOffEmitter();
            }         
		}

        public override void SetPanPosition(float panPosition)
        {
			pan = panPosition;
			panOverride = true;
        }

		public override void SetMasterPitch(float pitch)
		{
			masterPitch = pitch;
		}

		public override void SetMasterVolume(float volume)
		{
			masterVolume = volume;
		}

		public override bool IsPlaying()
		{
			return isPlaying;
		}

		public override void SetStartPositionRange(float min, float max)
		{
			minStartPosition = min;
			maxStartPosition = max;
		}

		public override void SetStartDelayRange(float min, float max)
		{
			minStartDelay = min;
			maxStartDelay = max;
		}

		public override void SetPitchVariation(float amount)
		{
			randomPitch = amount;
		}

		public override void SetVolumeVariation(float amount)
		{
			randomVolume = amount;
		}

		public override void SetReverseChance(float chance)
		{
			reverseChance = chance;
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

		public override void CancelPendingStopRequests(){
			if (emitterStopTimer != null) {
				StopCoroutine(emitterStopTimer);
				emitterStopTimer = null;
			}
		}

		public override GameObject GetGameObject()
		{
			return gameObject;
		}

		#endregion
		// END OF ISAMPLER IMPLEMENTATION        


        IEnumerator DelayStartingEmitter(float startDelay)
        {
            yield return new WaitForSeconds(startDelay);
            emitterStartTimer = null;
            TurnOnEmitter();
        }

		IEnumerator DelayStoppingEmitter(float stopDelay)
        {
            yield return new WaitForSeconds(stopDelay);
			emitterStopTimer = null;
            TurnOffEmitter();
        }

		IEnumerator StartNextParticleTimer(float delay)
		{
			yield return new WaitForSeconds(delay);
			if (emitterActive)
			{
				CreateAudioParticle();
			}
		}

        void TurnOnEmitter()
        {
            emitterActive = true;
            isPlaying = true;
			CreateAudioParticle();
			if (playBehavior == PlayBehavior.OnTriggerOnly)
			{
				TurnOffEmitter();
			}
        }

        void TurnOffEmitter()
        {
            emitterActive = false;
            isPlaying = false;
			if (nextParticleTimer != null)
			{
				StopCoroutine(nextParticleTimer);
			}
			samplerEventDispatcher.SendOnSamplerDidRequestStop();
        }

		void SetParticlePlayLocation(Transform particle)
		{
			//First set the initial position and parent.
			switch (playLocation)
			{
				case PlayLocation.EmitterPosition:
					particle.position = transform.position;
					break;
				case PlayLocation.ParentToEmitter:
					particle.SetParent(transform);
					break;
				case PlayLocation.ParentToOther:
					particle.SetParent(otherTransformPlayLocation);
					break;
				case PlayLocation.WorldPosition:
					Quaternion worldRotation = Quaternion.Euler(worldRotationPlayLocation.x, worldRotationPlayLocation.y, worldRotationPlayLocation.z); 
					particle.SetPositionAndRotation(worldPositionPlayLocation, worldRotation);
					break;
			}

            //Then add the position spray offsets
			float xRotation = Random.Range(-angleMin, -angleMax);
			float halfTheSpread = spreadInDegrees * 0.5f;
			float yRotation = Random.Range(-halfTheSpread, halfTheSpread);

			particle.Rotate(xRotation, yRotation, 0);
            particle.position += particle.forward * (Random.Range(distanceMin, distanceMax));
            if (resetVelocity)
            {
	            var rb = particle.gameObject.GetComponent<Rigidbody>();
	            if (rb != null)
	            {
		            rb.linearVelocity = Vector3.zero;
		            rb.angularVelocity = Vector3.zero;
	            }    
            }
		}

	}
}
