// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{

	// An envelope generator with an expected output of 0.0 - 1.0. 
	/// <summary>
	/// A simple attack, decay, sustain, release envelope for control values from 0 to 1, timed in real time. It does not update itself: call <see cref="UpdateEnvelope"/> regularly, for example from Update.
	/// </summary>
	public class ControlEnvelope
	{

		/// <summary>The envelope value after the last update. Same as <see cref="GetValue"/>.</summary>
		[Range(0.0f, 1.0f)]
		public float currentValue;

        /// <summary>
        /// The peak value of the envelope, which is the value at the end of the attack phase.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float peak;

        /// <summary>
		/// The attack time (in seconds).
        /// </summary>
		[Range(0.0f, 5.0f)]
		public float attack;

		/// <summary>
        /// The decay time (in seconds).
        /// </summary>
		[Range(0.0f, 5.0f)]
		public float decay;

		/// <summary>The sustain level, 0 to 1. At 0 the envelope goes straight from decay to release.</summary>
		[Range(0.0f, 1.0f)]
		public float sustain;

		/// <summary>
        /// The release time (in seconds).
        /// </summary>
		[Range(0.0f, 5.0f)]
		public float release;

		/// <summary>
		/// The value the release falls to. When the release ends, the envelope switches off and holds this value until it is started again.
		/// </summary>
		[Range(0.0f, 1.0f)]
		public float releaseEndValue;

		/// <summary>The stage the envelope is in.</summary>
		public enum EnvelopeState
		{
			/// <summary>Not running. The value is 0 before the first start, and <see cref="releaseEndValue"/> after a release.</summary>
			Off,
			/// <summary>Rising from 0 to the peak.</summary>
			Attack,
			/// <summary>Falling from the peak to the sustain level.</summary>
			Decay,
			/// <summary>Holding the sustain level until <see cref="StopEnvelope"/>.</summary>
			Sustain,
			/// <summary>Falling to <see cref="releaseEndValue"/>, after which the envelope switches off and holds that value.</summary>
			Release
		};

		EnvelopeState state;
		float value;
		float decayValueRange;
		float releaseStartValue;
		float releaseValueRange;

		float lastUpdateTime;
		float segmentTimeElapsed;
		float segmentProgress;

		/// <summary>Creates an envelope in the Off state.</summary>
		public ControlEnvelope()
		{
			Init();
		}

		/// <summary>
		/// Resets the envelope to Off, with a value of 0.
		/// </summary>
		public void Init()
		{
			state = EnvelopeState.Off;
			segmentTimeElapsed = 0.0f;
			lastUpdateTime = 0.0f;
			value = 0.0f;
			decayValueRange = 0.0f;
			releaseStartValue = 1.0f;
		}

        /// <summary>
        /// Gets the current value of the control envelope.
        /// </summary>
        /// <returns>The current value.</returns>
		public float GetValue()
		{
			return value;
		}

        /// <summary>
		/// Gets the state of the envelope (Attack, Decay, Sustain, Release, Off).
        /// </summary>
        /// <returns>The state.</returns>
		public EnvelopeState GetState()
		{
			return state;
		}

		/// <summary>Starts the attack from 0. Stages with a time of 0 are skipped.</summary>
		public void StartEnvelope()
		{
			MoveToAttack();
			UpdateEnvelope();
		}

		/// <summary>Starts the release from the current value. With a release time of 0 the value goes straight to <see cref="releaseEndValue"/>.</summary>
		public void StopEnvelope()
		{
			MoveToRelease();
			UpdateEnvelope();
		}

		/// <summary>
		/// Advances the envelope to the current time. Updates are not automatic: call this regularly, for example from the hosting MonoBehaviour's Update.
		/// </summary>
		public void UpdateEnvelope()
		{
			switch (state)
			{
				case EnvelopeState.Off:
					break;
				case EnvelopeState.Attack:
					value = segmentProgress * peak;
					UpdateSegmentProgress(attack);
					break;
				case EnvelopeState.Decay:
					value = peak - (segmentProgress * decayValueRange);
					UpdateSegmentProgress(decay);
					break;
				case EnvelopeState.Sustain:
					break;
				case EnvelopeState.Release:
					value = releaseStartValue - (segmentProgress * releaseValueRange);
					UpdateSegmentProgress(release);
					break;
				default:
					break;
			}

			currentValue = value;
		}

		void UpdateSegmentProgress(float maxSegmentTime)
		{
			segmentTimeElapsed += (Time.realtimeSinceStartup - lastUpdateTime);
			segmentProgress = segmentTimeElapsed / maxSegmentTime;
			if (segmentTimeElapsed >= maxSegmentTime)
			{
				segmentTimeElapsed = 0.0f;
				GoToNextState();
			}
			lastUpdateTime = Time.realtimeSinceStartup;
		}

		void GoToNextState()
		{
			switch (state)
			{
				case EnvelopeState.Off:
					MoveToAttack();
					break;

				case EnvelopeState.Attack:
					value = peak;
					MoveToDecay();
					break;

				case EnvelopeState.Decay:
					value = sustain;
					MoveToSustain();
					break;

				case EnvelopeState.Sustain:
					MoveToRelease();
					break;

				case EnvelopeState.Release:
					value = releaseEndValue;
					MoveToOff();
					break;
				default:
					break;
			}
		}

		void MoveToAttack()
		{
			if (attack <= 0)
			{
				MoveToDecay();
			}
			else
			{
				state = EnvelopeState.Attack;
				value = 0.0f;
				BeginSegmentTiming();
			}
		}

		void MoveToDecay()
		{
			if (decay <= 0)
			{
				MoveToSustain();
			}
			else
			{
				state = EnvelopeState.Decay;
				value = peak;
				decayValueRange = peak - sustain;
				BeginSegmentTiming();
			}
		}

		void MoveToSustain()
		{
			if (sustain <= 0)
			{
				MoveToRelease();
			}
			else
			{
				state = EnvelopeState.Sustain;
				value = sustain;
			}
		}

		void MoveToRelease()
		{
			if (release <= 0)
			{
				MoveToOff();
			}
			else
			{
				state = EnvelopeState.Release;
				releaseStartValue = value;
				releaseValueRange = value - releaseEndValue;
				BeginSegmentTiming();
			}
		}

		/// <summary>
		/// Restarts segment timing from now. Every timed segment must call this: lastUpdateTime is not advanced
		/// while the envelope sits in Sustain or Off, so without it the time spent sustaining would be counted
		/// as release time, and the release would be skipped.
		/// </summary>
		void BeginSegmentTiming()
		{
			segmentTimeElapsed = 0.0f;
			segmentProgress = 0.0f;
			lastUpdateTime = Time.realtimeSinceStartup;
		}

		void MoveToOff()
		{
			//Off holds the level the release fell to (or would have, with no release time) rather than dropping to 0.
			//Init, not this, is what resets the value to 0.
			state = EnvelopeState.Off;
			value = releaseEndValue;
		}

	}
}