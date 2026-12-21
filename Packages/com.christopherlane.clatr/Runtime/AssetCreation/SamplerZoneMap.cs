// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
    /// A collection of Sampler Zones assigned across an X axis.
    /// </summary>
	[CreateAssetMenu(fileName = "New Sampler ZoneMap", menuName = "CLATR/Sampler/Sampler Zone Map", order = 2)]
	[System.Serializable]
    public class SamplerZoneMap : ScriptableObject
    {
		public List<SamplerZoneAssignment> zoneAssignments;
		public bool showZoneDetails;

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
