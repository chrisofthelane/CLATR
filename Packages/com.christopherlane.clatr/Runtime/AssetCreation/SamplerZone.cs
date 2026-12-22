// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A set of samples that play together as one zone: how they are chosen, how they play, and their volume and pitch. Zones are placed on a zone map, or used alone by some samplers.
	/// </summary>
    [CreateAssetMenu(fileName = "New Sampler Zone", menuName = "CLATR/Sampler/Sampler Zone", order = 3)]
	[System.Serializable]
	public class SamplerZone : ScriptableObject
    {
		/// <summary>How a zone plays.</summary>
		public enum PlaybackMode
		{
			/// <summary>Plays once when the sampler plays. Stopping the sampler stops it.</summary>
			NonLooping,
			/// <summary>Loops until the sampler stops.</summary>
			Looping,
			/// <summary>
			/// Plays once when the sampler plays, and always plays to its end: stopping the sampler doesn't cut it off. (LayeredOneShotSampler is the exception: it plays every sound on one AudioSource, so its Stop cuts these too.)
			/// </summary>
			OneShotOnStart,
			/// <summary>
			/// Plays once each time the sampler is stopped, instead of when it plays. SimpleSampler has one AudioSource, so there the clip replaces the current note at the stop time. The audio particle emitters don't support this mode: they play the zone for every particle.
			/// </summary>
			OneShotOnStop
		}

		/// <summary>
        /// The name of the zone. Used primarily for information only.
        /// </summary>
		public string zoneName = "";

		/// <summary>
		/// <para>How the zone plays.</para>
		/// <para>NonLooping: plays once, and stops when the sampler stops.</para>
		/// <para>Looping: loops until the sampler stops.</para>
		/// <para>OneShotOnStart: plays once when the sampler plays, and plays to its end even if the sampler stops.</para>
		/// <para>OneShotOnStop: plays once each time the sampler stops.</para>
		/// </summary>
		public PlaybackMode playMode;

        /// <summary>
        /// The method of choosing which sample will be played.
        /// </summary>
		public CycleMode sampleSelectMode;

        /// <summary>
        /// Additional scaling of the sample's volume when played.
        /// </summary>
		public float zoneVolume = 1.0f;

		/// <summary>
        /// Additional scaling of the sample's pitch when played.
        /// </summary>
		public float zonePitch = 1.0f;

        /// <summary>
        /// The collection of samples this zone can play.
        /// </summary>
		public List<AudioClip> samples;

        /// <summary>Whether the play mode is Looping.</summary>
        /// <returns>True if the zone loops.</returns>
        public bool IsLooping()
		{
			return playMode == PlaybackMode.Looping;
		}

		/// <summary>Whether the play mode is OneShotOnStart, so notes from this zone play to their end even if the sampler is stopped.</summary>
		/// <returns>True if a stop leaves this zone's notes playing.</returns>
		public bool IsOneShotOnStart()
		{
			return playMode == PlaybackMode.OneShotOnStart;
		}

		/// <summary>Whether the play mode is OneShotOnStop, so this zone plays when the sampler stops instead of when it plays.</summary>
		/// <returns>True if the zone plays on Stop.</returns>
		public bool PlaysOnStop()
		{
			return playMode == PlaybackMode.OneShotOnStop;
		}
    }
}
