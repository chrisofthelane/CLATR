// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[System.Serializable]
	public class FloatReference : IPluggableVariable<float>
    {
		public delegate void ValueChanged();
        /// <summary>
        /// Event that is raised when the value is changed.
        /// </summary>
        public event ValueChanged OnValueChanged;

		public FloatReferenceSelection floatReferenceSelection;      

		[SerializeField]
		private FloatProcessor floatProcessor;

		[SerializeField]
		private FloatVariable floatVariable;

		[SerializeField]
		private float localFloat;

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

		public void SetFloatProcessor(FloatProcessor newFloatProcessor)
        {
            floatProcessor = newFloatProcessor;
        }

		public void SetFloatVariable(FloatVariable newFloatVariable)
		{
			floatVariable = newFloatVariable;
		}
    }

}
