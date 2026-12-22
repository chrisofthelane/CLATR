// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Plays a sampler when the object's speed, read from a <see cref="VelocityTracker"/>, rises above a threshold, and (unless one-shot) stops it when the speed falls back below the reset threshold.
	/// </summary>
	[AddComponentMenu("CLATR/Triggers/Trigger Sampler By Velocity")]
	public class TriggerSamplerByVelocity : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
        /// <para>Whether to play oneshots.</para>
        /// <para>If false, sampler will stop when the value drops below the reset threshold.</para>
        /// </summary>
		public bool oneshot;

		[SerializeField]
		private CLATRSampler sampler;
		[SerializeField]
		private VelocityTracker tracker;

		/// <summary>Which speed reading is used.</summary>
		public enum TrackingMode
		{
			/// <summary>The current speed.</summary>
			Realtime,
			/// <summary>The tracker's averaged speed.</summary>
			Average,
			/// <summary>Tracking is off; the sampler is not triggered.</summary>
			Off
		}

		/// <summary>
        /// Whether to use the current value or average value of the float tracker, or turn off tracking.
        /// </summary>
		public TrackingMode trackingMode;

		/// <summary>
        /// The minimum value to trigger playing the sampler.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float startThreshold = 3.0f;

		/// <summary>
        /// The minimum playtime of a sound when triggered.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float minPlaytime = 0.0f;

		/// <summary>
        /// After being triggered, the value must drop below this reset threshold before the sampler can trigger again.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float resetThreshold = 3.0f;

		/// <summary>How the play volume is chosen.</summary>
		public enum VolumeMode
		{
			/// <summary>Plays at <see cref="fixedVolume"/>.</summary>
			Fixed,
			/// <summary>Plays at the speed after it is mapped through the input filter.</summary>
			VelocityScaled
		}
		/// <summary>
        /// Whether to use a fixed volume or a volume based on the incoming float trigger.
        /// </summary>
		public VolumeMode volumeMode;

		/// <summary>
        /// In Fixed Volume Mode: the volume to play all sounds at.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float fixedVolume = 1.0f;

		[SerializeField]
		ScaledValueFilter inputFilter = new ScaledValueFilter();
        
		bool triggered;
		float minPlayEndTime;
        
		void Start()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
			tracker = CLATRRuntimeTools.FindNearbyInstanceOfClass<VelocityTracker>(this, tracker);
		}

		void Update()
		{
			float inputValue = 0.0f;
			switch (trackingMode)
			{
				case TrackingMode.Realtime:
					inputValue = tracker.GetMagnitude();
					break;
				case TrackingMode.Average:
					inputValue = tracker.GetAverage();
					break;
				case TrackingMode.Off:
					//abort Update if tracking is Off
					return;
			}

			if (!triggered)
			{
				if (inputValue > startThreshold)
				{
					if (inputFilter.ProcessInput(ref inputValue))
					{
						triggered = true;
						sampler.Play(CalculateTriggeringVolume(inputValue));
						minPlayEndTime = Time.realtimeSinceStartup + minPlaytime;
					}
				}
			}
			else
			{
				if (MinTimeExpired() && inputValue < resetThreshold)
				{
					triggered = false;
					if (!oneshot)
					{
						sampler.Stop();
					}
				}
			}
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
					volumeToPlay = inputValue;
					break;
			}
			return volumeToPlay;
		}

		bool MinTimeExpired()
		{
			return Time.realtimeSinceStartup > minPlayEndTime;
		}
	}
}