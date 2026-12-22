// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Sets an AudioHighPassFilter's cutoff from a float value each frame, mapping the input filter's range onto the output frequency range. With the input filter set to Bypass, the value is used directly as the cutoff in Hz.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Float to HighPass Filter Mod")]
	public class FloatToHPFilterMod : MonoBehaviour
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
		private AudioHighPassFilter filter;

        /// <summary>
        /// The minimum output value for the frequency cutoff.
        /// </summary>
		[Range(0.0f, 22000.0f)]
		public float outputMin = 0.0f;

        /// <summary>
		/// The maximum output value for the frequency cutoff.
        /// </summary>
		[Range(0.0f, 22000.0f)]
		public float outputMax = 22000.0f;

		[SerializeField]
		private ValueFilter inputFilter = new ValueFilter();

		//Note: the input filter's style is whatever is chosen in the Inspector (Clamp by default).
		//It used to be forced to Clamp in Awake, which silently overrode the Inspector setting.
		void Start()
		{
			filter = CLATRRuntimeTools.FindNearbyInstanceOfClass<AudioHighPassFilter>(this, filter);
		}

		void Update()
		{
			if (filter == null) return;

			float newInput = floatInput.Value;
			if (inputFilter.ProcessInput(ref newInput))
			{
				if (inputFilter.filterStyle == ValueFilter.FilterStyle.Bypass)
                {
                    filter.cutoffFrequency = newInput;
                }
                else
                {
                    filter.cutoffFrequency = CLMath.ScaleValue(newInput, inputFilter.inputMin, inputFilter.inputMax, outputMin, outputMax);
                }			
			}
		}
	}
}
