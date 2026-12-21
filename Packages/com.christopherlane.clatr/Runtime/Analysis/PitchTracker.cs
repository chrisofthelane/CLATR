// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Analyzes the pitch of an AudioSource.
    /// </summary>
	[AddComponentMenu("CLATR/Analysis/Pitch Tracker")]
	public class PitchTracker : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
        /// The object hosting the audio source that is the source of the pitch tracked signal.
        /// </summary>
		public GameObject pitchSourceObject;

		/// <summary>
        /// The Float Reference to send the analyzed pitch values to.
        /// </summary>
		public FloatReference pitchFloatReference;
              
              
		[SerializeField]
        /// <summary>
        /// The lowest frequency the pitch tracker should listen for.
        /// </summary>
		private float lowestListeningFrequency;

		[SerializeField]
		/// <summary>
        /// The highest frequency the pitch tracker should listen for.
        /// </summary>
		private float highestListeningFrequency;

		/// <summary>
        /// The minimum strength the strongest bin must have to be counted as a pitched signal.
        /// </summary>
		public float minBinStrength = 0.0f;

        /// <summary>
        /// Size of the FFT window bins. Must be a power of 2.
        /// </summary>
		public int binSize = 1024;

        /// <summary>
        /// The window shape to use for the FFT analysis
        /// </summary>
		public FFTWindow windowShape = FFTWindow.Hanning;

        /// <summary>
        /// Whether to draw the FFT being analyzed and print bin/frequency information to console.
        /// </summary>
		[SerializeField]
		private bool ShowDebugFFT;

		float[] spectrum;
		int samplerate;
		float currentPitchInHz;

		int lowestBinAllowed;
        int highestBinAllowed;
        
		private AudioSource audioSource;

		private void Start()
		{
			
			audioSource = CLATRRuntimeTools.FindNearbyInstanceOfClassOnObject<AudioSource>(pitchSourceObject);
			samplerate = AudioSettings.outputSampleRate;

			lowestBinAllowed = CLMath.Freq2FFTIndex(lowestListeningFrequency, AudioSettings.outputSampleRate, binSize);
			highestBinAllowed = CLMath.Freq2FFTIndex(highestListeningFrequency, AudioSettings.outputSampleRate, binSize);

			//Keep the search range inside the spectrum array (a high listening frequency can map past the last bin).
			lowestBinAllowed = Mathf.Clamp(lowestBinAllowed, 0, binSize - 1);
			highestBinAllowed = Mathf.Clamp(highestBinAllowed, lowestBinAllowed, binSize - 1);
           
			spectrum = new float[binSize];
		}

		private void Update()
		{         
			if (audioSource != null && audioSource.isPlaying)
			{
				UpdateCurrentPitch();
			}
			else if (currentPitchInHz != 0.0f)
			{
				//Also reset the shared float, so listeners don't keep reading the last pitch after playback stops.
				currentPitchInHz = 0.0f;
				pitchFloatReference.Value = currentPitchInHz;
			}
		}

		private void UpdateCurrentPitch()
		{
			audioSource.GetSpectrumData(spectrum, 0, windowShape);

			int currentStrongestBin = 0;
			float currentStrongestBinValue = 0.0f;

			// find the strongest bin in the desired spectrum range
			for (int i = lowestBinAllowed; i <= highestBinAllowed; i++)
			{
				if (spectrum[i] > currentStrongestBinValue)
				{
					currentStrongestBin = i;
					currentStrongestBinValue = spectrum[i];
				}
			}

			if (currentStrongestBinValue > minBinStrength)
			{
				SetCurrentPitchBasedOnBin(currentStrongestBin);

				pitchFloatReference.Value = currentPitchInHz;
			}

			if (ShowDebugFFT)
			{
				DisplayFFTDebugInfo(currentStrongestBinValue);
			}
		}

		private void DisplayFFTDebugInfo(float currentStrongestBinValue)
		{
			for (int i = 1; i < spectrum.Length - 1; i++)
			{
				//Visualize Spectrum
				Debug.DrawLine(new Vector3(i - 1, spectrum[i] + 10, 0), new Vector3(i, spectrum[i + 1] + 10, 0), Color.red);
				Debug.DrawLine(new Vector3(i - 1, Mathf.Log(spectrum[i - 1]) + 10, 2), new Vector3(i, Mathf.Log(spectrum[i]) + 10, 2), Color.cyan);
				Debug.DrawLine(new Vector3(Mathf.Log(i - 1), spectrum[i - 1] - 10, 1), new Vector3(Mathf.Log(i), spectrum[i] - 10, 1), Color.green);
				Debug.DrawLine(new Vector3(Mathf.Log(i - 1), Mathf.Log(spectrum[i - 1]), 3), new Vector3(Mathf.Log(i), Mathf.Log(spectrum[i]), 3), Color.blue);
			}

			//Print additional debug info
			Debug.Log("Current maxVal: " + currentStrongestBinValue + "    Latest pitch in Hz: " + currentPitchInHz);
		}

		private void SetCurrentPitchBasedOnBin(int currentStrongestBin)
		{
			//pass the bin index to a float variable
			float frequency = currentStrongestBin;

			if (currentStrongestBin > 0 && currentStrongestBin < binSize - 1)
			{ // interpolate index using neighbours
				var dL = spectrum[currentStrongestBin - 1] / spectrum[currentStrongestBin];
				var dR = spectrum[currentStrongestBin + 1] / spectrum[currentStrongestBin];
				frequency += 0.5f * (dR * dR - dL * dL);
			}

			currentPitchInHz = frequency * (samplerate / 2f) / binSize; // convert index to frequency
		}
	}
}