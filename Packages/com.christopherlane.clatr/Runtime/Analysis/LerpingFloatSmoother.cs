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
		/// <summary>How the value moves toward its target.</summary>
		public enum LerpMode
		{
		    /// <summary>Reaches each new target in a fixed time, <see cref="lerpSpeedInSeconds"/>.</summary>
		    TimeInSeconds,
            /// <summary>
            /// Moves a fraction of the remaining distance each update, set by <see cref="lerpSpeedAsDampenFactor"/>. Slows as it nears the target, and depends on frame rate.
            /// </summary>
            ContinuousDampening
		}

        /// <summary>
        /// Whether to lerp using fixed time in seconds or a frame-dependent dampening approach.
        /// </summary>
		[SerializeField] private LerpMode lerpMode;

		/// <summary>
		/// The lerping value to multiply against Time.deltatime for damping.
		/// </summary>
		public float lerpSpeedAsDampenFactor;

		/// <summary>
		/// In TimeInSeconds mode, the time to reach a new target, in seconds. 0 jumps straight to it.
		/// </summary>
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

		/// <summary>
		/// Lerp using unscaled time, so smoothing keeps running when Time.timeScale is 0 (e.g. while paused).
		/// Useful when the smoothed value drives audio, which keeps playing in real time.
		/// Requires the Update rate: Unity does not run FixedUpdate at all while Time.timeScale is 0.
		/// </summary>
		public bool useUnscaledTime;

		private float DeltaTime
		{
			get
			{
				if (updateRate == UpdateRate.FixedUpdate)
				{
					return useUnscaledTime ? Time.fixedUnscaledDeltaTime : Time.fixedDeltaTime;
				}
				return useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
			}
		}

		private float currentTarget;
		private float currentLerpedValue;
        
		private bool newTargetReceived;
		private bool movingToHome;
		//Timed mode: the lerp reached its target while the input was still being held there, so the return home
		//waits until the input stops.
		private bool holdingAtTarget;
		//When a held (repeated, filtered-out) input value last arrived.
		private float lastHeldInputTime = float.NegativeInfinity;
		/// <summary>
		/// How long a held input may go without arriving before it counts as released. Long enough to bridge input that
		/// arrives at a different rate from this smoother's updates (e.g. FixedUpdate input with an Update smoother).
		/// </summary>
		private const float HeldInputTimeoutSeconds = 0.1f;

		private float CurrentTime
		{
			get { return useUnscaledTime ? Time.unscaledTime : Time.time; }
		}

		private bool InputIsHeld()
		{
			return CurrentTime - lastHeldInputTime <= HeldInputTimeoutSeconds;
		}
		//The last target that passed the input filter.
		private float lastAcceptedTarget;
		private bool hasAcceptedTarget;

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
				currentLerpedValue = Mathf.Lerp(currentLerpedValue, homeValue, lerpSpeedAsDampenFactor * DeltaTime);
			}
			else
			{
				currentLerpedValue = Mathf.Lerp(currentLerpedValue, currentTarget, lerpSpeedAsDampenFactor * DeltaTime);
				newTargetReceived = false;
			}
		}

        private void LerpViaTimeInSeconds()
		{
			if (lerpTimeRemaining > 0f)
			{
				currentLerpedValue = Mathf.Lerp(currentTarget, startingLerpValue, lerpTimeRemaining / lerpTimeTotal);

				lerpTimeRemaining -= DeltaTime;
                
				if (lerpTimeRemaining > 0f)
				{
					// If there is time remaining, nothing more to do.
					return;
				}
				else
				{
					if (returnToHomeValue && !movingToHome) 
					{
						if (InputIsHeld())
						{
							//The input is still being held at this target: stay here until it stops.
							currentLerpedValue = currentTarget;
							holdingAtTarget = true;
						}
						else
						{
							StartReturnToHome();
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
			else if (holdingAtTarget && !InputIsHeld())
			{
				//The held input has stopped: head home now.
				holdingAtTarget = false;
				StartReturnToHome();
			}
		}

		private void StartReturnToHome()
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

		/// <summary>
		/// Update the target value for the lerping float.
		/// </summary>
		public void SetTarget(float newTarget)
        {
            //Respect the filter: Cull, Closed and repeated-value filtering can reject a target.
            if (!inputFilter.ProcessInput(ref newTarget))
            {
	            //A repeat of the last accepted target is still live input: the value is being held.
	            if (hasAcceptedTarget && Mathf.Approximately(newTarget, lastAcceptedTarget))
	            {
		            if (movingToHome)
		            {
			            //The input came back while heading home: return to it.
			            ApplyTarget(newTarget);
		            }
		            else
		            {
			            //Keep holding, but don't restart the lerp: restarting every frame would keep a timed lerp from arriving.
			            newTargetReceived = true;
			            lastHeldInputTime = CurrentTime;
		            }
	            }
	            return;
            }

            ApplyTarget(newTarget);
        }

        private void ApplyTarget(float newTarget)
        {
            lastAcceptedTarget = newTarget;
            hasAcceptedTarget = true;
            holdingAtTarget = false;

            currentTarget = newTarget;
            newTargetReceived = true;
            //A new target interrupts any return-to-home in progress; once it is reached, the smoother may head home again.
            movingToHome = false;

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
