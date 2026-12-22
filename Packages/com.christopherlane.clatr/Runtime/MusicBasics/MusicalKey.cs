// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>One of the 12 musical keys, numbered in semitones above A (A = 0 ... A flat = 11).</summary>
    public class MusicalKey
    {
        // The different values
        /// <summary>The key of A, 0 semitones above A.</summary>
        public static readonly MusicalKey A = new MusicalKey(0, "A");
        /// <summary>The key of B flat, 1 semitone above A.</summary>
        public static readonly MusicalKey BFLAT = new MusicalKey(1, "Bb");
        /// <summary>The key of B, 2 semitones above A.</summary>
        public static readonly MusicalKey B = new MusicalKey(2, "B");
        /// <summary>The key of C, 3 semitones above A.</summary>
        public static readonly MusicalKey C = new MusicalKey(3, "C");
        /// <summary>The key of D flat, 4 semitones above A.</summary>
        public static readonly MusicalKey DFLAT = new MusicalKey(4, "Db");
        /// <summary>The key of D, 5 semitones above A.</summary>
        public static readonly MusicalKey D = new MusicalKey(5, "D");
        /// <summary>The key of E flat, 6 semitones above A.</summary>
        public static readonly MusicalKey EFLAT = new MusicalKey(6, "Eb");
        /// <summary>The key of E, 7 semitones above A.</summary>
        public static readonly MusicalKey E = new MusicalKey(7, "E");
        /// <summary>The key of F, 8 semitones above A.</summary>
        public static readonly MusicalKey F = new MusicalKey(8, "F");
        /// <summary>The key of G flat, 9 semitones above A.</summary>
        public static readonly MusicalKey GFLAT = new MusicalKey(9, "Gb");
        /// <summary>The key of G, 10 semitones above A.</summary>
        public static readonly MusicalKey G = new MusicalKey(10, "G");
        /// <summary>The key of A flat, 11 semitones above A.</summary>
        public static readonly MusicalKey AFLAT = new MusicalKey(11, "Ab");
  
        private readonly int id;
        private readonly string label;

        /// <summary>
        /// Creates a key. Use the static keys (for example <see cref="C"/>) instead of creating new ones.
        /// </summary>
        /// <param name="id">Semitones above A, 0 to 11.</param>
        /// <param name="label">Display name, for example "Bb".</param>
        public MusicalKey(int id, string label)
        {
            this.id = id;
            this.label = label;
        }

        /// <summary>Semitones above A, 0 to 11.</summary>
        public int Id { get { return id; } }
        /// <summary>Display name, for example "Bb".</summary>
        public string Label { get { return label; } }

		/// <summary>All 12 keys, in order from A.</summary>
		/// <returns>The keys, ordered by <see cref="Id"/>.</returns>
		public static IEnumerable<MusicalKey> List()
		{
			return new[] { A, BFLAT, B, C, DFLAT, D, EFLAT, E, F, GFLAT, G, AFLAT};
		}
    }
}