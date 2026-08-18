// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public abstract class ScriptableObjectVariable <T> : ScriptableObject, IPluggableVariable<T>
	{
		public virtual T Value
        {
            get;
            set;
        }
	}
}