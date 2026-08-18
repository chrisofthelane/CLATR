// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{  
	[CreateAssetMenu(fileName = "New Music Playlist Asset", menuName = "CLATR/Music/Music Playlist Asset", order = 1)]
	public class MusicPlaylistAsset : ScriptableObject
	{
		public List<MusicPlaylistEntry> playlistEntries;

		[Range(0f, 1f)]
		public float playlistVolume = 1.0f;

		public CycleMode playlistCycleMode;

		public MusicScenarioTag scenarioTag;
              
		public bool HasEntryWithTag(MusicScenarioTag tag)
		{
			foreach (MusicPlaylistEntry entry in playlistEntries)
			{
				if (entry.ScenarioTag == tag) return true;
			}

			return false;
		}

        /// <summary>
        /// Gets the List index of the entry with the requested name. Returns -1 if not found.
        /// </summary>
        /// <returns>The entry index with name.</returns>
        /// <param name="entryName">Entry name.</param>
        public int GetEntryIndexWithName(string entryName)
		{
			for (int i = 0; i < playlistEntries.Count; ++i)
			{
				if (playlistEntries[i].EntryName == entryName) return i;
			}
			
			return -1;
		}
	}
}