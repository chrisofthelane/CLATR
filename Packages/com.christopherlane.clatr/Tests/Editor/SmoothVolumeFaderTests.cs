// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace CLATR.Tests
{
	/// <summary>
	/// Drives the fader's main-thread request and audio-thread processing directly, without an audio device.
	/// The members are private Unity callbacks, so they are reached through reflection.
	/// </summary>
	public class SmoothVolumeFaderTests
	{
		const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

		GameObject gameObject;
		SmoothVolumeFader fader;

		[SetUp]
		public void SetUp()
		{
			gameObject = new GameObject("SmoothVolumeFaderTest");
			gameObject.AddComponent<AudioSource>();
			fader = gameObject.AddComponent<SmoothVolumeFader>();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(gameObject);
		}

		void Call(string method, params object[] args)
		{
			MethodInfo info = typeof(SmoothVolumeFader).GetMethod(method, Private);
			Assert.IsNotNull(info, "SmoothVolumeFader." + method + " not found");
			info.Invoke(fader, args);
		}

		void Initialize(float startingValue, float smoothingTime)
		{
			fader.startingValue = startingValue;
			fader.smoothingTime = smoothingTime;
			Call("Awake");
		}

		void RequestTarget(float target)
		{
			Call("SetupNewTargetMove", target);
		}

		float[] Process(int frames, int channels = 1)
		{
			var data = new float[frames * channels];
			for (int i = 0; i < data.Length; ++i) data[i] = 1f;
			Call("OnAudioFilterRead", data, channels);
			return data;
		}

		[Test]
		public void NoRequest_AppliesStartingValue()
		{
			Initialize(0.8f, 0.01f);
			foreach (float sample in Process(64, 2)) Assert.AreEqual(0.8f, sample, 1e-6f);
		}

		[Test]
		public void ZeroSmoothingTime_JumpsToTarget()
		{
			Initialize(1f, 0f);
			RequestTarget(0.25f);
			foreach (float sample in Process(32, 2)) Assert.AreEqual(0.25f, sample, 1e-6f);
		}

		[Test]
		public void NegativeZeroTarget_IsNotMistakenForNoRequest()
		{
			//-0 packs to the same bits as the "no request" sentinel unless it is normalized to +0.
			Initialize(1f, 0f);
			RequestTarget(-0f);
			foreach (float sample in Process(16)) Assert.AreEqual(0f, sample);
		}

		[Test]
		public void Fade_RampsMonotonicallyAndLandsOnTarget()
		{
			const float smoothingTime = 0.01f;
			int fadeSamples = (int)(AudioSettings.outputSampleRate * smoothingTime);
			Assume.That(fadeSamples, Is.GreaterThanOrEqualTo(4), "Needs an output sample rate to time the fade");

			Initialize(1f, smoothingTime);
			RequestTarget(0f);
			float[] output = Process(fadeSamples + 16);

			Assert.AreEqual(1f, output[0], 1e-6f, "The first sample is processed before the first step");
			for (int i = 1; i < output.Length; ++i)
			{
				Assert.LessOrEqual(output[i], output[i - 1], "Not monotonic at sample " + i);
				Assert.GreaterOrEqual(output[i], 0f, "Overshot the target at sample " + i);
			}
			Assert.AreEqual(0f, output[output.Length - 1], 1e-6f);
		}

		[Test]
		public void LatestRequestWins()
		{
			Initialize(1f, 0f);
			RequestTarget(0.2f);
			RequestTarget(0.6f);
			foreach (float sample in Process(8)) Assert.AreEqual(0.6f, sample, 1e-6f);
		}

		[Test]
		public void Fade_ContinuesAcrossBuffers()
		{
			const float smoothingTime = 0.01f;
			int fadeSamples = (int)(AudioSettings.outputSampleRate * smoothingTime);
			Assume.That(fadeSamples, Is.GreaterThanOrEqualTo(4), "Needs an output sample rate to time the fade");

			Initialize(0f, smoothingTime);
			RequestTarget(1f);
			float[] first = Process(fadeSamples / 2);
			float[] second = Process(fadeSamples);
			Assert.Greater(second[0], first[first.Length - 1]);
			Assert.AreEqual(1f, second[second.Length - 1], 1e-6f);
		}
	}
}
