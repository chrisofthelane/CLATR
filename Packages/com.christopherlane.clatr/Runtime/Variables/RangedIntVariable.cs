// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A shared int stored as an asset, whose value is kept between <see cref="Min"/> and <see cref="Max"/>.
	/// </summary>
	[CreateAssetMenu(fileName = "New Ranged Int Variable", menuName = "CLATR/Variables/Ranged Int Variable", order = 3)]
	[System.Serializable]
	public class RangedIntVariable : ScriptableObjectVariable<int>
	{
		[SerializeField]
		private int clampedValue;      
		/// <summary>The stored value. Values set from code are clamped to the range.</summary>
		public override int Value 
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
		private int min = 0;
        /// <summary>The lowest allowed value. Raising it above the current value raises the value to match.</summary>
        public int Min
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
		private int max = 100;
        /// <summary>The highest allowed value. Lowering it below the current value lowers the value to match.</summary>
        public int Max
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