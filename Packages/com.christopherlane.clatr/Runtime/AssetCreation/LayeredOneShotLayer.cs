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
	/// <summary>One layer of a <see cref="LayeredOneShotAsset"/>.</summary>
	[Serializable]
	public class OneShotSamplerLayer{
		/// <summary>Creates a layer.</summary>
		/// <param name="name">Name of the layer.</param>
		public OneShotSamplerLayer(string name){
			layerName = name;
		}

		/// <summary>Name of the layer.</summary>
		public string layerName;
		/// <summary>The layer's samples. The zone map's range is matched against the intensity, 0 to 100.</summary>
		public SamplerZoneMap zoneMap;

		/// <summary>
		/// Random volume change per play, 0 to 1. The volume moves up or down by up to half this amount.
		/// </summary>
		[Range(0, 1f)] public float volumeVariation;
		/// <summary>The shortest delay before this layer plays, in seconds.</summary>
		[Min(0)] public float minDelay;
		/// <summary>The longest delay before this layer plays, in seconds.</summary>
		[Min(0)] public float maxDelay;

		/// <summary>If true, the layer volume follows <see cref="intensityVolumeCurve"/>.</summary>
		public bool scaleVolumeWithIntensity;

		/// <summary>
		/// Layer volume (0 to 1) against intensity (0 to 100). Used when <see cref="scaleVolumeWithIntensity"/> is on.
		/// </summary>
		public AnimationCurve intensityVolumeCurve = new AnimationCurve(new Keyframe[]
			{new Keyframe(0, 0f), new Keyframe(50, 1f), new Keyframe(100, 0f)});
	}
}
