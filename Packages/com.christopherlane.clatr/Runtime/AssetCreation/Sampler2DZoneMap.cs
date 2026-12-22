// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
    /// A collection of Sampler2D Zones assigned to X and Y axes. Used as the sample data map for a Sampler2D.
    /// </summary>
	[CreateAssetMenu(fileName = "New Sampler2D ZoneMap", menuName = "CLATR/Sampler/Sampler2D Zone Map", order = 2)]
	[System.Serializable]
    public class Sampler2DZoneMap : ScriptableObject
    {
		/// <summary>The zones on the map, each with its X and Y ranges.</summary>
		public List<Sampler2DZoneAssignment> zoneAssignments;
		/// <summary>Inspector setting: whether the zone details are expanded.</summary>
		public bool showZoneDetails;

        /// <summary>
        /// Splits an X range evenly between the zones, in list order. The last zone takes any remainder. Y ranges are unchanged.
        /// </summary>
        /// <param name="start">The start of the range.</param>
        /// <param name="end">The end of the range.</param>
        public void DistributeAcrossX(int start = 0, int end = 100)
		{
			//Nothing to distribute (and avoids dividing by zero) for an empty map.
			if (zoneAssignments == null || zoneAssignments.Count == 0) return;

			int currentX = start;
			int distributionInterval = (end - start) / zoneAssignments.Count;

			for (int i = 0; i < zoneAssignments.Count; ++i)
			{
				zoneAssignments[i].rangeX.rangeMin = currentX;
				currentX += distributionInterval;
				zoneAssignments[i].rangeX.rangeMax = currentX - 1;            
			}

            //Explicitly set the ending value, to account for rounding error.
			zoneAssignments[zoneAssignments.Count - 1].rangeX.rangeMax = end;         
		}

		/// <summary>
		/// Splits a Y range evenly between the zones, in list order. The last zone takes any remainder. X ranges are unchanged.
		/// </summary>
		/// <param name="start">The start of the range.</param>
		/// <param name="end">The end of the range.</param>
		public void DistributeAcrossY(int start = 0, int end = 100)
        {
            //Nothing to distribute (and avoids dividing by zero) for an empty map.
            if (zoneAssignments == null || zoneAssignments.Count == 0) return;

            int currentY = start;
            int distributionInterval = (end - start) / zoneAssignments.Count;

            for (int i = 0; i < zoneAssignments.Count; ++i)
            {
                zoneAssignments[i].rangeY.rangeMin = currentY;
                currentY += distributionInterval;
                zoneAssignments[i].rangeY.rangeMax = currentY - 1;
            }

            //Explicitly set the ending value, to account for rounding error.
            zoneAssignments[zoneAssignments.Count - 1].rangeY.rangeMax = end;
        }

    }
}
