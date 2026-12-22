// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// An int value that can come from a local value, a shared <see cref="IntVariable"/> asset, or a <see cref="IntProcessor"/> component, chosen in the Inspector. Lets components share and chain values without code.
	/// </summary>
	[System.Serializable]
	public class IntReference : IPluggableVariable<int>
    {
		/// <summary>Handler for <see cref="OnValueChanged"/>.</summary>
		public delegate void ValueChanged();
        /// <summary>
        /// Raised after <see cref="Value"/> is written through this reference. Changes made to the variable or processor directly do not raise it.
        /// </summary>
        public event ValueChanged OnValueChanged;

		/// <summary>Where the value comes from.</summary>
		public IntReferenceSelection intReferenceSelection;
                    
		[SerializeField]
        private IntProcessor intProcessor;

		[SerializeField]
		private IntVariable intVariable;

		[SerializeField]
		private int localInt;

		/// <summary>
		/// The value. Reading gets the local value, the variable's value or the processor's output; writing sets the local value, the variable's value or the processor's input.
		/// </summary>
		public int Value
		{
			get
			{
				switch (intReferenceSelection)
				{
					case IntReferenceSelection.LocalInt:
						return localInt;
					case IntReferenceSelection.IntVariableAsset:
						return intVariable.Value;
					case IntReferenceSelection.IntProcessor:
                        return intProcessor.GetIntProcessorOutput();
					default:
						return localInt;
				}
			}

			set
			{
				switch (intReferenceSelection)
                {
					case IntReferenceSelection.LocalInt:
						localInt = value;
						break;
					case IntReferenceSelection.IntVariableAsset:
						intVariable.Value = value;
						break;
					case IntReferenceSelection.IntProcessor:
                        intProcessor.SetIntProcessorInput(value);
                        break;
                }			
				if (OnValueChanged != null)
                {
                    OnValueChanged();
                }
			}
		}

		/// <summary>Sets the processor used when the selection is IntProcessor.</summary>
		/// <param name="newIntProcessor">The processor.</param>
		public void SetIntProcessor(IntProcessor newIntProcessor)
        {
            intProcessor = newIntProcessor;
        }

		/// <summary>Sets the variable asset used when the selection is IntVariableAsset.</summary>
		/// <param name="newIntVariable">The variable asset.</param>
		public void SetIntVariable(IntVariable newIntVariable)
		{
			intVariable = newIntVariable;
		}
    }

}
