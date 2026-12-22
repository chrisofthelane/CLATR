// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Plays a sampler when this object collides hard enough. Volume, pitch and an optional low-pass filter can be fixed or scaled by the collision speed. If a <see cref="FilterCollisionsByTag"/> is assigned, only its allowed collisions count.
	/// </summary>
	[AddComponentMenu("CLATR/Triggers/Trigger Sampler By Collision")]
	[RequireComponent(typeof(Rigidbody))]
	public class TriggerSamplerByCollision : MonoBehaviour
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
		private AudioLowPassFilter filter;

		[SerializeField]
		private FilterCollisionsByTag tagFilter;

		/// <summary>How the sampler plays during a collision.</summary>
		public enum PlayMode
		{
			/// <summary>Plays once when a collision starts.</summary>
			OnEnter,
			/// <summary>Starts when a collision starts and stops when it ends.</summary>
			Continuous
		}
		/// <summary>
		/// <para>How the sampler plays during a collision.</para>
		/// <para>OnEnter: plays once when a collision starts.</para>
		/// <para>Continuous: starts when a collision starts and stops when it ends. Use a looping sound.</para>
		/// </summary>
		public PlayMode playMode;

        /// <summary>
        /// The minimum velocity magnitude required in the collision to trigger the sampler to play.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float velocityThreshold = 1.0f;

        /// <summary>
        /// Minimum time between Play messages are allowed. Useful to prevent rapid firing if multiple collisions happen close together.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float cooldownTime = 0.1f;

		/// <summary>Whether a value is fixed or scaled by the collision speed.</summary>
		public enum ScalingMode
		{
			/// <summary>Uses the fixed value.</summary>
			Fixed,
			/// <summary>Maps the collision speed through the value's scaling filter.</summary>
			Scaled
		}
		[SerializeField]
		private ScalingMode volumeMode;
		[SerializeField]
		private ScalingMode pitchMode;
		[SerializeField]
        private ScalingMode filterMode;


        /// <summary>
        /// If using Fixed scaling mode for volume, this is the volume that will be used.
        /// </summary>
		[Range(0.0f, 1.0f)]
		public float fixedVolume = 1.0f;

		/// <summary>
        /// If using Fixed scaling mode for pitch, this is the pitch that will be used.
        /// </summary>
		[Range(0.0f, 2.0f)]
		public float fixedPitch = 1.0f;

		/// <summary>
        /// If using Fixed scaling mode for filter cutoff, this is the frequency that will be used.
        /// </summary>
        [Range(0.0f, 20000.0f)]
        public float fixedFilter = 20000.0f;

		//ignore warning that these values are never assigned, as they are only used for feedback in the editor
		#pragma warning disable 0414
		[SerializeField]
		float collisionVelocityMonitor;
		#pragma warning restore 0414

		[SerializeField]
		private ScaledValueFilter volumeScaler = new ScaledValueFilter();
		[SerializeField]
		private ScaledValueFilter pitchScaler = new ScaledValueFilter();
		[SerializeField]
        private ScaledValueFilter filterScaler = new ScaledValueFilter();
              
		bool cooling;
		float coolingEndTime;

		private void OnEnable()
		{
			if (tagFilter != null)
            {
                tagFilter.OnAllowedCollisionEnter += HandleCollisionEnter;
				tagFilter.OnAllowedCollisionExit += HandleCollisionExit;
            }			
		}

		private void OnDisable()
        {
            if (tagFilter != null)
            {
                tagFilter.OnAllowedCollisionEnter -= HandleCollisionEnter;
                tagFilter.OnAllowedCollisionExit -= HandleCollisionExit;
            }
        }

		void Start()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
			filterScaler.SetDisplayRange(newDisplayOutputMin: 0.0f,newDisplayOutputMax: 20000.0f);         
		}

		void HandleCollisionEnter(Collision collision)
		{
			if (!cooling)
            {
                float collisionMagnitude = collision.relativeVelocity.magnitude;
                collisionVelocityMonitor = collisionMagnitude;
                if (collisionMagnitude > velocityThreshold)
                {
                    float volumeToPlay = CalculateTriggeringVolume(collisionMagnitude);
                    if (volumeToPlay > 0)
                    {
                        float pitchToPlay = CalculateTriggeringPitch(collisionMagnitude);
                        double playSchedule = AudioSettings.dspTime;
                        if (filter != null)
                        {
                            filter.cutoffFrequency = CalculateTriggeringFilter(collisionMagnitude);
                            // Add a tiny delay to help the filter cutoff change before the event plays.
                            playSchedule += 0.01;
                        }

                        sampler.Play(volumeToPlay, pitchToPlay, playSchedule);

                        cooling = true;
                        coolingEndTime = Time.time + cooldownTime;
                    }
                }
            }

		}
              
		void HandleCollisionExit(Collision collision)
        {
			if (playMode == PlayMode.Continuous && sampler.IsPlaying())
            {
                sampler.Stop();
            }
        }


        private void OnCollisionEnter(Collision collision)
        {
			if (tagFilter == null)
			{
				HandleCollisionEnter(collision);
			}
        }

        private void OnCollisionExit(Collision collision)
        {
			if (tagFilter == null)
            {
                HandleCollisionExit(collision);
            }
        }

		void Update()
		{
			if (cooling && MinTimeExpired())
			{
				cooling = false;
			}
		}

		float CalculateTriggeringVolume(float collisionMagnitude)
		{
			float volumeToPlay = 1.0f;
			switch (volumeMode)
			{
				case ScalingMode.Fixed:
					volumeToPlay = fixedVolume;
					break;
				case ScalingMode.Scaled:
					volumeToPlay = volumeScaler.ProcessInput(ref collisionMagnitude) ? collisionMagnitude : 0.0f;
					break;
			}
			return volumeToPlay;
		}

		float CalculateTriggeringPitch(float collisionMagnitude)
		{
			float pitchToPlay = 1.0f;
			switch (pitchMode)
			{
				case ScalingMode.Fixed:
					pitchToPlay = fixedPitch;
					break;
				case ScalingMode.Scaled:
					pitchToPlay = pitchScaler.ProcessInput(ref collisionMagnitude) ? collisionMagnitude : 1.0f;
					break;
			}
			return pitchToPlay;
		}

		float CalculateTriggeringFilter(float collisionMagnitude)
        {
			float frequencyToSet = filter.cutoffFrequency;
			switch (filterMode)
            {
                case ScalingMode.Fixed:
					frequencyToSet = fixedFilter;
                    break;
                case ScalingMode.Scaled:
					frequencyToSet = filterScaler.ProcessInput(ref collisionMagnitude) ? collisionMagnitude : frequencyToSet;
                    break;
            }
			return frequencyToSet;
        }

		bool MinTimeExpired()
		{
			return Time.time > coolingEndTime;
		}
	}
}