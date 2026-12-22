// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Scales a sound's volume by one or more shared <see cref="VolumeControlVariable"/> assets (for example "SFX" and "Master") plus a local offset in decibels, updating whenever a variable changes.
	/// </summary>
	[AddComponentMenu("CLATR/Volume/Shared Volume Control")]
	public class SharedVolumeControl : MonoBehaviour
	{
		/// <summary>
		/// Text area where notes about the specific instance's implementation. 
		/// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
		/// </summary>
		[SerializeField]
		[TextArea]
		private string implementationNotes;

		[SerializeField] private List<VolumeControlVariable> volumeSources;
		[SerializeField]
		[Range(-80f, 8f)]
		private float localDecibelVolume;

		private float totalVolumeScale;

		[SerializeField]
		private CLATRSampler sampler;

		private FloatModulator samplerVolumeModulator;

		/// <summary>How the volume is applied.</summary>
		public enum VolumeControlMethod
		{
			/// <summary>As a volume modulator on a CLATR sampler.</summary>
			Sampler,
			/// <summary>
			/// By scaling the audio on this object's AudioSource directly, as an audio effect. Works without a sampler.
			/// </summary>
			AudioEffect
		}
		[SerializeField]
		private VolumeControlMethod volumeControlMethod;

        private void Init()
        {
            if (volumeControlMethod == VolumeControlMethod.Sampler)
            {
                samplerVolumeModulator = new FloatModulator();
                sampler.RegisterVolumeModulator(samplerVolumeModulator);
                sampler.OnSamplerInitialized -= Init;
            }

            if (volumeSources != null)
            {
                foreach (VolumeControlVariable source in volumeSources)
                {
                    if (source != null) source.OnValueChanged += UpdateVolumeScale;
                }
            }
            UpdateVolumeScale();
        }

        void OnEnable()
        {
            if (volumeControlMethod == VolumeControlMethod.Sampler)
            {
                if (sampler != null)
                {
	                sampler.OnSamplerInitialized += Init;
                    if (sampler.IsInitialized)
                    {
                        Init();
                    }
                }
            }
            else
            {
                Init();
            }
        }

		private void OnDisable()
		{
			if (volumeControlMethod == VolumeControlMethod.Sampler)
            {
                if (sampler != null)
                {
                    sampler.OnSamplerInitialized -= Init;
                    if (samplerVolumeModulator != null) sampler.UnregisterVolumeModulator(samplerVolumeModulator);
                }
            }

            if (volumeSources != null)
            {
                foreach (VolumeControlVariable source in volumeSources)
                {
                    if (source != null) source.OnValueChanged -= UpdateVolumeScale;
                }
            }         
		}

		private void OnValidate()
		{
			UpdateVolumeScale();
		}

		//Whenever a source volume's value changes, we need to reevaluate the total scaling.
		void UpdateVolumeScale()
		{         
            totalVolumeScale = CLMath.DecibelToLinear(localDecibelVolume);

			if (volumeSources != null)
			{
				foreach (VolumeControlVariable source in volumeSources)
                {
					if (source != null)
					{
						totalVolumeScale *= source.Value;	
					}
                }	
			}

			if (samplerVolumeModulator != null)
			{
				samplerVolumeModulator.SetValue(totalVolumeScale);	
			}         
		}

		//Applies the current scaling to the audio stream on this object.
		void OnAudioFilterRead(float[] data, int channels)
        {
			if (volumeControlMethod == VolumeControlMethod.AudioEffect)
			{
				for (int i = 0; i < data.Length; i += channels)
                {
                    for (int j = 0; j < channels; ++j)
                    {
                        data[i + j] *= totalVolumeScale;
                    }
                }	
			}
        }
	}
}