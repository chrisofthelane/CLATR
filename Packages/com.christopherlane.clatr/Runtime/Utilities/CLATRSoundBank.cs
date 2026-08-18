// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{

	[System.Serializable]
	public class SoundBank
	{
		/// <summary>
		/// The game object (or prefab) that contains the Sampler this sound will play on.
        /// </summary>
		public GameObject samplerObject;
		[Range(0, 100)]

        /// <summary>
        /// The minimum intensity value this soundbank will play at.
        /// </summary>
		public int intensityMin = 0;

		/// <summary>
        /// The maximum intensity value this soundbank will play at.
        /// </summary>
		[Range(0, 100)]
		public int intensityMax = 100;

		CLATRSampler sampler = null;

        /// <summary>
        /// Returns the sampler instance used by this soundbank.
        /// </summary>
        /// <returns>The ISampler.</returns>
		public CLATRSampler Sampler()
		{
			return sampler;
		}
        
        /// <summary>
        /// Initializes the sampler. Must be called after the "objectHoldingSampler" field is assigned in the calling class.
        /// </summary>
		public void InitSampler()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClassOnObject<CLATRSampler>(samplerObject, CLATRRuntimeTools.SearchHomeThenChildren());
		}
	}
}
