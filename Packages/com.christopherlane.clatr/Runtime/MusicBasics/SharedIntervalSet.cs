// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public class SharedIntervalSet : MonoBehaviour
	{

		[SerializeField]
		private IntervalSet intervalSet;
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
		/// The next interval (in semitones), including the set's transposition. Returns 0 if no interval set is assigned.
		/// </summary>
		public int GetNextInterval()
        {
	        if (!HasIntervals()) return 0;
	        if (intervalCycler == null) ReInitIntervals();
            return intervalSet.Intervals[intervalCycler.GetNext()] + intervalSet.Transposition;
        }
	}
}