// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Mapping data for a sampler zone across an x axis.
    /// </summary>
	[System.Serializable]
	public class SamplerZoneAssignment
    {
		/// <summary>
        /// The Sampler2D Zone to use in this mapping.
        /// </summary>
		public SamplerZone zone;

        /// <summary>
		/// Min/Max values for assignment on the X axis.
        /// </summary>
		public ValueRange playRange;

        /// <summary>
		/// Evaluate whether a given value is inside the range of valid X values for this assignment.
        /// </summary>
        /// <returns><c>true</c>, if input is in the assigned range, <c>false</c> otherwise.</returns>
        /// <param name="input">Input.</param>
        public bool InRange(int input)
		{
			return playRange.InRange(input);
		}
    }   
}
