// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CLATR
{
	[Serializable]
	public class OneShotSamplerLayer{
		public OneShotSamplerLayer(string name){
			layerName = name;
		}

		public string layerName;
		public SamplerZoneMap zoneMap;

		[Range(0, 1f)] public float volumeVariation;
		[Min(0)] public float minDelay;
		[Min(0)] public float maxDelay;

		public bool scaleVolumeWithIntensity;

		public AnimationCurve intensityVolumeCurve = new AnimationCurve(new Keyframe[]
			{new Keyframe(0, 0f), new Keyframe(50, 1f), new Keyframe(100, 0f)});
	}
}
