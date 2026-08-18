// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[CreateAssetMenu(fileName = "New Ranged Int Variable", menuName = "CLATR/Variables/Ranged Int Variable", order = 3)]
	[System.Serializable]
	public class RangedIntVariable : ScriptableObjectVariable<int>
	{
		[SerializeField]
		private int clampedValue;      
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