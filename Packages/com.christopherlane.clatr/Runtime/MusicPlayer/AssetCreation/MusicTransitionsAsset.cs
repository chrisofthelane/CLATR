// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	[CreateAssetMenu(fileName = "New Music Transitions Asset", menuName = "CLATR/Music/Music Transitions Asset", order = 1)]
	public class MusicTransitionsAsset : ScriptableObject
	{
		/// <summary>
        /// If there is more than one clip per transition category, how to cycle through those clips.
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