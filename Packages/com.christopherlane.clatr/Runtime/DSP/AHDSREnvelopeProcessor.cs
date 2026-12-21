// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public class AHDSREnvelopeProcessor
    {
		public AHDSREnvelopeProcessor(IAHDSREnvelopeData envelopeDataToUse, EnvelopeInterpolationStyle interpolationStyleToUse)
		{
			envelopeData = envelopeDataToUse;
			interpolationStyle = interpolationStyleToUse;
            Init();
		}
              
		private IAHDSREnvelopeData envelopeData;      
        private EnvelopeInterpolationStyle interpolationStyle;


        int attackSamples;
		int holdSamples;
        int decaySamples;
        int releaseSamples;
        
		float peakAmount;
		float attackTime;
		float holdTime;
		float decayTime;
		float sustainAmount;
		float releaseTime;

	    double progressStepPerSample;
	    double segmentProgress;
	    
        double segmentScaleStepPerSample;
        double currentScaleAmount;
        float sustainScaleAmount;

        double currentScaleTarget;
	    double currentSegmentScaleStart;
	    double currentSegmentTargetOffset;
	    double segmentValueRange;
	    float currentCurveValue;
	    AnimationCurve currentSegmentCurve = null;

        //The active segment curve, baked to a table. AnimationCurve.Evaluate is a comparatively
        //expensive native call and is not documented as thread-safe, so we resolve it once per
        //segment on the main thread instead of per sample on the audio thread.
        const int curve_lut_resolution = 512;
        //Allocated on first use - unused by the non-curve styles.
        float[] currentCurveLut;
        bool curveLutIsValid;
	    
        double currentExponentialCoeff;
        bool movingInPositiveDirection;

        AHDSREnvelopeState state;

		float timestampOfSegmentStart;

        /// <summary>
        /// <para>Resets the envelope to a stopped, silent state and reads in the current settings.</para>
        /// <para>Only appropriate when starting fresh. To pick up changed settings on an envelope that
        /// is already running, use RefreshSettings() instead.</para>
        /// </summary>
        public void Init()
		{
			state = AHDSREnvelopeState.Off;
            UpdateEnvelopeSegments();
            currentScaleAmount = 0;
		}

        /// <summary>
        /// <para>Re-reads the envelope data's timings and levels without disturbing playback.</para>
        /// <para>Unlike Init(), this leaves the current state and output level alone. Resetting those
        /// mid-note would defeat the Catch and Legato start modes, which both depend on knowing where
        /// the envelope already is.</para>
        /// </summary>
        public void RefreshSettings()
        {
            UpdateEnvelopeSegments();
        }

		public void ProcessAudio(float[] data, int channels)
        {
            switch (state)
            {
                case AHDSREnvelopeState.Off:
                    ProcessFixedScaleBlock(data, channels, 0.0f);
                    break;
                case AHDSREnvelopeState.Attack:
                    ProcessMovingScaleBlock(data, channels);
                    break;
				case AHDSREnvelopeState.Hold:
					ProcessFixedScaleBlock(data, channels, peakAmount);
					break;
                case AHDSREnvelopeState.Decay:
                    ProcessMovingScaleBlock(data, channels);
                    break;
                case AHDSREnvelopeState.Sustain:
                    ProcessFixedScaleBlock(data, channels, sustainScaleAmount);
                    break;
                case AHDSREnvelopeState.Release:
                    ProcessMovingScaleBlock(data, channels);
                    break;
                default:
                    break;
            }
        }

		void UpdateEnvelopeSegments()
        {
            int sampleRate = AudioSettings.outputSampleRate;

			peakAmount = envelopeData.Peak();
			attackTime = envelopeData.Attack();
			holdTime = envelopeData.Hold();
			decayTime = envelopeData.Decay();
			sustainAmount = envelopeData.Sustain();
			releaseTime = envelopeData.Release();

			attackSamples = (int)(attackTime * sampleRate);
			holdSamples = (int)(holdTime * sampleRate);
			decaySamples = (int)(decayTime * sampleRate);
			releaseSamples = (int)(releaseTime * sampleRate);

			sustainScaleAmount = peakAmount * sustainAmount;
        }

        /// <summary>
        /// <para>Overrides the release time until the next RefreshSettings() (which happens on every envelope start).</para>
        /// <para>If the envelope is already releasing, the release restarts from its current level with the new timing.
        /// The caller is responsible for restarting any state timer to match.</para>
        /// </summary>
        public void SetReleaseTimeOverride(float overrideReleaseTime)
        {
            releaseTime = overrideReleaseTime;
            releaseSamples = (int)(releaseTime * AudioSettings.outputSampleRate);


            //If we're already in a release phase, restart it with the new timing.
            if (state == AHDSREnvelopeState.Release)
            {
                MoveToRelease();
            }
        }

		void ProcessMovingScaleBlock(float[] data, int channels)
        {
            switch (interpolationStyle)
            {
	            case EnvelopeInterpolationStyle.CustomCurves:
		            ProcessCurvedMovingScaleBlock(data, channels);
		            break;
				case EnvelopeInterpolationStyle.Linear:
                    ProcessLinearMovingScaleBlock(data, channels);
                    break;
				case EnvelopeInterpolationStyle.FastExponential:
                    ProcessFastExponentialMovingScaleBlock(data, channels);
                    break;
            }
        }

		void ProcessCurvedMovingScaleBlock(float[] data, int channels)
		{
			for (int sampleToProcess = 0; sampleToProcess < data.Length; sampleToProcess += channels)
			{
				//Only update the scaling if we still have an assigned curve.
				//It's possible in edge cases that the state has changed and we aren't in the current curve *while* this loop is active.
				//For that case, we don't want to update the currentScaleAmount, as it may have been set during the state change.
				if (currentSegmentCurve != null)
				{
					currentScaleAmount = (GetSegmentCurveValue((float)segmentProgress) * segmentValueRange) + currentSegmentTargetOffset;	
				}
				
				for (int channelOffset = 0; channelOffset < channels; ++channelOffset)
				{
					data[sampleToProcess + channelOffset] *= (float)currentScaleAmount;
				}

				segmentProgress += progressStepPerSample;
			}
		}
		
        void ProcessLinearMovingScaleBlock(float[] data, int channels)
        {
            bool shouldCheckForLimitReached = LinearTargetWillBeReachedThisBlock(data.Length);

            for (int sampleToProcess = 0; sampleToProcess < data.Length; sampleToProcess += channels)
            {
                currentScaleAmount += segmentScaleStepPerSample;

                //Ensure we don't overshoot our target scaling.
                if (shouldCheckForLimitReached)
                {
                    ClampScaleAmountToTarget();
                }

                for (int channelOffset = 0; channelOffset < channels; ++channelOffset)
                {
                    data[sampleToProcess + channelOffset] *= (float)currentScaleAmount;
                }
            }
        }

        void ProcessFastExponentialMovingScaleBlock(float[] data, int channels)
        {
            double scaleChange;
            for (int sampleToProcess = 0; sampleToProcess < data.Length; sampleToProcess += channels)
            {
                scaleChange = currentExponentialCoeff * currentScaleAmount;
                currentScaleAmount = currentScaleAmount + scaleChange;

                //Ensure we don't overshoot our target scaling.
                ClampScaleAmountToTarget();

                for (int channelOffset = 0; channelOffset < channels; ++channelOffset)
                {
                    data[sampleToProcess + channelOffset] *= (float)currentScaleAmount;
                }
            }
        }

        void ProcessFixedScaleBlock(float[] data, int channels, float scalingValue)
        {
            //Off is the common idle case - clearing beats a per-sample multiply.
            if (scalingValue == 0.0f)
            {
                System.Array.Clear(data, 0, data.Length);
                return;
            }

            for (int i = 0; i < data.Length; i += channels)
            {
                for (int j = 0; j < channels; ++j)
                {
                    data[i + j] *= scalingValue;
                }
            }
        }

        //Used to limit range checking only when likely. This is cheap to do in the linear case.
        bool LinearTargetWillBeReachedThisBlock(int numberOfSamplesInBlock)
        {
            if (movingInPositiveDirection)
            {
                return (currentScaleAmount + (segmentScaleStepPerSample * numberOfSamplesInBlock) > currentScaleTarget);
            }
            else
            {
                return (currentScaleAmount + (segmentScaleStepPerSample * numberOfSamplesInBlock) < currentScaleTarget);
            }
        }

        void ClampScaleAmountToTarget()
        {
            if (movingInPositiveDirection)
            {
                currentScaleAmount = System.Math.Min(currentScaleAmount, currentScaleTarget);
            }
            else
            {
                currentScaleAmount = System.Math.Max(currentScaleAmount, currentScaleTarget);
            }
        }

        /// <summary>
        /// Moves to attack.
        /// </summary>
        /// <returns>The time in seconds of the attack segment of the envelope.</returns>
        public float MoveToAttack()
        {    
			state = AHDSREnvelopeState.Attack;

            if (attackSamples == 0)
            {
				return 0;
            }
            else
            {
	            currentSegmentScaleStart = currentScaleAmount;
	            currentScaleTarget = peakAmount;
	            currentSegmentTargetOffset = currentSegmentScaleStart;
	            
	            switch (interpolationStyle)
                {
	                case EnvelopeInterpolationStyle.CustomCurves:
		                SetSegmentCurve(envelopeData.AttackCurve());
		                segmentValueRange = currentScaleTarget - currentSegmentScaleStart;
		                segmentProgress = 0;
		                progressStepPerSample = 1.0 / attackSamples;
		                break;
					case EnvelopeInterpolationStyle.Linear:
						segmentValueRange = currentScaleTarget - currentSegmentScaleStart;
						segmentScaleStepPerSample = segmentValueRange / (double)attackSamples;
                        movingInPositiveDirection = segmentScaleStepPerSample > 0;
                        break;
					case EnvelopeInterpolationStyle.FastExponential:
                        //We can't end up at exactly 0 when using logs, so pick nearly 0 instead.
                        double attackEndValue = System.Math.Max(peakAmount, 0.001);
                        currentScaleAmount = currentScaleAmount > 0 ? currentScaleAmount : 0.001;
                        currentExponentialCoeff = (System.Math.Log(attackEndValue) - System.Math.Log(currentScaleAmount)) / attackSamples;
                        movingInPositiveDirection = currentExponentialCoeff > 0;
                        break;
                }
	            
	            timestampOfSegmentStart = Time.unscaledTime;

				return attackTime;            
            }
        }

        public float MoveToHold()
		{
			state = AHDSREnvelopeState.Hold;
			SetSegmentCurve(null);
			
			if (holdSamples == 0)
            {
                return 0;
            }
            else
            {
				currentScaleTarget = peakAmount;
				timestampOfSegmentStart = Time.unscaledTime;

				return holdTime;
            }
		}

        public float MoveToDecay()
        {
			state = AHDSREnvelopeState.Decay;

            if (decaySamples == 0 || Mathf.Approximately(peakAmount, sustainScaleAmount))
            {
				return 0;
            }
            else
            {
                currentScaleAmount = peakAmount;
                currentSegmentScaleStart = currentScaleAmount;
                currentScaleTarget = sustainScaleAmount;
                segmentValueRange = (currentSegmentScaleStart - currentScaleTarget);
                currentSegmentTargetOffset = currentScaleTarget;
                SetSegmentCurve(envelopeData.DecayCurve());
                
                switch (interpolationStyle)
                {
	                case EnvelopeInterpolationStyle.CustomCurves:
		                segmentProgress = 0;
		                progressStepPerSample = 1.0 / decaySamples;
		                break;
					case EnvelopeInterpolationStyle.Linear:
						segmentScaleStepPerSample = -segmentValueRange / decaySamples;
                        movingInPositiveDirection = segmentScaleStepPerSample > 0;
                        break;
					case EnvelopeInterpolationStyle.FastExponential:
                        //We can't end up at exactly 0 when using logs, so pick nearly 0 instead.
                        double decayEndValue = sustainScaleAmount > 0 ? sustainScaleAmount : 0.001f;
                        currentScaleAmount = currentScaleAmount > 0 ? currentScaleAmount : 0.001;
                        currentExponentialCoeff = (System.Math.Log(decayEndValue) - System.Math.Log(currentScaleAmount)) / decaySamples;
                        movingInPositiveDirection = currentExponentialCoeff > 0;
                        break;
                }
                
				timestampOfSegmentStart = Time.unscaledTime;

				return decayTime;
            }
        }

        public bool MoveToSustain()
        {    
			state = AHDSREnvelopeState.Sustain;

            currentScaleAmount = sustainScaleAmount;
            currentScaleTarget = sustainScaleAmount;
			timestampOfSegmentStart = Time.unscaledTime;
			SetSegmentCurve(null);

            if (sustainScaleAmount > 0.0f)
            {
				return true;
            }
            else
            {
				return false;
            }
        }

        public float MoveToRelease()
        {    
			state = AHDSREnvelopeState.Release;

			if (releaseSamples == 0)
            {
				return 0;
            }
            else
            {        
	            currentSegmentScaleStart = currentScaleAmount;
	            currentScaleTarget = 0;
	            segmentValueRange = currentScaleAmount;
	            currentSegmentTargetOffset = currentScaleTarget;
	            SetSegmentCurve(envelopeData.ReleaseCurve());
	            
                switch (interpolationStyle)
                {
	                case EnvelopeInterpolationStyle.CustomCurves:
		                segmentProgress = 0;
		                progressStepPerSample = 1.0 / releaseSamples;
		                break;
					case EnvelopeInterpolationStyle.Linear:
                        segmentScaleStepPerSample = -currentScaleAmount / releaseSamples;
                        movingInPositiveDirection = segmentScaleStepPerSample > 0;
                        break;
					case EnvelopeInterpolationStyle.FastExponential:
                        //We can't end up at exactly 0 when using logs, so pick nearly 0 instead.
                        double releaseEndValue = 0.001;
                        currentScaleAmount = currentScaleAmount > 0 ? currentScaleAmount : 0.001;
                        currentExponentialCoeff = (System.Math.Log(releaseEndValue) - System.Math.Log(currentScaleAmount)) / releaseSamples;
                        movingInPositiveDirection = currentExponentialCoeff > 0;
                        break;
                }
                
				timestampOfSegmentStart = Time.unscaledTime;

				return releaseTime;
            }
        }

        public void MoveToOff()
        {         
            state = AHDSREnvelopeState.Off;
            SetSegmentCurve(null);
			ResetCurrentValues();
        }

        public void ResetCurrentValues()
		{
			currentScaleAmount = 0.0f;
            currentScaleTarget = 0;
            segmentProgress = 0;
            currentCurveValue = 0;
            SetSegmentCurve(null);
            timestampOfSegmentStart = Time.unscaledTime;
		}

		public AHDSREnvelopeState GetState()
		{
			return state;
		}

        /// <summary>
        /// <para>The release time this processor will actually use, including any active override.</para>
        /// <para>This can differ from the envelope data's release value, so anything that needs to know
        /// how long a release will really take must read it from here rather than from the data.</para>
        /// </summary>
        /// <returns>The release time in seconds.</returns>
		public float GetCurrentReleaseTime()
		{
			return releaseTime;
		}

        /// <summary>
        /// Attack + hold + decay time, as this processor resolved them at the last refresh.
        /// </summary>
        public float GetAttackHoldDecayTime()
        {
            return attackTime + holdTime + decayTime;
        }

        /// <summary>
        /// The sustain level this processor resolved at the last refresh (0-1, before peak scaling).
        /// </summary>
        public float GetSustainAmount()
        {
            return sustainAmount;
        }

		public float RemainingSegmentTime()
        {
            float elapsedSegmentTime = Time.unscaledTime - timestampOfSegmentStart;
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
		
		public float GetSegmentCurveValue(float progress)
		{
			//We only update the curve value if we have an active one, otherwise we use the last retrieved value.
			if (curveLutIsValid)
			{
				float tablePosition = Mathf.Clamp01(progress) * (curve_lut_resolution - 1);
				int index = (int)tablePosition;

				if (index >= curve_lut_resolution - 1)
				{
					currentCurveValue = currentCurveLut[curve_lut_resolution - 1];
				}
				else
				{
					currentCurveValue = Mathf.Lerp(currentCurveLut[index], currentCurveLut[index + 1], tablePosition - index);
				}
			}

			return currentCurveValue;
		}

        void SetSegmentCurve(AnimationCurve curve)
        {
            currentSegmentCurve = curve;

            //Only the CustomCurves style ever reads the table. The decay and release segments assign
            //their curve outside the interpolation switch, so without this guard the other styles
            //would pay for a full bake they never use.
            if (curve == null || interpolationStyle != EnvelopeInterpolationStyle.CustomCurves)
            {
                curveLutIsValid = false;
                return;
            }

            if (currentCurveLut == null)
            {
                currentCurveLut = new float[curve_lut_resolution];
            }

            for (int i = 0; i < curve_lut_resolution; ++i)
            {
                currentCurveLut[i] = Mathf.Clamp01(curve.Evaluate((float)i / (curve_lut_resolution - 1)));
            }

            curveLutIsValid = true;
        }
    }   
}