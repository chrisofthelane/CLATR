// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/* Simple Zone Sampler
	 * 
	 * Provides additional sampler-inspired features to a standard Audio Source.
	 * 
	 * The Simple Zone Sampler is most useful as a simple way to have a sampler that plays a 1 directional zone map.
	 * 
	 * Communicates with an AudioEnvelope object to handle ADSR behaviors, which get
	 * started at the same time as the Sampler plays.
	 * 
	 * Randomizations of volume and pitch allow for variability in sounds as they are repeatedly triggered. These
	 * randomizations are re-rolled at the start of each new Play() call.
	 * 
	 * A Start Position range allows for randomizing where in the file to begin playback. This allows designers to 
	 * create a single steady looping file with natural ebbs and flows, but repeated Play() calls will start at
	 * different points, providing more variation.
	 * 
	 * The Event Pitch and Event Volume values are determined at the start of a new play message and then stay constant
	 * until the next play message.
	 * 
	 * Continuously-changing modulation signals for pitch and volume can also be used and stack on top of the 
	 * per-play changes. These continuous modulators register with the ModulationDestination object, which keeps
	 * track of all incoming modulation sources for that parameter and combines them.
	 *
	 * Settings in the AudioSource are still respected, such as Loop, Play On Awake, and spatializer settings.
	 */

	[AddComponentMenu("CLATR/Samplers/_deprecated/Simple Zone Sampler")]
	[RequireComponent(typeof(AudioSource))]
	public class SimpleZoneSampler : SingleAudioSourceSampler
	{
		/// <summary>
        /// Collection of zone maps this Sampler will play samples from.
        /// </summary>
        public SamplerZoneMap zoneMap;

		public enum ControlSource
        {
            IntReference,
            FromVolume,
            FromPitch
        }     

		public ControlSource rangeController;

		public IntReference rangeReference;
        
		int currentRangeValue;

		public ScaledValueFilter volumeRange = new ScaledValueFilter(0f, 1f, 0f, 100f);
		public ScaledValueFilter pitchRange = new ScaledValueFilter(0f, 3f, 0f, 100f);

		List<SimpleZoneSampleLoader> zoneLoaders;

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

		/// <summary>
		/// (optional) The AudioEnvelope to use alongside this sampler. Will trigger to stop/stop alongside playback start/stop.
        /// </summary>
		public AudioEnvelopeBase volumeEnvelope;
		
		bool isReversed;

		float eventVolume = 1.0f;
		float eventPitch = 1.0f;

		float eventVolumeScale = 1.0f;
		float eventPitchScale = 1.0f;

		//Last values actually pushed to the AudioSource. NaN so the first apply always writes.
		float lastAppliedVolume = float.NaN;
		float lastAppliedPitch = float.NaN;
        
		IEnumerator scheduledStopCoroutine;
		IEnumerator scheduledReleaseCoroutine;

		const float sampler_stop_delay = 0.25f;
		
		protected override void Awake()
		{
			SetupZoneLoaders();
			base.Awake();
		}

		void OnEnable()
        {
            if (playOnAwake)
            {
                Play();
            }
        }
		
		private void OnDisable()
		{
			StopAllCoroutines();
			scheduledStopCoroutine = null;
			scheduledReleaseCoroutine = null;
		}

		void SetupZoneLoaders()
        {
			zoneLoaders = new List<SimpleZoneSampleLoader>();

            foreach (SamplerZoneAssignment assignment in zoneMap.zoneAssignments)
            {
                SimpleZoneSampleLoader zoneLoader = new SimpleZoneSampleLoader(assignment);
                zoneLoaders.Add(zoneLoader);
            }
        }

		#region Implementing ISampler

		public override void LoadClip(AudioClip clip)
		{
			audioSource.clip = clip;
			clipOverride = true;
		}
        
		public override void SetLoopMode(bool loopState)
		{
			audioSource.loop = loopState;
		}

		public override bool GetLoopMode()
        {
			return audioSource.loop;
        }

		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			//Reset external delay before sending the play request, in case any listeners will add to the start delay.
			externalEventStartDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStart += externalEventStartDelay;

			double startDelay = (double)Random.Range(minStartDelay, maxStartDelay);

			UpdateRangeValue(volumeScale, pitchScale);

			float zonePitchScale = 1.0f;
			float zoneVolumeScale = 1.0f;

			if (!clipOverride)
			{
				foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders)
                {
                    if (zoneLoader.ZonePlaysOnPlay() && zoneLoader.ZoneAssignment().InRange(currentRangeValue))
                    {
						audioSource.clip = zoneLoader.GetNextSample();
						zonePitchScale = zoneLoader.GetZonePitch();
						zoneVolumeScale = zoneLoader.GetZoneVolume();
						SetLoopMode(zoneLoader.GetZoneLooping());
						break;
                    }
                }
			}
			else
			{
				clipOverride = false;
			}

			StartVolumeEnvelope(currentScheduledStart, startDelay);

			eventVolumeScale = volumeScale * zoneVolumeScale;
			eventPitchScale = pitchScale * zonePitchScale;         

			CalculateEventPitch();
			CalculatePlaybackDirection();
			CalculateEventVolume();
			ApplyModulators();
			if (audioSource.clip != null)
			{
				if (randomClipPosition) {
					audioSource.timeSamples = Random.Range(0, audioSource.clip.samples);
				} else {
					audioSource.timeSamples = CalculateStartPosition();
				}
			}

            //Play the sound.
			audioSource.PlayScheduled(currentScheduledStart + startDelay);

			isPlaying = true;
            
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

            if (volumeEnvelope && releaseTimeOverride > 0)
            {
                volumeEnvelope.SetReleaseTimeOverride(releaseTimeOverride);
            }

            // If there's a release time, don't stop immediately, trigger the release state of the envelope.
            if (volumeEnvelope && volumeEnvelope.HasRelease())
			{
				if (volumeEnvelope.GetState() != AHDSREnvelopeState.Release)
				{
					if (currentScheduledStop > AudioSettings.dspTime)
					{
						float scheduledDelay = (float)(currentScheduledStop - AudioSettings.dspTime);
						scheduledReleaseCoroutine = DelayReleaseEnvelope(scheduledDelay);
						StartCoroutine(scheduledReleaseCoroutine);
                        //Add a little extra delay as buffer on the sampler stop.
                        scheduledStopCoroutine = DelaySamplerStop(scheduledDelay + volumeEnvelope.ReleaseTime() + sampler_stop_delay);
                        StartCoroutine(scheduledStopCoroutine);
					}
					else
					{
						volumeEnvelope.ReleaseEnvelope();
                        scheduledStopCoroutine = DelaySamplerStop(volumeEnvelope.ReleaseTime() + sampler_stop_delay);
                        StartCoroutine(scheduledStopCoroutine);
					}               
				}
			}
			else
			{
				if (currentScheduledStop > AudioSettings.dspTime)
				{
					audioSource.SetScheduledEndTime(currentScheduledStop);
					if (volumeEnvelope)
                    {
						volumeEnvelope.StopEnvelope((float)(currentScheduledStop - AudioSettings.dspTime));
                    } 
				}
				else
				{
					audioSource.Stop();
					if (volumeEnvelope)
                    {
                        volumeEnvelope.StopEnvelope();  
                    } 
				}            
			}

			samplerEventDispatcher.SendOnSamplerDidRequestStop();
		}

        public override void SetPanPosition(float panning)
        {
			audioSource.panStereo = panning;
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
			if (scheduledStopCoroutine != null)
			{
				StopCoroutine(scheduledStopCoroutine);
				scheduledStopCoroutine = null;
			}
			if (scheduledReleaseCoroutine != null)
			{
				StopCoroutine(scheduledReleaseCoroutine);
				scheduledReleaseCoroutine = null;
			}
		}

		public override GameObject GetGameObject()
		{
			return gameObject;
		}

		#endregion
		// END OF ISAMPLER IMPLEMENTATION

		void CalculateEventVolume()
		{
			float volumeVariation = 1.0f - Random.Range(0.0f, randomVolume);
			eventVolume = masterVolume * eventVolumeScale * volumeVariation;
		}

		void CalculateEventPitch()
		{
			eventPitch = masterPitch * eventPitchScale * eventPitchModulators.GetModulation();
			float pitchVariation = eventPitch * Random.Range(-randomPitch, randomPitch);
			eventPitch += pitchVariation;
		}

		void CalculatePlaybackDirection()
		{
			if (Random.value < reverseChance)
			{
				eventPitch *= -1.0f;
			}
			isReversed = eventPitch < 0;
		}

		int CalculateStartPosition()
		{
			int startPos = Mathf.FloorToInt(audioSource.clip.samples * Random.Range(minStartPosition, maxStartPosition));

			//Reversing an audio source that starts at the beginning of the file will just play silence,
			//   so move the playhead to the end of the file if that would have been the case.
			if (startPos > 0)
			{
				if (startPos < audioSource.clip.samples)
				{
					return startPos;
				}
				else
				{
					startPos = isReversed ? audioSource.clip.samples - 1 : 0;               
				}
			}
			else
			{
				if (isReversed)
				{
					startPos = audioSource.clip.samples - 1;
				}
			}

			return startPos;
		}

		protected void Update()
		{
			//Watch for outside changes to the audio source, and end the envelope if the audio source as stopped.
			if (isPlaying)
			{
				if (!audioSource.isPlaying)
                {
                    if (volumeEnvelope && volumeEnvelope.IsEnveloping())
                    {
                        volumeEnvelope.StopEnvelope();
                    }
                    isPlaying = false;
                }
			}
		}

		//Update late, after all potential modulators have been updated in their respective 
		// Update() calls, and have now contributed to the modulation total.
		void LateUpdate()
		{
			ApplyModulators();
		}

		void ApplyModulators()
		{
			//Native property setters, hit every LateUpdate - skip no-op writes.
			float newVolume = eventVolume * volumeModulators.GetModulation();
			if (newVolume != lastAppliedVolume)
			{
				audioSource.volume = newVolume;
				lastAppliedVolume = newVolume;
			}

			float newPitch = eventPitch * pitchModulators.GetModulation();
			if (newPitch != lastAppliedPitch)
			{
				audioSource.pitch = newPitch;
				lastAppliedPitch = newPitch;
			}
		}

		IEnumerator DelayReleaseEnvelope(float waitInSeconds = 0)
        {
            yield return new WaitForSeconds(waitInSeconds);
            volumeEnvelope.ReleaseEnvelope();
        }

        IEnumerator DelayAttackEnvelope(float waitInSeconds = 0)
        {
            yield return new WaitForSeconds(waitInSeconds);
            volumeEnvelope.StartEnvelope();
        }

        IEnumerator DelaySamplerStop(float waitInSeconds = 0)
        {
            yield return new WaitForSeconds(waitInSeconds);
            audioSource.Stop();
            isPlaying = false;
        }

        void UpdateRangeValue(float volumeScale, float pitchScale)
		{
			switch (rangeController)
            {
				case ControlSource.IntReference:
					currentRangeValue = rangeReference.Value;
                    break;
                case ControlSource.FromVolume:
                    float inVolume = volumeScale;
                    volumeRange.ProcessInput(ref inVolume);
					currentRangeValue = (int)inVolume;
                    break;
                case ControlSource.FromPitch:
                    float inPitch = Mathf.Abs(pitchScale);
                    pitchRange.ProcessInput(ref inPitch);
					currentRangeValue = (int)inPitch;
                    break;
            }
		}
        
		private void StartVolumeEnvelope(double scheduledTime, double startDelay = 0)
        {
            // Trigger any attached envelope to start at the scheduled time.    
            if (volumeEnvelope)
            {
                float envelopeStartDelay = (float)startDelay;
                //Add future-scheduled delay to the initial sampler delay.
                if (scheduledTime > AudioSettings.dspTime)
                {
                    envelopeStartDelay += (float)(scheduledTime - AudioSettings.dspTime);
                }

                if (envelopeStartDelay > 0)
                {
                    StartCoroutine(DelayAttackEnvelope(envelopeStartDelay));
                }
                else
                {
                    volumeEnvelope.StartEnvelope();
                }

                // We want to automatically stop samplers with envelopes that don't sustain when the envelope ends.
                if (volumeEnvelope.DoesNotSustain())
                {
                    float stopDelay = envelopeStartDelay + volumeEnvelope.AttackHoldDecayTime() + sampler_stop_delay;
                    scheduledStopCoroutine = DelaySamplerStop(stopDelay);
                    StartCoroutine(scheduledStopCoroutine);
                }
            }
        }
	}
}
