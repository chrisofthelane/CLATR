// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Abstract class to have pluggable float processors. 
    /// </summary>
	public abstract class FloatProcessor : MonoBehaviour, IPluggableVariable<float>
    {
		public abstract void SetFloatProcessorInput(float input);
		public abstract float GetFloatProcessorOutput();    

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
