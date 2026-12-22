// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CLATR.Tests
{
	public class CycleTests
	{
		static List<int> Draw(ICycleable<int> cycle, int count)
		{
			var values = new List<int>();
			for (int i = 0; i < count; ++i) values.Add(cycle.GetNext());
			return values;
		}

		[Test]
		public void LinearCycle_WrapsAround()
		{
			var cycle = CycleModeFactory.CreateIntCycle(CycleMode.Cycle);
			cycle.Init(3);
			CollectionAssert.AreEqual(new[] { 0, 1, 2, 0, 1 }, Draw(cycle, 5));
		}

		[Test]
		public void LinearCycle_SetNextIndex()
		{
			var cycle = CycleModeFactory.CreateIntCycle(CycleMode.Cycle);
			cycle.Init(4);
			cycle.SetNextIndex(2);
			CollectionAssert.AreEqual(new[] { 2, 3, 0 }, Draw(cycle, 3));
			cycle.SetNextIndex(9);
			Assert.AreEqual(0, cycle.GetNext(), "Out-of-range index starts over");
		}

		[Test]
		public void UpAndDownCycle_BouncesWithoutRepeatingEnds()
		{
			var cycle = CycleModeFactory.CreateIntCycle(CycleMode.UpAndDown);
			cycle.Init(4);
			CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 2, 1, 0, 1, 2 }, Draw(cycle, 9));
		}

		[Test]
		public void UpAndDownCycle_SingleItem()
		{
			var cycle = CycleModeFactory.CreateIntCycle(CycleMode.UpAndDown);
			cycle.Init(1);
			CollectionAssert.AreEqual(new[] { 0, 0, 0 }, Draw(cycle, 3));
		}

		[Test]
		public void ShuffleCycle_EachRoundIsAPermutation_AndNeverRepeatsAcrossRounds()
		{
			var cycle = CycleModeFactory.CreateIntCycle(CycleMode.Shuffle);
			cycle.Init(5);
			int previous = -1;
			for (int round = 0; round < 50; ++round)
			{
				List<int> values = Draw(cycle, 5);
				CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, values, "Round " + round);
				Assert.AreNotEqual(previous, values[0], "Repeat across round boundary " + round);
				previous = values[4];
			}
		}

		[Test]
		public void RandomCycle_StaysInRange_AndHonoursOverride()
		{
			var cycle = CycleModeFactory.CreateIntCycle(CycleMode.Random);
			cycle.Init(3);
			foreach (int value in Draw(cycle, 200)) Assert.That(value, Is.InRange(0, 2));
			cycle.SetNextIndex(1);
			Assert.AreEqual(1, cycle.GetNext());
		}

		[TestCase(CycleMode.Cycle)]
		[TestCase(CycleMode.Shuffle)]
		[TestCase(CycleMode.Random)]
		[TestCase(CycleMode.UpAndDown)]
		public void EmptyCycle_ReturnsZero(CycleMode mode)
		{
			var cycle = CycleModeFactory.CreateIntCycle(mode);
			cycle.Init(0);
			CollectionAssert.AreEqual(new[] { 0, 0, 0 }, Draw(cycle, 3));
		}
	}

	public class ValueFilterTests
	{
		const float Tolerance = 1e-4f;

		[Test]
		public void Clamp_ClampsAndPasses()
		{
			var filter = new ValueFilter(0f, 1f) { filterStyle = ValueFilter.FilterStyle.Clamp };
			float value = 3f;
			Assert.IsTrue(filter.ProcessInput(ref value));
			Assert.AreEqual(1f, value);
		}

		[Test]
		public void Cull_RejectsOutOfRange()
		{
			var filter = new ValueFilter(0f, 1f) { filterStyle = ValueFilter.FilterStyle.Cull };
			float outside = 1.5f;
			float inside = 0.5f;
			Assert.IsFalse(filter.ProcessInput(ref outside));
			Assert.IsTrue(filter.ProcessInput(ref inside));
		}

		[Test]
		public void Closed_RejectsEverything()
		{
			var filter = new ValueFilter(0f, 1f) { filterStyle = ValueFilter.FilterStyle.Closed };
			float value = 0.5f;
			Assert.IsFalse(filter.ProcessInput(ref value));
		}

		[Test]
		public void FilterRepeatedValues_FirstZeroPasses()
		{
			var filter = new ValueFilter(0f, 1f) { filterStyle = ValueFilter.FilterStyle.Open, filterRepeatedValues = true };
			float first = 0f;
			float repeat = 0f;
			float changed = 0.5f;
			Assert.IsTrue(filter.ProcessInput(ref first), "The first value must not be treated as a repeat");
			Assert.IsFalse(filter.ProcessInput(ref repeat));
			Assert.IsTrue(filter.ProcessInput(ref changed));
		}

		[Test]
		public void GentleCurve_SquaresWithinRange()
		{
			var filter = new ValueFilter(0f, 1f) { filterStyle = ValueFilter.FilterStyle.Open, curve = ValueFilter.Curve.GentleExponential };
			float value = 0.5f;
			filter.ProcessInput(ref value);
			Assert.AreEqual(0.25f, value, Tolerance);
		}

		[Test]
		public void Scaled_LinearMapsInputToOutput()
		{
			var filter = new ScaledValueFilter(0f, 10f, 0f, 1f);
			float value = 5f;
			Assert.IsTrue(filter.ProcessInput(ref value));
			Assert.AreEqual(0.5f, value, Tolerance);
			Assert.AreEqual(0.5f, filter.GetLastOutputValue(), Tolerance);
		}

		[TestCase(ScaledValueFilter.Curve.Log2)]
		[TestCase(ScaledValueFilter.Curve.Log10)]
		[TestCase(ScaledValueFilter.Curve.GentleExponential2)]
		[TestCase(ScaledValueFilter.Curve.SteepExponential10)]
		public void Scaled_CurvesKeepEndpoints(ScaledValueFilter.Curve curve)
		{
			var filter = new ScaledValueFilter(0f, 10f, 20f, 40f) { curve = curve };
			float low = 0f;
			float high = 10f;
			filter.ProcessInput(ref low);
			filter.ProcessInput(ref high);
			Assert.AreEqual(20f, low, Tolerance);
			Assert.AreEqual(40f, high, Tolerance);
		}

		[Test]
		public void Scaled_LogCurveRisesFasterThanLinear()
		{
			var filter = new ScaledValueFilter(0f, 1f, 0f, 1f) { curve = ScaledValueFilter.Curve.Log10 };
			float value = 0.5f;
			filter.ProcessInput(ref value);
			Assert.Greater(value, 0.5f);
			Assert.Less(value, 1f);
		}
	}

	public class IntervalSetTests
	{
		[Test]
		public void Parse_IgnoresExtraWhitespace()
		{
			CollectionAssert.AreEqual(new[] { 0, 4, 7 }, IntervalSet.ParseIntervalsString("  0  4\t7 "));
		}

		[Test]
		public void Parse_NegativeIntervals()
		{
			CollectionAssert.AreEqual(new[] { -12, 0, 12 }, IntervalSet.ParseIntervalsString("-12 0 12"));
		}

		[Test]
		public void Parse_SkipsInvalidEntriesWithWarning()
		{
			LogAssert.Expect(LogType.Warning, new Regex("not a whole number: 'x'"));
			CollectionAssert.AreEqual(new[] { 0, 7 }, IntervalSet.ParseIntervalsString("0 x 7"));
		}

		[Test]
		public void Parse_EmptyStringGivesRoot()
		{
			LogAssert.Expect(LogType.Warning, "No interval string present");
			CollectionAssert.AreEqual(new[] { 0 }, IntervalSet.ParseIntervalsString("   "));
		}

		[Test]
		public void Parse_NothingValidGivesRoot()
		{
			LogAssert.Expect(LogType.Warning, new Regex("not a whole number: 'a'"));
			CollectionAssert.AreEqual(new[] { 0 }, IntervalSet.ParseIntervalsString("a"));
		}
	}

	public class VolumeControlVariableTests
	{
		VolumeControlVariable variable;

		[SetUp]
		public void SetUp()
		{
			variable = ScriptableObject.CreateInstance<VolumeControlVariable>();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(variable);
		}

		[Test]
		public void DefaultsToUnityGain()
		{
			Assert.AreEqual(0f, variable.Decibels);
			Assert.AreEqual(1f, variable.Value, 1e-5f);
		}

		[Test]
		public void DecibelsSetter_UpdatesLinearValue()
		{
			variable.Decibels = -6.0206f;
			Assert.AreEqual(0.5f, variable.Value, 1e-4f);
		}

		[Test]
		public void ValueSetter_TakesLinearGain()
		{
			variable.Value = 0.5f;
			Assert.AreEqual(-6.0206f, variable.Decibels, 1e-3f);
			Assert.AreEqual(0.5f, variable.Value, 1e-4f);
		}

		[Test]
		public void SilenceFloor_ClampsAndReadsAsZero()
		{
			variable.Value = 0f;
			Assert.AreEqual(VolumeControlVariable.SilenceDecibels, variable.Decibels);
			Assert.AreEqual(0f, variable.Value);

			variable.Decibels = -200f;
			Assert.AreEqual(VolumeControlVariable.SilenceDecibels, variable.Decibels);
			Assert.AreEqual(0f, variable.Value);

			variable.Decibels = VolumeControlVariable.SilenceDecibels + 1f;
			Assert.Greater(variable.Value, 0f);
		}

		[Test]
		public void RaisesValueChanged()
		{
			int calls = 0;
			variable.OnValueChanged += () => calls++;
			variable.Decibels = -3f;
			variable.Value = 0.25f;
			Assert.AreEqual(2, calls);
		}
	}
}
