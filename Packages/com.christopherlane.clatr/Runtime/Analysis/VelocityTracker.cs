// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Tracks an object's velocity and keeps a moving average of its speed, for triggers and modulators that respond to movement. Reads a Rigidbody, or a vector you supply with <see cref="SetVelocityVector"/>.
	/// </summary>
	[AddComponentMenu("CLATR/Analysis/Velocity Tracker")]
	public class VelocityTracker : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>Where the velocity comes from.</summary>
		public enum VelocitySource
		{
			/// <summary>The linear velocity of <see cref="trackedRigidbody"/>.</summary>
			Rigidbody,
			/// <summary>A vector set with <see cref="SetVelocityVector"/>, for objects without a Rigidbody.</summary>
			Vector
		}

		[SerializeField]
		private VelocitySource velocitySource;

        /// <summary>
        /// The rigidbody being tracked for velocity data.
        /// </summary>
		public Rigidbody trackedRigidbody;

		/// <summary>
        /// <para>The number of frames of data to average.</para>
        /// <para>Larger values will be slower/smoother, smaller will be faster.</para>
        /// </summary>
		[Range(1, 50)]
		public int numFramesToSmooth = 3;
        
		[SerializeField]
		private float currentMagnitude;

		[SerializeField]
		private float highestMagnitude;

        /// <summary>
		/// The minimum magnitude value required to start tracking input values.
        /// </summary>
		[Range(0.0f, 15.0f)]
		public float startTrackingThreshold = 0.01f;

        /// <summary>
		/// After tracking has begun, if the input magnitude drops below this threshold, tracking will stop.
        /// </summary>
		[Range(0.0f, 15.0f)]
		public float stopTrackingThreshold = 0.01f;

        /// <summary>
		/// The current tracking state of the tracker.
        /// </summary>
		/// <value><c>true</c> if tracking is active; otherwise, <c>false</c>.</value>
		public bool isTracking { get; set; }
        
		[SerializeField]
        bool statsVisible;
        
		CLMathWindowedAverage averageMagnitude;
		Vector3 inputVelocityVector;
		Vector3 currentVelocity;
		      
		void Awake()
		{
			isTracking = false;
			averageMagnitude = new CLMathWindowedAverage(numFramesToSmooth);
		}

		void Start()
		{
			if (velocitySource == VelocitySource.Rigidbody)
            {
                trackedRigidbody = CLATRRuntimeTools.FindNearbyInstanceOfClass<Rigidbody>(this, trackedRigidbody);
            }
		}

		void OnEnable()
		{
			Init();
		}

        /// <summary>
        /// Resets and initialized the tracking averagers to the current window sizes.
        /// </summary>
		public void Init()
		{
			averageMagnitude.Reset();
			averageMagnitude.SetWindowSize(numFramesToSmooth);
			currentMagnitude = 0.0f;
			highestMagnitude = 0.0f;
			currentVelocity = Vector3.zero;
		}

		//Use FixedUpdate since we are monitoring physics
		void FixedUpdate()
		{
			switch (velocitySource)
			{
				case VelocitySource.Rigidbody:
					currentVelocity = trackedRigidbody.linearVelocity;
					break;
				case VelocitySource.Vector:
					currentVelocity = inputVelocityVector;
					break;
			}

			//Magnitude does a sqrt - resolve once.
			float velocityMagnitude = currentVelocity.magnitude;

			UpdateMaximumReached(velocityMagnitude);
			UpdateMovingState(velocityMagnitude);

			if (isTracking || averageMagnitude.GetAverage() > 0)
			{
				currentMagnitude = velocityMagnitude;
				averageMagnitude.FullUpdateWithNewValue(currentMagnitude);
			}
		}

		void UpdateMaximumReached(float magnitude)
		{
			if (magnitude > highestMagnitude)
			{
				highestMagnitude = magnitude;
			}
		}

		void UpdateMovingState(float magnitude)
		{
			if (!isTracking && magnitude > startTrackingThreshold)
			{
				isTracking = true;
			}
			else if (isTracking && magnitude < stopTrackingThreshold)
			{
				isTracking = false;
			}
		}

        /// <summary>
		/// Gets the magnitude average from the Velocity Tracker.
        /// </summary>
		/// <returns>The average of the Velocity Tracker's currently stored magnitude values.</returns>
		public float GetAverage()
		{
			return averageMagnitude.GetAverage();
		}

        /// <summary>
		/// Gets the most recently input magnitude value
        /// </summary>
        /// <returns>The current magnitude.</returns>
		public float GetMagnitude()
		{
			return currentMagnitude;
		}

        /// <summary>
        /// Gets the most recently input velocity value.
        /// </summary>
        /// <returns>The current velocity.</returns>
		public Vector3 GetVelocity()
		{
			return currentVelocity;
		}

        /// <summary>
		/// <para>Sets the currently readable velocity vector.</para>
		/// <para>This is only used when the velocity source is set to Vector, to allow manually updating velocity values.</para>
		/// <para>If using a rigidbody for the velocity source, updates are automatic.</para>
        /// </summary>
        /// <param name="newVelocityVector">The velocity vector to input.</param>
		public void SetVelocityVector(Vector3 newVelocityVector)
		{
			inputVelocityVector = newVelocityVector;
		}
	}
}