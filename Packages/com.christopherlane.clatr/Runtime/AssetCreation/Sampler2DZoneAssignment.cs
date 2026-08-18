// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Mapping data for a sampler zone across a 2D X/Y range.
    /// </summary>
	[System.Serializable]
	public class Sampler2DZoneAssignment
    {
		/// <summary>
        /// The Sampler2D Zone to use in this mapping.
        /// </summary>
		public SamplerZone zone;

        /// <summary>
		/// Min/Max values for assignment on the X axis.
        /// </summary>
		public ValueRange rangeX;

		/// <summary>
        /// Min/Max values for assignment on the Y axis.
        /// </summary>
		public ValueRange rangeY;

        /// <summary>
		/// Evaluate whether a given value is inside the range of valid X values for this assignment.
        /// </summary>
        /// <returns><c>true</c>, if input is in the assigned range, <c>false</c> otherwise.</returns>
        /// <param name="input">Input.</param>
        public bool XInRange(int input)
		{
			return rangeX.InRange(input);
		}

		/// <summary>
        /// Evaluate whether a given value is inside the range of valid Y values for this assignment.
        /// </summary>
        /// <returns><c>true</c>, if input is in the assigned range, <c>false</c> otherwise.</returns>
        /// <param name="input">Input.</param>
		public bool YInRange(int input)
        {
            return rangeY.InRange(input);
        }
    }   
}
