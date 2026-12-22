// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A component holding AHDSR envelope settings, for envelopes that need their own settings on a GameObject.
	/// </summary>
	[AddComponentMenu("CLATR/Envelopes/AHDSR Envelope Data Component")]
	public class AHDSREnvelopeDataComponent : MonoBehaviour, IAHDSREnvelopeData
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		 /// <summary>
        /// The settings data for this envelope.
        /// </summary>
		public AHDSREnvelopeData envelopeData;

        /// <inheritdoc/>
        public virtual float Peak()
		{
			return envelopeData.Peak;
		}

		/// <inheritdoc/>
		public virtual float Attack()
		{
			return envelopeData.Attack;
		}

		/// <inheritdoc/>
		public virtual float Decay()
		{
			return envelopeData.Decay;
		}

		/// <inheritdoc/>
		public virtual float Hold()
		{
			return envelopeData.Hold;
		}

		/// <inheritdoc/>
		public virtual float Sustain()
        {
            return envelopeData.Sustain;
        }

		/// <inheritdoc/>
		public virtual float Release()
		{
			return envelopeData.Release;
		}

		/// <inheritdoc/>
		public virtual float MaxValue()
        {
            return envelopeData.Peak;
        }

		/// <inheritdoc/>
		public AnimationCurve AttackCurve()
		{
			return envelopeData.AttackCurve;
		}

		/// <inheritdoc/>
		public AnimationCurve DecayCurve()
		{
			return envelopeData.DecayCurve;
		}

		/// <inheritdoc/>
		public AnimationCurve ReleaseCurve()
		{
			return envelopeData.ReleaseCurve;
		}

		/// <inheritdoc/>
		public virtual void UpdateValues()
		{
			//Does nothing for simple cases
		}

		/// <inheritdoc/>
		public virtual bool SettingsDirtied()
		{
			return envelopeData.SettingsDirty();
		}

		/// <inheritdoc/>
		public virtual AHDSREnvelopeData.EnvelopeStartMode StartMode()
		{
			return envelopeData.startMode;
		}

		/// <inheritdoc/>
		public virtual void UndirtySettings()
		{
			envelopeData.SetSettingsDirty(false);
		}

        /// <inheritdoc/>
        public virtual void DirtySettings()
        {
            envelopeData.SetSettingsDirty(true);
        }
    }
}
