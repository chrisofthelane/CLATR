// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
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
        /// The dot product threshold of velocity change required to trigger the sampler to Play.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float triggerThreshold = 3.0f;

		/// <summary>
        /// Minimum time between Play messages are allowed. Useful to prevent rapid firing if multiple collisions happen close together.
        /// </summary>
		public float cooldownTime;

		public enum VolumeMode
		{
			Fixed,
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