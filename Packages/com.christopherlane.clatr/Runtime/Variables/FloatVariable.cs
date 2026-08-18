// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[CreateAssetMenu(fileName = "New Basic Float Variable", menuName = "CLATR/Variables/Basic Float Variable", order = 3)]
	[System.Serializable]
	public class FloatVariable : ScriptableObjectVariable<float>
	{
		[SerializeField]
		protected float floatValue;
		public override float Value 
		{ 
			get
			{
				return floatValue; 
			}
			set
			{
				floatValue = value;
			}
		}
	}
}