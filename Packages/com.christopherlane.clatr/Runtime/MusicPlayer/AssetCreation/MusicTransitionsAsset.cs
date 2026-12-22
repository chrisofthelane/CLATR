// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
	/// Transition clips for a <see cref="MusicTransitionsPlayer"/>: short clips that play as music starts, stops, fades up or fades down.
	/// </summary>
	[CreateAssetMenu(fileName = "New Music Transitions Asset", menuName = "CLATR/Music/Music Transitions Asset", order = 1)]
	public class MusicTransitionsAsset : ScriptableObject
	{
		/// <summary>
		/// How <see cref="MusicTransitionsPlayer"/> chooses the next clip when one kind has several. Each kind (start, stop, fade up, fade down) keeps its own place.
		/// </summary>
		public CycleMode cycleMode;
        /// <summary>
        /// Audio clips that will play when playback starts.
        /// </summary>
		public AudioClip[] startTransitionClips;
        
        /// <summary>
		/// Audio clips that will play when playback stops.
        /// </summary>
		public AudioClip[] stopTransitionClips;

        /// <summary>
		/// Audio clips that will play when playback fades up from silence.
        /// </summary>
        public AudioClip[] fadeUpTransitionClips;

        /// <summary>
		/// Audio clips that will play when playback fades down to silence.
        /// </summary>
        public AudioClip[] fadeDownTransitionClips;
	}
}