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
	/// An envelope settings asset whose values are picked from ranges each time an envelope starts. Note: envelopes sharing the asset share its most recent pick.
	/// </summary>
	[CreateAssetMenu(fileName = "New Ranged AHDSR Envelope Data", menuName = "CLATR/Envelopes/Ranged AHDSR Envelope Data", order = 3)]
	public class RangedAHDSREnvelopeDataAsset : AHDSREnvelopeDataAsset
	{
		/// <summary>The ranges to pick envelope values from.</summary>
		public RangedAHDSREnvelopeData rangedAHDSREnvelopeData;

		private void OnEnable()
		{
			rangedAHDSREnvelopeData.SetBaseEnvelopeData(envelopeData);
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