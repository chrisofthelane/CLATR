// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    public class IntensityRating
	{
		protected int intensity = 100;
		protected int lastIntensity = 100;
		public int LastValue => lastIntensity;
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