// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

namespace CLATR
{
	[AddComponentMenu("CLATR/Samplers/_deprecated/MultiLevel Sampler")]
	public class MultiLevelSampler : CLATRSampler
	{
		[SerializeField]
		private SoundBank[] soundBanks;

		public enum IntensitySource
		{
			Manual,
			FromVolume
		}

		[SerializeField]
		private IntensitySource intensitySource;

        /// <summary>
        /// The starting intensity used when Intensity Source is Manual, matching the
        /// 0-100 range of IntensityRating. Change it at runtime with SetIntensity().
        /// </summary>
		[SerializeField, Range(0, 100)]
		private int intensity = 100;

        /// <summary>
        /// Use a manual override for the volume, ignoring any volumes coming in from Play commands.
        /// </summary>
		public bool useOverrideVolume;

        /// <summary>
		/// The volume to use when in override mode (instead of volumes coming in from Play commands)
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float overrideVolume = 1.0f;

        /// <summary>
        /// Whether to override the Sampler settings in the SoundBanks with a single set of custom overrides.
        /// </summary>
		public bool overrideSoundBankSettings;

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
		List<int> indicesToPlay;

		bool panOverride = false;
		float pan = 0.0f;

		void Awake()
		{
			samplerEventDispatcher = new SamplerEventDispatcher();

			for (int i = 0; i < soundBanks.Length; ++i)
			{
				//Check if the soundbank object is in the scene (otherwise is an asset/prefab and should be instantiated)
				if (soundBanks[i].samplerObject.gameObject.scene.name == null)
				{
					soundBanks[i].samplerObject = Instantiate(soundBanks[i].samplerObject, transform);
				}
				//Initialize the samplers in the soundbanks on awake.
				soundBanks[i].InitSampler();
			}

			indicesToPlay = new List<int>();

			//Seed for the starting intensity - Play() only recomputes when the intensity changes.
			intensityRating.Value = intensity;
			UpdatePlayableSoundsForIntensity(intensityRating.Value);

            isInitialized = true;
            SendOnSamplerInitialized();
        }

		void Start()
		{
			if (overrideSoundBankSettings)
			{
				PushSettingsToSoundBanks();
			}
		}

		#region Implementing ISampler      
		public override bool IsPlaying()
		{
			bool playingVoiceFound = false;
			for (int i = 0; i < soundBanks.Length; ++i)
			{
				if (soundBanks[i].Sampler().IsPlaying())
				{
					playingVoiceFound = true;
					break;
				}
			}
			return playingVoiceFound;
		}

		public override void LoadClip(AudioClip clip)
		{
			clipOverride = clip;
		}

		public override void SetLoopMode(bool loopState)
		{
			for (int i = 0; i < soundBanks.Length; ++i)
            {
				soundBanks[i].Sampler().SetLoopMode(loopState);
            }
		}

		public override bool GetLoopMode()
        {
			if (soundBanks.Length > 0)
			{
				return soundBanks[0].Sampler().GetLoopMode();	
			}
			return false;         
        }


		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			externalEventStartDelay = 0; 
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStart += externalEventStartDelay;

			if (useOverrideVolume)
			{
				volumeScale = overrideVolume;
			}

			if (intensitySource == IntensitySource.FromVolume)
			{
				intensityRating.Value = Mathf.FloorToInt(volumeScale * 100);
			}

			if (intensityRating.Value != intensityRating.LastValue)
			{
				UpdatePlayableSoundsForIntensity(intensityRating.Value);
			}

			if (indicesToPlay.Count > 0)
			{
				if (clipOverride != null)
				{
					soundBanks[indicesToPlay[0]].Sampler().LoadClip(clipOverride);
					clipOverride = null;
				}

				for (int i = 0; i < indicesToPlay.Count; ++i)
				{
                    if (panOverride)
                    {
						soundBanks[indicesToPlay[i]].Sampler().SetPanPosition(pan);
					}
					soundBanks[indicesToPlay[i]].Sampler().Play(volumeScale, pitchScale, currentScheduledStart, randomClipPosition);
				}
			}

			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			externalEventStopDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestStop();

			currentScheduledStop = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
			currentScheduledStop += externalEventStopDelay;

			for (int i = 0; i < soundBanks.Length; ++i)
			{
				soundBanks[i].Sampler().Stop(currentScheduledStop, releaseTimeOverride);
			}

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
			if (overrideSoundBankSettings)
			{
				for (int i = 0; i < soundBanks.Length; ++i)
				{
					soundBanks[i].Sampler().SetMasterPitch(pitch);
				}
			}         
		}

		public override void SetMasterVolume(float volume)
		{
			masterVolume = volume;
			if (overrideSoundBankSettings)
			{
				for (int i = 0; i < soundBanks.Length; ++i)
				{
					soundBanks[i].Sampler().SetMasterVolume(volume);
				}
			}
		}

		public override void SetPitchVariation(float amount)
		{
			randomPitch = amount;
			if (overrideSoundBankSettings)
			{
				for (int i = 0; i < soundBanks.Length; ++i)
				{
					soundBanks[i].Sampler().SetPitchVariation(amount);
				}
			}
		}

		public override void SetReverseChance(float chance)
		{
			reverseChance = chance;
			if (overrideSoundBankSettings)
			{
				for (int i = 0; i < soundBanks.Length; ++i)
				{
					soundBanks[i].Sampler().SetReverseChance(chance);
				}
			}
		}

		public override void SetStartPositionRange(float min, float max)
		{
			minStartPosition = min;
			maxStartPosition = max;
			if (overrideSoundBankSettings)
			{
				for (int i = 0; i < soundBanks.Length; ++i)
				{
					soundBanks[i].Sampler().SetStartPositionRange(min, max);
				}
			}
		}

		public override void SetStartDelayRange(float min, float max)
		{
			minStartDelay = min;
			maxStartDelay = max;
            if (overrideSoundBankSettings)
            {
                for (int i = 0; i < soundBanks.Length; ++i)
                {
					soundBanks[i].Sampler().SetStartDelayRange(min, max);
                }
            }
		}

		public override void SetVolumeVariation(float amount)
		{
			randomVolume = amount;
			if (overrideSoundBankSettings)
			{
				for (int i = 0; i < soundBanks.Length; ++i)
				{
					soundBanks[i].Sampler().SetVolumeVariation(amount);
				}
			}
		}

		public override void RegisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            for (int i = 0; i < soundBanks.Length; ++i)
            {
                soundBanks[i].Sampler().RegisterEventPitchModulator(modulator);
            }
        }

		public override void RegisterPitchModulator(CLATRModulator<float> modulator)
		{
			for (int i = 0; i < soundBanks.Length; ++i)
			{
				soundBanks[i].Sampler().RegisterPitchModulator(modulator);
			}
		}

		public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
		{
			for (int i = 0; i < soundBanks.Length; ++i)
			{
				soundBanks[i].Sampler().RegisterVolumeModulator(modulator);
			}
		}

		public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            for (int i = 0; i < soundBanks.Length; ++i)
            {
                soundBanks[i].Sampler().UnregisterEventPitchModulator(modulator);
            }
        }

		public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
		{
			for (int i = 0; i < soundBanks.Length; ++i)
			{
				soundBanks[i].Sampler().UnregisterPitchModulator(modulator);
			}
		}

		public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
		{
			for (int i = 0; i < soundBanks.Length; ++i)
			{
				soundBanks[i].Sampler().UnregisterVolumeModulator(modulator);
			}
		}

		public override void CancelPendingStopRequests(){
			for (int i = 0; i < soundBanks.Length; ++i)
			{
				soundBanks[i].Sampler().CancelPendingStopRequests();
			}
		}

		public override GameObject GetGameObject()
		{
			return gameObject;
		}
		#endregion

		void UpdatePlayableSoundsForIntensity(int newIntensity)
		{
			indicesToPlay.Clear();
			for (int i = 0; i < soundBanks.Length; ++i)
			{
				if (newIntensity >= soundBanks[i].intensityMin && newIntensity <= soundBanks[i].intensityMax)
				{
					indicesToPlay.Add(i);
				}
			}
		}

		void PushSettingsToSoundBanks()
		{
			SetMasterPitch(masterPitch);
			SetMasterVolume(masterVolume);
			SetReverseChance(reverseChance);
			SetStartPositionRange(minStartPosition, maxStartPosition);
			SetPitchVariation(randomPitch);
			SetVolumeVariation(randomVolume);
		}
	}
}