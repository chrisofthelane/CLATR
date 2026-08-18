// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[AddComponentMenu("CLATR/Triggers/Destroy After Playing Sampler")]
	public class DestroyAfterPlayingSampler : MonoBehaviour
	{      
		bool startedPlaying;
		[SerializeField] private CLATRSampler sampler;
       
		void Update()
		{
			if (sampler != null)
			{
				//If marked as not started, check for a playing sampler.
				if (!startedPlaying)
                {
                    startedPlaying = sampler.IsPlaying();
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

		public void SetSampler(CLATRSampler sampler)
		{
			this.sampler = sampler;
		}
	}
}