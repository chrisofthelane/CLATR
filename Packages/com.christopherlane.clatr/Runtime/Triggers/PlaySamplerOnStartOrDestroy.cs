// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
	/// <para>Plays an existing sampler when this object starts, is destroyed, is enabled or is disabled, and can stop it later.</para>
	/// <para>To play on destroy or disable, the sampler must be on an object that is not destroyed or disabled along with this one. To spawn a fresh voice instead, use <see cref="PlaySoundOnStartOrDestroy"/>.</para>
	/// </summary>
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

		/// <summary>The sampler to play.</summary>
		public CLATRSampler sampler;

		/// <summary>Which event plays the sampler.</summary>
		public enum PlayBehavior
		{
			/// <summary>Plays in Start.</summary>
			OnStart,
            /// <summary>Plays when this object is destroyed.</summary>
            OnDestroy,
            /// <summary>Plays each time this component is enabled.</summary>
            OnEnable,
            /// <summary>Plays each time this component is disabled.</summary>
            OnDisable
		}
		/// <summary>Which event plays the sampler.</summary>
		public PlayBehavior playBehavior;

		/// <summary>When the sampler is stopped.</summary>
		public enum StopBehavior
		{
			/// <summary>Never stopped by this component; plays until the sound ends.</summary>
			soundDonePlaying,
            /// <summary>Stopped <see cref="playTimeInSeconds"/> after it starts.</summary>
            playTimeInSeconds,
			/// <summary>Stopped when this component is disabled.</summary>
			OnDisable,
			/// <summary>Stopped when this object is destroyed.</summary>
			OnDestroy
		}      
		/// <summary>When the sampler is stopped.</summary>
		public StopBehavior stopBehavior;
		/// <summary>
		/// With StopBehavior.playTimeInSeconds, how long the sampler plays before it is stopped, in seconds from when it starts.
		/// </summary>
		public float playTimeInSeconds;
		      
		/// <summary>Volume multiplier passed to the sampler, 0 to 3.</summary>
		[Range(0f, 3f)]
		public float volume = 1.0f;

		/// <summary>Pitch multiplier passed to the sampler, -3 to 3.</summary>
		[Range(-3f, 3f)]
		public float pitch = 1.0f;

		/// <summary>Seconds to wait after the event before the sampler starts.</summary>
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