// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CLATR;
using System;

namespace CLATR
{
	[AddComponentMenu("CLATR/Music/Sampler Music Player")]
	public class SamplerMusicPlayer : MusicPlayer
	{
		/// <summary>
		/// Text area where notes about the specific instance's implementation. 
		/// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
		/// </summary>
		[SerializeField]
		[TextArea]
		private string implementationNotes;

		[SerializeField] private AudioClip audioClip;
		[SerializeField] private CLATRSampler sampler;
		[Range(0.0f, 1.0f)]
		[SerializeField] private float masterVolume = 1.0f;
		[Range(-3.0f, 3.0f)]
		[SerializeField] private float pitch = 1.0f;

		[SerializeField] private bool playOnAwake;

		[SerializeField] private IntReference intensity;

		public enum IntensityDestination
		{
			None,
			Volume,
			FloatVariable,
			IntVariable
		}

		public IntensityDestination intensityDestination;

		[SerializeField]
		private FloatVariable intensityOutFloatVariable;
		[SerializeField]
		private IntVariable intensityOutIntVariable;

		private float currentVolume;

		private void Start()
		{
			UpdateCurrentVolume();


			if (sampler != null)
			{
				if (audioClip != null)
				{
					sampler.LoadClip(audioClip);
				}

				if (playOnAwake)
				{
					sampler.Play(currentVolume, pitch);
				}
			}
		}

		public void SetClip(AudioClip newClip)
		{
			audioClip = newClip;
		}

		public override void Play(double scheduledTime = 0)
		{
			if (sampler == null)
			{
				Debug.LogWarning("Sampler Music Player has no sampler assigned.", this);
				return;
			}

			//Load the clip before every play: some samplers treat LoadClip as a one-play override,
			//so loading only when the clip changed would let later plays fall back to the sampler's own clips.
			if (audioClip != null)
			{
				sampler.LoadClip(audioClip);
			}

			UpdateCurrentVolume();
			sampler.Play(currentVolume, pitch, scheduledTime);
		}

		public override void ResetPlayer()
		{
			if (sampler != null) sampler.Stop();
		}

		public override float GetVolume(){
			return masterVolume;
		}

		public override void SetIntensity(int newIntensity)
		{
			intensity.Value = newIntensity;

			switch (intensityDestination)
			{
				case IntensityDestination.Volume:
					UpdateCurrentVolume();
					break;
				case IntensityDestination.FloatVariable:
					if (intensityOutFloatVariable) intensityOutFloatVariable.Value = intensity.Value;
					break;
				case IntensityDestination.IntVariable:
					if (intensityOutIntVariable) intensityOutIntVariable.Value = intensity.Value;
					break;
				default:
					return;
			}
		}

		/// <summary>
		/// Sets the master volume. Applies to the next Play() call; a sound that is already playing keeps its volume.
		/// </summary>
		public override void SetVolume(float newVolume)
		{
			masterVolume = newVolume;
			UpdateCurrentVolume();
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			if (sampler != null) sampler.Stop(scheduledTime, releaseTimeOverride);
		}

		/// <summary>
		/// Recomputes the play volume from the master volume, scaled by intensity when intensity drives volume.
		/// </summary>
		private void UpdateCurrentVolume()
		{
			currentVolume = intensityDestination == IntensityDestination.Volume
				? masterVolume * (intensity.Value * 0.01f)
				: masterVolume;
		}
	}
}