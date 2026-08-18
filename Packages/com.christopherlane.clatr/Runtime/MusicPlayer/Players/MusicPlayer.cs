// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public abstract class MusicPlayer : MonoBehaviour
	{
		public abstract void Play(double scheduledTime = 0);
		public abstract void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f);
		public abstract void SetVolume(float newVolume);
		public abstract float GetVolume();
		public abstract void SetIntensity(int newIntensity);
		public abstract void ResetPlayer();
	}
}