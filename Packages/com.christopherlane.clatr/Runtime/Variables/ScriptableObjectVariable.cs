// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Base class for variable assets: a value stored in a ScriptableObject, so several components and scenes can share it.
	/// </summary>
	/// <typeparam name="T">The value type.</typeparam>
	public abstract class ScriptableObjectVariable <T> : ScriptableObject, IPluggableVariable<T>
	{
		/// <summary>The stored value.</summary>
		public virtual T Value
        {
            get;
            set;
        }
	}
}