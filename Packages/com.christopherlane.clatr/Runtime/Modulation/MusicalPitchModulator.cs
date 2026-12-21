// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[AddComponentMenu("CLATR/Modulation/Musical Pitch Modulator")]
	public class MusicalPitchModulator : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		[SerializeField]
		[Tooltip("Samplers that can trigger a change to the next pitch modulation.")]
		private List<CLATRSampler> triggeringSamplers;

		[SerializeField]
        [Tooltip("GameObjects with ICLATRModulation interface.")]
		private List<GameObject> pitchDestinations;
        
		[SerializeField]
		private SamplerModulationType samplerModulationType;
  
		[SerializeField]
		private CycleMode cycleMode;

        /// <summary>
        /// The number of musical halfsteps to transpose all notes. Useful as a consistent tuning offset.
        /// </summary>
		[Range(-24, 24)]
		public int localTransposeOffset;
              
        public enum IntervalSetSource
		{
			local,
            shared
		}
		[SerializeField]
		private IntervalSetSource intervalSetSource;

		public SharedIntervalSet sharedIntervalSet;

		[SerializeField]
		private IntervalSet localIntervalSet;
		public IntervalSet LocalIntervalSet
        {
            get { return localIntervalSet; }
            set
            {
                localIntervalSet = value;
                ReInitLocalIntervals();
            }
        }
		ICycleable<int> intervalCycler;

		FloatModulator pitchModulator;

		void Awake()
		{
			pitchModulator = new FloatModulator();     
		}

		void Start()
		{
			if (samplerModulationType == SamplerModulationType.Event)
			{
				foreach (GameObject destination in pitchDestinations)
				{
					IEventPitchModulationDestination pitchDestination = destination.GetComponent<IEventPitchModulationDestination>();
					if (pitchDestination != null)
					{
						pitchDestination.RegisterEventPitchModulator(pitchModulator);
					}
				}
			}
			else
			{
				foreach (GameObject destination in pitchDestinations)
				{
					IPitchModulationDestination pitchDestination = destination.GetComponent<IPitchModulationDestination>();
					if (pitchDestination != null)
					{
						pitchDestination.RegisterPitchModulator(pitchModulator);
					}
				}
            }
   
			foreach (var sampler in triggeringSamplers)
			{
				if (sampler == null || sampler.samplerEventDispatcher == null) continue;
				sampler.samplerEventDispatcher.OnSamplerWillRequestPlay += TriggerNextPitchModulation;
			}
   
			ReInitLocalIntervals();
		}

		/// <summary>
		/// Reinitializes the intervals and cyclers.
		/// </summary>
		/// <remarks>Should be run after changing scales or interval settings.</remarks>
		public void ReInitLocalIntervals()
		{
			intervalCycler = CycleModeFactory.CreateIntCycle(cycleMode);
			//The local set may legitimately be empty or unassigned (for example when using a shared interval set).
            intervalCycler.Init(localIntervalSet != null && localIntervalSet.Intervals != null ? localIntervalSet.Intervals.Count : 0);
		}



        /// <summary>
		/// <para>Updates to the next pitch modulation.</para>      
		/// <para>Call this method when you want the next pitch change. Typically, this would be right before a sampler plays a note."</para>
		/// </summary>
        public void TriggerNextPitchModulation()
		{            
			int nextInterval = 0;

			switch(intervalSetSource)
			{
				case IntervalSetSource.local:
					if (localIntervalSet != null && localIntervalSet.Intervals != null && localIntervalSet.Intervals.Count > 0)
					{
						if (intervalCycler == null) ReInitLocalIntervals();
						//Include the set's own transposition, matching SharedIntervalSet and MusicalSamplerTrigger.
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
            
			pitchModulator.SetValue(CLMath.ConvertIntervalToPitchScale(nextInterval));
		}

		private void OnDestroy()
		{
			foreach (CLATRSampler sampler in triggeringSamplers)
            {
				if (sampler == null || sampler.samplerEventDispatcher == null) continue;
				sampler.samplerEventDispatcher.OnSamplerWillRequestPlay -= TriggerNextPitchModulation;
            }

			foreach (GameObject destination in pitchDestinations)
            {
				if (destination == null) continue;
				if (samplerModulationType == SamplerModulationType.Event)
                {
					IEventPitchModulationDestination pitchDestination = destination.GetComponent<IEventPitchModulationDestination>();
                    if (pitchDestination != null)
                    {
                        pitchDestination.UnregisterEventPitchModulator(pitchModulator);
                    }
                }
                else
                {
					IPitchModulationDestination pitchDestination = destination.GetComponent<IPitchModulationDestination>();
                    if (pitchDestination != null)
                    {
                        pitchDestination.UnregisterPitchModulator(pitchModulator);
                    }
                }
            }
		}

		public void AddTriggeringSampler(CLATRSampler sampler)
        {
            if (!triggeringSamplers.Contains(sampler))
            {
                triggeringSamplers.Add(sampler);
				sampler.samplerEventDispatcher.OnSamplerWillRequestPlay += TriggerNextPitchModulation;
            }
        }

        public void RemoveTriggeringSampler(CLATRSampler sampler)
        {
            if (triggeringSamplers.Remove(sampler))
            {
				sampler.samplerEventDispatcher.OnSamplerWillRequestPlay -= TriggerNextPitchModulation;
            }         
        }

		public void AddPitchDestination(GameObject destination)
		{
			if (!pitchDestinations.Contains(destination))
			{
				pitchDestinations.Add(destination);

				if (samplerModulationType == SamplerModulationType.Event)
				{
					IEventPitchModulationDestination pitchDestination = destination.GetComponent<IEventPitchModulationDestination>();
					if (pitchDestination != null)
					{
						pitchDestination.RegisterEventPitchModulator(pitchModulator);
					}
				}
				else
				{
					IPitchModulationDestination pitchDestination = destination.GetComponent<IPitchModulationDestination>();
                    if (pitchDestination != null)
                    {
                        pitchDestination.RegisterPitchModulator(pitchModulator);
                    }
				}
			}
		}

		public void RemovePitchDestination(GameObject destination)
        {
            if (pitchDestinations.Remove(destination))
            {
                if (samplerModulationType == SamplerModulationType.Event)
                {
                    IEventPitchModulationDestination pitchDestination = destination.GetComponent<IEventPitchModulationDestination>();
                    if (pitchDestination != null)
                    {
                        pitchDestination.UnregisterEventPitchModulator(pitchModulator);
                    }
                }
                else
                {
                    IPitchModulationDestination pitchDestination = destination.GetComponent<IPitchModulationDestination>();
                    if (pitchDestination != null)
                    {
                        pitchDestination.UnregisterPitchModulator(pitchModulator);
                    }
                }
            }
        }     
	}
}