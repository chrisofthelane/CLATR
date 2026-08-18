// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

namespace CLATR
{
	[AddComponentMenu("CLATR/Music/Simple Music Player")]
	[RequireComponent(typeof(AudioSource))]
	public class SimpleMusicPlayer : MusicPlayer
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		public AudioClip audioClip;

		[SerializeField, Range(0.0f, 1.0f)]
		private float masterVolume = 1.0f;

		[SerializeField]
		private bool playOnAwake;

		[SerializeField]
		private bool loop;
		public bool Loop
		{
			get
			{
				return loop;
			}
			set
			{
				loop = value;
				audioSource.loop = value;
			}
		}

        [SerializeField]
        private bool syncClipPositionToScheduledTime;

		public IntReference intensity;

		public enum IntensityDestination
		{
			None,
			Volume,
            FloatVariable,
            IntVariable
        }
        
		public IntensityDestination intensityDestination;
        
		[SerializeField]
		private FloatVariable intensityOutFloatVariable;
		[SerializeField]
		private IntVariable intensityOutIntVariable;

		private AudioSource audioSource;
		private float currentVolume;

		// Use this for initialization
		void Start()
		{
			audioSource = GetComponent<AudioSource>();
			currentVolume = masterVolume;
			if (intensityDestination == IntensityDestination.Volume)
			{
				ScaleVolumeByIntensity();
			}

			audioSource.volume = currentVolume;
			audioSource.clip = audioClip;
			audioSource.loop = loop;

			if (playOnAwake && audioClip != null)
			{
				audioSource.Play();
			}
		}

		public void SetClip(AudioClip newClip)
        {
            audioClip = newClip;
            audioSource.clip = audioClip;
            audioSource.timeSamples = 0;
        }

		#region Implementing Music Player

		public override void Play(double scheduledTime = 0)
		{
			if (audioSource && audioClip != null)
			{
				audioSource.clip = audioClip;
				if (intensityDestination == IntensityDestination.Volume)
				{
					ScaleVolumeByIntensity();               
				}
				audioSource.volume = currentVolume;

                int samplePosition = 0;

                if (syncClipPositionToScheduledTime && scheduledTime < AudioSettings.dspTime)
                {
                    samplePosition = GetSyncedSamplePosition(scheduledTime);
                }

                // Only play if the start time is valid.
                if (samplePosition <= audioSource.clip.samples)
                {
                    audioSource.timeSamples = samplePosition;
                    audioSource.PlayScheduled(scheduledTime);
                }
			}
		}

        private int GetSyncedSamplePosition(double scheduledTime)
        {
            double startOffsetInSeconds = AudioSettings.dspTime - scheduledTime;
            if (loop && startOffsetInSeconds > audioClip.length)
            {
                //Account for looping clips where the scheduled time might have wrapped around the clip length.
                startOffsetInSeconds = startOffsetInSeconds % audioClip.length;
            }
            return (int)(startOffsetInSeconds * audioClip.frequency);
        }

        public override float GetVolume(){
	        return masterVolume;
        }

        public override void SetIntensity(int newIntensity)
		{
			intensity.Value = newIntensity;

			switch(intensityDestination)
			{
				case IntensityDestination.Volume:
					ScaleVolumeByIntensity();
					break;
				case IntensityDestination.FloatVariable:
					if (intensityOutFloatVariable) intensityOutFloatVariable.Value = intensity.Value;
					break;
				case IntensityDestination.IntVariable:
					if (intensityOutIntVariable) intensityOutIntVariable.Value = intensity.Value;
					break;
				default:
					return;
			}
		}

		public override void SetVolume(float newVolume)
		{
			masterVolume = newVolume;
			if (intensityDestination == IntensityDestination.Volume)
			{
				ScaleVolumeByIntensity();	
			}         
			audioSource.volume = currentVolume;
		}

		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			audioSource.Stop();
			audioSource.SetScheduledEndTime(scheduledTime);
		}

		public override void ResetPlayer()
        {
			Stop();
			audioSource.clip = audioClip;
			audioSource.volume = masterVolume;
            audioSource.loop = loop;
        }

        #endregion

        private void ScaleVolumeByIntensity()
		{
			currentVolume = masterVolume * (intensity.Value * 0.01f);           
		}
	}
}