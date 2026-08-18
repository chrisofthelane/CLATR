// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    [CreateAssetMenu(fileName = "New Volume Control Variable", menuName = "CLATR/Variables/Volume Control Variable", order = 5)]
    [System.Serializable]
    public class VolumeControlVariable : ScriptableObjectVariable<float>
    {
		public delegate void ValueChanged();
        /// <summary>
        /// Event that is raised when the value is changed.
        /// </summary>
        public event ValueChanged OnValueChanged;

		[SerializeField][Range(-80f, 8f)]
		protected float decibelVolume;

		private float linearVolume = 1f;
        public override float Value
        {
            get
            {
                return linearVolume;
            }
            set
            {
				decibelVolume = value;
				linearVolume = CLMath.DecibelToLinear(decibelVolume);
				if (OnValueChanged != null)
                {
                    OnValueChanged();
                }            
            }
        }

		[SerializeField][TextArea] private string notes;

		private void Awake()
		{
			Value = decibelVolume;
		}
	}
}