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
	/* Audio Particle Emitter
	 * 
	 * 
	 * 
	 * 
	 * 
	 */

	[AddComponentMenu("CLATR/Samplers/Audio Particle Emitter")]
	public class AudioParticleEmitter : CLATRSampler
	{
		/// <summary>
        /// Collection of zone maps this Sampler will play samples from.
        /// </summary>
		[SerializeField]
		private SamplerZone samplerZone;
          
        /// <summary>
        /// A voice prefab that contains a CLATR Sampler. Any object-specific behaviors, envelopes, or effects can also be on that prefab.
        /// </summary>
		public GameObject emitterVoicePrefab;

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
        
		float currentEmitterVolume = 1.0f;
		float currentEmitterPitch = 1.0f;
        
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
		bool randomClipPositions;
		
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
			samplerEventDispatcher = new SamplerEventDispatcher();
			eventPitchModulators = new FloatModulationDestination();
			pitchModulators = new FloatModulationDestination();
			volumeModulators = new FloatModulationDestination();

			if (!emitterVoicePrefab.GetComponentInChildren<CLATRSampler>(true))
			{
				Debug.LogError("Warning! Emitter Voice Prefab does not have a compatible CLATR Sampler. Audio Particles will not play.");
				enabled = false;
				return;
			}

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
				//If a delayed stop is pending, its DidRequestStop was already sent.
				TurnOffEmitter(sendStopEvent: emitterStopTimer == null);
			}
		}

		void SetupZoneForPlayback()
		{
			//Without a zone (or samples), only override clips can play.
			if (samplerZone == null || samplerZone.samples == null || samplerZone.samples.Count == 0)
			{
				sampleCycler = null;
				return;
			}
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
			if (sampleCycler != null && samplerZone != null && samplerZone.samples != null && samplerZone.samples.Count > 0)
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
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();
			
			AudioClip sampleToPlay = GetNextSample();
			if (sampleToPlay == null)
			{
				//No sample to play. Abort without creating emitter.
				return;
			}         

            // Create the particle from the prefab and place in the world.
			GameObject newParticle = Instantiate(emitterVoicePrefab);
			SetParticlePlayLocation(newParticle.transform);

			// TODO: Apply velocity settings next

            // Find and setup the sampler on the particle.
			CLATRSampler particleSampler = newParticle.GetComponent<CLATRSampler>();
			particleSampler.LoadClip(sampleToPlay);

			if (overridePrefabSettings)
			{
				PushSettingsToParticleSampler(particleSampler);
			}

			// Calculate the volume for this emitted sound
            //An override clip can be played without a sampler zone, so the zone scaling is optional.
            float zoneVolume = samplerZone != null ? samplerZone.zoneVolume : 1.0f;
            float zonePitch = samplerZone != null ? samplerZone.zonePitch : 1.0f;
            float eventVolume = currentEmitterVolume * zoneVolume * volumeModulators.GetModulation();         
            float eventPitch = currentEmitterPitch * zonePitch * eventPitchModulators.GetModulation();

			currentScheduledStart = AudioSettings.dspTime + externalEventStartDelay;
            if (panOverride)
            {
				particleSampler.SetPanPosition(pan);
            }
			particleSampler.Play(eventVolume, eventPitch, currentScheduledStart, randomClipPositions);

			switch (stopBehavior)
			{
				case StopBehavior.PlayTimeInSeconds:
					Destroy(newParticle, lifespan + externalEventStartDelay + externalEventStopDelay);
					break;
				case StopBehavior.SoundDonePlaying:
					DestroyAfterPlayingSampler destroyer = newParticle.AddComponent<DestroyAfterPlayingSampler>();
					destroyer.SetSampler(particleSampler);
					break;
			}

			if (playBehavior == PlayBehavior.Continuous)
			{
				float nextParticleDelay = Random.Range(minEmitterRate, maxEmitterRate);
				//Only one emission chain may run: a Play on an already-running continuous emitter would otherwise start a second one.
				if (nextParticleTimer != null) StopCoroutine(nextParticleTimer);
				nextParticleTimer = StartCoroutine(StartNextParticleTimer(nextParticleDelay));
			}
            
			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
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
			//DidRequestPlay is sent by CreateAudioParticle for each emitted particle; sending it here too doubled it.
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0){
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to stop a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			externalEventStopDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestStop();
			currentScheduledStop = scheduledTime;

			//Cancel any scheduled starting timer.
			if (emitterStartTimer != null)
			{
				StopCoroutine(emitterStartTimer);
				emitterStartTimer = null;
			}
			
			//A newer stop replaces an older pending one.
			if (emitterStopTimer != null)
			{
				StopCoroutine(emitterStopTimer);
				emitterStopTimer = null;
			}

			if (scheduledTime > AudioSettings.dspTime)
            {
				float stopDelay = (float)(scheduledTime - AudioSettings.dspTime);
				emitterStopTimer = StartCoroutine(DelayStoppingEmitter(stopDelay));
            }
            else
            {
                TurnOffEmitter(sendStopEvent: false);
            }

			//Sent when the stop is requested (not when it takes effect): listeners such as EnvelopeToSamplerMods schedule
			//their release from GetScheduledStop() at this moment.
			samplerEventDispatcher.SendOnSamplerDidRequestStop();  
			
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
            yield return new WaitForSecondsRealtime(startDelay);
            emitterStartTimer = null;
            TurnOnEmitter();
        }

		IEnumerator DelayStoppingEmitter(float stopDelay)
        {
            yield return new WaitForSecondsRealtime(stopDelay);
			emitterStopTimer = null;
            //Stop() already sent DidRequestStop when this stop was requested.
            TurnOffEmitter(sendStopEvent: false);
        }

		IEnumerator StartNextParticleTimer(float delay)
		{
			//Emission rate is gameplay-paced, so it intentionally follows Time.timeScale (start/stop delays above follow the DSP clock).
			yield return new WaitForSeconds(delay);
			nextParticleTimer = null;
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

        void TurnOffEmitter(bool sendStopEvent = true)
        {
            emitterActive = false;
            isPlaying = false;
			if (nextParticleTimer != null)
			{
				StopCoroutine(nextParticleTimer);
				nextParticleTimer = null;
			}
			if (sendStopEvent)
			{
				samplerEventDispatcher.SendOnSamplerDidRequestStop();
			}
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
		}

	}
}
