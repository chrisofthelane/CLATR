// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A <see cref="FloatVariable"/> whose value is kept between <see cref="Min"/> and <see cref="Max"/>.
	/// </summary>
	[CreateAssetMenu(fileName = "New Ranged Float Variable", menuName = "CLATR/Variables/Ranged Float Variable", order = 3)]
	[System.Serializable]
	public class RangedFloatVariable : FloatVariable
	{
		[SerializeField]
		private float clampedValue;      
		/// <summary>The stored value. Values set from code are clamped to the range.</summary>
		public override float Value 
		{
			get
			{
				return clampedValue;		
			} 
			set
			{
				clampedValue = Mathf.Clamp(value, min, max);
			}
		}

		[SerializeField]
		private float min = 0.0f;
        /// <summary>The lowest allowed value. Raising it above the current value raises the value to match.</summary>
        public float Min
		{
			get
			{
				return min;
			}
			set
			{
				min = value;
				if (clampedValue < min)
				{
					clampedValue = min;
				}
			}
		}

		[SerializeField]
		private float max = 1.0f;
        /// <summary>The highest allowed value. Lowering it below the current value lowers the value to match.</summary>
        public float Max
        {
            get
            {
                return max;
            }
            set
            {
                max = value;
				if (clampedValue > max)
                {
					clampedValue = max;
                }
            }
        }
	}
}