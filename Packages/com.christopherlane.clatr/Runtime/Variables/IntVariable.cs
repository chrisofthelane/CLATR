// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A shared int value stored in an asset. Create one from Assets > Create > CLATR > Variables, then point IntReferences at it.
	/// </summary>
	[CreateAssetMenu(fileName = "New Basic Int Variable", menuName = "CLATR/Variables/Basic Int Variable", order = 3)]
	[System.Serializable]
	public class IntVariable : ScriptableObjectVariable<int>
	{
		/// <summary>Backing field for <see cref="Value"/>.</summary>
		[SerializeField]
		protected int intValue;
		/// <summary>The stored value.</summary>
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