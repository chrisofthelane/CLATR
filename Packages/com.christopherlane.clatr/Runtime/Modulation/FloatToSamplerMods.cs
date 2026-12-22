// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Modulates a sampler's pitch or volume with a float value, mapped through a scaled value filter. The modulation applies continuously while the sampler plays.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Float to Sampler Mods")]
	public class FloatToSamplerMods : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		[SerializeField]
		private FloatReference floatInput;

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

		[SerializeField]
        private ScaledValueFilter inputFilter = new ScaledValueFilter();
        
		FloatModulator modulator;

		private bool isInitialized;
              
		void Awake()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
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
			float newInput = floatInput.Value;
			if (inputFilter.ProcessInput(ref newInput))
			{
				modulator.SetValue(newInput);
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