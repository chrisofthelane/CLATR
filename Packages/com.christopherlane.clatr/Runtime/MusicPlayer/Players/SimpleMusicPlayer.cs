// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

namespace CLATR
{
	/// <summary>
	/// Plays one clip on this object's AudioSource. Can sync the clip position to a past scheduled time, so a track can join music that is already playing.
	/// </summary>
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

		/// <summary>The clip to play. To change it at runtime, use <see cref="SetClip"/>.</summary>
		public AudioClip audioClip;

		[SerializeField, Range(0.0f, 1.0f)]
		private float masterVolume = 1.0f;

		[SerializeField]
		private bool playOnAwake;

		[SerializeField]
		private bool loop;
		/// <summary>Whether the clip loops. Setting it also updates the AudioSource.</summary>
		public bool Loop
		{
			get
			{
				return loop;
			}
			set
			{
				loop = value;
				if (AudioSourceComponent) AudioSourceComponent.loop = value;
			}
		}

        [SerializeField]
        private bool syncClipPositionToScheduledTime;

		/// <summary>The current intensity, 0 to 100. Set by <see cref="SetIntensity"/>.</summary>
		public IntReference intensity;

		/// <summary>What <see cref="SetIntensity"/> changes.</summary>
		public enum IntensityDestination
		{
			/// <summary>Intensity is stored but changes nothing.</summary>
			None,
			/// <summary>Intensity scales the volume through a volume curve (<see cref="CLMath.NormalizedFloatToVolumeCurve"/>): 100 is full master volume, 0 is silent.</summary>
			Volume,
            /// <summary>Intensity is written to a FloatVariable.</summary>
            FloatVariable,
            /// <summary>Intensity is written to an IntVariable.</summary>
            IntVariable
        }
        
		/// <summary>What <see cref="SetIntensity"/> changes.</summary>
		public IntensityDestination intensityDestination;
        
		[SerializeField]
		private FloatVariable intensityOutFloatVariable;
		[SerializeField]
		private IntVariable intensityOutIntVariable;

		private AudioSource audioSource;
		private float currentVolume;

		//Set when Stop schedules a future end, so the next Play can cancel it.
		private bool scheduledEndPending;
		private const double NoScheduledEndSeconds = 1e9;


		/// <summary>
		/// The AudioSource is fetched lazily so the public API is safe to call before Start (e.g. from another component's Awake).
		/// </summary>
		private AudioSource AudioSourceComponent
		{
			get
			{
				if (audioSource == null) audioSource = GetComponent<AudioSource>();
				return audioSource;
			}
		}

		void Awake()
		{
			audioSource = GetComponent<AudioSource>();
			UpdateCurrentVolume();
		}

		// Use this for initialization
		void Start()
		{
			UpdateCurrentVolume();


			audioSource.volume = currentVolume;
			audioSource.clip = audioClip;
			audioSource.loop = loop;

			if (playOnAwake && audioClip != null)
			{
				audioSource.Play();
			}
		}

		/// <summary>
		/// Sets the clip and rewinds the AudioSource to its start. Takes effect on the next <see cref="Play"/>.
		/// </summary>
		/// <param name="newClip">The clip to play.</param>
		public void SetClip(AudioClip newClip)
        {
            audioClip = newClip;
            AudioSourceComponent.clip = audioClip;
            AudioSourceComponent.timeSamples = 0;
        }

		#region Implementing Music Player

		/// <summary>Plays the clip. Cancels a stop that was scheduled earlier.</summary>
		/// <param name="scheduledTime">DSP time to start at; 0 means now. With sync clip position on, a time in the past starts the clip partway in, as if it had started then (wrapping around for looping clips).</param>
		public override void Play(double scheduledTime = 0)
		{
			if (AudioSourceComponent && audioClip != null)
			{
				audioSource.clip = audioClip;
				UpdateCurrentVolume();
				audioSource.volume = currentVolume;

                int samplePosition = 0;

                //A scheduledTime of 0 means "now", so there is nothing to sync to. Past and negative times are sync points.
                if (syncClipPositionToScheduledTime && scheduledTime != 0 && scheduledTime < AudioSettings.dspTime)
                {
                    samplePosition = GetSyncedSamplePosition(scheduledTime);
                }

                // Only play if the start position is inside the clip.
                if (samplePosition < audioSource.clip.samples)
                {
                    audioSource.timeSamples = samplePosition;
                    audioSource.PlayScheduled(scheduledTime);
                    //A Stop scheduled earlier must not cut off this new playback. Unity cannot clear an end time,
                    //so push it far into the future instead.
                    if (scheduledEndPending)
                    {
                        audioSource.SetScheduledEndTime(AudioSettings.dspTime + NoScheduledEndSeconds);
                        scheduledEndPending = false;
                    }
                }
			}
		}

        private int GetSyncedSamplePosition(double scheduledTime)
        {
            double startOffsetInSeconds = AudioSettings.dspTime - scheduledTime;
            if (loop && startOffsetInSeconds >= audioClip.length)
            {
                //Account for looping clips where the scheduled time might have wrapped around the clip length.
                startOffsetInSeconds = startOffsetInSeconds % audioClip.length;
            }
            return (int)(startOffsetInSeconds * audioClip.frequency);
        }

        /// <inheritdoc/>
        public override float GetVolume(){
	        return masterVolume;
        }

        /// <summary>Sends an intensity value, applied as set by <see cref="intensityDestination"/>.</summary>
        /// <param name="newIntensity">Intensity, 0 to 100.</param>
        public override void SetIntensity(int newIntensity)
		{
			intensity.Value = newIntensity;

			switch(intensityDestination)
			{
				case IntensityDestination.Volume:
					UpdateCurrentVolume();
					if (AudioSourceComponent) AudioSourceComponent.volume = currentVolume;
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

		/// <summary>Sets the master volume. Applies at once to a playing clip.</summary>
		/// <param name="newVolume">Linear volume, 0 to 1.</param>
		public override void SetVolume(float newVolume)
		{
			masterVolume = newVolume;
			UpdateCurrentVolume();
			if (AudioSourceComponent) AudioSourceComponent.volume = currentVolume;
		}

		/// <summary>Stops the clip, at once or at a scheduled time. There is no fade.</summary>
		/// <param name="scheduledTime">DSP time to stop at; 0 or a past time stops now.</param>
		/// <param name="releaseTimeOverride">Not used; this player does not fade.</param>
		public override void Stop(double scheduledTime = 0, float releaseTimeOverride = 0f)
		{
			if (!AudioSourceComponent) return;
			if (scheduledTime > AudioSettings.dspTime)
			{
				//Schedule the end; calling Stop() first would end playback immediately.
				AudioSourceComponent.SetScheduledEndTime(scheduledTime);
				scheduledEndPending = true;
			}
			else
			{
				AudioSourceComponent.Stop();
			}
		}

		/// <summary>Stops the clip and reapplies the clip, volume and loop settings to the AudioSource.</summary>
		public override void ResetPlayer()
        {
			Stop();
			if (!AudioSourceComponent) return;
			UpdateCurrentVolume();
			AudioSourceComponent.clip = audioClip;
			AudioSourceComponent.volume = currentVolume;
            AudioSourceComponent.loop = loop;
        }

        #endregion

        /// <summary>
		/// Recomputes the output volume from the master volume, scaled by intensity when intensity drives volume.
		/// </summary>
		private void UpdateCurrentVolume()
		{
			currentVolume = intensityDestination == IntensityDestination.Volume
				? masterVolume * CLMath.NormalizedFloatToVolumeCurve(Mathf.Clamp01(intensity.Value * 0.01f)) //Same curve as MusicPlaylistPlayer.
				: masterVolume;
		}
	}
}