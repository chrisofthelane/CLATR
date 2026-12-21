// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	public static class CLMath
	{

        /// <summary>
        /// Scales the a value between known input and output ranges.
        /// </summary>
        /// <returns>The scaled value. If inMin and inMax are equal, outputs the outMax value.</returns>
        /// <param name="inValue">The value to scale.</param>
        /// <param name="inMin">The minimum expected value of the input value.</param>
		/// <param name="inMax">The max expected value of the input value.</param>
		/// <param name="outMin">The maximum output value to scale to.</param>
		/// <param name="outMax">The minimum output value to scale to.</param>
		public static float ScaleValue(float inValue, float inMin, float inMax, float outMin, float outMax)
		{
			// Avoid divide by 0 by only processing values where the output min/max difference is not zero.
			var inputRange = inMax - inMin;
			if (inputRange > 0 || inputRange < 0)
			{
				return (((outMax - outMin) * (inValue - inMin)) / inputRange) + outMin;	
			}
			//Default to outputting the output max if the input min/max were the same
			return outMax;
		}

        /// <summary>
		/// Scales the a value between known input and output ranges, with a power value for an exponential curve.
        /// </summary>
        /// <returns>The scaled, curved value. If input or output ranges are 0, returns the output max</returns>
		/// <param name="inValue">The value to scale.</param>
        /// <param name="inMin">The minimum expected value of the input value.</param>
        /// <param name="inMax">The max expected value of the input value.</param>
        /// <param name="outMin">The maximum output value to scale to.</param>
        /// <param name="outMax">The minimum output value to scale to.</param>
        /// <param name="power">The power of an exponential curve to apply.</param>
		public static float ScaleValue(float inValue, float inMin, float inMax, float outMin, float outMax, float power)
		{
			float linearValue = ScaleValue(inValue, inMin, inMax, outMin, outMax);
			float curvedValue = SignedPow(linearValue, power);
			return ScaleValue(curvedValue, SignedPow(outMin, power), SignedPow(outMax, power), outMin, outMax);
		}

        /// <summary>
        /// Applies an exponential curve to a known range.
        /// </summary>
        /// <returns>The power curve to range.</returns>
		/// <param name="inValue">The value to apply an exponential curve to.</param>
        /// <param name="inMin">The minimum expected value of the input value.</param>
        /// <param name="inMax">The max expected vale of the input value.</param>
		/// <param name="power">The power of an exponential curve to apply.</param>
		public static float ApplyPowerCurveToRange(float inValue, float inMin, float inMax, float power)
		{
			float curvedValue = SignedPow(inValue, power);
			return ScaleValue(curvedValue, SignedPow(inMin, power), SignedPow(inMax, power), inMin, inMax);
		}

		/// <summary>
		/// Mathf.Pow with the sign of the base kept: sign(x) * |x|^power. Identical to Mathf.Pow for x >= 0.
		/// Mathf.Pow returns NaN for negative bases with fractional powers; this stays defined. For ranges that are
		/// entirely negative it gives the same curves Mathf.Pow gave with whole-number powers.
		/// </summary>
		static float SignedPow(float x, float power)
		{
			return x < 0f ? -Mathf.Pow(-x, power) : Mathf.Pow(x, power);
		}

        public static float NormalizedFloatToVolumeCurve(float inValue)
		{
			return CLMath.ApplyPowerCurveToRange(inValue, 0.0f, 1.0f, 1.7f);
		}

		public static float FFTIndex2Freq(int i, float sampleRate, int FFTBinSize)
        {
			return (float)i * (sampleRate / FFTBinSize / 2.0f);
        }

		public static int Freq2FFTIndex(float freq, float sampleRate, int FFTBinSize)
        {
			return (int)(freq / (sampleRate / FFTBinSize / 2.0f));
        }

		public static int SamplesPerBeat(int samples, TimeSignature timeSignature, int measures)
		{
			return samples / (timeSignature.Upper * measures);
		}

		public static int MeasuresInSong(int samples, int sampleRate, TimeSignature timeSignature, float bpm)
		{
			double songLengthInSeconds = samples / (double)sampleRate;
			double minutesInSong = songLengthInSeconds / (double)60;
			double beatsInSong = (minutesInSong * bpm);
			return (int)(beatsInSong / timeSignature.Upper);
		}

		public static int samplesPerBeat (int totalClipSamples, TimeSignature timeSignature, int measures)
		{
			int beats = timeSignature.Upper * measures;
			return totalClipSamples / beats;
		}

		public static float ConvertIntervalToPitchScale(int interval)
        {
            return Mathf.Pow(2.0f, (interval / 12.0f));
        }

		public static float LinearToDecibel(float linear)
        {
            float dB;

            if (linear > 0)
                dB = 20.0f * Mathf.Log10(linear);
            else
                dB = -144.0f;

            return dB;
        }

		public static float DecibelToLinear(float dB)
        {
			float linear = Mathf.Pow(10.0f, 0.05f * dB);
            return linear;
        }

		/// <summary>
		/// Provides -1 or 1 with equal randomness 
		/// </summary>
		/// <returns></returns>
		public static int RandomSign()
		{
			return Random.value < 0.5f ? -1 : 1;
		}
	}

	[System.Serializable]
	public class CLMathWindowedAverage
	{
		int windowSize = 3;
		int maxWindowSize = 100;
		float[] frames;
		int frameCursor;

		float currentInputValue;
		float currentSum;
		float currentAverage;
        
        /// <summary>
        /// Initializes a new instance of the <see cref="T:CLATR.CLMathWindowedAverage"/> class.
        /// </summary>
        /// <param name="requestedWindowSize">Requested window size. This is how many values will be averaged.</param>
		/// <param name="requestedMaxWindowSize">Requested max window size: for performance optimization, optionally set the max window size, if known.</param>
		public CLMathWindowedAverage(int requestedWindowSize, int requestedMaxWindowSize = 100)
		{
			//The buffer must be able to hold the requested window.
			maxWindowSize = Mathf.Max(1, requestedMaxWindowSize, requestedWindowSize);
			windowSize = Mathf.Clamp(requestedWindowSize, 1, maxWindowSize);
			Init();
		}

		void Init()
		{
			frames = new float[maxWindowSize];
			Reset();
		}

        /// <summary>
        /// Reset all stored values to zero.
        /// </summary>
		public void Reset()
		{
			currentSum = 0.0f;
			currentAverage = 0.0f;
			frameCursor = 0;
			for (int i = 0; i < frames.Length; ++i)
			{
				frames[i] = 0;
			}
		}

        /// <summary>
        /// Sets the size of the window. This is how many values will be averaged.
        /// </summary>
        /// <param name="newWindowSize">New window size. Clamped to 1..the max window size given to the constructor.</param>
		/// <remarks>Changing the size clears the stored values, so the running sum always matches the window.</remarks>
		public void SetWindowSize(int newWindowSize)
		{
			int clampedSize = Mathf.Clamp(newWindowSize, 1, maxWindowSize);
			if (clampedSize != newWindowSize)
			{
				Debug.LogWarning("CLMathWindowedAverage: window size " + newWindowSize + " is outside 1-" + maxWindowSize + "; using " + clampedSize + ".");
			}
			if (clampedSize == windowSize) return;

			//Values left outside a shrunken window would otherwise stay in the running sum forever.
			windowSize = clampedSize;
			Reset();
		}

        /// <summary>
		/// Sets the new input value, but does not yet include it in the averaging. Use Update() to incorporate the current input value into the average.
        /// </summary>
        /// <param name="value">The new input value.</param>
		public void SetNewInputValue(float value)
		{
			currentInputValue = value;
		}

        /// <summary>
		/// Incorporates the current input value into the average.
        /// </summary>
		public void Update()
		{
			currentSum -= frames[frameCursor];
			frames[frameCursor] = currentInputValue;
			currentSum += currentInputValue;
			IncrementCursor();
		}

        /// <summary>
		/// <para>Manually trigger an updated to the calculated average.</para>
		/// <para>To actually get the current average value, use GetAverage()</para>
        /// </summary>
		public void CalculateAverage()
		{
			currentAverage = currentSum / windowSize;
		}

        /// <summary>
		/// <para>Returns the current average value.</para>
		/// <para>Note: For performance reasons, does not recalculate the average first. Must first call CalculateAverage(), or use FullUpdateWithNewValue() to ensure recalculation.</para>
        /// </summary>
        /// <returns>The average.</returns>
		public float GetAverage()
		{
			return currentAverage;
		}

        /// <summary>
		/// Sets a new value, updates the averages, and returns the current average.
        /// </summary>
        /// <returns>The current average after updating with the new input value.</returns>
        /// <param name="newValue">New input value.</param>
		public float FullUpdateWithNewValue(float newValue)
		{
			SetNewInputValue(newValue);
			Update();
			CalculateAverage();
			return currentAverage;
		}
        
		void IncrementCursor()
		{
			frameCursor++;
			if (frameCursor >= windowSize)
			{
				frameCursor = 0;
			}
		}
	}   

	[System.Serializable]
    public class ValueRange
    {
		/// <summary>
        /// The minimum value in the range.
        /// </summary>
        public int rangeMin;

		/// <summary>
		/// The maximum value in the range (default = 100).
        /// </summary>
		public int rangeMax = 100;

        /// <summary>
		/// Checks if the test value is inside the min/max range (inclusive).
        /// </summary>
		/// <returns><c>true</c>, if test value is in range (inclusive), <c>false</c> otherwise.</returns>
        /// <param name="testValue">Test value.</param>
        public bool InRange(int testValue)
		{
			return testValue >= rangeMin && testValue <= rangeMax;
		}
    }


}
