// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Sets an AudioLowPassFilter's cutoff from the averaged speed of a <see cref="VelocityTracker"/>, mapping the input filter's range onto the output frequency range. With the input filter set to Bypass, the value is used directly as the cutoff in Hz.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Velocity to LowPass Filter Mod")]
	public class VelocityToLPFilterMod : MonoBehaviour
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
		private AudioLowPassFilter filter;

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

		void Start()
		{
			tracker = CLATRRuntimeTools.FindNearbyInstanceOfClass<VelocityTracker>(this, tracker);
			filter = CLATRRuntimeTools.FindNearbyInstanceOfClass<AudioLowPassFilter>(this, filter);
		}

		void Update()
		{
			if (tracker == null || filter == null) return;

			float newInput = tracker.GetAverage();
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
