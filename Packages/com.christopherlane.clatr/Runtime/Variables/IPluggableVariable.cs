// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Something that holds a value which can be read and written, such as a variable asset or a processor component.
	/// </summary>
	/// <typeparam name="T">The value type.</typeparam>
	public interface IPluggableVariable<T>
	{
		/// <summary>The value.</summary>
		T Value
		{
			get;
			set;
		}
	}
}