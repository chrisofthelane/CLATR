// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace CLATR.Tests
{
	public class ControlEnvelopeTests
	{
		static ControlEnvelope CreateEnvelope(float release)
		{
			//Zero attack and decay go straight to sustain, so the envelope needs no time to reach it.
			return new ControlEnvelope
			{
				peak = 1f,
				attack = 0f,
				decay = 0f,
				sustain = 0.5f,
				release = release,
				releaseEndValue = 0.2f
			};
		}

		[Test]
		public void StartsAtZero()
		{
			ControlEnvelope envelope = CreateEnvelope(release: 0f);
			Assert.AreEqual(ControlEnvelope.EnvelopeState.Off, envelope.GetState());
			Assert.AreEqual(0f, envelope.GetValue());
		}

		[Test]
		public void ZeroRelease_HoldsReleaseEndValue()
		{
			ControlEnvelope envelope = CreateEnvelope(release: 0f);
			envelope.StartEnvelope();
			Assert.AreEqual(ControlEnvelope.EnvelopeState.Sustain, envelope.GetState());
			Assert.AreEqual(0.5f, envelope.GetValue());

			envelope.StopEnvelope();
			Assert.AreEqual(ControlEnvelope.EnvelopeState.Off, envelope.GetState());
			Assert.AreEqual(0.2f, envelope.GetValue(), "Off after a release holds the release end value, not 0");
			envelope.UpdateEnvelope();
			Assert.AreEqual(0.2f, envelope.currentValue);
		}

		[Test]
		public void TimedRelease_EndsAtReleaseEndValue()
		{
			ControlEnvelope envelope = CreateEnvelope(release: 0.01f);
			envelope.StartEnvelope();
			envelope.StopEnvelope();
			Assert.AreEqual(ControlEnvelope.EnvelopeState.Release, envelope.GetState());

			//The envelope runs on real time.
			System.Threading.Thread.Sleep(50);
			envelope.UpdateEnvelope();
			Assert.AreEqual(ControlEnvelope.EnvelopeState.Off, envelope.GetState());
			Assert.AreEqual(0.2f, envelope.GetValue());
		}

		[Test]
		public void Init_ResetsToZero()
		{
			ControlEnvelope envelope = CreateEnvelope(release: 0f);
			envelope.StartEnvelope();
			envelope.StopEnvelope();
			envelope.Init();
			Assert.AreEqual(ControlEnvelope.EnvelopeState.Off, envelope.GetState());
			Assert.AreEqual(0f, envelope.GetValue());
		}
	}

	public class RangedIntVariableTests
	{
		RangedIntVariable variable;

		[SetUp]
		public void SetUp()
		{
			variable = ScriptableObject.CreateInstance<RangedIntVariable>();
			variable.Min = 0;
			variable.Max = 10;
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(variable);
		}

		[Test]
		public void ClampsValues()
		{
			variable.Value = 15;
			Assert.AreEqual(10, variable.Value);
			variable.Value = -3;
			Assert.AreEqual(0, variable.Value);
		}
	}

	public class SamplerZoneTests
	{
		readonly List<Object> created = new List<Object>();

		[TearDown]
		public void TearDown()
		{
			foreach (Object obj in created)
			{
				if (obj != null) Object.DestroyImmediate(obj);
			}
			created.Clear();
		}

		SamplerZone CreateZone(SamplerZone.PlaybackMode playMode)
		{
			SamplerZone zone = ScriptableObject.CreateInstance<SamplerZone>();
			zone.playMode = playMode;
			zone.samples = new List<AudioClip>();
			created.Add(zone);
			return zone;
		}

		[TestCase(SamplerZone.PlaybackMode.NonLooping, false, false, false)]
		[TestCase(SamplerZone.PlaybackMode.Looping, true, false, false)]
		[TestCase(SamplerZone.PlaybackMode.OneShotOnStart, false, true, false)]
		[TestCase(SamplerZone.PlaybackMode.OneShotOnStop, false, false, true)]
		public void PlayModeHelpers(SamplerZone.PlaybackMode playMode, bool looping, bool oneShotOnStart, bool playsOnStop)
		{
			SamplerZone zone = CreateZone(playMode);
			Assert.AreEqual(looping, zone.IsLooping());
			Assert.AreEqual(oneShotOnStart, zone.IsOneShotOnStart());
			Assert.AreEqual(playsOnStop, zone.PlaysOnStop());

			var assignment = new SamplerZoneAssignment { zone = zone };
			var simpleLoader = new SimpleZoneSampleLoader(assignment);
			Assert.AreEqual(oneShotOnStart, simpleLoader.ZoneIsOneShotOnStart());
			Assert.AreEqual(playsOnStop, simpleLoader.ZonePlaysOnStop());
			Assert.AreEqual(!playsOnStop, simpleLoader.ZonePlaysOnPlay());
		}
	}
}
