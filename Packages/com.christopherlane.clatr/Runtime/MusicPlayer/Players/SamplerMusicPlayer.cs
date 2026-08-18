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
		private bool clipChanged;

		private void Start()
		{
			currentVolume = masterVolume;
			if (intensityDestination == IntensityDestination.Volume)
			{
				ScaleVolumeByIntensity();
			}

			if (sampler != null)
			{
				if (audioClip != null)
				{
					sampler.LoadClip(audioClip);
				}

				if (playOnAwake)
				{
					sampler.Play(currentVolume);
				}
			}
		}

		public void SetClip(AudioClip newClip)
		{
			audioClip = newClip;
			clipChanged = true;
		}

		public override void Play(double scheduledTime = 0)
		{
			if (clipChanged)
			{
				clipChanged = false;
				sampler.LoadClip(audioClip);
			}

			if (intensityDestination == IntensityDestination.Volume)
			{
				ScaleVolumeByIntensity();
			}

			sampler.Play(currentVolume, pitch, scheduledTime);
		}

		public override void ResetPlayer()
		{
			sampler.Stop();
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
					ScaleVolumeByIntensity();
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

		public override void SetVolume(float newVolume)
		{
			masterVolume = newVolume;
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			sampler.Stop(scheduledTime, releaseTimeOverride);
		}

		private void ScaleVolumeByIntensity()
		{
			currentVolume = masterVolume * (intensity.Value * 0.01f);
		}
	}
}