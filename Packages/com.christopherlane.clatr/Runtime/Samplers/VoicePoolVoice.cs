// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	public class VoicePoolVoice
	{
		private VoicePool pool;
		private CLATRSampler sampler;
		private GameObject samplerObject;
		private AHDSRAudioEnvelope audioEnvelope;

		public VoicePoolVoice(VoicePool pool, CLATRSampler sampler)
		{
			this.pool = pool;
			this.sampler = sampler;
			this.samplerObject = sampler.GetGameObject();
			this.audioEnvelope = samplerObject.GetComponent<AHDSRAudioEnvelope>();
		}

		/// <summary>
		/// True once the voice's GameObject has been destroyed, e.g. along with an object it was attached to via PlayOnObject.
		/// </summary>
		public bool IsDestroyed()
		{
			return samplerObject == null || sampler == null;
		}

		public CLATRSampler Sampler()
		{
			return sampler;
		}

		public GameObject GameObject()
		{
			return samplerObject;
		}

        public AHDSRAudioEnvelope AudioEnvelope()
        {
			return audioEnvelope;
        }
        
		private void PlayVoice(float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool randomClipPosition = false)
		{
			sampler.Play(volumeScale: volume, pitchScale: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);         
		}

		public void Play(float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool randomClipPosition = false)
		{
			AttachToPoolTransform();
			PlayVoice(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);
		}


		public void PlayAtWorldPosition(Vector3 worldPosition, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool randomClipPosition = false)
		{
			samplerObject.transform.SetParent(pool.WorldPositionedVoiceContainer());
			samplerObject.transform.position = worldPosition;
			PlayVoice(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);
		}

		public void PlayOnObject(GameObject objectToAttachTo, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool worldPositionStays = false, bool randomClipPosition = false)
		{
			PlayVoice(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);
			AttachToObject(objectToAttachTo, worldPositionStays);
		}

		public void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			sampler.Stop(scheduledTime, releaseTimeOverride);
		}

		public void AttachToPoolTransform()
		{
			AttachToObject(pool.gameObject);
		}

		public void LoadClip(AudioClip clip)
		{
			sampler.LoadClip(clip);
		}

		public bool IsPlaying()
		{
			return sampler.IsPlaying();
		}

        public void SetLooping(bool looping)
		{
			sampler.SetLoopMode(looping);	
		}
        
		private void AttachToObject(GameObject objectToAttachTo, bool worldPositionStays = false)
		{
			samplerObject.transform.SetParent(objectToAttachTo.transform, worldPositionStays);
		}

	}
}