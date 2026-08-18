// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[CreateAssetMenu(fileName = "New AHDSR Envelope Data", menuName = "CLATR/Envelopes/AHDSR Envelope Data", order = 2)]
	public class AHDSREnvelopeDataAsset: ScriptableObject, IAHDSREnvelopeData
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific asset is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
        /// The settings data for this envelope.
        /// </summary>
        public AHDSREnvelopeData envelopeData;

		public virtual float Peak()
        {
            return envelopeData.Peak;
        }

        public virtual float Attack()
        {
            return envelopeData.Attack;
        }

        public virtual float Decay()
        {
            return envelopeData.Decay;
        }

        public virtual float Hold()
        {
            return envelopeData.Hold;
        }

        public virtual float Sustain()
        {
            return envelopeData.Sustain;
        }

        public virtual float Release()
        {
            return envelopeData.Release;
        }

        public virtual float MaxValue()
		{
			return envelopeData.Peak;
		}

        public AnimationCurve AttackCurve()
        {
            return envelopeData.AttackCurve;
        }

        public AnimationCurve DecayCurve()
        {
            return envelopeData.DecayCurve;
        }

        public AnimationCurve ReleaseCurve()
        {
            return envelopeData.ReleaseCurve;
        }

        /// <summary>
        /// <para>Does nothing for simple cases like this base class. </para>      
        /// <para>Some envelopes may change over time, or use this function to re-roll random values.</para>
        /// </summary>
        public virtual void UpdateValues()
        {
            //Does nothing for simple cases
        }

        public virtual bool SettingsDirtied()
        {
            return envelopeData.SettingsDirty();
        }

        public virtual AHDSREnvelopeData.EnvelopeStartMode StartMode()
        {
            return envelopeData.startMode;
        }

        public virtual void UndirtySettings()
        {
            envelopeData.SetSettingsDirty(false);
        }

        public virtual void DirtySettings()
        {
            envelopeData.SetSettingsDirty(true);
        }
    }
}
