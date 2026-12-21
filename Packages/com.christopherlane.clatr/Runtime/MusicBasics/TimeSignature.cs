// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public class TimeSignature
	{

		// The different values. Each has a unique id.
		public static readonly TimeSignature FOURFOUR = new TimeSignature(0, 4, 4, "4/4");
		public static readonly TimeSignature THREEFOUR = new TimeSignature(1, 3, 4, "3/4");
		public static readonly TimeSignature TWOFOUR = new TimeSignature(2, 2, 4, "2/4");
		public static readonly TimeSignature FIVEFOUR = new TimeSignature(3, 5, 4, "5/4");
		public static readonly TimeSignature SIXEIGHT = new TimeSignature(4, 6, 8, "6/8");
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

		public int Id { get { return id; } }
		public int Upper { get { return upper; } }
		public int Lower { get { return lower; } }
		public string Label { get { return label; } }
	}
}