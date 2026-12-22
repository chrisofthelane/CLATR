// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Plays the entries of a <see cref="MusicPlaylistAsset"/> one after another on two alternating playback decks, so each track is scheduled to start exactly when the last one ends. Entries can be chosen by the playlist's cycle mode, by scenario tag or by index.
	/// </summary>
	[AddComponentMenu("CLATR/Music/Music Playlist Player")]
	public class MusicPlaylistPlayer : MusicPlayer
	{
		/// <summary>
		/// Text area where notes about the specific instance's implementation. 
		/// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
		/// </summary>
		[SerializeField]
		[TextArea]
		private string implementationNotes;

		/// <summary>The playlist to play. To change it at runtime, use <see cref="LoadPlaylist"/>.</summary>
		public MusicPlaylistAsset playlist;

		/// <summary>
		/// <para>A prefab that contains the needed components for a playback deck (must include audioSource and an ISampler. </para>
		/// <para>This prefab slot allows customizing certain aspects of playback to match your project, like Audio Mixer output groups on the AudioSource.</para>
		/// </summary>
		public GameObject playbackDeckPrefab;

        /// <summary>
        /// How to choose what to play from the playlist.
        /// </summary>
		public enum TrackSelectionMode
		{
			/// <summary>Uses the playlist's own cycle mode (in order, shuffled, random ...).</summary>
			PlaylistCycleMode,
			/// <summary>Plays the entry that has <see cref="requestedTagToPlay"/>.</summary>
			Tag,
			/// <summary>Plays the entry at <see cref="ManualPlaylistIndex"/>.</summary>
			Manual
		}      
		/// <summary>How the next entry is chosen.</summary>
		public TrackSelectionMode trackSelectionMode;

		/// <summary>The scenario tag to play in TrackSelectionMode.Tag.</summary>
		public MusicScenarioTag requestedTagToPlay;

		/// <summary>
		/// What to do at the end of an entry playing. Loop, go to the next track, or stop.
		/// </summary>
		public enum TrackEndBehavior
		{
			/// <summary>Repeats the current entry until a different one is requested.</summary>
			LoopCurrentTrack,
			/// <summary>Moves on to the next entry, chosen by the track selection mode.</summary>
			ProgressToNextTrack,
			/// <summary>Plays one entry, then stops.</summary>
			StopAfterPlaying
		}
		/// <summary>What happens when an entry finishes.</summary>
		public TrackEndBehavior trackEndBehavior;

        /// <summary>
        /// What to do with incoming intensity messages.
        /// </summary>
		public enum IntensityDestination
		{
			/// <summary>Intensity is ignored.</summary>
			None,
			/// <summary>Intensity scales the volume through a volume curve (<see cref="CLMath.NormalizedFloatToVolumeCurve"/>): 100 is full volume, 0 is silent.</summary>
			Volume,
			/// <summary>
			/// Intensity picks an entry by position: 0 is the first entry and 100 the last. Sets <see cref="ManualPlaylistIndex"/>, so it only changes what plays in Manual selection mode.
			/// </summary>
			PlaylistPosition,
			/// <summary>Intensity is written to a FloatVariable.</summary>
			FloatVariable,
			/// <summary>Intensity is written to an IntVariable.</summary>
			IntVariable,
		}      
		/// <summary>What <see cref="SetIntensity"/> changes.</summary>
		public IntensityDestination intensityDestination;

		[SerializeField]
		private FloatVariable intensityFloatVariable;

		[SerializeField]
		private IntVariable intensityIntVariable;

        /// <summary>
        /// The amount of time before a track ends before evaluating the next track change options. This leeway is to buffer and prep/schedule assets to allow seamless handoff
        /// </summary>
		public float changeLookaheadTime = 0.5f;


		private int manualPlaylistIndex;
        /// <summary>
        /// Gets or sets the manual mode entry selection by simple 0-based index.
        /// </summary>
        /// <value>The index of the manual playlist.</value>
		public int ManualPlaylistIndex
		{
			get { return manualPlaylistIndex; }
			set
			{
				int entryCount = GetNumberOfPlaylistEntries();

				//No playlist assigned, or an empty one, so there is no valid entry to select.
				//Guarding here also avoids a divide-by-zero on the wrap below.
				if (entryCount <= 0)
				{
					manualPlaylistIndex = 0;
					return;
				}

				//C# modulo keeps the sign of the dividend, so wrap negatives back into range
				//rather than indexing the entry list with a negative number.
				manualPlaylistIndex = ((value % entryCount) + entryCount) % entryCount;

				if (trackSelectionMode == TrackSelectionMode.Manual)
				{
					SetupNextPlayingEntry();
				}
			}
		}

        /// <summary>
        /// Whether a play command should be executed immediately, or wait for current playing tracks to end.
        /// </summary>
		public bool playRequestsImmediately;

		[SerializeField]
		private bool playOnAwake;

		[SerializeField, Range(0.0f, 1.0f)]
		private float volume = 1.0f;

		[SerializeField]
		private string currentEntryName = "";

		[SerializeField]
		private string[] playlistEntryNames;

        /// <summary>
        /// We use two decks to allow seamless handoffs between two tracks. This is like a DJ deck.
        /// </summary>
		private SimpleSampler playbackDeckA;
		private SimpleSampler playbackDeckB;

        /// <summary>
        /// This is just a reference to one of the two playback decks above.
        /// </summary>
		private SimpleSampler currentPlayDeck;

        /// <summary>
        /// A reference to the entry inside the playlist that we should play now.
        /// </summary>
		private MusicPlaylistEntry currentEntry;

        /// <summary>
        /// A reference to the next entry due to play on the decks.
        /// </summary>
		private MusicPlaylistEntry nextEntryToPlay;

        /// <summary>
        /// Bool used to toggle between decks.
        /// </summary>
		private bool deckSwitch;
		private bool isPlaying;

        /// <summary>
        /// AudioSettings.dspTime that the next track should start.
        /// </summary>
		private double nextStartTime;

        /// <summary>
		/// The expected end time of the track. Note: will not be accurate with pitch-altered sounds.
        /// </summary>
		private double endingTime = -1;
		private double alertTime;
		private double currentClipLength;

		/// <summary>
		/// Set by Play() so the next end-of-track evaluation knows it should start a track rather than react to one ending.
		/// </summary>
		private bool startRequested;

		/// <summary>
		/// Set when the next entry has already been chosen (e.g. by PlayByScenarioTag), so it is not advanced a second time.
		/// </summary>
		private bool nextEntryPrepared;

        /// <summary>
        /// Used to fetch clips from entries when requested.
        /// </summary>
		private MusicPlaylistLoader playlistLoader;

        /// <summary>
        /// Registers as a volume modulator on each playback deck, and can be modulated by intensity.
        /// </summary>
		private FloatModulator intensityVolumeModulator = new FloatModulator();

        private List<AudioSource> deckAudioSources;

        [SerializeField] private bool logPlaylistRequests; 
		void Awake(){
			deckAudioSources = new List<AudioSource>();
			BuildPlaybackChannels();
			playlistLoader = new MusicPlaylistLoader(playlist);
			LoadPlaylist(playlist);         
			intensityVolumeModulator.SetValue(1.0f);         
		}

		private void Start()
		{
			if (playOnAwake) Play();
		}

		private void OnValidate()
		{
			UpdatePlaylistEntryNames();
		}

		private void Update()
		{
			if (isPlaying)
			{
				if (AudioSettings.dspTime > alertTime)
				{
					ProcessNextTrackStartStop();
				}
			}
		}
		
		private void ProcessNextTrackStartStop()
		{
			switch (trackEndBehavior)
			{
				case TrackEndBehavior.LoopCurrentTrack:

                    //No active entry, setup playback and start.
					if (currentEntry == null)
					{
						//PlayByScenarioTag/PlayByPlaylistEntryName may already have chosen the entry; don't advance past it.
						if (!nextEntryPrepared || nextEntryToPlay == null)
						{
							SetupNextPlayingEntry();
						}
						PlayNextPlaylistItem(endingTime);
					}
                    //Changing entries here, stop the old one and start the next.
					else if (currentEntry != nextEntryToPlay)
					{
						StopCurrentDeck(endingTime);
						PlayNextPlaylistItem(endingTime);
					}
                    //Same entry should repeat
					else
					{
						// If the deck is playing, just repeat, otherwise start one up.
						if (currentPlayDeck != null && currentPlayDeck.IsPlaying())
							{
								RepeatCurrentPlaylistItem();	
						}
						else
						{
							PlayNextPlaylistItem(endingTime);
						}                  
					}
					break;
				case TrackEndBehavior.ProgressToNextTrack:
					StopCurrentDeck(endingTime);
					if (!nextEntryPrepared || nextEntryToPlay == null)
					{
						SetupNextPlayingEntry();
					}
					PlayNextPlaylistItem(endingTime);
					break;
				case TrackEndBehavior.StopAfterPlaying:
					if (startRequested)
					{
						//A play was requested: start the chosen entry once. The next evaluation (at its end) stops it.
						if (!nextEntryPrepared || nextEntryToPlay == null)
						{
							SetupNextPlayingEntry();
						}
						StopCurrentDeck(endingTime);
						PlayNextPlaylistItem(endingTime);
					}
					else
					{
						StopCurrentDeck(endingTime);
						currentEntry = null;
						isPlaying = false;
					}
					break;
			}
			startRequested = false;
			nextEntryPrepared = false;
		}

		/// <summary>
		/// Changes Track Selection mode to use Tags, and plays the entry with the given tag.
		/// </summary>
		/// <returns><c>true</c>, if by scenario tag was played, <c>false</c> otherwise.</returns>
		/// <param name="tag">The tag to play.</param>
		/// <param name="scheduledTime">DSP time to start playback.</param>
		public bool PlayByScenarioTag(MusicScenarioTag tag, double scheduledTime = 0)
		{
			if (playlist != null && playlist.HasEntryWithTag(tag))
			{
				trackSelectionMode = TrackSelectionMode.Tag;
                requestedTagToPlay = tag;
				SetupNextPlayingEntry();
				nextEntryPrepared = true;
                Play(scheduledTime);
				return true;
			}
			
			if (logPlaylistRequests) Debug.Log("Music Playlist: requested tag is not used in this playlist. Tag: " + tag.ToString());
			return false;
		}

        /// <summary>
        /// Changes Track Selection mode to Manual, and plays the entry with the given entry name
        /// </summary>
        /// <returns><c>true</c>, if by playlist entry name was played, <c>false</c> otherwise.</returns>
        /// <param name="playlistEntryNameToPlay">Playlist entry name to play.</param>
		/// <param name="scheduledTime">DSP time to start playback.</param>
		public bool PlayByPlaylistEntryName(string playlistEntryNameToPlay, double scheduledTime = 0)
		{
			int indexToPlay = playlist != null ? playlist.GetEntryIndexWithName(playlistEntryNameToPlay) : -1;
			if (indexToPlay != -1)
			{
				trackSelectionMode = TrackSelectionMode.Manual;
				ManualPlaylistIndex = indexToPlay;
				Play(scheduledTime);
				if (logPlaylistRequests) Debug.Log("Music Playlist: requested playing entry name: " + playlistEntryNameToPlay);
				return true;
			}
			
			if (logPlaylistRequests) Debug.Log("Music Playlist: requested entry name does not exist in this playlist. Name: " + playlistEntryNameToPlay);
			return false;         
		}

		private void SwitchCurrentPlayDeck()
		{
			deckSwitch = !deckSwitch;
			currentPlayDeck = deckSwitch ? playbackDeckA : playbackDeckB;
		}

		private void StopCurrentDeck(double scheduledTime, float releaseTimeOverride = 0f)
		{
			if (currentPlayDeck != null && currentPlayDeck.IsPlaying())
			{            
				currentPlayDeck.Stop(scheduledTime, releaseTimeOverride);
			}
		}

		private void RepeatCurrentPlaylistItem()
		{
			currentPlayDeck.SetLoopMode(true);
			endingTime = endingTime + currentClipLength;
			alertTime = endingTime - changeLookaheadTime;
		}

		private void SetupNextPlayingEntry()
		{
			switch (trackSelectionMode)
			{
				case TrackSelectionMode.PlaylistCycleMode:
					nextEntryToPlay = playlistLoader.GetNextPlaylistEntry();
					break;
				case TrackSelectionMode.Tag:
					nextEntryToPlay = playlistLoader.GetPlaylistEntryByScenarioTag(requestedTagToPlay);
					break;
				case TrackSelectionMode.Manual:
					nextEntryToPlay = GetNumberOfPlaylistEntries() > 0 ? playlist.playlistEntries[manualPlaylistIndex] : null;
					break;
			}
		}

		private void PlayNextPlaylistItem(double scheduledTime = 0)
		{
			if (playbackDeckA == null || playbackDeckB == null) return;
			SwitchCurrentPlayDeck();

			nextStartTime = scheduledTime;         

			if (nextEntryToPlay != null && nextEntryToPlay.Clip != null)
			{
				currentPlayDeck.LoadClip(nextEntryToPlay.Clip);
				currentPlayDeck.Play(nextEntryToPlay.Volume, scheduledTime: nextStartTime);
                            
				currentEntry = nextEntryToPlay;
				currentEntryName = currentEntry.EntryName;
				//timeSamples and Clip.samples are in the clip's own sample rate, not the output rate.
				double clipFrequency = currentEntry.Clip.frequency > 0 ? currentEntry.Clip.frequency : AudioSettings.outputSampleRate;
				currentClipLength = currentEntry.Clip.samples / clipFrequency;

				if (nextStartTime < AudioSettings.dspTime)
				{
					//If the clip was synced to play as if started earlier before the current time, adjust the ending time to be the adjusted time remaining.
                    double timeRemainingInClip = (currentEntry.Clip.samples - currentPlayDeck.AudioSource().timeSamples) / clipFrequency;
					endingTime = AudioSettings.dspTime + timeRemainingInClip;
                    
					//If it's a looping clip about to end, assume we want another loop added to the end time.
					if (timeRemainingInClip < changeLookaheadTime && currentEntry.Looping)
                    {
                        endingTime += currentClipLength;
                    }
				}
				else
				{
					//Clips scheduled in the future or now just use the start time plus their length for the ending time.
					endingTime = nextStartTime + currentClipLength;	
				}

				alertTime = endingTime - changeLookaheadTime;
                            
				isPlaying = true;
			}
			else
			{
				currentEntryName = "";
				isPlaying = false;
				endingTime = -1;
				alertTime = -1;
			}
		}

		private void BuildPlaybackChannels()
		{
			if (playbackDeckPrefab == null || playbackDeckPrefab.GetComponent<SimpleSampler>() == null)
			{
				Debug.LogError("Music Playlist Player: the playback deck prefab must be assigned and have a SimpleSampler on it.", this);
				enabled = false;
				return;
			}

			GameObject playbackDecksObject = new GameObject();
			playbackDecksObject.transform.parent = transform;
			playbackDecksObject.name = "Music Playback Decks";

			GameObject playbackDeckObjectA = Instantiate(playbackDeckPrefab, playbackDecksObject.transform);
			playbackDeckObjectA.name = "Playback Deck A";
			playbackDeckA = playbackDeckObjectA.GetComponent<SimpleSampler>();
			playbackDeckA.RegisterVolumeModulator(intensityVolumeModulator);

			GameObject playbackDeckObjectB = Instantiate(playbackDeckPrefab, playbackDecksObject.transform);
			playbackDeckObjectB.name = "Playback Deck B";
			playbackDeckB = playbackDeckObjectB.GetComponent<SimpleSampler>();
			playbackDeckB.RegisterVolumeModulator(intensityVolumeModulator);

			deckAudioSources.Clear();
			deckAudioSources.Add(playbackDeckA.AudioSource());
			deckAudioSources.Add(playbackDeckB.AudioSource());
		}

        /// <summary>
        /// Queues the next track, with an optional move count, which allows skipping.
        /// </summary>
		/// <param name="moveCount">(Optional) Move count. The number of entries in the playlist to move forward. Use to skip ahead more than one entry.</param>
		public void QueueNextTrack(int moveCount = 1)
		{
			// For Manual mode, we can just directly jump to the new index.
			if (trackSelectionMode == TrackSelectionMode.Manual)
			{
				ManualPlaylistIndex += moveCount;

			}
			else
			{
				//For tag-based or playlist cycle modes, load thru tracks in order until the requested move count is down to 0.
                //We do this with the full SetupNextPlayingEntry method to account for any specific cycle/random rules in use.
				int moveCounter = moveCount;
				while (moveCounter > 0)
				{
					SetupNextPlayingEntry();
					moveCounter--;
				}            
			}

            //Change requested, so signal playing decks to stop at the next end time.
			if (isPlaying)
			{
				StopCurrentDeck(endingTime);
			}         
			PlayNextPlaylistItem(endingTime);
		}

        /// <summary>
        /// Loads a new Playlist. Stops any currently playing playlist and reinitializes the player.
        /// </summary>
        /// <param name="newPlaylist">The new playlist to use.</param>
		public void LoadPlaylist(MusicPlaylistAsset newPlaylist)
		{
			if (isPlaying)
			{
				StopAll();
			}

			playlist = newPlaylist;
			playlistLoader.InitPlaylistLoader(playlist);
			nextEntryToPlay = null;
			nextEntryPrepared = false;

			if (playbackDeckA != null) playbackDeckA.SetMasterVolume(volume * playlistLoader.GetPlaylistVolume());
			if (playbackDeckB != null) playbackDeckB.SetMasterVolume(volume * playlistLoader.GetPlaylistVolume());

			currentPlayDeck = playbackDeckA;

			UpdatePlaylistEntryNames();
		}

        /// <summary>
        /// Used to update the list of valid playlist names in the current playlist.
        /// </summary>
		public void UpdatePlaylistEntryNames()
		{
			if (playlist == null)
			{
				playlistEntryNames = new string[0];
			}
			else
			{
				playlistEntryNames = new string[playlist.playlistEntries.Count];
                for (int i = 0; i < playlist.playlistEntries.Count; ++i)
                {
                    playlistEntryNames[i] = playlist.playlistEntries[i].EntryName;
                }   
			}
		}

		/// <summary>
		/// Stops both playback decks and clears the current and next entries. Most cases should use <see cref="Stop"/>; this is for a full reset.
		/// </summary>
		/// <param name="scheduledTime">DSP time to stop at; 0 means now.</param>
		/// <param name="releaseTimeOverride">Release time in seconds for this stop only; 0 uses the decks' envelope release.</param>
		public void StopAll(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			if (playbackDeckA != null) playbackDeckA.Stop(scheduledTime, releaseTimeOverride);
			if (playbackDeckB != null) playbackDeckB.Stop(scheduledTime, releaseTimeOverride);
			currentEntryName = "";
			currentEntry = null;
			nextEntryToPlay = null;
			isPlaying = false;
		}

		/// <summary>Whether the player is playing, or has a play pending.</summary>
		/// <returns>True while playing.</returns>
		public bool IsPlaying()
		{
			return isPlaying;
		}

        /// <summary>
        /// Reloads the playlist.
        /// </summary>
        /// <param name="stopPlayback">If set to <c>true</c> stops playback as well.</param>
		public void ResetPlaylist(bool stopPlayback = true)
		{
			if (stopPlayback && isPlaying)
			{
				StopAll();
			}

			playlistLoader.InitPlaylistLoader(playlist);
		}

		/// <summary>The number of entries in the current playlist.</summary>
		/// <returns>The entry count, or 0 if no playlist is set.</returns>
		public int GetNumberOfPlaylistEntries()
		{
			return playlist == null ? 0 : playlist.playlistEntries.Count;
		}

        /// <summary>
        /// Gets the name of the currently chosen playlist entry.
        /// </summary>
        /// <returns>The current entry name.</returns>
		public string GetCurrentEntryName()
		{
			return currentEntryName;
		}

		#region Implementing Music Player

		/// <summary>
		/// Starts the playlist. If <see cref="playRequestsImmediately"/> is off and a track is playing, the new track waits for it to end.
		/// </summary>
		/// <param name="scheduledTime">DSP time to start at; 0 means now. A time in the past starts the track partway in, as if it had started then.</param>
		public override void Play(double scheduledTime = 0)
		{         
			// If a scheduled time is given (ie, non-zero), we can use that to sync the clip/playback. Otherwise, start now (.dspTime)
            endingTime = scheduledTime > 0 || scheduledTime < 0 ? scheduledTime : AudioSettings.dspTime;
			startRequested = true;
			if (playRequestsImmediately)
            {
				ProcessNextTrackStartStop();
            }
			else
			{
				isPlaying = true;
                alertTime = -1;	
			}         
		}

		/// <summary>Stops the current track.</summary>
		/// <param name="scheduledTime">DSP time to stop at; 0 means now.</param>
		/// <param name="releaseTimeOverride">Release time in seconds for this stop only; 0 uses the deck's envelope release.</param>
		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			StopCurrentDeck(scheduledTime, releaseTimeOverride);
			isPlaying = false;
		}

		/// <summary>Sets the master volume. The decks play at this volume times the playlist's volume.</summary>
		/// <param name="newVolume">Linear volume, 0 to 1.</param>
		public override void SetVolume(float newVolume)
		{
			volume = newVolume;
			float newDeckVolume = volume * (playlist != null ? playlist.playlistVolume : 1.0f);
			if (playbackDeckA != null) playbackDeckA.SetMasterVolume(newDeckVolume);
			if (playbackDeckB != null) playbackDeckB.SetMasterVolume(newDeckVolume);
		}

		/// <inheritdoc/>
		public override float GetVolume(){
			return volume;
		}

		/// <summary>Sends an intensity value, applied as set by <see cref="intensityDestination"/>.</summary>
		/// <param name="newIntensity">Intensity, 0 to 100.</param>
		public override void SetIntensity(int newIntensity)
		{
			switch (intensityDestination)
			{
				case IntensityDestination.None:
					return;
				case IntensityDestination.Volume:
					intensityVolumeModulator.SetValue(CLMath.NormalizedFloatToVolumeCurve(Mathf.Clamp01(newIntensity * 0.01f))); //Scale intensity from 0-100 to 0.0-1.0
					return;
				case IntensityDestination.PlaylistPosition:
					//Map 0-100 onto entry indices 0..count-1. Clamp so intensity 100 selects the last entry rather than wrapping to the first.
					int entryCount = GetNumberOfPlaylistEntries();
					if (entryCount > 0)
					{
						ManualPlaylistIndex = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp(newIntensity, 0, 100) * 0.01f * entryCount), 0, entryCount - 1);
					}
					return;
				case IntensityDestination.FloatVariable:
					if (intensityFloatVariable) intensityFloatVariable.Value = newIntensity;
					break;
				case IntensityDestination.IntVariable:
					if (intensityIntVariable) intensityIntVariable.Value = newIntensity;
					break;
			}
		}

		/// <summary>
		/// Resets the player and sets the playlist index back to 0.
		/// </summary>
		public override void ResetPlayer()
		{
			ResetPlaylist();
			ManualPlaylistIndex = 0;
		}

		/// <summary>
		/// Whether either playback deck's AudioSource is playing. Unlike <see cref="IsPlaying"/>, this is false while a play is scheduled but not yet audible, and true while a stopped track is still releasing.
		/// </summary>
		/// <returns>True if either AudioSource is playing.</returns>
		public bool AudioSourcesPlaying(){
			if (deckAudioSources == null) return false;
			
			foreach (var audioSource in deckAudioSources) {
				if (audioSource.isPlaying) {
					return true;
				}
			}
			return false;
		}
	}

	#endregion
}