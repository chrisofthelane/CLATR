// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>
	/// Analyzes the output of an AudioSource and reports the output level based on the audio sample values.
    /// </summary>
	[AddComponentMenu("CLATR/Analysis/Amplitude Tracker")]
	public class AmplitudeTracker : MonoBehaviour
	{      
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
        /// The object hosting the audio source that is the source of the amplitude tracked signal.
        /// </summary>
		public GameObject ampSourceObject;

		/// <summary>
		/// The types of amplitude tracking: pure peak or average value within an audio buffer.
        /// </summary>
		public enum AmplitudeMode 
		{
		    /// <summary>The largest absolute sample value in the buffer.</summary>
		    Peak,
            /// <summary>The mean of the absolute sample values in the buffer.</summary>
            Average
		}

		/// <summary>
		/// Whether to use peak or average amplitudes within an audio buffer.
        /// </summary>
		public AmplitudeMode amplitudeMode;
        
        /// <summary>
        /// The destination float for float values determined from the amp source.
        /// </summary>
		public FloatReference ampFloat;

		private float[] samplesToAnalyze = new float[1024];
		private AudioSource audioSource;
		private float currentAmpValue;
        
        private void Start()
        {
			audioSource = CLATRRuntimeTools.FindNearbyInstanceOfClassOnObject<AudioSource>(ampSourceObject);
        }

		// Update is called once per frame
		void Update()
		{
			if (audioSource.isPlaying)
			{
				audioSource.GetOutputData(samplesToAnalyze, 0);

				switch (amplitudeMode)
				{
					case AmplitudeMode.Average:
						{
							currentAmpValue = GetAverageAmplitude();
	                    }
						break;
					case AmplitudeMode.Peak:
						{
							currentAmpValue = GetPeakAmplitude();
	                    }
						break;
				}
			}
			else
			{
				currentAmpValue = 0.0f;
			}

			ampFloat.Value = currentAmpValue;
		}
              
        /// <summary>
        /// Gets the current amp value, using the chosen Amplitude Mode scheme (peak/average).
        /// </summary>
        /// <returns>The current amp value as a 0.0 to 1.0 float.</returns>
        public float GetCurrentAmpValue()
        {
            return currentAmpValue;
        }

		float GetPeakAmplitude()
		{
			float currentAbsSampleValue = 0.0f;
            float currentPeak = 0.0f;

            for (int i = 0; i < samplesToAnalyze.Length; ++i)
            {
                currentAbsSampleValue = Mathf.Abs(samplesToAnalyze[i]);
                if (currentAbsSampleValue > currentPeak)
                {
                    currentPeak = currentAbsSampleValue;
                }
            }

			return currentPeak;
		}

        float GetAverageAmplitude()
		{
			float sum = 0.0f;

            for (int i = 0; i < samplesToAnalyze.Length; ++i)
            {
				sum += Mathf.Abs(samplesToAnalyze[i]);
            }

			return sum / samplesToAnalyze.Length;
		}
	}
}