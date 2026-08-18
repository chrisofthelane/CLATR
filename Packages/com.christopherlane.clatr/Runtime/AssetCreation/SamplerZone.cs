// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    [CreateAssetMenu(fileName = "New Sampler Zone", menuName = "CLATR/Sampler/Sampler Zone", order = 3)]
	[System.Serializable]
	public class SamplerZone : ScriptableObject
    {
		public enum PlaybackMode
		{
			NonLooping,
			Looping,
			OneShotOnStart,
			OneShotOnStop
		}

		/// <summary>
        /// The name of the zone. Used primarily for information only.
        /// </summary>
		public string zoneName = "";

        /// <summary>
        /// <para>The play mode for this layer.</para>
		/// <para>NonLooping: The audio will play once, but can be stopped.</para>
        /// <para>Looping: The audio will loop endlessly until stopped.</para>
        /// <para>OneShotOnStart/Stop: Play the entire audio clip once, triggered either on Play or Stop only.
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

        public bool IsLooping()
		{
			return playMode == PlaybackMode.Looping;
		}
    }
}
