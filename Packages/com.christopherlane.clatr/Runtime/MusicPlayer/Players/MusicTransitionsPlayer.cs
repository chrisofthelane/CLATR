// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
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
			startTransitionClipCycler = CycleModeFactory.CreateIntCycle(CycleMode.Cycle);
			stopTransitionClipCycler = CycleModeFactory.CreateIntCycle(CycleMode.Cycle);
			fadeUpTransitionClipCycler = CycleModeFactory.CreateIntCycle(CycleMode.Cycle);
			fadeDownTransitionClipCycler = CycleModeFactory.CreateIntCycle(CycleMode.Cycle);

			startTransitionClipCycler.Init(transitionsData.startTransitionClips.Length);
			stopTransitionClipCycler.Init(transitionsData.stopTransitionClips.Length);
			fadeUpTransitionClipCycler.Init(transitionsData.fadeUpTransitionClips.Length);
			fadeDownTransitionClipCycler.Init(transitionsData.fadeDownTransitionClips.Length);
		}

        /// <summary>
		/// <para>Triggers a start transition if there is one to play.</para>      
		/// <para>Will handle loading the correct next transition clip if there are multiple.</para>
		/// </summary>
        /// <param name="volume">The volume to play the transition at.</param>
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

        /// <summary>
		/// <para>Triggers a stop transition if there is one to play.</para>      
		/// <para>Will handle loading the correct next transition clip if there are multiple.</para>
		/// </summary>
        /// <param name="volume">The volume to play the transition at.</param>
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

		/// <summary>
		/// <para>Triggers a Fade Up transition if there is one to play.</para>      
		/// <para>Will handle loading the correct next transition clip if there are multiple.</para>
		/// </summary>
        /// <param name="volume">The volume to play the transition at.</param>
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

		/// <summary>
		/// <para>Triggers a Fade Down transition if there is one to play.</para>      
		/// <para>Will handle loading the correct next transition clip if there are multiple.</para>
		/// </summary>
        /// <param name="volume">The volume to play the transition at.</param>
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