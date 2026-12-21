// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using CLATR;
using UnityEngine;

[AddComponentMenu("CLATR/Samplers/SyncedSamplersPlayer")]
[DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder + 50)]
public class SyncedSamplersPlayer : CLATRSampler 
{
    
    [SerializeField] private List<CLATRSampler> samplers;
    [SerializeField] private bool playOnAwake;
    [SerializeField] private float playOnAwakeDelay = 0.15f;
    /// <summary>
    /// Amount of time in seconds to delay Play/Stop requests to help ensure sync across all samplers.
    /// </summary>
    public double SyncDelay = 0.05;
    
    private Coroutine initRoutine;
    private Coroutine delayedPlayRoutine;

    #region Unity Events

    private void Awake(){
        samplerEventDispatcher = new SamplerEventDispatcher();
    }
    
    private void OnEnable(){
        //Started here rather than in Awake so it resumes if the object was disabled before every sampler finished initializing.
        if (!isInitialized && initRoutine == null) {
            initRoutine = StartCoroutine(WaitForSamplersToInit());
        }

        if (playOnAwake) {
            delayedPlayRoutine = StartCoroutine(DelayedPlayRequest(playOnAwakeDelay));
        }
    }

    private void OnDisable(){
        //Unity stops coroutines when the GameObject is deactivated, but not when only this component is disabled,
        //so stop them explicitly. A pending play-on-awake must not fire on a disabled player.
        if (initRoutine != null) {
            StopCoroutine(initRoutine);
            initRoutine = null;
        }
        if (delayedPlayRoutine != null) {
            StopCoroutine(delayedPlayRoutine);
            delayedPlayRoutine = null;
        }


        //Nothing has played yet if we never finished initializing (also avoids warnings during teardown).
        if (isInitialized) {
            Stop(releaseTimeOverride: 0);
        }
    }

    #endregion

    /// <summary>
    /// The assigned samplers, skipping empty slots and destroyed samplers.
    /// </summary>
    private IEnumerable<CLATRSampler> LiveSamplers(){
        if (samplers == null) yield break;
        foreach (var sampler in samplers) {
            if (sampler != null) yield return sampler;
        }
    }
    
    #region Implementing ISampler

    /// <summary>
    /// True if any of the synced samplers is playing.
    /// </summary>
    public override bool IsPlaying(){
        foreach (var sampler in LiveSamplers()) {
            if (sampler.IsPlaying()) return true;
        }
        return false;
    }


    /// <summary>
    /// Load a specific clip for the next play on all associated samplers.
    /// </summary>
    /// <param name="clip"></param>
    public override void LoadClip(AudioClip clip){
        foreach (var sampler in LiveSamplers()) {
            sampler.LoadClip(clip);
        }
    }

    /// <summary>
    /// Set the Loop mode for all associated samplers
    /// </summary>
    /// <param name="loopState"></param>
    public override void SetLoopMode(bool loopState){
        foreach (var sampler in LiveSamplers()) {
            sampler.SetLoopMode(loopState);
        }
    }
    
    /// <summary>
    /// Returns "true" if *any* samplers are set to looping.
    /// </summary>
    /// <returns></returns>
    public override bool GetLoopMode(){
        //If *any* samplers are in looping mode, return true.
        foreach (var sampler in LiveSamplers()) {
            if (sampler.GetLoopMode() == true) {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Trigger playback for all associated samplers.
    /// </summary>
    /// <param name="volumeScale">Scale volume of this one sound event</param>
    /// <param name="pitchScale">Scale pitch of this one sound event</param>
    /// <param name="scheduledTime">Set the AudioSettings.dspTime for this event to play</param>
    /// <param name="randomClipPosition">Have the sound play from a random point in the clip</param>
    public override void Play(float volumeScale = 1, float pitchScale = 1, double scheduledTime = 0, bool randomClipPosition = false){
        if (!isInitialized) {
            Debug.LogWarning("CLATR: Trying to play a sampler that is not yet initialized: " + gameObject.name, this);
            return;
        }
        //Reset external delay before sending the play request, in case any listeners will add to the start delay.         
        externalEventStartDelay = 0;
        samplerEventDispatcher.SendOnSamplerWillRequestPlay();

        //The default of 0 means "now". Other times, including past and negative ones, are passed through unchanged:
        //samplers that sync their clip position to the scheduled time use a past time to start partway into the clip.
        //Listeners may have added a start delay above.
        double syncedScheduledTime = (scheduledTime == 0 ? AudioSettings.dspTime : scheduledTime) + externalEventStartDelay + SyncDelay;
        currentScheduledStart = System.Math.Max(syncedScheduledTime, AudioSettings.dspTime);

        foreach (var sampler in LiveSamplers()) {
            sampler.Play(volumeScale, pitchScale, syncedScheduledTime, randomClipPosition);
        }
        
        samplerEventDispatcher.SendOnSamplerDidRequestPlay();
    }
    
    /// <summary>
    /// Stop playback for all associated samplers
    /// </summary>
    /// <param name="scheduledTime">Set the AudioSettings.dspTime for this event to play</param>
    /// <param name="releaseTimeOverride">Apply an optional override to the release time if there is an attached envelope</param>
    public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0){
        if (!isInitialized) {
            Debug.LogWarning("CLATR: Trying to stop a sampler that is not yet initialized: " + gameObject.name, this);
            return;
        }
        externalEventStopDelay = 0;         
        samplerEventDispatcher.SendOnSamplerWillRequestStop();
        
        //Cancel a play-on-awake that has not happened yet (but not the initialization routine).
        if (delayedPlayRoutine != null) {
            StopCoroutine(delayedPlayRoutine);
            delayedPlayRoutine = null;
        }

        double syncedScheduledTime = (scheduledTime == 0 ? AudioSettings.dspTime : scheduledTime) + externalEventStopDelay + SyncDelay;
        currentScheduledStop = System.Math.Max(syncedScheduledTime, AudioSettings.dspTime);

        foreach (var sampler in LiveSamplers()) {
            sampler.Stop(syncedScheduledTime, releaseTimeOverride);
        }
        
        samplerEventDispatcher.SendOnSamplerDidRequestStop();
    }

    public override void RegisterEventPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in LiveSamplers()) {
            sampler.RegisterEventPitchModulator(modulator);
        }
    }

    public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in LiveSamplers()) {
            sampler.UnregisterEventPitchModulator(modulator);
        }
    }

    public override void RegisterPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in LiveSamplers()) {
            sampler.RegisterPitchModulator(modulator);
        }
    }
    
    public override void UnregisterPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in LiveSamplers()) {
            sampler.UnregisterPitchModulator(modulator);
        }
    }
    
    public override void RegisterVolumeModulator(CLATRModulator<float> modulator){
        foreach (var sampler in LiveSamplers()) {
            sampler.RegisterVolumeModulator(modulator);
        }
    }
    
    public override void UnregisterVolumeModulator(CLATRModulator<float> modulator){
        foreach (var sampler in LiveSamplers()) {
            sampler.UnregisterVolumeModulator(modulator);
        }
    }

    public override void CancelPendingStopRequests(){
        foreach (var sampler in LiveSamplers()) {
            sampler.CancelPendingStopRequests();
        }
    }

    public override void SetPanPosition(float panning){
        foreach (var sampler in LiveSamplers()) {
            sampler.SetPanPosition(panning);
        }
    }

    public override void SetStartPositionRange(float min, float max){
        foreach (var sampler in LiveSamplers()) {
            sampler.SetStartPositionRange(min, max);
        }
    }
    
    #endregion

    IEnumerator WaitForSamplersToInit(){
        foreach (var sampler in LiveSamplers()) {
            while (sampler != null && !sampler.IsInitialized) {
                yield return null;
            }
        }
        
        initRoutine = null;
        if (isInitialized) yield break;
        isInitialized = true;
        SendOnSamplerInitialized();
    }
    
    IEnumerator DelayedPlayRequest(float delayTimeSeconds){
        double playTime = AudioSettings.dspTime + delayTimeSeconds;
        
        //Wait for the single initialization routine started in OnEnable, rather than starting a second one.
        while (!isInitialized) {
            yield return null;
        }
        yield return new WaitForSecondsRealtime(delayTimeSeconds);
        delayedPlayRoutine = null;
        //Initialization may have taken longer than the delay; never ask for a start in the past, which would make
        //synced samplers start partway into their clips.
        Play(scheduledTime: System.Math.Max(playTime, AudioSettings.dspTime));
    }
}
