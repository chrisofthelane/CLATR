// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Fades the audio on this object's AudioSource smoothly, at audio rate, so volume changes have no clicks or steps. The target volume comes from a direct value, registered modulators or a float reference, and each change ramps over <see cref="smoothingTime"/>.
	/// </summary>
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

		/// <summary>Where the target volume comes from.</summary>
		public enum ControlMode
		{
			/// <summary><see cref="directVolume"/>.</summary>
			Direct,
			/// <summary>The product of all registered volume modulators.</summary>
			Modulators,
            /// <summary><see cref="floatVariable"/>.</summary>
            FloatVariable
		}

		/// <summary>
		/// Where the target volume comes from: a direct value, registered modulators or a float reference.
		/// </summary>
		public ControlMode controlMode;

        /// <summary>
        /// The volume setting for when in Direct mode.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float directVolume = 1.0f;

		/// <summary>The volume source used in FloatVariable mode, as a linear gain.</summary>
		public FloatReference floatVariable;

		//Main thread: the last target requested, compared against the control signal in LateUpdate.
		float targetValue;

		//Reinterprets a float's bits as an int (BitConverter.SingleToInt32Bits is missing on the .NET Framework profile).
		[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
		struct FloatBits
		{
			[System.Runtime.InteropServices.FieldOffset(0)] public float floatValue;
			[System.Runtime.InteropServices.FieldOffset(0)] public int intValue;
		}

		//Main thread -> audio thread hand-off. A whole fade request (target and length in samples) is packed into
		//one long, so it is published with a single atomic write and the audio thread can never see half of one.
		const long NoPendingRequest = long.MinValue;
		long pendingRequest = NoPendingRequest;

		//Fade state. Owned by the audio thread: the main thread never touches these after Awake.
		double currentValue;
		double audioTargetValue;
		bool isMoving;
		double stepIncrement;

		enum Direction { Positive, Negative };
		Direction direction;      
		FloatModulationDestination volumeModulation;

		void Awake()
		{
			volumeModulation = new FloatModulationDestination();
			currentValue = startingValue;
			audioTargetValue = startingValue;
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
					controlSignal = floatVariable != null ? floatVariable.Value : 1.0f;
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

			//-0 would pack to the "no request" sentinel; it is the same volume as +0.
			if (newTarget == 0f) newTarget = 0f;
			int smoothingTimeInSamples = Mathf.Max(0, (int)(AudioSettings.outputSampleRate * smoothingTime));
			FloatBits bits = new FloatBits { floatValue = newTarget };
			long request = ((long)bits.intValue << 32) | (uint)smoothingTimeInSamples;
			System.Threading.Interlocked.Exchange(ref pendingRequest, request);
		}

		//Audio thread: start the most recently requested fade, from wherever the fade currently is.
		void BeginFade(long request)
		{
			FloatBits bits = new FloatBits { intValue = (int)(request >> 32) };
			float newTarget = bits.floatValue;
			int smoothingTimeInSamples = (int)(request & 0xFFFFFFFFL);

			audioTargetValue = newTarget;
			if (smoothingTimeInSamples < 1)
			{
				//No smoothing time (or less than one sample): jump straight to the target rather than dividing by zero.
				currentValue = newTarget;
				isMoving = false;
				return;
			}

			stepIncrement = (newTarget - currentValue) / smoothingTimeInSamples;
			direction = stepIncrement < 0 ? Direction.Negative : Direction.Positive;
			isMoving = stepIncrement != 0;
		}

		void OnAudioFilterRead(float[] data, int channels)
		{
			long request = System.Threading.Interlocked.Exchange(ref pendingRequest, NoPendingRequest);
			if (request != NoPendingRequest)
			{
				BeginFade(request);
			}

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
					if (currentValue < audioTargetValue)
					{
						currentValue = audioTargetValue;
						isMoving = false;
					}
					break;
				case Direction.Positive:
					if (currentValue > audioTargetValue)
					{
						currentValue = audioTargetValue;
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

		/// <summary>Removes a modulator added with <see cref="RegisterVolumeModulator"/>.</summary>
		/// <param name="modulator">The modulator to remove.</param>
		public void UnregisterVolumeModulator(FloatModulator modulator)
		{
			volumeModulation.RemoveModulator(modulator);
		}
	}
}
