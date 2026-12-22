// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A shared float value stored in an asset. Create one from Assets > Create > CLATR > Variables, then point FloatReferences at it.
	/// </summary>
	[CreateAssetMenu(fileName = "New Basic Float Variable", menuName = "CLATR/Variables/Basic Float Variable", order = 3)]
	[System.Serializable]
	public class FloatVariable : ScriptableObjectVariable<float>
	{
		/// <summary>Backing field for <see cref="Value"/>.</summary>
		[SerializeField]
		protected float floatValue;
		/// <summary>The stored value.</summary>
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