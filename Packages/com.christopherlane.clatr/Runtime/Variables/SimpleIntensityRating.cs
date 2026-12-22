// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>An intensity value from 0 to 100 that remembers its previous value. Starts at 100.</summary>
    public class IntensityRating
	{
		/// <summary>Backing field for <see cref="Value"/>.</summary>
		protected int intensity = 100;
		/// <summary>Backing field for <see cref="LastValue"/>.</summary>
		protected int lastIntensity = 100;
		/// <summary>The value before the most recent change.</summary>
		public int LastValue => lastIntensity;
		/// <summary>The intensity, 0 to 100. Values set are clamped.</summary>
		public virtual int Value 
		{ 
			get 
			{
				return intensity;
			}
			set
			{
				lastIntensity = intensity;
                intensity = Mathf.Clamp(value, 0, 100);
			}
		}      
	}
}