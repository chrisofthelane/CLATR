// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Base class for the music player components. Game code and triggers can drive any player through this common API.
	/// </summary>
	public abstract class MusicPlayer : MonoBehaviour
	{
		/// <summary>Starts playback.</summary>
		/// <param name="scheduledTime">DSP time (AudioSettings.dspTime) to start at; 0 means now. Players that sync to the scheduled time treat a time in the past as a sync point and start partway into the music.</param>
		public abstract void Play(double scheduledTime = 0);
		/// <summary>Stops playback.</summary>
		/// <param name="scheduledTime">DSP time to stop at; 0 means now.</param>
		/// <param name="releaseTimeOverride">Fade-out time in seconds for this stop only; 0 uses the player's own release. Ignored by players that do not fade.</param>
		public abstract void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f);
		/// <summary>Sets the player's master volume.</summary>
		/// <param name="newVolume">Linear volume, 0 to 1.</param>
		public abstract void SetVolume(float newVolume);
		/// <summary>Gets the player's master volume.</summary>
		/// <returns>Linear volume, 0 to 1.</returns>
		public abstract float GetVolume();
		/// <summary>
		/// Sends an intensity value to the player. What it changes depends on the player and its intensity settings.
		/// </summary>
		/// <param name="newIntensity">Intensity, 0 to 100.</param>
		public abstract void SetIntensity(int newIntensity);
		/// <summary>Stops playback and returns the player to its starting state.</summary>
		public abstract void ResetPlayer();
	}
}