// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Chooses entries from a <see cref="MusicPlaylistAsset"/>, following the playlist's cycle mode, either across the whole playlist or among the entries with one scenario tag. Used by <see cref="MusicPlaylistPlayer"/>.
	/// </summary>
	public class MusicPlaylistLoader
	{
		private MusicPlaylistAsset playlist;
		/// <summary>The playlist entries are chosen from.</summary>
		public MusicPlaylistAsset Playlist { get { return playlist; }}
		      
		ICycleable<int> playlistEntryCycler;
		int currentPlaylistIndex;

		List<MusicPlaylistEntry> selectedTagEntries = new List<MusicPlaylistEntry>();
		ICycleable<int> selectedTagEntryCycler;
		MusicScenarioTag currentlySelectedTag = MusicScenarioTag.None;

		/// <summary>Creates a loader for a playlist.</summary>
		/// <param name="playlistToSetup">The playlist to load. Can be null.</param>
		public MusicPlaylistLoader(MusicPlaylistAsset playlistToSetup)
		{
			InitPlaylistLoader(playlistToSetup);
		}

		/// <summary>Switches to a playlist and restarts its entry and tag cyclers.</summary>
		/// <param name="playlistToInit">The playlist to load. Can be null.</param>
		public void InitPlaylistLoader(MusicPlaylistAsset playlistToInit)
		{
			playlist = playlistToInit;
			playlistEntryCycler = CycleModeFactory.CreateIntCycle(playlist != null ? playlist.playlistCycleMode : CycleMode.Cycle);
			playlistEntryCycler.Init(EntryCount());
			RebuildSelectedTagEntries();
		}

		private int EntryCount()
		{
			return playlist == null || playlist.playlistEntries == null ? 0 : playlist.playlistEntries.Count;
		}

        /// <summary>
        /// Uses the playlist selection scheme to return the next entry to play.
        /// </summary>
		/// <returns>The next playlist entry to play</returns>
		public MusicPlaylistEntry GetNextPlaylistEntry()
		{
			if (EntryCount() == 0) return null;
			currentPlaylistIndex = playlistEntryCycler.GetNext();
			return playlist.playlistEntries[currentPlaylistIndex];
		}

		private void RebuildSelectedTagEntries()
		{
			selectedTagEntries.Clear();
			if (EntryCount() == 0)
			{
				selectedTagEntryCycler = CycleModeFactory.CreateIntCycle(CycleMode.Cycle);
				selectedTagEntryCycler.Init(0);
				return;
			}
			foreach (var entry in playlist.playlistEntries)
            {
				if (entry.ScenarioTag == currentlySelectedTag)
                {
					selectedTagEntries.Add(entry);
                }
            }
			selectedTagEntryCycler = CycleModeFactory.CreateIntCycle(playlist.playlistCycleMode);
			selectedTagEntryCycler.Init(selectedTagEntries.Count);
		}

		/// <summary>
		/// Gets the next entry with a scenario tag, following the playlist's cycle mode among the entries with that tag.
		/// </summary>
		/// <param name="requestedTag">The tag to choose from.</param>
		/// <returns>The entry, or null if no entry has the tag.</returns>
		public MusicPlaylistEntry GetPlaylistEntryByScenarioTag (MusicScenarioTag requestedTag)
		{
			if (requestedTag != currentlySelectedTag)
			{
				currentlySelectedTag = requestedTag;
				RebuildSelectedTagEntries();
			}

			if (selectedTagEntries.Count > 0)
			{
				return selectedTagEntries[selectedTagEntryCycler.GetNext()];
			}
			else
			{
				Debug.Log("No scenario tag of the requested type found.");
				return null;
			}

		}

		/// <summary>The playlist's volume.</summary>
		/// <returns>Linear volume, or 1 if no playlist is set.</returns>
		public float GetPlaylistVolume()
		{
			return playlist != null ? playlist.playlistVolume : 1.0f;
		}

		/// <summary>Sets the entry that the next <see cref="GetNextPlaylistEntry"/> returns.</summary>
		/// <param name="index">0-based entry index.</param>
		public void SetPlaylistIndex(int index)
		{
			playlistEntryCycler.SetNextIndex(index);
		}

        /// <summary>The index of the entry last returned by <see cref="GetNextPlaylistEntry"/>.</summary>
        /// <returns>0-based entry index.</returns>
        public int CurrentPlaylistIndex()
		{
			return currentPlaylistIndex;
		}

        /// <summary>
        /// How many entries have the scenario tag last requested from <see cref="GetPlaylistEntryByScenarioTag"/>.
        /// </summary>
        /// <returns>The entry count.</returns>
        public int GetNumberOfEntriesWithSelectedTag()
		{
			return selectedTagEntries.Count;
		}
	}
}