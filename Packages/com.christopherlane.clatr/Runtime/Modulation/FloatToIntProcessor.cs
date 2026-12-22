// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Converts a float to an int once per update: the float passes through a scaled value filter, and the result is truncated toward zero. Values that the filter blocks leave the output unchanged.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Float to Int Processor")]
	public class FloatToIntProcessor : IntProcessor
    {
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

        /// <summary>The float to read.</summary>
        [SerializeField]
        private FloatReference inFloat;

		/// <summary>The int to write.</summary>
		[SerializeField]
		private IntReference outInt;
                    
		[SerializeField] private ScaledValueFilter valueScaler;

        /// <summary>
        /// Which update cycle to grab new values during.
        /// </summary>
		public UpdateRate updateRate;
        
		/// <summary>Writes to the input float.</summary>
		/// <param name="input">The input value.</param>
		public override void SetIntProcessorInput(int input)
		{
			inFloat.Value = input;
		}
        /// <inheritdoc/>
        public override int GetIntProcessorOutput()
		{
			return outInt.Value;
		}

        void Update()
		{
			if (updateRate == UpdateRate.Update)
			{
				float newValue = inFloat.Value;
				if(valueScaler.ProcessInput(ref newValue))
				{
					//Only evaluates if the new value passed the input filter
					outInt.Value = (int)newValue;
				}            
			}
        }

		void FixedUpdate()
		{
			if (updateRate == UpdateRate.FixedUpdate)
			{
				float newValue = inFloat.Value;
                if(valueScaler.ProcessInput(ref newValue))
                {
                    //Only evaluates if the new value passed the input filter
                    outInt.Value = (int)newValue;  
                }      
			}
		}

        /// <summary>The current output value.</summary>
        /// <returns>The output int value, as a float.</returns>
        public float GetCurrentOutputValue()
		{
			return outInt.Value;
		}
	}

}
