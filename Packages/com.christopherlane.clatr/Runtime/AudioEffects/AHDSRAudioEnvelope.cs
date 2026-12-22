// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// An attack-hold-decay-sustain-release volume envelope applied to the audio on this GameObject (place it after the AudioSource). Its settings come from an envelope data asset or component.
	/// </summary>
	[AddComponentMenu("CLATR/Envelopes/AHDSR Audio Envelope")]
	public class AHDSRAudioEnvelope : AudioEnvelopeBase
	{
		/// <summary>
		/// Text area where notes about the specific instance's implementation. 
		/// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
		/// </summary>
		[SerializeField]
		[TextArea]
		private string implementationNotes;

		/// <summary>Where the envelope reads its settings from.</summary>
		public enum EnvelopeDataSource
		{
			/// <summary>An <see cref="AHDSREnvelopeDataAsset"/>, which can be shared between envelopes.</summary>
			Asset,
			/// <summary>An <see cref="AHDSREnvelopeDataComponent"/> on a GameObject.</summary>
			Component
		}
		[SerializeField]
		private EnvelopeDataSource envelopeDataSource;

		/// <summary>
		/// How the envelope ramps during attack, decay and release. Read when the envelope initializes.
		/// </summary>
		public EnvelopeInterpolationStyle interpolationStyle;

		/// <summary>The settings asset, used when the data source is Asset.</summary>
		public AHDSREnvelopeDataAsset envelopeDataAsset;
		/// <summary>The settings component, used when the data source is Component.</summary>
		public AHDSREnvelopeDataComponent envelopeDataComponent;

		private IAHDSREnvelopeData activeEnvelopeData;

		private AHDSREnvelopeProcessor envelopeProcessor;
		private IEnumerator envelopeSegmentTimer;

		//Delayed start/stop requests. Tracked (rather than using Invoke) so a newer request can cancel an older one;
		//otherwise a stale delayed stop would cut off the next note, which is common with pooled voices.
		private Coroutine pendingStartCoroutine;
		private Coroutine pendingStopCoroutine;
		//Time.realtimeSinceStartup at which the pending delayed start fires (-infinity when none is pending).
		private float pendingStartTime = float.NegativeInfinity;

		void Awake()
		{
			envelopeEventDispatcher = new EnvelopeEventDispatcher();
			Init();
		}

		/// <summary>
		/// Rebuilds the envelope from the selected settings source and resets it to Off. Called in Awake; call it again after changing the data source, the assigned settings or the interpolation style.
		/// </summary>
		public void Init()
		{
			AssignChosenEnvelopeSource();
			if (activeEnvelopeData != null)
			{
				envelopeProcessor = new AHDSREnvelopeProcessor(activeEnvelopeData, interpolationStyle);
				envelopeProcessor.Init();
			}
			else
			{
				envelopeProcessor = null;
			}
		}

		void OnAudioFilterRead(float[] data, int channels)
		{
			if (envelopeProcessor != null)
			{
				envelopeProcessor.ProcessAudio(data, channels);
			}
		}

		private void ProcessStart()
		{
			if (activeEnvelopeData == null || envelopeProcessor == null) return;

			activeEnvelopeData.UpdateValues();

			//Always re-read the settings on start. Refresh in place rather than calling Init(): Init() rebuilds
			//the processor and resets it to Off/silence, which would leave Catch and Legato unable to see where
			//the envelope already was, and would restart every note from zero.
			//The data's "dirty" flag is not used here because it lives on the (possibly shared) data asset: with
			//several voices sharing one asset, only the first voice to start would ever see it. Re-reading is cheap,
			//picks up live edits and ranged re-rolls, and clears any one-note release override.
			envelopeProcessor.RefreshSettings();


			switch (activeEnvelopeData.StartMode())
			{
				case AHDSREnvelopeData.EnvelopeStartMode.Catch:
					//In catch mode, if we're already at peak sustain, just carry on.
					if (envelopeProcessor.GetState() == AHDSREnvelopeState.Sustain) break;
					MoveToAttack();
					break;
				case AHDSREnvelopeData.EnvelopeStartMode.Legato:
					if (envelopeProcessor.GetState() == AHDSREnvelopeState.Off || envelopeProcessor.GetState() == AHDSREnvelopeState.Release)
					{
						MoveToAttack();
					}
					break;
				case AHDSREnvelopeData.EnvelopeStartMode.Retrigger:
					envelopeProcessor.ResetCurrentValues();
					MoveToAttack();
					break;
			}         
		}

		/// <summary>
		/// Selects the settings (asset or component) named by the data source. <see cref="Init"/> calls this; call Init afterwards for the change to take effect.
		/// </summary>
		public void AssignChosenEnvelopeSource()
		{
			switch (envelopeDataSource)
			{
				case EnvelopeDataSource.Asset:
					activeEnvelopeData = envelopeDataAsset;
					break;
				case EnvelopeDataSource.Component:
					activeEnvelopeData = envelopeDataComponent;
					break;
			}
		}

		void GoToNextState()
		{
			switch (envelopeProcessor.GetState())
			{
				case AHDSREnvelopeState.Off:
					MoveToAttack();
					break;
				case AHDSREnvelopeState.Attack:
					MoveToHold();
					break;
				case AHDSREnvelopeState.Hold:
					MoveToDecay();
					break;
				case AHDSREnvelopeState.Decay:
					MoveToSustain();
					break;
				case AHDSREnvelopeState.Sustain:
					MoveToRelease();
					break;
				case AHDSREnvelopeState.Release:
					MoveToOff();
					break;
				default:
					break;
			}
		}

		private void StartSegmentTimer(float timerLength)
		{
			envelopeSegmentTimer = WaitLengthOfEnvelopeSegment(timerLength);
			StartCoroutine(envelopeSegmentTimer);
		}

		private void CancelCurrentSegmentTimer()
		{
			if (envelopeSegmentTimer != null)
			{
				StopCoroutine(envelopeSegmentTimer);
				envelopeSegmentTimer = null;
			}
		}

		//The DSP side of the envelope runs in real time, so the state timers must too (Time.timeScale must not affect them).
		IEnumerator WaitLengthOfEnvelopeSegment(float segmentLength)
		{
			yield return new WaitForSecondsRealtime(segmentLength);
			envelopeSegmentTimer = null;
			GoToNextState();
		}

		IEnumerator WaitThenProcessStart(float delay)
		{
			yield return new WaitForSecondsRealtime(delay);
			pendingStartCoroutine = null;
			pendingStartTime = float.NegativeInfinity;
			ProcessStart();
		}

		IEnumerator WaitThenMoveToOff(float delay)
		{
			yield return new WaitForSecondsRealtime(delay);
			pendingStopCoroutine = null;
			if (envelopeProcessor != null && envelopeProcessor.GetState() != AHDSREnvelopeState.Off)
			{
				MoveToOff();
			}
		}

		private void CancelPendingStart()
		{
			if (pendingStartCoroutine != null)
			{
				StopCoroutine(pendingStartCoroutine);
				pendingStartCoroutine = null;
			}
			pendingStartTime = float.NegativeInfinity;
		}

		/// <inheritdoc/>
		public override void CancelPendingStop()
		{
			if (pendingStopCoroutine != null)
			{
				StopCoroutine(pendingStopCoroutine);
				pendingStopCoroutine = null;
			}
		}

		private void OnDisable()
		{
			//Unity stops coroutines when the GameObject is deactivated, but not when only this component is
			//disabled, so stop them explicitly: stale timers must not advance or stop a later note.
			CancelPendingStart();
			CancelPendingStop();
			CancelCurrentSegmentTimer();

			//This is done quietly (no OnEnvelopeDidStop event), since listeners may be mid-teardown too.
			if (envelopeProcessor == null) return;

			if (!gameObject.activeInHierarchy)
			{
				//The whole GameObject was deactivated, which also stops its AudioSource: the note is over. Reset to Off
				//so the next note attacks from silence instead of resuming at a stale level.
				if (envelopeProcessor.GetState() != AHDSREnvelopeState.Off)
				{
					envelopeProcessor.MoveToOff();
				}
				return;
			}

			//Only this component was disabled, so the audio carries on. With its timers gone the envelope cannot leave a
			//timed segment, so settle it where that segment was heading: attack/hold/decay go to sustain (or off, if there
			//is no sustain), release goes to off. Sustain needs no timer.
			{
				switch (envelopeProcessor.GetState())
				{
					case AHDSREnvelopeState.Attack:
					case AHDSREnvelopeState.Hold:
					case AHDSREnvelopeState.Decay:
						if (!envelopeProcessor.MoveToSustain())
						{
							envelopeProcessor.MoveToOff();
						}
						break;
					case AHDSREnvelopeState.Release:
						envelopeProcessor.MoveToOff();
						break;
				}
			}
		}

		/// <summary>
		/// If the envelope is releasing, restart the release state timer so it matches the processor's (new) release time.
		/// </summary>
		private void RestartReleaseTimerIfReleasing()
		{
			if (envelopeProcessor.GetState() != AHDSREnvelopeState.Release) return;

			CancelCurrentSegmentTimer();
			float releaseLength = envelopeProcessor.GetCurrentReleaseTime();
			if (releaseLength > 0)
			{
				StartSegmentTimer(releaseLength);
			}
			else
			{
				MoveToOff();
			}
		}

		void MoveToAttack()
		{
			envelopeEventDispatcher.SendOnEnvelopeDidRestart();
			CancelCurrentSegmentTimer();

			float attackLength = envelopeProcessor.MoveToAttack();
			if (attackLength > 0)
			{
				StartSegmentTimer(attackLength);
			}
			else
			{
				GoToNextState();
			}
		}

		void MoveToHold()
		{
			CancelCurrentSegmentTimer();

			float holdLength = envelopeProcessor.MoveToHold();
			if (holdLength > 0)
			{
				StartSegmentTimer(holdLength);
			}
			else
			{
				GoToNextState();
			}
		}

		void MoveToDecay()
		{
			CancelCurrentSegmentTimer();

			float decayLength = envelopeProcessor.MoveToDecay();
			if (decayLength > 0)
			{
				StartSegmentTimer(decayLength);
			}
			else
			{
				GoToNextState();
			}
		}

		void MoveToSustain()
		{
			CancelCurrentSegmentTimer();

			if (!envelopeProcessor.MoveToSustain())
			{
				MoveToOff();
			}
		}

		void MoveToRelease()
		{
			CancelCurrentSegmentTimer();

			float releaseLength = envelopeProcessor.MoveToRelease();
			if (releaseLength > 0)
			{
				StartSegmentTimer(releaseLength);
			}
			else
			{
				GoToNextState();
			}
		}

		void MoveToOff()
		{
			CancelCurrentSegmentTimer();
			envelopeProcessor.MoveToOff();
			envelopeEventDispatcher.SendOnEnvelopeDidStop();
		}

		#region Implementing AudioEnvelopeBase

		/// <inheritdoc/>
		public override AHDSREnvelopeState GetState()
		{
			return envelopeProcessor != null ? envelopeProcessor.GetState() : AHDSREnvelopeState.Off;
		}

		/// <summary>
		/// <para>Starts the envelope, optionally after a delay. What happens depends on the settings' start mode:</para>
		/// <para>Catch: attack from the current level (or carry on if already sustaining).</para>
		/// <para>Legato: attack again only if the envelope is off or releasing; otherwise carry on.</para>
		/// <para>Retrigger: drop to silence and start a fresh attack.</para>
		/// </summary>
		/// <param name="startDelay">Seconds (real time) to wait before starting. 0 starts now.</param>
		public override void StartEnvelope(float startDelay = 0)
		{
			if (envelopeProcessor == null) return;

			//A new note replaces any start or stop that is still waiting to happen.
			CancelPendingStart();
			CancelPendingStop();

			//Coroutines cannot be started on an inactive GameObject (a merely disabled component is fine); fall back to
			//starting immediately.
			if (startDelay > 0 && gameObject.activeInHierarchy)
			{
				pendingStartCoroutine = StartCoroutine(WaitThenProcessStart(startDelay));
				pendingStartTime = Time.realtimeSinceStartup + startDelay;
			}
			else
			{
				ProcessStart();
			}
		}
        
		/// <inheritdoc/>
		public override void ReleaseEnvelope(float releaseTimeOverride = 0)
		{
			if (envelopeProcessor == null) return;

			//A pending delayed start must not restart the envelope after it has been released.
			CancelPendingStart();

            if (releaseTimeOverride > 0)
            {
	            //If already releasing, the processor restarts its release with the new time; keep the timer in step.
                envelopeProcessor.SetReleaseTimeOverride(releaseTimeOverride);
                RestartReleaseTimerIfReleasing();
            }

			//Check if already releasing, to prevent extending a release by restarting it.
			//Off has nothing to release.
			AHDSREnvelopeState state = envelopeProcessor.GetState();
			if (state != AHDSREnvelopeState.Release && state != AHDSREnvelopeState.Off)
			{
				MoveToRelease();	
			}
		}

		/// <inheritdoc/>
		public override void StopEnvelope(float stopDelay = 0)
		{
			if (envelopeProcessor == null) return;

			//Replace any earlier delayed stop with this one.
			CancelPendingStop();

			if (stopDelay > 0 && gameObject.activeInHierarchy)
			{
				//A delayed start due at or after this stop would otherwise begin a note that never stops.
				if (pendingStartCoroutine != null && pendingStartTime >= Time.realtimeSinceStartup + stopDelay)
				{
					CancelPendingStart();
				}
				pendingStopCoroutine = StartCoroutine(WaitThenMoveToOff(stopDelay));
			}
			else
			{
				//An immediate stop also cancels a start that has not happened yet.
				CancelPendingStart();
				if (envelopeProcessor.GetState() != AHDSREnvelopeState.Off)
				{
					MoveToOff();
				}
			}
		}

		/// <inheritdoc/>
		public override bool HasRelease()
		{
			//Read from the processor, not the data. The processor is what actually performs the
			//release, and its time can differ from the data's (via an override, or a ranged re-roll).
			return envelopeProcessor != null && envelopeProcessor.GetCurrentReleaseTime() > 0;
		}

		/// <inheritdoc/>
		public override bool IsEnveloping()
		{
			return envelopeProcessor != null && envelopeProcessor.GetState() != AHDSREnvelopeState.Off;
		}

		/// <inheritdoc/>
		public override bool DoesNotSustain()
		{
			//Read from the processor: with a shared ranged asset, the data reflects the most recent roll by *any* envelope.
			if (envelopeProcessor != null) return !(envelopeProcessor.GetSustainAmount() > 0);
			return activeEnvelopeData == null || !(activeEnvelopeData.Sustain() > 0);
		}

		/// <inheritdoc/>
		public override float AttackHoldDecayTime()
		{
			if (envelopeProcessor != null) return envelopeProcessor.GetAttackHoldDecayTime();
			return activeEnvelopeData == null ? 0f : activeEnvelopeData.Attack() + activeEnvelopeData.Hold() + activeEnvelopeData.Decay();
		}

		/// <inheritdoc/>
		public override float ReleaseTime()
		{
			//Must match what the processor will actually do, or callers scheduling a stop around
			//this value will cut the release off partway through.
			return envelopeProcessor != null ? envelopeProcessor.GetCurrentReleaseTime() : 0f;
		}
        
		/// <inheritdoc/>
		public override float RemainingSegmentTime()
        {
			return envelopeProcessor != null ? envelopeProcessor.RemainingSegmentTime() : 0f;
        }

        /// <inheritdoc/>
        public override void SetReleaseTimeOverride(float releaseTimeOverride)
        {
	        if (envelopeProcessor == null) return;
            envelopeProcessor.SetReleaseTimeOverride(releaseTimeOverride);
            //If the release is already under way, the processor restarted it; restart the state timer to match.
            RestartReleaseTimerIfReleasing();
        }

		/// <inheritdoc/>
		public override void SetAttack(float attackTime)
		{
			AHDSREnvelopeData data = GetEditableEnvelopeData();
			if (data != null) data.Attack = attackTime;
		}

		/// <inheritdoc/>
		public override void SetHold(float holdTime)
		{
			AHDSREnvelopeData data = GetEditableEnvelopeData();
			if (data != null) data.Hold = holdTime;
		}

		/// <inheritdoc/>
		public override void SetDecay(float decayTime)
		{
			AHDSREnvelopeData data = GetEditableEnvelopeData();
			if (data != null) data.Decay = decayTime;
		}

		/// <inheritdoc/>
		public override void SetSustain(float sustainAmount)
		{
			AHDSREnvelopeData data = GetEditableEnvelopeData();
			if (data != null) data.Sustain = sustainAmount;
		}

		/// <inheritdoc/>
		public override void SetRelease(float releaseTime)
		{
			AHDSREnvelopeData data = GetEditableEnvelopeData();
			if (data != null) data.Release = releaseTime;
		}

		#endregion

		/// <summary>
		/// The AHDSREnvelopeData behind the selected source, or null if none is assigned.
		/// Note: when an asset is the source, changes apply to every envelope that shares that asset.
		/// </summary>
		private AHDSREnvelopeData GetEditableEnvelopeData()
		{
			if (envelopeDataSource == EnvelopeDataSource.Asset)
			{
				return envelopeDataAsset != null ? envelopeDataAsset.envelopeData : null;
			}
			return envelopeDataComponent != null ? envelopeDataComponent.envelopeData : null;
		}
	}
}