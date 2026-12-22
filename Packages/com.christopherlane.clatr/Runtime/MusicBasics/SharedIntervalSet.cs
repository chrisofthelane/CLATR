// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Steps through an <see cref="IntervalSet"/> in one place, so several components (for example musical pitch modulators) can share a single position in the set.
	/// </summary>
	public class SharedIntervalSet : MonoBehaviour
	{

		[SerializeField]
		private IntervalSet intervalSet;
		/// <summary>The interval set to step through. Setting it restarts the cycle.</summary>
		public IntervalSet IntervalSet 
		{ 
			get 
			{ 
				return intervalSet; 
			}
			set
			{
				intervalSet = value;
				ReInitIntervals();
			}
		}

		[SerializeField]
        private CycleMode cycleMode;

		ICycleable<int> intervalCycler;

		// Use this for initialization
        void Awake()
        {
            ReInitIntervals();
        }

		/// <summary>
		/// Restarts the cycle through the intervals. Call after changing the interval set's contents.
		/// </summary>
		public void ReInitIntervals()
        {
            intervalCycler = CycleModeFactory.CreateIntCycle(cycleMode);
            intervalCycler.Init(HasIntervals() ? intervalSet.Intervals.Count : 0);
        }

		private bool HasIntervals()
		{
			return intervalSet != null && intervalSet.Intervals != null && intervalSet.Intervals.Count > 0;
		}

		/// <summary>
		/// Gets the next interval from the set, in the configured cycle order, plus the set's transposition.
		/// </summary>
		/// <returns>The interval in semitones, or 0 if no interval set (or an empty one) is assigned.</returns>
		public int GetNextInterval()
        {
	        if (!HasIntervals()) return 0;
	        if (intervalCycler == null) ReInitIntervals();
            return intervalSet.Intervals[intervalCycler.GetNext()] + intervalSet.Transposition;
        }
	}
}