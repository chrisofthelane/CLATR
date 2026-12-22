// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
	/// Plays the transition clips of a <see cref="MusicTransitionsAsset"/> (start, stop, fade up and fade down) through a sampler. Each kind picks its next clip using the asset's <see cref="MusicTransitionsAsset.cycleMode"/>. Uses the assigned sampler, or finds one nearby.
	/// </summary>
	[AddComponentMenu("CLATR/Music/Music Transitions Player")]
	[System.Serializable]
	public class MusicTransitionsPlayer : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		[SerializeField, Tooltip("Sampler that will play the transitions.")]
		private CLATRSampler sampler;

		private MusicTransitionsAsset transitionsData;

		ICycleable<int> startTransitionClipCycler;
		ICycleable<int> stopTransitionClipCycler;
		ICycleable<int> fadeUpTransitionClipCycler;
		ICycleable<int> fadeDownTransitionClipCycler;      
        
		void Awake()
		{
			sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);

			if (sampler == null)
			{
				Debug.LogWarning("No sampler found for the Music Transitions Player. Transitions will not play.", this);
				return;
			}

			sampler.SetLoopMode(false);
		}

        /// <summary>
        /// Sets the transition data.
        /// </summary>
        /// <param name="transitionsAsset">The Transitions asset to assign.</param>
		public void SetTransitionData(MusicTransitionsAsset transitionsAsset)
		{
			if (transitionsAsset != null)
			{
				transitionsData = transitionsAsset;           
                SetupClipCyclers();         				
			}         
		}

		void SetupClipCyclers()
		{         
			CycleMode cycleMode = transitionsData.cycleMode;
			startTransitionClipCycler = CycleModeFactory.CreateIntCycle(cycleMode);
			stopTransitionClipCycler = CycleModeFactory.CreateIntCycle(cycleMode);
			fadeUpTransitionClipCycler = CycleModeFactory.CreateIntCycle(cycleMode);
			fadeDownTransitionClipCycler = CycleModeFactory.CreateIntCycle(cycleMode);

			startTransitionClipCycler.Init(transitionsData.startTransitionClips.Length);
			stopTransitionClipCycler.Init(transitionsData.stopTransitionClips.Length);
			fadeUpTransitionClipCycler.Init(transitionsData.fadeUpTransitionClips.Length);
			fadeDownTransitionClipCycler.Init(transitionsData.fadeDownTransitionClips.Length);
		}

		/// <summary>Plays the next start transition clip, if the transitions asset has any.</summary>
		/// <param name="volume">Volume to play the clip at.</param>
		/// <param name="scheduledTime">DSP time to play at; 0 or a past time means now.</param>
		public void PlayStartTransition(float volume = 1.0f, double scheduledTime = 0)
		{
			if (sampler != null && transitionsData != null && transitionsData.startTransitionClips.Length > 0)
			{
				AudioClip clipToPlay = transitionsData.startTransitionClips[startTransitionClipCycler.GetNext()];
                if (clipToPlay != null)
                {
					double timeToPlay = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
                    sampler.LoadClip(clipToPlay);
					sampler.Play(volume, scheduledTime: timeToPlay);
                }	
			}
		}

		/// <summary>Plays the next stop transition clip, if the transitions asset has any.</summary>
		/// <param name="volume">Volume to play the clip at.</param>
		/// <param name="scheduledTime">DSP time to play at; 0 or a past time means now.</param>
		public void PlayStopTransition(float volume = 1.0f, double scheduledTime = 0)
        {
			if (sampler != null && transitionsData != null && transitionsData.stopTransitionClips.Length > 0)
			{
				AudioClip clipToPlay = transitionsData.stopTransitionClips[stopTransitionClipCycler.GetNext()];
				if (clipToPlay != null)
				{
					double timeToPlay = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
					sampler.LoadClip(clipToPlay);
					sampler.Play(volume, scheduledTime: timeToPlay);
				}
			}
        }

		/// <summary>Plays the next fade-up transition clip, if the transitions asset has any.</summary>
		/// <param name="volume">Volume to play the clip at.</param>
		/// <param name="scheduledTime">DSP time to play at; 0 or a past time means now.</param>
		public void PlayFadeUpTransition(float volume = 1.0f, double scheduledTime = 0)
        {
			if (sampler != null && transitionsData != null && transitionsData.fadeUpTransitionClips.Length > 0)
			{
				AudioClip clipToPlay = transitionsData.fadeUpTransitionClips[fadeUpTransitionClipCycler.GetNext()];
				if (clipToPlay != null)
				{
					double timeToPlay = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
					sampler.LoadClip(clipToPlay);
					sampler.Play(volume, scheduledTime: timeToPlay);
				}
			}
		}

		/// <summary>Plays the next fade-down transition clip, if the transitions asset has any.</summary>
		/// <param name="volume">Volume to play the clip at.</param>
		/// <param name="scheduledTime">DSP time to play at; 0 or a past time means now.</param>
		public void PlayFadeDownTransition(float volume = 1.0f, double scheduledTime = 0)
        {
			if (sampler != null && transitionsData != null && transitionsData.fadeDownTransitionClips.Length > 0)
			{
				AudioClip clipToPlay = transitionsData.fadeDownTransitionClips[fadeDownTransitionClipCycler.GetNext()];
				if (clipToPlay != null)
				{
					double timeToPlay = scheduledTime > AudioSettings.dspTime ? scheduledTime : AudioSettings.dspTime;
					sampler.LoadClip(clipToPlay);
					sampler.Play(volume, scheduledTime: timeToPlay);
				}
			}
        }
    }
}