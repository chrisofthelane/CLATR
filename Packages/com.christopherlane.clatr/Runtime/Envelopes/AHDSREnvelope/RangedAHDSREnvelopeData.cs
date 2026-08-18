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

        public enum RangeSelectionMode
        {
            Random,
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

        public FloatReference rangePosition;

        public float MaxValue()
		{
			return peakMax;
		}

		public void SetBaseEnvelopeData(AHDSREnvelopeData envelopeDataToUse)
		{
			if (envelopeDataToUse == null) Debug.Log("no data");
				envelopeData = envelopeDataToUse;
		}

        /// <summary>
        /// <para>Evaluates new values for all entries. </para>      
        /// <para>This method should be run each time you want to refresh your random or scaled values. This could be before every StartEnvelope call, but that does not happen by default.</para>
        /// </summary>
		public void RerollRandomValues()
        {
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