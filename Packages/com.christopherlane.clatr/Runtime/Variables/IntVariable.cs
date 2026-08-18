// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[CreateAssetMenu(fileName = "New Basic Int Variable", menuName = "CLATR/Variables/Basic Int Variable", order = 3)]
	[System.Serializable]
	public class IntVariable : ScriptableObjectVariable<int>
	{
		[SerializeField]
		protected int intValue;
		public override int Value 
		{ 
			get
			{
				return intValue; 
			}
			set
			{
				intValue = value;
			}
		}
	}
}