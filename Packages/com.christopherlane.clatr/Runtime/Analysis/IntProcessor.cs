// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Abstract class to have pluggable int processors. 
    /// </summary>
	public abstract class IntProcessor : MonoBehaviour, IPluggableVariable<int>
    {
		public abstract void SetIntProcessorInput(int input);
		public abstract int GetIntProcessorOutput();    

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
