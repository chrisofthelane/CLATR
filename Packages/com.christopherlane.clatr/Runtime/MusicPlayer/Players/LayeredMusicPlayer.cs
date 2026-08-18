// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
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

		void BuildPlaybackChannels()
		{
			playbackChannels.Clear();

			GameObject playbackChannelsObject = new GameObject();
			playbackChannelsObject.transform.parent = transform;
			playbackChannelsObject.name = "Playback Channels";

			foreach (MusicLayerAssignment layerAssignment in musicStack.musicLayerAssignments)
			{
				SetupPlaybackChannel(layerAssignment, playbackChannelsObject);
			}
		}

		void SetupPlaybackChannel(MusicLayerAssignment layerAssignment, GameObject parentObject)
		{
			PlaybackChannel newChannel = parentObject.AddComponent<PlaybackChannel>();
			newChannel.sharedTransitionPlayer = sharedTransitionsPlayer;
			if (layerAssignment.MusicLayer.audioClip.ambisonic)
			{
				newChannel.Setup(Instantiate(playbackChannelAmbiPrefab, parentObject.transform), layerAssignment.MusicLayer);
			}
			else
			{
				newChannel.Setup(Instantiate(playbackChannelPrefab, parentObject.transform), layerAssignment.MusicLayer);
			}
			newChannel.featureMode = musicStack.featureMode;
			newChannel.SimpleFadeTime = musicStack.simpleFadeTime;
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
			if (isPlaying)
			{
				Stop();
			}

			if (musicStack == musicAsset) {
				//Don't rebuild the channels if this is the same music being requested.
				return;
			}
			
			foreach (var channel in playbackChannels)
			{
				Destroy(channel.gameObject);
			}
			playbackChannels.Clear();

			musicStack = musicAsset;

			if (sharedTransitionsPlayer) sharedTransitionsPlayer.SetTransitionData(musicStack.sharedTransitions);
			BuildPlaybackChannels();
		}

		void DestroyPlaybackChannels()
		{
			for (int i = playbackChannels.Count - 1; i >= 0; i--)
			{
				Destroy(playbackChannels[i].gameObject);
				playbackChannels.RemoveAt(i);
			}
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

		public void SetRealtimeVolumeModulator(float newVolume)
		{
			realtimeVolumeModulator.SetValue(newVolume);
		}
		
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

		public bool IsPlaying()
		{
			return isPlaying;
		}

		#region Implementing MusicPlayer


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
		/// <para>Start playback of the layered music.</para>      
		/// <para>Even layers that won't be heard will be started (with zero volume), so that they stay in sync.</para>
		/// </summary>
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
		/// <para>Stop the currently playing music.</para>      
		/// <para>If any layers are set to play as One Shots On Stop, they will be triggered here.</para>
		/// <para>In advanced mode, each layer will use its own fade out or stop delay values to determine exactly when to stop.</para>
		/// </summary>
		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			foreach (PlaybackChannel channel in playbackChannels)
			{
				StopChannel(scheduledTime, channel, releaseTimeOverride);
			}
			isPlaying = false;
			currentlyPlayingLayers.Clear();
		}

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

		public override void SetVolume(float newVolume)
		{
			//Use an exponential mapping of the volume slider.
			volumeModulator.SetValue(CLMath.NormalizedFloatToVolumeCurve(newVolume));
			volume = newVolume;
		}

		public override float GetVolume(){
			return volume;
		}

		public override void SetIntensity(int newIntensity)
		{
			Intensity = newIntensity;
		}

		public override void ResetPlayer()
        {
			Stop();
        }

        #endregion

        
	}
}