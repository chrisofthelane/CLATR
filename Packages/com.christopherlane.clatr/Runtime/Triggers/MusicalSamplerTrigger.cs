// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Plays a sampler at musical pitches, stepping through the intervals of an <see cref="IntervalSet"/> each time it is triggered.
	/// </summary>
	[AddComponentMenu("CLATR/Triggers/Musical Sampler Trigger")]
	public class MusicalSamplerTrigger : MonoBehaviour
	{            
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>Where the intervals come from.</summary>
		public enum IntervalSetSource
        {
            /// <summary>This component's own interval set and cycle mode.</summary>
            local,
            /// <summary>A <see cref="SharedIntervalSet"/>, so several triggers step through one set together.</summary>
            shared
        }
        [SerializeField]
        private IntervalSetSource intervalSetSource;

        /// <summary>The shared interval set used with IntervalSetSource.shared.</summary>
        public SharedIntervalSet sharedIntervalSet;

		[SerializeField] private IntervalSet localIntervalSet;
		/// <summary>The interval set used with IntervalSetSource.local. Setting it restarts the cycle.</summary>
		public IntervalSet LocalIntervalSet
		{
			get { return localIntervalSet; }
			set
			{
				localIntervalSet = value;
				ReInitLocalIntervals();
			}
		}

		[SerializeField]
		private CLATRSampler sampler;
        
		[SerializeField]
		private CycleMode cycleMode;

        /// <summary>
		/// The number of musical halfsteps to transpose all notes. Useful as a consistent tuning offset.
        /// </summary>
		[Range(-24, 24)]
		public int localTransposeOffset;

		ICycleable<int> intervalCycler;
        
		void Awake()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
			if (localIntervalSet != null)
			{
				ReInitLocalIntervals();	
			}         
		}

		/// <summary>
		/// Restarts the cycle through the local interval set. Call after changing the set's contents or the cycle mode.
		/// </summary>
		public void ReInitLocalIntervals()
		{
			if (localIntervalSet == null)
			{
				intervalCycler = null;
				return;
			}
			intervalCycler = CycleModeFactory.CreateIntCycle(cycleMode);
            intervalCycler.Init(localIntervalSet.Intervals != null ? localIntervalSet.Intervals.Count : 0);
		}

		/// <summary>
		/// Plays the sampler at the next interval in the set, plus the set's transposition and <see cref="localTransposeOffset"/>.
		/// </summary>
		/// <param name="volume">Volume to play at, 0 to 1.</param>
		/// <param name="pitch">Pitch multiplier, applied on top of the interval.</param>
		/// <param name="scheduledTime">DSP time to play at; 0 means now.</param>
		public void TriggerStart(float volume = 1f, float pitch = 1f, double scheduledTime = 0)
		{
			if (sampler == null)
            {
                Debug.Log("Attempting to play musical events without a sampler assigned.");
                return;
            }

			int nextInterval = 0;
            switch (intervalSetSource)
            {
                case IntervalSetSource.local:
                    //No interval set (or an empty one) plays the untransposed note.
                    if (localIntervalSet != null && localIntervalSet.Intervals != null && localIntervalSet.Intervals.Count > 0)
                    {
                        if (intervalCycler == null) ReInitLocalIntervals();
                        nextInterval = localIntervalSet.Intervals[intervalCycler.GetNext()] + localIntervalSet.Transposition;
                    }
                    break;
                case IntervalSetSource.shared:
                    if (sharedIntervalSet != null)
                    {
                        nextInterval = sharedIntervalSet.GetNextInterval();
                    }
                    break;
            }

            nextInterval += localTransposeOffset;
            
            sampler.Play(volume, pitch * CLMath.ConvertIntervalToPitchScale(nextInterval), scheduledTime: scheduledTime);
        }

        /// <summary>Stops the sampler.</summary>
        /// <param name="scheduledTime">DSP time to stop at; 0 means now.</param>
        public void TriggerStop(double scheduledTime = 0)
        {
			if (sampler == null)
            {
                Debug.Log("Attempting to stop musical events without a sampler assigned.");
                return;
            }

			sampler.Stop(scheduledTime: scheduledTime);
        }
	}
}