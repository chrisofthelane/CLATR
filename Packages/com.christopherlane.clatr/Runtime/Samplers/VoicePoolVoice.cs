// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
	/// One voice in a <see cref="VoicePool"/>: a sampler instance created from the pool's prefab, plus where it is parented while it plays.
	/// </summary>
	public class VoicePoolVoice
	{
		private VoicePool pool;
		private CLATRSampler sampler;
		private GameObject samplerObject;
		private AHDSRAudioEnvelope audioEnvelope;

		/// <summary>Wraps a sampler instance as a voice of a pool.</summary>
		/// <param name="pool">The pool that owns the voice.</param>
		/// <param name="sampler">The voice's sampler.</param>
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

		/// <summary>The voice's sampler.</summary>
		/// <returns>The sampler component.</returns>
		public CLATRSampler Sampler()
		{
			return sampler;
		}

		/// <summary>The voice's GameObject.</summary>
		/// <returns>The GameObject, or null once destroyed.</returns>
		public GameObject GameObject()
		{
			return samplerObject;
		}

        /// <summary>The AHDSR envelope on the voice's GameObject, if it has one.</summary>
        /// <returns>The envelope, or null.</returns>
        public AHDSRAudioEnvelope AudioEnvelope()
        {
			return audioEnvelope;
        }
        
		private void PlayVoice(float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool randomClipPosition = false)
		{
			sampler.Play(volumeScale: volume, pitchScale: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);         
		}

		/// <summary>Moves the voice back under the pool and plays it.</summary>
		/// <param name="volume">Volume multiplier for this note, 0 to 1.</param>
		/// <param name="pitch">Pitch multiplier for this note (1 = unchanged).</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, plays now.</param>
		/// <param name="randomClipPosition">If true, start from a random point in the clip.</param>
		public void Play(float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool randomClipPosition = false)
		{
			AttachToPoolTransform();
			PlayVoice(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);
		}


		/// <summary>
		/// Moves the voice to a world position (under the pool's world-positioned container) and plays it.
		/// </summary>
		/// <param name="worldPosition">Where to play the sound.</param>
		/// <param name="volume">Volume multiplier for this note, 0 to 1.</param>
		/// <param name="pitch">Pitch multiplier for this note (1 = unchanged).</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, plays now.</param>
		/// <param name="randomClipPosition">If true, start from a random point in the clip.</param>
		public void PlayAtWorldPosition(Vector3 worldPosition, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool randomClipPosition = false)
		{
			samplerObject.transform.SetParent(pool.WorldPositionedVoiceContainer());
			samplerObject.transform.position = worldPosition;
			PlayVoice(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);
		}

		/// <summary>Plays the voice and parents it to another object, so it follows that object.</summary>
		/// <param name="objectToAttachTo">The object the voice follows. Must not be null.</param>
		/// <param name="volume">Volume multiplier for this note, 0 to 1.</param>
		/// <param name="pitch">Pitch multiplier for this note (1 = unchanged).</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, plays now.</param>
		/// <param name="worldPositionStays">If true, the voice keeps its current world position when parented.</param>
		/// <param name="randomClipPosition">If true, start from a random point in the clip.</param>
		public void PlayOnObject(GameObject objectToAttachTo, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool worldPositionStays = false, bool randomClipPosition = false)
		{
			PlayVoice(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);
			AttachToObject(objectToAttachTo, worldPositionStays);
		}

		/// <summary>Stops the voice's sampler.</summary>
		/// <param name="scheduledTime">DSP time to stop at. 0, or a time already past, stops now.</param>
		/// <param name="releaseTimeOverride">Release time in seconds for this stop only. 0 uses the envelope's own release.</param>
		public void Stop(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			sampler.Stop(scheduledTime, releaseTimeOverride);
		}

		/// <summary>Parents the voice back under its pool.</summary>
		public void AttachToPoolTransform()
		{
			AttachToObject(pool.gameObject);
		}

		/// <summary>Sets the clip for the next play only.</summary>
		/// <param name="clip">The clip to play next.</param>
		public void LoadClip(AudioClip clip)
		{
			sampler.LoadClip(clip);
		}

		/// <summary>Whether the voice's sampler is playing.</summary>
		/// <returns>True if playing.</returns>
		public bool IsPlaying()
		{
			return sampler.IsPlaying();
		}

        /// <summary>Sets whether the voice's sampler loops.</summary>
        /// <param name="looping">True to loop.</param>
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