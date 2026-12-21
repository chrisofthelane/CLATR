// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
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

		public enum IntervalSetSource
        {
            local,
            shared
        }
        [SerializeField]
        private IntervalSetSource intervalSetSource;

        public SharedIntervalSet sharedIntervalSet;

		[SerializeField] private IntervalSet localIntervalSet;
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
        /// Rebuild the object with current settings for scale/interval/cycle.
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
		/// Triggers the sampler to play, using the next musical tone in the system.
		/// </summary>
		/// <param name="volume">Optional volume to play the sound at (0.0 to 1.0).</param>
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

        /// <summary>
        /// Stops the sampler playback.
        /// </summary>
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