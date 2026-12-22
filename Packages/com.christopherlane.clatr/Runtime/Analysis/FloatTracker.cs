// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Float processor that collects then averages incoming data. Can also start/stop tracking within fixed thresholds.
    /// </summary>
	[AddComponentMenu("CLATR/Analysis/Float Tracker")]
	public class FloatTracker : FloatProcessor
	{
		/// <summary>When the input is added to the average.</summary>
		public enum UpdateRate
		{
			/// <summary>Every frame. The last input is added again if no new one arrived.</summary>
			Update,
			/// <summary>Every physics step. The last input is added again if no new one arrived.</summary>
			FixedUpdate,
			/// <summary>Each time an input value is set.</summary>
			OnSetValue
		}

		/// <summary>Which value the tracker outputs.</summary>
		public enum TrackingMode
        {
            /// <summary>The most recent input, unaveraged. Mostly useful for testing.</summary>
            MostRecentInput,
            /// <summary>The average of the recent inputs.</summary>
            Average
        }

        /// <summary>
        /// Text area where notes about the specific instance's implementation. 
		/// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
		[SerializeField]
        [TextArea]
        private string implementationNotes;

        /// <summary>
        /// Whether to report the average or current input value. Most Recent Input is mostly useful for debugging/testing.
        /// </summary>
		public TrackingMode trackingMode = TrackingMode.Average;
    
		/// <summary>
		/// Determines when the current input value is added to the average. If using Update or Fixed Update, the last received value will be input again in that update cycle.
		/// </summary>
		public UpdateRate updateRate;

		/// <summary>
		/// <para>The number of values to average.</para>
		/// <para>Larger values will be slower/smoother, smaller will be faster.</para>
		/// </summary>
		[Range(1, 50)]
		public int numValuesToSmooth = 3;

		/// <summary>
		/// The minimum value required to start tracking input values.
		/// </summary>
		[Range(0.0f, 15.0f)]
		public float startTrackingThreshold = 0.01f;

		/// <summary>
		/// After tracking has begun, if the input drops below this threshold, tracking will stop.
		/// </summary>
		[Range(0.0f, 15.0f)]
		public float stopTrackingThreshold = 0.01f;

		/// <summary>
		/// The current tracking state of the tracker.
		/// </summary>
		/// <value><c>true</c> if tracking is active; otherwise, <c>false</c>.</value>
		public bool isTracking { get; set; }
        
		[SerializeField]
		private float highestValue;

		[SerializeField]
		private float currentValue;

		[SerializeField]
		private bool statsVisible;

		float inputValue;
		CLMathWindowedAverage averagedValue;

		void Awake()
		{
			isTracking = false;
			averagedValue = new CLMathWindowedAverage(numValuesToSmooth);
		}

		void OnEnable()
		{
			Init();
		}

		/// <summary>
		/// Reset the tracking averages and current values.
		/// </summary>
		public void Init()
		{
			averagedValue.Reset();
			averagedValue.SetWindowSize(numValuesToSmooth);
			currentValue = 0.0f;
			highestValue = 0.0f;
		}

		/// <summary>
		/// <para>Sets the currently readable input value.</para>
		/// Note: Whether this value is entered into the tracking average depends on the currently set Update Rate.
		/// Setting the input just stores a potential new value to be picked up when the tracker is updated.
		/// </summary>
		/// <param name="newValue">The new currently receivable value.</param>
		public void SetInputValue(float newValue)
		{
			inputValue = newValue;
			if (updateRate == UpdateRate.OnSetValue)
			{
				UpdateTracker();
			}
		}

		void FixedUpdate()
		{
			if (updateRate == UpdateRate.FixedUpdate)
			{
				UpdateTracker();
			}
		}

		void Update()
		{
			if (updateRate == UpdateRate.Update)
			{
				UpdateTracker();
			}
		}

		void UpdateTracker()
		{
			UpdateMaximumReached(inputValue);
			UpdateMovingState(inputValue);

			if (isTracking || averagedValue.GetAverage() > 0 || averagedValue.GetAverage() < 0)
			{
				currentValue = inputValue;
				averagedValue.FullUpdateWithNewValue(currentValue);
			}
		}

		void UpdateMaximumReached(float newValue)
		{
			if (newValue > highestValue)
			{
				highestValue = newValue;
			}
		}

		void UpdateMovingState(float newValue)
		{
			if (!isTracking && newValue > startTrackingThreshold)
			{
				isTracking = true;
			}
			else if (isTracking && newValue < stopTrackingThreshold)
			{
				isTracking = false;
			}
		}

		/// <summary>
		/// Gets the current average from the Float Tracker.
		/// </summary>
		/// <returns>The average of the Float Tracker's currently stored values.</returns>
		public float GetAverage()
		{
			return averagedValue.GetAverage();
		}

		/// <summary>
		/// Gets the most recent input value.
		/// </summary>
		/// <returns>The current value.</returns>
		public float GetCurrentValue()
		{
			return currentValue;
		}

		#region Implementing FloatProcessor   

        /// <summary>
        /// Sets the float processor input.
        /// </summary>
        /// <param name="input">Input.</param>
		public override void SetFloatProcessorInput(float input)
		{
			SetInputValue(input);
		}

        /// <summary>
        /// Gets the float processor output.
        /// </summary>
        /// <returns>The float processor output, in this case the average value of the tracked float contents.</returns>
		public override float GetFloatProcessorOutput()
		{
			switch(trackingMode)
			{
				case TrackingMode.MostRecentInput:
					return inputValue;
				case TrackingMode.Average:
					return GetAverage();
				default:
					return GetAverage();
			}         
		}      
        #endregion
             
	}
}