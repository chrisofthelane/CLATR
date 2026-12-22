// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Converts an int to a float once per update, through a scaled value filter. Values that the filter blocks leave the output unchanged.
	/// </summary>
	[AddComponentMenu("CLATR/Modulation/Int to Float Processing")]   
	public class IntToFloatProcessing : MonoBehaviour
    {
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>The int to read.</summary>
		[SerializeField]
		private IntReference inInt;
              
		/// <summary>The float to write.</summary>
		[SerializeField]
		private FloatReference outFloat;

		[SerializeField] private ScaledValueFilter valueScaler;

        /// <summary>
        /// Which update cycle to grab new values during.
        /// </summary>
		public UpdateRate updateRate;
        
        void Update()
		{
			if (updateRate == UpdateRate.Update)
			{
				float newFloatValue = (float)inInt.Value;
				if(valueScaler.ProcessInput(ref newFloatValue))
				{
					//Only evaluates if the new value passed the input filter
					outFloat.Value = newFloatValue;	
				}            
			}
        }

		void FixedUpdate()
		{
			if (updateRate == UpdateRate.FixedUpdate)
			{
				float newFloatValue = (float)inInt.Value;
                if (valueScaler.ProcessInput(ref newFloatValue))
                {
                    //Only evaluates if the new value passed the input filter
                    outFloat.Value = newFloatValue;
                }
			}
		}

        /// <summary>The current output value.</summary>
        /// <returns>The output float value.</returns>
        public float GetCurrentOutputValue()
		{
			return outFloat.Value;
		}
	}

}
