// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[CreateAssetMenu(fileName = "New IntervalSet", menuName = "CLATR/MusicBasics/Interval Set", order = 3)]
	[System.Serializable]
	public class IntervalSet : ScriptableObject
	{
		[SerializeField] protected string label;
		[SerializeField] protected List<int> intervals;
		[SerializeField] protected int transposition;

		public List<int> Intervals { get { return intervals; } }
		public string Label { get { return label; } }
		public int Transposition { get { return transposition; } }

		public static List<int> ParseIntervalsString(string intervalsString)
		{
			List<int> parsedIntervals = new List<int>();

			if (string.IsNullOrWhiteSpace(intervalsString))
			{
				Debug.LogWarning("No interval string present");
				parsedIntervals.Add(0);
				return parsedIntervals;
			}

			//Split on any run of whitespace, so double, leading or trailing spaces (and tabs) don't add spurious 0 intervals.
			String[] splitStrings = intervalsString.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

			int interval;
			for (int i = 0; i < splitStrings.Length; ++i)
			{
				if (int.TryParse(splitStrings[i], out interval))
				{
					parsedIntervals.Add(interval);
				}
				else
				{
					Debug.LogWarning("Ignoring interval that is not a whole number: '" + splitStrings[i] + "'");
				}
			}

			if (parsedIntervals.Count == 0)
			{
				parsedIntervals.Add(0);
			}

			return parsedIntervals;
		}
	}
}