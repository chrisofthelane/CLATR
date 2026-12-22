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
	/// Plays one music layer for a <see cref="LayeredMusicPlayer"/>: drives the layer's sampler, its fades and its transition clips. Created and managed by the player.
	/// </summary>
	[System.Serializable]
	public class PlaybackChannel : MonoBehaviour
	{
		/// <summary>
        /// Whether the music asset should be evaluated in Simple or Advanced mode.
        /// </summary>
		public FeatureMode featureMode;

        /// <summary>
        /// The music layer played on this Playback Channel.
        /// </summary>
		public MusicLayer musicLayer;

        /// <summary>
        /// Whether the channel is currently playing or not.
        /// </summary>
        public bool isPlaying;
        
		private float simpleFadeTime;
        /// <summary>
		/// In Simple Mode: Sets the simple fade time.
        /// </summary>
        /// <value>the new simple fade time.</value>
		public float SimpleFadeTime
        {
	        get { return simpleFadeTime;}
			set { simpleFadeTime = value;}
		}
  
		[SerializeField]
        private GameObject channelObject;

        private FloatModulator intensityVolumeCurveModulator = new FloatModulator();
        
		private FloatModulator audioEffectFadeModulator;
		private FloatModulator layerVolumeModulator = new FloatModulator();

		/// <summary>
		/// The transitions player this channel uses: its own, the shared one, or none, depending on the layer's transition source. Set up by <see cref="Setup"/>.
		/// </summary>
		public MusicTransitionsPlayer transitionsPlayer;
		/// <summary>
		/// The player's shared transitions player. Must be set before <see cref="Setup"/> for layers that use shared transitions.
		/// </summary>
		public MusicTransitionsPlayer sharedTransitionPlayer;

		private SmoothVolumeFader audioEffectFader;
		private LerpingFloatSmoother samplerFader;
		private FloatModulator samplerFaderModulator;
		private CLATRSampler sampler;

		private bool useSamplerModFader;
		//Only one delayed fade target can be pending at a time: a newer fade request always replaces an older one.
		private Coroutine pendingFadeCoroutine;
		private Coroutine scheduledPostFadeStopCoroutine;
        /// <summary>
        /// Setup the playback channel using the input channel prefab and music layer.
        /// 
		/// <para>This method sets up the music playback, fading, and transitions for a channel.</para>
		/// <para>The channel prefab should have at least have an ISampler and an AudioSource on it. A default channel prefab is available in the CLATR/Prefabs.</para>
		/// You can use a customized prefab, though, to account for specific mixer output routings, 3D settings, etc.
		/// </summary>
        /// <param name="channelPrefab">Prefab to use for building the channel. 
		/// At minimum must have an ISampler and Audio Source. 
		/// If the sound is looping, should also have a Smooth Volume Scaler to handle fading.</param>
        /// <param name="assignedMusicLayer">The music Layer to play on this channel.</param>
		public void Setup(GameObject channelPrefab, MusicLayer assignedMusicLayer)
		{
			channelObject = channelPrefab;
			musicLayer = assignedMusicLayer;
			
			sampler = channelObject.GetComponent<CLATRSampler>();
			sampler.LoadClip(musicLayer.audioClip);
			
			switch (musicLayer.fadeStyle) {
				case MusicLayer.FadeStyle.AudioEffect:
					audioEffectFader = channelObject.AddComponent<SmoothVolumeFader>();
					audioEffectFader.controlMode = SmoothVolumeFader.ControlMode.Modulators;
					audioEffectFadeModulator = new FloatModulator();
					audioEffectFader.RegisterVolumeModulator(audioEffectFadeModulator);
					audioEffectFader.RegisterVolumeModulator(intensityVolumeCurveModulator);
					break;
				case MusicLayer.FadeStyle.SamplerModulation:
					useSamplerModFader = true;
					samplerFader = channelObject.AddComponent<LerpingFloatSmoother>();
					//Music keeps playing in real time, so fades must too (e.g. while the game is paused with timeScale = 0).
					samplerFader.useUnscaledTime = true;
					samplerFader.homeValue = 0f;
					samplerFader.SetTarget(0f);
					samplerFaderModulator = new FloatModulator();
					sampler.RegisterVolumeModulator(samplerFaderModulator);
					sampler.RegisterVolumeModulator(intensityVolumeCurveModulator);
					break;
			}
			
			SetupTransitionsPlayer();
			
			SetFadeValue(0f);

			sampler.RegisterVolumeModulator(layerVolumeModulator);

			switch (musicLayer.playMode) {
				case MusicLayer.PlaybackMode.LoopSynced:
				case MusicLayer.PlaybackMode.LoopStartFresh:
				case MusicLayer.PlaybackMode.LoopStartRandom:
					sampler.SetLoopMode(true);	
					break;
			}
            
            switch(featureMode)
            {
	            case FeatureMode.Simple:
		            SetFadeTime(simpleFadeTime);
		            break;
	            case FeatureMode.Advanced:
		            SetFadeTime(musicLayer.startFadeTime);
		            break;
            }       
		}

        /// <summary>
        /// Whether the channel's sampler is producing sound. Unlike <see cref="isPlaying"/>, this stays true while a layer plays at zero volume to stay in sync, and while it fades out.
        /// </summary>
        /// <returns>True if the sampler is playing.</returns>
        public bool SamplerIsPlaying(){
	        return sampler != null && sampler.IsPlaying();
        }
        
        private void LateUpdate(){
	        if (useSamplerModFader) {
		        samplerFaderModulator.SetValue(samplerFader.GetLerpedValue());
	        }
        }

        void SetupTransitionsPlayer()
		{
			//Look for a transitions player inside this channel's own prefab instance.
			//Several PlaybackChannel components can share one parent object, so searching from this component
			//(rather than from channelObject) would find another channel's transitions player.
			MusicTransitionsPlayer channelTransitionsPlayer = channelObject.GetComponentInChildren<MusicTransitionsPlayer>();

			switch (musicLayer.transitionSource)
			{
				case TransitionSource.None:
					//No player is needed. Destroy the channel's own one, if any.
					DestroyChannelTransitionsPlayer(channelTransitionsPlayer);
					transitionsPlayer = null;
					break;
				case TransitionSource.Shared:
					//The channel's own player is not needed; reference the shared one instead.
					DestroyChannelTransitionsPlayer(channelTransitionsPlayer);
					transitionsPlayer = sharedTransitionPlayer;
					break;
				case TransitionSource.LayerSpecific:
					transitionsPlayer = channelTransitionsPlayer;
					if (transitionsPlayer != null)
					{
						transitionsPlayer.SetTransitionData(musicLayer.transitionsData);
					}
					else
					{
						Debug.LogWarning("Music layer '" + musicLayer.name + "' uses layer-specific transitions, but its channel prefab has no MusicTransitionsPlayer.", channelObject);
					}
					break;
			}
		}

        private void DestroyChannelTransitionsPlayer(MusicTransitionsPlayer player)
		{
			if (player == null) return;
			//Never destroy the channel object itself; only a dedicated child object (or just the component).
			if (player.gameObject == channelObject) Destroy(player);
			else Destroy(player.gameObject);
		}

        /// <summary>
        /// Simply plays the sampler. Useful for simple sounds that do not have fades or delayed starts.
        /// </summary>
        /// <param name="triggeringVolume">Volume to play the one shot at.</param>
        /// <param name="scheduledTime">DSPTime to play this oneshot</param>
        public void PlayOneShot(float triggeringVolume, double scheduledTime = 0)
		{
			sampler.Play(triggeringVolume * musicLayer.GetVolume(), scheduledTime: scheduledTime);       
		}

        /// <summary>
        /// <para>Starts the layer's sampler. A layer can start at zero volume, to stay in sync with the others until it fades in.</para>
        /// <para>In Advanced mode, also applies the layer's start delay and triggers its start transition.</para>
        /// </summary>
        /// <param name="triggeringVolume">Above 0, the layer fades in and counts as playing; 0 starts it silently. Also scales the start transition volume.</param>
        /// <param name="startTime">DSP time to start at. A time in the past is passed on to the sampler, so a synced layer can start partway in.</param>
        /// <param name="fadeTimeOverride">Fade-in time in seconds; -1 uses the configured fade time.</param>
        /// <param name="randomClipPosition">If true, the sampler starts from a random point in the clip.</param>
        public void Play(float triggeringVolume, double startTime, float fadeTimeOverride = -1f, bool randomClipPosition = false)
		{
			//It is possible you want to start playing a sound to be in sync, but not hear it. Incoming volume will be 0 so isPlaying should be false.
			isPlaying = triggeringVolume > 0;

			//A new Play supersedes any post-fade stop still pending from an earlier FadeDown.
			CancelPostFadeStop();


			var playVolume = musicLayer.GetVolume();
			float scheduledDelay = startTime > AudioSettings.dspTime ? (float)(startTime - AudioSettings.dspTime) : 0.0f;
			switch(featureMode)
			{
				case FeatureMode.Simple:
					sampler.Play(volumeScale: playVolume, scheduledTime: startTime, randomClipPosition: randomClipPosition);
					SetFadeTime(fadeTimeOverride > -1f ? fadeTimeOverride : simpleFadeTime);
					ScheduleFadeValue(isPlaying ? 1.0f : 0.0f, scheduledDelay);
					break;
				case FeatureMode.Advanced:
					sampler.Play(volumeScale: playVolume, scheduledTime: startTime + musicLayer.startDelay, randomClipPosition: randomClipPosition);
					SetFadeTime(fadeTimeOverride > -1f ? fadeTimeOverride : musicLayer.startFadeTime);
					ScheduleFadeValue(isPlaying ? 1.0f : 0.0f, musicLayer.startDelay + scheduledDelay);
					if (isPlaying && transitionsPlayer) 
					{
						transitionsPlayer.PlayStartTransition(triggeringVolume * musicLayer.GetVolume() * CLMath.ApplyPowerCurveToRange(musicLayer.transitionsVolume, 0.0f, 1.0f, 1.7f), startTime);  
					}
					break;
			}         
		}

        /// <summary>
        /// Fades out and stops the layer. In Advanced mode, also applies the layer's stop delay and triggers its stop transition.
        /// </summary>
        /// <param name="transitionVolume">Volume for the stop transition clip.</param>
        /// <param name="scheduledTime">DSP time to start stopping at; 0 means now.</param>
        /// <param name="fadeTimeOverride">Fade-out time in seconds; -1 uses the configured fade time and 0 cuts immediately.</param>
        public void Stop(float transitionVolume, double scheduledTime = 0, float fadeTimeOverride = -1f)
		{
			float scheduledDelay = scheduledTime > AudioSettings.dspTime ? (float)(scheduledTime - AudioSettings.dspTime) : 0.0f;
			float fadeTime;
			//The sampler stop scheduled below replaces any earlier post-fade stop.
			CancelPostFadeStop();
			switch(featureMode)
            {
                case FeatureMode.Simple:
	                fadeTime = fadeTimeOverride > -1 ? fadeTimeOverride : simpleFadeTime;
	                sampler.Stop(AudioSettings.dspTime + scheduledDelay + fadeTime);
	                SetFadeTime(fadeTime);
	                ScheduleFadeValue(0.0f, scheduledDelay);
                    break;
                case FeatureMode.Advanced:
	                fadeTime = fadeTimeOverride > -1 ? fadeTimeOverride : musicLayer.stopFadeTime;
	                sampler.Stop(AudioSettings.dspTime + musicLayer.stopDelay + fadeTime + scheduledDelay);
	                SetFadeTime(fadeTime);
					ScheduleFadeValue(0.0f, musicLayer.stopDelay + scheduledDelay);
					if (isPlaying && transitionsPlayer) 
                    {
						transitionsPlayer.PlayStopTransition(transitionVolume * musicLayer.GetVolume() * CLMath.ApplyPowerCurveToRange(musicLayer.transitionsVolume, 0.0f, 1.0f, 1.7f));    
                    }
                    break;
            }
			isPlaying = false;
		}

        /// <summary>
        /// Cancels a scheduled sampler stop, a pending delayed fade and a pending stop after a fade-down.
        /// </summary>
        public void CancelPendingStopRequests(){
			sampler.CancelPendingStopRequests();
			CancelPendingFade();
			CancelPostFadeStop();
        }

        private void CancelPendingFade(){
			if (pendingFadeCoroutine != null) {
				StopCoroutine(pendingFadeCoroutine);
				pendingFadeCoroutine = null;
			}
        }

        private void CancelPostFadeStop(){
			if (scheduledPostFadeStopCoroutine != null) {
				StopCoroutine(scheduledPostFadeStopCoroutine);
				scheduledPostFadeStopCoroutine = null;
			}
        }
        
        
        /// <summary>
		/// <para>Fades up an already playing track.</para>
		/// <para>Also triggers a FadeUp Transition clip if appropriate.</para>
        /// </summary>
        /// <param name="triggeringVolume">The volume used for any fade transitions that accompany this fade up.</param>
		public void FadeUp(float triggeringVolume = 1.0f)
        {
			isPlaying = true;

			//Fading up must cancel a pending (delayed) fade-down or post-fade stop, or the layer ends up silent while marked as playing.
			CancelPostFadeStop();

			switch(featureMode)
            {
                case FeatureMode.Simple:
                    SetFadeTime(simpleFadeTime);
					ScheduleFadeValue(1.0f, 0f);
                    break;
                case FeatureMode.Advanced:
					SetFadeTime(musicLayer.fadeUpTime);
					ScheduleFadeValue(1.0f, musicLayer.fadeUpDelay);
					if (transitionsPlayer)
					{
						transitionsPlayer.PlayFadeUpTransition(triggeringVolume * musicLayer.GetVolume() * CLMath.ApplyPowerCurveToRange(musicLayer.transitionsVolume, 0.0f, 1.0f, 1.7f));	
					}               
                    break;
            }
        }

		/// <summary>
		/// Fades down a playing layer. In Advanced mode, also applies the layer's fade-down delay and triggers its fade-down transition.
		/// </summary>
		/// <param name="triggeringVolume">Volume for the fade-down transition clip.</param>
		/// <param name="stopAfterFade">If true, the sampler stops once the fade has finished. If false, it keeps playing silently so it stays in sync.</param>
		public void FadeDown(float triggeringVolume = 1.0f, bool stopAfterFade = false){
			switch(featureMode)
            {
                case FeatureMode.Simple:
                    SetFadeTime(simpleFadeTime);
					ScheduleFadeValue(0.0f, 0f);
                    CancelPostFadeStop();
                    if (stopAfterFade) {
	                    scheduledPostFadeStopCoroutine = StartCoroutine(WaitToStopSampler(simpleFadeTime));
                    }
                    break;
                case FeatureMode.Advanced:
					SetFadeTime(musicLayer.fadeDownTime);
					ScheduleFadeValue(0.0f, musicLayer.fadeDownDelay);
					CancelPostFadeStop();
					if (stopAfterFade) {
						scheduledPostFadeStopCoroutine = StartCoroutine(WaitToStopSampler(musicLayer.fadeDownTime + musicLayer.fadeDownDelay));
					}
					
					if (isPlaying && transitionsPlayer)
					{
						transitionsPlayer.PlayFadeDownTransition(triggeringVolume * musicLayer.GetVolume() * CLMath.ApplyPowerCurveToRange(musicLayer.transitionsVolume, 0.0f, 1.0f, 1.7f));	
					}               
                    break;
            }

			isPlaying = false;
		}

        void SetFadeTime(float time)
		{
			switch (musicLayer.fadeStyle) {
				case MusicLayer.FadeStyle.AudioEffect:
					audioEffectFader.smoothingTime = time;
					break;
				case MusicLayer.FadeStyle.SamplerModulation:
					samplerFader.lerpSpeedInSeconds = time;
					break;
			}
		}

        void SetFadeValue(float fadeVolume){
	        switch (musicLayer.fadeStyle) {
		        case MusicLayer.FadeStyle.AudioEffect:
			        audioEffectFadeModulator.SetValue(fadeVolume);
			        break;
		        case MusicLayer.FadeStyle.SamplerModulation:
			        samplerFader.SetTarget(fadeVolume);
			        break;
	        }
        }

		/// <summary>
        /// Sends a fade target now, or after a delay. Replaces any fade target that is still waiting to be sent.
        /// </summary>
        void ScheduleFadeValue(float targetVolume, float waitTime)
        {
	        CancelPendingFade();
	        if (waitTime <= 0f)
	        {
		        SetFadeValue(targetVolume);
		        return;
	        }
	        pendingFadeCoroutine = StartCoroutine(WaitToSendFadeValue(targetVolume, waitTime));
        }

		//Delays use unscaled time: they line up with DSP-scheduled sampler starts/stops, which ignore Time.timeScale.
		IEnumerator WaitToSendFadeValue(float targetVolume, float waitTime)
        {
	        if (waitTime > 0) yield return new WaitForSecondsRealtime(waitTime);

	        pendingFadeCoroutine = null;
			SetFadeValue(targetVolume);
        }

		IEnumerator WaitToStopSampler(float waitTime)
		{
			if (waitTime > 0) yield return new WaitForSecondsRealtime(waitTime);
			sampler.Stop();
			scheduledPostFadeStopCoroutine = null;
		}
		
		/// <summary>
        /// Add a volume modulator to the associated sampler. For example, this can be used to add a volume modulation to follow a higher global music volume.
        /// </summary>
        /// <param name="modulator">Modulator.</param>
		public void RegisterVolumeModulator(CLATRModulator<float> modulator)
		{
			if (sampler != null)
			{
				sampler.RegisterVolumeModulator(modulator);
			}
		}

		/// <summary>Sets the volume scale from the layer's intensity volume curve.</summary>
		/// <param name="newVolumeScale">Linear volume multiplier, 0 to 1.</param>
		public void UpdateIntensityVolumeScaling(float newVolumeScale){
			intensityVolumeCurveModulator.SetValue(newVolumeScale);
		}
	}   
}