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

	/// <summary>
	/// Emits "audio particles": short sounds spawned around a location, one at a time or continuously, each played on the next voice of a <see cref="VoicePool"/>. Samples come from a sampler zone; each particle can be offset by a random spread, angle and distance.
	/// </summary>
	[AddComponentMenu("CLATR/Samplers/Audio Particle Pooled Emitter")]
	public class AudioParticlePooledEmitter : CLATRSampler
	{
		/// <summary>
        /// Collection of zone maps this Sampler will play samples from.
        /// </summary>
		[SerializeField]
		private SamplerZone samplerZone;
          
		/// <summary>
		/// The voice pool particles play on. Any per-particle behaviour, envelopes or effects go on the pool's voice prefab. The emitter disables itself if this is empty.
		/// </summary>
		public VoicePool emitterPool;

		[SerializeField]
		private bool playOnAwake;

        /// <summary>
        /// If true, this emitter's sampler settings (base volume and pitch, variation, reverse chance, start position, loop mode) are pushed to each particle's sampler, replacing the prefab's own settings.
        /// </summary>
        public bool overridePrefabSettings;
		
		/// <summary>
		/// When overriding prefab settings: the earliest start point in each clip, as a fraction of its length (0 = start, 1 = end).
		/// </summary>
		[Range(0.0f, 1.0f)]
		public float minStartPosition;

		/// <summary>
		/// When overriding prefab settings: the latest start point in each clip, as a fraction of its length (0 = start, 1 = end).
		/// </summary>
		[Range(0.0f, 1.0f)]
		public float maxStartPosition;

		/// <summary>
		/// The shortest time, in seconds, between particles while the emitter runs continuously. Each gap is picked at random between this and <see cref="maxEmitterRate"/>.
		/// </summary>
		public float minEmitterRate = 0.5f;
		/// <summary>The longest time, in seconds, between particles while the emitter runs continuously.</summary>
		public float maxEmitterRate = 0.5f;

        /// <summary>Where each particle starts.</summary>
        public enum PlayLocation
		{
			/// <summary>At the emitter's position (not its rotation), not attached to it.</summary>
			EmitterPosition,
            /// <summary>Attached to the emitter, following it. The particle keeps its world position when attached.</summary>
            ParentToEmitter,
            /// <summary>
            /// At <see cref="worldPositionPlayLocation"/>, rotated by <see cref="worldRotationPlayLocation"/>.
            /// </summary>
            WorldPosition,
            /// <summary>Attached to <see cref="otherTransformPlayLocation"/>, following it. The particle keeps its world position when attached.</summary>
            ParentToOther
		}
        
		/// <summary>
		/// Where each particle starts. The spread, distance and angle settings then offset it from there.
		/// </summary>
		public PlayLocation playLocation;
		/// <summary>The world position particles start from when <see cref="playLocation"/> is WorldPosition.</summary>
		public Vector3 worldPositionPlayLocation;
		/// <summary>
		/// The rotation (Euler angles, degrees) particles start with when <see cref="playLocation"/> is WorldPosition. The spread and distance are measured along it.
		/// </summary>
		public Vector3 worldRotationPlayLocation;
		/// <summary>
		/// (Optional) An object to collect particles under for the EmitterPosition and WorldPosition locations, keeping their world positions. If empty, they go in the voice pool's world-positioned container, a scene-root object, so they don't move with the pool.
		/// </summary>
		public GameObject unparentedCollectionObject;
		/// <summary>
		/// The transform particles attach to when <see cref="playLocation"/> is ParentToOther. If empty, particles aren't attached to anything and the emitter logs a warning.
		/// </summary>
		public Transform otherTransformPlayLocation;

		/// <summary>
		/// The horizontal spread of particle directions, in degrees, centred on the play location's forward direction. 360 spreads them all the way around.
		/// </summary>
        [Range(0,360)]
		public float spreadInDegrees = 0;
  
        /// <summary>
        /// The shortest distance a particle is placed from the play location, along its spread direction.
        /// </summary>
        public float distanceMin;

        /// <summary>
        /// The longest distance a particle is placed from the play location, along its spread direction.
        /// </summary>
        public float distanceMax;
        
		/// <summary>
		/// The lowest vertical angle of a particle's direction, in degrees (-90 = straight down, 90 = straight up).
		/// </summary>
		[Range(-90, 90)]
		public float angleMin;

        /// <summary>
        /// The highest vertical angle of a particle's direction, in degrees (-90 = straight down, 90 = straight up).
        /// </summary>
        [Range(-90, 90)]
        public float angleMax;
        
        /// <summary>
        /// If true, a particle's Rigidbody velocity is reset to zero when it is placed, so reused voices don't keep moving.
        /// </summary>
        public bool resetVelocity = true;
        
		float currentEmitterVolume = 1.0f;
		float currentEmitterPitch = 1.0f;
		bool randomClipPositions;
		
        /// <summary>Whether the emitter keeps spawning particles after it starts.</summary>
        public enum PlayBehavior
		{
			/// <summary>Spawn particles one after another, at the emitter rate, until stopped.</summary>
			Continuous,
            /// <summary>Spawn one particle per play.</summary>
            OnTriggerOnly
		}
		/// <summary>Whether a play spawns one particle or keeps spawning until stopped.</summary>
		public PlayBehavior playBehavior;

		/// <summary>When each particle ends.</summary>
		public enum StopBehavior
        {
            /// <summary>When its sound finishes.</summary>
            SoundDonePlaying,
            /// <summary>After <see cref="lifespan"/> seconds.</summary>
            PlayTimeInSeconds
        }
        /// <summary>When each particle ends.</summary>
        public StopBehavior stopBehavior;
        
        /// <summary>
        /// How long each particle lasts, in seconds, when <see cref="stopBehavior"/> is PlayTimeInSeconds.
        /// </summary>
        public float lifespan;

		bool emitterActive;

		float pan = 0.0f;
		bool panOverride = false;

		bool loopMode;

		AudioClip overrideClip;
        
		//Created with the component, so modulators can register before Awake runs. Continuous pitch and volume
		//modulators are passed on to the voice pool, which applies them to its voices while they play.
		readonly FloatModulationDestination eventPitchModulators = new FloatModulationDestination();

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
		
		/// <summary>Sets the sampler zone particles play samples from.</summary>
		/// <param name="newSamplerZone">The zone to play from.</param>
		public void SetSamplerZone(SamplerZone newSamplerZone)
		{
			samplerZone = newSamplerZone;
			SetupZoneForPlayback();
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

		/// <summary>Plays this clip on the next particle instead of the next sample from the sampler zone.</summary>
		/// <param name="clip">The clip to play next.</param>
		public override void LoadClip(AudioClip clip)
		{
			overrideClip = clip;
		}
        
		/// <summary>
		/// Sets the loop mode pushed to each particle's sampler when <see cref="overridePrefabSettings"/> is on. Particles still loop according to the sampler zone.
		/// </summary>
		/// <param name="loopState">True to loop.</param>
		public override void SetLoopMode(bool loopState)
		{
			loopMode = loopState;
		}

		/// <summary>The loop mode pushed to particles when overriding prefab settings.</summary>
		/// <returns>True if set to loop.</returns>
		public override bool GetLoopMode()
        {
			return loopMode;
        }

		/// <summary>
		/// Copies this emitter's sampler settings (base volume and pitch, variation, reverse chance, start position and loop mode) to a particle's sampler, and clears the particle's own start delay, since the emitter applies its start delay itself. Called for each particle when <see cref="overridePrefabSettings"/> is on.
		/// </summary>
		/// <param name="particleSampler">The particle's sampler.</param>
		public void PushSettingsToParticleSampler(CLATRSampler particleSampler)
		{         
            particleSampler.SetMasterPitch(masterPitch);
			particleSampler.SetMasterVolume(masterVolume);
			particleSampler.SetReverseChance(reverseChance);
			particleSampler.SetPitchVariation(randomPitch);
			particleSampler.SetVolumeVariation(randomVolume);
			particleSampler.SetStartPositionRange(minStartPosition, maxStartPosition);
			particleSampler.SetLoopMode(loopMode);
			//The emitter picks each particle's start delay (see CreateAudioParticle), so the lifespan can count from the delayed start.
			particleSampler.SetStartDelayRange(0, 0);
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

			//The start delay is one of the prefab settings the emitter overrides; otherwise the voice's sampler applies its own.
			float particleStartDelay = 0.0f;
			if (overridePrefabSettings)
			{
				PushSettingsToParticleSampler(nextVoice.Sampler());
				particleStartDelay = Random.Range(minStartDelay, maxStartDelay);
			}

			// Calculate the volume for this emitted sound
            //An override clip can be played without a sampler zone, so the zone settings are optional.
            float zoneVolume = samplerZone != null ? samplerZone.zoneVolume : 1.0f;
            float zonePitch = samplerZone != null ? samplerZone.zonePitch : 1.0f;
            bool zoneLooping = samplerZone != null && samplerZone.IsLooping();
            //Continuous volume and pitch modulation is applied by the voices themselves (see RegisterVolumeModulator).
            float eventVolume = currentEmitterVolume * zoneVolume;
            float eventPitch = currentEmitterPitch * zonePitch * eventPitchModulators.GetModulation();

			currentScheduledStart = AudioSettings.dspTime + particleStartDelay + externalEventStartDelay;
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
			            emitterPool.PlayOnObject(unparentedCollectionObject, eventVolume, eventPitch, currentScheduledStart, worldPositionStays: true, looping: zoneLooping, randomClipPosition: randomClipPositions);
		            }
		            else
		            {
			            //Not emitterPool.Play: that parents the voice back under the pool without keeping its world position,
			            //moving it away from where it was just placed, and would then carry it along with the pool.
			            emitterPool.PlayOnObject(emitterPool.WorldPositionedVoiceContainer().gameObject, eventVolume, eventPitch, currentScheduledStart, worldPositionStays: true, looping: zoneLooping, randomClipPosition: randomClipPositions);
		            }
		            break;
	            case PlayLocation.ParentToEmitter:
		            emitterPool.PlayOnObject(gameObject, eventVolume, eventPitch, currentScheduledStart, worldPositionStays: true, looping: zoneLooping, randomClipPosition: randomClipPositions);
		            break;
	            case PlayLocation.ParentToOther:
		            //With no other transform set, the voice plays where it already is, under its current parent.
		            Transform currentParent = nextVoice.GameObject().transform.parent;
		            GameObject parentObject = otherTransformPlayLocation != null ? otherTransformPlayLocation.gameObject
			            : currentParent != null ? currentParent.gameObject : null;
		            emitterPool.PlayOnObject(parentObject, eventVolume, eventPitch, currentScheduledStart, worldPositionStays: true, looping: zoneLooping, randomClipPosition: randomClipPositions);
					break;
            }
            
			switch (stopBehavior)
			{
				case StopBehavior.PlayTimeInSeconds:
					//currentScheduledStart already includes the start delays, so the lifespan counts from the delayed start.
					nextVoice.Sampler().Stop(currentScheduledStart + lifespan + externalEventStopDelay);
					break;
				case StopBehavior.SoundDonePlaying:
					//Don't do anything extra, just let the sound play until its programmed end.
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

		/// <summary>
		/// Starts the emitter: spawns a particle now (or at the scheduled time) and, in Continuous mode, keeps spawning until stopped.
		/// </summary>
		/// <param name="volumeScale">Volume multiplier for the particles, 0 to 1.</param>
		/// <param name="pitchScale">Pitch multiplier for the particles.</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, starts now.</param>
		/// <param name="randomClipPosition">If true, each particle starts from a random point in its clip.</param>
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

		/// <summary>
		/// Stops spawning new particles, now or at the scheduled time. Particles already playing carry on until they end.
		/// </summary>
		/// <param name="scheduledTime">DSP time to stop at. 0, or a time already past, stops now.</param>
		/// <param name="releaseTimeOverride">Not used by the emitter.</param>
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

        /// <summary>Sets the stereo pan applied to each new particle.</summary>
        /// <param name="panPosition">Pan position, from -1 (fully left) through 0 (center) to 1 (fully right).</param>
        public override void SetPanPosition(float panPosition)
        {
			pan = panPosition;
			panOverride = true;
        }

		/// <summary>
		/// Sets the base pitch. Pushed to each particle's sampler when <see cref="overridePrefabSettings"/> is on.
		/// </summary>
		/// <param name="pitch">The base pitch multiplier.</param>
		public override void SetMasterPitch(float pitch)
		{
			masterPitch = pitch;
		}

		/// <summary>
		/// Sets the base volume. Pushed to each particle's sampler when <see cref="overridePrefabSettings"/> is on.
		/// </summary>
		/// <param name="volume">The base volume, 0 to 1.</param>
		public override void SetMasterVolume(float volume)
		{
			masterVolume = volume;
		}

		/// <summary>
		/// Whether the emitter is running (spawning particles). Particles still sounding after a stop do not count.
		/// </summary>
		/// <returns>True while the emitter is on.</returns>
		public override bool IsPlaying()
		{
			return isPlaying;
		}

		/// <summary>
		/// Sets the range of start points in each clip, as fractions of its length. Pushed to each particle's sampler when <see cref="overridePrefabSettings"/> is on.
		/// </summary>
		/// <param name="min">Earliest start, 0 to 1.</param>
		/// <param name="max">Latest start, 0 to 1.</param>
		public override void SetStartPositionRange(float min, float max)
		{
			minStartPosition = min;
			maxStartPosition = max;
		}

		/// <summary>
		/// Sets the range of the random delay before each particle starts. Used when <see cref="overridePrefabSettings"/> is on, in place of the voice sampler's own start delay; a PlayTimeInSeconds lifespan counts from the delayed start.
		/// </summary>
		/// <param name="min">Minimum delay in seconds.</param>
		/// <param name="max">Maximum delay in seconds.</param>
		public override void SetStartDelayRange(float min, float max)
		{
			minStartDelay = min;
			maxStartDelay = max;
		}

		/// <summary>
		/// Sets the random pitch variation per particle. Pushed to each particle's sampler when <see cref="overridePrefabSettings"/> is on.
		/// </summary>
		/// <param name="amount">Variation amount, 0 to 1.</param>
		public override void SetPitchVariation(float amount)
		{
			randomPitch = amount;
		}

		/// <summary>
		/// Sets the random volume variation per particle. Pushed to each particle's sampler when <see cref="overridePrefabSettings"/> is on.
		/// </summary>
		/// <param name="amount">Variation amount, 0 to 1.</param>
		public override void SetVolumeVariation(float amount)
		{
			randomVolume = amount;
		}

		/// <summary>
		/// Sets the chance a particle plays in reverse. Pushed to each particle's sampler when <see cref="overridePrefabSettings"/> is on.
		/// </summary>
		/// <param name="chance">Chance, 0 to 1.</param>
		public override void SetReverseChance(float chance)
		{
			reverseChance = chance;
		}

		/// <summary>Registers a pitch modulator, read as each particle spawns.</summary>
		/// <param name="modulator">The modulator to register.</param>
		public override void RegisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            eventPitchModulators.AddModulator(modulator);
        }

		/// <summary>
		/// Registers a continuous pitch modulator. It is passed on to <see cref="emitterPool"/>, so it applies to every voice in the pool, including voices already playing.
		/// </summary>
		/// <param name="modulator">The modulator to register.</param>
		public override void RegisterPitchModulator(CLATRModulator<float> modulator)
		{
			if (emitterPool != null) emitterPool.RegisterPitchModulator(modulator);
		}

		/// <summary>
		/// Registers a continuous volume modulator. It is passed on to <see cref="emitterPool"/>, so it applies to every voice in the pool, including voices already playing.
		/// </summary>
		/// <param name="modulator">The modulator to register.</param>
		public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
		{
			if (emitterPool != null) emitterPool.RegisterVolumeModulator(modulator);
		}

		/// <summary>Removes a pitch modulator registered with <see cref="RegisterEventPitchModulator"/>.</summary>
		/// <param name="modulator">The modulator to remove.</param>
		public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            eventPitchModulators.RemoveModulator(modulator);
        }

		/// <summary>Removes a modulator registered with <see cref="RegisterPitchModulator"/>.</summary>
		/// <param name="modulator">The modulator to remove.</param>
		public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
		{
			if (emitterPool != null) emitterPool.UnregisterPitchModulator(modulator);
		}

		/// <summary>Removes a modulator registered with <see cref="RegisterVolumeModulator"/>.</summary>
		/// <param name="modulator">The modulator to remove.</param>
		public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
		{
			if (emitterPool != null) emitterPool.UnregisterVolumeModulator(modulator);
		}

		/// <summary>Cancels a delayed stop that has not happened yet, so the emitter keeps running.</summary>
		public override void CancelPendingStopRequests(){
			if (emitterStopTimer != null) {
				StopCoroutine(emitterStopTimer);
				emitterStopTimer = null;
			}
		}

		/// <inheritdoc/>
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

		bool warnedNoOtherTransform;

		//Logged once per emitter, since an emitter can play many particles a second.
		void WarnNoOtherTransform()
		{
			if (warnedNoOtherTransform) return;
			warnedNoOtherTransform = true;
			Debug.LogWarning("CLATR: Play Location is Parent To Other, but no Other Transform is set on " + gameObject.name + ". Particles play without being attached to it.", this);
		}

		void SetParticlePlayLocation(Transform particle)
		{
			//First set the initial position and parent. World Position also sets the rotation.
			switch (playLocation)
			{
				case PlayLocation.EmitterPosition:
					//Intended: only the position is taken, not the emitter's rotation.
					particle.position = transform.position;
					break;
				case PlayLocation.ParentToEmitter:
					//Intended: the particle keeps its world position and rotation when attached.
					particle.SetParent(transform);
					break;
				case PlayLocation.ParentToOther:
					//Intended: the particle keeps its world position and rotation when attached.
					//With no other transform set, it isn't attached to anything.
					if (otherTransformPlayLocation != null) particle.SetParent(otherTransformPlayLocation);
					else WarnNoOtherTransform();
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
