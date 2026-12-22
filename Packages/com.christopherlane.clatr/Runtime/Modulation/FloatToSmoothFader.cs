// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Drives a <see cref="SmoothVolumeFader"/>'s volume from a float value, mapping the input filter's range onto the output volume range.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Float to Smooth Fader")]
	public class FloatToSmoothFader : MonoBehaviour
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
		private SmoothVolumeFader fader;

        /// <summary>
		/// The minimum output value to be sent to the SmoothFader.
        /// </summary>
		[Range(0.0f, 4.0f)]
		public float outputMin = 0.0f;

        /// <summary>
		/// The maximum output value to be sent to the SmoothFader.
        /// </summary>
		[Range(0.0f, 4.0f)]
		public float outputMax = 1.0f;
        
		[SerializeField]
		private ValueFilter inputFilter = new ValueFilter();

		FloatModulator modulator = new FloatModulator();
        
		private void OnEnable()
		{
			if (fader != null)
			{
				fader.RegisterVolumeModulator(modulator);	
			}
		}
		
		private void OnDisable()
		{
			if (fader != null)
			{
				fader.UnregisterVolumeModulator(modulator);	
			}
		}

		void Update()
		{
			float newInput = floatInput.Value;
			if (inputFilter.ProcessInput(ref newInput))
			{
				modulator.SetValue(CLMath.ScaleValue(newInput, inputFilter.inputMin, inputFilter.inputMax, outputMin, outputMax));
			}
		}
	}
}
