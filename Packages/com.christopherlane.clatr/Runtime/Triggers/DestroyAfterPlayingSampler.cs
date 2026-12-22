// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Destroys this GameObject once its sampler has played and finished. Also destroys it if the sampler is destroyed, or if a requested play never starts within a time limit.
	/// </summary>
	[AddComponentMenu("CLATR/Triggers/Destroy After Playing Sampler")]
	public class DestroyAfterPlayingSampler : MonoBehaviour
	{      
		bool startedPlaying;
		[SerializeField] private CLATRSampler sampler;

		/// <summary>
		/// Once the sampler has been asked to play, if it has not started playing within this many seconds of its
		/// scheduled start (for example because the request was aborted for lack of a clip), the object is destroyed
		/// anyway so it does not linger forever. Nothing counts before the first play request, or before a deliberately
		/// delayed start.
		/// </summary>
		[SerializeField] private float maxSecondsToWaitForPlay = 5f;

		private float waitedForPlay;
		private bool hadSampler;

		void Start()
		{
			if (sampler == null)
			{
				sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
			}
		}
       
		void Update()
		{
			if (sampler == null)
			{
				//The sampler we were watching was destroyed: nothing left to wait for. If there never was one,
				//do nothing (SetSampler may still provide one).
				if (hadSampler) Destroy(this.gameObject);
				return;
			}
			hadSampler = true;


			{
				//If marked as not started, check for a playing sampler.
				if (!startedPlaying)
                {
                    startedPlaying = sampler.IsPlaying();
                    //Only count once a play has been requested (the scheduled start is set) and its start time has passed,
                    //so neither a sampler waiting for gameplay nor a deliberately delayed sound is cut off.
                    double scheduledStart = sampler.GetScheduledStart();
                    if (!startedPlaying && scheduledStart > 0 && AudioSettings.dspTime >= scheduledStart)
                    {
	                    waitedForPlay += Time.unscaledDeltaTime;
	                    if (waitedForPlay > maxSecondsToWaitForPlay)
	                    {
		                    Destroy(this.gameObject);
	                    }
                    }
                }
				else
				{
					//Sampler started, so check for not playing anymore
					if (!sampler.IsPlaying())
					{
						Destroy(this.gameObject);
					}
				}
			}         
		}

		/// <summary>Sets the sampler to watch, instead of finding one nearby.</summary>
		/// <param name="sampler">The sampler to watch.</param>
		public void SetSampler(CLATRSampler sampler)
		{
			this.sampler = sampler;
		}
	}
}