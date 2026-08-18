// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[AddComponentMenu("CLATR/Volume/SmoothVolumeFader")]
	public class SmoothVolumeFader : MonoBehaviour
	{   
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
        /// The initial value for the fader.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float startingValue;

        /// <summary>
        /// Time in seconds to move from the current value to a new target value.
        /// </summary>
		[Range(0.0f, 10.0f)]
		public float smoothingTime = 0.01f;

		public enum ControlMode
		{
			Direct,
			Modulators,
            FloatVariable
		}

        /// <summary>
        /// Whether to control the fader directly, or by registered modulators.
        /// </summary>
		public ControlMode controlMode;

        /// <summary>
        /// The volume setting for when in Direct mode.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float directVolume = 1.0f;

		public FloatReference floatVariable;

		float targetValue;
		double currentValue;
		bool isMoving;
		double stepIncrement;

		enum Direction { Positive, Negative };
		Direction direction;      
		FloatModulationDestination volumeModulation;

		void Awake()
		{
			volumeModulation = new FloatModulationDestination();
			currentValue = startingValue;
            targetValue = startingValue;
		}
        
		// Update late after all modulators have updated their values in normal Update()
		void LateUpdate()
		{
			float controlSignal = 1.0f;
			switch (controlMode)
			{
				case ControlMode.Direct:
					controlSignal = directVolume;
					break;
				case ControlMode.Modulators:
					controlSignal = volumeModulation.GetModulation();
					break;
				case ControlMode.FloatVariable:
					controlSignal = floatVariable.Value;
					break;
			}

			if (!Mathf.Approximately(controlSignal, targetValue))
			{
				SetupNewTargetMove(controlSignal);
			}
		}

		void SetupNewTargetMove(float newTarget)
		{
			targetValue = newTarget;
			float smoothingTimeInSamples = (int)(AudioSettings.outputSampleRate * smoothingTime);
			stepIncrement = (targetValue - currentValue) / smoothingTimeInSamples;
			direction = stepIncrement < 0 ? Direction.Negative : Direction.Positive;
			isMoving = true;
		}

		void OnAudioFilterRead(float[] data, int channels)
		{
			for (int i = 0; i < data.Length; i += channels)
			{
				for (int j = 0; j < channels; ++j)
				{
					data[i + j] *= (float)currentValue;
				}

				if (isMoving)
				{
					currentValue += stepIncrement;
					UpdateMovingState();
				}
			}
		}

		// Make sure we haven't reached our target
		void UpdateMovingState()
		{
			switch (direction)
			{
				case Direction.Negative:
					if (currentValue < targetValue)
					{
						currentValue = targetValue;
						isMoving = false;
					}
					break;
				case Direction.Positive:
					if (currentValue > targetValue)
					{
						currentValue = targetValue;
						isMoving = false;
					}
					break;
				default:
					break;
			}
		}

        /// <summary>
		/// <para>Registers a volume modulator as a new modulation source for this SmoothFader.</para>      
		/// <para>Multiple sources can be combined to generate a combined value for modulation. The sources are multiplied together.</para>
		/// </summary>
        /// <param name="modulator">Modulator to register.</param>
		public void RegisterVolumeModulator(FloatModulator modulator)
		{
			volumeModulation.AddModulator(modulator);
		}

		public void UnregisterVolumeModulator(FloatModulator modulator)
		{
			volumeModulation.RemoveModulator(modulator);
		}
	}
}
