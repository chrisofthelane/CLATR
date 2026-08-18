// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Ties two FloatProcessors together, so the output of one is further processed by the input of another.
    /// </summary>
	[AddComponentMenu("CLATR/Modulation/Float to Float Processor")]
	public class FloatToFloatProcessing : FloatProcessor
    {
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
        /// The in float source.
        /// </summary>
		[SerializeField]
		private FloatReference inFloat;
        
        /// <summary>
        /// The out float source.
        /// </summary>
		[SerializeField]
		private FloatReference outFloat;

        /// <summary>
        /// Which update cycle to grab new values during.
        /// </summary>
		public UpdateRate updateRate;
        
		public override void SetFloatProcessorInput(float input)
		{
			inFloat.Value = input;
		}
        
		public override float GetFloatProcessorOutput()
		{
			return outFloat.Value;
		}

        void Update()
		{
			if (updateRate == UpdateRate.Update)
			{
				outFloat.Value = inFloat.Value;
			}
        }

		void FixedUpdate()
		{
			if (updateRate == UpdateRate.FixedUpdate)
			{
				outFloat.Value = inFloat.Value;
			}
		}

		public float GetCurrentOutputValue()
        {
            return outFloat.Value;
        }
	}

}
