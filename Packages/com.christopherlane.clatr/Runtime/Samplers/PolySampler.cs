// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/* Poly Sampler
	 * 
	 * This is a multi-voice multisampler.
	 * 
	 * The PolySampler is most useful for playing a sound that has several variations.
	 * 
	 * A variety of samples can be used, good for providing variation samples. The samples can be cycled with varying
	 * cycle patterns like linear, random, or shuffle (random through all options then resets).
	 * 
	 * The PolySampler uses a prefab for what each Voice should be. This voice prefab should include an AudioSource and
	 * some form of CLATRSampler, usually just a Simple Sampler. Having multiple voices allows sounds to overlap if multiple 
	 * Play() messages are requested back to back.
	 * 
	 * The PolySampler can also override a Sampler's prefab settings for ADSR, master volume/pitch, and Randomizations. 
	 */

	[AddComponentMenu("CLATR/Samplers/_deprecated/Poly Sampler")]
	public class PolySampler : CLATRSampler
	{
		private struct PolySamplerVoice
		{
			public GameObject voiceObject;
			public CLATRSampler sampler;
		}

        /// <summary>
		/// <para>A prefab used for playing PolySampler voices.</para>
		/// <para>Must contain a Sampler and an AudioEnvelope.
        /// </summary>
		public GameObject voicePrefab;

        /// <summary>
        /// Whether to override the prefab's Sampler settings with custom ones.
        /// </summary>
		public bool overridePrefabSettings;

        /// <summary>
        /// The audio clips to play using this polysampler.
        /// </summary>
		public AudioClip[] samples;

		[SerializeField]
		private CycleMode sampleCycleMode;

		[SerializeField, Range(1, 64)]
		private int numberOfVoices = 1;

		IntLinearCycle voiceCycler;
		ICycleable<int> sampleCycler;
		int nextVoiceNumber;

        /// <summary>
		/// If overriding voice prefab settings: Set the minimum file start position (in %) of all voices.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float minStartPosition;

        /// <summary>
		/// If overriding voice prefab settings: Set the maximum file start position (in %) of all voices.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float maxStartPosition;

		List<PolySamplerVoice> voicePool;
		AudioClip clipOverride;

		float pan = 0.0f;
		bool panOverride = false;

		void Awake()
		{
			samplerEventDispatcher = new SamplerEventDispatcher();
			SetupVoiceCycler();
			SetupSampleCycler();
			SetupVoicePool();
            
			clipOverride = null;

            isInitialized = true;
            SendOnSamplerInitialized();
        }

		void Start()
		{
			if (overridePrefabSettings) PushSettingsToSubSamplers();       
		}

        /// <summary>
        /// Push this Samplers settings down to the subsampler voices that make up the PolySampler. Typically, this should only be called when the "override prefab settings" option is enabled.
        /// </summary>
		public void PushSettingsToSubSamplers()
		{
			if (voicePool != null)
			{
				foreach (PolySamplerVoice voice in voicePool)
				{
					voice.sampler.SetMasterPitch(masterPitch);
					voice.sampler.SetMasterVolume(masterVolume);
					voice.sampler.SetReverseChance(reverseChance);
					voice.sampler.SetPitchVariation(randomPitch);
					voice.sampler.SetVolumeVariation(randomVolume);
					voice.sampler.SetStartPositionRange(minStartPosition, maxStartPosition);
				}
			}
		}

		void SetupVoiceCycler()
		{
			voiceCycler = new IntLinearCycle();
            voiceCycler.Init(numberOfVoices);         
		}

		void SetupSampleCycler()
		{
			sampleCycler = CycleModeFactory.CreateIntCycle(sampleCycleMode);         
			sampleCycler.Init(samples.Length);
		}

        void SetupVoicePool()
		{
			voicePool = new List<PolySamplerVoice>();

            if (voicePrefab != null)
            {
                //Generate the voice objects 
                for (int i = 0; i < numberOfVoices; ++i)
                {
                    PolySamplerVoice newVoiceInstance = new PolySamplerVoice();
                    newVoiceInstance.voiceObject = Instantiate(voicePrefab, transform);
					newVoiceInstance.sampler = newVoiceInstance.voiceObject.GetComponent<CLATRSampler>();
                    voicePool.Add(newVoiceInstance);
                }
            }
            else
            {
                Debug.LogWarning("No Voice Prefab assigned to Polysampler " + this.name);
            }


		}

		void PrepareNextVoice()
		{
			nextVoiceNumber = voiceCycler.GetNext();
			voicePool[nextVoiceNumber].sampler.Stop();
            
			if (clipOverride != null)
			{
				voicePool[nextVoiceNumber].sampler.LoadClip(clipOverride);
				clipOverride = null;
			}
			else
			{
				voicePool[nextVoiceNumber].sampler.LoadClip(samples[sampleCycler.GetNext()]);
			}
		}

		#region Implementing ISampler

		public override void LoadClip(AudioClip clip)
		{
			//Load the next played voice with the requested clip, so we just store it at first.
			clipOverride = clip;
		}

		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			externalEventStartDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStart += externalEventStartDelay;

			PrepareNextVoice();
            if (panOverride)
            {
				voicePool[nextVoiceNumber].sampler.SetPanPosition(pan);
			}
			voicePool[nextVoiceNumber].sampler.Play(volumeScale, pitchScale, currentScheduledStart, randomClipPosition);

			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			externalEventStopDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestStop();

			currentScheduledStop = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStop += externalEventStopDelay;

			foreach (PolySamplerVoice voice in voicePool)
			{
				voice.sampler.Stop(currentScheduledStop, releaseTimeOverride);
			}
			samplerEventDispatcher.SendOnSamplerDidRequestStop();
		}

		public override void SetLoopMode(bool loopState)
		{
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.SetLoopMode(loopState);
            }   
		}

		public override bool GetLoopMode()
        {
			if (voicePool.Count > 0)
			{
				return voicePool[0].sampler.GetLoopMode();
			}

			return false;
        }

        public override void SetPanPosition(float panning)
        {
			pan = panning;
			panOverride = true;
        }

        public override void SetMasterPitch(float pitch)
		{
			masterPitch = pitch;
			foreach (PolySamplerVoice voice in voicePool)
			{
				voice.sampler.SetMasterPitch(pitch);
			}
		}

		public override void SetMasterVolume(float volume)
		{
			masterVolume = volume;
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.SetMasterVolume(volume);
            }         
		}

		public override bool IsPlaying()
		{
			bool playingVoiceFound = false;
			foreach (PolySamplerVoice voice in voicePool)
			{
				if (voice.sampler.IsPlaying())
				{
					playingVoiceFound = true;
					break;
				}
			}         
			return playingVoiceFound;
		}

		public override void SetStartPositionRange(float min, float max)
		{
			minStartPosition = min;
			maxStartPosition = max;
			foreach (PolySamplerVoice voice in voicePool)
			{
				voice.sampler.SetStartPositionRange(min, max);
			}         
		}

		public override void SetStartDelayRange(float min, float max)
        {
			minStartDelay = min;
			maxStartDelay = max;
            foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.SetStartDelayRange(min, max);
            }
        }

		public override void SetPitchVariation(float amount)
		{
			randomPitch = amount;
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.SetPitchVariation(amount);
            }                  
		}

		public override void SetVolumeVariation(float amount)
		{
			randomVolume = amount;
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.SetVolumeVariation(amount);
            }                  
		}

		public override void SetReverseChance(float chance)
		{
			reverseChance = chance;
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.SetReverseChance(chance);
            }                  
		}

		public override void RegisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            foreach (PolySamplerVoice voice in voicePool)
            {
                voice.sampler.RegisterEventPitchModulator(modulator);
            }
        }

		public override void RegisterPitchModulator(CLATRModulator<float> modulator)
		{
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.RegisterPitchModulator(modulator);
            }                           
		}

		public override void RegisterVolumeModulator(CLATRModulator<float> modulator)
		{
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.RegisterVolumeModulator(modulator);
            }                           
		}

		public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {
            foreach (PolySamplerVoice voice in voicePool)
            {
                voice.sampler.UnregisterEventPitchModulator(modulator);
            }
        }

		public override void UnregisterPitchModulator(CLATRModulator<float> modulator)
		{
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.UnregisterPitchModulator(modulator);
            }                           
		}

		public override void UnregisterVolumeModulator(CLATRModulator<float> modulator)
		{
			foreach (PolySamplerVoice voice in voicePool)
            {
				voice.sampler.UnregisterVolumeModulator(modulator);
            }                           
		}

		public override void CancelPendingStopRequests(){
			foreach (PolySamplerVoice voice in voicePool)
			{
				voice.sampler.CancelPendingStopRequests();
			}      
		}

		public override GameObject GetGameObject()
		{
			return gameObject;
		}
		#endregion

	}
}