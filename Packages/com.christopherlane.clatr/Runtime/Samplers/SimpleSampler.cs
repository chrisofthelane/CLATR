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
	/* Simple Sampler
	 * 
	 * Provides additional sampler-inspired features to a standard Audio Source.
	 * 
	 * The Simple Sampler is most useful as a simple way to add variation and enveloping to a sound.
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

	/// <summary>
	/// A single-voice sampler. Each play picks a clip (from the AudioSource, a fixed clip, a sampler zone or a zone map), applies per-note volume, pitch, reverse and start variation, and can drive an AHDSR volume envelope. A new play replaces the current note unless legato is on.
	/// </summary>
	[AddComponentMenu("CLATR/Samplers/Simple Sampler")]
	[DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder)]
	public class SimpleSampler : SingleAudioSourceSampler
	{
		/// <summary>
		/// The earliest point in the clip a note can start from, as a fraction of its length (0 = the start, 1 = the end). Each note starts at a random point between this and <see cref="maxStartPosition"/>.
		/// </summary>
		[Range(0.0f, 1.0f)]
		public float minStartPosition;

		/// <summary>
		/// The latest point in the clip a note can start from, as a fraction of its length (0 = the start, 1 = the end).
		/// </summary>
		[Range(0.0f, 1.0f)]
		public float maxStartPosition;
		
        /// <summary>
        /// Set whether this clip should play synced with scheduled times. Useful when you need to play audio as if it were started earlier, or for synced multiplayer audio.
        /// </summary>
        public bool syncClipPositionToScheduledTime;
        
		/// <summary>
		/// (Optional) The volume envelope to start and stop along with the sampler. Its release plays before playback stops.
		/// </summary>
		public AudioEnvelopeBase volumeEnvelope;

		/// <summary>
		/// If true, the sampler stops when its volume envelope finishes releasing, so a release that ends early also ends playback.
		/// </summary>
		public bool envelopeStopsSampler = false;

		/// <summary>
		/// Whether a play request while a note is already playing starts a new note or continues the current one.
		/// </summary>
		public enum LegatoMode
		{
			/// <summary>Every play starts a new note.</summary>
			Never,
            /// <summary>
            /// Continue the current note only if the same clip was chosen again; a different clip starts a new note.
            /// </summary>
            NeverForNewSounds,
			/// <summary>Continue the current note whenever one is playing.</summary>
			Always,
		}
		/// <summary>
		/// Whether a play request while a note is playing starts a new note or continues the current one.
		/// </summary>
		public LegatoMode legatoMode = LegatoMode.Never;
		/// <summary>When continuing a note (legato), restart the volume envelope from its attack.</summary>
		public bool retriggerEnvelopeOnLegato;
		/// <summary>
		/// When continuing a note (legato), re-roll the per-note volume, pitch and reverse variation and re-read event-rate modulators.
		/// </summary>
		public bool retriggerEventModulatorsOnLegato;
        /// <summary>When continuing a note (legato) and a different clip was chosen, switch to the new clip.</summary>
        public bool allowNewClipsInLegato = false;

        /// <summary>Where the sampler gets the clip for each play.</summary>
        public enum ClipSource
		{
			/// <summary>The clip assigned to the AudioSource.</summary>
			AudioSource,
            /// <summary>The <see cref="audioClip"/> field.</summary>
            AudioClip,
            /// <summary>
            /// The next sample from a single <see cref="CLATR.SamplerZone"/>, with that zone's volume, pitch and play mode. A zone set to play on stop plays when the sampler is stopped, not when it plays.
            /// </summary>
            SamplerZone,
            /// <summary>
            /// The zone in a <see cref="SamplerZoneMap"/> whose range covers the current zone control value (see <see cref="zoneControlSource"/>). Zones set to play on stop play when the sampler is stopped.
            /// </summary>
            ZoneMap
		}
		[SerializeField]
		private ClipSource clipSource;

		/// <summary>The clip to play when the clip source is set to AudioClip.</summary>
		[SerializeField]
		public AudioClip audioClip;
        
		bool isReversed;
		
		float eventVolume = 1.0f;
		float eventPitch = 1.0f;

		//Last values actually pushed to the AudioSource. NaN so the first apply always writes.
		float lastAppliedVolume = float.NaN;
		float lastAppliedPitch = float.NaN;

		Coroutine scheduledStopCoroutine;
		Coroutine scheduledReleaseCoroutine;
		Coroutine scheduledAttackCoroutine;
		//DSP time at which the pending delayed envelope attack is due.
		double scheduledAttackDspTime;

		//Whether the current note comes from a OneShotOnStart zone, so a Stop call leaves it playing to its end.
		bool currentNotePlaysToEnd;
		//The same, for the clip UpdateClipToPlay just chose. It becomes currentNotePlaysToEnd once that clip plays.
		bool chosenClipPlaysToEnd;
		//The last play request's volume and pitch scales (before zone scaling) and zone range value, reused for stop clips.
		float lastPlayVolumeScale = 1.0f;
		float lastPlayPitchScale = 1.0f;
		int lastZoneRangeValue;

		//Set in Start. Play-on-awake waits for Start (so other components can register modulators in their Awake),
		//then behaves like AudioSource.playOnAwake and plays again whenever the component is re-enabled.
		bool hasStarted;
		//Set if Play is called before Start (typically by whoever just instantiated this voice). That request wins:
		//play-on-awake must not replace it with a default note a frame later.
		bool playRequestedBeforeStart;
		const float sampler_stop_delay = 0.1f;

		
        #region SampleZone variables      
        [SerializeField]
        private SamplerZone singleSamplerZone;
		private ICycleable<int> singleSampleZoneCycler;      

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

#endregion

		#region UnityEvents
		/// <inheritdoc/>
		protected override void Awake()
		{
			if (clipSource == ClipSource.ZoneMap)
			{
				SetupZoneMapLoaders();
			}

			if (clipSource == ClipSource.SamplerZone)
			{
				SetupSingleSamplerZone();
			}
			
			base.Awake();
		}

		private void OnEnable()
		{
			if (envelopeStopsSampler && volumeEnvelope)
			{
				volumeEnvelope.envelopeEventDispatcher.OnEnvelopeDidStop += StopSamplerFromEnvelope;
			}
			
			if (playOnAwake && hasStarted)
			{
				//Do not pre-select a clip here - Play() does it, and doing both double-advances the cycler.
				Play();
			}
		}

		private void Start()
		{
			hasStarted = true;
			if (playOnAwake && !playRequestedBeforeStart)
			{
				Play();
			}
		}

		void LateUpdate()
		{
			//Update late, after all potential modulators have been updated in their respective 
			//Update() calls, and have now contributed to the modulation total.
			ApplyModulators();

			//Watch for outside changes to the audio source, and end the envelope if the audio source as stopped.
			if (isPlaying)
			{            
				if (!audioSource.isPlaying)
				{
					//TODO: Consider whether this should be a Stop() call, which will trigger events.
					//A delayed attack that is already due (its coroutine can lag the DSP clock) must not start the envelope
					//on a sampler that has finished. One still in the future is left alone: the note hasn't started yet.
					if (AudioSettings.dspTime >= scheduledAttackDspTime)
					{
						CancelScheduledAttack();
					}
					if (volumeEnvelope && volumeEnvelope.IsEnveloping())
					{
						volumeEnvelope.StopEnvelope();
					}

					isPlaying = false;
				}
			}
		}
		
		private void OnDisable()
		{
			StopAllCoroutines();
			scheduledStopCoroutine = null;
			scheduledReleaseCoroutine = null;
			scheduledAttackCoroutine = null;
			
			if (envelopeStopsSampler && volumeEnvelope)
			{
				volumeEnvelope.envelopeEventDispatcher.OnEnvelopeDidStop -= StopSamplerFromEnvelope;
			}
		}

		#endregion
		
		#region Public Interface

		/// <summary>Sets the sampler zone to play from when the clip source is SamplerZone.</summary>
		/// <param name="newSamplerZone">The zone to play samples from.</param>
		public void SetSingleSampleZone(SamplerZone newSamplerZone)
		{
			if (singleSamplerZone != newSamplerZone)
			{
				singleSamplerZone = newSamplerZone;
				SetupSingleSamplerZone();	
			}
		}

		/// <summary>Sets the zone map to play from when the clip source is ZoneMap.</summary>
		/// <param name="newZoneMap">The zone map to play from.</param>
		public void SetZoneMap(SamplerZoneMap newZoneMap)
		{
			if (zoneMap != newZoneMap)
			{
				zoneMap = newZoneMap;
				SetupZoneMapLoaders();	
			}
		}
		
		#endregion

		#region Implementing ISampler
		
		/// <inheritdoc/>
		public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false){
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to play a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			if (!hasStarted) playRequestedBeforeStart = true;
			//Reset external delay before sending the play request, in case any listeners will add to the start delay.         
			externalEventStartDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStart += externalEventStartDelay;

			lastPlayVolumeScale = volumeScale;
			lastPlayPitchScale = pitchScale;

			// If there is a clip loaded externally (clip overridden), flip the override flag off and do not pick a new clip.
			if (clipOverride)
			{
				clipOverride = false;
				chosenClipPlaysToEnd = false;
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
            
			switch (legatoMode)
			{
				case LegatoMode.Never:
					PlayNew(volumeScale, pitchScale, scheduledTime, randomClipPosition);
					break;
				case LegatoMode.NeverForNewSounds:
					if (isPlaying && clipToPlay == audioSource.clip)
					{
						PlayLegato(volumeScale, pitchScale, scheduledTime, randomClipPosition);
					}
					else
					{
						PlayNew(volumeScale, pitchScale, scheduledTime, randomClipPosition);
					}
					break;
				case LegatoMode.Always:
					if (isPlaying)
					{
						PlayLegato(volumeScale, pitchScale, scheduledTime, randomClipPosition);
					}
					else
					{
						PlayNew(volumeScale, pitchScale, scheduledTime, randomClipPosition);                  
					}
					break;
			}
		}

		/// <summary>
		/// <para>Stops the sampler. If the volume envelope has a release, the release starts at the scheduled time and playback ends when it finishes; otherwise playback ends at the scheduled time. A stop at or before a note's scheduled start cancels that note.</para>
		/// <para>A note from a OneShotOnStart zone is left to play to its end. If a zone is set to play on stop (the single zone, or a zone map zone in range), its clip replaces the current note at the stop time instead: this sampler has one AudioSource, so the two can't overlap.</para>
		/// </summary>
		/// <param name="scheduledTime">DSP time to stop at. 0, or a time already past, stops now.</param>
		/// <param name="releaseTimeOverride">Release time in seconds for this stop only. 0 uses the envelope's own release.</param>
		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			StopNote(scheduledTime, releaseTimeOverride, stopRequested: true);
		}

		//stopRequested is false when the sampler stops itself because its envelope finished. That is not a Stop call, so it
		//neither plays a stop clip (a stop clip's own envelope would then trigger another, forever) nor spares a
		//OneShotOnStart note (its envelope has already ended it).
		private void StopNote(double scheduledTime, float releaseTimeOverride, bool stopRequested)
		{
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to stop a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			
			// If we previously scheduled a stop command, cancel it so it does not cut this new stop request short.
            CancelScheduledStopCoroutines();

            externalEventStopDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestStop();

			currentScheduledStop = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStop += externalEventStopDelay;

            if (stopRequested)
            {
	            //A zone set to play on stop: its clip replaces the current note at the stop time. (Coroutines and
	            //playback need an active sampler; a disabled one just stops.)
	            if (isActiveAndEnabled && TryGetStopZoneClip(out AudioClip stopClip, out float stopVolumeScale, out float stopPitchScale))
	            {
		            //Announce the stop before the stop clip's play, so listeners such as EnvelopeToSamplerMods release
		            //and then restart for the stop clip, rather than the other way round.
		            samplerEventDispatcher.SendOnSamplerDidRequestStop();
		            float stopClipDelay = (float)(currentScheduledStop - AudioSettings.dspTime);
		            if (stopClipDelay > 0)
		            {
			            //Kept in scheduledStopCoroutine, so a Play or CancelPendingStopRequests before then cancels it.
			            scheduledStopCoroutine = StartCoroutine(DelayPlayStopClip(stopClipDelay, stopClip, stopVolumeScale, stopPitchScale));
		            }
		            else
		            {
			            PlayStopClip(stopClip, stopVolumeScale, stopPitchScale);
		            }
		            return;
	            }

	            //A note from a OneShotOnStart zone plays to its end.
	            if (currentNotePlaysToEnd && isPlaying)
	            {
		            samplerEventDispatcher.SendOnSamplerDidRequestStop();
		            return;
	            }
            }

            //A note scheduled to start later has a pending envelope attack. If this stop comes at or before that start,
            //the note is cancelled outright: no release (any release under way belongs to the previous note), just end
            //the AudioSource at the stop time. If the stop comes after it, the note still starts, then stops below.
            bool cancelledPendingNote = false;
            if (scheduledAttackCoroutine != null && currentScheduledStop <= scheduledAttackDspTime)
            {
	            CancelScheduledAttack();
	            cancelledPendingNote = true;
            }

            if (scheduledAttackCoroutine != null && volumeEnvelope)
            {
	            //The envelope is still Off until its attack fires, so its state can't decide release-or-cut yet.
	            float stopDelay = (float)(currentScheduledStop - AudioSettings.dspTime);
	            if (volumeEnvelope.HasRelease() || releaseTimeOverride > 0)
	            {
		            //Decide when the stop time arrives (after the attack has started).
		            scheduledReleaseCoroutine = StartCoroutine(DelayReleaseThenStop(stopDelay, releaseTimeOverride));
	            }
	            else
	            {
		            //No release: end the audio sample-accurately. LateUpdate stops the envelope once the AudioSource stops.
		            ScheduleAudioSourceEnd(currentScheduledStop);
	            }
	            samplerEventDispatcher.SendOnSamplerDidRequestStop();
	            return;
            }

            if (volumeEnvelope && releaseTimeOverride > 0)
            {
                volumeEnvelope.SetReleaseTimeOverride(releaseTimeOverride);
            }

			// If there's a release time, don't stop immediately, trigger the release state of the envelope.
			if (VolumeEnvelopeShouldDelayRelease() && !cancelledPendingNote)
			{
				//If envelope is already releasing, just get the remaining time instead of the full release length.
				float releaseTime = volumeEnvelope.GetState() == AHDSREnvelopeState.Release ? volumeEnvelope.RemainingSegmentTime() : volumeEnvelope.ReleaseTime();

				if (releaseTimeOverride > 0) {
					releaseTime = releaseTimeOverride;
				}
				
                //For future-scheduled stop events, we setup delayed coroutines for the envelope and sampler stopping.
				if (currentScheduledStop > AudioSettings.dspTime)
				{
					float scheduledDelay = (float)(currentScheduledStop - AudioSettings.dspTime);
					scheduledReleaseCoroutine = StartCoroutine(DelayReleaseEnvelope(scheduledDelay));

					//Add a little extra delay as buffer on the sampler stop.
					scheduledStopCoroutine = StartCoroutine(DelaySamplerStop(scheduledDelay + releaseTime + sampler_stop_delay));
				}
				else
				{
					volumeEnvelope.ReleaseEnvelope();
					scheduledStopCoroutine = StartCoroutine(DelaySamplerStop(releaseTime + sampler_stop_delay));
				}                           
			}
			else
			{
				if (currentScheduledStop > AudioSettings.dspTime)
				{
					ScheduleAudioSourceEnd(currentScheduledStop);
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

		/// <inheritdoc/>
		public override void CancelPendingStopRequests(){
			CancelScheduledStopCoroutines();
			//Non-release stops also hand the envelope a delayed stop; take that back too.
			if (volumeEnvelope) volumeEnvelope.CancelPendingStop();

			//We also need to reverse an envelope that's already started releasing.
			if (volumeEnvelope && volumeEnvelope.GetState() == AHDSREnvelopeState.Release) {
				volumeEnvelope.StartEnvelope();
			}
			//We need to cancel out any already scheduled audiosource stops.
			ClearScheduledAudioSourceEnd(force: true);
		}

		/// <inheritdoc/>
		public override void SetStartPositionRange(float min, float max)
		{
			minStartPosition = min;
			maxStartPosition = max;
		}

		/// <inheritdoc/>
		public override void SetLoopMode(bool loopState)
		{
			audioSource.loop = loopState;
		}

		/// <inheritdoc/>
		public override bool GetLoopMode()
		{
			return audioSource.loop;
		}
		
		#endregion
		// END OF ISAMPLER IMPLEMENTATION

		private void CancelScheduledStopCoroutines()
		{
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

		private void CancelScheduledAttack()
		{
			if (scheduledAttackCoroutine != null)
			{
				StopCoroutine(scheduledAttackCoroutine);
				scheduledAttackCoroutine = null;
			}
		}

		private void SetupSingleSamplerZone()
		{
			if (singleSamplerZone == null)
			{
				Debug.LogWarning("Attempting to setup sample zones without a sample zone assigned. A zone will need to be assigned before play requests can be fulfilled.", this);
				return;
			}
			singleSampleZoneCycler = CycleModeFactory.CreateIntCycle(singleSamplerZone.sampleSelectMode);
			singleSampleZoneCycler.Init(singleSamplerZone.samples.Count);
		}

		private void SetupZoneMapLoaders()
		{
			if (zoneMap == null)
			{
				Debug.LogWarning("Attempting to setup sample zones without a zonemap assigned. A zonemap will need to be assigned before play requests can be fulfilled.", this);
				return;
			}

			zoneLoaders = new List<SimpleZoneSampleLoader>();

			foreach (SamplerZoneAssignment assignment in zoneMap.zoneAssignments)
			{
				SimpleZoneSampleLoader zoneLoader = new SimpleZoneSampleLoader(assignment);
				zoneLoaders.Add(zoneLoader);
			}
		}
		
		private void PlayNew(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			// A synced start can be out of range for the clip, in which case we abort. Check that first,
			// before touching the AudioSource or this sampler's pitch, so an aborted request leaves the current note alone.
			int syncedSamplePosition = 0;
            if (syncClipPositionToScheduledTime && ScheduledTimeIsNonDefault(scheduledTime) && scheduledTime < AudioSettings.dspTime)
            {
	            syncedSamplePosition = GetSyncedSamplePosition(scheduledTime, clipToPlay, audioSource.loop);
	            if (syncedSamplePosition == -1)
	            {
		            //Requested start time was out of range for the clip, so abort playing entirely.
		            return;
	            }
            }

			currentNotePlaysToEnd = chosenClipPlaysToEnd;
			audioSource.clip = clipToPlay;

			// Determine pitch and playback direction before the start position: CalculateStartPosition() depends on isReversed.
			CalculateEventPitch(pitchScale);
			CalculatePlaybackDirection();

			// Determine clip position, either the synced position or a random/ranged start.
            if (syncClipPositionToScheduledTime)
            {
                audioSource.timeSamples = syncedSamplePosition;
            }
            else
            {
	            if (randomClipPosition) {
		            audioSource.timeSamples = Random.Range(0, audioSource.clip.samples);
	            } else {
		            audioSource.timeSamples = CalculateStartPosition();    
	            }
            }

            // If we previously scheduled a stop command, cancel it so we don't stop our new play request.
			CancelScheduledStopCoroutines();

			//Scheduled times earlier than now should use now, so that a delay can still be added.
            double startTime = System.Math.Max((double)scheduledTime, AudioSettings.dspTime);
            double startDelay = (double)Random.Range(minStartDelay, maxStartDelay) + externalEventStartDelay;

			StartVolumeEnvelope(scheduledTime, startDelay);

            // Determine volume settings for this event (pitch and direction were set above)
            CalculateEventVolume(volumeScale);
            ApplyModulators();

            // Play the sound.
            audioSource.PlayScheduled(startTime + startDelay);
            //Clear any end time a previous Stop scheduled on this AudioSource, so it can't cut off this new sound
            //(matters for reused/pooled voices).
            ClearScheduledAudioSourceEnd();
            currentScheduledStart = startTime + startDelay;
            isPlaying = true;
			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

		private void PlayLegato(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			currentNotePlaysToEnd = chosenClipPlaysToEnd;
			//Scheduled times earlier than now should use now, so that a delay can still be added.
            double startTime = System.Math.Max((double)scheduledTime, AudioSettings.dspTime);
            double startDelay = (double)Random.Range(minStartDelay, maxStartDelay) + externalEventStartDelay;

			// If we previously scheduled a stop command, cancel it so we don't stop our new play request.
			CancelScheduledStopCoroutines();
			//Also cancel a stop already handed to the AudioSource and envelope (non-release stops schedule both).
			ClearScheduledAudioSourceEnd();
			if (volumeEnvelope) volumeEnvelope.CancelPendingStop();

			if (retriggerEnvelopeOnLegato)
			{
				StartVolumeEnvelope(scheduledTime, startDelay);
			}
			else if (volumeEnvelope && volumeEnvelope.GetState() == AHDSREnvelopeState.Release)
			{
				//The stop that started this release was just cancelled. Without this, the envelope would
				//finish releasing to silence and the sampler would keep "playing" with no sound.
				volumeEnvelope.StartEnvelope();
			}

			// Determine pitch and volume settings for this event
			if (retriggerEventModulatorsOnLegato)
			{
				CalculateEventPitch(pitchScale);
				CalculatePlaybackDirection();
				CalculateEventVolume(volumeScale);
				ApplyModulators();
			}

			if (allowNewClipsInLegato && audioSource.clip != clipToPlay)
			{
				audioSource.clip = clipToPlay;
				if (randomClipPosition) {
					audioSource.timeSamples = Random.Range(0, audioSource.clip.samples);
				} else {
					audioSource.timeSamples = CalculateStartPosition();
				}
				audioSource.PlayScheduled(startTime + startDelay);
			}

            currentScheduledStart = startTime + startDelay;
			isPlaying = true;
			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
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

				CancelScheduledAttack();
				if (envelopeStartDelay > 0)
				{
					scheduledAttackCoroutine = StartCoroutine(DelayAttackEnvelope(envelopeStartDelay));
					scheduledAttackDspTime = AudioSettings.dspTime + envelopeStartDelay;
				}
				else
				{
					volumeEnvelope.StartEnvelope();
				}
			}
		}
		
		private void UpdateClipToPlay(ref float volumeScale, ref float pitchScale)
		{
			switch (clipSource)
			{
				case ClipSource.AudioSource:
					clipToPlay = audioSource.clip;
					chosenClipPlaysToEnd = false;
					break;
				case ClipSource.AudioClip:
					clipToPlay = audioClip;
					chosenClipPlaysToEnd = false;
					break;
				case ClipSource.SamplerZone:
					chosenClipPlaysToEnd = false;
					//A zone set to play on stop plays nothing on Play (see Stop).
					if (singleSamplerZone == null || singleSamplerZone.PlaysOnStop() || singleSamplerZone.samples == null || singleSamplerZone.samples.Count == 0) {
						clipToPlay = null;
					} else {
						if (singleSampleZoneCycler == null) SetupSingleSamplerZone();
						clipToPlay = singleSamplerZone.samples[singleSampleZoneCycler.GetNext()];
						pitchScale *= singleSamplerZone.zonePitch;
						volumeScale *= singleSamplerZone.zoneVolume;
						SetLoopMode(singleSamplerZone.IsLooping());	
						chosenClipPlaysToEnd = singleSamplerZone.IsOneShotOnStart();
					}
					break;
				case ClipSource.ZoneMap:
					//Clear first: if no zone covers the current range, nothing should play (rather than the previous clip).
					clipToPlay = null;
					chosenClipPlaysToEnd = false;
					if (zoneMap != null) {
						if (zoneLoaders == null) SetupZoneMapLoaders();
						int currentZoneRange = GetCurrentZoneRangeValue(volumeScale, pitchScale);
						//Kept for Stop, which plays the stop zone in range at the time of the last play.
						lastZoneRangeValue = currentZoneRange;
						foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders)
						{
							if (zoneLoader.ZonePlaysOnPlay() && zoneLoader.ZoneAssignment().InRange(currentZoneRange))
							{
								clipToPlay = zoneLoader.GetNextSample();
								pitchScale *= zoneLoader.GetZonePitch();
								volumeScale *= zoneLoader.GetZoneVolume();
								SetLoopMode(zoneLoader.GetZoneLooping());
								chosenClipPlaysToEnd = zoneLoader.ZoneIsOneShotOnStart();
								break;
							}
						}	
					}
					break;
			}
		}

		/// <summary>
		/// Finds the clip a Stop call should play: the next sample of the single zone if it is set to play on stop, or of
		/// the zone map's stop zone covering the last play's zone range value. Its volume and pitch scales are the last
		/// play's, scaled by the stop zone's own.
		/// </summary>
		private bool TryGetStopZoneClip(out AudioClip stopClip, out float volumeScale, out float pitchScale)
		{
			stopClip = null;
			volumeScale = lastPlayVolumeScale;
			pitchScale = lastPlayPitchScale;
			switch (clipSource)
			{
				case ClipSource.SamplerZone:
					if (singleSamplerZone == null || !singleSamplerZone.PlaysOnStop() || singleSamplerZone.samples == null || singleSamplerZone.samples.Count == 0) return false;
					if (singleSampleZoneCycler == null) SetupSingleSamplerZone();
					stopClip = singleSamplerZone.samples[singleSampleZoneCycler.GetNext()];
					volumeScale *= singleSamplerZone.zoneVolume;
					pitchScale *= singleSamplerZone.zonePitch;
					break;
				case ClipSource.ZoneMap:
					if (zoneMap == null) return false;
					if (zoneLoaders == null) SetupZoneMapLoaders();
					foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders)
					{
						if (zoneLoader.ZonePlaysOnStop() && zoneLoader.ZoneAssignment().InRange(lastZoneRangeValue))
						{
							stopClip = zoneLoader.GetNextSample();
							volumeScale *= zoneLoader.GetZoneVolume();
							pitchScale *= zoneLoader.GetZonePitch();
							break;
						}
					}
					break;
			}
			return stopClip != null;
		}

		//Plays a stop clip as a new, non-looping note. It replaces whatever is playing, and a later Stop stops it like any note.
		private void PlayStopClip(AudioClip stopClip, float volumeScale, float pitchScale)
		{
			clipToPlay = stopClip;
			chosenClipPlaysToEnd = false;
			SetLoopMode(false);
			PlayNew(volumeScale, pitchScale);
		}

		//Unscaled time, like the other delayed stops: the stop time is on the DSP clock, which ignores Time.timeScale.
		IEnumerator DelayPlayStopClip(float waitInSeconds, AudioClip stopClip, float volumeScale, float pitchScale)
		{
			yield return new WaitForSecondsRealtime(waitInSeconds);
			//Cleared first: PlayNew cancels scheduledStopCoroutine, which is this coroutine.
			scheduledStopCoroutine = null;
			PlayStopClip(stopClip, volumeScale, pitchScale);
		}

		private bool VolumeEnvelopeShouldDelayRelease()
		{
			return (volumeEnvelope && volumeEnvelope.HasRelease() && volumeEnvelope.IsEnveloping());
		}	
		
		private void CalculateEventVolume(float eventVolumeScale)
		{
			float volumeVariation = 1.0f - Random.Range(0.0f, randomVolume);
			eventVolume = masterVolume * eventVolumeScale * volumeVariation;
		}

		private void CalculateEventPitch(float eventPitchScale)
		{
			eventPitch = masterPitch * eventPitchScale * eventPitchModulators.GetModulation();
			float pitchVariation = eventPitch * Random.Range(-randomPitch, randomPitch);
			eventPitch += pitchVariation;
		}

		private void CalculatePlaybackDirection()
		{
			if (Random.value < reverseChance)
			{
				eventPitch *= -1.0f;
			}
			isReversed = eventPitch < 0;
		}

		private int CalculateStartPosition()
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

		private void ApplyModulators()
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

		//These delays mirror DSP-scheduled playback, which ignores Time.timeScale, so they use unscaled time.
		//(With scaled time, pausing via timeScale = 0 would stop releases and stops from ever happening.)
		IEnumerator DelayReleaseEnvelope(float waitInSeconds = 0)
		{
			yield return new WaitForSecondsRealtime(waitInSeconds);
			scheduledReleaseCoroutine = null;
			volumeEnvelope.ReleaseEnvelope();
		}

		//Used by Stop when the note's attack has not started yet: whether to release or cut can only be decided
		//once the stop time arrives.
		IEnumerator DelayReleaseThenStop(float waitInSeconds, float releaseTimeOverride)
		{
			yield return new WaitForSecondsRealtime(waitInSeconds);
			scheduledReleaseCoroutine = null;

			if (volumeEnvelope && volumeEnvelope.IsEnveloping() && (releaseTimeOverride > 0 || volumeEnvelope.HasRelease()))
			{
				volumeEnvelope.ReleaseEnvelope(releaseTimeOverride);
				float releaseTime = volumeEnvelope.GetState() == AHDSREnvelopeState.Release ? volumeEnvelope.RemainingSegmentTime() : volumeEnvelope.ReleaseTime();
				scheduledStopCoroutine = StartCoroutine(DelaySamplerStop(releaseTime + sampler_stop_delay));
			}
			else
			{
				//The DSP and realtime clocks can drift, so the attack may not have fired yet; it must not fire after this.
				CancelScheduledAttack();
				audioSource.Stop();
				if (volumeEnvelope) volumeEnvelope.StopEnvelope();
				isPlaying = false;
			}
		}

		IEnumerator DelayAttackEnvelope(float waitInSeconds = 0)
        {
			yield return new WaitForSecondsRealtime(waitInSeconds);
			scheduledAttackCoroutine = null;
			volumeEnvelope.StartEnvelope();
        }

		IEnumerator DelaySamplerStop(float waitInSeconds = 0)
		{
			yield return new WaitForSecondsRealtime(waitInSeconds);
			CancelScheduledAttack();
			audioSource.Stop();
			isPlaying = false;
            scheduledStopCoroutine = null;
		}
		
		/// <summary>Finds how far into a clip to start when the scheduled play time has already passed.</summary>
		/// <param name="scheduledTime">The scheduled DSP time. A negative time counts back from DSP time 0.</param>
		/// <param name="clip">The clip to play.</param>
		/// <param name="looping">If true, the offset wraps around the clip length.</param>
		/// <returns>The sample position to start at, or -1 if it is past the end of a non-looping clip.</returns>
		private int GetSyncedSamplePosition(double scheduledTime, AudioClip clip, bool looping)
        {
			double startOffsetInSeconds;
                     
			if (scheduledTime < 0)
			{
				//For scheduled times before the start of DSP, you must add the negative time to the full DSP time.
				startOffsetInSeconds = AudioSettings.dspTime + (scheduledTime * -1);
			}
			else
			{
				//For scheduled times in the recent past, just get the difference between scheduled and DSP time.
				startOffsetInSeconds = AudioSettings.dspTime - scheduledTime;	
			}

			int samplePositionToPlay = (int)(startOffsetInSeconds * clip.frequency);

            //Account for looping clips where the scheduled time might have wrapped around the clip length.
            if (looping && samplePositionToPlay >= clip.samples)
            {
                samplePositionToPlay = samplePositionToPlay % clip.samples;

            }

			if (samplePositionToPlay < clip.samples){
				return samplePositionToPlay;
			} 
			else 
			{
				return -1;	
			}         
        }

		private bool ScheduledTimeIsNonDefault(double scheduledTime)
		{
			return (scheduledTime < 0 || scheduledTime > 0);
		}

		private int GetCurrentZoneRangeValue(float volumeScale, float pitchScale)
        {
			int currentZoneRangeValue = 0;
			switch (zoneControlSource)
            {
                case ZoneControlSource.IntReference:
                    currentZoneRangeValue = zoneRangeIntReference.Value;
                    break;
				case ZoneControlSource.Intensity:
					currentZoneRangeValue = intensityRating.Value;
					break;
                case ZoneControlSource.FromVolume:
                    float inVolume = volumeScale;
                    volumeZoneRange.ProcessInput(ref inVolume);
					currentZoneRangeValue = (int)inVolume;
                    break;
                case ZoneControlSource.FromPitch:
                    float inPitch = Mathf.Abs(pitchScale);
                    pitchZoneRange.ProcessInput(ref inPitch);
					currentZoneRangeValue = (int)inPitch;
                    break;
            }
			return currentZoneRangeValue;
        }

        private void StopSamplerFromEnvelope()
		{
			//A new note with a delayed attack is waiting to start. The envelope that just finished belongs to the
			//previous note, so it must not stop (and thereby cancel) the new one.
			if (scheduledAttackCoroutine != null) return;
			StopNote(0, 0, stopRequested: false);
		}

		//Unity has no call to clear a scheduled end time, so "no end" is expressed as an end time far in the future.
		//Only set when a Stop actually scheduled an end: an end time on every play would eventually stop long loops.
		const double NoScheduledEndSeconds = 1e9;
		bool scheduledEndPending;

		private void ScheduleAudioSourceEnd(double dspEndTime)
		{
			audioSource.SetScheduledEndTime(dspEndTime);
			scheduledEndPending = true;
		}

		private void ClearScheduledAudioSourceEnd(bool force = false)
		{
			if (!scheduledEndPending && !force) return;
			//With no clip there is no end to clear, and Unity warns about the call.
			if (audioSource.clip) audioSource.SetScheduledEndTime(AudioSettings.dspTime + NoScheduledEndSeconds);
			scheduledEndPending = false;
		}
	}
}
