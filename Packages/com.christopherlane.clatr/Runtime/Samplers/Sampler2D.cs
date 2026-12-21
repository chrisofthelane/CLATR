// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

namespace CLATR
{
	[AddComponentMenu("CLATR/Samplers/Sampler 2D")]
	[DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder)]
	public class Sampler2D: CLATRSampler
	{
		/// <summary>
		/// Collection of zone maps this Sampler will play samples from.
		/// </summary>
		public List<Sampler2DZoneMap> zoneMaps;

        /// <summary>
        /// Whether to override the prefab's Sampler settings with custom ones.
        /// </summary>
        public bool overridePrefabSettings;

		[SerializeField]
		private VoicePool voicePool;
             
		public enum ControlSource
		{
			Manual,
			FromVolume,
            FromPitch
		}

		public bool ignoreX;
		public bool ignoreY;
        
		public ControlSource xController;
		public ControlSource yController;

		public ControlSource volumeSource;
		public ControlSource pitchSource;

		[Range(0,100)]
		public int xManualValue;

		[Range(0, 100)]
        public int yManualValue;
        
		public ScaledValueFilter volumeRange;
		public ScaledValueFilter pitchRange;

        /// <summary>
		/// The volume to use when in override mode (instead of volumes coming in from Play commands)
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float manualVolume = 1.0f;
        
        /// <summary>
        /// The pitch to use when in override mode (instead of pitches coming in from Play commands)
        /// </summary>
        [Range(-3.0f, 3.0f)]
        public float manualPitch = 1.0f;

        /// <summary>
		/// If overriding prefab settings: Set the minimum file start position (in %) of all voices.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float minStartPosition;
        /// <summary>
		/// If overriding prefab settings: Set the maximum file start position (in %) of all voices.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float maxStartPosition;

        AudioClip clipOverride = null;

		bool looping;
		float currentPlayVolume = 1.0f;
		float currentPlayPitch = 1.0f;
		int currentXValue;
		int currentYValue;

		float pan = 0.0f;
		bool panOverride = false;

		public enum PlayLocation
		{
			Pool,
			EmittingObject,
			WorldPosition,
			SamplerPosition,
            SamplerObject
		}
		public PlayLocation playLocation;

		GameObject emitterObject;
		Vector3 worldPositionEmitter;
        
		List<ZoneSampleLoader> zoneLoaders;

		void Awake()
		{         
			samplerEventDispatcher = new SamplerEventDispatcher();
            clipOverride = null;

			pitchRange.SetOutputRange(0.0f, 100.0f);
			volumeRange.SetOutputRange(0.0f, 100.0f);

			//Must be built before we report as initialized, since Play() reads the zone loaders.
			SetupZoneLoaders();

            isInitialized = true;
            SendOnSamplerInitialized();
        }
		
		void Start()
        {
            if (overridePrefabSettings)
			{
				PushSettingsToSubSamplers();
			}
			SubscribeToVoicePool();
        }

		void OnDestroy()
		{
			UnsubscribeFromVoicePool();
		}

        void SetupZoneLoaders()
		{         
			zoneLoaders = new List<ZoneSampleLoader>();
			if (zoneMaps == null) return;

			foreach (Sampler2DZoneMap map in zoneMaps)
            {
                if (map == null || map.zoneAssignments == null) continue;
                foreach (Sampler2DZoneAssignment assignment in map.zoneAssignments)
                {
					ZoneSampleLoader zoneLoader = new ZoneSampleLoader(assignment);
					zoneLoaders.Add(zoneLoader);
                }
            }
		}

		public void SetEmitterObject(GameObject emitter)
		{
			emitterObject = emitter;
		}

		public void SetWorldPositionEmitter(Vector3 newWorldPosition)
		{
			worldPositionEmitter = newWorldPosition;
		}

        /// <summary>
        /// Push this Samplers settings down to the subsampler voices that make up the Sampler2D. Typically, this should only be called when the "override prefab settings" option is enabled.
        /// </summary>
        public void PushSettingsToSubSamplers()
        {
			if (voicePool != null)
            {
				List<VoicePoolVoice> voices = voicePool.Voices();
               
				foreach (var voice in voices)
                {
					PushSettingsToVoice(voice);
                }
            }
        }

		void PushSettingsToVoice(VoicePoolVoice voice)
		{
			voice.Sampler().SetMasterPitch(masterPitch);
			voice.Sampler().SetMasterVolume(masterVolume);
			voice.Sampler().SetReverseChance(reverseChance);
			voice.Sampler().SetPitchVariation(randomPitch);
			voice.Sampler().SetVolumeVariation(randomVolume);
			voice.Sampler().SetStartPositionRange(minStartPosition, maxStartPosition);
		}

		//The pool creates voices after setup too (replacing voices destroyed along with an object they were attached
		//to). Those must get the overridden settings as well, not the prefab's.
		VoicePool subscribedVoicePool;

		void SubscribeToVoicePool()
		{
			if (subscribedVoicePool == voicePool) return;
			UnsubscribeFromVoicePool();
			subscribedVoicePool = voicePool;
			if (subscribedVoicePool != null) subscribedVoicePool.OnVoiceCreated += HandleVoiceCreated;
		}

		void UnsubscribeFromVoicePool()
		{
			if (subscribedVoicePool != null) subscribedVoicePool.OnVoiceCreated -= HandleVoiceCreated;
			subscribedVoicePool = null;
		}

		void HandleVoiceCreated(VoicePoolVoice voice)
		{
			if (overridePrefabSettings) PushSettingsToVoice(voice);
		}
    
		#region Implementing ISampler      
		public override bool IsPlaying()
		{
			if (voicePool != null)
			{
				return voicePool.IsPlaying();	
			}
			else
			{
				return false;
			}         
		}

		public override void LoadClip(AudioClip clip)
		{
			clipOverride = clip;
		}

		//TODO: Implement loop state changes / feedback
		public override void SetLoopMode(bool loopState)
		{
			looping = loopState;
		}

		public override bool GetLoopMode()
        {         
			return looping;
        }

		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to play a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			
			if (!VoicePoolExists())
			{
				Debug.Log("No voice pool to play sampler request on.");
				return;
			}

			externalEventStartDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStart += externalEventStartDelay;

			UpdateXYValues(volumeScale, pitchScale);
			UpdateCurrentVolumeAndPitch(volumeScale, pitchScale);

			if (clipOverride != null)
			{
				PlayOverrideClip(currentScheduledStart, randomClipPosition);
			}
			else
			{
				foreach (ZoneSampleLoader zoneLoader in zoneLoaders)
				{
					if (zoneLoader.ZonePlaysOnPlay() && ZoneInRange(zoneLoader, currentXValue, currentYValue))
					{
						PlayZone(currentScheduledStart, zoneLoader, randomClipPosition);
					}
				}
			}

			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

		private void PlayZone(double scheduledTime, ZoneSampleLoader zoneLoader, bool randomClipPosition = false)
		{
			voicePool.SetNextClip(zoneLoader.GetNextSample());
			ApplyPanToNextVoice();
			PlayNextVoice(currentPlayVolume * zoneLoader.GetZoneVolume(), currentPlayPitch * zoneLoader.GetZonePitch(), scheduledTime, zoneLoader.GetZoneLooping(), randomClipPosition);
		}

		private void PlayOverrideClip(double scheduledTime, bool randomClipPosition = false)
		{
			voicePool.SetNextClip(clipOverride);
			clipOverride = null;
			ApplyPanToNextVoice();
			//Override clips loop according to this sampler's own loop mode.
			PlayNextVoice(currentPlayVolume, currentPlayPitch, scheduledTime, GetLoopMode(), randomClipPosition);
		}

		private void ApplyPanToNextVoice()
		{
			if (!panOverride) return;
			VoicePoolVoice nextVoice = voicePool.GetNextVoice();
			if (nextVoice != null) nextVoice.Sampler().SetPanPosition(pan);
		}

		/// <summary>
		/// Plays the pool's next voice at the configured play location.
		/// Arguments are passed by name: the VoicePool overloads have several adjacent bool parameters
		/// (looping, worldPositionStays, randomClipPosition) that are easy to mix up positionally.
		/// </summary>
		private void PlayNextVoice(float volume, float pitch, double scheduledTime, bool loop, bool randomClipPosition)
		{
			switch (playLocation)
			{
				case PlayLocation.Pool:
					voicePool.Play(volume: volume, pitch: pitch, scheduledTime: scheduledTime, looping: loop, randomClipPosition: randomClipPosition);
					break;
				case PlayLocation.EmittingObject:
					voicePool.PlayOnObject(emitterObject, volume: volume, pitch: pitch, scheduledTime: scheduledTime, looping: loop, worldPositionStays: false, randomClipPosition: randomClipPosition);
					break;
				case PlayLocation.WorldPosition:
					voicePool.PlayAtWorldPosition(worldPositionEmitter, volume: volume, pitch: pitch, scheduledTime: scheduledTime, looping: loop, randomClipPosition: randomClipPosition);
					break;
				case PlayLocation.SamplerPosition:
					voicePool.PlayAtWorldPosition(this.transform.position, volume: volume, pitch: pitch, scheduledTime: scheduledTime, looping: loop, randomClipPosition: randomClipPosition);
					break;
				case PlayLocation.SamplerObject:
					voicePool.PlayOnObject(this.gameObject, volume: volume, pitch: pitch, scheduledTime: scheduledTime, looping: loop, worldPositionStays: false, randomClipPosition: randomClipPosition);
					break;
			}
		}

		private void UpdateCurrentVolumeAndPitch(float volumeScale, float pitchScale)
		{
			float playVolume = 1.0f;

			switch (volumeSource)
			{
				case ControlSource.Manual:
					playVolume = manualVolume;
					break;
				case ControlSource.FromVolume:
					playVolume = volumeScale;
					break;
				case ControlSource.FromPitch:
					float inPitch = Mathf.Abs(pitchScale);
					playVolume = CLMath.ScaleValue(inPitch, 0.0f, 3.0f, 0.0f, 1.0f);
					break;
			}

			float playPitch = 1.0f;

			switch (pitchSource)
			{
				case ControlSource.Manual:
					playPitch = manualPitch;
					break;
				case ControlSource.FromVolume:
					playPitch = CLMath.ScaleValue(volumeScale, 0.0f, 1.0f, 0.0f, 3.0f);
					break;
				case ControlSource.FromPitch:
					playPitch = pitchScale;
					break;
			}

			currentPlayVolume = playVolume;
			currentPlayPitch = playPitch;
		}

		private void UpdateXYValues(float volumeScale, float pitchScale)
		{
			int xValue = 100;
			int yValue = 100;

			switch (xController)
			{
				case ControlSource.Manual:
					xValue = xManualValue;
					break;
				case ControlSource.FromVolume:
					float inVolume = volumeScale;
					volumeRange.ProcessInput(ref inVolume);
					xValue = (int)inVolume;
					break;
				case ControlSource.FromPitch:
					float inPitch = Mathf.Abs(pitchScale);
					pitchRange.ProcessInput(ref inPitch);
					xValue = (int)inPitch;
					break;
			}

			switch (yController)
			{
				case ControlSource.Manual:
					yValue = yManualValue;
					break;
				case ControlSource.FromVolume:
					float inVolume = volumeScale;
					volumeRange.ProcessInput(ref inVolume);
					yValue = (int)inVolume;
					break;
				case ControlSource.FromPitch:
					float inPitch = Mathf.Abs(pitchScale);
					pitchRange.ProcessInput(ref inPitch);
					yValue = (int)inPitch;
					break;
			}

			currentXValue = xValue;
			currentYValue = yValue;
		}

		private bool ZoneInRange(ZoneSampleLoader zoneSampleLoader, int incomingX, int incomingY)
		{
			return ((ignoreX || zoneSampleLoader.ZoneAssignment().XInRange(incomingX))
					&& (ignoreY || zoneSampleLoader.ZoneAssignment().YInRange(incomingY)));
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to stop a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			externalEventStopDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestStop();

			currentScheduledStop = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStop += externalEventStopDelay;

			if (!VoicePoolExists())
            {
                Debug.Log("No voice pool to stop sampler request on.");
                return;
            }
   
         
			RecordPlayingVoicesBeingStopped();
			voicePool.StopAllVoices(currentScheduledStop, releaseTimeOverride);
            
            foreach (ZoneSampleLoader zoneLoader in zoneLoaders)
            {
                if (zoneLoader.ZonePlaysOnStop() && ZoneInRange(zoneLoader, currentXValue, currentYValue))
                {
					PlayZone(currentScheduledStop, zoneLoader);
                }
            }

			samplerEventDispatcher.SendOnSamplerDidRequestStop();
		}

		//Voices stopped by the most recent Stop. CancelPendingStopRequests only revives these, not voices whose notes
		//were released earlier on purpose.
		readonly List<VoicePoolVoice> voicesStoppedByLastStop = new List<VoicePoolVoice>();

		void RecordPlayingVoicesBeingStopped(VoicePoolVoice except = null)
		{
			voicesStoppedByLastStop.Clear();
			foreach (var voice in voicePool.Voices())
			{
				if (voice != except && voice.IsPlaying()) voicesStoppedByLastStop.Add(voice);
			}
		}

        public override void SetPanPosition(float panning)
        {
			pan = panning;
			panOverride = true;
        }

        public override void SetMasterPitch(float pitch)
		{
			masterPitch = pitch;
			if (overridePrefabSettings)
			{
				if (voicePool != null)
				{
					List<VoicePoolVoice> voices = voicePool.Voices();

					foreach (var voice in voices)
					{
						voice.Sampler().SetMasterPitch(masterPitch);
					}
				}
			}
		}

		public override void SetMasterVolume(float volume)
		{
			masterVolume = volume;
			if (overridePrefabSettings)
			{
				if (voicePool != null)
				{
					List<VoicePoolVoice> voices = voicePool.Voices();

					foreach (var voice in voices)
					{
						voice.Sampler().SetMasterVolume(masterVolume);
					}
				}
			}
		}

		public override void SetPitchVariation(float amount)
		{
			randomPitch = amount;
			if (overridePrefabSettings)
			{
				if (voicePool != null)
                {
                    List<VoicePoolVoice> voices = voicePool.Voices();

                    foreach (var voice in voices)
                    {
                        voice.Sampler().SetPitchVariation(randomPitch);
                    }
                }
			}
		}

		public override void SetReverseChance(float chance)
		{
			reverseChance = chance;
			if (overridePrefabSettings)
			{
				if (voicePool != null)
                {
                    List<VoicePoolVoice> voices = voicePool.Voices();

                    foreach (var voice in voices)
                    {
                        voice.Sampler().SetReverseChance(reverseChance);
                    }
                }
			}
		}

		public override void SetStartPositionRange(float min, float max)
		{
			minStartPosition = min;
			maxStartPosition = max;
			if (overridePrefabSettings)
			{
				if (voicePool != null)
                {
                    List<VoicePoolVoice> voices = voicePool.Voices();

                    foreach (var voice in voices)
                    {
                        voice.Sampler().SetStartPositionRange(minStartPosition, maxStartPosition);
                    }
                }
			}
		}

		public override void SetStartDelayRange(float min, float max)
        {
			minStartDelay = min;
			maxStartDelay = max;
            if (overridePrefabSettings)
            {
                if (voicePool != null)
                {
                    List<VoicePoolVoice> voices = voicePool.Voices();

                    foreach (var voice in voices)
                    {
						voice.Sampler().SetStartDelayRange(min, max);
                    }
                }
            }
        }

		public override void SetVolumeVariation(float amount)
		{
			randomVolume = amount;
			if (overridePrefabSettings)
			{
				if (voicePool != null)
                {
                    List<VoicePoolVoice> voices = voicePool.Voices();

                    foreach (var voice in voices)
                    {
                        voice.Sampler().SetVolumeVariation(randomVolume);
                    }
                }
			}
		}

		public override void RegisterEventPitchModulator(CLATRModulator<float> modulator)
        {
			if (voicePool != null)
            {
				voicePool.RegisterEventPitchModulator(modulator);
            }
        }

		public override void RegisterPitchModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.RegisterPitchModulator(modulator);
            }
		}

		public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.RegisterVolumeModulator(modulator);
            }
		}

		public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {
			if (voicePool != null)
            {
				voicePool.UnregisterEventPitchModulator(modulator);
            }
        }

		public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.UnregisterPitchModulator(modulator);
            }
		}

		public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.UnregisterVolumeModulator(modulator);
            }
		}

		public override void CancelPendingStopRequests(){
			//Only the voices the last Stop stopped: reviving every voice would bring back notes released earlier.
			foreach (var voice in voicesStoppedByLastStop) {
				if (!voice.IsDestroyed()) voice.Sampler().CancelPendingStopRequests();
			}
			voicesStoppedByLastStop.Clear();
		}

		public override GameObject GetGameObject()
		{
			return gameObject;
		}
		#endregion

		public void SetVoicePool(VoicePool pool, bool stopCurrentPool = true)
		{
			if (stopCurrentPool)
			{
				Stop();	
			}

			voicePool = pool;
			SubscribeToVoicePool();
			if (overridePrefabSettings) PushSettingsToSubSamplers();
		}

        public bool VoicePoolExists()
		{
			return (voicePool != null);
		}

		public VoicePoolVoice GetNextPoolVoice()
		{
			return voicePool.GetNextVoice();
		}
	}
}