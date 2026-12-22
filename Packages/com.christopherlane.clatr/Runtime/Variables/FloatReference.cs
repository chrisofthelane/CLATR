// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A float value that can come from a local value, a shared <see cref="FloatVariable"/> asset, or a <see cref="FloatProcessor"/> component, chosen in the Inspector. Lets components share and chain values without code.
	/// </summary>
	[System.Serializable]
	public class FloatReference : IPluggableVariable<float>
    {
		/// <summary>Handler for <see cref="OnValueChanged"/>.</summary>
		public delegate void ValueChanged();
        /// <summary>
        /// Raised after <see cref="Value"/> is written through this reference. Changes made to the variable or processor directly do not raise it.
        /// </summary>
        public event ValueChanged OnValueChanged;

		/// <summary>Where the value comes from.</summary>
		public FloatReferenceSelection floatReferenceSelection;      

		[SerializeField]
		private FloatProcessor floatProcessor;

		[SerializeField]
		private FloatVariable floatVariable;

		[SerializeField]
		private float localFloat;

		/// <summary>
		/// The value. Reading gets the local value, the variable's value or the processor's output; writing sets the local value, the variable's value or the processor's input.
		/// </summary>
		public float Value
		{
			get
			{
				switch (floatReferenceSelection)
				{
					case FloatReferenceSelection.LocalFloat:
						return localFloat;
					case FloatReferenceSelection.FloatVariableAsset:
						return floatVariable.Value;
					case FloatReferenceSelection.FloatProcessor:
						return floatProcessor.GetFloatProcessorOutput();
					default:
						return localFloat;
				}
			}

			set
			{
				switch (floatReferenceSelection)
                {
                    case FloatReferenceSelection.LocalFloat:
						localFloat = value;
						break;
                    case FloatReferenceSelection.FloatVariableAsset:
						floatVariable.Value = value;
						break;
                    case FloatReferenceSelection.FloatProcessor:
						floatProcessor.SetFloatProcessorInput(value);
						break;
                }
				if (OnValueChanged != null)
				{
					OnValueChanged();
				}
			}
		}

		/// <summary>Sets the processor used when the selection is FloatProcessor.</summary>
		/// <param name="newFloatProcessor">The processor.</param>
		public void SetFloatProcessor(FloatProcessor newFloatProcessor)
        {
            floatProcessor = newFloatProcessor;
        }

		/// <summary>Sets the variable asset used when the selection is FloatVariableAsset.</summary>
		/// <param name="newFloatVariable">The variable asset.</param>
		public void SetFloatVariable(FloatVariable newFloatVariable)
		{
			floatVariable = newFloatVariable;
		}
    }

}
