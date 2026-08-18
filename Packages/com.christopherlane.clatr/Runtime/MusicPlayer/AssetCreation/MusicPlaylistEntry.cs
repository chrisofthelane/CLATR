// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[System.Serializable]
    public class MusicPlaylistEntry
    {
		[SerializeField]
        private string entryName = "name";
        public string EntryName { get { return entryName; } }

        [SerializeField]
        private AudioClip clip;
        public AudioClip Clip { get { return clip; } }

        [SerializeField]
        private bool looping;
        public bool Looping { get { return looping; } }

        [SerializeField]
        private float bpm;
        public float BPM { get { return bpm; } }

        [SerializeField]
        private float volume = 1.0f;
        public float Volume { get { return volume; } }

        [SerializeField]
        private MusicScenarioTag scenarioTag;
        public MusicScenarioTag ScenarioTag { get { return scenarioTag; } }
    }
}
