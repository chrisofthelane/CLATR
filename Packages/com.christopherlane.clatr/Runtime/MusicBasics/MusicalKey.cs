// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    public class MusicalKey
    {
        // The different values
        public static readonly MusicalKey A = new MusicalKey(0, "A");
        public static readonly MusicalKey BFLAT = new MusicalKey(1, "Bb");
        public static readonly MusicalKey B = new MusicalKey(2, "B");
        public static readonly MusicalKey C = new MusicalKey(3, "C");
        public static readonly MusicalKey DFLAT = new MusicalKey(4, "Db");
        public static readonly MusicalKey D = new MusicalKey(5, "D");
        public static readonly MusicalKey EFLAT = new MusicalKey(6, "Eb");
        public static readonly MusicalKey E = new MusicalKey(7, "E");
        public static readonly MusicalKey F = new MusicalKey(8, "F");
        public static readonly MusicalKey GFLAT = new MusicalKey(9, "Gb");
        public static readonly MusicalKey G = new MusicalKey(10, "G");
        public static readonly MusicalKey AFLAT = new MusicalKey(11, "Ab");
  
        private readonly int id;
        private readonly string label;

        public MusicalKey(int id, string label)
        {
            this.id = id;
            this.label = label;
        }

        public int Id { get { return id; } }
        public string Label { get { return label; } }

		public static IEnumerable<MusicalKey> List()
		{
			return new[] { A, BFLAT, B, C, DFLAT, D, EFLAT, E, F, GFLAT, G, AFLAT};
		}
    }
}