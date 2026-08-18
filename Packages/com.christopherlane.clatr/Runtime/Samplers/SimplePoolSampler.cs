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
	[AddComponentMenu("CLATR/Samplers/Simple Pool Sampler")]
    [DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder)]
    public class SimplePoolSampler : CLATRSampler
    {
        public enum ClipSource
        {
            AudioClip,
            SamplerZone,
            ZoneMap
        }
        
        [SerializeField] private ClipSource clipSource = ClipSource.SamplerZone;

        private AudioClip clipToPlay;
        
        #region ClipSource variables  
        
        [SerializeField] public AudioClip audioClip;
        
        [SerializeField] private SamplerZone samplerZone;
        private ICycleable<int> samplerZoneCycler;      

        /// <summary>
        /// Collection of zone maps this Sampler will play samples from.
        /// </summary>
        [SerializeField] 
        private SamplerZoneMap zoneMap;

        public enum ZoneControlSource
        {
            IntReference,
            Intensity,
            FromVolume,
            FromPitch
        }

        public ZoneControlSource zoneControlSource;

        public IntReference zoneRangeIntReference;

        [SerializeField]
        private ScaledValueFilter volumeZoneRange = new ScaledValueFilter(0f,1f,0f,100f,0f, 1f, 0f, 100f);
        [SerializeField]
        private ScaledValueFilter pitchZoneRange = new ScaledValueFilter(0f, 3f, 0f, 100f, 0f, 1f, 0f, 100f);

        List<SimpleZoneSampleLoader> zoneLoaders;
        private int currentZoneMapRangeValue = 0;

        #endregion
        
        /// <summary>
        /// Change the current AudioClip used when in AudioClip source mode. Note: Does not change to this mode automatically.
        /// </summary>
        public AudioClip AudioClip { get { return audioClip; }  set { audioClip = value;}}
        
        /// <summary>
        /// Change the current SamplerZone used when in SamplerZone source mode. Note: Does not change to this mode automatically.
        /// </summary>
        public SamplerZone SamplerZone { get { return samplerZone; }  set { samplerZone = value; SetupSingleZoneCycler(); }}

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
            /// Whether to override the prefab's Sampler settings with custom ones.
            /// </summary>
            public bool overridePrefabSettings;

        [SerializeField]
        private VoicePool voicePool;
        
        /// <summary>
        /// If overriding SoundBank settings: Set the minimum file start position (in %) of all SoundBanks.
        /// </summary>
        [Range(0.0f, 1.0f)]
        public float minStartPosition;
        /// <summary>
        /// If overriding SoundBank settings: Set the maximum file start position (in %) of all SoundBanks.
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
                    voice.Sampler().SetMasterPitch(masterPitch);
                    voice.Sampler().SetMasterVolume(masterVolume);
                    voice.Sampler().SetReverseChance(reverseChance);
                    voice.Sampler().SetPitchVariation(randomPitch);
                    voice.Sampler().SetVolumeVariation(randomVolume);
                    voice.Sampler().SetStartPositionRange(minStartPosition, maxStartPosition);
                }
            }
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
			externalEventStartDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStart += externalEventStartDelay;

			if (!VoicePoolExists())
			{
				Debug.Log("No voice pool to play sampler request on.");
				return;
			}

            // If there is a clip loaded externally (clip overridden), flip the override flag off and do not pick a new clip.
            if (clipOverride != null)
            {
                clipToPlay = clipOverride;
                clipOverride = null;
            }
            else
            {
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
                voicePool.GetNextVoice().Sampler().SetPanPosition(pan);
            }
            
			if (CurrentZonePlaysOnStop())
			{
				//Sample zone should trigger on Stop, not play. Abort.
				return;
			}
			else
			{
				PlayVoice(currentScheduledStart, randomClipPosition: randomClipPosition);
			}
                     
		}

		private void PlayVoice(double scheduledTime, bool randomClipPosition = false)
		{
            switch (playLocation)
			{
				case PlayLocation.Pool:
					voicePool.Play(currentPlayVolume, currentPlayPitch, scheduledTime, GetLoopMode(), randomClipPosition);
					break;
				case PlayLocation.EmittingObject:
					voicePool.PlayOnObject(emitterObject, currentPlayVolume, currentPlayPitch, scheduledTime, GetLoopMode(), randomClipPosition);
					break;
				case PlayLocation.WorldPosition:
					voicePool.PlayAtWorldPosition(worldPositionEmitter, currentPlayVolume, currentPlayPitch, scheduledTime, GetLoopMode(), randomClipPosition);
					break;
				case PlayLocation.SamplerPosition:
					voicePool.PlayAtWorldPosition(this.transform.position, currentPlayVolume, currentPlayPitch, scheduledTime, GetLoopMode(), randomClipPosition);
					break;
				case PlayLocation.SamplerObject:
					voicePool.PlayOnObject(this.gameObject, currentPlayVolume, currentPlayPitch, scheduledTime, GetLoopMode(), randomClipPosition);
					break;
			}

			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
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

			if (CurrentZonePlaysOnStop())
            {
				LoadStopZoneClip();
				PlayVoice(currentScheduledStop);
            }
			else
			{
				voicePool.StopAllVoices(currentScheduledStop, releaseTimeOverride);
				samplerEventDispatcher.SendOnSamplerDidRequestStop();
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                    foreach (var voice in voicePool.Voices())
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
                foreach (var voice in voicePool.Voices())
                {
                    voice.Sampler().RegisterEventPitchModulator(modulator);
                }
            }
        }

        public override void RegisterPitchModulator(CLATRModulator<float> modulator)
        {
            if (voicePool != null)
            {
                foreach (var voice in voicePool.Voices())
                {
                    voice.Sampler().RegisterPitchModulator(modulator);
                }
            }
        }

        public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
        {
            if (voicePool != null)
            {
                foreach (var voice in voicePool.Voices())
                {
                    voice.Sampler().RegisterVolumeModulator(modulator);
                }
            }
        }

        public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            if (voicePool != null)
            {
                foreach (var voice in voicePool.Voices())
                {
                    voice.Sampler().UnregisterEventPitchModulator(modulator);
                }
            }
        }

        public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
        {
            if (voicePool != null)
            {
                foreach (var voice in voicePool.Voices())
                {
                    voice.Sampler().UnregisterPitchModulator(modulator);
                }
            }
        }

        public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
        {
            if (voicePool != null)
            {
                foreach (var voice in voicePool.Voices())
                {
                    voice.Sampler().UnregisterVolumeModulator(modulator);
                }
            }
        }

        public override void CancelPendingStopRequests(){
            if (voicePool != null)
            {
                foreach (var voice in voicePool.Voices())
                {
                    voice.Sampler().CancelPendingStopRequests();
                }
            }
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
        }

        public bool VoicePoolExists()
        {
            return (voicePool != null);
        }

        public VoicePoolVoice GetNextPoolVoice()
        {
            return voicePool.GetNextVoice();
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
                    break;
                case ClipSource.SamplerZone:
                    clipToPlay = samplerZone.samples[samplerZoneCycler.GetNext()];
                    pitchScale *= samplerZone.zonePitch;
                    volumeScale *= samplerZone.zoneVolume;
                    SetLoopMode(samplerZone.IsLooping());
                    break;
                case ClipSource.ZoneMap:
                    UpdateCurrentZoneRangeValue(volumeScale, pitchScale);
                    foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders)
                    {
                        if (zoneLoader.ZonePlaysOnPlay() && zoneLoader.ZoneAssignment().InRange(currentZoneMapRangeValue))
                        {
                            clipToPlay = zoneLoader.GetNextSample();
                            pitchScale *= zoneLoader.GetZonePitch();
                            volumeScale *= zoneLoader.GetZoneVolume();
                            SetLoopMode(zoneLoader.GetZoneLooping());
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

        void LoadStopZoneClip()
        {
            AudioClip stopClip = null;

            if (clipSource == ClipSource.SamplerZone)
            {
                if (samplerZone != null && samplerZone.samples.Count > 0)
                {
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
            }
        }
    }
}