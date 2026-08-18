// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[CreateAssetMenu(fileName = "New Ranged AHDSR Envelope Data", menuName = "CLATR/Envelopes/Ranged AHDSR Envelope Data", order = 3)]
	public class RangedAHDSREnvelopeDataAsset : AHDSREnvelopeDataAsset
	{
		public RangedAHDSREnvelopeData rangedAHDSREnvelopeData;

		private void OnEnable()
		{
			rangedAHDSREnvelopeData.SetBaseEnvelopeData(envelopeData);
		}

		/// <summary>
        /// <para>Gets new values in each range, based on either Range Position or Random. </para>      
        /// </summary>
        public override void UpdateValues()
        {
            rangedAHDSREnvelopeData.RerollRandomValues();
        }

		public override float MaxValue()
        {
			return rangedAHDSREnvelopeData.MaxValue();
        }
	}
}