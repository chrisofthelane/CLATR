// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Plays a sampler again and again after random waits, for ambient one-shots such as birdsong. Can move the object to a random point around its starting position before each play.
	/// </summary>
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
		/// <summary>When the wait for the next play counts.</summary>
		public enum TimerMode
		{
			/// <summary>Counts only while the sampler is silent, so the wait is the gap between sounds.</summary>
			BetweenSounds,
			/// <summary>Counts all the time, so the wait is from one start to the next.</summary>
			Continuous
		}

		/// <summary>
		/// Whether the wait counts only while the sampler is silent (BetweenSounds) or all the time (Continuous).
		/// </summary>
		public TimerMode timerMode;

        /// <summary>
        /// Whether the timer is currently active.
        /// </summary>
		public bool active = true;

		/// <summary>The shortest wait before the next play, in seconds of game time.</summary>
		public float randomTimeMin = 0.0f;

		/// <summary>The longest wait before the next play, in seconds of game time.</summary>
		public float randomTimeMax = 0.0f;

		/// <summary>
		/// If true, the object moves to a random point around its starting position before each play.
		/// </summary>
		public bool reposition = false;

		/// <summary>The shortest distance from the starting position when repositioning.</summary>
		public float radiusMin;

		/// <summary>The longest distance from the starting position when repositioning.</summary>
		public float radiusMax;
              
		/// <summary>
		/// The lowest elevation when repositioning, in degrees above the horizontal (negative is below). The direction around is random.
		/// </summary>
		[Range(-90, 90)]
		public float angleMin;

		/// <summary>
		/// The highest elevation when repositioning, in degrees above the horizontal (negative is below).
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

		/// <summary>Turns the timer on or off. Turning it on starts a new random wait.</summary>
		/// <param name="state">True to run the timer.</param>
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