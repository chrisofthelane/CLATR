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
	/// Plays and stops a group of samplers together, scheduling them for the same DSP time so they stay sample-accurately in sync (for example the stems of a piece of music). Settings and modulators are passed on to every sampler in the group.
	/// </summary>
	[AddComponentMenu("CLATR/Samplers/SyncedSamplersPlayer")]
	[DefaultExecutionOrder(CLATRStatics.DefaultSamplerExecutionOrder + 50)]
	public class SyncedSamplersPlayer : CLATRSampler 
	{
    
	    [SerializeField] private List<CLATRSampler> samplers;
	    [SerializeField] private bool playOnAwake;
	    [SerializeField] private float playOnAwakeDelay = 0.15f;
	    /// <summary>
	    /// Seconds added to every play and stop time, so all samplers in the group are scheduled before that moment arrives and start (or stop) together.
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

	    /// <summary>Whether any sampler in the group is playing.</summary>
	    /// <returns>True if at least one sampler is playing.</returns>
	    public override bool IsPlaying(){
	        foreach (var sampler in LiveSamplers()) {
	            if (sampler.IsPlaying()) return true;
	        }
	        return false;
	    }


	    /// <summary>Sets the clip for the next play on every sampler in the group.</summary>
	    /// <param name="clip">The clip to play next.</param>
	    public override void LoadClip(AudioClip clip){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.LoadClip(clip);
	        }
	    }

	    /// <summary>Sets the loop mode of every sampler in the group.</summary>
	    /// <param name="loopState">True to loop.</param>
	    public override void SetLoopMode(bool loopState){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.SetLoopMode(loopState);
	        }
	    }
    
	    /// <summary>Whether any sampler in the group is set to loop.</summary>
	    /// <returns>True if at least one sampler loops.</returns>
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
	    /// Plays every sampler in the group at the same DSP time (the scheduled time plus <see cref="SyncDelay"/>).
	    /// </summary>
	    /// <param name="volumeScale">Volume multiplier for this play, 0 to 1.</param>
	    /// <param name="pitchScale">Pitch multiplier for this play.</param>
	    /// <param name="scheduledTime">DSP time to start at; 0 means now. A time in the past is passed on unchanged, so samplers that sync their clip position to the scheduled time start partway into the clip.</param>
	    /// <param name="randomClipPosition">If true, each sampler starts from a random point in its clip.</param>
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
	    /// Stops every sampler in the group at the same DSP time (the scheduled time plus <see cref="SyncDelay"/>). Also cancels a pending play-on-awake.
	    /// </summary>
	    /// <param name="scheduledTime">DSP time to stop at; 0 means now.</param>
	    /// <param name="releaseTimeOverride">Release time in seconds for this stop only. 0 uses each sampler's envelope release.</param>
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

	    /// <summary>Registers an event-rate pitch modulator with every sampler in the group.</summary>
	    /// <param name="modulator">The modulator to register.</param>
	    public override void RegisterEventPitchModulator(CLATRModulator<float> modulator){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.RegisterEventPitchModulator(modulator);
	        }
	    }

	    /// <summary>Removes an event-rate pitch modulator from every sampler in the group.</summary>
	    /// <param name="modulator">The modulator to remove.</param>
	    public override void UnregisterEventPitchModulator(CLATRModulator<float> modulator){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.UnregisterEventPitchModulator(modulator);
	        }
	    }

	    /// <summary>Registers a continuous pitch modulator with every sampler in the group.</summary>
	    /// <param name="modulator">The modulator to register.</param>
	    public override void RegisterPitchModulator(CLATRModulator<float> modulator){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.RegisterPitchModulator(modulator);
	        }
	    }
    
	    /// <summary>Removes a continuous pitch modulator from every sampler in the group.</summary>
	    /// <param name="modulator">The modulator to remove.</param>
	    public override void UnregisterPitchModulator(CLATRModulator<float> modulator){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.UnregisterPitchModulator(modulator);
	        }
	    }
    
	    /// <summary>Registers a continuous volume modulator with every sampler in the group.</summary>
	    /// <param name="modulator">The modulator to register.</param>
	    public override void RegisterVolumeModulator(CLATRModulator<float> modulator){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.RegisterVolumeModulator(modulator);
	        }
	    }
    
	    /// <summary>Removes a continuous volume modulator from every sampler in the group.</summary>
	    /// <param name="modulator">The modulator to remove.</param>
	    public override void UnregisterVolumeModulator(CLATRModulator<float> modulator){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.UnregisterVolumeModulator(modulator);
	        }
	    }

	    /// <summary>Takes back pending stops on every sampler in the group.</summary>
	    public override void CancelPendingStopRequests(){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.CancelPendingStopRequests();
	        }
	    }

	    /// <summary>Sets the stereo pan of every sampler in the group.</summary>
	    /// <param name="panning">Pan position, from -1 (fully left) through 0 (center) to 1 (fully right).</param>
	    public override void SetPanPosition(float panning){
	        foreach (var sampler in LiveSamplers()) {
	            sampler.SetPanPosition(panning);
	        }
	    }

	    /// <summary>
	    /// Sets the start position range of every sampler in the group, as fractions of the clip length.
	    /// </summary>
	    /// <param name="min">Earliest start, 0 to 1.</param>
	    /// <param name="max">Latest start, 0 to 1.</param>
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
}
