// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

namespace CLATR
{
	/// <summary>
	/// A polyphonic sampler that picks zones on a two-dimensional (X, Y) grid. Each play works out X and Y values (fixed, or from the note's volume or pitch) and plays every zone whose X and Y ranges contain them, each on its own voice from a <see cref="VoicePool"/>.
	/// </summary>
	[AddComponentMenu("CLATR/Samplers/Sampler 2D")]
	[DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder)]
	public class Sampler2D: CLATRSampler
	{
		/// <summary>The zone maps to play from. Read in Awake.</summary>
		public List<Sampler2DZoneMap> zoneMaps;

        /// <summary>
        /// If true, this sampler's settings (base volume and pitch, variation, reverse chance, start position and delay) are pushed to every voice, replacing the voice prefab's own settings.
        /// </summary>
        public bool overridePrefabSettings;

		[SerializeField]
		private VoicePool voicePool;
             
		/// <summary>Where a control value comes from.</summary>
		public enum ControlSource
		{
			/// <summary>A fixed value set on the component.</summary>
			Manual,
			/// <summary>The note's volume scale.</summary>
			FromVolume,
            /// <summary>The note's pitch scale.</summary>
            FromPitch
		}

		/// <summary>If true, zones are chosen by Y alone.</summary>
		public bool ignoreX;
		/// <summary>If true, zones are chosen by X alone.</summary>
		public bool ignoreY;
        
		/// <summary>
		/// Where the X value (0-100) comes from. Volume and pitch are mapped to 0-100 by <see cref="volumeRange"/> and <see cref="pitchRange"/>.
		/// </summary>
		public ControlSource xController;
		/// <summary>
		/// Where the Y value (0-100) comes from. Volume and pitch are mapped to 0-100 by <see cref="volumeRange"/> and <see cref="pitchRange"/>.
		/// </summary>
		public ControlSource yController;

		/// <summary>
		/// Where each note's playback volume comes from: <see cref="manualVolume"/>, the note's volume scale, or its pitch scale (0-3 mapped to 0-1).
		/// </summary>
		public ControlSource volumeSource;
		/// <summary>
		/// Where each note's playback pitch comes from: <see cref="manualPitch"/>, its volume scale (0-1 mapped to 0-3), or the note's pitch scale.
		/// </summary>
		public ControlSource pitchSource;

		/// <summary>The X value (0-100) used when <see cref="xController"/> is Manual.</summary>
		[Range(0,100)]
		public int xManualValue;

        /// <summary>The Y value (0-100) used when <see cref="yController"/> is Manual.</summary>
		[Range(0, 100)]
        public int yManualValue;
        
		/// <summary>Maps a note's volume scale to a 0-100 X or Y value.</summary>
		public ScaledValueFilter volumeRange;
		/// <summary>Maps a note's pitch scale (as a positive value) to a 0-100 X or Y value.</summary>
		public ScaledValueFilter pitchRange;

		/// <summary>
		/// The playback volume when <see cref="volumeSource"/> is Manual (instead of the volume passed to Play).
		/// </summary>
		[Range(0.0f, 1.0f)]
		public float manualVolume = 1.0f;
        
        /// <summary>
        /// The playback pitch when <see cref="pitchSource"/> is Manual (instead of the pitch passed to Play).
        /// </summary>
        [Range(-3.0f, 3.0f)]
        public float manualPitch = 1.0f;

		/// <summary>
		/// When overriding prefab settings: the earliest start point in the clip for every voice, as a fraction of its length (0 = start, 1 = end).
		/// </summary>
		[Range(0.0f, 1.0f)]
		public float minStartPosition;
		/// <summary>
		/// When overriding prefab settings: the latest start point in the clip for every voice, as a fraction of its length (0 = start, 1 = end).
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

		/// <summary>Where each voice plays.</summary>
		public enum PlayLocation
		{
			/// <summary>In place, under the voice pool.</summary>
			Pool,
			/// <summary>Attached to the object set with <see cref="SetEmitterObject"/>, following it.</summary>
			EmittingObject,
			/// <summary>At the position set with <see cref="SetWorldPositionEmitter"/>.</summary>
			WorldPosition,
			/// <summary>
			/// At this sampler's position when the note starts (it does not follow the sampler afterwards).
			/// </summary>
			SamplerPosition,
            /// <summary>Attached to this sampler's GameObject, following it.</summary>
            SamplerObject
		}
		/// <summary>Where each voice plays.</summary>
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

		/// <summary>Sets the object voices attach to when <see cref="playLocation"/> is EmittingObject.</summary>
		/// <param name="emitter">The object to follow. If null, voices play in place under the pool.</param>
		public void SetEmitterObject(GameObject emitter)
		{
			emitterObject = emitter;
		}

		/// <summary>Sets where voices play when <see cref="playLocation"/> is WorldPosition.</summary>
		/// <param name="newWorldPosition">The world position to play at.</param>
		public void SetWorldPositionEmitter(Vector3 newWorldPosition)
		{
			worldPositionEmitter = newWorldPosition;
		}

        /// <summary>
        /// Copies this sampler's settings to every voice in the pool. New voices get them automatically while <see cref="overridePrefabSettings"/> is on; call this after changing settings directly.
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
		/// <summary>Whether any voice in the pool is playing.</summary>
		/// <returns>True if at least one voice is playing.</returns>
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

		/// <summary>Plays this clip on the next play instead of the zones, using this sampler's loop mode.</summary>
		/// <param name="clip">The clip to play next.</param>
		public override void LoadClip(AudioClip clip)
		{
			clipOverride = clip;
		}

		//TODO: Implement loop state changes / feedback
		/// <summary>
		/// Sets whether clips loaded with <see cref="LoadClip"/> loop. Zones use their own loop settings.
		/// </summary>
		/// <param name="loopState">True to loop.</param>
		public override void SetLoopMode(bool loopState)
		{
			looping = loopState;
		}

		/// <summary>Whether clips loaded with <see cref="LoadClip"/> loop.</summary>
		/// <returns>True if they loop.</returns>
		public override bool GetLoopMode()
        {         
			return looping;
        }

		/// <summary>
		/// Plays every zone whose X and Y ranges contain the current X and Y values, each on its own voice.
		/// </summary>
		/// <param name="volumeScale">The note's volume scale, 0 to 1. Used for X/Y and playback volume depending on the control sources.</param>
		/// <param name="pitchScale">The note's pitch scale. Used for X/Y and playback pitch depending on the control sources.</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, plays now.</param>
		/// <param name="randomClipPosition">If true, start each clip from a random point.</param>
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
			PlayNextVoice(currentPlayVolume * zoneLoader.GetZoneVolume(), currentPlayPitch * zoneLoader.GetZonePitch(), scheduledTime, zoneLoader.GetZoneLooping(), randomClipPosition, zoneLoader.ZoneIsOneShotOnStart());
		}

		private void PlayOverrideClip(double scheduledTime, bool randomClipPosition = false)
		{
			voicePool.SetNextClip(clipOverride);
			clipOverride = null;
			ApplyPanToNextVoice();
			//Override clips loop according to this sampler's own loop mode.
			PlayNextVoice(currentPlayVolume, currentPlayPitch, scheduledTime, GetLoopMode(), randomClipPosition, playsToEnd: false);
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
		//Voices whose current note comes from a OneShotOnStart zone. Stop leaves them playing to their end.
		readonly HashSet<VoicePoolVoice> voicesPlayingToEnd = new HashSet<VoicePoolVoice>();

		private void PlayNextVoice(float volume, float pitch, double scheduledTime, bool loop, bool randomClipPosition, bool playsToEnd)
		{
			//Note which voice this is before the pool moves on to the next one. A reused voice drops its old note's setting.
			VoicePoolVoice playingVoice = voicePool.GetNextVoice();
			if (playingVoice != null)
			{
				if (playsToEnd) voicesPlayingToEnd.Add(playingVoice);
				else voicesPlayingToEnd.Remove(playingVoice);
			}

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

		/// <summary>
		/// Stops every playing voice, except notes from OneShotOnStart zones, which play to their end. Then plays any zones set to play on stop whose ranges contain the last X and Y values.
		/// </summary>
		/// <param name="scheduledTime">DSP time to stop at. 0, or a time already past, stops now.</param>
		/// <param name="releaseTimeOverride">Release time in seconds for this stop only. 0 uses each voice's envelope release.</param>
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
			foreach (var voice in voicesStoppedByLastStop)
			{
				voice.Stop(currentScheduledStop, releaseTimeOverride);
			}
            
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

		//Also decides which voices a stop stops: every playing voice except the one given and those playing to their end.
		void RecordPlayingVoicesBeingStopped(VoicePoolVoice except = null)
		{
			voicesStoppedByLastStop.Clear();
			voicesPlayingToEnd.RemoveWhere(voice => voice.IsDestroyed());
			foreach (var voice in voicePool.Voices())
			{
				if (voice != except && voice.IsPlaying() && !voicesPlayingToEnd.Contains(voice)) voicesStoppedByLastStop.Add(voice);
			}
		}

        /// <summary>Sets the stereo pan for each new note, overriding the voices' own pan from then on.</summary>
        /// <param name="panning">Pan position, from -1 (fully left) through 0 (center) to 1 (fully right).</param>
        public override void SetPanPosition(float panning)
        {
			pan = panning;
			panOverride = true;
        }

        /// <summary>
        /// Sets the base pitch. Only passed on to the voices when <see cref="overridePrefabSettings"/> is on; otherwise each voice keeps its prefab setting.
        /// </summary>
        /// <param name="pitch">The base pitch multiplier.</param>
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

		/// <summary>
		/// Sets the base volume. Only passed on to the voices when <see cref="overridePrefabSettings"/> is on; otherwise each voice keeps its prefab setting.
		/// </summary>
		/// <param name="volume">The base volume, 0 to 1.</param>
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

		/// <summary>
		/// Sets the random pitch variation per note. Only passed on to the voices when <see cref="overridePrefabSettings"/> is on; otherwise each voice keeps its prefab setting.
		/// </summary>
		/// <param name="amount">Variation amount, 0 to 1.</param>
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

		/// <summary>
		/// Sets the chance a note plays in reverse. Only passed on to the voices when <see cref="overridePrefabSettings"/> is on; otherwise each voice keeps its prefab setting.
		/// </summary>
		/// <param name="chance">Chance, 0 to 1.</param>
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

		/// <summary>
		/// Sets the range of start points in the clip, as fractions of its length. Only passed on to the voices when <see cref="overridePrefabSettings"/> is on; otherwise each voice keeps its prefab setting.
		/// </summary>
		/// <param name="min">Earliest start, 0 to 1.</param>
		/// <param name="max">Latest start, 0 to 1.</param>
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

		/// <summary>
		/// Sets the random start delay range. Only passed on to the voices when <see cref="overridePrefabSettings"/> is on; otherwise each voice keeps its prefab setting.
		/// </summary>
		/// <param name="min">Minimum delay in seconds.</param>
		/// <param name="max">Maximum delay in seconds.</param>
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

		/// <summary>
		/// Sets the random volume variation per note. Only passed on to the voices when <see cref="overridePrefabSettings"/> is on; otherwise each voice keeps its prefab setting.
		/// </summary>
		/// <param name="amount">Variation amount, 0 to 1.</param>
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

		/// <summary>
		/// Registers an event-rate pitch modulator with every voice in the pool, including voices created later.
		/// </summary>
		/// <param name="modulator">The modulator to register.</param>
		public override void RegisterEventPitchModulator(CLATRModulator<float> modulator)
        {
			if (voicePool != null)
            {
				voicePool.RegisterEventPitchModulator(modulator);
            }
        }

		/// <summary>
		/// Registers a continuous pitch modulator with every voice in the pool, including voices created later.
		/// </summary>
		/// <param name="modulator">The modulator to register.</param>
		public override void RegisterPitchModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.RegisterPitchModulator(modulator);
            }
		}

		/// <summary>
		/// Registers a continuous volume modulator with every voice in the pool, including voices created later.
		/// </summary>
		/// <param name="modulator">The modulator to register.</param>
		public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.RegisterVolumeModulator(modulator);
            }
		}

		/// <summary>Removes an event-rate pitch modulator from every voice in the pool.</summary>
		/// <param name="modulator">The modulator to remove.</param>
		public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {
			if (voicePool != null)
            {
				voicePool.UnregisterEventPitchModulator(modulator);
            }
        }

		/// <summary>Removes a continuous pitch modulator from every voice in the pool.</summary>
		/// <param name="modulator">The modulator to remove.</param>
		public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.UnregisterPitchModulator(modulator);
            }
		}

		/// <summary>Removes a continuous volume modulator from every voice in the pool.</summary>
		/// <param name="modulator">The modulator to remove.</param>
		public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
		{
			if (voicePool != null)
            {
				voicePool.UnregisterVolumeModulator(modulator);
            }
		}

		/// <summary>
		/// Takes back the most recent stop for the voices it stopped (voices released earlier stay released).
		/// </summary>
		public override void CancelPendingStopRequests(){
			//Only the voices the last Stop stopped: reviving every voice would bring back notes released earlier.
			foreach (var voice in voicesStoppedByLastStop) {
				if (!voice.IsDestroyed()) voice.Sampler().CancelPendingStopRequests();
			}
			voicesStoppedByLastStop.Clear();
		}

		/// <inheritdoc/>
		public override GameObject GetGameObject()
		{
			return gameObject;
		}
		#endregion

		/// <summary>
		/// Switches to a different voice pool. If <see cref="overridePrefabSettings"/> is on, this sampler's settings are pushed to the new pool's voices.
		/// </summary>
		/// <param name="pool">The pool to play on.</param>
		/// <param name="stopCurrentPool">If true, stop the current pool's voices first.</param>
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

        /// <summary>Whether a voice pool is assigned.</summary>
        /// <returns>True if the sampler has a pool to play on.</returns>
        public bool VoicePoolExists()
		{
			return (voicePool != null);
		}

		/// <summary>The voice the next play will use.</summary>
		/// <returns>The voice, or null if there is no pool or it has no voices.</returns>
		public VoicePoolVoice GetNextPoolVoice()
		{
			return voicePool.GetNextVoice();
		}
	}
}