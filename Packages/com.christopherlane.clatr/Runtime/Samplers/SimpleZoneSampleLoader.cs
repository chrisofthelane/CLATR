// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Tracks sample use and selects next-playing sample of a zone.
    /// </summary>
	public class SimpleZoneSampleLoader
	{
		private SamplerZoneAssignment zoneAssignment;
		public SamplerZoneAssignment ZoneAssignment()
		{
			return zoneAssignment;
		}

		ICycleable<int> sampleCycler;
        
        /// <summary>
        /// Initializes a new instance of the <see cref="T:CLATR.ZoneSampleLoader"/> class, with the required zone assignment.
        /// </summary>
        /// <param name="zoneAssignmentToSetup">Zone assignment to setup.</param>
		public SimpleZoneSampleLoader(SamplerZoneAssignment zoneAssignmentToSetup)
		{
			zoneAssignment = zoneAssignmentToSetup;
			sampleCycler = CycleModeFactory.CreateIntCycle(zoneAssignment.zone.sampleSelectMode);
            sampleCycler.Init(zoneAssignment.zone.samples.Count);
		}

        /// <summary>
        /// Uses the sample selection scheme to return the next AudioClip to play.
        /// </summary>
		/// <returns>The next sample to play (as an AudioClip).</returns>
        public AudioClip GetNextSample()
		{
			return zoneAssignment.zone.samples[sampleCycler.GetNext()];
		}

        /// <summary>
        /// Gets any additional zone volume scaling for this assignment.
        /// </summary>
        /// <returns>The zone volume scaling.</returns>
		public float GetZoneVolume()
		{
			return zoneAssignment.zone.zoneVolume;
		}

		/// <summary>
        /// Gets any additional zone pitch scaling for this assignment.
        /// </summary>
        /// <returns>The zone pitch scaling.</returns>
        public float GetZonePitch()
        {
			return zoneAssignment.zone.zonePitch;
        }

		public bool GetZoneLooping()
        {
			return zoneAssignment.zone.playMode == SamplerZone.PlaybackMode.Looping;
        }

		public bool ZonePlaysOnPlay()
		{
			return !(zoneAssignment.zone.playMode == SamplerZone.PlaybackMode.OneShotOnStop);
		}

		public bool ZonePlaysOnStop()
        {
            return (zoneAssignment.zone.playMode == SamplerZone.PlaybackMode.OneShotOnStop);
        }
	}
}