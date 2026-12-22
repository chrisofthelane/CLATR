// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>
    /// A shared volume setting stored in an asset, edited in decibels in the Inspector and read as linear gain, for example by <see cref="SharedVolumeControl"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "New Volume Control Variable", menuName = "CLATR/Variables/Volume Control Variable", order = 5)]
    [System.Serializable]
    public class VolumeControlVariable : ScriptableObjectVariable<float>
    {
		/// <summary>Handler for <see cref="OnValueChanged"/>.</summary>
		public delegate void ValueChanged();
        /// <summary>Raised whenever the volume changes, from code or from the Inspector.</summary>
        public event ValueChanged OnValueChanged;

		/// <summary>
		/// The lowest volume in decibels. It is treated as silence (linear gain 0), like the bottom of a mixer fader.
		/// </summary>
		public const float SilenceDecibels = -80f;

		/// <summary>Backing field for <see cref="Decibels"/>.</summary>
		[SerializeField][Range(SilenceDecibels, 8f)]
		protected float decibelVolume;

		private float linearVolume = 1f;

        /// <summary>
        /// <para>The volume as a linear gain multiplier (1 = unity gain, 0 = silent).</para>
        /// <para>Gains at or below -80 dB (0.0001) are treated as silence and read back as 0.</para>
        /// <para>Both get and set use linear gain. To work in decibels, use <see cref="Decibels"/>.</para>
        /// </summary>
        /// <remarks>In 2.0.0 and earlier, the setter took decibels while the getter returned linear gain.</remarks>
        public override float Value
        {
            get
            {
                return linearVolume;
            }
            set
            {
	            Decibels = CLMath.LinearToDecibel(value);
            }
        }

        /// <summary>
        /// The volume in decibels (0 dB = unity gain). This is the value shown and saved in the Inspector.
        /// </summary>
        public float Decibels
        {
	        get
	        {
		        return decibelVolume;
	        }
	        set
	        {
		        //LinearToDecibel(0) is -144 dB; keep the stored value inside the Inspector's range.
		        decibelVolume = Mathf.Max(value, SilenceDecibels);
		        linearVolume = ToLinear(decibelVolume);
		        if (OnValueChanged != null)
		        {
			        OnValueChanged();
		        }
	        }
        }

		[SerializeField][TextArea] private string notes;

		//OnEnable (unlike Awake) also runs after a domain reload and whenever the asset is loaded,
		//so the cached linear value always matches the serialized decibel value.
		private void OnEnable()
		{
			linearVolume = ToLinear(decibelVolume);
		}

		private static float ToLinear(float decibels)
		{
			return decibels <= SilenceDecibels ? 0f : CLMath.DecibelToLinear(decibels);
		}

		private void OnValidate()
		{
			//Inspector or undo changes write decibelVolume directly; keep the linear value and listeners in sync.
			Decibels = decibelVolume;
		}
	}
}