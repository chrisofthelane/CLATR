// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
    /// <summary>
    /// A set of sampler zones, each assigned to a range of one value (such as intensity). The sampler plays the zones whose range contains the current value.
    /// </summary>
	[CreateAssetMenu(fileName = "New Sampler ZoneMap", menuName = "CLATR/Sampler/Sampler Zone Map", order = 2)]
	[System.Serializable]
    public class SamplerZoneMap : ScriptableObject
    {
		/// <summary>The zones on the map, each with the range of values it plays in.</summary>
		public List<SamplerZoneAssignment> zoneAssignments;
		/// <summary>Inspector setting: whether the zone details are expanded.</summary>
		public bool showZoneDetails;

		/// <summary>
		/// Splits a range evenly between the zones, in list order, so each zone covers its own part. The last zone takes any remainder.
		/// </summary>
		/// <param name="start">The start of the range.</param>
		/// <param name="end">The end of the range.</param>
		public void DistributeAcrossRange(int start = 0, int end = 100)
		{
			//Nothing to distribute (and avoids dividing by zero) for an empty map.
			if (zoneAssignments == null || zoneAssignments.Count == 0) return;

			int currentX = start;
			int distributionInterval = (end - start) / zoneAssignments.Count;

			for (int i = 0; i < zoneAssignments.Count; ++i)
			{
				zoneAssignments[i].playRange.rangeMin = currentX;
				currentX += distributionInterval;
				zoneAssignments[i].playRange.rangeMax = currentX - 1;
			}

			//Explicitly set the ending value, to account for rounding error.
			zoneAssignments[zoneAssignments.Count - 1].playRange.rangeMax = end;
		}
    }
}
