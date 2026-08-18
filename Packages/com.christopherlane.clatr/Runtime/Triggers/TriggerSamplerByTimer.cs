// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[AddComponentMenu("CLATR/Triggers/Trigger Sampler By Timer")]
	public class TriggerSamplerByTimer : MonoBehaviour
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
		public enum TimerMode
		{
			BetweenSounds,
			Continuous
		}

        /// <summary>
        /// Whether the timer restarts immediately after a sampler starts, or if it restarts only when the sampler has stopped.
        /// </summary>
		public TimerMode timerMode;

        /// <summary>
        /// Whether the timer is currently active.
        /// </summary>
		public bool active = true;

        /// <summary>
        /// The shortest time between events.
        /// </summary>
		public float randomTimeMin = 0.0f;

        /// <summary>
        /// The longest time between events.
        /// </summary>
		public float randomTimeMax = 0.0f;

        /// <summary>
        /// Whether to reposition the object on each new triggering.
        /// </summary>
		public bool reposition = false;

        /// <summary>
        /// The minimum radius of a repositioning.
        /// </summary>
		public float radiusMin;

		/// <summary>
        /// The maximum radius of a repositioning.
        /// </summary>
		public float radiusMax;
              
		/// <summary>
        /// The minimum angle of a repositioning.
        /// </summary>
		[Range(-90, 90)]
		public float angleMin;

		/// <summary>
        /// The maximum angle of a repositioning.
        /// </summary>
		[Range(-90, 90)]
		public float angleMax;
              
		private Vector3 homePosition;
		private float nextStartTime = 0.0f;
		private float timeCounter = 0.0f;

		void Start()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
			homePosition = transform.position;
			ResetTimer();

		}

		void Update()
		{
			if (!active) return;

			if (timeCounter > nextStartTime)
			{
				if (reposition)
				{
					MoveToNewPosition();
				}
				TriggerNewSound();
				ResetTimer();
			}

			switch (timerMode)
			{
				case TimerMode.BetweenSounds:
					if (!sampler.IsPlaying())
					{
						timeCounter += Time.deltaTime;
					}
					break;
				case TimerMode.Continuous:
					timeCounter += Time.deltaTime;
					break;
			}

		}

		public void SetActiveState(bool state)
		{
			active = state;
			if (active)
			{
				ResetTimer();
			}
		}

		void TriggerNewSound()
		{
			sampler.Play();
		}

		void ResetTimer()
		{
			timeCounter = 0.0f;
			nextStartTime = Random.Range(randomTimeMin, randomTimeMax);
		}

		void MoveToNewPosition()
		{
			transform.position = homePosition;
			Quaternion newRotation = Quaternion.identity;
			newRotation.eulerAngles = new Vector3(Random.Range(-angleMin, -angleMax), Random.Range(0, 360), 0);
			transform.rotation = newRotation;
			transform.position += transform.forward * (Random.Range(radiusMin, radiusMax));
		}

		void SetHomePosition(Vector3 newPosition)
		{
			homePosition = newPosition;
		}
	}
}