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
    
    #region Unity Events

    private void Awake(){
        samplerEventDispatcher = new SamplerEventDispatcher();

        StartCoroutine(WaitForSamplersToInit());
    }
    
    private void OnEnable(){
        if (playOnAwake) {
            StartCoroutine(DelayedPlayRequest(playOnAwakeDelay));
        }
    }

    private void OnDisable(){
        Stop(releaseTimeOverride: 0);
    }

    #endregion
    
    #region Implementing ISampler

    /// <summary>
    /// Load a specific clip for the next play on all associated samplers.
    /// </summary>
    /// <param name="clip"></param>
    public override void LoadClip(AudioClip clip){
        foreach (var sampler in samplers) {
            sampler.LoadClip(clip);
        }
    }

    /// <summary>
    /// Set the Loop mode for all associated samplers
    /// </summary>
    /// <param name="loopState"></param>
    public override void SetLoopMode(bool loopState){
        foreach (var sampler in samplers) {
            sampler.SetLoopMode(loopState);
        }
    }
    
    /// <summary>
    /// Returns "true" if *any* samplers are set to looping.
    /// </summary>
    /// <returns></returns>
    public override bool GetLoopMode(){
        //If *any* samplers are in looping mode, return true.
        foreach (var sampler in samplers) {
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
        
        var syncedScheduledTime = scheduledTime;
        if (syncedScheduledTime == 0) {
            syncedScheduledTime = AudioSettings.dspTime;
        }
        foreach (var sampler in samplers) {
            sampler.Play(volumeScale, pitchScale, syncedScheduledTime + SyncDelay, randomClipPosition);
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
        
        StopAllCoroutines();
        var syncedScheduledTime = scheduledTime;
        if (syncedScheduledTime == 0) {
            syncedScheduledTime = AudioSettings.dspTime;
        }
        foreach (var sampler in samplers) {
            sampler.Stop(syncedScheduledTime + SyncDelay, releaseTimeOverride);
        }
        
        samplerEventDispatcher.SendOnSamplerDidRequestStop();
    }

    public override void RegisterEventPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in samplers) {
            sampler.RegisterEventPitchModulator(modulator);
        }
    }

    public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in samplers) {
            sampler.UnregisterEventPitchModulator(modulator);
        }
    }

    public override void RegisterPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in samplers) {
            sampler.RegisterPitchModulator(modulator);
        }
    }
    
    public override void UnregisterPitchModulator(CLATRModulator<float> modulator){
        foreach (var sampler in samplers) {
            sampler.UnregisterPitchModulator(modulator);
        }
    }
    
    public override void RegisterVolumeModulator(CLATRModulator<float> modulator){
        foreach (var sampler in samplers) {
            sampler.RegisterVolumeModulator(modulator);
        }
    }
    
    public override void UnregisterVolumeModulator(CLATRModulator<float> modulator){
        foreach (var sampler in samplers) {
            sampler.UnregisterVolumeModulator(modulator);
        }
    }

    public override void CancelPendingStopRequests(){
        foreach (var sampler in samplers) {
            sampler.CancelPendingStopRequests();
        }
    }

    public override void SetPanPosition(float panning){
        foreach (var sampler in samplers) {
            sampler.SetPanPosition(panning);
        }
    }

    public override void SetStartPositionRange(float min, float max){
        foreach (var sampler in samplers) {
            sampler.SetStartPositionRange(min, max);
        }
    }
    
    #endregion

    IEnumerator WaitForSamplersToInit(){
        foreach (var sampler in samplers) {
            while (!sampler.IsInitialized) {
                yield return null;
            }
        }
        
        isInitialized = true;
        SendOnSamplerInitialized();
    }
    
    IEnumerator DelayedPlayRequest(float delayTimeSeconds){
        double playTime = AudioSettings.dspTime + delayTimeSeconds;
        
        if (!isInitialized) {
            yield return StartCoroutine(WaitForSamplersToInit());
        }
        yield return new WaitForSeconds(delayTimeSeconds);
        Play(scheduledTime: playTime);
    }
}
