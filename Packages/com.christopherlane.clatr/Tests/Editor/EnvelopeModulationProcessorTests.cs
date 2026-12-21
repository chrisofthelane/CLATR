// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using NUnit.Framework;
using UnityEngine;

namespace CLATR.Tests
{
	public class EnvelopeModulationProcessorTests
	{
		const float Tolerance = 1e-4f;

		class FakeEnvelopeData : IAHDSREnvelopeData
		{
			public AHDSREnvelopeData.EnvelopeStartMode startMode = AHDSREnvelopeData.EnvelopeStartMode.Retrigger;
			public float peak = 1f, attack = 1f, hold = 0.5f, decay = 1f, sustain = 0.5f, release = 1f;
			readonly AnimationCurve linear = AnimationCurve.Linear(0f, 0f, 1f, 1f);

			public AHDSREnvelopeData.EnvelopeStartMode StartMode() { return startMode; }
			public float Peak() { return peak; }
			public float Attack() { return attack; }
			public float Hold() { return hold; }
			public float Decay() { return decay; }
			public float Sustain() { return sustain; }
			public float Release() { return release; }
			public float MaxValue() { return peak; }
			public AnimationCurve AttackCurve() { return linear; }
			public AnimationCurve DecayCurve() { return linear; }
			public AnimationCurve ReleaseCurve() { return linear; }
			public void UpdateValues() { }
			public bool SettingsDirtied() { return false; }
			public void UndirtySettings() { }
			public void DirtySettings() { }
		}

		FakeEnvelopeData data;
		AHDSREnvelopeModulationProcessor processor;
		float value;

		[SetUp]
		public void SetUp()
		{
			data = new FakeEnvelopeData();
			processor = new AHDSREnvelopeModulationProcessor(data, EnvelopeInterpolationStyle.Linear);
			processor.Init();
			value = -1f;
		}

		bool Advance(float seconds)
		{
			return processor.UpdateValue(ref value, seconds);
		}

		[Test]
		public void Init_ReportsZeroOnceThenIdles()
		{
			Assert.IsTrue(Advance(0f));
			Assert.AreEqual(0f, value);
			Assert.IsFalse(Advance(0.1f));
			Assert.AreEqual(AHDSREnvelopeState.Off, processor.GetState());
		}

		[Test]
		public void FullCycle_WalksEverySegment()
		{
			int finishedCount = 0;
			processor.OnEnvelopeFinished += () => finishedCount++;

			processor.Start();
			Assert.AreEqual(AHDSREnvelopeState.Attack, processor.GetState());

			Assert.IsTrue(Advance(0.5f));
			Assert.AreEqual(0.5f, value, Tolerance, "Halfway through a 1 s linear attack");

			Advance(0.6f);
			Assert.AreEqual(AHDSREnvelopeState.Hold, processor.GetState());
			Assert.AreEqual(1f, value, Tolerance, "Hold sits at peak");

			//0.1 s overrun carried from the attack, plus 0.5 s: past the 0.5 s hold, 0.1 s into decay.
			Advance(0.5f);
			Assert.AreEqual(AHDSREnvelopeState.Decay, processor.GetState());
			Assert.AreEqual(0.95f, value, Tolerance);

			Advance(1.0f);
			Assert.AreEqual(AHDSREnvelopeState.Sustain, processor.GetState());
			Assert.AreEqual(0.5f, value, Tolerance);

			Assert.IsFalse(Advance(10f), "Sustain holds without reporting changes");
			Assert.AreEqual(AHDSREnvelopeState.Sustain, processor.GetState());

			processor.Stop();
			Assert.AreEqual(AHDSREnvelopeState.Release, processor.GetState());
			Advance(0.5f);
			Assert.AreEqual(0.25f, value, Tolerance, "Halfway through releasing from 0.5");

			Advance(0.6f);
			Assert.AreEqual(AHDSREnvelopeState.Off, processor.GetState());
			Assert.AreEqual(0f, value, Tolerance);
			Assert.AreEqual(1, finishedCount);
		}

		[Test]
		public void ZeroLengthSegments_AreSkipped()
		{
			data.attack = 0f;
			data.hold = 0f;
			data.decay = 0f;
			processor.Init();
			processor.Start();
			Assert.AreEqual(AHDSREnvelopeState.Sustain, processor.GetState());
			Advance(0f);
			Assert.AreEqual(0.5f, value, Tolerance);
		}

		[Test]
		public void ZeroSustain_GoesStraightToRelease()
		{
			data.attack = 0f;
			data.hold = 0f;
			data.decay = 0f;
			data.sustain = 0f;
			processor.Init();
			processor.Start();
			Assert.AreEqual(AHDSREnvelopeState.Release, processor.GetState());
		}

		[Test]
		public void RemainingSegmentTime_UsesTheCallersClock()
		{
			processor.Start();
			Advance(0.25f);
			Assert.AreEqual(0.75f, processor.RemainingSegmentTime(), Tolerance);
			Advance(0.25f);
			Assert.AreEqual(0.5f, processor.RemainingSegmentTime(), Tolerance);
		}

		[Test]
		public void RemainingSegmentTime_SustainAndOff()
		{
			Assert.AreEqual(0f, processor.RemainingSegmentTime(), "Off");
			data.attack = 0f;
			data.hold = 0f;
			data.decay = 0f;
			processor.Init();
			processor.Start();
			Assert.AreEqual(-1f, processor.RemainingSegmentTime(), "Sustain has no end");
		}

		[Test]
		public void LegatoStart_DuringSustain_KeepsSustaining()
		{
			data.startMode = AHDSREnvelopeData.EnvelopeStartMode.Legato;
			data.attack = 0f;
			data.hold = 0f;
			data.decay = 0f;
			processor.Init();
			processor.Start();
			Assert.AreEqual(AHDSREnvelopeState.Sustain, processor.GetState());
			data.attack = 1f;
			processor.Start();
			Assert.AreEqual(AHDSREnvelopeState.Sustain, processor.GetState());
		}

		[Test]
		public void CatchStart_DuringRelease_AttacksFromCurrentValue()
		{
			data.startMode = AHDSREnvelopeData.EnvelopeStartMode.Catch;
			processor.Start();
			Advance(0.5f);
			processor.Stop();
			Advance(0.5f);
			Assert.AreEqual(0.25f, value, Tolerance);

			processor.Start();
			Assert.AreEqual(AHDSREnvelopeState.Attack, processor.GetState());
			Advance(0f);
			Assert.AreEqual(0.25f, value, Tolerance, "Catch mode must not jump back to zero");
			Advance(0.5f);
			Assert.AreEqual(0.625f, value, Tolerance, "Halfway from 0.25 to the peak");
		}

		[Test]
		public void RetriggerStart_RestartsFromZero()
		{
			processor.Start();
			Advance(0.5f);
			processor.Start();
			Advance(0f);
			Assert.AreEqual(0f, value, Tolerance);
		}

		[Test]
		public void ReleaseOverride_RestartsAnActiveRelease()
		{
			processor.Start();
			Advance(0.5f);
			processor.Stop();
			Advance(0.5f);
			processor.SetReleaseTimeOverride(2f);
			Assert.AreEqual(2f, processor.GetCurrentReleaseTime());
			Assert.AreEqual(AHDSREnvelopeState.Release, processor.GetState());
			Advance(1f);
			Assert.AreEqual(AHDSREnvelopeState.Release, processor.GetState(), "Still releasing under the longer time");
		}

		[Test]
		public void Start_ClearsReleaseOverride()
		{
			processor.SetReleaseTimeOverride(3f);
			processor.Start();
			Assert.AreEqual(1f, processor.GetCurrentReleaseTime());
		}
	}
}
