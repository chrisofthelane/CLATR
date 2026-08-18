// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Lerp from a current float to a target, with the option of a default home value to return to in the absence of incoming data.
    /// </summary>
	[AddComponentMenu("CLATR/Analysis/Lerping Float Smoother")]
	public class LerpingFloatSmoother : FloatProcessor
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
		/// Whether to update the value in FixedUpdate or regular Update.
		/// </summary>
		public UpdateRate updateRate;

        // Whether to lerp via fixed time, or frame-dependent dampening.
		public enum LerpMode
		{
		    TimeInSeconds,
            ContinuousDampening
		}

        /// <summary>
        /// Whether to lerp using fixed time in seconds or a frame-dependent dampening approach.
        /// </summary>a
		[SerializeField] private LerpMode lerpMode;

		/// <summary>
		/// The lerping value to multiply against Time.deltatime for damping.
		/// </summary>
		public float lerpSpeedAsDampenFactor;

		public float lerpSpeedInSeconds;

		/// <summary>
		/// Initial value for the tracked float. Value is set at start of Play.
		/// </summary>
		public float startingValue;

        /// <summary>
        /// The default value to return to if "Return To Home" is enabled.
        /// </summary>
		public float homeValue;

        /// <summary>
        /// Whether to lerp to a default home value when no new input is received.
        /// </summary>
		public bool returnToHomeValue;

        /// <summary>
        /// The speed to lerp from the current target back to the home value.
        /// </summary>
		public float returnToHomeSpeedInSeconds;

		private float currentTarget;
		private float currentLerpedValue;
        
		private bool newTargetReceived;
		private bool movingToHome;

		private float startingLerpValue;
		private float lerpTimeRemaining;
		private float lerpTimeTotal;

		[SerializeField]
		private ValueFilter inputFilter = new ValueFilter();

		// Use this for initialization
		void Start()
		{
			currentLerpedValue = startingValue;
			if (returnToHomeValue)
			{
				SetTarget(homeValue);
			}
		}

		// Update is called once per frame
		void Update()
		{
			if (updateRate == UpdateRate.Update)
			{
				UpdateValue();            
			}
		}

		void FixedUpdate()
		{
			if (updateRate == UpdateRate.FixedUpdate)
			{
				UpdateValue();
			}
		}

        private void UpdateValue()
		{
			switch(lerpMode)
			{
				case LerpMode.ContinuousDampening:
					LerpViaDampening();
					break;
				case LerpMode.TimeInSeconds:
					LerpViaTimeInSeconds();
					break;
			}
		}
        
		private void LerpViaDampening()
		{
			//NOTE: This approach is frame-rate dependent.
			if (returnToHomeValue && !newTargetReceived)
			{
				currentLerpedValue = Mathf.Lerp(currentLerpedValue, homeValue, lerpSpeedAsDampenFactor * Time.deltaTime);
			}
			else
			{
				currentLerpedValue = Mathf.Lerp(currentLerpedValue, currentTarget, lerpSpeedAsDampenFactor * Time.deltaTime);
				newTargetReceived = false;
			}
		}

        private void LerpViaTimeInSeconds()
		{
			if (lerpTimeRemaining > 0f)
			{
				currentLerpedValue = Mathf.Lerp(currentTarget, startingLerpValue, lerpTimeRemaining / lerpTimeTotal);

				lerpTimeRemaining -= Time.deltaTime;
                
				if (lerpTimeRemaining > 0f)
				{
					// If there is time remaining, nothing more to do.
					return;
				}
				else
				{
					if (returnToHomeValue && !movingToHome) 
					{
						if (returnToHomeSpeedInSeconds > 0f)
						{
							//Time elapsed, but we set home as the new target.
                            currentTarget = homeValue;
                            startingLerpValue = currentLerpedValue;
                            lerpTimeRemaining = returnToHomeSpeedInSeconds;
                            lerpTimeTotal = returnToHomeSpeedInSeconds;
							movingToHome = true;
						}
						else
						{
							currentLerpedValue = homeValue;
						}

					}
					else
					{
						//Time elapsed, ensure the current value is exactly the target now.
						currentLerpedValue = currentTarget;
						movingToHome = false;
					}               
				}
			}         
		}

		/// <summary>
		/// Update the target value for the lerping float.
		/// </summary>
		public void SetTarget(float newTarget)
        {
            inputFilter.ProcessInput(ref newTarget);
            currentTarget = newTarget;
            newTargetReceived = true;

			if (lerpMode == LerpMode.TimeInSeconds)
			{
				if (lerpSpeedInSeconds > 0)
				{
					startingLerpValue = currentLerpedValue;
                    lerpTimeRemaining = lerpSpeedInSeconds;
                    lerpTimeTotal = lerpSpeedInSeconds;	
				}
				else
				{
					currentLerpedValue = newTarget;
				}
			}         
        }

        /// <summary>
        /// Get the current lerped/smoothed value.
        /// </summary>
        public float GetLerpedValue()
        {
            return currentLerpedValue;
        }

		#region Implementing FloatProcessor


		/// <summary>
		/// Sets the float processor input, in this case the target to lerp to.
		/// </summary>
		/// <param name="input">Float target value to lerp to.</param>
		public override void SetFloatProcessorInput(float input)
		{
			SetTarget(input);
		}

		/// <summary>
		/// Get the current lerped/smoothed value.
		/// </summary>
		/// <returns>The float processor output, in this case the lerped float.</returns>
		public override float GetFloatProcessorOutput()
		{
			return GetLerpedValue();
		}

        #endregion


	}

}
