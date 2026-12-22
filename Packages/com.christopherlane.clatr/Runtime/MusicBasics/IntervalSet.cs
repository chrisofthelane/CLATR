// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A named list of musical intervals, in semitones, such as the notes of a scale or chord. Used to pick musical pitches, for example by <see cref="MusicalPitchModulator"/> and <see cref="SharedIntervalSet"/>.
	/// </summary>
	[CreateAssetMenu(fileName = "New IntervalSet", menuName = "CLATR/MusicBasics/Interval Set", order = 3)]
	[System.Serializable]
	public class IntervalSet : ScriptableObject
	{
		/// <summary>Backing field for <see cref="Label"/>.</summary>
		[SerializeField] protected string label;
		/// <summary>Backing field for <see cref="Intervals"/>.</summary>
		[SerializeField] protected List<int> intervals;
		/// <summary>Backing field for <see cref="Transposition"/>.</summary>
		[SerializeField] protected int transposition;

		/// <summary>The intervals, in semitones from the root.</summary>
		public List<int> Intervals { get { return intervals; } }
		/// <summary>Display name of the set.</summary>
		public string Label { get { return label; } }
		/// <summary>Semitones added to every interval when it is used.</summary>
		public int Transposition { get { return transposition; } }

		/// <summary>
		/// Parses intervals from text such as "0 4 7". Values that are not whole numbers are skipped with a warning.
		/// </summary>
		/// <param name="intervalsString">Whole numbers separated by spaces or tabs.</param>
		/// <returns>The intervals. Contains just 0 if the text holds no valid numbers.</returns>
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