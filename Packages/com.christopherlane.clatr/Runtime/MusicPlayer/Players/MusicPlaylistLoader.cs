// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public class MusicPlaylistLoader
	{
		private MusicPlaylistAsset playlist;
		public MusicPlaylistAsset Playlist { get { return playlist; }}
		      
		ICycleable<int> playlistEntryCycler;
		int currentPlaylistIndex;

		List<MusicPlaylistEntry> selectedTagEntries = new List<MusicPlaylistEntry>();
		ICycleable<int> selectedTagEntryCycler;
		MusicScenarioTag currentlySelectedTag = MusicScenarioTag.None;

        /// <summary>
        /// Initializes a new instance of the <see cref="T:CLATR.MusicPlaylistLoader"/> class, with the required playlist.
        /// </summary>
		/// <param name="playlistToSetup">Playlistto setup.</param>
		public MusicPlaylistLoader(MusicPlaylistAsset playlistToSetup)
		{
			InitPlaylistLoader(playlistToSetup);
		}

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

		/// <summary>
		/// Gets any additional zone volume scaling for this assignment.
		/// </summary>
		/// <returns>The zone volume scaling.</returns>
		public float GetPlaylistVolume()
		{
			return playlist != null ? playlist.playlistVolume : 1.0f;
		}

		public void SetPlaylistIndex(int index)
		{
			playlistEntryCycler.SetNextIndex(index);
		}

        public int CurrentPlaylistIndex()
		{
			return currentPlaylistIndex;
		}

        public int GetNumberOfEntriesWithSelectedTag()
		{
			return selectedTagEntries.Count;
		}
	}
}