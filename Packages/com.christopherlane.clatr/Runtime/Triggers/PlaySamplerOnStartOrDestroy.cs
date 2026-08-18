// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	[AddComponentMenu("CLATR/Triggers/Play Sampler On Start Or Destroy")]
	public class PlaySamplerOnStartOrDestroy : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		public CLATRSampler sampler;

		public enum PlayBehavior
		{
			OnStart,
            OnDestroy,
            OnEnable,
            OnDisable
		}
		public PlayBehavior playBehavior;

		public enum StopBehavior
		{
			soundDonePlaying,
            playTimeInSeconds,
			OnDisable,
			OnDestroy
		}      
		public StopBehavior stopBehavior;
		public float playTimeInSeconds;
		      
		[Range(0f, 3f)]
		public float volume = 1.0f;

		[Range(-3f, 3f)]
		public float pitch = 1.0f;

		public float playDelay = 0.0f;

        private void Start()
		{
			if (playBehavior == PlayBehavior.OnStart)
			{
				PlaySound();
			}
		}

		private void OnDestroy()
		{
			if (playBehavior == PlayBehavior.OnDestroy)
			{
				PlaySound();
			}

			if (stopBehavior == StopBehavior.OnDestroy)
            {
                if (sampler != null)
                {
                    sampler.Stop();
                }
            }         
		}

		private void OnEnable()
        {
			if (playBehavior == PlayBehavior.OnEnable)
            {
                PlaySound();
            }
        }

		private void OnDisable()
        {
            if (playBehavior == PlayBehavior.OnDisable)
            {
                PlaySound();
            }

			if (stopBehavior == StopBehavior.OnDisable)
			{
				if (sampler != null)
				{
					sampler.Stop();	
				}
			}
        }

        private void PlaySound()
		{
			if (sampler != null)
			{
				sampler.Play(volume, pitch, scheduledTime: AudioSettings.dspTime + playDelay);
                if (stopBehavior == StopBehavior.playTimeInSeconds)
                {
					sampler.Stop(scheduledTime: AudioSettings.dspTime + playTimeInSeconds + playDelay);
                }
			}
		}      
  
	}
}