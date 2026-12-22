// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>A zone placed on a <see cref="SamplerZoneMap"/>, with the range of values it plays in.</summary>
	[System.Serializable]
	public class SamplerZoneAssignment
    {
		/// <summary>The zone placed on the map.</summary>
		public SamplerZone zone;

		/// <summary>The range of values the zone plays in, inclusive.</summary>
		public ValueRange playRange;

        /// <summary>Whether a value is inside the zone's play range.</summary>
        /// <param name="input">The value to test.</param>
        /// <returns>True if the value is in range (inclusive).</returns>
        public bool InRange(int input)
		{
			return playRange.InRange(input);
		}
    }   
}
