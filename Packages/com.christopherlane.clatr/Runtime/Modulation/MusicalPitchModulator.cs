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
	/// Sets the pitch of one or more destinations (such as samplers) to musical intervals, stepping to the next interval of an <see cref="IntervalSet"/> each time a triggering sampler is about to play.
	/// </summary>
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
        [Tooltip("GameObjects whose pitch is modulated, such as samplers. Each needs a component that accepts pitch modulators.")]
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
              
        /// <summary>Where the intervals come from.</summary>
        public enum IntervalSetSource
		{
			/// <summary>This component's own interval set and cycle mode.</summary>
			local,
            /// <summary>A <see cref="SharedIntervalSet"/>, so several components step through one set together.</summary>
            shared
		}
		[SerializeField]
		private IntervalSetSource intervalSetSource;

		/// <summary>The shared interval set used with IntervalSetSource.shared.</summary>
		public SharedIntervalSet sharedIntervalSet;

		[SerializeField]
		private IntervalSet localIntervalSet;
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
		/// Restarts the cycle through the local interval set. Call after changing the set's contents or the cycle mode.
		/// </summary>
		public void ReInitLocalIntervals()
		{
			intervalCycler = CycleModeFactory.CreateIntCycle(cycleMode);
			//The local set may legitimately be empty or unassigned (for example when using a shared interval set).
            intervalCycler.Init(localIntervalSet != null && localIntervalSet.Intervals != null ? localIntervalSet.Intervals.Count : 0);
		}



        /// <summary>
        /// Steps to the next interval (plus the set's transposition and <see cref="localTransposeOffset"/>) and sends its pitch to the destinations. Triggering samplers call this just before they play; call it yourself to change pitch at other times.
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

		/// <summary>Adds a sampler whose play requests step to the next interval.</summary>
		/// <param name="sampler">The sampler to listen to.</param>
		public void AddTriggeringSampler(CLATRSampler sampler)
        {
            if (!triggeringSamplers.Contains(sampler))
            {
                triggeringSamplers.Add(sampler);
				sampler.samplerEventDispatcher.OnSamplerWillRequestPlay += TriggerNextPitchModulation;
            }
        }

        /// <summary>
        /// Stops listening to a sampler added with <see cref="AddTriggeringSampler"/> or in the Inspector.
        /// </summary>
        /// <param name="sampler">The sampler to stop listening to.</param>
        public void RemoveTriggeringSampler(CLATRSampler sampler)
        {
            if (triggeringSamplers.Remove(sampler))
            {
				sampler.samplerEventDispatcher.OnSamplerWillRequestPlay -= TriggerNextPitchModulation;
            }         
        }

		/// <summary>
		/// Adds a GameObject whose pitch is modulated. It needs a component that accepts pitch modulators of the configured type (event or continuous).
		/// </summary>
		/// <param name="destination">The GameObject to modulate.</param>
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

		/// <summary>
		/// Stops modulating a destination added with <see cref="AddPitchDestination"/> or in the Inspector.
		/// </summary>
		/// <param name="destination">The GameObject to stop modulating.</param>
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