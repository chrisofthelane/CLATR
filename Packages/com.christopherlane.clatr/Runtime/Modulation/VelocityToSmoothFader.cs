// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Drives a <see cref="SmoothVolumeFader"/>'s volume from the averaged speed of a <see cref="VelocityTracker"/>, through a scaled value filter.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Velocity To Smooth Fader")]
	public class VelocityToSmoothFader : MonoBehaviour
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
		private SmoothVolumeFader fader;
        
		[SerializeField]
		private ScaledValueFilter inputFilter = new ScaledValueFilter();

		private FloatModulator modulator = new FloatModulator();
        
		void Start()
		{
			tracker = CLATRRuntimeTools.FindNearbyInstanceOfClass<VelocityTracker>(this, tracker);
            fader = CLATRRuntimeTools.FindNearbyInstanceOfClass<SmoothVolumeFader>(this, fader);

			if (fader != null)
			{
				fader.RegisterVolumeModulator(modulator);
			}
		}

		void Update()
		{
			if (tracker == null) { return; }

			float newInput = tracker.GetAverage();
			if (inputFilter.ProcessInput(ref newInput))
			{
				modulator.SetValue(newInput);
			}
		}

		private void OnDestroy()
		{
			if (fader != null)
			{
				fader.UnregisterVolumeModulator(modulator);
			}
		}
	}
}