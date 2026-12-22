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
	/// A control-rate AHDSR envelope that produces a value instead of shaping audio, for modulating other parameters (see <see cref="EnvelopeToSamplerMods"/> and <see cref="EnvelopeToFloatProcessing"/>). Unlike the audio envelope, it advances itself: call <see cref="UpdateValue"/> regularly with the time that has passed.
	/// </summary>
	public class AHDSREnvelopeModulationProcessor
    {
		/// <summary>Creates a processor for the given settings. Call <see cref="Init"/> before use.</summary>
		/// <param name="envelopeDataToUse">The envelope settings to read.</param>
		/// <param name="interpolationStyleToUse">How to ramp during attack, decay and release.</param>
		public AHDSREnvelopeModulationProcessor(IAHDSREnvelopeData envelopeDataToUse, EnvelopeInterpolationStyle interpolationStyleToUse)
		{
            envelopeData = envelopeDataToUse;
            interpolationStyle = interpolationStyleToUse;
		}
              
		private IAHDSREnvelopeData envelopeData;      
        private EnvelopeInterpolationStyle interpolationStyle;

		float peakAmount;
		float attackTime;
		float holdTime;
		float decayTime;
		float sustainAmount;
		float releaseTime;

        float curvePower = 3f;

        float sustainScaleAmount;

        float currentScaleAmount;
        float currentSegmentScaleStart;
        float currentSegmentScaleTarget;
        float currentSegmentValueRange;
        float currentSegmentTargetOffset;

        float currentSegmentTime;
        float totalSegmentTime;
        float currentSegmentProgress;

        bool envelopeValueWasChanged;

        AHDSREnvelopeState state;
		//Time spent in the current segment, accumulated from the deltas passed to UpdateValue, so it runs on whatever
		//clock the caller uses (scaled or unscaled).
		float elapsedSegmentTime;

        /// <summary>Signature of <see cref="OnEnvelopeFinished"/>.</summary>
        public delegate void EnvelopeFinished();
        /// <summary>Raised when the envelope reaches Off at the end of its release.</summary>
        public event EnvelopeFinished OnEnvelopeFinished;

        /// <summary>
        /// Reads the settings and resets the envelope to Off with a value of 0. The next <see cref="UpdateValue"/> reports that 0.
        /// </summary>
        public void Init()
		{
			state = AHDSREnvelopeState.Off;
            UpdateEnvelopeSegments();
            currentScaleAmount = 0;
            currentSegmentTime = 0;
            envelopeValueWasChanged = true;
		}

        /// <summary>
        /// Switches to different envelope settings. They are read at the next <see cref="Start"/> or <see cref="Init"/>.
        /// </summary>
        /// <param name="envelopeDataToUse">The new settings.</param>
        public void SetEnvelope(IAHDSREnvelopeData envelopeDataToUse)
        {
            envelopeData = envelopeDataToUse;
        }

        /// <summary>Changes how the envelope ramps. Takes effect from the next update.</summary>
        /// <param name="interpolationStyleToUse">The new ramp style.</param>
        public void SetInterpolationStyle(EnvelopeInterpolationStyle interpolationStyleToUse)
        {
            interpolationStyle = interpolationStyleToUse;
        }

        void UpdateEnvelopeSegments()
        {
            peakAmount = envelopeData.Peak();
            attackTime = envelopeData.Attack();
            holdTime = envelopeData.Hold();
            decayTime = envelopeData.Decay();
            sustainAmount = envelopeData.Sustain();
            releaseTime = envelopeData.Release();

            sustainScaleAmount = peakAmount * sustainAmount;
        }

        /// <summary>
        /// Starts the envelope. Re-reads the settings (clearing any release override), then follows the settings' start mode: Catch attacks from the current value, Legato attacks only if off or releasing, Retrigger restarts from 0.
        /// </summary>
        public void Start()
        {
            envelopeData.UpdateValues();

            //Always re-read the settings. The "dirty" flag lives on the (possibly shared) data asset, so when
            //several envelopes share one asset, only the first to start would see it. Re-reading is cheap,
            //and it also clears any per-note release override.
            UpdateEnvelopeSegments();
            
            switch (envelopeData.StartMode())
            {
                case AHDSREnvelopeData.EnvelopeStartMode.Catch:
                    //In catch mode, if we're already at peak sustain, just carry on.
                    if (state == AHDSREnvelopeState.Sustain) break;
                    currentSegmentTime = 0f;
                    currentSegmentProgress = 0f;
                    MoveToAttack();
                    break;
                case AHDSREnvelopeData.EnvelopeStartMode.Legato:
                    if (state == AHDSREnvelopeState.Off || state == AHDSREnvelopeState.Release)
                    {
                        currentSegmentTime = 0f;
                        currentSegmentProgress = 0f;
                        MoveToAttack();
                    }
                    break;
                case AHDSREnvelopeData.EnvelopeStartMode.Retrigger:
					currentScaleAmount = 0f;
                    currentSegmentTime = 0f;
                    currentSegmentProgress = 0f;
                    envelopeValueWasChanged = true;
                    MoveToAttack();
                    break;
            }
        }

        /// <summary>Moves the envelope into its release, from its current value.</summary>
        public void Stop()
        {
            currentSegmentTime = 0;
            currentSegmentProgress = 0;
            MoveToRelease();
        }

		/// <summary>Advances the envelope and writes its value if it changed.</summary>
		/// <param name="value">Receives the envelope value when it has changed; left alone otherwise.</param>
		/// <param name="timeSinceLastUpdate">Seconds since the previous call, on whatever clock the caller uses.</param>
		/// <returns>True if <paramref name="value"/> was updated.</returns>
		public bool UpdateValue(ref float value, float timeSinceLastUpdate)
        {
            if (state == AHDSREnvelopeState.Off) 
            {
                if (envelopeValueWasChanged) 
                {
                    value = currentScaleAmount;
                    envelopeValueWasChanged = false;
                    return true;
                }
                else 
                {
                    //Envelope isn't active. Just return the current value without updating.
                    return false;
                }
            }

            elapsedSegmentTime += timeSinceLastUpdate;

            if (EnvelopeStateIsTimed()) 
            {
                UpdateSegmentProgress(timeSinceLastUpdate);
            }

            switch (state)
            {
                case AHDSREnvelopeState.Attack:
                    ProcessMovingScaleBlock();
                    break;
                case AHDSREnvelopeState.Decay:
                    ProcessMovingScaleBlock();
                    break;
                case AHDSREnvelopeState.Release:
                    ProcessMovingScaleBlock();
                    break;
            }

            if (envelopeValueWasChanged) {
                value = currentScaleAmount;
                envelopeValueWasChanged = false;
                return true;
            } else {
                return false;
            }
        }

        void GoToNextState()
        {
            switch (state)
            {
                case AHDSREnvelopeState.Off:
                    MoveToAttack();
                    break;
                case AHDSREnvelopeState.Attack:
                    MoveToHold();
                    break;
                case AHDSREnvelopeState.Hold:
                    MoveToDecay();
                    break;
                case AHDSREnvelopeState.Decay:
                    MoveToSustain();
                    break;
                case AHDSREnvelopeState.Sustain:
                    MoveToRelease();
                    break;
                case AHDSREnvelopeState.Release:
                    MoveToOff();
                    break;
            }
        }

        void UpdateSegmentProgress(float timeSinceLastUpdate) 
        {
            currentSegmentTime += timeSinceLastUpdate;
            if (currentSegmentTime > totalSegmentTime) {
                float segmentTimeOverrun = currentSegmentTime - totalSegmentTime;
                currentSegmentTime = segmentTimeOverrun;
                GoToNextState();
            }
            else
            {
                currentSegmentProgress = currentSegmentTime / totalSegmentTime;
            }
        }

		void ProcessMovingScaleBlock()
        {
            switch (interpolationStyle)
            {
                case EnvelopeInterpolationStyle.CustomCurves:
                    ProcessCurvedMovingScaleBlock();
                    break;
				case EnvelopeInterpolationStyle.Linear:
                    ProcessLinearMovingScaleBlock();
                    break;
				case EnvelopeInterpolationStyle.FastExponential:
                    ProcessExponentialMovingScaleBlock();
                    break;
            }
            envelopeValueWasChanged = true;
        }

        void ProcessCurvedMovingScaleBlock()
        {
            currentScaleAmount = (GetSegmentCurveValue(currentSegmentProgress) * currentSegmentValueRange) + currentSegmentTargetOffset;
        }
        
        void ProcessLinearMovingScaleBlock()
        {
            currentScaleAmount = Mathf.Lerp(currentSegmentScaleStart, currentSegmentScaleTarget, currentSegmentProgress);
        }

        void ProcessExponentialMovingScaleBlock()
        {
            currentScaleAmount = CLMath.ScaleValue(currentSegmentTime, 0f, totalSegmentTime, currentSegmentScaleStart, currentSegmentScaleTarget, curvePower);
        }

        /// <summary>
        /// Moves to attack.
        /// </summary>
        /// <returns>The time in seconds of the attack segment of the envelope.</returns>
        void MoveToAttack()
        {
            state = AHDSREnvelopeState.Attack;

            if (attackTime > 0)
            {
                if (currentSegmentTime > attackTime)
                {
                    // The segment overrun is already past the full attack time, move on to hold.
                    // This could happen with very fast attack times and slow update rates. 
                    currentSegmentTime -= attackTime;
                    GoToNextState();
                    return;
                }

                currentSegmentScaleStart = currentScaleAmount;
                currentSegmentScaleTarget = peakAmount;
                currentSegmentValueRange = currentSegmentScaleTarget - currentSegmentScaleStart;
                currentSegmentTargetOffset = currentSegmentScaleStart;
                totalSegmentTime = attackTime;
                currentSegmentProgress = currentSegmentTime / totalSegmentTime;
                elapsedSegmentTime = 0f;
            }
            else
            {
                GoToNextState();
            }
        }

        void MoveToHold()
		{
			state = AHDSREnvelopeState.Hold;

            if (holdTime > 0)
            {
                if (currentSegmentTime > holdTime)
                {
                    // The segment overrun is already past the full hold time, move on to decay.
                    // This could happen with very fast hold times and slow update rates. 
                    currentSegmentTime -= holdTime;
                    GoToNextState();
                    return;
                }

                currentScaleAmount = peakAmount;
                totalSegmentTime = holdTime;
                currentSegmentProgress = currentSegmentTime / totalSegmentTime;
                envelopeValueWasChanged = true;
				elapsedSegmentTime = 0f;

            } else
            {
                GoToNextState();
            }
		}

        void MoveToDecay()
        {
			state = AHDSREnvelopeState.Decay;

            // Sustain must be less than 100% for decay to have any effect, so skip decay if sustain isn't < 1.
            if (decayTime > 0 && sustainAmount < 1f)
            {
                if (currentSegmentTime > decayTime)
                {
                    // The segment overrun is already past the full decay time, move on to sustain.
                    // This could happen with very fast decay times and slow update rates. 
                    currentSegmentTime -= decayTime;
                    GoToNextState();
                    return;
                }
                
                currentScaleAmount = peakAmount;
                currentSegmentScaleStart = peakAmount;
                currentSegmentScaleTarget = sustainScaleAmount;
                currentSegmentValueRange = Mathf.Abs(currentSegmentScaleTarget - currentSegmentScaleStart);
                currentSegmentTargetOffset = peakAmount - currentSegmentValueRange;
                totalSegmentTime = decayTime;
                currentSegmentProgress = currentSegmentTime / totalSegmentTime;
                envelopeValueWasChanged = true;
				elapsedSegmentTime = 0f;

            } 
            else
            {
                GoToNextState();
            }
        }

        void MoveToSustain()
        {    
			state = AHDSREnvelopeState.Sustain;
            
            if (sustainScaleAmount > 0)
            {
                currentSegmentTargetOffset = 0f;
                currentScaleAmount = sustainScaleAmount;
                currentSegmentTime = -1f;
                totalSegmentTime = -1f;
                envelopeValueWasChanged = true;
				elapsedSegmentTime = 0f;
            } else
            {
				GoToNextState();
            }
        }

        void MoveToRelease()
        {    
			state = AHDSREnvelopeState.Release;
            
            if (releaseTime > 0)
            {
                if (currentSegmentTime > releaseTime)
                {
                    // The segment overrun is already past the full release time, move on to off.
                    // This could happen with very fast release times and slow update rates.
                    currentSegmentTime -= releaseTime;
                    GoToNextState();
                    return;
                }

                currentSegmentTargetOffset = 0f;
                currentSegmentScaleStart = currentScaleAmount;
                currentSegmentScaleTarget = 0f;
                currentSegmentValueRange = Mathf.Abs(currentSegmentScaleTarget - currentSegmentScaleStart);
                totalSegmentTime = releaseTime;
                currentSegmentProgress = currentSegmentTime / totalSegmentTime;
				elapsedSegmentTime = 0f;
            }
            else
            {
                GoToNextState();
            }
        }

        void MoveToOff()
        {
            state = AHDSREnvelopeState.Off;
            currentSegmentTargetOffset = 0f;
            currentScaleAmount = 0f;
            currentSegmentTime = 0f;
            envelopeValueWasChanged = true;
			elapsedSegmentTime = 0f;
            if (OnEnvelopeFinished != null) 
            {
                OnEnvelopeFinished();
            }
        }

        /// <summary>
        /// Uses a different release time until the next <see cref="Start"/>. If the envelope is already releasing, the release restarts from its current value with the new time.
        /// </summary>
        /// <param name="overrideReleaseTime">The release time in seconds.</param>
        public void SetReleaseTimeOverride(float overrideReleaseTime)
        {
            releaseTime = overrideReleaseTime;

            //If we're already in a release phase, restart it with the new timing.
            if (state == AHDSREnvelopeState.Release)
            {
                MoveToRelease();
            }
        }

        /// <summary>The segment the envelope is in.</summary>
        /// <returns>The current state.</returns>
        public AHDSREnvelopeState GetState()
		{
			return state;
		} 
        
        bool EnvelopeStateIsTimed() 
        {
            return (state == AHDSREnvelopeState.Attack 
                || state == AHDSREnvelopeState.Decay 
                || state == AHDSREnvelopeState.Hold
                || state == AHDSREnvelopeState.Release);
        }

        /// <summary>The release time the envelope will use, including any override.</summary>
        /// <returns>The release time in seconds.</returns>
        public float GetCurrentReleaseTime() 
        {
            return releaseTime;
        }
        
        /// <summary>The current envelope value.</summary>
        /// <returns>The value, from 0 up to the peak.</returns>
        public float GetCurrentValue()
		{
			return currentScaleAmount;
		}

		/// <summary>Time left in the current segment, on the clock passed to <see cref="UpdateValue"/>.</summary>
		/// <returns>Seconds left in the attack, hold, decay or release segment; -1 while sustaining; 0 when off.</returns>
		public float RemainingSegmentTime()
        {

			switch (state)
            {
                case AHDSREnvelopeState.Attack:
                    return attackTime - elapsedSegmentTime;
                case AHDSREnvelopeState.Decay:
                    return decayTime - elapsedSegmentTime;
                case AHDSREnvelopeState.Hold:
                    return holdTime - elapsedSegmentTime;
                case AHDSREnvelopeState.Sustain:
                    return -1f;
                case AHDSREnvelopeState.Release:
                    return releaseTime - elapsedSegmentTime;
                case AHDSREnvelopeState.Off:
                    return 0f;
                default:
                    return -1f;
            }
        }
        
        /// <summary>Reads the current segment's custom curve at a point in the segment.</summary>
        /// <param name="progress">Position in the segment, 0 to 1.</param>
        /// <returns>The curve value, or -1 in a segment without a curve (hold, sustain, off).</returns>
        public float GetSegmentCurveValue(float progress)
        {
            switch (state)
            {
                case AHDSREnvelopeState.Attack:
                    return envelopeData.AttackCurve().Evaluate(progress);
                case AHDSREnvelopeState.Decay:
                    return envelopeData.DecayCurve().Evaluate(progress);
                case AHDSREnvelopeState.Release:
                    return envelopeData.ReleaseCurve().Evaluate(progress);
                default:
                    //return -1 to indicate a request from a segment that doesn't curve
                    return -1f;
            }
        }
    }   
}