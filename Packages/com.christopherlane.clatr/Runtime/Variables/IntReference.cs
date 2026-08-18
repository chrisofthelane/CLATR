// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[System.Serializable]
	public class IntReference : IPluggableVariable<int>
    {
		public delegate void ValueChanged();
        /// <summary>
        /// Event that is raised when the value is changed.
        /// </summary>
        public event ValueChanged OnValueChanged;

		public IntReferenceSelection intReferenceSelection;
                    
		[SerializeField]
        private IntProcessor intProcessor;

		[SerializeField]
		private IntVariable intVariable;

		[SerializeField]
		private int localInt;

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

		public void SetIntProcessor(IntProcessor newIntProcessor)
        {
            intProcessor = newIntProcessor;
        }

		public void SetIntVariable(IntVariable newIntVariable)
		{
			intVariable = newIntVariable;
		}
    }

}
