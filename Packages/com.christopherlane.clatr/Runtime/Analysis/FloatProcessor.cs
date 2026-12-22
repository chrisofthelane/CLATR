// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Base class for components that take a float in and give a float out. A FloatReference can point at one, so processors can be chained.
	/// </summary>
	public abstract class FloatProcessor : MonoBehaviour, IPluggableVariable<float>
    {
		/// <summary>Sets the value going into the processor.</summary>
		/// <param name="input">The input value.</param>
		public abstract void SetFloatProcessorInput(float input);
		/// <summary>Gets the value coming out of the processor.</summary>
		/// <returns>The output value.</returns>
		public abstract float GetFloatProcessorOutput();    

		/// <summary>Reading gets the processor output; writing sets the processor input.</summary>
		public float Value
        {
            get
            {
                return GetFloatProcessorOutput();
            }

            set
            {
                SetFloatProcessorInput(value);
            }
        }
    }   
}
