// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Modulates a sampler's pitch or volume with the averaged speed of a <see cref="VelocityTracker"/>, mapping the input filter's range onto the output range.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Velocity To Sampler Mod")]
	public class VelocityToSamplerMods : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		[SerializeField]
		private VelocityTracker tracker;
		[SerializeField]
		private CLATRSampler sampler;

		/// <summary>What the value modulates.</summary>
		public enum ModulationTarget
		{
			/// <summary>The sampler's pitch (as a multiplier).</summary>
			Pitch,
			/// <summary>The sampler's volume (as a multiplier).</summary>
			Volume
		};

		[SerializeField]
		private ModulationTarget target;

		/// <summary>
        /// The minimum output value to be sent to the sampler parameter.
        /// </summary>
		[Range(-3.0f, 3.0f)]
		public float outputMin = 0.0f;

		/// <summary>
        /// The maximum output value to be sent to the sampler parameter.
        /// </summary>
		[Range(-3.0f, 3.0f)]
		public float outputMax = 1.0f;
        
		FloatModulator modulator;

		[SerializeField]
		ValueFilter inputFilter = new ValueFilter();

		private bool isInitialized;

		void Awake()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
			tracker = CLATRRuntimeTools.FindNearbyInstanceOfClass<VelocityTracker>(this, tracker);
			
			modulator = new FloatModulator();
		}

		void OnEnable()
		{
			if (sampler == null) return;

			if (!isInitialized)
			{
				sampler.OnSamplerInitialized += Init;
				if (sampler.IsInitialized)
				{
					Init();
				}	
			}
		}

		private void Init()
		{
			switch (target)
			{
				case ModulationTarget.Pitch:
					sampler.RegisterPitchModulator(modulator);
					break;
				case ModulationTarget.Volume:
					sampler.RegisterVolumeModulator(modulator);
					break;
			}
            
			sampler.OnSamplerInitialized -= Init;
			isInitialized = true;
		}
		
		void Update()
		{
			if (tracker == null) return;

			float newInput = tracker.GetAverage();
			if (inputFilter.ProcessInput(ref newInput))
			{
				modulator.SetValue(CLMath.ScaleValue(newInput, inputFilter.inputMin, inputFilter.inputMax, outputMin, outputMax));
			}
		}

		private void OnDisable()
		{
			if (!isInitialized) return;
			
			switch (target)
            {
                case ModulationTarget.Pitch:
                    sampler.UnregisterPitchModulator(modulator);
                    break;
                case ModulationTarget.Volume:
                    sampler.UnregisterVolumeModulator(modulator);
                    break;
            }

			isInitialized = false;
		}
	}
}