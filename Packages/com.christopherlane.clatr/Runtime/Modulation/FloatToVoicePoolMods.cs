// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Modulates the pitch or volume of every voice in a <see cref="VoicePool"/> with a float value, mapped through a scaled value filter.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Float to VoicePool Mods")]
	public class FloatToVoicePoolMods : MonoBehaviour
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
		private VoicePool voicePool;

		/// <summary>What the value modulates.</summary>
		public enum ModulationTarget
		{
			/// <summary>The voice pool's pitch (as a multiplier).</summary>
			Pitch,
			/// <summary>The voice pool's volume (as a multiplier).</summary>
			Volume
		};
                    
		[SerializeField]
        private ModulationTarget target;      

		[SerializeField]
        private ScaledValueFilter inputFilter = new ScaledValueFilter();
        
		FloatModulator modulator;
              
		void Awake()
		{
			modulator = new FloatModulator();
		}

		void Start()
		{
			voicePool = CLATRRuntimeTools.FindNearbyInstanceOfClass<VoicePool>(this, voicePool);

			switch (target)
			{
				case ModulationTarget.Pitch:
					voicePool.RegisterPitchModulator(modulator);
					break;
				case ModulationTarget.Volume:
					voicePool.RegisterVolumeModulator(modulator);
					break;
			}
		}

		void Update()
		{
			float newInput = floatInput.Value;
			if (inputFilter.ProcessInput(ref newInput))
			{
				modulator.SetValue(newInput);
			}
		}

		private void OnDestroy()
		{
			switch (target)
            {
                case ModulationTarget.Pitch:
                    voicePool.UnregisterPitchModulator(modulator);
                    break;
                case ModulationTarget.Volume:
                    voicePool.UnregisterVolumeModulator(modulator);
                    break;
            }
		}
	}
}