// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>One track in a <see cref="MusicPlaylistAsset"/>.</summary>
	[System.Serializable]
    public class MusicPlaylistEntry
    {
		[SerializeField]
        private string entryName = "name";
        /// <summary>
        /// The name used to play this entry with <see cref="MusicPlaylistPlayer.PlayByPlaylistEntryName"/>.
        /// </summary>
        public string EntryName { get { return entryName; } }

        [SerializeField]
        private AudioClip clip;
        /// <summary>The clip to play.</summary>
        public AudioClip Clip { get { return clip; } }

        [SerializeField]
        private bool looping;
        /// <summary>
        /// Whether the clip is a seamless loop. When a track is joined partway through and is about to end, a looping one is assumed to play once more.
        /// </summary>
        public bool Looping { get { return looping; } }

        [SerializeField]
        private float bpm;
        /// <summary>The track's tempo, in beats per minute. CLATR's players don't read it.</summary>
        public float BPM { get { return bpm; } }

        [SerializeField]
        private float volume = 1.0f;
        /// <summary>Volume of this entry, multiplied with the playlist and player volumes.</summary>
        public float Volume { get { return volume; } }

        [SerializeField]
        private MusicScenarioTag scenarioTag;
        /// <summary>Tag used to choose this entry with <see cref="MusicPlaylistPlayer.PlayByScenarioTag"/>.</summary>
        public MusicScenarioTag ScenarioTag { get { return scenarioTag; } }
    }
}
