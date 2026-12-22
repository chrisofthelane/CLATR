// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using UnityEngine.Profiling;

namespace CLATR
{
    /// <summary>
    /// A polyphonic sampler: chooses a clip for each play and plays it on the next voice of a <see cref="VoicePool"/>, so notes can overlap. Clips come from a fixed clip, a sampler zone or a zone map. Per-note variation comes from the voices' own sampler settings, or from this sampler's settings when <see cref="overridePrefabSettings"/> is on.
    /// </summary>
	[AddComponentMenu("CLATR/Samplers/Simple Pool Sampler")]
    [DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder)]
    public class SimplePoolSampler : CLATRSampler
    {
        /// <summary>Where the sampler gets the clip for each play.</summary>
        public enum ClipSource
        {
            /// <summary>The <see cref="audioClip"/> field.</summary>
            AudioClip,
            /// <summary>
            /// The next sample from a single <see cref="CLATR.SamplerZone"/>, with that zone's volume, pitch and loop settings.
            /// </summary>
            SamplerZone,
            /// <summary>
            /// The zone in a <see cref="CLATR.SamplerZoneMap"/> whose range covers the current zone control value (see <see cref="zoneControlSource"/>). Zones set to play on stop play when the sampler is stopped.
            /// </summary>
            ZoneMap
        }
        
        [SerializeField] private ClipSource clipSource = ClipSource.SamplerZone;

        private AudioClip clipToPlay;
        
        #region ClipSource variables  
        
        /// <summary>The clip to play when the clip source is AudioClip.</summary>
        [SerializeField] public AudioClip audioClip;
        
        [SerializeField] private SamplerZone samplerZone;
        private ICycleable<int> samplerZoneCycler;      

        /// <summary>
        /// Collection of zone maps this Sampler will play samples from.
        /// </summary>
        [SerializeField] 
        private SamplerZoneMap zoneMap;

        /// <summary>What decides which zone of a zone map plays.</summary>
        public enum ZoneControlSource
        {
            /// <summary>The value of <see cref="zoneRangeIntReference"/>.</summary>
            IntReference,
            /// <summary>The intensity rating set with <see cref="CLATRSampler.SetIntensity"/>.</summary>
            Intensity,
            /// <summary>The note's volume scale, mapped to a zone range by the volume zone range filter.</summary>
            FromVolume,
            /// <summary>The note's pitch scale, mapped to a zone range by the pitch zone range filter.</summary>
            FromPitch
        }

        /// <summary>
        /// What decides which zone of the zone map plays (only used when the clip source is ZoneMap).
        /// </summary>
        public ZoneControlSource zoneControlSource;

        /// <summary>The value that picks a zone when <see cref="zoneControlSource"/> is IntReference.</summary>
        public IntReference zoneRangeIntReference;

        [SerializeField]
        private ScaledValueFilter volumeZoneRange = new ScaledValueFilter(0f,1f,0f,100f,0f, 1f, 0f, 100f);
        [SerializeField]
        private ScaledValueFilter pitchZoneRange = new ScaledValueFilter(0f, 3f, 0f, 100f, 0f, 1f, 0f, 100f);

        List<SimpleZoneSampleLoader> zoneLoaders;
        private int currentZoneMapRangeValue = 0;

        #endregion
        
        /// <summary>
        /// The clip played when the clip source is AudioClip. Setting it does not change the clip source.
        /// </summary>
        public AudioClip AudioClip { get { return audioClip; }  set { audioClip = value;}}
        
        /// <summary>
        /// The sampler zone played when the clip source is SamplerZone. Setting it does not change the clip source.
        /// </summary>
        public SamplerZone SamplerZone { get { return samplerZone; }  set { samplerZone = value; SetupSingleZoneCycler(); }}

        /// <summary>
        /// The zone map used when the clip source is ZoneMap. Setting it does not change the clip source.
        /// </summary>
        public SamplerZoneMap SamplerZoneMap
        {
            get { return zoneMap; }
            set
            {
                if (zoneMap != value)
                {
                    zoneMap = value;
                    SetupZoneMapLoaders();
                }
            }
        }

            /// <summary>
            /// If true, this sampler's settings (base volume and pitch, variation, reverse chance, start position and delay) are pushed to every voice, replacing the voice prefab's own settings.
            /// </summary>
            public bool overridePrefabSettings;

        [SerializeField]
        private VoicePool voicePool;
        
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

		private ICycleable<int> zoneCycler;

        bool looping;
		float currentPlayVolume = 1.0f;
		float currentPlayPitch = 1.0f;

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

        void Awake()
        {
			samplerEventDispatcher = new SamplerEventDispatcher();
            clipOverride = null;

            switch (clipSource)
            {
                case ClipSource.SamplerZone:
                    SetupSingleZoneCycler();
                    break;
                case ClipSource.ZoneMap:
                    SetupZoneMapLoaders();
                    break;
            }
            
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

        void SetupSingleZoneCycler()
        {
            if (samplerZone == null)
            {
                Debug.LogError("Attempting to setup sample zones without a sample zone assigned.", this);
                return;
            }
			samplerZoneCycler = CycleModeFactory.CreateIntCycle(samplerZone.sampleSelectMode);
            samplerZoneCycler.Init(samplerZone.samples.Count);
        }

        void SetupZoneMapLoaders()
        {
            if (zoneMap == null)
            {
                Debug.LogError("Attempting to setup sample zones without a zonemap assigned.", this);
                return;
            }

            zoneLoaders = new List<SimpleZoneSampleLoader>();

            foreach (SamplerZoneAssignment assignment in zoneMap.zoneAssignments)
            {
                SimpleZoneSampleLoader zoneLoader = new SimpleZoneSampleLoader(assignment);
                zoneLoaders.Add(zoneLoader);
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

        /// <summary>Sets the clip for the next play only, instead of choosing one from the clip source.</summary>
        /// <param name="clip">The clip to play next.</param>
        public override void LoadClip(AudioClip clip)
        {
            clipOverride = clip;
        }

        //TODO: Implement loop state changes / feedback
        /// <summary>
        /// Sets whether new notes loop. Zones with their own loop setting override this when they play.
        /// </summary>
        /// <param name="loopState">True to loop new notes.</param>
        public override void SetLoopMode(bool loopState)
        {
            looping = loopState;         
        }

        /// <summary>Whether new notes loop.</summary>
        /// <returns>True if new notes loop.</returns>
        public override bool GetLoopMode()
        {
            return looping;
        }

		/// <inheritdoc/>
		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
            if (!isInitialized) {
                Debug.LogWarning("CLATR: Trying to play a sampler that is not yet initialized: " + gameObject.name, this);
                return;
            }
			externalEventStartDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStart += externalEventStartDelay;

			if (!VoicePoolExists())
			{
				Debug.Log("No voice pool to play sampler request on.");
				return;
			}

            // A single sampler zone set to play on Stop never plays on Play.
            if (clipSource == ClipSource.SamplerZone && samplerZone != null && samplerZone.playMode == SamplerZone.PlaybackMode.OneShotOnStop)
            {
                clipOverride = null;
                return;
            }

            // If there is a clip loaded externally (clip overridden), flip the override flag off and do not pick a new clip.
            if (clipOverride != null)
            {
                clipToPlay = clipOverride;
                clipOverride = null;
                clipPlaysToEnd = false;
            }
            else
            {
                //For zone maps, this only considers zones that play on Play. An overlapping play-on-Stop zone
                //no longer cancels the play.
                UpdateClipToPlay(ref volumeScale, ref pitchScale);
            }

            if (clipToPlay == null)
            {
                //No valid clip to play, abort play request.
                return;
            }
            
            voicePool.SetNextClip(clipToPlay);

            currentPlayVolume = volumeScale;
            currentPlayPitch = pitchScale;

            if (panOverride)
            {
                VoicePoolVoice nextVoice = voicePool.GetNextVoice();
                if (nextVoice != null) nextVoice.Sampler().SetPanPosition(pan);
            }
            
			PlayVoiceWithLoopMode(currentScheduledStart, GetLoopMode(), randomClipPosition, clipPlaysToEnd);
                     
		}

		//Voices whose current note comes from a OneShotOnStart zone. Stop leaves them playing to their end.
		readonly HashSet<VoicePoolVoice> voicesPlayingToEnd = new HashSet<VoicePoolVoice>();

		//Whether the clip chosen by the last UpdateClipToPlay comes from a OneShotOnStart zone.
		bool clipPlaysToEnd;

		private void PlayVoiceWithLoopMode(double scheduledTime, bool looping, bool randomClipPosition, bool playsToEnd)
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
					voicePool.Play(currentPlayVolume, currentPlayPitch, scheduledTime, looping, randomClipPosition);
					break;
				case PlayLocation.EmittingObject:
					voicePool.PlayOnObject(emitterObject, currentPlayVolume, currentPlayPitch, scheduledTime, looping, worldPositionStays: false, randomClipPosition: randomClipPosition);
					break;
				case PlayLocation.WorldPosition:
					voicePool.PlayAtWorldPosition(worldPositionEmitter, currentPlayVolume, currentPlayPitch, scheduledTime, looping, randomClipPosition);
					break;
				case PlayLocation.SamplerPosition:
					voicePool.PlayAtWorldPosition(this.transform.position, currentPlayVolume, currentPlayPitch, scheduledTime, looping, randomClipPosition);
					break;
				case PlayLocation.SamplerObject:
					voicePool.PlayOnObject(this.gameObject, currentPlayVolume, currentPlayPitch, scheduledTime, looping, worldPositionStays: false, randomClipPosition: randomClipPosition);
					break;
			}

			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

		/// <summary>
		/// Stops every playing voice, except notes from OneShotOnStart zones, which play to their end. If the current zone is set to play on stop, its clip plays as a one-shot on the next voice at the stop time.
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

			if (CurrentZonePlaysOnStop())
            {
				//If the stop zone has no clip, play nothing (rather than replaying the previous clip) and stop every voice.
				bool hasStopClip = LoadStopZoneClip();

				//Stop whatever is still sounding (e.g. looping voices), except the voice that is about to play the stop clip.
				VoicePoolVoice stopClipVoice = hasStopClip ? voicePool.GetNextVoice() : null;
				RecordPlayingVoicesBeingStopped(stopClipVoice);
				foreach (var voice in voicesStoppedByLastStop)
				{
					voice.Stop(currentScheduledStop, releaseTimeOverride);
				}

				//Stop clips are one-shots: don't let the voice inherit the play zone's looping.
				if (hasStopClip)
				{
					PlayVoiceWithLoopMode(currentScheduledStop, looping: false, randomClipPosition: false, playsToEnd: false);
				}
				samplerEventDispatcher.SendOnSamplerDidRequestStop();
            }
			else
			{
				RecordPlayingVoicesBeingStopped();
				foreach (var voice in voicesStoppedByLastStop)
				{
					voice.Stop(currentScheduledStop, releaseTimeOverride);
				}
				samplerEventDispatcher.SendOnSamplerDidRequestStop();
			}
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
            //The pool remembers registered modulators, so this also works before the pool has built its voices.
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
            //The pool remembers registered modulators, so this also works before the pool has built its voices.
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
            //The pool remembers registered modulators, so this also works before the pool has built its voices.
            if (voicePool != null)
            {
                voicePool.RegisterVolumeModulator(modulator);
            }
        }

        /// <summary>Removes an event-rate pitch modulator from every voice in the pool.</summary>
        /// <param name="modulator">The modulator to remove.</param>
        public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            //The pool remembers registered modulators, so this also works before the pool has built its voices.
            if (voicePool != null)
            {
                voicePool.UnregisterEventPitchModulator(modulator);
            }
        }

        /// <summary>Removes a continuous pitch modulator from every voice in the pool.</summary>
        /// <param name="modulator">The modulator to remove.</param>
        public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
        {
            //The pool remembers registered modulators, so this also works before the pool has built its voices.
            if (voicePool != null)
            {
                voicePool.UnregisterPitchModulator(modulator);
            }
        }

        /// <summary>Removes a continuous volume modulator from every voice in the pool.</summary>
        /// <param name="modulator">The modulator to remove.</param>
        public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
        {
            //The pool remembers registered modulators, so this also works before the pool has built its voices.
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
            foreach (var voice in voicesStoppedByLastStop)
            {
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
            return voicePool != null ? voicePool.GetNextVoice() : null;
        }

        void UpdateCurrentZoneRangeValue(float volumeScale, float pitchScale)
        {
            currentZoneMapRangeValue = 0;
            switch (zoneControlSource)
            {
                case ZoneControlSource.IntReference:
                    currentZoneMapRangeValue = zoneRangeIntReference.Value;
                    break;
                case ZoneControlSource.Intensity:
                    currentZoneMapRangeValue = intensityRating.Value;
                    break;
                case ZoneControlSource.FromVolume:
                    float inVolume = volumeScale;
                    volumeZoneRange.ProcessInput(ref inVolume);
                    currentZoneMapRangeValue = (int) inVolume;
                    break;
                case ZoneControlSource.FromPitch:
                    float inPitch = Mathf.Abs(pitchScale);
                    pitchZoneRange.ProcessInput(ref inPitch);
                    currentZoneMapRangeValue = (int) inPitch;
                    break;
            }
        }
        
        private void UpdateClipToPlay(ref float volumeScale, ref float pitchScale)
        {
            switch (clipSource)
            {
                case ClipSource.AudioClip:
                    clipToPlay = audioClip;
                    clipPlaysToEnd = false;
                    break;
                case ClipSource.SamplerZone:
                    clipToPlay = null;
                    clipPlaysToEnd = false;
                    if (samplerZone == null || samplerZone.samples == null || samplerZone.samples.Count == 0) break;
                    if (samplerZoneCycler == null) SetupSingleZoneCycler();
                    clipToPlay = samplerZone.samples[samplerZoneCycler.GetNext()];
                    pitchScale *= samplerZone.zonePitch;
                    volumeScale *= samplerZone.zoneVolume;
                    SetLoopMode(samplerZone.IsLooping());
                    clipPlaysToEnd = samplerZone.IsOneShotOnStart();
                    break;
                case ClipSource.ZoneMap:
                    //Clear first: if no zone covers the current range, nothing should play (rather than the previous clip).
                    clipToPlay = null;
                    clipPlaysToEnd = false;
                    if (zoneMap == null) break;
                    if (zoneLoaders == null) SetupZoneMapLoaders();
                    UpdateCurrentZoneRangeValue(volumeScale, pitchScale);
                    foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders)
                    {
                        if (zoneLoader.ZonePlaysOnPlay() && zoneLoader.ZoneAssignment().InRange(currentZoneMapRangeValue))
                        {
                            clipToPlay = zoneLoader.GetNextSample();
                            pitchScale *= zoneLoader.GetZonePitch();
                            volumeScale *= zoneLoader.GetZoneVolume();
                            SetLoopMode(zoneLoader.GetZoneLooping());
                            clipPlaysToEnd = zoneLoader.ZoneIsOneShotOnStart();
                            break;
                        }
                    }
                    break;
            }
        }

        bool CurrentZonePlaysOnStop()
        {
            if (clipSource == ClipSource.SamplerZone)
            {
                return samplerZone != null && samplerZone.playMode == SamplerZone.PlaybackMode.OneShotOnStop;
            }

            if (clipSource == ClipSource.ZoneMap && zoneLoaders != null)
            {
                //Only zones that are actually in range may influence this. Testing every zone in the
                //map meant a single stop-triggered zone anywhere suppressed playback for all the rest.
                foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders)
                {
                    if (zoneLoader.ZonePlaysOnStop() && zoneLoader.ZoneAssignment().InRange(currentZoneMapRangeValue))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <returns>True if a stop clip was found and loaded.</returns>
        bool LoadStopZoneClip()
        {
            AudioClip stopClip = null;

            if (clipSource == ClipSource.SamplerZone)
            {
                if (samplerZone != null && samplerZone.samples != null && samplerZone.samples.Count > 0)
                {
                    if (samplerZoneCycler == null) SetupSingleZoneCycler();
                    stopClip = samplerZone.samples[samplerZoneCycler.GetNext()];
                }
            }
            else if (clipSource == ClipSource.ZoneMap && zoneLoaders != null)
            {
                foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders)
                {
                    if (zoneLoader.ZonePlaysOnStop() && zoneLoader.ZoneAssignment().InRange(currentZoneMapRangeValue))
                    {
                        stopClip = zoneLoader.GetNextSample();
                        break;
                    }
                }
            }

            if (stopClip != null)
            {
                clipToPlay = stopClip;
                voicePool.SetNextClip(clipToPlay);
                return true;
            }
            return false;
        }
    }
}