// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CLATR.Tests
{
	public class VoicePoolTests
	{
		readonly List<Object> created = new List<Object>();
		GameObject voiceTemplate;
		AudioClip clip;

		[SetUp]
		public void SetUp()
		{
			clip = AudioClip.Create("Silence", 88200, 1, 44100, false);
			created.Add(clip);

			//A scene object works as the voice "prefab": the pool instantiates copies of it.
			voiceTemplate = Track(new GameObject("VoiceTemplate"));
			AudioSource source = voiceTemplate.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.clip = clip;
			voiceTemplate.AddComponent<SimpleSampler>();
		}

		[TearDown]
		public void TearDown()
		{
			foreach (Object obj in created)
			{
				if (obj != null) Object.Destroy(obj);
			}
			created.Clear();
		}

		GameObject Track(GameObject gameObject)
		{
			created.Add(gameObject);
			return gameObject;
		}

		VoicePool CreatePool(int maxVoices, List<VoicePoolVoice> createdVoices)
		{
			GameObject poolObject = Track(new GameObject("VoicePool"));
			poolObject.SetActive(false);
			VoicePool pool = poolObject.AddComponent<VoicePool>();
			pool.voicePrefab = voiceTemplate;
			pool.maxVoices = maxVoices;
			pool.OnVoiceCreated += createdVoices.Add;
			poolObject.SetActive(true);
			return pool;
		}

		[UnityTest]
		public IEnumerator Awake_CreatesTheConfiguredVoices()
		{
			var createdVoices = new List<VoicePoolVoice>();
			VoicePool pool = CreatePool(3, createdVoices);
			yield return null;

			Assert.AreEqual(3, createdVoices.Count, "OnVoiceCreated raised for each voice");
			Assert.AreEqual(3, pool.Voices().Count);
			foreach (VoicePoolVoice voice in pool.Voices())
			{
				Assert.AreEqual(pool.transform, voice.GameObject().transform.parent);
			}
			Assert.IsNotNull(pool.GetNextVoice());
		}

		[UnityTest]
		public IEnumerator Voices_ReturnsACopy()
		{
			VoicePool pool = CreatePool(2, new List<VoicePoolVoice>());
			yield return null;

			pool.Voices().Clear();
			Assert.AreEqual(2, pool.Voices().Count);
		}

		[UnityTest]
		public IEnumerator DestroyedVoice_IsSkippedThenReplacedWhenNeeded()
		{
			var createdVoices = new List<VoicePoolVoice>();
			VoicePool pool = CreatePool(3, createdVoices);
			yield return null;

			GameObject target = Track(new GameObject("AttachTarget"));
			pool.PlayOnObject(target);
			yield return null;
			Assert.AreEqual(1, target.transform.childCount, "The voice follows the object it was played on");

			//Destroying the object takes the attached voice with it.
			Object.Destroy(target);
			yield return null;
			Assert.AreEqual(2, pool.Voices().Count, "Voices() lists only live voices");
			Assert.AreEqual(3, createdVoices.Count, "Voices() must not create replacements");

			//Cycle round to the destroyed voice's slot: the pool rebuilds it.
			pool.Play();
			pool.Play();
			Assert.AreEqual(4, createdVoices.Count, "The destroyed voice is replaced");
			Assert.AreEqual(3, pool.Voices().Count);
			yield return null;
		}

		[UnityTest]
		public IEnumerator DestroyingThePool_DestroysVoicesAttachedElsewhere()
		{
			var createdVoices = new List<VoicePoolVoice>();
			VoicePool pool = CreatePool(2, createdVoices);
			yield return null;

			GameObject target = Track(new GameObject("AttachTarget"));
			pool.PlayOnObject(target);
			yield return null;
			GameObject attachedVoice = target.transform.GetChild(0).gameObject;

			Object.Destroy(pool.gameObject);
			yield return null;
			Assert.IsTrue(attachedVoice == null, "A voice on another object must not outlive its pool");
		}

		[UnityTest]
		public IEnumerator Play_MarksAVoicePlaying()
		{
			VoicePool pool = CreatePool(2, new List<VoicePoolVoice>());
			yield return null;

			pool.Play();
			yield return null;
			Assert.IsTrue(pool.IsPlaying());

			pool.StopAllVoices();
			//The sampler's stop is deferred briefly so a release can finish.
			yield return new WaitForSecondsRealtime(0.3f);
			Assert.IsFalse(pool.IsPlaying());
		}
	}
}
