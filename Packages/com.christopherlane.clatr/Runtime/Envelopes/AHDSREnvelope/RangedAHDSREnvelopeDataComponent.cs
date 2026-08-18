// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[AddComponentMenu("CLATR/Envelopes/Ranged AHDSR Envelope Data Component")]
	public class RangedAHDSREnvelopeDataComponent : AHDSREnvelopeDataComponent
	{
		[SerializeField]
		private RangedAHDSREnvelopeData rangedAHDSREnvelopeData;

		private void Awake()
		{
			rangedAHDSREnvelopeData.SetBaseEnvelopeData(base.envelopeData);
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