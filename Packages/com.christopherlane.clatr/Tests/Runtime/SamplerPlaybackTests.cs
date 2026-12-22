// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CLATR.Tests
{
	public class SamplerPlaybackTests
	{
		readonly List<Object> created = new List<Object>();
		GameObject voiceTemplate;
		AudioClip clip;

		[SetUp]
		public void SetUp()
		{
			clip = AudioClip.Create("Silence", 88200, 1, 44100, false);
			created.Add(clip);

			//A scene object works as the voice "prefab": pools and emitters instantiate copies of it.
			voiceTemplate = Track(new GameObject(voiceTemplateName));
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
			//Emitter particles are created at the scene root.
			foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
			{
				if (root.name == voiceTemplateName + "(Clone)") Object.Destroy(root);
			}
		}

		const string voiceTemplateName = "VoiceTemplate";

		GameObject Track(GameObject gameObject)
		{
			created.Add(gameObject);
			return gameObject;
		}

		SamplerZone CreateZone(SamplerZone.PlaybackMode playMode)
		{
			SamplerZone zone = ScriptableObject.CreateInstance<SamplerZone>();
			zone.playMode = playMode;
			zone.samples = new List<AudioClip> { clip };
			created.Add(zone);
			return zone;
		}

		static void SetPrivateField(object target, string fieldName, object value)
		{
			FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			Assert.IsNotNull(field, "Field " + fieldName + " not found on " + target.GetType().Name);
			field.SetValue(target, value);
		}

		VoicePool CreatePool(int maxVoices)
		{
			GameObject poolObject = Track(new GameObject("VoicePool"));
			poolObject.SetActive(false);
			VoicePool pool = poolObject.AddComponent<VoicePool>();
			pool.voicePrefab = voiceTemplate;
			pool.maxVoices = maxVoices;
			poolObject.SetActive(true);
			return pool;
		}

		SimplePoolSampler CreatePoolSampler(SamplerZone zone, VoicePool pool)
		{
			GameObject samplerObject = Track(new GameObject("SimplePoolSampler"));
			samplerObject.SetActive(false);
			SimplePoolSampler sampler = samplerObject.AddComponent<SimplePoolSampler>();
			SetPrivateField(sampler, "samplerZone", zone);
			SetPrivateField(sampler, "voicePool", pool);
			samplerObject.SetActive(true);
			return sampler;
		}

		SimpleSampler CreateSimpleSampler(SamplerZone zone)
		{
			GameObject samplerObject = Track(new GameObject("SimpleSampler"));
			samplerObject.SetActive(false);
			AudioSource source = samplerObject.AddComponent<AudioSource>();
			source.playOnAwake = false;
			SimpleSampler sampler = samplerObject.AddComponent<SimpleSampler>();
			SetPrivateField(sampler, "clipSource", SimpleSampler.ClipSource.SamplerZone);
			SetPrivateField(sampler, "singleSamplerZone", zone);
			samplerObject.SetActive(true);
			return sampler;
		}

		[UnityTest]
		public IEnumerator PoolSampler_StopLeavesOneShotOnStartNotesPlaying()
		{
			SimplePoolSampler sampler = CreatePoolSampler(CreateZone(SamplerZone.PlaybackMode.OneShotOnStart), CreatePool(2));
			yield return null;

			VoicePoolVoice voice = sampler.GetNextPoolVoice();
			sampler.Play();
			Assert.IsTrue(voice.IsPlaying());
			//A future stop time, so a stopped voice records a non-zero stop time even if the DSP clock isn't running.
			sampler.Stop(AudioSettings.dspTime + 1.0);
			Assert.AreEqual(0, voice.Sampler().GetScheduledStop(), "The OneShotOnStart note was not stopped");
		}

		[UnityTest]
		public IEnumerator PoolSampler_StopStopsNonLoopingNotes()
		{
			SimplePoolSampler sampler = CreatePoolSampler(CreateZone(SamplerZone.PlaybackMode.NonLooping), CreatePool(2));
			yield return null;

			VoicePoolVoice voice = sampler.GetNextPoolVoice();
			sampler.Play();
			Assert.IsTrue(voice.IsPlaying());
			sampler.Stop(AudioSettings.dspTime + 1.0);
			Assert.Greater(voice.Sampler().GetScheduledStop(), 0, "The NonLooping note was stopped");
		}

		[UnityTest]
		public IEnumerator SimpleSampler_OneShotOnStopZone_PlaysOnStopOnly()
		{
			SimpleSampler sampler = CreateSimpleSampler(CreateZone(SamplerZone.PlaybackMode.OneShotOnStop));
			AudioSource source = sampler.GetComponent<AudioSource>();
			yield return null;

			sampler.Play();
			Assert.IsFalse(sampler.IsPlaying(), "A zone set to play on stop plays nothing on Play");
			Assert.IsNull(source.clip);

			sampler.Stop();
			Assert.IsTrue(sampler.IsPlaying(), "Stop plays the stop zone");
			Assert.AreSame(clip, source.clip);
			Assert.IsFalse(source.loop, "Stop clips are one-shots");
		}

		[UnityTest]
		public IEnumerator SimpleSampler_DelayedStop_PlaysStopClipAtTheStopTime()
		{
			SimpleSampler sampler = CreateSimpleSampler(CreateZone(SamplerZone.PlaybackMode.OneShotOnStop));
			yield return null;

			sampler.Stop(AudioSettings.dspTime + 0.2);
			Assert.IsFalse(sampler.IsPlaying(), "Nothing plays before the stop time");
			yield return new WaitForSecondsRealtime(0.4f);
			Assert.AreSame(clip, sampler.GetComponent<AudioSource>().clip);
		}

		[UnityTest]
		public IEnumerator SimpleSampler_DelayedStopClip_CancelledByPlay()
		{
			SimpleSampler sampler = CreateSimpleSampler(CreateZone(SamplerZone.PlaybackMode.OneShotOnStop));
			yield return null;

			sampler.Stop(AudioSettings.dspTime + 0.2);
			sampler.CancelPendingStopRequests();
			yield return new WaitForSecondsRealtime(0.4f);
			Assert.IsNull(sampler.GetComponent<AudioSource>().clip, "A cancelled stop plays no stop clip");
		}

		[UnityTest]
		public IEnumerator PooledEmitter_AppliesStartDelay()
		{
			VoicePool pool = CreatePool(2);
			GameObject emitterObject = Track(new GameObject("PooledEmitter"));
			emitterObject.SetActive(false);
			AudioParticlePooledEmitter emitter = emitterObject.AddComponent<AudioParticlePooledEmitter>();
			emitter.emitterPool = pool;
			emitter.playBehavior = AudioParticlePooledEmitter.PlayBehavior.OnTriggerOnly;
			emitter.overridePrefabSettings = true;
			emitterObject.SetActive(true);
			emitter.SetSamplerZone(CreateZone(SamplerZone.PlaybackMode.NonLooping));
			emitter.SetStartDelayRange(2f, 2f);
			yield return null;

			VoicePoolVoice voice = pool.GetNextVoice();
			double playTime = AudioSettings.dspTime;
			emitter.Play();
			Assert.AreEqual(playTime + 2.0, voice.Sampler().GetScheduledStart(), 0.1, "The particle starts after the start delay");
		}

		[UnityTest]
		public IEnumerator PooledEmitter_ParentToOtherWithNoTransform_WarnsAndDoesNotReparent()
		{
			VoicePool pool = CreatePool(2);
			GameObject emitterObject = Track(new GameObject("PooledEmitter"));
			emitterObject.SetActive(false);
			AudioParticlePooledEmitter emitter = emitterObject.AddComponent<AudioParticlePooledEmitter>();
			emitter.emitterPool = pool;
			emitter.playBehavior = AudioParticlePooledEmitter.PlayBehavior.OnTriggerOnly;
			emitter.playLocation = AudioParticlePooledEmitter.PlayLocation.ParentToOther;
			emitterObject.SetActive(true);
			emitter.SetSamplerZone(CreateZone(SamplerZone.PlaybackMode.NonLooping));
			yield return null;

			VoicePoolVoice voice = pool.GetNextVoice();
			Transform parentBefore = voice.GameObject().transform.parent;
			LogAssert.Expect(LogType.Warning, "CLATR: Play Location is Parent To Other, but no Other Transform is set on PooledEmitter. Particles play without being attached to it.");
			emitter.Play();

			Assert.IsTrue(voice.IsPlaying());
			Assert.AreSame(parentBefore, voice.GameObject().transform.parent, "The voice is not re-parented");
		}

		[UnityTest]
		public IEnumerator PooledEmitter_ContinuousPitchModulatorReachesVoices()
		{
			VoicePool pool = CreatePool(2);
			GameObject emitterObject = Track(new GameObject("PooledEmitter"));
			emitterObject.SetActive(false);
			AudioParticlePooledEmitter emitter = emitterObject.AddComponent<AudioParticlePooledEmitter>();
			emitter.emitterPool = pool;
			emitterObject.SetActive(true);
			yield return null;

			var modulator = new FloatModulator();
			emitter.RegisterPitchModulator(modulator);
			modulator.SetValue(0.5f);
			yield return null;

			foreach (VoicePoolVoice voice in pool.Voices())
			{
				Assert.AreEqual(0.5f, voice.GameObject().GetComponent<AudioSource>().pitch, 1e-4f);
			}
		}

		[UnityTest]
		public IEnumerator Emitter_ContinuousModulatorsFollowLiveParticles()
		{
			GameObject emitterObject = Track(new GameObject("Emitter"));
			emitterObject.SetActive(false);
			AudioParticleEmitter emitter = emitterObject.AddComponent<AudioParticleEmitter>();
			emitter.emitterVoicePrefab = voiceTemplate;
			emitter.playBehavior = AudioParticleEmitter.PlayBehavior.OnTriggerOnly;
			emitter.stopBehavior = AudioParticleEmitter.StopBehavior.PlayTimeInSeconds;
			emitter.lifespan = 10f;
			emitterObject.SetActive(true);
			yield return null;

			var pitch = new FloatModulator();
			var volume = new FloatModulator();
			emitter.RegisterPitchModulator(pitch);
			emitter.RegisterVolumeModulator(volume);
			emitter.LoadClip(clip);
			emitter.Play();

			SimpleSampler particle = null;
			foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
			{
				if (root.name == voiceTemplateName + "(Clone)") particle = root.GetComponent<SimpleSampler>();
			}
			Assert.IsNotNull(particle, "A particle was spawned");

			//Changed after the particle spawned: it must still follow.
			pitch.SetValue(0.5f);
			volume.SetValue(0.25f);
			//The emitter passes the values on in its Update and the particle applies them in its LateUpdate. This test
			//resumes after Update, so wait a second frame for that LateUpdate to have run.
			yield return null;
			yield return null;

			AudioSource particleSource = particle.GetComponent<AudioSource>();
			Assert.AreEqual(0.5f, particleSource.pitch, 1e-4f);
			Assert.AreEqual(0.25f, particleSource.volume, 1e-4f);
		}

		[UnityTest]
		public IEnumerator Emitter_ParentToEmitter_KeepsTheParticlesWorldPosition()
		{
			//Intended behavior: attaching a particle doesn't move it. It spawns where the prefab is (the origin here).
			GameObject emitterObject = Track(new GameObject("Emitter"));
			emitterObject.transform.position = new Vector3(5f, 0f, 0f);
			emitterObject.SetActive(false);
			AudioParticleEmitter emitter = emitterObject.AddComponent<AudioParticleEmitter>();
			emitter.emitterVoicePrefab = voiceTemplate;
			emitter.playBehavior = AudioParticleEmitter.PlayBehavior.OnTriggerOnly;
			emitter.stopBehavior = AudioParticleEmitter.StopBehavior.PlayTimeInSeconds;
			emitter.lifespan = 10f;
			emitter.playLocation = AudioParticleEmitter.PlayLocation.ParentToEmitter;
			emitterObject.SetActive(true);
			yield return null;

			emitter.LoadClip(clip);
			emitter.Play();

			Assert.AreEqual(1, emitterObject.transform.childCount, "The particle is attached to the emitter");
			Transform particle = emitterObject.transform.GetChild(0);
			Assert.AreEqual(0f, particle.position.x, 1e-4f, "The particle keeps its world position");
			Assert.AreEqual(-5f, particle.localPosition.x, 1e-4f);
		}
	}
}
