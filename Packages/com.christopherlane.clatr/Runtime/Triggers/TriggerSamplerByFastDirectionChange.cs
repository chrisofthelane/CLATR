// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Plays a sampler when the object reverses direction sharply, for example a shaken rattle. Uses a <see cref="VelocityTracker"/> and measures the change as the negative dot product of the last and current velocities.
	/// </summary>
	[AddComponentMenu("CLATR/Triggers/Trigger Sampler By Fast Collision Change")]
	public class TriggerSamplerByFastDirectionChange : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		[SerializeField]
		private CLATRSampler sampler;
		[SerializeField]
		private VelocityTracker tracker;

		/// <summary>
		/// How sharp a direction change must be to play: the negative dot product of the last and current velocities must be above this.
		/// </summary>
		[Range(0.0f, 20.0f)]
		public float triggerThreshold = 3.0f;

		/// <summary>Minimum seconds between plays, so one shake does not fire many times.</summary>
		public float cooldownTime;

		/// <summary>How the play volume is chosen.</summary>
		public enum VolumeMode
		{
			/// <summary>Plays at <see cref="fixedVolume"/>.</summary>
			Fixed,
			/// <summary>Maps the direction change through the input filter.</summary>
			VelocityScaled
		}
        /// <summary>
        /// Whether to use a fixed volume, or scale the volume based on the intensity of direction change.
        /// </summary>
		public VolumeMode volumeMode;

        /// <summary>
        /// The fixed volume to use when in Fixed Volume mode.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float fixedVolume = 1.0f;

		float cooldownEndTime;
		bool cooling;
        
		Vector3 lastVelocity;

		[SerializeField]
		ScaledValueFilter inputFilter = new ScaledValueFilter();

		void Start()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
			tracker = CLATRRuntimeTools.FindNearbyInstanceOfClass<VelocityTracker>(this, tracker);
		}

		void OnEnable()
		{
			lastVelocity = Vector3.zero;
			cooling = false;
		}

		void FixedUpdate()
		{
			if (!cooling)
			{
				float directionChangeIntensity = -1.0f * Vector3.Dot(lastVelocity, tracker.GetVelocity());

				if (directionChangeIntensity > triggerThreshold)
				{
					float volumeToPlay = CalculateTriggeringVolume(directionChangeIntensity);
					sampler.Play(volumeToPlay);
					cooldownEndTime = Time.realtimeSinceStartup + cooldownTime;
					cooling = true;
				}
			}
			lastVelocity = tracker.GetVelocity();

		}

		void Update()
		{
			if (cooling && CooldownTimeExpired())
			{
				cooling = false;
			}
		}

		bool CooldownTimeExpired()
		{
			return Time.realtimeSinceStartup > cooldownEndTime;
		}

		float CalculateTriggeringVolume(float inputValue)
		{
			float volumeToPlay = 1.0f;
			switch (volumeMode)
			{
				case VolumeMode.Fixed:
					volumeToPlay = fixedVolume;
					break;
				case VolumeMode.VelocityScaled:
					float newVolume = inputValue;
					if (inputFilter.ProcessInput(ref newVolume))
					{
						volumeToPlay = newVolume;
					}
					break;
			}
			return volumeToPlay;
		}
	}
}