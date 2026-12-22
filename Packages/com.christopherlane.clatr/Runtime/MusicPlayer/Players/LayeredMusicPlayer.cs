// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Plays a <see cref="LayeredMusicAsset"/>: several music layers on synced playback channels, each faded in or out as the intensity moves into or out of its range. Layers can also be one-shots on start or stop, and can play transition clips.
	/// </summary>
	[AddComponentMenu("CLATR/Music/Layered Music Player")]
	public class LayeredMusicPlayer : MusicPlayer
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
		/// The music asset currently able to be played by this Player.
		/// </summary>
		public LayeredMusicAsset musicStack;

		/// <summary>
		/// <para>A prefab that contains the needed components for a playback channel. </para>
		/// <para>This prefab slot allows customizing certain aspects of playback to match your project, like Audio Mixer output groups on the AudioSource.</para>
		/// </summary>
		public GameObject playbackChannelPrefab;

		/// <summary>
		/// <para>A prefab that contains the needed components for an ambisonic playback channel. </para>
		/// <para>This prefab slot allows customizing certain aspects of playback to match your project, like Audio Mixer output groups on the AudioSource.</para>
		/// </summary>
		public GameObject playbackChannelAmbiPrefab;

		/// <summary>
		/// The transition player to use for any shared transitions.
		/// </summary>
		public MusicTransitionsPlayer sharedTransitionsPlayer;

		[SerializeField, Range(0, 100)]
		private int intensity;

		List<PlaybackChannel> playbackChannels;

		/// <summary>
		/// <para>Gets or sets the intensity.</para>
		/// <para>When setting, also checks if any layers should fade up or down and triggers the change if needed.</para>
		/// </summary>
		/// <value>The intensity.</value>
		public int Intensity
		{
			get { return intensity; }
			set
			{
				int clampedIntensity = Mathf.Max(0, Mathf.Min(value, 100));

				//Callers often push intensity every frame; skip the full channel pass when nothing changed.
				if (clampedIntensity == intensity) { return; }

				intensity = clampedIntensity;
				UpdatePlayingChannels();
			}
		}

		[SerializeField]
		private bool playOnAwake;

		[SerializeField]
		private List<string> currentlyPlayingLayers = new List<string>();

		[SerializeField, Range(0.0f, 1.0f)]
		private float volume = 1.0f;

		[SerializeField, Range(0.0f, 1.0f)]
		private float volumeGroupA = 1.0f;

		[SerializeField, Range(0.0f, 1.0f)]
		private float volumeGroupB = 1.0f;

		[SerializeField, Range(0.0f, 1.0f)]
		private float volumeGroupC = 1.0f;

		[SerializeField, Range(0.0f, 1.0f)]
		private float volumeGroupD = 1.0f;

		//FloatModulator holds an event delegate, so Unity skips it regardless of [SerializeField].
		//These are populated by their field initializers at construction instead.
		private FloatModulator volumeModulator = new FloatModulator();

		private FloatModulator volumeGroupAModulator = new FloatModulator();

		private FloatModulator volumeGroupBModulator = new FloatModulator();

		private FloatModulator volumeGroupCModulator = new FloatModulator();

		private FloatModulator volumeGroupDModulator = new FloatModulator();
		
		private FloatModulator realtimeVolumeModulator = new FloatModulator();
		
		private bool isPlaying;

		private bool initialized;
		void Awake()
		{
			isPlaying = false;
			playbackChannels = new List<PlaybackChannel>();
			//If the shared transitions player is a prefab, instantiate it.
			if (sharedTransitionsPlayer != null && sharedTransitionsPlayer.gameObject.scene.name == null)
			{
				GameObject transitionsObject = Instantiate(sharedTransitionsPlayer.gameObject, transform);
				sharedTransitionsPlayer = transitionsObject.GetComponent<MusicTransitionsPlayer>();
			}

			if (musicStack != null)
			{
				if (sharedTransitionsPlayer != null && musicStack.sharedTransitions != null)
				{
					sharedTransitionsPlayer.SetTransitionData(musicStack.sharedTransitions);
				}
				BuildPlaybackChannels();
			}
			
			SetGroupVolume(LetteredGroup.A, volumeGroupA);
			SetGroupVolume(LetteredGroup.B, volumeGroupB);
			SetGroupVolume(LetteredGroup.C, volumeGroupC);
			SetGroupVolume(LetteredGroup.D, volumeGroupD);
		}

		private void OnEnable()
		{
			if (playOnAwake)
			{
				Play();
			}
		}

		private GameObject playbackChannelsObject;

		void BuildPlaybackChannels()
		{
			playbackChannels.Clear();

			playbackChannelsObject = new GameObject();
			playbackChannelsObject.transform.parent = transform;
			playbackChannelsObject.name = "Playback Channels";

			foreach (MusicLayerAssignment layerAssignment in musicStack.musicLayerAssignments)
			{
				SetupPlaybackChannel(layerAssignment, playbackChannelsObject);
			}
		}

		void SetupPlaybackChannel(MusicLayerAssignment layerAssignment, GameObject parentObject)
		{
			if (layerAssignment == null || layerAssignment.MusicLayer == null || layerAssignment.MusicLayer.audioClip == null)
			{
				Debug.LogWarning("Layered Music Player: skipping a music layer with no audio clip assigned.", this);
				return;
			}

			bool ambisonic = layerAssignment.MusicLayer.audioClip.ambisonic;
			GameObject channelPrefab = ambisonic && playbackChannelAmbiPrefab != null ? playbackChannelAmbiPrefab : playbackChannelPrefab;
			if (channelPrefab == null)
			{
				Debug.LogError("Layered Music Player: no playback channel prefab is assigned.", this);
				return;
			}

			PlaybackChannel newChannel = parentObject.AddComponent<PlaybackChannel>();
			newChannel.sharedTransitionPlayer = sharedTransitionsPlayer;
			//Feature mode and fade time must be set before Setup(), which uses them to configure the initial fade time.
			newChannel.featureMode = musicStack.featureMode;
			newChannel.SimpleFadeTime = musicStack.simpleFadeTime;
			newChannel.Setup(Instantiate(channelPrefab, parentObject.transform), layerAssignment.MusicLayer);
			newChannel.RegisterVolumeModulator(volumeModulator);
			newChannel.RegisterVolumeModulator(realtimeVolumeModulator);
			SetVolume(volume);
			if (layerAssignment.VolumeGroup != LetteredGroup.None)
			{
				newChannel.RegisterVolumeModulator(GetVolumeGroupModulator(layerAssignment.VolumeGroup));
			}
			newChannel.hideFlags = HideFlags.HideInInspector;
			playbackChannels.Add(newChannel);
		}

		/// <summary>
		/// Load a new music asset. This also completely rebuilds the playback channels to accommodate the needs of the new asset.
		/// </summary>
		/// <param name="musicAsset">Music asset.</param>
		public void LoadMusic(LayeredMusicAsset musicAsset)
		{
			if (musicAsset == null)
			{
				Debug.LogWarning("Layered Music Player: LoadMusic was called with a null asset.", this);
				return;
			}

			if (isPlaying)
			{
				//Switching while playing cuts the looping layers. Any OneShotOnStop layers still play out (see
				//DestroyPlaybackChannels). To fade out first, call Stop() before LoadMusic.
				Stop(0f);
			}

			if (musicStack == musicAsset) {
				//Don't rebuild the channels if this is the same music being requested.
				return;
			}
			
			DestroyPlaybackChannels();

			musicStack = musicAsset;

			if (sharedTransitionsPlayer) sharedTransitionsPlayer.SetTransitionData(musicStack.sharedTransitions);
			BuildPlaybackChannels();
		}

		void DestroyPlaybackChannels()
		{
			//Every PlaybackChannel component lives on the shared "Playback Channels" object, with its channel prefab as a child.
			//Destroying that container removes all of them at once.
			if (playbackChannelsObject != null)
			{
				//A fade-out from Stop(), or a OneShotOnStop layer, may still be sounding. Keep the old channels until they
				//go quiet, so that "Stop() then LoadMusic()" does not cut them off.
				List<PlaybackChannel> oldChannels = new List<PlaybackChannel>(playbackChannels);
				if (isActiveAndEnabled && AnyChannelSounding(oldChannels))
				{
					playbackChannelsObject.name = "Playback Channels (finishing)";
					finishingChannelObjects.Add(playbackChannelsObject);
					StartCoroutine(DestroyWhenSilent(playbackChannelsObject, oldChannels));
				}
				else
				{
					Destroy(playbackChannelsObject);
				}
				playbackChannelsObject = null;
			}
			playbackChannels.Clear();
		}

		//Old channel containers still finishing their sound after a LoadMusic.
		private readonly List<GameObject> finishingChannelObjects = new List<GameObject>();
		//Safety limit, in case a channel never reports that it has stopped.
		private const float MaxSecondsToFinish = 30f;

		IEnumerator DestroyWhenSilent(GameObject container, List<PlaybackChannel> channels)
		{
			float waited = 0f;
			while (container != null && waited < MaxSecondsToFinish && AnyChannelSounding(channels))
			{
				yield return null;
				waited += Time.unscaledDeltaTime;
			}
			finishingChannelObjects.Remove(container);
			if (container != null) Destroy(container);
		}

		static bool AnyChannelSounding(List<PlaybackChannel> channels)
		{
			foreach (PlaybackChannel channel in channels)
			{
				if (channel != null && channel.SamplerIsPlaying()) return true;
			}
			return false;
		}

		void OnDisable()
		{
			//Deactivation stops the DestroyWhenSilent coroutines, so clean up their containers now.
			foreach (GameObject container in finishingChannelObjects)
			{
				if (container != null) Destroy(container);
			}
			finishingChannelObjects.Clear();
		}

		/// <summary>
		/// <para>Updates the currently audible channels by checking if the current intensity is inside their intensity range.</para>
		/// <para>Automatically fades up or down layers as needed if their validity has changed.</para>
		/// </summary>
		public void UpdatePlayingChannels()
		{
			currentlyPlayingLayers.Clear();
			if (isPlaying)
			{
				if (playbackChannels != null)
				{
					foreach (PlaybackChannel channel in playbackChannels)
					{
						switch (channel.musicLayer.playMode) {
							case MusicLayer.PlaybackMode.LoopSynced:
								if (channel.musicLayer.IntensityInRange(intensity))
								{
									if (!channel.isPlaying)
									{
										channel.FadeUp(volume);
									}
									currentlyPlayingLayers.Add(channel.musicLayer.name);
								}
								else
								{
									if (channel.isPlaying)
									{
										channel.FadeDown(volume);
									}
								}
								break;
							case MusicLayer.PlaybackMode.LoopStartFresh:
								if (channel.musicLayer.IntensityInRange(intensity))
								{
									if (!channel.isPlaying) {
										//if the sampler is still playing, but the channel isn't, it's likely fading out, so just fade back up.
										if (channel.SamplerIsPlaying()) {
											channel.CancelPendingStopRequests();
											channel.FadeUp(volume);
										} else {
											if (channel.musicLayer.scaleVolumeOverIntensity) {
												channel.UpdateIntensityVolumeScaling(channel.musicLayer.IntensityVolumeInRange(intensity));
											}
											channel.Play(volume, AudioSettings.dspTime);	
										}
									}
									currentlyPlayingLayers.Add(channel.musicLayer.name);
								}
								else
								{
									if (channel.isPlaying)
									{
										channel.FadeDown(volume, stopAfterFade: true);
									}
								}
								break;
							case MusicLayer.PlaybackMode.LoopStartRandom:
								if (channel.musicLayer.IntensityInRange(intensity))
								{
									if (!channel.isPlaying) {
										//if the sampler is still playing, but the channel isn't, it's likely fading out, so just fade back up.
										if (channel.SamplerIsPlaying()) {
											channel.CancelPendingStopRequests();
											channel.FadeUp(volume);
										} else {
											if (channel.musicLayer.scaleVolumeOverIntensity) {
												channel.UpdateIntensityVolumeScaling(channel.musicLayer.IntensityVolumeInRange(intensity));
											}
											channel.Play(volume, AudioSettings.dspTime, randomClipPosition: true);	
										}
									}
									currentlyPlayingLayers.Add(channel.musicLayer.name);
								}
								else
								{
									if (channel.isPlaying)
									{
										channel.FadeDown(volume, stopAfterFade: true);
									}
								}
								break;
						}
					}
					
					//Scale volumes by intensity, if needed
					foreach (PlaybackChannel channel in playbackChannels) 
					{
						if (channel.isPlaying && channel.musicLayer.scaleVolumeOverIntensity) {
							channel.UpdateIntensityVolumeScaling(channel.musicLayer.IntensityVolumeInRange(intensity));
						}
					}
				}
			}
		}

		/// <summary>
		/// Sets an extra volume multiplier on every layer, for real-time changes such as ducking. Applied linearly, with no volume curve, and kept separate from <see cref="SetVolume"/>.
		/// </summary>
		/// <param name="newVolume">Linear volume multiplier, 0 to 1.</param>
		public void SetRealtimeVolumeModulator(float newVolume)
		{
			realtimeVolumeModulator.SetValue(newVolume);
		}
		
		/// <summary>
		/// Sets the volume of every layer assigned to a volume group. A volume curve is applied, so the slider feels even.
		/// </summary>
		/// <param name="group">The volume group. <see cref="LetteredGroup.None"/> does nothing.</param>
		/// <param name="newVolume">Slider volume, 0 to 1.</param>
		public void SetGroupVolume(LetteredGroup group, float newVolume)
		{
			switch (group)
			{
				case LetteredGroup.A:
					volumeGroupAModulator.SetValue(CLMath.ApplyPowerCurveToRange(newVolume, 0.0f, 1.0f, 1.7f));
					volumeGroupA = newVolume;
					break;
				case LetteredGroup.B:
					volumeGroupBModulator.SetValue(CLMath.ApplyPowerCurveToRange(newVolume, 0.0f, 1.0f, 1.7f));
					volumeGroupB = newVolume;
					break;
				case LetteredGroup.C:
					volumeGroupCModulator.SetValue(CLMath.ApplyPowerCurveToRange(newVolume, 0.0f, 1.0f, 1.7f));
					volumeGroupC = newVolume;
					break;
				case LetteredGroup.D:
					volumeGroupDModulator.SetValue(CLMath.ApplyPowerCurveToRange(newVolume, 0.0f, 1.0f, 1.7f));
					volumeGroupD = newVolume;
					break;
			}
		}

		FloatModulator GetVolumeGroupModulator(LetteredGroup group)
		{
			switch (group)
			{
				case LetteredGroup.A:
					return volumeGroupAModulator;
				case LetteredGroup.B:
					return volumeGroupBModulator;
				case LetteredGroup.C:
					return volumeGroupCModulator;
				case LetteredGroup.D:
					return volumeGroupDModulator;
				case LetteredGroup.None:
					return null;
			}
			return null;
		}

		/// <summary>Whether the music is playing.</summary>
		/// <returns>True between Play and Stop.</returns>
		public bool IsPlaying()
		{
			return isPlaying;
		}

		#region Implementing MusicPlayer


		/// <summary>
		/// Start playback using an explicit fade-in time for every layer, overriding the asset's fade settings.
		/// </summary>
		/// <param name="fadeTime">Fade-in time in seconds.</param>
		/// <param name="scheduledTime">DSP time to start playback.</param>
		public void Play(float fadeTime, double scheduledTime = 0)
		{
			double startTime = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;

			currentlyPlayingLayers.Clear();
			foreach (PlaybackChannel channel in playbackChannels)
			{
				bool channelAudible = channel.musicLayer.IntensityInRange(intensity);
				float playVolume = channelAudible ? volume : 0.0f;
				
				PlayChannel(channel, playVolume, startTime, fadeTime);

				if (channelAudible)
				{
					currentlyPlayingLayers.Add(channel.musicLayer.name);
				}
			}
			isPlaying = true;
		}
		
		/// <summary>
		/// Starts every layer in sync. Layers outside the current intensity range start at zero volume (or, for layers that do not need to stay synced, do not start), so they can fade in later in time with the rest.
		/// </summary>
		/// <param name="scheduledTime">DSP time to start at; 0 or a past time means now. Layers start 0.1 seconds after this, to give time to schedule them.</param>
		public override void Play(double scheduledTime = 0)
		{
			double startTime = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;

			currentlyPlayingLayers.Clear();
			foreach (PlaybackChannel channel in playbackChannels)
			{
				bool channelAudible = channel.musicLayer.IntensityInRange(intensity);
				float playVolume = channelAudible ? volume : 0.0f;
				
				PlayChannel(channel, playVolume, startTime);

				if (channelAudible)
				{
					currentlyPlayingLayers.Add(channel.musicLayer.name);
				}
			}
			isPlaying = true;
		}

		private void PlayChannel(PlaybackChannel channel, float playVolume, double startTime, float fadeOverride = -1f)
		{
			if (channel.musicLayer.scaleVolumeOverIntensity) {
				channel.UpdateIntensityVolumeScaling(channel.musicLayer.IntensityVolumeInRange(intensity));
			}
			switch (channel.musicLayer.playMode) {
				case MusicLayer.PlaybackMode.LoopSynced:
					channel.Play(playVolume, startTime + 0.1, fadeOverride);
					break;
				case MusicLayer.PlaybackMode.LoopStartFresh:
					if (playVolume > 0) {
						channel.Play(playVolume, startTime + 0.1, fadeOverride);
					}
					break;
				case MusicLayer.PlaybackMode.LoopStartRandom:
					if (playVolume > 0) {
						channel.Play(playVolume, startTime + 0.1, fadeOverride, randomClipPosition: true);
					}
					break;
				case MusicLayer.PlaybackMode.OneShotOnStart:
					channel.PlayOneShot(playVolume, startTime);
					break;
			}
		}

		/// <summary>
		/// <para>Stops every layer and triggers the layers set to play as one-shots on stop.</para>
		/// <para>In Advanced mode each layer uses its own stop delay and fade-out time.</para>
		/// </summary>
		/// <param name="scheduledTime">DSP time to start stopping at; 0 means now.</param>
		/// <param name="releaseTimeOverride">Fade-out time in seconds for every layer. 0 (the default) uses the configured fade times. To cut immediately, use <see cref="Stop(float, double)"/> with a fade time of 0.</param>
		/// <remarks>Beware the overloads: Stop(1.0) (a double) is a scheduled DSP time, while Stop(1.0f) or Stop(1) is a fade time.</remarks>
		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			//MusicPlayer uses 0 to mean "no override", while PlaybackChannel uses any value above -1 as an override.
			float fadeOverride = releaseTimeOverride > 0f ? releaseTimeOverride : -1f;
			foreach (PlaybackChannel channel in playbackChannels)
			{
				StopChannel(scheduledTime, channel, fadeOverride);
			}
			isPlaying = false;
			currentlyPlayingLayers.Clear();
		}

		/// <summary>
		/// Stop the currently playing music using an explicit fade time for every layer (0 = immediate cut).
		/// </summary>
		/// <param name="fadeTime">Fade-out time in seconds, overriding the asset's fade settings.</param>
		/// <param name="scheduledTime">DSP time at which to begin stopping.</param>
		public void Stop(float fadeTime, double scheduledTime = 0)
		{
			foreach (PlaybackChannel channel in playbackChannels)
			{
				StopChannel(scheduledTime, channel, fadeTime);
			}
			isPlaying = false;
			currentlyPlayingLayers.Clear();
		}

		private void StopChannel(double scheduledTime, PlaybackChannel channel, float fadeOverride = -1f)
		{
			switch (channel.musicLayer.playMode)
			{
				case MusicLayer.PlaybackMode.LoopSynced:
				case MusicLayer.PlaybackMode.LoopStartFresh:
				case MusicLayer.PlaybackMode.LoopStartRandom:
					channel.Stop(volume, scheduledTime, fadeOverride);
					break;
				case MusicLayer.PlaybackMode.OneShotOnStop:
					if (channel.musicLayer.IntensityInRange(intensity))
					{
						channel.PlayOneShot(volume, scheduledTime);
					}

					break;
			}
		}

		/// <summary>Sets the master volume. A volume curve is applied, so the slider feels even.</summary>
		/// <param name="newVolume">Slider volume, 0 to 1.</param>
		public override void SetVolume(float newVolume)
		{
			//Use an exponential mapping of the volume slider.
			volumeModulator.SetValue(CLMath.NormalizedFloatToVolumeCurve(newVolume));
			volume = newVolume;
		}

		/// <inheritdoc/>
		public override float GetVolume(){
			return volume;
		}

		/// <summary>Sets <see cref="Intensity"/>, which fades layers in or out as needed.</summary>
		/// <param name="newIntensity">Intensity, 0 to 100. Clamped.</param>
		public override void SetIntensity(int newIntensity)
		{
			Intensity = newIntensity;
		}

		/// <summary>Stops the music, using the configured fade times.</summary>
		public override void ResetPlayer()
        {
			Stop();
        }

        #endregion

        
	}
}