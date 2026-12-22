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
		/// <summary>The zone assignment this loader was created for.</summary>
		/// <returns>The zone assignment.</returns>
		public SamplerZoneAssignment ZoneAssignment()
		{
			return zoneAssignment;
		}

		ICycleable<int> sampleCycler;
        
		/// <summary>Creates a loader for one zone assignment, set up with the zone's sample selection mode.</summary>
		/// <param name="zoneAssignmentToSetup">The zone assignment to load samples from.</param>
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

		/// <summary>Whether the zone's play mode is Looping.</summary>
		/// <returns>True if the zone loops.</returns>
		public bool GetZoneLooping()
        {
			return zoneAssignment.zone.playMode == SamplerZone.PlaybackMode.Looping;
        }

		/// <summary>
		/// Whether the zone plays when the sampler plays. True for every play mode except OneShotOnStop.
		/// </summary>
		/// <returns>True if the zone plays on Play.</returns>
		public bool ZonePlaysOnPlay()
		{
			return !(zoneAssignment.zone.playMode == SamplerZone.PlaybackMode.OneShotOnStop);
		}

		/// <summary>Whether the zone plays when the sampler stops (play mode OneShotOnStop).</summary>
		/// <returns>True if the zone plays on Stop.</returns>
		public bool ZonePlaysOnStop()
        {
            return (zoneAssignment.zone.playMode == SamplerZone.PlaybackMode.OneShotOnStop);
        }

		/// <summary>
		/// Whether the zone's play mode is OneShotOnStart, so its notes play to their end even if the sampler is stopped.
		/// </summary>
		/// <returns>True if a stop leaves the zone's notes playing.</returns>
		public bool ZoneIsOneShotOnStart()
		{
			return zoneAssignment.zone.IsOneShotOnStart();
		}
	}
}