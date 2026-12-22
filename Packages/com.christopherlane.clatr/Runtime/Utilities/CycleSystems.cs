// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>How a cycler picks the next index, for example which sample of a zone plays next.</summary>
	public enum CycleMode
	{
		/// <summary>Steps through the items in order, then starts again from the first.</summary>
		Cycle,
		/// <summary>
		/// Plays every item once in a random order before reshuffling. The last item of one round is never the first of the next, so no item plays twice in a row.
		/// </summary>
		Shuffle,
		/// <summary>Picks a random item each time. The same item can repeat.</summary>
		Random,
		/// <summary>
		/// Steps up through the items, then back down, without repeating the item at either end (0, 1, 2, 1, 0, 1, ...).
		/// </summary>
		UpAndDown
	}

	/// <summary>Creates the <see cref="ICycleable{T}"/> that matches a <see cref="CycleMode"/>.</summary>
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

	/// <summary>Picks a sequence of indices into a collection, following a <see cref="CycleMode"/>.</summary>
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

		/// <summary>Forces the value that the next <see cref="GetNext"/> call returns.</summary>
		/// <param name="index">The index to return next, from 0 to count - 1. An out-of-range index makes the ordered cyclers restart at 0; the random and shuffle cyclers ignore it.</param>
		void SetNextIndex(int index);
	}

	/// <summary>
	/// Returns 0, 1, 2 ... count - 1, then starts again at 0. Used for <see cref="CycleMode.Cycle"/>.
	/// </summary>
	public class IntLinearCycle : ICycleable<int>
	{
		int numItems;
		int currentValue;

		/// <inheritdoc/>
		public void Init(int count)
		{
			numItems = count;
			currentValue = 0;
		}

		/// <inheritdoc/>
		public void Reset()
		{
			currentValue = 0;
		}

		/// <inheritdoc/>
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

        /// <inheritdoc/>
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

	/// <summary>
	/// Steps up to the last index and back down to 0, without repeating the end items (0, 1, 2, 1, 0, 1, ...). Used for <see cref="CycleMode.UpAndDown"/>.
	/// </summary>
	public class IntUpAndDownCycle : ICycleable<int>
	{
		int numItems;
		int currentValue;
		int increment = 1;

		/// <inheritdoc/>
		public void Init(int count)
		{
			numItems = count;
			currentValue = 0;
		}

		/// <inheritdoc/>
		public void Reset()
		{
			currentValue = 0;
		}

		/// <inheritdoc/>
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

		/// <inheritdoc/>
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

	/// <summary>
	/// Returns a random index each time; repeats are possible. Used for <see cref="CycleMode.Random"/>.
	/// </summary>
	public class IntRandomCycle : ICycleable<int>
	{
		int numItems;

		int manualOverrideValue;
		bool useOverride;

		/// <inheritdoc/>
		public void Init(int count)
		{
			numItems = count;
		}

		/// <inheritdoc/>
		public void Reset()
		{
			//nothing needed
		}

		/// <inheritdoc/>
		public int GetNext()
		{
			if (useOverride)
			{
				useOverride = false;
				return manualOverrideValue;
			}
			return numItems > 0 ? Random.Range(0, numItems) : 0;
		}

		/// <inheritdoc/>
		public void SetNextIndex(int index)
		{
			if (index >= 0 && numItems > index)
			{
				manualOverrideValue = index;
				useOverride = true;
			}
		}
	}

	/// <summary>
	/// Deals every index once in a shuffled order, then reshuffles, never repeating an index across the reshuffle. Used for <see cref="CycleMode.Shuffle"/>.
	/// </summary>
	public class IntShuffleCycle : ICycleable<int>
	{                  
		int numItems;
        
		List<int> bag = new List<int>();

		int manualOverrideValue;
        bool useOverride;

		/// <inheritdoc/>
		public void Init(int count)
		{
			numItems = count;
			RefillContents();
		}

		/// <inheritdoc/>
		public void Reset()
		{
			RefillContents();
		}

		/// <inheritdoc/>
		public int GetNext()
		{
			if (useOverride)
            {
                useOverride = false;
                return manualOverrideValue;
            }
			return PullItem();
		}

		/// <inheritdoc/>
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

