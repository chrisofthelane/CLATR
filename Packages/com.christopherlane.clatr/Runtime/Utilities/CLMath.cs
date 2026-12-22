// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
	/// Math helpers for audio: range scaling, volume curves, decibels, pitch intervals and timing.
	/// </summary>
	public static class CLMath
	{

		/// <summary>
		/// Maps a value linearly from an input range to an output range. Values outside the input range are not clamped.
		/// </summary>
		/// <param name="inValue">The value to scale.</param>
		/// <param name="inMin">The input value that maps to outMin.</param>
		/// <param name="inMax">The input value that maps to outMax.</param>
		/// <param name="outMin">The output value for inMin.</param>
		/// <param name="outMax">The output value for inMax.</param>
		/// <returns>The scaled value. If inMin equals inMax, returns outMax.</returns>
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
		/// Maps a value from an input range to an output range along a power curve. When the output range is 0 to 1 (either way round), the result is the linear result raised to power.
		/// </summary>
		/// <param name="inValue">The value to scale.</param>
		/// <param name="inMin">The input value that maps to outMin.</param>
		/// <param name="inMax">The input value that maps to outMax.</param>
		/// <param name="outMin">The output value for inMin.</param>
		/// <param name="outMax">The output value for inMax.</param>
		/// <param name="power">The curve exponent. 1 is linear.</param>
		/// <returns>The scaled, curved value. If either range is empty, returns outMax.</returns>
		public static float ScaleValue(float inValue, float inMin, float inMax, float outMin, float outMax, float power)
		{
			float linearValue = ScaleValue(inValue, inMin, inMax, outMin, outMax);
			float curvedValue = SignedPow(linearValue, power);
			return ScaleValue(curvedValue, SignedPow(outMin, power), SignedPow(outMax, power), outMin, outMax);
		}

		/// <summary>
		/// Curves a value within a range, returning a value in the same range. For the range 0 to 1 this is value ^ power.
		/// </summary>
		/// <param name="inValue">The value to curve.</param>
		/// <param name="inMin">The bottom of the range.</param>
		/// <param name="inMax">The top of the range.</param>
		/// <param name="power">The curve exponent. 1 leaves the value unchanged.</param>
		/// <returns>The curved value.</returns>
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

        /// <summary>
        /// Turns a 0 to 1 slider value into a volume that sounds more even across the slider, using a power curve of 1.7.
        /// </summary>
        /// <param name="inValue">Slider value, 0 to 1.</param>
        /// <returns>Linear volume, 0 to 1.</returns>
        public static float NormalizedFloatToVolumeCurve(float inValue)
		{
			return CLMath.ApplyPowerCurveToRange(inValue, 0.0f, 1.0f, 1.7f);
		}

		/// <summary>The frequency at the start of an FFT spectrum bin.</summary>
		/// <param name="i">The bin index.</param>
		/// <param name="sampleRate">Output sample rate in Hz.</param>
		/// <param name="FFTBinSize">The number of bins, the length of the array passed to AudioSource.GetSpectrumData.</param>
		/// <returns>The frequency in Hz.</returns>
		public static float FFTIndex2Freq(int i, float sampleRate, int FFTBinSize)
        {
			return (float)i * (sampleRate / FFTBinSize / 2.0f);
        }

		/// <summary>The FFT spectrum bin that contains a frequency.</summary>
		/// <param name="freq">The frequency in Hz.</param>
		/// <param name="sampleRate">Output sample rate in Hz.</param>
		/// <param name="FFTBinSize">The number of bins, the length of the array passed to AudioSource.GetSpectrumData.</param>
		/// <returns>The bin index.</returns>
		public static int Freq2FFTIndex(float freq, float sampleRate, int FFTBinSize)
        {
			return (int)(freq / (sampleRate / FFTBinSize / 2.0f));
        }

		/// <summary>Samples per beat in a clip that holds a whole number of measures.</summary>
		/// <param name="samples">Total samples in the clip.</param>
		/// <param name="timeSignature">The time signature. Its upper number is the beats per measure.</param>
		/// <param name="measures">Measures in the clip.</param>
		/// <returns>Samples per beat, rounded down.</returns>
		public static int SamplesPerBeat(int samples, TimeSignature timeSignature, int measures)
		{
			return samples / (timeSignature.Upper * measures);
		}

		/// <summary>The number of whole measures in a clip at a tempo.</summary>
		/// <param name="samples">Total samples in the clip.</param>
		/// <param name="sampleRate">The clip's sample rate in Hz.</param>
		/// <param name="timeSignature">The time signature. Its upper number is the beats per measure.</param>
		/// <param name="bpm">Tempo in beats per minute.</param>
		/// <returns>Whole measures, rounded down.</returns>
		public static int MeasuresInSong(int samples, int sampleRate, TimeSignature timeSignature, float bpm)
		{
			double songLengthInSeconds = samples / (double)sampleRate;
			double minutesInSong = songLengthInSeconds / (double)60;
			double beatsInSong = (minutesInSong * bpm);
			return (int)(beatsInSong / timeSignature.Upper);
		}

		/// <summary>Same as <see cref="SamplesPerBeat"/>.</summary>
		/// <param name="totalClipSamples">Total samples in the clip.</param>
		/// <param name="timeSignature">The time signature. Its upper number is the beats per measure.</param>
		/// <param name="measures">Measures in the clip.</param>
		/// <returns>Samples per beat, rounded down.</returns>
		public static int samplesPerBeat (int totalClipSamples, TimeSignature timeSignature, int measures)
		{
			int beats = timeSignature.Upper * measures;
			return totalClipSamples / beats;
		}

		/// <summary>Converts a musical interval to a pitch multiplier, in equal temperament.</summary>
		/// <param name="interval">Semitones up (positive) or down (negative). 12 is an octave.</param>
		/// <returns>The pitch multiplier, for example 2 for +12.</returns>
		public static float ConvertIntervalToPitchScale(int interval)
        {
            return Mathf.Pow(2.0f, (interval / 12.0f));
        }

		/// <summary>Converts a linear gain to decibels.</summary>
		/// <param name="linear">Linear gain. 1 is 0 dB.</param>
		/// <returns>Gain in dB. 0 or less returns -144 dB.</returns>
		public static float LinearToDecibel(float linear)
        {
            float dB;

            if (linear > 0)
                dB = 20.0f * Mathf.Log10(linear);
            else
                dB = -144.0f;

            return dB;
        }

		/// <summary>Converts decibels to a linear gain.</summary>
		/// <param name="dB">Gain in dB.</param>
		/// <returns>Linear gain. 0 dB returns 1.</returns>
		public static float DecibelToLinear(float dB)
        {
			float linear = Mathf.Pow(10.0f, 0.05f * dB);
            return linear;
        }

		/// <summary>Returns -1 or 1 with equal chance.</summary>
		/// <returns>-1 or 1.</returns>
		public static int RandomSign()
		{
			return Random.value < 0.5f ? -1 : 1;
		}
	}

	/// <summary>
	/// A moving average of the last few values, kept in a ring buffer. Values start at 0, so the average ramps up while the window fills.
	/// </summary>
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

    /// <summary>An inclusive range of whole numbers, such as an intensity range.</summary>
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
