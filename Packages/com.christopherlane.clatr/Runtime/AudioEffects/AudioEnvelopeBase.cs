// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public abstract class AudioEnvelopeBase : MonoBehaviour
	{
		public abstract AHDSREnvelopeState GetState();
		public abstract bool IsEnveloping();
      
		public abstract bool DoesNotSustain();
		public abstract bool HasRelease();

		public abstract float AttackHoldDecayTime();
		public abstract float ReleaseTime();
        public abstract void SetReleaseTimeOverride(float releaseTimeOverride);

        public abstract void StartEnvelope(float startDelay = 0f);
		public abstract void ReleaseEnvelope(float releaseTimeOverride = 0f);
		public abstract void StopEnvelope(float stopDelay = 0f);

		/// <summary>
		/// Cancels a delayed stop (from StopEnvelope with a delay) that has not happened yet.
		/// Used when a sampler takes back a scheduled stop, for example on a legato retrigger.
		/// </summary>
		public virtual void CancelPendingStop() { }
		public abstract float RemainingSegmentTime();

		public abstract void SetAttack(float attackTime);
		public abstract void SetHold(float holdTime);
		public abstract void SetDecay(float decayTime);
		public abstract void SetSustain(float sustainAmount);
		public abstract void SetRelease(float releaseTime);

		//Runtime-only: holds event delegates, which Unity cannot serialize. Assigned in the subclass Awake().
		[System.NonSerialized]
		public EnvelopeEventDispatcher envelopeEventDispatcher;
	}
}
