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
	/// <summary>
	/// Plays music through a CLATR sampler, so the music gets the sampler's envelopes, modulation and scheduling.
	/// </summary>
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

		/// <summary>What <see cref="SetIntensity"/> changes.</summary>
		public enum IntensityDestination
		{
			/// <summary>Intensity is stored but changes nothing.</summary>
			None,
			/// <summary>
			/// Intensity scales the volume of the next play through a volume curve (<see cref="CLMath.NormalizedFloatToVolumeCurve"/>): 100 is full master volume, 0 is silent.
			/// </summary>
			Volume,
			/// <summary>Intensity is written to a FloatVariable.</summary>
			FloatVariable,
			/// <summary>Intensity is written to an IntVariable.</summary>
			IntVariable
		}

		/// <summary>What <see cref="SetIntensity"/> changes.</summary>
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

		/// <summary>Sets the clip loaded into the sampler on the next <see cref="Play"/>.</summary>
		/// <param name="newClip">The clip to play.</param>
		public void SetClip(AudioClip newClip)
		{
			audioClip = newClip;
		}

		/// <summary>Loads the clip into the sampler and plays it at the current volume and pitch.</summary>
		/// <param name="scheduledTime">DSP time to start at; 0 means now. Passed on to the sampler.</param>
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

		/// <summary>Stops the sampler.</summary>
		public override void ResetPlayer()
		{
			if (sampler != null) sampler.Stop();
		}

		/// <inheritdoc/>
		public override float GetVolume(){
			return masterVolume;
		}

		/// <summary>
		/// Sends an intensity value, applied as set by <see cref="intensityDestination"/>. A volume change applies to the next play, not the one that is playing.
		/// </summary>
		/// <param name="newIntensity">Intensity, 0 to 100.</param>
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
		/// Sets the master volume. Applies to the next <see cref="Play"/>; a sound that is already playing keeps its volume.
		/// </summary>
		/// <param name="newVolume">Linear volume, 0 to 1.</param>
		public override void SetVolume(float newVolume)
		{
			masterVolume = newVolume;
			UpdateCurrentVolume();
		}

		/// <summary>Stops the sampler.</summary>
		/// <param name="scheduledTime">DSP time to stop at; 0 means now.</param>
		/// <param name="releaseTimeOverride">Release time in seconds for this stop only; 0 uses the sampler's envelope release.</param>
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
				? masterVolume * CLMath.NormalizedFloatToVolumeCurve(Mathf.Clamp01(intensity.Value * 0.01f)) //Same curve as MusicPlaylistPlayer.
				: masterVolume;
		}
	}
}