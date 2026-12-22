// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Base class for volume envelopes that shape a sampler's audio. A sampler starts the envelope when a note plays and releases or stops it when the note stops.
	/// </summary>
	public abstract class AudioEnvelopeBase : MonoBehaviour
	{
		/// <summary>The segment the envelope is currently in.</summary>
		/// <returns>The current state. Off if the envelope has no settings assigned.</returns>
		public abstract AHDSREnvelopeState GetState();
		/// <summary>Whether the envelope is in any state other than Off.</summary>
		/// <returns>True while the envelope is shaping sound.</returns>
		public abstract bool IsEnveloping();
      
		/// <summary>
		/// Whether the envelope has no sustain level, so it falls to silence on its own after attack, hold and decay.
		/// </summary>
		/// <returns>True if the sustain level is zero.</returns>
		public abstract bool DoesNotSustain();
		/// <summary>
		/// Whether the envelope has a release time above zero. Samplers use this to decide whether a stop should wait for the release or cut immediately.
		/// </summary>
		/// <returns>True if the release time is greater than zero.</returns>
		public abstract bool HasRelease();

		/// <summary>
		/// The combined length of the attack, hold and decay segments: the time from a start until the envelope reaches sustain.
		/// </summary>
		/// <returns>The time in seconds.</returns>
		public abstract float AttackHoldDecayTime();
		/// <summary>
		/// The release time the envelope will actually use, including any override for the current note.
		/// </summary>
		/// <returns>The release time in seconds.</returns>
		public abstract float ReleaseTime();
        /// <summary>
        /// Sets the release time for the current note only. The next start goes back to the configured release. If the envelope is already releasing, the release restarts with the new time.
        /// </summary>
        /// <param name="releaseTimeOverride">The release time in seconds.</param>
        public abstract void SetReleaseTimeOverride(float releaseTimeOverride);

        /// <summary>
        /// Starts the envelope, optionally after a delay. Cancels any start or stop still waiting to happen.
        /// </summary>
        /// <param name="startDelay">Seconds (real time) to wait before starting. 0 starts now.</param>
        public abstract void StartEnvelope(float startDelay = 0f);
		/// <summary>
		/// Moves the envelope into its release segment: the fade-out after a note is stopped. The sampler must keep playing until the release finishes. Does nothing if the envelope is already releasing or off.
		/// </summary>
		/// <param name="releaseTimeOverride">Release time in seconds for this release only. 0 uses the configured release.</param>
		public abstract void ReleaseEnvelope(float releaseTimeOverride = 0f);
		/// <summary>
		/// Turns the envelope off (silent), skipping the release, optionally after a delay. Replaces any earlier delayed stop.
		/// </summary>
		/// <param name="stopDelay">Seconds (real time) to wait before stopping. 0 stops now.</param>
		public abstract void StopEnvelope(float stopDelay = 0f);

		/// <summary>
		/// Cancels a delayed stop (from <see cref="StopEnvelope"/> with a delay) that has not happened yet. Used when a sampler takes back a scheduled stop, for example on a legato retrigger.
		/// </summary>
		public virtual void CancelPendingStop() { }
		/// <summary>The time left in the current segment.</summary>
		/// <returns>Seconds left in the attack, hold, decay or release segment; -1 while sustaining; 0 when off.</returns>
		public abstract float RemainingSegmentTime();

		/// <summary>
		/// Sets the attack time in the envelope's settings. Takes effect from the next start. If the settings come from a shared asset, every envelope using it changes.
		/// </summary>
		/// <param name="attackTime">Attack time in seconds.</param>
		public abstract void SetAttack(float attackTime);
		/// <summary>
		/// Sets the hold time in the envelope's settings. Takes effect from the next start. If the settings come from a shared asset, every envelope using it changes.
		/// </summary>
		/// <param name="holdTime">Hold time in seconds.</param>
		public abstract void SetHold(float holdTime);
		/// <summary>
		/// Sets the decay time in the envelope's settings. Takes effect from the next start. If the settings come from a shared asset, every envelope using it changes.
		/// </summary>
		/// <param name="decayTime">Decay time in seconds.</param>
		public abstract void SetDecay(float decayTime);
		/// <summary>
		/// Sets the sustain level in the envelope's settings. Takes effect from the next start. If the settings come from a shared asset, every envelope using it changes.
		/// </summary>
		/// <param name="sustainAmount">Sustain level as a fraction of the peak, 0 to 1.</param>
		public abstract void SetSustain(float sustainAmount);
		/// <summary>
		/// Sets the release time in the envelope's settings. Takes effect from the next start. If the settings come from a shared asset, every envelope using it changes.
		/// </summary>
		/// <param name="releaseTime">Release time in seconds.</param>
		public abstract void SetRelease(float releaseTime);

		//Runtime-only: holds event delegates, which Unity cannot serialize. Assigned in the subclass Awake().
		/// <summary>
		/// Events raised when the envelope restarts or finishes. Created in Awake, so it is null before then.
		/// </summary>
		[System.NonSerialized]
		public EnvelopeEventDispatcher envelopeEventDispatcher;
	}
}
