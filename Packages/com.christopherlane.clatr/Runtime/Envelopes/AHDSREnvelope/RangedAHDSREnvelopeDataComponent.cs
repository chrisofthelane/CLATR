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
	/// An envelope settings component whose values are picked from ranges each time the envelope starts.
	/// </summary>
	[AddComponentMenu("CLATR/Envelopes/Ranged AHDSR Envelope Data Component")]
	public class RangedAHDSREnvelopeDataComponent : AHDSREnvelopeDataComponent
	{
		[SerializeField]
		private RangedAHDSREnvelopeData rangedAHDSREnvelopeData;

		private void Awake()
		{
			rangedAHDSREnvelopeData.SetBaseEnvelopeData(base.envelopeData);
		}

		/// <summary>Picks new values within each range, at random or from the range position.</summary>
		public override void UpdateValues()
        {
	        rangedAHDSREnvelopeData.RerollRandomValues();
        }

		/// <inheritdoc/>
		public override float MaxValue()
        {
            return rangedAHDSREnvelopeData.MaxValue();
        }
	}
}