// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Base class for components that take a value in and give an int out. An IntReference can point at one, so processors can be chained.
	/// </summary>
	public abstract class IntProcessor : MonoBehaviour, IPluggableVariable<int>
    {
		/// <summary>Sets the value going into the processor.</summary>
		/// <param name="input">The input value.</param>
		public abstract void SetIntProcessorInput(int input);
		/// <summary>Gets the value coming out of the processor.</summary>
		/// <returns>The output value.</returns>
		public abstract int GetIntProcessorOutput();    

		/// <summary>Reading gets the processor output; writing sets the processor input.</summary>
		public int Value
        {
            get
            {
                return GetIntProcessorOutput();
            }

            set
            {
                SetIntProcessorInput(value);
            }
        }
    }   
}
