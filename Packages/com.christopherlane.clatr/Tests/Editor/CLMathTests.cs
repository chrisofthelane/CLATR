// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CLATR.Tests
{
	public class CLMathTests
	{
		const float Tolerance = 1e-4f;

		[Test]
		public void ScaleValue_MapsLinearly()
		{
			Assert.AreEqual(0.5f, CLMath.ScaleValue(5f, 0f, 10f, 0f, 1f), Tolerance);
			Assert.AreEqual(80f, CLMath.ScaleValue(2f, 0f, 10f, 100f, 0f), Tolerance, "Reversed output range");
			Assert.AreEqual(-5f, CLMath.ScaleValue(0f, -1f, 1f, -10f, 0f), Tolerance, "Negative ranges");
		}

		[Test]
		public void ScaleValue_EmptyInputRange_ReturnsOutMax()
		{
			Assert.AreEqual(7f, CLMath.ScaleValue(3f, 2f, 2f, 1f, 7f));
		}

		[Test]
		public void ScaleValueWithPower_CurvesAndKeepsEndpoints()
		{
			Assert.AreEqual(0.25f, CLMath.ScaleValue(0.5f, 0f, 1f, 0f, 1f, 2f), Tolerance);
			Assert.AreEqual(0f, CLMath.ScaleValue(0f, 0f, 1f, 0f, 1f, 2f), Tolerance);
			Assert.AreEqual(1f, CLMath.ScaleValue(1f, 0f, 1f, 0f, 1f, 2f), Tolerance);
			Assert.AreEqual(10f, CLMath.ScaleValue(10f, 0f, 10f, 0f, 10f, 3f), Tolerance);
		}

		[Test]
		public void ApplyPowerCurveToRange_PositiveRange()
		{
			Assert.AreEqual(0.25f, CLMath.ApplyPowerCurveToRange(0.5f, 0f, 1f, 2f), Tolerance);
		}

		[TestCase(0.5f)]
		[TestCase(1.7f)]
		[TestCase(2.5f)]
		public void ApplyPowerCurveToRange_NegativeRangeWithFractionalPower_IsDefined(float power)
		{
			//Mathf.Pow returns NaN for a negative base with a fractional power; the curve must stay defined and in range.
			for (float x = -1f; x <= 0f; x += 0.125f)
			{
				float result = CLMath.ApplyPowerCurveToRange(x, -1f, 0f, power);
				Assert.IsFalse(float.IsNaN(result), "NaN at x = " + x);
				Assert.That(result, Is.InRange(-1f - Tolerance, 0f + Tolerance), "Out of range at x = " + x);
			}
			Assert.AreEqual(-1f, CLMath.ApplyPowerCurveToRange(-1f, -1f, 0f, power), Tolerance);
			Assert.AreEqual(0f, CLMath.ApplyPowerCurveToRange(0f, -1f, 0f, power), Tolerance);
		}

		[TestCase(2f)]
		[TestCase(3f)]
		[TestCase(4f)]
		public void ApplyPowerCurveToRange_NegativeRangeWholePower_MatchesMathfPow(float power)
		{
			//The result Mathf.Pow gave (where it is defined) for a range that is entirely negative.
			for (float x = -1f; x <= 0f; x += 0.125f)
			{
				float expected = CLMath.ScaleValue(Mathf.Pow(x, power), Mathf.Pow(-1f, power), Mathf.Pow(0f, power), -1f, 0f);
				Assert.AreEqual(expected, CLMath.ApplyPowerCurveToRange(x, -1f, 0f, power), Tolerance, "x = " + x);
			}
		}

		[Test]
		public void Decibels_ConvertBothWays()
		{
			Assert.AreEqual(1f, CLMath.DecibelToLinear(0f), Tolerance);
			Assert.AreEqual(0.5f, CLMath.DecibelToLinear(-6.0206f), Tolerance);
			Assert.AreEqual(0f, CLMath.LinearToDecibel(1f), Tolerance);
			Assert.AreEqual(-6.0206f, CLMath.LinearToDecibel(0.5f), 1e-3f);
			Assert.AreEqual(-144f, CLMath.LinearToDecibel(0f));
			Assert.AreEqual(0.3f, CLMath.DecibelToLinear(CLMath.LinearToDecibel(0.3f)), Tolerance);
		}

		[Test]
		public void IntervalToPitchScale()
		{
			Assert.AreEqual(2f, CLMath.ConvertIntervalToPitchScale(12), Tolerance);
			Assert.AreEqual(0.5f, CLMath.ConvertIntervalToPitchScale(-12), Tolerance);
			Assert.AreEqual(1f, CLMath.ConvertIntervalToPitchScale(0), Tolerance);
			Assert.AreEqual(1.498307f, CLMath.ConvertIntervalToPitchScale(7), Tolerance);
		}

		[Test]
		public void FFTIndexAndFrequency_RoundTrip()
		{
			Assert.AreEqual(234.375f, CLMath.FFTIndex2Freq(10, 48000f, 1024), Tolerance);
			Assert.AreEqual(10, CLMath.Freq2FFTIndex(234.375f, 48000f, 1024));
		}

		[Test]
		public void MusicalTiming()
		{
			//8 seconds at 120 BPM is 16 beats: 4 bars of 4/4.
			Assert.AreEqual(4, CLMath.MeasuresInSong(48000 * 8, 48000, TimeSignature.FOURFOUR, 120f));
			Assert.AreEqual(12000, CLMath.SamplesPerBeat(96000, TimeSignature.FOURFOUR, 2));
			Assert.AreEqual(16000, CLMath.SamplesPerBeat(96000, TimeSignature.THREEFOUR, 2));
		}

		[Test]
		public void RandomSign_IsPlusOrMinusOne()
		{
			for (int i = 0; i < 100; ++i)
			{
				int sign = CLMath.RandomSign();
				Assert.That(sign == 1 || sign == -1);
			}
		}

		[Test]
		public void WindowedAverage_AveragesTheLastWindow()
		{
			var average = new CLMathWindowedAverage(3);
			Assert.AreEqual(1f, average.FullUpdateWithNewValue(3f), Tolerance, "Empty slots count as zero");
			average.FullUpdateWithNewValue(6f);
			Assert.AreEqual(6f, average.FullUpdateWithNewValue(9f), Tolerance);
			Assert.AreEqual(9f, average.FullUpdateWithNewValue(12f), Tolerance, "Oldest value drops out");
		}

		[Test]
		public void WindowedAverage_WindowLargerThanMax_GrowsBuffer()
		{
			var average = new CLMathWindowedAverage(10, 5);
			float result = 0f;
			for (int i = 0; i < 10; ++i) result = average.FullUpdateWithNewValue(1f);
			Assert.AreEqual(1f, result, Tolerance);
		}

		[Test]
		public void WindowedAverage_SetWindowSize_ClampsAndResets()
		{
			var average = new CLMathWindowedAverage(2, 4);
			average.FullUpdateWithNewValue(8f);
			average.FullUpdateWithNewValue(8f);

			LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("window size 10 is outside"));
			average.SetWindowSize(10);

			//Clamped to 4 and cleared: one value of 8 averages to 2.
			Assert.AreEqual(2f, average.FullUpdateWithNewValue(8f), Tolerance);
		}

		[Test]
		public void ValueRange_IsInclusive()
		{
			var range = new ValueRange { rangeMin = 10, rangeMax = 20 };
			Assert.IsTrue(range.InRange(10));
			Assert.IsTrue(range.InRange(20));
			Assert.IsFalse(range.InRange(9));
			Assert.IsFalse(range.InRange(21));
		}
	}
}
