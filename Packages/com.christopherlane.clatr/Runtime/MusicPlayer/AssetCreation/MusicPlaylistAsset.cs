// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{  
	/// <summary>A list of music tracks for <see cref="MusicPlaylistPlayer"/>.</summary>
	[CreateAssetMenu(fileName = "New Music Playlist Asset", menuName = "CLATR/Music/Music Playlist Asset", order = 1)]
	public class MusicPlaylistAsset : ScriptableObject
	{
		/// <summary>The tracks in the playlist.</summary>
		public List<MusicPlaylistEntry> playlistEntries;

		/// <summary>
		/// Volume of the whole playlist, 0 to 1. Multiplied with the player volume and each entry's volume.
		/// </summary>
		[Range(0f, 1f)]
		public float playlistVolume = 1.0f;

		/// <summary>
		/// The order entries play in, both across the playlist and among the entries with one scenario tag.
		/// </summary>
		public CycleMode playlistCycleMode;

		/// <summary>
		/// A scenario tag for the playlist as a whole. CLATR's players don't read it: they choose entries by each entry's own <see cref="MusicPlaylistEntry.ScenarioTag"/>.
		/// </summary>
		public MusicScenarioTag scenarioTag;

		/// <summary>Whether any entry has a scenario tag.</summary>
		/// <param name="tag">The tag to look for.</param>
		/// <returns>True if at least one entry has the tag.</returns>
		public bool HasEntryWithTag(MusicScenarioTag tag)
		{
			foreach (MusicPlaylistEntry entry in playlistEntries)
			{
				if (entry.ScenarioTag == tag) return true;
			}

			return false;
		}

        /// <summary>Finds the first entry with a name.</summary>
        /// <param name="entryName">The entry name. Matched exactly.</param>
        /// <returns>The 0-based entry index, or -1 if no entry has the name.</returns>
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