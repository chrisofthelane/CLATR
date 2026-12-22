// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>A musical time signature. Use the static values, such as <see cref="FOURFOUR"/>.</summary>
	public class TimeSignature
	{

		// The different values. Each has a unique id.
		/// <summary>4/4 time.</summary>
		public static readonly TimeSignature FOURFOUR = new TimeSignature(0, 4, 4, "4/4");
		/// <summary>3/4 time.</summary>
		public static readonly TimeSignature THREEFOUR = new TimeSignature(1, 3, 4, "3/4");
		/// <summary>2/4 time.</summary>
		public static readonly TimeSignature TWOFOUR = new TimeSignature(2, 2, 4, "2/4");
		/// <summary>5/4 time.</summary>
		public static readonly TimeSignature FIVEFOUR = new TimeSignature(3, 5, 4, "5/4");
		/// <summary>6/8 time.</summary>
		public static readonly TimeSignature SIXEIGHT = new TimeSignature(4, 6, 8, "6/8");
		/// <summary>7/8 time.</summary>
		public static readonly TimeSignature SEVENEIGHT = new TimeSignature(5, 7, 8, "7/8");

		// Use readonly to maintain immutability
		private readonly int id;
		private readonly int upper; // The "3" in "3/4"
		private readonly int lower; // The "4" in "3/4"
		private readonly string label; // Readable name for dropdowns/etc.

		// We use a private constructor because this should not be instantiated
		// anywhere else.
		private TimeSignature(int id, int upper, int lower, string label)
		{
			this.id = id;
			this.upper = upper;
			this.lower = lower;
			this.label = label;
		}

		/// <summary>A unique number for this time signature.</summary>
		public int Id { get { return id; } }
		/// <summary>The upper number: beats per measure (the 3 in 3/4).</summary>
		public int Upper { get { return upper; } }
		/// <summary>The lower number: the note value of one beat (the 4 in 3/4).</summary>
		public int Lower { get { return lower; } }
		/// <summary>Display name, for example "3/4".</summary>
		public string Label { get { return label; } }
	}
}