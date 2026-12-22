// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CLATR
{
	/// <summary>
	/// Min/max ranges for each envelope setting. Each time the envelope starts, a value is picked within every range, either at random or from a range position (0-1), and written into the base envelope settings.
	/// </summary>
	[System.Serializable]
	public class RangedAHDSREnvelopeData
	{            
		private AHDSREnvelopeData envelopeData;

		[SerializeField]
		[Range(0f, 1f)]
        private float peakMin = 1.0f;
        [SerializeField]
		[Range(0f, 1f)]
        private float peakMax = 1.0f;
        [SerializeField]
        private float attackMin;
        [SerializeField]
        private float attackMax;
		[SerializeField]
        private float holdMin;
        [SerializeField]
        private float holdMax;
        [SerializeField]
        private float decayMin;
        [SerializeField]
        private float decayMax;
        [SerializeField]
		[Range(0f, 1f)]
        private float sustainMin = 1.0f;
        [SerializeField]
		[Range(0f, 1f)]
        private float sustainMax = 1.0f;
        [SerializeField]
        private float releaseMin;
        [SerializeField]
        private float releaseMax;

        /// <summary>How a value is picked within each range.</summary>
        public enum RangeSelectionMode
        {
            /// <summary>A random value in each range.</summary>
            Random,
            /// <summary>
            /// The value at <see cref="rangePosition"/> (0 = min, 1 = max) in each range. Each setting can be inverted.
            /// </summary>
            RangePosition
        }

        [SerializeField]
        private RangeSelectionMode rangeSelectionMode;
        [SerializeField]
        private bool invertPeak;
        [SerializeField]
        private bool invertAttack;
		[SerializeField]
        private bool invertHold;
        [SerializeField]
        private bool invertDecay;
        [SerializeField]
        private bool invertSustain;
        [SerializeField]
        private bool invertRelease;

        /// <summary>
        /// Where in each range to pick values (0 = min, 1 = max) when the selection mode is RangePosition. Clamped to 0-1.
        /// </summary>
        public FloatReference rangePosition;

        /// <summary>The highest peak these ranges can produce.</summary>
        /// <returns>The top of the peak range.</returns>
        public float MaxValue()
		{
			return peakMax;
		}

		/// <summary>
		/// Sets the envelope settings that picked values are written into. The owning asset or component calls this.
		/// </summary>
		/// <param name="envelopeDataToUse">The settings to write into. Until it is set, <see cref="RerollRandomValues"/> does nothing.</param>
		public void SetBaseEnvelopeData(AHDSREnvelopeData envelopeDataToUse)
		{
			envelopeData = envelopeDataToUse;
		}

		/// <summary>
		/// Picks new values within every range (at random, or from the range position) and writes them into the base envelope settings. Envelopes call this on every start, through <see cref="IAHDSREnvelopeData.UpdateValues"/>.
		/// </summary>
		public void RerollRandomValues()
        {
            //Nothing to write into yet (SetBaseEnvelopeData not called).
            if (envelopeData == null) return;
            switch (rangeSelectionMode)
            {
                case RangeSelectionMode.RangePosition:
					UpdateByRangePosition();
                    break;
                case RangeSelectionMode.Random:
					UpdateRandom();
                    break;
            }
        }

		private void UpdateRandom()
        {
	        //Resolve random ranges to update current settings.
			envelopeData.Peak = Random.Range(peakMin, peakMax);
			envelopeData.Attack = Random.Range(attackMin, attackMax);
			envelopeData.Hold = Random.Range(holdMin, holdMax);
			envelopeData.Decay = Random.Range(decayMin, decayMax);
			envelopeData.Sustain = Random.Range(sustainMin, sustainMax);
			envelopeData.Release = Random.Range(releaseMin, releaseMax);
        }

		private void UpdateByRangePosition()
        {
            float clampedRangePos = Mathf.Clamp01(rangePosition.Value);

            //Resolve ranges based on current rangeValue.
            if (invertPeak)
            {
				envelopeData.Peak = Mathf.Lerp(peakMax, peakMin, clampedRangePos);
            }
            else
            {
				envelopeData.Peak = Mathf.Lerp(peakMin, peakMax, clampedRangePos);
            }

            if (invertAttack)
            {
				envelopeData.Attack = Mathf.Lerp(attackMax, attackMin, clampedRangePos);
            }
            else
            {
				envelopeData.Attack = Mathf.Lerp(attackMin, attackMax, clampedRangePos);
            }

			if (invertHold)
            {
				envelopeData.Hold = Mathf.Lerp(holdMax, holdMin, clampedRangePos);
            }
            else
            {
				envelopeData.Hold = Mathf.Lerp(holdMin, holdMax, clampedRangePos);
            }

            if (invertDecay)
            {
				envelopeData.Decay = Mathf.Lerp(decayMax, decayMin, clampedRangePos);
            }
            else
            {
				envelopeData.Decay = Mathf.Lerp(decayMin, decayMax, clampedRangePos);
            }

            if (invertSustain)
            {
				envelopeData.Sustain = Mathf.Lerp(sustainMax, sustainMin, clampedRangePos);
            }
            else
            {
				envelopeData.Sustain = Mathf.Lerp(sustainMin, sustainMax, clampedRangePos);
            }

            if (invertRelease)
            {
				envelopeData.Release = Mathf.Lerp(releaseMax, releaseMin, clampedRangePos);
            }
            else
            {
				envelopeData.Release = Mathf.Lerp(releaseMin, releaseMax, clampedRangePos);
            }
        }
	}
}