// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	public enum CycleMode
	{
		Cycle,
		Shuffle,
		Random,
		UpAndDown
	}

	public static class CycleModeFactory
	{
		/// <summary>
		/// Creates an int cycle of a given CycleMode.
        /// </summary>
        /// <returns>The created int cycle.</returns>
        /// <param name="mode">Mode.</param>
		public static ICycleable<int> CreateIntCycle(CycleMode mode)
		{
			switch (mode)
			{
				case CycleMode.Cycle:
					return new IntLinearCycle();
				case CycleMode.Random:
					return new IntRandomCycle();
				case CycleMode.Shuffle:
					return new IntShuffleCycle();
				case CycleMode.UpAndDown:
					return new IntUpAndDownCycle();
				default:
					return new IntLinearCycle();
			}
		}
	}

	public interface ICycleable<T>
	{
		/// <summary>
        /// Initialize the cycler's values.
        /// </summary>
        /// <param name="count">The range of this cycler</param>
		void Init(int count);

        /// <summary>
        /// Reset the count of this cycler to the beginning.
        /// </summary>
		void Reset();

        /// <summary>
        /// Gets the next value from the cycler.
        /// </summary>
        /// <returns>The value. With a count of 0, every cycler returns 0, so callers must not index an empty collection with it.</returns>
		T GetNext();

		void SetNextIndex(int index);
	}

	public class IntLinearCycle : ICycleable<int>
	{
		int numItems;
		int currentValue;

		public void Init(int count)
		{
			numItems = count;
			currentValue = 0;
		}

		public void Reset()
		{
			currentValue = 0;
		}

		public int GetNext()
		{
			int valueToReturn = currentValue;
			currentValue++;
			if (currentValue >= numItems)
			{
				currentValue = 0;
			}

			return valueToReturn;
		}

        public void SetNextIndex(int index)
		{
			if (index >= 0 && numItems > index)
			{
				currentValue = index;
			}
			else
			{
				currentValue = 0;
			}
		}
	}

	public class IntUpAndDownCycle : ICycleable<int>
	{
		int numItems;
		int currentValue;
		int increment = 1;

		public void Init(int count)
		{
			numItems = count;
			currentValue = 0;
		}

		public void Reset()
		{
			currentValue = 0;
		}

		public int GetNext()
		{
			if (numItems <= 1)
			{
				return 0;
			}
            
			// If more than one item in count, we can do the up/down math.
			int valueToReturn = currentValue;
			currentValue += increment;
			if (currentValue >= numItems)
			{
				currentValue = valueToReturn - 1;
				increment = -1;
			}
			else if (currentValue < 0)
			{
				currentValue = 1;
				increment = 1;
			}

			return valueToReturn;
		}

		public void SetNextIndex(int index)
		{
			if (index >= 0 && numItems > index)
			{
				currentValue = index;
			}
			else
			{
				currentValue = 0;
			}
		}
	}

	public class IntRandomCycle : ICycleable<int>
	{
		int numItems;

		int manualOverrideValue;
		bool useOverride;

		public void Init(int count)
		{
			numItems = count;
		}

		public void Reset()
		{
			//nothing needed
		}

		public int GetNext()
		{
			if (useOverride)
			{
				useOverride = false;
				return manualOverrideValue;
			}
			return numItems > 0 ? Random.Range(0, numItems) : 0;
		}

		public void SetNextIndex(int index)
		{
			if (index >= 0 && numItems > index)
			{
				manualOverrideValue = index;
				useOverride = true;
			}
		}
	}

	public class IntShuffleCycle : ICycleable<int>
	{                  
		int numItems;
        
		List<int> bag = new List<int>();

		int manualOverrideValue;
        bool useOverride;

		public void Init(int count)
		{
			numItems = count;
			RefillContents();
		}

		public void Reset()
		{
			RefillContents();
		}

		public int GetNext()
		{
			if (useOverride)
            {
                useOverride = false;
                return manualOverrideValue;
            }
			return PullItem();
		}

		public void SetNextIndex(int index)
		{
			if (index >= 0 && numItems > index)
			{
				manualOverrideValue = index;
				useOverride = true;
			}
		}      

		int PullItem()
		{
			//Nothing to shuffle (count of 0).
			if (bag.Count == 0) return 0;

			int chosenValue = bag[bag.Count - 1];
			bag.RemoveAt(bag.Count - 1);

			if (bag.Count == 0)
			{
				RefillContents();
				if (bag[bag.Count - 1] == chosenValue)
				{
					//avoids repeats by swapping first and last items if a repeat would have occurred
					bag[bag.Count - 1] = bag[0];
					bag[0] = chosenValue;
				}
			}
			return chosenValue;
		}

		void RefillContents()
		{
			bag.Clear();
			for (int i = 0; i < numItems; ++i)
			{
				bag.Add(i);
			}

			//Fisher-Yates shuffle - linear, with no rejection sampling or Contains() scans.
			for (int i = bag.Count - 1; i > 0; --i)
			{
				int swapIndex = Random.Range(0, i + 1);
				int temp = bag[i];
				bag[i] = bag[swapIndex];
				bag[swapIndex] = temp;
			}
		}
	}
}

