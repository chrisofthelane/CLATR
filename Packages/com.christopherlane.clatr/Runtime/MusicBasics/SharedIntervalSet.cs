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
            intervalCycler.Init(intervalSet.Intervals.Count);
        }

		public int GetNextInterval()
        {
            return intervalSet.Intervals[intervalCycler.GetNext()] + intervalSet.Transposition;
        }
	}
}