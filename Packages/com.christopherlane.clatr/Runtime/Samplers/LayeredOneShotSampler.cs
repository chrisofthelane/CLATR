// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CLATR
{
    [AddComponentMenu("CLATR/Samplers/Layered OneShot Sampler")]
    [DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder)]
    public class LayeredOneShotSampler : SingleAudioSourceSampler
    {
	    [SerializeField] private LayeredOneShotAsset layersAsset;

        [SerializeField] private bool setIntensityFromVolume = true;
        [SerializeField] private AnimationCurve volumeToIntensityMap = new AnimationCurve(new Keyframe[]
	        {new Keyframe(0, 0), new Keyframe(1, 100)});
        [SerializeField] private bool remapVolume = false;
        [SerializeField] private float remapVolumeMin = 0f;
        [SerializeField] private float remapVolumeMax = 1f;

        float eventVolume = 1.0f;
        float eventPitch = 1.0f;

        Coroutine scheduledStopCoroutine;

        private List<LayerHandler> _layerHandlers;
        
        private class LayerHandler{
	        public LayerHandler(OneShotSamplerLayer layer){
		        layerData = layer;
		        SetupZoneMapLoaders();
	        }
	        public OneShotSamplerLayer layerData;
	        private	List<SimpleZoneSampleLoader> zoneLoaders;

	        public struct LayerPlaybackData{
		        public LayerPlaybackData(AudioClip audioClip, float volumeScale){
			        clip = audioClip;
			        volume = volumeScale;
		        }
		        public AudioClip clip;
		        public float volume;
	        }
	        
	        public void SetupZoneMapLoaders(){
		        if (layerData.zoneMap == null) {
			        Debug.LogError("Attempting to setup sample zones without a zonemap assigned.");
			        return;
		        }

		        zoneLoaders = new List<SimpleZoneSampleLoader>();

		        foreach (SamplerZoneAssignment assignment in layerData.zoneMap.zoneAssignments) {
			        SimpleZoneSampleLoader zoneLoader = new SimpleZoneSampleLoader(assignment);
			        zoneLoaders.Add(zoneLoader);
		        }
	        }
	        
	        public List<LayerPlaybackData> GetAllValidClips(int intensity){
		        var layersToReturn = new List<LayerPlaybackData>();

		        foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders) {
			        if (zoneLoader.ZonePlaysOnPlay() && zoneLoader.ZoneAssignment().InRange(intensity)) {
				        layersToReturn.Add(new LayerPlaybackData(zoneLoader.GetNextSample(),zoneLoader.GetZoneVolume()));
			        }
		        }
			
		        return layersToReturn;
	        }
	        
	        public AudioClip GetNextClip(int intensity, ref float volume){
		        foreach (SimpleZoneSampleLoader zoneLoader in zoneLoaders) {
            		if (zoneLoader.ZonePlaysOnPlay() && zoneLoader.ZoneAssignment().InRange(intensity)) {
            			volume *= zoneLoader.GetZoneVolume();
            			return zoneLoader.GetNextSample();
            		}
            	}
		        return null;
            }
	        
	        public float GetVolume(int intensity = 100){
		        var volume = 1f;
		        if (layerData.scaleVolumeWithIntensity) {
			        volume = layerData.intensityVolumeCurve.Evaluate(intensity);
		        }

		        volume = volume + (Random.Range(0, layerData.volumeVariation) * 0.5f * CLMath.RandomSign());
		        return Mathf.Clamp01(volume);
	        }

	        public float GetDelay(){
		        return Random.Range(layerData.minDelay, layerData.maxDelay);
	        }
        }
        
        #region UnityEvents
        protected override void Awake(){
	        _layerHandlers = new List<LayerHandler>();
	        if (layersAsset != null) {
		        SetupLayers();
	        }

	        base.Awake();

	        //Must come after base.Awake(), which is where audioSource is assigned.
	        audioSource.loop = false;
        }

        //Incremented on every stop. Delayed layer plays remember the value they were scheduled with, and skip
        //playing if a stop has happened since.
        private int stopGeneration;

        //Set by Play(int intensity, ...) so that intensity is not replaced by the volume-derived one.
        private bool useExplicitIntensity;

        private bool hasStarted;
        //Set if Play is called before Start (typically by whoever just instantiated this object). That request wins:
        //play-on-awake must not add a second, default play a frame later.
        private bool playRequestedBeforeStart;

        private void OnEnable()
        {
	        //Play-on-awake waits for Start (so other components can connect in Awake), then replays on re-enable.
	        if (playOnAwake && hasStarted)
	        {
		        Play();
	        }
        }

        private void Start()
        {
	        hasStarted = true;
	        if (playOnAwake && !playRequestedBeforeStart)
	        {
		        Play();
	        }
        }
        
        private void OnDisable()
        {
	        StopAllCoroutines();
	        scheduledStopCoroutine = null;
        }

        #endregion

        public void SetSoundPalette(LayeredOneShotAsset soundAsset){
	        layersAsset = soundAsset;
	        SetupLayers();
        }
        
        /// <summary>
        /// Plays at an explicit intensity (0-100). This intensity is used even when "set intensity from volume" is enabled.
        /// </summary>
        public void Play(int intensity, float volumeScale = 1.0f, float pitchScale = 1.0f,
	        double scheduledTime = 0){
	        SetIntensity(intensity);
	        useExplicitIntensity = true;
	        Play(volumeScale, pitchScale, scheduledTime);
        }
        
        #region Implementing CLATRSampler
        /// <remarks>All layers play as one-shots on a single AudioSource, so they share its pitch: a later play
        /// (or a delayed layer starting) changes the pitch of one-shots that are still sounding.</remarks>
        public override void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false)
		{
			bool explicitIntensity = useExplicitIntensity;
			useExplicitIntensity = false;

			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to play a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			if (!hasStarted) playRequestedBeforeStart = true;

			//Reset external delay before sending the play request, in case any listeners will add to the start delay.         
			externalEventStartDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestPlay();

			currentScheduledStart = Math.Max((double) scheduledTime, AudioSettings.dspTime);
            currentScheduledStart += externalEventStartDelay;

            // If we previously scheduled a stop command, cancel it so we don't stop our new play request.
			if (scheduledStopCoroutine != null)
			{
				StopCoroutine(scheduledStopCoroutine);
				scheduledStopCoroutine = null;
			}
			
			//Scheduled times earlier than now should use now, so that a delay can still be added.
			double startDelay = (double)Random.Range(minStartDelay, maxStartDelay);
			currentScheduledStart += startDelay;
			
			float playDelay = (float)(currentScheduledStart - AudioSettings.dspTime);
			
			// Determine pitch and volume settings for this event
			CalculateEventPitch(pitchScale);
			CalculateEventVolume(volumeScale);

			//Apply modulators
			eventVolume *= volumeModulators.GetModulation();
			eventPitch *= pitchModulators.GetModulation();

			audioSource.pitch = eventPitch;

			if (setIntensityFromVolume)
			{
				if (!explicitIntensity)
				{
					SetIntensity((int)volumeToIntensityMap.Evaluate(eventVolume));
				}
				if (remapVolume)
				{
					eventVolume = CLMath.ScaleValue(Mathf.Clamp01(eventVolume), 0f, 1f, remapVolumeMin, remapVolumeMax);
				}
			}
			
			// If there is a clip loaded externally (clip overridden), flip the override flag off and do not pick a new clip.
			if (clipOverride)
			{
				clipOverride = false;

				if (clipToPlay == null) {
					//Nothing to play.
				} else if (playDelay > 0) {
					StartCoroutine(DelaySamplerPlay(playDelay, clipToPlay, eventVolume, eventPitch));	
				} else {
					audioSource.PlayOneShot(clipToPlay, eventVolume);
				}
			}
			else
			{
				foreach (var layer in _layerHandlers)
				{
					var layerVolume = eventVolume * layer.GetVolume(intensityRating.Value);
					var layerDelay = playDelay + layer.GetDelay();
					
					var layerValidItems = layer.GetAllValidClips(intensityRating.Value);
					foreach (var layerItem in layerValidItems) {
						if (layerDelay > 0) {
							StartCoroutine(DelaySamplerPlay(layerDelay, layerItem.clip, layerItem.volume * layerVolume, eventPitch));	
						} else {
							audioSource.PlayOneShot(layerItem.clip, layerItem.volume * layerVolume);
						}
					}
				}
			}

			samplerEventDispatcher.SendOnSamplerDidRequestPlay();
		}

        public override void SetStartPositionRange(float min, float max)
        {
	        //Unsupported. One-shot sounds cannot be started mid-clip.
        }
        
        public override void SetLoopMode(bool loopState)
        {
	        if (loopState == true)
	        {
		        Debug.LogWarning("Cannot set oneshot sampler to looping mode. " + gameObject.name, this);
	        }
        }

        public override bool GetLoopMode()
        {
	        return false;
        }
        public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			if (!isInitialized) {
				Debug.LogWarning("CLATR: Trying to stop a sampler that is not yet initialized: " + gameObject.name, this);
				return;
			}
			
            // If we previously scheduled a stop command, cancel it so we don't stop our new play request.
            if (scheduledStopCoroutine != null)
            {
                StopCoroutine(scheduledStopCoroutine);
				scheduledStopCoroutine = null;
            }
            
            externalEventStopDelay = 0;
			samplerEventDispatcher.SendOnSamplerWillRequestStop();

			currentScheduledStop = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
            currentScheduledStop += externalEventStopDelay;
            
			
			if (currentScheduledStop > AudioSettings.dspTime)
			{
				scheduledStopCoroutine = StartCoroutine(DelaySamplerStop((float) (currentScheduledStop - AudioSettings.dspTime)));
			}
			else
			{
				StopNow();
			}

			samplerEventDispatcher.SendOnSamplerDidRequestStop();
		}

        public override void CancelPendingStopRequests(){
	        if (scheduledStopCoroutine != null) {
		        StopCoroutine(scheduledStopCoroutine);
		        scheduledStopCoroutine = null;
	        }
        }

        public override bool IsPlaying()
		{
			return audioSource.isPlaying;
		}

		#endregion

		#region PrivateMethods
        
        private void CalculateEventVolume(float eventVolumeScale)
        {
	        float volumeVariation = 1.0f - Random.Range(0.0f, randomVolume);
	        eventVolume = masterVolume * eventVolumeScale * volumeVariation;
        }

        private void CalculateEventPitch(float eventPitchScale)
        {
	        eventPitch = masterPitch * eventPitchScale * eventPitchModulators.GetModulation();
	        float pitchVariation = eventPitch * Random.Range(-randomPitch, randomPitch);
	        eventPitch += pitchVariation;
        }
        
        private void StopNow()
        {
	        //Layers still waiting on their delay must not start after the stop.
	        stopGeneration++;
	        audioSource.Stop();
        }

        //Unscaled time: delays and stops are scheduled against the DSP clock, which ignores Time.timeScale.
        IEnumerator DelaySamplerStop(float waitInSeconds = 0)
        {
	        yield return new WaitForSecondsRealtime(waitInSeconds);
	        scheduledStopCoroutine = null;
	        StopNow();
        }

        IEnumerator DelaySamplerPlay(float waitInSeconds, AudioClip clip, float volume, float pitch)
        {
	        int generationAtSchedule = stopGeneration;
	        yield return new WaitForSecondsRealtime(waitInSeconds);
	        if (generationAtSchedule != stopGeneration || clip == null) yield break;
	        //Use the pitch of the play request that scheduled this layer (see the note on Play about shared pitch).
	        audioSource.pitch = pitch;
	        audioSource.PlayOneShot(clip, volume);
        }
        
        private void SetupLayers()
        {
	        _layerHandlers.Clear();
	        if (layersAsset == null || layersAsset.layers == null) return;
	        foreach (var layer in layersAsset.layers) {
		        _layerHandlers.Add(new LayerHandler(layer));
	        }
        }
        
        #endregion
    }
}
