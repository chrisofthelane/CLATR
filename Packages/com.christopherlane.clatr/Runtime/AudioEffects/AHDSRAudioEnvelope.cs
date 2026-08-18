// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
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

		public enum EnvelopeDataSource
		{
			Asset,
			Component
		}
		[SerializeField]
		private EnvelopeDataSource envelopeDataSource;

		public EnvelopeInterpolationStyle interpolationStyle;

		public AHDSREnvelopeDataAsset envelopeDataAsset;
		public AHDSREnvelopeDataComponent envelopeDataComponent;

		private IAHDSREnvelopeData activeEnvelopeData;

		private AHDSREnvelopeProcessor envelopeProcessor;
		private IEnumerator envelopeSegmentTimer;

		private float timestampOfSegmentStart;

		void Awake()
		{
			envelopeEventDispatcher = new EnvelopeEventDispatcher();
			Init();
		}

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
			activeEnvelopeData.UpdateValues();

			if (activeEnvelopeData.SettingsDirtied())
			{
				//Refresh in place rather than calling Init(). Init() rebuilds the processor and resets
				//it to Off/silence, which would leave Catch and Legato unable to see where the envelope
				//already was, and would restart every note from zero.
				if (envelopeProcessor != null)
				{
					envelopeProcessor.RefreshSettings();
				}

				activeEnvelopeData.UndirtySettings();
			}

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
			timestampOfSegmentStart = Time.time;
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

		IEnumerator WaitLengthOfEnvelopeSegment(float segmentLength)
		{
			yield return new WaitForSeconds(segmentLength);
			GoToNextState();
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

		/// <summary>
		/// Get the current state of the envelope.
		/// </summary>
		/// <returns>The state as an EnvelopeState enum.</returns>
		public override AHDSREnvelopeState GetState()
		{
			return envelopeProcessor.GetState();
		}

		/// <summary>
		/// <para>Starts the envelope.</para>
		/// <para>Depending on the Start Mode, this will behave differently.</para>
		/// <para>Catch: Move to the attack phase from the current position/value.</para>
		/// <para>Legato: Move back to attack if off or releasing, otherwise maintain current envelope state/level.</para>
		/// <para>Retrigger: Drop to silence, then start a fresh Attack phase</para>
		/// </summary>
		public override void StartEnvelope(float startDelay = 0)
		{
			Invoke("ProcessStart", startDelay);
		}
        
		/// <summary>
		/// <para>Move the envelope to its release phase.</para>
		/// <para>Usually triggered when a sampler is told to stop, and acts as the fade out. (the sampler must continue to play)</para>
		/// </summary>
		public override void ReleaseEnvelope(float releaseTimeOverride = 0)
		{
            if (releaseTimeOverride > 0)
            {
                envelopeProcessor.SetReleaseTimeOverride(releaseTimeOverride);
            }

			//Check if already releasing, to prevent extending a release by restarting it.         
			if (envelopeProcessor.GetState() != AHDSREnvelopeState.Release)
			{
				MoveToRelease();	
			}
		}

		/// <summary>
		/// <para>Stops the envelope, with an optional delay before doing so.</para>
		/// <para>Moves the envelope to the Off state, skipping the release phase.</para>
		/// </summary>      
		public override void StopEnvelope(float stopDelay = 0)
		{
			if (envelopeProcessor.GetState() != AHDSREnvelopeState.Off)
			{
				Invoke("MoveToOff", stopDelay);	
			}         
		}

		/// <summary>
		/// <para>Returns true is the envelope has a non-zero release time.</para>      
		/// <para>Useful to know whether a sampler should stop immediately (no release) or wait (has release)</para>
		/// </summary>
		/// <returns><c>true</c>, if release time is greater than zero, <c>false</c> otherwise.</returns>
		public override bool HasRelease()
		{
			//Read from the processor, not the data. The processor is what actually performs the
			//release, and its time can differ from the data's (via an override, or a ranged re-roll).
			return envelopeProcessor != null && envelopeProcessor.GetCurrentReleaseTime() > 0;
		}

		/// <summary>
		/// <para>Is the envelope in any state other than OFF.</para>
		/// </summary>
		public override bool IsEnveloping()
		{
			return (envelopeProcessor.GetState() != AHDSREnvelopeState.Off);
		}

		public override bool DoesNotSustain()
		{
			return !(activeEnvelopeData.Sustain() > 0);
		}

		/// <summary>
		/// <para>Returns the sum time of the envelope's phases pre-sustain: attack, hold, decay.</para>
		/// </summary>
		public override float AttackHoldDecayTime()
		{
			return activeEnvelopeData.Attack() + activeEnvelopeData.Hold() + activeEnvelopeData.Decay();
		}

		public override float ReleaseTime()
		{
			//Must match what the processor will actually do, or callers scheduling a stop around
			//this value will cut the release off partway through.
			return envelopeProcessor != null ? envelopeProcessor.GetCurrentReleaseTime() : 0f;
		}
        
		public override float RemainingSegmentTime()
        {
			return envelopeProcessor.RemainingSegmentTime();
        }

		/// <summary>
		/// <para>Set a new release time only for the next envelope.</para>
		/// </summary>
        public override void SetReleaseTimeOverride(float releaseTimeOverride)
        {
            envelopeProcessor.SetReleaseTimeOverride(releaseTimeOverride);
        }

		public override void SetAttack(float attackTime)
		{
            if (envelopeDataSource == EnvelopeDataSource.Asset)
            {
				envelopeDataAsset.envelopeData.Attack = attackTime;
            }
            else
            {
				envelopeDataComponent.envelopeData.Attack = attackTime;
            }
		}

		public override void SetHold(float holdTime)
		{
			if (envelopeDataSource == EnvelopeDataSource.Asset)
			{
				envelopeDataAsset.envelopeData.Hold = holdTime;
			}
			else
			{
				envelopeDataComponent.envelopeData.Hold = holdTime;
			}
		}

		public override void SetDecay(float decayTime)
		{
			if (envelopeDataSource == EnvelopeDataSource.Asset)
			{
				envelopeDataAsset.envelopeData.Decay = decayTime;
			}
			else
			{
				envelopeDataComponent.envelopeData.Decay = decayTime;
			}
		}

		public override void SetSustain(float sustainAmount)
		{
			if (envelopeDataSource == EnvelopeDataSource.Asset)
			{
				envelopeDataAsset.envelopeData.Sustain = sustainAmount;
			}
			else
			{
				envelopeDataComponent.envelopeData.Sustain = sustainAmount;
			}
		}

		public override void SetRelease(float releaseTime)
		{
			if (envelopeDataSource == EnvelopeDataSource.Asset)
			{
				envelopeDataAsset.envelopeData.Release = releaseTime;
			}
			else
			{
				envelopeDataComponent.envelopeData.Release = releaseTime;
			}
		}

		#endregion
	}
}